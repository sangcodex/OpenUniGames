using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

[Serializable]
internal sealed class CampusWalk
{
    public float radius, stride, lattice, rise, reach, record, front, sky, lamp;
    public int history;
    public float[] normal, near, far, inside, sun;

    // Leave a chord's worth of clearance for path smoothing. The real foot
    // still uses radius, even when a frame ends partway through a stride.
    internal float RouteRadius => radius + stride*stride/(3*radius);

    internal static CampusWalk Read()
    {
        var t = JsonUtility.FromJson<CampusWalk>(Resources.Load<TextAsset>("CampusWalk").text);
        bool Lens(float[] f) => f?.Length == 3 && Array.TrueForAll(f, n=>float.IsFinite(n) && n>0);
        if (t==null || !Lens(t.normal) || !Lens(t.near) || !Lens(t.far) || !Lens(t.inside) ||
            t.sun?.Length!=3 || !(t.front>0 && t.radius>=t.front && t.stride>0 && t.stride<t.radius &&
            t.lattice>t.stride && t.rise>0 && t.reach>t.radius && t.record>0 &&
            t.lamp>0 && t.history>0 && t.sky>100))
            throw new FormatException("Invalid walking or camera dimensions");
        return t;
    }
}

internal interface ITravelTrail
{
    Vector3 Position { get; }
    float Side { get; }
    bool Sample(Vector3 at, out float level);
    void Cancel();
    void Land(Vector3 foot);
    bool Aim(Vector3 point);
}

internal sealed partial class CampusTrail : ITravelTrail
{
    readonly Footprints floors;
    readonly CampusSheet sheet;
    readonly CampusWalk spec;
    readonly Queue<Vector3> steps = new();
    internal bool Moving => steps.Count != 0;
    internal Vector3 Destination { get; private set; }
    public Vector3 Position { get; private set; }
    public float Side => 0;

    internal CampusTrail(CampusSheet sheet, CampusWalk spec, Footprints floors, Vector3 start)
    {
        this.floors = floors;
        this.sheet = sheet;
        this.spec = spec;
        PrepareGrid();
        if (!Sample(start,out var height))
        {
            if (!Nearest(start, out start)) start = sheet.Start;
            if (!Sample(start,out height)) throw new InvalidOperationException("Missing campus foothold");
        }
        start.y = height;
        Position = start;
    }

    // Test the real level first. The road underneath the overpass remains a
    // different walking surface from the deck at the same horizontal point.
    public bool Sample(Vector3 at, out float level) => Fit(at,spec.radius,out level);

    bool Fit(Vector3 at, float clearance, out float level)
    {
        level=sheet.Elevation(at);
        if (!sheet.border.Contains(at,clearance)) return false;
        if (!floors.Sample(at,0,false,true,out var surface,out bool deck,clearance,level)) return false;
        if (!deck && sheet.Wet(at,-clearance)) return false;
        level=Max(level,surface);
        return true;
    }

    internal bool Top(Vector3 at, out Vector3 target, bool route=false)
    {
        target=at;
        // A map pin projects to the public entrance. A stacked reading room
        // must never become a shortcut over the building on the street grid.
        at.y=sheet.directory?.UnderFloor(at)==true || sheet.guide?.UnderFloor(at)==true
            ? sheet.Elevation(at) : spec.sky;
        float width=route?spec.RouteRadius:spec.radius;
        if (!Fit(at,width,out float height)) return false;
        target.y=height;
        return Fit(target,width,out var ground) && Abs(height-ground)<spec.stride;
    }

    internal bool Nearest(Vector3 at, out Vector3 target)
    {
        if (Top(at,out target)) return true;
        for (int ring=1; ring*spec.lattice<spec.reach*4; ring++)
        {
            for (int i=0; i<8*ring; i++)
            {
                float a=i*PI/(4*ring);
                var p=at+new Vector3(Sin(a),0,Cos(a))*(spec.lattice*ring);
                if (Top(p,out target)) return true;
            }
        }
        return false;
    }

    public void Land(Vector3 foot)
    {
        if (!Sample(foot,out var y) || Abs(y-foot.y)>spec.stride)
            throw new InvalidOperationException("Landing outside the walking surface");
        Cancel();
        foot.y=y;
        Position=foot;
    }

    public void Cancel() => steps.Clear();

    bool TryStep(Vector3 from, Vector3 delta, out Vector3 point)
    {
        point=from+delta;
        if (!Sample(point,out float y) || Abs(y-from.y)>spec.rise) return false;
        point.y=y;
        return true;
    }

    internal void Step(Vector3 direction, float distance)
    {
        bool manual=direction.sqrMagnitude>.001f;
        if (manual) Cancel();
        while (distance>0 && (manual || Moving))
        {
            float stride=Min(spec.stride,distance);
            if (!manual)
            {
                direction=steps.Peek()-Position;
                direction.y=0;
                if (direction.sqrMagnitude<.00001f) { steps.Dequeue(); continue; }
                stride=Min(stride,direction.magnitude);
            }
            var d=direction.normalized*stride;
            if (TryStep(Position,d,out var next)) Position=next;
            else if (manual && Abs(d.x)>.0001f && TryStep(Position,Vector3.right*d.x,out next)) Position=next;
            else if (manual && Abs(d.z)>.0001f && TryStep(Position,Vector3.forward*d.z,out next)) Position=next;
            else { Cancel(); break; }
            distance-=stride;
        }
    }

    internal bool Click(Ray ray)
    {
        var floor=Position;
        if (sheet.Room(Position)?.house is { } house)
        {
            // Pick only the visible slab or tread. Walls and furnishings are
            // not destinations. Near furniture, fall back to the current plane.
            if (Physics.Raycast(ray,out var hit,60,1<<2,QueryTriggerInteraction.Ignore) &&
                (hit.collider.name.StartsWith("Plateau_") || hit.collider.name.StartsWith("Stair_")) &&
                hit.normal.y>.54f && house.site.Inside(hit.point)) return Aim(hit.point);
            floor=house.Aim(house.Floor(Position));
        }
        var flat=new Plane(Vector3.up,floor);
        if (!flat.Raycast(ray,out var depth)) return false;
        var p=ray.GetPoint(depth);
        if (sheet.guide!=null)
        {
            if (sheet.Room(Position)?.house!=null && sheet.Room(p)?.house!=null) return Aim(p);
            if (sheet.Room(Position)?.house==null)
            {
                var ground=new Plane(Vector3.up,sheet.Start);
                if (ground.Raycast(ray,out var groundDepth))
                {
                    var g=ray.GetPoint(groundDepth);
                    if (sheet.Room(g)?.house is { } targetHouse)
                    {
                        g.y=targetHouse.site.plinth+targetHouse.heights[0];
                        return Aim(g);
                    }
                }
            }
        }
        if (sheet.Room(Position)?.directory is { } building && building.owner.Inside(p))
            return AimFloor(building,building.Index(Position.y),p);
        if (sheet.bridge!=null)
        {
            var street=new Plane(Vector3.up,sheet.Start);
            if (ray.origin.y>sheet.DeckTop && sheet.DeckHit(ray,0,out var t))
                return Aim(ray.GetPoint(t));
            if (street.Raycast(ray,out var hit))
            {
                var road=ray.GetPoint(hit);
                if (sheet.UnderDeck(road) && Fit(road,spec.RouteRadius,out var y) && Abs(y-road.y)<spec.rise)
                {
                    Cancel();
                    road.y=y;
                    return sheet.guide==null ? Route(road) : AimRoad(road);
                }
            }
        }
        for (int i=0;i<4;i++)
        {
            if (!Top(p,out var q)) break;
            var next=new Plane(Vector3.up,q);
            if (!next.Raycast(ray,out depth)) break;
            p=ray.GetPoint(depth);
        }
        return Aim(p);
    }
}
