using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Site=CampusSheet.Site;

// The Blender cut writes the floor heights, openings and viewpoints together.
// A storey is a real, continuous deck. No portals or hidden copies of the room.
[Serializable]
internal sealed class ScutGuide
{
    [Serializable] internal sealed class House
    {
        public string id;
        public string[] names;
        [Serializable] internal sealed class Plan { public float[] rects; }
        public Plan[] layout;
        public float[] heights, aims;
        public float x,z,angle,half,run,landing;
        public bool terrace;
        [NonSerialized] internal Site site;
        [NonSerialized] Quaternion flight, inverse;
        internal int Count => heights.Length;
        internal float Roof => heights[^1]+(terrace?2.5f:site.room=="basket"?4.12f:heights[^1]-heights[^2]);
        internal void Bind(Site s)
        {
            site=s;
            if (s==null || !s.Open || heights==null || names?.Length!=Count || Count<2 || Count!=s.floors+(terrace?1:0) ||
                layout?.Length!=Count || aims?.Length!=2*Count || half<1 || run<2 || landing<1 || !float.IsFinite(x+z+angle+half+run+landing))
                throw new FormatException("Invalid floor plan for "+id);
            for (int i=0;i<Count;i++)
                if (layout[i]?.rects==null || layout[i].rects.Length%5!=0 || !Array.TrueForAll(layout[i].rects,float.IsFinite) ||
                    string.IsNullOrEmpty(names[i]) || !float.IsFinite(heights[i]+aims[2*i]+aims[2*i+1]) ||
                    (i>0 && heights[i]-heights[i-1]<2.35f)) throw new FormatException("Invalid stair in "+id);
            flight=Quaternion.Euler(0,angle,0);
            inverse=Quaternion.Inverse(flight);
        }
        internal bool InBounds(Vector3 point)
        {
            float radius=(site.w+site.d)*.5f+.1f;
            return Abs(point.x-site.x)<radius && Abs(point.z-site.z)<radius;
        }
        internal Vector3 World(float u,float y,float v) => site.Centre+site.rotation*new Vector3(u,y,v);
        internal Vector3 Aim(int floor) => World(aims[2*floor],heights[floor],aims[2*floor+1]);
        internal Vector3 OnFlight(float u,float y,float v) => site.Centre+site.rotation*(new Vector3(x,0,z)+flight*new Vector3(u,y,v));
        internal int Floor(Vector3 p)
        {
            float y=p.y-site.plinth;
            for(int i=1;i<Count;i++) if (y<.5f*(heights[i-1]+heights[i])) return i-1;
            return Count-1;
        }
        internal Vector3 Shaft(Vector3 local)=>inverse*(local-new Vector3(x,0,z));
        internal bool InsideShaft(Vector3 q)=>Abs(q.x)<half && q.z>=0 && q.z<=run+landing;
        internal bool OnStair(Vector3 p)=>InsideShaft(Shaft(site.Local(p)));
        // Within the well, layer i means the flight from i to i+1, including
        // the half landing. Outside it, layer i means the horizontal floor.
        internal float Height(Vector3 shaft,int layer)
        {
            if(!InsideShaft(shaft))return heights[layer];
            if(layer>=Count-1)return float.NegativeInfinity;
            float fraction=.5f*Clamp01(shaft.z/run);
            return Lerp(heights[layer],heights[layer+1],shaft.x<=0?fraction:1-fraction);
        }
        internal float Ceiling(Vector3 at)
        {
            if (OnStair(at)) return at.y+2.58f;
            int i=Floor(at);
            if(terrace && i==Count-1)return at.y+8;
            return site.plinth+(i==Count-1?Roof:heights[i+1])-.37f;
        }
    }

    [Serializable] internal sealed class Print
    {
        public string part, text, ink;
        public float x,y,z,size,yaw;
    }
    [Serializable] internal sealed class Stop
    {
        public string key, site, part, title, hint, body, action, destination, heading, ticket;
        public string[] options;
        public int answer;
        public int level, floor;
        public float x,z,yaw,goalX,goalZ,lift;
        [NonSerialized] internal Site place;
        [NonSerialized] internal House building;
        internal Vector3 Board => new(x,0,z);
        internal Vector3 Approach(bool reverse=false) => Board+Quaternion.Euler(0,yaw,0)*Vector3.back*(reverse?-1.2f:1.2f);
        internal Vector3 Goal => building.World(goalX,building.heights[floor-1]+lift,goalZ);
        internal bool AtGoal(Vector3 foot) => building.site.Inside(foot) && Abs(foot.y-Goal.y)<.15f &&
            (foot-Goal).sqrMagnitude<1.65f*1.65f;

    }
    public House[] houses;
    public Print[] prints;
    public Stop[] stops;
    [NonSerialized] internal Print[] street;

    internal bool UnderFloor(Vector3 at)
    {
        at.y=0; // Street cells contain NaN until sampled.
        foreach (var h in houses)
            if (h.InBounds(at) && h.site.Inside(at,.05f)) return true;
        return false;
    }

    internal static ScutGuide Read(CampusSheet sheet)
    {
        if (!sheet.storeys) return null;
        ScutGuide Load(string suffix)
        {
            var text=Resources.Load<TextAsset>(sheet.name+suffix);
            if (!text)throw new FormatException("Missing campus guide "+sheet.name+suffix);
            return JsonUtility.FromJson<ScutGuide>(text.text);
        }
        var guide=Load("Floors");
        var streets=Load("Streets");
        guide.street=streets.prints;
        var visited=new HashSet<string>();
        foreach (var h in guide.houses)
        {
            if(!visited.Add(h.id)) throw new FormatException("Duplicate room "+h.id);
            h.Bind(Array.Find(sheet.sites,s=>s.id==h.id));
            h.site.house=h;
        }
        if (Array.Exists(sheet.sites,s=>s.Open && s.house==null)) throw new FormatException("Missing stair plan "+sheet.name);
        if (streets.stops==null || guide.stops==null || guide.stops.Length!=streets.stops.Length ||
            guide.stops.Length is <1 or >8) throw new FormatException("Missing campus activity");
        visited.Clear();
        foreach(var n in streets.stops)
        {
            n.place=Array.Find(sheet.sites,s=>s.id==n.site);
            var ticket=Array.Find(guide.stops,s=>s.key==n.key);
            if (n.place==null || string.IsNullOrEmpty(n.key) || !visited.Add(n.key) || ticket==null ||
                n.destination!=ticket.site || n.floor!=ticket.level || string.IsNullOrEmpty(ticket.action) ||
                ticket.options?.Length!=2 || (uint)ticket.answer>1 || !sheet.border.Contains(new Vector3(n.x,0,n.z)))
                throw new FormatException("Check activity "+n.key);
            n.goalX=ticket.x; n.goalZ=ticket.z; n.lift=ticket.lift; n.ticket=ticket.part;
            n.building=Array.Find(guide.houses,h=>h.id==n.destination);
            if (n.building==null || n.floor<1 || n.floor>n.building.Count || !float.IsFinite(n.x+n.z+n.yaw+n.goalX+n.goalZ+n.lift) ||
                Abs(n.lift)>.3f || !n.building.site.Inside(n.Goal) || string.IsNullOrWhiteSpace(n.title) ||
                string.IsNullOrWhiteSpace(n.hint) || string.IsNullOrWhiteSpace(n.body))
                throw new FormatException("Invalid activity "+n.key);
            n.options=ticket.options; n.answer=ticket.answer; n.action=ticket.action;
        }
        guide.stops=streets.stops;
        return guide;
    }
}
