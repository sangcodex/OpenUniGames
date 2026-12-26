using System.Collections.Generic;
using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;
using Use=PaperVolume.Use;

/// <summary>Reads authored BoxCollider dimensions once. The spatial index is shared by the controller and route search.</summary>
public sealed class Footprints
{
    const float Cell=3.8f;
    const float Radius=.211f;
    const float Step=.266f;
    readonly Dictionary<Vector2Int,List<Footing>> sectors=new();

    readonly struct Footing
    {
        public readonly Use use;
        readonly BoxCollider collider;
        readonly Vector3 centre,across,along;
        readonly float x,z;
        readonly float baseY,top,rise;
        public readonly Vector2Int low,high;
        public Footing(PaperVolume volume, float padding)
        {
            use=volume.purpose;
            collider=volume.GetComponent<BoxCollider>();
            var t=volume.transform;
            across=t.right;
            along=t.forward;
            centre=t.TransformPoint(collider.center);
            var half=Vector3.Scale(t.lossyScale,collider.size)*.5f;
            x=Abs(half.x);
            z=Abs(half.z);
            baseY=centre.y-Abs(half.y);
            top=centre.y+Abs(half.y);
            rise=volume.rise*t.lossyScale.y;
            float dx=Abs(across.x)*x+Abs(along.x)*z+padding;
            float dz=Abs(across.z)*x+Abs(along.z)*z+padding;
            low=Sector(centre.x-dx,centre.z-dz);
            high=Sector(centre.x+dx,centre.z+dz);
        }
        public bool Floor=>use is Use.Threshold or Use.Deck or Use.Ramp;
        public bool Enabled=>collider && collider.enabled && collider.gameObject.activeInHierarchy;
        public string Name=>(collider.GetComponentInParent<PaperModel>()?.document ?? collider.name)+"/"+use+" at "+centre;
        public Vector3 Separation(Vector3 point)
        {
            Vector3 offset=point-centre;
            float dx=Vector3.Dot(offset,across), dz=Vector3.Dot(offset,along);
            return across*(dx-Clamp(dx,-x,x))+along*(dz-Clamp(dz,-z,z));
        }
        public bool Cross(Vector3 point,float r,out float f)
        {
            var offset=point-centre;
            float lx=Abs(Vector3.Dot(offset,across))-x;
            float lz=Vector3.Dot(offset,along);
            f=Clamp01((lz+z)/(2*z));
            float excess=Abs(lz)-z;
            if(lx>r||excess>r)return false;
            if(lx<=0||excess<=0)return true;
            return lx*lx+excess*excess<=r*r;
        }
        public float Level(float f)=>use==Use.Ramp?baseY+rise*f:top;
        public bool Overlap(float feet,float h)=>feet<top-.047f&&feet+h>baseY+.045f;

        public bool Bench(Vector3 at, ref float nearest, ref Vector3 point, ref float yaw)
        {
            // Only the shared slatted bench from fixtures.py. Some volumes
            // tagged Bench enclose an entire shelter or a bicycle rack.
            if(use!=Use.Bench||x<1f||x>1.07f||z<.28f||z>.34f||top-baseY<.9f||!Enabled)return false;
            var local=at-centre;
            if(Abs(at.y-baseY)>.27f||Vector3.Dot(local,along)>0)return false;
            var seat=centre+across*Clamp(Vector3.Dot(local,across),-.44f,.44f)-along*.095f;
            // Avenue collision boxes begin 24 mm below the authored prop.
            seat.y=baseY+.588f+(Abs(x-1.051f)<.001f?.024f:0f);
            var gap=seat-at;
            gap.y=0;
            if(gap.sqrMagnitude>=nearest)return false;
            nearest=gap.sqrMagnitude;
            point=seat;
            yaw=Atan2(along.x,along.z)*Rad2Deg;
            return true;
        }
    }

    static Vector2Int Sector(float x,float z)=>new(FloorToInt(x/Cell),FloorToInt(z/Cell));

    readonly float padding;

    public Footprints(float bodyRadius = Radius)
        : this(bodyRadius,Object.FindObjectsByType<PaperVolume>()) { }

    internal Footprints(float bodyRadius, IEnumerable<PaperVolume> shapes)
    {
        padding=Max(Radius,bodyRadius);
        foreach(var volume in shapes) Register(volume);
    }

    internal void Register(PaperVolume volume)
    {
        var shape=new Footing(volume,padding);
        for(int z=shape.low.y;z<=shape.high.y;z++)for(int x=shape.low.x;x<=shape.high.x;x++)
        {
            var sector=new Vector2Int(x,z);
            if(!sectors.TryGetValue(sector,out var shapes))
            {
                shapes=new List<Footing>();
                sectors.Add(sector,shapes);
            }
            shapes.Add(shape);
        }
    }

    // Return only the two nearest distinct faces. A long wall may occur in
    // several cells, so do not count repeated hits as the other side of a lane.
    internal void Clearance(Vector3 at,float reach,out Vector3 first,out Vector3 second)
    {
        first=second=Vector3.zero;
        var lo=Sector(at.x-reach,at.z-reach);
        var hi=Sector(at.x+reach,at.z+reach);
        float a=reach*reach,b=a;
        for(int z=lo.y;z<=hi.y;z++)for(int x=lo.x;x<=hi.x;x++)
        {
            if(!sectors.TryGetValue(new Vector2Int(x,z),out var shapes))continue;
            foreach(var shape in shapes)
            {
                if(shape.Floor||shape.use is Use.Water or Use.Crease||!shape.Overlap(at.y+.18f,1.38f))continue;
                var n=shape.Separation(at);
                float d=n.sqrMagnitude;
                if(d<.000001f||d>=b||!shape.Enabled)continue;
                bool parallel=Vector3.Dot(first,n)>.98f*Sqrt(a*d);
                if(d<a)
                {
                    if(!parallel){second=first;b=a;}
                    first=n;
                    a=d;
                }
                else if(!parallel){second=n;b=d;}
            }
        }
    }

    // The shafts, sleeves and loose paper move independently of the foot.
    // Use the same authored solids, including each table's actual height.
    internal bool Touches(Vector3 point, float radius)
    {
        if (!sectors.TryGetValue(Sector(point.x,point.z),out var shapes)) return false;
        foreach (var shape in shapes)
            if (!shape.Floor && shape.use is not (Use.Water or Use.Crease) &&
                shape.Overlap(point.y-radius-.047f, 2*radius+.092f) &&
                shape.Cross(point,radius,out _) && shape.Enabled) return true;
        return false;
    }

    internal Vector3 ShoulderSpace(Vector3 point, float radius, float height)
    {
        float reach=Max(0,radius-padding);
        var lo=Sector(point.x-reach,point.z-reach);
        var hi=Sector(point.x+reach,point.z+reach);
        var shift=Vector3.zero;
        for (int z=lo.y;z<=hi.y;z++) for (int x=lo.x;x<=hi.x;x++)
        {
            if (!sectors.TryGetValue(new Vector2Int(x,z),out var shapes)) continue;
            foreach (var shape in shapes)
            {
                if (shape.Floor || shape.use is Use.Water or Use.Crease ||
                    !shape.Overlap(point.y-height-.047f,2*height+.092f)) continue;
                var normal=shape.Separation(point+shift);
                float d=normal.sqrMagnitude;
                if (d<.000001f || d>=radius*radius || !shape.Enabled) continue;
                shift+=normal*(radius/Sqrt(d)-1);
            }
        }
        return shift;
    }

    // Query a sole or a swinging tassel, without trying to fit a whole
    // person at that point. The upper limit keeps the road under a bridge.
    internal float Support(Vector3 point, float ground, float limit, float radius)
    {
        if (!sectors.TryGetValue(Sector(point.x,point.z),out var shapes)) return ground;
        foreach (var shape in shapes)
        {
            if (!shape.Floor || !shape.Cross(point,radius,out float t) || !shape.Enabled) continue;
            float y=shape.Level(t);
            if (y<=limit) ground=Max(ground,y);
        }
        return ground;
    }

    internal bool ClearPontoon(Vector3 foot,float surface)
    {
        if (!sectors.TryGetValue(Sector(foot.x,foot.z),out var shapes)) return true;
        foreach (var shape in shapes)
            if (shape.use==Use.Rail && shape.Overlap(surface,1.51f) &&
                shape.Cross(foot,Radius,out _) && shape.Enabled) return false;
        return true;
    }

    internal bool TryBench(Vector3 at,out Vector3 point,out float yaw)
    {
        point=default;
        yaw=0;
        float nearest=.85f*.85f;
        bool found=false;
        var lo=Sector(at.x-.85f,at.z-.85f);
        var hi=Sector(at.x+.85f,at.z+.85f);
        for(int z=lo.y;z<=hi.y;z++)for(int x=lo.x;x<=hi.x;x++)
        {
            if(!sectors.TryGetValue(new Vector2Int(x,z),out var shapes))continue;
            foreach(var shape in shapes) found|=shape.Bench(at,ref nearest,ref point,ref yaw);
        }
        return found;
    }

    public string Obstacle(Vector3 foot)
    {
        if(sectors.TryGetValue(Sector(foot.x,foot.z),out var shapes))
            foreach(var shape in shapes)
                if(!shape.Floor&&shape.Enabled&&shape.Cross(foot,Radius,out _)&&shape.Overlap(foot.y,1.51f))
                    return shape.Name;
        return "edge or open water";
    }

    public bool Sample(Vector3 at,float lift,bool slim,bool planning,out float y,out bool deck, float bodyRadius = Radius, float ground=.029f)
    {
        y=ground;
        deck=false;
        if(!sectors.TryGetValue(Sector(at.x,at.z),out var shapes))return true;
        bool ramp=false;
        float feet=at.y+lift;
        float maxHeight=feet+Step;
        foreach(var shape in shapes)
        {
            if(!shape.Floor||!shape.Cross(at,.016f,out float t)||!shape.Enabled)continue;
            float surface=shape.Level(t);
            if(surface>maxHeight&&!(shape.use==Use.Threshold&&planning))
            {
                if(surface<feet+1.375f)return false;
                continue;
            }
            ramp|=shape.use==Use.Ramp;
            deck=true;
            y=Max(surface,y);
        }
        float width=slim?.063f:Min(bodyRadius,padding);
        foreach(var shape in shapes)
        {
            if(shape.Floor||shape.use==Use.Pavilion&&ramp)continue;
            if(!shape.Cross(at,width,out float t)||!shape.Enabled)continue;
            if(shape.use==Use.Crease&&!slim)return false;
            if(shape.use is Use.Planter or Use.Seat or Use.Bench or Use.Table)
            {
                float top=shape.Level(t);
                if(!planning&&feet>=top-.043f&&at.y<=top+.751f)
                {
                    y=Max(y,top);
                    continue;
                }
            }
            if(shape.Overlap(y,CampusScale.Read.avatar-.082f))return false;
        }
        return true;
    }
}
