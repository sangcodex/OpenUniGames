using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;

// Runtime campus mascot ecosystem: spawns official mascots (<=7) plus local custom cats (<=2)
// up to a hard cap of 9 actors, snaps to ground via ITravelTrail.Sample (zero NavMesh),
// and tracks 3-mark Guardian Card bonding persisted under Maps/Explore/<schoolId>/<campusId>/.
internal sealed class CampusMascots : IDisposable
{
    internal const int MaxOfficial = 7;
    internal const int MaxCustom = 2;
    internal const int MaxTotal = 9;
    internal const float InteractRadius = 3.2f;
    const float NoticeRadius = 5.2f;
    const float StartleSpeed = 3.6f;
    const float StartleRadius = 3.8f;
    const float ActorScale = .62f;

    static readonly Rect PromptRect = new(468, 518, 344, 44);
    static readonly Rect CardRect = new(266, 98, 748, 524);
    static readonly Rect CloseRect = new(342, 548, 196, 46);
    static readonly Rect EquipRect = new(564, 548, 376, 46);

    [Serializable]
    internal sealed class BondEntry
    {
        public string mascotId;
        public int marks;
        public int visits;
        public bool guardian;
        public string issuedDate;
        public string canonicalCode;
    }

    [Serializable]
    internal sealed class RecordBook
    {
        public int version = 1;
        public string scene;
        public List<BondEntry> bonds = new();
    }

    sealed class Resident
    {
        internal readonly string id;
        internal readonly string name;
        internal readonly string bio;
        internal readonly string creditedTo;
        internal readonly string canonicalCode;
        internal readonly bool isCustom;
        internal readonly CatMascotStatus status;
        internal readonly CatTemperament temperament;
        internal readonly string hauntDay, hauntDusk, hauntNight, hauntRain;
        internal readonly byte hauntDayIdx, hauntDuskIdx, hauntNightIdx, hauntRainIdx;
        internal readonly CatPaperActor actor;
        internal readonly int slotIndex;
        internal Vector3 anchorPos, position;
        internal Quaternion rotation = Quaternion.identity;
        internal float anchorYaw, currentYaw, gait, idlePhase, startleTimer;
        internal int activeMode = -1;
        internal string activeSiteTitle = "";

        internal Resident(
            string id, string name, string bio, string creditedTo, string canonicalCode,
            bool isCustom, CatMascotStatus status, CatTemperament temperament,
            string hauntDay, string hauntDusk, string hauntNight, string hauntRain,
            byte hauntDayIdx, byte hauntDuskIdx, byte hauntNightIdx, byte hauntRainIdx,
            CatPaperActor actor, int slotIndex)
        {
            this.id = id;
            this.name = name;
            this.bio = bio;
            this.creditedTo = creditedTo;
            this.canonicalCode = canonicalCode;
            this.isCustom = isCustom;
            this.status = status;
            this.temperament = temperament;
            this.hauntDay = hauntDay;
            this.hauntDusk = hauntDusk;
            this.hauntNight = hauntNight;
            this.hauntRain = hauntRain;
            this.hauntDayIdx = hauntDayIdx;
            this.hauntDuskIdx = hauntDuskIdx;
            this.hauntNightIdx = hauntNightIdx;
            this.hauntRainIdx = hauntRainIdx;
            this.actor = actor;
            this.slotIndex = slotIndex;
            idlePhase = slotIndex * 1.73f;
        }
    }

    sealed class OverlayHost : MonoBehaviour
    {
        internal CampusMascots owner;
        internal ExploreJournal ui;
        internal Func<bool> showPrompt;
        internal Func<bool> showCard;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !Paper.font || owner == null || ui == null) return;
            bool card = showCard != null && showCard();
            bool prompt = !card && showPrompt != null && showPrompt();
            if (!card && !prompt) return;
            GUI.depth = -12;
            ui.Begin();
            try
            {
                if (card) owner.DrawCard(ui);
                else owner.DrawHudPrompt(ui);
            }
            finally { ui.End(); }
        }
    }

    readonly string scene;
    readonly string campusLabel;
    readonly ushort campusId;
    readonly string storageKey;
    readonly Camera eye;
    readonly ITravelTrail trail;
    readonly CampusSheet sheet;
    readonly Func<bool> supperDone;
    readonly Action onAvatarChanged;
    readonly CampusLifeSheet life;
    readonly RecordBook book;
    readonly List<Resident> residents = new();
    readonly Transform host;
    Resident nearest, selected;
    bool lastNight, lastRain, justIssued, equippedNow, saveFailed;

    internal int Count => residents.Count;
    internal bool HasActive => residents.Count > 0;
    internal bool HasNearby => nearest != null;

    internal CampusMascots(
        Transform parent,
        Camera camera,
        ITravelTrail trail,
        CampusSheet sheet = null,
        Func<bool> supperDone = null,
        Action onAvatarChanged = null)
    {
        eye = camera;
        this.trail = trail;
        this.sheet = sheet;
        this.supperDone = supperDone;
        this.onAvatarChanged = onAvatarChanged;
        scene = sheet != null ? sheet.name : "Xiasha";
        campusLabel = sheet != null ? sheet.title : ResolveCampusTitle(scene);
        campusId = CatCodec.CampusIdForScene(scene);
        storageKey = KeyForScene(scene);
        life = CampusLifeSheet.ReadOrDefault(scene);
        book = ReadSavedBook(scene);

        var customEntries = CatRoster.Current.ActiveForCampus(campusId);
        int officialCount = life.mascots != null ? Min(life.mascots.Length, MaxOfficial) : 0;
        int customPotential = customEntries != null ? customEntries.Length : 0;
        if (officialCount == 0 && customPotential == 0) return;

        host = Paper.Group(parent, title: "Campus mascots");
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < officialCount && residents.Count < MaxTotal; i++)
        {
            var entry = life.mascots[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
            var visual = life.BuildVisual(entry);
            var status = CatStockPalette.ParseStatusName(entry.status);
            var temperament = CatStockPalette.ParseTemperamentName(entry.temperament);
            string code = life.BuildCanonicalCode(entry, sheet);
            var actor = new CatPaperActor(host, visual, isHero: false, goldenMemorial: status == CatMascotStatus.ForeverOnPaper);
            actor.root.localScale = Vector3.one * ActorScale;
            seenCodes.Add(code);
            residents.Add(new Resident(
                entry.id,
                string.IsNullOrWhiteSpace(entry.name) ? entry.id : entry.name,
                entry.bio ?? "",
                entry.creditedTo ?? "",
                code,
                isCustom: false,
                status,
                temperament,
                entry.hauntDay, entry.hauntDusk, entry.hauntNight, entry.hauntRain,
                255, 255, 255, 255,
                actor,
                residents.Count));
        }

        int addedCustom = 0;
        if (customEntries != null)
        {
            for (int i = 0; i < customEntries.Length && addedCustom < MaxCustom && residents.Count < MaxTotal; i++)
            {
                var entry = customEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.frame)) continue;
                var level = CatCodec.TryDecode(entry.frame, out var frame, out _);
                if (level >= FrameDegradeLevel.L4_FutureMajorEnvelope) continue;
                string canonical = CatCodec.Encode(in frame);
                if (!seenCodes.Add(canonical)) continue;
                var actor = new CatPaperActor(host, frame.Visual, isHero: false, goldenMemorial: frame.Status == CatMascotStatus.ForeverOnPaper);
                actor.root.localScale = Vector3.one * ActorScale;
                string display = CatRoster.Current.DisplayName(entry);
                residents.Add(new Resident(
                    "custom-" + canonical,
                    display,
                    "",
                    "",
                    canonical,
                    isCustom: true,
                    frame.Status,
                    frame.Temperament,
                    null, null, null, null,
                    frame.HauntDay, frame.HauntDusk, frame.HauntNight, frame.HauntRain,
                    actor,
                    residents.Count));
                addedCustom++;
            }
        }
    }

    internal void BindOverlay(ExploreJournal ui, Func<bool> showPrompt, Func<bool> showCard)
    {
        if (!host || ui == null) return;
        var overlay = host.gameObject.AddComponent<OverlayHost>();
        overlay.owner = this;
        overlay.ui = ui;
        overlay.showPrompt = showPrompt;
        overlay.showCard = showCard;
    }

    internal void Step(Vector3 playerPos, float playerSpeed, bool night, bool rain, float dt)
    {
        if (residents.Count == 0)
        {
            nearest = null;
            return;
        }
        lastNight = night;
        lastRain = rain;
        bool supperReady = supperDone != null && supperDone();
        int mode = rain ? 3 : night ? 2 : supperReady ? 1 : 0;
        Vector3 camPos = eye ? eye.transform.position : playerPos + Vector3.up * 4f;
        float stepDt = Clamp(dt, 0f, .1f);
        bool snap = dt >= .95f;

        Resident best = null;
        float bestSqr = InteractRadius * InteractRadius;

        for (int i = 0; i < residents.Count; i++)
        {
            var r = residents[i];
            if (r.activeMode != mode)
            {
                PlaceAtMode(r, mode);
                r.activeMode = mode;
            }

            Vector3 toPlayer = playerPos - r.position;
            toPlayer.y = 0f;
            float distSqr = toPlayer.sqrMagnitude;
            float dist = Sqrt(distSqr);

            if (r.status != CatMascotStatus.ForeverOnPaper &&
                playerSpeed > StartleSpeed && dist < StartleRadius)
            {
                r.startleTimer = 1.6f;
            }
            else if (!snap)
            {
                r.startleTimer = Max(0f, r.startleTimer - stepDt);
            }

            bool startled = r.startleTimer > 0f;
            bool nearPlayer = dist < NoticeRadius;
            bool sitting = !startled && (
                r.temperament == CatTemperament.SunSleeper ||
                night || rain ||
                (nearPlayer && playerSpeed < .25f));

            float targetYaw = r.anchorYaw;
            if (!sitting && !startled && !nearPlayer && !snap)
            {
                r.idlePhase += stepDt * .55f;
                float sway = Sin(r.idlePhase) * .48f;
                Vector3 right = Quaternion.Euler(0f, r.anchorYaw, 0f) * Vector3.right;
                Vector3 candidate = r.anchorPos + right * sway;
                if (trail != null && trail.Sample(candidate, out float y) && Abs(y - r.anchorPos.y) < .28f)
                {
                    candidate.y = y;
                    Vector3 move = candidate - r.position;
                    move.y = 0f;
                    float moveLen = move.magnitude;
                    if (moveLen > 1e-4f)
                    {
                        r.gait += moveLen * 6.5f;
                        targetYaw = Atan2(-move.x, -move.z) * Rad2Deg;
                    }
                    r.position = candidate;
                }
            }
            else if (nearPlayer && dist > .15f)
            {
                targetYaw = Atan2(-toPlayer.x, -toPlayer.z) * Rad2Deg;
            }

            r.currentYaw = snap ? targetYaw : MoveTowardsAngle(r.currentYaw, targetYaw, 220f * stepDt);
            r.rotation = Quaternion.Euler(0f, r.currentYaw, 0f);
            r.actor.SetPose(r.position, r.rotation, r.gait, dt, camPos, sitting, startled);

            if (distSqr <= bestSqr)
            {
                bestSqr = distSqr;
                best = r;
            }
        }
        nearest = best;
    }

    void PlaceAtMode(Resident r, int mode)
    {
        Vector3 basePos = trail != null ? trail.Position : Vector3.zero;
        float baseYaw = 0f;
        string siteTitle = "";

        if (!r.isCustom)
        {
            string siteId = mode switch
            {
                3 => !string.IsNullOrEmpty(r.hauntRain) ? r.hauntRain : r.hauntDay,
                2 => !string.IsNullOrEmpty(r.hauntNight) ? r.hauntNight : r.hauntDay,
                1 => !string.IsNullOrEmpty(r.hauntDusk) ? r.hauntDusk : r.hauntDay,
                _ => r.hauntDay
            };
            if (!CampusLifeSheet.TryResolveSite(siteId, sheet, out basePos, out baseYaw) &&
                !CampusLifeSheet.TryResolveSite(r.hauntDay, sheet, out basePos, out baseYaw))
            {
                basePos = sheet != null ? sheet.Start : (trail != null ? trail.Position : Vector3.zero);
                baseYaw = 0f;
            }
            siteTitle = CampusLifeSheet.ResolveSiteTitle(siteId, sheet);
        }
        else
        {
            byte idx = mode switch
            {
                3 => r.hauntRainIdx != 255 ? r.hauntRainIdx : r.hauntDayIdx,
                2 => r.hauntNightIdx != 255 ? r.hauntNightIdx : r.hauntDayIdx,
                1 => r.hauntDuskIdx != 255 ? r.hauntDuskIdx : r.hauntDayIdx,
                _ => r.hauntDayIdx
            };
            if (!CampusLifeSheet.TryResolveSiteByIndex(idx, sheet, out basePos, out baseYaw))
            {
                basePos = sheet != null ? sheet.Start : (trail != null ? trail.Position : Vector3.zero);
                baseYaw = 0f;
            }
            siteTitle = campusLabel;
        }

        Vector3 grounded = SnapToWalkable(basePos, baseYaw, r.slotIndex);
        r.anchorPos = grounded;
        r.position = grounded;
        r.anchorYaw = Repeat(baseYaw + 180f, 360f);
        r.currentYaw = r.anchorYaw;
        r.rotation = Quaternion.Euler(0f, r.currentYaw, 0f);
        r.activeSiteTitle = siteTitle;
    }

    Vector3 SnapToWalkable(Vector3 origin, float yaw, int slotIndex)
    {
        if (trail == null) return origin;
        float baseAngle = yaw * Deg2Rad + (slotIndex % 2 == 0 ? 0.55f : -0.55f);
        float[] radii = { 1.15f, 0f, .85f, 1.65f, 2.25f };
        for (int ri = 0; ri < radii.Length; ri++)
        {
            float radius = radii[ri];
            int samples = radius <= .01f ? 1 : 8;
            for (int k = 0; k < samples; k++)
            {
                float a = baseAngle + k * (PI * 2f / samples);
                Vector3 candidate = origin + new Vector3(Sin(a) * radius, 0f, Cos(a) * radius);
                if (trail.Sample(candidate, out float y))
                {
                    candidate.y = y;
                    return candidate;
                }
            }
        }
        if (trail.Sample(origin, out float fallbackY))
        {
            origin.y = fallbackY;
            return origin;
        }
        return trail.Position;
    }

    internal bool RequestInteract(ExploreJournal ui, Keyboard k, Mouse m)
    {
        if (nearest == null) return false;
        bool pressed = k != null && k.kKey.wasPressedThisFrame;
        bool clicked = m != null && m.leftButton.wasPressedThisFrame && ui != null && ui.Over(PromptRect);
        if (!pressed && !clicked) return false;

        selected = nearest;
        equippedNow = false;
        saveFailed = !ApplyGentleGreeting(
            book, storageKey, selected.id, selected.name, selected.canonicalCode,
            lastNight, lastRain, supperDone != null && supperDone(), out justIssued);
        return true;
    }

    internal bool Input(ExploreJournal ui, Keyboard k)
    {
        if (selected == null) return true;
        bool close = ui.Hit(CloseRect) || (k != null && (k.escapeKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame));
        if (close)
        {
            selected = null;
            return true;
        }

        var bond = FindBond(book, selected.id);
        bool canEquip = (bond != null && bond.guardian) || selected.isCustom;
        bool equip = canEquip && (ui.Hit(EquipRect) || (k != null && (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)));
        if (equip)
        {
            var profile = PlayerProfile.Current;
            string id = PlayerProfile.Valid(profile.id) ? profile.id : "Reader";
            var figure = profile.model == Figure.Doll ? Figure.Cat : profile.model;
            if (profile.Save(id, figure, profile.equipped, selected.canonicalCode))
            {
                equippedNow = true;
                saveFailed = false;
                onAvatarChanged?.Invoke();
            }
            else
            {
                saveFailed = true;
            }
        }
        return false;
    }

    internal void DrawHudPrompt(ExploreJournal ui)
    {
        if (ui == null || ui.Scenic || nearest == null) return;
        var bond = FindBond(book, nearest.id);
        int count = CountMarks(bond);
        var text = CatAtelierText.TryLoad();
        string verb = text != null && !string.IsNullOrEmpty(text.guardianAction) ? text.guardianAction : "";
        string tag = string.IsNullOrEmpty(verb)
            ? nearest.name + "   ·   " + count + "/3"
            : nearest.name + "   ·   " + verb + " (" + count + "/3)";
        string label = TouchDeck.Enabled ? tag : "[K]  " + tag;
        bool hover = ui.Over(PromptRect);
        ui.Tab(PromptRect, hover ? Navy : Alpha(PaperWhite, .96f));
        Color stripe = nearest.status == CatMascotStatus.ForeverOnPaper ? Gold : Seal;
        ui.Box(new Rect(PromptRect.x, PromptRect.y, 7, PromptRect.height), stripe);
        ui.Text(label, new Rect(PromptRect.x + 12, PromptRect.y, PromptRect.width - 20, PromptRect.height), 16, hover ? PaperWhite : Navy);
    }

    internal void DrawCard(ExploreJournal ui)
    {
        if (ui == null || selected == null) return;
        var text = CatAtelierText.TryLoad();
        var bond = FindBond(book, selected.id);
        int marks = bond?.marks ?? 0;
        bool guardian = (bond != null && bond.guardian) || selected.isCustom;
        bool memorial = selected.status == CatMascotStatus.ForeverOnPaper;
        Color accent = memorial ? Gold : guardian ? Seal : Teal;

        ui.Dim();
        ui.Tab(CardRect, PaperWhite);
        ui.Box(new Rect(CardRect.x, CardRect.y, 12, CardRect.height), accent);
        if (justIssued)
            ui.Box(new Rect(CardRect.x + 12, CardRect.y, CardRect.width - 12, 6), Gold);

        string cardTitle = text != null && !string.IsNullOrEmpty(text.guardianTitle) ? text.guardianTitle : "";
        string header = string.IsNullOrEmpty(selected.activeSiteTitle)
            ? campusLabel
            : campusLabel + "   /   " + selected.activeSiteTitle;
        if (!string.IsNullOrEmpty(cardTitle)) header = cardTitle + "   ·   " + header;
        ui.Text(header, new Rect(CardRect.x + 42, CardRect.y + 24, 510, 32), 17, Teal, TextAnchor.MiddleLeft);
        string temper = TemperamentLabel(selected.temperament);
        string heading = string.IsNullOrEmpty(temper) ? selected.name : selected.name + "   ·   " + temper;
        ui.Text(heading, new Rect(CardRect.x + 42, CardRect.y + 60, 480, 50), 28, Navy, TextAnchor.MiddleLeft);

        string statusLabel = StatusLabel(selected.status);
        if (!string.IsNullOrEmpty(statusLabel))
        {
            var badge = new Rect(CardRect.xMax - 200, CardRect.y + 34, 164, 36);
            ui.Box(badge, memorial ? Gold : selected.status == CatMascotStatus.Adopted ? Seal : Teal);
            ui.Text(statusLabel, badge, 15, PaperWhite);
        }

        ui.Box(new Rect(CardRect.x + 42, CardRect.y + 118, CardRect.width - 84, 2), Rule);

        // Three-mark plum-blossom paw bonding progress bar.
        float dotY = CardRect.y + 162;
        string[] slotTags = { "I", "II", "III" };
        for (int i = 0; i < 3; i++)
        {
            bool lit = (marks & (1 << i)) != 0 || selected.isCustom;
            Vector2 center = new(CardRect.x + 96 + i * 96, dotY);
            ui.Dot(center, 22, lit ? accent : Fawn);
            ui.Dot(center, 18, lit ? accent : PaperWhite);
            ui.Text(slotTags[i], new Rect(center.x - 16, center.y - 15, 32, 30), 15, lit ? PaperWhite : Rust);
        }
        int markCount = selected.isCustom ? 3 : CountMarks(bond);
        string bondLine = markCount + " / 3";
        if (guardian && !string.IsNullOrEmpty(bond?.issuedDate))
            bondLine += "   ·   " + bond.issuedDate;
        ui.Text(bondLine, new Rect(CardRect.x + 380, dotY - 18, 326, 36), 17, guardian ? Seal : Rust, TextAnchor.MiddleRight);

        string guideLine = guardian
            ? (text?.guardianReady ?? "")
            : (text?.guardianHint ?? "");
        if (!string.IsNullOrEmpty(guideLine))
            ui.Text(guideLine, new Rect(CardRect.x + 42, CardRect.y + 194, CardRect.width - 84, 28), 15, guardian ? Seal : Teal, TextAnchor.MiddleLeft);

        // Bio and collective credit (loaded from Life.json data).
        if (!string.IsNullOrEmpty(selected.bio))
            CampusStampBook.Write(ui, selected.bio, new Rect(CardRect.x + 42, CardRect.y + 230, CardRect.width - 84, 33), 31, 18);

        if (!string.IsNullOrEmpty(selected.creditedTo))
            ui.Text(selected.creditedTo, new Rect(CardRect.x + 42, CardRect.y + 344, CardRect.width - 84, 28), 15, Rust, TextAnchor.MiddleLeft);

        // Canonical OC-CAT-v1 code footer plate.
        var codeBox = new Rect(CardRect.x + 42, CardRect.y + 380, CardRect.width - 84, 42);
        ui.Box(codeBox, Wheat);
        ui.Text(selected.canonicalCode, codeBox, 15, Navy);

        if (saveFailed)
            ui.Text(Edition.Text.writeError, new Rect(CardRect.x + 42, CardRect.y + 426, CardRect.width - 84, 24), 14, Seal, TextAnchor.MiddleLeft);

        ui.Button(Edition.Text.close, CloseRect, !guardian, 18);
        if (guardian)
        {
            string action = equippedNow
                ? Edition.Text.on
                : (text != null && !string.IsNullOrEmpty(text.btnEquip) ? text.btnEquip : Edition.Text.confirm);
            ui.Button(action, EquipRect, true, 18);
        }
    }

    static string StatusLabel(CatMascotStatus status)
    {
        var text = CatAtelierText.TryLoad();
        if (text?.statuses != null && (int)status < text.statuses.Length)
            return text.statuses[(int)status];
        return status.ToString();
    }

    static string TemperamentLabel(CatTemperament temperament)
    {
        var text = CatAtelierText.TryLoad();
        if (text?.temperaments != null && (int)temperament < text.temperaments.Length)
            return text.temperaments[(int)temperament];
        return "";
    }

    static string ResolveCampusTitle(string sceneName)
    {
        try
        {
            var stock = CampusCatalog.Stock;
            if (stock?.services != null)
            {
                var found = Array.Find(stock.services, s => s != null && s.scene == sceneName);
                if (found != null) return found.campus;
            }
        }
        catch (Exception) { }
        return sceneName;
    }

    internal static string KeyForScene(string sceneName) => LocalRecords.Prefix + "Foldbook.Mascots." + sceneName + ".1";

    internal static RecordBook ReadSavedBook(string sceneName)
    {
        string key = KeyForScene(sceneName);
        string raw = LocalRecords.GetString(key, "");
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonUtility.FromJson<RecordBook>(raw);
                if (parsed != null && parsed.version == 1)
                {
                    parsed.scene = sceneName;
                    parsed.bonds ??= new List<BondEntry>();
                    return parsed;
                }
            }
            catch (Exception e) when (e is ArgumentException or FormatException)
            {
                Debug.LogWarning("Resetting unreadable mascot bond record for " + sceneName + ": " + e.Message);
            }
        }
        return new RecordBook { version = 1, scene = sceneName, bonds = new List<BondEntry>() };
    }

    internal static bool RecordBondHeadless(
        string sceneName, string mascotId, string mascotName, string canonicalCode,
        bool night, bool rain, bool supperComplete, out bool guardianIssued)
    {
        var saved = ReadSavedBook(sceneName);
        return ApplyGentleGreeting(saved, KeyForScene(sceneName), mascotId, mascotName, canonicalCode,
            night, rain, supperComplete, out guardianIssued);
    }

    static bool ApplyGentleGreeting(
        RecordBook targetBook, string key, string mascotId, string mascotName, string canonicalCode,
        bool night, bool rain, bool supperComplete, out bool guardianIssued)
    {
        guardianIssued = false;
        if (targetBook == null || string.IsNullOrEmpty(mascotId)) return false;
        var entry = FindBond(targetBook, mascotId);
        if (entry == null)
        {
            entry = new BondEntry { mascotId = mascotId, canonicalCode = canonicalCode ?? "" };
            targetBook.bonds.Add(entry);
        }
        entry.visits++;
        if (!string.IsNullOrEmpty(canonicalCode)) entry.canonicalCode = canonicalCode;

        int preferredBit = (rain || supperComplete) ? 4 : night ? 2 : 1;
        if ((entry.marks & preferredBit) == 0)
        {
            entry.marks |= preferredBit;
        }
        else
        {
            for (int bit = 1; bit <= 4; bit <<= 1)
            {
                if ((entry.marks & bit) == 0)
                {
                    entry.marks |= bit;
                    break;
                }
            }
        }

        if ((entry.marks & 7) == 7 && !entry.guardian)
        {
            entry.guardian = true;
            entry.issuedDate = DateTime.Now.ToString("yyyy-MM-dd");
            guardianIssued = true;
            if (!string.IsNullOrEmpty(entry.canonicalCode))
                CatRoster.Current.TryAddOrUpdate(entry.canonicalCode, mascotName ?? mascotId, false, out _);
        }

        try
        {
            LocalRecords.SetString(key, JsonUtility.ToJson(targetBook, true));
            LocalRecords.Save();
            return true;
        }
        catch (PlayerPrefsException e)
        {
            Debug.LogWarning("Could not save mascot bond record: " + e.Message);
            return false;
        }
    }

    static BondEntry FindBond(RecordBook targetBook, string mascotId)
    {
        if (targetBook?.bonds == null || string.IsNullOrEmpty(mascotId)) return null;
        for (int i = 0; i < targetBook.bonds.Count; i++)
            if (targetBook.bonds[i] != null && targetBook.bonds[i].mascotId == mascotId)
                return targetBook.bonds[i];
        return null;
    }

    static int CountMarks(BondEntry entry)
    {
        if (entry == null) return 0;
        int m = entry.marks & 7;
        return (m & 1) + ((m >> 1) & 1) + ((m >> 2) & 1);
    }

    public void Dispose()
    {
        for (int i = 0; i < residents.Count; i++)
            residents[i].actor?.Dispose();
        residents.Clear();
        nearest = null;
        selected = null;
        if (host)
        {
            host.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(host.gameObject);
        }
    }
}
