using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The first two coordinates lie on the page. The third keeps the height of a path on campus.
internal sealed class WindTrace
{
    internal const int Capacity = 248;
    readonly float spacing, snap, minimum;
    readonly List<Vector3> trail = new(Capacity);
    readonly List<Vector3> loop = new(Capacity + 8);
    internal IReadOnlyList<Vector3> Trail => trail;
    internal IReadOnlyList<Vector3> Loop => loop;

    internal WindTrace(float spacing, float snap, float minimum)
    {
        this.spacing = spacing;
        this.snap = snap;
        this.minimum = minimum;
    }

    internal void Reset(Vector3 at)
    {
        trail.Clear();
        trail.Add(at);
    }

    internal bool Add(Vector3 at, float assist = 0)
    {
        if (trail.Count == 0) { Reset(at); return false; }
        float reach = snap + assist;
        var delta = at - trail[^1];
        int steps = FloorToInt(delta.magnitude / spacing);
        var step = delta.normalized * spacing;
        for (int j = 0; j < steps; j++)
        {
            var tip = trail[^1] + step;
            if (trail.Count == Capacity) trail.RemoveAt(0);
            trail.Add(tip);
            for (int i = trail.Count - 21; i >= 0; --i)
            {
                if ((tip - trail[i]).sqrMagnitude > reach * reach) continue;
                float length = (trail.Count - i) * spacing;
                if (Area(i) < Max(minimum, length * length / 40)) continue;
                loop.Clear();
                for (int n = i; n < trail.Count; ++n) loop.Add(trail[n]);
                int gap = Max(1, RoundToInt((tip - loop[0]).magnitude / spacing));
                for (int n = 1; n <= gap; ++n) loop.Add(Vector3.Lerp(tip, loop[0], n / (float)gap));
                Reset(at);
                return true;
            }
        }
        return false;
    }

    float Area(int first)
    {
        float sum = 0;
        var a = trail[^1];
        for (int i = first; i < trail.Count; i++)
        {
            var b = trail[i];
            sum += a.x * b.y - a.y * b.x;
            a = b;
        }
        return Abs(sum) * .5f;
    }

    internal bool Contains(Vector2 point)
    {
        bool inside = false;
        for (int i = 1; i < loop.Count; i++)
        {
            var a = loop[i - 1];
            var b = loop[i];
            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
