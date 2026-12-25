using UnityEngine;
using static UnityEngine.Mathf;
using Building = CampusDirectory.Building;

internal sealed partial class CampusTrail
{
    bool FloorPoint(Building b,int i,Vector3 at,out Vector3 result)
    {
        at.y=b.owner.plinth+b.heights[i];
        result=at;
        if (!b.owner.Inside(at) || !Fit(at,spec.RouteRadius,out var y) || Abs(y-at.y)>.028f) return false;
        result.y=y;
        return true;
    }

    // A chair can cover the exact spot clicked. Never search down through
    // the floor for a replacement or cross a void to the ground below.
    internal bool AimFloor(Building b,int i,Vector3 point,bool nearby=true)
    {
        Cancel();
        if (b==null || (uint)i>=b.Count) return false;
        if (FloorPoint(b,i,point,out var end)) return Route(end,b,i);
        if (!nearby) return false;
        for (int ring=1;ring<=8;ring++)
        for (int n=0;n<ring*8;n++)
        {
            float angle=PI*n/(4*ring);
            var p=point+new Vector3(Sin(angle),0,Cos(angle))*(ring*spec.lattice*.6f);
            if (FloorPoint(b,i,p,out end)) return Route(end,b,i);
        }
        return false;
    }

    internal bool AimFloor(Building b,int i) => b!=null && (uint)i<b.Count && AimFloor(b,i,b.Hall(i),false);

    bool Route(Vector3 end,Building destination=null,int level=0)
    {
        Cancel();
        var cursor=Position;
        bool Follow(Vector3 point)
        {
            if (!Segment(cursor,point)) return false;
            steps.Enqueue(cursor=point);
            return true;
        }
        bool WalkTo(Vector3 point,Building b,int i)
        {
            if (!Leg(cursor,point,b,i)) return false;
            cursor=point;
            return true;
        }
        bool SwitchFloor(Building b,int from,int to)
        {
            // Resuming a save or reversing a route halfway up is allowed.
            // Use the real height to tell the two parallel runs apart.
            float y=cursor.y-b.owner.plinth;
            if (Abs(y-b.heights[from])>.012f)
            {
                int lower=y<b.heights[from]?from-1:from;
                if (lower<0 || lower+1>=b.Count) return false;
                bool upwards=to>lower;
                float middle=(b.heights[lower]+b.heights[lower+1])*.5f;
                bool onLeft=y<middle-.012f, onRight=y>middle+.012f;
                if (upwards && onLeft && !Follow(b.Landing(lower,true))) return false;
                if (!upwards && onRight && !Follow(b.Landing(lower,false))) return false;
                if ((upwards?!onRight:!onLeft) && !Follow(b.Landing(lower,!upwards))) return false;
                from=upwards?lower+1:lower;
                if (!Follow(b.Mouth(from,!upwards))) return false;
            }
            while (from!=to)
            {
                bool up=from<to;
                int next=from+(up?1:-1), low=Min(from,next);
                if (!WalkTo(b.Mouth(from,up),b,from) || !Follow(b.Landing(low,up)) ||
                    !Follow(b.Landing(low,!up)) || !Follow(b.Mouth(next,!up))) return false;
                from=next;
            }
            return true;
        }
        bool MakePath()
        {
            var start=sheet.Room(cursor)?.directory;
            if (start!=null && start.Count>1 && cursor.y>start.owner.plinth+start.heights[0]+.012f)
            {
                if (!SwitchFloor(start,start.Index(cursor.y),start==destination?level:0)) return false;
            }
            else if (start==destination && level>0 && !SwitchFloor(start,0,level)) return false;
            if (destination!=start && level>0)
            {
                if (!WalkTo(destination.Hall(0),destination,0) || !SwitchFloor(destination,0,level)) return false;
            }
            return WalkTo(end,destination,level);
        }
        if (!MakePath()) { Cancel(); return false; }
        Destination=end;
        return true;
    }
}
