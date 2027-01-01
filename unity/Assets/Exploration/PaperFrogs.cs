using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using static ExploreJournal;
using Hop = Letter.PaperHop;

internal sealed partial class PaperFrogs : IDisposable
{
    enum Pair { Away, Following, Waiting, Together }
    const float ReplyDelay = 1.25f, RestTime = 8;
    readonly ExploreWalkerPaper paper = new();
    readonly Transform root;
    readonly PaperFrog jade, coral;
    readonly HopMarks marks;
    readonly Letter.ExploreStage stage;
    readonly ExploreTrail trail;
    readonly Hop hop;
    readonly ExploreWords words;
    readonly Texture2D stock = Resources.Load<Texture2D>("Stationery/CardStock");
    readonly Texture2D tape = Resources.Load<Texture2D>("Stationery/TapeStrip");
    readonly bool reduced;
    readonly Vector3 invitation;
    Pair pair;
    Vector3 launch, landing, left, right;
    float clock, rest, launched, lastNote = -30, yaw;
    ExploreWords.Note letter, lastRead;
    string heading;
    float lakeHintUntil, focusUntil;
    bool shared, returned, waterAhead;
    internal float Air { get; private set; }
    internal float Wing { get; private set; }
    bool Resting => pair is Pair.Waiting or Pair.Together;
    internal bool Reading => letter != null && Resting && !hop.Active;
    internal bool InTandem => pair == Pair.Following && shared;
    internal bool Together => pair == Pair.Together;
    internal bool Focused => clock < focusUntil;
    internal bool Lily => waterAhead || hop.Crossing.HasValue;

    internal PaperFrogs(Transform parent, Letter.ExploreStage stage, ExploreTrail trail, Hop hop,
        ExploreWords words, bool reduced)
    {
        this.stage = stage;
        this.trail = trail;
        this.hop = hop;
        this.words = words;
        this.reduced = reduced;
        root = Group(parent, title: "Wait one hop");
        jade = new PaperFrog(paper, root, false);
        coral = new PaperFrog(paper, root, true);
        marks = new HopMarks(paper, root, reduced);
        invitation = trail.Preview(V(-1, 0, -.16f).normalized, 1.29f);
        Stow();
    }

    internal void Stow()
    {
        pair = Pair.Away;
        jade.Root.gameObject.SetActive(false);
        coral.Root.gameObject.SetActive(false);
        marks.Hide();
        Air = Wing = 0;
        waterAhead = false;
        focusUntil = 0;
    }

    internal void Step(Hop.Beat beat, Vector3 before, Vector3 foot, HopAim? aim, float bearing, float dt)
    {
        clock += dt;
        var plan = aim?.Skip;
        waterAhead = plan.HasValue;
        if (lakeHintUntil == 0 && (foot - Campus.Sites[(int)CampusAtlas.Landmark.InkLake]).sqrMagnitude < 49)
            lakeHintUntil = clock + 7;
        UpdatePair(beat, before, foot, bearing, dt);
        marks.Step(hop, foot, aim, clock, dt);
        if (hop.Direction.sqrMagnitude > .001f)
            yaw = MoveTowardsAngle(yaw, Atan2(hop.Direction.x, hop.Direction.z) * Rad2Deg, dt * 950);
        else if (hop.Aiming) yaw = MoveTowardsAngle(yaw, bearing + 180, dt * 950);
        Air = hop.Height;
        if (hop.Fold > .1f || Reading) focusUntil = clock + .42f;
        var gate = CampusAtlas.Current.site[(int)CampusAtlas.Landmark.FlightGate];
        var local = gate.Local(foot);
        float near = InverseLerp(11, 5, local.magnitude);
        float spring = hop.Aiming ? hop.Charge * 7 : -11 * Sin(PI * hop.Progress);
        Wing = reduced ? 0 : Lerp(Wing, near * spring, 1 - Exp(-dt * 13));
        float size = Resting ? SmoothStep(1, 0, InverseLerp(RestTime - .55f, RestTime, rest)) : 1;
        float arch = SmoothStep(0, 1, InverseLerp(2.8f, .52f, Abs(local.z))) *
                     InverseLerp(1.7f, .6f, Abs(Abs(local.x) - gate.door.x));
        ShowJade(foot, bearing, size, arch, gate.RoomWeight(foot));
        ShowCoral(foot, bearing, size, arch, plan);
    }

    void UpdatePair(Hop.Beat beat, Vector3 before, Vector3 foot, float bearing, float dt)
    {
        if (beat == Hop.Beat.Launch)
        {
            launch = pair == Pair.Away ? before : coral.Root.position - V(0, .05f);
            if (pair == Pair.Away && hop.Direction == Vector3.zero)
            {
                var facing = Quaternion.Euler(0, bearing, 0);
                launch = RestSpot(facing, 1);
                if ((launch - before).sqrMagnitude < .75f) launch = RestSpot(facing, -1);
            }
            launched = clock;
            shared = Together;
            returned = false;
            pair = Pair.Following;
            marks.Burst(before);
        }
        if (beat == Hop.Beat.Bounce)
        {
            launch = foot;
            returned = hop.Crossing.Value.Bank == hop.Crossing.Value.Start;
            launched = clock - .25f;
            shared = false;
            marks.Burst(foot);
        }
        if (beat is Hop.Beat.Fold or Hop.Beat.Settle)
        {
            marks.Burst(foot);
            if (pair == Pair.Following)
            {
                landing = foot;
                var facing = Quaternion.Euler(0, bearing, 0);
                left = RestSpot(facing, -1);
                right = RestSpot(facing, 1);
                int site = CampusAtlas.Current.Nearest(landing);
                var message = returned ? words.homeNote : words.frogNotes[site];
                letter = beat == Hop.Beat.Settle && (message != lastRead || clock - lastNote > 30) ? message : null;
                if (letter != null) heading = words.replyHop + "   /   " + words.sites[site];
                rest = 0;
                pair = Pair.Waiting;
            }
        }
        if (!hop.Active && Resting)
        {
            rest += dt;
            if ((landing - foot).sqrMagnitude > 4 || rest > RestTime)
            {
                pair = Pair.Away;
            }
            else if (pair == Pair.Waiting && rest > ReplyDelay)
            {
                pair = Pair.Together;
                if (letter != null)
                {
                    lastRead = letter;
                    lastNote = clock;
                    stage.PageSound();
                }
            }
        }
    }

    void ShowJade(Vector3 foot, float bearing, float size, float arch, float slit)
    {
        bool perched = hop.Fold > 0;
        bool peeking = pair == Pair.Away && launched == 0 && !hop.Active && clock > .7f && clock < 10 &&
                       (invitation - foot).sqrMagnitude is > .45f and < 4;
        bool visible = perched || (Resting && !hop.Active) || peeking;
        if (jade.Root.gameObject.activeSelf != visible) jade.Root.gameObject.SetActive(visible);
        if (peeking)
        {
            float t = Repeat(clock - .7f, 2.6f);
            float bounce = reduced ? 0 : Sin(PI * InverseLerp(.4f, .98f, t));
            float open = Min(1, Min(clock - .7f, 10 - clock) * 3);
            jade.Pose(open, InverseLerp(.1f, .4f, t) * InverseLerp(.52f, .4f, t), bounce, clock);
            jade.Root.SetPositionAndRotation(invitation + V(0, .04f + .42f * bounce), Quaternion.Euler(0, 121, 0));
            jade.Root.localScale = Vector3.one * (.67f * open);
        }
        else if (perched)
        {
            float press = hop.Aiming ? hop.Charge : 0;
            float stretch = hop.Leaping ? Sin(hop.Progress * PI) : 0;
            jade.Pose(hop.Fold, press, stretch, clock);
            float tuck = Max(.58f * arch, slit);
            if (hop.Leaping) Air *= 1 - .5f * arch;
            jade.Root.SetPositionAndRotation(foot + V(0, Air + .035f), Quaternion.Euler(0, yaw, 0));
            jade.Root.localScale = V(1 - .64f * tuck, 1, 1 - .36f * tuck) * hop.Fold;
            Air += (jade.BackHeight + .035f) * hop.Fold;
        }
        else if (visible)
        {
            float t = Clamp01(rest / .42f);
            float arc = Sin(PI * t);
            var p = Vector3.Lerp(landing, left, t) + V(0, .04f + .45f * arc);
            jade.Root.SetPositionAndRotation(p, Quaternion.Euler(0, LerpAngle(yaw, bearing + 125, t), 0));
            jade.Root.localScale = Vector3.one * (Lerp(1, .66f, t) * size);
            jade.Pose(1, .25f * (1 - arc), arc, clock);
            Air += jade.BackHeight * (1 - SmoothStep(0, 1, t * 2));
        }
    }

    void ShowCoral(Vector3 foot, float bearing, float size, float arch, LakeSkip? plan)
    {
        if ((plan ?? hop.Crossing) is LakeSkip pond && (waterAhead || hop.ToPad))
        {
            if (!coral.Root.gameObject.activeSelf) coral.Root.gameObject.SetActive(true);
            float load = hop.ToPad ? InverseLerp(.77f, 1, hop.Progress) : 0;
            coral.Root.SetPositionAndRotation(pond.Pad + V(0, .055f), Quaternion.Euler(0, yaw + 180, 0));
            coral.Root.localScale = Vector3.one * .63f;
            coral.Pose(1, load, 0, clock);
            return;
        }
        bool show = pair != Pair.Away;
        if (coral.Root.gameObject.activeSelf != show) coral.Root.gameObject.SetActive(show);
        if (!show) return;
        bool beside = InTandem || Together && hop.Active;
        float chase = shared || beside ? 1 : SmoothStep(0, 1, (clock - launched - .39f) / 1.57f);
        var side = Quaternion.Euler(0, bearing, 0) * Vector3.right;
        var offset = Vector3.Slerp(side, Vector3.Cross(Vector3.up, side), arch);
        var goal = Resting && !beside ? right : foot + offset * 1.12f;
        float jump = beside ? Air * .79f : .88f * Sin(PI * chase);
        var at = Vector3.Lerp(launch, goal, chase) + V(0, .05f + jump);
        float facingYaw = LerpAngle(yaw, bearing - 125, Resting && !beside ? chase : 0);
        coral.Root.SetPositionAndRotation(at, Quaternion.Euler(0, facingYaw, 0));
        coral.Root.localScale = Vector3.one * (.59f * size);
        coral.Pose(1, .13f * (1 + Sin(clock * 5)), Clamp01(jump), clock + .4f);
    }

    Vector3 RestSpot(Quaternion facing, int sign)
    {
        var spot = trail.Preview(facing * V(sign, 0, -.14f).normalized, 1.1f);
        if ((spot - trail.Position).sqrMagnitude < .75f)
        {
            var beside = trail.Preview(facing * V(sign * .6f, 0, .8f), 1.12f);
            if ((beside - trail.Position).sqrMagnitude > (spot - trail.Position).sqrMagnitude) spot = beside;
        }
        return spot;
    }

    internal string Hint
    {
        get
        {
            if (waterAhead && hop.Aiming) return words.skimHop;
            if (hop.ToPad) return words.backHop;
            if (hop.Aiming) return TouchDeck.Enabled ? words.touchAim : words.aimHop;
            if (pair == Pair.Waiting && !shared && !Reading) return words.waitHop;
            if (hop.Leaping && lastRead == null) return words.catchHop;
            if (clock < lakeHintUntil && pair == Pair.Away) return TouchDeck.Enabled ? words.touchShore : words.shoreHop;
            if (launched == 0 && clock > 1.2f && clock < 10)
                return TouchDeck.Enabled ? words.touchHop : words.hop;
            return null;
        }
    }

    internal void Draw(ExploreJournal ui)
    {
        if (!Reading || ui.Scenic || rest < .22f) return;
        float open = reduced ? 1 : SmoothStep(0, 1, (rest - .22f) * 4);
        float reveal = !Together ? 0 : reduced ? 1 : SmoothStep(0, 1, (rest - ReplyDelay) * 3.5f);
        float alpha = Min(open, InverseLerp(RestTime, RestTime - .45f, rest));
        float top = 519 + (1 - open) * 30;
        var page = new Rect(353, top, 574, 89 + 40 * reveal);
        ui.Box(new Rect(page.x + 3, top + 4, page.width, page.height), Alpha(Shadow, .29f * alpha), stock);
        ui.Box(page, Alpha(Color.white, alpha), stock);
        ui.Box(new Rect(392, top - 10, 102, 21), Alpha(Color.white, alpha), tape);
        ui.Text(heading, new Rect(384, top + 9, 512, 30), 15, Alpha(ExploreJournal.Teal, alpha));
        ui.Dot(new Vector2(396, top + 57), 5, Alpha(ExploreJournal.Teal, alpha));
        ui.Text(letter.front, new Rect(411, top + 40, 494, 34), 18, Alpha(Navy, alpha), TextAnchor.MiddleLeft);
        if (reveal < .6f) return;
        ui.Box(new Rect(389, top + 76, 501, 1), Alpha(Fawn, alpha));
        ui.Dot(new Vector2(396, top + 95), 5, Alpha(Seal, alpha));
        ui.Text(letter.back, new Rect(411, top + 78, 494, 34), 18, Alpha(Seal, reveal * alpha), TextAnchor.MiddleLeft);
    }

    public void Dispose()
    {
        if (root) UnityEngine.Object.Destroy(root.gameObject);
        paper.Dispose();
    }
}
