using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

// Keep the fibres, printed vertex colours and shadows. Only the wash on each stock changes.
internal sealed class ExploreSeasons : IDisposable
{
    readonly ExploreWeatherCuts drops;
    static readonly int MistField=Shader.PropertyToID("_WalkMist");
    readonly float shadow, fogNear, fogFar;
    readonly LightShadows shadows;
    ExploreDay day;
    const float DriftSpan = 17, Drop = 5.9f;
    static readonly int Tint = Shader.PropertyToID("_Color"), Glow = Shader.PropertyToID("_Glow");
    static readonly int Mask = Shader.PropertyToID("_Mask");
    static readonly int High = Shader.PropertyToID("_High"), Horizon = Shader.PropertyToID("_Horizon");
    static readonly int Dusk = Shader.PropertyToID("_Evening"), Sunset = Shader.PropertyToID("_Sunset");
    static readonly Color NightSky = Dye("101933"), NightMist = Dye("293f59"), Moon = Dye("a4c2ed");
    static readonly Color NightGrass = new(.78f, .82f, .86f), NightRoad = new(.84f, .87f, .84f);
    static readonly Color NightLeaf = new(.83f, .88f, .89f);
    static readonly Color WinterVerge = new(.79f, .78f, .81f);
    static readonly Color LowSun = Dye("ffcd88");
    static readonly Color[] Sky = { Dye("8acee2"), Dye("63bce4"), Dye("f5be81"), Dye("86b7cc") };
    static readonly Color[] Mist = { Dye("ffe9dc"), Dye("fff1d6"), Dye("ffd7a4"), Dye("d6edf8") };
    static readonly Color[] Motes = { Dye(Rose), Dye("fffdae"), Dye(Gold), Dye("f6feff") };
    // Pigment is multiplied by the baked ink. Meadow stock starts out green even in winter.
    static readonly Color[] Grass = {
        new(1.32f, 1.01f, 1.47f), new(1.16f, 1.09f, .82f), new(1.37f, .91f, .72f), new(1.12f, 1.11f, 1.79f)
    };
    static readonly Color[] Crown = {
        new(1.05f, .97f, 1.04f), new(.86f, 1.04f, .93f), new(1.23f, .88f, .69f), new(.92f, 1.04f, 1.27f)
    };
    static readonly Color[] Road = {
        new(1, .997f, 1.18f), new(1, 1.07f, .91f), new(1.06f, .95f, .79f), new(.82f, 1.03f, 1.29f)
    };

    // The reading hall's eight folding treads remain walkable in all seasons.
    // Match their overprint to the garden and leave the gold edges untouched.
    static readonly Color[] StepInk = {
        new(1.03f, .79f, .72f), new(1.01f, .92f, .65f), new(1.05f, .75f, .45f), Color.white
    };

    readonly Camera camera;
    readonly Campus campus;
    readonly Light sun;
    readonly Quaternion axis;
    readonly Material sky;
    readonly Color background, fog, top, rim, daylight;
    readonly float exposure, oldDusk, oldSunset;
    readonly CampusAtlas atlas = CampusAtlas.Current;
    enum Stock { Grass, Road, Crown, Blossom, Verge, Pavement, Sapling, Steps, Count }
    readonly List<(Renderer target, int slot, Stock stock)> washes = new();
    readonly Color[] wash = new Color[(int)Stock.Count];
    readonly MaterialPropertyBlock block = new();
    readonly MaterialPropertyBlock floor = new();
    readonly Flake[] flakes;
    Vector4 blend;
    public float Evening => day.theme.Ink().evening;

    readonly struct Flake
    {
        public readonly Transform node;
        public readonly Renderer paper;
        public readonly Vector3 start, size;
        public readonly Quaternion rotation;
        public readonly bool visible;
        public Flake(Transform node)
        {
            this.node = node;
            paper = node.GetComponent<Renderer>();
            start = node.position;
            size = node.localScale;
            rotation = node.rotation;
            visible = node.gameObject.activeSelf;
        }
    }

    public ExploreSeasons(Camera camera, Transform[] particles, Campus campus)
    {
        this.camera = camera;
        this.campus = campus;
        background = camera.backgroundColor;
        sky = RenderSettings.skybox; // Instance created for this scene by Letter.OpenStudio.
        top = sky.GetColor(High);
        rim = sky.GetColor(Horizon);
        fog = RenderSettings.fogColor;
        sun = RenderSettings.sun ? RenderSettings.sun : GameObject.Find("West window").GetComponent<Light>();
        drops=new ExploreWeatherCuts(camera);
        shadow=sun.shadowStrength;
        shadows=sun.shadows;
        fogNear=RenderSettings.fogStartDistance;
        fogFar=RenderSettings.fogEndDistance;
        axis = sun.transform.rotation;
        daylight = sun.color;
        exposure = sun.intensity;
        oldDusk = Shader.GetGlobalFloat(Dusk);
        oldSunset = Shader.GetGlobalFloat(Sunset);
        flakes = Array.ConvertAll(particles, node => new Flake(node));
        BindGround(campus.ExploreGrounds);
        var snow = Resources.Load<Material>("Stocks/Snow");
        if (!campus.library || !snow) return;
        foreach (var panel in campus.library.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!panel.name.StartsWith("SnowFold", StringComparison.Ordinal) || panel.HasPropertyBlock()) continue;
            var materials = panel.sharedMaterials;
            for (int i = 0; i < materials.Length; ++i)
                if (materials[i] == snow) washes.Add((panel, i, Stock.Steps));
        }
    }

    // Each new street mesh keeps the card stock in its first slot.
    internal void Street(Renderer r, bool meadow)
    {
        if (!r || !r.sharedMaterial || r.HasPropertyBlock()) return;
        var stock = !meadow ? Stock.Pavement : r.bounds.size.y > .1f ? Stock.Sapling : Stock.Verge;
        washes.Add((r, 0, stock));
    }

    void BindGround(PaperModel grounds)
    {
        if (!grounds) return;
        var paper = Resources.Load<Material>("Stocks/Card");
        var leaf = Resources.Load<Material>("Stocks/Leaf");
        var petal = Resources.Load<Material>("Stocks/Origami");
        foreach (var target in grounds.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (target.HasPropertyBlock()) continue;
            string id = target.name;
            bool meadow = id == "Meadow" || id.StartsWith("Watermark", StringComparison.Ordinal);
            bool path = id == "SouthEsplanade" || id == "RiverWalk" || id.StartsWith("Way", StringComparison.Ordinal)
                || id.StartsWith("SidePath", StringComparison.Ordinal);
            var stocks = target.sharedMaterials;
            for (int i = 0; i < stocks.Length; ++i)
            {
                if (stocks[i] == leaf) washes.Add((target, i, Stock.Crown));
                else if (stocks[i] == petal && id.StartsWith("Tree_", StringComparison.Ordinal))
                    washes.Add((target, i, Stock.Blossom));
                else if ((meadow || path) && (stocks[i] == paper || stocks[i].name=="Kraft"))
                    washes.Add((target, i, meadow ? Stock.Grass : Stock.Road));
            }
        }
    }

    // The nearest landmark per season keeps a row of dormitories from outweighing a single gate.
    static Vector4 Distances(Vector3 p)
    {
        Vector4 distances = Vector4.one * float.MaxValue;
        void Include(Vector3 centre, int season)
        {
            var d = p - centre;
            distances[season] = Min(distances[season], d.x*d.x + d.z*d.z);
        }
        var atlas = CampusAtlas.Current;
        for (int i = 0; i < atlas.site.Length; ++i)
            Include(atlas.centres[i], i == (int)CampusAtlas.Landmark.Innovation ? 2 : atlas.site[i].season);
        foreach (var point in ExploreLayout.Points)
        {
            int season = point.form switch
            {
                "languages" or "global" or "arts" or "eastasia" or "signal" or "computing" or
                    "economy" or "business" or "union" => 0,
                "food" or "environment" or "teachingA" or "teachingC" or "teachingD" or
                    "teachingE" or "teachingF" or "network" or "labs" or "conference" or "moon" => 1,
                "northgate" or "dining" or "dorm" or "westdorm" or "westdining" or "clinic" => 3,
                _ => 2
            };
            Include(point.centre, season);
            Include(point.entrance, season);
        }
        return distances;
    }

    internal static int District(Vector3 at)
    {
        var d = Distances(at);
        int nearest = 0;
        for (int i = 1; i < 4; ++i)
            if (d[i] < d[nearest]) nearest = i;
        return nearest;
    }

    internal void Configure(ExploreDay next)
    {
        day=next;
        blend=Vector4.zero;
        blend[next.season]=1;
        float cloud=next.weather switch
        {
            ExploreDay.Sky.Cloudy=>.86f,ExploreDay.Sky.Rain=>.78f,ExploreDay.Sky.Mist=>.68f,
            ExploreDay.Sky.Snow=>.47f,_=>0
        };
        Shader.SetGlobalVector("_WalkSeason",blend);
        Shader.SetGlobalVector("_WalkWeather",new Vector4(next.weather==ExploreDay.Sky.Snow?1:0,
            next.weather==ExploreDay.Sky.Rain?1:0,cloud,1));
        sun.shadows=cloud==0?LightShadows.Hard:LightShadows.Soft;
        sun.shadowStrength=Lerp(.88f,.16f,cloud);
        TintPaper();
        SetLight();
    }

    Color Mix(Color[] stock) => stock[0] * blend.x + stock[1] * blend.y + stock[2] * blend.z + stock[3] * blend.w;

    public void Tick(Vector3 player, bool night, float time, float dt)
    {
        float eye=Vector3.Distance(camera.transform.position,player);
        bool mist=day.weather==ExploreDay.Sky.Mist;
        bool falling=day.weather is ExploreDay.Sky.Rain or ExploreDay.Sky.Snow;
        // A low bank of paper mist follows distance across the ground. Camera
        // zoom and the steep angle at the gate must not wash out the player.
        Shader.SetGlobalVector(MistField,mist
            ? new Vector4(player.x,player.z,day.night?.81f:.91f,1)
            : Vector4.zero);
        RenderSettings.fogStartDistance=eye+(mist?2.28f:falling?3.8f:5.38f);
        RenderSettings.fogEndDistance=eye+(mist?(day.night?18:15.8f):falling?29:41);
        Drift(player, time);
    }

    void TintPaper()
    {
        // Keep the indigo wash on exterior stocks. Room light and windows retain their own warmth.
        float appliedDusk = Evening;
        wash[(int)Stock.Grass] = Mix(Grass) * Color.Lerp(Color.white, NightGrass, appliedDusk);
        wash[(int)Stock.Blossom] = Color.white;
        wash[(int)Stock.Road] = Mix(Road) * Color.Lerp(Color.white, NightRoad, appliedDusk);
        wash[(int)Stock.Crown] = Mix(Crown) * Color.Lerp(Color.white, NightLeaf, appliedDusk);
        // The annex uses brighter blue paper than the older grass. Keep its snow soft at night.
        float winterNight = blend.w * appliedDusk;
        wash[(int)Stock.Verge] = Color.Lerp(wash[(int)Stock.Grass], Mix(Grass)*WinterVerge, winterNight);
        wash[(int)Stock.Sapling] = Color.Lerp(wash[(int)Stock.Grass], wash[(int)Stock.Crown], winterNight);
        wash[(int)Stock.Steps] = day.weather == ExploreDay.Sky.Snow ? Color.white : Mix(StepInk);
        if(day.weather==ExploreDay.Sky.Rain)
        {
            wash[(int)Stock.Road]*=new Color(.83f,.86f,.91f);
            wash[(int)Stock.Grass]*=new Color(.82f,.88f,.92f);
        }
        wash[(int)Stock.Pavement] = wash[(int)Stock.Road];
        block.Clear();
        // Flat sheets cannot obscure the walker. The foreground cut would punch holes around its feet.
        foreach (var (target, slot, stock) in washes)
        {
            var state = stock is Stock.Pavement or Stock.Verge ? floor : block;
            state.Clear();
            if(stock is Stock.Pavement or Stock.Verge) state.SetFloat(Mask,0);
            if(stock==Stock.Blossom) state.SetFloat("_Wind",1.38f);
            state.SetColor(Tint, wash[(int)stock]);
            target.SetPropertyBlock(state, slot);
        }
        block.Clear();
        block.SetColor(Tint, Mix(Motes));
        block.SetFloat(Glow, .19f + .61f * blend.y);
        foreach (var flake in flakes) flake.paper.SetPropertyBlock(block);
    }

    void SetLight()
    {
        float t = Evening;
        float cloud=Shader.GetGlobalVector("_WalkWeather").z;
        bool mist=day.weather==ExploreDay.Sky.Mist;
        Color horizon=Color.Lerp(Mix(Mist),Dye("bed2d7"),cloud);
        Color blue=Color.Lerp(Mix(Sky),Dye("9eb0c0"),cloud);
        sun.transform.rotation=Quaternion.Euler(62-19*blend.z-12*t,axis.eulerAngles.y+blend.z*32+t*19,0);
        sun.color=Color.Lerp(Color.Lerp(Color.Lerp(daylight,LowSun,blend.z),Dye("d8e9ff"),cloud),Moon,t);
        sun.intensity=exposure*Lerp(1,.45f,t)*(1-.27f*cloud);
        ExploreSky.Apply(day.theme,sky,sun,0,cloud,
            Color.Lerp(blue,Color.Lerp(NightSky,Dye("2b4258"),cloud),t),
            Color.Lerp(horizon,mist?Dye("72889c"):NightMist,t),exposure);
        camera.backgroundColor=RenderSettings.fogColor=sky.GetColor(Horizon);
        Shader.SetGlobalFloat(Sunset, blend.z);
    }

    void Drift(Vector3 p, float time)
    {
        float indoors = Max(campus.InArena, campus.OpenClass);
        // The gate uses RoomWeight for the narrow camera, but the passage is outdoors.
        for (int i = 0; i < atlas.site.Length; ++i)
        {
            if ((CampusAtlas.Landmark)i is CampusAtlas.Landmark.FlightGate or CampusAtlas.Landmark.InkLake
                or CampusAtlas.Landmark.FlowerClock or CampusAtlas.Landmark.PigeonCourt
                or CampusAtlas.Landmark.SunField or CampusAtlas.Landmark.GinkgoWalk) continue;
            indoors = Max(indoors, atlas.site[i].RoomWeight(p));
        }
        var hall=campus.RoomAt(p);
        if(hall!=null)indoors=Max(indoors,hall.info.OpenAmount(p));
        drops.Step(p,day,time,indoors);
        float count=day.weather is ExploreDay.Sky.Rain or ExploreDay.Sky.Snow ? 0 :
            Min(flakes.Length,24*blend.x+7*blend.y+33*blend.z);
        float summer = blend.y;
        for (int i = 0; i < flakes.Length; ++i)
        {
            var flake = flakes[i];
            var node = flake.node;
            bool visible = i < count && indoors < .99f;
            if (node.gameObject.activeSelf != visible) node.gameObject.SetActive(visible);
            if (!visible) continue;
            float spin = time * 1.72f + i * 2.4f;
            float u = Repeat(time * (.163f + i % 7 * .009f) + i * .618f, 1);
            float size = Clamp01(12 * Min(u, 1 - u)) * (1 - indoors) * Clamp01(count - i);
            size *= 1 + .42f * blend.z - summer * (.38f + .24f * Sin(spin));
            // Wrap particles at the field edge so they stay fixed while the traveller moves.
            float x = Repeat(i * .75487767f * DriftSpan - p.x + time * .31f, DriftSpan) - DriftSpan / 2;
            float z = Repeat(i * .56984029f * DriftSpan - p.z, DriftSpan) - DriftSpan / 2;
            float y = Lerp(Drop * (1 - u), .18f + 2.16f * u, summer);
            node.position = V(p.x + x + .47f * Sin(spin), y, p.z + z + .22f * Cos(spin));
            node.rotation = Quaternion.Euler(27 + 19 * Cos(spin), (1 - blend.w) * Sin(spin) * 68, time * 79 + i * 42);
            node.localScale = flake.size * Max(.001f, size);
        }
    }

    public void Dispose()
    {
        foreach (var (target, slot, _) in washes) if (target) target.SetPropertyBlock(null, slot);
        foreach (var flake in flakes)
        {
            if (!flake.node) continue;
            flake.node.gameObject.SetActive(flake.visible);
            flake.node.SetPositionAndRotation(flake.start, flake.rotation);
            flake.node.localScale = flake.size;
            flake.paper.SetPropertyBlock(null);
        }
        if (sun)
        {
            sun.shadows=shadows;
            sun.shadowStrength=shadow;
            sun.transform.rotation = axis;
            sun.color = daylight;
            sun.intensity = exposure;
        }
        if (sky) { sky.SetColor(High, top); sky.SetColor(Horizon, rim); sky.SetVector("_Orb",Vector4.zero); }
        if (camera) camera.backgroundColor = background;
        drops.Dispose();
        Shader.SetGlobalVector("_WalkWeather",Vector4.zero);
        Shader.SetGlobalVector(MistField,Vector4.zero);
        Shader.SetGlobalVector("_WalkSeason",Vector4.zero);
        RenderSettings.fogStartDistance=fogNear;
        RenderSettings.fogEndDistance=fogFar;
        RenderSettings.fogColor = fog;
        Shader.SetGlobalFloat(Dusk, oldDusk);
        Shader.SetGlobalFloat(Sunset, oldSunset);
    }
}
