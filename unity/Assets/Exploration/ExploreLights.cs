using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Paper;

// The existing paper shader uses ForwardBase only. Follow each real bulb with a soft cut of
// translucent paper rather than adding dozens of point lights that the stock cannot receive.
internal sealed class ExploreLights : IDisposable
{
    const float Close = 2.95f, Reach = 4.25f, Rise = .37f, HaloRadius = .96f, PoolRadius = 2;
    const int Sides = 28, FirstPost = 1911, NovemberBase = 11000, ParadeBase = 12000;
    const int Books = 13000, Desks = 13100;
    const float RoomClose = 1.36f, RoomReach = 1.89f;
    const float LightReach = 4.3f;
    static readonly int Bulb = Shader.PropertyToID("_WalkerLampEye"), Frustum = Shader.PropertyToID("_WalkerFrustum");
    static readonly int Glow = Shader.PropertyToID("_Glow"), Opacity = Shader.PropertyToID("_Opacity");
    static readonly int Pigment = Shader.PropertyToID("_Color"), Mask = Shader.PropertyToID("_Mask");
    static readonly Color Dim = new(.55f, .58f, .68f), Warm = new(1.36f, 1.22f, 1.01f);
    static readonly Quaternion Floor = Quaternion.Euler(90, 0, 0);

    sealed class Lamp
    {
        internal readonly Transform post;
        internal readonly MeshRenderer body;
        internal readonly int id, bulb, shade;
        internal readonly Vector3 wick;
        internal readonly MeshRenderer halo, pool;
        internal readonly bool reading;
        internal float fire, brightness = -1;
        internal bool lit;

        static int ArchiveId(string name, int index)
        {
            // Preserve Grounds IDs and keep each additional avenue independent of list order.
            if (name == "SouthPost") return FirstPost;
            int split = name.Length;
            while (split > 0 && char.IsDigit(name[split - 1])) split--;
            if (!int.TryParse(name.Substring(split), out int number)) return index;
            return name.Substring(0, split) switch
            {
                "Lamp" => number,
                "NovemberLight" => NovemberBase + number,
                "Parade" => ParadeBase + number,
                "BookLight" => Books + number,
                "DeskLantern" => Desks + number,
                ExploreLanternPosts.Prefix => ExploreLanternPosts.FirstId + number,
                _ => index
            };
        }

        internal Lamp(int index, Transform post, MeshRenderer halo, MeshRenderer pool, Material wickStock, Material shadeStock)
        {
            id = ArchiveId(post.name, index);
            this.post = post;
            this.halo = halo;
            this.pool = pool;
            reading = id >= Books && id < Desks + 100;
            if (reading)
            {
                halo.transform.localScale = Vector3.one * .56f;
                pool.transform.localScale = Vector3.one * (id < Desks ? .91f : .5f);
            }
            body = post.GetComponent<MeshRenderer>();
            var stocks = body.sharedMaterials;
            bulb = Array.IndexOf(stocks, wickStock);
            shade = Array.IndexOf(stocks, shadeStock);
            if (id >= ExploreLanternPosts.FirstId)
            {
                wick = ExploreLanternPosts.Wick(id);
                return;
            }
            var mesh = post.GetComponent<MeshFilter>().sharedMesh;
            wick = bulb >= 0 && bulb < mesh.subMeshCount
                ? mesh.GetSubMesh(bulb).bounds.center
                : mesh.bounds.center;
        }
    }

    readonly Camera camera;
    readonly Transform eye;
    readonly ExploreWalker walker;
    readonly Vector4 oldBulb, oldFrustum;
    readonly List<Lamp> lamps = new();
    readonly Transform root;
    readonly int[] saved;
    readonly Material veil;
    readonly Mesh disc;
    readonly MeshRenderer lantern, shadow;
    readonly MaterialPropertyBlock block = new();
    internal readonly List<int> Lit = new();
    internal bool CanLight { get; private set; }
    internal bool LitNow { get; private set; }

    internal Vector3 Position(int id)
    {
        foreach (var lamp in lamps)
            if (lamp.id == id) return lamp.post.position;
        throw new ArgumentOutOfRangeException(nameof(id));
    }

    internal ExploreLights(Transform root, Camera camera, Transform[] lights, int[] saved, ExploreWalker walker)
    {
        this.camera = camera;
        this.walker = walker;
        this.root = root;
        this.saved = saved;
        eye = camera.transform;
        oldBulb = Shader.GetGlobalVector(Bulb);
        oldFrustum = Shader.GetGlobalVector(Frustum);
        var edge = new Vector2[Sides];
        var colours = new Color[Sides + 1];
        colours[0] = Color.white;
        for (int i = 0; i < Sides; ++i)
        {
            float a = 2 * PI * i / Sides;
            edge[i] = new Vector2(Cos(a), Sin(a));
            colours[i + 1] = new Color(1, 1, 1, 0);
        }
        disc = Polygon(edge);
        disc.name = "Translucent lamplight";
        disc.colors = colours;
        veil = Resources.Load<Material>("Stocks/Frost");
        Register(lights, Resources.Load<Material>("Stocks/Lamplight"));
        lantern = Halo("Paper lantern", .515f);
        shadow = Halo("Contact shadow", .37f);
        shadow.transform.localScale = new Vector3(.37f, .245f, 1);
        block.SetColor(Pigment, new Color(.22f, .13f, .17f));
        block.SetFloat(Opacity, .7f);
        block.SetFloat(Glow, 0);
        block.SetFloat(Mask, 0);
        shadow.SetPropertyBlock(block);
        shadow.enabled = true;
    }

    // The original buildings use Lamplight. The press exposes the glass as a Window submesh.
    internal void Posts(Transform[] heads) => Register(heads, Resources.Load<Material>("Stocks/Window"));

    void Register(Transform[] lights, Material wick)
    {
        foreach (var post in lights)
        {
            var lamp = new Lamp(lamps.Count, post, Halo("Wick", HaloRadius), Halo("Warm ground", PoolRadius), wick, veil);
            lamps.Add(lamp);
            if (saved == null || Array.IndexOf(saved, lamp.id) < 0) continue;
            Lit.Add(lamp.id);
            lamp.lit = true;
            lamp.fire = 1;
        }
    }

    MeshRenderer Halo(string name, float radius)
    {
        var node = Group(root, title: name);
        node.localScale = Vector3.one * radius;
        node.gameObject.AddComponent<MeshFilter>().sharedMesh = disc;
        var paper = node.gameObject.AddComponent<MeshRenderer>();
        paper.sharedMaterial = veil;
        paper.shadowCastingMode = ShadowCastingMode.Off;
        paper.enabled = false;
        return paper;
    }

    void Show(MeshRenderer glow, Vector3 at, Quaternion rotation, float intensity)
    {
        bool show = intensity > .005f;
        if (glow.enabled != show) glow.enabled = show;
        if (!show) return;
        glow.transform.SetPositionAndRotation(at, rotation);
        block.Clear();
        block.SetColor(Pigment, Warm);
        block.SetFloat(Glow, 1);
        block.SetFloat(Opacity, intensity);
        block.SetFloat(Mask, 0);
        glow.SetPropertyBlock(block);
    }

    void Ignite(int index)
    {
        Lit.Add(lamps[index].id);
        lamps[index].lit = true;
        LitNow = true;
    }

    internal void Tick(Vector3 player, float evening, bool use, float dt)
    {
        LitNow = false;
        int next = -1;
        float best = Reach * Reach;
        bool inside = !walker.Aboard && CampusAtlas.Current.site[(int)CampusAtlas.Landmark.Library].RoomWeight(player) > .99f;
        for (int i = 0; i < lamps.Count; ++i)
        {
            var lamp = lamps[i];
            if (lamp.lit) continue;
            var offset = player - lamp.post.position;
            if (lamp.reading)
            {
                if (!inside) continue;
                // The desk base sits above the floor. Measure reach along the table instead.
                offset = player - lamp.post.TransformPoint(lamp.wick);
                offset.y = 0;
            }
            float distance = offset.sqrMagnitude;
            float autoRange = lamp.reading ? RoomClose : Close;
            if (distance <= autoRange * autoRange) Ignite(i);
            else if (distance < best && (!lamp.reading || distance < RoomReach * RoomReach))
            {
                next = i;
                best = distance;
            }
        }
        if (next >= 0 && use && !LitNow) Ignite(next);
        if (LitNow) Lit.Sort();
        CanLight = next >= 0 && !lamps[next].lit;

        foreach (var lamp in lamps)
        {
            if (lamp.lit) lamp.fire = Min(1, lamp.fire + dt / Rise);
            float value = SmoothStep(.58f * evening, 1, lamp.fire);
            if (lamp.brightness != value)
            {
                lamp.brightness = value;
                block.Clear();
                block.SetFloat(Glow, value);
                block.SetColor(Pigment, Color.Lerp(Dim, Warm, value));
                if (lamp.bulb >= 0) lamp.body.SetPropertyBlock(block, lamp.bulb);
                if (lamp.shade >= 0) lamp.body.SetPropertyBlock(block, lamp.shade);
            }
            var basePoint = lamp.post.position;
            var light = lamp.post.TransformPoint(lamp.wick);
            float raised = SmoothStep(0, 1, InverseLerp(.18f, .92f, lamp.post.up.y));
            float strength = raised * value * (lamp.reading ? .72f : 1);
            Show(lamp.halo, light - eye.forward * .29f, eye.rotation, strength * Lerp(.27f, .54f, evening));
            Show(lamp.pool, basePoint + Vector3.up * .065f, Floor, strength * Lerp(.18f, .6f, evening));
        }

        shadow.enabled = walker.IsVisible && !walker.Aboard;
        shadow.transform.SetPositionAndRotation(player + Vector3.up * .029f, Floor);
        RefreshLantern(evening);
    }

    internal void RefreshLantern(float evening)
    {
        lantern.transform.localScale = Vector3.one * (.515f * walker.Scale);
        var wick = walker.LampPosition;
        Show(lantern, wick - eye.forward * .08f, eye.rotation, walker.IsVisible && walker.HasLantern ? Lerp(.1f, .31f, evening) : 0);
        float height = 2 * Mathf.Tan(camera.fieldOfView * Deg2Rad * .5f);
        var bulb = eye.InverseTransformPoint(wick);
        Shader.SetGlobalVector(Bulb, new Vector4(bulb.x, bulb.y, bulb.z, walker.HasLantern ? evening * .94f : 0));
        Shader.SetGlobalVector(Frustum, new Vector4(height * camera.aspect, height, 1 / (LightReach * LightReach), 0));
    }

    public void Dispose()
    {
        Shader.SetGlobalVector(Bulb, oldBulb);
        Shader.SetGlobalVector(Frustum, oldFrustum);
        foreach (var lamp in lamps)
        {
            if (!lamp.body) continue;
            if (lamp.bulb >= 0) lamp.body.SetPropertyBlock(null, lamp.bulb);
            if (lamp.shade >= 0) lamp.body.SetPropertyBlock(null, lamp.shade);
        }
        UnityEngine.Object.Destroy(disc);
    }
}
