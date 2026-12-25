using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Coordinates are the actual Blender cutting plan, in metres, with north along +Z.
[Serializable]
internal sealed class CampusSheet
{
    [Serializable]
    internal sealed class Site
    {
        public string id, title, form, caption, room, note;
        public int zone, floors;
        public float x, z, w, d, angle;
        public float[] front;
        [NonSerialized] internal Quaternion rotation;
        [NonSerialized] internal Vector3 signTop;
        [NonSerialized] internal float plinth, approach;
        [NonSerialized] internal CampusDirectory.Building directory;
        [NonSerialized] internal ScutGuide.House house;
        internal bool Open => !string.IsNullOrEmpty(room);
        internal bool Collectible => !string.IsNullOrEmpty(note);
        internal Vector3 Centre => new(x, plinth, z);
        internal Vector3 Door => new(front[0], approach, front[1]);
        // Aim inside the free strip between the door leaves and the first furnishing.
        internal Vector3 Foyer => Centre + rotation * (Vector3.back * Max(.1f, d*.5f - 1.84f));
        internal string Label => string.IsNullOrEmpty(caption) ? title : caption;
        internal Vector3 Local(Vector3 at) => Quaternion.Inverse(rotation) * (at - Centre);
        internal bool Inside(Vector3 at, float pad = 0)
        {
            float roof=house?.Roof ?? directory?.ceiling ?? 2.5f;
            if (!Open || at.y > plinth+roof) return false;
            var p = Local(at);
            if (directory==null) return Abs(p.x)<w*.5f+pad && Abs(p.z)<d*.5f+pad;
            int i=directory.Index(at.y);
            return Abs(p.x)<directory.HalfWidth(i)+pad && Abs(p.z)<directory.HalfDepth(i)+pad;
        }
    }

    [Serializable] internal sealed class Road { public string kind; public float width; public float[] line; }
    // Each crease joins corresponding corners of two chamfered rectangles.
    // The diagonal moves in both axes, so its inset is half the sum.
    [Serializable] internal sealed class Terrace
    {
        public float x, z, w, d, corner, run, height;
        internal float Lift(Vector3 at)
        {
            float dx=w*.5f-Abs(at.x-x), dz=d*.5f-Abs(at.z-z);
            float inset=Min(Min(dx,dz),(dx+dz-corner)*.5f);
            return height*Clamp01(inset/run);
        }
    }
    [Serializable] internal sealed class Crossing { public float x, z, width, depth, angle; }
    [Serializable] internal sealed class Water
    {
        public string id;
        public bool navigable;
        public float[] bank;
        [NonSerialized] internal Outline shore;
    }

    internal sealed class Outline
    {
        readonly Vector2[] points;
        internal IReadOnlyList<Vector2> Corners => points;
        readonly Rect rect;
        internal Bounds Bounds { get; }

        internal Outline(float[] coords)
        {
            if (coords == null || coords.Length < 6 || coords.Length % 2 != 0 ||
                !Array.TrueForAll(coords, float.IsFinite))
                throw new FormatException("Invalid cut line");
            points = new Vector2[coords.Length / 2];
            var b = new Bounds(new Vector3(coords[0],0,coords[1]), Vector3.zero);
            for (int i = 0; i < points.Length; i++)
            {
                var p = new Vector2(coords[2*i], coords[2*i+1]);
                points[i] = p;
                b.Encapsulate(new Vector3(p.x,0,p.y));
            }
            Bounds = b;
            rect = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
        }

        // Positive inset removes a strip from the usable sheet. Negative inset
        // includes the shore lip. Corners use a circular foot instead of a box.
        internal bool Contains(Vector3 at, float inset = 0)
        {
            float x = at.x, y = at.z, gap = Min(0,inset);
            if (x < rect.xMin+gap || x > rect.xMax-gap || y < rect.yMin+gap || y > rect.yMax-gap)
                return false;
            bool inside = false;
            var p = new Vector2(x,y);
            var a = points[^1];
            foreach (var b in points)
            {
                if ((a.y>y) != (b.y>y) && x < (b.x-a.x)*(y-a.y)/(b.y-a.y)+a.x)
                    inside = !inside;
                if (inset != 0)
                {
                    var step = b-a;
                    float length = step.sqrMagnitude;
                    var d = p-a;
                    if (length > 0) d -= step*Clamp01(Vector2.Dot(d,step)/length);
                    if (d.sqrMagnitude < inset*inset) return inset < 0;
                }
                a = b;
            }
            return inside;
        }
    }

    public int edition;
    public bool storeys;
    public string name, title;
    public string[] regions;
    public float[] entry, edge, relief, overpass;
    public Site[] sites;
    public Road[] roads;
    public Terrace[] terraces;
    public Water[] waters;
    public Crossing[] crossings;
    [NonSerialized] internal Outline border;
    [NonSerialized] internal int total;
    public bool hasDirectory;
    public string boatHint;
    [NonSerialized] internal CampusDirectory directory;
    [NonSerialized] internal ScutGuide guide;
    [NonSerialized] internal Site bridge;
    internal Texture2D Ink {get;private set;}
    internal Texture2D Seals {get;private set;}
    internal void BindPrints(Texture2D ink,Texture2D seals)
    {
        if (!ink || !seals || ink.name!=name+"Ink" || seals.name!=name+"Seals")
            throw new FormatException("Missing illustrated plates for "+name);
        Ink=ink;
        Seals=seals;
    }
    internal Vector3 Start => new(entry[0],.029f,entry[1]);
    internal bool Old => name == CampusDoor.Jiaogong;

    internal static CampusSheet Read(string scene)
    {
        var sheet = JsonUtility.FromJson<CampusSheet>(Resources.Load<TextAsset>(scene+"Plan").text);
        if (sheet == null || sheet.name != scene || sheet.edition <= 0 ||
            sheet.regions?.Length != 3 || sheet.entry?.Length != 3 ||
            !(sheet.sites?.Length > 0) ||
            sheet.waters == null || sheet.waters.Length == 0 && scene != CampusDoor.GdutDongfeng ||
            !(sheet.roads?.Length > 0) || sheet.relief is { Length: not (0 or 6) } ||
            scene == CampusDoor.Tonglu && sheet.relief?.Length != 6)
            throw new FormatException("Incomplete campus plan for "+scene);
        sheet.border = new Outline(sheet.edge);
        if (sheet.terraces is { Length: >0 })
        {
            if (sheet.relief?.Length>0 || !Array.TrueForAll(sheet.terraces, t => t!=null &&
                t.run>0 && t.corner>0 && t.height>0 && Min(t.w,t.d)>2*(t.run+t.corner) &&
                float.IsFinite(t.x+t.z+t.w+t.d+t.height)))
                throw new FormatException("Invalid folded terrain in "+scene);
        }
        var ids = new HashSet<string>();
        foreach (var s in sheet.sites)
        {
            if (string.IsNullOrEmpty(s.id) || !ids.Add(s.id) || string.IsNullOrEmpty(s.title) ||
                s.front?.Length != 2 || !(s.w>0 && s.d>0) || s.zone is < 0 or > 2 ||
                !sheet.border.Contains(s.Door))
                throw new FormatException("Invalid site "+s.id);
            s.rotation = Quaternion.Euler(0,s.angle,0);
            if (sheet.terraces is { Length: >0 })
            {
                s.plinth=sheet.Elevation(s.Centre)-Ground;
                s.approach=sheet.Elevation(s.Door)-Ground;
            }
            if (s.Collectible) sheet.total++;
            if (s.form=="bridge")
            {
                if (sheet.bridge!=null) throw new FormatException("Duplicate footbridge in "+scene);
                sheet.bridge = s;
            }
        }
        foreach (var w in sheet.waters) w.shore = new Outline(w.bank);
        if (!sheet.ValidBridge() || !sheet.border.Contains(sheet.Start))
            throw new FormatException("Missing crossing or entrance in "+scene);
        sheet.directory=CampusDirectory.Read(sheet);
        sheet.guide=ScutGuide.Read(sheet);
        return sheet;
    }

    bool ValidBridge()
    {
        bool turns=name==CampusDoor.GdutDongfeng;
        if (bridge==null) return !Old && !turns;
        if (overpass?.Length!=3 || !Array.TrueForAll(overpass,float.IsFinite)) return false;
        // A straight approach shares the footprint with its ramps. At Dongfeng
        // the stairs turn at both ends, leaving the full length for the deck.
        float half=overpass[0], rise=overpass[1], thickness=overpass[2];
        return half>0 && rise>2 && thickness>.05f && thickness<rise &&
            (turns ? half==bridge.w*.5f : half<bridge.w*.5f);
    }

    internal float DeckTop => bridge==null ? 0 : Elevation(bridge.Centre)+overpass[1];

    internal bool UnderDeck(Vector3 p)
    {
        if (bridge==null || p.y>DeckTop-overpass[2]) return false;
        var d=bridge.Local(p);
        return Abs(d.x)<overpass[0] && Abs(d.z)<=bridge.d*.5f+.02f;
    }

    // Mesh cuts and floor triggers share the same deck thickness. A ray
    // from below can hit the soffit even if it misses both steel railings.
    internal bool DeckHit(Ray ray,float margin,out float distance)
    {
        distance=0;
        if (bridge==null) return false;
        var q=Quaternion.Inverse(bridge.rotation);
        var local=new Ray(bridge.Local(ray.origin),q*ray.direction);
        var span=new Vector3(2*overpass[0],overpass[2],bridge.d);
        var board=new Bounds(Vector3.up*(DeckTop-.5f*overpass[2]),span+Vector3.one*(margin*2));
        return board.IntersectRay(local,out distance);
    }

    const float Ground=.029f;

    internal float Elevation(Vector3 at)
    {
        if (terraces is { Length: >0 })
        {
            float y=Ground;
            foreach (var t in terraces) y+=t.Lift(at);
            return y;
        }
        if (relief == null || relief.Length == 0) return Ground;
        float distance = Min(-at.x-relief[0], -at.z-relief[1]);
        return Ground + (Clamp(distance,0,relief[2]) +
            Clamp(distance-relief[3],0,relief[4]-relief[3])) * relief[5];
    }

    internal bool Wet(Vector3 at, float margin, bool boat = false)
    {
        foreach (var w in waters)
            if ((!boat || w.navigable) && w.shore.Contains(at,margin)) return true;
        return false;
    }

    internal Site Room(Vector3 at, float margin = 0)
    {
        foreach (var site in sites) if (site.Inside(at, margin)) return site;
        return null;
    }
}
