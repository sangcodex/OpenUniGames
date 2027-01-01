using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

internal sealed class PaperSwifts : IDisposable
{
    readonly Transform root, flock;
    readonly ExploreWalkerPaper paper = new();
    readonly LineRenderer stitch, loop, edge;
    readonly Transform[] birds = new Transform[3];
    readonly Transform[,] wings = new Transform[3, 2];
    readonly Vector3[] points = new Vector3[WindTrace.Capacity + 8];
    internal readonly WindWalk Path = new();
    float clock;

    internal PaperSwifts(Transform owner, Material card)
    {
        root = Group(owner, title: "Walk a line");
        flock = Group(root, title: "Swifts");
        stitch = Stroke(root, card, "Paper trail", .068f, Gold);
        edge = Stroke(flock, card, "Folded edge", .084f, Blue);
        loop = Stroke(flock, card, "Closed loop", .049f, Cream);
        for (int i = 0; i < birds.Length; i++) MakeSwift(i);
    }

    static LineRenderer Stroke(Transform group, Material card, string title, float width, string hue)
    {
        var stroke = Group(group, title: title).gameObject.AddComponent<LineRenderer>();
        stroke.sharedMaterial = card;
        stroke.useWorldSpace = true;
        stroke.widthMultiplier = width;
        stroke.startColor = stroke.endColor = Dye(hue);
        stroke.generateLightingData = true;
        stroke.numCornerVertices = 2;
        stroke.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var props = new MaterialPropertyBlock();
        props.SetFloat("_Mask", 0);
        props.SetFloat("_Glow", .38f);
        stroke.SetPropertyBlock(props);
        return stroke;
    }

    void MakeSwift(int i)
    {
        string back = i == 0 ? "1D516D" : i == 1 ? "D64926" : "158479";
        for (int s = -1; s <= 1; s += 2)
        {
            var nose = V(0, .04f, .29f);
            var breast = V(s * .11f, 0, .13f);
            var nape = V(0, .126f, .09f);
            var tail = V(0, .025f, -.21f);
            paper.Fold(back, nose, breast, nape);
            paper.Fold(Cream, breast, tail, nape);
            paper.Fold(back, breast, V(s * .16f, -.01f, -.42f), tail);
            paper.Fold(Gold, nose, V(0, -.015f, .405f), V(s * .07f, .022f, .2f));
            paper.Fold(Cream, nose, V(0, -.08f, .08f), breast);
            paper.Fold(back, breast, V(0, -.08f, .08f), tail);
        }
        birds[i] = paper.Bind(flock, "Swallow", glow: .23f);
        for (int j = 0; j < 2; ++j)
        {
            int s = j * 2 - 1;
            var tip = V(s * .52f, .015f, -.24f);
            var joint = V(s * .31f, .018f, .15f);
            var ridge = V(s * .29f, .074f, .026f);
            var rootFront = V(0, .06f, .1f);
            var rootBack = V(0, .03f, -.155f);
            paper.Fold(back, rootFront, joint, ridge);
            paper.Fold(Cream, joint, tip, ridge);
            paper.Fold(back, tip, ridge, rootBack);
            paper.Fold(i == 0 ? Gold : Cream, ridge, rootFront, rootBack);
            wings[i, j] = paper.Bind(birds[i], "Wing", glow: .2f);
        }
    }

    internal void Hide()
    {
        if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        Path.Reset();
    }

    internal WindWalk.Beat Step(Vector3 foot, float height, int dye, float dt, bool reduced)
    {
        if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        clock += dt;
        var beat = Path.Step(foot, height, dt);
        var trace = Path.Paper.Trail;
        var tint = Dye(KiteSail.Primary[dye]);
        stitch.startColor = Color.Lerp(tint, Dye(Cream), .5f);
        stitch.endColor = tint;
        stitch.widthMultiplier = .068f * InverseLerp(2.25f, 1.3f, Path.Idle);
        stitch.positionCount = trace.Count;
        for (int i = 0; i < trace.Count; ++i)
            points[i] = WindWalk.Place(trace[i]) + Vector3.up * .052f;
        stitch.SetPositions(points);
        bool active = Path.TimeLeft > 0;
        if (flock.gameObject.activeSelf != active) flock.gameObject.SetActive(active);
        if (!active) return beat;
        float size = Clamp01(Path.TimeLeft * 1.6f);
        var circle = Path.Paper.Loop;
        edge.positionCount = loop.positionCount = circle.Count;
        edge.widthMultiplier = .082f * size;
        loop.widthMultiplier = .049f * size;
        loop.startColor = loop.endColor = Dye(Path.Direction > 0 ? "FFCC35" : "8AF2DA");
        for (int i = 0; i < circle.Count; ++i)
        {
            float t = i / (circle.Count - 1f);
            float wave = reduced ? 0 : Path.Pulse * (.3f + .23f * Sin(t * 4 * PI - clock * 12));
            points[i] = WindWalk.Place(circle[i]) + Vector3.up * (.063f + wave);
        }
        edge.SetPositions(points);
        for (int i = 0; i < circle.Count; ++i) points[i].y += .019f;
        loop.SetPositions(points);
        for (int i = 0; i < birds.Length; ++i)
        {
            float u = Path.Head + i * (circle.Count - 1) / 3f;
            float flap = reduced ? .22f : Sin(clock * 10.2f + i * 2);
            var tangent = Path.Along(u + 1.8f) - Path.Along(u - 1.8f);
            var bird = birds[i];
            bird.position = Path.Along(u) + Vector3.up * (.47f + .08f * flap + (reduced ? 0 : .73f * Path.Pulse));
            if (tangent.sqrMagnitude > .00001f)
            {
                var facing = Quaternion.LookRotation(tangent * Path.Direction);
                bird.rotation = beat == WindWalk.Beat.Circle ? facing :
                    Quaternion.Slerp(bird.rotation, facing, 1 - Exp(-dt * 13));
            }
            float spread = Clamp01(circle.Count / 86f);
            bird.localScale = Vector3.one * (size * (.75f + spread * .22f));
            for (int j = 0; j < 2; ++j)
                wings[i, j].localRotation = Quaternion.Euler(0, 0, (2 * j - 1) * (13 + flap * 31));
        }
        return beat;
    }

    public void Dispose() => paper.Dispose();
}
