using System;
using OpenCampus.Naiwa;
using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;
using static CutStock;
using Object = UnityEngine.Object;

// Two independent follow cameras render the actual school. LAN peers render only their own view.
internal sealed class CampusPairWorld : IDisposable
{
    internal readonly Letter.ExploreStage Stage;
    readonly ExploreWalkerPaper paper = new();
    readonly ExploreSettings settings;
    readonly Transform parent, plane;
    readonly Transform[] gates;
    LastTable table;
    internal bool Sharing { get; private set; }
    Vector3 launch;
    readonly Camera camera, other;
    readonly Side a, b;
    readonly bool local;
    readonly AfterClass story;
    bool first = true;
    int previous = -1;
    internal sealed class Side : IDisposable
    {
        internal readonly Camera eye;
        internal readonly Transform mark, lantern;
        internal readonly PaperBoom boom = new();
        internal readonly MemeEmoteController emotes = new();
        internal ExploreWalker walker;
        internal Vector3 last;
        internal int skin = -1;
        internal Side(Camera eye, Transform mark, Transform lantern)
        { this.eye = eye; this.mark = mark; this.lantern = lantern; }
        public void Dispose() => walker?.Dispose();
    }
    internal CampusPairWorld(Letter owner, bool local, bool host, AfterClass story)
    {
        Stage = new Letter.ExploreStage(owner);
        camera = Stage.Camera;
        this.local = local;
        this.story = story;
        Stage.Open(AfterClass.Entrance("FlightGate"));
        parent = Group(owner.transform, title: "After class / two paths");
        settings = JsonUtility.FromJson<ExploreSettings>(Resources.Load<TextAsset>("ExploreTuning").text);
        settings.Check();
        camera.nearClipPlane = .065f;
        camera.farClipPlane = 112;
        camera.clearFlags = CameraClearFlags.Skybox;
        if (local)
        {
            other = Group(parent, title: "Second reader").gameObject.AddComponent<Camera>();
            other.CopyFrom(camera);
            other.depth = camera.depth + 1;
            camera.rect = new Rect(0, 0, .5f, 1);
            other.rect = new Rect(.5f, 0, .5f, 1);
        }
        a = Station(local || host ? camera : null, "d24428", Gold);
        b = Station(local ? other : host ? null : camera, "13777b", Pool);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            paper.Panel(sign < 0 ? Cream : Core, Kraft, V(0, -.022f), V(0, .08f, .92f), V(.76f * sign, .18f, -.67f), V(.04f * sign, .07f, -.43f));
            paper.Fold(sign < 0 ? Red : Teal, V(0, .09f, .91f), V(.04f * sign, .08f, -.45f), V(0, -.22f, -.58f));
        }
        plane = paper.Print(parent, "Paper glider");
        gates = new Transform[story.ringU.Length];
        launch = AfterClass.Entrance(Array.Find(story.stops, p => p.kind == AfterClass.Activity.Flight).b);
        for (int i = 0; i < gates.Length; i++)
        {
            for (int j = 0; j < 24; j++)
            {
                float angle = j * PI / 12, end = (j + 1) * PI / 12;
                var head = V(Cos(angle), Sin(angle)) * story.ringRadius;
                var tail = V(Cos(end), Sin(end)) * story.ringRadius;
                paper.Panel(j % 3 == 0 ? Orange : Gold, Kraft, V(0, 0, .095f), head, tail, tail * 1.14f, head * 1.14f);
                if (j % 3 == 0) paper.Blade(head * 1.13f, head * 1.45f, V(-Sin(angle), Cos(angle)) * .12f, V(0, 0, -.1f), Red, Cream);
            }
            gates[i] = paper.Print(parent, "Wind hoop " + i, glow: .35f);
        }
        Camera.onPreRender += OpenSight;
        Shader.SetGlobalVector("_Reader", Vector4.zero);
        Shader.SetGlobalVector("_Friend", Vector4.zero);
        RenderSettings.fogStartDistance = 28;
        RenderSettings.fogEndDistance = 86;
    }
    void OpenSight(Camera eye)
    {
        if (eye != camera && eye != other) return;
        var actor = eye == a.eye ? a : b;
        if (actor.walker == null) return;
        Vector4 Window(Vector3 p)
        {
            var q = eye.WorldToScreenPoint(p);
            if (SystemInfo.graphicsUVStartsAtTop) q.y = Screen.height - q.y;
            float depth = eye.orthographic ? eye.orthographicSize : Max(1, q.z) * Tan(eye.fieldOfView * Deg2Rad * .5f);
            return new Vector4(q.x, q.y, q.z + .25f, eye.pixelHeight * .47f / depth);
        }
        Shader.SetGlobalVector("_Reader", Window(actor.walker.BodyPosition));
        Shader.SetGlobalVector("_Friend", Window(actor.walker.LampPosition));
    }
    Side Station(Camera eye, string dye, string edge)
    {
        paper.PoolRing(dye, V(0, .033f), 1, 1, .11f);
        for (int i = 0; i < 12; i++) paper.PoolRing(edge, V(0, .039f), .86f, .86f, .043f, i * PI / 6, .29f, 5);
        var floor = paper.Print(parent, "Fold location");
        paper.Sleeve(dye, edge, V(0, -.25f), V(0, .21f), .206f, .223f, 1, 8);
        for (int i = -1; i <= 1; i += 2) paper.Sleeve(Blue, Gold, V(0, i * .232f - .02f), V(0, i * .232f + .02f), .248f, .248f);
        paper.Rod(Gold, V(0, -.264f), V(0, -.386f), .016f);
        paper.Sleeve(Gold, Orange, V(0, -.53f), V(0, -.37f), .078f, .024f);
        paper.Seal(Cream, Core, V(0, -.03f, -.232f), .107f, .135f, .013f, 6);
        var light = paper.Print(floor, "Wayfinding lantern", V(0, 1.95f), glow: .42f);
        return new Side(eye, floor, light);
    }
    internal Camera Lens(bool firstPlayer) => firstPlayer ? a.eye : b.eye;
    void Frame(Side actor, bool fire, TandemScene state, int view, float dt)
    {
        var at = fire ? state.fire : state.water;
        var goal = fire ? state.fireGoal : state.waterGoal;
        float yaw = fire ? state.yawA : state.yawB;
        float air = fire ? state.fireAir : state.waterAir;
        int skin = fire ? state.fireSkin : state.waterSkin;
        if (skin != actor.skin)
        {
            actor.walker?.Dispose();
            actor.skin = skin;
            actor.last = at;
            var fig = PaperCast.Reader(skin);
            var costume = new PlayerProfile
            {
                version = 2,
                model = fig,
                avatarId = PlayerProfile.FigureToActorId(fig),
                equipped = fire ? Gear.Scarf | Gear.Lantern : Gear.Backpack | Gear.Scarf
            };
            actor.walker = new ExploreWalker(parent, actor.eye ? actor.eye : camera, Stage.Floors, settings.footfall, settings.run, outfit: costume);
            actor.walker.Accent(fire);
        }
        if (table != null && state.clear)
        {
            var centre = (state.fireGoal + state.waterGoal) * .5f;
            at = Vector3.Lerp(at, centre + V(fire ? -1.19f : 1.19f, 0, .169f), SmoothStep(0, 1, state.exit * 2));
        }
        if (actor.eye && !Sharing)
        {
            var eye = actor.eye;
            bool flat = view == 2;
            var pivot = at + Vector3.up * (.84f + air * .43f);
            float height = view == 0 ? 1.57f : view == 1 ? 6.3f : 16;
            float length = view == 0 ? 4.54f : view == 1 ? 7.2f : 2.8f;
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var seat = pivot + Vector3.up * height - forward * length;
            var aim = pivot + forward * (view == 0 ? .45f : .35f) - Vector3.up * .17f;
            if (!flat) actor.boom.Resolve(Stage.World, ref seat, pivot, ref aim, dt, view == 0);
            eye.orthographic = flat;
            eye.orthographicSize = 8.3f;
            if (!flat && (seat - pivot).magnitude < 2.3f)
            {
                seat = pivot + Vector3.up * 3.6f - forward * .56f;
                aim = pivot;
            }
            eye.fieldOfView = view == 0 ? 59 : 45;
            eye.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(aim - seat));
        }
        int remoteEmote = fire ? state.fireEmote : state.waterEmote;
        Vector3 stepDelta = at - actor.last;
        actor.walker.SetEmote(actor.emotes.Step(stepDelta.sqrMagnitude > 0.0001f, false, dt, remoteEmote));
        actor.walker.Draw(at, air, 0, stepDelta, state.chapter == 3, dt, null);
        if (table != null && state.clear && state.exit > .47f) actor.walker.FaceDinner(fire, state.exit);
        actor.last = at;
        actor.mark.position = goal;
        actor.mark.gameObject.SetActive(!state.clear && !state.waiting);
        actor.lantern.localPosition = V(0, 1.92f + Sin(state.time * 2.5f) * .097f);
        actor.lantern.localRotation = Quaternion.Euler(0, yaw, Sin(state.time * 2.3f) * 7);
    }
    internal void Draw(TandemDriver room)
    {
        var state = room.State;
        float dt = first ? 1 : Min(.06f, Time.deltaTime);
        first = false;
        if (dt <= 0) return;
        bool host = room.Hosting;
        Stage.MovePaper(host ? state.fire : state.water, dt, partner: local || host ? state.water : state.fire);
        bool dinner = story.At(state).kind == AfterClass.Activity.Supper && state.clear;
        Sharing = dinner || local && (state.waiting || state.clear) && (state.fire - state.water).sqrMagnitude < 32;
        if (local)
        {
            other.enabled = !Sharing;
            camera.rect = new Rect(0, 0, Sharing ? 1 : .5f, 1);
        }
        if (Sharing)
        {
            var mid = dinner ? (state.fireGoal + state.waterGoal) * .5f : (state.fire + state.water) * .5f;
            camera.orthographic = false;
            camera.fieldOfView = 48;
            camera.transform.position = mid + V(0, dinner ? 1.85f : 2.53f, dinner ? -3.84f : -5.86f);
            camera.transform.LookAt(mid + V(0, .36f, 0));
            if (dinner)
            {
                table ??= new LastTable(paper, parent);
                table.Reveal(mid, state.exit, state.time);
            }
        }
        Frame(a, true, state, room.View, dt);
        Frame(b, false, state, room.View, dt);
        bool flying = room.Story.At(state).kind == AfterClass.Activity.Flight && state.handed && !state.clear;
        if (local && !Sharing) Stage.World.ClearPaths(state.fire, camera.transform.position, state.water, other.transform.position, dt);
        else Stage.World.MakeWay(host ? state.fire : state.water, camera.transform.position, dt);
        plane.gameObject.SetActive(flying);
        for (int i = 0; i < gates.Length; i++) gates[i].gameObject.SetActive(flying && i >= state.gates);
        if (flying)
        {
            float u = state.primed;
            var direction = Vector3.ProjectOnPlane(state.waterGoal - launch, Vector3.up).normalized;
            var across = Vector3.Cross(Vector3.up, direction);
            Vector3 Glide(float f, float drift) => Vector3.Lerp(launch, state.waterGoal, f) +
                V(0, 1.58f + story.arcHeight * Sin(PI * f)) + across * drift;
            plane.position = Glide(u, state.drift);
            plane.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(-24 * Cos(PI * u), 0, -12 * state.drift);
            for (int i = 0; i < gates.Length; i++)
            {
                gates[i].position = Glide(story.ringU[i], story.ringX[i]);
                gates[i].rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, state.time * 15);
            }
            if (a.eye && u < 1)
            {
                var pivot = Glide(u, 0);
                var seat = pivot - direction * 5.35f + Vector3.up * 2.25f;
                a.eye.orthographic = false;
                a.eye.fieldOfView = 62;
                a.eye.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(pivot + direction * 2 - seat));
            }
        }
        int act = state.chapter * 2 + state.beat;
        if (previous != act) { Stage.PageSound(); previous = act; }
    }
    public void Dispose()
    {
        Camera.onPreRender -= OpenSight;
        a.Dispose(); b.Dispose(); paper.Dispose();
        if (other) other.enabled = false;
        if (camera) camera.rect = new Rect(0, 0, 1, 1);
        if (parent) Object.Destroy(parent.gameObject);
    }
}

internal sealed partial class ExploreWalker
{
    internal void FaceDinner(bool fire, float reveal)
    {
        if (paperCat != null) { paperCat.Act(Yeye.Pose.Joy); return; }
        if (embodied != null)
        {
            SetEmote(OpenCampus.Naiwa.MemeEmoteController.EvaluateMemePose(
                OpenCampus.Naiwa.MemeEmoteController.BellyLaughId, Time.time, SmoothStep(0, 1, (reveal - .47f) * 3)));
            return;
        }
        heading = course = LerpAngle(heading, fire ? -34 : 34, SmoothStep(0, 1, (reveal - .47f) * 3));
        root.rotation = Quaternion.Euler(0, heading, 0);
    }
    internal void Accent(bool fire)
    {
        if (paperCat != null || embodied != null || fire) return;
        if (figure == Figure.Doll && pleats[0] != null)
            foreach (var joint in pleats) Tint(joint.GetComponent<MeshRenderer>(), new Color(.66f, .76f, 1));
        // Re-ink only the cloth. The original face, hair and hands keep their own vertex colours.
        void InkFabric(Transform joint)
        {
            var mesh = paper.Editable(joint);
            var colours = mesh.colors32;
            for (int i = 0; i < colours.Length; i++)
            {
                var c = colours[i];
                if (c.r > 120 && c.g < c.r * .65f) colours[i] = Dye("416c9f");
            }
            mesh.colors32 = colours;
        }
        InkFabric(collar); InkFabric(ribbon);
    }
}

public partial class Letter
{
    CampusPairWorld pairWorld;
    internal ExploreStage WalkWorld(TandemDriver room)
    {
        if (pairWorld == null)
        {
            DisposeTandem();
            pairWorld = new CampusPairWorld(this, room.Local, room.Hosting, room.Story);
        }
        return pairWorld.Stage;
    }
    internal void FinishWalk() { pairWorld?.Dispose(); pairWorld = null; }
    internal void ShowWalk(TandemDriver room)
    {
        var s = room.State;
        float dusk = SmoothStep(0, 1, (s.chapter * 2 + s.beat) / 7f);
        float night = SmoothStep(0, 1, (dusk - .65f) / .35f);
        windowLight.color = Color.Lerp(Color.Lerp(stockLight, lowSun, dusk), nightLamp, night);
        windowLight.intensity = exposure * (1 - .26f * night);
        cam.backgroundColor = RenderSettings.fogColor = Color.Lerp(springHaze, snowHaze, night);
        canopy.SetColor("_High", Color.Lerp(autumnSky, inkSky, night));
        canopy.SetColor("_Horizon", cam.backgroundColor);
        Shader.SetGlobalFloat("_Sunset", dusk * (1 - night));
        Shader.SetGlobalFloat("_Evening", night);
        pairWorld.Draw(room);
    }
}
