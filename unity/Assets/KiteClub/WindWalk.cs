using UnityEngine;
using static UnityEngine.Mathf;

// The path is already collision-resolved. These marks never steer the walker.
internal sealed class WindWalk
{
    internal enum Beat { None, Circle, Turn }
    internal readonly WindTrace Paper = new(.12f, .6f, 2.2f);
    internal float TimeLeft { get; private set; }
    internal float Pulse { get; private set; }
    internal float Idle { get; private set; }
    internal float Heading { get; private set; }
    internal int Direction { get; private set; } = 1;
    internal float Head { get; private set; }
    bool turned, ready;
    Vector3 last;

    internal void Reset()
    {
        ready = turned = false;
        TimeLeft = Idle = Pulse = 0;
    }

    internal Beat Step(Vector3 foot, float height, float dt)
    {
        var point = new Vector3(foot.x, foot.z, foot.y);
        if (!ready || (foot - last).sqrMagnitude > 1)
        {
            Reset();
            ready = true;
            Paper.Reset(point);
            last = foot;
            return Beat.None;
        }
        Idle = (foot - last).sqrMagnitude < .000001f ? Idle + dt : 0;
        last = foot;
        TimeLeft = Max(0, TimeLeft - dt);
        Pulse = Max(0, Pulse - dt * 1.2f);
        if (Idle > 2.25f && Paper.Trail.Count > 1) Paper.Reset(point);
        if (Paper.Add(point))
        {
            Direction = 1;
            Heading = 1;
            Pulse = 1;
            Head = 0;
            TimeLeft = 14;
            turned = height > .01f;
            return Beat.Circle;
        }
        if (TimeLeft <= 0) return Beat.None;
        Heading = MoveTowards(Heading, Direction, dt * 7);
        Head = Repeat(Head + dt * Heading * (21 + Pulse * 17), Paper.Loop.Count - 1);
        if (height < .01f) turned = false;
        if (turned || height <= .01f || !Paper.Contains(point)) return Beat.None;
        Direction = -Direction;
        turned = true;
        Pulse = 1;
        TimeLeft = 14;
        return Beat.Turn;
    }

    internal static Vector3 Place(Vector3 p) => new(p.x, p.z, p.y);

    internal Vector3 Along(float sample)
    {
        float f = Repeat(sample, Paper.Loop.Count - 1);
        int i = FloorToInt(f);
        return Place(Vector3.Lerp(Paper.Loop[i], Paper.Loop[i + 1], f - i));
    }
}
