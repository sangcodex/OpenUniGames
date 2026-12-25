using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Paper;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

internal sealed class CatAtelierPage : IDisposable
{
    const int PreviewLayer = 29;
    const int PreviewSize = 384;
    const int RosterPageSize = 4;
    const int DrawerCount = 7;

    const string Berry = "af3326";
    const string Petrol = "226369";
    const string Buckram = "864c34";
    const string Ghost = "f6e5c2";
    const string BrassInk = "bc8936";

    static readonly Vector3 StageOrigin = new(0f, -240f, 0f);
    static readonly Rect PreviewRect = new(96f, 136f, 352f, 352f);
    static readonly Rect CloseHeaderRect = new(1068f, 56f, 124f, 44f);
    static readonly Rect RotLeftRect = new(88f, 504f, 72f, 38f);
    static readonly Rect RotRightRect = new(166f, 504f, 72f, 38f);
    static readonly Rect PoseBtnRect = new(244f, 504f, 102f, 38f);
    static readonly Rect RandomBtnRect = new(352f, 504f, 104f, 38f);

    static readonly Rect SaveBtnRect = new(474f, 612f, 172f, 44f);
    static readonly Rect EquipBtnRect = new(656f, 612f, 172f, 44f);
    static readonly Rect CopyBtnRect = new(838f, 612f, 172f, 44f);
    static readonly Rect CloseFooterRect = new(1020f, 612f, 172f, 44f);

    static readonly Rect PrivacyAcceptRect = new(688f, 452f, 290f, 50f);
    static readonly Rect PhotoPathFieldRect = new(498f, 250f, 670f, 44f);
    static readonly Rect PhotoImportBtnRect = new(498f, 312f, 214f, 46f);
    static readonly Rect PhotoPasteBtnRect = new(724f, 312f, 214f, 46f);
    static readonly Rect PhotoClearBtnRect = new(950f, 312f, 218f, 46f);

    static readonly Rect ImportCodeFieldRect = new(494f, 144f, 464f, 42f);
    static readonly Rect ImportCodeBtnRect = new(968f, 144f, 204f, 42f);
    static readonly Rect ImportPasteBtnRect = new(494f, 198f, 224f, 38f);
    static readonly Rect ImportCopyCurrentRect = new(730f, 198f, 228f, 38f);
    static readonly Rect RosterPrevRect = new(1056f, 278f, 54f, 30f);
    static readonly Rect RosterNextRect = new(1118f, 278f, 54f, 30f);

    static readonly Rect RemarkFieldRect = new(622f, 304f, 544f, 40f);

    static readonly string[] PawTags = { "FL", "FR", "HL", "HR" };
    static readonly string[] BibTags = { "0", "1", "2", "3" };
    static readonly string[] EyeShapeTags = { "0", "1", "2", "3" };
    static readonly string[] NoseTags = { "0", "1" };
    static readonly string[] MarkTags = { "0", "1", "2", "3" };
    static readonly string[] DrawerTags = { "01", "02", "03", "04", "05", "06", "07" };
    static readonly string[] HauntTags = { "01", "02", "03", "04" };

    readonly Dictionary<string, Texture2D> textures = new(StringComparer.Ordinal);
    readonly System.Random rng = new();

    ExploreJournal ui;
    GUIStyle labelStyle;
    GUIStyle fieldStyle;

    Transform stageRoot;
    RenderTexture previewRt;
    Camera previewCam;
    CatPaperActor previewActor;

    bool isOpen;
    bool disposed;
    int activeTab; // 0=Craft, 1=Photo, 2=Import/Roster
    int craftDrawer; // 0..6
    bool privacyAccepted;

    // Working recipe fields
    byte baseStock = 1;
    CatCoatPattern pattern = CatCoatPattern.GingerWhiteBangs;
    byte secondaryStock;
    byte pawMask = 0x0F;
    byte bibStyle = 1;
    byte pawPadInk;
    byte eyeLeft;
    byte eyeRight;
    byte eyeShape;
    byte noseInk;
    byte beautyMark;
    CatEarSwitch ear = CatEarSwitch.IntactPointed;
    CatTailStyle tail = CatTailStyle.LongStraight;
    byte keepsake;
    CatTemperament temperament = CatTemperament.Greeter;
    CatMascotStatus mascotStatus = CatMascotStatus.Active;
    byte hauntDay = 255;
    byte hauntDusk = 255;
    byte hauntNight = 255;
    byte hauntRain = 255;
    byte nickPrefix = 16;
    byte nickStem;
    bool activeInCampus = true;

    // Campus & haunt lookup caches
    ushort[] campusIds = Array.Empty<ushort>();
    string[] campusNames = Array.Empty<string>();
    string[] campusScenes = Array.Empty<string>();
    int campusSlot;
    string[] currentCampusSites = Array.Empty<string>();
    readonly string[] cachedHauntLabels = new string[4];

    // Text buffers (populated by IMGUI field, consumed in Input)
    string remarkText = "";
    string photoPathText = "";
    string importCodeText = "";
    bool textFieldFocused;
    bool pendingBlur;

    // Cached display strings (zero computation in Draw)
    string cachedNickname = "";
    string cachedCanonicalCode = "";
    string cachedCampusName = "";
    string statusMessage = "";
    bool statusIsError;
    bool hasLastEstimate;
    CatPhotoEstimate lastEstimate;

    // Cached roster list
    CatRoster.Entry[] rosterEntries = Array.Empty<CatRoster.Entry>();
    string[] rosterNames = Array.Empty<string>();
    string[] rosterCampusLabels = Array.Empty<string>();
    int rosterPage;

    // Preview turntable state
    float previewYaw;
    float targetYaw;
    float gaitPhase;
    int poseMode; // 0=Idle, 1=Sit, 2=Startled, 3=Walk
    bool draggingPreview;
    float lastDragX;

    internal void Open()
    {
        if (disposed) return;
        ReleaseStage();
        isOpen = true;
        activeTab = 0;
        craftDrawer = 0;
        privacyAccepted = false;
        statusMessage = "";
        statusIsError = false;
        hasLastEstimate = false;
        previewYaw = 14f;
        targetYaw = 14f;
        poseMode = 0;
        gaitPhase = 0f;
        draggingPreview = false;

        ui ??= new ExploreJournal();
        EnsureCampusesLoaded();
        LoadInitialWorkingCat();
        CreatePreviewStage();
        RefreshCampusSites();
        RefreshRosterCache();
        RebuildDerivedStrings();
        ApplyPreviewActorVisual();
        RenderPreview(0.016f);

        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    void OnSceneUnloaded(Scene scene) => Dispose();

    void EnsureCampusesLoaded()
    {
        CampusServices.At(0);
        int count = CampusServices.Count;
        campusIds = new ushort[count];
        campusNames = new string[count];
        campusScenes = new string[count];
        for (int i = 0; i < count; i++)
        {
            var svc = CampusServices.At(i);
            campusScenes[i] = svc.scene;
            campusNames[i] = svc.Name;
            campusIds[i] = CatCodec.CampusIdForScene(svc.scene);
        }
    }

    void LoadInitialWorkingCat()
    {
        var profile = PlayerProfile.Current;
        if (profile.TryGetCustomCat(out var frame) && frame.Version == CatCodec.CurrentVersion)
        {
            LoadFromFrame(in frame);
            if (CatRoster.Current.TryFind(profile.customCatFrame, out var entry))
            {
                remarkText = entry.localRemark ?? "";
                activeInCampus = entry.active;
            }
            return;
        }

        ApplyVisualToFields(CatVisualCore.DefaultGinger());
        temperament = CatTemperament.Greeter;
        mascotStatus = CatMascotStatus.Active;
        campusSlot = 0;
        hauntDay = hauntDusk = hauntNight = hauntRain = 255;
        nickPrefix = 16;
        nickStem = 0;
        EnsureAllowedNickname(1);
        remarkText = "";
        activeInCampus = true;
    }

    void LoadFromFrame(in CatFrame frame)
    {
        ApplyVisualToFields(frame.Visual);
        temperament = frame.Temperament;
        mascotStatus = frame.Status;
        hauntDay = frame.HauntDay;
        hauntDusk = frame.HauntDusk;
        hauntNight = frame.HauntNight;
        hauntRain = frame.HauntRain;
        nickPrefix = frame.NickPrefixId;
        nickStem = frame.NickStemId;
        EnsureAllowedNickname(1);

        int slot = Array.IndexOf(campusIds, frame.CampusId);
        campusSlot = slot >= 0 ? slot : 0;
    }

    void ApplyVisualToFields(CatVisualCore core)
    {
        baseStock = core.BaseStock;
        pattern = core.Pattern;
        secondaryStock = core.SecondaryStock;
        pawMask = core.PawMask;
        bibStyle = core.BibStyle;
        pawPadInk = core.PawPadInk;
        eyeLeft = core.EyeLeft;
        eyeRight = core.EyeRight;
        eyeShape = core.EyeShape;
        noseInk = core.NoseInk;
        beautyMark = core.BeautyMark;
        ear = core.Ear;
        tail = core.Tail;
        keepsake = core.Keepsake < CatAtelierText.KnownKeepsakeCount ? core.Keepsake : (byte)0;
    }

    CatVisualCore BuildVisual() => new(
        baseStock,
        pattern,
        pattern == CatCoatPattern.Solid ? (byte)0 : secondaryStock,
        pawMask,
        bibStyle,
        pawPadInk,
        eyeLeft,
        eyeRight,
        eyeShape,
        noseInk,
        beautyMark,
        ear,
        tail,
        keepsake);

    CatFrame BuildFrame()
    {
        ushort cid = campusIds.Length > 0 ? campusIds[Clamp(campusSlot, 0, campusIds.Length - 1)] : (ushort)1;
        byte palette = (byte)(cid & 0x07);
        byte motif = (byte)((cid >> 1) & 0x07);
        return CatFrame.Create(
            cid,
            palette,
            motif,
            BuildVisual(),
            temperament,
            mascotStatus,
            hauntDay,
            hauntDusk,
            hauntNight,
            hauntRain,
            nickPrefix,
            nickStem);
    }

    void CreatePreviewStage()
    {
        stageRoot = Group(null, StageOrigin.x, StageOrigin.y, StageOrigin.z, "CatAtelierPreviewStage");

        previewRt = new RenderTexture(PreviewSize, PreviewSize, 16, RenderTextureFormat.ARGB32)
        {
            name = "CatAtelierPreviewRT",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        previewRt.Create();

        var camNode = Group(stageRoot, 0f, .86f, -3.15f, "CatAtelierPreviewCamera");
        camNode.LookAt(StageOrigin + new Vector3(0f, .76f, 0f));
        previewCam = camNode.gameObject.AddComponent<Camera>();
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = Dye(Ghost);
        previewCam.fieldOfView = 30f;
        previewCam.nearClipPlane = .1f;
        previewCam.farClipPlane = 20f;
        previewCam.allowHDR = false;
        previewCam.allowMSAA = false;
        previewCam.cullingMask = 1 << PreviewLayer;
        previewCam.renderingPath = RenderingPath.Forward;
        previewCam.targetTexture = previewRt;
        previewCam.enabled = false;

        var keyLight = Group(stageRoot, 0f, 3f, -2f, "CatAtelierKeyLight").gameObject.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.transform.rotation = Quaternion.Euler(34f, 26f, 0f);
        keyLight.color = Dye("fff5e0");
        keyLight.intensity = 1.18f;
        keyLight.shadows = LightShadows.None;
        keyLight.cullingMask = 1 << PreviewLayer;

        var rimLight = Group(stageRoot, 0f, 2f, 2f, "CatAtelierRimLight").gameObject.AddComponent<Light>();
        rimLight.type = LightType.Directional;
        rimLight.transform.rotation = Quaternion.Euler(20f, 162f, 0f);
        rimLight.color = Dye("e0eff5");
        rimLight.intensity = .44f;
        rimLight.shadows = LightShadows.None;
        rimLight.cullingMask = 1 << PreviewLayer;

        previewActor = new CatPaperActor(stageRoot, BuildVisual(), isHero: true, goldenMemorial: mascotStatus == CatMascotStatus.ForeverOnPaper);
        previewActor.SetLayer(PreviewLayer);
    }

    void ApplyPreviewActorVisual()
    {
        if (previewActor == null) return;
        previewActor.ApplyVisual(BuildVisual(), mascotStatus == CatMascotStatus.ForeverOnPaper);
        previewActor.SetLayer(PreviewLayer);
    }

    void RenderPreview(float dt)
    {
        if (previewActor == null || !previewCam || !previewRt) return;
        if (!previewRt.IsCreated()) previewRt.Create();
        if (!draggingPreview)
            previewYaw = LerpAngle(previewYaw, targetYaw, Clamp01(dt * 8f));
        if (poseMode == 3)
            gaitPhase = Repeat(gaitPhase + dt * 5.2f, PI * 2f);
        previewActor.SetPose(
            StageOrigin,
            Quaternion.Euler(0f, previewYaw, 0f),
            gaitPhase,
            dt,
            previewCam.transform.position,
            sitting: poseMode == 1,
            startled: poseMode == 2);
        previewCam.Render();
    }

    void RefreshCampusSites()
    {
        currentCampusSites = Array.Empty<string>();
        if (campusScenes.Length == 0) return;
        string scene = campusScenes[Clamp(campusSlot, 0, campusScenes.Length - 1)];
        try
        {
            if (scene == "Xiasha")
            {
                currentCampusSites = Campus.Names ?? Array.Empty<string>();
            }
            else
            {
                var sheet = CampusSheet.Read(scene);
                if (sheet?.sites != null)
                {
                    int len = Min(sheet.sites.Length, 254);
                    currentCampusSites = new string[len];
                    for (int i = 0; i < len; i++)
                    {
                        var site = sheet.sites[i];
                        currentCampusSites[i] = site != null && !string.IsNullOrWhiteSpace(site.Label)
                            ? site.Label
                            : (site?.id ?? i.ToString());
                    }
                }
            }
        }
        catch (Exception)
        {
            currentCampusSites = Array.Empty<string>();
        }
        ClampHauntsToCampus();
        RefreshHauntLabels();
    }

    void ClampHauntsToCampus()
    {
        int max = currentCampusSites.Length;
        if (hauntDay != 255 && hauntDay >= max) hauntDay = 255;
        if (hauntDusk != 255 && hauntDusk >= max) hauntDusk = 255;
        if (hauntNight != 255 && hauntNight >= max) hauntNight = 255;
        if (hauntRain != 255 && hauntRain >= max) hauntRain = 255;
    }

    void RefreshHauntLabels()
    {
        var text = CatAtelierText.Text;
        string roam = text.statuses[0];
        cachedHauntLabels[0] = HauntName(hauntDay, roam);
        cachedHauntLabels[1] = HauntName(hauntDusk, roam);
        cachedHauntLabels[2] = HauntName(hauntNight, roam);
        cachedHauntLabels[3] = HauntName(hauntRain, roam);
    }

    string HauntName(byte siteIndex, string roam)
    {
        if (siteIndex == 255 || siteIndex >= currentCampusSites.Length) return roam;
        return currentCampusSites[siteIndex];
    }

    void RebuildDerivedStrings()
    {
        var frame = BuildFrame();
        cachedNickname = CatNicknameTable.Format(nickPrefix, nickStem);
        cachedCanonicalCode = CatCodec.Encode(in frame);
        cachedCampusName = campusNames.Length > 0 ? campusNames[Clamp(campusSlot, 0, campusNames.Length - 1)] : "";
        RefreshHauntLabels();
    }

    void RefreshRosterCache()
    {
        rosterEntries = CatRoster.Current.Entries;
        rosterNames = new string[rosterEntries.Length];
        rosterCampusLabels = new string[rosterEntries.Length];
        for (int i = 0; i < rosterEntries.Length; i++)
        {
            rosterNames[i] = CatRoster.Current.DisplayName(rosterEntries[i]);
            var level = CatCodec.TryDecode(rosterEntries[i].frame, out var f, out _);
            if (level < FrameDegradeLevel.L4_FutureMajorEnvelope)
            {
                int slot = Array.IndexOf(campusIds, f.CampusId);
                rosterCampusLabels[i] = slot >= 0 ? campusNames[slot] : "#" + f.CampusId;
            }
            else
            {
                rosterCampusLabels[i] = "";
            }
        }
        int totalPages = Max(1, (rosterEntries.Length + RosterPageSize - 1) / RosterPageSize);
        rosterPage = Clamp(rosterPage, 0, totalPages - 1);
    }

    void EnsureAllowedNickname(int dir)
    {
        int step = dir >= 0 ? 1 : -1;
        for (int tries = 0; tries < CatNicknameTable.StemCount; tries++)
        {
            if (CatNicknameTable.IsAllowed(nickPrefix, nickStem)) return;
            nickStem = (byte)((nickStem + step + CatNicknameTable.StemCount) % CatNicknameTable.StemCount);
        }
        for (int p = 0; p < CatNicknameTable.PrefixCount; p++)
        {
            byte cand = (byte)((nickPrefix + p) % CatNicknameTable.PrefixCount);
            if (CatNicknameTable.IsAllowed(cand, nickStem))
            {
                nickPrefix = cand;
                return;
            }
        }
    }

    void RandomizeCat()
    {
        byte stock = (byte)rng.Next(CatStockPalette.Count);
        if (stock == CatStockPalette.TealMossIndex) stock = 1;
        baseStock = stock;
        pattern = (CatCoatPattern)rng.Next(12);
        secondaryStock = pattern == CatCoatPattern.Solid ? (byte)0 : (byte)rng.Next(8);
        pawMask = (byte)rng.Next(16);
        bibStyle = (byte)rng.Next(4);
        pawPadInk = (byte)rng.Next(2);
        eyeLeft = (byte)rng.Next(4);
        eyeRight = rng.Next(5) == 0 ? (byte)rng.Next(4) : eyeLeft;
        eyeShape = (byte)rng.Next(4);
        noseInk = (byte)rng.Next(2);
        beautyMark = (byte)rng.Next(4);
        ear = (CatEarSwitch)rng.Next(5);
        tail = (CatTailStyle)rng.Next(6);
        keepsake = (byte)rng.Next(CatAtelierText.KnownKeepsakeCount);
        temperament = (CatTemperament)rng.Next(4);
        mascotStatus = CatMascotStatus.Active;
        nickPrefix = (byte)rng.Next(CatNicknameTable.PrefixCount);
        nickStem = (byte)rng.Next(CatNicknameTable.StemCount);
        EnsureAllowedNickname(1);
        ApplyPreviewActorVisual();
        RebuildDerivedStrings();
        SetStatus("", false);
    }

    void SetStatus(string message, bool error)
    {
        statusMessage = message ?? "";
        statusIsError = error;
    }

    internal bool Input(Keyboard keys)
    {
        if (!isOpen || disposed) return true;
        ui.Read(TouchDeck.Pointer);

        bool typing = TouchEntry.Busy || textFieldFocused;
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (textFieldFocused)
                {
                    pendingBlur = true;
                    textFieldFocused = false;
                    return false;
                }
                return true;
            }
            if (!typing)
            {
                if (keys.qKey.isPressed) { targetYaw = Repeat(targetYaw - 110f * Time.unscaledDeltaTime, 360f); previewYaw = targetYaw; }
                if (keys.eKey.isPressed) { targetYaw = Repeat(targetYaw + 110f * Time.unscaledDeltaTime, 360f); previewYaw = targetYaw; }
                if (keys.rKey.wasPressedThisFrame && activeTab == 0) RandomizeCat();
            }
        }

        // Turntable drag on preview frame
        if (ui.Held)
        {
            if (!draggingPreview && PreviewRect.Contains(ui.Press))
            {
                draggingPreview = true;
                lastDragX = ui.Cursor.x;
            }
            else if (draggingPreview)
            {
                float dx = ui.Cursor.x - lastDragX;
                lastDragX = ui.Cursor.x;
                previewYaw = Repeat(previewYaw - dx * .65f, 360f);
                targetYaw = previewYaw;
            }
        }
        else
        {
            draggingPreview = false;
        }

        if (ui.Hit(CloseHeaderRect)) return true;

        // Top 3 tabs
        for (int i = 0; i < 3; i++)
        {
            if (ui.Hit(TopTabRect(i)))
            {
                activeTab = i;
                SetStatus("", false);
                if (activeTab == 2) RefreshRosterCache();
                break;
            }
        }

        // Preview controls
        if (ui.Hit(RotLeftRect)) targetYaw = Repeat(targetYaw - 45f, 360f);
        if (ui.Hit(RotRightRect)) targetYaw = Repeat(targetYaw + 45f, 360f);
        if (ui.Hit(PoseBtnRect)) poseMode = (poseMode + 1) % 4;
        if (ui.Hit(RandomBtnRect)) RandomizeCat();

        bool exitRequested = false;
        if (activeTab == 0) exitRequested = InputCraft();
        else if (activeTab == 1) InputPhoto();
        else InputImportAndRoster();

        RenderPreview(Min(.05f, Time.unscaledDeltaTime));
        return exitRequested;
    }

    bool InputCraft()
    {
        bool changed = false;

        for (int i = 0; i < DrawerCount; i++)
        {
            if (ui.Hit(DrawerTabRect(i)))
            {
                craftDrawer = i;
                if (i == 4) targetYaw = 140f;
                else if (i == 3) targetYaw = 0f;
                break;
            }
        }

        switch (craftDrawer)
        {
            case 0:
                for (int i = 0; i < CatStockPalette.Count; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 186f, 164f, 82f, 10f, 10f)))
                    {
                        baseStock = (byte)i;
                        changed = true;
                    }
                }
                break;

            case 1:
                for (int i = 0; i < 12; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 186f, 164f, 64f, 10f, 10f)))
                    {
                        pattern = (CatCoatPattern)i;
                        if (pattern == CatCoatPattern.Solid) secondaryStock = 0;
                        changed = true;
                    }
                }
                if (pattern != CatCoatPattern.Solid)
                {
                    for (int s = 0; s < 8; s++)
                    {
                        if (ui.Hit(GridCell(s, 4, 496f, 434f, 164f, 58f, 10f, 10f)))
                        {
                            secondaryStock = (byte)s;
                            changed = true;
                        }
                    }
                }
                break;

            case 2:
                for (int i = 0; i < 4; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 204f, 164f, 62f, 10f, 10f)))
                    {
                        pawMask ^= (byte)(1 << i);
                        changed = true;
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 326f, 164f, 62f, 10f, 10f)))
                    {
                        bibStyle = (byte)i;
                        changed = true;
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    if (ui.Hit(GridCell(i, 2, 496f, 448f, 332f, 62f, 14f, 10f)))
                    {
                        pawPadInk = (byte)i;
                        changed = true;
                    }
                }
                break;

            case 3:
                for (int i = 0; i < 4; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 198f, 164f, 54f, 10f, 8f)))
                    {
                        eyeLeft = (byte)i;
                        changed = true;
                    }
                    if (ui.Hit(GridCell(i, 4, 496f, 286f, 164f, 54f, 10f, 8f)))
                    {
                        eyeRight = (byte)i;
                        changed = true;
                    }
                    if (ui.Hit(GridCell(i, 4, 496f, 374f, 164f, 50f, 10f, 8f)))
                    {
                        eyeShape = (byte)i;
                        changed = true;
                    }
                    if (ui.Hit(GridCell(i, 4, 496f, 460f, 164f, 46f, 10f, 8f)))
                    {
                        beautyMark = (byte)i;
                        changed = true;
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    if (ui.Hit(GridCell(i, 2, 496f, 532f, 332f, 44f, 14f, 8f)))
                    {
                        noseInk = (byte)i;
                        changed = true;
                    }
                }
                break;

            case 4:
                for (int i = 0; i < 5; i++)
                {
                    if (ui.Hit(GridCell(i, 3, 496f, 196f, 220f, 58f, 10f, 10f)))
                    {
                        ear = (CatEarSwitch)i;
                        targetYaw = 0f;
                        changed = true;
                    }
                }
                for (int i = 0; i < 6; i++)
                {
                    if (ui.Hit(GridCell(i, 3, 496f, 362f, 220f, 64f, 10f, 10f)))
                    {
                        tail = (CatTailStyle)i;
                        targetYaw = 140f;
                        changed = true;
                    }
                }
                break;

            case 5:
                for (int i = 0; i < CatAtelierText.KnownKeepsakeCount; i++)
                {
                    if (ui.Hit(GridCell(i, 3, 496f, 196f, 220f, 58f, 10f, 10f)))
                    {
                        keepsake = (byte)i;
                        changed = true;
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    if (ui.Hit(GridCell(i, 4, 496f, 356f, 164f, 58f, 10f, 10f)))
                    {
                        temperament = (CatTemperament)i;
                        changed = true;
                    }
                }
                for (int i = 0; i < 3; i++)
                {
                    if (ui.Hit(GridCell(i, 3, 496f, 456f, 220f, 58f, 10f, 10f)))
                    {
                        mascotStatus = (CatMascotStatus)i;
                        changed = true;
                    }
                }
                break;

            case 6:
                if (ui.Hit(new Rect(622f, 196f, 48f, 40f))) { StepPrefix(-1); changed = true; }
                if (ui.Hit(new Rect(832f, 196f, 48f, 40f))) { StepPrefix(1); changed = true; }
                if (ui.Hit(new Rect(896f, 196f, 48f, 40f))) { StepStem(-1); changed = true; }
                if (ui.Hit(new Rect(1118f, 196f, 48f, 40f))) { StepStem(1); changed = true; }
                if (ui.Hit(new Rect(622f, 248f, 128f, 38f))) { StepPrefix(-8); changed = true; }
                if (ui.Hit(new Rect(756f, 248f, 124f, 38f))) { StepPrefix(8); changed = true; }
                if (ui.Hit(new Rect(896f, 248f, 132f, 38f))) { StepStem(-8); changed = true; }
                if (ui.Hit(new Rect(1034f, 248f, 132f, 38f))) { StepStem(8); changed = true; }

                if (ui.Hit(new Rect(622f, 362f, 48f, 40f))) { StepCampus(-1); changed = true; }
                if (ui.Hit(new Rect(998f, 362f, 48f, 40f))) { StepCampus(1); changed = true; }
                if (ui.Hit(new Rect(1056f, 362f, 110f, 40f))) { activeInCampus = !activeInCampus; }

                for (int h = 0; h < 4; h++)
                {
                    int col = h & 1;
                    int row = h >> 1;
                    float x = 496f + col * 342f;
                    float y = 428f + row * 68f;
                    if (ui.Hit(new Rect(x + 62f, y + 8f, 44f, 40f))) { StepHaunt(h, -1); changed = true; }
                    if (ui.Hit(new Rect(x + 286f, y + 8f, 44f, 40f))) { StepHaunt(h, 1); changed = true; }
                }
                break;
        }

        if (changed)
        {
            ApplyPreviewActorVisual();
            RebuildDerivedStrings();
        }

        if (ui.Hit(SaveBtnRect)) SaveWorkingCat(false);
        if (ui.Hit(EquipBtnRect)) SaveWorkingCat(true);
        if (ui.Hit(CopyBtnRect))
        {
            GUIUtility.systemCopyBuffer = cachedCanonicalCode;
            SetStatus(CatAtelierText.Text.codeCopied, false);
        }
        if (ui.Hit(CloseFooterRect)) return true;

        return false;
    }

    void StepPrefix(int delta)
    {
        for (int tries = 0; tries < CatNicknameTable.PrefixCount; tries++)
        {
            nickPrefix = (byte)((nickPrefix + delta + CatNicknameTable.PrefixCount * 4) % CatNicknameTable.PrefixCount);
            if (CatNicknameTable.IsAllowed(nickPrefix, nickStem)) return;
            delta = delta >= 0 ? 1 : -1;
        }
    }

    void StepStem(int delta)
    {
        for (int tries = 0; tries < CatNicknameTable.StemCount; tries++)
        {
            nickStem = (byte)((nickStem + delta + CatNicknameTable.StemCount * 4) % CatNicknameTable.StemCount);
            if (CatNicknameTable.IsAllowed(nickPrefix, nickStem)) return;
            delta = delta >= 0 ? 1 : -1;
        }
    }

    void StepCampus(int delta)
    {
        if (campusIds.Length == 0) return;
        campusSlot = (campusSlot + delta + campusIds.Length) % campusIds.Length;
        RefreshCampusSites();
    }

    void StepHaunt(int slot, int delta)
    {
        int count = currentCampusSites.Length;
        byte cur = slot switch
        {
            0 => hauntDay,
            1 => hauntDusk,
            2 => hauntNight,
            _ => hauntRain
        };
        int idx = cur == 255 || cur >= count ? count : cur;
        int total = count + 1;
        int next = (idx + delta + total) % total;
        byte val = next == count ? (byte)255 : (byte)next;
        switch (slot)
        {
            case 0: hauntDay = val; break;
            case 1: hauntDusk = val; break;
            case 2: hauntNight = val; break;
            default: hauntRain = val; break;
        }
        RefreshHauntLabels();
    }

    void SaveWorkingCat(bool equipAsAvatar)
    {
        var text = CatAtelierText.Text;
        RebuildDerivedStrings();
        if (!CatRoster.Current.TryAddOrUpdate(cachedCanonicalCode, remarkText, activeInCampus, out string err))
        {
            SetStatus(string.IsNullOrEmpty(err) ? text.saveError : err, true);
            return;
        }
        RefreshRosterCache();

        if (equipAsAvatar)
        {
            var profile = PlayerProfile.Current;
            string readerName = PlayerProfile.Valid(profile.id) ? profile.id : MenuText.Text.guest;
            if (!profile.Save(readerName, profile.model, profile.equipped, cachedCanonicalCode))
            {
                SetStatus(Edition.Text.writeError, true);
                return;
            }
            PlayerProfile.Current.RefreshCustomLabel();
            SetStatus(text.btnEquip + "  ·  " + cachedNickname, false);
            return;
        }

        if (string.Equals(PlayerProfile.Current.customCatFrame, cachedCanonicalCode, StringComparison.Ordinal))
            PlayerProfile.Current.RefreshCustomLabel();
        SetStatus(text.savedOk, false);
    }

    void InputPhoto()
    {
        if (!privacyAccepted)
        {
            if (ui.Hit(PrivacyAcceptRect))
            {
                privacyAccepted = true;
                SetStatus("", false);
            }
            return;
        }

        if (ui.Hit(PhotoImportBtnRect))
        {
            string targetPath = CleanFilePath(photoPathText);
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath))
            {
                string picked = UnityEditor.EditorUtility.OpenFilePanel(CatAtelierText.Text.btnImportPhoto, "", "png,jpg,jpeg");
                if (!string.IsNullOrEmpty(picked))
                {
                    photoPathText = picked;
                    targetPath = picked;
                }
            }
#endif
            if (string.IsNullOrEmpty(targetPath))
            {
                string clip = CleanFilePath(GUIUtility.systemCopyBuffer);
                if (!string.IsNullOrEmpty(clip) && File.Exists(clip))
                {
                    photoPathText = clip;
                    targetPath = clip;
                }
            }
            TryExtractPhotoFromPath(targetPath);
        }

        if (ui.Hit(PhotoPasteBtnRect))
        {
            string clip = CleanFilePath(GUIUtility.systemCopyBuffer);
            if (!string.IsNullOrEmpty(clip))
            {
                photoPathText = clip;
                if (File.Exists(clip)) TryExtractPhotoFromPath(clip);
            }
        }

        if (ui.Hit(PhotoClearBtnRect))
        {
            photoPathText = "";
            SetStatus("", false);
        }
    }

    void TryExtractPhotoFromPath(string path)
    {
        var text = CatAtelierText.Text;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            SetStatus(text.photoError, true);
            return;
        }

        byte[] rawBytes = null;
        try
        {
            var info = new FileInfo(path);
            if (info.Length <= 0 || info.Length > CatPhotoExtractor.MaxImageBytes)
            {
                SetStatus(text.photoError, true);
                return;
            }
            rawBytes = File.ReadAllBytes(path);
            if (!CatPhotoExtractor.TryExtractFromEncodedImage(rawBytes, out var estimate))
            {
                SetStatus(text.photoError, true);
                return;
            }
            lastEstimate = estimate;
            hasLastEstimate = true;
            ApplyVisualToFields(estimate.Core);
            ApplyPreviewActorVisual();
            RebuildDerivedStrings();
            activeTab = 0;
            craftDrawer = 0;
            targetYaw = 14f;
            SetStatus(text.stocks[baseStock] + "  ·  " + text.patterns[(int)pattern] + "  ·  " + text.ears[(int)ear], false);
        }
        catch (Exception)
        {
            SetStatus(text.photoError, true);
        }
        finally
        {
            if (rawBytes != null) Array.Clear(rawBytes, 0, rawBytes.Length);
        }
    }

    static string CleanFilePath(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim();
        if (s.Length >= 2 && ((s[0] == '"' && s[s.Length - 1] == '"') || (s[0] == '\'' && s[s.Length - 1] == '\'')))
            s = s.Substring(1, s.Length - 2).Trim();
        return s;
    }

    void InputImportAndRoster()
    {
        var text = CatAtelierText.Text;
        if (ui.Hit(ImportCodeBtnRect))
        {
            string candidate = string.IsNullOrWhiteSpace(importCodeText) ? GUIUtility.systemCopyBuffer : importCodeText;
            ImportShortCode(candidate);
        }
        if (ui.Hit(ImportPasteBtnRect))
        {
            string clip = (GUIUtility.systemCopyBuffer ?? "").Trim();
            if (!string.IsNullOrEmpty(clip))
            {
                importCodeText = clip;
                ImportShortCode(clip);
            }
        }
        if (ui.Hit(ImportCopyCurrentRect))
        {
            GUIUtility.systemCopyBuffer = cachedCanonicalCode;
            SetStatus(text.codeCopied, false);
        }

        int totalPages = Max(1, (rosterEntries.Length + RosterPageSize - 1) / RosterPageSize);
        if (ui.Hit(RosterPrevRect) && totalPages > 1)
            rosterPage = (rosterPage + totalPages - 1) % totalPages;
        if (ui.Hit(RosterNextRect) && totalPages > 1)
            rosterPage = (rosterPage + 1) % totalPages;

        int start = rosterPage * RosterPageSize;
        int end = Min(rosterEntries.Length, start + RosterPageSize);
        for (int i = start; i < end; i++)
        {
            int row = i - start;
            float y = 324f + row * 66f;
            var entry = rosterEntries[i];

            if (ui.Hit(new Rect(492f, y, 286f, 54f)))
            {
                if (CatCodec.TryDecode(entry.frame, out var f, out _) < FrameDegradeLevel.L4_FutureMajorEnvelope)
                {
                    LoadFromFrame(in f);
                    remarkText = entry.localRemark ?? "";
                    activeInCampus = entry.active;
                    RefreshCampusSites();
                    ApplyPreviewActorVisual();
                    RebuildDerivedStrings();
                    SetStatus(rosterNames[i], false);
                }
                break;
            }
            if (ui.Hit(new Rect(784f, y + 6f, 118f, 42f)))
            {
                var profile = PlayerProfile.Current;
                string readerName = PlayerProfile.Valid(profile.id) ? profile.id : MenuText.Text.guest;
                if (profile.Save(readerName, profile.model, profile.equipped, entry.frame))
                {
                    PlayerProfile.Current.RefreshCustomLabel();
                    if (CatCodec.TryDecode(entry.frame, out var f, out _) < FrameDegradeLevel.L4_FutureMajorEnvelope)
                    {
                        LoadFromFrame(in f);
                        remarkText = entry.localRemark ?? "";
                        activeInCampus = entry.active;
                        RefreshCampusSites();
                        ApplyPreviewActorVisual();
                        RebuildDerivedStrings();
                    }
                    SetStatus(text.btnEquip + "  ·  " + rosterNames[i], false);
                }
                else
                {
                    SetStatus(Edition.Text.writeError, true);
                }
                break;
            }
            if (ui.Hit(new Rect(908f, y + 6f, 92f, 42f)))
            {
                CatRoster.Current.SetActiveInCampus(entry.frame, !entry.active);
                RefreshRosterCache();
                break;
            }
            if (ui.Hit(new Rect(1006f, y + 6f, 114f, 42f)))
            {
                GUIUtility.systemCopyBuffer = entry.frame;
                SetStatus(text.codeCopied, false);
                break;
            }
            if (ui.Hit(new Rect(1126f, y + 6f, 46f, 42f)))
            {
                string removedFrame = entry.frame;
                if (CatRoster.Current.Remove(removedFrame))
                {
                    var profile = PlayerProfile.Current;
                    if (string.Equals(profile.customCatFrame, removedFrame, StringComparison.Ordinal))
                        profile.Save(PlayerProfile.Valid(profile.id) ? profile.id : MenuText.Text.guest, profile.model, profile.equipped);
                    RefreshRosterCache();
                }
                break;
            }
        }
    }

    void ImportShortCode(string rawCode)
    {
        var text = CatAtelierText.Text;
        var level = CatCodec.TryDecode(rawCode, out var decoded, out int corrected);
        if (level == FrameDegradeLevel.L5_InvalidRejected)
        {
            SetStatus(text.codeInvalid, true);
            return;
        }
        if (level == FrameDegradeLevel.L4_FutureMajorEnvelope)
        {
            SetStatus(text.codeInvalid, true);
            return;
        }

        string canonical = CatCodec.Encode(in decoded);
        if (!CatRoster.Current.TryAddOrUpdate(canonical, "", true, out string err))
        {
            SetStatus(string.IsNullOrEmpty(err) ? text.saveError : err, true);
            return;
        }

        importCodeText = canonical;
        LoadFromFrame(in decoded);
        remarkText = "";
        activeInCampus = true;
        RefreshCampusSites();
        ApplyPreviewActorVisual();
        RebuildDerivedStrings();
        RefreshRosterCache();
        SetStatus(corrected > 0 ? text.codeFixed + " (" + corrected + " B)" : text.savedOk, false);
    }

    internal void Draw()
    {
        if (!isOpen || disposed || !font) return;
        EnsureStyles();
        var text = CatAtelierText.Text;
        bool repaint = Event.current.type == EventType.Repaint;

        if (pendingBlur)
        {
            GUI.FocusControl(null);
            pendingBlur = false;
        }
        textFieldFocused = !string.IsNullOrEmpty(GUI.GetNameOfFocusedControl());

        if (repaint)
        {
            DrawDim(.54f);
            DrawTexture(new Rect(48f, 30f, 1184f, 660f), LoadTex("Flyleaf"));
            DrawTexture(new Rect(530f, 30f, 220f, 38f), LoadTex("TapeStrip"));
            DrawTexture(new Rect(88f, 52f, 48f, 48f), LoadTex("Marks/Cat"));
            DrawText(text.title, new Rect(144f, 48f, 380f, 40f), 28, Blue, TextAnchor.MiddleLeft);
            DrawText(text.subtitle, new Rect(144f, 84f, 440f, 24f), 14, Petrol, TextAnchor.MiddleLeft);

            DrawFlagVisual(TopTabRect(0), text.tabCraft, activeTab == 0, 17, Blue);
            DrawFlagVisual(TopTabRect(1), text.tabPhoto, activeTab == 1, 17, Blue);
            DrawFlagVisual(TopTabRect(2), text.tabImport + " · " + text.rosterTab, activeTab == 2, 15, Blue);
            DrawFlagVisual(CloseHeaderRect, text.btnBack, false, 16, Petrol);

            DrawFill(88f, 114f, 1104f, 2f, BrassInk);
            DrawPreviewColumn(text);
        }

        if (activeTab == 0) DrawCraftTab(text, repaint);
        else if (activeTab == 1) DrawPhotoTab(text, repaint);
        else DrawImportAndRosterTab(text, repaint);

        if (repaint && !string.IsNullOrEmpty(statusMessage))
        {
            Rect banner = activeTab == 0 ? new Rect(88f, 660f, 1104f, 24f) : new Rect(474f, 616f, 718f, 42f);
            DrawText(statusMessage, banner, 15, statusIsError ? Berry : Petrol, TextAnchor.MiddleCenter, true);
        }
    }

    void DrawPreviewColumn(CatAtelierText text)
    {
        DrawTexture(new Rect(88f, 128f, 368f, 368f), LoadTex("CardStock"), Ghost);
        if (previewRt)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(PreviewRect, previewRt, ScaleMode.StretchToFill, false);
        }
        DrawFill(88f, 494f, 368f, 2f, BrassInk);

        DrawFlagVisual(RotLeftRect, "< 45°", false, 15, Blue);
        DrawFlagVisual(RotRightRect, "45° >", false, 15, Blue);
        DrawFlagVisual(PoseBtnRect, text.temperaments[poseMode], false, 14, Petrol);
        DrawFlagVisual(RandomBtnRect, text.btnRandom, false, 14, Berry);

        DrawTexture(new Rect(88f, 550f, 368f, 106f), LoadTex("CardStock"), Cream);
        DrawFill(88f, 550f, 5f, 106f, mascotStatus == CatMascotStatus.ForeverOnPaper ? BrassInk : Red);
        DrawText(cachedNickname + "  ·  " + text.statuses[(int)mascotStatus], new Rect(104f, 558f, 342f, 28f), 19, Blue, TextAnchor.MiddleLeft);
        DrawText(cachedCampusName + "  ·  " + text.temperaments[(int)temperament], new Rect(104f, 588f, 342f, 24f), 14, Petrol, TextAnchor.MiddleLeft);
        DrawText(cachedCanonicalCode, new Rect(104f, 618f, 342f, 28f), 12, Ink, TextAnchor.MiddleLeft);
    }

    void DrawCraftTab(CatAtelierText text, bool repaint)
    {
        if (repaint)
        {
            for (int i = 0; i < DrawerCount; i++)
                DrawFlagVisual(DrawerTabRect(i), DrawerLabel(text, i), craftDrawer == i, 14, i == craftDrawer ? Berry : Blue);

            DrawTexture(new Rect(474f, 174f, 718f, 426f), LoadTex("CardStock"), Ghost);
            DrawFill(474f, 174f, 718f, 2f, BrassInk);

            switch (craftDrawer)
            {
                case 0: DrawBaseStockDrawer(text); break;
                case 1: DrawPatternDrawer(text); break;
                case 2: DrawPawsBibDrawer(text); break;
                case 3: DrawFaceEyesDrawer(text); break;
                case 4: DrawEarTailDrawer(text); break;
                case 5: DrawKeepsakeStatusDrawer(text); break;
                case 6: DrawHomeAndNameDrawerBackground(text); break;
            }

            DrawFlagVisual(SaveBtnRect, text.btnSave, false, 16, Blue);
            DrawFlagVisual(EquipBtnRect, text.btnEquip, true, 16, Berry);
            DrawFlagVisual(CopyBtnRect, text.btnCopyCode, false, 16, Petrol);
            DrawFlagVisual(CloseFooterRect, text.btnClose, false, 16, Buckram);
        }

        if (craftDrawer == 6)
        {
            GUI.backgroundColor = Dye(Cream);
            GUI.SetNextControlName("CatRemark");
            string typed = TouchEntry.Field("CatRemark", RemarkFieldRect, remarkText, 24, fieldStyle);
            GUI.backgroundColor = Color.white;
            if (typed != remarkText) remarkText = typed;
            if (repaint) DrawFill(RemarkFieldRect.x, RemarkFieldRect.yMax, RemarkFieldRect.width, 2f, BrassInk);
        }
    }

    string DrawerLabel(CatAtelierText text, int i) => i switch
    {
        0 => DrawerTags[0] + " " + text.stocks[baseStock],
        1 => DrawerTags[1] + " " + text.patterns[(int)pattern],
        2 => DrawerTags[2] + " " + Edition.Text.gear[0],
        3 => DrawerTags[3] + " " + text.eyeColors[eyeLeft],
        4 => DrawerTags[4] + " " + text.ears[(int)ear],
        5 => DrawerTags[5] + " " + text.keepsakes[keepsake],
        _ => DrawerTags[6] + " " + MenuText.Text.campus
    };

    void DrawBaseStockDrawer(CatAtelierText text)
    {
        for (int i = 0; i < CatStockPalette.Count; i++)
        {
            var r = GridCell(i, 4, 496f, 186f, 164f, 82f, 10f, 10f);
            bool sel = baseStock == i;
            DrawCardButton(r, sel);
            var chip = new Rect(r.x + 12f, r.y + 16f, 34f, 50f);
            DrawColorFill(chip, CatStockPalette.ColorOf((byte)i));
            DrawFill(chip.x, chip.yMax, chip.width, 2f, BrassInk);
            DrawText(text.stocks[i], new Rect(r.x + 54f, r.y, r.width - 60f, r.height), 16, sel ? Cream : Blue, TextAnchor.MiddleLeft);
        }
    }

    void DrawPatternDrawer(CatAtelierText text)
    {
        for (int i = 0; i < 12; i++)
        {
            var r = GridCell(i, 4, 496f, 186f, 164f, 64f, 10f, 10f);
            bool sel = (int)pattern == i;
            DrawCardButton(r, sel);
            DrawText(text.patterns[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 416f, 676f, 2f, BrassInk);
        bool solid = pattern == CatCoatPattern.Solid;
        for (int s = 0; s < 8; s++)
        {
            var r = GridCell(s, 4, 496f, 434f, 164f, 58f, 10f, 10f);
            bool sel = !solid && secondaryStock == s;
            DrawCardButton(r, sel, dimmed: solid);
            byte stockIdx = CatStockPalette.SecondaryStockIndex((byte)s);
            DrawColorFill(new Rect(r.x + 10f, r.y + 12f, 26f, 34f), CatStockPalette.SecondaryColorOf((byte)s));
            DrawText(text.stocks[stockIdx], new Rect(r.x + 42f, r.y, r.width - 48f, r.height), 14, sel ? Cream : solid ? Buckram : Blue, TextAnchor.MiddleLeft);
        }
    }

    void DrawPawsBibDrawer(CatAtelierText text)
    {
        var ed = Edition.Text;
        for (int i = 0; i < 4; i++)
        {
            var r = GridCell(i, 4, 496f, 204f, 164f, 62f, 10f, 10f);
            bool on = (pawMask & (1 << i)) != 0;
            DrawCardButton(r, on);
            DrawText(PawTags[i] + "  ·  " + (on ? ed.on : ed.off), r, 15, on ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 294f, 676f, 2f, BrassInk);
        for (int i = 0; i < 4; i++)
        {
            var r = GridCell(i, 4, 496f, 326f, 164f, 62f, 10f, 10f);
            bool sel = bibStyle == i;
            DrawCardButton(r, sel);
            DrawText(ed.gear[0] + " " + BibTags[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 416f, 676f, 2f, BrassInk);
        for (int i = 0; i < 2; i++)
        {
            var r = GridCell(i, 2, 496f, 448f, 332f, 62f, 14f, 10f);
            bool sel = pawPadInk == i;
            DrawCardButton(r, sel);
            DrawColorFill(new Rect(r.x + 16f, r.y + 14f, 34f, 34f), CatStockPalette.PawPadColorOf((byte)i));
            DrawText(text.stocks[i == 0 ? 13 : 4], new Rect(r.x + 62f, r.y, r.width - 70f, r.height), 16, sel ? Cream : Blue, TextAnchor.MiddleLeft);
        }
    }

    void DrawFaceEyesDrawer(CatAtelierText text)
    {
        for (int i = 0; i < 4; i++)
        {
            var rL = GridCell(i, 4, 496f, 198f, 164f, 54f, 10f, 8f);
            bool selL = eyeLeft == i;
            DrawCardButton(rL, selL);
            DrawColorFill(new Rect(rL.x + 10f, rL.y + 13f, 24f, 28f), CatStockPalette.EyeColorOf((byte)i));
            DrawText("L · " + text.eyeColors[i], new Rect(rL.x + 40f, rL.y, rL.width - 44f, rL.height), 14, selL ? Cream : Blue, TextAnchor.MiddleLeft);

            var rR = GridCell(i, 4, 496f, 286f, 164f, 54f, 10f, 8f);
            bool selR = eyeRight == i;
            DrawCardButton(rR, selR);
            DrawColorFill(new Rect(rR.x + 10f, rR.y + 13f, 24f, 28f), CatStockPalette.EyeColorOf((byte)i));
            DrawText("R · " + text.eyeColors[i], new Rect(rR.x + 40f, rR.y, rR.width - 44f, rR.height), 14, selR ? Cream : Blue, TextAnchor.MiddleLeft);

            var rS = GridCell(i, 4, 496f, 374f, 164f, 50f, 10f, 8f);
            bool selS = eyeShape == i;
            DrawCardButton(rS, selS);
            DrawText(text.eyeColors[eyeLeft] + " · " + EyeShapeTags[i], rS, 14, selS ? Cream : Blue, TextAnchor.MiddleCenter);

            var rM = GridCell(i, 4, 496f, 460f, 164f, 46f, 10f, 8f);
            bool selM = beautyMark == i;
            DrawCardButton(rM, selM);
            DrawText("★ " + MarkTags[i], rM, 14, selM ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        for (int i = 0; i < 2; i++)
        {
            var rN = GridCell(i, 2, 496f, 532f, 332f, 44f, 14f, 8f);
            bool selN = noseInk == i;
            DrawCardButton(rN, selN);
            DrawColorFill(new Rect(rN.x + 16f, rN.y + 10f, 24f, 24f), i == 0 ? CatStockPalette.PawPadColorOf(0) : Dye(Ink));
            DrawText(NoseTags[i] + " · " + text.stocks[i == 0 ? 13 : 4], new Rect(rN.x + 50f, rN.y, rN.width - 58f, rN.height), 15, selN ? Cream : Blue, TextAnchor.MiddleLeft);
        }
    }

    void DrawEarTailDrawer(CatAtelierText text)
    {
        for (int i = 0; i < 5; i++)
        {
            var r = GridCell(i, 3, 496f, 196f, 220f, 58f, 10f, 10f);
            bool sel = (int)ear == i;
            DrawCardButton(r, sel);
            DrawText(text.ears[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 340f, 676f, 2f, BrassInk);
        for (int i = 0; i < 6; i++)
        {
            var r = GridCell(i, 3, 496f, 362f, 220f, 64f, 10f, 10f);
            bool sel = (int)tail == i;
            DrawCardButton(r, sel);
            DrawText(text.tails[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
    }

    void DrawKeepsakeStatusDrawer(CatAtelierText text)
    {
        for (int i = 0; i < CatAtelierText.KnownKeepsakeCount; i++)
        {
            var r = GridCell(i, 3, 496f, 196f, 220f, 58f, 10f, 10f);
            bool sel = keepsake == i;
            DrawCardButton(r, sel);
            DrawText(text.keepsakes[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 338f, 676f, 2f, BrassInk);
        for (int i = 0; i < 4; i++)
        {
            var r = GridCell(i, 4, 496f, 356f, 164f, 58f, 10f, 10f);
            bool sel = (int)temperament == i;
            DrawCardButton(r, sel);
            DrawText(text.temperaments[i], r, 15, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
        DrawFill(496f, 436f, 676f, 2f, BrassInk);
        for (int i = 0; i < 3; i++)
        {
            var r = GridCell(i, 3, 496f, 456f, 220f, 58f, 10f, 10f);
            bool sel = (int)mascotStatus == i;
            DrawCardButton(r, sel);
            DrawText(text.statuses[i], r, 16, sel ? Cream : Blue, TextAnchor.MiddleCenter);
        }
    }

    void DrawHomeAndNameDrawerBackground(CatAtelierText text)
    {
        var menu = MenuText.Text;
        var ed = Edition.Text;

        DrawText(text.customCatsLabel, new Rect(496f, 196f, 118f, 40f), 16, Blue, TextAnchor.MiddleLeft);
        DrawFlagVisual(new Rect(622f, 196f, 48f, 40f), "<", false, 16, Blue);
        DrawTexture(new Rect(676f, 196f, 150f, 40f), LoadTex("CardStock"), Cream);
        DrawText(text.prefixes[nickPrefix], new Rect(676f, 196f, 150f, 40f), 18, Ink, TextAnchor.MiddleCenter);
        DrawFlagVisual(new Rect(832f, 196f, 48f, 40f), ">", false, 16, Blue);

        DrawFlagVisual(new Rect(896f, 196f, 48f, 40f), "<", false, 16, Blue);
        DrawTexture(new Rect(950f, 196f, 162f, 40f), LoadTex("CardStock"), Cream);
        DrawText(text.stems[nickStem], new Rect(950f, 196f, 162f, 40f), 18, Ink, TextAnchor.MiddleCenter);
        DrawFlagVisual(new Rect(1118f, 196f, 48f, 40f), ">", false, 16, Blue);

        DrawFlagVisual(new Rect(622f, 248f, 128f, 38f), "-8", false, 14, Petrol);
        DrawFlagVisual(new Rect(756f, 248f, 124f, 38f), "+8", false, 14, Petrol);
        DrawFlagVisual(new Rect(896f, 248f, 132f, 38f), "-8", false, 14, Petrol);
        DrawFlagVisual(new Rect(1034f, 248f, 132f, 38f), "+8", false, 14, Petrol);

        DrawText(ed.name, new Rect(496f, 304f, 118f, 40f), 16, Petrol, TextAnchor.MiddleLeft);

        DrawText(menu.campus, new Rect(496f, 362f, 118f, 40f), 16, Blue, TextAnchor.MiddleLeft);
        DrawFlagVisual(new Rect(622f, 362f, 48f, 40f), "<", false, 16, Blue);
        DrawTexture(new Rect(676f, 362f, 316f, 40f), LoadTex("CardStock"), Cream);
        DrawText(cachedCampusName, new Rect(676f, 362f, 316f, 40f), 15, Ink, TextAnchor.MiddleCenter);
        DrawFlagVisual(new Rect(998f, 362f, 48f, 40f), ">", false, 16, Blue);
        DrawFlagVisual(new Rect(1056f, 362f, 110f, 40f), activeInCampus ? ed.on : ed.off, activeInCampus, 14, activeInCampus ? Berry : Buckram);

        DrawFill(496f, 416f, 670f, 2f, BrassInk);
        string[] slotTitles = { menu.day[0], HauntTags[1], menu.day[1], menu.skies[2] };
        for (int h = 0; h < 4; h++)
        {
            int col = h & 1;
            int row = h >> 1;
            float x = 496f + col * 342f;
            float y = 428f + row * 68f;
            DrawText(slotTitles[h], new Rect(x, y + 8f, 58f, 40f), 15, Petrol, TextAnchor.MiddleLeft);
            DrawFlagVisual(new Rect(x + 62f, y + 8f, 44f, 40f), "<", false, 15, Blue);
            DrawTexture(new Rect(x + 110f, y + 8f, 172f, 40f), LoadTex("CardStock"), Cream);
            DrawText(cachedHauntLabels[h], new Rect(x + 114f, y + 8f, 164f, 40f), 14, Ink, TextAnchor.MiddleCenter);
            DrawFlagVisual(new Rect(x + 286f, y + 8f, 44f, 40f), ">", false, 15, Blue);
        }
    }

    void DrawPhotoTab(CatAtelierText text, bool repaint)
    {
        if (!privacyAccepted)
        {
            if (!repaint) return;
            DrawTexture(new Rect(494f, 156f, 678f, 390f), LoadTex("CardStock"), Cream);
            DrawTexture(new Rect(724f, 146f, 218f, 34f), LoadTex("TapeStrip"));
            DrawText(text.privacyTitle, new Rect(524f, 198f, 618f, 46f), 25, Blue, TextAnchor.MiddleCenter);
            DrawFill(564f, 254f, 538f, 2f, BrassInk);
            DrawText(text.privacyBody, new Rect(540f, 276f, 586f, 146f), 19, Ink, TextAnchor.MiddleCenter, true);
            DrawFlagVisual(PrivacyAcceptRect, text.privacyAccept, true, 18, Berry);
            return;
        }

        if (repaint)
        {
            DrawTexture(new Rect(474f, 128f, 718f, 472f), LoadTex("CardStock"), Ghost);
            DrawTexture(new Rect(498f, 146f, 670f, 84f), LoadTex("CardStock"), Cream);
            DrawFill(498f, 146f, 5f, 84f, Petrol);
            DrawText(text.privacyTitle, new Rect(516f, 152f, 636f, 26f), 16, Blue, TextAnchor.MiddleLeft);
            DrawText(text.privacyBody, new Rect(516f, 178f, 636f, 46f), 14, Petrol, TextAnchor.MiddleLeft, true);
        }

        GUI.backgroundColor = Dye(Cream);
        GUI.SetNextControlName("CatPhotoPath");
        string typed = TouchEntry.Field("CatPhotoPath", PhotoPathFieldRect, photoPathText, 260, fieldStyle);
        GUI.backgroundColor = Color.white;
        if (typed != photoPathText) photoPathText = typed;

        if (!repaint) return;
        DrawFill(PhotoPathFieldRect.x, PhotoPathFieldRect.yMax, PhotoPathFieldRect.width, 2f, BrassInk);

        DrawFlagVisual(PhotoImportBtnRect, text.btnImportPhoto, true, 16, Berry);
        DrawFlagVisual(PhotoPasteBtnRect, text.btnImportCode, false, 15, Petrol);
        DrawFlagVisual(PhotoClearBtnRect, text.btnBack, false, 15, Buckram);

        if (hasLastEstimate)
        {
            DrawTexture(new Rect(498f, 386f, 670f, 184f), LoadTex("CardStock"), Cream);
            DrawConfidenceBar(new Rect(520f, 404f, 626f, 30f), text.stocks[lastEstimate.Core.BaseStock], lastEstimate.ColorConfidence);
            DrawConfidenceBar(new Rect(520f, 444f, 626f, 30f), text.patterns[(int)lastEstimate.Core.Pattern], lastEstimate.PatternConfidence);
            DrawConfidenceBar(new Rect(520f, 484f, 626f, 30f), text.ears[(int)lastEstimate.Core.Ear], lastEstimate.EarConfidence);
            DrawConfidenceBar(new Rect(520f, 524f, 626f, 30f), text.tails[(int)lastEstimate.Core.Tail], lastEstimate.TailConfidence);
        }
    }

    void DrawConfidenceBar(Rect area, string label, float confidence)
    {
        DrawText(label, new Rect(area.x, area.y, 186f, area.height), 15, Blue, TextAnchor.MiddleLeft);
        Rect track = new(area.x + 196f, area.y + 8f, area.width - 204f, 14f);
        DrawFill(track.x, track.y, track.width, track.height, Ghost);
        DrawFill(track.x, track.y, track.width * Clamp01(confidence), track.height, confidence >= .65f ? Petrol : Berry);
        DrawFill(track.x, track.yMax, track.width, 2f, BrassInk);
    }

    void DrawImportAndRosterTab(CatAtelierText text, bool repaint)
    {
        if (repaint)
        {
            DrawTexture(new Rect(474f, 128f, 718f, 126f), LoadTex("CardStock"), Ghost);
            DrawFill(474f, 128f, 718f, 2f, BrassInk);
        }

        GUI.backgroundColor = Dye(Cream);
        GUI.SetNextControlName("CatImportCode");
        string typed = TouchEntry.Field("CatImportCode", ImportCodeFieldRect, importCodeText, 64, fieldStyle);
        GUI.backgroundColor = Color.white;
        if (typed != importCodeText) importCodeText = typed;

        if (!repaint) return;

        DrawFill(ImportCodeFieldRect.x, ImportCodeFieldRect.yMax, ImportCodeFieldRect.width, 2f, BrassInk);
        DrawFlagVisual(ImportCodeBtnRect, text.btnImportCode, true, 16, Berry);
        DrawFlagVisual(ImportPasteBtnRect, text.tabImport, false, 15, Petrol);
        DrawFlagVisual(ImportCopyCurrentRect, text.btnCopyCode, false, 15, Blue);

        DrawTexture(new Rect(474f, 268f, 718f, 332f), LoadTex("CardStock"), Ghost);
        DrawFill(474f, 268f, 718f, 2f, BrassInk);

        int totalPages = Max(1, (rosterEntries.Length + RosterPageSize - 1) / RosterPageSize);
        DrawText(text.customCatsLabel + "  (" + rosterEntries.Length + " / " + CatRoster.MaxCats + ")",
            new Rect(492f, 276f, 360f, 34f), 18, Blue, TextAnchor.MiddleLeft);
        DrawText((rosterPage + 1) + " / " + totalPages, new Rect(970f, 276f, 80f, 34f), 15, Petrol, TextAnchor.MiddleRight);
        DrawFlagVisual(RosterPrevRect, "<", false, 15, Blue);
        DrawFlagVisual(RosterNextRect, ">", false, 15, Blue);

        if (rosterEntries.Length == 0)
        {
            DrawText(text.subtitle, new Rect(494f, 380f, 678f, 60f), 17, Buckram, TextAnchor.MiddleCenter, true);
            return;
        }

        var profile = PlayerProfile.Current;
        var ed = Edition.Text;
        int start = rosterPage * RosterPageSize;
        int end = Min(rosterEntries.Length, start + RosterPageSize);
        for (int i = start; i < end; i++)
        {
            int row = i - start;
            float y = 324f + row * 66f;
            var entry = rosterEntries[i];
            bool equipped = profile.HasCustomCat && string.Equals(profile.customCatFrame, entry.frame, StringComparison.Ordinal);

            DrawTexture(new Rect(492f, y, 680f, 54f), LoadTex("CardStock"), Cream);
            DrawFill(492f, y, 5f, 54f, equipped ? Red : entry.active ? Petrol : BrassInk);

            DrawText(rosterNames[i], new Rect(508f, y + 4f, 262f, 26f), 17, equipped ? Berry : Blue, TextAnchor.MiddleLeft);
            DrawText(rosterCampusLabels[i], new Rect(508f, y + 29f, 262f, 20f), 13, Petrol, TextAnchor.MiddleLeft);

            DrawFlagVisual(new Rect(784f, y + 6f, 118f, 42f), equipped ? ed.on : text.btnEquip, equipped, 13, equipped ? Berry : Blue);
            DrawFlagVisual(new Rect(908f, y + 6f, 92f, 42f), entry.active ? ed.on : ed.off, entry.active, 13, Petrol);
            DrawFlagVisual(new Rect(1006f, y + 6f, 114f, 42f), text.btnCopyCode, false, 12, Buckram);
            DrawFlagVisual(new Rect(1126f, y + 6f, 46f, 42f), "×", false, 16, Berry);
        }
    }

    static Rect TopTabRect(int i) => i switch
    {
        0 => new Rect(598f, 56f, 146f, 44f),
        1 => new Rect(752f, 56f, 146f, 44f),
        _ => new Rect(906f, 56f, 152f, 44f)
    };

    static Rect DrawerTabRect(int i) => new(474f + i * 103f, 128f, 99f, 40f);

    static Rect GridCell(int index, int cols, float x0, float y0, float w, float h, float gx, float gy)
    {
        int col = index % cols;
        int row = index / cols;
        return new Rect(x0 + col * (w + gx), y0 + row * (h + gy), w, h);
    }

    void EnsureStyles()
    {
        labelStyle ??= new GUIStyle(GUI.skin.label)
        {
            font = font,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false
        };
        if (fieldStyle == null)
        {
            fieldStyle = new GUIStyle(GUI.skin.textField)
            {
                font = font,
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 12, 4, 4),
                richText = false
            };
            fieldStyle.normal.background = fieldStyle.hover.background = fieldStyle.focused.background = Texture2D.whiteTexture;
            fieldStyle.normal.textColor = fieldStyle.hover.textColor = fieldStyle.focused.textColor = Dye(Ink);
        }
    }

    Texture2D LoadTex(string name)
    {
        if (textures.TryGetValue(name, out var tex) && tex) return tex;
        tex = Resources.Load<Texture2D>("Stationery/" + name);
        textures[name] = tex;
        return tex;
    }

    void DrawDim(float alpha)
    {
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        var c = Dye(Blue);
        c.a = alpha;
        GUI.color = c;
        GUI.DrawTexture(new Rect(-1f, -1f, Screen.width + 2f, Screen.height + 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.matrix = saved;
    }

    void DrawTexture(Rect area, Texture2D tex, string tint = null, float alpha = 1f)
    {
        if (!tex) return;
        Color c = tint == null ? Color.white : Dye(tint);
        c.a *= alpha;
        GUI.color = c;
        GUI.DrawTexture(area, tex);
        GUI.color = Color.white;
    }

    void DrawFill(float x, float y, float w, float h, string hex)
    {
        GUI.color = Dye(hex);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void DrawColorFill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void DrawText(string line, Rect area, int size, string hex, TextAnchor anchor = TextAnchor.MiddleCenter, bool wrap = false)
    {
        labelStyle.fontSize = size;
        labelStyle.normal.textColor = Dye(hex);
        labelStyle.alignment = anchor;
        labelStyle.wordWrap = wrap;
        GUI.Label(area, line, labelStyle);
    }

    void DrawFlagVisual(Rect where, string line, bool chosen, int size, string pigment)
    {
        bool over = where.Contains(Event.current.mousePosition);
        string asset = where.width > 185f ? "Band" : "Stub";
        var tex = LoadTex(asset);
        if (chosen || over)
        {
            var shadow = where;
            shadow.position += new Vector2(2f, 3f);
            DrawTexture(shadow, tex, Buckram, .45f);
        }
        string bg = over ? Berry : chosen ? pigment : Ghost;
        DrawTexture(where, tex, bg);
        DrawText(line, where, size, over || chosen ? Cream : Blue, TextAnchor.MiddleCenter);
    }

    void DrawCardButton(Rect where, bool selected, bool dimmed = false)
    {
        bool over = !dimmed && where.Contains(Event.current.mousePosition);
        string bg = selected ? Blue : over ? Berry : dimmed ? Ghost : Cream;
        DrawTexture(where, LoadTex("CardStock"), bg, dimmed ? .55f : 1f);
        DrawFill(where.x, where.yMax - 3f, where.width, 3f, selected ? Red : over ? Blue : BrassInk);
    }

    static void DestroySafe(Object obj)
    {
        if (!obj) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    void ReleaseStage()
    {
        previewActor?.Dispose();
        previewActor = null;
        if (previewCam)
        {
            previewCam.targetTexture = null;
            previewCam = null;
        }
        if (previewRt)
        {
            previewRt.Release();
            DestroySafe(previewRt);
            previewRt = null;
        }
        if (stageRoot)
        {
            stageRoot.gameObject.SetActive(false);
            DestroySafe(stageRoot.gameObject);
            stageRoot = null;
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        isOpen = false;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        ReleaseStage();
        ui?.Dispose();
        ui = null;
        textures.Clear();
    }
}
