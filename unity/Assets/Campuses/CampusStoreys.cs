using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using House=ScutGuide.House;

// Only the active building needs a layered graph. The outdoor grid stays at
// street height under the reading galleries, and keeps its old bridge rules.
internal sealed partial class CampusTrail
{
    const float Spacing=.318f;
    House hall;
    int columns, rows, plane;
    float[] levels, costs;
    int[] links;
    byte[] colors;

    void Prepare(House house)
    {
        if (hall==house) return;
        hall=house;
        columns=CeilToInt(hall.site.w/Spacing)+1;
        rows=CeilToInt(hall.site.d/Spacing)+1;
        plane=columns*rows;
        int size=plane*hall.Count;
        levels=new float[size];
        costs=new float[size];
        colors=new byte[size];
        links=new int[size];
        Array.Fill(levels,float.NaN);
    }

    Vector3 GridPoint(int id) => new((id%columns-(columns-1)*.5f)*Spacing,0,
                                    (id/columns%rows-(rows-1)*.5f)*Spacing);
    Vector3 IndoorPoint(int id)
    {
        var local=GridPoint(id);
        return hall.World(local.x,levels[id],local.z);
    }
    bool Landing(int id)
    {
        if (!float.IsNaN(levels[id]))return float.IsFinite(levels[id]);
        var p=GridPoint(id);
        levels[id]=float.NegativeInfinity;
        if(Abs(p.x)>hall.site.w*.5f-.23f || Abs(p.z)>hall.site.d*.5f-.23f) return false;
        float y=hall.Height(hall.Shaft(p),id/plane);
        if(!float.IsFinite(y))return false;
        var at=hall.World(p.x,y,p.z);
        if (!Fit(at,spec.RouteRadius,out var level) || Abs(level-at.y)>spec.rise) return false;
        levels[id]=level-hall.site.plinth;
        return true;
    }
    int Junction(Vector3 point, bool departure)
    {
        var p=hall.site.Local(point);
        int x0=RoundToInt(p.x/Spacing+(columns-1)*.5f),z0=RoundToInt(p.z/Spacing+(rows-1)*.5f);
        int floor=hall.Floor(point),best=-1;
        float distanceSq=float.PositiveInfinity;
        for(int k=Max(0,floor-1);k<=floor;k++)
        for(int j=Max(0,z0-3);j<=Min(rows-1,z0+3);j++)
        for(int i=Max(0,x0-3);i<=Min(columns-1,x0+3);i++)
        {
            int id=k*plane+j*columns+i;
            if (!Landing(id))continue;
            var cell=IndoorPoint(id);
            float dist=(cell-point).sqrMagnitude;
            if(dist>=distanceSq || !(departure?Segment(point,cell):Segment(cell,point))) continue;
            distanceSq=dist;
            best=id;
        }
        return best;
    }

    // A long walk needs a local search only in the first and last rooms.
    // Keep the route in a scratch list until both ends of it are verified.
    readonly List<Vector3> passage=new();
    bool AcrossFloors(House house,Vector3 from,Vector3 end)
    {
        int begin=house.Floor(from), goal=house.Floor(end);
        if(begin==goal || house.OnStair(from) || house.OnStair(end))return false;
        int step=begin<goal?1:-1;
        float lane=step*house.half*.5f;
        float turn=house.run+house.landing*.5f;
        var here=from;
        bool Add(Vector3 next, bool approach=false)
        {
            if(Segment(here,next))passage.Add(next);
            else if(!approach || !IndoorSearch(house,here,next,true))return false;
            here=next;
            return true;
        }
        for(int i=begin;i!=goal;i+=step)
        {
            float y=house.heights[i], destination=house.heights[i+step], half=(y+destination)*.5f;
            if(!Add(house.OnFlight(-lane,y,-.82f),true) ||
               !Add(house.OnFlight(-lane,y,0)) ||
               !Add(house.OnFlight(-lane,half,house.run)) ||
               !Add(house.OnFlight(-lane,half,turn)) ||
               !Add(house.OnFlight(lane,half,turn)) ||
               !Add(house.OnFlight(lane,half,house.run)) ||
               !Add(house.OnFlight(lane,destination,0)) ||
               !Add(house.OnFlight(lane,destination,-.82f)))return false;
        }
        return Add(end,true);
    }

    bool InsideRoute(House house, Vector3 from, Vector3 end)
    {
        if (Segment(from,end)) { steps.Enqueue(end); return true; }
        passage.Clear();
        if (!AcrossFloors(house,from,end))
        {
            // A saved position may be on either run or the return landing.
            passage.Clear();
            if (!IndoorSearch(house,from,end,false))return false;
        }
        foreach(var point in passage)steps.Enqueue(point);
        return true;
    }

    bool IndoorSearch(House house,Vector3 from,Vector3 end,bool oneLevel)
    {
        Prepare(house);
        int first=Junction(from,true),last=Junction(end,false);
        if (first<0 || last<0) return false;
        Array.Clear(colors,0,colors.Length);
        fringe.Clear();
        Push(first,0);
        links[first]=-1;
        costs[first]=0;
        while (fringe.Count>0)
        {
            int id=Pop();
            if (id==last)
            {
                chain.Clear();
                chain.Add(end);
                for(int j=last;j>=0;j=links[j]) chain.Add(IndoorPoint(j));
                return Smooth(from,passage);
            }
            if (colors[id]==2) continue;
            colors[id]=2;
            int col=id%columns,row=id/columns%rows;
            var here=IndoorPoint(id);
            var q=hall.Shaft(GridPoint(id));
            // The layer changes at the mouth of the return stair only.
            // Two nodes can share XZ yet be separated by an entire storey.
            bool mouth=Abs(q.z)<2*Spacing && q.x>=-Spacing && q.x<=hall.half+Spacing;
            for(int dz=-1;dz<=1;dz++)
            for(int dx=-1;dx<=1;dx++)
            {
                if (col+dx<0 || col+dx>=columns || row+dz<0 || row+dz>=rows || (dx==0 && dz==0)) continue;
                int adjacent=id+columns*dz+dx;
                if (mouth)
                {
                    var next=hall.Shaft(GridPoint(adjacent));
                    if(q.z<0 && next.z>=0 && next.x>0)adjacent-=plane;
                    if(q.z>=0 && next.z<0 && q.x>0)adjacent+=plane;
                }
                if(adjacent<0 || adjacent>=levels.Length || colors[adjacent]==2 ||
                    oneLevel && adjacent/plane!=first/plane)continue;
                float cost=costs[id]+(dx*dz==0?1:1.414214f);
                if (colors[adjacent]!=0 && cost>=costs[adjacent] || !Landing(adjacent) ||
                    Abs(levels[adjacent]-levels[id])>spec.rise) continue;
                var nextPoint=IndoorPoint(adjacent);
                if(!Segment(here,nextPoint))continue;
                links[adjacent]=id;
                costs[adjacent]=cost;
                colors[adjacent]=1;
                var diff=nextPoint-end;
                float estimate=Max(Sqrt(diff.x*diff.x+diff.z*diff.z),Abs(diff.y)*1.55f)/Spacing;
                Push(adjacent,cost+estimate*1.14f);
            }
        }
        return false;
    }

    // Keep the actual clicked height when a table covers the desired point.
    // Searching from the sky would select the top balcony at the same XZ.
    bool InteriorEnd(House house, Vector3 point, out Vector3 end)
    {
        end=point;
        for(int ring=0;ring<=7;ring++)
        for(int j=0;j<Max(1,ring*8);j++)
        {
            float a=j*PI/(4*Max(1,ring));
            var at=point+new Vector3(Sin(a),0,Cos(a))*(ring*Spacing);
            if (!house.site.Inside(at) || !Fit(at,spec.RouteRadius,out float level) || Abs(level-point.y)>.37f)continue;
            end=new Vector3(at.x,level,at.z);
            return true;
        }
        return false;
    }

    bool AimRoad(Vector3 road)
    {
        var from=Position;
        if(sheet.Room(from)?.house is { } start)
        {
            if(!InsideRoute(start,from,start.Aim(0)))return false;
            from=start.Aim(0);
        }
        if(Leg(from,road)) { Destination=road; return true; }
        Cancel();
        return false;
    }

    bool GuideTo(Vector3 point, House start, House finish)
    {
        if (finish!=null && !InteriorEnd(finish,point,out point)) return false;
        var from=Position;
        if(start!=null && start!=finish)
        {
            var foyer=start.Aim(0);
            if (!InsideRoute(start,from,foyer))return false;
            from=foyer;
        }
        if (start!=finish || start==null)
        {
            var goal=finish?.Aim(0) ?? point;
            if(!Nearest(goal,out var outside) || !Leg(from,outside))return false;
            from=outside;
        }
        if(finish!=null && !InsideRoute(finish,from,point))return false;
        Destination=finish==null?from:point;
        return true;
    }

    internal Vector3 Heading => Moving ? Vector3.ProjectOnPlane(steps.Peek()-Position,Vector3.up) : Vector3.zero;
}
