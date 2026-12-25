// Module responsibility: Render-only IMGUI view in 1280x720 virtual space for the University History Hall
// HUD entry badge, top heritage banner, bottom chronological 8-chapter timeline strip, exhibit proximity prompt,
// commemorative archival plaque reader modal, and status toast.
// Adjacent modules: Reads state and dispatches user actions exclusively to HistoryHallController; uses PaperViewport and Paper.font.

using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.HistoryHall
{
    /// <summary>
    /// Dignified Foldbook museum IMGUI overlay in 1280x720 virtual coordinates for the 3D University History Hall.
    /// Renders the campus HUD badge when outside, and the top heritage banner, 8-chapter chronological timeline strip,
    /// proximity exhibit prompt, and archival plaque reader modal with 3-campus lineage footer while inside.
    /// </summary>
    public sealed class HistoryHallGui
    {
        public const float VirtualWidth = 1280f;
        public const float VirtualHeight = 720f;

        public static readonly Rect DefaultHudBadgeRect = new Rect(610f, 116f, 136f, 36f);

        static readonly Rect TopBannerRect = new Rect(28f, 18f, 1224f, 54f);
        static readonly Rect PhotoHintButtonRect = new Rect(896f, 27f, 150f, 36f);
        static readonly Rect ExitButtonRect = new Rect(1054f, 27f, 186f, 36f);

        static readonly Rect TimelineBarRect = new Rect(36f, 612f, 1208f, 90f);
        static readonly Rect ReadPlaqueButtonRect = new Rect(1078f, 616f, 156f, 26f);

        static readonly Rect ProximityPromptRect = new Rect(350f, 564f, 580f, 38f);

        static readonly Rect PlaqueModalRect = new Rect(216f, 104f, 848f, 486f);
        static readonly Rect PlaqueTopCloseRect = new Rect(900f, 118f, 140f, 32f);
        static readonly Rect PlaquePrevButtonRect = new Rect(244f, 536f, 140f, 38f);
        static readonly Rect PlaqueVisitButtonRect = new Rect(396f, 536f, 148f, 38f);
        static readonly Rect PlaqueNextButtonRect = new Rect(556f, 536f, 140f, 38f);
        static readonly Rect PlaqueBottomCloseRect = new Rect(872f, 536f, 168f, 38f);

        const float ChapterPillStartX = 43f;
        const float ChapterPillY = 646f;
        const float ChapterPillWidth = 144f;
        const float ChapterPillHeight = 48f;
        const float ChapterPillGap = 6f;

        // Dignified Heritage Crimson / Warm Cream / Deep Navy / Antique Gold museum palette.
        static readonly Color ColCream = new Color32(0xFF, 0xFB, 0xF0, 0xFF);
        static readonly Color ColParchmentAlt = new Color32(0xF6, 0xEC, 0xDA, 0xFF);
        static readonly Color ColCrimson = new Color32(0x9B, 0x2C, 0x24, 0xFF);
        static readonly Color ColCrimsonDeep = new Color32(0x6E, 0x1D, 0x18, 0xFF);
        static readonly Color ColNavy = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color ColNavyGlass = new Color(0.09f, 0.20f, 0.32f, 0.92f);
        static readonly Color ColScrim = new Color(0.07f, 0.11f, 0.17f, 0.42f);
        static readonly Color ColGold = new Color32(0xD9, 0xA7, 0x44, 0xFF);
        static readonly Color ColGoldBright = new Color32(0xFF, 0xD6, 0x5A, 0xFF);
        static readonly Color ColInk = new Color32(0x2E, 0x1F, 0x27, 0xFF);
        static readonly Color ColMutedInk = new Color32(0x6A, 0x55, 0x48, 0xFF);
        static readonly Color ColCreamMuted = new Color(0.96f, 0.91f, 0.80f, 0.88f);
        static readonly Color ColRule = new Color32(0xDF, 0xCC, 0xA9, 0xFF);
        static readonly Color ColShadow = new Color(0.07f, 0.10f, 0.16f, 0.34f);

        readonly HistoryHallController m_Controller;

        GUIStyle m_TextStyle;
        Vector2 m_CursorLocal = Vector2.negativeInfinity;
        Vector2 m_PressLocal = Vector2.negativeInfinity;
        bool m_PointerHeld;
        int m_LastInputFrame = -1;

        public Action OnExitClicked { get; set; }
        public Action OnRequestPhotoMode { get; set; }

        public HistoryHallGui(HistoryHallController controller)
        {
            m_Controller = controller ?? throw new ArgumentNullException(nameof(controller));
        }

        public bool CheckBadgeClicked(Mouse mouse)
        {
            return CheckBadgeClicked(mouse, DefaultHudBadgeRect);
        }

        public bool CheckBadgeClicked(Mouse mouse, Rect badgeRect)
        {
            if (mouse == null)
            {
                return false;
            }

            m_CursorLocal = PaperViewport.Local(mouse.position.ReadValue());
            if (m_Controller.IsInside)
            {
                return false;
            }

            if (mouse.leftButton.wasPressedThisFrame && badgeRect.Contains(m_CursorLocal))
            {
                m_PressLocal = m_CursorLocal;
                return true;
            }

            return false;
        }

        public bool IsPointerOverActiveUi(Mouse mouse)
        {
            if (!m_Controller.IsInside || mouse == null)
            {
                return false;
            }

            return IsPointerOverActiveUi(mouse.position.ReadValue());
        }

        public bool IsPointerOverActiveUi(Vector2 screenPosition)
        {
            if (!m_Controller.IsInside)
            {
                return false;
            }

            return ContainsActivePanel(PaperViewport.Local(screenPosition));
        }

        public bool ProcessInput(Keyboard keys, Mouse mouse)
        {
            m_LastInputFrame = Time.frameCount;

            if (!m_Controller.IsInside)
            {
                m_PointerHeld = false;
                m_Controller.NotifyPointerOverUi(false);
                return false;
            }

            if (mouse == null)
            {
                return false;
            }

            m_CursorLocal = PaperViewport.Local(mouse.position.ReadValue());
            bool overUi = ContainsActivePanel(m_CursorLocal);
            m_Controller.NotifyPointerOverUi(overUi);

            m_PointerHeld = mouse.leftButton.isPressed;
            bool leftPressed = mouse.leftButton.wasPressedThisFrame;
            bool leftReleased = mouse.leftButton.wasReleasedThisFrame;

            if (leftPressed)
            {
                m_PressLocal = m_CursorLocal;
            }

            if (leftReleased && DispatchReleaseClick())
            {
                m_Controller.NotifyPointerOverUi(ContainsActivePanel(m_CursorLocal));
                return true;
            }

            return (leftPressed || m_PointerHeld) && overUi;
        }

        public void DrawHudBadge()
        {
            DrawHudBadge(DefaultHudBadgeRect);
        }

        public void DrawHudBadge(Rect badgeRect)
        {
            if (m_Controller.IsInside)
            {
                return;
            }

            if (Event.current != null && Event.current.type != EventType.Repaint)
            {
                return;
            }

            Matrix4x4 priorMatrix = GUI.matrix;
            Color priorColor = GUI.color;
            GUI.matrix = PaperViewport.Matrix;
            try
            {
                EnsureTextStyle();

                bool hovered = badgeRect.Contains(m_CursorLocal);
                bool pressed = m_PointerHeld && hovered && badgeRect.Contains(m_PressLocal);
                Rect card = badgeRect;
                if (pressed)
                {
                    card.y += 1.5f;
                }

                FillRect(new Rect(card.x + 2f, card.y + 3f, card.width, card.height), ColShadow);
                Color bg = pressed ? ColCrimson : hovered ? ColNavy : ColCream;
                Color ink = pressed || hovered ? ColCream : ColNavy;
                Color stripe = pressed ? ColGoldBright : ColCrimson;

                FillRect(card, bg);
                FillRect(new Rect(card.x, card.y, 6f, card.height), stripe);
                DrawText(
                    m_Controller.Config.hudBadgeLabel,
                    new Rect(card.x + 8f, card.y, card.width - 10f, card.height),
                    15,
                    ink,
                    TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = priorColor;
            }
        }

        public void DrawOnGui()
        {
            bool inside = m_Controller.IsInside;
            bool hasToast = m_Controller.ToastRemaining > 0f && !string.IsNullOrEmpty(m_Controller.StatusToast);
            if (!inside && !hasToast)
            {
                return;
            }

            Event ev = Event.current;
            if (inside && ev != null && m_LastInputFrame != Time.frameCount)
            {
                HandleFallbackGuiEvent(ev);
                inside = m_Controller.IsInside;
            }

            if (ev != null && ev.type != EventType.Repaint)
            {
                return;
            }

            Matrix4x4 priorMatrix = GUI.matrix;
            Color priorColor = GUI.color;
            GUI.matrix = PaperViewport.Matrix;
            try
            {
                EnsureTextStyle();

                if (inside)
                {
                    if (m_Controller.IsPlaqueOpen)
                    {
                        DrawPlaqueScrimAndModal();
                    }
                    else if (m_Controller.NearbyExhibitIndex >= 0)
                    {
                        DrawProximityPrompt();
                    }

                    DrawTopHeritageBanner();
                    DrawBottomTimelineStrip();
                }

                if (hasToast)
                {
                    float toastY = !inside
                        ? 652f
                        : m_Controller.IsPlaqueOpen
                            ? 78f
                            : (m_Controller.NearbyExhibitIndex >= 0 ? 518f : 562f);
                    DrawToast(toastY);
                }
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = priorColor;
            }
        }

        void DrawTopHeritageBanner()
        {
            UniversityHistoryPack pack = m_Controller.ActivePack;
            HistoryHallUiConfig cfg = m_Controller.Config;

            FillRect(new Rect(TopBannerRect.x + 2f, TopBannerRect.y + 3f, TopBannerRect.width, TopBannerRect.height), ColShadow);
            FillRect(TopBannerRect, ColNavyGlass);
            FillRect(new Rect(TopBannerRect.x, TopBannerRect.y, 6f, TopBannerRect.height), ColCrimson);
            FillRect(new Rect(TopBannerRect.x + 6f, TopBannerRect.yMax - 2f, TopBannerRect.width - 6f, 2f), ColGold);

            string hallTitle = pack != null ? pack.universityName : string.Empty;
            DrawText(hallTitle, new Rect(TopBannerRect.x + 18f, TopBannerRect.y + 4f, 340f, 26f), 19, ColCream, TextAnchor.MiddleLeft);

            if (pack != null && !string.IsNullOrWhiteSpace(pack.motto))
            {
                m_TextStyle.fontSize = 19;
                Vector2 titleSize = m_TextStyle.CalcSize(new GUIContent(hallTitle));
                float titleWidth = titleSize.x > 8f ? titleSize.x : hallTitle.Length * 19f;
                float mottoX = Mathf.Clamp(TopBannerRect.x + 18f + titleWidth + 14f, TopBannerRect.x + 180f, PhotoHintButtonRect.x - 166f);
                string mottoBadge = cfg.mottoBadgePrefix + pack.motto;
                Rect mottoRect = new Rect(mottoX, TopBannerRect.y + 7f, 152f, 22f);
                FillRect(mottoRect, ColCrimsonDeep);
                FillRect(new Rect(mottoRect.x, mottoRect.y, 3f, mottoRect.height), ColGoldBright);
                DrawText(mottoBadge, new Rect(mottoRect.x + 6f, mottoRect.y, mottoRect.width - 8f, mottoRect.height), 12, ColGoldBright, TextAnchor.MiddleCenter);
            }

            if (pack != null)
            {
                string subtitle = HistoryHallUiConfig.FormatSafe(
                    cfg.hallSubtitleFormat,
                    string.IsNullOrWhiteSpace(pack.englishName) ? pack.schoolName : pack.englishName,
                    pack.foundingYear,
                    pack.motto);
                DrawText(subtitle, new Rect(TopBannerRect.x + 18f, TopBannerRect.y + 30f, 840f, 18f), 12, ColCreamMuted, TextAnchor.MiddleLeft);
            }

            DrawActionButton(PhotoHintButtonRect, cfg.photoHintButton, ColGold, enabled: true);
            DrawActionButton(ExitButtonRect, cfg.exitButton, ColCrimson, enabled: true);
        }

        void DrawBottomTimelineStrip()
        {
            UniversityHistoryPack pack = m_Controller.ActivePack;
            HistoryHallUiConfig cfg = m_Controller.Config;

            FillRect(new Rect(TimelineBarRect.x + 2f, TimelineBarRect.y + 3f, TimelineBarRect.width, TimelineBarRect.height), ColShadow);
            FillRect(TimelineBarRect, ColNavyGlass);
            FillRect(new Rect(TimelineBarRect.x, TimelineBarRect.y, TimelineBarRect.width, 2f), ColGold);

            DrawText(cfg.timelineTitle, new Rect(TimelineBarRect.x + 14f, TimelineBarRect.y + 5f, 220f, 22f), 13, ColGoldBright, TextAnchor.MiddleLeft);
            DrawText(cfg.walkControlsHint, new Rect(TimelineBarRect.x + 236f, TimelineBarRect.y + 5f, 792f, 22f), 11, ColCreamMuted, TextAnchor.MiddleCenter);

            string plaqueBtnLabel = m_Controller.IsPlaqueOpen ? cfg.closePlaqueButton : cfg.readPlaqueButton;
            DrawCompactButton(ReadPlaqueButtonRect, plaqueBtnLabel, m_Controller.IsPlaqueOpen ? ColCrimson : ColGold, active: m_Controller.IsPlaqueOpen);

            HistoryChapterRecord[] chapters = pack != null ? pack.chapters : null;
            if (chapters == null || chapters.Length == 0)
            {
                return;
            }

            int count = Mathf.Min(HistoryHallBuilder.MaxExhibits, chapters.Length);
            for (int i = 0; i < count; i++)
            {
                HistoryChapterRecord ch = chapters[i];
                Rect pillRect = GetChapterPillRect(i);
                bool selected = m_Controller.SelectedChapterIndex == i;
                bool nearby = m_Controller.NearbyExhibitIndex == i;
                bool hovered = pillRect.Contains(m_CursorLocal);
                bool pressed = m_PointerHeld && hovered && pillRect.Contains(m_PressLocal);

                Color accent = ParseHexOrDefault(ch.accentHex, ColCrimson);
                Color bg = pressed
                    ? ColCrimson
                    : selected
                        ? ColCream
                        : hovered
                            ? ColParchmentAlt
                            : new Color(0.14f, 0.27f, 0.40f, 0.94f);
                Color primaryInk = (selected || hovered) && !pressed ? ColNavy : ColCream;
                Color subInk = (selected || hovered) && !pressed ? ColMutedInk : ColCreamMuted;

                if (selected)
                {
                    FillRect(new Rect(pillRect.x - 2f, pillRect.y - 2f, pillRect.width + 4f, pillRect.height + 4f), ColGoldBright);
                }
                else if (nearby)
                {
                    FillRect(new Rect(pillRect.x - 1f, pillRect.y - 1f, pillRect.width + 2f, pillRect.height + 2f), ColGold);
                }

                FillRect(pillRect, bg);
                FillRect(new Rect(pillRect.x, pillRect.y, pillRect.width, 4f), accent);

                string eraHeader = ch.chapterNumber.ToString("D2", CultureInfo.InvariantCulture) + " | " + ch.period;
                DrawText(eraHeader, new Rect(pillRect.x + 6f, pillRect.y + 6f, pillRect.width - 12f, 17f), 11, subInk, TextAnchor.MiddleCenter);
                DrawText(ch.title, new Rect(pillRect.x + 4f, pillRect.y + 23f, pillRect.width - 8f, 21f), 12, primaryInk, TextAnchor.MiddleCenter);
            }
        }

        void DrawProximityPrompt()
        {
            HistoryChapterRecord nearby = m_Controller.NearbyChapter;
            if (nearby == null)
            {
                return;
            }

            string prompt = HistoryHallUiConfig.FormatSafe(
                m_Controller.Config.proximityPromptFormat,
                nearby.chapterNumber,
                nearby.title);

            bool hovered = ProximityPromptRect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && ProximityPromptRect.Contains(m_PressLocal);
            Rect card = ProximityPromptRect;
            if (pressed)
            {
                card.y += 1.5f;
            }

            FillRect(new Rect(card.x + 2f, card.y + 3f, card.width, card.height), ColShadow);
            FillRect(card, pressed ? ColCrimson : hovered ? ColParchmentAlt : ColCream);
            FillRect(new Rect(card.x, card.y, 6f, card.height), ColCrimson);
            FillRect(new Rect(card.x + 6f, card.y, card.width - 6f, 2f), ColGold);
            DrawText(
                prompt,
                new Rect(card.x + 14f, card.y, card.width - 22f, card.height),
                15,
                pressed ? ColCream : ColNavy,
                TextAnchor.MiddleCenter);
        }

        void DrawPlaqueScrimAndModal()
        {
            UniversityHistoryPack pack = m_Controller.ActivePack;
            HistoryChapterRecord chapter = m_Controller.SelectedChapter;
            HistoryHallUiConfig cfg = m_Controller.Config;
            if (pack == null || chapter == null)
            {
                return;
            }

            // Soft dimmed backdrop between top banner and bottom timeline strip.
            FillRect(new Rect(0f, 72f, VirtualWidth, 540f), ColScrim);

            // Parchment archival card with heritage crimson left spine and antique gold rules.
            FillRect(new Rect(PlaqueModalRect.x + 4f, PlaqueModalRect.y + 6f, PlaqueModalRect.width, PlaqueModalRect.height), ColShadow);
            FillRect(PlaqueModalRect, ColCream);
            FillRect(new Rect(PlaqueModalRect.x, PlaqueModalRect.y, 8f, PlaqueModalRect.height), ColCrimson);
            FillRect(new Rect(PlaqueModalRect.x + 8f, PlaqueModalRect.y, PlaqueModalRect.width - 8f, 3f), ColGold);
            FillRect(new Rect(PlaqueModalRect.x + 8f, PlaqueModalRect.yMax - 3f, PlaqueModalRect.width - 8f, 3f), ColGold);

            Color accent = ParseHexOrDefault(chapter.accentHex, ColCrimson);
            float contentLeft = PlaqueModalRect.x + 28f;
            float contentWidth = PlaqueModalRect.width - 52f;

            // Header row: chapter counter badge + period pill + heritage stats + top-right close button.
            string counterLabel = HistoryHallUiConfig.FormatSafe(
                cfg.chapterCounterFormat,
                chapter.chapterNumber,
                pack.chapters.Length);
            Rect counterRect = new Rect(contentLeft, PlaqueModalRect.y + 16f, 118f, 28f);
            FillRect(counterRect, accent);
            DrawText(counterLabel, counterRect, 13, ColCream, TextAnchor.MiddleCenter);

            Rect periodRect = new Rect(counterRect.xMax + 10f, PlaqueModalRect.y + 16f, 132f, 28f);
            FillRect(periodRect, ColNavy);
            DrawText(chapter.period, periodRect, 13, ColGoldBright, TextAnchor.MiddleCenter);

            DrawText(
                pack.heritageStats,
                new Rect(periodRect.xMax + 12f, PlaqueModalRect.y + 18f, 386f, 24f),
                11,
                ColMutedInk,
                TextAnchor.MiddleLeft);

            DrawCompactButton(PlaqueTopCloseRect, cfg.closePlaqueButton, ColCrimson, active: false);

            // Subtle header divider rule.
            FillRect(new Rect(contentLeft, PlaqueModalRect.y + 54f, contentWidth, 1f), ColRule);

            // Bold chapter title + milestone & location tags.
            DrawText(chapter.title, new Rect(contentLeft, PlaqueModalRect.y + 62f, contentWidth, 34f), 24, ColNavy, TextAnchor.MiddleLeft);

            float tagY = PlaqueModalRect.y + 102f;
            Rect milestoneRect = new Rect(contentLeft, tagY, 456f, 28f);
            FillRect(milestoneRect, ColParchmentAlt);
            FillRect(new Rect(milestoneRect.x, milestoneRect.y, 4f, milestoneRect.height), ColGold);
            DrawText(chapter.milestoneTag, new Rect(milestoneRect.x + 10f, milestoneRect.y, milestoneRect.width - 14f, milestoneRect.height), 13, ColNavy, TextAnchor.MiddleLeft);

            Rect locationRect = new Rect(milestoneRect.xMax + 12f, tagY, contentWidth - milestoneRect.width - 12f, 28f);
            FillRect(locationRect, ColParchmentAlt);
            FillRect(new Rect(locationRect.x, locationRect.y, 4f, locationRect.height), ColCrimson);
            DrawText(chapter.locationTag, new Rect(locationRect.x + 10f, locationRect.y, locationRect.width - 14f, locationRect.height), 13, ColCrimsonDeep, TextAnchor.MiddleLeft);

            // Highlighted one-line archival summary strip.
            Rect summaryRect = new Rect(contentLeft, PlaqueModalRect.y + 140f, contentWidth, 34f);
            FillRect(summaryRect, new Color(0.95f, 0.90f, 0.80f, 0.72f));
            FillRect(new Rect(summaryRect.x, summaryRect.y, 4f, summaryRect.height), accent);
            DrawWrappedText(chapter.summary, new Rect(summaryRect.x + 12f, summaryRect.y + 4f, summaryRect.width - 18f, summaryRect.height - 6f), 13, ColNavy, TextAnchor.MiddleLeft);

            // Wrapped commemorative chronicle body text.
            Rect bodyRect = new Rect(contentLeft, PlaqueModalRect.y + 184f, contentWidth, 108f);
            DrawWrappedText(chapter.body, bodyRect, 15, ColInk, TextAnchor.UpperLeft);

            // 3-Campus Lineage footer panel.
            float lineageTopY = PlaqueModalRect.y + 298f;
            FillRect(new Rect(contentLeft, lineageTopY, contentWidth, 1f), ColRule);
            DrawText(cfg.campusLineageTitle, new Rect(contentLeft, lineageTopY + 6f, 150f, 20f), 13, ColCrimson, TextAnchor.MiddleLeft);
            DrawText(cfg.inauguralHallNotice, new Rect(contentLeft + 156f, lineageTopY + 6f, contentWidth - 156f, 20f), 11, ColMutedInk, TextAnchor.MiddleRight);

            HistoryCampusLineage[] lineage = pack.campusLineage;
            if (lineage != null && lineage.Length > 0)
            {
                int cards = Mathf.Min(3, lineage.Length);
                const float cardGap = 10f;
                float cardW = (contentWidth - cardGap * (cards - 1)) / cards;
                float cardY = lineageTopY + 30f;
                const float cardH = 66f;

                for (int i = 0; i < cards; i++)
                {
                    HistoryCampusLineage entry = lineage[i];
                    Rect cRect = new Rect(contentLeft + i * (cardW + cardGap), cardY, cardW, cardH);
                    FillRect(cRect, ColParchmentAlt);
                    FillRect(new Rect(cRect.x, cRect.y, 4f, cRect.height), i == 1 ? ColCrimson : ColGold);
                    DrawText(entry.name, new Rect(cRect.x + 10f, cRect.y + 5f, cRect.width - 14f, 19f), 13, ColNavy, TextAnchor.MiddleLeft);
                    DrawText(entry.years, new Rect(cRect.x + 10f, cRect.y + 24f, cRect.width - 14f, 16f), 11, ColCrimsonDeep, TextAnchor.MiddleLeft);
                    DrawText(entry.addressTag, new Rect(cRect.x + 10f, cRect.y + 42f, cRect.width - 14f, 18f), 11, ColMutedInk, TextAnchor.MiddleLeft);
                }
            }

            // Public source attribution note.
            DrawText(cfg.sourceCreditNote, new Rect(contentLeft, PlaqueModalRect.y + 402f, contentWidth, 20f), 11, ColMutedInk, TextAnchor.MiddleLeft);

            // Bottom action buttons.
            DrawActionButton(PlaquePrevButtonRect, cfg.prevChapterButton, ColNavy, enabled: true);
            DrawActionButton(PlaqueVisitButtonRect, cfg.visitExhibitButton, ColGold, enabled: true);
            DrawActionButton(PlaqueNextButtonRect, cfg.nextChapterButton, ColNavy, enabled: true);
            DrawActionButton(PlaqueBottomCloseRect, cfg.closePlaqueButton, ColCrimson, enabled: true);
        }

        void DrawToast(float y)
        {
            string message = m_Controller.StatusToast;
            float fade = Mathf.Clamp01(m_Controller.ToastRemaining / 0.45f);
            float width = Mathf.Clamp(message.Length * 15f + 72f, 280f, 820f);
            Rect plate = new Rect((VirtualWidth - width) * 0.5f, y, width, 36f);

            Color bg = new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.94f * fade);
            Color stripe = m_Controller.LastToastIsError
                ? new Color(ColCrimson.r, ColCrimson.g, ColCrimson.b, fade)
                : new Color(ColGoldBright.r, ColGoldBright.g, ColGoldBright.b, fade);
            Color ink = new Color(ColCream.r, ColCream.g, ColCream.b, fade);

            FillRect(new Rect(plate.x + 2f, plate.y + 3f, plate.width, plate.height), new Color(0.07f, 0.10f, 0.16f, 0.30f * fade));
            FillRect(plate, bg);
            FillRect(new Rect(plate.x, plate.y, 6f, plate.height), stripe);
            DrawText(message, new Rect(plate.x + 12f, plate.y, plate.width - 20f, plate.height), 14, ink, TextAnchor.MiddleCenter);
        }

        void HandleFallbackGuiEvent(Event ev)
        {
            if (!ev.isMouse)
            {
                return;
            }

            Vector2 screenPos = new Vector2(ev.mousePosition.x, Screen.height - ev.mousePosition.y);
            m_CursorLocal = PaperViewport.Local(screenPos);
            m_Controller.NotifyPointerOverUi(ContainsActivePanel(m_CursorLocal));

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                m_PressLocal = m_CursorLocal;
                m_PointerHeld = true;
                if (ContainsActivePanel(m_CursorLocal))
                {
                    ev.Use();
                }
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0)
            {
                m_PointerHeld = false;
                if (DispatchReleaseClick())
                {
                    ev.Use();
                }
            }
        }

        bool DispatchReleaseClick()
        {
            if (HitButton(PhotoHintButtonRect))
            {
                OnRequestPhotoMode?.Invoke();
                return true;
            }

            if (HitButton(ExitButtonRect))
            {
                if (OnExitClicked != null)
                {
                    OnExitClicked.Invoke();
                }
                else
                {
                    m_Controller.ExitHall(out _);
                }

                return true;
            }

            if (HitButton(ReadPlaqueButtonRect))
            {
                m_Controller.TogglePlaque();
                return true;
            }

            UniversityHistoryPack pack = m_Controller.ActivePack;
            int chapterCount = pack != null && pack.chapters != null
                ? Mathf.Min(HistoryHallBuilder.MaxExhibits, pack.chapters.Length)
                : 0;
            for (int i = 0; i < chapterCount; i++)
            {
                if (HitButton(GetChapterPillRect(i)))
                {
                    m_Controller.SelectChapter(i, teleportNearExhibit: true);
                    m_Controller.OpenSelectedPlaque();
                    return true;
                }
            }

            if (m_Controller.IsPlaqueOpen)
            {
                if (HitButton(PlaqueTopCloseRect) || HitButton(PlaqueBottomCloseRect))
                {
                    m_Controller.ClosePlaque();
                    return true;
                }

                if (HitButton(PlaquePrevButtonRect))
                {
                    m_Controller.StepChapter(-1, teleportNearExhibit: true);
                    return true;
                }

                if (HitButton(PlaqueNextButtonRect))
                {
                    m_Controller.StepChapter(1, teleportNearExhibit: true);
                    return true;
                }

                if (HitButton(PlaqueVisitButtonRect))
                {
                    m_Controller.SelectChapter(m_Controller.SelectedChapterIndex, teleportNearExhibit: true);
                    m_Controller.ClosePlaque();
                    return true;
                }

                if (PlaqueModalRect.Contains(m_CursorLocal))
                {
                    return true;
                }
            }
            else if (m_Controller.NearbyExhibitIndex >= 0 && HitButton(ProximityPromptRect))
            {
                m_Controller.SelectChapter(m_Controller.NearbyExhibitIndex, teleportNearExhibit: false);
                m_Controller.OpenSelectedPlaque();
                return true;
            }

            return false;
        }

        static Rect GetChapterPillRect(int index)
        {
            return new Rect(
                ChapterPillStartX + index * (ChapterPillWidth + ChapterPillGap),
                ChapterPillY,
                ChapterPillWidth,
                ChapterPillHeight);
        }

        bool ContainsActivePanel(Vector2 localPos)
        {
            if (TopBannerRect.Contains(localPos) || TimelineBarRect.Contains(localPos))
            {
                return true;
            }

            if (m_Controller.IsPlaqueOpen && PlaqueModalRect.Contains(localPos))
            {
                return true;
            }

            if (!m_Controller.IsPlaqueOpen &&
                m_Controller.NearbyExhibitIndex >= 0 &&
                ProximityPromptRect.Contains(localPos))
            {
                return true;
            }

            return false;
        }

        bool HitButton(Rect rect)
        {
            return rect.Contains(m_CursorLocal) && rect.Contains(m_PressLocal);
        }

        void DrawActionButton(Rect rect, string label, Color accentStripe, bool enabled)
        {
            bool hovered = enabled && rect.Contains(m_CursorLocal);
            bool pressed = enabled && m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect card = rect;
            if (pressed)
            {
                card.y += 1.5f;
            }

            FillRect(new Rect(card.x + 2f, card.y + 2f, card.width, card.height), ColShadow);
            Color bg = !enabled
                ? new Color(0.84f, 0.80f, 0.72f, 0.55f)
                : pressed
                    ? ColCrimson
                    : hovered
                        ? ColNavy
                        : ColCream;
            Color ink = !enabled
                ? new Color(0.28f, 0.22f, 0.20f, 0.58f)
                : (pressed || hovered)
                    ? ColCream
                    : ColNavy;

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 5f, card.height), enabled ? accentStripe : ColRule);
            DrawText(label, new Rect(card.x + 7f, card.y, card.width - 9f, card.height), 14, ink, TextAnchor.MiddleCenter);
        }

        void DrawCompactButton(Rect rect, string label, Color accentStripe, bool active)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Color bg = pressed ? ColCrimson : active ? ColCrimsonDeep : hovered ? ColCream : ColParchmentAlt;
            Color ink = pressed || active ? ColCream : ColNavy;

            FillRect(rect, bg);
            FillRect(new Rect(rect.x, rect.y, 4f, rect.height), accentStripe);
            DrawText(label, new Rect(rect.x + 6f, rect.y, rect.width - 8f, rect.height), 12, ink, TextAnchor.MiddleCenter);
        }

        static Color ParseHexOrDefault(string hexRgb, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hexRgb))
            {
                return fallback;
            }

            string clean = hexRgb.Trim().TrimStart('#');
            return ColorUtility.TryParseHtmlString("#" + clean, out Color parsed) ? parsed : fallback;
        }

        void EnsureTextStyle()
        {
            if (m_TextStyle == null)
            {
                m_TextStyle = new GUIStyle(GUI.skin.label)
                {
                    font = Paper.font,
                    richText = false,
                    wordWrap = false,
                    padding = new RectOffset(),
                    margin = new RectOffset()
                };
            }
            else if (Paper.font != null && m_TextStyle.font != Paper.font)
            {
                m_TextStyle.font = Paper.font;
            }
        }

        static void FillRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            m_TextStyle.fontSize = fontSize;
            m_TextStyle.alignment = alignment;
            m_TextStyle.normal.textColor = color;
            GUI.Label(rect, text ?? string.Empty, m_TextStyle);
        }

        void DrawWrappedText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            bool priorWrap = m_TextStyle.wordWrap;
            m_TextStyle.wordWrap = true;
            try
            {
                DrawText(text, rect, fontSize, color, alignment);
            }
            finally
            {
                m_TextStyle.wordWrap = priorWrap;
            }
        }
    }
}
