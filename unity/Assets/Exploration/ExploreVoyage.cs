using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;
using Ride = ExploreRide;

internal sealed class ExploreVoyage : IDisposable
{
    [Serializable]
    internal sealed class Entry
    {
        public int seen, last, ride;
        public bool flying;
        public float heading;
        public Vector3 position, landing;
    }

    enum Phase { Foot, Raising, Journey, Approach, Folding }
    readonly ExploreAirspace sky;
    readonly ITravelTrail trail;
    readonly ExplorePass words;
    readonly Action pageSound, jumpSound;
    readonly ExploreCarriers craft;
    readonly Action<string> tell;
    readonly Entry entry = new();
    internal readonly ExploreFlightPlan Plan;

    Phase phase;
    Ride pending;
    Vector3 start, landing, goal;
    readonly List<Vector3> route = new();
    int waypoint;
    float cruise;
    Vector3 bookmark;
    bool finishOnFoot;
    float progress, speed, turn, angle, peak, duration, feedback, sway, elapsed;
    readonly float landingMargin;
    bool clearRoof;
    bool auto, doubleChime, boardChime;
    internal Ride Mode { get; private set; }
    internal bool Riding => Mode != Ride.Walk;
    internal bool Busy => Riding && phase != Phase.Journey;
    internal bool Airborne => Riding && Mode != Ride.Skiff;
    internal float UnfoldSide { get; private set; } = 1;
    internal float AboveGround => sky.Altitude(Position);
    internal float Heading { get; private set; }
    internal Vector3 Position { get; private set; }
    internal float Open { get; private set; }
    internal float Size { get; private set; } = 1;
    internal float Crease { get; private set; }
    internal float Lean => Riding ? Abs(speed) / Plan.speed[(int)Mode] : 0;
    internal float Reach => Mode == Ride.Canopy ? Open : Mode == Ride.Sword ? Open * .39f : 0;
    internal bool Rowing => Mode == Ride.Skiff && !Busy && Abs(speed) > .035f;
    internal float Seated => Mode is Ride.Crane or Ride.Plane ? Mounted : 0;
    internal bool Calling => Mode == Ride.Sword && elapsed < Plan.entrance[(int)Mode] * .46f;
    internal bool CanSkip => phase == Phase.Raising && (entry.seen & (1 << (int)Mode)) != 0;
    internal float Mounted => InverseLerp(1, Plan.folded, Size);
    internal float Manifold => phase == Phase.Raising ? Ease(0, .34f, progress) :
        phase == Phase.Folding ? 1 - Ease(.5f, 1, progress) : Riding ? 1 : 0;
    internal bool Showing => phase == Phase.Raising;
    internal bool Folding => phase == Phase.Folding;
    internal float Progress => progress;
    internal Vector3 Base => start;
    internal float Nose => Folding ? 0 : phase == Phase.Approach ? 1 - Ease(.24f,.88f,progress) : 1;
    internal string Hint => phase switch
    {
        Phase.Raising when Mode == Ride.Canopy => progress < .57f ? words.rise : words.jump,
        Phase.Raising => words.boarding[(int)Mode],
        Phase.Approach or Phase.Folding => Mode == Ride.Skiff ? words.feet : words.landing,
        _ when auto => words.track,
        _ when Mode == Ride.Skiff => words.water,
        _ when Mode == Ride.Canopy => words.glide,
        _ => words.air
    };
    float Radius => Plan.radius[(int)Mode] + Size * Plan.radius[0];
    static float Ease(float a, float b, float u) => SmoothStep(0, 1, InverseLerp(a, b, u));
    static Vector3 Forward(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    internal ExploreVoyage(Transform root, Letter.ExploreStage stage, ExploreTrail trail,
        ExploreFlightPlan plan, ExplorePass words, Action<string> tell)
        : this(root, trail, new ExploreAirspace(stage.World, trail, plan), stage.World.boat,
            plan, words, tell, stage.PageSound, stage.JumpSound) { }

    internal ExploreVoyage(Transform root, ITravelTrail trail, ExploreAirspace sky, Transform boat,
        ExploreFlightPlan plan, ExplorePass words, Action<string> tell, Action pageSound, Action jumpSound)
    {
        Plan = plan;
        // A change of ride can start as soon as the walker unfolds. Reserve
        // enough room for the widest wing, even when returning from a save.
        for (int i = 1; i < plan.radius.Length; i++)
            landingMargin = Max(landingMargin, plan.radius[i] + plan.folded * plan.radius[0]);
        this.pageSound = pageSound;
        this.jumpSound = jumpSound;
        this.trail = trail;
        this.words = words;
        this.tell = tell;
        this.sky = sky;
        craft = new ExploreCarriers(root, boat, plan);
    }

    internal Entry Snapshot()
    {
        entry.ride = (int)Mode;
        entry.flying = Airborne;
        entry.heading = Heading;
        entry.position = Riding ? Position : trail.Position;
        if (phase == Phase.Journey && sky.Dry(Position, out var foot)) landing = foot;
        entry.landing = Riding ? landing : trail.Position;
        return entry;
    }

    internal void Resume(ExploreArchive.Entry saved) =>
        Resume(saved?.passage, saved?.edition == CampusAtlas.Current.edition);

    internal void Resume(Entry old, bool current)
    {
        if (old == null) return;
        entry.seen = old.seen & 62;
        entry.last = (uint)old.last < Plan.radius.Length ? old.last : 0;
        if (old.ride == 0) return;
        bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z) && sky.Within(p, 0);
        var p = old.position;
        if (current && old.ride > 0 && old.ride < Plan.radius.Length && float.IsFinite(old.heading) && Finite(p) &&
            Finite(old.landing) && sky.Dry(old.landing, out var dry) &&
            Abs(dry.y - old.landing.y) <= ExploreGround.MaxRiser)
        {
            float radius = Plan.radius[old.ride] + Plan.folded * Plan.radius[0];
            bool inAir = old.ride != (int)Ride.Skiff;
            if (old.flying == inAir && (entry.seen & (1 << old.ride)) != 0 &&
                (inAir ? p.y >= sky.Highest(p, old.heading, (Ride)old.ride) + Plan.nearHeight && p.y <= Plan.ceiling && sky.Within(p, radius)
                       : sky.Water(p, old.heading) && (Abs(p.y-sky.Deck(p))<ExploreGround.Stride ||
                             Abs(p.y-Plan.waterline)<.001f)))
            {
                Mode = (Ride)old.ride;
                phase = Phase.Journey;
                elapsed = Plan.entrance[old.ride];
                if (!inAir) p.y=sky.Deck(p);
                Position = p;
                landing = dry;
                Heading = Repeat(old.heading, 360);
                progress = Open = 1;
                Size = Plan.folded;
                return;
            }
        }
        if (current && Finite(p) && Landing(p, out var safe)) trail.Land(safe);
        tell(words.recover);
    }

    internal bool Choose(Ride ride, float bearing)
    {
        if (Busy || Mode == ride || !Allowed(ride)) return false;
        if (!Riding) return Launch(ride, bearing);
        if (ride == Ride.Skiff && !sky.Board(Position, out _)) { tell(words.nearWater); return false; }
        return Approach(ride);
    }

    bool Allowed(Ride ride) => (uint)ride < Plan.radius.Length;

    bool Launch(Ride ride, float bearing)
    {
        if (ride == Ride.Walk || !Allowed(ride)) return false;
        start = trail.Position;
        if (ride != Ride.Skiff && sky.Sheltered(start)) { tell(words.indoors); return false; }
        if (ride == Ride.Skiff)
        {
            if (!sky.Board(start, out goal, out bearing)) { tell(words.nearWater); return false; }
            if (!sky.OpenSky(start, .25f))
            { tell(words.sheltered); return false; }
        }
        else
        {
            float margin = Plan.radius[(int)ride] + Plan.folded * Plan.radius[0];
            if (!sky.Unfold(start, bearing, ride, out float side)) { tell(words.sheltered); return false; }
            UnfoldSide = side;
            goal = start;
            goal.y = Plan.takeoff[(int)ride];
            if (ride == Ride.Canopy)
            {
                goal.y = Plan.platform;
                var ahead = goal + Forward(bearing) * 2.72f;
                if (sky.Corridor(goal, ahead, margin) < goal.y - Plan.nearHeight) goal = ahead;
            }
        }
        trail.Cancel();
        Position = landing = start;
        entry.last = (int)ride;
        Heading = Repeat(bearing, 360);
        Mode = ride;
        phase = Phase.Raising;
        progress = elapsed = Open = turn = speed = sway = 0;
        auto = boardChime = doubleChime = false;
        return true;
    }

    internal float StepOver(int leg)
    {
        if (!Riding || Mode == Ride.Canopy) return 0;
        float u = phase == Phase.Raising ? progress : phase == Phase.Folding ? 1 - progress : 1;
        float foot = InverseLerp(.24f + leg * .13f, .53f + leg * .14f, u);
        return Sin(PI * foot);
    }

    void Gather(float amount)
    {
        Size = Lerp(1, Plan.folded, amount);
        Crease = Sin(PI * amount);
    }

    internal static Vector3 BankStep(Vector3 from, Vector3 to, float u, bool boarding, out float folded)
    {
        float hop = boarding ? Ease(.18f,.9f,u) : Ease(.06f,.85f,u);
        folded = boarding ? Ease(.29f,.64f,u) : 1-Ease(.16f,.91f,u);
        float arc = boarding ? .84f : .89f;
        return Vector3.Lerp(from,to,hop)+Vector3.up*(Sin(PI*hop)*arc);
    }

    void Raise(Keyboard keys, float dt)
    {
        bool skip = CanSkip && keys != null && keys.enterKey.wasPressedThisFrame;
        progress = skip ? 1 : Min(1, progress + dt / Plan.entrance[(int)Mode]);
        float u = progress;
        float fold = Ease(.29f,.64f,u);
        if (Mode == Ride.Canopy)
        {
            float hop = Ease(.48f, .81f, u);
            float rise = Ease(.02f, .45f, u);
            Position = Vector3.Lerp(start, goal, hop);
            Position = V(Position.x, Lerp(start.y, goal.y, rise) + 1.08f * Sin(PI * hop), Position.z);
            Open = Ease(.64f, .91f, u);
            Gather(Ease(.38f,.63f,u));
        }
        else if (Mode == Ride.Skiff)
        {
            Open = Ease(.01f,.7f,u);
            Position = BankStep(start,goal,u,true,out float boarding);
            Gather(boarding);
        }
        else
        {
            Open = Ease(Mode == Ride.Sword ? .16f : .02f,.55f,u);
            Gather(fold);
            float step = Sin(PI * Ease(.31f,.68f,u));
            Position = Vector3.Lerp(start, goal, Ease(.62f,1,u)) +
                       Vector3.up * (.36f * Mounted + .4f * step) * (1 - Ease(.68f,1,u));
        }
        if (!boardChime && u >= .23f) { boardChime = true; pageSound(); }
        if (!doubleChime && u >= .64f) { doubleChime = true; jumpSound(); }
        if (u < 1) return;
        phase = Phase.Journey;
        entry.seen |= 1 << (int)Mode;
        if (Mode == Ride.Canopy) speed = Plan.speed[(int)Mode] * .74f;
    }

    bool Landing(Vector3 from, out Vector3 foot)
    {
        if (Mode == Ride.Skiff) return sky.Disembark(from,landing,out foot,landingMargin);
        return sky.Nearest(from, out foot, landingMargin) ||
               sky.Nearest(from, out foot, Airborne ? Radius : .26f);
    }

    bool Approach(Ride next, bool atBookmark = false)
    {
        // When landing over a channel, prefer a shore with a clear path to
        // the water, so that the next boarding arc cannot clip a bench.
        var destination = landing;
        bool atStop = atBookmark && sky.Dry(Position, out destination);
        bool mooring = !atStop && Airborne && sky.Afloat(Position) &&
                       sky.Nearest(Position, out destination, landingMargin, launch: true);
        if (!atStop && !mooring && !Landing(Position, out destination))
        {
            tell(Mode==Ride.Skiff ? words.paddle : words.sheltered);
            return false;
        }
        float roof = Mode == Ride.Skiff ? 0 : sky.Corridor(Position,destination,Radius);
        if (roof + Plan.nearHeight > Plan.ceiling)
        {
            tell(words.rim);
            return false;
        }
        landing = destination;
        peak = Max(Position.y, roof + Plan.nearHeight);
        clearRoof = roof > 0;
        start = Position;
        var delta = landing - start;
        delta.y = 0;
        angle = delta.sqrMagnitude > .01f ? Atan2(delta.x,delta.z)*Rad2Deg : Heading;
        duration = Mode == Ride.Skiff ? Plan.approach : Plan.approach +
                   (peak - start.y + peak - landing.y + delta.magnitude) / Plan.riser;
        phase = Phase.Approach;
        pending = next;
        finishOnFoot = atBookmark && (bookmark-landing).sqrMagnitude > .01f;
        progress = turn = speed = 0;
        auto = false;
        return true;
    }

    void Arrive(float dt)
    {
        progress = Min(1, progress + dt / duration);
        float u = progress;
        if (phase == Phase.Approach)
        {
            if (Mode != Ride.Skiff) Heading = MoveTowardsAngle(Heading, angle, 155 * dt);
            float slide = Ease(.18f, clearRoof ? .43f : .67f, u);
            var p = Vector3.Lerp(start, landing, slide);
            if (Mode == Ride.Skiff)
            {
                Position = start;
            }
            else
            {
                float high = Lerp(start.y, peak, Ease(0, .18f, u));
                p.y = Lerp(high, landing.y + .48f, Ease(clearRoof ? .43f : .28f, 1, u));
                if (slide < 1) p.y = Max(p.y, sky.Roof(p, Radius) + Plan.nearHeight);
                Position = p;
            }
            if (u < 1) return;
            phase = Phase.Folding;
            progress = 0;
            start = Position;
            duration = Plan.stow;
            pageSound();
            return;
        }

        if (Mode == Ride.Skiff)
        {
            Position = BankStep(start,landing,u,false,out float disembarking);
            Gather(disembarking);
        }
        else
        {
            var hop = Ease(.06f,.85f,u);
            float arc = Mode == Ride.Canopy ? 0 : .25f;
            Position = Vector3.Lerp(start,landing,hop)+Vector3.up*(arc*Sin(PI*hop));
            Gather(1-Ease(.16f,.91f,u));
        }
        Open = 1 - Ease(.11f,.96f,u);
        if (u < 1) return;
        trail.Land(landing);
        craft.Stow();
        Mode = Ride.Walk;
        phase = Phase.Foot;
        Size = 1;
        Crease = 0;
        // A bookmark can be under an awning or on a narrow footbridge.
        // Stow on the nearest dry patch and walk the remaining metres.
        if (finishOnFoot)
        {
            finishOnFoot=false;
            tell(trail.Aim(bookmark) ? words.lastSteps : words.stowed);
        }
        else if (pending == Ride.Walk) tell(words.stowed);
        else Launch(pending, Heading);
        pending = Ride.Walk;
    }

    internal bool Aim(Vector3 point)
    {
        if (Busy || !Airborne || Mode == Ride.Canopy || !sky.Nearest(point, out var target, Radius)) return false;
        bookmark=point;
        waypoint=0;
        auto=sky.Route(Position,target,Radius,route,out cruise);
        return auto;
    }

    void HintOnce(string text)
    {
        if (feedback > 0) return;
        tell(text);
        feedback = Plan.approach;
    }

    void Follow(float dt)
    {
        // Climb before banking. Follow each checked segment exactly instead
        // of cutting across a courtyard or flying out of bounds on a turn.
        Vector3 p=Position;
        var d=route[waypoint]-p;
        d.y=0;
        float length=d.magnitude;
        float yaw=length>.0001f ? Atan2(d.x,d.z)*Rad2Deg : Heading;
        float heading=MoveTowardsAngle(Heading,yaw,Plan.turn[(int)Mode]*dt);
        p.y=MoveTowards(p.y,Max(p.y,cruise),Plan.riser*dt);
        if (sky.Highest(p,heading,Mode)+Plan.nearHeight<=p.y+.001f) Heading=Repeat(heading,360);
        turn=0;
        speed=MoveTowards(Abs(speed),Plan.speed[(int)Mode],2*Plan.speed[(int)Mode]*dt);
        if (p.y<cruise || Abs(DeltaAngle(Heading,yaw))>.01f)
        {
            speed=0;
            Position=p;
            if (p.y>=cruise && Abs(DeltaAngle(Heading,heading))>.01f)
            {
                auto=false;
                HintOnce(words.detour);
            }
            return;
        }
        speed=Min(speed,Sqrt(4*Plan.speed[(int)Mode]*length));
        float step=Min(length,speed*dt);
        int slices=Max(1,CeilToInt(step/Plan.sweep));
        for (int i=1;i<=slices;i++)
        {
            Vector3 next=p+d*(length>0 ? step*i/(length*slices) : 0);
            if (!sky.Within(next,Radius) || sky.Highest(next,Heading,Mode)+Plan.nearHeight>next.y+.001f)
            {
                auto=false;
                speed=0;
                HintOnce(words.detour);
                return;
            }
            Position=next;
        }
        if (step<length) return;
        if (++waypoint<route.Count) return;
        auto=false;
        speed=0;
        Approach(Ride.Walk,true);
    }

    void Sail(Keyboard k, float dt)
    {
        int id = (int)Mode;
        float thrust = 0, steer = 0, lift = 0;
        bool fast = false;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) thrust++;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) thrust--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) steer++;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) steer--;
            if (k.spaceKey.isPressed) lift++;
            if (k.ctrlKey.isPressed) lift--;
            fast = k.shiftKey.isPressed;
        }
        if (steer != 0 || thrust != 0 || lift != 0) auto = false;
        if (auto) { Follow(dt); return; }
        bool plane = Mode == Ride.Plane;
        bool chute = Mode == Ride.Canopy;
        float drive = thrust * (fast ? Plan.boost : 1);
        if (Mode==Ride.Skiff && thrust!=0) drive*=sky.RowingPace(Position,Forward(Heading)*Sign(thrust));
        if (chute) drive = thrust < 0 ? .08f : thrust > 0 ? fast ? Plan.boost : 1 : .53f;
        turn = Lerp(turn, Plan.turn[id] * steer, 1 - Exp(-dt * (plane ? 4 : 11)));
        float proposed = Repeat(Heading + turn * dt, 360);
        if (Airborne ? sky.Highest(Position, proposed, Mode) + Plan.nearHeight <= Position.y + .001f :
            sky.Water(Position, proposed)) Heading = proposed;
        else turn = 0;
        speed = Lerp(speed, Plan.speed[id] * drive, 1 - Exp(-dt * (plane ? 3.25f : 8)));
        if (Abs(speed) < .004f) speed = 0;
        var p = Position;
        float minimum = sky.Highest(p, Heading, Mode) + Plan.nearHeight;
        if (chute)
        {
            float sink = Plan.fall * (lift < 0 ? 3.7f : lift > 0 ? .54f : 1);
            p.y = Max(minimum, p.y - sink * dt);
            if (p.y <= minimum + .01f)
            {
                Position = p;
                Approach(Ride.Walk);
                return;
            }
        }
        else if (Airborne)
        {
            float rise = Plan.riser * lift * dt;
            p.y = Clamp(p.y + rise, minimum, Plan.ceiling);
            if (lift < 0 && p.y <= minimum)
            {
                Position = p;
                Approach(Ride.Walk);
                return;
            }
        }
        var drift = Forward(Heading) * (speed * dt);
        int steps = Max(1, CeilToInt(drift.magnitude / Plan.sweep));
        for (int i = 0; i < steps; ++i)
        {
            var next = p + drift / steps;
            bool edge = !sky.Within(next, Radius);
            if (Mode == Ride.Skiff && !sky.Water(next, Heading, out bool yielding))
            {
                Position = p;
                speed=0;
                if (yielding) HintOnce(words.geese);
                else Approach(Ride.Walk);
                return;
            }
            if (edge || Airborne && sky.Highest(next, Heading, Mode) + Plan.nearHeight > p.y + .001f)
            {
                auto = false;
                if (plane) { speed *= -.58f; sway = 1; }
                else speed = 0;
                HintOnce(edge ? words.rim : plane ? words.bounce : words.detour);
                break;
            }
            p = next;
        }
        Position = p;
    }

    internal void Step(Keyboard keys, float dt)
    {
        elapsed += dt;
        feedback -= dt;
        sway = MoveTowards(sway, 0, dt * 2.5f);
        if (phase == Phase.Raising) Raise(keys, dt);
        else if (phase == Phase.Journey) Sail(keys, dt);
        else Arrive(dt);
    }

    internal void Draw(ExploreWalker walker, float jump, Vector3 delta, bool night, float dt, Vector3? overWater = null)
    {
        if (!Riding)
        {
            walker.Draw(overWater ?? trail.Position, jump, trail.Side, delta, night, dt, this);
            return;
        }
        var seat = craft.Pose(this, phase == Phase.Folding ? start : goal, elapsed, turn, speed, sway);
        walker.Draw(seat, 0, 0, Vector3.zero, night, dt, this);
    }

    public void Dispose()
    {
        craft.Dispose();
    }
}
