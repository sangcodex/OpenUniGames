using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ExploreJournal;
using static UnityEngine.Mathf;

// Dual-tab stationery UI for zero-backend OC-POST-v1 Paper Crane Postcards:
// Tab 0: Compose with 4 safe movable-type slots + 3 paper stamps + copy short code.
// Tab 1: Inbox / Alumni Postcard Book with clipboard paste & degraded-frame viewing.
// High-contrast stationery ink palette; works in both Explore scenes (Y key / HUD) and Cover screen.
internal sealed class CranePostPage : IDisposable
{
    internal static readonly Rect HudTab = new(1060f, 264f, 196f, 44f);

    const int InboxPageSize = 4;

    static readonly Rect PanelRect = new(74f, 42f, 1132f, 636f);
    static readonly Rect TabComposeRect = new(564f, 64f, 212f, 42f);
    static readonly Rect TabInboxRect = new(786f, 64f, 236f, 42f);
    static readonly Rect CloseRect = new(1032f, 64f, 146f, 42f);

    // Compose tab controls (left column)
    static readonly Rect EnvNightRect = new(106f, 152f, 118f, 36f);
    static readonly Rect EnvSeasonRect = new(232f, 152f, 118f, 36f);
    static readonly Rect EnvWeatherRect = new(358f, 152f, 134f, 36f);
    static readonly Rect EnvPaletteRect = new(500f, 152f, 140f, 36f);

    static readonly Rect CopyBtnRect = new(668f, 526f, 238f, 44f);
    static readonly Rect SelfReceiveRect = new(916f, 526f, 258f, 44f);
    static readonly Rect RandomBtnRect = new(668f, 580f, 238f, 42f);
    static readonly Rect CloseFooterRect = new(916f, 580f, 258f, 42f);

    // Inbox tab controls
    static readonly Rect CodeFieldRect = new(106f, 138f, 536f, 42f);
    static readonly Rect DecodeBtnRect = new(652f, 138f, 174f, 42f);
    static readonly Rect PasteBtnRect = new(836f, 138f, 338f, 42f);
    static readonly Rect PagePrevRect = new(476f, 194f, 56f, 32f);
    static readonly Rect PageNextRect = new(540f, 194f, 56f, 32f);

    static readonly Rect DetailCopyRect = new(636f, 558f, 250f, 44f);
    static readonly Rect DetailRemoveRect = new(904f, 558f, 250f, 44f);

    readonly System.Random rng = new();

    ExploreJournal coverUi;
    Texture2D penIcon;
    GUIStyle wrapStyle;
    GUIStyle fieldStyle;

    int activeTab; // 0 = Compose, 1 = Inbox
    string currentScene = "Xiasha";
    ushort campusId = 1;
    byte inkPalette;
    byte scenicMotif;
    bool nightFlag;
    byte season;
    byte weather;
    byte templateId;
    byte siteSlot;
    byte moodSlot;
    byte dishSlot;
    byte inviteSlot = 2;
    byte stamp0 = 1;
    byte stamp1 = 6;
    byte stamp2 = 8;

    string pasteInput = "";
    bool textFieldFocused;
    bool pendingBlur;

    string cachedCode = "";
    string cachedPreviewSentence = "";
    string statusMessage = "";
    bool statusIsError;

    CraneInbox.Entry[] cachedInbox = Array.Empty<CraneInbox.Entry>();
    int inboxPage;
    int selectedInboxIndex;
    bool disposed;

    internal void Open(string currentScene, bool night)
    {
        if (disposed) return;
        this.currentScene = string.IsNullOrWhiteSpace(currentScene) ? "Xiasha" : currentScene.Trim();
        campusId = CatCodec.CampusIdForScene(currentScene);
        if (campusId == 0) campusId = 1;
        inkPalette = (byte)(campusId & 0x07);
        scenicMotif = (byte)((campusId >> 1) & 0x07);
        nightFlag = night;
        statusMessage = "";
        statusIsError = false;
        activeTab = 0;

        RefreshInboxCache();
        RebuildPreview();

        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    void OnSceneUnloaded(Scene scene) => Dispose();

    internal bool RequestOpen(ExploreJournal ui, Keyboard k, Mouse m)
    {
        if (k != null && k.yKey.wasPressedThisFrame) return true;
        return m != null && m.leftButton.wasPressedThisFrame && ui != null && !ui.Scenic && ui.Over(HudTab);
    }

    internal bool Input(ExploreJournal ui, Keyboard k)
    {
        if (disposed) return true;

        bool typing = TouchEntry.Busy || textFieldFocused;
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (textFieldFocused)
                {
                    pendingBlur = true;
                    textFieldFocused = false;
                    return false;
                }
                return true;
            }
            if (!typing && k.yKey.wasPressedThisFrame) return true;
            if (!typing && k.tabKey.wasPressedThisFrame)
            {
                SwitchTab(1 - activeTab);
                return false;
            }
            if (activeTab == 1 && !typing && (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed || k.leftCommandKey.isPressed || k.rightCommandKey.isPressed)
                && k.vKey.wasPressedThisFrame)
            {
                PasteClipboardAndReceive();
                return false;
            }
        }

        if (ui == null) return false;
        if (ui.Hit(CloseRect)) return true;
        if (ui.Hit(TabComposeRect)) { SwitchTab(0); return false; }
        if (ui.Hit(TabInboxRect)) { SwitchTab(1); return false; }

        if (activeTab == 0) return InputCompose(ui);
        InputInbox(ui);
        return false;
    }

    internal bool InputCover(Keyboard k)
    {
        if (disposed) return true;
        EnsureCoverUi();
        coverUi.Read(TouchDeck.Pointer);
        return Input(coverUi, k);
    }

    internal void DrawHud(ExploreJournal ui)
    {
        if (ui == null || ui.Scenic) return;
        if (!penIcon) penIcon = Resources.Load<Texture2D>("Stationery/Marks/Pen");
        var text = CraneMusicText.TryLoad();
        string baseTitle = text != null && !string.IsNullOrEmpty(text.cranePostHud) ? text.cranePostHud : "Crane Post";
        int count = CraneInbox.Current.Count;
        string label = count > 0 ? baseTitle + " (" + count + ")" : baseTitle;
        ui.Tool(HudTab, penIcon, label, "Y");
    }

    internal void Draw(ExploreJournal ui)
    {
        if (disposed || ui == null || !Paper.font) return;
        EnsureStyles();
        var text = CraneMusicText.TryLoad();
        bool repaint = Event.current.type == EventType.Repaint;

        if (pendingBlur)
        {
            GUI.FocusControl(null);
            pendingBlur = false;
        }
        textFieldFocused = !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());

        if (repaint)
        {
            if (!penIcon) penIcon = Resources.Load<Texture2D>("Stationery/Marks/Pen");
            ui.Dim();
            ui.Tab(PanelRect, PaperWhite);
            ui.Box(new Rect(PanelRect.x, PanelRect.y, PanelRect.width, 8f), CraneCodec.InkPaletteColor(inkPalette));

            if (penIcon) ui.Box(new Rect(106f, 62f, 44f, 44f), Color.white, penIcon);
            ui.Text(text != null ? text.cranePostTitle : "Paper Crane Post", new Rect(160f, 58f, 390f, 34f), 25, Navy, TextAnchor.MiddleLeft);
            ui.Text(text != null ? text.cranePostSubtitle : "Zero-backend safe movable-type postcard", new Rect(160f, 92f, 396f, 22f), 13, Teal, TextAnchor.MiddleLeft);

            ui.Button(text != null ? text.tabCompose : "Compose", TabComposeRect, activeTab == 0, 16);
            string inboxTabLabel = (text != null ? text.tabInbox : "Inbox") + " (" + cachedInbox.Length + ")";
            ui.Button(inboxTabLabel, TabInboxRect, activeTab == 1, 16);
            ui.Button(text != null ? text.btnClosePost : "Close", CloseRect, false, 15);
            ui.Box(new Rect(106f, 118f, 1068f, 2f), Rule);
        }

        if (activeTab == 0) DrawComposeTab(ui, text, repaint);
        else DrawInboxTab(ui, text, repaint);

        if (repaint && !string.IsNullOrEmpty(statusMessage))
        {
            var banner = new Rect(106f, 636f, 1068f, 30f);
            ui.Box(banner, Alpha(statusIsError ? Seal : Teal, 0.12f));
            ui.Text(statusMessage, banner, 15, statusIsError ? Seal : Teal, TextAnchor.MiddleCenter);
        }
    }

    internal void DrawCover()
    {
        if (disposed || !Paper.font) return;
        EnsureCoverUi();
        coverUi.Begin();
        try
        {
            Draw(coverUi);
        }
        finally
        {
            coverUi.End();
        }
    }

    bool InputCompose(ExploreJournal ui)
    {
        bool changed = false;

        if (ui.Hit(EnvNightRect)) { nightFlag = !nightFlag; changed = true; }
        if (ui.Hit(EnvSeasonRect)) { season = (byte)((season + 1) % 4); changed = true; }
        if (ui.Hit(EnvWeatherRect)) { weather = (byte)((weather + 1) % (CraneCodec.MaxWeather + 1)); changed = true; }
        if (ui.Hit(EnvPaletteRect)) { inkPalette = (byte)((inkPalette + 1) & 0x07); changed = true; }

        // Row 0: Template, Row 1: Site, Row 2: Mood, Row 3: Dish, Row 4: Invite
        if (ui.Hit(RowPrevRect(0))) { templateId = StepByte(templateId, -1, CraneCodec.TemplateCount); changed = true; }
        if (ui.Hit(RowNextRect(0))) { templateId = StepByte(templateId, 1, CraneCodec.TemplateCount); changed = true; }

        if (ui.Hit(RowPrevRect(1))) { siteSlot = StepByte(siteSlot, -1, CraneCodec.SiteSlotCount); changed = true; }
        if (ui.Hit(RowNextRect(1))) { siteSlot = StepByte(siteSlot, 1, CraneCodec.SiteSlotCount); changed = true; }

        if (ui.Hit(RowPrevRect(2))) { moodSlot = StepByte(moodSlot, -1, CraneCodec.MoodSlotCount); changed = true; }
        if (ui.Hit(RowNextRect(2))) { moodSlot = StepByte(moodSlot, 1, CraneCodec.MoodSlotCount); changed = true; }

        if (ui.Hit(RowPrevRect(3))) { dishSlot = StepByte(dishSlot, -1, CraneCodec.DishSlotCount); changed = true; }
        if (ui.Hit(RowNextRect(3))) { dishSlot = StepByte(dishSlot, 1, CraneCodec.DishSlotCount); changed = true; }

        if (ui.Hit(RowPrevRect(4))) { inviteSlot = StepByte(inviteSlot, -1, CraneCodec.InviteSlotCount); changed = true; }
        if (ui.Hit(RowNextRect(4))) { inviteSlot = StepByte(inviteSlot, 1, CraneCodec.InviteSlotCount); changed = true; }

        // 3 stamp stickers
        int stampOptions = CraneCodec.KnownStampMax + 1;
        if (ui.Hit(StampRect(0))) { stamp0 = StepByte(stamp0, 1, stampOptions); changed = true; }
        if (ui.Hit(StampRect(1))) { stamp1 = StepByte(stamp1, 1, stampOptions); changed = true; }
        if (ui.Hit(StampRect(2))) { stamp2 = StepByte(stamp2, 1, stampOptions); changed = true; }

        if (changed)
        {
            RebuildPreview();
            SetStatus("", false);
        }

        if (ui.Hit(CopyBtnRect))
        {
            GUIUtility.systemCopyBuffer = cachedCode;
            var text = CraneMusicText.TryLoad();
            SetStatus(text != null ? text.statusCopied : "Copied OC-POST code.", false);
        }
        else if (ui.Hit(SelfReceiveRect))
        {
            bool ok = CraneInbox.Current.TryReceive(cachedCode, out _, out string msg);
            RefreshInboxCache();
            if (ok)
            {
                selectedInboxIndex = 0;
                inboxPage = 0;
                activeTab = 1;
            }
            SetStatus(msg, !ok);
        }
        else if (ui.Hit(RandomBtnRect))
        {
            RandomizeCompose();
        }
        else if (ui.Hit(CloseFooterRect))
        {
            return true;
        }

        return false;
    }

    void InputInbox(ExploreJournal ui)
    {
        if (ui.Hit(DecodeBtnRect))
        {
            ReceiveAndFocus(pasteInput);
            return;
        }
        if (ui.Hit(PasteBtnRect))
        {
            PasteClipboardAndReceive();
            return;
        }

        int totalPages = Max(1, (cachedInbox.Length + InboxPageSize - 1) / InboxPageSize);
        if (ui.Hit(PagePrevRect))
            inboxPage = (inboxPage - 1 + totalPages) % totalPages;
        if (ui.Hit(PageNextRect))
            inboxPage = (inboxPage + 1) % totalPages;

        int start = inboxPage * InboxPageSize;
        int end = Min(cachedInbox.Length, start + InboxPageSize);
        for (int i = start; i < end; i++)
        {
            if (ui.Hit(InboxRowRect(i - start)))
            {
                selectedInboxIndex = i;
                SetStatus("", false);
                break;
            }
        }

        if (selectedInboxIndex >= 0 && selectedInboxIndex < cachedInbox.Length)
        {
            string selectedCode = cachedInbox[selectedInboxIndex].frame;
            if (ui.Hit(DetailCopyRect))
            {
                GUIUtility.systemCopyBuffer = selectedCode;
                var text = CraneMusicText.TryLoad();
                SetStatus(text != null ? text.statusCopied : "Copied code.", false);
            }
            else if (ui.Hit(DetailRemoveRect))
            {
                if (CraneInbox.Current.Remove(selectedCode))
                {
                    RefreshInboxCache();
                    var text = CraneMusicText.TryLoad();
                    SetStatus(text != null ? text.statusRemoved : "Letter removed.", false);
                }
            }
        }
    }

    void PasteClipboardAndReceive()
    {
        string clip = GUIUtility.systemCopyBuffer;
        if (string.IsNullOrWhiteSpace(clip))
        {
            var text = CraneMusicText.TryLoad();
            SetStatus(text != null ? text.statusClipboardEmpty : "Clipboard is empty.", true);
            return;
        }
        pasteInput = clip.Trim();
        ReceiveAndFocus(pasteInput);
    }

    void ReceiveAndFocus(string code)
    {
        bool ok = CraneInbox.Current.TryReceive(code, out _, out string msg);
        RefreshInboxCache();
        if (ok)
        {
            selectedInboxIndex = 0;
            inboxPage = 0;
        }
        SetStatus(msg, !ok);
    }

    void DrawComposeTab(ExploreJournal ui, CraneMusicText text, bool repaint)
    {
        if (!repaint) return;

        // Left column: environment + 4 movable-type slots + 3 stamps
        ui.Text(text != null ? text.labelMomentEnv : "Moment", new Rect(106f, 126f, 534f, 22f), 14, Teal, TextAnchor.MiddleLeft);
        string dayStr = nightFlag ? (text != null ? text.nightLabel : "Night") : (text != null ? text.dayLabel : "Day");
        string seasonStr = SafeArr(text?.seasons, season, "S" + season);
        string weatherStr = SafeArr(text?.weathers, weather, "W" + weather);
        string paletteStr = SafeArr(text?.inkPalettes, inkPalette, "Ink");

        ui.Button(dayStr, EnvNightRect, nightFlag, 14);
        ui.Button(seasonStr, EnvSeasonRect, false, 14);
        ui.Button(weatherStr, EnvWeatherRect, false, 14);
        ui.Button(paletteStr, EnvPaletteRect, false, 14);

        DrawSlotRow(ui, 0, text != null ? text.labelTemplate : "Style", "#" + (templateId + 1));
        DrawSlotRow(ui, 1, text != null ? text.labelSite : "Site", SafeArr(text?.siteSlots, siteSlot, "Site"));
        DrawSlotRow(ui, 2, text != null ? text.labelMood : "Mood", SafeArr(text?.moodSlots, moodSlot, "Mood"));
        DrawSlotRow(ui, 3, text != null ? text.labelDish : "Dish", SafeArr(text?.dishSlots, dishSlot, "Dish"));
        DrawSlotRow(ui, 4, text != null ? text.labelInvite : "Invite", SafeArr(text?.inviteSlots, inviteSlot, "Invite"));

        ui.Text(text != null ? text.labelStamps : "3 Stamps", new Rect(106f, 514f, 534f, 24f), 15, Teal, TextAnchor.MiddleLeft);
        ui.Button(StampLabel(text, stamp0), StampRect(0), stamp0 > 0, 14);
        ui.Button(StampLabel(text, stamp1), StampRect(1), stamp1 > 0, 14);
        ui.Button(StampLabel(text, stamp2), StampRect(2), stamp2 > 0, 14);

        // Right column: Postcard live preview
        var card = new Rect(668f, 134f, 506f, 374f);
        ui.Tab(card, Wheat);
        Color accent = CraneCodec.InkPaletteColor(inkPalette);
        ui.Box(new Rect(card.x, card.y, card.width, 10f), accent);

        var frame = BuildWorkingFrame();
        string campusLabel = CraneCodec.CampusTitle(in frame, FrameDegradeLevel.L0_FullNative);
        string motifStr = SafeArr(text?.scenicMotifs, scenicMotif, "Motif");
        string metaLine = campusLabel + "  /  " + motifStr + "  /  " + CraneCodec.FormatEpochDate(frame.DayEpoch);
        ui.Text(text != null ? text.labelPreview : "Postcard Preview", new Rect(card.x + 20f, card.y + 22f, card.width - 40f, 24f), 15, Teal, TextAnchor.MiddleLeft);
        ui.Text(metaLine, new Rect(card.x + 20f, card.y + 50f, card.width - 40f, 24f), 14, Rust, TextAnchor.MiddleLeft);
        ui.Box(new Rect(card.x + 20f, card.y + 80f, card.width - 40f, 2f), Fawn);

        var bodyBox = new Rect(card.x + 20f, card.y + 92f, card.width - 40f, 148f);
        ui.Box(bodyBox, PaperWhite);
        DrawWrappedText(cachedPreviewSentence, new Rect(bodyBox.x + 16f, bodyBox.y + 14f, bodyBox.width - 32f, bodyBox.height - 28f), 20, Ink);

        DrawStampBadges(ui, card.x + 20f, card.y + 252f, stamp0, stamp1, stamp2, accent, text);

        ui.Text(text != null ? text.labelShortCode : "Short Code", new Rect(card.x + 20f, card.y + 306f, 120f, 24f), 13, Teal, TextAnchor.MiddleLeft);
        var codeBox = new Rect(card.x + 20f, card.y + 330f, card.width - 40f, 32f);
        ui.Box(codeBox, PaperWhite);
        ui.Text(cachedCode, codeBox, 14, Navy, TextAnchor.MiddleCenter);

        ui.Button(text != null ? text.btnCopyCode : "Copy Code", CopyBtnRect, true, 16);
        ui.Button(text != null ? text.btnSelfReceive : "Test Receive", SelfReceiveRect, false, 15);
        ui.Button(text != null ? text.btnRandomize : "Randomize", RandomBtnRect, false, 15);
        ui.Button(text != null ? text.btnClosePost : "Close", CloseFooterRect, false, 15);
    }

    void DrawInboxTab(ExploreJournal ui, CraneMusicText text, bool repaint)
    {
        if (repaint)
        {
            ui.Box(new Rect(106f, 130f, 1068f, 56f), Wheat);
        }

        GUI.backgroundColor = PaperWhite;
        GUI.SetNextControlName("CraneImportCode");
        string typed = TouchEntry.Field("CraneImportCode", CodeFieldRect, pasteInput, 48, fieldStyle);
        GUI.backgroundColor = Color.white;
        if (typed != pasteInput) pasteInput = typed;

        if (!repaint) return;

        ui.Button(text != null ? text.btnDecodeField : "Open", DecodeBtnRect, true, 15);
        ui.Button(text != null ? text.btnPasteOpen : "Paste & Open", PasteBtnRect, false, 15);

        int totalPages = Max(1, (cachedInbox.Length + InboxPageSize - 1) / InboxPageSize);
        string head = (text != null ? text.inboxHeader : "Inbox") + " (" + cachedInbox.Length + " / " + CraneInbox.MaxLetters + ")";
        ui.Text(head, new Rect(106f, 194f, 280f, 32f), 17, Navy, TextAnchor.MiddleLeft);
        ui.Text((inboxPage + 1) + " / " + totalPages, new Rect(392f, 194f, 76f, 32f), 14, Rust, TextAnchor.MiddleRight);
        ui.Button("<", PagePrevRect, false, 16);
        ui.Button(">", PageNextRect, false, 16);

        if (cachedInbox.Length == 0)
        {
            var emptyBox = new Rect(106f, 238f, 1068f, 368f);
            ui.Box(emptyBox, Wheat);
            DrawWrappedText(text != null ? text.emptyInboxHint : "Inbox is empty. Paste an OC-POST code above.",
                new Rect(emptyBox.x + 60f, emptyBox.y + 130f, emptyBox.width - 120f, 120f), 19, Navy, TextAnchor.MiddleCenter);
            return;
        }

        // Left list of received letters
        int start = inboxPage * InboxPageSize;
        int end = Min(cachedInbox.Length, start + InboxPageSize);
        for (int i = start; i < end; i++)
        {
            int row = i - start;
            Rect r = InboxRowRect(row);
            var entry = cachedInbox[i];
            var level = CraneCodec.TryDecode(entry.frame, out CraneFrame decoded);
            bool sel = i == selectedInboxIndex;
            ui.Box(r, sel ? Navy : Wheat);
            ui.Box(new Rect(r.x, r.y, 6f, r.height), CraneCodec.InkPaletteColor(decoded.InkPalette));

            string cTitle = CraneCodec.CampusTitle(in decoded, level);
            string badge = SafeArr(text?.levelBadges, (int)level, level.ToString());
            string dateStr = level == FrameDegradeLevel.L4_FutureMajorEnvelope
                ? "v" + decoded.Version
                : CraneCodec.FormatEpochDate(decoded.DayEpoch);
            ui.Text(cTitle, new Rect(r.x + 16f, r.y + 8f, r.width - 28f, 28f), 16, sel ? PaperWhite : Navy, TextAnchor.MiddleLeft);
            ui.Text(badge + "  /  " + dateStr, new Rect(r.x + 16f, r.y + 40f, r.width - 28f, 24f), 13, sel ? Wheat : Teal, TextAnchor.MiddleLeft);
        }

        // Right detail postcard panel
        if (selectedInboxIndex >= 0 && selectedInboxIndex < cachedInbox.Length)
        {
            var entry = cachedInbox[selectedInboxIndex];
            var level = CraneCodec.TryDecode(entry.frame, out CraneFrame decoded);
            DrawInboxDetail(ui, entry.frame, in decoded, level, text);
        }
    }

    void DrawInboxDetail(ExploreJournal ui, string canonicalCode, in CraneFrame frame, FrameDegradeLevel level, CraneMusicText text)
    {
        var card = new Rect(616f, 238f, 558f, 382f);
        ui.Tab(card, Wheat);
        Color accent = CraneCodec.InkPaletteColor(frame.InkPalette);
        ui.Box(new Rect(card.x, card.y, card.width, 10f), accent);

        string campusName = CraneCodec.CampusTitle(in frame, level);
        string palette = SafeArr(text?.inkPalettes, frame.InkPalette, "Ink");
        string motif = SafeArr(text?.scenicMotifs, frame.ScenicMotif, "Motif");
        string badge = SafeArr(text?.levelBadges, (int)level, level.ToString());

        ui.Text(campusName, new Rect(card.x + 20f, card.y + 18f, 370f, 28f), 20, Navy, TextAnchor.MiddleLeft);
        ui.Box(new Rect(card.x + 404f, card.y + 20f, 134f, 26f), accent);
        ui.Text(badge, new Rect(card.x + 404f, card.y + 20f, 134f, 26f), 13, PaperWhite, TextAnchor.MiddleCenter);

        string sub = palette + "  /  " + motif;
        if (level != FrameDegradeLevel.L4_FutureMajorEnvelope)
            sub += "  /  " + CraneCodec.FormatEpochDate(frame.DayEpoch);
        ui.Text(sub, new Rect(card.x + 20f, card.y + 48f, card.width - 40f, 20f), 14, Rust, TextAnchor.MiddleLeft);
        ui.Box(new Rect(card.x + 20f, card.y + 72f, card.width - 40f, 2f), Fawn);

        string sentence = CraneCodec.RenderSentence(in frame, level);
        var bodyBox = new Rect(card.x + 20f, card.y + 80f, card.width - 40f, 116f);
        ui.Box(bodyBox, PaperWhite);
        DrawWrappedText(sentence, new Rect(bodyBox.x + 14f, bodyBox.y + 10f, bodyBox.width - 28f, bodyBox.height - 20f), 18, Ink);

        if (level != FrameDegradeLevel.L4_FutureMajorEnvelope)
        {
            DrawStampBadges(ui, card.x + 20f, card.y + 204f, frame.Stamp0, frame.Stamp1, frame.Stamp2, accent, text);
        }

        string degradeNote = level switch
        {
            FrameDegradeLevel.L1_CatalogKnownPackMissing => text != null ? text.packMissingHint : "Campus pack not installed.",
            FrameDegradeLevel.L2_UnknownCampusStamp => text != null ? text.distantCampusHint : "Distant commemorative stamp.",
            FrameDegradeLevel.L4_FutureMajorEnvelope => text != null ? text.futureEnvelopeHint : "Future sealed envelope.",
            _ => ""
        };
        if (!string.IsNullOrEmpty(degradeNote))
        {
            DrawWrappedText(degradeNote, new Rect(card.x + 20f, card.y + 242f, card.width - 40f, 34f), 13, Teal, TextAnchor.MiddleLeft);
        }

        ui.Box(new Rect(card.x + 20f, card.y + 282f, card.width - 40f, 26f), PaperWhite);
        ui.Text(canonicalCode, new Rect(card.x + 20f, card.y + 282f, card.width - 40f, 26f), 13, Navy, TextAnchor.MiddleCenter);

        ui.Button(text != null ? text.btnCopyCode : "Copy", DetailCopyRect, false, 15);
        ui.Button(text != null ? text.btnRemoveLetter : "Remove", DetailRemoveRect, false, 15);
    }

    void DrawSlotRow(ExploreJournal ui, int row, string label, string value)
    {
        float y = 202f + row * 60f;
        ui.Text(label, new Rect(106f, y, 108f, 44f), 16, Navy, TextAnchor.MiddleLeft);
        ui.Button("<", RowPrevRect(row), false, 18);
        var valBox = new Rect(268f, y, 318f, 44f);
        ui.Box(valBox, Wheat);
        ui.Text(value, valBox, 15, Ink, TextAnchor.MiddleCenter);
        ui.Button(">", RowNextRect(row), false, 18);
    }

    void DrawStampBadges(ExploreJournal ui, float x, float y, byte s0, byte s1, byte s2, Color accent, CraneMusicText text)
    {
        byte[] stamps = { s0, s1, s2 };
        for (int i = 0; i < 3; i++)
        {
            var r = new Rect(x + i * 156f, y, 148f, 34f);
            bool has = stamps[i] > 0;
            ui.Box(r, has ? Alpha(accent, 0.16f) : PaperWhite);
            if (has) ui.Box(new Rect(r.x, r.y, 4f, r.height), accent);
            ui.Text(StampLabel(text, stamps[i]), r, 13, has ? Navy : Rust, TextAnchor.MiddleCenter);
        }
    }

    static Rect RowPrevRect(int row) => new(218f, 202f + row * 60f, 44f, 44f);
    static Rect RowNextRect(int row) => new(592f, 202f + row * 60f, 44f, 44f);
    static Rect StampRect(int i) => new(106f + i * 180f, 544f, 172f, 40f);
    static Rect InboxRowRect(int row) => new(106f, 238f + row * 86f, 490f, 76f);

    CraneFrame BuildWorkingFrame()
    {
        ushort look = CraneCodec.SnapshotFromProfile(PlayerProfile.Current);
        ushort today = CraneCodec.TodayEpoch();
        return CraneFrame.Create(
            campusId,
            inkPalette,
            scenicMotif,
            nightFlag,
            season,
            weather,
            templateId,
            siteSlot,
            moodSlot,
            dishSlot,
            inviteSlot,
            stamp0,
            stamp1,
            stamp2,
            look,
            today);
    }

    void RebuildPreview()
    {
        var frame = BuildWorkingFrame();
        cachedCode = CraneCodec.Encode(in frame);
        var level = CraneCodec.TryDecode(cachedCode, out CraneFrame decoded);
        cachedPreviewSentence = CraneCodec.RenderSentence(in decoded, level);
    }

    void RandomizeCompose()
    {
        templateId = (byte)rng.Next(CraneCodec.TemplateCount);
        siteSlot = (byte)rng.Next(CraneCodec.SiteSlotCount);
        moodSlot = (byte)rng.Next(CraneCodec.MoodSlotCount);
        dishSlot = (byte)rng.Next(CraneCodec.DishSlotCount);
        inviteSlot = (byte)rng.Next(CraneCodec.InviteSlotCount);
        stamp0 = (byte)(1 + rng.Next(CraneCodec.KnownStampMax));
        stamp1 = (byte)(1 + rng.Next(CraneCodec.KnownStampMax));
        stamp2 = (byte)(1 + rng.Next(CraneCodec.KnownStampMax));
        RebuildPreview();
        SetStatus("", false);
    }

    void SwitchTab(int nextTab)
    {
        activeTab = Clamp(nextTab, 0, 1);
        SetStatus("", false);
        if (activeTab == 1) RefreshInboxCache();
    }

    void RefreshInboxCache()
    {
        cachedInbox = CraneInbox.Current.Entries;
        int totalPages = Max(1, (cachedInbox.Length + InboxPageSize - 1) / InboxPageSize);
        inboxPage = Clamp(inboxPage, 0, totalPages - 1);
        if (cachedInbox.Length == 0) selectedInboxIndex = -1;
        else selectedInboxIndex = Clamp(selectedInboxIndex, 0, cachedInbox.Length - 1);
    }

    void SetStatus(string msg, bool error)
    {
        statusMessage = msg ?? "";
        statusIsError = error;
    }

    void EnsureCoverUi()
    {
        if (coverUi != null) return;
        coverUi = new ExploreJournal();
        coverUi.Read(TouchDeck.Pointer);
    }

    void EnsureStyles()
    {
        wrapStyle ??= new GUIStyle(GUI.skin.label)
        {
            font = Paper.font,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = false
        };
        if (fieldStyle == null)
        {
            fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                font = Paper.font,
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 4, 4),
                richText = false
            };
            fieldStyle.normal.background = fieldStyle.hover.background = fieldStyle.focused.background = Texture2D.whiteTexture;
            fieldStyle.normal.textColor = fieldStyle.hover.textColor = fieldStyle.focused.textColor = Ink;
        }
    }

    void DrawWrappedText(string value, Rect area, int size, Color color, TextAnchor align = TextAnchor.UpperLeft)
    {
        wrapStyle.fontSize = size;
        wrapStyle.alignment = align;
        wrapStyle.normal.textColor = color;
        GUI.Label(area, value ?? "", wrapStyle);
    }

    static byte StepByte(byte current, int delta, int count) =>
        (byte)((current + delta + count) % count);

    static string StampLabel(CraneMusicText text, byte stamp)
    {
        if (stamp == 0) return text != null && !string.IsNullOrEmpty(text.stampNone) ? text.stampNone : "None";
        if (text?.stampLabels != null && stamp < text.stampLabels.Length) return text.stampLabels[stamp];
        return "#" + stamp;
    }

    static string SafeArr(string[] arr, int idx, string fallback)
    {
        if (arr == null || arr.Length == 0) return fallback;
        int c = Clamp(idx, 0, arr.Length - 1);
        return string.IsNullOrEmpty(arr[c]) ? fallback : arr[c];
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        coverUi?.Dispose();
        coverUi = null;
    }
}
