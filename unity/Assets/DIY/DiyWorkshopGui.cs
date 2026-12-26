// Module responsibility: Render-only IMGUI panel for the 3D DIY Workshop (Exploration K key or Wardrobe entry), dispatching user actions to DiyValidator, ActorCatalog, DiyPropPlacer, and Hunyuan3DRuntimeClient.
// Adjacent modules: DiyValidator owns directory scanning and validation; ActorCatalog merges DIY avatars and accessories; DiyPropPlacer places and persists campus 3D props; Hunyuan3DRuntimeClient executes in-game AI 3D generation.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Render-only IMGUI panel for the local 3D DIY Workshop (opened via <c>K</c> in Exploration mode or from Wardrobe).
    /// Displays the active DIY directory, live directory refresh, validated DIY Avatars/Accessories/Props with one-click
    /// equip or placement, explicit crimson diagnostics for invalid packages, and the <c>Atelier/mesh3d</c> command hint.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    /// using OpenCampus.Embodiment;
    /// using UnityEngine.InputSystem;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// var catalog = new ActorCatalog();
    /// var validator = new DiyValidator(config);
    /// var loader = new DiyGlbLoader(config);
    /// var placer = new DiyPropPlacer(config, loader, validator.DiyRootPath);
    /// var workshop = new DiyWorkshopGui(config, validator, placer, loader, catalog);
    /// workshop.ProcessInput(Keyboard.current, Mouse.current);
    /// workshop.DrawOnGui();
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyWorkshopGui : IDisposable
    {
        public enum TabKind
        {
            Avatars = 0,
            Accessories = 1,
            Props = 2,
            Diagnostics = 3,
            AiGenerator = 4
        }

        enum AiInputField
        {
            None = 0,
            Slug = 1,
            DisplayName = 2,
            Prompt = 3,
            LocalImagePath = 4,
            BaseUrl = 5,
            ApiKey = 6
        }

        public static readonly Rect DefaultHudBadgeRect = new Rect(445f, 72f, 145f, 36f);
        public static readonly Rect DefaultWardrobeOpenRect = new Rect(790f, 548f, 360f, 34f);

        static readonly Rect PanelRect = new Rect(116f, 44f, 1048f, 632f);
        static readonly Rect CloseButtonRect = new Rect(978f, 58f, 166f, 38f);
        static readonly Rect PathBoxRect = new Rect(144f, 108f, 772f, 38f);
        static readonly Rect RefreshButtonRect = new Rect(926f, 108f, 218f, 38f);

        static readonly Rect RotateLastPropRect = new Rect(144f, 202f, 238f, 34f);
        static readonly Rect CycleLastPropScaleRect = new Rect(392f, 202f, 212f, 34f);
        static readonly Rect RemoveLastPropRect = new Rect(614f, 202f, 254f, 34f);
        static readonly Rect ClearCampusPropsRect = new Rect(878f, 202f, 266f, 34f);

        static readonly Rect ReviewBackRect = new Rect(364f, 562f, 236f, 48f);
        static readonly Rect ReviewSendRect = new Rect(672f, 562f, 254f, 48f);
        static readonly Rect AiPanelBodyRect = new Rect(144f, 202f, 1000f, 356f);
        static readonly Rect AiKindAvatarRect = new Rect(228f, 210f, 86f, 32f);
        static readonly Rect AiKindAccessoryRect = new Rect(320f, 210f, 86f, 32f);
        static readonly Rect AiKindPropRect = new Rect(412f, 210f, 86f, 32f);

        static readonly Rect AiSlugInputRect = new Rect(244f, 250f, 306f, 34f);
        static readonly Rect AiSlugPasteRect = new Rect(556f, 250f, 80f, 34f);
        static readonly Rect AiDisplayNameInputRect = new Rect(740f, 250f, 306f, 34f);
        static readonly Rect AiDisplayNamePasteRect = new Rect(1052f, 250f, 80f, 34f);

        static readonly Rect AiPromptInputRect = new Rect(244f, 292f, 742f, 56f);
        static readonly Rect AiPromptPasteRect = new Rect(992f, 292f, 140f, 26f);
        static readonly Rect AiPromptClearRect = new Rect(992f, 322f, 140f, 26f);

        static readonly Rect AiImageInputRect = new Rect(244f, 356f, 742f, 34f);
        static readonly Rect AiImagePasteRect = new Rect(992f, 356f, 140f, 34f);

        static readonly Rect AiBaseUrlInputRect = new Rect(244f, 408f, 742f, 34f);
        static readonly Rect AiBaseUrlPasteRect = new Rect(992f, 408f, 140f, 34f);

        static readonly Rect AiApiKeyInputRect = new Rect(244f, 450f, 566f, 34f);
        static readonly Rect AiApiKeyPasteRect = new Rect(816f, 450f, 140f, 34f);
        static readonly Rect AiSaveEndpointRect = new Rect(962f, 450f, 170f, 34f);

        static readonly Rect AiGenerateButtonRect = new Rect(156f, 496f, 224f, 48f);
        static readonly Rect AiCancelButtonRect = new Rect(388f, 496f, 128f, 48f);
        static readonly Rect AiProgressBoxRect = new Rect(526f, 496f, 606f, 48f);

        const int TabCount = 5;
        const float RowHeight = 64f;
        const float RowGap = 8f;
        const float BackspaceInitialRepeatDelay = 0.42f;
        const float BackspaceRepeatInterval = 0.055f;

        static readonly Color ColPaperWhite = ParseHex("FFFBED");
        static readonly Color ColWheat = ParseHex("F6DCAB");
        static readonly Color ColCardBg = ParseHex("FCF3DF");
        static readonly Color ColNavy = ParseHex("173451");
        static readonly Color ColInk = ParseHex("392536");
        static readonly Color ColTeal = ParseHex("246769");
        static readonly Color ColGold = ParseHex("FFD246");
        static readonly Color ColRust = ParseHex("88492E");
        static readonly Color ColRule = ParseHex("E8D7BC");
        static readonly Color ColSealRed = ParseHex("B53023");
        static readonly Color ColAlertBg = ParseHex("FCE8E5");
        static readonly Color ColAlertText = ParseHex("7A180F");
        static readonly Color ColTerminalBg = ParseHex("1E2A38");
        static readonly Color ColTerminalText = ParseHex("F6E7C1");
        static readonly Color ColDimBackdrop = new Color(0.09f, 0.20f, 0.32f, 0.56f);
        static readonly Color ColDropShadow = new Color(0.46f, 0.27f, 0.19f, 0.42f);

        readonly DiyConfig m_Config;
        readonly DiyValidator m_Validator;
        readonly DiyPropPlacer m_PropPlacer;
        readonly DiyGlbLoader m_GlbLoader;
        readonly ActorCatalog m_ActorCatalog;
        readonly Hunyuan3DRuntimeClient m_AiClient;
        readonly Action<IReadOnlyList<ActorDefinition>, IReadOnlyList<AccessoryDefinition>> m_OnCatalogRefreshed;
        readonly Action<ActorDefinition> m_OnEquipAvatar;
        readonly Action<AccessoryDefinition> m_OnToggleAccessory;
        readonly Func<string, bool> m_IsAvatarEquipped;
        readonly Func<string, bool> m_IsAccessoryEquipped;

        Func<DiyPlayerPose> m_PlayerPoseProvider;

        GUIStyle m_TextStyle;
        GUIStyle m_WrapTextStyle;
        Vector2 m_CursorLocal = Vector2.negativeInfinity;
        Vector2 m_PressLocal = Vector2.negativeInfinity;
        bool m_PointerHeld;
        bool m_PointerClicked;
        float m_ScrollWheelDelta;
        int m_LastProcessedFrame = -1;

        TabKind m_ActiveTab = TabKind.Avatars;
        float m_ScrollY;
        bool m_PlacingBusy;
        string m_StatusMessage = "";
        bool m_StatusIsError;

        HunyuanEndpointSettings m_EndpointSettings;
        DiyPackageKind m_AiKind = DiyPackageKind.Avatar;
        string m_AiSlug = "exam_naidan";
        string m_AiDisplayName = "";
        string m_AiPrompt = "";
        string m_AiLocalImagePath = "";
        float m_AiTargetHeight = 0.90f;
        AiInputField m_ActiveField = AiInputField.None;
        Keyboard m_SubscribedKeyboard;
        int m_LastBackspaceFrame = -1;
        float m_NextBackspaceRepeatAt;
        HunyuanUploadReview m_AiReview;
        TaskCompletionSource<bool> m_AiDecision;
        bool m_AiReviewShown;
        bool m_AiGenerating;
        float m_AiProgressValue;
        string m_AiProgressText = "";
        CancellationTokenSource m_AiCts;

        public bool IsOpen { get; private set; }
        public TabKind ActiveTab => m_ActiveTab;
        public DiyScanResult LatestScan { get; private set; }
        public string StatusMessage => m_StatusMessage;
        public bool StatusIsError => m_StatusIsError;
        public bool IsAiGenerating => m_AiGenerating;
        public HunyuanEndpointSettings EndpointSettings => m_EndpointSettings;

        bool IsEditingAiField => IsOpen && m_ActiveTab == TabKind.AiGenerator && m_ActiveField != AiInputField.None;

        public DiyWorkshopGui(
            DiyConfig config,
            DiyValidator validator,
            DiyPropPlacer propPlacer,
            DiyGlbLoader glbLoader = null,
            ActorCatalog actorCatalog = null,
            Action<IReadOnlyList<ActorDefinition>, IReadOnlyList<AccessoryDefinition>> onCatalogRefreshed = null,
            Action<ActorDefinition> onEquipAvatar = null,
            Action<AccessoryDefinition> onToggleAccessory = null,
            Func<string, bool> isAvatarEquipped = null,
            Func<string, bool> isAccessoryEquipped = null,
            Func<DiyPlayerPose> playerPoseProvider = null,
            Hunyuan3DRuntimeClient aiClient = null)
        {
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            m_Validator = validator ?? throw new ArgumentNullException(nameof(validator));
            m_PropPlacer = propPlacer ?? throw new ArgumentNullException(nameof(propPlacer));
            m_GlbLoader = glbLoader;
            m_ActorCatalog = actorCatalog;
            m_AiClient = aiClient ?? new Hunyuan3DRuntimeClient(m_Config);
            m_OnCatalogRefreshed = onCatalogRefreshed;
            m_OnEquipAvatar = onEquipAvatar;
            m_OnToggleAccessory = onToggleAccessory;
            m_IsAvatarEquipped = isAvatarEquipped;
            m_IsAccessoryEquipped = isAccessoryEquipped;
            m_PlayerPoseProvider = playerPoseProvider;

            m_EndpointSettings = HunyuanEndpointSettings.LoadFromEnvAndLocalFile(m_Validator.DiyRootPath, m_Config);
            InitializeDefaultAiDraft();

            RefreshCatalog();
            if (LatestScan.Avatars.Count == 0 && LatestScan.Accessories.Count == 0)
            {
                m_ActiveTab = TabKind.Props;
            }
        }

        public static bool IsToggleKeyPressed(Keyboard keyboard)
        {
            return keyboard != null && keyboard.kKey.wasPressedThisFrame;
        }

        public void SetPlayerPoseProvider(Func<DiyPlayerPose> playerPoseProvider)
        {
            m_PlayerPoseProvider = playerPoseProvider;
        }

        public void Open()
        {
            IsOpen = true;
            m_ScrollY = 0f;
            m_ActiveField = AiInputField.None;
            SubscribeTextInput(Keyboard.current);
        }

        public void Close()
        {
            m_AiDecision?.TrySetResult(false);
            IsOpen = false;
            m_ActiveField = AiInputField.None;
            UnsubscribeTextInput();
        }

        public void Dispose()
        {
            Close();
            CancelAiGeneration();
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public DiyScanResult RefreshCatalog()
        {
            LatestScan = m_Validator.ScanAll();
            m_GlbLoader?.ApplyScanYawOffsets(LatestScan);
            m_PropPlacer.RefreshAvailableProps(LatestScan.Props);

            try
            {
                m_ActorCatalog?.ReplaceDiyEntries(LatestScan.Avatars, LatestScan.Accessories);
                m_OnCatalogRefreshed?.Invoke(LatestScan.Avatars, LatestScan.Accessories);
                m_StatusIsError = LatestScan.InvalidReports.Count > 0;
                m_StatusMessage = string.Format(
                    m_Config.ui.statusRefreshedFormat,
                    LatestScan.ValidCount,
                    LatestScan.InvalidReports.Count);
            }
            catch (ArgumentException ex)
            {
                m_StatusIsError = true;
                m_StatusMessage = string.Format(m_Config.ui.statusLoadFailedFormat, ex.Message);
                Debug.LogWarning($"DIY catalog merge warning: {ex.Message}");
            }

            m_ScrollY = 0f;
            return LatestScan;
        }

        /// <summary>
        /// Processes keyboard and mouse input for the current frame. Returns true while the workshop panel is open.
        /// </summary>
        public bool ProcessInput(Keyboard keyboard, Mouse mouse, bool allowShortcutToggle = true)
        {
            m_LastProcessedFrame = Time.frameCount;
            ReadPointerState(mouse);

            if (!IsOpen)
            {
                if (allowShortcutToggle && IsToggleKeyPressed(keyboard))
                {
                    Open();
                    m_PointerClicked = false;
                    return true;
                }

                return false;
            }

            if (m_AiDecision != null)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    m_AiDecision.TrySetResult(false);
                else if (allowShortcutToggle && IsToggleKeyPressed(keyboard))
                    Close();
                else
                    DispatchPointerClickAndScroll();
                return IsOpen;
            }

            SubscribeTextInput(keyboard ?? Keyboard.current);

            if (IsEditingAiField)
            {
                HandleActiveFieldKeyboard(keyboard);
            }
            else
            {
                if (allowShortcutToggle && IsToggleKeyPressed(keyboard))
                {
                    Close();
                    m_PointerClicked = false;
                    return false;
                }

                if (keyboard != null)
                {
                    if (keyboard.escapeKey.wasPressedThisFrame)
                    {
                        Close();
                        return false;
                    }

                    if (keyboard.rKey.wasPressedThisFrame)
                    {
                        RefreshCatalog();
                    }

                    if (keyboard.digit1Key.wasPressedThisFrame) SelectTab(TabKind.Avatars);
                    if (keyboard.digit2Key.wasPressedThisFrame) SelectTab(TabKind.Accessories);
                    if (keyboard.digit3Key.wasPressedThisFrame) SelectTab(TabKind.Props);
                    if (keyboard.digit4Key.wasPressedThisFrame) SelectTab(TabKind.Diagnostics);
                    if (keyboard.digit5Key.wasPressedThisFrame) SelectTab(TabKind.AiGenerator);
                }
            }

            return DispatchPointerClickAndScroll();
        }

        bool DispatchPointerClickAndScroll()
        {
            if (m_AiDecision != null)
            {
                if (HitRect(ReviewBackRect)) m_AiDecision.TrySetResult(false);
                else if (m_AiReviewShown && HitRect(ReviewSendRect)) m_AiDecision.TrySetResult(true);
                return true;
            }

            if (m_ActiveTab != TabKind.AiGenerator)
            {
                Rect listViewport = ComputeListViewportRect();
                float contentHeight = ComputeCurrentTabContentHeight();
                float maxScroll = Mathf.Max(0f, contentHeight - listViewport.height);
                if (Mathf.Abs(m_ScrollWheelDelta) > 0.001f && listViewport.Contains(m_CursorLocal))
                {
                    m_ScrollY = Mathf.Clamp(m_ScrollY - m_ScrollWheelDelta * 36f, 0f, maxScroll);
                }
                else
                {
                    m_ScrollY = Mathf.Clamp(m_ScrollY, 0f, maxScroll);
                }
            }

            if (!m_PointerClicked)
            {
                return IsOpen;
            }

            if (HitRect(CloseButtonRect))
            {
                Close();
                return false;
            }

            if (HitRect(RefreshButtonRect))
            {
                RefreshCatalog();
                return true;
            }

            for (int t = 0; t < TabCount; t++)
            {
                if (HitRect(GetTabRect(t)))
                {
                    SelectTab((TabKind)t);
                    return true;
                }
            }

            if (m_ActiveTab == TabKind.Props)
            {
                if (HitRect(RotateLastPropRect))
                {
                    DiyPlacementOutcome outcome = m_PropPlacer.RotateLastProp(45f);
                    m_StatusMessage = outcome.StatusMessage;
                    m_StatusIsError = !outcome.Succeeded;
                    return true;
                }

                if (HitRect(CycleLastPropScaleRect))
                {
                    DiyPlacementOutcome outcome = m_PropPlacer.CycleLastPropScale();
                    m_StatusMessage = outcome.StatusMessage;
                    m_StatusIsError = !outcome.Succeeded;
                    return true;
                }

                if (HitRect(RemoveLastPropRect))
                {
                    DiyPlacementOutcome outcome = m_PropPlacer.RemoveLastProp();
                    m_StatusMessage = outcome.StatusMessage;
                    m_StatusIsError = !outcome.Succeeded;
                    return true;
                }

                if (HitRect(ClearCampusPropsRect))
                {
                    DiyPlacementOutcome outcome = m_PropPlacer.ClearCurrentCampusProps();
                    m_StatusMessage = outcome.StatusMessage;
                    m_StatusIsError = !outcome.Succeeded;
                    return true;
                }
            }

            if (m_ActiveTab == TabKind.AiGenerator)
            {
                DispatchAiGeneratorClick();
                return IsOpen;
            }

            Rect viewport = ComputeListViewportRect();
            if (viewport.Contains(m_CursorLocal) && viewport.Contains(m_PressLocal))
            {
                Vector2 listLocalClick = new Vector2(
                    m_CursorLocal.x - viewport.x,
                    m_CursorLocal.y - viewport.y + m_ScrollY);
                Vector2 listLocalPress = new Vector2(
                    m_PressLocal.x - viewport.x,
                    m_PressLocal.y - viewport.y + m_ScrollY);
                DispatchListClick(viewport.width, listLocalClick, listLocalPress);
            }

            return IsOpen;
        }

        public bool CheckHudBadgeClicked(Mouse mouse, Rect? customRect = null)
        {
            if (IsOpen || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return false;
            }

            Rect badge = customRect ?? DefaultHudBadgeRect;
            Vector2 local = PaperViewport.Local(mouse.position.ReadValue());
            if (!badge.Contains(local))
            {
                return false;
            }

            Open();
            return true;
        }

        public bool CheckWardrobeOpenClicked(Mouse mouse, Rect? customRect = null)
        {
            if (mouse == null || !mouse.leftButton.wasReleasedThisFrame)
            {
                return false;
            }

            Rect rect = customRect ?? DefaultWardrobeOpenRect;
            Vector2 local = PaperViewport.Local(mouse.position.ReadValue());
            if (!rect.Contains(local))
            {
                return false;
            }

            Open();
            return true;
        }

        public void DrawHudBadge(Rect? customRect = null)
        {
            if (IsOpen || (Event.current != null && Event.current.type != EventType.Repaint))
            {
                return;
            }

            Matrix4x4 priorMatrix = GUI.matrix;
            GUI.matrix = PaperViewport.Matrix;
            try
            {
                EnsureTextStyle();
                Rect rect = customRect ?? DefaultHudBadgeRect;
                bool hovered = rect.Contains(m_CursorLocal);
                PaintShadowedBox(rect, hovered ? ColNavy : ColPaperWhite);
                PaintBox(new Rect(rect.x, rect.y, 6f, rect.height), LatestScan.InvalidReports.Count > 0 ? ColSealRed : ColGold);
                PaintText(
                    m_Config.ui.hudBadgeLabel,
                    new Rect(rect.x + 10f, rect.y, rect.width - 38f, rect.height),
                    15,
                    hovered ? ColPaperWhite : ColNavy,
                    TextAnchor.MiddleLeft);
                PaintText(
                    "K",
                    new Rect(rect.xMax - 28f, rect.y, 22f, rect.height),
                    14,
                    hovered ? ColGold : ColRust,
                    TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = Color.white;
            }
        }

        public void DrawWardrobeOpenButton(Rect? customRect = null)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
            {
                return;
            }

            Matrix4x4 priorMatrix = GUI.matrix;
            GUI.matrix = PaperViewport.Matrix;
            try
            {
                EnsureTextStyle();
                Rect rect = customRect ?? DefaultWardrobeOpenRect;
                PaintButton(m_Config.ui.wardrobeOpenButton, rect, selected: false, fontSize: 16);
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = Color.white;
            }
        }

        public void DrawOnGui()
        {
            if (!IsOpen)
            {
                return;
            }

            Event ev = Event.current;
            if (ev != null && m_LastProcessedFrame != Time.frameCount)
            {
                HandleFallbackGuiEvent(ev);
                if (!IsOpen)
                {
                    return;
                }
            }

            if (ev != null && ev.type != EventType.Repaint)
            {
                return;
            }

            Matrix4x4 priorMatrix = GUI.matrix;
            GUI.matrix = PaperViewport.Matrix;
            try
            {
                EnsureTextStyle();

                Rect fullCanvas = PaperViewport.Edges;
                PaintBox(fullCanvas, ColDimBackdrop);
                if (m_AiReview != null)
                {
                    PaintUploadReview(m_AiReview);
                    m_AiReviewShown = true;
                    return;
                }
                PaintShadowedBox(PanelRect, ColPaperWhite);
                PaintBox(new Rect(PanelRect.x, PanelRect.y, 9f, PanelRect.height), ColTeal);

                PaintHeader();
                PaintDirectoryBar();
                PaintTabsAndPropControls();
                PaintScrollableList();
                PaintDiagnosticAlertBanner();
                PaintFooterAndCommandHint();
            }
            finally
            {
                GUI.matrix = priorMatrix;
                GUI.color = Color.white;
            }
        }

        void PaintHeader()
        {
            PaintText(
                m_Config.ui.workshopTitle,
                new Rect(144f, 54f, 340f, 34f),
                26,
                ColNavy,
                TextAnchor.MiddleLeft);
            PaintText(
                m_Config.ui.workshopSubtitle,
                new Rect(440f, 58f, 526f, 30f),
                14,
                ColTeal,
                TextAnchor.MiddleLeft);
            PaintButton(m_Config.ui.closeButton, CloseButtonRect, selected: false, fontSize: 15);
        }

        void PaintDirectoryBar()
        {
            PaintBox(PathBoxRect, ColCardBg);
            PaintBox(new Rect(PathBoxRect.x, PathBoxRect.y, 4f, PathBoxRect.height), ColGold);
            string fullLine = m_Config.ui.activePathPrefix + LatestScan.DiyRootPath;
            PaintText(
                fullLine,
                new Rect(PathBoxRect.x + 12f, PathBoxRect.y, PathBoxRect.width - 20f, PathBoxRect.height),
                13,
                ColInk,
                TextAnchor.MiddleLeft);

            PaintButton(m_Config.ui.refreshButton, RefreshButtonRect, selected: true, fontSize: 16);
        }

        void PaintTabsAndPropControls()
        {
            string tab0 = m_Config.ui.tabAvatars + " (" + LatestScan.Avatars.Count + ")";
            string tab1 = m_Config.ui.tabAccessories + " (" + LatestScan.Accessories.Count + ")";
            string tab2 = m_Config.ui.tabProps + " (" + m_PropPlacer.AvailableProps.Count + ")";
            string tab3 = m_Config.ui.tabDiagnostics + " (" + LatestScan.DiagnosticReports.Count + ")";
            string tab4 = ResolveAiText(m_Config.ai?.tabTitle, "AI 3D");

            PaintButton(tab0, GetTabRect(0), m_ActiveTab == TabKind.Avatars, 14);
            PaintButton(tab1, GetTabRect(1), m_ActiveTab == TabKind.Accessories, 14);
            PaintButton(tab2, GetTabRect(2), m_ActiveTab == TabKind.Props, 14);
            PaintAlertTabButton(tab3, GetTabRect(3), m_ActiveTab == TabKind.Diagnostics, LatestScan.DiagnosticReports.Count > 0);
            PaintAiTabButton(tab4, GetTabRect(4), m_ActiveTab == TabKind.AiGenerator);

            string placedInfo = string.Format(
                m_Config.ui.placedCountFormat,
                m_PropPlacer.PlacedCount,
                m_PropPlacer.MaxPlacedProps);
            PaintText(
                placedInfo,
                new Rect(926f, 156f, 218f, 34f),
                14,
                ColRust,
                TextAnchor.MiddleRight);

            PaintBox(new Rect(144f, 196f, 1000f, 2f), ColRule);

            if (m_ActiveTab == TabKind.Props)
            {
                string rotateLabel = ResolveAiText(m_Config.ui.rotateLastPropButton, "Rotate +45");
                string scaleLabel = ResolveAiText(m_Config.ui.cycleLastPropScaleButton, "Cycle Scale");
                PaintButton(rotateLabel, RotateLastPropRect, selected: false, fontSize: 14);
                PaintButton(scaleLabel, CycleLastPropScaleRect, selected: false, fontSize: 14);
                PaintButton(m_Config.ui.clearLastPropButton, RemoveLastPropRect, selected: false, fontSize: 14);
                PaintButton(m_Config.ui.clearCampusPropsButton, ClearCampusPropsRect, selected: false, fontSize: 14);
            }
        }

        void PaintScrollableList()
        {
            if (m_ActiveTab == TabKind.AiGenerator)
            {
                PaintAiGeneratorPanel();
                return;
            }

            Rect viewport = ComputeListViewportRect();
            PaintBox(viewport, ColCardBg);

            GUI.BeginClip(viewport);
            try
            {
                float rowWidth = viewport.width - 20f;
                switch (m_ActiveTab)
                {
                    case TabKind.Avatars:
                        PaintAvatarRows(rowWidth, viewport.height);
                        break;
                    case TabKind.Accessories:
                        PaintAccessoryRows(rowWidth, viewport.height);
                        break;
                    case TabKind.Props:
                        PaintPropRows(rowWidth, viewport.height);
                        break;
                    case TabKind.Diagnostics:
                        PaintDiagnosticRows(rowWidth, viewport.height);
                        break;
                }
            }
            finally
            {
                GUI.EndClip();
            }

            float contentHeight = ComputeCurrentTabContentHeight();
            if (contentHeight > viewport.height + 1f)
            {
                float trackX = viewport.xMax - 7f;
                PaintBox(new Rect(trackX, viewport.y + 4f, 4f, viewport.height - 8f), ColRule);
                float ratio = Mathf.Clamp01(viewport.height / contentHeight);
                float thumbH = Mathf.Max(24f, (viewport.height - 8f) * ratio);
                float maxScroll = contentHeight - viewport.height;
                float thumbT = maxScroll > 0f ? Mathf.Clamp01(m_ScrollY / maxScroll) : 0f;
                float thumbY = viewport.y + 4f + (viewport.height - 8f - thumbH) * thumbT;
                PaintBox(new Rect(trackX, thumbY, 4f, thumbH), ColTeal);
            }
        }

        void PaintAvatarRows(float rowWidth, float viewportHeight)
        {
            IReadOnlyList<ActorDefinition> avatars = LatestScan.Avatars;
            if (avatars.Count == 0)
            {
                PaintText(
                    m_Config.ui.emptyAvatarsHint,
                    new Rect(24f, 20f, rowWidth - 32f, viewportHeight - 40f),
                    16,
                    ColRust,
                    TextAnchor.MiddleCenter);
                return;
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                ActorDefinition actor = avatars[i];
                float y = 8f + i * (RowHeight + RowGap) - m_ScrollY;
                if (y + RowHeight < 0f || y > viewportHeight)
                {
                    continue;
                }

                Rect card = new Rect(8f, y, rowWidth, RowHeight);
                PaintBox(card, ColPaperWhite);
                PaintBox(new Rect(card.x, card.y, 6f, card.height), ParseHex(actor.accentHex));

                string title = actor.displayName + "   [" + actor.id + "]";
                string meta = string.Format(m_Config.ui.avatarMetaFormat, actor.targetHeight, actor.locomotion);
                if (!string.IsNullOrEmpty(actor.subtitle))
                {
                    meta = actor.subtitle + "  |  " + meta;
                }

                PaintText(title, new Rect(card.x + 18f, card.y + 7f, card.width - 210f, 26f), 17, ColNavy, TextAnchor.MiddleLeft);
                PaintText(meta, new Rect(card.x + 18f, card.y + 33f, card.width - 210f, 24f), 14, ColTeal, TextAnchor.MiddleLeft);

                bool equipped = m_IsAvatarEquipped != null && m_IsAvatarEquipped(actor.id);
                Rect actionRect = new Rect(card.xMax - 172f, card.y + 13f, 158f, 38f);
                PaintClippedButton(
                    equipped ? m_Config.ui.equippedAvatarBadge : m_Config.ui.equipAvatarButton,
                    actionRect,
                    ComputeListViewportRect(),
                    selected: equipped,
                    fontSize: 15);
            }
        }

        void PaintAccessoryRows(float rowWidth, float viewportHeight)
        {
            IReadOnlyList<AccessoryDefinition> accessories = LatestScan.Accessories;
            if (accessories.Count == 0)
            {
                PaintText(
                    m_Config.ui.emptyAccessoriesHint,
                    new Rect(24f, 20f, rowWidth - 32f, viewportHeight - 40f),
                    16,
                    ColRust,
                    TextAnchor.MiddleCenter);
                return;
            }

            for (int i = 0; i < accessories.Count; i++)
            {
                AccessoryDefinition item = accessories[i];
                float y = 8f + i * (RowHeight + RowGap) - m_ScrollY;
                if (y + RowHeight < 0f || y > viewportHeight)
                {
                    continue;
                }

                Rect card = new Rect(8f, y, rowWidth, RowHeight);
                PaintBox(card, ColPaperWhite);
                PaintBox(new Rect(card.x, card.y, 6f, card.height), ColTeal);

                string title = item.displayName + "   [" + item.id + "]";
                string meta = string.Format(m_Config.ui.accessoryMetaFormat, item.slot, item.scale);
                PaintText(title, new Rect(card.x + 18f, card.y + 7f, card.width - 210f, 26f), 17, ColNavy, TextAnchor.MiddleLeft);
                PaintText(meta, new Rect(card.x + 18f, card.y + 33f, card.width - 210f, 24f), 14, ColRust, TextAnchor.MiddleLeft);

                bool worn = m_IsAccessoryEquipped != null && m_IsAccessoryEquipped(item.id);
                Rect actionRect = new Rect(card.xMax - 172f, card.y + 13f, 158f, 38f);
                PaintClippedButton(
                    worn ? m_Config.ui.unequipAccessoryButton : m_Config.ui.equipAccessoryButton,
                    actionRect,
                    ComputeListViewportRect(),
                    selected: worn,
                    fontSize: 15);
            }
        }

        void PaintPropRows(float rowWidth, float viewportHeight)
        {
            IReadOnlyList<DiyPropDefinition> props = m_PropPlacer.AvailableProps;
            for (int i = 0; i < props.Count; i++)
            {
                DiyPropDefinition prop = props[i];
                float y = 8f + i * (RowHeight + RowGap) - m_ScrollY;
                if (y + RowHeight < 0f || y > viewportHeight)
                {
                    continue;
                }

                Rect card = new Rect(8f, y, rowWidth, RowHeight);
                PaintBox(card, ColPaperWhite);
                PaintBox(new Rect(card.x, card.y, 6f, card.height), prop.isDiy ? ColTeal : ColGold);

                string tag = prop.isDiy ? m_Config.ui.diyTag : m_Config.ui.builtinTag;
                string title = prop.displayName + "   [" + tag + " | " + prop.id + "]";
                string subtitle = string.IsNullOrEmpty(prop.subtitle) ? prop.id : prop.subtitle;
                string meta = string.Format(m_Config.ui.propMetaFormat, prop.targetHeightMeters, subtitle);

                PaintText(title, new Rect(card.x + 18f, card.y + 7f, card.width - 210f, 26f), 17, ColNavy, TextAnchor.MiddleLeft);
                PaintText(meta, new Rect(card.x + 18f, card.y + 33f, card.width - 210f, 24f), 14, ColTeal, TextAnchor.MiddleLeft);

                Rect actionRect = new Rect(card.xMax - 172f, card.y + 13f, 158f, 38f);
                PaintClippedButton(
                    m_Config.ui.placePropButton,
                    actionRect,
                    ComputeListViewportRect(),
                    selected: !m_PlacingBusy,
                    fontSize: 15);
            }

            if (LatestScan.Props.Count == 0)
            {
                float hintY = 8f + props.Count * (RowHeight + RowGap) - m_ScrollY + 4f;
                PaintText(
                    m_Config.ui.emptyPropsHint,
                    new Rect(18f, hintY, rowWidth - 28f, 34f),
                    14,
                    ColRust,
                    TextAnchor.MiddleLeft);
            }
        }

        void PaintDiagnosticRows(float rowWidth, float viewportHeight)
        {
            IReadOnlyList<DiyPackageReport> diagnostics = LatestScan.DiagnosticReports;
            if (diagnostics.Count == 0)
            {
                PaintText(
                    m_Config.ui.noInvalidPackagesHint,
                    new Rect(24f, 20f, rowWidth - 32f, viewportHeight - 40f),
                    16,
                    ColTeal,
                    TextAnchor.MiddleCenter);
                return;
            }

            for (int i = 0; i < diagnostics.Count; i++)
            {
                DiyPackageReport report = diagnostics[i];
                float y = 8f + i * (RowHeight + RowGap) - m_ScrollY;
                if (y + RowHeight < 0f || y > viewportHeight)
                {
                    continue;
                }

                Rect card = new Rect(8f, y, rowWidth, RowHeight);
                Color accent = report.isValid ? ColRust : ColSealRed;
                PaintBox(card, report.isValid ? ColPaperWhite : ColAlertBg);
                PaintBox(new Rect(card.x, card.y, 6f, card.height), accent);

                string header = report.categoryFolder + "/" + report.packageSlug;
                string detail = report.isValid ? report.importWarning : report.errorSummary;
                PaintText(header, new Rect(card.x + 18f, card.y + 2f, card.width - 32f, 21f), 15, accent, TextAnchor.MiddleLeft);
                PaintWrappedText(detail, new Rect(card.x + 18f, card.y + 23f, card.width - 32f, 39f), 13, ColAlertText, TextAnchor.MiddleLeft);
            }
        }

        void PaintDiagnosticAlertBanner()
        {
            IReadOnlyList<DiyPackageReport> invalid = LatestScan.InvalidReports;
            if (invalid.Count == 0 || m_ActiveTab == TabKind.Diagnostics || m_ActiveTab == TabKind.AiGenerator)
            {
                return;
            }

            Rect alertRect = new Rect(144f, 474f, 1000f, 84f);
            PaintBox(alertRect, ColAlertBg);
            PaintBox(new Rect(alertRect.x, alertRect.y, 6f, alertRect.height), ColSealRed);
            PaintText(
                m_Config.ui.invalidSectionTitle + " (" + invalid.Count + ")",
                new Rect(alertRect.x + 14f, alertRect.y + 4f, alertRect.width - 24f, 24f),
                14,
                ColSealRed,
                TextAnchor.MiddleLeft);

            int previewCount = Mathf.Min(2, invalid.Count);
            for (int i = 0; i < previewCount; i++)
            {
                DiyPackageReport rep = invalid[i];
                string line = "- " + rep.categoryFolder + "/" + rep.packageSlug + ": " + rep.errorSummary;
                PaintText(
                    line,
                    new Rect(alertRect.x + 18f, alertRect.y + 28f + i * 25f, alertRect.width - 28f, 24f),
                    13,
                    ColAlertText,
                    TextAnchor.MiddleLeft);
            }
        }

        void PaintFooterAndCommandHint()
        {
            if (!string.IsNullOrEmpty(m_StatusMessage))
            {
                string placedCounter = string.Format(
                    m_Config.ui.placedCountFormat,
                    m_PropPlacer.PlacedCount,
                    m_PropPlacer.MaxPlacedProps);
                PaintText(
                    m_StatusMessage,
                    new Rect(144f, 564f, 740f, 26f),
                    14,
                    m_StatusIsError ? ColSealRed : ColTeal,
                    TextAnchor.MiddleLeft);
                PaintText(
                    placedCounter,
                    new Rect(890f, 564f, 254f, 26f),
                    14,
                    ColNavy,
                    TextAnchor.MiddleRight);
            }

            Rect cmdBox = new Rect(144f, 594f, 1000f, 66f);
            PaintBox(cmdBox, ColTerminalBg);
            PaintBox(new Rect(cmdBox.x, cmdBox.y, 5f, cmdBox.height), ColGold);
            if (m_ActiveTab == TabKind.AiGenerator)
            {
                string aiHintTitle = ResolveAiText(m_Config.ai?.commandHintTitle, "Local AI Endpoint Configuration:");
                string aiHintLineTemplate = ResolveAiText(
                    m_Config.ai?.commandHintLine,
                    "Local file: {0} (or env HUNYUAN_3D_BASE_URL / HUNYUAN_3D_API_KEY)");
                string localConfigPath = HunyuanEndpointSettings.GetLocalFilePath(LatestScan.DiyRootPath);
                PaintText(
                    aiHintTitle,
                    new Rect(cmdBox.x + 14f, cmdBox.y + 6f, cmdBox.width - 24f, 22f),
                    13,
                    ColGold,
                    TextAnchor.MiddleLeft);
                PaintText(
                    string.Format(aiHintLineTemplate, localConfigPath),
                    new Rect(cmdBox.x + 14f, cmdBox.y + 30f, cmdBox.width - 24f, 28f),
                    13,
                    ColTerminalText,
                    TextAnchor.MiddleLeft);
            }
            else
            {
                PaintText(
                    m_Config.ui.commandHintTitle,
                    new Rect(cmdBox.x + 14f, cmdBox.y + 6f, cmdBox.width - 24f, 22f),
                    13,
                    ColGold,
                    TextAnchor.MiddleLeft);

                string cmdText = string.Format(m_Config.ui.commandHintLine, LatestScan.DiyRootPath);
                PaintText(
                    cmdText,
                    new Rect(cmdBox.x + 14f, cmdBox.y + 30f, cmdBox.width - 24f, 28f),
                    13,
                    ColTerminalText,
                    TextAnchor.MiddleLeft);
            }
        }

        void DispatchListClick(float viewportWidth, Vector2 clickInContent, Vector2 pressInContent)
        {
            float rowWidth = viewportWidth - 20f;

            switch (m_ActiveTab)
            {
                case TabKind.Avatars:
                {
                    IReadOnlyList<ActorDefinition> avatars = LatestScan.Avatars;
                    for (int i = 0; i < avatars.Count; i++)
                    {
                        Rect actionRect = GetRowActionRect(i, rowWidth);
                        if (actionRect.Contains(clickInContent) && actionRect.Contains(pressInContent))
                        {
                            EquipAvatar(avatars[i]);
                            return;
                        }
                    }

                    break;
                }
                case TabKind.Accessories:
                {
                    IReadOnlyList<AccessoryDefinition> accessories = LatestScan.Accessories;
                    for (int i = 0; i < accessories.Count; i++)
                    {
                        Rect actionRect = GetRowActionRect(i, rowWidth);
                        if (actionRect.Contains(clickInContent) && actionRect.Contains(pressInContent))
                        {
                            ToggleAccessory(accessories[i]);
                            return;
                        }
                    }

                    break;
                }
                case TabKind.Props:
                {
                    IReadOnlyList<DiyPropDefinition> props = m_PropPlacer.AvailableProps;
                    for (int i = 0; i < props.Count; i++)
                    {
                        Rect actionRect = GetRowActionRect(i, rowWidth);
                        if (actionRect.Contains(clickInContent) && actionRect.Contains(pressInContent))
                        {
                            ExecutePlacePropAsync(props[i]);
                            return;
                        }
                    }

                    break;
                }
            }
        }

        void EquipAvatar(ActorDefinition actor)
        {
            if (m_OnEquipAvatar == null)
            {
                m_StatusIsError = true;
                m_StatusMessage = m_Config.ui.statusAvatarCallbackMissing;
                return;
            }

            m_OnEquipAvatar(actor);
            m_StatusIsError = false;
            m_StatusMessage = string.Format(m_Config.ui.statusAvatarEquippedFormat, actor.displayName);
        }

        void ToggleAccessory(AccessoryDefinition accessory)
        {
            if (m_OnToggleAccessory == null)
            {
                m_StatusIsError = true;
                m_StatusMessage = m_Config.ui.statusAccessoryCallbackMissing;
                return;
            }

            m_OnToggleAccessory(accessory);
            m_StatusIsError = false;
            m_StatusMessage = string.Format(m_Config.ui.statusAccessoryToggledFormat, accessory.displayName);
        }

        async void ExecutePlacePropAsync(DiyPropDefinition prop)
        {
            if (m_PlacingBusy)
            {
                return;
            }

            m_PlacingBusy = true;
            try
            {
                DiyPlayerPose pose = ResolveCurrentPlayerPose();
                DiyPlacementOutcome outcome = await m_PropPlacer.PlacePropInFrontAsync(prop, pose);
                m_StatusMessage = outcome.StatusMessage;
                m_StatusIsError = !outcome.Succeeded;
            }
            catch (Exception ex)
            {
                m_StatusIsError = true;
                m_StatusMessage = string.Format(m_Config.ui.statusLoadFailedFormat, ex.Message);
                Debug.LogWarning($"DIY prop placement failed for '{prop.id}': {ex.Message}");
            }
            finally
            {
                m_PlacingBusy = false;
            }
        }

        DiyPlayerPose ResolveCurrentPlayerPose()
        {
            if (m_PlayerPoseProvider != null)
            {
                return m_PlayerPoseProvider();
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 camForward = Vector3.ProjectOnPlane(mainCam.transform.forward, Vector3.up);
                if (camForward.sqrMagnitude <= 1e-4f)
                {
                    camForward = Vector3.forward;
                }

                Vector3 pos = mainCam.transform.position;
                pos.y = 0f;
                return new DiyPlayerPose(pos, camForward.normalized);
            }

            return new DiyPlayerPose(Vector3.zero, Vector3.forward);
        }

        public void SelectTab(TabKind tab)
        {
            if (m_ActiveTab == tab)
            {
                return;
            }

            m_ActiveTab = tab;
            m_ScrollY = 0f;
            m_ActiveField = AiInputField.None;
        }

        Rect ComputeListViewportRect()
        {
            bool showInlineAlert = LatestScan.InvalidReports.Count > 0 &&
                                   m_ActiveTab != TabKind.Diagnostics &&
                                   m_ActiveTab != TabKind.AiGenerator;
            if (m_ActiveTab == TabKind.Props)
            {
                float propHeight = showInlineAlert ? 222f : 314f;
                return new Rect(144f, 244f, 1000f, propHeight);
            }

            float height = showInlineAlert ? 260f : 352f;
            return new Rect(144f, 204f, 1000f, height);
        }

        float ComputeCurrentTabContentHeight()
        {
            int count = m_ActiveTab switch
            {
                TabKind.Avatars => LatestScan.Avatars.Count,
                TabKind.Accessories => LatestScan.Accessories.Count,
                TabKind.Props => m_PropPlacer.AvailableProps.Count,
                TabKind.Diagnostics => LatestScan.DiagnosticReports.Count,
                _ => 0
            };

            float extra = (m_ActiveTab == TabKind.Props && LatestScan.Props.Count == 0) ? 44f : 0f;
            return 16f + count * (RowHeight + RowGap) + extra;
        }

        static Rect GetTabRect(int index)
        {
            return new Rect(144f + index * 156f, 156f, 148f, 34f);
        }

        static Rect GetPresetChipRect(int index)
        {
            return new Rect(598f + index * 108f, 210f, 102f, 32f);
        }

        void InitializeDefaultAiDraft()
        {
            DiyAiUiLabels ai = m_Config.ai;
            m_AiProgressText = ResolveAiText(ai?.statusIdle, "Ready to generate 3D DIY asset.");
            if (ai?.presetPrompts != null && ai.presetPrompts.Length > 0 && ai.presetPrompts[0] != null)
            {
                ApplyPresetPrompt(ai.presetPrompts[0], announceStatus: false);
            }
            else
            {
                m_AiKind = DiyPackageKind.Prop;
                m_AiSlug = "campus_ai_prop";
                m_AiDisplayName = "AI 3D Asset";
                m_AiPrompt = "";
                m_AiTargetHeight = 0.85f;
            }
        }

        void ApplyPresetPrompt(DiyAiPresetPrompt preset, bool announceStatus)
        {
            if (preset == null)
            {
                return;
            }

            m_AiKind = ParsePresetKind(preset.kind);
            m_AiSlug = SanitizeSlugInput(preset.slug);
            m_AiDisplayName = SanitizeSingleLine(preset.displayName, 32);
            m_AiPrompt = SanitizeSingleLine(preset.prompt, 500);
            m_AiLocalImagePath = "";
            m_AiTargetHeight = float.IsFinite(preset.targetHeightMeters) && preset.targetHeightMeters > 0f
                ? Mathf.Clamp(preset.targetHeightMeters, m_Config.minHeightMeters, m_Config.maxHeightMeters)
                : ResolveDefaultHeightForKind(m_AiKind);
            m_ActiveField = AiInputField.None;

            if (announceStatus)
            {
                string fmt = ResolveAiText(m_Config.ai?.statusPresetAppliedFormat, "Applied preset: {0}");
                m_StatusIsError = false;
                m_StatusMessage = string.Format(fmt, preset.label ?? preset.displayName ?? preset.slug);
                m_AiProgressText = m_StatusMessage;
            }
        }

        static DiyPackageKind ParsePresetKind(string rawKind)
        {
            string normalized = (rawKind ?? "").Trim().ToLowerInvariant();
            return normalized switch
            {
                "avatar" or "avatars" or "naiwa" or "cat" => DiyPackageKind.Avatar,
                "accessory" or "accessories" or "gear" => DiyPackageKind.Accessory,
                _ => DiyPackageKind.Prop
            };
        }

        static float ResolveDefaultHeightForKind(DiyPackageKind kind)
        {
            return kind switch
            {
                DiyPackageKind.Avatar => 0.90f,
                DiyPackageKind.Accessory => 0.35f,
                _ => 0.85f
            };
        }

        void SubscribeTextInput(Keyboard keyboard)
        {
            if (m_SubscribedKeyboard == keyboard)
            {
                return;
            }

            UnsubscribeTextInput();
            m_SubscribedKeyboard = keyboard;
            if (m_SubscribedKeyboard != null)
            {
                m_SubscribedKeyboard.onTextInput += HandleTextInput;
            }
        }

        void UnsubscribeTextInput()
        {
            if (m_SubscribedKeyboard != null)
            {
                m_SubscribedKeyboard.onTextInput -= HandleTextInput;
                m_SubscribedKeyboard = null;
            }
        }

        void HandleActiveFieldKeyboard(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                m_ActiveField = AiInputField.None;
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                m_ActiveField = AiInputField.None;
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                CycleActiveField(backward: keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
                return;
            }

            bool commandHeld = keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed ||
                               keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            if (commandHeld && keyboard.vKey.wasPressedThisFrame)
            {
                PasteClipboardIntoField(m_ActiveField);
                return;
            }

            if (keyboard.backspaceKey.wasPressedThisFrame)
            {
                if (m_LastBackspaceFrame != Time.frameCount)
                {
                    ApplyBackspaceToActiveField();
                    m_LastBackspaceFrame = Time.frameCount;
                }

                m_NextBackspaceRepeatAt = Time.unscaledTime + BackspaceInitialRepeatDelay;
            }
            else if (keyboard.backspaceKey.isPressed && Time.unscaledTime >= m_NextBackspaceRepeatAt)
            {
                if (m_LastBackspaceFrame != Time.frameCount)
                {
                    ApplyBackspaceToActiveField();
                    m_LastBackspaceFrame = Time.frameCount;
                }

                m_NextBackspaceRepeatAt = Time.unscaledTime + BackspaceRepeatInterval;
            }
        }

        void HandleTextInput(char ch)
        {
            if (!IsEditingAiField)
            {
                return;
            }

            if (ch == '\b' || ch == '\x7F')
            {
                if (m_LastBackspaceFrame != Time.frameCount)
                {
                    ApplyBackspaceToActiveField();
                    m_LastBackspaceFrame = Time.frameCount;
                }

                return;
            }

            if (ch == '\r' || ch == '\n')
            {
                m_ActiveField = AiInputField.None;
                return;
            }

            if (ch == '\t' || char.IsControl(ch))
            {
                return;
            }

            Keyboard currentKb = m_SubscribedKeyboard ?? Keyboard.current;
            if (currentKb != null &&
                (currentKb.leftMetaKey.isPressed || currentKb.rightMetaKey.isPressed ||
                 currentKb.leftCtrlKey.isPressed || currentKb.rightCtrlKey.isPressed))
            {
                return;
            }

            AppendCharacterToActiveField(ch);
        }

        void CycleActiveField(bool backward)
        {
            int count = 6;
            int currentIndex = (int)m_ActiveField - 1;
            int nextIndex = backward
                ? (currentIndex - 1 + count) % count
                : (currentIndex + 1) % count;
            m_ActiveField = (AiInputField)(nextIndex + 1);
        }

        void ApplyBackspaceToActiveField()
        {
            string value = GetAiFieldValue(m_ActiveField);
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            SetAiFieldValue(m_ActiveField, value.Substring(0, value.Length - 1));
        }

        void AppendCharacterToActiveField(char ch)
        {
            string value = GetAiFieldValue(m_ActiveField);
            switch (m_ActiveField)
            {
                case AiInputField.Slug:
                {
                    if (value.Length >= 32)
                    {
                        return;
                    }

                    char normalized = ch == ' ' ? '_' : char.ToLowerInvariant(ch);
                    bool allowed = (normalized >= 'a' && normalized <= 'z') ||
                                   (normalized >= '0' && normalized <= '9') ||
                                   normalized == '_' || normalized == '-';
                    if (allowed)
                    {
                        SetAiFieldValue(AiInputField.Slug, value + normalized);
                    }

                    break;
                }
                case AiInputField.DisplayName:
                    if (value.Length < 32)
                    {
                        SetAiFieldValue(AiInputField.DisplayName, value + ch);
                    }

                    break;
                case AiInputField.Prompt:
                    if (value.Length < 500)
                    {
                        SetAiFieldValue(AiInputField.Prompt, value + ch);
                    }

                    break;
                case AiInputField.LocalImagePath:
                    if (value.Length < 260)
                    {
                        SetAiFieldValue(AiInputField.LocalImagePath, value + ch);
                    }

                    break;
                case AiInputField.BaseUrl:
                    if (value.Length < 260 && !char.IsWhiteSpace(ch))
                    {
                        SetAiFieldValue(AiInputField.BaseUrl, value + ch);
                    }

                    break;
                case AiInputField.ApiKey:
                    if (value.Length < 256 && !char.IsWhiteSpace(ch))
                    {
                        SetAiFieldValue(AiInputField.ApiKey, value + ch);
                    }

                    break;
            }
        }

        string GetAiFieldValue(AiInputField field)
        {
            return field switch
            {
                AiInputField.Slug => m_AiSlug ?? "",
                AiInputField.DisplayName => m_AiDisplayName ?? "",
                AiInputField.Prompt => m_AiPrompt ?? "",
                AiInputField.LocalImagePath => m_AiLocalImagePath ?? "",
                AiInputField.BaseUrl => m_EndpointSettings?.baseUrl ?? "",
                AiInputField.ApiKey => m_EndpointSettings?.apiKey ?? "",
                _ => ""
            };
        }

        void SetAiFieldValue(AiInputField field, string value)
        {
            string safe = value ?? "";
            switch (field)
            {
                case AiInputField.Slug:
                    m_AiSlug = safe;
                    break;
                case AiInputField.DisplayName:
                    m_AiDisplayName = safe;
                    break;
                case AiInputField.Prompt:
                    m_AiPrompt = safe;
                    break;
                case AiInputField.LocalImagePath:
                    m_AiLocalImagePath = safe;
                    break;
                case AiInputField.BaseUrl:
                    m_EndpointSettings.baseUrl = safe;
                    break;
                case AiInputField.ApiKey:
                    m_EndpointSettings.apiKey = safe;
                    break;
            }
        }

        void PasteClipboardIntoField(AiInputField field)
        {
            string raw = GUIUtility.systemCopyBuffer ?? "";
            string trimmed = raw.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                m_StatusIsError = true;
                m_StatusMessage = ResolveAiText(m_Config.ai?.statusClipboardEmpty, "Clipboard is empty.");
                return;
            }

            switch (field)
            {
                case AiInputField.Slug:
                    m_AiSlug = SanitizeSlugInput(trimmed);
                    break;
                case AiInputField.DisplayName:
                    m_AiDisplayName = SanitizeSingleLine(trimmed, 32);
                    break;
                case AiInputField.Prompt:
                    m_AiPrompt = SanitizeSingleLine(trimmed, 500);
                    break;
                case AiInputField.LocalImagePath:
                {
                    string unquoted = trimmed.Trim('\"', '\'');
                    m_AiLocalImagePath = SanitizeSingleLine(unquoted, 260);
                    break;
                }
                case AiInputField.BaseUrl:
                    m_EndpointSettings.baseUrl = SanitizeSingleLine(trimmed, 260).Replace(" ", "");
                    break;
                case AiInputField.ApiKey:
                    m_EndpointSettings.apiKey = SanitizeSingleLine(trimmed, 256).Replace(" ", "");
                    break;
                default:
                    return;
            }

            string fieldLabel = GetAiFieldDisplayLabel(field);
            string fmt = ResolveAiText(m_Config.ai?.statusPastedFormat, "Pasted clipboard into {0}.");
            m_StatusIsError = false;
            m_StatusMessage = string.Format(fmt, fieldLabel);
        }

        string GetAiFieldDisplayLabel(AiInputField field)
        {
            DiyAiUiLabels ai = m_Config.ai;
            return field switch
            {
                AiInputField.Slug => ResolveAiText(ai?.slugLabel, "Slug"),
                AiInputField.DisplayName => ResolveAiText(ai?.displayNameLabel, "Display Name"),
                AiInputField.Prompt => ResolveAiText(ai?.promptLabel, "Prompt"),
                AiInputField.LocalImagePath => ResolveAiText(ai?.imagePathLabel, "Image Path"),
                AiInputField.BaseUrl => ResolveAiText(ai?.baseUrlLabel, "Base URL"),
                AiInputField.ApiKey => ResolveAiText(ai?.apiKeyLabel, "API Key"),
                _ => "Field"
            };
        }

        static string SanitizeSlugInput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "";
            }

            var sb = new StringBuilder(Math.Min(32, raw.Length));
            for (int i = 0; i < raw.Length && sb.Length < 32; i++)
            {
                char c = char.ToLowerInvariant(raw[i]);
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
                else if (c == ' ' || c == '.')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                    {
                        sb.Append('_');
                    }
                }
            }

            return sb.ToString().Trim('_', '-');
        }

        static string SanitizeSingleLine(string raw, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "";
            }

            var sb = new StringBuilder(Math.Min(maxLength, raw.Length));
            for (int i = 0; i < raw.Length && sb.Length < maxLength; i++)
            {
                char c = raw[i];
                if (c == '\r' || c == '\n' || c == '\t')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != ' ')
                    {
                        sb.Append(' ');
                    }
                }
                else if (!char.IsControl(c))
                {
                    sb.Append(c);
                }
            }

            return sb.ToString().Trim();
        }

        void DispatchAiGeneratorClick()
        {
            if (HitRect(AiKindAvatarRect))
            {
                SetAiKind(DiyPackageKind.Avatar);
                return;
            }

            if (HitRect(AiKindAccessoryRect))
            {
                SetAiKind(DiyPackageKind.Accessory);
                return;
            }

            if (HitRect(AiKindPropRect))
            {
                SetAiKind(DiyPackageKind.Prop);
                return;
            }

            DiyAiPresetPrompt[] presets = m_Config.ai?.presetPrompts;
            if (presets != null)
            {
                int chipCount = Mathf.Min(5, presets.Length);
                for (int i = 0; i < chipCount; i++)
                {
                    if (HitRect(GetPresetChipRect(i)))
                    {
                        ApplyPresetPrompt(presets[i], announceStatus: true);
                        return;
                    }
                }
            }

            if (HitRect(AiSlugPasteRect)) { PasteClipboardIntoField(AiInputField.Slug); return; }
            if (HitRect(AiDisplayNamePasteRect)) { PasteClipboardIntoField(AiInputField.DisplayName); return; }
            if (HitRect(AiPromptPasteRect)) { PasteClipboardIntoField(AiInputField.Prompt); return; }
            if (HitRect(AiPromptClearRect)) { m_AiPrompt = ""; m_ActiveField = AiInputField.Prompt; return; }
            if (HitRect(AiImagePasteRect)) { PasteClipboardIntoField(AiInputField.LocalImagePath); return; }
            if (HitRect(AiBaseUrlPasteRect)) { PasteClipboardIntoField(AiInputField.BaseUrl); return; }
            if (HitRect(AiApiKeyPasteRect)) { PasteClipboardIntoField(AiInputField.ApiKey); return; }

            if (HitRect(AiSaveEndpointRect))
            {
                SaveLocalEndpointSettings();
                return;
            }

            if (HitRect(AiGenerateButtonRect))
            {
                StartAiGenerationAsync();
                return;
            }

            if (HitRect(AiCancelButtonRect))
            {
                CancelAiGeneration();
                return;
            }

            if (HitRect(AiSlugInputRect)) { m_ActiveField = AiInputField.Slug; return; }
            if (HitRect(AiDisplayNameInputRect)) { m_ActiveField = AiInputField.DisplayName; return; }
            if (HitRect(AiPromptInputRect)) { m_ActiveField = AiInputField.Prompt; return; }
            if (HitRect(AiImageInputRect)) { m_ActiveField = AiInputField.LocalImagePath; return; }
            if (HitRect(AiBaseUrlInputRect)) { m_ActiveField = AiInputField.BaseUrl; return; }
            if (HitRect(AiApiKeyInputRect)) { m_ActiveField = AiInputField.ApiKey; return; }

            m_ActiveField = AiInputField.None;
        }

        void SetAiKind(DiyPackageKind nextKind)
        {
            m_AiKind = nextKind;
            m_AiTargetHeight = ResolveDefaultHeightForKind(nextKind);
            m_ActiveField = AiInputField.None;
        }

        void SaveLocalEndpointSettings()
        {
            m_ActiveField = AiInputField.None;
            m_EndpointSettings.ApplyNonSecretProtocolDefaults(m_Config.ai);
            try
            {
                m_EndpointSettings.SaveLocalFile(m_Validator.DiyRootPath);
                m_StatusIsError = false;
                m_StatusMessage = ResolveAiText(
                    m_Config.ai?.statusEndpointSaved,
                    "Saved local AI endpoint configuration to ai_endpoint.local.json.");
                m_AiProgressText = m_StatusMessage;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                string safeErr = HunyuanEndpointSettings.SanitizeSecret(ex.Message, m_EndpointSettings.apiKey);
                string fmt = ResolveAiText(m_Config.ai?.statusEndpointSaveFailedFormat, "Failed to save endpoint settings: {0}");
                m_StatusIsError = true;
                m_StatusMessage = string.Format(fmt, safeErr);
                m_AiProgressText = m_StatusMessage;
            }
        }

        void CancelAiGeneration()
        {
            if (!m_AiGenerating || m_AiCts == null || m_AiCts.IsCancellationRequested)
            {
                return;
            }

            m_AiCts.Cancel();
            string msg = ResolveAiText(m_Config.ai?.statusCancelled, "Generation cancelled.");
            m_AiProgressText = msg;
            m_StatusMessage = msg;
            m_StatusIsError = false;
        }

        async Task<bool> ReviewUploadAsync(HunyuanUploadReview review, CancellationToken ct)
        {
            if (!IsOpen || m_ActiveTab != TabKind.AiGenerator || m_AiDecision != null) return false;
            var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            m_AiDecision = decision;
            m_AiReview = review;
            m_AiReviewShown = false;
            try
            {
                using (ct.Register(() => decision.TrySetCanceled()))
                    return await decision.Task;
            }
            finally
            {
                m_AiReview = null;
                m_AiDecision = null;
                m_AiReviewShown = false;
            }
        }

        async void StartAiGenerationAsync()
        {
            if (m_AiGenerating)
            {
                return;
            }

            m_ActiveField = AiInputField.None;
            m_EndpointSettings.ApplyNonSecretProtocolDefaults(m_Config.ai);

            string slug = (m_AiSlug ?? "").Trim();
            string displayName = string.IsNullOrWhiteSpace(m_AiDisplayName) ? slug : m_AiDisplayName.Trim();
            var request = new HunyuanGenerateRequest
            {
                kind = m_AiKind,
                slug = slug,
                displayName = displayName,
                prompt = (m_AiPrompt ?? "").Trim(),
                localImagePath = (m_AiLocalImagePath ?? "").Trim(),
                targetHeightMeters = m_AiTargetHeight,
                locomotion = "BipedWaddle",
                slot = "HeadTop"
            };

            m_AiGenerating = true;
            m_AiProgressValue = 0.10f;
            m_StatusIsError = false;
            m_AiProgressText = ResolveAiText(m_Config.ai?.statusReview, "Waiting for your approval...");
            m_StatusMessage = m_AiProgressText;

            m_AiCts?.Dispose();
            m_AiCts = new CancellationTokenSource();
            CancellationToken ct = m_AiCts.Token;

            try
            {
                HunyuanGenerateOutcome outcome = await m_AiClient.GenerateAndPackageAsync(
                    m_EndpointSettings,
                    request,
                    m_Validator,
                    HandleAiProgress,
                    ct,
                    ReviewUploadAsync);

                if (!outcome.Succeeded)
                {
                    m_AiProgressValue = 0f;
                    string canceled = Hunyuan3DRuntimeClient.LocalizeDiagnosticCode(
                        m_Config.ai, Hunyuan3DRuntimeClient.CodeCancelled);
                    m_StatusIsError = !string.Equals(canceled, outcome.StatusMessage, StringComparison.Ordinal);
                    string fmt = ResolveAiText(m_Config.ai?.statusFailedFormat, "AI 3D generation failed: {0}");
                    m_StatusMessage = m_StatusIsError ? string.Format(fmt, outcome.StatusMessage) : canceled;
                    m_AiProgressText = m_StatusMessage;
                    return;
                }

                m_AiProgressValue = 1f;
                RefreshCatalog();
                bool applied = await ApplyGeneratedPackageAsync(request.kind, outcome.Report);

                m_StatusIsError = false;
                string successFmt = applied
                    ? ResolveAiText(m_Config.ai?.statusSucceededAndAppliedFormat, "Generated and applied {0}.")
                    : ResolveAiText(m_Config.ai?.statusSucceededFormat, "Generated {0}.");
                m_StatusMessage = string.Format(successFmt, displayName);
                m_AiProgressText = m_StatusMessage;
            }
            catch (Exception ex)
            {
                m_AiProgressValue = 0f;
                string safeErr = HunyuanEndpointSettings.SanitizeSecret(ex.Message, m_EndpointSettings.apiKey);
                string fmt = ResolveAiText(m_Config.ai?.statusFailedFormat, "AI 3D generation failed: {0}");
                m_StatusIsError = true;
                m_StatusMessage = string.Format(fmt, safeErr);
                m_AiProgressText = m_StatusMessage;
                Debug.LogWarning($"In-game 3D generation failed ({ex.GetType().Name}).");
            }
            finally
            {
                m_AiGenerating = false;
                m_AiCts?.Dispose();
                m_AiCts = null;
            }
        }

        void HandleAiProgress(string progressMessage)
        {
            if (string.IsNullOrWhiteSpace(progressMessage))
            {
                return;
            }

            m_AiProgressText = progressMessage;
            m_StatusMessage = progressMessage;
            m_StatusIsError = false;
            m_AiProgressValue = Mathf.Min(0.92f, m_AiProgressValue + 0.08f);
        }

        async Task<bool> ApplyGeneratedPackageAsync(DiyPackageKind kind, DiyPackageReport report)
        {
            if (report == null)
            {
                return false;
            }

            switch (kind)
            {
                case DiyPackageKind.Avatar:
                {
                    ActorDefinition actor = FindAvatarById(report.packageSlug) ?? report.actor;
                    if (actor != null && m_OnEquipAvatar != null)
                    {
                        EquipAvatar(actor);
                        return true;
                    }

                    return false;
                }
                case DiyPackageKind.Accessory:
                {
                    AccessoryDefinition accessory = FindAccessoryById(report.packageSlug) ?? report.accessory;
                    if (accessory != null && m_OnToggleAccessory != null)
                    {
                        if (m_IsAccessoryEquipped == null || !m_IsAccessoryEquipped(accessory.id))
                        {
                            ToggleAccessory(accessory);
                        }

                        return true;
                    }

                    return false;
                }
                case DiyPackageKind.Prop:
                {
                    DiyPropDefinition prop = FindPropById(report.packageSlug) ?? report.prop;
                    if (prop == null)
                    {
                        return false;
                    }

                    DiyPlayerPose pose = ResolveCurrentPlayerPose();
                    DiyPlacementOutcome placed = await m_PropPlacer.PlacePropInFrontAsync(prop, pose);
                    return placed.Succeeded;
                }
                default:
                    return false;
            }
        }

        ActorDefinition FindAvatarById(string slug)
        {
            IReadOnlyList<ActorDefinition> avatars = LatestScan?.Avatars;
            if (avatars == null)
            {
                return null;
            }

            for (int i = 0; i < avatars.Count; i++)
            {
                if (string.Equals(avatars[i].id, slug, StringComparison.Ordinal))
                {
                    return avatars[i];
                }
            }

            return null;
        }

        AccessoryDefinition FindAccessoryById(string slug)
        {
            IReadOnlyList<AccessoryDefinition> accessories = LatestScan?.Accessories;
            if (accessories == null)
            {
                return null;
            }

            for (int i = 0; i < accessories.Count; i++)
            {
                if (string.Equals(accessories[i].id, slug, StringComparison.Ordinal))
                {
                    return accessories[i];
                }
            }

            return null;
        }

        DiyPropDefinition FindPropById(string slug)
        {
            IReadOnlyList<DiyPropDefinition> props = m_PropPlacer.AvailableProps;
            for (int i = 0; i < props.Count; i++)
            {
                if (string.Equals(props[i].id, slug, StringComparison.Ordinal))
                {
                    return props[i];
                }
            }

            return null;
        }

        void PaintUploadReview(HunyuanUploadReview review)
        {
            DiyAiUiLabels ai = m_Config.ai;
            PaintShadowedBox(new Rect(140f, 76f, 1000f, 568f), ColPaperWhite);
            PaintBox(new Rect(140f, 76f, 9f, 568f), ColTeal);
            PaintText(ResolveAiText(ai?.reviewTitle, "Review this upload"), new Rect(180f, 96f, 920f, 38f),
                24, ColNavy, TextAnchor.MiddleLeft);
            PaintWrappedText(ResolveAiText(ai?.reviewPrivacy,
                "The service below may retain your prompt and photo. Only submit pictures you may share. Esc cancels."),
                new Rect(180f, 137f, 920f, 60f), 16, ColInk, TextAnchor.MiddleLeft);
            PaintText(ResolveAiText(ai?.reviewGateway, "Destination"), new Rect(180f, 204f, 142f, 32f),
                15, ColTeal, TextAnchor.MiddleLeft);
            PaintWrappedText(review.Gateway, new Rect(322f, 198f, 778f, 46f), 15, ColNavy, TextAnchor.MiddleLeft);

            var picture = new Rect(180f, 284f, 204f, 181f);
            PaintBox(picture, ColCardBg);
            if (review.Preview != null)
            {
                PaintText(ResolveAiText(ai?.reviewImage, "Image without metadata"), new Rect(180f, 249f, 224f, 30f),
                    13, ColTeal, TextAnchor.MiddleLeft);
                GUI.DrawTexture(picture, review.Preview, ScaleMode.ScaleToFit);
                PaintText(review.ImageName, new Rect(180f, 466f, 210f, 20f), 12, ColInk, TextAnchor.MiddleLeft);
                PaintText($"{review.Preview.width} x {review.Preview.height}  /  {review.ImageBytes / 1024f:F1} KiB",
                    new Rect(180f, 486f, 210f, 20f), 12, ColTeal, TextAnchor.MiddleLeft);
            }
            else
            {
                PaintText(ResolveAiText(ai?.reviewNoImage, "No image"), picture, 14, ColRust, TextAnchor.MiddleCenter);
            }

            PaintText(ResolveAiText(ai?.promptLabel, "Prompt"), new Rect(410f, 249f, 690f, 30f),
                14, ColTeal, TextAnchor.MiddleLeft);
            PaintWrappedText(string.IsNullOrEmpty(review.Prompt) ? ResolveAiText(ai?.reviewNoPrompt, "No prompt") : review.Prompt,
                new Rect(410f, 284f, 690f, 222f), 14, ColInk, TextAnchor.UpperLeft);
            PaintWrappedText(ResolveAiText(ai?.reviewCost,
                "Uses your API key. Charges may apply. Cancelling after submission cannot undo an upload."),
                new Rect(180f, 509f, 920f, 42f), 15, ColRust, TextAnchor.MiddleCenter);
            PaintButton(ResolveAiText(ai?.reviewBack, "Back without uploading"), ReviewBackRect, false, 16);
            PaintButton(ResolveAiText(ai?.reviewConfirm, "Allow this upload once"), ReviewSendRect, true, 16);
        }

        void PaintAiGeneratorPanel()
        {
            DiyAiUiLabels ai = m_Config.ai;
            PaintBox(AiPanelBodyRect, ColCardBg);

            // Row 1: Target kind selector + 4 preset prompt chips.
            PaintText(
                ResolveAiText(ai?.kindLabel, "Kind"),
                new Rect(156f, 210f, 68f, 32f),
                13,
                ColNavy,
                TextAnchor.MiddleLeft);
            PaintButton(ResolveAiText(ai?.kindAvatar, "Avatar"), AiKindAvatarRect, m_AiKind == DiyPackageKind.Avatar, 13);
            PaintButton(ResolveAiText(ai?.kindAccessory, "Accessory"), AiKindAccessoryRect, m_AiKind == DiyPackageKind.Accessory, 13);
            PaintButton(ResolveAiText(ai?.kindProp, "Prop"), AiKindPropRect, m_AiKind == DiyPackageKind.Prop, 13);

            PaintBox(new Rect(508f, 214f, 2f, 24f), ColRule);
            PaintText(
                ResolveAiText(ai?.presetsLabel, "Presets"),
                new Rect(518f, 210f, 74f, 32f),
                13,
                ColRust,
                TextAnchor.MiddleLeft);

            DiyAiPresetPrompt[] presets = ai?.presetPrompts;
            if (presets != null)
            {
                int chipCount = Mathf.Min(5, presets.Length);
                for (int i = 0; i < chipCount; i++)
                {
                    DiyAiPresetPrompt preset = presets[i];
                    if (preset == null)
                    {
                        continue;
                    }

                    bool matched = string.Equals(m_AiSlug, preset.slug, StringComparison.Ordinal);
                    PaintButton(preset.label ?? preset.displayName ?? preset.slug, GetPresetChipRect(i), matched, 13);
                }
            }

            string pasteShort = ResolveAiText(ai?.pasteButton, "Paste");

            // Row 2: Slug + Display Name.
            PaintText(ResolveAiText(ai?.slugLabel, "Slug"), new Rect(156f, 250f, 84f, 34f), 13, ColNavy, TextAnchor.MiddleLeft);
            PaintInputBox(AiSlugInputRect, AiInputField.Slug, m_AiSlug, ResolveAiText(ai?.placeholderSlug, "slug"), wrapText: false);
            PaintButton(pasteShort, AiSlugPasteRect, selected: false, fontSize: 12);

            PaintText(ResolveAiText(ai?.displayNameLabel, "Name"), new Rect(652f, 250f, 84f, 34f), 13, ColNavy, TextAnchor.MiddleLeft);
            PaintInputBox(AiDisplayNameInputRect, AiInputField.DisplayName, m_AiDisplayName, ResolveAiText(ai?.placeholderDisplayName, "Display Name"), wrapText: false);
            PaintButton(pasteShort, AiDisplayNamePasteRect, selected: false, fontSize: 12);

            // Row 3: Prompt (multi-line wrap).
            PaintText(ResolveAiText(ai?.promptLabel, "Prompt"), new Rect(156f, 292f, 84f, 56f), 13, ColNavy, TextAnchor.MiddleLeft);
            PaintInputBox(AiPromptInputRect, AiInputField.Prompt, m_AiPrompt, ResolveAiText(ai?.placeholderPrompt, "Enter 3D prompt"), wrapText: true);
            PaintButton(pasteShort, AiPromptPasteRect, selected: false, fontSize: 12);
            PaintButton(ResolveAiText(ai?.clearFieldButton, "Clear"), AiPromptClearRect, selected: false, fontSize: 12);

            // Row 4: Optional Local Image Path.
            PaintText(ResolveAiText(ai?.imagePathLabel, "Image"), new Rect(156f, 356f, 84f, 34f), 13, ColNavy, TextAnchor.MiddleLeft);
            PaintInputBox(AiImageInputRect, AiInputField.LocalImagePath, m_AiLocalImagePath, ResolveAiText(ai?.placeholderImagePath, "Optional PNG/JPG path"), wrapText: false);
            PaintButton(pasteShort, AiImagePasteRect, selected: false, fontSize: 12);

            PaintBox(new Rect(156f, 398f, 976f, 2f), ColRule);

            // Row 5: Endpoint Base URL.
            PaintText(ResolveAiText(ai?.baseUrlLabel, "Base URL"), new Rect(156f, 408f, 84f, 34f), 13, ColNavy, TextAnchor.MiddleLeft);
            PaintInputBox(AiBaseUrlInputRect, AiInputField.BaseUrl, m_EndpointSettings.baseUrl, ResolveAiText(ai?.placeholderBaseUrl, "http(s)://..."), wrapText: false);
            PaintButton(pasteShort, AiBaseUrlPasteRect, selected: false, fontSize: 12);

            // Row 6: Masked API Key + Paste Key + Save Local Config (never displays raw API key).
            PaintText(ResolveAiText(ai?.apiKeyLabel, "API Key"), new Rect(156f, 450f, 84f, 34f), 13, ColNavy, TextAnchor.MiddleLeft);
            string maskedKey = HunyuanEndpointSettings.MaskKey(m_EndpointSettings.apiKey);
            PaintInputBox(
                AiApiKeyInputRect,
                AiInputField.ApiKey,
                maskedKey,
                ResolveAiText(ai?.apiKeyUnsetHint, "(Not set)"),
                wrapText: false);
            PaintButton(ResolveAiText(ai?.pasteKeyButton, "Paste Key"), AiApiKeyPasteRect, selected: false, fontSize: 13);
            PaintButton(ResolveAiText(ai?.saveEndpointButton, "Save Local"), AiSaveEndpointRect, selected: false, fontSize: 13);

            // Row 7: Generate + Cancel + Live Progress Bar.
            string genLabel = m_AiGenerating
                ? ResolveAiText(ai?.generatingButton, "Generating...")
                : ResolveAiText(ai?.generateButton, "Review upload");
            PaintButton(genLabel, AiGenerateButtonRect, selected: !m_AiGenerating, fontSize: 15);
            PaintCancelButton(ResolveAiText(ai?.cancelButton, "Cancel"), AiCancelButtonRect, enabled: m_AiGenerating);
            PaintAiProgressBox();
        }

        void PaintInputBox(Rect rect, AiInputField field, string displayValue, string placeholder, bool wrapText)
        {
            bool focused = m_ActiveField == field;
            bool hovered = rect.Contains(m_CursorLocal);
            PaintBox(rect, ColPaperWhite);
            PaintBox(new Rect(rect.x, rect.y, 4f, rect.height), focused ? ColTeal : (hovered ? ColGold : ColRule));

            if (focused)
            {
                PaintBox(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), ColTeal);
            }

            bool empty = string.IsNullOrEmpty(displayValue);
            string textToPaint = empty ? placeholder : displayValue;
            if (focused)
            {
                bool caretOn = Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.55f;
                textToPaint = empty ? (caretOn ? "|" : placeholder) : (caretOn ? displayValue + "|" : displayValue);
            }

            Color color = empty && !focused ? ColRust : ColInk;
            Rect inner = new Rect(rect.x + 10f, rect.y + 3f, rect.width - 16f, rect.height - 6f);
            if (wrapText)
            {
                PaintWrappedText(textToPaint, inner, 13, color, TextAnchor.UpperLeft);
            }
            else
            {
                PaintText(textToPaint, inner, 13, color, TextAnchor.MiddleLeft);
            }
        }

        void PaintCancelButton(string label, Rect rect, bool enabled)
        {
            if (!enabled)
            {
                PaintBox(rect, ColWheat);
                PaintText(label, rect, 14, ColRust, TextAnchor.MiddleCenter);
                return;
            }

            bool hovered = rect.Contains(m_CursorLocal);
            PaintBox(rect, hovered ? ColSealRed : ColAlertBg);
            PaintBox(new Rect(rect.x, rect.y, 4f, rect.height), ColSealRed);
            PaintText(label, rect, 14, hovered ? ColPaperWhite : ColSealRed, TextAnchor.MiddleCenter);
        }

        void PaintAiTabButton(string label, Rect rect, bool selected)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            Rect drawRect = pressed ? new Rect(rect.x, rect.y + 2f, rect.width, rect.height) : rect;

            Color bg = pressed ? ColSealRed : (selected || hovered ? ColTeal : ColWheat);
            PaintBox(drawRect, bg);
            PaintBox(new Rect(drawRect.x, drawRect.y, 4f, drawRect.height), selected ? ColGold : ColTeal);
            PaintText(label, drawRect, 14, selected || hovered || pressed ? ColPaperWhite : ColNavy, TextAnchor.MiddleCenter);
        }

        void PaintAiProgressBox()
        {
            PaintBox(AiProgressBoxRect, ColPaperWhite);
            Color accent = m_StatusIsError ? ColSealRed : (m_AiGenerating ? ColGold : ColTeal);
            PaintBox(new Rect(AiProgressBoxRect.x, AiProgressBoxRect.y, 5f, AiProgressBoxRect.height), accent);

            string caption = !string.IsNullOrEmpty(m_AiProgressText)
                ? m_AiProgressText
                : ResolveAiText(m_Config.ai?.activeInputHint, "Select any input box to type or click Paste.");
            PaintText(
                caption,
                new Rect(AiProgressBoxRect.x + 12f, AiProgressBoxRect.y + 4f, AiProgressBoxRect.width - 20f, 30f),
                13,
                m_StatusIsError ? ColSealRed : ColNavy,
                TextAnchor.MiddleLeft);

            Rect barTrack = new Rect(AiProgressBoxRect.x + 12f, AiProgressBoxRect.yMax - 10f, AiProgressBoxRect.width - 22f, 5f);
            PaintBox(barTrack, ColRule);

            float fillRatio = m_AiGenerating
                ? Mathf.Clamp01(m_AiProgressValue + 0.04f * Mathf.Sin(Time.unscaledTime * 3.5f))
                : Mathf.Clamp01(m_AiProgressValue);
            if (fillRatio > 0.001f)
            {
                PaintBox(new Rect(barTrack.x, barTrack.y, barTrack.width * fillRatio, barTrack.height), accent);
            }
        }

        static string ResolveAiText(string configured, string fallback)
        {
            return !string.IsNullOrWhiteSpace(configured) ? configured : fallback;
        }

        static Rect GetRowActionRect(int rowIndex, float rowWidth)
        {
            float y = 8f + rowIndex * (RowHeight + RowGap);
            Rect card = new Rect(8f, y, rowWidth, RowHeight);
            return new Rect(card.xMax - 172f, card.y + 13f, 158f, 38f);
        }

        void ReadPointerState(Mouse mouse)
        {
            if (mouse == null)
            {
                m_CursorLocal = Vector2.negativeInfinity;
                m_PointerHeld = false;
                m_PointerClicked = false;
                m_ScrollWheelDelta = 0f;
                return;
            }

            m_CursorLocal = PaperViewport.Local(mouse.position.ReadValue());
            m_PointerHeld = mouse.leftButton.isPressed;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                m_PressLocal = m_CursorLocal;
            }

            m_PointerClicked = mouse.leftButton.wasReleasedThisFrame;
            m_ScrollWheelDelta = mouse.scroll.ReadValue().y;
        }

        void HandleFallbackGuiEvent(Event ev)
        {
            if (m_AiDecision != null && ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            {
                m_AiDecision.TrySetResult(false);
                ev.Use();
                return;
            }

            Vector2 guiScreen = new Vector2(ev.mousePosition.x, Screen.height - ev.mousePosition.y);
            m_CursorLocal = PaperViewport.Local(guiScreen);
            m_ScrollWheelDelta = 0f;

            if (ev.type == EventType.ScrollWheel)
            {
                Rect viewport = ComputeListViewportRect();
                if (viewport.Contains(m_CursorLocal))
                {
                    float maxScroll = Mathf.Max(0f, ComputeCurrentTabContentHeight() - viewport.height);
                    m_ScrollY = Mathf.Clamp(m_ScrollY + ev.delta.y * 24f, 0f, maxScroll);
                    ev.Use();
                }
            }
            else if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                m_PointerHeld = true;
                m_PressLocal = m_CursorLocal;
            }
            else if (ev.type == EventType.MouseUp && ev.button == 0)
            {
                m_PointerHeld = false;
                m_PointerClicked = true;
                DispatchPointerClickAndScroll();
                m_PointerClicked = false;
            }
        }

        bool HitRect(Rect rect)
        {
            return m_PointerClicked && rect.Contains(m_CursorLocal) && rect.Contains(m_PressLocal);
        }

        void EnsureTextStyle()
        {
            if (m_TextStyle != null)
            {
                if (Paper.font != null && m_TextStyle.font != Paper.font)
                {
                    m_TextStyle.font = Paper.font;
                    if (m_WrapTextStyle != null)
                    {
                        m_WrapTextStyle.font = Paper.font;
                    }
                }

                return;
            }

            Font resolvedFont = Paper.font != null ? Paper.font : GUI.skin.font;
            m_TextStyle = new GUIStyle(GUI.skin.label)
            {
                font = resolvedFont,
                wordWrap = false,
                richText = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            m_WrapTextStyle = new GUIStyle(m_TextStyle)
            {
                wordWrap = true
            };
        }

        static void PaintBox(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void PaintShadowedBox(Rect rect, Color fillColor)
        {
            PaintBox(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), ColDropShadow);
            PaintBox(rect, fillColor);
        }

        void PaintText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            m_TextStyle.fontSize = fontSize;
            m_TextStyle.alignment = alignment;
            m_TextStyle.normal.textColor = color;
            GUI.Label(rect, text ?? "", m_TextStyle);
        }

        void PaintWrappedText(string text, Rect rect, int fontSize, Color color, TextAnchor alignment)
        {
            m_WrapTextStyle.fontSize = fontSize;
            m_WrapTextStyle.alignment = alignment;
            m_WrapTextStyle.normal.textColor = color;
            GUI.Label(rect, text ?? "", m_WrapTextStyle);
        }

        void PaintButton(string label, Rect rect, bool selected, int fontSize)
        {
            bool hovered = rect.Contains(m_CursorLocal);
            bool pressed = m_PointerHeld && hovered && rect.Contains(m_PressLocal);
            bool active = selected || hovered;
            Rect drawRect = pressed ? new Rect(rect.x, rect.y + 2f, rect.width, rect.height) : rect;

            PaintBox(drawRect, pressed ? ColSealRed : (active ? ColNavy : ColWheat));
            if (selected)
            {
                PaintBox(new Rect(drawRect.x, drawRect.y, 4f, drawRect.height), ColGold);
            }

            PaintText(label, drawRect, fontSize, active ? ColPaperWhite : ColInk, TextAnchor.MiddleCenter);
        }

        void PaintAlertTabButton(string label, Rect rect, bool selected, bool hasErrors)
        {
            if (!hasErrors)
            {
                PaintButton(label, rect, selected, 14);
                return;
            }

            bool hovered = rect.Contains(m_CursorLocal);
            PaintBox(rect, selected || hovered ? ColSealRed : ColAlertBg);
            PaintBox(new Rect(rect.x, rect.y, 4f, rect.height), selected ? ColGold : ColSealRed);
            PaintText(label, rect, 14, selected || hovered ? ColPaperWhite : ColSealRed, TextAnchor.MiddleCenter);
        }

        void PaintClippedButton(string label, Rect clipLocalRect, Rect clipViewport, bool selected, int fontSize)
        {
            Vector2 cursorInClip = new Vector2(
                m_CursorLocal.x - clipViewport.x,
                m_CursorLocal.y - clipViewport.y);
            Vector2 pressInClip = new Vector2(
                m_PressLocal.x - clipViewport.x,
                m_PressLocal.y - clipViewport.y);

            bool insideViewport = clipViewport.Contains(m_CursorLocal);
            bool hovered = insideViewport && clipLocalRect.Contains(cursorInClip);
            bool pressed = m_PointerHeld && hovered && clipLocalRect.Contains(pressInClip);
            bool active = selected || hovered;
            Rect drawRect = pressed
                ? new Rect(clipLocalRect.x, clipLocalRect.y + 2f, clipLocalRect.width, clipLocalRect.height)
                : clipLocalRect;

            PaintBox(drawRect, pressed ? ColSealRed : (active ? ColNavy : ColWheat));
            if (selected)
            {
                PaintBox(new Rect(drawRect.x, drawRect.y, 4f, drawRect.height), ColGold);
            }

            PaintText(label, drawRect, fontSize, active ? ColPaperWhite : ColInk, TextAnchor.MiddleCenter);
        }

        static Color ParseHex(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color c))
            {
                return c;
            }

            return Color.white;
        }
    }
}
