using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Site = CampusSheet.Site;

// Local coordinates in the two cutting plans. The height of a printed floor
// is independent of the number of private storeys shown on its facade.
[Serializable]
internal sealed class CampusDirectory
{
    [Serializable]
    internal sealed class Label
    {
        public string site, text, ink;
        public float x, y, z, width, height, yaw;
        public int level;
        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(ink) ||
                !(width>0 && height>0) || !float.IsFinite(x+y+z+yaw+width+height))
                throw new FormatException("Invalid campus lettering on "+site);
        }
    }

    [Serializable]
    internal sealed class Building
    {
        public string site;
        public float[] heights;
        public string[] titles;
        public float stairX, startZ, endZ, lane, ceiling, growX, growZ;
        public Label[] labels;
        [NonSerialized] internal Site owner;
        [NonSerialized] internal float radius;
        internal int Count => heights.Length;
        internal int Index(float y)
        {
            y-=owner.plinth;
            for (int i=Count-1;i>0;--i)
                if (y>=(heights[i]+heights[i-1])*.5f) return i;
            return 0;
        }
        internal bool OnStairs(float y) => Count>1 && Abs(y-owner.plinth-heights[Index(y)])>.13f;
        internal float HalfWidth(int i) => owner.w*.5f+Max(0,i-1)*growX;
        internal float HalfDepth(int i) => owner.d*.5f+Max(0,i-1)*growZ;
        internal Vector3 At(int i, float x, float z) => owner.Centre+owner.rotation*new Vector3(x,heights[i],z);
        internal Vector3 Hall(int i) => At(i,0,-owner.d*.5f+1.84f);
        internal Vector3 Mouth(int i, bool up) => At(i,stairX+(up?-.5f:.5f)*lane,startZ-.75f);
        internal Vector3 Landing(int lower, bool left) => At(lower,stairX+(left?-.5f:.5f)*lane,endZ+.77f)
            +Vector3.up*((heights[lower+1]-heights[lower])*.5f);
        internal bool InBounds(Vector3 p) => Abs(p.x-owner.x)<radius && Abs(p.z-owner.z)<radius;
        internal void Bind(Site target)
        {
            if (target==null || !target.Open || target.directory!=null || !(heights?.Length>0) ||
                titles?.Length!=Count || Count>target.floors || labels==null || !(ceiling>heights[^1]+2.3f) ||
                !float.IsFinite(stairX+lane+startZ+endZ+growX+growZ+ceiling) || growX<0 || growZ<0 ||
                Count>1 && (!(lane>1 && endZ>startZ+1 && startZ>-target.d*.5f+1.6f && endZ<target.d*.5f-1.4f) ||
                Abs(stairX)+lane>target.w*.5f)) throw new FormatException("Invalid floor plan "+site);
            for (int i=0;i<Count;i++)
                if (!float.IsFinite(heights[i]) || string.IsNullOrWhiteSpace(titles[i]) ||
                    (i==0 ? Abs(heights[i])>.24f : heights[i]-heights[i-1]<2.45f))
                    throw new FormatException("Invalid storey "+site+" / "+i);
            foreach (var label in labels)
            {
                label.Validate();
                if ((uint)label.level>=Count) throw new FormatException("Invalid sign floor "+site);
            }
            owner=target;
            target.directory=this;
            radius=new Vector2(HalfWidth(Count-1),HalfDepth(Count-1)).magnitude+.2f;
        }
    }

    [Serializable]
    internal sealed class Activity
    {
        public string id, poster, heading, title, destination, hint, ending;
        public int floor;
        public float x, z, yaw, goalX, goalZ;
        [NonSerialized] internal Site source;
        [NonSerialized] internal Building building;
        internal Vector3 Board => new(x,0,z);
        internal Vector3 Approach(bool reverse=false) => Board+Quaternion.Euler(0,yaw,0)*Vector3.back*(reverse?-1.2f:1.2f);
        internal Vector3 Goal => building.At(floor-1,goalX,goalZ);
        internal bool AtGoal(Vector3 foot) => building.owner.Inside(foot) && Abs(foot.y-Goal.y)<.15f &&
            (foot-Goal).sqrMagnitude<1.65f*1.65f;
    }

    [Serializable] internal sealed class Streets { public Label[] labels; public Activity[] events; }
    public Building[] buildings;
    [NonSerialized] internal Streets streets;
    internal bool UnderFloor(Vector3 at)
    {
        at.y=0; // An uncached lattice point carries NaN until it is sampled.
        foreach (var b in buildings)
        {
            if (b.Count<2 || !b.InBounds(at)) continue;
            var p=b.owner.Local(at);
            if (Abs(p.x)<=b.HalfWidth(b.Count-1)+.05f && Abs(p.z)<=b.HalfDepth(b.Count-1)+.05f) return true;
        }
        return false;
    }

    internal static CampusDirectory Read(CampusSheet sheet)
    {
        if (!sheet.hasDirectory) return null;
        T ReadFile<T>(string suffix) where T:class
        {
            var file=Resources.Load<TextAsset>(sheet.name+suffix);
            return (file?JsonUtility.FromJson<T>(file.text):null) ?? throw new FormatException("Missing "+sheet.name+suffix);
        }
        Site Find(string id) => Array.Find(sheet.sites,s=>s.id==id);
        var index=ReadFile<CampusDirectory>("Floors");
        index.streets=ReadFile<Streets>("Walks");
        if (index.buildings==null || index.streets.labels==null || index.streets.events==null)
            throw new FormatException("Incomplete floor or walk directory "+sheet.name);
        foreach (var b in index.buildings) b.Bind(Find(b.site));
        foreach (var s in sheet.sites)
            if (s.Open && s.directory==null) throw new FormatException("Missing floor plan "+s.id);
        foreach (var label in index.streets.labels) label.Validate();
        var ids=new HashSet<string>();
        foreach (var a in index.streets.events)
        {
            a.source=Find(a.id);
            a.building=Find(a.destination)?.directory;
            if (a.source==null || a.building==null || !ids.Add(a.id) || a.floor<1 || a.floor>a.building.Count ||
                string.IsNullOrEmpty(a.poster) || string.IsNullOrEmpty(a.hint) || string.IsNullOrEmpty(a.ending) ||
                string.IsNullOrEmpty(a.title) || string.IsNullOrEmpty(a.heading) ||
                !float.IsFinite(a.x+a.z+a.yaw+a.goalX+a.goalZ) || !sheet.border.Contains(a.Board) ||
                !a.building.owner.Inside(a.Goal)) throw new FormatException("Invalid activity "+a.id);
        }
        return index;
    }
}
