// Module responsibility: Render-only IMGUI view in 1280x720 virtual space for the 3D Club Studio HUD entry badge,
// top theme/navigation header bar, collapsible 3D furniture palette drawer, selected-item quick bar, and status toast.
// Adjacent modules: Reads state and forwards user actions exclusively to ClubStudioController; uses PaperViewport and Paper.font.

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Pure IMGUI renderer in 1280x720 virtual coordinates for the 3D Club Studio / Vinyl Atelier.
    /// Draws a HUD entry badge next to Photo Mode while on campus, and renders the studio header bar,
    /// collapsible furniture catalog drawer, and selected-item quick decorator controls while inside.
    /// <example>
    /// <code>
    /// using System.IO;
    /// using OpenCampus.ClubStudio;
    /// using OpenCampus.DIY;
    /// using UnityEngine;
    /// using UnityEngine.InputSystem;
    ///
    /// using var loader = new DiyGlbLoader();
    /// using var studio = new ClubStudioController(Path.Combine(Application.temporaryCachePath, "Studio"), loader);
    /// var gui = new ClubStudioGui(studio);
    /// if (gui.CheckBadgeClicked(Mouse.current, ClubStudioGui.DefaultHudBadgeRect))
    /// {
    ///     studio.EnterStudio(Vector3.zero, Camera.main);
    /// }
    /// // Inside MonoBehaviour.OnGUI():
    /// gui.DrawHudBadge(ClubStudioGui.DefaultHudBadgeRect);
    /// gui.DrawOnGui();
    /// </code>
    /// </example>
    /// </summary>
    public sealed class ClubStudioGui
    {
        public const float VirtualWidth = 1280f;
        public const float VirtualHeight = 720f;

        public static readonly Rect DefaultHudBadgeRect = new Rect(887f, 72f, 136f, 36f);

        static readonly Rect HeaderBarRect = new Rect(28f, 18f, 1224f, 52f);
        static readonly Rect ThemeNaiwaRect = new Rect(464f, 26f, 138f, 36f);
        static readonly Rect ThemeLoungeRect = new Rect(610f, 26f, 124f, 36f);
        static readonly Rect ThemeEmptyRect = new Rect(742f, 26f, 108f, 36f);
        static readonly Rect VisitToggleRect = new Rect(858f, 26f, 132f, 36f);
        static readonly Rect ExitStudioRect = new Rect(998f, 26f, 240f, 36f);

        static readonly Rect VisitPanelRect = new Rect(916f, 78f, 336f, 512f);
        static readonly Rect VisitHostToggleRect = new Rect(930f, 224f, 150f, 36f);
        static readonly Rect VisitCopyEndpointRect = new Rect(1088f, 224f, 150f, 36f);
        static readonly Rect VisitPasteEndpointRect = new Rect(930f, 354f, 140f, 36f);
        static readonly Rect VisitGuestConnectRect = new Rect(1078f, 354f, 160f, 36f);

        static readonly Rect DrawerToggleRect = new Rect(28f, 78f, 214f, 34f);
        static readonly Rect PhotoWallStripRect = new Rect(250f, 78f, 314f, 34f);
        static readonly Rect DrawerPanelRect = new Rect(28f, 118f, 336f, 492f);
        static readonly Rect DrawerPageUpRect = new Rect(236f, 125f, 56f, 26f);
        static readonly Rect DrawerPageDownRect = new Rect(296f, 125f, 56f, 26f);
        static readonly Rect DrawerViewportRect = new Rect(38f, 158f, 316f, 442f);

        static readonly Rect BottomBarRect = new Rect(180f, 622f, 920f, 80f);
        static readonly Rect SelectNextRect = new Rect(194f, 656f, 112f, 34f);
        static readonly Rect NudgeLeftRect = new Rect(314f, 656f, 82f, 34f);
        static readonly Rect NudgeRightRect = new Rect(402f, 656f, 82f, 34f);
        static readonly Rect NudgeForwardRect = new Rect(490f, 656f, 82f, 34f);
        static readonly Rect NudgeBackRect = new Rect(578f, 656f, 82f, 34f);
        static readonly Rect RotateRect = new Rect(668f, 656f, 132f, 34f);
        static readonly Rect ScaleRect = new Rect(808f, 656f, 116f, 34f);
        static readonly Rect RemoveRect = new Rect(932f, 656f, 154f, 34f);

        const float CatalogRowHeight = 56f;
        const float CatalogRowGap = 6f;
        const float CatalogRowStride = CatalogRowHeight + CatalogRowGap;
        const float DrawerWheelStepPixels = 52f;
        const float DrawerPageStepPixels = 248f;
        const float QuickChatFadeWindowSeconds = 0.55f;
        const int MaxVisibleQuickChatPills = 6;

        static readonly Color ColCream = new Color32(0xFF, 0xFB, 0xED, 0xFF);
        static readonly Color ColCardBg = new Color32(0xFC, 0xF3, 0xDF, 0xFF);
        static readonly Color ColCardHover = new Color32(0xFF, 0xF8, 0xE8, 0xFF);
        static readonly Color ColNavy = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color ColNavyGlass = new Color(0.09f, 0.20f, 0.32f, 0.90f);
        static readonly Color ColDrawerGlass = new Color(0.98f, 0.95f, 0.87f, 0.95f);
        static readonly Color ColInk = new Color32(0x39, 0x25, 0x36, 0xFF);
        static readonly Color ColMutedInk = new Color32(0x6D, 0x56, 0x45, 0xFF);
        static readonly Color ColTeal = new Color32(0x24, 0x67, 0x69, 0xFF);
        static readonly Color ColGold = new Color32(0xFF, 0xD2, 0x46, 0xFF);
        static readonly Color ColOchre = new Color32(0xBC, 0x89, 0x36, 0xFF);
        static readonly Color ColCrimson = new Color32(0xB5, 0x30, 0x23, 0xFF);
        static readonly Color ColRule = new Color32(0xE4, 0xD1, 0xB3, 0xFF);
        static readonly Color ColShadow = new Color(0.09f, 0.14f, 0.22f, 0.32f);

        readonly ClubStudioController m_Controller;

        GUIStyle m_TextStyle;
        Vector2 m_CursorLocal = Vector2.negativeInfinity;
        Vector2 m_PressLocal = Vector2.negativeInfinity;
        bool m_PointerHeld;
        int m_LastInputFrame = -1;

        public Action OnExitClicked { get; set; }
        public Func<ClubVisitAvatarState> LocalAvatarProvider { get; set; }

        public ClubStudioGui(ClubStudioController controller)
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
            if (m_Controller.IsInside && keys != null && keys.tabKey.wasPressedThisFrame)
            {
                m_Controller.ToggleDrawer();
            }

            return ProcessActiveButtons(mouse);
        }

        public bool ProcessActiveButtons(Mouse mouse)
        {
            m_LastInputFrame = Time.frameCount;

            if (!m_Controller.IsInside || mouse == null)
            {
                m_PointerHeld = false;
                m_Controller.NotifyPointerOverUi(false);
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

            if (m_Controller.IsDrawerOpen && DrawerPanelRect.Contains(m_CursorLocal))
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) >= 100f)
                {
                    scroll /= 120f;
                }

                if (Mathf.Abs(scroll) > 0.001f)
                {
                    m_Controller.ScrollDrawer(
                        -Mathf.Clamp(scroll, -6f, 6f) * DrawerWheelStepPixels,
                        DrawerViewportRect.height,
                        CatalogRowStride);
                    return true;
                }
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
                Color stripe = pressed ? ColGold : ColTeal;

                FillRect(card, bg);
                FillRect(new Rect(card.x, card.y, 6f, card.height), stripe);
                DrawText(
                    m_Controller.Labels.hudBadgeLabel,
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
            DrawOnGui(Camera.main);
        }

        public void DrawOnGui(Camera activeCamera)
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
                    DrawChatBubblesOverlay(activeCamera ?? Camera.main);
                    DrawHeaderBar();
                    DrawDrawerToggleAndPalette();
                    DrawPhotoWallStrip();
                    DrawVisitDrawer();
                    DrawBottomDecoratorBar();
                }

                if (hasToast)
                {
                    DrawToast(inside ? 574f : 652f);
                }
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = priorColor;
            }
        }

        /// <summary>
        /// Projects and renders live comic speech bubbles above local and remote avatars in 1280x720 virtual space.
        /// Invoked both in normal Club Studio HUD and inside Photo Mode (even when HUD chrome is hidden for capture)
        /// so quick-chat bubbles appear naturally in 3D snapshots and Co-Photo captures.
        /// </summary>
        public void DrawChatBubblesOverlay(Camera activeCamera)
        {
            if (!m_Controller.IsInside || activeCamera == null)
            {
                return;
            }

            IReadOnlyList<ActiveClubBubble> bubbles = m_Controller.ActiveChatBubbles;
            if (bubbles == null || bubbles.Count == 0)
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

                for (int i = 0; i < bubbles.Count; i++)
                {
                    ActiveClubBubble bubble = bubbles[i];
                    if (bubble == null || bubble.RemainingSeconds <= 0f || string.IsNullOrWhiteSpace(bubble.Text))
                    {
                        continue;
                    }

                    Vector3 screenPos = activeCamera.WorldToScreenPoint(bubble.WorldAnchor);
                    if (screenPos.z <= 0.1f || !float.IsFinite(screenPos.x) || !float.IsFinite(screenPos.y))
                    {
                        continue;
                    }

                    Vector2 localAnchor = PaperViewport.Local(new Vector2(screenPos.x, screenPos.y));
                    if (!float.IsFinite(localAnchor.x) || !float.IsFinite(localAnchor.y))
                    {
                        continue;
                    }

                    float alpha = bubble.RemainingSeconds < QuickChatFadeWindowSeconds
                        ? Mathf.Clamp01(bubble.RemainingSeconds / QuickChatFadeWindowSeconds)
                        : 1f;
                    if (alpha <= 0.01f)
                    {
                        continue;
                    }

                    bool hasSpeaker = !string.IsNullOrWhiteSpace(bubble.DisplayName);
                    m_TextStyle.fontSize = 15;
                    Vector2 textSize = m_TextStyle.CalcSize(new GUIContent(bubble.Text));
                    float measuredTextWidth = textSize.x > 8f ? textSize.x : bubble.Text.Length * 16f;
                    float measuredSpeakerWidth = 0f;
                    if (hasSpeaker)
                    {
                        m_TextStyle.fontSize = 11;
                        Vector2 speakerSize = m_TextStyle.CalcSize(new GUIContent(bubble.DisplayName));
                        measuredSpeakerWidth = speakerSize.x > 6f ? speakerSize.x : bubble.DisplayName.Length * 11f;
                    }

                    float bubbleWidth = Mathf.Clamp(Mathf.Max(measuredTextWidth, measuredSpeakerWidth) + 32f, 116f, 348f);
                    float bubbleHeight = hasSpeaker ? 48f : 36f;

                    float bx = Mathf.Clamp(localAnchor.x - bubbleWidth * 0.5f, 24f, 1256f - bubbleWidth);
                    float by = Mathf.Clamp(localAnchor.y - bubbleHeight - 10f, 120f, 608f - bubbleHeight);
                    Rect card = new Rect(bx, by, bubbleWidth, bubbleHeight);

                    Color shadowColor = new Color(ColShadow.r, ColShadow.g, ColShadow.b, ColShadow.a * alpha);
                    Color creamColor = new Color(ColCream.r, ColCream.g, ColCream.b, 0.96f * alpha);
                    Color stripeBase = bubble.IsLocalPlayer ? ColCrimson : ColTeal;
                    Color stripeColor = new Color(stripeBase.r, stripeBase.g, stripeBase.b, alpha);
                    Color goldColor = new Color(ColGold.r, ColGold.g, ColGold.b, alpha);
                    Color ruleColor = new Color(ColRule.r, ColRule.g, ColRule.b, 0.90f * alpha);
                    Color navyColor = new Color(ColNavy.r, ColNavy.g, ColNavy.b, alpha);
                    Color speakerColor = new Color(ColMutedInk.r, ColMutedInk.g, ColMutedInk.b, 0.92f * alpha);

                    // Soft drop shadow
                    FillRect(new Rect(card.x + 2f, card.y + 3f, card.width, card.height), shadowColor);

                    // Downward comic pointer stem
                    float stemCenterX = Mathf.Clamp(localAnchor.x, card.x + 16f, card.xMax - 16f);
                    FillRect(new Rect(stemCenterX - 5f + 2f, card.yMax + 2f, 10f, 4f), shadowColor);
                    FillRect(new Rect(stemCenterX - 3f + 2f, card.yMax + 5f, 6f, 4f), shadowColor);
                    FillRect(new Rect(stemCenterX - 6f, card.yMax - 1f, 12f, 5f), creamColor);
                    FillRect(new Rect(stemCenterX - 3f, card.yMax + 4f, 6f, 4f), creamColor);
                    FillRect(new Rect(stemCenterX - 3f, card.yMax + 7f, 6f, 1f), ruleColor);

                    // Cream card body, left crimson/teal accent stripe, gold top hairline, subtle bottom rule
                    FillRect(card, creamColor);
                    FillRect(new Rect(card.x, card.y, 5f, card.height), stripeColor);
                    FillRect(new Rect(card.x + 5f, card.y, card.width - 5f, 2f), goldColor);
                    FillRect(new Rect(card.x + 5f, card.yMax - 1f, card.width - 5f, 1f), ruleColor);

                    if (hasSpeaker)
                    {
                        DrawText(
                            bubble.DisplayName,
                            new Rect(card.x + 12f, card.y + 4f, card.width - 20f, 15f),
                            11,
                            speakerColor,
                            TextAnchor.MiddleCenter);
                        DrawText(
                            bubble.Text,
                            new Rect(card.x + 12f, card.y + 19f, card.width - 20f, 24f),
                            15,
                            navyColor,
                            TextAnchor.MiddleCenter);
                    }
                    else
                    {
                        DrawText(
                            bubble.Text,
                            new Rect(card.x + 12f, card.y + 2f, card.width - 20f, card.height - 4f),
                            15,
                            navyColor,
                            TextAnchor.MiddleCenter);
                    }
                }
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = priorColor;
            }
        }

        void HandleFallbackGuiEvent(Event ev)
        {
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Tab)
            {
                m_Controller.ToggleDrawer();
                ev.Use();
                return;
            }

            if (ev.type == EventType.ScrollWheel)
            {
                Vector2 guiScreen = new Vector2(ev.mousePosition.x, Screen.height - ev.mousePosition.y);
                m_CursorLocal = PaperViewport.Local(guiScreen);
                if (m_Controller.IsDrawerOpen && DrawerPanelRect.Contains(m_CursorLocal))
                {
                    m_Controller.ScrollDrawer(ev.delta.y * 24f, DrawerViewportRect.height, CatalogRowStride);
                    ev.Use();
                }

                return;
            }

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
            if (HitButton(ThemeNaiwaRect))
            {
                _ = m_Controller.ApplyThemePresetAsync(ClubStudioConfig.ThemeNaiwaGallery);
                return true;
            }

            if (HitButton(ThemeLoungeRect))
            {
                _ = m_Controller.ApplyThemePresetAsync(ClubStudioConfig.ThemeCozyLounge);
                return true;
            }

            if (HitButton(ThemeEmptyRect))
            {
                _ = m_Controller.ApplyThemePresetAsync(ClubStudioConfig.ThemeEmpty);
                return true;
            }

            if (HitButton(VisitToggleRect))
            {
                m_Controller.IsVisitDrawerOpen = !m_Controller.IsVisitDrawerOpen;
                return true;
            }

            if (HitButton(ExitStudioRect))
            {
                if (OnExitClicked != null)
                {
                    OnExitClicked.Invoke();
                }
                else
                {
                    m_Controller.ExitStudio(out _);
                }

                return true;
            }

            if (HitButton(DrawerToggleRect))
            {
                m_Controller.ToggleDrawer();
                return true;
            }

            for (int frameIdx = 0; frameIdx < ClubPhotoWallService.FrameCount; frameIdx++)
            {
                if (HitButton(GetPhotoWallFrameRect(frameIdx)))
                {
                    m_Controller.CycleGalleryFrame(frameIdx);
                    return true;
                }
            }

            if (m_Controller.IsDrawerOpen)
            {
                if (HitButton(DrawerPageUpRect))
                {
                    m_Controller.ScrollDrawer(-DrawerPageStepPixels, DrawerViewportRect.height, CatalogRowStride);
                    return true;
                }

                if (HitButton(DrawerPageDownRect))
                {
                    m_Controller.ScrollDrawer(DrawerPageStepPixels, DrawerViewportRect.height, CatalogRowStride);
                    return true;
                }

                if (DrawerViewportRect.Contains(m_CursorLocal) && DrawerViewportRect.Contains(m_PressLocal))
                {
                    float localYInList = m_CursorLocal.y - DrawerViewportRect.y + m_Controller.DrawerScrollY;
                    int clickedIdx = Mathf.FloorToInt(localYInList / CatalogRowStride);
                    float offsetWithinStride = localYInList - clickedIdx * CatalogRowStride;
                    IReadOnlyList<ClubFurnitureCatalogEntry> catalog = m_Controller.CatalogItems;
                    if (clickedIdx >= 0 && clickedIdx < catalog.Count && offsetWithinStride <= CatalogRowHeight)
                    {
                        _ = m_Controller.PlaceItemAsync(catalog[clickedIdx].id);
                        return true;
                    }
                }
            }

            if (m_Controller.IsVisitDrawerOpen)
            {
                ClubStudioVisitService visitService = m_Controller.VisitService;
                ClubStudioVisitLabels visitLabels = visitService.Labels;
                bool isHosting = visitService.Mode == ClubVisitMode.Hosting;
                bool isVisiting = m_Controller.IsGuestVisiting;

                if (HitButton(VisitHostToggleRect))
                {
                    if (isHosting)
                    {
                        m_Controller.StopLanVisit();
                    }
                    else if (!isVisiting)
                    {
                        m_Controller.StartLanHosting();
                    }

                    return true;
                }

                if (HitButton(VisitCopyEndpointRect))
                {
                    if (isHosting && !string.IsNullOrEmpty(visitService.HostEndpointDisplay))
                    {
                        GUIUtility.systemCopyBuffer = visitService.HostEndpointDisplay;
                        m_Controller.ShowStatusToast(visitLabels.toastCopiedEndpoint, isError: false);
                    }

                    return true;
                }

                if (HitButton(VisitPasteEndpointRect))
                {
                    if (!isVisiting)
                    {
                        string clipboard = (GUIUtility.systemCopyBuffer ?? string.Empty).Trim();
                        if (string.IsNullOrEmpty(clipboard))
                        {
                            m_Controller.ShowStatusToast(visitLabels.toastClipboardEmpty, isError: true);
                        }
                        else
                        {
                            m_Controller.GuestEndpointDraft = clipboard;
                            m_Controller.ShowStatusToast(
                                string.Format(CultureInfo.InvariantCulture, visitLabels.toastPastedEndpointFormat, clipboard),
                                isError: false);
                        }
                    }

                    return true;
                }

                if (HitButton(VisitGuestConnectRect))
                {
                    if (isVisiting)
                    {
                        m_Controller.StopLanVisit();
                    }
                    else if (!isHosting)
                    {
                        ClubVisitAvatarState localAvatar = LocalAvatarProvider != null ? LocalAvatarProvider.Invoke() : null;
                        _ = m_Controller.ConnectToLanHostAsync(m_Controller.GuestEndpointDraft, localAvatar);
                    }

                    return true;
                }

                string[] phrases = visitLabels.quickChatPhrases;
                if (phrases != null)
                {
                    int pillCount = Mathf.Min(phrases.Length, MaxVisibleQuickChatPills);
                    for (int i = 0; i < pillCount; i++)
                    {
                        if (HitButton(GetQuickChatPillRect(i)))
                        {
                            string senderName = LocalAvatarProvider != null ? LocalAvatarProvider.Invoke()?.displayName : null;
                            m_Controller.SendQuickChat(i, senderName);
                            return true;
                        }
                    }
                }
            }

            if (HitButton(SelectNextRect))
            {
                m_Controller.SelectNextItem();
                return true;
            }

            if (HitButton(NudgeLeftRect))
            {
                m_Controller.NudgeSelectedLeft();
                return true;
            }

            if (HitButton(NudgeRightRect))
            {
                m_Controller.NudgeSelectedRight();
                return true;
            }

            if (HitButton(NudgeForwardRect))
            {
                m_Controller.NudgeSelectedForward();
                return true;
            }

            if (HitButton(NudgeBackRect))
            {
                m_Controller.NudgeSelectedBack();
                return true;
            }

            if (HitButton(RotateRect))
            {
                m_Controller.RotateSelectedStep();
                return true;
            }

            if (HitButton(ScaleRect))
            {
                m_Controller.CycleSelectedScale();
                return true;
            }

            if (HitButton(RemoveRect))
            {
                m_Controller.RemoveSelected();
                return true;
            }

            return false;
        }

        void DrawHeaderBar()
        {
            ClubStudioUiLabels labels = m_Controller.Labels;

            FillRect(new Rect(HeaderBarRect.x + 2f, HeaderBarRect.y + 3f, HeaderBarRect.width, HeaderBarRect.height), ColShadow);
            FillRect(HeaderBarRect, ColNavyGlass);
            FillRect(new Rect(HeaderBarRect.x, HeaderBarRect.y, 6f, HeaderBarRect.height), ColTeal);
            FillRect(new Rect(HeaderBarRect.x + 6f, HeaderBarRect.y, 3f, HeaderBarRect.height), ColGold);

            DrawText(
                labels.headerTitle,
                new Rect(HeaderBarRect.x + 18f, HeaderBarRect.y + 4f, 200f, 24f),
                17,
                ColCream,
                TextAnchor.MiddleLeft);

            DrawText(
                labels.headerSubtitle,
                new Rect(HeaderBarRect.x + 18f, HeaderBarRect.y + 26f, 286f, 20f),
                11,
                ColGold,
                TextAnchor.MiddleLeft);

            string placedCounter = string.Format(
                CultureInfo.InvariantCulture,
                labels.placedCountFormat,
                m_Controller.PlacedItems.Count,
                m_Controller.MaxPlacedItems);

            Rect countPill = new Rect(336f, 28f, 118f, 32f);
            FillRect(countPill, new Color(0.14f, 0.40f, 0.41f, 0.90f));
            FillRect(new Rect(countPill.x, countPill.y, 4f, countPill.height), ColGold);
            DrawText(placedCounter, new Rect(countPill.x + 6f, countPill.y, countPill.width - 8f, countPill.height), 13, ColCream, TextAnchor.MiddleCenter);

            string activeTheme = m_Controller.ActiveThemeId ?? string.Empty;
            DrawThemeButton(ThemeNaiwaRect, labels.themeNaiwaGalleryButton, activeTheme == ClubStudioConfig.ThemeNaiwaGallery);
            DrawThemeButton(ThemeLoungeRect, labels.themeCozyLoungeButton, activeTheme == ClubStudioConfig.ThemeCozyLounge);
            DrawThemeButton(ThemeEmptyRect, labels.themeEmptyButton, activeTheme == ClubStudioConfig.ThemeEmpty);

            ClubStudioVisitService visitService = m_Controller.VisitService;
            ClubStudioVisitLabels visitLabels = visitService.Labels;
            bool visitOnline = visitService.Mode != ClubVisitMode.Offline;
            string visitButtonLabel = visitOnline
                ? string.Format(CultureInfo.InvariantCulture, visitLabels.visitToggleActiveFormat, visitService.ConnectedPeerCount)
                : visitLabels.visitToggleButton;
            DrawThemeButton(VisitToggleRect, visitButtonLabel, visitOnline || m_Controller.IsVisitDrawerOpen);

            DrawActionButton(ExitStudioRect, labels.exitStudioButton, ColCrimson, enabled: true);
        }

        void DrawVisitDrawer()
        {
            if (!m_Controller.IsVisitDrawerOpen)
            {
                return;
            }

            ClubStudioVisitService service = m_Controller.VisitService;
            ClubStudioVisitLabels vLabels = service.Labels;
            bool isHosting = service.Mode == ClubVisitMode.Hosting;
            bool isVisiting = m_Controller.IsGuestVisiting;

            FillRect(new Rect(VisitPanelRect.x + 3f, VisitPanelRect.y + 4f, VisitPanelRect.width, VisitPanelRect.height), ColShadow);
            FillRect(VisitPanelRect, ColDrawerGlass);
            FillRect(new Rect(VisitPanelRect.x, VisitPanelRect.y, VisitPanelRect.width, 4f), (isHosting || isVisiting) ? ColGold : ColTeal);
            FillRect(new Rect(VisitPanelRect.x, VisitPanelRect.y + 54f, VisitPanelRect.width, 1f), ColRule);

            DrawText(
                vLabels.visitDrawerTitle,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 8f, VisitPanelRect.width - 28f, 22f),
                15,
                ColNavy,
                TextAnchor.MiddleLeft);

            DrawText(
                vLabels.visitDrawerSubtitle,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 30f, VisitPanelRect.width - 28f, 18f),
                12,
                ColMutedInk,
                TextAnchor.MiddleLeft);

            // Host section
            DrawText(
                vLabels.hostSectionTitle,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 62f, VisitPanelRect.width - 28f, 20f),
                13,
                ColNavy,
                TextAnchor.MiddleLeft);

            Rect hostEndpointBox = new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 86f, VisitPanelRect.width - 28f, 32f);
            FillRect(hostEndpointBox, ColCardBg);
            FillRect(new Rect(hostEndpointBox.x, hostEndpointBox.y, 4f, hostEndpointBox.height), isHosting ? ColGold : ColRule);
            string hostEndpointLine = isHosting ? service.HostEndpointDisplay : vLabels.hostStoppedStatus;
            DrawText(
                hostEndpointLine,
                new Rect(hostEndpointBox.x + 10f, hostEndpointBox.y, hostEndpointBox.width - 14f, hostEndpointBox.height),
                13,
                isHosting ? ColNavy : ColMutedInk,
                TextAnchor.MiddleLeft);

            string hostStatusLine = isHosting
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    vLabels.hostStatusFormat,
                    service.HostEndpointDisplay,
                    service.ConnectedPeerCount)
                : vLabels.hostStoppedStatus;
            DrawText(
                hostStatusLine,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 122f, VisitPanelRect.width - 28f, 18f),
                12,
                isHosting ? ColTeal : ColMutedInk,
                TextAnchor.MiddleLeft);

            DrawActionButton(
                VisitHostToggleRect,
                isHosting ? vLabels.stopHostButton : vLabels.startHostButton,
                isHosting ? ColCrimson : ColTeal,
                enabled: !isVisiting);

            DrawActionButton(
                VisitCopyEndpointRect,
                vLabels.copyEndpointButton,
                ColOchre,
                enabled: isHosting && !string.IsNullOrEmpty(service.HostEndpointDisplay));

            FillRect(new Rect(VisitPanelRect.x, VisitPanelRect.y + 194f, VisitPanelRect.width, 1f), ColRule);

            // Guest section
            DrawText(
                vLabels.guestSectionTitle,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 202f, VisitPanelRect.width - 28f, 20f),
                13,
                ColNavy,
                TextAnchor.MiddleLeft);

            Rect guestDraftBox = new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 228f, VisitPanelRect.width - 28f, 38f);
            FillRect(guestDraftBox, ColCardBg);
            FillRect(new Rect(guestDraftBox.x, guestDraftBox.y, 4f, guestDraftBox.height), isVisiting ? ColGold : ColTeal);
            bool hasDraft = !string.IsNullOrWhiteSpace(m_Controller.GuestEndpointDraft);
            string guestBoxText = isVisiting
                ? service.ConnectedEndpointText
                : hasDraft
                    ? m_Controller.GuestEndpointDraft
                    : vLabels.endpointPlaceholder;
            DrawText(
                guestBoxText,
                new Rect(guestDraftBox.x + 10f, guestDraftBox.y, guestDraftBox.width - 14f, guestDraftBox.height),
                hasDraft || isVisiting ? 13 : 11,
                hasDraft || isVisiting ? ColInk : ColMutedInk,
                TextAnchor.MiddleLeft);

            DrawActionButton(
                VisitPasteEndpointRect,
                vLabels.pasteEndpointButton,
                ColOchre,
                enabled: !isVisiting);

            DrawActionButton(
                VisitGuestConnectRect,
                isVisiting ? vLabels.disconnectButton : vLabels.connectButton,
                isVisiting ? ColCrimson : ColTeal,
                enabled: isVisiting || !isHosting);

            string guestStatusLine = isVisiting
                ? string.Format(CultureInfo.InvariantCulture, vLabels.guestVisitingFormat, service.ConnectedEndpointText)
                : (!string.IsNullOrWhiteSpace(vLabels.guestIdleStatus) ? vLabels.guestIdleStatus : vLabels.visitDrawerSubtitle);
            DrawWrappedText(
                guestStatusLine,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 320f, VisitPanelRect.width - 28f, 46f),
                12,
                isVisiting ? ColTeal : ColMutedInk,
                TextAnchor.UpperLeft);

            // Quick-chat bubble section (preserved in 3D Photo Mode snapshots)
            FillRect(new Rect(VisitPanelRect.x, VisitPanelRect.y + 372f, VisitPanelRect.width, 1f), ColRule);
            DrawText(
                vLabels.chatSectionTitle,
                new Rect(VisitPanelRect.x + 14f, VisitPanelRect.y + 378f, VisitPanelRect.width - 28f, 20f),
                13,
                ColNavy,
                TextAnchor.MiddleLeft);

            string[] phrases = vLabels.quickChatPhrases;
            if (phrases != null)
            {
                int pillCount = Mathf.Min(phrases.Length, MaxVisibleQuickChatPills);
                for (int i = 0; i < pillCount; i++)
                {
                    DrawQuickChatPill(GetQuickChatPillRect(i), phrases[i]);
                }
            }
        }

        void DrawPhotoWallStrip()
        {
            ClubStudioVisitLabels vLabels = m_Controller.VisitService.Labels;

            FillRect(
                new Rect(PhotoWallStripRect.x + 2f, PhotoWallStripRect.y + 3f, PhotoWallStripRect.width, PhotoWallStripRect.height),
                ColShadow);
            FillRect(PhotoWallStripRect, ColNavyGlass);
            FillRect(new Rect(PhotoWallStripRect.x, PhotoWallStripRect.y, 4f, PhotoWallStripRect.height), ColGold);

            DrawText(
                vLabels.photoWallSectionTitle,
                new Rect(PhotoWallStripRect.x + 8f, PhotoWallStripRect.y, 72f, PhotoWallStripRect.height),
                12,
                ColGold,
                TextAnchor.MiddleCenter);

            for (int i = 0; i < ClubPhotoWallService.FrameCount; i++)
            {
                string label = string.Format(CultureInfo.InvariantCulture, vLabels.photoWallFrameButtonFormat, i + 1);
                Rect btn = GetPhotoWallFrameRect(i);
                bool hovered = btn.Contains(m_CursorLocal);
                bool pressed = m_PointerHeld && hovered && btn.Contains(m_PressLocal);
                Rect card = pressed ? new Rect(btn.x, btn.y + 1f, btn.width, btn.height) : btn;
                Color bg = pressed ? ColCrimson : hovered ? ColTeal : ColCream;
                Color ink = pressed || hovered ? ColCream : ColNavy;
                FillRect(card, bg);
                FillRect(new Rect(card.x, card.y, 3f, card.height), hovered ? ColGold : ColOchre);
                DrawText(label, new Rect(card.x + 4f, card.y, card.width - 6f, card.height), 12, ink, TextAnchor.MiddleCenter);
            }
        }

        void DrawQuickChatPill(Rect rect, string phrase)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect card = pressed ? new Rect(rect.x, rect.y + 1f, rect.width, rect.height) : rect;

            FillRect(new Rect(card.x + 1f, card.y + 2f, card.width, card.height), ColShadow);
            Color bg = pressed ? ColCrimson : hovered ? ColNavy : ColCardBg;
            Color ink = pressed || hovered ? ColCream : ColNavy;
            Color stripe = pressed ? ColGold : hovered ? ColGold : ColCrimson;

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 4f, card.height), stripe);
            DrawText(phrase, new Rect(card.x + 6f, card.y, card.width - 8f, card.height), 12, ink, TextAnchor.MiddleCenter);
        }

        static Rect GetPhotoWallFrameRect(int frameIndex)
        {
            return new Rect(334f + frameIndex * 76f, 81f, 72f, 28f);
        }

        static Rect GetQuickChatPillRect(int index)
        {
            int col = index % 2;
            int row = index / 2;
            return new Rect(930f + col * 158f, 480f + row * 36f, 150f, 30f);
        }

        void DrawDrawerToggleAndPalette()
        {
            ClubStudioUiLabels labels = m_Controller.Labels;
            string toggleLabel = m_Controller.IsDrawerOpen
                ? labels.drawerToggleCollapseButton
                : labels.drawerToggleExpandButton;

            DrawActionButton(DrawerToggleRect, toggleLabel, ColTeal, enabled: true);

            if (!m_Controller.IsDrawerOpen)
            {
                return;
            }

            FillRect(new Rect(DrawerPanelRect.x + 3f, DrawerPanelRect.y + 4f, DrawerPanelRect.width, DrawerPanelRect.height), ColShadow);
            FillRect(DrawerPanelRect, ColDrawerGlass);
            FillRect(new Rect(DrawerPanelRect.x, DrawerPanelRect.y, DrawerPanelRect.width, 4f), ColTeal);
            FillRect(new Rect(DrawerPanelRect.x, DrawerPanelRect.y + 36f, DrawerPanelRect.width, 1f), ColRule);

            DrawText(
                labels.drawerTitle,
                new Rect(DrawerPanelRect.x + 14f, DrawerPanelRect.y + 6f, 190f, 28f),
                15,
                ColNavy,
                TextAnchor.MiddleLeft);

            DrawSmallNavButton(DrawerPageUpRect, labels.drawerPageUpButton);
            DrawSmallNavButton(DrawerPageDownRect, labels.drawerPageDownButton);

            IReadOnlyList<ClubFurnitureCatalogEntry> catalog = m_Controller.CatalogItems;
            float scrollY = m_Controller.DrawerScrollY;

            GUI.BeginClip(DrawerViewportRect);
            try
            {
                Vector2 localCursorInClip = m_CursorLocal - DrawerViewportRect.position;
                Vector2 localPressInClip = m_PressLocal - DrawerViewportRect.position;
                bool cursorInsideClip = DrawerViewportRect.Contains(m_CursorLocal);

                for (int i = 0; i < catalog.Count; i++)
                {
                    float rowY = i * CatalogRowStride - scrollY;
                    if (rowY + CatalogRowHeight < 0f || rowY > DrawerViewportRect.height)
                    {
                        continue;
                    }

                    ClubFurnitureCatalogEntry item = catalog[i];
                    Rect rowRect = new Rect(0f, rowY, DrawerViewportRect.width - 10f, CatalogRowHeight);
                    bool hovered = cursorInsideClip && rowRect.Contains(localCursorInClip);
                    bool pressed = m_PointerHeld && hovered && rowRect.Contains(localPressInClip);

                    FillRect(rowRect, pressed ? ColCream : hovered ? ColCardHover : ColCardBg);
                    Color stripe = item.isDiy ? ColOchre : ColTeal;
                    FillRect(new Rect(rowRect.x, rowRect.y, 5f, rowRect.height), hovered ? ColGold : stripe);
                    FillRect(new Rect(rowRect.x, rowRect.yMax - 1f, rowRect.width, 1f), ColRule);

                    DrawText(
                        item.displayName,
                        new Rect(rowRect.x + 12f, rowRect.y + 6f, rowRect.width - 88f, 24f),
                        14,
                        ColInk,
                        TextAnchor.MiddleLeft);

                    string sourceTag = item.isDiy ? labels.diyBadge : labels.builtinBadge;
                    string metaLine = string.Format(
                        CultureInfo.InvariantCulture,
                        labels.itemMetaFormat,
                        sourceTag,
                        item.category,
                        item.targetHeightMeters);

                    DrawText(
                        metaLine,
                        new Rect(rowRect.x + 12f, rowRect.y + 30f, rowRect.width - 88f, 20f),
                        12,
                        ColMutedInk,
                        TextAnchor.MiddleLeft);

                    Rect placeBtn = new Rect(rowRect.xMax - 70f, rowRect.y + 11f, 60f, 34f);
                    Color btnBg = pressed ? ColCrimson : hovered ? ColTeal : ColNavy;
                    FillRect(placeBtn, btnBg);
                    DrawText(labels.placeItemButton, placeBtn, 13, ColCream, TextAnchor.MiddleCenter);
                }
            }
            finally
            {
                GUI.EndClip();
            }

            // Minimalist scroll thumb indicator along the right edge of the catalog viewport.
            float totalHeight = catalog.Count * CatalogRowStride;
            if (totalHeight > DrawerViewportRect.height)
            {
                Rect track = new Rect(DrawerViewportRect.xMax - 5f, DrawerViewportRect.y, 4f, DrawerViewportRect.height);
                FillRect(track, ColRule);
                float ratio = DrawerViewportRect.height / totalHeight;
                float thumbH = Mathf.Max(28f, DrawerViewportRect.height * ratio);
                float maxScroll = Mathf.Max(1f, totalHeight - DrawerViewportRect.height);
                float thumbY = DrawerViewportRect.y + (DrawerViewportRect.height - thumbH) * Mathf.Clamp01(scrollY / maxScroll);
                FillRect(new Rect(track.x, thumbY, track.width, thumbH), ColTeal);
            }
        }

        void DrawBottomDecoratorBar()
        {
            ClubStudioUiLabels labels = m_Controller.Labels;

            FillRect(new Rect(BottomBarRect.x + 3f, BottomBarRect.y + 4f, BottomBarRect.width, BottomBarRect.height), ColShadow);
            FillRect(BottomBarRect, ColNavyGlass);
            FillRect(new Rect(BottomBarRect.x, BottomBarRect.y, BottomBarRect.width, 3f), ColGold);

            ClubPlacedItemRecord selected = m_Controller.SelectedItem;
            bool hasItems = m_Controller.PlacedItems.Count > 0;
            bool hasSelection = selected != null;

            string statusHeader;
            if (hasSelection)
            {
                string display = string.IsNullOrWhiteSpace(selected.displayName) ? selected.itemId : selected.displayName;
                statusHeader = string.Format(
                    CultureInfo.InvariantCulture,
                    labels.selectedHeaderFormat,
                    display,
                    m_Controller.SelectedIndex + 1,
                    m_Controller.PlacedItems.Count,
                    selected.yawDegrees,
                    selected.scale);
            }
            else
            {
                statusHeader = labels.noSelectionHint;
            }

            DrawText(
                statusHeader,
                new Rect(BottomBarRect.x + 14f, BottomBarRect.y + 6f, 510f, 22f),
                13,
                hasSelection ? ColGold : ColCream,
                TextAnchor.MiddleLeft);

            DrawText(
                labels.walkControlsHint,
                new Rect(BottomBarRect.x + 528f, BottomBarRect.y + 6f, BottomBarRect.width - 542f, 22f),
                12,
                ColCream,
                TextAnchor.MiddleRight);

            DrawActionButton(SelectNextRect, labels.selectNextButton, ColTeal, enabled: hasItems);
            DrawActionButton(NudgeLeftRect, labels.nudgeLeftButton, ColOchre, enabled: hasSelection);
            DrawActionButton(NudgeRightRect, labels.nudgeRightButton, ColOchre, enabled: hasSelection);
            DrawActionButton(NudgeForwardRect, labels.nudgeForwardButton, ColOchre, enabled: hasSelection);
            DrawActionButton(NudgeBackRect, labels.nudgeBackButton, ColOchre, enabled: hasSelection);
            DrawActionButton(RotateRect, labels.rotateButton, ColTeal, enabled: hasSelection);
            DrawActionButton(ScaleRect, labels.scaleButton, ColTeal, enabled: hasSelection);
            DrawActionButton(RemoveRect, labels.removeButton, ColCrimson, enabled: hasSelection);
        }

        void DrawThemeButton(Rect rect, string label, bool isActiveTheme)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect card = rect;
            if (pressed)
            {
                card.y += 1.5f;
            }

            FillRect(new Rect(card.x + 2f, card.y + 2f, card.width, card.height), ColShadow);
            Color bg = pressed ? ColCrimson : isActiveTheme ? ColGold : hovered ? ColTeal : ColCream;
            Color ink = pressed ? ColCream : isActiveTheme ? ColNavy : hovered ? ColCream : ColNavy;
            Color stripe = isActiveTheme ? ColCrimson : ColTeal;

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 5f, card.height), stripe);
            DrawText(label, new Rect(card.x + 7f, card.y, card.width - 9f, card.height), 14, ink, TextAnchor.MiddleCenter);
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

            Color bg;
            Color ink;
            if (!enabled)
            {
                bg = new Color(0.86f, 0.82f, 0.75f, 0.55f);
                ink = new Color(0.22f, 0.18f, 0.20f, 0.58f);
            }
            else
            {
                bg = pressed ? ColCrimson : hovered ? ColNavy : ColCream;
                ink = pressed || hovered ? ColCream : ColNavy;
            }

            FillRect(card, bg);
            FillRect(new Rect(card.x, card.y, 5f, card.height), enabled ? accentStripe : ColRule);
            DrawText(label, new Rect(card.x + 7f, card.y, card.width - 9f, card.height), 14, ink, TextAnchor.MiddleCenter);
        }

        void DrawSmallNavButton(Rect rect, string label)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Color bg = pressed ? ColCrimson : hovered ? ColTeal : ColNavy;
            FillRect(rect, bg);
            DrawText(label, rect, 12, ColCream, TextAnchor.MiddleCenter);
        }

        void DrawToast(float y)
        {
            string message = m_Controller.StatusToast;
            float fade = Mathf.Clamp01(m_Controller.ToastRemaining / 0.45f);
            float width = Mathf.Clamp(message.Length * 16f + 64f, 260f, 820f);
            Rect plate = new Rect((VirtualWidth - width) * 0.5f, y, width, 38f);

            Color bg = new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.92f * fade);
            Color stripe = m_Controller.LastToastIsError
                ? new Color(ColCrimson.r, ColCrimson.g, ColCrimson.b, fade)
                : new Color(ColGold.r, ColGold.g, ColGold.b, fade);
            Color ink = new Color(ColCream.r, ColCream.g, ColCream.b, fade);

            FillRect(new Rect(plate.x + 2f, plate.y + 3f, plate.width, plate.height), new Color(0.09f, 0.14f, 0.22f, 0.28f * fade));
            FillRect(plate, bg);
            FillRect(new Rect(plate.x, plate.y, 6f, plate.height), stripe);
            DrawText(message, new Rect(plate.x + 12f, plate.y, plate.width - 20f, plate.height), 15, ink, TextAnchor.MiddleCenter);
        }

        bool ContainsActivePanel(Vector2 localPos)
        {
            if (HeaderBarRect.Contains(localPos) ||
                DrawerToggleRect.Contains(localPos) ||
                PhotoWallStripRect.Contains(localPos) ||
                BottomBarRect.Contains(localPos))
            {
                return true;
            }

            if (m_Controller.IsVisitDrawerOpen && VisitPanelRect.Contains(localPos))
            {
                return true;
            }

            return m_Controller.IsDrawerOpen && DrawerPanelRect.Contains(localPos);
        }

        bool HitButton(Rect rect)
        {
            return rect.Contains(m_CursorLocal) && rect.Contains(m_PressLocal);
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
