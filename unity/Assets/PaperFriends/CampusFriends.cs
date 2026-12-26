using System;
using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using static CutStock;
using Object = UnityEngine.Object;

internal sealed partial class ExploreMode
{
    CampusFriends friends;

    partial void OnCompanionEnter() => friends = new CampusFriends(transform, trail, stage.World);

    partial void OnCompanionFrame(Vector3 position, float dt)
    {
        companionSpeech = friends.Frame(position, dt);
    }

    partial void OnCompanionExit() => friends?.Dispose();
}

// These visitors walk on the same sampled surfaces as the lantern, with no
// colliders, route nodes, save bits, or extra interaction keys of their own.
internal sealed class CampusFriends : IDisposable
{
    [Serializable]
    sealed class Notes
    {
        public float notice, greeting, rest, visible, slowWalk, roll, waddle;
        public string[] cat, camellia, field;
        public string ducks, fish;

        public static Notes Read()
        {
            var text = Resources.Load<TextAsset>("FriendsZh");
            if (!text) throw new InvalidOperationException("Missing lakeside annotations");
            var n = JsonUtility.FromJson<Notes>(text.text);
            if (n == null || n.notice <= 0 || n.greeting <= 0 || n.rest < n.greeting ||
                n.visible < n.notice || n.slowWalk <= 0 || n.roll <= 0 || n.waddle <= 0 ||
                n.cat?.Length != 2 || n.camellia?.Length != 2 || n.field?.Length != 2 ||
                string.IsNullOrWhiteSpace(n.ducks) || string.IsNullOrWhiteSpace(n.fish))
                throw new FormatException("Invalid lakeside annotations");
            return n;
        }
    }

    readonly ExploreWalkerPaper p = new();
    readonly Notes notes = Notes.Read();
    readonly Transform bay, farm;
    readonly EmbodiedActor orangeCat, dockCat, farmCat;
    readonly Mallard[] ducks = new Mallard[4];
    readonly PaperCarp[] fish = new PaperCarp[6];
    readonly ExploreTrail trail;
    readonly Campus world;
    Vector3 orangePos, dockPos, farmPos;
    bool initialized;
    float time, catWalk, dockWalk, farmWalk, hold, cooldown;
    int previous = -1, alternation;
    string speech;

    public CampusFriends(Transform parent, ExploreTrail trail, Campus world)
    {
        this.trail = trail;
        this.world = world;
        bay = Group(parent, title: "Ink Lake • a day out");
        farm = Group(parent, title: "Sunflower • a green visitor");
        bay.position = Campus.Sites[(int)CampusAtlas.Landmark.InkLake];
        farm.position = Campus.Sites[(int)CampusAtlas.Landmark.SunField];

        var catalog = EmbodimentBridge.Catalog;
        var loader = EmbodimentBridge.GlbLoader;
        orangeCat = new EmbodiedActor(bay, catalog.GetActorOrDefault("cat.orange"), loader);
        dockCat = new EmbodiedActor(bay, catalog.GetActorOrDefault("cat.snow"), loader);
        farmCat = new EmbodiedActor(farm, catalog.GetActorOrDefault("cat.inkwell"), loader);
        orangeCat.SyncAccessories(catalog.ResolveEquippedAccessories((int)Gear.Scarf));
        dockCat.SyncAccessories(catalog.ResolveEquippedAccessories((int)Gear.Scarf));
        farmCat.SyncAccessories(catalog.ResolveEquippedAccessories((int)Gear.Scarf));

        orangePos = Foot(bay, V(-2.025f, 0, -5.114f), V(-2.025f, 0, -5.114f));
        dockPos = Foot(bay, V(1.51f, 0, -5.219f), V(1.51f, 0, -5.219f));
        farmPos = Foot(farm, V(0f, 0, -5.528f), V(0f, 0, -5.528f));

        for (int i = 0; i < ducks.Length; ++i) ducks[i] = new Mallard(p, bay, i);
        for (int i = 0; i < fish.Length; ++i) fish[i] = new PaperCarp(p, bay, i);
    }

    Vector3 Foot(Transform site, Vector3 fallbackLocal, Vector3 desired)
    {
        var worldPoint = site.position + desired;
        if (!trail.Sample(worldPoint, out float h))
        {
            worldPoint = site.position + fallbackLocal;
            if (!trail.Sample(worldPoint, out h)) return fallbackLocal;
            desired = fallbackLocal;
        }
        desired.y = h - site.position.y;
        return desired;
    }

    static float Watch(Vector3 delta) => SmoothStep(1, 0, InverseLerp(.92f, 3.38f, delta.magnitude));

    // Hold each end of the walk so paws settle naturally.
    static float Sway(float t) => Clamp(1.205f * Sin(t), -1, 1);

    // A fixed-distance queue stays legible even when the whole family turns.
    static Vector3 Footpath(float distance, out float yaw)
    {
        const float half = 4.98f, bend = .46f, length = 2 * half + PI * bend;
        float q = Repeat(distance + half, 2 * length);
        int sign = q < length ? 1 : -1;
        q = Repeat(q, length);
        float a = Max(0, q - 2 * half) / bend;
        yaw = (sign > 0 ? 0 : 180) + Rad2Deg * a;
        float x = q <= 2 * half ? q - half : half + bend * Sin(a);
        return V(sign * x, 0, -6.391f + sign * bend * Cos(a));
    }

    static void StepCat(EmbodiedActor actor, Vector3 worldPos, Vector3 travel, Vector3 playerPos, float dt, bool snap)
    {
        Vector3 toPlayer = playerPos - worldPos;
        float gazeYaw = Atan2(-toPlayer.x, -toPlayer.z) * Rad2Deg;
        var frame = new ActorPoseFrame
        {
            position = worldPos,
            air = 0f,
            travel = travel,
            cameraYaw = gazeYaw,
            cameraPitch = 0f,
            night = false,
            riding = false,
            seated = 0f,
            lean = 0f,
            roomScale = 0.96f,
            emote = EmoteBonePose.Identity
        };
        actor.SetGazeTarget(playerPos + Vector3.up, Clamp01(1f - toPlayer.magnitude / 4f));
        actor.ApplyFrame(in frame, snap ? 1f : Max(0.0001f, dt));
    }

    public string Frame(Vector3 player, float dt)
    {
        time += dt;
        cooldown -= dt;
        hold -= dt;
        bool snap = !initialized;
        initialized = true;
        Show(bay, (player - bay.position).sqrMagnitude < notes.visible * notes.visible);
        Show(farm, (player - farm.position).sqrMagnitude < notes.visible * notes.visible);
        float nearest = notes.notice;
        bool inRange = false;
        int voice = -1;
        void Notice(int id, Vector3 delta, float scale = 1)
        {
            float distance = delta.magnitude * scale;
            if (id == previous && distance < notes.notice) inRange = true;
            if (distance >= nearest) return;
            nearest = distance;
            voice = id;
        }
        if (bay.gameObject.activeSelf)
        {
            Vector3 q = player - bay.position;
            float w = Watch(q - orangePos);
            catWalk += dt * notes.slowWalk * (1 - w);
            float x = Sway(catWalk);
            Vector3 nextOrange = Foot(bay, orangePos, V(-2.025f + .781f * x, 0, -5.114f - .156f * x));
            Vector3 orangeTravel = nextOrange - orangePos;
            orangePos = nextOrange;
            StepCat(orangeCat, bay.position + orangePos, orangeTravel, player, dt, snap);
            Notice(0, q - orangePos);

            float interest = Watch(q - dockPos);
            dockWalk += dt * notes.roll * (1 - interest);
            Vector3 nextDock = Foot(bay, dockPos, V(1.51f + .591f * Sway(dockWalk), 0, -5.219f));
            Vector3 dockTravel = nextDock - dockPos;
            dockPos = nextDock;
            StepCat(dockCat, bay.position + dockPos, dockTravel, player, dt, snap);
            Notice(1, q - dockPos);

            for (int i = 0; i < ducks.Length; ++i)
            {
                float distance = time * notes.waddle - .938f * i;
                Vector3 point = Foot(bay, ducks[i].Root.localPosition, Footpath(distance, out float yaw));
                float watch = Watch(q - point);
                ducks[i].Step(point, yaw, Sin(distance * 9), time, watch);
                Notice(3, q - point, 1.71f);
            }
            for (int i = 0; i < fish.Length; ++i)
            {
                float phase = time * .72f + Tau / 3 * (i / 2) + (i % 2);
                float sign = i % 2 == 0 ? -1 : 1;
                Vector3 point = V(sign * (2.296f + .588f * Cos(phase)), Campus.WaterLevel + .007f,
                    -1.96f + .805f * Sin(phase));
                float watch = Watch(q - point);
                float clearance = (q - point).magnitude;
                foreach (var swan in world.swans)
                    clearance = Min(clearance, (swan.localPosition - point).magnitude);
                point.y -= .21f * SmoothStep(1, 0, InverseLerp(.84f, 1.52f, clearance));
                fish[i].Swim(point, time + i, Rad2Deg * Atan2(-.805f * Cos(phase), -.588f * sign * Sin(phase)), watch);
                Notice(4, q - point, 1.67f);
            }
        }
        if (farm.gameObject.activeSelf)
        {
            Vector3 q = player - farm.position;
            float watch = Watch(q - farmPos);
            farmWalk += dt * notes.roll * (1 - watch);
            Vector3 nextFarm = Foot(farm, farmPos, V(.967f * Sway(farmWalk), 0, -5.528f));
            Vector3 farmTravel = nextFarm - farmPos;
            farmPos = nextFarm;
            StepCat(farmCat, farm.position + farmPos, farmTravel, player, dt, snap);
            Notice(2, q - farmPos);
        }
        if (!inRange) hold = 0;
        if (voice < 0)
        {
            previous = -1;
            return null;
        }
        if (hold <= 0 && (voice != previous || cooldown <= 0))
        {
            int line = alternation++ % 2;
            speech = voice switch
            {
                0 => notes.cat[line], 1 => notes.camellia[line], 2 => notes.field[line],
                3 => notes.ducks, _ => notes.fish
            };
            previous = voice;
            hold = notes.greeting;
            cooldown = notes.rest;
        }
        return hold > 0 ? speech : null;
    }

    public void Dispose()
    {
        orangeCat?.Dispose();
        dockCat?.Dispose();
        farmCat?.Dispose();
        p.Dispose();
        if (bay) Object.Destroy(bay.gameObject);
        if (farm) Object.Destroy(farm.gameObject);
    }
}
