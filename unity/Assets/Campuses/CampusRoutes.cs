using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Cache only the static paper underfoot. Each segment, including both ends,
// is walked with the same stride and step height as direct input.
internal sealed partial class CampusTrail
{
    readonly List<(int cell,float score)> fringe = new();
    readonly List<Vector3> chain = new();
    // The outdoor grid persists for the visit. A second, smaller grid can
    // be reused for any upper storey without replacing the ground heights.
    sealed class Grid
    {
        internal Vector3 origin;
        internal int width, depth;
        internal float pitch;
        internal float[] height, distance;
        internal int[] parent;
        internal byte[] state;
        internal CampusDirectory.Building building;
        internal int floor;

        internal void Set(Vector3 min,Vector3 size,float spacing,CampusDirectory.Building b=null,int i=0)
        {
            origin=min;
            pitch=spacing;
            width=CeilToInt(size.x/spacing)+1;
            depth=CeilToInt(size.z/spacing)+1;
            int count=width*depth;
            if (height==null || height.Length<count)
            {
                height=new float[count]; distance=new float[count];
                parent=new int[count]; state=new byte[count];
            }
            System.Array.Fill(height,float.NaN,0,count);
            building=b;
            floor=i;
        }
    }
    readonly Grid street=new(), upper=new();
    Grid grid;
    Vector3 origin => grid.origin;
    int width => grid.width;
    int depth => grid.depth;
    float[] height => grid.height;
    float[] distance => grid.distance;
    int[] parent => grid.parent;
    byte[] state => grid.state;

    void PrepareGrid()
    {
        var area=sheet.border.Bounds;
        street.Set(area.min,area.size,spec.lattice);
        grid=street;
    }

    Vector3 At(int id) => new(origin.x+(id%width)*grid.pitch,height[id],
                              origin.z+(id/width)*grid.pitch);

    bool Valid(int id)
    {
        if (float.IsNaN(height[id]))
        {
            Vector3 p;
            bool ok=grid==street ? Top(At(id),out p,true) : FloorPoint(grid.building,grid.floor,At(id),out p);
            height[id]=ok ? p.y : float.NegativeInfinity;
        }
        return float.IsFinite(height[id]);
    }

    bool Segment(Vector3 a, Vector3 b)
    {
        var d=b-a;
        d.y=0;
        int count=Max(1,CeilToInt(d.magnitude/spec.stride));
        // Interpolate from the same endpoints for long runs and small
        // diagonal steps. Accumulated float error can miss a stair corner.
        float previous=a.y;
        for(int i=1;i<=count;i++)
        {
            var p=Vector3.Lerp(a,b,(float)i/count);
            p.y=previous;
            if (!Fit(p,spec.RouteRadius,out var y) || Abs(previous-y)>spec.rise) return false;
            previous=y;
        }
        return Abs(previous-b.y)<=spec.rise;
    }

    int Hub(Vector3 p, bool entering)
    {
        int col=RoundToInt((p.x-origin.x)/grid.pitch);
        int row=RoundToInt((p.z-origin.z)/grid.pitch);
        float best=float.PositiveInfinity;
        int anchor=-1;
        // At street level project to either exposed lip of the underpass.
        // The regular top grid also contains the full length of the upper walk.
        int dx=grid==street?2:4, dz=dx;
        if (sheet.UnderDeck(p))
        {
            var across=sheet.bridge.rotation*Vector3.forward;
            float span=sheet.bridge.d/grid.pitch;
            dx+=CeilToInt(Abs(across.x)*span);
            dz+=CeilToInt(Abs(across.z)*span);
        }
        for (int x=Max(0,col-dx);x<=Min(width-1,col+dx);x++)
        for (int z=Max(0,row-dz);z<=Min(depth-1,row+dz);z++)
        {
            int id=x+z*width;
            if (!Valid(id)) continue;
            Vector3 cell=At(id);
            float d=(p-cell).sqrMagnitude;
            if (d>=best || !(entering?Segment(p,cell):Segment(cell,p))) continue;
            anchor=id;
            best=d;
        }
        return anchor;
    }

    void Push(int id,float value)
    {
        int i=fringe.Count;
        fringe.Add(default);
        while(i>0)
        {
            int root=(i-1)/2;
            if (fringe[root].score<=value) break;
            fringe[i]=fringe[root];
            i=root;
        }
        fringe[i]=(id,value);
    }

    int Pop()
    {
        int id=fringe[0].cell;
        int count=fringe.Count-1;
        var tail=fringe[count];
        fringe.RemoveAt(count);
        if (count==0) return id;
        int i=0;
        while(i*2+1<count)
        {
            int child=i*2+1;
            if (child+1<count && fringe[child+1].score<fringe[child].score) child++;
            if (fringe[child].score>=tail.score) break;
            fringe[i]=fringe[child];
            i=child;
        }
        fringe[i]=tail;
        return id;
    }

    bool Search(int start, int end)
    {
        if (start<0 || end<0) return false;
        fringe.Clear();
        System.Array.Clear(state,0,state.Length);
        Push(start,0);
        parent[start]=-1;
        distance[start]=0;
        while (fringe.Count!=0)
        {
            int id=Pop();
            if (id==end) return true;
            if (state[id]==2) continue;
            state[id]=2;
            int x0=id%width,z0=id/width;
            for (int dz=-1;dz<=1;dz++)
            for (int dx=-1;dx<=1;dx++)
            {
                if (x0+dx<0 || x0+dx>=width || z0+dz<0 || z0+dz>=depth) continue;
                int k=id+dx+dz*width;
                if (state[k]==2) continue;
                float cost=distance[id]+(dx*dz==0 ? 1 : 1.414214f);
                if (state[k]!=0 && cost>=distance[k] || !Valid(k) ||
                    Abs(height[k]-height[id])>spec.rise) continue;
                // In a rotated aisle both adjacent grid points can sit under
                // chair legs. Test the whole swept diagonal on the actual paper.
                if (!Segment(At(id),At(k))) continue;
                int ax=Abs(k%width-end%width),az=Abs(k/width-end/width);
                float estimate=Max(ax,az)+.414214f*Min(ax,az);
                parent[k]=id;
                distance[k]=cost;
                state[k]=1;
                Push(k,cost+estimate*(sheet.guide==null?1:1.23f));
            }
        }
        return false;
    }

    public bool Aim(Vector3 point)
    {
        Cancel();
        if (sheet.guide!=null)
        {
            if (GuideTo(point,sheet.Room(Position)?.house,sheet.Room(point)?.house)) return true;
            Cancel();
            return false;
        }
        return Nearest(point,out var end) && Route(end);
    }

    bool Leg(Vector3 from,Vector3 end,CampusDirectory.Building building=null,int floor=0)
    {
        if (Segment(from,end))
        {
            steps.Enqueue(end);
            return true;
        }
        grid=street;
        if (floor>0)
        {
            if (building!=upper.building || floor!=upper.floor)
            {
                var extent=new Vector3(building.radius,0,building.radius);
                upper.Set(building.owner.Centre-extent,extent*2,spec.lattice*.6f,building,floor);
            }
            grid=upper;
        }
        int first=Hub(from,true), last=Hub(end,false);
        if (!Search(first,last)) return false;
        chain.Clear();
        chain.Add(end);
        for(int k=last;k!=-1;k=parent[k]) chain.Add(At(k));
        return Smooth(from);
    }

    bool Smooth(Vector3 start,List<Vector3> output=null)
    {
        for (int i=chain.Count-1;i>=0;)
        {
            int stop=Max(0,i-28);
            while (stop<i && !Segment(start,chain[stop])) stop++;
            if (stop==i && !Segment(start,chain[i]))
            {
                if (output==null) Cancel();
                return false;
            }
            start=chain[stop];
            if (output==null) steps.Enqueue(start);
            else output.Add(start);
            i=stop-1;
        }
        return true;
    }
}
