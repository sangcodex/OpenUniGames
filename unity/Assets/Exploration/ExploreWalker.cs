using System;
using OpenCampus.Embodiment;
using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;

// The paper joints live under a separate root for this walk only.
internal sealed partial class ExploreWalker : IDisposable
{
    const float Hip = .374f, FootSpacing = .092f, SwingFrequency = 7.6f, SwingDrag = 4.7f;
    const float MaxSwing = 27, IntegrationStep = 1f / 90;
    const float TurnSpeed = 710, RestDelay = .81f, GlanceTime = 1.48f;
    readonly ExploreWalkerPaper paper = new();
    readonly Transform[] boots = new Transform[2], gaiters = new Transform[2];
    readonly Transform root, eye;
    readonly Footprints floors;
    const float CarrySpeed = 512, ArmReach = 2.08f, PalmRadius = .091f, FingerRadius = .06f;
    readonly Vector3 elbow;
    Vector3 guided;
    float unwind;
    readonly CampusAtlas.Site gate;
    readonly CampusSheet campus;
    readonly float footfall, walkingSpeed;
    Transform coat, hood, eyes, sprout, ribbon, freeArm, staff, cage, flame, tassel;
    Vector3 lastHook, handSpeed;
    Vector2 swing, angularSpeed;
    float phase, motion, time, fold;
    float heading, course, rest, shoulder, glance, grip;
    bool across;

    internal Vector3 KiteHand => embodied != null
        ? embodied.Sockets.GetSocket(SocketSlot.HandL).position
        : freeArm.TransformPoint(V(-.115f, -.17f, -.088f));

    internal Vector3 LampPosition => flame.position;
    internal bool Aboard { get; private set; }
    internal float Scale { get; private set; } = 1;
    internal Vector3 BodyPosition => embodied != null ? embodied.BodyCenter : Vector3.Lerp(coat.position, hood.position, .65f);
    internal bool FootDown { get; private set; }
    internal float Chime { get; private set; }
    internal float Effort { get; private set; }
    internal bool IsEmbodied3D => embodied != null;
    internal Vector3 ForwardDirection => embodied != null && embodied.Root ? -embodied.Root.forward : -root.forward;
    EmoteBonePose currentEmote = EmoteBonePose.Identity;

    internal void SetEmote(EmoteBonePose pose) => currentEmote = pose;

    internal ExploreWalker(Transform parent, Camera camera, Footprints floors, float footfall = .78f, float walkingSpeed = 2.62f, CampusSheet campus = null, Yeye storyActor = null, PlayerProfile outfit = null, bool sourceGeometry = false)
    {
        this.parentTransform = parent;
        root = Group(parent, title: "Lantern keeper");
        eye = camera ? camera.transform : parent;
        this.floors = floors;
        if (floors != null) actorSupport = ActorSupport;
        this.campus = campus;
        if (campus == null && floors != null)
        {
            gate = CampusAtlas.Current.site[(int)CampusAtlas.Landmark.FlightGate];
            treads = new ExploreTreads(root);
        }
        this.footfall = footfall;
        this.walkingSpeed = walkingSpeed;
        var profile = outfit ?? PlayerProfile.Current;
        figure = profile.model;
        var resolvedActor = profile.ResolveAvatarDefinition();
        bool usePaperClassmate = !sourceGeometry && resolvedActor == null && PaperCast.IsClassmate(figure);
        bool useEmbodied3D = !sourceGeometry && resolvedActor != null && !resolvedActor.isLegacyPaperDoll;
        if (!sourceGeometry && (!useEmbodied3D || usePaperClassmate)) paper.BindMaster(PaperCase.Read.student);
        if (usePaperClassmate)
        {
            BindClassmate();
        }
        else
        {
            FoldCoat();
            FoldHood();
        }
        gazeOrigin = eyes.localPosition;
        FoldScarf();
        satchel = FoldSatchel();
        if (flair) FitPack();
        FoldLantern();
        elbow = staff.localPosition;
        story = storyActor != null;
        costume = outfit;
        if (useEmbodied3D)
        {
            embodied = new EmbodiedActor(parent, resolvedActor, EmbodimentBridge.GlbLoader);
        }
        SelectFigure();
    }

    internal void Draw(Vector3 at, float air, float side, Vector3 travel, bool night, float dt, ExploreVoyage rider,
        float roomScale = 1, float? visitorYaw = null)
    {
        FootDown = false;
        Chime = 0;
        if (dt <= 0) return;
        bool snap = dt >= 1;
        Aboard = rider?.Riding ?? false;
        Scale = rider?.Size ?? roomScale;
        float crease = rider?.Crease ?? 0;
        root.localScale = V(1 - .35f * crease, 1 - .11f * crease, 1 + .09f * crease) * Scale;
        if (!snap) time += dt;
        var view = eye.forward;
        float cameraYaw = visitorYaw ?? Atan2(view.x, view.z) * Rad2Deg;
        travel.y = 0;
        float distance = travel.magnitude;
        float speed = distance / dt;
        bool moving = speed > .01f;
        if (snap || visitorYaw.HasValue) heading = course = cameraYaw;
        if (moving) course = Atan2(-travel.x, -travel.z) * Rad2Deg;
        if (Aboard) course = rider.Heading + 180;
        if (Aboard && snap) heading = course;
        rest = moving || snap ? 0 : rest + dt;
        float turn = DeltaAngle(heading, course) * (1 - Exp(-dt * 19));
        heading = Repeat(heading + Clamp(turn, -TurnSpeed * dt, TurnSpeed * dt), 360);
        float sidle = !Aboard && gate != null ? AtScreen(at) : 0;
        root.SetPositionAndRotation(at + Vector3.up * air, Quaternion.Euler(0, LerpAngle(heading, 90, sidle), 0));
        // Lead with the inside foot. Set the pack and the shoulders over that
        // foot while the recorded track continues through the slot.
        float edge = sidle > 0 ? gate.origin.x + gate.room.x - at.x : 0;
        var tuck = Vector3.right * (edge * sidle);
        float lift = SmoothStep(0, 1, air / .34f);
        float rate = speed / walkingSpeed;
        float step = moving ? Lerp(.27f, 1, rate * .58f) : 0;
        fold = Lerp(fold, side, snap ? 1 : 1 - Exp(-dt * 9));
        motion = Lerp(motion, step, 1 - Exp(-dt * 16));
        Effort = Lerp(Effort, Clamp01(rate * .5f), 1 - Exp(-dt * 10));
        float lean = Clamp(DeltaAngle(heading, course) / 76, -1, 1);
        float length = footfall * Clamp(Pow(rate, .63f), .59f, 1.48f);
        float next = phase + distance * PI / length;
        FootDown = air <= 0 && FloorToInt(next / PI + .5f) > FloorToInt(phase / PI + .5f);
        phase = Repeat(next, PI * 2);
        float weight = motion * (1 - lift);
        float stride = Sin(phase) * weight;
        float pedal = Cos(phase) * weight;
        float breath = Sin(time * 2.6f);

        // Alternating support and swing legs. Only a manual jump lifts the root.
        for (int i = 0; i < boots.Length; ++i)
        {
            float sign = i == 0 ? -1 : 1;
            float up = Max(0, sign * pedal);
            float reach = stride * sign;
            float x = FootSpacing * sign - lean * reach * .052f;
            float z = -.134f * reach + sign * lift * .09f;
            var foot = boots[i];
            foot.localPosition = V(x - reach * sidle * .069f, up * .085f + lift * (.08f + .034f * sign), z * (1 - sidle));
            if (sidle > 0) foot.position += tuck * .83f;
            foot.localRotation = Quaternion.Euler(up * reach * 23 + sign * lift * 21,
                lean * 29 - sign * 9, sign * lift * 8);
            if (floors != null && !Aboard && air < .23f) Plant(foot, at, up);
            if (Aboard)
            {
                float stepUp = rider.StepOver(i);
                foot.localPosition += V(sign * .06f * rider.Seated, stepUp * .19f + .105f * rider.Seated,
                                        -.13f * stepUp - .139f * rider.Seated);
                foot.localRotation *= Quaternion.Euler(-31 * stepUp - 44 * rider.Seated, 0, -sign * crease * 23);
            }
        }

        // The feet keep the last course. After a pause the eyes look back over one shoulder.
        float look = DeltaAngle(heading, cameraYaw);
        if (Abs(look) > 159) look = (glance < 0 ? -1 : 1) * Abs(look);
        float idle = SmoothStep(0, 1, (rest - RestDelay) / GlanceTime);
        float back = SmoothStep(0, 1, (Abs(look) - 103) / 63);
        float twist = look * Lerp(.083f * (1 - back), .209f, idle);
        shoulder = Lerp(shoulder, twist + fold * 11 + lean * 13, 1 - Exp(-dt * 11));
        float peek = Clamp(look * Lerp(.193f * (1 - back), .53f, idle), -64, 64);
        glance = Lerp(glance, peek + lean * 14 - fold * 8, 1 - Exp(-dt * 14));
        var body = V(pedal * .017f, Hip + breath * .004f - Abs(stride) * .013f, 0);
        body.y -= (rider?.Seated ?? 0) * .109f;
        coat.localPosition = body;
        if (sidle > 0) coat.position += tuck;
        float bend = 9 - motion * 13 - (rider?.Lean ?? 0) * 17 - crease * 36;
        coat.localRotation = Quaternion.Euler(V(bend, shoulder, stride * 3 + lean * 5) * (1 - sidle));
        coat.localScale = V(1, 1, 1 - .26f * sidle);
        GatherHem(root.position, dt);
        if (figure == Figure.Doll && paperCat == null && embodied == null && pleats[0] != null)
        {
            for (int i = 0; i < pleats.Length; i++)
            {
                float flick = Max(0, Sin(phase * 2 - i * .52f)) * weight;
                float rise = (flick * 27 + lift * 40 + motion * 7) * (1 - sidle) * (1 - crease);
                pleats[i].localRotation = Quaternion.Euler(-rise, (i + .5f) * 60, 0);
            }
        }
        float pitch = Asin(Clamp(-view.y, -1, 1)) * Rad2Deg;
        float front = Cos((look - shoulder - glance) * Deg2Rad);
        float tilt = pitch * (.16f + .54f * front);
        var upright = V(-bend, glance + (night ? -4 : 0), Sin(time * 2) * 2 + pedal * 3);
        if (Aboard || floors == null) hood.localRotation = Quaternion.Euler(upright + Vector3.right * tilt);
        float blink = Abs(Repeat(time + 1.3f, 4.7f) - 2.35f);
        eyes.localScale = V(1, SmoothStep(.09f, 1, blink / .095f), 1);
        if (flair) AnimateClassmate(stride, pedal, breath, lift, lean, sidle, dt);
        else
        {
            eyes.localPosition = gazeOrigin + V(-glance * .00039f, .009f * breath);
            sprout.localRotation = Quaternion.Euler(-7 + stride * 9, 0, 4 * breath - lean * 16 + 7 * pedal);
        }
        ribbon.localRotation = Quaternion.Euler(23 * breath, motion * 27, 14 * pedal - 11 * motion);
        freeArm.localRotation = Quaternion.Euler(stride * 53 - lift * 41, pedal * 8, -7 - lift * 39);
        if (Aboard)
            freeArm.localRotation *= Quaternion.Euler(0, 0, -rider.Reach * 98 + crease * 52);
        if (floors != null && !Aboard) ClearClothes(dt, upright * (1 - sidle), tilt * (1 - sidle), sidle);
        FitGaiters();
        if (embodied != null)
        {
            if (snap || moving || air > .005f || Aboard) actorSeat = null;
            if (actorSeat.HasValue && seatStudio != null) FindSeat(at);
            actorFrame = new ActorPoseFrame
            {
                position = at,
                air = air,
                travel = travel,
                cameraYaw = cameraYaw,
                cameraPitch = pitch,
                night = night,
                riding = Aboard,
                seated = rider?.Seated ?? 0f,
                lean = rider?.Lean ?? 0f,
                roomScale = Scale,
                support = indoors ? null : actorSupport,
                turnToCamera = actorSupport != null && !story,
                seat = actorSeat,
                seatYaw = seatYaw,
                emote = currentEmote
            };
            embodied.ApplyFrame(in actorFrame, dt);
            FootDown = embodied.FootDown;
            bool showNightLantern = (costume ?? PlayerProfile.Current).Wearing(Gear.Lantern) && night && !indoors;
            if (staff.gameObject.activeSelf != showNightLantern)
            {
                staff.gameObject.SetActive(showNightLantern);
            }
            staff.localScale = Vector3.one * (showNightLantern ? .62f : 1f);
            FollowHand();
        }
        else
        {
            staff.localScale = Vector3.one;
            if (paperCat != null)
            {
                coat.rotation = Quaternion.Euler(0, cameraYaw, 0);
                if (!story)
                {
                    paperCat.root.localScale = Vector3.one * (Scale * .76f);
                    paperCat.Draw(at, eye.rotation, air / Max(.01f, Scale * .76f), fold, phase, false, false, sidle);
                }
            }
        }
        HoldLantern(cameraYaw, stride, pedal, breath, lift, dt, snap);
        rightSleeve.localPosition = staff.localPosition;
        rightSleeve.localRotation = flair && !HasLantern
            ? Quaternion.Euler(-32 * stride, 8 * pedal, -62 + 7 * breath + 49 * lift)
            : staff.localRotation;
        if (!HasLantern) Chime = 0;
    }

    void HoldLantern(float cameraYaw, float stride, float pedal, float breath, float lift, float dt, bool snap)
    {
        // Roll the wrist at a profile view so the lamp clears the hood. Keep the same
        // hand and leave a dead band when the camera hovers on the changeover.
        float offset = DeltaAngle(cameraYaw, heading + shoulder);
        float side = Cos((offset + 16) * Deg2Rad);
        if (Abs(side) > .14f || snap) across = side < 0;
        float open = DeltaAngle(offset, across ? 180 : 0);
        float wrist = Clamp(open - Clamp(open, -31, 31), -46, 64);
        grip = Lerp(grip, wrist, 1 - Exp(-dt * 17));
        staff.localPosition = elbow;
        staff.localRotation = Quaternion.Euler(stride * -12, grip + pedal * 5 - fold * 9,
            2 * breath + stride * 5 + lift * 11 + fold * 8);
        float gathered = Aboard || gate == null ? 0 : GatherAtGate();
        SwingLantern(cameraYaw, 1 - gathered, dt, snap);
        // Feet and wrist unfold before a landing relinquishes control.
        // The lantern already hangs at full reach during those final frames.
        if (HasLantern && floors != null && gathered == 0 && (!Aboard || Scale > .54f)) GuardWindows(dt);
        else
        {
            guided = Vector3.zero;
            unwind = 0;
            if (gathered > 0) LiftOverStep(root.position, dt);
        }
    }

    // The gate uses its own two jambs. At the other buildings, measure the actual
    // hanging shade after the free swing, without feeding corrections into its spring.
    void GuardWindows(float dt)
    {
        var at = root.position;
        var natural = staff.TransformPoint(Hook);
        // Limit the combined shoulder and wrist rotation in world space. Their
        // separate local turns can add up to a single-frame swing past the face.
        var prior = guided;
        if (prior.sqrMagnitude > .01f) ReleaseArm(at, natural - at, dt);
        floors.Clearance(at, ArmReach, out var nearest, out var other);
        if (nearest == Vector3.zero) unwind = 0;
        else
        {
            var normal = nearest.normalized;
            if (other != Vector3.zero)
            {
                if (Vector3.Dot(normal, other.normalized) < -.95f && nearest.magnitude + other.magnitude < 1.78f)
                    AlongLane(at, normal, natural - at, prior, dt);
                ClearPane(at, at - other, other.normalized, natural);
            }
            ClearPane(at, at - nearest, normal, natural);
        }
        LiftOverStep(at, dt);
        ClearCorners(at);
        guided = staff.TransformPoint(Hook) - at;
    }

    // When there is too little room to swap sides, carry the lamp lengthwise.
    void AlongLane(Vector3 at, Vector3 normal, Vector3 natural, Vector3 prior, float dt)
    {
        var side = V(normal.z, 0, -normal.x);
        var actual = staff.TransformPoint(Hook) - at;
        if (prior.sqrMagnitude < .01f) prior = actual;
        if (Vector3.Dot(prior, side) < 0) side = -side;
        var cross = V(side.z, 0, -side.x);
        float want = 15 * Vector3.Dot(cross, natural.normalized);
        float now = Bearing(actual, cross, side);
        float target = MoveTowards(Bearing(prior, cross, side), want, CarrySpeed * dt);
        TurnArm(at, DeltaAngle(now, target));
        unwind = 0;
    }

    void ReleaseArm(Vector3 at, Vector3 natural, float dt)
    {
        float start = Atan2(natural.x, natural.z) * Rad2Deg;
        float change = DeltaAngle(start, Atan2(guided.x, guided.z) * Rad2Deg);
        if (Abs(change) > 40 && unwind * change < 0) change += 360 * unwind;
        else if (Abs(change) <= 40) unwind = 0;
        float correction = MoveTowards(change, 0, CarrySpeed * dt);
        guided = Vector3.zero;
        if (correction != 0) TurnArm(at, correction);
    }

    void ClearPane(Vector3 at, Vector3 wall, Vector3 normal, Vector3 natural)
    {
        var tip = staff.TransformPoint(Hook);
        var pole = tip - at;
        var palm = staff.TransformPoint(V(.187f, .046f, -.074f)) - at;
        var finger = staff.TransformPoint(V(.187f, .046f, -.137f)) - at;
        float space = Vector3.Dot(normal, at - wall);
        var cuff = staff.position - at;
        float shade = Max(.145f, .223f - Vector3.Dot(normal, flame.position - tip));
        if (Vector3.Dot(pole, normal) + space >= shade &&
            Vector3.Dot(cuff, normal) + space >= .071f &&
            Vector3.Dot(palm, normal) + space >= PalmRadius &&
            Vector3.Dot(finger, normal) + space >= FingerRadius) return;

        bool releasing = guided.sqrMagnitude > .01f && Vector3.Dot(natural - wall, normal) >= shade;
        // Intersect the allowed angles for the shade and both edges of the hand.
        var side = V(normal.z, 0, -normal.x);
        float yaw = Bearing(pole, side, normal);
        float limit = Arc(pole, shade - space);
        float a = DeltaAngle(yaw, Bearing(palm, side, normal));
        float b = DeltaAngle(yaw, Bearing(finger, side, normal));
        float hand = Arc(palm, PalmRadius - space), rim = Arc(finger, FingerRadius - space);
        float c = DeltaAngle(yaw, Bearing(cuff, side, normal));
        float sleeve = Arc(cuff, .071f - space);
        float low = Max(Max(-limit, -sleeve - c), Max(-hand - a, -rim - b));
        float high = Min(Min(limit, sleeve - c), Min(hand - a, rim - b));
        float target = Clamp(yaw, low, high);
        unwind = releasing ? Sign(yaw - target) : 0;
        TurnArm(at, target - yaw);
    }

    static float Bearing(Vector3 line, Vector3 side, Vector3 normal) =>
        Atan2(Vector3.Dot(line, side), Vector3.Dot(line, normal)) * Rad2Deg;

    static float Arc(Vector3 line, float clearance) =>
        Acos(Clamp(clearance / Max(.0001f, Sqrt(line.x * line.x + line.z * line.z)), -1, 1)) * Rad2Deg;

    void TurnArm(Vector3 at, float yaw)
    {
        var turn = Quaternion.Euler(0, yaw, 0);
        var upright = cage.rotation;
        staff.position = at + turn * (staff.position - at);
        staff.rotation = turn * staff.rotation;
        cage.rotation = upright;
        guided = staff.TransformPoint(Hook) - at;
    }

    // The 44 cm screen is narrower than a front-facing hood. Step sideways
    // on the same track and fold the tails in before the first paper edge.
    float AtScreen(Vector3 at)
    {
        var offset = at - gate.origin - gate.room;
        return SmoothStep(1, 0, InverseLerp(.70f, 1.41f, Abs(offset.z))) *
            SmoothStep(1, 0, InverseLerp(.24f, .50f, Abs(offset.x)));
    }

    // The outer sign and the inner folding screen have different openings. Carry the
    // lamp lengthwise between them, keeping the pole rigid and the handle upright.
    float GatherAtGate()
    {
        var door = gate.Entrance;
        var screen = gate.origin + gate.room;
        var at = root.position;
        float along = Max(door.z - at.z, at.z - screen.z);
        if (along >= 2.18f || Abs(at.x - door.x) >= 2.55f) return 0;
        float gather = SmoothStep(1, 0, InverseLerp(1.22f, 2.18f, along)) *
            SmoothStep(1, 0, InverseLerp(gate.volume.x, gate.volume.y, Abs(at.x - door.x)));
        if (gather <= 0) return GuardJamb(at, door, screen);

        float slit = SmoothStep(0, 1, InverseLerp(door.z + .93f, screen.z - .94f, at.z));
        float room = Lerp(.274f, .008f, slit);
        float centre = Lerp(door.x, screen.x, slit);
        var hand = staff.position;
        var tip = staff.TransformPoint(Hook);
        float x = Clamp(Clamp(tip.x, centre - room, centre + room) - hand.x, -.56f, .56f);
        float length = Sqrt(Hook.sqrMagnitude - x * x);
        var carry = V(x, length * .72f, -length * .694f);
        var align = Quaternion.FromToRotation(tip - hand, carry) * staff.rotation;
        staff.rotation = Quaternion.Slerp(staff.rotation, align, gather);
        return Max(gather, GuardJamb(at, door, screen));
    }

    // At the side of either opening, carry parallel to the wall on the walker's
    // side of the jamb. This adjustment leaves a straight passage unchanged.
    float GuardJamb(Vector3 at, Vector3 door, Vector3 screen)
    {
        bool inner = Abs(at.z - screen.z) + .45f < Abs(at.z - door.z);
        var edge = inner ? screen : door;
        float dx = at.x - edge.x, dz = at.z - edge.z;
        float away = Abs(dz) - (inner ? .18f : .63f);
        float side = SmoothStep(0, 1, InverseLerp(inner ? .21f : .41f, inner ? .44f : .68f, Abs(dx)));
        float close = side * SmoothStep(1, 0, InverseLerp(.77f, 1.04f, away)) *
            SmoothStep(1, 0, InverseLerp(2.04f, 2.55f, Abs(dx)));
        if (close <= 0) return 0;
        var line = staff.TransformPoint(Hook) - staff.position;
        // Bring the light back through the slit before sweeping it sideways.
        float sweep = inner && dz > 0 ? SmoothStep(0, 1, InverseLerp(.74f, 1, close)) : close;
        float x = Lerp(line.x, -Sign(dx) * .431f, sweep);
        float z = Lerp(line.z, Sign(dz) * .365f, close);
        var along = V(x, Sqrt(Max(.001f, Hook.sqrMagnitude - x * x - z * z)), z);
        staff.rotation = Quaternion.FromToRotation(line, along) * staff.rotation;
        return close;
    }

    void SwingLantern(float cameraYaw, float loose, float dt, bool snap)
    {
        var hook = staff.TransformPoint(Hook);
        if (snap)
        {
            handSpeed = Vector3.zero;
            swing = angularSpeed = Vector2.zero;
        }
        else
        {
            // Changes in grip velocity kick the pendulum. Short fixed substeps keep it
            // stable even when a map closes on a slow frame.
            var speed = Vector3.Lerp(handSpeed, (hook - lastHook) / dt, 1 - Exp(-dt * 14));
            var kick = speed - handSpeed;
            handSpeed = speed;
            var previous = swing;
            var priorSpeed = angularSpeed;
            angularSpeed += Vector2.ClampMagnitude(new Vector2(kick.z, -kick.x) * 33, 185);
            int count = Max(1, CeilToInt(dt / IntegrationStep));
            float step = dt / count;
            for (int i = 0; i < count; i++)
            {
                angularSpeed -= (swing * (SwingFrequency * SwingFrequency) + angularSpeed * SwingDrag) * step;
                swing = Vector2.ClampMagnitude(swing + angularSpeed * step, MaxSwing);
            }
            if (Vector2.Dot(previous, priorSpeed) > 0 && Vector2.Dot(swing, angularSpeed) <= 0)
                Chime = InverseLerp(5, MaxSwing, swing.magnitude) * loose;
        }
        lastHook = hook;
        float walk = Effort * motion * loose;
        cage.rotation = Quaternion.Euler(swing.x * loose, 0, swing.y * loose) *
            Quaternion.Euler(walk * 9 * Cos(phase), cameraYaw + grip * .27f,
                loose * 1.65f * Sin(time * 2.1f) + walk * 12 * Sin(phase - .8f));
        tassel.localRotation = Quaternion.Euler(angularSpeed.x * .064f, 0, angularSpeed.y * .067f + 4 * Sin(time * 3));
    }

    public void Dispose()
    {
        if (root)
        {
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }
        embodied?.Dispose();
        embodied = null;
        if (!story) paperCat?.Dispose();
        paper.Dispose();
    }
}
