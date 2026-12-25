using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using static ExploreJournal;

[Serializable]
internal sealed class WeekendVisitCopy
{
    public string entryButton, entryHint, title, subtitle, hostRole, guestRole;
    public string keysHost, keysGuest, wishPrefix, wishDone, wishRemaining;
    public string[] wishTemplates;
    public string waterFallbackPrompt, meetPrompt, selfiePrompt;
    public string selfieCountdown, selfieSmile, selfieSnap, selfieRetry;
    public string completeTitle, completeSub, dishPrefix, defaultDish;
    public string postcardSaved, postcardFailed, pauseTitle, resume, exit;
    public string guideWalking, guideBlocked, distanceUnit, stepProgress, cameraHint;

    static WeekendVisitCopy cached;
    internal static WeekendVisitCopy Text => cached ??= Read();

    internal static WeekendVisitCopy Read()
    {
        var asset = Resources.Load<TextAsset>("WeekendVisitZh");
        if (!asset || string.IsNullOrWhiteSpace(asset.text))
            throw new InvalidDataException("Missing Resources/WeekendVisitZh.json");
        var data = JsonUtility.FromJson<WeekendVisitCopy>(asset.text);
        if (data == null || data.wishTemplates?.Length != 3 ||
            string.IsNullOrWhiteSpace(data.entryButton) || string.IsNullOrWhiteSpace(data.title))
            throw new InvalidDataException("Incomplete WeekendVisitZh data");
        return data;
    }
}

// Unified dual-player split-screen runtime attached to CampusVisit.
// Drives both YnuChenggong Volume 2 ("YnuStars") and zero-code 10-campus "WeekendVisit".
internal sealed class VisitingDuoRuntime : IDisposable
{
    internal readonly struct VisitWish
    {
        internal readonly string siteId, title, prompt;
        internal readonly int kind;

        internal VisitWish(string siteId, string title, string prompt, int kind)
        {
            this.siteId = siteId ?? "";
            this.title = title ?? "";
            this.prompt = prompt ?? "";
            this.kind = kind;
        }
    }

    [Serializable]
    sealed class SupperLookup
    {
        [Serializable]
        internal sealed class Entry
        {
            public string scene;
            public string[] dishes;
        }
        public Entry[] pages;
    }

    sealed class Beacon
    {
        internal readonly Transform floor, lantern;
        internal Beacon(Transform floor, Transform lantern)
        {
            this.floor = floor;
            this.lantern = lantern;
        }
    }

    const int PostcardWidth = 1600;
    const int PostcardHeight = 1000;
    const float WalkSpeed = 5.45f;
    const float JumpImpulse = 4.15f;
    const float Gravity = 15.9f;
    const float MergeRate = 1.45f;

    readonly CampusVisit host;
    readonly Transform root;
    readonly Transform soloWalkerHidden;
    readonly Camera primaryCam;
    readonly Camera guestCam;
    readonly Rect originalRect;
    readonly bool originalOrtho;
    readonly float originalFov;
    readonly float originalEvening;
    readonly CampusSheet sheet;
    readonly CampusWalk spec;
    readonly VisitingDuoKind kind;
    readonly ulong seed;

    readonly CampusTrail leftTrail, rightTrail;
    readonly ExploreWalker leftWalker, rightWalker;
    readonly ExploreWalkerPaper paper = new();
    readonly Beacon leftBeacon, rightBeacon;
    LastTable ynuTable;

    readonly YnuStarsStory ynuStory;
    readonly TandemRecord ynuRecord;
    readonly string ynuOpeningEcho;
    readonly WeekendVisitCopy visitCopy;
    readonly VisitWish[] wishes;
    readonly string campusDishLine;

    ExploreJournal boundUi;
    Texture2D capturedPhoto;
    string exportedPostcardPath;
    bool exportFailed;
    bool disposed;

    // Shared state
    bool paused, finished, leaving;
    int pauseChoice;
    int viewMode;
    float elapsed, beatTime, flashAlpha;
    float mergeRaw, mergeAlpha;
    float leftYaw, rightYaw, leftJump, rightJump, leftRise, rightRise;
    bool leftBlocked, rightBlocked;
    Vector3 leftGoal, rightGoal;
    bool leftReady, rightReady, leftDone, rightDone;
    int leftVote, rightVote;
    float holdProgress;

    // YnuStars state
    bool ynuIntroOpen, ynuClear;
    int ynuStepIndex, ynuEnding;
    float ynuExitProgress;

    // WeekendVisit state
    int wishIndex;
    float wishBannerTimer;
    string wishBannerText;

    // Shared self-timer shutter state (10s for YnuStars stop 6, 5s for WeekendVisit wish 2)
    bool timerRunning;
    float timerRemaining, timerDuration;
    string timerNotice;
    float timerNoticeRemaining;

    static readonly Rect PauseResumeRect = new(460, 355, 360, 49);
    static readonly Rect PauseExitRect = new(460, 422, 360, 49);
    static readonly Rect FinishExitRect = new(690, 540, 320, 50);

    internal bool Active => !disposed && !leaving;
    internal CampusVisit Host => host;
    internal ulong Seed => seed;
    internal VisitingDuoKind Kind => kind;
    internal VisitWish[] Wishes => wishes;
    internal string ExportedPostcardPath => exportedPostcardPath;

    internal VisitingDuoRuntime(
        CampusVisit host,
        Transform parent,
        Camera primaryCam,
        Footprints floors,
        CampusSheet sheet,
        CampusWalk spec,
        VisitingDuoKind kind,
        ulong seed)
    {
        this.host = host;
        this.primaryCam = primaryCam ? primaryCam : throw new ArgumentNullException(nameof(primaryCam));
        this.sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
        this.spec = spec ?? throw new ArgumentNullException(nameof(spec));
        this.seed = seed;
        this.kind = kind == VisitingDuoKind.YnuStars && sheet.name != CampusDoor.YnuChenggong
            ? VisitingDuoKind.WeekendVisit
            : kind;
        if (this.kind == VisitingDuoKind.None) this.kind = VisitingDuoKind.WeekendVisit;

        originalRect = primaryCam.rect;
        originalOrtho = primaryCam.orthographic;
        originalFov = primaryCam.fieldOfView;
        originalEvening = Shader.GetGlobalFloat("_Evening");

        if (parent)
        {
            var solo = parent.Find("Lantern keeper");
            if (solo && solo.gameObject.activeSelf)
            {
                soloWalkerHidden = solo;
                soloWalkerHidden.gameObject.SetActive(false);
            }
        }

        root = Paper.Group(parent, title: "Visiting duo runtime");

        guestCam = Paper.Group(root, title: "Guest split camera").gameObject.AddComponent<Camera>();
        guestCam.CopyFrom(primaryCam);
        guestCam.depth = primaryCam.depth + 1;
        primaryCam.rect = new Rect(0f, 0f, 0.5f, 1f);
        guestCam.rect = new Rect(0.5f, 0f, 0.5f, 1f);

        var settingsAsset = Resources.Load<TextAsset>("ExploreTuning");
        var tuning = settingsAsset ? JsonUtility.FromJson<ExploreSettings>(settingsAsset.text) : null;
        float footfall = tuning != null && tuning.footfall > 0 ? tuning.footfall : 0.78f;
        float walkRef = tuning != null && tuning.walk > 0 ? tuning.walk : 2.62f;

        Vector3 baseStart = sheet.Start;
        if (this.kind == VisitingDuoKind.YnuStars)
        {
            ynuStory = YnuStarsStory.Read();
            int xiashaMeal = EpistolaryState.ReadXiashaMeal();
            ynuOpeningEcho = EpistolaryState.ProjectYnuOpening(xiashaMeal, ynuStory);
            ynuRecord = EpistolaryState.LoadYnuStars();
            if (!ynuRecord.complete)
            {
                int savedStep = Clamp(ynuRecord.chapter * 2 + ynuRecord.bookmark, 0, ynuStory.stops.Length - 1);
                ynuStepIndex = savedStep;
            }
            else
            {
                ynuStepIndex = 0;
            }
            ynuIntroOpen = true;
            if (ynuStepIndex > 0)
            {
                baseStart = ResolveSiteDoor(ynuStory.stops[ynuStepIndex - 1].a, sheet);
            }
        }
        else
        {
            visitCopy = WeekendVisitCopy.Read();
            wishes = SynthesizeWishes(sheet, seed);
            campusDishLine = ResolveCampusDishLine(sheet.name, visitCopy.defaultDish);
        }

        float startYaw = sheet.entry is { Length: >= 3 } ? sheet.entry[2] : 0f;
        Vector3 rightAxis = Quaternion.Euler(0f, startYaw, 0f) * Vector3.right;
        Vector3 spawnA = baseStart - rightAxis * 0.95f;
        Vector3 spawnB = baseStart + rightAxis * 0.95f;
        leftTrail = new CampusTrail(sheet, spec, floors, spawnA);
        rightTrail = new CampusTrail(sheet, spec, floors, spawnB);
        leftYaw = rightYaw = startYaw;

        var guestProfile = BuildCompanionProfile(PlayerProfile.Current);
        leftWalker = new ExploreWalker(root, primaryCam, floors, footfall, walkRef, campus: sheet, outfit: null);
        rightWalker = new ExploreWalker(root, guestCam, floors, footfall, walkRef, campus: sheet, outfit: guestProfile);
        leftWalker.Accent(true);
        rightWalker.Accent(false);

        leftBeacon = CreateBeacon("d24428", Paper.Gold);
        rightBeacon = CreateBeacon("13777b", CutStock.Pool);

        if (this.kind == VisitingDuoKind.YnuStars)
            SetupYnuStop(ynuStepIndex);
        else
            SetupWishGoals();

        Camera.onPreRender += OnCameraPreRender;
        UpdateCamerasAndWalkers(Vector3.zero, Vector3.zero, 1f);
    }

    static PlayerProfile BuildCompanionProfile(PlayerProfile hostProfile)
    {
        Figure companionFigure = Figure.Doll;
        if (hostProfile != null && hostProfile.model == Figure.Doll)
            companionFigure = Figure.Snow;
        return new PlayerProfile
        {
            id = "Partner",
            model = companionFigure,
            equipped = Gear.Backpack | Gear.Scarf,
            owned = Gear.Scarf | Gear.Lantern | Gear.Backpack
        };
    }

    Beacon CreateBeacon(string primaryHex, string trimHex)
    {
        paper.PoolRing(primaryHex, Paper.V(0, 0.036f), 1.05f, 1.05f, 0.11f);
        for (int i = 0; i < 12; i++)
            paper.PoolRing(trimHex, Paper.V(0, 0.042f), 0.88f, 0.88f, 0.045f, i * PI / 6f, 0.28f, 5);
        var floor = paper.Print(root, "Duo station ring");
        paper.Sleeve(primaryHex, trimHex, Paper.V(0, -0.24f), Paper.V(0, 0.22f), 0.20f, 0.22f, 1f, 8);
        for (int i = -1; i <= 1; i += 2)
            paper.Sleeve(Paper.Blue, Paper.Gold, Paper.V(0, i * 0.23f - 0.02f), Paper.V(0, i * 0.23f + 0.02f), 0.245f, 0.245f);
        paper.Rod(Paper.Gold, Paper.V(0, -0.26f), Paper.V(0, -0.39f), 0.016f);
        paper.Seal(Paper.Cream, CutStock.Core, Paper.V(0, -0.02f, -0.23f), 0.105f, 0.13f, 0.013f, 6);
        var lantern = paper.Print(floor, "Duo station lantern", Paper.V(0, 1.98f), glow: 0.45f);
        return new Beacon(floor, lantern);
    }

    void OnCameraPreRender(Camera cam)
    {
        if (disposed || (cam != primaryCam && cam != guestCam)) return;
        ExploreWalker actor = cam == primaryCam ? leftWalker : rightWalker;
        if (actor == null) return;
        Vector4 ProjectWalker(Vector3 worldPos, float scaleFactor)
        {
            Vector3 q = cam.WorldToScreenPoint(worldPos);
            if (SystemInfo.graphicsUVStartsAtTop && !cam.targetTexture)
                q.y = cam.pixelHeight - q.y;
            float depth = cam.orthographic
                ? cam.orthographicSize
                : Max(1f, q.z) * Tan(cam.fieldOfView * Deg2Rad * 0.5f);
            return new Vector4(q.x, q.y, q.z + 0.24f, cam.pixelHeight * scaleFactor / depth);
        }
        Shader.SetGlobalVector("_Reader", ProjectWalker(actor.BodyPosition, 0.47f));
        Shader.SetGlobalVector("_Friend", ProjectWalker(actor.LampPosition, 0.28f));
    }

    // -------------------------------------------------------------------------
    // Deterministic SplitMix64 3-Wish Synthesizer (for all 10 campuses)
    // -------------------------------------------------------------------------

    static ulong SplitMix64(ref ulong state)
    {
        state += 0x9E3779B97F4A7C15UL;
        ulong z = state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    static ulong HashText(string value)
    {
        ulong h = 14695981039346656037UL;
        if (string.IsNullOrEmpty(value)) return h;
        for (int i = 0; i < value.Length; i++)
        {
            h ^= value[i];
            h *= 1099511628211UL;
        }
        return h;
    }

    static float PlanarDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Sqrt(dx * dx + dz * dz);
    }

    static float DistanceToWaters(CampusSheet.Site site, CampusSheet.Water[] waters)
    {
        if (site == null || waters == null || waters.Length == 0) return float.PositiveInfinity;
        Vector3 door = site.Door;
        float best = float.PositiveInfinity;
        for (int i = 0; i < waters.Length; i++)
        {
            var w = waters[i];
            if (w?.shore?.Corners == null) continue;
            var corners = w.shore.Corners;
            float bias = w.navigable ? 0.78f : 1f;
            for (int c = 0; c < corners.Count; c++)
            {
                float dx = door.x - corners[c].x;
                float dz = door.z - corners[c].y;
                float d = Sqrt(dx * dx + dz * dz) * bias;
                if (d < best) best = d;
            }
        }
        return best;
    }

    static bool IsScenicForm(string form) =>
        form is "bridge" or "tower" or "park" or "yard" or "gate" or "trail" or "garden" or "pavilion" or "dock" or "circle";

    static bool IsFeaturedRoom(string room) =>
        room is "class" or "stacks" or "gallery" or "studio" or "tea" or "stage" or "history" or "stars" or "prism" or "lounge" or "screen" or "courtroom" or "reading";

    internal static VisitWish[] SynthesizeWishes(CampusSheet sheet, ulong seed)
    {
        if (sheet == null || sheet.sites == null || sheet.sites.Length == 0)
            return Array.Empty<VisitWish>();

        WeekendVisitCopy copy = null;
        try { copy = WeekendVisitCopy.Text; }
        catch (Exception) { copy = null; }

        string FormatWish(int wishKind, string title, bool waterFallback)
        {
            if (copy != null)
            {
                if (wishKind == 0 && waterFallback && !string.IsNullOrEmpty(copy.waterFallbackPrompt))
                    return string.Format(copy.waterFallbackPrompt, title);
                if (copy.wishTemplates != null && wishKind >= 0 && wishKind < copy.wishTemplates.Length)
                    return string.Format(copy.wishTemplates[wishKind], title);
            }
            return wishKind switch
            {
                0 => waterFallback ? "Walk by " + title + " for the campus skyline." : "Stroll beside the water at " + title + ".",
                1 => "Step inside " + title + " to share a desk for five minutes.",
                _ => "Set up the paper camera at " + title + " for a 5-second duo selfie."
            };
        }

        ulong rng = seed ^ HashText(sheet.name);
        var validSites = new List<CampusSheet.Site>(sheet.sites.Length);
        for (int i = 0; i < sheet.sites.Length; i++)
        {
            var s = sheet.sites[i];
            if (s != null && !string.IsNullOrEmpty(s.id)) validSites.Add(s);
        }
        if (validSites.Count == 0) return Array.Empty<VisitWish>();

        var chosen = new List<VisitWish>(3);
        var usedIds = new HashSet<string>(StringComparer.Ordinal);
        var chosenSites = new List<CampusSheet.Site>(3);

        // Wish 0 (kind = 0): waterside landmark, or graceful scenic fallback on waterless campuses.
        bool hasWater = sheet.waters != null && sheet.waters.Length > 0;
        CampusSheet.Site pick0 = null;
        bool usedWaterFallback = !hasWater;
        if (hasWater)
        {
            var scored = new List<(CampusSheet.Site site, float score)>(validSites.Count);
            for (int i = 0; i < validSites.Count; i++)
            {
                var s = validSites[i];
                float d = DistanceToWaters(s, sheet.waters);
                if (!float.IsFinite(d)) continue;
                float bonus = (s.Collectible ? -6f : 0f) + (IsScenicForm(s.form) ? -4f : 0f);
                scored.Add((s, d + bonus));
            }
            scored.Sort((a, b) =>
            {
                int cmp = a.score.CompareTo(b.score);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.site.id, b.site.id);
            });
            if (scored.Count > 0)
            {
                int pool = Min(6, scored.Count);
                pick0 = scored[(int)(SplitMix64(ref rng) % (ulong)pool)].site;
            }
        }
        if (pick0 == null)
        {
            usedWaterFallback = true;
            var scenic = new List<CampusSheet.Site>();
            for (int i = 0; i < validSites.Count; i++)
            {
                var s = validSites[i];
                if (s.Collectible && IsScenicForm(s.form)) scenic.Add(s);
            }
            if (scenic.Count == 0)
            {
                for (int i = 0; i < validSites.Count; i++)
                    if (validSites[i].Collectible) scenic.Add(validSites[i]);
            }
            if (scenic.Count == 0) scenic.AddRange(validSites);
            pick0 = scenic[(int)(SplitMix64(ref rng) % (ulong)scenic.Count)];
        }
        usedIds.Add(pick0.id);
        chosenSites.Add(pick0);
        chosen.Add(new VisitWish(pick0.id, pick0.title, FormatWish(0, pick0.title, usedWaterFallback), 0));

        if (validSites.Count == 1) return chosen.ToArray();

        // Wish 1 (kind = 1): featured indoor room with sensible walking spread from wish 0.
        var indoorAll = new List<CampusSheet.Site>();
        var indoorSpread = new List<CampusSheet.Site>();
        var indoorFeaturedSpread = new List<CampusSheet.Site>();
        for (int i = 0; i < validSites.Count; i++)
        {
            var s = validSites[i];
            if (!s.Open || usedIds.Contains(s.id)) continue;
            indoorAll.Add(s);
            float dist = PlanarDistance(s.Door, pick0.Door);
            if (dist >= 18f)
            {
                indoorSpread.Add(s);
                if (IsFeaturedRoom(s.room)) indoorFeaturedSpread.Add(s);
            }
        }
        var pool1 = indoorFeaturedSpread.Count > 0 ? indoorFeaturedSpread
            : indoorSpread.Count > 0 ? indoorSpread
            : indoorAll;
        if (pool1.Count == 0)
        {
            for (int i = 0; i < validSites.Count; i++)
                if (!usedIds.Contains(validSites[i].id)) pool1.Add(validSites[i]);
        }
        if (pool1.Count > 0)
        {
            var pick1 = pool1[(int)(SplitMix64(ref rng) % (ulong)pool1.Count)];
            usedIds.Add(pick1.id);
            chosenSites.Add(pick1);
            chosen.Add(new VisitWish(pick1.id, pick1.title, FormatWish(1, pick1.title, false), 1));
        }

        if (validSites.Count == 2) return chosen.ToArray();

        // Wish 2 (kind = 2): Collectible landmark selfie spot with strong spatial span.
        var landmarkAll = new List<CampusSheet.Site>();
        var landmarkSpread = new List<CampusSheet.Site>();
        var landmarkCrossZone = new List<CampusSheet.Site>();
        for (int i = 0; i < validSites.Count; i++)
        {
            var s = validSites[i];
            if (!s.Collectible || usedIds.Contains(s.id)) continue;
            landmarkAll.Add(s);
            float minDist = float.PositiveInfinity;
            bool newZone = true;
            for (int c = 0; c < chosenSites.Count; c++)
            {
                minDist = Min(minDist, PlanarDistance(s.Door, chosenSites[c].Door));
                if (s.zone == chosenSites[c].zone) newZone = false;
            }
            if (minDist >= 22f)
            {
                landmarkSpread.Add(s);
                if (newZone) landmarkCrossZone.Add(s);
            }
        }
        var pool2 = landmarkCrossZone.Count > 0 ? landmarkCrossZone
            : landmarkSpread.Count > 0 ? landmarkSpread
            : landmarkAll;
        if (pool2.Count == 0)
        {
            for (int i = 0; i < validSites.Count; i++)
                if (!usedIds.Contains(validSites[i].id)) pool2.Add(validSites[i]);
        }
        if (pool2.Count > 0)
        {
            var pick2 = pool2[(int)(SplitMix64(ref rng) % (ulong)pool2.Count)];
            usedIds.Add(pick2.id);
            chosen.Add(new VisitWish(pick2.id, pick2.title, FormatWish(2, pick2.title, false), 2));
        }

        return chosen.ToArray();
    }

    // -------------------------------------------------------------------------
    // C1 Smooth Symmetric Viewport Merge Math
    // -------------------------------------------------------------------------

    internal static float SmoothMergeAlpha(float u)
    {
        float t = Clamp01(u);
        return t * t * t * (t * (6f * t - 15f) + 10f);
    }

    internal static void ComputeMergedRects(float alpha, out Rect leftRect, out Rect rightRect, out float creaseAlpha)
    {
        float a = Clamp01(alpha);
        // Phase A [0..0.55]: both cameras glide spherically into identical shared framing while crease dims.
        // Phase B [0.55..1.0]: left viewport smoothly widens 0.5 -> 1.0 while right viewport recedes 0.5 -> 0.0.
        float slide = SmoothMergeAlpha(InverseLerp(0.55f, 1f, a));
        float splitX = Lerp(0.5f, 1f, slide);
        leftRect = new Rect(0f, 0f, splitX, 1f);
        rightRect = new Rect(splitX, 0f, Max(0f, 1f - splitX), 1f);
        creaseAlpha = 1f - SmoothMergeAlpha(InverseLerp(0f, 0.82f, a));
    }

    // -------------------------------------------------------------------------
    // Runtime Step & Dual Keyboard Input
    // -------------------------------------------------------------------------

    internal bool Step(Keyboard k, float dt)
    {
        if (!Active) return false;
        float clampedDt = Clamp(dt, 0f, 0.06f);
        elapsed += clampedDt;
        if (flashAlpha > 0f) flashAlpha = Max(0f, flashAlpha - clampedDt * 1.45f);
        if (wishBannerTimer > 0f) wishBannerTimer = Max(0f, wishBannerTimer - clampedDt);
        if (timerNoticeRemaining > 0f) timerNoticeRemaining = Max(0f, timerNoticeRemaining - clampedDt);

        bool escPressed = k != null && k.escapeKey.wasPressedThisFrame;
        if (finished)
        {
            StepFinished(k, escPressed, clampedDt);
            return Active;
        }
        if (escPressed)
        {
            paused = !paused;
            pauseChoice = 0;
            return true;
        }
        if (paused)
        {
            StepPaused(k);
            return true;
        }

        if (k != null && k.vKey.wasPressedThisFrame)
            viewMode = (viewMode + 1) % 3;

        bool actA = k != null && k.eKey.wasPressedThisFrame;
        bool actB = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
        bool toolA = k != null && k.qKey.isPressed;
        bool toolB = k != null && k.slashKey.isPressed;
        bool guideA = k != null && k.fKey.wasPressedThisFrame;
        bool guideB = k != null && k.periodKey.wasPressedThisFrame;
        bool jumpA = k != null && k.spaceKey.wasPressedThisFrame;
        bool jumpB = k != null && k.rightCtrlKey.wasPressedThisFrame;

        if (kind == VisitingDuoKind.YnuStars && ynuIntroOpen)
        {
            if (actA) leftReady = true;
            if (actB) rightReady = true;
            if (leftReady && rightReady)
            {
                ynuIntroOpen = false;
                leftReady = rightReady = false;
                beatTime = 0f;
            }
            UpdateMerge(wantMerge: true, clampedDt);
            UpdateCamerasAndWalkers(Vector3.zero, Vector3.zero, clampedDt);
            return true;
        }

        if (kind == VisitingDuoKind.YnuStars && ynuClear)
        {
            ynuExitProgress = Min(1f, ynuExitProgress + clampedDt / Max(0.5f, ynuStory.readTime));
            if (ynuExitProgress >= 1f)
            {
                if (actA) leftReady = true;
                if (actB) rightReady = true;
                if (leftReady && rightReady) AdvanceYnuStop();
            }
            bool keepMerged = ynuStepIndex >= 6;
            UpdateMerge(keepMerged, clampedDt);
            UpdateCamerasAndWalkers(Vector3.zero, Vector3.zero, clampedDt);
            return true;
        }

        Vector3 deltaA = StepPlayer(
            leftTrail, k, true, leftGoal, guideA, jumpA,
            ref leftYaw, ref leftJump, ref leftRise, ref leftBlocked, clampedDt);
        Vector3 deltaB = StepPlayer(
            rightTrail, k, false, rightGoal, guideB, jumpB,
            ref rightYaw, ref rightJump, ref rightRise, ref rightBlocked, clampedDt);

        beatTime += clampedDt;
        if (kind == VisitingDuoKind.YnuStars)
            StepYnuLogic(actA, actB, toolA, toolB, clampedDt);
        else
            StepWeekendVisitLogic(actA, actB, toolA, toolB, clampedDt);

        bool wantMerge = timerRunning ||
            (kind == VisitingDuoKind.YnuStars && ynuStepIndex >= 6 &&
             (ynuStory.stops[ynuStepIndex].kind == YnuStarsStory.StopKind.Supper || timerRunning));
        UpdateMerge(wantMerge, clampedDt);
        UpdateCamerasAndWalkers(deltaA, deltaB, clampedDt);
        return Active;
    }

    Vector3 StepPlayer(
        CampusTrail trail, Keyboard k, bool isLeft, Vector3 goal, bool toggleGuide, bool jumpPressed,
        ref float yaw, ref float jump, ref float rise, ref bool blocked, float dt)
    {
        float inputX = 0f, inputZ = 0f, turn = 0f;
        if (k != null)
        {
            if (isLeft)
            {
                if (k.dKey.isPressed) inputX += 1f;
                if (k.aKey.isPressed) inputX -= 1f;
                if (k.wKey.isPressed) inputZ += 1f;
                if (k.sKey.isPressed) inputZ -= 1f;
                if (k.tKey.isPressed) turn += 1f;
                if (k.rKey.isPressed) turn -= 1f;
            }
            else
            {
                if (k.rightArrowKey.isPressed) inputX += 1f;
                if (k.leftArrowKey.isPressed) inputX -= 1f;
                if (k.upArrowKey.isPressed) inputZ += 1f;
                if (k.downArrowKey.isPressed) inputZ -= 1f;
                if (k.rightBracketKey.isPressed) turn += 1f;
                if (k.leftBracketKey.isPressed) turn -= 1f;
            }
        }

        yaw = Repeat(yaw + turn * 105f * dt, 360f);

        if (jumpPressed && jump <= 0f)
            rise = JumpImpulse;

        if (jump > 0f || rise > 0f)
        {
            rise -= Gravity * dt;
            jump = Max(0f, jump + rise * dt);
        }

        if (toggleGuide)
        {
            if (trail.Moving) trail.Cancel();
            else if (PlanarDistance(trail.Position, goal) > spec.reach)
                blocked = !trail.Aim(goal);
        }

        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(inputX, 0f, inputZ);
        if (dir.sqrMagnitude > 0.001f) blocked = false;
        Vector3 before = trail.Position;
        trail.Step(dir, WalkSpeed * dt);
        if (trail.Moving && PlanarDistance(trail.Position, goal) <= spec.reach * 0.9f)
            trail.Cancel();
        return trail.Position - before;
    }

    void StepPaused(Keyboard k)
    {
        int selected = -1;
        if (k != null)
        {
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame ||
                k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
                pauseChoice = 1 - pauseChoice;
            if (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                selected = pauseChoice;
        }
        if (boundUi != null)
        {
            if (boundUi.Hit(PauseResumeRect)) selected = 0;
            else if (boundUi.Hit(PauseExitRect)) selected = 1;
        }
        if (selected == 0) paused = false;
        else if (selected == 1) ExitToCover();
    }

    void StepFinished(Keyboard k, bool escPressed, float dt)
    {
        UpdateMerge(wantMerge: true, dt);
        UpdateCamerasAndWalkers(Vector3.zero, Vector3.zero, dt);
        bool confirm = escPressed || (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame));
        bool clicked = boundUi != null && boundUi.Hit(FinishExitRect);
        if (confirm || clicked) ExitToCover();
    }

    void ExitToCover()
    {
        if (leaving) return;
        leaving = true;
        Dispose();
        SceneManager.LoadScene(CampusDoor.Home);
    }

    // -------------------------------------------------------------------------
    // YnuStars Volume 2 Gameplay Logic (4 Acts / 8 Stops)
    // -------------------------------------------------------------------------

    void SetupYnuStop(int index)
    {
        ynuStepIndex = Clamp(index, 0, ynuStory.stops.Length - 1);
        var stop = ynuStory.stops[ynuStepIndex];
        Vector3 rawA = ResolveSiteDoor(stop.a, sheet) + new Vector3(stop.ax, 0f, stop.az);
        Vector3 rawB = ResolveSiteDoor(stop.b, sheet) + new Vector3(stop.bx, 0f, stop.bz);
        leftGoal = SnapWalkable(leftTrail, rawA);
        rightGoal = SnapWalkable(rightTrail, rawB);

        beatTime = 0f;
        holdProgress = 0f;
        leftDone = rightDone = false;
        leftReady = rightReady = false;
        leftVote = rightVote = 0;
        ynuClear = false;
        ynuExitProgress = 0f;
        timerRunning = false;
        timerRemaining = 0f;
        leftTrail.Cancel();
        rightTrail.Cancel();

        // Evening atmosphere turns on cleanly for Act 3 (Yunshan Flower Field / Observatory) and Act 4 (Yuwei).
        bool nightAct = ynuStepIndex >= 4;
        Shader.SetGlobalFloat("_Evening", nightAct ? 1f : originalEvening);
    }

    void StepYnuLogic(bool actA, bool actB, bool toolA, bool toolB, float dt)
    {
        var stop = ynuStory.stops[ynuStepIndex];
        float reach = ynuStory.reachRadius;
        bool nearA = PlanarDistance(leftTrail.Position, leftGoal) <= reach && leftJump <= 0.05f;
        bool nearB = PlanarDistance(rightTrail.Position, rightGoal) <= reach && rightJump <= 0.05f;

        void Hold(bool ready) =>
            holdProgress = MoveTowards(holdProgress, ready ? 1f : 0f, dt / ynuStory.holdTime);

        switch (stop.kind)
        {
            case YnuStarsStory.StopKind.Align:
                if (nearA && actA) leftDone = true;
                if (nearB && actB) rightDone = true;
                holdProgress = (leftDone ? 0.5f : 0f) + (rightDone ? 0.5f : 0f);
                break;

            case YnuStarsStory.StopKind.Cipher:
                if (nearA && actA) leftVote = (leftVote + 1) % ynuStory.signs.Length;
                if (nearB && actB) rightVote = (rightVote + 1) % ynuStory.signs.Length;
                leftDone = leftVote == stop.codeA;
                rightDone = rightVote == stop.codeB;
                Hold(nearA && nearB && toolA && toolB && leftDone && rightDone);
                break;

            case YnuStarsStory.StopKind.Reflect:
                bool lit = IsReflectWindowLit();
                if (!lit)
                {
                    leftDone = rightDone = false;
                }
                else
                {
                    if (nearA && actA) leftDone = true;
                    if (nearB && actB) rightDone = true;
                }
                holdProgress = leftDone && rightDone ? 1f : (leftDone || rightDone ? 0.5f : 0f);
                break;

            case YnuStarsStory.StopKind.StarTrack:
                Hold(nearA && nearB && toolA && toolB);
                break;

            case YnuStarsStory.StopKind.TimerPhoto:
                if (!timerRunning)
                {
                    if ((nearA && actA) || (nearB && actB) || (nearA && nearB && toolA && toolB))
                    {
                        StartShutterTimer(ynuStory.timerSeconds);
                        leftDone = rightDone = false;
                    }
                    holdProgress = 0f;
                }
                else
                {
                    Vector3 center = (leftGoal + rightGoal) * 0.5f;
                    bool inFrameA = PlanarDistance(leftTrail.Position, center) <= 4.5f;
                    bool inFrameB = PlanarDistance(rightTrail.Position, center) <= 4.5f;
                    if (inFrameA && actA) leftDone = true;
                    if (inFrameB && actB) rightDone = true;
                    timerRemaining = Max(0f, timerRemaining - dt);
                    holdProgress = 1f - timerRemaining / Max(0.1f, timerDuration);
                    if (timerRemaining <= 0f)
                    {
                        timerRunning = false;
                        flashAlpha = 1f;
                        if (inFrameA && inFrameB)
                        {
                            CaptureLiveSnapshot();
                            holdProgress = 1f;
                            timerNotice = ynuStory.timerSnap;
                            timerNoticeRemaining = 2.6f;
                        }
                        else
                        {
                            holdProgress = 0f;
                            leftDone = rightDone = false;
                            timerNotice = ynuStory.timerRetry;
                            timerNoticeRemaining = 3.2f;
                        }
                    }
                }
                break;

            case YnuStarsStory.StopKind.Supper:
                if (nearA && actA) leftVote = 1 - leftVote;
                if (nearB && actB) rightVote = 1 - rightVote;
                Hold(nearA && nearB && toolA && toolB);
                if (holdProgress >= 1f)
                    ynuEnding = leftVote == rightVote ? leftVote : 2;
                break;
        }

        if (holdProgress < 1f) return;

        leftTrail.Cancel();
        rightTrail.Cancel();
        if (stop.kind == YnuStarsStory.StopKind.Supper)
        {
            CompleteYnuStars();
            return;
        }
        ynuClear = true;
        leftReady = rightReady = false;
        ynuExitProgress = 0f;
    }

    void AdvanceYnuStop()
    {
        int next = ynuStepIndex + 1;
        if (next >= ynuStory.stops.Length)
        {
            CompleteYnuStars();
            return;
        }
        if (next > ynuRecord.chapter * 2 + ynuRecord.bookmark)
        {
            ynuRecord.chapter = next / 2;
            ynuRecord.bookmark = next % 2;
            EpistolaryState.SaveYnuStars(ynuRecord);
        }
        SetupYnuStop(next);
    }

    void CompleteYnuStars()
    {
        if (finished) return;
        finished = true;
        ynuRecord.chapter = 3;
        ynuRecord.bookmark = 1;
        ynuRecord.complete = true;
        ynuRecord.supper = Clamp(ynuEnding, 0, 2) + 1;
        EpistolaryState.SaveYnuStars(ynuRecord);

        if (!capturedPhoto) CaptureLiveSnapshot();
        string dish = ynuEnding == 2
            ? ynuStory.menus[0] + " + " + ynuStory.menus[1]
            : ynuStory.menus[Clamp(ynuEnding, 0, 1)];
        exportedPostcardPath = ExportPostcardPng(
            sheet.title,
            ynuStory.title,
            dish,
            DateTime.Now.ToString("yyyy-MM-dd"),
            new Color32(181, 48, 35, 255),
            capturedPhoto);
        exportFailed = string.IsNullOrEmpty(exportedPostcardPath);
    }

    bool IsReflectWindowLit() =>
        Repeat(beatTime, ynuStory.clockSeconds) < ynuStory.clockSeconds * 0.45f;

    // -------------------------------------------------------------------------
    // Weekend Visit Gameplay Logic (3 Synthesized Wishes + 5s Stone-Pier Selfie)
    // -------------------------------------------------------------------------

    void SetupWishGoals()
    {
        if (wishes == null || wishes.Length == 0 || wishIndex >= wishes.Length)
        {
            CompleteWeekendVisit();
            return;
        }
        var current = wishes[wishIndex];
        Vector3 anchor = ResolveSiteDoor(current.siteId, sheet);
        leftGoal = SnapWalkable(leftTrail, anchor + Vector3.left * 1.15f);
        rightGoal = SnapWalkable(rightTrail, anchor + Vector3.right * 1.15f);
        leftDone = rightDone = false;
        holdProgress = 0f;
        timerRunning = false;
        timerRemaining = 0f;
        leftTrail.Cancel();
        rightTrail.Cancel();
    }

    void StepWeekendVisitLogic(bool actA, bool actB, bool toolA, bool toolB, float dt)
    {
        if (wishes == null || wishIndex >= wishes.Length)
        {
            CompleteWeekendVisit();
            return;
        }
        var wish = wishes[wishIndex];
        CampusSheet.Site wishSite = Array.Find(sheet.sites, s => s != null && s.id == wish.siteId);
        bool NearWish(Vector3 p, Vector3 goal)
        {
            if (PlanarDistance(p, goal) <= 3.1f) return true;
            if (wishSite != null && wishSite.Open && wishSite.Inside(p, 1.2f)) return true;
            return false;
        }

        bool nearA = NearWish(leftTrail.Position, leftGoal);
        bool nearB = NearWish(rightTrail.Position, rightGoal);

        bool isSelfieWish = wish.kind == 2 || wishIndex == wishes.Length - 1;
        if (!isSelfieWish)
        {
            if (nearA && actA) leftDone = true;
            if (nearB && actB) rightDone = true;
            if (nearA && nearB && toolA && toolB)
                holdProgress = MoveTowards(holdProgress, 1f, dt / 0.85f);
            else
                holdProgress = (leftDone ? 0.5f : 0f) + (rightDone ? 0.5f : 0f);

            if (holdProgress >= 1f)
            {
                wishBannerText = wish.title + " · " + visitCopy.wishDone;
                wishBannerTimer = 2.6f;
                wishIndex++;
                SetupWishGoals();
            }
            return;
        }

        // Final wish: 5-second stone-pier auto-shutter selfie with C1 viewport merge!
        if (!timerRunning)
        {
            if ((nearA && nearB && (actA || actB || (toolA && toolB))) ||
                (nearA && actA && leftDone) || (nearB && actB && rightDone))
            {
                StartShutterTimer(5.0f);
                leftDone = rightDone = false;
            }
            else
            {
                if (nearA && actA) leftDone = true;
                if (nearB && actB) rightDone = true;
                if (leftDone && rightDone) StartShutterTimer(5.0f);
            }
            holdProgress = (leftDone ? 0.35f : 0f) + (rightDone ? 0.35f : 0f);
        }
        else
        {
            Vector3 center = (leftGoal + rightGoal) * 0.5f;
            bool inFrameA = PlanarDistance(leftTrail.Position, center) <= 4.8f;
            bool inFrameB = PlanarDistance(rightTrail.Position, center) <= 4.8f;
            if (inFrameA && actA) leftDone = true;
            if (inFrameB && actB) rightDone = true;
            timerRemaining = Max(0f, timerRemaining - dt);
            holdProgress = 1f - timerRemaining / Max(0.1f, timerDuration);
            if (timerRemaining <= 0f)
            {
                timerRunning = false;
                flashAlpha = 1f;
                if (inFrameA && inFrameB)
                {
                    CaptureLiveSnapshot();
                    timerNotice = visitCopy.selfieSnap;
                    timerNoticeRemaining = 2.6f;
                    CompleteWeekendVisit();
                }
                else
                {
                    holdProgress = 0f;
                    leftDone = rightDone = false;
                    timerNotice = visitCopy.selfieRetry;
                    timerNoticeRemaining = 3.0f;
                }
            }
        }
    }

    void StartShutterTimer(float seconds)
    {
        timerRunning = true;
        timerDuration = Max(1f, seconds);
        timerRemaining = timerDuration;
        timerNotice = null;
        timerNoticeRemaining = 0f;
    }

    void CompleteWeekendVisit()
    {
        if (finished) return;
        finished = true;
        if (!capturedPhoto) CaptureLiveSnapshot();
        exportedPostcardPath = ExportPostcardPng(
            sheet.title,
            visitCopy.completeTitle,
            campusDishLine,
            DateTime.Now.ToString("yyyy-MM-dd"),
            new Color32(36, 103, 105, 255),
            capturedPhoto);
        exportFailed = string.IsNullOrEmpty(exportedPostcardPath);
    }

    // -------------------------------------------------------------------------
    // Camera Framing, Spherical Arm Interpolation & Viewport Merge
    // -------------------------------------------------------------------------

    void UpdateMerge(bool wantMerge, float dt)
    {
        float target = wantMerge ? 1f : 0f;
        mergeRaw = MoveTowards(mergeRaw, target, dt * MergeRate);
        mergeAlpha = SmoothMergeAlpha(mergeRaw);
    }

    void UpdateCamerasAndWalkers(Vector3 deltaA, Vector3 deltaB, float dt)
    {
        Vector3 posA = leftTrail.Position;
        Vector3 posB = rightTrail.Position;
        bool dinnerTable = kind == VisitingDuoKind.YnuStars &&
            ynuStepIndex == ynuStory.stops.Length - 1 && (finished || holdProgress > 0.25f);

        Vector3 mid = (posA + posB) * 0.5f;
        if (dinnerTable)
        {
            Vector3 tableCenter = (leftGoal + rightGoal) * 0.5f;
            ynuTable ??= new LastTable(paper, root);
            ynuTable.Reveal(tableCenter, Clamp01(finished ? 1f : holdProgress), elapsed);
            mid = tableCenter;
        }

        // Compute shared framing camera pose along spherical boom around mid.
        float spread = PlanarDistance(posA, posB);
        float sharedRadius = Clamp(spread * 0.92f + 4.2f, 4.4f, 10.2f);
        float sharedElev = dinnerTable ? 21f : 23f;
        float sharedAz = LerpAngle(leftYaw, rightYaw, 0.5f) + 180f;
        Vector3 sharedPivot = mid + Vector3.up * (dinnerTable ? 0.72f : 0.92f);
        float sharedFov = 48f;

        void FrameSplitCamera(Camera cam, Vector3 at, float air, float yaw, float alpha)
        {
            bool flat = viewMode == 2 && alpha < 0.05f;
            float baseRadius = viewMode == 0 ? 5.15f : viewMode == 1 ? 9.6f : 16.5f;
            float baseElev = viewMode == 0 ? 22f : viewMode == 1 ? 42f : 78f;
            float baseAz = yaw + 180f;
            Vector3 basePivot = at + Vector3.up * (0.94f + air * 0.45f);
            float baseFov = viewMode == 0 ? 56f : 46f;

            // C1 spherical boom blend toward the unified shared framing camera.
            float blend = SmoothMergeAlpha(InverseLerp(0f, 0.75f, alpha));
            Vector3 pivot = Vector3.Lerp(basePivot, sharedPivot, blend);
            float az = LerpAngle(baseAz, sharedAz, blend);
            float elev = Lerp(baseElev, sharedElev, blend);
            float radius = Lerp(baseRadius, sharedRadius, blend);
            float fov = Lerp(baseFov, sharedFov, blend);

            Vector3 offset = Quaternion.Euler(elev, az, 0f) * Vector3.forward * radius;
            float clearRadius = radius;
            if (!flat && Physics.SphereCast(pivot, spec.front, offset.normalized, out var hit, radius, ~0, QueryTriggerInteraction.Ignore))
                clearRadius = Max(1.65f, hit.distance - 0.12f);

            Vector3 seat = pivot + offset.normalized * clearRadius;
            seat.y = Max(seat.y, sheet.Elevation(seat) + 0.35f);

            cam.orthographic = flat;
            if (flat)
            {
                cam.orthographicSize = 8.4f;
                cam.transform.SetPositionAndRotation(
                    at + Quaternion.Euler(79f, yaw, 0f) * Vector3.back * 16.5f,
                    Quaternion.Euler(79f, yaw, 0f));
            }
            else
            {
                cam.fieldOfView = fov;
                Vector3 aim = pivot + Vector3.up * 0.08f;
                cam.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(aim - seat));
            }
        }

        ComputeMergedRects(mergeAlpha, out Rect leftRect, out Rect rightRect, out _);
        primaryCam.rect = leftRect;
        bool guestVisible = rightRect.width > 0.004f;
        guestCam.enabled = guestVisible;
        if (guestVisible) guestCam.rect = rightRect;

        FrameSplitCamera(primaryCam, posA, leftJump, leftYaw, mergeAlpha);
        if (guestVisible) FrameSplitCamera(guestCam, posB, rightJump, rightYaw, mergeAlpha);

        bool night = Shader.GetGlobalFloat("_Evening") > 0.5f;
        leftWalker.Draw(posA, leftJump, 0f, deltaA, night, dt, null);
        rightWalker.Draw(posB, rightJump, 0f, deltaB, night, dt, null);
        if (dinnerTable && finished)
        {
            leftWalker.FaceDinner(true, 1f);
            rightWalker.FaceDinner(false, 1f);
        }

        bool showBeacons = !finished && !(kind == VisitingDuoKind.YnuStars && (ynuIntroOpen || ynuClear));
        leftBeacon.floor.gameObject.SetActive(showBeacons);
        rightBeacon.floor.gameObject.SetActive(showBeacons);
        if (showBeacons)
        {
            leftBeacon.floor.position = leftGoal;
            rightBeacon.floor.position = rightGoal;
            float bob = Sin(elapsed * 2.6f) * 0.095f;
            leftBeacon.lantern.localPosition = Paper.V(0, 1.94f + bob);
            rightBeacon.lantern.localPosition = Paper.V(0, 1.94f - bob);
            leftBeacon.lantern.localRotation = Quaternion.Euler(0, leftYaw, Sin(elapsed * 2.2f) * 7f);
            rightBeacon.lantern.localRotation = Quaternion.Euler(0, rightYaw, -Sin(elapsed * 2.2f) * 7f);
        }
    }

    void CaptureLiveSnapshot()
    {
        if (!primaryCam || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            return;
        const int capW = 960, capH = 440;
        RenderTexture rt = RenderTexture.GetTemporary(capW, capH, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousActive = RenderTexture.active;
        Rect previousRect = primaryCam.rect;
        RenderTexture previousTarget = primaryCam.targetTexture;
        try
        {
            primaryCam.rect = new Rect(0f, 0f, 1f, 1f);
            primaryCam.targetTexture = rt;
            primaryCam.Render();
            RenderTexture.active = rt;
            var snap = new Texture2D(capW, capH, TextureFormat.RGBA32, false);
            snap.ReadPixels(new Rect(0, 0, capW, capH), 0, 0);
            snap.Apply(false, false);
            if (capturedPhoto) UnityEngine.Object.DestroyImmediate(capturedPhoto);
            capturedPhoto = snap;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Snapshot capture skipped: " + e.Message);
        }
        finally
        {
            primaryCam.targetTexture = previousTarget;
            primaryCam.rect = previousRect;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    // -------------------------------------------------------------------------
    // HUD Rendering (1280 x 720 ExploreJournal Grid)
    // -------------------------------------------------------------------------

    internal void DrawHud(ExploreJournal ui)
    {
        if (!Active || ui == null) return;
        boundUi = ui;

        ComputeMergedRects(mergeAlpha, out Rect leftRect, out _, out float creaseAlpha);
        if (creaseAlpha > 0.01f && !finished && !paused)
        {
            float seamX = leftRect.width * 1280f;
            var edges = PaperViewport.Edges;
            ui.Box(new Rect(seamX - 2f, edges.y, 4f, edges.height), Alpha(Navy, 0.85f * creaseAlpha));
            ui.Box(new Rect(seamX - 1f, edges.y, 2f, edges.height), Alpha(PaperWhite, 0.92f * creaseAlpha));
        }

        if (flashAlpha > 0.01f)
            ui.Box(new Rect(-200f, -200f, 1680f, 1120f), Alpha(Color.white, flashAlpha * 0.88f));

        if (finished)
        {
            DrawFinishOverlay(ui);
            return;
        }
        if (paused)
        {
            DrawPauseOverlay(ui);
            return;
        }

        if (kind == VisitingDuoKind.YnuStars) DrawYnuHud(ui);
        else DrawWeekendVisitHud(ui);

        if (timerRunning) DrawShutterOverlay(ui);
        else if (timerNoticeRemaining > 0f && !string.IsNullOrEmpty(timerNotice))
        {
            ui.Tab(new Rect(310, 128, 660, 48), Alpha(Navy, 0.92f));
            ui.Box(new Rect(310, 128, 6, 48), Gold);
            ui.Text(timerNotice, new Rect(324, 128, 632, 48), 18, PaperWhite);
        }
    }

    void DrawYnuHud(ExploreJournal ui)
    {
        var stop = ynuStory.stops[ynuStepIndex];
        DrawYnuSideBanner(ui, true, 0f, stop);
        DrawYnuSideBanner(ui, false, 640f, stop);

        if (ynuIntroOpen || ynuClear)
        {
            ui.Tab(new Rect(210, 476, 860, 206), Alpha(PaperWhite, 0.97f));
            ui.Box(new Rect(210, 476, 860, 7), Seal);
            ui.Text(ynuIntroOpen ? ynuStory.title : stop.title, new Rect(240, 490, 800, 40), 25, Navy);
            string body = ynuIntroOpen ? ynuOpeningEcho : stop.reply;
            DrawWrapped(ui, body, new Rect(248, 534, 784, 72), 18, Teal, 38);
            if (ynuClear && ynuExitProgress < 1f)
                ui.Box(new Rect(310, 610, 660f * ynuExitProgress, 4), Gold);
            string prompt = ynuIntroOpen ? ynuStory.ready : ynuStory.depart;
            string leftStatus = ynuStory.names[0] + " · E" + (leftReady ? " ✓" : "");
            string rightStatus = ynuStory.names[1] + " · Enter" + (rightReady ? " ✓" : "");
            ui.Text(prompt, new Rect(240, 614, 800, 26), 15, Rust);
            ui.Text(leftStatus, new Rect(250, 642, 360, 32), 18, Seal);
            ui.Text(rightStatus, new Rect(670, 642, 360, 32), 18, Teal);
            return;
        }

        if (beatTime < ynuStory.readTime * 2f)
        {
            bool firstSpeaker = beatTime < ynuStory.readTime;
            ui.Tab(new Rect(200, 520, 880, 56), Alpha(PaperWhite, 0.95f));
            ui.Box(new Rect(200, 520, 8, 56), firstSpeaker ? Seal : Teal);
            ui.Text(ynuStory.names[firstSpeaker ? 0 : 1], new Rect(216, 522, 108, 52), 17, firstSpeaker ? Seal : Teal);
            ui.Text(firstSpeaker ? stop.lineA : stop.lineB, new Rect(328, 522, 736, 52), 17, Navy, TextAnchor.MiddleLeft);
        }
    }

    void DrawYnuSideBanner(ExploreJournal ui, bool isLeft, float x, YnuStarsStory.Stop stop)
    {
        Color accent = isLeft ? Seal : Teal;
        Vector3 pos = isLeft ? leftTrail.Position : rightTrail.Position;
        Vector3 goal = isLeft ? leftGoal : rightGoal;
        float dist = PlanarDistance(pos, goal);
        bool near = dist <= ynuStory.reachRadius;
        string place = isLeft ? stop.placeA : stop.placeB;
        string roleName = ynuStory.names[isLeft ? 0 : 1];

        ui.Tab(new Rect(x + 28, 22, 584, 62), Alpha(Navy, 0.94f));
        ui.Text(roleName + "   /   " + place, new Rect(x + 48, 24, 410, 42), 18, PaperWhite, TextAnchor.MiddleLeft);
        ui.Text(near ? ynuStory.near : CeilToInt(dist) + " m", new Rect(x + 460, 24, 132, 42), 16, Gold, TextAnchor.MiddleRight);
        for (int i = 0; i < ynuStory.stops.Length; i++)
            ui.Box(new Rect(x + 48 + i * 68f, 70, 62, 4), i <= ynuStepIndex ? Gold : Alpha(Wheat, 0.35f));

        if (ynuIntroOpen || ynuClear) return;

        bool moving = isLeft ? leftTrail.Moving : rightTrail.Moving;
        bool blocked = isLeft ? leftBlocked : rightBlocked;
        string mark = blocked ? ynuStory.stalled : moving ? ynuStory.walking : near ? ynuStory.near : ynuStory.reach;
        if (stop.kind == YnuStarsStory.StopKind.Cipher)
        {
            int mine = isLeft ? leftVote : rightVote;
            int partnerNeed = isLeft ? stop.codeB : stop.codeA;
            bool done = isLeft ? leftDone : rightDone;
            mark = ynuStory.signal + ": " + ynuStory.signs[partnerNeed] + "  /  " + ynuStory.knot + ": " + ynuStory.signs[mine] + (done ? " ✓" : "");
        }
        else if (stop.kind == YnuStarsStory.StopKind.Reflect)
        {
            mark = IsReflectWindowLit() ? ynuStory.light : ynuStory.again;
        }
        else if (stop.kind == YnuStarsStory.StopKind.Supper)
        {
            mark = ynuStory.menus[isLeft ? leftVote : rightVote];
        }
        else if (stop.kind == YnuStarsStory.StopKind.Align && (isLeft ? leftDone : rightDone))
        {
            mark = ynuStory.received;
        }

        ui.Tab(new Rect(x + 30, 588, 580, 108), Alpha(PaperWhite, 0.95f));
        ui.Text(isLeft ? stop.taskA : stop.taskB, new Rect(x + 44, 594, 552, 28), 16, Navy);
        ui.Text(mark, new Rect(x + 44, 622, 552, 26), 16, accent);
        ui.Box(new Rect(x + 62, 653, 516, 4), Rule);
        if (holdProgress > 0f) ui.Box(new Rect(x + 62, 653, 516f * Clamp01(holdProgress), 4), accent);
        ui.Text(ynuStory.keys[isLeft ? 0 : 1], new Rect(x + 44, 661, 552, 28), 13, Rust);
    }

    void DrawWeekendVisitHud(ExploreJournal ui)
    {
        if (wishes == null || wishes.Length == 0) return;
        var wish = wishes[Clamp(wishIndex, 0, wishes.Length - 1)];

        // Left screen: Host Guide header (full campus landmark & distance)
        float distA = PlanarDistance(leftTrail.Position, leftGoal);
        ui.Tab(new Rect(28, 22, 584, 62), Alpha(Navy, 0.94f));
        ui.Text(visitCopy.hostRole + "   /   " + sheet.title + " · " + wish.title, new Rect(46, 24, 430, 40), 17, PaperWhite, TextAnchor.MiddleLeft);
        ui.Text(CeilToInt(distA) + " " + visitCopy.distanceUnit, new Rect(480, 24, 114, 40), 16, Gold, TextAnchor.MiddleRight);
        for (int i = 0; i < wishes.Length; i++)
            ui.Box(new Rect(46 + i * 182f, 70, 170, 4), i < wishIndex ? Gold : i == wishIndex ? Seal : Alpha(Wheat, 0.35f));

        // Right screen: Visiting Friend header + 3-Wish Slip
        float distB = PlanarDistance(rightTrail.Position, rightGoal);
        ui.Tab(new Rect(668, 22, 584, 62), Alpha(Teal, 0.94f));
        ui.Text(visitCopy.guestRole + "   /   " + visitCopy.stepProgress + " " + Min(wishIndex, wishes.Length) + "/" + wishes.Length, new Rect(686, 24, 410, 40), 17, PaperWhite, TextAnchor.MiddleLeft);
        ui.Text(CeilToInt(distB) + " " + visitCopy.distanceUnit, new Rect(1110, 24, 124, 40), 16, Gold, TextAnchor.MiddleRight);

        ui.Tab(new Rect(692, 92, 560, 112), Alpha(PaperWhite, 0.93f));
        ui.Box(new Rect(692, 92, 6, 112), Teal);
        for (int i = 0; i < wishes.Length; i++)
        {
            bool done = i < wishIndex;
            bool current = i == wishIndex;
            string mark = done ? "[✓] " : current ? "[•] " : "[ ] ";
            ui.Text(mark + wishes[i].prompt, new Rect(708, 98 + i * 33f, 532, 30), 14,
                done ? Rust : current ? Navy : Alpha(Ink, 0.7f), TextAnchor.MiddleLeft);
        }

        // Bottom control strips for both players
        bool isSelfie = wish.kind == 2 || wishIndex == wishes.Length - 1;
        string goalPrompt = string.Format(isSelfie ? visitCopy.selfiePrompt : visitCopy.meetPrompt, wish.title);

        ui.Tab(new Rect(30, 588, 580, 108), Alpha(PaperWhite, 0.95f));
        ui.Text(goalPrompt, new Rect(44, 594, 552, 28), 15, Navy);
        ui.Text(leftBlocked ? visitCopy.guideBlocked : leftTrail.Moving ? visitCopy.guideWalking : visitCopy.cameraHint,
            new Rect(44, 622, 552, 24), 14, Seal);
        ui.Box(new Rect(62, 653, 516, 4), Rule);
        if (holdProgress > 0f) ui.Box(new Rect(62, 653, 516f * Clamp01(holdProgress), 4), Seal);
        ui.Text(visitCopy.keysHost, new Rect(44, 661, 552, 28), 13, Rust);

        ui.Tab(new Rect(670, 588, 580, 108), Alpha(PaperWhite, 0.95f));
        ui.Text(wish.prompt, new Rect(684, 594, 552, 28), 15, Navy);
        ui.Text(rightBlocked ? visitCopy.guideBlocked : rightTrail.Moving ? visitCopy.guideWalking : visitCopy.cameraHint,
            new Rect(684, 622, 552, 24), 14, Teal);
        ui.Box(new Rect(702, 653, 516, 4), Rule);
        if (holdProgress > 0f) ui.Box(new Rect(702, 653, 516f * Clamp01(holdProgress), 4), Teal);
        ui.Text(visitCopy.keysGuest, new Rect(684, 661, 552, 28), 13, Rust);

        if (wishBannerTimer > 0f && !string.IsNullOrEmpty(wishBannerText))
        {
            ui.Tab(new Rect(370, 114, 540, 44), Alpha(Navy, 0.92f));
            ui.Box(new Rect(370, 114, 6, 44), Gold);
            ui.Text(wishBannerText, new Rect(384, 114, 512, 44), 18, PaperWhite);
        }
    }

    void DrawShutterOverlay(ExploreJournal ui)
    {
        // Viewfinder corner brackets
        const float pad = 42f, arm = 46f, thick = 4f;
        Color bracket = Alpha(Gold, 0.92f);
        ui.Box(new Rect(pad, pad, arm, thick), bracket);
        ui.Box(new Rect(pad, pad, thick, arm), bracket);
        ui.Box(new Rect(1280f - pad - arm, pad, arm, thick), bracket);
        ui.Box(new Rect(1280f - pad - thick, pad, thick, arm), bracket);
        ui.Box(new Rect(pad, 720f - pad - thick, arm, thick), bracket);
        ui.Box(new Rect(pad, 720f - pad - arm, thick, arm), bracket);
        ui.Box(new Rect(1280f - pad - arm, 720f - pad - thick, arm, thick), bracket);
        ui.Box(new Rect(1280f - pad - thick, 720f - pad - arm, thick, arm), bracket);

        string heading = kind == VisitingDuoKind.YnuStars ? ynuStory.timerTitle : visitCopy.selfieCountdown;
        string prompt = kind == VisitingDuoKind.YnuStars ? ynuStory.timerPrompt : visitCopy.selfieSmile;
        int sec = Max(1, CeilToInt(timerRemaining));

        ui.Tab(new Rect(340, 96, 600, 118), Alpha(Navy, 0.90f));
        ui.Box(new Rect(340, 96, 600, 6), Seal);
        ui.Text(heading, new Rect(360, 106, 430, 34), 19, Gold, TextAnchor.MiddleLeft);
        ui.Text(sec.ToString(), new Rect(800, 102, 120, 74), 48, PaperWhite, TextAnchor.MiddleRight);
        ui.Text(prompt, new Rect(360, 152, 540, 44), 15, PaperWhite, TextAnchor.MiddleLeft);
    }

    void DrawPauseOverlay(ExploreJournal ui)
    {
        ui.Dim();
        ui.Tab(new Rect(360, 190, 560, 320), PaperWhite);
        ui.Box(new Rect(360, 190, 10, 320), Seal);
        string title = kind == VisitingDuoKind.YnuStars ? ynuStory.pauseTitle : visitCopy.pauseTitle;
        string resumeText = kind == VisitingDuoKind.YnuStars ? ynuStory.resume : visitCopy.resume;
        string exitText = kind == VisitingDuoKind.YnuStars ? ynuStory.exit : visitCopy.exit;
        ui.Text(title, new Rect(385, 224, 510, 52), 28, Navy);
        ui.Text(kind == VisitingDuoKind.YnuStars ? ynuStory.keys[0] : visitCopy.keysHost, new Rect(385, 276, 510, 26), 14, Rust);
        ui.Text(kind == VisitingDuoKind.YnuStars ? ynuStory.keys[1] : visitCopy.keysGuest, new Rect(385, 304, 510, 26), 14, Teal);
        ui.Button(resumeText, PauseResumeRect, pauseChoice == 0, 19);
        ui.Button(exitText, PauseExitRect, pauseChoice == 1, 19);
    }

    void DrawFinishOverlay(ExploreJournal ui)
    {
        ui.Dim();
        ui.Tab(new Rect(150, 78, 980, 564), PaperWhite);
        ui.Box(new Rect(150, 78, 980, 8), kind == VisitingDuoKind.YnuStars ? Seal : Teal);

        string header = kind == VisitingDuoKind.YnuStars ? ynuStory.finalTitle : visitCopy.completeTitle;
        ui.Text(header, new Rect(190, 108, 900, 48), 28, Navy);
        ui.Box(new Rect(200, 162, 880, 2), Fawn);

        // Postcard photo frame on left
        ui.Tab(new Rect(204, 194, 420, 274), PaperWhite);
        ui.Box(new Rect(212, 202, 404, 258), Navy);
        if (capturedPhoto)
            ui.Box(new Rect(218, 208, 392, 246), Color.white, capturedPhoto);
        else
            ui.Box(new Rect(218, 208, 392, 246), Alpha(Teal, 0.8f));

        if (kind == VisitingDuoKind.YnuStars)
        {
            ui.Text(ynuStory.sent, new Rect(654, 196, 430, 36), 19, Seal, TextAnchor.MiddleLeft);
            DrawWrapped(ui, ynuStory.replies[Clamp(ynuEnding, 0, 2)], new Rect(654, 242, 430, 108), 17, Navy, 22, TextAnchor.MiddleLeft);
            ui.Box(new Rect(654, 356, 420, 2), Rule);
            DrawWrapped(ui, ynuStory.xianHook, new Rect(654, 368, 430, 108), 15, Teal, 24, TextAnchor.MiddleLeft);
            string pngNote = exportFailed ? ynuStory.postcardFailed : ynuStory.postcardSaved;
            ui.Text(pngNote, new Rect(204, 486, 450, 32), 14, Rust, TextAnchor.MiddleLeft);
            ui.Button(ynuStory.exit, FinishExitRect, true, 19);
        }
        else
        {
            ui.Text(sheet.title + " · " + visitCopy.title, new Rect(654, 196, 430, 36), 21, Teal, TextAnchor.MiddleLeft);
            DrawWrapped(ui, visitCopy.completeSub, new Rect(654, 242, 430, 72), 17, Navy, 22, TextAnchor.MiddleLeft);
            ui.Text(visitCopy.dishPrefix + " : " + campusDishLine, new Rect(654, 324, 430, 34), 17, Seal, TextAnchor.MiddleLeft);
            ui.Box(new Rect(654, 364, 420, 2), Rule);
            if (wishes != null)
            {
                for (int i = 0; i < wishes.Length; i++)
                    ui.Text("[✓] " + wishes[i].title, new Rect(654, 376 + i * 32f, 430, 28), 16, Navy, TextAnchor.MiddleLeft);
            }
            string pngNote = exportFailed ? visitCopy.postcardFailed : visitCopy.postcardSaved;
            ui.Text(pngNote, new Rect(204, 486, 450, 32), 14, Rust, TextAnchor.MiddleLeft);
            ui.Button(visitCopy.exit, FinishExitRect, true, 19);
        }
    }

    static void DrawWrapped(ExploreJournal ui, string text, Rect area, int size, Color color, int charsPerLine, TextAnchor align = TextAnchor.MiddleCenter)
    {
        if (string.IsNullOrEmpty(text)) return;
        int limit = Max(8, charsPerLine);
        var lines = new List<string>(4);
        int pos = 0;
        while (pos < text.Length && lines.Count < 4)
        {
            int take = Min(limit, text.Length - pos);
            lines.Add(text.Substring(pos, take));
            pos += take;
        }
        float lineHeight = Min(area.height / Max(1, lines.Count), size + 10f);
        float startY = area.y + (area.height - lineHeight * lines.Count) * 0.5f;
        for (int i = 0; i < lines.Count; i++)
            ui.Text(lines[i], new Rect(area.x, startY + i * lineHeight, area.width, lineHeight), size, color, align);
    }

    // -------------------------------------------------------------------------
    // 1600 x 1000 Origami Commemorative Postcard PNG Exporter (Zero Texture Leak)
    // -------------------------------------------------------------------------

    internal static string ExportPostcardPng(
        string campusTitle,
        string subtitle,
        string dishLine,
        string dateText,
        Color32 accent,
        Texture2D snapshot = null)
    {
        var pixels = new Color32[PostcardWidth * PostcardHeight];

        Color32 paperBg = new(252, 245, 229, 255);
        Color32 navyInk = new(23, 52, 81, 255);
        Color32 goldLine = new(212, 164, 58, 255);
        Color32 vermilion = new(181, 48, 35, 255);
        Color32 creamMat = new(255, 252, 244, 255);
        Color32 shadowTint = new(206, 187, 158, 255);
        Color32 rustRule = new(168, 129, 92, 255);

        // 1. Warm handmade washi paper background with fine fiber grain and subtle laid lines.
        for (int y = 0; y < PostcardHeight; y++)
        {
            int row = y * PostcardWidth;
            bool laid = (y % 22) == 0;
            float vy = (y - PostcardHeight * 0.5f) / (PostcardHeight * 0.5f);
            for (int x = 0; x < PostcardWidth; x++)
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                int grain = (int)((h >> 24) & 7u) - 3;
                float vx = (x - PostcardWidth * 0.5f) / (PostcardWidth * 0.5f);
                int vig = (int)(-(vx * vx + vy * vy) * 7f);
                int delta = grain + vig + (laid ? -4 : 0);
                pixels[row + x] = new Color32(
                    (byte)Clamp(paperBg.r + delta, 0, 255),
                    (byte)Clamp(paperBg.g + delta, 0, 255),
                    (byte)Clamp(paperBg.b + delta, 0, 255),
                    255);
            }
        }

        // 2. Navy outer stationery frame + gold embossed inner rule + 4 origami corner triangles.
        DrawRectOutline(pixels, 24, 24, PostcardWidth - 48, PostcardHeight - 48, 8, navyInk);
        DrawRectOutline(pixels, 40, 40, PostcardWidth - 80, PostcardHeight - 80, 3, goldLine);
        DrawCornerTriangle(pixels, 24, 24, 34, 1, 1, navyInk);
        DrawCornerTriangle(pixels, PostcardWidth - 25, 24, 34, -1, 1, navyInk);
        DrawCornerTriangle(pixels, 24, PostcardHeight - 25, 34, 1, -1, navyInk);
        DrawCornerTriangle(pixels, PostcardWidth - 25, PostcardHeight - 25, 34, -1, -1, navyInk);

        // 3. Upper photograph mount area (x: 68..1532, y: 254..932).
        const int frameX = 68, frameY = 254, frameW = 1464, frameH = 678;
        FillRect(pixels, frameX + 8, frameY - 8, frameW, frameH, shadowTint);
        FillRect(pixels, frameX, frameY, frameW, frameH, creamMat);
        DrawRectOutline(pixels, frameX, frameY, frameW, frameH, 3, goldLine);

        const int photoX = frameX + 12, photoY = frameY + 12, photoW = frameW - 24, photoH = frameH - 24;
        if (snapshot != null && snapshot.isReadable && snapshot.width > 0 && snapshot.height > 0)
            BlitCoverSnapshot(pixels, photoX, photoY, photoW, photoH, snapshot);
        else
            PaintOrigamiScenicArtwork(pixels, photoX, photoY, photoW, photoH, accent, HashText(campusTitle ?? "Campus"));

        // Classic photo-mount corners
        DrawCornerTriangle(pixels, photoX, photoY, 26, 1, 1, navyInk);
        DrawCornerTriangle(pixels, photoX + photoW - 1, photoY, 26, -1, 1, navyInk);
        DrawCornerTriangle(pixels, photoX, photoY + photoH - 1, 26, 1, -1, navyInk);
        DrawCornerTriangle(pixels, photoX + photoW - 1, photoY + photoH - 1, 26, -1, -1, navyInk);

        // 4. Bottom stationery footer (y: 58..236): info bars, gold rules, stamp & vermilion postmark.
        FillRect(pixels, 76, 78, 10, 140, accent);
        FillRect(pixels, 104, 174, 932, 2, goldLine);
        FillRect(pixels, 104, 126, 932, 2, rustRule);
        FillRect(pixels, 104, 82, 932, 2, rustRule);
        FillRect(pixels, 1068, 76, 3, 144, goldLine);

        // Clean bitmap header & date line + decorative calligraphy signature seals for non-ASCII fields
        string headerAscii = "ORIGAMI CAMPUS  /  DUO POSTCARD";
        DrawBitmapText(pixels, 108, 188, headerAscii, 3, navyInk);
        DrawSignatureMotif(pixels, 108, 138, campusTitle, subtitle, accent, navyInk);
        string cleanDate = string.IsNullOrWhiteSpace(dateText) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : dateText.Trim();
        DrawBitmapText(pixels, 108, 94, cleanDate, 3, vermilion);
        DrawSignatureMotif(pixels, 420, 92, dishLine, campusTitle, goldLine, rustRule);

        // Perforated postage stamp (x: 1106..1234, y: 84..212)
        FillRect(pixels, 1106, 84, 128, 128, creamMat);
        DrawRectOutline(pixels, 1106, 84, 128, 128, 3, navyInk);
        FillRect(pixels, 1118, 96, 104, 104, accent);
        DrawOrigamiDiamond(pixels, 1170, 148, 34, goldLine, creamMat);

        // Vermilion postmark seal (center 1412, 148) + 4 wavy postal cancellation lines
        DrawPostmark(pixels, 1412, 148, 66, vermilion);
        for (int wave = 0; wave < 4; wave++)
        {
            int baseY = 114 + wave * 22;
            for (int x = 1244; x <= 1336; x++)
            {
                int wy = baseY + RoundToInt(Sin((x - 1244) * 0.12f) * 4f);
                FillRect(pixels, x, wy, 2, 3, vermilion);
            }
        }

        Texture2D tex = new Texture2D(PostcardWidth, PostcardHeight, TextureFormat.RGBA32, false);
        try
        {
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            if (png == null || png.Length == 0) return null;

            string directory = Path.Combine(LocalRecords.Root, "Imported", "Postcards");
            Directory.CreateDirectory(directory);
            string slug = SanitizeFileSlug(campusTitle);
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            string fileName = $"Postcard-{slug}-{stamp}-{Guid.NewGuid().ToString("N").Substring(0, 6)}.png";
            string destination = Path.Combine(directory, fileName);
            string tempPath = destination + ".tmp";
            try
            {
                File.WriteAllBytes(tempPath, png);
                if (File.Exists(destination)) File.Replace(tempPath, destination, null);
                else File.Move(tempPath, destination);
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            return destination;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or UnityException)
        {
            Debug.LogWarning("Postcard PNG export failed: " + e.Message);
            return null;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    static void BlitCoverSnapshot(Color32[] dst, int dx, int dy, int dw, int dh, Texture2D src)
    {
        Color32[] srcPixels = src.GetPixels32();
        int sw = src.width, sh = src.height;
        float dstAspect = (float)dw / dh;
        float srcAspect = (float)sw / sh;
        float cropW = sw, cropH = sh, offX = 0f, offY = 0f;
        if (srcAspect > dstAspect)
        {
            cropW = sh * dstAspect;
            offX = (sw - cropW) * 0.5f;
        }
        else
        {
            cropH = sw / dstAspect;
            offY = (sh - cropH) * 0.5f;
        }

        for (int y = 0; y < dh; y++)
        {
            float sy = offY + (y + 0.5f) / dh * cropH - 0.5f;
            int y0 = Clamp(FloorToInt(sy), 0, sh - 1);
            int y1 = Min(y0 + 1, sh - 1);
            float fy = Clamp01(sy - y0);
            int dstRow = (dy + y) * PostcardWidth + dx;
            for (int x = 0; x < dw; x++)
            {
                float sx = offX + (x + 0.5f) / dw * cropW - 0.5f;
                int x0 = Clamp(FloorToInt(sx), 0, sw - 1);
                int x1 = Min(x0 + 1, sw - 1);
                float fx = Clamp01(sx - x0);
                Color32 c00 = srcPixels[y0 * sw + x0];
                Color32 c10 = srcPixels[y0 * sw + x1];
                Color32 c01 = srcPixels[y1 * sw + x0];
                Color32 c11 = srcPixels[y1 * sw + x1];
                float r = Lerp(Lerp(c00.r, c10.r, fx), Lerp(c01.r, c11.r, fx), fy);
                float g = Lerp(Lerp(c00.g, c10.g, fx), Lerp(c01.g, c11.g, fx), fy);
                float b = Lerp(Lerp(c00.b, c10.b, fx), Lerp(c01.b, c11.b, fx), fy);
                dst[dstRow + x] = new Color32((byte)Clamp(r, 0, 255), (byte)Clamp(g, 0, 255), (byte)Clamp(b, 0, 255), 255);
            }
        }
    }

    static void PaintOrigamiScenicArtwork(Color32[] dst, int px, int py, int pw, int ph, Color32 accent, ulong hash)
    {
        Color32 skyTop = new(22, 46, 82, 255);
        Color32 skyMid = new(
            (byte)Clamp((62 + accent.r) / 2, 24, 220),
            (byte)Clamp((96 + accent.g) / 2, 34, 210),
            (byte)Clamp((132 + accent.b) / 2, 54, 220), 255);
        Color32 skyLow = new(246, 206, 152, 255);
        Color32 ridgeFar = new(44, 72, 108, 255);
        Color32 ridgeNear = new(27, 52, 80, 255);
        Color32 waterBase = new(34, 76, 106, 255);
        Color32 lanternGlow = new(255, 215, 96, 255);

        int waterLine = ph / 4;
        for (int y = 0; y < ph; y++)
        {
            float v = (float)y / ph;
            int row = (py + y) * PostcardWidth + px;
            for (int x = 0; x < pw; x++)
            {
                float u = (float)x / pw;
                Color32 c;
                if (y < waterLine)
                {
                    float wv = (float)y / waterLine;
                    float ripple = Sin(x * 0.045f + y * 0.28f) * 6f;
                    c = LerpColor(waterBase, skyLow, wv * 0.38f);
                    c = ShiftColor(c, RoundToInt(ripple));
                }
                else
                {
                    float sv = InverseLerp(waterLine, ph, y);
                    c = sv < 0.45f
                        ? LerpColor(skyLow, skyMid, sv / 0.45f)
                        : LerpColor(skyMid, skyTop, (sv - 0.45f) / 0.55f);

                    float farRidge = waterLine + ph * (0.20f + 0.14f * Abs(Sin(u * PI * 2.4f + 0.4f)));
                    float nearRidge = waterLine + ph * (0.12f + 0.10f * Abs(Cos(u * PI * 3.1f + 1.1f)));
                    if (y < nearRidge) c = ridgeNear;
                    else if (y < farRidge) c = ridgeFar;
                }
                // Subtle diagonal origami fold crease sheen
                float creaseDist = Abs((u * 1.15f - v) - 0.18f);
                if (creaseDist < 0.004f) c = ShiftColor(c, 16);
                dst[row + x] = c;
            }
        }

        // Paper moon and scattered crisp origami stars
        FillDisc(dst, px + pw - 220, py + ph - 125, 42, new Color32(255, 244, 212, 255));
        ulong rng = hash ^ 0x517CC1B727220A95UL;
        for (int i = 0; i < 36; i++)
        {
            int sx = px + 40 + (int)(SplitMix64(ref rng) % (ulong)(pw - 80));
            int sy = py + waterLine + ph / 3 + (int)(SplitMix64(ref rng) % (ulong)(ph - waterLine - ph / 3 - 28));
            int r = 3 + (int)(SplitMix64(ref rng) % 4UL);
            FillRect(dst, sx - r, sy - 1, r * 2 + 1, 3, lanternGlow);
            FillRect(dst, sx - 1, sy - r, 3, r * 2 + 1, lanternGlow);
        }

        // Two origami paper companions standing together beside the water
        int centerX = px + pw / 2;
        int feetY = py + waterLine - 10;
        DrawPaperCompanionSilhouette(dst, centerX - 46, feetY, new Color32(214, 72, 48, 255), new Color32(252, 245, 229, 255));
        DrawPaperCompanionSilhouette(dst, centerX + 46, feetY, new Color32(34, 122, 126, 255), new Color32(252, 245, 229, 255));
        FillDisc(dst, centerX, feetY + 84, 13, lanternGlow);
    }

    static void DrawPaperCompanionSilhouette(Color32[] dst, int cx, int feetY, Color32 coat, Color32 cream)
    {
        for (int h = 0; h < 74; h++)
        {
            int halfW = Max(6, 28 - h / 4);
            FillRect(dst, cx - halfW, feetY + h, halfW * 2, 1, coat);
        }
        FillDisc(dst, cx, feetY + 90, 18, cream);
        FillRect(dst, cx - 20, feetY + 98, 40, 12, new Color32(23, 52, 81, 255));
    }

    static void DrawPostmark(Color32[] dst, int cx, int cy, int radius, Color32 ink)
    {
        int r2Outer = radius * radius;
        int r2Inner = (radius - 6) * (radius - 6);
        int r2MidOut = (radius - 16) * (radius - 16);
        int r2MidIn = (radius - 20) * (radius - 20);
        for (int dy = -radius; dy <= radius; dy++)
        {
            int y = cy + dy;
            if (y < 0 || y >= PostcardHeight) continue;
            int row = y * PostcardWidth;
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = cx + dx;
                if (x < 0 || x >= PostcardWidth) continue;
                int d2 = dx * dx + dy * dy;
                bool ring = (d2 <= r2Outer && d2 >= r2Inner) || (d2 <= r2MidOut && d2 >= r2MidIn);
                if (!ring) continue;
                uint grain = (uint)(x * 1664525 + y * 1013904223);
                if (((grain >> 24) & 7u) == 0u) continue;
                dst[row + x] = ink;
            }
        }
        DrawOrigamiDiamond(dst, cx, cy, 18, ink, new Color32(252, 245, 229, 255));
    }

    static void DrawOrigamiDiamond(Color32[] dst, int cx, int cy, int r, Color32 outer, Color32 inner)
    {
        for (int dy = -r; dy <= r; dy++)
        {
            int span = r - Abs(dy);
            FillRect(dst, cx - span, cy + dy, span * 2 + 1, 1, outer);
        }
        int ir = r / 2;
        for (int dy = -ir; dy <= ir; dy++)
        {
            int span = ir - Abs(dy);
            FillRect(dst, cx - span, cy + dy, span * 2 + 1, 1, inner);
        }
    }

    static void DrawSignatureMotif(Color32[] dst, int startX, int y, string primary, string secondary, Color32 c1, Color32 c2)
    {
        ulong h = HashText(primary) ^ (HashText(secondary) << 1);
        int x = startX;
        int blocks = Clamp((primary?.Length ?? 4) + 3, 5, 16);
        for (int i = 0; i < blocks && x < 1010; i++)
        {
            ulong v = SplitMix64(ref h);
            int w = 14 + (int)(v % 22UL);
            int thick = 6 + (int)((v >> 8) % 8UL);
            FillRect(dst, x, y + (i % 2) * 3, w, thick, (i & 1) == 0 ? c1 : c2);
            x += w + 8;
        }
    }

    static void DrawBitmapText(Color32[] dst, int startX, int startY, string text, int scale, Color32 color)
    {
        if (string.IsNullOrEmpty(text)) return;
        int cursorX = startX;
        for (int i = 0; i < text.Length; i++)
        {
            byte[] glyph = Glyph5x7(char.ToUpperInvariant(text[i]));
            for (int row = 0; row < 7; row++)
            {
                byte bits = glyph[row];
                int py = startY + (6 - row) * scale;
                for (int col = 0; col < 5; col++)
                {
                    if ((bits & (1 << (4 - col))) != 0)
                        FillRect(dst, cursorX + col * scale, py, scale, scale, color);
                }
            }
            cursorX += 6 * scale;
        }
    }

    static byte[] Glyph5x7(char ch) => ch switch
    {
        '0' => new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E },
        '1' => new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E },
        '2' => new byte[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F },
        '3' => new byte[] { 0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E },
        '4' => new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 },
        '5' => new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E },
        '6' => new byte[] { 0x0E, 0x10, 0x1E, 0x11, 0x11, 0x11, 0x0E },
        '7' => new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 },
        '8' => new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E },
        '9' => new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x01, 0x0E },
        'A' => new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
        'B' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E },
        'C' => new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E },
        'D' => new byte[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E },
        'E' => new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F },
        'F' => new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 },
        'G' => new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F },
        'H' => new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 },
        'I' => new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E },
        'J' => new byte[] { 0x07, 0x02, 0x02, 0x02, 0x02, 0x12, 0x0C },
        'K' => new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 },
        'L' => new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F },
        'M' => new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 },
        'N' => new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 },
        'O' => new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        'P' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 },
        'Q' => new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D },
        'R' => new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 },
        'S' => new byte[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E },
        'T' => new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 },
        'U' => new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E },
        'V' => new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 },
        'W' => new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 },
        'X' => new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 },
        'Y' => new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 },
        'Z' => new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F },
        '-' => new byte[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 },
        '/' => new byte[] { 0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10 },
        '.' => new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C },
        ':' => new byte[] { 0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00 },
        _ => new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }
    };

    static void FillRect(Color32[] dst, int rx, int ry, int rw, int rh, Color32 color)
    {
        int x0 = Max(0, rx), y0 = Max(0, ry);
        int x1 = Min(PostcardWidth, rx + rw), y1 = Min(PostcardHeight, ry + rh);
        for (int y = y0; y < y1; y++)
        {
            int row = y * PostcardWidth;
            for (int x = x0; x < x1; x++) dst[row + x] = color;
        }
    }

    static void DrawRectOutline(Color32[] dst, int rx, int ry, int rw, int rh, int thick, Color32 color)
    {
        FillRect(dst, rx, ry, rw, thick, color);
        FillRect(dst, rx, ry + rh - thick, rw, thick, color);
        FillRect(dst, rx, ry, thick, rh, color);
        FillRect(dst, rx + rw - thick, ry, thick, rh, color);
    }

    static void DrawCornerTriangle(Color32[] dst, int cx, int cy, int size, int sx, int sy, Color32 color)
    {
        for (int i = 0; i < size; i++)
        for (int j = 0; j < size - i; j++)
        {
            int x = cx + i * sx;
            int y = cy + j * sy;
            if (x >= 0 && x < PostcardWidth && y >= 0 && y < PostcardHeight)
                dst[y * PostcardWidth + x] = color;
        }
    }

    static void FillDisc(Color32[] dst, int cx, int cy, int r, Color32 color)
    {
        int r2 = r * r;
        for (int dy = -r; dy <= r; dy++)
        {
            int y = cy + dy;
            if (y < 0 || y >= PostcardHeight) continue;
            int row = y * PostcardWidth;
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > r2) continue;
                int x = cx + dx;
                if (x >= 0 && x < PostcardWidth) dst[row + x] = color;
            }
        }
    }

    static Color32 LerpColor(Color32 a, Color32 b, float t)
    {
        float u = Clamp01(t);
        return new Color32(
            (byte)RoundToInt(Lerp(a.r, b.r, u)),
            (byte)RoundToInt(Lerp(a.g, b.g, u)),
            (byte)RoundToInt(Lerp(a.b, b.b, u)),
            255);
    }

    static Color32 ShiftColor(Color32 c, int delta) => new(
        (byte)Clamp(c.r + delta, 0, 255),
        (byte)Clamp(c.g + delta, 0, 255),
        (byte)Clamp(c.b + delta, 0, 255),
        255);

    static string SanitizeFileSlug(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) return "Campus";
        var chars = new List<char>(label.Length);
        for (int i = 0; i < label.Length && chars.Count < 24; i++)
        {
            char c = label[i];
            if ((c is >= 'a' and <= 'z') || (c is >= 'A' and <= 'Z') || (c is >= '0' and <= '9'))
                chars.Add(c);
        }
        return chars.Count > 0 ? new string(chars.ToArray()) : "Campus" + (HashText(label) & 0xFFFFUL).ToString("X4");
    }

    static Vector3 ResolveSiteDoor(string siteId, CampusSheet sheet)
    {
        if (sheet?.sites != null && !string.IsNullOrEmpty(siteId))
        {
            for (int i = 0; i < sheet.sites.Length; i++)
            {
                var site = sheet.sites[i];
                if (site != null && site.id == siteId) return site.Door;
            }
        }
        return sheet != null ? sheet.Start : Vector3.zero;
    }

    static Vector3 SnapWalkable(CampusTrail trail, Vector3 desired)
    {
        if (trail.Nearest(desired, out var safe)) return safe;
        return trail.Position;
    }

    static string ResolveCampusDishLine(string sceneName, string fallback)
    {
        try
        {
            var asset = Resources.Load<TextAsset>("SupperZh");
            if (!asset || string.IsNullOrWhiteSpace(asset.text)) return fallback;
            var table = JsonUtility.FromJson<SupperLookup>(asset.text);
            if (table?.pages == null) return fallback;
            var page = Array.Find(table.pages, p => p != null && p.scene == sceneName);
            if (page?.dishes != null && page.dishes.Length >= 2)
                return page.dishes[0] + " · " + page.dishes[1];
        }
        catch (Exception) { }
        return fallback ?? "";
    }

    static void DestroySafe(UnityEngine.Object obj)
    {
        if (!obj) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
        else UnityEngine.Object.DestroyImmediate(obj);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Camera.onPreRender -= OnCameraPreRender;
        leftWalker?.Dispose();
        rightWalker?.Dispose();
        paper.Dispose();
        if (capturedPhoto)
        {
            UnityEngine.Object.DestroyImmediate(capturedPhoto);
            capturedPhoto = null;
        }
        if (guestCam)
        {
            guestCam.enabled = false;
            DestroySafe(guestCam.gameObject);
        }
        if (primaryCam)
        {
            primaryCam.rect = originalRect;
            primaryCam.orthographic = originalOrtho;
            primaryCam.fieldOfView = originalFov;
        }
        Shader.SetGlobalFloat("_Evening", originalEvening);
        if (soloWalkerHidden) soloWalkerHidden.gameObject.SetActive(true);
        if (root) DestroySafe(root.gameObject);
    }
}
