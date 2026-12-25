using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// An architectural section along the view. Keep the sides, foundations, shadows
// and all walls outside the sightline. The ray picker reads the identical cut.
internal sealed class ExploreSection : IDisposable
{
    static readonly int Origin = Shader.PropertyToID("_WalkOrigin");
    static readonly int Direction = Shader.PropertyToID("_WalkCut");
    readonly Vector4 previousOrigin, previousCut;
    Vector4 origin, cut;
    readonly Material paper, window;
    internal readonly Material[] Plain, Lit;

    readonly List<(Renderer renderer, Material[] stock)> restore = new();
    readonly List<(Renderer type, float north)> lettering = new();
    readonly List<Material> copies = new();

    internal ExploreSection(Material card, Material glass, Campus world)
    {
        var shader = Resources.Load<Shader>("ExploreSection");
        var veil = Resources.Load<Shader>("ExploreVeil");
        Material PrintOn(Material stock)
        {
            var sheet = new Material(shader);
            sheet.CopyPropertiesFromMaterial(stock);
            sheet.SetFloat("_Beyond", -999);
            sheet.SetFloat("_Mask", 0);
            sheet.name = stock.name + " · street view";
            return sheet;
        }
        paper = PrintOn(card);
        window = PrintOn(glass);
        Plain = new[]{paper};
        Lit = new[]{paper,window};
        foreach (int id in new[]{1, 4, 7, 9, 10})
        {
            var site = CampusAtlas.Current.site[id];
            float north = (site.origin + site.room + site.volume).z + .34f;
            BindSightline(world.Artwork(id), card.shader, shader, veil, north);
        }
        // The north gate is directly behind the lakeside reading pavilion.
        // Its rear parapet is 4.64 units from the local origin of the quay.
        foreach (var model in world.ExploreScenery)
            if (model.document == "Quay")
                BindSightline(model, card.shader, shader, veil, model.transform.position.z + 4.97f);
        previousOrigin = Shader.GetGlobalVector(Origin);
        previousCut = Shader.GetGlobalVector(Direction);
        ExploreGroundLots.OpenSection = IsOpen;
    }

    // The original room remains fully visible inside. Only the view from the
    // far side of its north wall needs a cut. Do not write to any stock asset.
    void BindSightline(PaperModel model, Shader fibres, Shader section, Shader veil, float north)
    {
        var stocks = new Dictionary<Material, Material>();
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.TryGetComponent<TextMesh>(out _))
            {
                if (!r.forceRenderingOff) lettering.Add((r, north));
                continue;
            }
            var before = r.sharedMaterials;
            Material[] after = null;
            for (int i = 0; i < before.Length; ++i)
            {
                var m = before[i];
                if (!m) continue;
                bool glass = m.shader.name == "Foldbook/Veil";
                if ((!glass && m.shader != fibres) || m.GetFloat("_Water") != 0) continue;
                if (!stocks.TryGetValue(m, out var layer))
                {
                    layer = new Material(glass ? veil : section) { name = m.name + " · far wall" };
                    layer.CopyPropertiesFromMaterial(m);
                    layer.SetFloat("_Beyond", north);
                    if (glass) layer.renderQueue = m.renderQueue;
                    stocks[m] = layer;
                    copies.Add(layer);
                }
                after ??= (Material[])before.Clone();
                after[i] = layer;
            }
            if (after == null) continue;
            restore.Add((r, before));
            r.sharedMaterials = after;
        }
    }

    internal void Aim(Vector3 at, Camera eye)
    {
        var axis = eye.transform.forward;
        float slope = -axis.y / Max(.01f, new Vector2(axis.x, axis.z).magnitude);
        axis.y = 0;
        axis.Normalize();
        float depth = eye.WorldToViewportPoint(at).z;
        float half = depth * Tan(.5f * eye.fieldOfView * Deg2Rad);
        // At an oblique view of the art lane, the lamp can project past the
        // walker's centre. Give its side of the screen a little more of the cut.
        float shift = 0;
        if (Abs(axis.x) > .06f)
        {
            foreach (var point in ExploreLayout.Points)
            {
                if (point.form != "languages" && point.form != "global") continue;
                float rear = at.z - point.centre.z - point.depth * .5f;
                float edge = Max(Abs(at.x - point.centre.x) - point.width * .5f, Abs(rear - .7f) - .7f);
                shift = Max(shift, SmoothStep(1, 0, edge / 1.24f));
            }
            shift *= axis.x * .94f * SmoothStep(0, 1, InverseLerp(.06f, .28f, Abs(axis.x)));
        }
        origin = new(at.x + shift, at.y + .179f, at.z, Clamp(half * .76f, 1.79f, 4.93f));
        cut = new(axis.x, axis.z, slope * .62f, 0);
        Shader.SetGlobalVector(Origin, origin);
        Shader.SetGlobalVector(Direction, cut);
        foreach (var (text, north) in lettering)
        {
            if (!text) continue;
            Vector3 p = text.transform.position;
            bool hidden = p.y > Lip(p) + 14 * Max(0, north - origin.z);
            if (text.forceRenderingOff != hidden) text.forceRenderingOff = hidden;
        }
    }

    internal void Clear()
    {
        cut = new(0, 0, 0, 1);
        Shader.SetGlobalVector(Direction, cut);
        foreach (var (text, _) in lettering)
            if (text && text.forceRenderingOff) text.forceRenderingOff = false;
    }

    float Lip(Vector3 p)
    {
        float x = origin.x - p.x, z = origin.z - p.z;
        float along = x * cut.x + z * cut.y;
        float rise = Max(0, Abs(x * cut.y - z * cut.x) - origin.w);
        return origin.y + Max(0, along - 1.18f) * cut.z +
               Max(0, .123f - along) * 31f + rise * rise * 1.17f;
    }

    internal bool Removed(Vector3 position, Vector3 centre)
    {
        if (cut.w > .5f) return false;
        var front = Clamp01((centre.x - origin.x) * cut.x + (centre.z - origin.z) * cut.y - .34f);
        var along = (origin.x - position.x) * cut.x + (origin.z - position.z) * cut.y;
        return position.y > Lip(position) + front * Max(0, .76f - along) * 16f;
    }

    bool IsOpen(Ray ray, ExploreLayout.Block block, float near, float far)
    {
        // Lip is convex along a ray. If the interval through a wing stays above
        // the cut at both ends, it is empty space in the visible rendering.
        var centre = new Vector3((block.minX + block.maxX) * .5f, 0, (block.minZ + block.maxZ) * .5f);
        return Removed(ray.GetPoint(near), centre) && Removed(ray.GetPoint(far), centre);
    }

    public void Dispose()
    {
        if (ExploreGroundLots.OpenSection == IsOpen) ExploreGroundLots.OpenSection = null;
        Shader.SetGlobalVector(Origin, previousOrigin);
        Shader.SetGlobalVector(Direction, previousCut);
        foreach (var (r, stock) in restore) if (r) r.sharedMaterials = stock;
        foreach (var (text, _) in lettering) if (text) text.forceRenderingOff = false;
        foreach (var mat in copies) UnityEngine.Object.Destroy(mat);
        UnityEngine.Object.Destroy(paper);
        UnityEngine.Object.Destroy(window);
    }
}
