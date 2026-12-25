using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;

// Per-campus Three Slips (Morning / Dusk / Night), Pop-Up Landmark Bookmark,
// Intra-University Heritage Echo, and Cross-Campus Ticket Pocket journal.
internal sealed class CampusSlips : IDisposable
{
    const float ClueRadius = 4.0f;
    const float TargetRadius = 4.5f;
    const float SecretRadius = 4.5f;
    const int TabCount = 4;
    const int TicketsPerPage = 4;

    static readonly Rect HudRect = new(24, 116, 174, 34);
    static readonly Rect PanelRect = new(84, 58, 1112, 604);
    static readonly Rect CloseRect = new(1024, 76, 142, 40);
    static readonly Rect PrevPageRect = new(824, 568, 116, 36);
    static readonly Rect NextPageRect = new(1042, 568, 116, 36);

    [Serializable]
    sealed class SupperPageBrief
    {
        public string scene, title, stop;
    }

    [Serializable]
    sealed class SupperCatalogBrief
    {
        public SupperPageBrief[] pages;
    }

    static SupperPageBrief[] cachedSupperPages;

    [Serializable]
    internal sealed class SlipRecord
    {
        public int version = 1;
        public string scene = "";
        public bool morningClueFound;
        public bool morningComplete;
        public bool duskComplete;
        public bool popupUnlocked;
    }

    sealed class MarkerBeacon
    {
        internal readonly Transform root;
        internal readonly Transform envelope;
        internal readonly Transform halo;
        internal readonly float phase;

        internal MarkerBeacon(Transform parent, Vector3 pos, float yaw, string sealHex, float phase, string label)
        {
            this.phase = phase;
            root = Paper.Group(parent, pos.x, pos.y, pos.z, label);
            halo = Paper.Oval(root, 0f, .02f, 0f, .52f, .52f, Paper.Gold, flat: true);
            Paper.Oval(root, 0f, .026f, 0f, .34f, .34f, Paper.Cream, flat: true);

            envelope = Paper.Group(root, 0f, .24f, 0f, "Envelope");
            envelope.localEulerAngles = new Vector3(14f, yaw, 0f);
            Paper.Box(envelope, 0f, 0f, 0f, .44f, .035f, .30f, Paper.Cream);
            Paper.Box(envelope, 0f, .022f, .03f, .40f, .016f, .18f, Paper.Gold);
            Paper.Box(envelope, 0f, .034f, -.01f, .085f, .016f, .085f, sealHex);
        }

        internal void Animate(bool visible, float time)
        {
            if (!root) return;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            float bob = Sin(time * 2.2f + phase) * .045f;
            envelope.localPosition = new Vector3(0f, .24f + bob, 0f);
            envelope.localRotation = Quaternion.Euler(14f, time * 26f + phase * 57.3f, 0f);
            float pulse = 1f + Sin(time * 3.1f + phase) * .09f;
            halo.localScale = new Vector3(.52f * pulse, .52f * pulse, 1f);
        }
    }

    readonly string scene;
    readonly string campusDisplay;
    readonly string storageKey;
    readonly CampusSheet sheet;
    readonly CampusLifeSheet life;
    readonly CampusSupper supper;
    readonly Func<bool> nightProbe;
    readonly SlipRecord record;
    readonly Transform host;

    readonly bool hasCluePos, hasTargetPos, hasSecretPos;
    readonly Vector3 cluePos, targetPos, secretPos;
    readonly string clueSiteTitle, targetSiteTitle, secretSiteTitle;
    readonly string supperTitle, supperStopTitle;
    readonly MarkerBeacon clueMarker, targetMarker, secretMarker;
    readonly Color accent;

    int activeTab;
    int ticketPage;
    bool saveFailed;

    internal bool Available => life != null && life.HasThreeSlips;
    internal bool MorningClueFound => record.morningClueFound;
    internal bool MorningDone => record.morningComplete;
    internal bool DuskDone => record.duskComplete;
    internal bool NightDone => nightProbe != null ? nightProbe() : (supper != null && supper.Meal >= 0);
    internal bool PopUpUnlocked => record.popupUnlocked;
    internal int CollectedCount => (MorningDone ? 1 : 0) + (DuskDone ? 1 : 0) + (NightDone ? 1 : 0);

    internal CampusSlips(Transform parent, CampusSheet sheet, CampusLifeSheet life, CampusSupper supper)
        : this(parent, sheet, life, supper, null) { }

    CampusSlips(Transform parent, CampusSheet sheet, CampusLifeSheet life, CampusSupper supper, Func<bool> nightProbe)
    {
        this.sheet = sheet;
        scene = sheet != null ? sheet.name : (life != null && !string.IsNullOrEmpty(life.campus) ? life.campus : "Xiasha");
        this.life = life ?? CampusLifeSheet.ReadOrDefault(scene);
        this.supper = supper;
        this.nightProbe = nightProbe;
        storageKey = KeyForScene(scene);
        campusDisplay = ResolveCampusDisplay(scene, sheet);
        record = ReadRecord(scene);
        accent = ParseAccent(this.life?.threeSlips?.bookmark?.accentHex);

        if (!Available) return;

        var morning = this.life.threeSlips.morning;
        var dusk = this.life.threeSlips.dusk;

        hasCluePos = CampusLifeSheet.TryResolveSite(morning.clueSiteId, sheet, out cluePos, out float clueYaw);
        hasTargetPos = CampusLifeSheet.TryResolveSite(morning.targetSiteId, sheet, out targetPos, out float targetYaw);
        hasSecretPos = CampusLifeSheet.TryResolveSite(dusk.secretSiteId, sheet, out secretPos, out float secretYaw);

        clueSiteTitle = CampusLifeSheet.ResolveSiteTitle(morning.clueSiteId, sheet);
        targetSiteTitle = CampusLifeSheet.ResolveSiteTitle(morning.targetSiteId, sheet);
        secretSiteTitle = CampusLifeSheet.ResolveSiteTitle(dusk.secretSiteId, sheet);
        ResolveSupperMeta(scene, sheet, out supperTitle, out supperStopTitle);

        if (parent != null)
        {
            host = Paper.Group(parent, title: "Campus slips");
            if (hasCluePos)
            {
                clueMarker = new MarkerBeacon(
                    host, MarkerPosition(morning.clueSiteId, cluePos), clueYaw, Paper.Teal, 0f, "MorningClueSlip");
            }
            if (hasTargetPos)
            {
                targetMarker = new MarkerBeacon(
                    host, MarkerPosition(morning.targetSiteId, targetPos), targetYaw, Paper.Red, 1.9f, "MorningTargetSlip");
            }
            if (hasSecretPos)
            {
                secretMarker = new MarkerBeacon(
                    host, MarkerPosition(dusk.secretSiteId, secretPos), secretYaw, Paper.Orange, 3.7f, "DuskSecretSlip");
            }
            RefreshMarkers(0f);
        }
    }

    Vector3 MarkerPosition(string siteId, Vector3 resolved)
    {
        float y = resolved.y;
        if (sheet != null)
        {
            if (sheet.bridge != null && sheet.bridge.id == siteId)
                y = sheet.DeckTop + .02f;
            else
                y = sheet.Elevation(resolved);
        }
        else
        {
            y = Max(y, .03f);
        }
        return new Vector3(resolved.x, y, resolved.z);
    }

    void RefreshMarkers(float t)
    {
        if (!host) return;
        clueMarker?.Animate(!record.morningClueFound && !record.morningComplete, t);
        targetMarker?.Animate(record.morningClueFound && !record.morningComplete, t);
        secretMarker?.Animate(!record.duskComplete, t);
    }

    internal bool Step(Vector3 playerPos, out string toast)
    {
        toast = null;
        if (!Available) return false;

        RefreshMarkers(Time.unscaledTime);

        bool changed = false;
        var text = StoriesText.Current;
        var morning = life.threeSlips.morning;
        var dusk = life.threeSlips.dusk;

        if (!record.morningClueFound && !record.morningComplete &&
            hasCluePos && HorizontalDistSqr(playerPos, cluePos) <= ClueRadius * ClueRadius)
        {
            record.morningClueFound = true;
            changed = true;
            toast = StoriesText.Fmt(text.toastMorningClueFmt, "{0}: {1}",
                clueSiteTitle, StoriesText.Or(morning.clueTitle, morning.storyTitle));
        }
        else if (record.morningClueFound && !record.morningComplete &&
            hasTargetPos && HorizontalDistSqr(playerPos, targetPos) <= TargetRadius * TargetRadius)
        {
            record.morningComplete = true;
            changed = true;
            toast = StoriesText.Fmt(text.toastMorningDoneFmt, "{0}",
                StoriesText.Or(morning.storyTitle, targetSiteTitle));
        }

        if (!record.duskComplete &&
            hasSecretPos && HorizontalDistSqr(playerPos, secretPos) <= SecretRadius * SecretRadius)
        {
            record.duskComplete = true;
            changed = true;
            toast = StoriesText.Fmt(text.toastDuskDoneFmt, "{0}: {1}",
                StoriesText.Or(dusk.catName, secretSiteTitle),
                StoriesText.Or(dusk.storyTitle, secretSiteTitle));
        }

        if (!record.popupUnlocked && MorningDone && DuskDone && NightDone)
        {
            record.popupUnlocked = true;
            changed = true;
            string bookmarkTitle = StoriesText.Or(life.threeSlips.bookmark?.title, campusDisplay);
            toast = StoriesText.Fmt(text.toastPopUpFmt, "{0}", bookmarkTitle);
        }

        if (changed)
        {
            saveFailed = !WriteRecord(storageKey, record);
            RefreshMarkers(Time.unscaledTime);
            return true;
        }
        return false;
    }

    internal bool RequestOpen(ExploreJournal ui, Keyboard k, Mouse m)
    {
        if (!Available) return false;
        bool pressed = k != null && k.jKey.wasPressedThisFrame;
        bool clicked = m != null && m.leftButton.wasPressedThisFrame && ui != null && ui.Over(HudRect);
        if (!pressed && !clicked) return false;
        ticketPage = 0;
        return true;
    }

    internal bool Input(ExploreJournal ui, Keyboard k)
    {
        if (!Available) return true;
        if (ui.Hit(CloseRect) || (k != null && (k.escapeKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame)))
            return true;

        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)
                activeTab = (activeTab + TabCount - 1) % TabCount;
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)
                activeTab = (activeTab + 1) % TabCount;
            if (k.digit1Key.wasPressedThisFrame) activeTab = 0;
            if (k.digit2Key.wasPressedThisFrame) activeTab = 1;
            if (k.digit3Key.wasPressedThisFrame) activeTab = 2;
            if (k.digit4Key.wasPressedThisFrame) activeTab = 3;
        }

        for (int i = 0; i < TabCount; i++)
        {
            if (ui.Hit(TabButtonRect(i)))
                activeTab = i;
        }

        if (activeTab == 3)
        {
            int count = CampusTickets.Current.All.Length;
            int totalPages = Max(1, (count + TicketsPerPage - 1) / TicketsPerPage);
            if (ui.Hit(PrevPageRect) || (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)))
                ticketPage = (ticketPage + totalPages - 1) % totalPages;
            if (ui.Hit(NextPageRect) || (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)))
                ticketPage = (ticketPage + 1) % totalPages;
            ticketPage = Clamp(ticketPage, 0, totalPages - 1);
        }

        return false;
    }

    internal void DrawHud(ExploreJournal ui)
    {
        if (ui == null || ui.Scenic || !Available) return;
        var text = StoriesText.Current;
        bool hover = ui.Over(HudRect);
        Color stock = hover ? Navy : Alpha(PaperWhite, .95f);
        Color ribbon = PopUpUnlocked ? Gold : CollectedCount > 0 ? Seal : Teal;

        ui.Tab(HudRect, stock);
        ui.Box(new Rect(HudRect.x, HudRect.y, 6, HudRect.height), ribbon);

        string core = StoriesText.Fmt(text.hudLabel, "Slips {0}/3", CollectedCount);
        string label = TouchDeck.Enabled ? core : core + "   ·   J";
        ui.Text(label, new Rect(HudRect.x + 12, HudRect.y, HudRect.width - 18, HudRect.height), 15, hover ? PaperWhite : Navy, TextAnchor.MiddleLeft);

        // Compact 3-pip progress indicator along right edge when touch mode is active.
        if (TouchDeck.Enabled)
        {
            bool[] lit = { MorningDone, DuskDone, NightDone };
            for (int i = 0; i < 3; i++)
            {
                Vector2 dot = new(HudRect.xMax - 42 + i * 14, HudRect.center.y);
                ui.Dot(dot, 4.5f, lit[i] ? Gold : Alpha(Rule, .9f));
            }
        }
    }

    internal void DrawJournal(ExploreJournal ui)
    {
        if (ui == null || !Available) return;
        var text = StoriesText.Current;

        ui.Dim();
        ui.Tab(PanelRect, PaperWhite);
        ui.Box(new Rect(PanelRect.x, PanelRect.y, 12, PanelRect.height), accent);

        string heading = campusDisplay + "   /   " + StoriesText.Or(text.journalTitle, "Three Slips");
        ui.Text(heading, new Rect(PanelRect.x + 36, PanelRect.y + 18, 660, 42), 25, Navy, TextAnchor.MiddleLeft);

        string tally = CollectedCount + " / 3";
        if (PopUpUnlocked) tally = StoriesText.Or(text.hudDone, "Complete") + "   " + tally;
        ui.Text(tally, new Rect(PanelRect.x + 706, PanelRect.y + 20, 210, 38), 18, PopUpUnlocked ? Gold : accent, TextAnchor.MiddleRight);

        ui.Button(StoriesText.Or(text.btnClose, Edition.Text.close), CloseRect, false, 16);

        string[] tabNames =
        {
            StoriesText.Or(text.tabSlips, "Slips"),
            StoriesText.Or(text.tabBookmark, "Bookmark"),
            StoriesText.Or(text.tabHeritage, "Heritage"),
            StoriesText.Or(text.tabTickets, "Tickets")
        };
        for (int i = 0; i < TabCount; i++)
            ui.Button(tabNames[i], TabButtonRect(i), activeTab == i, 17);

        ui.Box(new Rect(PanelRect.x + 36, PanelRect.y + 124, PanelRect.width - 66, 2), Rule);

        switch (activeTab)
        {
            case 0: DrawSlipsTab(ui, text); break;
            case 1: DrawBookmarkTab(ui, text); break;
            case 2: DrawHeritageTab(ui, text); break;
            case 3: DrawTicketsTab(ui, text); break;
        }

        ui.Box(new Rect(PanelRect.x + 36, PanelRect.yMax - 48, PanelRect.width - 66, 1), Rule);
        string footerLeft = saveFailed
            ? StoriesText.Or(text.saveError, Edition.Text.writeError)
            : StoriesText.Or(text.footerKeys, "A / D  ·  Esc / J");
        ui.Text(footerLeft, new Rect(PanelRect.x + 36, PanelRect.yMax - 42, 650, 32), 15, saveFailed ? Seal : Rust, TextAnchor.MiddleLeft);
        ui.Text(StoriesText.Or(text.storyWatermark, "Paper Stationery"),
            new Rect(PanelRect.xMax - 360, PanelRect.yMax - 42, 330, 32), 14, Teal, TextAnchor.MiddleRight);
    }

    void DrawSlipsTab(ExploreJournal ui, StoriesText text)
    {
        float y = PanelRect.y + 142;
        float h = 402;
        float w = 334;
        float gap = 22;
        float x0 = PanelRect.x + 36;

        var morning = life.threeSlips.morning;
        var dusk = life.threeSlips.dusk;

        // Column 1: Morning Slip
        DrawSlipCard(
            ui,
            new Rect(x0, y, w, h),
            MorningDone ? Teal : MorningClueFound ? Gold : Fawn,
            StoriesText.Or(text.morningTag, "Morning"),
            StoriesText.Or(text.morningSub, "Clue"),
            MorningDone ? StoriesText.Or(text.statusDone, "Done")
                : MorningClueFound ? StoriesText.Or(text.statusClue, "Clue")
                : StoriesText.Or(text.statusPending, "Open"),
            MorningDone ? Teal : MorningClueFound ? Seal : Rust,
            MorningDone ? StoriesText.Or(morning.storyTitle, morning.clueTitle) : StoriesText.Or(morning.clueTitle, clueSiteTitle),
            MorningClueFound || MorningDone
                ? StoriesText.Fmt(text.targetLocationFmt, "{0}", targetSiteTitle)
                : StoriesText.Fmt(text.clueLocationFmt, "{0}", clueSiteTitle),
            MorningDone ? morning.storyBody
                : MorningClueFound ? morning.clueHint
                : StoriesText.Or(text.morningUndiscoveredHint, morning.clueHint));

        // Column 2: Dusk Slip
        DrawSlipCard(
            ui,
            new Rect(x0 + (w + gap), y, w, h),
            DuskDone ? Seal : Fawn,
            StoriesText.Or(text.duskTag, "Dusk"),
            StoriesText.Or(text.duskSub, "Cat Path"),
            DuskDone ? StoriesText.Or(text.statusDone, "Done") : StoriesText.Or(text.statusPending, "Open"),
            DuskDone ? Seal : Rust,
            DuskDone ? StoriesText.Or(dusk.storyTitle, secretSiteTitle) : StoriesText.Fmt(text.catGuideFmt, "{0}", dusk.catName),
            StoriesText.Fmt(text.secretLocationFmt, "{0}", secretSiteTitle),
            DuskDone ? dusk.storyBody : StoriesText.Or(text.duskUndiscoveredHint, ""));

        // Column 3: Night Slip (live from CampusSupper)
        DrawSlipCard(
            ui,
            new Rect(x0 + (w + gap) * 2, y, w, h),
            NightDone ? Navy : Fawn,
            StoriesText.Or(text.nightTag, "Night"),
            StoriesText.Or(text.nightSub, "Supper"),
            NightDone ? StoriesText.Or(text.statusDone, "Done") : StoriesText.Or(text.statusPending, "Open"),
            NightDone ? Navy : Rust,
            StoriesText.Or(supperTitle, StoriesText.Or(text.nightSub, "Supper")),
            StoriesText.Or(supperStopTitle, campusDisplay),
            NightDone ? StoriesText.Or(text.nightDoneHint, "") : StoriesText.Or(text.nightPendingHint, ""));
    }

    static void DrawSlipCard(
        ExploreJournal ui, Rect area, Color stripe,
        string tag, string sub, string status, Color statusColor,
        string heading, string locationLine, string body)
    {
        ui.Box(area, Paper.Dye("faf1dd"));
        ui.Box(new Rect(area.x, area.y, area.width, 7), stripe);
        ui.Box(new Rect(area.x, area.yMax - 1, area.width, 1), Rule);

        ui.Text(tag, new Rect(area.x + 18, area.y + 18, 196, 28), 16, Navy, TextAnchor.MiddleLeft);
        ui.Text(status, new Rect(area.xMax - 108, area.y + 18, 90, 28), 14, statusColor, TextAnchor.MiddleRight);
        ui.Text(sub, new Rect(area.x + 18, area.y + 46, area.width - 36, 24), 14, Rust, TextAnchor.MiddleLeft);
        ui.Box(new Rect(area.x + 18, area.y + 76, area.width - 36, 1), Rule);

        ui.Text(heading ?? "", new Rect(area.x + 18, area.y + 88, area.width - 36, 36), heading != null && heading.Length > 13 ? 17 : 20, Navy, TextAnchor.MiddleLeft);
        ui.Text(locationLine ?? "", new Rect(area.x + 18, area.y + 126, area.width - 36, 26), 14, Teal, TextAnchor.MiddleLeft);

        WriteWrapped(ui, body ?? "", new Rect(area.x + 18, area.y + 162, area.width - 36, 28), 16, 16, Ink, 8);
    }

    void DrawBookmarkTab(ExploreJournal ui, StoriesText text)
    {
        var bm = life.threeSlips.bookmark;
        bool unlocked = PopUpUnlocked;
        Rect stageRect = new(PanelRect.x + 42, PanelRect.y + 148, 492, 386);
        Rect infoRect = new(PanelRect.x + 562, PanelRect.y + 148, 510, 386);

        // Left: Pop-up architectural paper-cut card visualization
        ui.Box(stageRect, unlocked ? Wheat : Paper.Dye("f4ead6"));
        ui.Box(new Rect(stageRect.x, stageRect.y, stageRect.width, 6), unlocked ? Gold : Rule);
        ui.Box(new Rect(stageRect.x, stageRect.yMax - 6, stageRect.width, 6), unlocked ? accent : Rule);

        // Folded horizon crease and popped-up layered silhouette
        float horizonY = stageRect.y + 258;
        ui.Box(new Rect(stageRect.x + 24, stageRect.y + 26, stageRect.width - 48, 232),
            unlocked ? Alpha(PaperWhite, .92f) : Alpha(PaperWhite, .55f));
        ui.Box(new Rect(stageRect.x + 24, horizonY, stageRect.width - 48, 2), unlocked ? Gold : Rule);

        // Diagonal fold guidelines creating pop-up stationery depth
        ui.Stroke(new Vector2(stageRect.x + 24, stageRect.yMax - 24), new Vector2(stageRect.x + 68, horizonY), 1.6f, Alpha(Rust, .35f));
        ui.Stroke(new Vector2(stageRect.xMax - 24, stageRect.yMax - 24), new Vector2(stageRect.xMax - 68, horizonY), 1.6f, Alpha(Rust, .35f));

        DrawPopUpSilhouette(ui, new Rect(stageRect.x + 36, stageRect.y + 40, stageRect.width - 72, 218), unlocked);

        // Stamp seal at bottom of pop-up card
        var badgeRect = new Rect(stageRect.x + 36, stageRect.yMax - 66, stageRect.width - 72, 38);
        ui.Box(badgeRect, unlocked ? accent : Fawn);
        ui.Text(unlocked
            ? StoriesText.Or(text.bookmarkUnlockedBadge, "Pop-up Unlocked")
            : StoriesText.Or(text.bookmarkLockedBadge, "Locked"),
            badgeRect, 16, unlocked ? PaperWhite : Ink);

        // Right: Bookmark details and dedication
        string title = StoriesText.Or(bm?.title, campusDisplay);
        ui.Text(campusDisplay, new Rect(infoRect.x, infoRect.y + 8, infoRect.width, 28), 16, Teal, TextAnchor.MiddleLeft);
        ui.Text(title, new Rect(infoRect.x, infoRect.y + 40, infoRect.width, 46), title.Length > 16 ? 22 : 26, Navy, TextAnchor.MiddleLeft);
        ui.Box(new Rect(infoRect.x, infoRect.y + 94, infoRect.width, 2), unlocked ? Gold : Rule);

        ui.Text(StoriesText.Or(text.bookmarkMotifLabel, "Motif"),
            new Rect(infoRect.x, infoRect.y + 112, infoRect.width, 26), 15, Rust, TextAnchor.MiddleLeft);
        WriteWrapped(ui, bm?.motif ?? "", new Rect(infoRect.x, infoRect.y + 142, infoRect.width, 28), 25, 17, Ink, 3);

        ui.Text(StoriesText.Or(text.bookmarkDedicationLabel, "Dedication"),
            new Rect(infoRect.x, infoRect.y + 240, infoRect.width, 26), 15, Rust, TextAnchor.MiddleLeft);
        if (unlocked)
        {
            ui.Box(new Rect(infoRect.x, infoRect.y + 272, infoRect.width, 106), Wheat);
            ui.Box(new Rect(infoRect.x, infoRect.y + 272, 6, 106), Gold);
            WriteWrapped(ui, bm?.dedication ?? "", new Rect(infoRect.x + 18, infoRect.y + 284, infoRect.width - 32, 30), 23, 18, Navy, 3);
        }
        else
        {
            ui.Box(new Rect(infoRect.x, infoRect.y + 272, infoRect.width, 106), Paper.Dye("f5ecda"));
            string hint = StoriesText.Fmt(text.bookmarkLockedHint, "Collect {0}/3 slips to pop up.", CollectedCount);
            WriteWrapped(ui, hint, new Rect(infoRect.x + 18, infoRect.y + 288, infoRect.width - 32, 28), 23, 16, Rust, 3);
        }
    }

    void DrawPopUpSilhouette(ExploreJournal ui, Rect box, bool unlocked)
    {
        Color main = unlocked ? accent : Alpha(Rust, .36f);
        Color trim = unlocked ? Navy : Alpha(Navy, .28f);
        Color glow = unlocked ? Gold : Alpha(Fawn, .65f);
        float cx = box.center.x;
        float floor = box.yMax;

        // Rising sun / moon paper disc behind the landmark
        ui.Dot(new Vector2(cx + 96, box.y + 52), 26, Alpha(glow, unlocked ? .9f : .45f));

        switch (scene)
        {
            case "Xiasha":
                // Sweeping FlightGate wings + FlowerClock disc + InkLake ripples
                ui.Stroke(new Vector2(cx - 120, floor - 14), new Vector2(cx - 14, floor - 118), 10f, main);
                ui.Stroke(new Vector2(cx + 120, floor - 14), new Vector2(cx + 14, floor - 118), 10f, main);
                ui.Stroke(new Vector2(cx - 72, floor - 10), new Vector2(cx, floor - 80), 6f, glow);
                ui.Stroke(new Vector2(cx + 72, floor - 10), new Vector2(cx, floor - 80), 6f, glow);
                ui.Dot(new Vector2(cx, floor - 34), 24, trim);
                ui.Dot(new Vector2(cx, floor - 34), 17, PaperWhite);
                ui.Stroke(new Vector2(cx, floor - 34), new Vector2(cx + 9, floor - 45), 3f, main);
                break;

            case "Jiaogong":
                // Old library columns + pedestrian overpass span
                ui.Box(new Rect(cx - 128, floor - 96, 86, 96), trim);
                for (int i = 0; i < 4; i++) ui.Box(new Rect(cx - 118 + i * 20, floor - 76, 8, 66), PaperWhite);
                ui.Box(new Rect(cx - 32, floor - 52, 160, 14), main);
                ui.Box(new Rect(cx - 20, floor - 52, 12, 52), trim);
                ui.Box(new Rect(cx + 104, floor - 52, 12, 52), trim);
                for (int i = 0; i < 5; i++) ui.Dot(new Vector2(cx - 8 + i * 28, floor - 58), 4.5f, glow);
                break;

            case "Tonglu":
                // Square framed library pavilion + Keming lake + twin paper geese
                ui.Box(new Rect(cx - 100, floor - 116, 200, 116), trim);
                ui.Box(new Rect(cx - 66, floor - 84, 132, 68), PaperWhite);
                ui.Box(new Rect(cx - 140, floor - 12, 280, 12), Alpha(Teal, unlocked ? .75f : .3f));
                ui.Dot(new Vector2(cx - 30, floor - 22), 9, PaperWhite);
                ui.Dot(new Vector2(cx + 26, floor - 22), 9, PaperWhite);
                break;

            case "GdutDxc":
                // Iconic missing-corner Rubik's cube library + Tuanjie bridge
                ui.Box(new Rect(cx - 72, floor - 128, 144, 128), trim);
                ui.Box(new Rect(cx + 12, floor - 128, 60, 48), PaperWhite);
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    if (r == 0 && c == 2) continue;
                    ui.Box(new Rect(cx - 62 + c * 46, floor - 118 + r * 40, 34, 28), (r + c) % 2 == 0 ? main : glow);
                }
                break;

            case "YnuChenggong":
                // Bell tower + Observatory dome + star dots
                ui.Box(new Rect(cx - 98, floor - 130, 36, 130), main);
                ui.Box(new Rect(cx - 106, floor - 138, 52, 14), trim);
                ui.Dot(new Vector2(cx + 68, floor - 64), 48, trim);
                ui.Box(new Rect(cx + 16, floor - 64, 104, 64), trim);
                ui.Dot(new Vector2(cx - 24, box.y + 34), 4, glow);
                ui.Dot(new Vector2(cx + 8, box.y + 20), 5, glow);
                ui.Dot(new Vector2(cx + 42, box.y + 42), 4, glow);
                break;

            case "ScutGzic":
                // Red-brick three-arch gate + 9-lamp covered bridge
                ui.Box(new Rect(cx - 142, floor - 102, 102, 102), main);
                for (int i = 0; i < 3; i++) ui.Box(new Rect(cx - 130 + i * 30, floor - 52, 18, 52), PaperWhite);
                ui.Box(new Rect(cx - 32, floor - 58, 178, 12), trim);
                ui.Box(new Rect(cx - 32, floor - 16, 178, 16), trim);
                for (int i = 0; i < 9; i++) ui.Dot(new Vector2(cx - 22 + i * 19.5f, floor - 42), 4.5f, glow);
                break;

            case "GdutLongdong":
                // Concentric round plaza steps + arched hall + ducks
                ui.Box(new Rect(cx - 110, floor - 94, 220, 94), trim);
                ui.Box(new Rect(cx - 34, floor - 64, 68, 64), PaperWhite);
                for (int i = 0; i < 3; i++)
                    ui.Box(new Rect(cx - 92 + i * 14, floor - 24 + i * 7, 184 - i * 28, 4), glow);
                break;

            case "GdutJieyang":
                // Circular library roof + white tower + cobalt blue track arc
                ui.Dot(new Vector2(cx - 26, floor - 36), 66, main);
                ui.Box(new Rect(cx - 94, floor - 36, 136, 36), PaperWhite);
                ui.Box(new Rect(cx - 92, floor - 54, 132, 54), trim);
                ui.Box(new Rect(cx + 84, floor - 122, 24, 122), PaperWhite);
                ui.Box(new Rect(cx + 84, floor - 122, 24, 14), main);
                ui.Box(new Rect(cx - 134, floor - 10, 268, 8), Alpha(Paper.Dye("2b6cb0"), unlocked ? .95f : .35f));
                break;

            case "GdutDongfeng":
                // Building 7 facade with three sky circles + flower bridge + pinwheel
                ui.Box(new Rect(cx - 116, floor - 116, 132, 116), trim);
                for (int i = 0; i < 3; i++) ui.Dot(new Vector2(cx - 86 + i * 36, floor - 76), 13, PaperWhite);
                ui.Box(new Rect(cx + 22, floor - 44, 118, 12), main);
                ui.Dot(new Vector2(cx + 88, floor - 98), 22, glow);
                ui.Stroke(new Vector2(cx + 66, floor - 98), new Vector2(cx + 110, floor - 98), 4f, main);
                ui.Stroke(new Vector2(cx + 88, floor - 120), new Vector2(cx + 88, floor - 76), 4f, main);
                break;

            case "YnuDonglu":
                // 95 stepped stairs + Huize four white pillars + ginkgo accent
                ui.Box(new Rect(cx - 96, floor - 132, 192, 82), main);
                for (int i = 0; i < 4; i++) ui.Box(new Rect(cx - 72 + i * 44, floor - 122, 12, 68), PaperWhite);
                for (int s = 0; s < 5; s++)
                    ui.Box(new Rect(cx - 104 - s * 8, floor - 48 + s * 10, 208 + s * 16, 8), s % 2 == 0 ? trim : glow);
                break;

            default:
                ui.Box(new Rect(cx - 90, floor - 92, 180, 92), trim);
                ui.Box(new Rect(cx - 32, floor - 64, 64, 64), PaperWhite);
                break;
        }
    }

    void DrawHeritageTab(ExploreJournal ui, StoriesText text)
    {
        Rect box = new(PanelRect.x + 42, PanelRect.y + 148, PanelRect.width - 78, 386);
        ui.Box(box, Paper.Dye("faf1dd"));
        ui.Box(new Rect(box.x, box.y, 10, box.height), accent);

        if (!life.HasHeritage)
        {
            ui.Text(StoriesText.Or(text.heritageTitlePrefix, "Heritage"),
                new Rect(box.x + 36, box.y + 28, box.width - 72, 28), 16, Teal, TextAnchor.MiddleLeft);
            ui.Text(StoriesText.Or(text.heritageNoneTitle, campusDisplay),
                new Rect(box.x + 36, box.y + 66, box.width - 72, 42), 26, Navy, TextAnchor.MiddleLeft);
            ui.Box(new Rect(box.x + 36, box.y + 118, box.width - 72, 2), Rule);
            WriteWrapped(ui, StoriesText.Or(text.heritageNoneBody, ""),
                new Rect(box.x + 36, box.y + 144, box.width - 72, 34), 38, 19, Ink, 5);
            return;
        }

        var h = life.heritage;
        bool partnerConnected = !string.IsNullOrEmpty(h.partnerScene) && CampusTickets.Current.HasTouched(h.partnerScene);
        string partnerLabel = string.IsNullOrWhiteSpace(h.partnerSchool) ? h.partnerScene : h.partnerSchool;

        ui.Text(StoriesText.Or(text.heritageTitlePrefix, "Heritage"),
            new Rect(box.x + 36, box.y + 24, 560, 28), 16, Teal, TextAnchor.MiddleLeft);

        var statusBadge = new Rect(box.xMax - 228, box.y + 24, 196, 36);
        ui.Box(statusBadge, partnerConnected ? Gold : Fawn);
        ui.Text(partnerConnected
            ? StoriesText.Or(text.heritageUnlockedBadge, "Connected")
            : StoriesText.Or(text.heritageWaitingBadge, "Waiting"),
            statusBadge, 15, partnerConnected ? Navy : Ink);

        ui.Text(h.title, new Rect(box.x + 36, box.y + 64, box.width - 72, 46), 27, Navy, TextAnchor.MiddleLeft);
        ui.Text(StoriesText.Fmt(text.heritagePartnerFmt, "{0}", partnerLabel),
            new Rect(box.x + 36, box.y + 114, box.width - 72, 30), 17, accent, TextAnchor.MiddleLeft);
        ui.Box(new Rect(box.x + 36, box.y + 150, box.width - 72, 2), Rule);

        WriteWrapped(ui, h.body, new Rect(box.x + 36, box.y + 170, box.width - 72, 34), 40, 19, Ink, 4);

        if (!string.IsNullOrWhiteSpace(h.unlockHint))
        {
            var hintBar = new Rect(box.x + 36, box.yMax - 68, box.width - 72, 44);
            ui.Box(hintBar, Wheat);
            ui.Box(new Rect(hintBar.x, hintBar.y, 5, hintBar.height), partnerConnected ? Teal : Rust);
            ui.Text(h.unlockHint, new Rect(hintBar.x + 18, hintBar.y, hintBar.width - 32, hintBar.height), 15, Navy, TextAnchor.MiddleLeft);
        }
    }

    void DrawTicketsTab(ExploreJournal ui, StoriesText text)
    {
        var ledger = CampusTickets.Current;
        var all = ledger.All;
        float x = PanelRect.x + 42;
        float w = PanelRect.width - 78;
        float y = PanelRect.y + 138;

        ui.Text(StoriesText.Or(text.ticketsHeading, "Ticket Pocket"),
            new Rect(x, y, 360, 30), 20, Navy, TextAnchor.MiddleLeft);
        ui.Text(StoriesText.Fmt(text.ticketsSummaryFmt, "{0} routes / {1} trips", all.Length, ledger.TotalTrips),
            new Rect(x + 360, y, w - 360, 30), 16, Teal, TextAnchor.MiddleRight);

        if (all.Length == 0)
        {
            var emptyBox = new Rect(x, y + 42, w, 316);
            ui.Box(emptyBox, Paper.Dye("faf1dd"));
            ui.Box(new Rect(emptyBox.x, emptyBox.y, emptyBox.width, 6), Fawn);
            WriteWrapped(ui, StoriesText.Or(text.ticketsEmpty, ""),
                new Rect(emptyBox.x + 42, emptyBox.y + 124, emptyBox.width - 84, 34), 38, 19, Rust, 3);
            return;
        }

        int totalPages = Max(1, (all.Length + TicketsPerPage - 1) / TicketsPerPage);
        ticketPage = Clamp(ticketPage, 0, totalPages - 1);

        // Display newest routes first by reversing index order.
        int start = ticketPage * TicketsPerPage;
        for (int row = 0; row < TicketsPerPage; row++)
        {
            int idx = all.Length - 1 - (start + row);
            if (idx < 0) break;
            var t = all[idx];
            var card = new Rect(x, y + 38 + row * 82, w, 76);
            Color tagColor = t.sameSchool ? Teal : Seal;

            ui.Box(card, Paper.Dye("faf1dd"));
            ui.Box(new Rect(card.x, card.y, 8, card.height), tagColor);
            ui.Box(new Rect(card.x + 126, card.y + 10, 1, card.height - 20), Rule);

            var badge = new Rect(card.x + 20, card.y + 21, 94, 34);
            ui.Box(badge, tagColor);
            ui.Text(t.sameSchool ? StoriesText.Or(text.shuttleTag, "Shuttle") : StoriesText.Or(text.craneTag, "Crane"),
                badge, 14, PaperWhite);

            string route = t.fromName + "   ->   " + t.toName;
            ui.Text(route, new Rect(card.x + 144, card.y + 8, card.width - 280, 30), 18, Navy, TextAnchor.MiddleLeft);
            ui.Text(StoriesText.Fmt(text.ticketCountFmt, "x{0}", t.count),
                new Rect(card.xMax - 130, card.y + 8, 112, 30), 15, Rust, TextAnchor.MiddleRight);
            ui.Text(t.lineNote ?? "", new Rect(card.x + 144, card.y + 40, card.width - 164, 28), 15, Ink, TextAnchor.MiddleLeft);
        }

        if (totalPages > 1)
        {
            ui.Button(StoriesText.Or(text.prevPage, "Prev"), PrevPageRect, false, 15);
            ui.Text(StoriesText.Fmt(text.pageFmt, "{0}/{1}", ticketPage + 1, totalPages),
                new Rect(PrevPageRect.xMax + 4, PrevPageRect.y, NextPageRect.x - PrevPageRect.xMax - 8, PrevPageRect.height),
                15, Rust);
            ui.Button(StoriesText.Or(text.nextPage, "Next"), NextPageRect, false, 15);
        }
    }

    static Rect TabButtonRect(int index)
    {
        float x = PanelRect.x + 36 + index * 268;
        return new Rect(x, PanelRect.y + 72, 252, 42);
    }

    static float HorizontalDistSqr(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    static Color ParseAccent(string hex)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            string clean = hex.Trim().TrimStart('#');
            if (clean.Length is 6 or 8)
            {
                try { return Paper.Dye(clean); }
                catch (FormatException) { }
            }
        }
        return Seal;
    }

    static string ResolveCampusDisplay(string sceneName, CampusSheet sheet)
    {
        try
        {
            var stock = CampusCatalog.Stock;
            if (stock?.services != null)
            {
                var found = Array.Find(stock.services, s => s != null && s.scene == sceneName);
                if (found != null) return found.Name;
            }
        }
        catch (Exception) { }
        return sheet != null && !string.IsNullOrEmpty(sheet.title) ? sheet.title : sceneName;
    }

    static void ResolveSupperMeta(string sceneName, CampusSheet sheet, out string title, out string stopTitle)
    {
        title = "";
        stopTitle = "";
        try
        {
            if (cachedSupperPages == null)
            {
                var asset = Resources.Load<TextAsset>("SupperZh");
                var parsed = asset ? JsonUtility.FromJson<SupperCatalogBrief>(asset.text) : null;
                cachedSupperPages = parsed?.pages ?? Array.Empty<SupperPageBrief>();
            }
            for (int i = 0; i < cachedSupperPages.Length; i++)
            {
                var p = cachedSupperPages[i];
                if (p == null || p.scene != sceneName) continue;
                title = p.title ?? "";
                stopTitle = CampusLifeSheet.ResolveSiteTitle(p.stop, sheet);
                return;
            }
        }
        catch (Exception) { }
    }

    static void WriteWrapped(ExploreJournal ui, string text, Rect box, int maxCols, int size, Color color, int maxLines)
    {
        if (string.IsNullOrEmpty(text)) return;
        const string TrailingPunct = "\u3002\uFF01\uFF1F\uFF0C\u3001\uFF1B\uFF1A\u201D\u2019\uFF09";
        int idx = 0;
        int lineCount = 0;

        while (idx < text.Length && lineCount < maxLines)
        {
            if (text[idx] == '\n') { idx++; lineCount++; box.y += box.height; continue; }
            int end = idx;
            float width = 0f;
            while (end < text.Length && text[end] != '\n')
            {
                float chW = text[end] < 128 ? .56f : 1f;
                if (width + chW > maxCols && end > idx) break;
                width += chW;
                end++;
            }
            if (end < text.Length && text[end] != '\n' && TrailingPunct.IndexOf(text[end]) >= 0 && end - idx > 2)
                end--;
            ui.Text(text.Substring(idx, end - idx), box, size, color, TextAnchor.MiddleLeft);
            box.y += box.height;
            lineCount++;
            idx = end;
            while (idx < text.Length && text[idx] == ' ') idx++;
        }
    }

    internal static string KeyForScene(string sceneName) =>
        LocalRecords.Prefix + "Foldbook.Slips." + sceneName + ".1";

    internal static SlipRecord ReadRecord(string sceneName)
    {
        string key = KeyForScene(sceneName);
        string raw = LocalRecords.GetString(key, "");
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonUtility.FromJson<SlipRecord>(raw);
                if (parsed != null && parsed.version == 1)
                {
                    parsed.scene = sceneName;
                    return parsed;
                }
            }
            catch (Exception e) when (e is ArgumentException or FormatException)
            {
                Debug.LogWarning("Resetting unreadable slips record for " + sceneName + ": " + e.Message);
            }
        }
        return new SlipRecord { version = 1, scene = sceneName };
    }

    static bool WriteRecord(string key, SlipRecord rec)
    {
        try
        {
            LocalRecords.SetString(key, JsonUtility.ToJson(rec, true));
            LocalRecords.Save();
            return true;
        }
        catch (PlayerPrefsException e)
        {
            Debug.LogWarning("Could not save campus slips record: " + e.Message);
            return false;
        }
    }

    // Isolated roundtrip verification for CampusLifeAudit: validates morning clue -> target,
    // dusk secret, live night reading, persistence reload, and pop-up bookmark idempotency.
    internal static bool VerifyCampusSlipsRoundtrip(string scene, CampusSheet sheet)
    {
        if (string.IsNullOrWhiteSpace(scene)) return false;
        var life = CampusLifeSheet.ReadOrDefault(scene);
        if (life == null || !life.HasThreeSlips) return false;

        if (!CampusLifeSheet.TryResolveSite(life.threeSlips.morning.clueSiteId, sheet, out Vector3 cluePos, out _)) return false;
        if (!CampusLifeSheet.TryResolveSite(life.threeSlips.morning.targetSiteId, sheet, out Vector3 targetPos, out _)) return false;
        if (!CampusLifeSheet.TryResolveSite(life.threeSlips.dusk.secretSiteId, sheet, out Vector3 secretPos, out _)) return false;

        string key = KeyForScene(scene);
        if (!WriteRecord(key, new SlipRecord { version = 1, scene = scene })) return false;

        bool simulatedNight = false;
        Vector3 farAway = new(9999f, 0f, 9999f);

        using (var slips = new CampusSlips(null, sheet, life, null, () => simulatedNight))
        {
            if (!slips.Available || slips.MorningClueFound || slips.MorningDone ||
                slips.DuskDone || slips.NightDone || slips.PopUpUnlocked || slips.CollectedCount != 0)
                return false;

            // Reaching target before finding the morning clue must not complete the morning slip.
            if (slips.Step(targetPos, out _) || slips.MorningDone) return false;
            if (slips.Step(farAway, out _)) return false;

            // Step 1: Discover morning clue.
            if (!slips.Step(cluePos, out string clueToast) || string.IsNullOrEmpty(clueToast)) return false;
            if (!slips.MorningClueFound || slips.MorningDone || slips.CollectedCount != 0) return false;
            if (slips.Step(cluePos, out _)) return false;

            // Step 2: Reach morning target to complete morning slip.
            if (!slips.Step(targetPos, out string morningToast) || string.IsNullOrEmpty(morningToast)) return false;
            if (!slips.MorningDone || slips.CollectedCount != 1 || slips.PopUpUnlocked) return false;

            // Step 3: Reach dusk secret site to complete dusk slip.
            if (!slips.Step(secretPos, out string duskToast) || string.IsNullOrEmpty(duskToast)) return false;
            if (!slips.DuskDone || slips.CollectedCount != 2 || slips.PopUpUnlocked) return false;

            // Step 4: Complete night slip live; pop-up bookmark must unlock exactly once.
            simulatedNight = true;
            if (!slips.NightDone || slips.CollectedCount != 3 || slips.PopUpUnlocked) return false;
            if (!slips.Step(farAway, out string popToast) || string.IsNullOrEmpty(popToast) || !slips.PopUpUnlocked)
                return false;
            if (slips.Step(farAway, out string repeatToast) || !string.IsNullOrEmpty(repeatToast))
                return false;
        }

        // Reload from disk and verify persistence + idempotency + live night state.
        using (var reloaded = new CampusSlips(null, sheet, life, null, () => true))
        {
            if (!reloaded.MorningClueFound || !reloaded.MorningDone || !reloaded.DuskDone ||
                !reloaded.NightDone || !reloaded.PopUpUnlocked || reloaded.CollectedCount != 3)
                return false;
            if (reloaded.Step(cluePos, out _)) return false;
        }

        using (var liveNightCheck = new CampusSlips(null, sheet, life, null, () => false))
        {
            if (liveNightCheck.NightDone || !liveNightCheck.PopUpUnlocked) return false;
        }

        return true;
    }

    public void Dispose()
    {
        if (host)
        {
            host.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(host.gameObject);
            else UnityEngine.Object.DestroyImmediate(host.gameObject);
        }
    }
}
