using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

internal sealed class KiteSail : IDisposable
{
    internal static readonly string[] Primary = { "E54A32", "168679", "5367B6", "CC5281", "F3AC28" };
    static readonly string[] Secondary = { "F58B43", "58B492", "869AE7", "F38C95", "FFD665" };
    static readonly string[] Tips = { "9E2530", "0B5964", "263A72", "853258", "C9622E" };
    internal const float Top = 1.04f, Bottom = 1.28f;

    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly List<Vector2> fibre = new();
    readonly List<int> faces = new();
    readonly Mesh mesh = new() { name = "Pierced kite" };

    internal static Texture2D Badge()
    {
        const int n = 96;
        var badge = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Kite club ticket", wrapMode = TextureWrapMode.Clamp };
        var colors = new Color32[n*n];
        var edge = Dye(Blue);
        var gold = Dye("FFBA30");
        var wing = Dye(Red);
        for (int i = 0; i < colors.Length; ++i)
        {
            float x = i % n, y = i / n;
            float u = x - 54 - .38f * (y - 58);
            float v = y - 58 + .38f * (x - 54);
            float rim = Abs(u) + (v > 0 ? v * 1.15f : -v * .89f);
            if (rim <= 36)
            {
                bool cross = Abs(u) < 1.55f || Abs(v) < 1.55f;
                colors[i] = rim > 32 ? edge : cross ? Dye(Cream) : u * v > 0 ? wing : gold;
                continue;
            }
            float a = y - 14 - .018f * (x - 19) * (x - 19);
            if (x is > 4 and < 44 && Abs(a) < 2) colors[i] = edge;
            if (Abs(x - 26) < 8 && Abs(a) < Abs(x - 26) + 1) colors[i] = wing;
            if (Abs(x - 14) + Abs(y - 74) * .63f < 6) colors[i] = gold;
        }
        badge.SetPixels32(colors);
        badge.Apply(true, true);
        return badge;
    }

    internal Transform Mount(Transform parent, Material material, int layer)
    {
        var sail = Group(parent, title: "Sail");
        sail.gameObject.layer = layer;
        sail.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var surface = sail.gameObject.AddComponent<MeshRenderer>();
        surface.sharedMaterial = material;
        surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        surface.receiveShadows = false;
        var props = new MaterialPropertyBlock();
        props.SetFloat("_Mask", 0);
        props.SetFloat("_Glow", .11f);
        surface.SetPropertyBlock(props);
        return sail;
    }

    void Face(string tint, Vector3 a, Vector3 b, Vector3 c)
    {
        if (Vector3.Cross(b - a, c - a).z > 0) (b, c) = (c, b);
        Color32 ink = Dye(tint);
        int start = vertices.Count;
        void Add(Vector3 p)
        {
            vertices.Add(p);
            colors.Add(ink);
            fibre.Add(new Vector2(p.x, p.y) * .43f);
        }
        Add(a); Add(b); Add(c);
        faces.Add(start); faces.Add(start + 1); faces.Add(start + 2);
    }

    void Patch(string tint, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Face(tint, a, b, c);
        Face(tint, a, c, d);
    }

    internal void Print(KitePattern pattern)
    {
        vertices.Clear(); colors.Clear(); fibre.Clear(); faces.Clear();
        int dye = pattern.color;
        const int n = KitePattern.Grid;
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sy = -1; sy <= 1; sy += 2)
        {
            float height = sy > 0 ? Top : -Bottom;
            string ink = sx == sy ? Primary[dye] : Secondary[dye];
            Vector3 Point(float x, float y, float z = 0) =>
                V(sx * x / n, height * y / n, (.16f * x + .032f * y) / n - z);
            for (int y = 0; y < n; y++)
            for (int x = 0; x + y < n; x++)
            {
                int slot = KitePattern.Slot(x, y);
                if (slot < 0)
                {
                    Face(ink, Point(x, y), Point(x + 1, y), Point(x, y + 1));
                    continue;
                }
                int shape = pattern.cuts[slot] - '0';
                if (shape == 0)
                {
                    Patch(ink, Point(x, y), Point(x + 1, y), Point(x + 1, y + 1), Point(x, y + 1));
                    continue;
                }
                Vector3 Rim(int i, bool hole)
                {
                    float a = i * PI / 4;
                    float dx = Cos(a), dy = Sin(a);
                    float r = !hole ? .5f / Max(Abs(dx), Abs(dy)) : shape switch
                    {
                        1 => (i & 1) == 0 ? .43f : .30f,
                        2 => .385f,
                        _ => (i & 1) == 0 ? .48f : .16f
                    };
                    return Point(x + .5f + dx * r, y + .5f + dy * r);
                }
                for (int k = 0; k < 8; ++k)
                    Patch(ink, Rim(k, false), Rim(k + 1, false), Rim(k + 1, true), Rim(k, true));
            }
            Vector3 Edge(float x, float r, float h) => Point(x * r, (1 - x) * r, h);
            Patch(Tips[dye], Edge(0, n, .01f), Edge(1, n, .01f), Edge(1, 5.7f, .01f), Edge(0, 5.7f, .01f));
            Patch(Cream, Edge(0, 5.75f, .016f), Edge(1, 5.75f, .016f), Edge(1, 5.57f, .016f), Edge(0, 5.57f, .016f));
            for (int j = 0; j < 8; j++)
            {
                float f = (j + .5f) / 8;
                Face(Gold, Edge(f - .023f, n, .02f), Edge(f + .023f, n, .02f), Edge(f, 5.78f, .02f));
            }
            Face(Tips[dye], Point(0, 0, .012f), Point(.105f, 0, .012f), Point(0, n, .012f));
            Face(Cream, Point(0, 0, .015f), Point(0, .075f, .015f), Point(n, 0, .015f));
            Face(Gold, Point(0, 0, .025f), Point(.54f, 0, .025f), Point(0, .54f, .025f));
            Face(Blue, Point(0, 0, .037f), Point(.26f, 0, .037f), Point(0, .26f, .037f));
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, fibre);
        mesh.SetColors(colors);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
    }

    public void Dispose() => UnityEngine.Object.Destroy(mesh);
}
