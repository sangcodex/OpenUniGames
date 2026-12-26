// Module responsibility: Pure IMGUI renderer in 1280x720 virtual space for the 3D Campus Photo Mode
// HUD badge, live filter wash, corner stamp sticker preview, minimal L-shaped viewfinder brackets,
// compact bottom controls, real-person Co-Photo/Filter/Sticker drawer, local Photo Album drawer,
// live Polaroid postcard preview, shutter flash, and save toast.
// Adjacent modules: Reads state and dispatches actions through PhotoModeController; uses PaperViewport and Paper.font.

using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Pure IMGUI view for the 3D Campus Photo Mode in 1280x720 virtual coordinates, matching the Foldbook
    /// cream/navy/gold/crimson palette and <see cref="Paper.font"/>.
    /// Draws a compact HUD entry badge while inactive, and an unobtrusive viewfinder frame, bottom control
    /// bar, optional Co-Photo drawer, and live Polaroid postcard preview while active (hiding automatically
    /// during frame capture).
    /// </summary>
    /// <example>
    /// <code>
    /// using System.IO;
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    /// using UnityEngine.InputSystem;
    ///
    /// using var controller = new PhotoModeController(Path.Combine(Application.temporaryCachePath, "Photos"));
    /// var gui = new PhotoModeGui(controller);
    /// if (gui.CheckBadgeClicked(Mouse.current, PhotoModeGui.DefaultHudBadgeRect))
    /// {
    ///     controller.Enter(Camera.main, Vector3.zero);
    /// }
    /// // Inside MonoBehaviour.OnGUI():
    /// gui.DrawHudBadge(PhotoModeGui.DefaultHudBadgeRect);
    /// gui.DrawOnGui();
    /// </code>
    /// </example>
    public sealed class PhotoModeGui
    {
        public const float VirtualWidth = 1280f;
        public const float VirtualHeight = 720f;

        public static readonly Rect DefaultHudBadgeRect = new Rect(751f, 72f, 128f, 36f);

        static readonly Rect TopBannerRect = new Rect(52f, 24f, 424f, 34f);

        // The last two controls share space with Pose when a 3D actor is available.
        static readonly Rect BottomBarRect = new Rect(110f, 620f, 1060f, 78f);
        static readonly Rect ShutterButtonRect = new Rect(126f, 628f, 206f, 38f);
        static readonly Rect CoPhotoButtonRect = new Rect(342f, 628f, 198f, 38f);
        static readonly Rect AlbumButtonRect = new Rect(550f, 628f, 166f, 38f);
        static readonly Rect PoseButtonRect = new Rect(726f, 628f, 116f, 38f);
        Rect ResetButtonRect => m_Controller.CanPose ? new Rect(852f, 628f, 133f, 38f) : new Rect(726f, 628f, 196f, 38f);
        Rect ExitButtonRect => m_Controller.CanPose ? new Rect(995f, 628f, 159f, 38f) : new Rect(932f, 628f, 222f, 38f);
        static readonly Rect HintStripRect = new Rect(126f, 668f, 1028f, 24f);

        // Live bottom-left Foldbook editorial corner stamp sticker preview (cleanly above BottomBarRect)
        static readonly Rect LiveStickerBadgeRect = new Rect(52f, 492f, 116f, 110f);

        // Right-side Foldbook Real-Person Co-Photo, Filter & Sticker drawer (x=916, y=64, w=328, h=540)
        static readonly Rect CoPhotoPanelRect = new Rect(916f, 64f, 328f, 540f);
        static readonly Rect PanelTitleRect = new Rect(930f, 71f, 300f, 22f);
        static readonly Rect PanelPrivacyRect = new Rect(930f, 97f, 300f, 22f);
        static readonly Rect PanelModeStatusRect = new Rect(930f, 123f, 300f, 20f);
        static readonly Rect ModeOffButtonRect = new Rect(930f, 146f, 96f, 30f);
        static readonly Rect ModeStandeeButtonRect = new Rect(1032f, 146f, 96f, 30f);
        static readonly Rect ModePostcardButtonRect = new Rect(1134f, 146f, 96f, 30f);
        static readonly Rect WebcamButtonRect = new Rect(930f, 190f, 300f, 32f);
        static readonly Rect ImportSelfieButtonRect = new Rect(930f, 228f, 146f, 30f);
        static readonly Rect PastePathButtonRect = new Rect(1084f, 228f, 146f, 30f);
        static readonly Rect NextSelfieButtonRect = new Rect(930f, 264f, 146f, 30f);
        static readonly Rect MirrorButtonRect = new Rect(1084f, 264f, 146f, 30f);
        static readonly Rect MoveLeftButtonRect = new Rect(930f, 308f, 146f, 28f);
        static readonly Rect MoveRightButtonRect = new Rect(1084f, 308f, 146f, 28f);
        static readonly Rect ScaleDownButtonRect = new Rect(930f, 342f, 146f, 28f);
        static readonly Rect ScaleUpButtonRect = new Rect(1084f, 342f, 146f, 28f);
        static readonly Rect FilterSectionTitleRect = new Rect(930f, 383f, 300f, 18f);
        static readonly Rect FilterNoneButtonRect = new Rect(930f, 405f, 72f, 28f);
        static readonly Rect FilterWarmFilmButtonRect = new Rect(1006f, 405f, 72f, 28f);
        static readonly Rect FilterSakuraGlowButtonRect = new Rect(1082f, 405f, 72f, 28f);
        static readonly Rect FilterVintageButtonRect = new Rect(1158f, 405f, 72f, 28f);
        static readonly Rect StickerSectionTitleRect = new Rect(930f, 441f, 300f, 18f);
        static readonly Rect StickerNoneButtonRect = new Rect(930f, 463f, 72f, 28f);
        static readonly Rect StickerExamPassButtonRect = new Rect(1006f, 463f, 72f, 28f);
        static readonly Rect StickerNaiwaFamilyButtonRect = new Rect(1082f, 463f, 72f, 28f);
        static readonly Rect StickerClubMemoryButtonRect = new Rect(1158f, 463f, 72f, 28f);
        static readonly Rect FooterHintRect = new Rect(930f, 507f, 300f, 88f);

        // Left-side Local Campus Photo Album drawer (x=36, y=70, w=356, h=526)
        static readonly Rect AlbumPanelRect = new Rect(36f, 70f, 356f, 526f);
        static readonly Rect AlbumTitleRect = new Rect(52f, 78f, 226f, 26f);
        static readonly Rect AlbumCountRect = new Rect(280f, 78f, 96f, 26f);
        static readonly Rect AlbumMatRect = new Rect(52f, 118f, 324f, 294f);
        static readonly Rect AlbumPhotoRect = new Rect(64f, 130f, 300f, 236f);
        static readonly Rect AlbumFileNameRect = new Rect(64f, 372f, 300f, 32f);
        static readonly Rect AlbumPrevButtonRect = new Rect(52f, 424f, 156f, 36f);
        static readonly Rect AlbumNextButtonRect = new Rect(220f, 424f, 156f, 36f);
        static readonly Rect AlbumPinFrame1Rect = new Rect(52f, 484f, 102f, 38f);
        static readonly Rect AlbumPinFrame2Rect = new Rect(163f, 484f, 102f, 38f);
        static readonly Rect AlbumPinFrame3Rect = new Rect(274f, 484f, 102f, 38f);
        static readonly Rect AlbumFooterHintRect = new Rect(52f, 532f, 324f, 52f);

        // Live Foldbook Polaroid Postcard preview rects (auto-shifts away from open drawers)
        static readonly Rect PostcardPreviewRightRect = new Rect(924f, 68f, 314f, 302f);
        static readonly Rect PostcardPreviewLeftRect = new Rect(54f, 72f, 314f, 302f);
        static readonly Rect PostcardPreviewCenterRect = new Rect(497f, 72f, 286f, 276f);

        const float StandeeButtonOffsetStep = 0.22f;
        const float StandeeButtonScaleStep = 0.12f;

        const float CornerInsetX = 36f;
        const float CornerInsetY = 26f;
        const float CornerArmLength = 34f;
        const float CornerThickness = 3f;

        static readonly Color ColCream = new Color32(0xFF, 0xFB, 0xED, 0xFF);
        static readonly Color ColCreamSoft = new Color(1f, 0.98f, 0.93f, 0.84f);
        static readonly Color ColNavy = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color ColNavyGlass = new Color(0.09f, 0.20f, 0.32f, 0.88f);
        static readonly Color ColNavyDeep = new Color(0.06f, 0.14f, 0.23f, 0.94f);
        static readonly Color ColGold = new Color32(0xFF, 0xD2, 0x46, 0xFF);
        static readonly Color ColOchre = new Color32(0xBC, 0x89, 0x36, 0xFF);
        static readonly Color ColCrimson = new Color32(0xB5, 0x30, 0x23, 0xFF);
        static readonly Color ColNaiwaBelly = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
        static readonly Color ColNaiwaEye = new Color32(0x5F, 0xB8, 0x6B, 0xFF);
        static readonly Color ColAtelierTeal = new Color32(0x24, 0x67, 0x69, 0xFF);
        static readonly Color ColAtelierBrass = new Color32(0xE0, 0xAD, 0x45, 0xFF);
        static readonly Color ColPhotoWell = new Color32(0x1C, 0x2C, 0x3D, 0xFF);
        static readonly Color ColDivider = new Color(1f, 0.98f, 0.93f, 0.18f);
        static readonly Color ColShadow = new Color(0.09f, 0.14f, 0.22f, 0.32f);
        static readonly Color ColCornerShadow = new Color(0.09f, 0.20f, 0.32f, 0.48f);

        readonly PhotoModeController m_Controller;

        GUIStyle m_TextStyle;
        GUIStyle m_WrapTextStyle;
        Vector2 m_CursorLocal = Vector2.negativeInfinity;
        Vector2 m_PressLocal = Vector2.negativeInfinity;
        bool m_PointerHeld;
        int m_LastInputFrame = -1;
        int m_CachedDateDay = -1;
        string m_CachedDateStamp = string.Empty;

        public PhotoModeGui(PhotoModeController controller)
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
            if (m_Controller.IsActive)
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
            if (!m_Controller.IsActive || m_Controller.HideUiForCapture || mouse == null)
            {
                return false;
            }

            return IsPointerOverActiveUi(mouse.position.ReadValue());
        }

        public bool IsPointerOverActiveUi(Vector2 screenPosition)
        {
            if (!m_Controller.IsActive || m_Controller.HideUiForCapture)
            {
                return false;
            }

            Vector2 local = PaperViewport.Local(screenPosition);
            return BottomBarRect.Contains(local) ||
                   TopBannerRect.Contains(local) ||
                   (m_Controller.IsCoPhotoPanelOpen && CoPhotoPanelRect.Contains(local)) ||
                   (m_Controller.IsAlbumOpen && AlbumPanelRect.Contains(local));
        }

        /// <summary>
        /// Reads mouse clicks against the active bottom control bar and Co-Photo drawer buttons,
        /// dispatching actions to <see cref="PhotoModeController"/>. Returns true when pointer input
        /// was consumed by UI controls.
        /// </summary>
        public bool ProcessActiveButtons(Mouse mouse)
        {
            m_LastInputFrame = Time.frameCount;

            if (!m_Controller.IsActive || m_Controller.HideUiForCapture || mouse == null)
            {
                m_PointerHeld = false;
                return false;
            }

            m_CursorLocal = PaperViewport.Local(mouse.position.ReadValue());
            m_PointerHeld = mouse.leftButton.isPressed;
            bool leftPressed = mouse.leftButton.wasPressedThisFrame;
            bool leftReleased = mouse.leftButton.wasReleasedThisFrame;

            if (leftPressed)
            {
                m_PressLocal = m_CursorLocal;
            }

            if (leftReleased && TryDispatchReleasedButton())
            {
                return true;
            }

            if ((leftPressed || m_PointerHeld) && IsLocalPointOverPanelOrBar(m_CursorLocal))
            {
                return true;
            }

            return false;
        }

        public void DrawHudBadge()
        {
            DrawHudBadge(DefaultHudBadgeRect);
        }

        public void DrawHudBadge(Rect badgeRect)
        {
            if (m_Controller.IsActive || m_Controller.HideUiForCapture)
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
                EnsureTextStyles();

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
                Color stripe = pressed ? ColGold : ColCrimson;

                FillRect(card, bg);
                FillRect(new Rect(card.x, card.y, 6f, card.height), stripe);
                DrawText(
                    m_Controller.Labels.badgeLabel,
                    new Rect(card.x + 8f, card.y, card.width - 12f, card.height),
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
            if (m_Controller.HideUiForCapture)
            {
                return;
            }

            bool hasActiveOverlay = m_Controller.IsActive;
            bool hasFlash = m_Controller.ShutterFlashAlpha > 0.005f;
            bool hasToast = m_Controller.ToastRemaining > 0f && !string.IsNullOrEmpty(m_Controller.StatusToast);
            if (!hasActiveOverlay && !hasFlash && !hasToast)
            {
                return;
            }

            Event ev = Event.current;
            if (hasActiveOverlay && ev != null && m_LastInputFrame != Time.frameCount)
            {
                HandleFallbackGuiEvent(ev);
                if (!m_Controller.IsActive)
                {
                    hasActiveOverlay = false;
                }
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
                EnsureTextStyles();

                if (hasActiveOverlay)
                {
                    DrawLiveFilterWash();
                    DrawViewfinderCorners();
                    DrawTopTelemetryStrip();
                    DrawLiveStickerBadge();

                    if (m_Controller.CoPhotoMode == CoPhotoCompositionMode.PostcardPip &&
                        m_Controller.CoPhoto.HasPortrait)
                    {
                        Rect previewRect = ResolvePostcardPreviewRect();
                        DrawLivePostcardPreview(previewRect);
                    }

                    if (m_Controller.IsAlbumOpen)
                    {
                        DrawAlbumDrawer();
                    }

                    if (m_Controller.IsCoPhotoPanelOpen)
                    {
                        DrawCoPhotoDrawer();
                    }

                    DrawBottomControlBar();
                }

                if (hasToast)
                {
                    DrawToast(hasActiveOverlay ? 570f : 652f);
                }

                if (hasFlash)
                {
                    Rect fullCanvas = PaperViewport.Edges;
                    float alpha = Mathf.Clamp01(m_Controller.ShutterFlashAlpha) * 0.85f;
                    FillRect(fullCanvas, new Color(1f, 1f, 1f, alpha));
                }
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = priorColor;
            }
        }

        bool IsLocalPointOverPanelOrBar(Vector2 local)
        {
            return BottomBarRect.Contains(local) ||
                   (m_Controller.IsCoPhotoPanelOpen && CoPhotoPanelRect.Contains(local)) ||
                   (m_Controller.IsAlbumOpen && AlbumPanelRect.Contains(local));
        }

        Rect ResolvePostcardPreviewRect()
        {
            if (m_Controller.IsCoPhotoPanelOpen && m_Controller.IsAlbumOpen)
            {
                return PostcardPreviewCenterRect;
            }

            if (m_Controller.IsCoPhotoPanelOpen)
            {
                return PostcardPreviewLeftRect;
            }

            return PostcardPreviewRightRect;
        }

        bool TryDispatchReleasedButton()
        {
            if (HitButton(ShutterButtonRect))
            {
                m_Controller.RequestCapture();
                return true;
            }

            if (HitButton(CoPhotoButtonRect))
            {
                m_Controller.ToggleCoPhotoPanel();
                return true;
            }

            if (HitButton(AlbumButtonRect))
            {
                m_Controller.ToggleAlbum();
                return true;
            }

            if (m_Controller.CanPose && HitButton(PoseButtonRect))
            {
                m_Controller.NextPose();
                return true;
            }

            if (HitButton(ResetButtonRect))
            {
                m_Controller.ResetFraming();
                return true;
            }

            if (HitButton(ExitButtonRect))
            {
                m_Controller.Exit();
                return true;
            }

            if (m_Controller.IsAlbumOpen)
            {
                if (HitButton(AlbumPrevButtonRect))
                {
                    m_Controller.SelectAlbumPhoto(-1);
                    return true;
                }

                if (HitButton(AlbumNextButtonRect))
                {
                    m_Controller.SelectAlbumPhoto(1);
                    return true;
                }

                if (HitButton(AlbumPinFrame1Rect))
                {
                    m_Controller.PinSelectedAlbumPhotoToClubFrame(0);
                    return true;
                }

                if (HitButton(AlbumPinFrame2Rect))
                {
                    m_Controller.PinSelectedAlbumPhotoToClubFrame(1);
                    return true;
                }

                if (HitButton(AlbumPinFrame3Rect))
                {
                    m_Controller.PinSelectedAlbumPhotoToClubFrame(2);
                    return true;
                }
            }

            if (!m_Controller.IsCoPhotoPanelOpen)
            {
                return false;
            }

            if (HitButton(ModeOffButtonRect))
            {
                m_Controller.SetCoPhotoMode(CoPhotoCompositionMode.Off);
                return true;
            }

            if (HitButton(ModeStandeeButtonRect))
            {
                m_Controller.SetCoPhotoMode(CoPhotoCompositionMode.Standee3D);
                return true;
            }

            if (HitButton(ModePostcardButtonRect))
            {
                m_Controller.SetCoPhotoMode(CoPhotoCompositionMode.PostcardPip);
                return true;
            }

            if (HitButton(WebcamButtonRect))
            {
                m_Controller.ToggleWebcam();
                return true;
            }

            if (HitButton(ImportSelfieButtonRect))
            {
                m_Controller.LoadLocalSelfieFromDirectory();
                return true;
            }

            if (HitButton(PastePathButtonRect))
            {
                m_Controller.ImportLocalSelfiePath(GUIUtility.systemCopyBuffer);
                return true;
            }

            if (HitButton(NextSelfieButtonRect))
            {
                m_Controller.CycleLocalSelfie();
                return true;
            }

            if (HitButton(MirrorButtonRect))
            {
                m_Controller.ToggleSelfieMirror();
                return true;
            }

            if (HitButton(MoveLeftButtonRect))
            {
                m_Controller.AdjustStandeeOffset(-StandeeButtonOffsetStep);
                return true;
            }

            if (HitButton(MoveRightButtonRect))
            {
                m_Controller.AdjustStandeeOffset(StandeeButtonOffsetStep);
                return true;
            }

            if (HitButton(ScaleDownButtonRect))
            {
                m_Controller.AdjustStandeeScale(-StandeeButtonScaleStep);
                return true;
            }

            if (HitButton(ScaleUpButtonRect))
            {
                m_Controller.AdjustStandeeScale(StandeeButtonScaleStep);
                return true;
            }

            if (HitButton(FilterNoneButtonRect))
            {
                m_Controller.SetFilter(CoPhotoFilterKind.None);
                return true;
            }

            if (HitButton(FilterWarmFilmButtonRect))
            {
                m_Controller.SetFilter(CoPhotoFilterKind.WarmFilm);
                return true;
            }

            if (HitButton(FilterSakuraGlowButtonRect))
            {
                m_Controller.SetFilter(CoPhotoFilterKind.SakuraGlow);
                return true;
            }

            if (HitButton(FilterVintageButtonRect))
            {
                m_Controller.SetFilter(CoPhotoFilterKind.VintageFoldbook);
                return true;
            }

            if (HitButton(StickerNoneButtonRect))
            {
                m_Controller.SetSticker(CoPhotoStickerKind.None);
                return true;
            }

            if (HitButton(StickerExamPassButtonRect))
            {
                m_Controller.SetSticker(CoPhotoStickerKind.ExamPass);
                return true;
            }

            if (HitButton(StickerNaiwaFamilyButtonRect))
            {
                m_Controller.SetSticker(CoPhotoStickerKind.NaiwaFamily);
                return true;
            }

            if (HitButton(StickerClubMemoryButtonRect))
            {
                m_Controller.SetSticker(CoPhotoStickerKind.ClubMemory);
                return true;
            }

            return false;
        }

        void HandleFallbackGuiEvent(Event ev)
        {
            if (!ev.isMouse)
            {
                return;
            }

            Vector2 guiScreen = new Vector2(ev.mousePosition.x, Screen.height - ev.mousePosition.y);
            m_CursorLocal = PaperViewport.Local(guiScreen);

            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                m_PressLocal = m_CursorLocal;
                m_PointerHeld = true;
                if (IsLocalPointOverPanelOrBar(m_CursorLocal))
                {
                    ev.Use();
                }
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0)
            {
                m_PointerHeld = false;
                if (TryDispatchReleasedButton())
                {
                    ev.Use();
                }
            }
        }

        void DrawLiveFilterWash()
        {
            CoPhotoFilterKind filter = m_Controller.ActiveFilter;
            if (filter == CoPhotoFilterKind.None)
            {
                return;
            }

            Color washColor;
            switch (filter)
            {
                case CoPhotoFilterKind.WarmFilm:
                    washColor = new Color(1.0f, 0.84f, 0.52f, 0.10f);
                    break;
                case CoPhotoFilterKind.SakuraGlow:
                    washColor = new Color(1.0f, 0.72f, 0.84f, 0.11f);
                    break;
                case CoPhotoFilterKind.VintageFoldbook:
                    washColor = new Color(0.92f, 0.82f, 0.62f, 0.13f);
                    break;
                default:
                    return;
            }

            FillRect(PaperViewport.Edges, washColor);
        }

        void DrawLiveStickerBadge()
        {
            CoPhotoStickerKind sticker = m_Controller.ActiveSticker;
            if (sticker == CoPhotoStickerKind.None)
            {
                return;
            }

            Rect badge = LiveStickerBadgeRect;
            string label = m_Controller.Labels.GetStickerLabel(sticker);

            Texture2D previewTex = m_Controller.CoPhoto.GetStickerPreviewTexture(sticker, size: 128);
            Rect emblemRect = new Rect(badge.x + 12f, badge.y - 2f, 92f, 92f);
            if (previewTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(emblemRect, previewTex, ScaleMode.ScaleToFit, alphaBlend: true);
            }

            Rect labelRibbon = new Rect(badge.x + 4f, badge.yMax - 24f, badge.width - 8f, 22f);
            FillRect(new Rect(labelRibbon.x + 2f, labelRibbon.y + 2f, labelRibbon.width, labelRibbon.height), ColShadow);
            switch (sticker)
            {
                case CoPhotoStickerKind.ExamPass:
                    FillRect(labelRibbon, ColCream);
                    DrawRectBorder(labelRibbon, 1.5f, ColCrimson);
                    DrawText(label, labelRibbon, 12, ColCrimson, TextAnchor.MiddleCenter);
                    break;
                case CoPhotoStickerKind.NaiwaFamily:
                    FillRect(labelRibbon, ColNavy);
                    DrawRectBorder(labelRibbon, 1.5f, ColGold);
                    DrawText(label, labelRibbon, 12, ColGold, TextAnchor.MiddleCenter);
                    break;
                case CoPhotoStickerKind.ClubMemory:
                    FillRect(labelRibbon, ColAtelierTeal);
                    DrawRectBorder(labelRibbon, 1.5f, ColAtelierBrass);
                    DrawText(label, labelRibbon, 12, ColCream, TextAnchor.MiddleCenter);
                    break;
            }
        }

        void DrawAlbumDrawer()
        {
            PhotoModeLabels labels = m_Controller.Labels;
            int total = m_Controller.AlbumPhotoPaths.Count;
            int selected = m_Controller.SelectedAlbumIndex;

            FillRect(new Rect(AlbumPanelRect.x + 3f, AlbumPanelRect.y + 4f, AlbumPanelRect.width, AlbumPanelRect.height), ColShadow);
            FillRect(AlbumPanelRect, ColNavyGlass);
            FillRect(new Rect(AlbumPanelRect.x, AlbumPanelRect.y, AlbumPanelRect.width, 3f), ColGold);
            FillRect(new Rect(AlbumPanelRect.x, AlbumPanelRect.y + 3f, 5f, 34f), ColCrimson);

            DrawText(labels.albumDrawerTitle, AlbumTitleRect, 16, ColCream, TextAnchor.MiddleLeft);

            string countText = total > 0 && selected >= 0
                ? string.Format(CultureInfo.InvariantCulture, labels.albumCountFormat, selected + 1, total)
                : string.Format(CultureInfo.InvariantCulture, labels.albumCountFormat, 0, 0);
            DrawText(countText, AlbumCountRect, 13, ColGold, TextAnchor.MiddleRight);

            FillRect(new Rect(AlbumPanelRect.x + 14f, 109f, AlbumPanelRect.width - 28f, 1f), ColDivider);

            // Framed cream Foldbook photo mat
            FillRect(new Rect(AlbumMatRect.x + 3f, AlbumMatRect.y + 4f, AlbumMatRect.width, AlbumMatRect.height), ColShadow);
            FillRect(AlbumMatRect, ColCream);
            DrawRectBorder(AlbumMatRect, 1.5f, ColOchre);

            if (total > 0)
            {
                FillRect(AlbumPhotoRect, ColPhotoWell);
                DrawRectBorder(
                    new Rect(AlbumPhotoRect.x - 1f, AlbumPhotoRect.y - 1f, AlbumPhotoRect.width + 2f, AlbumPhotoRect.height + 2f),
                    1f,
                    ColOchre);

                Texture2D selectedTex = m_Controller.SelectedAlbumTexture;
                if (selectedTex != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(AlbumPhotoRect, selectedTex, ScaleMode.ScaleToFit, alphaBlend: true);
                }

                string fileCaption = TruncateDisplayName(m_Controller.SelectedAlbumFileName, 30);
                DrawText(fileCaption, AlbumFileNameRect, 12, ColNavy, TextAnchor.MiddleCenter);
            }
            else
            {
                FillRect(AlbumPhotoRect, new Color(0.95f, 0.92f, 0.85f, 1f));
                DrawRectBorder(AlbumPhotoRect, 1f, ColOchre);
                DrawWrappedText(
                    labels.albumEmptyHint,
                    new Rect(AlbumPhotoRect.x + 16f, AlbumPhotoRect.y + 16f, AlbumPhotoRect.width - 32f, AlbumPhotoRect.height - 32f),
                    13,
                    ColNavy,
                    TextAnchor.MiddleCenter);
            }

            // Prev / Next album navigation buttons
            DrawDrawerButton(AlbumPrevButtonRect, labels.albumPrevButton, fontSize: 14, isActive: false, isDanger: false);
            DrawDrawerButton(AlbumNextButtonRect, labels.albumNextButton, fontSize: 14, isActive: false, isDanger: false);

            FillRect(new Rect(AlbumPanelRect.x + 14f, 472f, AlbumPanelRect.width - 28f, 1f), ColDivider);

            // 3 one-click 3D Club Wall frame mounting buttons
            bool hasSelection = total > 0 && !string.IsNullOrEmpty(m_Controller.SelectedAlbumPath);
            bool hasClubWall = m_Controller.OnPinPhotoToClubFrame != null;
            DrawDrawerButton(AlbumPinFrame1Rect, labels.albumPinFrame1, fontSize: 13, isActive: hasSelection && hasClubWall, isDanger: false);
            DrawDrawerButton(AlbumPinFrame2Rect, labels.albumPinFrame2, fontSize: 13, isActive: hasSelection && hasClubWall, isDanger: false);
            DrawDrawerButton(AlbumPinFrame3Rect, labels.albumPinFrame3, fontSize: 13, isActive: hasSelection && hasClubWall, isDanger: false);

            string footerInfo = hasClubWall ? labels.coPhotoPrivacyNote : labels.albumNoClubWallToast;
            DrawWrappedText(footerInfo, AlbumFooterHintRect, 11, ColCreamSoft, TextAnchor.MiddleCenter);
        }

        void DrawViewfinderCorners()
        {
            float left = CornerInsetX;
            float right = VirtualWidth - CornerInsetX;
            float top = CornerInsetY;
            float bottom = VirtualHeight - CornerInsetY;

            // Top-left L bracket
            DrawCornerBracket(left, top, 1f, 1f);
            // Top-right L bracket
            DrawCornerBracket(right, top, -1f, 1f);
            // Bottom-left L bracket
            DrawCornerBracket(left, bottom, 1f, -1f);
            // Bottom-right L bracket
            DrawCornerBracket(right, bottom, -1f, -1f);
        }

        static void DrawCornerBracket(float x, float y, float dirX, float dirY)
        {
            Rect horiz = dirX > 0f
                ? new Rect(x, dirY > 0f ? y : y - CornerThickness, CornerArmLength, CornerThickness)
                : new Rect(x - CornerArmLength, dirY > 0f ? y : y - CornerThickness, CornerArmLength, CornerThickness);

            Rect vert = dirY > 0f
                ? new Rect(dirX > 0f ? x : x - CornerThickness, y, CornerThickness, CornerArmLength)
                : new Rect(dirX > 0f ? x : x - CornerThickness, y - CornerArmLength, CornerThickness, CornerArmLength);

            FillRect(new Rect(horiz.x + 1.5f, horiz.y + 1.5f, horiz.width, horiz.height), ColCornerShadow);
            FillRect(new Rect(vert.x + 1.5f, vert.y + 1.5f, vert.width, vert.height), ColCornerShadow);

            FillRect(horiz, ColCream);
            FillRect(vert, ColCream);

            Rect joint = new Rect(
                dirX > 0f ? x : x - CornerThickness,
                dirY > 0f ? y : y - CornerThickness,
                CornerThickness,
                CornerThickness);
            FillRect(joint, ColGold);
        }

        void DrawTopTelemetryStrip()
        {
            PhotoModeLabels labels = m_Controller.Labels;
            FillRect(new Rect(TopBannerRect.x + 2f, TopBannerRect.y + 3f, TopBannerRect.width, TopBannerRect.height), ColShadow);
            FillRect(TopBannerRect, ColNavyGlass);
            FillRect(new Rect(TopBannerRect.x, TopBannerRect.y, 5f, TopBannerRect.height), ColCrimson);
            FillRect(new Rect(TopBannerRect.x + 5f, TopBannerRect.y, 2f, TopBannerRect.height), ColGold);

            DrawText(
                labels.title,
                new Rect(TopBannerRect.x + 14f, TopBannerRect.y, 150f, TopBannerRect.height),
                15,
                ColCream,
                TextAnchor.MiddleLeft);

            string telemetry = string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1:F0}\u00B0/{2:F0}\u00B0  \u00B7  {3} {4:F1}m",
                labels.orbitLabel,
                m_Controller.OrbitYawDegrees,
                m_Controller.OrbitPitchDegrees,
                labels.zoomLabel,
                m_Controller.DistanceMeters);

            DrawText(
                telemetry,
                new Rect(TopBannerRect.x + 164f, TopBannerRect.y, TopBannerRect.width - 174f, TopBannerRect.height),
                13,
                ColGold,
                TextAnchor.MiddleRight);
        }

        void DrawCoPhotoDrawer()
        {
            PhotoModeLabels labels = m_Controller.Labels;
            PhotoCoPhotoService coPhoto = m_Controller.CoPhoto;

            FillRect(new Rect(CoPhotoPanelRect.x + 3f, CoPhotoPanelRect.y + 4f, CoPhotoPanelRect.width, CoPhotoPanelRect.height), ColShadow);
            FillRect(CoPhotoPanelRect, ColNavyGlass);
            FillRect(new Rect(CoPhotoPanelRect.x, CoPhotoPanelRect.y, CoPhotoPanelRect.width, 3f), ColGold);
            FillRect(new Rect(CoPhotoPanelRect.x, CoPhotoPanelRect.y + 3f, 5f, 34f), ColCrimson);

            DrawText(labels.coPhotoPanelTitle, PanelTitleRect, 16, ColCream, TextAnchor.MiddleLeft);

            // Privacy badge
            FillRect(PanelPrivacyRect, ColNavyDeep);
            FillRect(new Rect(PanelPrivacyRect.x, PanelPrivacyRect.y, 4f, PanelPrivacyRect.height), ColGold);
            DrawText(
                labels.coPhotoPrivacyNote,
                new Rect(PanelPrivacyRect.x + 10f, PanelPrivacyRect.y, PanelPrivacyRect.width - 14f, PanelPrivacyRect.height),
                11,
                ColGold,
                TextAnchor.MiddleLeft);

            // Current mode & active source readout
            string modeStatus = labels.GetCoPhotoModeLabel(m_Controller.CoPhotoMode);
            if (coPhoto.HasPortrait && !string.IsNullOrEmpty(coPhoto.SourceDisplayName))
            {
                string shortName = TruncateDisplayName(coPhoto.SourceDisplayName, 14);
                modeStatus = modeStatus + "  \u00B7  " + shortName;
            }

            DrawText(modeStatus, PanelModeStatusRect, 12, ColCream, TextAnchor.MiddleLeft);

            // Mode toggle row: Off / 3D Standee / Postcard
            DrawDrawerButton(
                ModeOffButtonRect,
                labels.GetCoPhotoTabLabel(CoPhotoCompositionMode.Off),
                fontSize: 13,
                isActive: m_Controller.CoPhotoMode == CoPhotoCompositionMode.Off,
                isDanger: false);
            DrawDrawerButton(
                ModeStandeeButtonRect,
                labels.GetCoPhotoTabLabel(CoPhotoCompositionMode.Standee3D),
                fontSize: 13,
                isActive: m_Controller.CoPhotoMode == CoPhotoCompositionMode.Standee3D,
                isDanger: false);
            DrawDrawerButton(
                ModePostcardButtonRect,
                labels.GetCoPhotoTabLabel(CoPhotoCompositionMode.PostcardPip),
                fontSize: 13,
                isActive: m_Controller.CoPhotoMode == CoPhotoCompositionMode.PostcardPip,
                isDanger: false);

            FillRect(new Rect(CoPhotoPanelRect.x + 14f, 183f, CoPhotoPanelRect.width - 28f, 1f), ColDivider);

            // Portrait source controls
            bool webcamOn = coPhoto.IsWebcamRunning;
            DrawDrawerButton(
                WebcamButtonRect,
                webcamOn ? labels.coPhotoWebcamStop : labels.coPhotoWebcamStart,
                fontSize: 13,
                isActive: webcamOn,
                isDanger: webcamOn);

            DrawDrawerButton(ImportSelfieButtonRect, labels.coPhotoImportSelfie, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(PastePathButtonRect, labels.coPhotoPastePath, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(NextSelfieButtonRect, labels.coPhotoNextSelfie, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(MirrorButtonRect, labels.coPhotoMirrorButton, fontSize: 12, isActive: coPhoto.MirrorSelfie, isDanger: false);

            FillRect(new Rect(CoPhotoPanelRect.x + 14f, 301f, CoPhotoPanelRect.width - 28f, 1f), ColDivider);

            // Standee placement & scale controls
            DrawDrawerButton(MoveLeftButtonRect, labels.coPhotoMoveLeft, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(MoveRightButtonRect, labels.coPhotoMoveRight, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(ScaleDownButtonRect, labels.coPhotoScaleDown, fontSize: 12, isActive: false, isDanger: false);
            DrawDrawerButton(ScaleUpButtonRect, labels.coPhotoScaleUp, fontSize: 12, isActive: false, isDanger: false);

            FillRect(new Rect(CoPhotoPanelRect.x + 14f, 377f, CoPhotoPanelRect.width - 28f, 1f), ColDivider);

            // Live color filter 4-pill selector
            DrawText(labels.filterSectionTitle, FilterSectionTitleRect, 12, ColGold, TextAnchor.MiddleLeft);
            CoPhotoFilterKind activeFilter = m_Controller.ActiveFilter;
            DrawDrawerButton(FilterNoneButtonRect, labels.GetFilterLabel(CoPhotoFilterKind.None), fontSize: 11, isActive: activeFilter == CoPhotoFilterKind.None, isDanger: false);
            DrawDrawerButton(FilterWarmFilmButtonRect, labels.GetFilterLabel(CoPhotoFilterKind.WarmFilm), fontSize: 11, isActive: activeFilter == CoPhotoFilterKind.WarmFilm, isDanger: false);
            DrawDrawerButton(FilterSakuraGlowButtonRect, labels.GetFilterLabel(CoPhotoFilterKind.SakuraGlow), fontSize: 11, isActive: activeFilter == CoPhotoFilterKind.SakuraGlow, isDanger: false);
            DrawDrawerButton(FilterVintageButtonRect, labels.GetFilterLabel(CoPhotoFilterKind.VintageFoldbook), fontSize: 11, isActive: activeFilter == CoPhotoFilterKind.VintageFoldbook, isDanger: false);

            // Corner stamp sticker 4-pill selector
            DrawText(labels.stickerSectionTitle, StickerSectionTitleRect, 12, ColGold, TextAnchor.MiddleLeft);
            CoPhotoStickerKind activeSticker = m_Controller.ActiveSticker;
            DrawDrawerButton(StickerNoneButtonRect, labels.GetStickerLabel(CoPhotoStickerKind.None), fontSize: 11, isActive: activeSticker == CoPhotoStickerKind.None, isDanger: false);
            DrawDrawerButton(StickerExamPassButtonRect, labels.GetStickerLabel(CoPhotoStickerKind.ExamPass), fontSize: 11, isActive: activeSticker == CoPhotoStickerKind.ExamPass, isDanger: false);
            DrawDrawerButton(StickerNaiwaFamilyButtonRect, labels.GetStickerLabel(CoPhotoStickerKind.NaiwaFamily), fontSize: 11, isActive: activeSticker == CoPhotoStickerKind.NaiwaFamily, isDanger: false);
            DrawDrawerButton(StickerClubMemoryButtonRect, labels.GetStickerLabel(CoPhotoStickerKind.ClubMemory), fontSize: 11, isActive: activeSticker == CoPhotoStickerKind.ClubMemory, isDanger: false);

            FillRect(new Rect(CoPhotoPanelRect.x + 14f, 500f, CoPhotoPanelRect.width - 28f, 1f), ColDivider);

            // Helper folder hint
            DrawWrappedText(labels.coPhotoSelfieFolderHint, FooterHintRect, 11, ColCreamSoft, TextAnchor.UpperLeft);
        }

        void DrawLivePostcardPreview(Rect cardRect)
        {
            PhotoCoPhotoService coPhoto = m_Controller.CoPhoto;
            Texture portrait = coPhoto.ActiveTexture;
            if (portrait == null)
            {
                return;
            }

            PhotoModeLabels labels = m_Controller.Labels;

            // Soft drop shadow
            FillRect(new Rect(cardRect.x + 5f, cardRect.y + 6f, cardRect.width, cardRect.height), ColShadow);

            // Warm cream Polaroid paper & warm ochre outer border
            FillRect(cardRect, ColCream);
            DrawRectBorder(cardRect, 1.5f, ColOchre);

            // Portrait window inside the Polaroid card
            float padSide = Mathf.Round(cardRect.width * 0.065f);
            float padTop = Mathf.Round(cardRect.height * 0.068f);
            float padBottom = Mathf.Round(cardRect.height * 0.22f);
            Rect photoRect = new Rect(
                cardRect.x + padSide,
                cardRect.y + padTop,
                cardRect.width - padSide * 2f,
                cardRect.height - padTop - padBottom);

            DrawRectBorder(new Rect(photoRect.x - 1f, photoRect.y - 1f, photoRect.width + 2f, photoRect.height + 2f), 1f, ColOchre);

            bool vertMirror = portrait is WebCamTexture wc && wc.videoVerticallyMirrored;
            PhotoCoPhotoService.ComputePortraitUvBounds(
                portrait.width,
                portrait.height,
                photoRect.width / Mathf.Max(1f, photoRect.height),
                coPhoto.MirrorSelfie,
                vertMirror,
                out float uLeft,
                out float uRight,
                out float vBottom,
                out float vTop);

            Rect uvRect = new Rect(uLeft, vBottom, uRight - uLeft, vTop - vBottom);
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(photoRect, portrait, uvRect, alphaBlend: true);

            // Top crimson & gold washi tape strip
            float tapeW = Mathf.Round(cardRect.width * 0.34f);
            float tapeH = Mathf.Round(cardRect.height * 0.062f);
            Rect tapeRect = new Rect(
                cardRect.x + (cardRect.width - tapeW) * 0.5f,
                cardRect.y - tapeH * 0.35f,
                tapeW,
                tapeH);
            FillRect(tapeRect, new Color(ColCrimson.r, ColCrimson.g, ColCrimson.b, 0.90f));
            FillRect(
                new Rect(tapeRect.x, tapeRect.y + tapeRect.height * 0.42f, tapeRect.width, Mathf.Max(2f, tapeRect.height * 0.18f)),
                new Color(ColGold.r, ColGold.g, ColGold.b, 0.88f));

            // Polaroid chin: Chinese caption, date stamp, and crimson seal square
            float chinTop = photoRect.yMax + 6f;
            float chinHeight = cardRect.yMax - chinTop - 6f;
            float sealSize = Mathf.Clamp(chinHeight * 0.38f, 12f, 18f);
            Rect captionRect = new Rect(photoRect.x, chinTop, photoRect.width - sealSize - 8f, chinHeight * 0.54f);
            Rect dateRect = new Rect(photoRect.x, chinTop + chinHeight * 0.50f, photoRect.width - sealSize - 8f, chinHeight * 0.46f);

            DrawText(labels.coPhotoPostcardCaption, captionRect, 13, ColNavy, TextAnchor.MiddleLeft);
            DrawText(GetFormattedPostcardDate(labels.coPhotoPostcardDatePrefix), dateRect, 11, ColOchre, TextAnchor.MiddleLeft);

            Rect sealRect = new Rect(
                photoRect.xMax - sealSize,
                chinTop + (chinHeight - sealSize) * 0.5f,
                sealSize,
                sealSize);
            FillRect(sealRect, ColCrimson);
            float inner = sealSize * 0.34f;
            FillRect(
                new Rect(sealRect.x + (sealSize - inner) * 0.5f, sealRect.y + (sealSize - inner) * 0.5f, inner, inner),
                ColGold);
        }

        void DrawBottomControlBar()
        {
            PhotoModeLabels labels = m_Controller.Labels;

            FillRect(new Rect(BottomBarRect.x + 3f, BottomBarRect.y + 4f, BottomBarRect.width, BottomBarRect.height), ColShadow);
            FillRect(BottomBarRect, ColNavyGlass);
            FillRect(new Rect(BottomBarRect.x, BottomBarRect.y, BottomBarRect.width, 3f), ColGold);

            bool coPhotoHighlighted = m_Controller.IsCoPhotoPanelOpen ||
                                      m_Controller.CoPhotoMode != CoPhotoCompositionMode.Off ||
                                      m_Controller.ActiveFilter != CoPhotoFilterKind.None ||
                                      m_Controller.ActiveSticker != CoPhotoStickerKind.None;
            DrawControlButton(ShutterButtonRect, labels.shutterButton, primaryAccent: true, activeHighlight: false);
            DrawControlButton(CoPhotoButtonRect, labels.coPhotoToggleButton, primaryAccent: false, activeHighlight: coPhotoHighlighted);
            DrawControlButton(AlbumButtonRect, labels.albumToggleButton, primaryAccent: false, activeHighlight: m_Controller.IsAlbumOpen);
            if (m_Controller.CanPose)
                DrawControlButton(PoseButtonRect, labels.poseButton, primaryAccent: false, activeHighlight: m_Controller.ActorPose != 0);
            DrawControlButton(ResetButtonRect, labels.resetButton, primaryAccent: false, activeHighlight: false);
            DrawControlButton(ExitButtonRect, labels.exitButton, primaryAccent: false, activeHighlight: false);

            string hints = m_Controller.CanPose && !string.IsNullOrEmpty(labels.poseControls) ? labels.poseControls : labels.hintControls;
            DrawText(hints, HintStripRect, 13, ColCream, TextAnchor.MiddleCenter);
        }

        void DrawControlButton(Rect rect, string label, bool primaryAccent, bool activeHighlight)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect card = rect;
            if (pressed)
            {
                card.y += 1.5f;
            }

            FillRect(new Rect(card.x + 2f, card.y + 2f, card.width, card.height), ColShadow);

            Color bg;
            Color ink;
            Color edge;
            if (primaryAccent)
            {
                bg = pressed ? ColCrimson : hovered ? ColGold : ColCream;
                ink = pressed ? ColCream : ColNavy;
                edge = ColCrimson;
            }
            else if (activeHighlight)
            {
                bg = pressed ? ColCrimson : hovered ? ColCream : ColGold;
                ink = pressed ? ColCream : ColNavy;
                edge = ColCrimson;
            }
            else
            {
                bg = pressed ? ColCrimson : hovered ? ColNavy : ColCream;
                ink = pressed || hovered ? ColCream : ColNavy;
                edge = ColOchre;
            }

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 5f, card.height), edge);
            DrawText(label, new Rect(card.x + 8f, card.y, card.width - 12f, card.height), 15, ink, TextAnchor.MiddleCenter);
        }

        void DrawDrawerButton(Rect rect, string label, int fontSize, bool isActive, bool isDanger)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect card = rect;
            if (pressed)
            {
                card.y += 1f;
            }

            FillRect(new Rect(card.x + 1.5f, card.y + 2f, card.width, card.height), ColShadow);

            Color bg;
            Color ink;
            Color edge;
            if (isDanger)
            {
                bg = pressed ? ColNavy : hovered ? ColGold : ColCrimson;
                ink = hovered && !pressed ? ColNavy : ColCream;
                edge = ColGold;
            }
            else if (isActive)
            {
                bg = pressed ? ColCrimson : hovered ? ColCream : ColGold;
                ink = pressed ? ColCream : ColNavy;
                edge = ColCrimson;
            }
            else
            {
                bg = pressed ? ColCrimson : hovered ? ColNavy : ColCream;
                ink = pressed || hovered ? ColCream : ColNavy;
                edge = ColOchre;
            }

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 4f, card.height), edge);
            DrawText(label, new Rect(card.x + 6f, card.y, card.width - 10f, card.height), fontSize, ink, TextAnchor.MiddleCenter);
        }

        void DrawToast(float y)
        {
            string message = m_Controller.StatusToast;
            float fade = Mathf.Clamp01(m_Controller.ToastRemaining / 0.45f);
            float width = Mathf.Clamp(message.Length * 16f + 64f, 260f, 860f);
            Rect plate = new Rect((VirtualWidth - width) * 0.5f, y, width, 38f);

            Color bg = new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.92f * fade);
            Color accent = m_Controller.LastToastIsError
                ? new Color(ColCrimson.r, ColCrimson.g, ColCrimson.b, fade)
                : new Color(ColGold.r, ColGold.g, ColGold.b, fade);
            Color ink = new Color(ColCream.r, ColCream.g, ColCream.b, fade);

            FillRect(new Rect(plate.x + 2f, plate.y + 3f, plate.width, plate.height), new Color(0.09f, 0.14f, 0.22f, 0.28f * fade));
            FillRect(plate, bg);
            FillRect(new Rect(plate.x, plate.y, 6f, plate.height), accent);
            DrawText(message, new Rect(plate.x + 12f, plate.y, plate.width - 20f, plate.height), 15, ink, TextAnchor.MiddleCenter);
        }

        string GetFormattedPostcardDate(string prefix)
        {
            DateTime now = DateTime.Now;
            if (now.DayOfYear != m_CachedDateDay || string.IsNullOrEmpty(m_CachedDateStamp))
            {
                m_CachedDateDay = now.DayOfYear;
                m_CachedDateStamp = (prefix ?? string.Empty) + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            return m_CachedDateStamp;
        }

        static string TruncateDisplayName(string value, int maxChars)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxChars)
            {
                return value ?? string.Empty;
            }

            return value.Substring(0, Math.Max(1, maxChars - 1)) + "\u2026";
        }

        bool HitButton(Rect rect)
        {
            return rect.Contains(m_CursorLocal) && rect.Contains(m_PressLocal);
        }

        void EnsureTextStyles()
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

            if (m_WrapTextStyle == null)
            {
                m_WrapTextStyle = new GUIStyle(GUI.skin.label)
                {
                    font = Paper.font,
                    richText = false,
                    wordWrap = true,
                    padding = new RectOffset(),
                    margin = new RectOffset()
                };
            }
            else if (Paper.font != null && m_WrapTextStyle.font != Paper.font)
            {
                m_WrapTextStyle.font = Paper.font;
            }
        }

        static void FillRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void DrawRectBorder(Rect rect, float thickness, Color color)
        {
            FillRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            FillRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            FillRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            FillRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        void DrawText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            m_TextStyle.fontSize = fontSize;
            m_TextStyle.alignment = alignment;
            m_TextStyle.normal.textColor = color;
            GUI.Label(rect, text, m_TextStyle);
        }

        void DrawWrappedText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            m_WrapTextStyle.fontSize = fontSize;
            m_WrapTextStyle.alignment = alignment;
            m_WrapTextStyle.normal.textColor = color;
            GUI.Label(rect, text, m_WrapTextStyle);
        }
    }
}
