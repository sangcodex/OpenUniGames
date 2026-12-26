// Module responsibility: State machine, indoor WASD movement, room-clamped orbital 3D camera, GLB furniture
// instantiation, theme presets, selection manipulation, and atomic studio_layout.json persistence for the 3D Club Studio.
// Adjacent modules: Owns ClubRoomBuilder; consumes IGlbModelLoader and DiyPropDefinition; rendered by ClubStudioGui.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OpenCampus.DIY;
using OpenCampus.Embodiment;
using OpenCampus.Naiwa;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Live floating quick-chat speech bubble anchored above a local or remote avatar inside the 3D Club Studio.
    /// </summary>
    public sealed class ActiveClubBubble
    {
        public string PeerId = string.Empty;
        public string DisplayName = string.Empty;
        public string Text = string.Empty;
        public float RemainingSeconds;
        public float TotalDuration;
        public bool IsLocalPlayer;
        public Vector3 WorldAnchor;
    }

    /// <summary>
    /// Controller for the full-3D, non-origami Club Studio / Vinyl Atelier room.
    /// Owns indoor player locomotion clamping, orbital 3D camera framing, catalog merging with local DIY props,
    /// asynchronous GLB furniture placement, selection nudging/rotation/scaling, one-click room theme presets,
    /// and atomic JSON layout persistence in <c>studio_layout.json</c>.
    /// <example>
    /// <code>
    /// using System.IO;
    /// using OpenCampus.ClubStudio;
    /// using OpenCampus.DIY;
    /// using UnityEngine;
    ///
    /// string saveDir = Path.Combine(Application.temporaryCachePath, "ClubStudioDemo");
    /// using var loader = new DiyGlbLoader();
    /// using var studio = new ClubStudioController(saveDir, loader);
    /// studio.EnterStudio(new Vector3(12f, 0f, -8f), Camera.main);
    /// studio.StepWalkAndCamera(Camera.main, keys: null, mouse: null, walkSpeed: 2.6f, dt: 0.016f, out Vector3 delta);
    /// studio.ExitStudio(out Vector3 campusReturnPos);
    /// Debug.Log(campusReturnPos);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class ClubStudioController : IDisposable
    {
        public const string LayoutFileName = "studio_layout.json";
        public const int MinGlbHeaderBytes = 12;

        public const float DefaultCameraPitchDegrees = 13.5f;
        public const float MinCameraPitchDegrees = 8f;
        public const float MaxCameraPitchDegrees = 52f;

        public const float DefaultCameraDistanceMeters = 4.25f;
        public const float MinCameraDistanceMeters = 1.70f;
        public const float MaxCameraDistanceMeters = 5.45f;
        public const float CameraFocusHeightMeters = 0.96f;
        public const float IndoorFieldOfViewDegrees = 48f;

        const float MinItemScale = 0.50f;
        const float MaxItemScale = 2.50f;
        const float OrbitYawKeySpeed = 82f;
        const float ZoomKeySpeed = 2.8f;
        const float MouseYawSensitivity = 0.28f;
        const float MousePitchSensitivity = 0.20f;
        const float ScrollZoomStepMeters = 0.42f;
        const float CameraSmoothRate = 14f;
        const float CameraWallClearanceMeters = 0.28f;
        const float ToastDurationSeconds = 3.4f;
        const float BubbleHeadOffsetMeters = 1.18f;
        const int MaxActiveChatBubbles = 12;

        static readonly float[] ScalePresets = { 0.75f, 1.00f, 1.30f, 1.65f };
        static readonly int VinylStudioId = Shader.PropertyToID("_VinylStudio");

        readonly struct ThemePlacementSpec
        {
            public readonly string ItemId;
            public readonly Vector3 LocalPosition;
            public readonly float YawDegrees;
            public readonly float Scale;

            public ThemePlacementSpec(string itemId, Vector3 localPosition, float yawDegrees, float scale = 1f)
            {
                ItemId = itemId;
                LocalPosition = localPosition;
                YawDegrees = yawDegrees;
                Scale = scale;
            }
        }

        static readonly ThemePlacementSpec[] NaiwaGallerySpecs =
        {
            new ThemePlacementSpec("prop.club_sofa", new Vector3(0.00f, 0f, 1.20f), 0f, 1.00f),
            new ThemePlacementSpec("prop.retro_coffee_table", new Vector3(0.00f, 0f, -0.02f), 0f, 1.05f),
            new ThemePlacementSpec("prop.club_bookshelf", new Vector3(-3.65f, 0f, 2.52f), 332f, 1.05f),
            new ThemePlacementSpec("prop.potted_plant", new Vector3(-3.92f, 0f, -1.48f), 318f, 1.00f),
            new ThemePlacementSpec("prop.potted_plant", new Vector3(3.82f, 0f, 2.48f), 32f, 1.05f),
            new ThemePlacementSpec("prop.sakura_lantern", new Vector3(2.25f, 0f, 1.38f), 22f, 1.00f),
            new ThemePlacementSpec("prop.naiwa_martial", new Vector3(-1.72f, 0f, 2.38f), 342f, 1.06f),
            new ThemePlacementSpec("prop.naiwa_sword_seal", new Vector3(1.72f, 0f, 2.38f), 18f, 1.06f),
            new ThemePlacementSpec("prop.naiwa_panic", new Vector3(-2.15f, 0f, 0.45f), 332f, 1.02f)
        };

        static readonly ThemePlacementSpec[] CozyLoungeSpecs =
        {
            new ThemePlacementSpec("prop.club_sofa", new Vector3(0.10f, 0f, 1.28f), 0f, 1.00f),
            new ThemePlacementSpec("prop.retro_coffee_table", new Vector3(0.10f, 0f, 0.06f), 12f, 1.05f),
            new ThemePlacementSpec("prop.campus_bench", new Vector3(-1.88f, 0f, 0.06f), 270f, 1.00f),
            new ThemePlacementSpec("prop.club_bookshelf", new Vector3(3.52f, 0f, 2.44f), 28f, 1.05f),
            new ThemePlacementSpec("prop.orange_cat_figure", new Vector3(1.46f, 0f, 0.24f), 38f, 1.00f),
            new ThemePlacementSpec("prop.sakura_lantern", new Vector3(-2.12f, 0f, 1.56f), 336f, 1.00f),
            new ThemePlacementSpec("prop.potted_plant", new Vector3(-3.86f, 0f, 2.48f), 324f, 1.05f)
        };

        readonly string m_SaveDirectoryPath;
        readonly IGlbModelLoader m_GlbLoader;
        readonly ClubStudioConfig m_Config;
        readonly ClubRoomBuilder m_RoomBuilder;
        readonly ClubStudioVisitService m_VisitService;
        readonly ClubPhotoWallService m_PhotoWall;
        readonly DiyValidator m_DiyValidator;
        readonly DiyConfig m_DiyConfig;
        DiyPeerSyncService m_DiyPeerSync;
        CancellationTokenSource m_DiySyncCts;
        ActorCatalog m_ActorCatalog;

        sealed class RemoteVisitorRuntime
        {
            public string PeerId;
            public string ActorId;
            public string AccessoriesKey;
            public EmbodiedActor Actor;
            public ExploreWalker PaperReader;
            public PlayerProfile Costume;
            public Vector3 SmoothedLocalPos;
            public float SmoothedYaw;
            public float LastLocomotionYaw;
            public int DisplayedEmoteId;
            public float EmoteElapsed;
            public float EmoteBlendWeight;
            public bool FirstFrame = true;

            public void ClearAvatar()
            {
                Actor?.Dispose();
                PaperReader?.Dispose();
                Actor = null;
                PaperReader = null;
                Costume = null;
            }
        }

        readonly List<ClubFurnitureCatalogEntry> m_BuiltinCatalog = new List<ClubFurnitureCatalogEntry>(12);
        readonly List<ClubFurnitureCatalogEntry> m_CatalogItems = new List<ClubFurnitureCatalogEntry>(20);
        readonly Dictionary<string, ClubFurnitureCatalogEntry> m_CatalogById =
            new Dictionary<string, ClubFurnitureCatalogEntry>(StringComparer.Ordinal);

        readonly List<ClubPlacedItemRecord> m_PlacedItems = new List<ClubPlacedItemRecord>(24);
        readonly List<GameObject> m_PlacedObjects = new List<GameObject>(24);
        readonly List<Mesh> m_ControllerMeshes = new List<Mesh>(4);
        readonly Dictionary<string, RemoteVisitorRuntime> m_RemoteVisitors =
            new Dictionary<string, RemoteVisitorRuntime>(StringComparer.Ordinal);
        readonly List<ClubVisitAvatarState> m_RemoteAvatarBuffer = new List<ClubVisitAvatarState>(8);
        readonly List<string> m_StaleVisitorIds = new List<string>(8);
        readonly List<ActiveClubBubble> m_ActiveChatBubbles = new List<ActiveClubBubble>(8);
        readonly HashSet<string> m_RequestedDiyOfferKeys = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> m_AdvertisedHostedDiyKeys = new HashSet<string>(StringComparer.Ordinal);
        readonly ConcurrentQueue<(ClubVisitDiyAssetOffer Offer, DiyPeerTransferResult Result)> m_CompletedDiyTransfers =
            new ConcurrentQueue<(ClubVisitDiyAssetOffer, DiyPeerTransferResult)>();

        Vector3 m_RoomOrigin;
        Vector3 m_ReturnCampusPosition;

        Camera m_CapturedCamera;
        bool m_HasCapturedCameraState;
        bool m_SavedOrthographic;
        float m_SavedFieldOfView;
        float m_SavedNearClipPlane;

        float m_TargetYawDegrees;
        float m_TargetPitchDegrees = DefaultCameraPitchDegrees;
        float m_TargetDistanceMeters = DefaultCameraDistanceMeters;

        GameObject m_SelectionRingObject;
        Mesh m_FallbackBoxMesh;
        Mesh m_FallbackCylinderMesh;
        Mesh m_FallbackSphereMesh;
        float m_SelectionPulseTime;

        bool m_LayoutInitialized;
        int m_LayoutGeneration;
        int m_EnteredFrame = -1;
        int m_LastDrawerToggleFrame = -1;
        int m_LastStepTimersFrame = -1;
        bool m_RightDragBlockedByUi;
        bool m_PointerOverUiHint;
        bool m_WasGuestVisiting;
        float m_VisitBroadcastAccumSeconds;
        bool m_ForceImmediateAvatarBroadcast;
        string m_LastBroadcastActorId;
        int m_LastBroadcastEmoteId = -1;
        int m_LastBroadcastExpressionMood = -1;
        string m_LastGuestLayoutJson;
        string m_LastAdvertisedHostAvatarId;
        string m_LastAdvertisedHostAccessoriesKey;
        bool m_Disposed;

        public event Action<Vector3> StudioExited;

        public bool IsInside { get; private set; }

        public Vector3 RoomOrigin
        {
            get => m_RoomOrigin;
            set
            {
                m_RoomOrigin = value;
                m_RoomBuilder.RoomOrigin = value;
                if (IsInside) SetVinylStudioBounds();
            }
        }

        void SetVinylStudioBounds()
        {
            // Bound the indoor fill in world space so other cameras and campus
            // actors retain their outdoor lighting while this room is active.
            Vector3 size = m_Config.roomInnerSize;
            Vector3 center = m_RoomOrigin + Vector3.up * (0.5f * size.y);
            Shader.SetGlobalVector(VinylStudioId, new Vector4(
                center.x, center.y, center.z, 0.25f * size.sqrMagnitude + 1f));
        }

        public Vector3 PlayerLocalPos { get; private set; }
        public Vector3 PlayerWorldPos => m_RoomOrigin + PlayerLocalPos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetVinylStudioGlobal() => Shader.SetGlobalVector(VinylStudioId, Vector4.zero);

        internal bool TrySeat(out Vector3 point, out float yaw)
        {
            point = default;
            yaw = 0f;
            if (!IsInside) return false;
            float nearest = 0.85f * 0.85f;
            bool found = false;
            for (int i = 0; i < m_PlacedObjects.Count; ++i)
            {
                GameObject item = m_PlacedObjects[i];
                string id = m_PlacedItems[i].itemId;
                bool sofa = id == "prop.club_sofa";
                if (!item || (!sofa && id != "prop.campus_bench") || !m_CatalogById.TryGetValue(id, out var entry)) continue;
                Transform holder = item.transform;
                Vector3 local = holder.InverseTransformPoint(PlayerWorldPos);
                if (local.z > 0.1f) continue;
                // Measured seat surfaces as fractions of normalized GLB height.
                // TransformPoint also follows live room edits (scale, rotation and nudges).
                float h = entry.targetHeightMeters;
                float seat = sofa ? (holder.Find("VinylFallback_prop.club_sofa") ? 0.46f : 0.543f) : 0.487f;
                Vector3 target = holder.TransformPoint(new Vector3(
                    Mathf.Clamp(local.x, -0.18f * h, 0.18f * h), seat * h, (sofa ? -0.16f : -0.09f) * h));
                Vector3 gap = PlayerWorldPos - target;
                gap.y = 0f;
                if (gap.sqrMagnitude >= nearest) continue;
                nearest = gap.sqrMagnitude;
                point = target;
                yaw = holder.eulerAngles.y;
                found = true;
            }
            return found;
        }
        public Vector3 PlayerForwardLocal { get; private set; } = Vector3.forward;
        public Vector3 LastReturnCampusPosition => m_ReturnCampusPosition;

        public int SelectedIndex { get; private set; } = -1;

        public ClubPlacedItemRecord SelectedItem =>
            SelectedIndex >= 0 && SelectedIndex < m_PlacedItems.Count ? m_PlacedItems[SelectedIndex] : null;

        public IReadOnlyList<ClubPlacedItemRecord> PlacedItems => m_PlacedItems;
        public IReadOnlyList<ClubFurnitureCatalogEntry> CatalogItems => m_CatalogItems;

        public string ActiveThemeId { get; private set; }
        public string StatusToast { get; private set; } = string.Empty;
        public float ToastRemaining { get; private set; }
        public bool LastToastIsError { get; private set; }

        public bool IsDrawerOpen { get; private set; } = true;
        public float DrawerScrollY { get; private set; }

        public float CameraYawDegrees { get; private set; }
        public float CameraPitchDegrees { get; private set; } = DefaultCameraPitchDegrees;
        public float CameraDistanceMeters { get; private set; } = DefaultCameraDistanceMeters;

        public ClubStudioConfig Config => m_Config;
        public ClubStudioUiLabels Labels => m_Config.ui;
        public ClubRoomBuilder RoomBuilder => m_RoomBuilder;
        public ClubStudioVisitService VisitService => m_VisitService;
        public ClubPhotoWallService PhotoWall => m_PhotoWall;
        public IReadOnlyList<ActiveClubBubble> ActiveChatBubbles => m_ActiveChatBubbles;
        public int DiyPeerSyncPort => m_DiyPeerSync != null ? m_DiyPeerSync.ListeningPort : 0;
        public int SyncedPeerDiyCount { get; private set; }
        public bool IsGuestVisiting => m_VisitService.Mode == ClubVisitMode.Visiting;
        public bool IsVisitDrawerOpen { get; set; }
        public string GuestEndpointDraft { get; set; } = string.Empty;
        public int RemoteVisitorCount => m_RemoteVisitors.Count;
        public string SaveDirectoryPath => m_SaveDirectoryPath;
        public string LayoutFilePath => Path.Combine(m_SaveDirectoryPath, LayoutFileName);
        public int MaxPlacedItems => m_Config.maxPlacedItems;
        public Task ActiveLayoutTask { get; private set; } = Task.CompletedTask;

        public ClubStudioController(
            string saveDirectoryPath,
            IGlbModelLoader glbLoader,
            Transform parent = null,
            ClubStudioConfig config = null,
            ActorCatalog actorCatalog = null,
            string photosDirectory = null,
            DiyValidator diyValidator = null,
            DiyConfig diyConfig = null)
        {
            if (string.IsNullOrWhiteSpace(saveDirectoryPath))
            {
                throw new ArgumentException("Club Studio save directory path must not be empty.", nameof(saveDirectoryPath));
            }

            m_GlbLoader = glbLoader ?? throw new ArgumentNullException(nameof(glbLoader));
            m_SaveDirectoryPath = Path.GetFullPath(saveDirectoryPath.Trim());
            m_Config = config ?? ClubStudioConfig.LoadFromResources();
            m_Config.Validate();
            m_ActorCatalog = actorCatalog;
            m_DiyValidator = diyValidator;
            m_DiyConfig = diyConfig;
            m_VisitService = new ClubStudioVisitService();
            if (!string.IsNullOrWhiteSpace(photosDirectory))
            {
                m_PhotoWall = new ClubPhotoWallService(photosDirectory.Trim(), m_SaveDirectoryPath);
            }

            m_RoomOrigin = m_Config.defaultRoomOrigin;
            ActiveThemeId = m_Config.defaultThemeId;
            PlayerLocalPos = ClampWalkLocalPosition(m_Config.entranceLocalPos);

            m_RoomBuilder = new ClubRoomBuilder(m_RoomOrigin, parent, m_Config.roomInnerSize);

            LoadBuiltinCatalog();
            SyncDiyProps(Array.Empty<DiyPropDefinition>());
        }

        public void SyncDiyProps(IReadOnlyList<DiyPropDefinition> diyProps)
        {
            ThrowIfDisposed();

            m_CatalogItems.Clear();
            m_CatalogById.Clear();

            for (int i = 0; i < m_BuiltinCatalog.Count; i++)
            {
                ClubFurnitureCatalogEntry builtin = m_BuiltinCatalog[i];
                m_CatalogItems.Add(builtin);
                m_CatalogById[builtin.id] = builtin;
            }

            if (diyProps != null)
            {
                for (int i = 0; i < diyProps.Count; i++)
                {
                    DiyPropDefinition diy = diyProps[i];
                    if (diy == null || string.IsNullOrWhiteSpace(diy.id))
                    {
                        continue;
                    }

                    string trimmedId = diy.id.Trim();
                    if (m_CatalogById.ContainsKey(trimmedId))
                    {
                        continue;
                    }

                    string display = string.IsNullOrWhiteSpace(diy.displayName) ? trimmedId : diy.displayName.Trim();
                    float clampedHeight = float.IsFinite(diy.targetHeightMeters) && diy.targetHeightMeters > 0.05f
                        ? Mathf.Clamp(diy.targetHeightMeters, 0.15f, 3.6f)
                        : 0.85f;

                    bool entryIsDiy = diy.isDiy || !string.IsNullOrWhiteSpace(diy.diyGlbAbsolutePath);
                    var entry = new ClubFurnitureCatalogEntry
                    {
                        id = trimmedId,
                        displayName = display,
                        category = m_Config.ui.diyCategoryLabel,
                        resourceGlbPath = (diy.resourceGlbPath ?? string.Empty).Trim(),
                        diyGlbAbsolutePath = (diy.diyGlbAbsolutePath ?? string.Empty).Trim(),
                        targetHeightMeters = clampedHeight,
                        defaultScale = 1f,
                        defaultYawDegrees = float.IsFinite(diy.yawDegrees) ? diy.yawDegrees : 0f,
                        isDiy = entryIsDiy
                    };

                    m_CatalogItems.Add(entry);
                    m_CatalogById[entry.id] = entry;
                }
            }
        }

        public void EnterStudio(Vector3 returnCampusPosition, Camera cam)
        {
            ThrowIfDisposed();

            m_ReturnCampusPosition = returnCampusPosition;
            m_RoomBuilder.RoomOrigin = m_RoomOrigin;
            m_RoomBuilder.BuildIfNeeded();
            m_RoomBuilder.SetActive(true);
            EnsureSelectionRing();
            RefreshPhotoWall();

            PlayerLocalPos = ClampWalkLocalPosition(m_Config.entranceLocalPos);
            PlayerForwardLocal = Vector3.forward;

            CameraYawDegrees = 0f;
            CameraPitchDegrees = DefaultCameraPitchDegrees;
            CameraDistanceMeters = DefaultCameraDistanceMeters;
            m_TargetYawDegrees = 0f;
            m_TargetPitchDegrees = DefaultCameraPitchDegrees;
            m_TargetDistanceMeters = DefaultCameraDistanceMeters;

            if (cam != null)
            {
                if (!IsInside || m_CapturedCamera != cam)
                {
                    m_CapturedCamera = cam;
                    m_SavedOrthographic = cam.orthographic;
                    m_SavedFieldOfView = cam.fieldOfView;
                    m_SavedNearClipPlane = cam.nearClipPlane;
                    m_HasCapturedCameraState = true;
                }

                cam.orthographic = false;
                cam.fieldOfView = IndoorFieldOfViewDegrees;
                cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.08f);
            }

            m_RightDragBlockedByUi = false;
            m_EnteredFrame = Time.frameCount;
            IsInside = true;
            SetVinylStudioBounds();

            ApplyIndoorCameraTransform(cam);
            SetToast(m_Config.ui.toastEntered, isError: false);

            if (!m_LayoutInitialized)
            {
                m_LayoutInitialized = true;
                ActiveLayoutTask = RestoreOrApplyInitialThemeAsync();
            }
            else
            {
                RefreshSelectionRing();
            }
        }

        public bool ExitStudio(out Vector3 returnCampusPosition)
        {
            return ExitStudioInternal(restoreGuestLayout: true, out returnCampusPosition);
        }

        bool ExitStudioInternal(bool restoreGuestLayout, out Vector3 returnCampusPosition)
        {
            returnCampusPosition = m_ReturnCampusPosition;
            if (m_Disposed || !IsInside)
            {
                return false;
            }

            IsInside = false;
            Shader.SetGlobalVector(VinylStudioId, Vector4.zero);
            m_RightDragBlockedByUi = false;
            m_PointerOverUiHint = false;

            if (m_HasCapturedCameraState && m_CapturedCamera != null)
            {
                m_CapturedCamera.orthographic = m_SavedOrthographic;
                m_CapturedCamera.fieldOfView = m_SavedFieldOfView;
                m_CapturedCamera.nearClipPlane = m_SavedNearClipPlane;
            }

            m_CapturedCamera = null;
            m_HasCapturedCameraState = false;

            m_RoomBuilder.SetActive(false);

            if (m_VisitService.Mode != ClubVisitMode.Offline || m_WasGuestVisiting)
            {
                if (restoreGuestLayout)
                {
                    StopLanVisit();
                }
                else
                {
                    m_WasGuestVisiting = false;
                    m_VisitService.Stop();
                    DestroyAllRemoteVisitors();
                }
            }

            StudioExited?.Invoke(returnCampusPosition);
            return true;
        }

        public void ShowStatusToast(string message, bool isError = false)
        {
            SetToast(message, isError);
        }

        public void RefreshPhotoWall()
        {
            if (m_Disposed || m_PhotoWall == null)
            {
                return;
            }

            m_PhotoWall.RefreshPhotos();
            if (m_RoomBuilder.IsBuilt)
            {
                m_PhotoWall.ApplyToRoom(m_RoomBuilder);
            }
        }

        public bool PinPhotoToGalleryFrame(int frameIndex, string absolutePath, out string error)
        {
            ThrowIfDisposed();

            if (m_PhotoWall == null)
            {
                error = "Gallery photo wall is not configured.";
                return false;
            }

            if (!m_PhotoWall.PinPhotoToFrame(frameIndex, absolutePath, out error))
            {
                if (!string.IsNullOrWhiteSpace(error))
                {
                    SetToast(error, isError: true);
                }

                return false;
            }

            if (m_RoomBuilder.IsBuilt)
            {
                m_PhotoWall.ApplyToRoom(m_RoomBuilder);
            }

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_VisitService.Labels.toastPhotoWallPinnedFormat,
                    frameIndex + 1),
                isError: false);
            return true;
        }

        public bool CycleGalleryFrame(int frameIndex)
        {
            ThrowIfDisposed();

            if (m_PhotoWall == null)
            {
                SetToast(m_VisitService.Labels.toastPhotoWallEmpty, isError: false);
                return false;
            }

            if (!m_PhotoWall.CycleFramePhoto(frameIndex, out string fileName))
            {
                SetToast(m_VisitService.Labels.toastPhotoWallEmpty, isError: false);
                return false;
            }

            if (m_RoomBuilder.IsBuilt)
            {
                m_PhotoWall.ApplyToRoom(m_RoomBuilder);
            }

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_VisitService.Labels.toastPhotoWallCycledFormat,
                    frameIndex + 1,
                    string.IsNullOrWhiteSpace(fileName) ? string.Empty : fileName),
                isError: false);
            return true;
        }

        public bool SendQuickChat(int phraseIndex, string senderDisplayName = null)
        {
            ThrowIfDisposed();

            string[] phrases = m_VisitService.Labels.quickChatPhrases;
            if (phrases == null || phrases.Length == 0)
            {
                return false;
            }

            int clampedIndex = Mathf.Clamp(phraseIndex, 0, phrases.Length - 1);
            string text = phrases[clampedIndex];
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string trimmedText = text.Trim();
            string displayName = string.IsNullOrWhiteSpace(senderDisplayName) ? string.Empty : senderDisplayName.Trim();
            UpsertActiveBubble(m_VisitService.LocalPeerId, displayName, trimmedText, isLocal: true);
            m_VisitService.BroadcastChatBubble(clampedIndex, trimmedText, displayName);
            return true;
        }

        public bool SendCustomChatBubble(string peerId, string displayName, string text)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string resolvedPeerId = string.IsNullOrWhiteSpace(peerId) ? m_VisitService.LocalPeerId : peerId.Trim();
            string resolvedDisplay = string.IsNullOrWhiteSpace(displayName) ? string.Empty : displayName.Trim();
            bool isLocal = string.Equals(resolvedPeerId, m_VisitService.LocalPeerId, StringComparison.Ordinal);
            UpsertActiveBubble(resolvedPeerId, resolvedDisplay, text.Trim(), isLocal);
            return true;
        }

        public string SerializeCurrentLayoutJson()
        {
            var payload = new ClubLayoutFile
            {
                schemaVersion = 1,
                activeThemeId = string.IsNullOrWhiteSpace(ActiveThemeId)
                    ? ClubStudioConfig.ThemeCustom
                    : ActiveThemeId,
                items = new List<ClubPlacedItemRecord>(m_PlacedItems.Count)
            };

            for (int i = 0; i < m_PlacedItems.Count; i++)
            {
                payload.items.Add(m_PlacedItems[i].Clone());
            }

            return JsonUtility.ToJson(payload, prettyPrint: true);
        }

        public int StartLanHosting(IPAddress bindAddress = null, int port = 0)
        {
            ThrowIfDisposed();

            if (IsGuestVisiting || m_WasGuestVisiting)
            {
                StopLanVisit();
            }

            string initialLayoutJson = SerializeCurrentLayoutJson();
            if (m_PlacedItems.Count == 0 && !m_LayoutInitialized && File.Exists(LayoutFilePath))
            {
                try
                {
                    string diskJson = File.ReadAllText(LayoutFilePath, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(diskJson))
                    {
                        initialLayoutJson = diskJson;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"[ClubStudioController] Failed reading initial layout for LAN host: {ex.Message}");
                }
            }

            int boundPort = m_VisitService.StartHost(initialLayoutJson, bindAddress, port);
            m_ForceImmediateAvatarBroadcast = true;
            m_VisitBroadcastAccumSeconds = 0f;
            m_AdvertisedHostedDiyKeys.Clear();
            m_LastAdvertisedHostAvatarId = null;
            m_LastAdvertisedHostAccessoriesKey = null;

            if (m_DiyValidator != null && m_DiyConfig != null)
            {
                DiyPeerSyncService peerSync = EnsureDiyPeerSync();
                if (peerSync != null)
                {
                    try
                    {
                        peerSync.StartHostServer(bindAddress ?? IPAddress.Any, port: 0);
                        AdvertiseActiveHostedDiyAssets(localAvatarActorId: null);
                    }
                    catch (Exception ex) when (ex is SocketException or IOException or ArgumentException)
                    {
                        Debug.LogWarning($"[ClubStudioController] Failed starting LAN DIY peer sync server: {ex.Message}");
                    }
                }
            }

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_VisitService.Labels.toastHostStartedFormat,
                    m_VisitService.HostEndpointDisplay),
                isError: false);
            return boundPort;
        }

        public void StopLanVisit()
        {
            ThrowIfDisposed();

            ClubVisitMode priorMode = m_VisitService.Mode;
            bool wasGuest = priorMode == ClubVisitMode.Visiting || m_WasGuestVisiting;
            m_WasGuestVisiting = false;
            m_VisitBroadcastAccumSeconds = 0f;
            m_ForceImmediateAvatarBroadcast = false;
            m_LastBroadcastActorId = null;
            m_LastBroadcastEmoteId = -1;
            m_LastBroadcastExpressionMood = -1;
            m_LastGuestLayoutJson = null;
            m_LastAdvertisedHostAvatarId = null;
            m_LastAdvertisedHostAccessoriesKey = null;

            StopAndResetDiySyncState(disposePeerSync: false);
            m_ActiveChatBubbles.Clear();
            m_VisitService.Stop();
            DestroyAllRemoteVisitors();

            if (wasGuest)
            {
                ActiveLayoutTask = RestoreOrApplyInitialThemeAsync();
                SetToast(m_VisitService.Labels.toastGuestDisconnected, isError: false);
            }
            else if (priorMode == ClubVisitMode.Hosting)
            {
                SetToast(m_VisitService.Labels.toastHostStopped, isError: false);
            }
        }

        public Task<ClubVisitConnectResult> ConnectToLanHostAsync(
            string endpointText,
            ClubVisitAvatarState localAvatar,
            CancellationToken ct = default)
        {
            ThrowIfDisposed();

            if (!ClubStudioVisitService.TryParseLanEndpoint(endpointText, out IPEndPoint endpoint, out string errorCode))
            {
                string message = string.Equals(errorCode, ClubStudioVisitService.ErrorNonLanEndpointRejected, StringComparison.Ordinal)
                    ? m_VisitService.Labels.errNonLanEndpoint
                    : m_VisitService.Labels.errInvalidEndpoint;
                SetToast(message, isError: true);
                return Task.FromResult(ClubVisitConnectResult.Failure(errorCode, message));
            }

            return ConnectToLanHostAsync(endpoint, localAvatar, ct);
        }

        public async Task<ClubVisitConnectResult> ConnectToLanHostAsync(
            IPEndPoint endpoint,
            ClubVisitAvatarState localAvatar,
            CancellationToken ct = default)
        {
            ThrowIfDisposed();

            if (m_VisitService.Mode != ClubVisitMode.Offline)
            {
                DestroyAllRemoteVisitors();
            }

            StopAndResetDiySyncState(disposePeerSync: false);
            m_LastGuestLayoutJson = null;
            m_LastAdvertisedHostAvatarId = null;
            m_LastAdvertisedHostAccessoriesKey = null;

            ClubVisitAvatarState avatarPayload = localAvatar ?? new ClubVisitAvatarState
            {
                peerId = m_VisitService.LocalPeerId,
                actorId = "naiwa.classic",
                localPos = PlayerLocalPos,
                forward = PlayerForwardLocal
            };

            ClubVisitConnectResult result = await m_VisitService.ConnectToHostAsync(endpoint, avatarPayload, ct)
                .ConfigureAwait(false);

            if (m_Disposed)
            {
                return result;
            }

            if (result.Succeeded)
            {
                m_WasGuestVisiting = true;
                m_ForceImmediateAvatarBroadcast = true;
                m_VisitBroadcastAccumSeconds = 0f;
                SetToast(result.Message, isError: false);
            }
            else
            {
                SetToast(result.Message, isError: true);
            }

            return result;
        }

        public void StepVisitSync(ClubVisitAvatarState localAvatar, float dt)
        {
            ThrowIfDisposed();

            float safeDt = Mathf.Max(0f, dt);

            while (m_VisitService.TryDequeueStatusEvent(out string statusMessage, out bool isError))
            {
                if (!string.IsNullOrEmpty(statusMessage))
                {
                    SetToast(statusMessage, isError);
                }
            }

            if (m_WasGuestVisiting && m_VisitService.Mode != ClubVisitMode.Visiting)
            {
                m_WasGuestVisiting = false;
                m_LastGuestLayoutJson = null;
                StopAndResetDiySyncState(disposePeerSync: false);
                DestroyAllRemoteVisitors();
                ActiveLayoutTask = RestoreOrApplyInitialThemeAsync();
            }

            if (IsGuestVisiting)
            {
                m_WasGuestVisiting = true;
                DrainPendingGuestDiyOffers();
            }

            bool needsGuestLayoutReload = ProcessCompletedDiyTransfers();

            ClubVisitLayoutSnapshot latestSnapshot = null;
            while (m_VisitService.TryDequeueLayoutSnapshot(out ClubVisitLayoutSnapshot nextSnapshot))
            {
                latestSnapshot = nextSnapshot;
            }

            if (latestSnapshot != null && IsGuestVisiting)
            {
                m_LastGuestLayoutJson = latestSnapshot.layoutJson;
                ActiveLayoutTask = ApplyGuestRemoteLayoutAsync(latestSnapshot.layoutJson);
            }
            else if (needsGuestLayoutReload && IsGuestVisiting && !string.IsNullOrEmpty(m_LastGuestLayoutJson))
            {
                ActiveLayoutTask = ApplyGuestRemoteLayoutAsync(m_LastGuestLayoutJson);
            }

            if (m_VisitService.Mode == ClubVisitMode.Hosting && localAvatar != null)
            {
                string currentAccKey = BuildAccessoryKey(localAvatar.accessoryIds);
                if (!string.Equals(m_LastAdvertisedHostAvatarId, localAvatar.actorId, StringComparison.Ordinal) ||
                    !string.Equals(m_LastAdvertisedHostAccessoriesKey, currentAccKey, StringComparison.Ordinal))
                {
                    m_LastAdvertisedHostAvatarId = localAvatar.actorId;
                    m_LastAdvertisedHostAccessoriesKey = currentAccKey;
                    AdvertiseActiveHostedDiyAssets(localAvatar.actorId, localAvatar.accessoryIds);
                }
            }

            if (m_VisitService.Mode != ClubVisitMode.Offline && localAvatar != null)
            {
                float intervalSeconds = Mathf.Max(0.016f, m_VisitService.Labels.stateBroadcastIntervalMs / 1000f);
                m_VisitBroadcastAccumSeconds += safeDt;

                bool keyStateChanged =
                    !string.Equals(m_LastBroadcastActorId, localAvatar.actorId, StringComparison.Ordinal) ||
                    m_LastBroadcastEmoteId != localAvatar.emoteId ||
                    m_LastBroadcastExpressionMood != localAvatar.expressionMood;

                if (m_ForceImmediateAvatarBroadcast || keyStateChanged || m_VisitBroadcastAccumSeconds >= intervalSeconds)
                {
                    m_VisitBroadcastAccumSeconds = 0f;
                    m_ForceImmediateAvatarBroadcast = false;
                    m_LastBroadcastActorId = localAvatar.actorId;
                    m_LastBroadcastEmoteId = localAvatar.emoteId;
                    m_LastBroadcastExpressionMood = localAvatar.expressionMood;
                    m_VisitService.BroadcastLocalAvatarState(localAvatar);
                }
            }

            SyncRemoteVisitors(safeDt);

            bool shouldTickBubbleTimers = !(Application.isPlaying && m_LastStepTimersFrame == Time.frameCount);
            StepChatBubbles(safeDt, shouldTickBubbleTimers);
        }

        public void NotifyPointerOverUi(bool pointerOverUi)
        {
            m_PointerOverUiHint = pointerOverUi;
        }

        public void ToggleDrawer()
        {
            int frame = Time.frameCount;
            if (Application.isPlaying && frame == m_LastDrawerToggleFrame)
            {
                return;
            }

            m_LastDrawerToggleFrame = frame;
            IsDrawerOpen = !IsDrawerOpen;
        }

        public void SetDrawerOpen(bool open)
        {
            IsDrawerOpen = open;
        }

        public void ScrollDrawer(float deltaPixels, float viewportHeight, float rowStride)
        {
            if (!float.IsFinite(deltaPixels) || !float.IsFinite(viewportHeight) || !float.IsFinite(rowStride))
            {
                return;
            }

            float contentHeight = Mathf.Max(0f, m_CatalogItems.Count * rowStride);
            float maxScroll = Mathf.Max(0f, contentHeight - Mathf.Max(1f, viewportHeight));
            DrawerScrollY = Mathf.Clamp(DrawerScrollY + deltaPixels, 0f, maxScroll);
        }

        public void StepTimers(float dt)
        {
            float safeDt = Mathf.Max(0f, dt);
            m_LastStepTimersFrame = Time.frameCount;

            if (ToastRemaining > 0f)
            {
                ToastRemaining = Mathf.Max(0f, ToastRemaining - safeDt);
                if (ToastRemaining <= 0f)
                {
                    StatusToast = string.Empty;
                    LastToastIsError = false;
                }
            }

            if (IsInside && m_SelectionRingObject != null && m_SelectionRingObject.activeSelf)
            {
                m_SelectionPulseTime += safeDt;
                float pulse = 1f + 0.045f * Mathf.Sin(m_SelectionPulseTime * 4.2f);
                ClubPlacedItemRecord sel = SelectedItem;
                float itemScale = sel != null ? Mathf.Clamp(sel.scale, MinItemScale, MaxItemScale) : 1f;
                float diameter = 1.08f * itemScale * pulse;
                m_SelectionRingObject.transform.localScale = new Vector3(diameter, 0.014f, diameter);
            }

            StepChatBubbles(safeDt, tickTime: true);
        }

        public void StepWalkAndCamera(
            Camera cam,
            Keyboard keys,
            Mouse mouse,
            float walkSpeed,
            float dt,
            out Vector3 worldTravelDelta)
        {
            StepWalkAndCamera(cam, keys, mouse, walkSpeed, dt, out worldTravelDelta, m_PointerOverUiHint);
        }

        public void StepWalkAndCamera(
            Camera cam,
            Keyboard keys,
            Mouse mouse,
            float walkSpeed,
            float dt,
            out Vector3 worldTravelDelta,
            bool pointerOverUi)
        {
            ThrowIfDisposed();

            float safeDt = Mathf.Max(0f, dt);
            StepTimers(safeDt);

            if (!IsInside)
            {
                worldTravelDelta = Vector3.zero;
                return;
            }

            Vector2 moveInput = Vector2.zero;

            if (keys != null)
            {
                bool allowSameFrameToggleExit = !(Application.isPlaying && Time.frameCount == m_EnteredFrame);
                if (keys.escapeKey.wasPressedThisFrame || (allowSameFrameToggleExit && keys.jKey.wasPressedThisFrame))
                {
                    ExitStudio(out _);
                    worldTravelDelta = Vector3.zero;
                    return;
                }

                if (keys.tabKey.wasPressedThisFrame)
                {
                    ToggleDrawer();
                }

                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed)
                {
                    moveInput.x -= 1f;
                }

                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed)
                {
                    moveInput.x += 1f;
                }

                if (keys.sKey.isPressed || keys.downArrowKey.isPressed)
                {
                    moveInput.y -= 1f;
                }

                if (keys.wKey.isPressed || keys.upArrowKey.isPressed)
                {
                    moveInput.y += 1f;
                }

                float yawOrbitDir = 0f;
                if (keys.qKey.isPressed)
                {
                    yawOrbitDir -= 1f;
                }

                if (keys.eKey.isPressed)
                {
                    yawOrbitDir += 1f;
                }

                if (Mathf.Abs(yawOrbitDir) > 0f)
                {
                    AdjustCameraOrbit(yawOrbitDir * OrbitYawKeySpeed * safeDt, 0f);
                }

                float zoomDir = 0f;
                if (keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed)
                {
                    zoomDir -= 1f;
                }

                if (keys.minusKey.isPressed || keys.numpadMinusKey.isPressed)
                {
                    zoomDir += 1f;
                }

                if (Mathf.Abs(zoomDir) > 0f)
                {
                    AdjustCameraZoom(zoomDir * ZoomKeySpeed * safeDt);
                }
            }

            if (mouse != null)
            {
                bool rightDown = mouse.rightButton.isPressed;
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    m_RightDragBlockedByUi = pointerOverUi;
                }
                else if (!rightDown)
                {
                    m_RightDragBlockedByUi = false;
                }

                if (rightDown && !m_RightDragBlockedByUi)
                {
                    float pixelScale = 720f / Mathf.Max(Screen.height, 320);
                    Vector2 delta = mouse.delta.ReadValue() * pixelScale;
                    if (delta.sqrMagnitude > 1e-6f)
                    {
                        AdjustCameraOrbit(delta.x * MouseYawSensitivity, -delta.y * MousePitchSensitivity);
                    }
                }

                if (!pointerOverUi)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) >= 100f)
                    {
                        scroll /= 120f;
                    }

                    if (Mathf.Abs(scroll) > 0.001f)
                    {
                        AdjustCameraZoom(-Mathf.Clamp(scroll, -5f, 5f) * ScrollZoomStepMeters);
                    }
                }
            }

            float blend = safeDt >= 0.5f ? 1f : 1f - Mathf.Exp(-CameraSmoothRate * safeDt);
            CameraYawDegrees = Mathf.Repeat(Mathf.LerpAngle(CameraYawDegrees, m_TargetYawDegrees, blend), 360f);
            CameraPitchDegrees = Mathf.Clamp(
                Mathf.Lerp(CameraPitchDegrees, m_TargetPitchDegrees, blend),
                MinCameraPitchDegrees,
                MaxCameraPitchDegrees);
            CameraDistanceMeters = Mathf.Clamp(
                Mathf.Lerp(CameraDistanceMeters, m_TargetDistanceMeters, blend),
                MinCameraDistanceMeters,
                MaxCameraDistanceMeters);

            Vector3 previousWorld = PlayerWorldPos;
            if (moveInput.sqrMagnitude > 1e-5f && safeDt > 0f)
            {
                if (moveInput.sqrMagnitude > 1f)
                {
                    moveInput.Normalize();
                }

                float effectiveSpeed = float.IsFinite(walkSpeed) && walkSpeed > 0.05f ? walkSpeed : 2.62f;
                Quaternion camPlanarRot = Quaternion.Euler(0f, CameraYawDegrees, 0f);
                Vector3 localMoveDir = camPlanarRot * new Vector3(moveInput.x, 0f, moveInput.y);
                localMoveDir.y = 0f;
                if (localMoveDir.sqrMagnitude > 1e-6f)
                {
                    localMoveDir.Normalize();
                }

                Vector3 previousLocal = PlayerLocalPos;
                Vector3 candidateLocal = previousLocal + localMoveDir * (effectiveSpeed * safeDt);
                PlayerLocalPos = ClampWalkLocalPosition(candidateLocal);

                Vector3 actualLocalStep = PlayerLocalPos - previousLocal;
                actualLocalStep.y = 0f;
                if (actualLocalStep.sqrMagnitude > 1e-7f)
                {
                    PlayerForwardLocal = actualLocalStep.normalized;
                }
                else if (localMoveDir.sqrMagnitude > 1e-6f)
                {
                    PlayerForwardLocal = localMoveDir;
                }
            }

            worldTravelDelta = PlayerWorldPos - previousWorld;
            ApplyIndoorCameraTransform(cam);
        }

        public void AdjustCameraOrbit(float deltaYawDegrees, float deltaPitchDegrees)
        {
            if (float.IsFinite(deltaYawDegrees))
            {
                m_TargetYawDegrees = Mathf.Repeat(m_TargetYawDegrees + deltaYawDegrees, 360f);
            }

            if (float.IsFinite(deltaPitchDegrees))
            {
                m_TargetPitchDegrees = Mathf.Clamp(
                    m_TargetPitchDegrees + deltaPitchDegrees,
                    MinCameraPitchDegrees,
                    MaxCameraPitchDegrees);
            }
        }

        public void AdjustCameraZoom(float deltaDistanceMeters)
        {
            if (float.IsFinite(deltaDistanceMeters))
            {
                m_TargetDistanceMeters = Mathf.Clamp(
                    m_TargetDistanceMeters + deltaDistanceMeters,
                    MinCameraDistanceMeters,
                    MaxCameraDistanceMeters);
            }
        }

        public async Task<bool> PlaceItemAsync(
            string itemId,
            Vector3? customLocalPos = null,
            float yawDegrees = 0f,
            float scale = 1f)
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(itemId))
            {
                SetToast(string.Format(m_Config.ui.toastItemMissingFormat, "(empty)"), isError: true);
                return false;
            }

            string trimmedId = itemId.Trim();
            if (!m_CatalogById.TryGetValue(trimmedId, out ClubFurnitureCatalogEntry entry))
            {
                SetToast(string.Format(m_Config.ui.toastItemMissingFormat, trimmedId), isError: true);
                return false;
            }

            if (m_PlacedItems.Count >= m_Config.maxPlacedItems)
            {
                SetToast(string.Format(m_Config.ui.toastLimitReachedFormat, m_Config.maxPlacedItems), isError: true);
                return false;
            }

            EnsureRoomBuiltMaintainingVisibility();

            Vector3 targetLocalPos;
            float appliedYaw;
            if (customLocalPos.HasValue)
            {
                targetLocalPos = ClampItemLocalPosition(customLocalPos.Value);
                appliedYaw = float.IsFinite(yawDegrees) ? Mathf.Repeat(yawDegrees, 360f) : 0f;
            }
            else
            {
                Vector3 forward = PlayerForwardLocal.sqrMagnitude > 1e-5f ? PlayerForwardLocal.normalized : Vector3.forward;
                targetLocalPos = ClampItemLocalPosition(PlayerLocalPos + forward * m_Config.placeAheadDistanceMeters);
                if (float.IsFinite(yawDegrees) && Mathf.Abs(yawDegrees) > 0.001f)
                {
                    appliedYaw = Mathf.Repeat(yawDegrees, 360f);
                }
                else
                {
                    // Every 3D asset faces local -Z; aligning +Z with player forward faces local -Z toward the player.
                    appliedYaw = Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg + entry.defaultYawDegrees, 360f);
                }
            }

            float rawScale = float.IsFinite(scale) && scale > 0.01f ? scale : entry.defaultScale;
            float appliedScale = Mathf.Clamp(rawScale, MinItemScale, MaxItemScale);

            int expectedGeneration = m_LayoutGeneration;
            GameObject spawned;
            try
            {
                spawned = await InstantiateCatalogVisualAsync(entry, targetLocalPos, appliedYaw, appliedScale);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            {
                SetToast(string.Format(m_Config.ui.toastLoadFailedFormat, ex.Message), isError: true);
                return false;
            }

            if (m_Disposed || expectedGeneration != m_LayoutGeneration || IsGuestVisiting)
            {
                ClubUnityObject.DestroySafe(spawned);
                return false;
            }

            if (m_PlacedItems.Count >= m_Config.maxPlacedItems)
            {
                ClubUnityObject.DestroySafe(spawned);
                SetToast(string.Format(m_Config.ui.toastLimitReachedFormat, m_Config.maxPlacedItems), isError: true);
                return false;
            }

            var record = new ClubPlacedItemRecord
            {
                instanceId = Guid.NewGuid().ToString("N").Substring(0, 12),
                itemId = entry.id,
                displayName = entry.displayName,
                isDiy = entry.isDiy,
                diyGlbAbsolutePath = entry.isDiy ? entry.diyGlbAbsolutePath : string.Empty,
                localPosition = targetLocalPos,
                yawDegrees = appliedYaw,
                scale = appliedScale
            };

            m_PlacedItems.Add(record);
            m_PlacedObjects.Add(spawned);
            SelectedIndex = m_PlacedItems.Count - 1;
            ActiveThemeId = ClubStudioConfig.ThemeCustom;
            m_LayoutInitialized = true;

            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_Config.ui.toastPlacedFormat,
                    entry.displayName,
                    m_PlacedItems.Count,
                    m_Config.maxPlacedItems),
                isError: false);
            return true;
        }

        public bool SelectNextItem()
        {
            ThrowIfDisposed();

            if (m_PlacedItems.Count == 0)
            {
                SelectedIndex = -1;
                RefreshSelectionRing();
                SetToast(m_Config.ui.toastNoItems, isError: false);
                return false;
            }

            SelectedIndex = (SelectedIndex + 1) % m_PlacedItems.Count;
            RefreshSelectionRing();

            ClubPlacedItemRecord selected = m_PlacedItems[SelectedIndex];
            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_Config.ui.toastSelectedFormat,
                    ResolveRecordLabel(selected),
                    SelectedIndex + 1,
                    m_PlacedItems.Count),
                isError: false);
            return true;
        }

        public bool SelectItemAt(int index)
        {
            ThrowIfDisposed();

            if (index < 0 || index >= m_PlacedItems.Count)
            {
                return false;
            }

            SelectedIndex = index;
            RefreshSelectionRing();
            return true;
        }

        public bool NudgeSelectedLeft() => NudgeSelected(new Vector3(-m_Config.nudgeStepMeters, 0f, 0f));
        public bool NudgeSelectedRight() => NudgeSelected(new Vector3(m_Config.nudgeStepMeters, 0f, 0f));
        public bool NudgeSelectedForward() => NudgeSelected(new Vector3(0f, 0f, m_Config.nudgeStepMeters));
        public bool NudgeSelectedBack() => NudgeSelected(new Vector3(0f, 0f, -m_Config.nudgeStepMeters));
        public bool RotateSelectedStep() => RotateSelected(m_Config.rotateStepDegrees);

        public bool NudgeSelected(Vector3 localDelta)
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return false;
            }

            if (!float.IsFinite(localDelta.x) || !float.IsFinite(localDelta.y) || !float.IsFinite(localDelta.z))
            {
                throw new ArgumentOutOfRangeException(nameof(localDelta), "Nudge delta must be a finite Vector3.");
            }

            if (!TryGetSelected(out ClubPlacedItemRecord record, out GameObject obj))
            {
                SetToast(m_Config.ui.toastNoItems, isError: false);
                return false;
            }

            Vector3 clamped = ClampItemLocalPosition(record.localPosition + localDelta);
            record.localPosition = clamped;
            if (obj != null)
            {
                obj.transform.localPosition = clamped;
            }

            ActiveThemeId = ClubStudioConfig.ThemeCustom;
            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_Config.ui.toastNudgedFormat,
                    ResolveRecordLabel(record),
                    clamped.x,
                    clamped.z),
                isError: false);
            return true;
        }

        public bool RotateSelected(float deltaYaw)
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return false;
            }

            if (!float.IsFinite(deltaYaw))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaYaw), deltaYaw, "Rotation delta must be finite.");
            }

            if (!TryGetSelected(out ClubPlacedItemRecord record, out GameObject obj))
            {
                SetToast(m_Config.ui.toastNoItems, isError: false);
                return false;
            }

            float nextYaw = Mathf.Repeat(record.yawDegrees + deltaYaw, 360f);
            record.yawDegrees = nextYaw;
            if (obj != null)
            {
                obj.transform.localRotation = Quaternion.Euler(0f, nextYaw, 0f);
            }

            ActiveThemeId = ClubStudioConfig.ThemeCustom;
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_Config.ui.toastRotatedFormat,
                    ResolveRecordLabel(record),
                    nextYaw),
                isError: false);
            return true;
        }

        public bool CycleSelectedScale()
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return false;
            }

            if (!TryGetSelected(out ClubPlacedItemRecord record, out GameObject obj))
            {
                SetToast(m_Config.ui.toastNoItems, isError: false);
                return false;
            }

            float current = float.IsFinite(record.scale) && record.scale > 0.01f ? record.scale : 1f;
            int nearestIdx = 0;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < ScalePresets.Length; i++)
            {
                float diff = Mathf.Abs(ScalePresets[i] - current);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    nearestIdx = i;
                }
            }

            float nextScale = ScalePresets[(nearestIdx + 1) % ScalePresets.Length];
            record.scale = nextScale;
            if (obj != null)
            {
                obj.transform.localScale = Vector3.one * nextScale;
            }

            ActiveThemeId = ClubStudioConfig.ThemeCustom;
            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_Config.ui.toastScaledFormat,
                    ResolveRecordLabel(record),
                    nextScale),
                isError: false);
            return true;
        }

        public bool RemoveSelected()
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return false;
            }

            if (SelectedIndex < 0 || SelectedIndex >= m_PlacedItems.Count)
            {
                SetToast(m_Config.ui.toastNoItems, isError: false);
                return false;
            }

            int removeIdx = SelectedIndex;
            ClubPlacedItemRecord removed = m_PlacedItems[removeIdx];
            GameObject removedObj = removeIdx < m_PlacedObjects.Count ? m_PlacedObjects[removeIdx] : null;

            m_PlacedItems.RemoveAt(removeIdx);
            if (removeIdx < m_PlacedObjects.Count)
            {
                m_PlacedObjects.RemoveAt(removeIdx);
            }

            ClubUnityObject.DestroySafe(removedObj);

            if (m_PlacedItems.Count == 0)
            {
                SelectedIndex = -1;
            }
            else if (SelectedIndex >= m_PlacedItems.Count)
            {
                SelectedIndex = m_PlacedItems.Count - 1;
            }

            ActiveThemeId = m_PlacedItems.Count == 0 ? ClubStudioConfig.ThemeEmpty : ClubStudioConfig.ThemeCustom;
            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            SetToast(
                string.Format(m_Config.ui.toastRemovedFormat, ResolveRecordLabel(removed)),
                isError: false);
            return true;
        }

        public void ClearAllItems()
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return;
            }

            m_LayoutGeneration++;
            m_LayoutInitialized = true;
            DestroyAllSpawnedItemsOnly();
            ActiveThemeId = ClubStudioConfig.ThemeEmpty;
            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();
            SetToast(m_Config.ui.toastCleared, isError: false);
        }

        public Task ApplyThemePresetAsync(string themeId)
        {
            ThrowIfDisposed();

            if (GuardGuestReadOnly())
            {
                return Task.CompletedTask;
            }

            if (string.IsNullOrWhiteSpace(themeId))
            {
                throw new ArgumentException("Theme preset identifier must not be empty.", nameof(themeId));
            }

            string normalized = themeId.Trim().ToLowerInvariant();
            if (normalized != ClubStudioConfig.ThemeNaiwaGallery &&
                normalized != ClubStudioConfig.ThemeCozyLounge &&
                normalized != ClubStudioConfig.ThemeEmpty)
            {
                throw new ArgumentException($"Unsupported Club Studio theme preset '{themeId}'.", nameof(themeId));
            }

            m_LayoutInitialized = true;
            Task task = ApplyThemePresetInternalAsync(normalized, showToast: true);
            ActiveLayoutTask = task;
            return task;
        }

        async Task ApplyThemePresetInternalAsync(string normalizedThemeId, bool showToast)
        {
            int generation = ++m_LayoutGeneration;
            EnsureRoomBuiltMaintainingVisibility();
            DestroyAllSpawnedItemsOnly();
            ActiveThemeId = normalizedThemeId;

            ThemePlacementSpec[] specs = normalizedThemeId switch
            {
                ClubStudioConfig.ThemeNaiwaGallery => NaiwaGallerySpecs,
                ClubStudioConfig.ThemeCozyLounge => CozyLoungeSpecs,
                _ => Array.Empty<ThemePlacementSpec>()
            };

            int limit = Mathf.Min(specs.Length, m_Config.maxPlacedItems);
            for (int i = 0; i < limit; i++)
            {
                ThemePlacementSpec spec = specs[i];
                if (!m_CatalogById.TryGetValue(spec.ItemId, out ClubFurnitureCatalogEntry entry))
                {
                    continue;
                }

                Vector3 clampedPos = ClampItemLocalPosition(spec.LocalPosition);
                float normalizedYaw = Mathf.Repeat(spec.YawDegrees, 360f);
                float clampedScale = Mathf.Clamp(spec.Scale, MinItemScale, MaxItemScale);

                GameObject spawned;
                try
                {
                    spawned = await InstantiateCatalogVisualAsync(entry, clampedPos, normalizedYaw, clampedScale);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
                {
                    Debug.LogWarning($"[ClubStudioController] Failed loading preset item '{spec.ItemId}': {ex.Message}");
                    continue;
                }

                if (m_Disposed || generation != m_LayoutGeneration || IsGuestVisiting)
                {
                    ClubUnityObject.DestroySafe(spawned);
                    return;
                }

                var record = new ClubPlacedItemRecord
                {
                    instanceId = Guid.NewGuid().ToString("N").Substring(0, 12),
                    itemId = entry.id,
                    displayName = entry.displayName,
                    isDiy = false,
                    diyGlbAbsolutePath = string.Empty,
                    localPosition = clampedPos,
                    yawDegrees = normalizedYaw,
                    scale = clampedScale
                };

                m_PlacedItems.Add(record);
                m_PlacedObjects.Add(spawned);
            }

            if (m_Disposed || generation != m_LayoutGeneration || IsGuestVisiting)
            {
                return;
            }

            SelectedIndex = m_PlacedItems.Count > 0 ? 0 : -1;
            ActiveThemeId = normalizedThemeId;
            RefreshSelectionRing();
            PersistLayoutAtomically();
            NotifyHostedLayoutChanged();

            if (showToast)
            {
                string themeDisplay = ResolveThemeDisplayName(normalizedThemeId);
                SetToast(string.Format(m_Config.ui.toastThemeAppliedFormat, themeDisplay), isError: false);
            }
        }

        async Task RestoreOrApplyInitialThemeAsync()
        {
            string layoutPath = LayoutFilePath;
            if (!File.Exists(layoutPath))
            {
                await ApplyThemePresetInternalAsync(m_Config.defaultThemeId.Trim().ToLowerInvariant(), showToast: false);
                return;
            }

            ClubLayoutFile savedLayout = null;
            try
            {
                string rawJson = File.ReadAllText(layoutPath, Encoding.UTF8);
                if (!string.IsNullOrWhiteSpace(rawJson))
                {
                    savedLayout = JsonUtility.FromJson<ClubLayoutFile>(rawJson);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"[ClubStudioController] Failed reading saved studio layout '{layoutPath}': {ex.Message}");
            }

            if (savedLayout == null || savedLayout.items == null)
            {
                await ApplyThemePresetInternalAsync(m_Config.defaultThemeId.Trim().ToLowerInvariant(), showToast: false);
                return;
            }

            int generation = ++m_LayoutGeneration;
            EnsureRoomBuiltMaintainingVisibility();
            DestroyAllSpawnedItemsOnly();

            ActiveThemeId = string.IsNullOrWhiteSpace(savedLayout.activeThemeId)
                ? ClubStudioConfig.ThemeCustom
                : savedLayout.activeThemeId.Trim();

            int count = Mathf.Min(savedLayout.items.Count, m_Config.maxPlacedItems);
            for (int i = 0; i < count; i++)
            {
                ClubPlacedItemRecord record = savedLayout.items[i];
                if (record == null || string.IsNullOrWhiteSpace(record.itemId))
                {
                    continue;
                }

                ClubFurnitureCatalogEntry entry = ResolveCatalogEntryForSavedRecord(record);
                if (entry == null)
                {
                    Debug.LogWarning(
                        $"[ClubStudioController] Skipping saved item '{record.itemId}' because its catalog or DIY asset is unavailable.");
                    continue;
                }

                Vector3 clampedPos = ClampItemLocalPosition(record.localPosition);
                float normalizedYaw = float.IsFinite(record.yawDegrees) ? Mathf.Repeat(record.yawDegrees, 360f) : 0f;
                float clampedScale = float.IsFinite(record.scale) && record.scale > 0.05f
                    ? Mathf.Clamp(record.scale, MinItemScale, MaxItemScale)
                    : entry.defaultScale;

                GameObject spawned;
                try
                {
                    spawned = await InstantiateCatalogVisualAsync(entry, clampedPos, normalizedYaw, clampedScale);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
                {
                    Debug.LogWarning($"[ClubStudioController] Failed restoring item '{record.itemId}': {ex.Message}");
                    continue;
                }

                if (m_Disposed || generation != m_LayoutGeneration)
                {
                    ClubUnityObject.DestroySafe(spawned);
                    return;
                }

                var restored = new ClubPlacedItemRecord
                {
                    instanceId = string.IsNullOrWhiteSpace(record.instanceId)
                        ? Guid.NewGuid().ToString("N").Substring(0, 12)
                        : record.instanceId.Trim(),
                    itemId = entry.id,
                    displayName = string.IsNullOrWhiteSpace(record.displayName) ? entry.displayName : record.displayName.Trim(),
                    isDiy = entry.isDiy,
                    diyGlbAbsolutePath = entry.isDiy ? entry.diyGlbAbsolutePath : string.Empty,
                    localPosition = clampedPos,
                    yawDegrees = normalizedYaw,
                    scale = clampedScale
                };

                m_PlacedItems.Add(restored);
                m_PlacedObjects.Add(spawned);
            }

            if (m_Disposed || generation != m_LayoutGeneration)
            {
                return;
            }

            SelectedIndex = m_PlacedItems.Count > 0 ? 0 : -1;
            RefreshSelectionRing();
            NotifyHostedLayoutChanged();
        }

        async Task ApplyGuestRemoteLayoutAsync(string layoutJson)
        {
            if (m_Disposed || !IsGuestVisiting)
            {
                return;
            }

            m_LastGuestLayoutJson = layoutJson;

            ClubLayoutFile remoteLayout;
            try
            {
                remoteLayout = string.IsNullOrWhiteSpace(layoutJson)
                    ? new ClubLayoutFile()
                    : JsonUtility.FromJson<ClubLayoutFile>(layoutJson);
            }
            catch (ArgumentException ex)
            {
                Debug.LogWarning($"[ClubStudioController] Failed parsing remote layout snapshot: {ex.Message}");
                SetToast(m_VisitService.Labels.errProtocolError, isError: true);
                return;
            }

            if (remoteLayout == null)
            {
                remoteLayout = new ClubLayoutFile();
            }

            int generation = ++m_LayoutGeneration;
            EnsureRoomBuiltMaintainingVisibility();
            DestroyAllSpawnedItemsOnly();

            ActiveThemeId = string.IsNullOrWhiteSpace(remoteLayout.activeThemeId)
                ? ClubStudioConfig.ThemeCustom
                : remoteLayout.activeThemeId.Trim();

            List<ClubPlacedItemRecord> remoteItems = remoteLayout.items ?? new List<ClubPlacedItemRecord>();
            int count = Mathf.Min(remoteItems.Count, m_Config.maxPlacedItems);
            for (int i = 0; i < count; i++)
            {
                ClubPlacedItemRecord record = remoteItems[i];
                if (record == null || string.IsNullOrWhiteSpace(record.itemId))
                {
                    continue;
                }

                string trimmedId = record.itemId.Trim();
                // Security boundary: never read untrusted remote diyGlbAbsolutePath from the host layout snapshot.
                ClubFurnitureCatalogEntry entry;
                if (!TryResolveGuestCatalogEntry(trimmedId, out entry))
                {
                    entry = new ClubFurnitureCatalogEntry
                    {
                        id = trimmedId,
                        displayName = string.IsNullOrWhiteSpace(record.displayName) ? trimmedId : record.displayName.Trim(),
                        category = m_Config.ui.diyCategoryLabel,
                        resourceGlbPath = string.Empty,
                        diyGlbAbsolutePath = string.Empty,
                        targetHeightMeters = 0.85f,
                        defaultScale = 1f,
                        isDiy = false
                    };
                }

                Vector3 clampedPos = ClampItemLocalPosition(record.localPosition);
                float normalizedYaw = float.IsFinite(record.yawDegrees) ? Mathf.Repeat(record.yawDegrees, 360f) : 0f;
                float clampedScale = float.IsFinite(record.scale) && record.scale > 0.05f
                    ? Mathf.Clamp(record.scale, MinItemScale, MaxItemScale)
                    : entry.defaultScale;

                GameObject spawned;
                try
                {
                    spawned = await InstantiateCatalogVisualAsync(entry, clampedPos, normalizedYaw, clampedScale);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
                {
                    Debug.LogWarning($"[ClubStudioController] Failed loading remote layout item '{trimmedId}': {ex.Message}");
                    continue;
                }

                if (m_Disposed || generation != m_LayoutGeneration || !IsGuestVisiting)
                {
                    ClubUnityObject.DestroySafe(spawned);
                    return;
                }

                var guestRecord = new ClubPlacedItemRecord
                {
                    instanceId = string.IsNullOrWhiteSpace(record.instanceId)
                        ? Guid.NewGuid().ToString("N").Substring(0, 12)
                        : record.instanceId.Trim(),
                    itemId = entry.id,
                    displayName = string.IsNullOrWhiteSpace(record.displayName) ? entry.displayName : record.displayName.Trim(),
                    isDiy = entry.isDiy,
                    diyGlbAbsolutePath = string.Empty,
                    localPosition = clampedPos,
                    yawDegrees = normalizedYaw,
                    scale = clampedScale
                };

                m_PlacedItems.Add(guestRecord);
                m_PlacedObjects.Add(spawned);
            }

            if (m_Disposed || generation != m_LayoutGeneration || !IsGuestVisiting)
            {
                return;
            }

            SelectedIndex = -1;
            RefreshSelectionRing();
            // Intentionally never persists to disk: guest visiting must never overwrite studio_layout.json.
            SetToast(
                string.Format(
                    CultureInfo.InvariantCulture,
                    m_VisitService.Labels.toastLayoutSyncedFormat,
                    m_PlacedItems.Count),
                isError: false);
        }

        void SyncRemoteVisitors(float dt)
        {
            m_VisitService.CopyRemoteAvatars(m_RemoteAvatarBuffer);

            if (m_RemoteVisitors.Count > 0)
            {
                m_StaleVisitorIds.Clear();
                foreach (var kv in m_RemoteVisitors)
                {
                    bool stillPresent = false;
                    for (int i = 0; i < m_RemoteAvatarBuffer.Count; i++)
                    {
                        if (string.Equals(m_RemoteAvatarBuffer[i].peerId, kv.Key, StringComparison.Ordinal))
                        {
                            stillPresent = true;
                            break;
                        }
                    }

                    if (!stillPresent)
                    {
                        m_StaleVisitorIds.Add(kv.Key);
                    }
                }

                for (int i = 0; i < m_StaleVisitorIds.Count; i++)
                {
                    string staleId = m_StaleVisitorIds[i];
                    if (m_RemoteVisitors.TryGetValue(staleId, out RemoteVisitorRuntime stale))
                    {
                        stale.ClearAvatar();
                        m_RemoteVisitors.Remove(staleId);
                    }
                }
            }

            if (m_RemoteAvatarBuffer.Count == 0)
            {
                return;
            }

            EnsureRoomBuiltMaintainingVisibility();
            ActorCatalog catalog = EnsureActorCatalog();

            for (int i = 0; i < m_RemoteAvatarBuffer.Count; i++)
            {
                ClubVisitAvatarState state = m_RemoteAvatarBuffer[i];
                if (state == null || string.IsNullOrWhiteSpace(state.peerId))
                {
                    continue;
                }

                bool paper = PaperCast.TryPaperVisitor(state.actorId, out var reader);
                ActorDefinition actorDef = paper ? null : ResolveRemoteActorDefinition(catalog, state.actorId);
                string actorId = paper ? state.actorId : actorDef.id;
                if (!m_RemoteVisitors.TryGetValue(state.peerId, out RemoteVisitorRuntime visitor))
                {
                    visitor = new RemoteVisitorRuntime
                    {
                        PeerId = state.peerId,
                        SmoothedLocalPos = ClampWalkLocalPosition(state.localPos),
                        SmoothedYaw = ForwardToActorYaw(state.forward),
                        LastLocomotionYaw = ForwardToActorYaw(state.forward),
                        FirstFrame = true
                    };
                    m_RemoteVisitors[state.peerId] = visitor;
                }

                if (!string.Equals(visitor.ActorId, actorId, StringComparison.Ordinal))
                {
                    visitor.ClearAvatar();
                    if (paper)
                    {
                        visitor.Costume = PlayerProfile.Costume((int)reader << 3);
                        visitor.PaperReader = new ExploreWalker(m_RoomBuilder.Root, null, null, outfit: visitor.Costume);
                    }
                    else visitor.Actor = new EmbodiedActor(m_RoomBuilder.Root, actorDef.Clone(), m_GlbLoader);
                    visitor.ActorId = actorId;
                    visitor.AccessoriesKey = null;
                    visitor.FirstFrame = true;
                }

                string accKey = BuildAccessoryKey(state.accessoryIds);
                if (!string.Equals(visitor.AccessoriesKey, accKey, StringComparison.Ordinal))
                {
                    visitor.AccessoriesKey = accKey;
                    if (visitor.PaperReader != null)
                    {
                        visitor.Costume.equipped = (Gear)catalog.ComputeLegacyGearMask(state.accessoryIds);
                        visitor.PaperReader.Dress();
                    }
                    else visitor.Actor.SyncAccessories(catalog.ResolveEquippedAccessories(0, state.accessoryIds));
                }

                Vector3 targetLocalPos = ClampWalkLocalPosition(state.localPos);
                float desiredYaw = ForwardToActorYaw(state.forward);

                Vector3 travelStep;
                if (visitor.FirstFrame)
                {
                    visitor.SmoothedLocalPos = targetLocalPos;
                    visitor.SmoothedYaw = desiredYaw;
                    visitor.LastLocomotionYaw = desiredYaw;
                    travelStep = Vector3.zero;
                }
                else
                {
                    Vector3 prevPos = visitor.SmoothedLocalPos;
                    float posBlend = dt >= 0.5f ? 1f : 1f - Mathf.Exp(-14f * dt);
                    visitor.SmoothedLocalPos = Vector3.Lerp(prevPos, targetLocalPos, posBlend);
                    travelStep = visitor.SmoothedLocalPos - prevPos;
                    travelStep.y = 0f;
                }

                EmoteBonePose emotePose = EvaluateRemoteEmotePose(visitor, state.emoteId, state.expressionMood, dt);

                bool hasPlanarStep = travelStep.sqrMagnitude > 1e-6f;
                if (hasPlanarStep)
                {
                    float stepYaw = ForwardToActorYaw(travelStep);
                    visitor.SmoothedYaw = stepYaw;
                    visitor.LastLocomotionYaw = stepYaw;
                }
                else if (!visitor.FirstFrame)
                {
                    visitor.SmoothedYaw = Mathf.MoveTowardsAngle(visitor.SmoothedYaw, desiredYaw, 360f * dt);
                }

                if (visitor.PaperReader != null)
                {
                    visitor.PaperReader.Draw(m_RoomOrigin + visitor.SmoothedLocalPos, 0, 0,
                        hasPlanarStep ? travelStep : Vector3.zero, false,
                        visitor.FirstFrame ? 1f : Mathf.Max(0.0001f, dt), null, visitorYaw: visitor.SmoothedYaw);
                    visitor.FirstFrame = false;
                    continue;
                }

                var frame = new ActorPoseFrame
                {
                    position = m_RoomOrigin + visitor.SmoothedLocalPos,
                    air = 0f,
                    travel = hasPlanarStep ? travelStep : Vector3.zero,
                    cameraYaw = visitor.FirstFrame ? desiredYaw : visitor.LastLocomotionYaw,
                    cameraPitch = 0f,
                    night = false,
                    riding = false,
                    seated = 0f,
                    lean = 0f,
                    roomScale = 1f,
                    emote = emotePose
                };

                visitor.Actor.SetGazeTarget(PlayerWorldPos + Vector3.up * BubbleHeadOffsetMeters, hasPlanarStep ? .2f : .8f);
                visitor.Actor.ApplyFrame(in frame, visitor.FirstFrame ? 1f : Mathf.Max(0.0001f, dt));

                if (!hasPlanarStep && visitor.Actor.Root != null)
                {
                    float emoteYawOffset = emotePose.weight > 0.0001f
                        ? emotePose.rootYawOffset * Mathf.Clamp01(emotePose.weight)
                        : 0f;
                    visitor.Actor.Root.rotation = Quaternion.Euler(0f, visitor.SmoothedYaw + emoteYawOffset, 0f);
                }

                visitor.FirstFrame = false;
            }
        }

        static EmoteBonePose EvaluateRemoteEmotePose(
            RemoteVisitorRuntime visitor,
            int emoteId,
            int expressionMoodRaw,
            float dt)
        {
            int clampedEmote = emoteId >= 1 && emoteId <= MemeEmoteController.MemeCount ? emoteId : 0;
            NaiwaExpressionMood clampedMood = (NaiwaExpressionMood)Mathf.Clamp(expressionMoodRaw, 0, 6);

            EmoteBonePose pose;
            if (clampedEmote > 0)
            {
                if (visitor.DisplayedEmoteId != clampedEmote)
                {
                    visitor.DisplayedEmoteId = clampedEmote;
                    visitor.EmoteElapsed = 0f;
                }

                visitor.EmoteElapsed += dt;
                visitor.EmoteBlendWeight = dt > 0f
                    ? Mathf.MoveTowards(visitor.EmoteBlendWeight, 1f, 6.5f * dt)
                    : 1f;
                pose = MemeEmoteController.EvaluateMemePose(
                    visitor.DisplayedEmoteId,
                    visitor.EmoteElapsed,
                    Mathf.SmoothStep(0f, 1f, visitor.EmoteBlendWeight));
            }
            else
            {
                visitor.EmoteBlendWeight = Mathf.MoveTowards(visitor.EmoteBlendWeight, 0f, 5.5f * dt);
                if (visitor.EmoteBlendWeight <= 0.001f || visitor.DisplayedEmoteId == 0)
                {
                    visitor.EmoteBlendWeight = 0f;
                    visitor.DisplayedEmoteId = 0;
                    pose = EmoteBonePose.Identity;
                }
                else
                {
                    visitor.EmoteElapsed += dt;
                    pose = MemeEmoteController.EvaluateMemePose(
                        visitor.DisplayedEmoteId,
                        visitor.EmoteElapsed,
                        Mathf.SmoothStep(0f, 1f, visitor.EmoteBlendWeight));
                }
            }

            pose.expressionMood = clampedMood;
            return pose;
        }

        ActorCatalog EnsureActorCatalog()
        {
            m_ActorCatalog ??= new ActorCatalog();
            return m_ActorCatalog;
        }

        static ActorDefinition ResolveRemoteActorDefinition(ActorCatalog catalog, string actorId)
        {
            if (!string.IsNullOrWhiteSpace(actorId))
            {
                string trimmed = actorId.Trim();
                if (catalog.TryGetActor(trimmed, out ActorDefinition exact))
                {
                    return exact;
                }

                string stripped = ExtractDiySlug(trimmed, diyGlbAbsolutePath: null, kindPrefix: "diy.avatar.");
                if (!string.IsNullOrEmpty(stripped) &&
                    !string.Equals(stripped, trimmed, StringComparison.Ordinal) &&
                    catalog.TryGetActor(stripped, out ActorDefinition diyExact))
                {
                    return diyExact;
                }
            }

            if (catalog.TryGetActor("naiwa.classic", out ActorDefinition fallbackNaiwa))
            {
                return fallbackNaiwa;
            }

            return catalog.DefaultActor;
        }

        static string BuildAccessoryKey(string[] accessoryIds)
        {
            if (accessoryIds == null || accessoryIds.Length == 0)
            {
                return string.Empty;
            }

            return string.Join("|", accessoryIds);
        }

        static float ForwardToActorYaw(Vector3 forward)
        {
            float fx = float.IsFinite(forward.x) ? forward.x : 0f;
            float fz = float.IsFinite(forward.z) ? forward.z : 1f;
            if (fx * fx + fz * fz <= 1e-6f)
            {
                fx = 0f;
                fz = 1f;
            }

            // EmbodiedActor faces local -Z; Atan2(-x, -z) aligns local -Z with the planar forward direction.
            return Mathf.Repeat(Mathf.Atan2(-fx, -fz) * Mathf.Rad2Deg, 360f);
        }

        void DestroyAllRemoteVisitors()
        {
            foreach (var kv in m_RemoteVisitors)
            {
                kv.Value?.ClearAvatar();
            }

            m_RemoteVisitors.Clear();
            m_RemoteAvatarBuffer.Clear();
            m_StaleVisitorIds.Clear();
        }

        bool GuardGuestReadOnly()
        {
            if (!IsGuestVisiting)
            {
                return false;
            }

            SetToast(m_VisitService.Labels.toastGuestReadOnly, isError: false);
            return true;
        }

        void NotifyHostedLayoutChanged()
        {
            if (m_VisitService.Mode == ClubVisitMode.Hosting)
            {
                m_VisitService.UpdateHostedLayout(SerializeCurrentLayoutJson());
                AdvertiseActiveHostedDiyAssets(m_LastAdvertisedHostAvatarId);
            }
        }

        DiyPeerSyncService EnsureDiyPeerSync()
        {
            if (m_DiyPeerSync == null && m_DiyValidator != null && m_DiyConfig != null)
            {
                m_DiyPeerSync = new DiyPeerSyncService(m_DiyValidator, m_DiyConfig, enabledByDefault: true);
            }

            return m_DiyPeerSync;
        }

        void AdvertiseActiveHostedDiyAssets(string localAvatarActorId, string[] localAccessoryIds = null)
        {
            if (m_Disposed ||
                m_VisitService.Mode != ClubVisitMode.Hosting ||
                m_DiyPeerSync == null ||
                !m_DiyPeerSync.IsHosting)
            {
                return;
            }

            int syncPort = m_DiyPeerSync.ListeningPort;
            if (syncPort < 1 || syncPort > 65535)
            {
                return;
            }

            for (int i = 0; i < m_PlacedItems.Count; i++)
            {
                ClubPlacedItemRecord placed = m_PlacedItems[i];
                if (placed == null || !placed.isDiy)
                {
                    continue;
                }

                string propSlug = ExtractDiySlug(placed.itemId, placed.diyGlbAbsolutePath, kindPrefix: "diy.prop.");
                if (!string.IsNullOrEmpty(propSlug))
                {
                    TryAdvertiseSingleDiyOffer(DiyPackageKind.Prop, propSlug, syncPort);
                }
            }

            if (!string.IsNullOrWhiteSpace(localAvatarActorId))
            {
                string trimmedActorId = localAvatarActorId.Trim();
                bool looksDiyAvatar = trimmedActorId.StartsWith("diy.", StringComparison.OrdinalIgnoreCase);
                string actorGlbPath = null;

                if (m_ActorCatalog != null &&
                    m_ActorCatalog.TryGetActor(trimmedActorId, out ActorDefinition actorDef) &&
                    actorDef != null &&
                    actorDef.isDiy)
                {
                    looksDiyAvatar = true;
                    actorGlbPath = actorDef.diyGlbAbsolutePath;
                }
                else if (!looksDiyAvatar && trimmedActorId.IndexOf('.') < 0)
                {
                    looksDiyAvatar = true;
                }

                if (looksDiyAvatar)
                {
                    string avatarSlug = ExtractDiySlug(trimmedActorId, actorGlbPath, kindPrefix: "diy.avatar.");
                    if (!string.IsNullOrEmpty(avatarSlug))
                    {
                        TryAdvertiseSingleDiyOffer(DiyPackageKind.Avatar, avatarSlug, syncPort);
                    }
                }
            }

            if (localAccessoryIds != null && localAccessoryIds.Length > 0)
            {
                for (int i = 0; i < localAccessoryIds.Length; i++)
                {
                    string rawAcc = localAccessoryIds[i];
                    if (string.IsNullOrWhiteSpace(rawAcc))
                    {
                        continue;
                    }

                    string trimmedAcc = rawAcc.Trim();
                    bool looksDiyAcc = trimmedAcc.StartsWith("diy.", StringComparison.OrdinalIgnoreCase);
                    string accGlbPath = null;

                    if (m_ActorCatalog != null &&
                        m_ActorCatalog.TryGetAccessory(trimmedAcc, out AccessoryDefinition accDef) &&
                        accDef != null &&
                        accDef.isDiy)
                    {
                        looksDiyAcc = true;
                        accGlbPath = accDef.diyGlbAbsolutePath;
                    }
                    else if (!looksDiyAcc && trimmedAcc.IndexOf('.') < 0)
                    {
                        looksDiyAcc = true;
                    }

                    if (looksDiyAcc)
                    {
                        string accSlug = ExtractDiySlug(trimmedAcc, accGlbPath, kindPrefix: "diy.accessory.");
                        if (!string.IsNullOrEmpty(accSlug))
                        {
                            TryAdvertiseSingleDiyOffer(DiyPackageKind.Accessory, accSlug, syncPort);
                        }
                    }
                }
            }
        }

        void TryAdvertiseSingleDiyOffer(DiyPackageKind kind, string slug, int syncPort)
        {
            if (m_DiyPeerSync == null ||
                !m_DiyPeerSync.TryBuildOffer(kind, slug, out DiyPeerOffer offer, out _, out _) ||
                offer == null)
            {
                return;
            }

            string kindToken = kind switch
            {
                DiyPackageKind.Avatar => "avatar",
                DiyPackageKind.Accessory => "accessory",
                _ => "prop"
            };
            string dedupKey = kindToken + ":" + offer.slug + ":" + offer.sha256Hex + ":" + syncPort.ToString(CultureInfo.InvariantCulture);
            if (!m_AdvertisedHostedDiyKeys.Add(dedupKey))
            {
                return;
            }

            m_VisitService.AdvertiseHostedDiyOffer(new ClubVisitDiyAssetOffer
            {
                senderPeerId = m_VisitService.LocalPeerId,
                slug = offer.slug,
                kind = kindToken,
                displayName = offer.displayName,
                sha256Hex = offer.sha256Hex,
                diyPeerSyncPort = syncPort
            });
        }

        void DrainPendingGuestDiyOffers()
        {
            while (m_VisitService.TryDequeueDiyOffer(out ClubVisitDiyAssetOffer offer))
            {
                if (offer == null ||
                    string.IsNullOrWhiteSpace(offer.slug) ||
                    string.IsNullOrWhiteSpace(offer.sha256Hex) ||
                    offer.diyPeerSyncPort < 1 || offer.diyPeerSyncPort > 65535)
                {
                    continue;
                }

                if (!TryParseDiyPackageKind(offer.kind, out DiyPackageKind kind))
                {
                    continue;
                }

                string offerKey = kind + ":" + offer.slug + ":" + offer.sha256Hex;
                if (!m_RequestedDiyOfferKeys.Add(offerKey))
                {
                    continue;
                }

                IPAddress hostIp = m_VisitService.ConnectedHostAddress;
                if (m_DiyValidator == null || m_DiyConfig == null || hostIp == null)
                {
                    continue;
                }

                DiyPeerSyncService peerSync = EnsureDiyPeerSync();
                if (peerSync == null)
                {
                    continue;
                }

                m_DiySyncCts ??= new CancellationTokenSource();
                CancellationToken transferCt = m_DiySyncCts.Token;
                var hostEndpoint = new IPEndPoint(hostIp, offer.diyPeerSyncPort);
                ClubVisitDiyAssetOffer capturedOffer = offer;

                _ = Task.Run(async () =>
                {
                    DiyPeerTransferResult transferResult;
                    try
                    {
                        transferResult = await peerSync.RequestAndInstallPackageAsync(
                            hostEndpoint,
                            kind,
                            capturedOffer.slug,
                            capturedOffer.sha256Hex,
                            transferCt).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (
                        ex is OperationCanceledException or ObjectDisposedException or IOException or SocketException)
                    {
                        transferResult = DiyPeerTransferResult.Failure(
                            DiyPeerSyncService.ErrorNetworkError,
                            ex.Message);
                    }

                    if (!m_Disposed && !transferCt.IsCancellationRequested)
                    {
                        m_CompletedDiyTransfers.Enqueue((capturedOffer, transferResult));
                    }
                }, transferCt);
            }
        }

        bool ProcessCompletedDiyTransfers()
        {
            bool needsGuestLayoutReload = false;

            while (m_CompletedDiyTransfers.TryDequeue(out var completed))
            {
                ClubVisitDiyAssetOffer offer = completed.Offer;
                DiyPeerTransferResult result = completed.Result;
                string assetLabel = offer != null && !string.IsNullOrWhiteSpace(offer.displayName)
                    ? offer.displayName
                    : (offer?.slug ?? string.Empty);

                if (result != null && result.Succeeded)
                {
                    SyncedPeerDiyCount++;
                    DiyScanResult scan = m_DiyValidator != null ? m_DiyValidator.ScanAll() : null;
                    if (scan != null)
                    {
                        try
                        {
                            EnsureActorCatalog().ReplaceDiyEntries(scan.Avatars, scan.Accessories);
                        }
                        catch (ArgumentException ex)
                        {
                            Debug.LogWarning($"[ClubStudioController] Failed refreshing ActorCatalog with synced DIY: {ex.Message}");
                        }

                        if (m_GlbLoader is DiyGlbLoader concreteLoader)
                        {
                            concreteLoader.ApplyScanYawOffsets(scan);
                        }

                        RegisterSyncedDiyPropsIntoCatalog(scan.Props);
                    }

                    if (offer != null && string.Equals(offer.kind, "avatar", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var kv in m_RemoteVisitors)
                        {
                            if (kv.Value != null)
                            {
                                kv.Value.ActorId = null;
                            }
                        }
                    }
                    else if (offer != null && string.Equals(offer.kind, "accessory", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var kv in m_RemoteVisitors)
                        {
                            if (kv.Value != null)
                            {
                                kv.Value.AccessoriesKey = null;
                            }
                        }
                    }
                    else if (offer != null && string.Equals(offer.kind, "prop", StringComparison.OrdinalIgnoreCase))
                    {
                        needsGuestLayoutReload = true;
                    }

                    SetToast(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            m_VisitService.Labels.toastDiyAssetSyncedFormat,
                            assetLabel),
                        isError: false);
                }
                else
                {
                    SetToast(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            m_VisitService.Labels.toastDiySyncFailedFormat,
                            assetLabel),
                        isError: true);
                }
            }

            return needsGuestLayoutReload;
        }

        void RegisterSyncedDiyPropsIntoCatalog(IReadOnlyList<DiyPropDefinition> diyProps)
        {
            if (diyProps == null || diyProps.Count == 0)
            {
                return;
            }

            for (int i = 0; i < diyProps.Count; i++)
            {
                DiyPropDefinition diy = diyProps[i];
                if (diy == null || string.IsNullOrWhiteSpace(diy.id))
                {
                    continue;
                }

                string trimmedId = diy.id.Trim();
                if (m_CatalogById.TryGetValue(trimmedId, out ClubFurnitureCatalogEntry existing) &&
                    existing != null &&
                    !existing.isDiy)
                {
                    continue;
                }

                string display = string.IsNullOrWhiteSpace(diy.displayName) ? trimmedId : diy.displayName.Trim();
                float clampedHeight = float.IsFinite(diy.targetHeightMeters) && diy.targetHeightMeters > 0.05f
                    ? Mathf.Clamp(diy.targetHeightMeters, 0.15f, 3.6f)
                    : 0.85f;

                var entry = new ClubFurnitureCatalogEntry
                {
                    id = trimmedId,
                    displayName = display,
                    category = m_Config.ui.diyCategoryLabel,
                    resourceGlbPath = (diy.resourceGlbPath ?? string.Empty).Trim(),
                    diyGlbAbsolutePath = (diy.diyGlbAbsolutePath ?? string.Empty).Trim(),
                    targetHeightMeters = clampedHeight,
                    defaultScale = 1f,
                    defaultYawDegrees = float.IsFinite(diy.yawDegrees) ? diy.yawDegrees : 0f,
                    isDiy = true
                };

                if (existing != null)
                {
                    int idx = m_CatalogItems.IndexOf(existing);
                    if (idx >= 0)
                    {
                        m_CatalogItems[idx] = entry;
                    }
                    else
                    {
                        m_CatalogItems.Add(entry);
                    }
                }
                else
                {
                    m_CatalogItems.Add(entry);
                }

                m_CatalogById[trimmedId] = entry;
            }
        }

        bool TryResolveGuestCatalogEntry(string trimmedId, out ClubFurnitureCatalogEntry entry)
        {
            if (m_CatalogById.TryGetValue(trimmedId, out entry) && entry != null)
            {
                return true;
            }

            string stripped = ExtractDiySlug(trimmedId, diyGlbAbsolutePath: null, kindPrefix: "diy.prop.");
            if (!string.IsNullOrEmpty(stripped) &&
                !string.Equals(stripped, trimmedId, StringComparison.Ordinal) &&
                m_CatalogById.TryGetValue(stripped, out entry) &&
                entry != null)
            {
                return true;
            }

            entry = null;
            return false;
        }

        void UpsertActiveBubble(string peerId, string displayName, string text, bool isLocal)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            float rawDuration = m_VisitService.Labels.chatBubbleDurationSeconds;
            float duration = float.IsFinite(rawDuration) && rawDuration >= 1f
                ? Mathf.Clamp(rawDuration, 1f, 30f)
                : 4.5f;
            string safePeerId = peerId ?? string.Empty;
            string safeDisplay = displayName ?? string.Empty;
            Vector3 anchor = ComputeBubbleWorldAnchor(safePeerId, isLocal);

            for (int i = 0; i < m_ActiveChatBubbles.Count; i++)
            {
                ActiveClubBubble existing = m_ActiveChatBubbles[i];
                if ((isLocal && existing.IsLocalPlayer) ||
                    (!string.IsNullOrEmpty(safePeerId) && string.Equals(existing.PeerId, safePeerId, StringComparison.Ordinal)))
                {
                    existing.PeerId = safePeerId;
                    existing.DisplayName = safeDisplay;
                    existing.Text = text;
                    existing.RemainingSeconds = duration;
                    existing.TotalDuration = duration;
                    existing.IsLocalPlayer = isLocal;
                    existing.WorldAnchor = anchor;
                    return;
                }
            }

            if (m_ActiveChatBubbles.Count >= MaxActiveChatBubbles)
            {
                m_ActiveChatBubbles.RemoveAt(0);
            }

            m_ActiveChatBubbles.Add(new ActiveClubBubble
            {
                PeerId = safePeerId,
                DisplayName = safeDisplay,
                Text = text,
                RemainingSeconds = duration,
                TotalDuration = duration,
                IsLocalPlayer = isLocal,
                WorldAnchor = anchor
            });
        }

        void StepChatBubbles(float safeDt, bool tickTime)
        {
            while (m_VisitService.TryDequeueIncomingChatBubble(out ClubVisitChatBubble incoming))
            {
                if (incoming != null && !string.IsNullOrWhiteSpace(incoming.text))
                {
                    bool isLocal = string.Equals(incoming.peerId, m_VisitService.LocalPeerId, StringComparison.Ordinal);
                    UpsertActiveBubble(incoming.peerId, incoming.displayName, incoming.text, isLocal);
                }
            }

            for (int i = m_ActiveChatBubbles.Count - 1; i >= 0; i--)
            {
                ActiveClubBubble bubble = m_ActiveChatBubbles[i];
                if (tickTime)
                {
                    bubble.RemainingSeconds -= safeDt;
                }

                if (bubble.RemainingSeconds <= 0f)
                {
                    m_ActiveChatBubbles.RemoveAt(i);
                    continue;
                }

                bubble.WorldAnchor = ComputeBubbleWorldAnchor(bubble.PeerId, bubble.IsLocalPlayer);
            }
        }

        Vector3 ComputeBubbleWorldAnchor(string peerId, bool isLocal)
        {
            if (isLocal)
            {
                return PlayerWorldPos + Vector3.up * BubbleHeadOffsetMeters;
            }

            if (!string.IsNullOrEmpty(peerId) &&
                m_RemoteVisitors.TryGetValue(peerId, out RemoteVisitorRuntime rv) &&
                rv != null)
            {
                return m_RoomOrigin + rv.SmoothedLocalPos + Vector3.up * BubbleHeadOffsetMeters;
            }

            return PlayerWorldPos + new Vector3(0.8f, BubbleHeadOffsetMeters, 0f);
        }

        void StopAndResetDiySyncState(bool disposePeerSync)
        {
            if (m_DiySyncCts != null)
            {
                try
                {
                    m_DiySyncCts.Cancel();
                }
                finally
                {
                    m_DiySyncCts.Dispose();
                    m_DiySyncCts = null;
                }
            }

            if (m_DiyPeerSync != null)
            {
                if (disposePeerSync)
                {
                    m_DiyPeerSync.Dispose();
                    m_DiyPeerSync = null;
                }
                else
                {
                    m_DiyPeerSync.StopHostServer();
                }
            }

            m_RequestedDiyOfferKeys.Clear();
            m_AdvertisedHostedDiyKeys.Clear();
            while (m_CompletedDiyTransfers.TryDequeue(out _))
            {
            }
        }

        static bool TryParseDiyPackageKind(string rawKind, out DiyPackageKind kind)
        {
            kind = DiyPackageKind.Prop;
            if (string.IsNullOrWhiteSpace(rawKind))
            {
                return false;
            }

            switch (rawKind.Trim().ToLowerInvariant())
            {
                case "avatar":
                    kind = DiyPackageKind.Avatar;
                    return true;
                case "accessory":
                    kind = DiyPackageKind.Accessory;
                    return true;
                case "prop":
                    kind = DiyPackageKind.Prop;
                    return true;
                default:
                    return false;
            }
        }

        static string ExtractDiySlug(string rawId, string diyGlbAbsolutePath, string kindPrefix)
        {
            if (!string.IsNullOrWhiteSpace(diyGlbAbsolutePath))
            {
                try
                {
                    string parentDir = Path.GetDirectoryName(diyGlbAbsolutePath.Trim());
                    string folderName = !string.IsNullOrEmpty(parentDir) ? Path.GetFileName(parentDir) : string.Empty;
                    if (!string.IsNullOrWhiteSpace(folderName))
                    {
                        return folderName.Trim();
                    }
                }
                catch (ArgumentException)
                {
                    // Fall back to ID token parsing below.
                }
            }

            if (string.IsNullOrWhiteSpace(rawId))
            {
                return string.Empty;
            }

            string trimmed = rawId.Trim();
            if (!string.IsNullOrEmpty(kindPrefix) &&
                trimmed.StartsWith(kindPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(kindPrefix.Length).Trim();
            }

            if (trimmed.StartsWith("diy.", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(4).Trim();
            }

            return trimmed;
        }

        ClubFurnitureCatalogEntry ResolveCatalogEntryForSavedRecord(ClubPlacedItemRecord record)
        {
            string trimmedId = record.itemId.Trim();
            if (m_CatalogById.TryGetValue(trimmedId, out ClubFurnitureCatalogEntry existing))
            {
                return existing;
            }

            if (record.isDiy && !string.IsNullOrWhiteSpace(record.diyGlbAbsolutePath) && File.Exists(record.diyGlbAbsolutePath))
            {
                return new ClubFurnitureCatalogEntry
                {
                    id = trimmedId,
                    displayName = string.IsNullOrWhiteSpace(record.displayName) ? trimmedId : record.displayName.Trim(),
                    category = m_Config.ui.diyCategoryLabel,
                    diyGlbAbsolutePath = record.diyGlbAbsolutePath.Trim(),
                    resourceGlbPath = string.Empty,
                    targetHeightMeters = 0.85f,
                    defaultScale = 1f,
                    isDiy = true
                };
            }

            return null;
        }

        async Task<GameObject> InstantiateCatalogVisualAsync(
            ClubFurnitureCatalogEntry entry,
            Vector3 localPosition,
            float yawDegrees,
            float scale)
        {
            var itemHolder = new GameObject("StudioItem_" + entry.id);
            Transform holderTransform = itemHolder.transform;
            holderTransform.SetParent(m_RoomBuilder.ItemsRoot, worldPositionStays: false);
            holderTransform.localPosition = localPosition;
            holderTransform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            holderTransform.localScale = Vector3.one * scale;

            try
            {
                GameObject loadedModel = null;
                if (entry.isDiy && !string.IsNullOrWhiteSpace(entry.diyGlbAbsolutePath))
                {
                    loadedModel = await m_GlbLoader.LoadGlbFileAsync(
                        entry.diyGlbAbsolutePath,
                        holderTransform,
                        entry.targetHeightMeters,
                        m_Config.maxDiyTriangles,
                        applyVinylMaterial: true,
                        expectAvatar: false);
                }
                else if (!string.IsNullOrWhiteSpace(entry.resourceGlbPath))
                {
                    TextAsset glbAsset = LoadGlbTextAsset(entry.resourceGlbPath);
                    if (glbAsset != null && glbAsset.bytes != null && glbAsset.bytes.Length >= MinGlbHeaderBytes)
                    {
                        loadedModel = await m_GlbLoader.LoadGlbBytesAsync(
                            glbAsset.bytes,
                            holderTransform,
                            entry.targetHeightMeters,
                            applyVinylMaterial: true);
                    }
                }

                if (loadedModel != null)
                {
                    if (loadedModel.transform.parent != holderTransform)
                    {
                        loadedModel.transform.SetParent(holderTransform, worldPositionStays: false);
                    }

                    loadedModel.transform.localPosition = Vector3.zero;
                    loadedModel.transform.localRotation = Quaternion.identity;
                    loadedModel.transform.localScale = Vector3.one;
                }
                else
                {
                    BuildVinylFallbackVisual(holderTransform, entry);
                }

                return itemHolder;
            }
            catch
            {
                ClubUnityObject.DestroySafe(itemHolder);
                throw;
            }
        }

        static TextAsset LoadGlbTextAsset(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            string trimmed = resourcePath.Trim();
            TextAsset direct = TryLoadSingleResourceVariants(trimmed);
            if (direct != null)
            {
                return direct;
            }

            const string propPrefix = "Models3D/prop_";
            const string modelsPrefix = "Models3D/";
            if (trimmed.StartsWith(propPrefix, StringComparison.Ordinal))
            {
                string withoutPropPrefix = modelsPrefix + trimmed.Substring(propPrefix.Length);
                return TryLoadSingleResourceVariants(withoutPropPrefix);
            }

            if (trimmed.StartsWith(modelsPrefix, StringComparison.Ordinal))
            {
                string withPropPrefix = propPrefix + trimmed.Substring(modelsPrefix.Length);
                return TryLoadSingleResourceVariants(withPropPrefix);
            }

            return null;
        }

        static TextAsset TryLoadSingleResourceVariants(string path)
        {
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset != null)
            {
                return asset;
            }

            if (path.EndsWith(".bytes", StringComparison.OrdinalIgnoreCase))
            {
                asset = Resources.Load<TextAsset>(path.Substring(0, path.Length - 6));
                if (asset != null)
                {
                    return asset;
                }
            }

            if (path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                asset = Resources.Load<TextAsset>(path.Substring(0, path.Length - 4));
                if (asset != null)
                {
                    return asset;
                }
            }
            else
            {
                asset = Resources.Load<TextAsset>(path + ".glb");
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        // Graceful non-origami 3D vinyl furniture/pedestal fallback used only when a binary .bytes resource is absent in headless tests.
        void BuildVinylFallbackVisual(Transform holder, ClubFurnitureCatalogEntry entry)
        {
            var visualGo = new GameObject("VinylFallback_" + entry.id);
            Transform root = visualGo.transform;
            root.SetParent(holder, worldPositionStays: false);

            float h = Mathf.Max(0.25f, entry.targetHeightMeters);
            Material walnut = m_RoomBuilder.GetOrCreateVinylMaterial("6D452A", roughness: 0.34f, subsurface: 0.22f, rimStrength: 0.24f);
            Material cream = m_RoomBuilder.GetOrCreateVinylMaterial("FAF0DC", roughness: 0.36f, subsurface: 0.34f, rimStrength: 0.22f);
            Material brass = m_RoomBuilder.GetOrCreateVinylMaterial("E0AD45", roughness: 0.18f, subsurface: 0.16f, rimStrength: 0.46f, glow: 0.12f);

            switch (entry.id)
            {
                case "prop.campus_bench":
                {
                    AddFallbackBox(root, "BenchSeat", walnut, new Vector3(0f, h * 0.447f, 0f), new Vector3(1.82f, h * 0.08f, 0.58f));
                    AddFallbackBox(root, "Backrest", walnut, new Vector3(0f, h * 0.74f, 0.25f), new Vector3(1.82f, h * 0.52f, 0.08f));
                    foreach (float x in new[] { -0.68f, 0.68f })
                        AddFallbackBox(root, "BenchLeg", walnut, new Vector3(x, h * 0.21f, 0f), new Vector3(0.08f, h * 0.42f, 0.52f));
                    break;
                }
                case "prop.club_sofa":
                {
                    Material cognac = m_RoomBuilder.GetOrCreateVinylMaterial("B5673E", roughness: 0.42f, subsurface: 0.36f, rimStrength: 0.26f);
                    AddFallbackBox(root, "SofaDeck", walnut, new Vector3(0f, h * 0.16f, 0f), new Vector3(1.92f, h * 0.14f, 0.86f));
                    AddFallbackBox(root, "SeatCushion", cognac, new Vector3(0f, h * 0.34f, -0.03f), new Vector3(1.74f, h * 0.24f, 0.76f));
                    AddFallbackBox(root, "Backrest", cognac, new Vector3(0f, h * 0.68f, 0.28f), new Vector3(1.78f, h * 0.56f, 0.24f));
                    AddFallbackCylinder(root, "ArmLeft", cognac, new Vector3(-0.88f, h * 0.50f, 0f), new Vector3(0.24f, 0.82f, 0.24f), new Vector3(90f, 0f, 0f));
                    AddFallbackCylinder(root, "ArmRight", cognac, new Vector3(0.88f, h * 0.50f, 0f), new Vector3(0.24f, 0.82f, 0.24f), new Vector3(90f, 0f, 0f));
                    break;
                }
                case "prop.club_bookshelf":
                {
                    Material tealBox = m_RoomBuilder.GetOrCreateVinylMaterial("2F7C7E", roughness: 0.34f, subsurface: 0.30f, rimStrength: 0.24f);
                    Material coralBox = m_RoomBuilder.GetOrCreateVinylMaterial("E2624F", roughness: 0.34f, subsurface: 0.30f, rimStrength: 0.24f);
                    AddFallbackBox(root, "ShelfCarcass", walnut, new Vector3(0f, h * 0.50f, 0.14f), new Vector3(1.24f, h, 0.06f));
                    AddFallbackBox(root, "SideLeft", walnut, new Vector3(-0.60f, h * 0.50f, 0f), new Vector3(0.06f, h, 0.34f));
                    AddFallbackBox(root, "SideRight", walnut, new Vector3(0.60f, h * 0.50f, 0f), new Vector3(0.06f, h, 0.34f));
                    for (int s = 0; s < 4; s++)
                    {
                        float sy = h * (0.10f + s * 0.28f);
                        AddFallbackBox(root, $"ShelfPlank_{s}", walnut, new Vector3(0f, sy, 0f), new Vector3(1.20f, 0.04f, 0.34f));
                        AddFallbackSphere(root, $"ShelfToy_{s}", s % 2 == 0 ? tealBox : coralBox, new Vector3((s % 2 == 0 ? -0.24f : 0.24f), sy + 0.13f, -0.02f), new Vector3(0.22f, 0.22f, 0.22f));
                    }
                    break;
                }
                case "prop.retro_coffee_table":
                {
                    AddFallbackCylinder(root, "TableTop", walnut, new Vector3(0f, h - 0.03f, 0f), new Vector3(1.06f, 0.06f, 1.06f), Vector3.zero);
                    AddFallbackCylinder(root, "PedestalStem", walnut, new Vector3(0f, h * 0.48f, 0f), new Vector3(0.14f, h * 0.90f, 0.14f), Vector3.zero);
                    AddFallbackCylinder(root, "BaseDisc", brass, new Vector3(0f, 0.025f, 0f), new Vector3(0.56f, 0.05f, 0.56f), Vector3.zero);
                    AddFallbackCylinder(root, "CoffeeCup", cream, new Vector3(-0.16f, h + 0.045f, -0.08f), new Vector3(0.11f, 0.09f, 0.11f), Vector3.zero);
                    break;
                }
                case "prop.potted_plant":
                {
                    Material terra = m_RoomBuilder.GetOrCreateVinylMaterial("C46D45", roughness: 0.48f, subsurface: 0.28f, rimStrength: 0.20f);
                    Material foliage = m_RoomBuilder.GetOrCreateVinylMaterial("488E54", roughness: 0.40f, subsurface: 0.38f, rimStrength: 0.24f);
                    AddFallbackCylinder(root, "PlanterPot", terra, new Vector3(0f, h * 0.18f, 0f), new Vector3(0.42f, h * 0.36f, 0.42f), Vector3.zero);
                    AddFallbackCylinder(root, "Stem", walnut, new Vector3(0f, h * 0.52f, 0f), new Vector3(0.05f, h * 0.48f, 0.05f), Vector3.zero);
                    AddFallbackSphere(root, "CanopyMain", foliage, new Vector3(0f, h * 0.78f, 0f), new Vector3(0.58f, h * 0.42f, 0.58f));
                    AddFallbackSphere(root, "CanopySide", foliage, new Vector3(0.16f, h * 0.64f, -0.10f), new Vector3(0.38f, h * 0.28f, 0.38f));
                    break;
                }
                case "prop.sakura_lantern":
                {
                    Material iron = m_RoomBuilder.GetOrCreateVinylMaterial("3B393E", roughness: 0.36f, subsurface: 0.16f, rimStrength: 0.28f);
                    Material sakura = m_RoomBuilder.GetOrCreateVinylMaterial("F7A8B8", roughness: 0.38f, subsurface: 0.44f, rimStrength: 0.28f);
                    Material warmLamp = m_RoomBuilder.GetOrCreateVinylMaterial("FFF1C7", roughness: 0.18f, subsurface: 0.38f, rimStrength: 0.28f, glow: 0.90f);
                    AddFallbackCylinder(root, "Base", iron, new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.06f, 0.42f), Vector3.zero);
                    AddFallbackCylinder(root, "Pole", iron, new Vector3(0f, h * 0.48f, 0f), new Vector3(0.06f, h * 0.90f, 0.06f), Vector3.zero);
                    AddFallbackSphere(root, "WarmGlobe", warmLamp, new Vector3(0f, h * 0.88f, -0.08f), new Vector3(0.28f, 0.28f, 0.28f));
                    AddFallbackSphere(root, "SakuraBloom", sakura, new Vector3(0.12f, h * 0.74f, -0.04f), new Vector3(0.24f, 0.18f, 0.24f));
                    break;
                }
                default:
                {
                    Material accent = m_RoomBuilder.GetOrCreateVinylMaterial("78C850", roughness: 0.32f, subsurface: 0.38f, rimStrength: 0.30f);
                    AddFallbackCylinder(root, "PedestalBrass", brass, new Vector3(0f, 0.025f, 0f), new Vector3(0.56f, 0.05f, 0.56f), Vector3.zero);
                    AddFallbackCylinder(root, "PedestalPlinth", cream, new Vector3(0f, 0.08f, 0f), new Vector3(0.50f, 0.09f, 0.50f), Vector3.zero);
                    AddFallbackSphere(root, "VinylFigureBody", accent, new Vector3(0f, h * 0.44f, 0f), new Vector3(0.48f, h * 0.52f, 0.44f));
                    AddFallbackSphere(root, "VinylFigureHead", accent, new Vector3(0f, h * 0.80f, -0.02f), new Vector3(0.40f, h * 0.36f, 0.38f));
                    break;
                }
            }
        }

        void AddFallbackBox(Transform parent, string name, Material mat, Vector3 localPos, Vector3 size)
        {
            m_FallbackBoxMesh ??= CreateControllerBoxMesh();
            AttachFallbackPart(parent, name, m_FallbackBoxMesh, mat, localPos, Quaternion.identity, size);
        }

        void AddFallbackCylinder(Transform parent, string name, Material mat, Vector3 localPos, Vector3 scale, Vector3 euler)
        {
            m_FallbackCylinderMesh ??= CreateControllerCylinderMesh(20);
            AttachFallbackPart(parent, name, m_FallbackCylinderMesh, mat, localPos, Quaternion.Euler(euler), scale);
        }

        void AddFallbackSphere(Transform parent, string name, Material mat, Vector3 localPos, Vector3 scale)
        {
            m_FallbackSphereMesh ??= CreateControllerSphereMesh(16, 12);
            AttachFallbackPart(parent, name, m_FallbackSphereMesh, mat, localPos, Quaternion.identity, scale);
        }

        static GameObject AttachFallbackPart(
            Transform parent,
            string name,
            Mesh mesh,
            Material mat,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale)
        {
            var go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            t.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        void EnsureRoomBuiltMaintainingVisibility()
        {
            bool wasBuilt = m_RoomBuilder.IsBuilt;
            m_RoomBuilder.RoomOrigin = m_RoomOrigin;
            m_RoomBuilder.BuildIfNeeded();
            if (!wasBuilt && !IsInside)
            {
                m_RoomBuilder.SetActive(false);
            }

            EnsureSelectionRing();
        }

        void EnsureSelectionRing()
        {
            if (m_SelectionRingObject != null || m_RoomBuilder.Root == null)
            {
                return;
            }

            m_FallbackCylinderMesh ??= CreateControllerCylinderMesh(24);
            Material ringMat = m_RoomBuilder.GetOrCreateVinylMaterial(
                "FFD246",
                roughness: 0.20f,
                subsurface: 0.24f,
                rimStrength: 0.42f,
                glow: 0.72f);

            m_SelectionRingObject = new GameObject("SelectedFurnitureRing");
            Transform t = m_SelectionRingObject.transform;
            t.SetParent(m_RoomBuilder.Root, worldPositionStays: false);
            t.localPosition = new Vector3(0f, 0.016f, 0f);
            t.localScale = new Vector3(1.08f, 0.014f, 1.08f);

            m_SelectionRingObject.AddComponent<MeshFilter>().sharedMesh = m_FallbackCylinderMesh;
            MeshRenderer mr = m_SelectionRingObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ringMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            m_SelectionRingObject.SetActive(false);
        }

        void RefreshSelectionRing()
        {
            if (m_SelectionRingObject == null)
            {
                return;
            }

            ClubPlacedItemRecord selected = SelectedItem;
            if (selected == null)
            {
                m_SelectionRingObject.SetActive(false);
                return;
            }

            float itemScale = Mathf.Clamp(selected.scale, MinItemScale, MaxItemScale);
            float diameter = 1.08f * itemScale;
            m_SelectionRingObject.transform.localPosition = new Vector3(
                selected.localPosition.x,
                selected.localPosition.y + 0.016f,
                selected.localPosition.z);
            m_SelectionRingObject.transform.localScale = new Vector3(diameter, 0.014f, diameter);
            m_SelectionRingObject.SetActive(true);
        }

        void ApplyIndoorCameraTransform(Camera cam)
        {
            if (cam == null)
            {
                return;
            }

            Vector3 localFocus = PlayerLocalPos + Vector3.up * CameraFocusHeightMeters;
            float pitch = Mathf.Clamp(CameraPitchDegrees, MinCameraPitchDegrees, MaxCameraPitchDegrees);
            float distance = Mathf.Clamp(CameraDistanceMeters, MinCameraDistanceMeters, MaxCameraDistanceMeters);

            Vector3 desiredOffset = Quaternion.Euler(pitch, CameraYawDegrees, 0f) * Vector3.back * distance;

            // Clip camera ray smoothly inside the room's inner walls and ceiling so orbiting never clips outside plaster walls.
            float halfW = m_Config.roomInnerSize.x * 0.5f - CameraWallClearanceMeters;
            float halfD = m_Config.roomInnerSize.z * 0.5f - CameraWallClearanceMeters;
            float minY = 0.36f;
            float maxY = m_Config.roomInnerSize.y - CameraWallClearanceMeters;

            float maxT = 1f;
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.x, desiredOffset.x, -halfW, halfW));
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.y, desiredOffset.y, minY, maxY));
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.z, desiredOffset.z, -halfD, halfD));
            maxT = Mathf.Clamp(maxT, 0.18f, 1f);

            Vector3 localCamPos = localFocus + desiredOffset * maxT;
            localCamPos.x = Mathf.Clamp(localCamPos.x, -halfW, halfW);
            localCamPos.y = Mathf.Clamp(localCamPos.y, minY, maxY);
            localCamPos.z = Mathf.Clamp(localCamPos.z, -halfD, halfD);

            Vector3 worldFocus = m_RoomOrigin + localFocus;
            cam.transform.position = m_RoomOrigin + localCamPos;
            cam.transform.LookAt(worldFocus, Vector3.up);
        }

        static float ClipAxisRay(float origin, float delta, float minBound, float maxBound)
        {
            if (delta > 1e-5f)
            {
                return Mathf.Max(0f, (maxBound - origin) / delta);
            }

            if (delta < -1e-5f)
            {
                return Mathf.Max(0f, (minBound - origin) / delta);
            }

            return 1f;
        }

        Vector3 ClampWalkLocalPosition(Vector3 localPos)
        {
            float x = float.IsFinite(localPos.x)
                ? Mathf.Clamp(localPos.x, m_Config.walkBoundsX.x, m_Config.walkBoundsX.y)
                : 0f;
            float z = float.IsFinite(localPos.z)
                ? Mathf.Clamp(localPos.z, m_Config.walkBoundsZ.x, m_Config.walkBoundsZ.y)
                : 0f;
            return new Vector3(x, 0f, z);
        }

        Vector3 ClampItemLocalPosition(Vector3 localPos)
        {
            float x = float.IsFinite(localPos.x)
                ? Mathf.Clamp(localPos.x, m_Config.itemBoundsX.x, m_Config.itemBoundsX.y)
                : 0f;
            float y = float.IsFinite(localPos.y)
                ? Mathf.Clamp(localPos.y, 0f, m_Config.roomInnerSize.y - 0.6f)
                : 0f;
            float z = float.IsFinite(localPos.z)
                ? Mathf.Clamp(localPos.z, m_Config.itemBoundsZ.x, m_Config.itemBoundsZ.y)
                : 0f;
            return new Vector3(x, y, z);
        }

        void PersistLayoutAtomically()
        {
            if (IsGuestVisiting)
            {
                return;
            }

            string json = SerializeCurrentLayoutJson();
            string destinationPath = LayoutFilePath;
            string tempPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                Directory.CreateDirectory(m_SaveDirectoryPath);
                byte[] utf8Bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(json);
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(utf8Bytes, 0, utf8Bytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(destinationPath))
                {
                    File.Replace(tempPath, destinationPath, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(tempPath, destinationPath);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                SetToast(string.Format(m_Config.ui.toastSaveFailedFormat, ex.Message), isError: true);
                Debug.LogWarning($"[ClubStudioController] Failed persisting layout '{destinationPath}': {ex.Message}");
            }
            finally
            {
                TryDeleteTempFile(tempPath);
            }
        }

        static void TryDeleteTempFile(string tempPath)
        {
            if (string.IsNullOrEmpty(tempPath))
            {
                return;
            }

            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException ex)
            {
                Debug.LogWarning($"[ClubStudioController] Failed cleaning temporary file '{tempPath}': {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogWarning($"[ClubStudioController] Permission error cleaning temporary file '{tempPath}': {ex.Message}");
            }
        }

        void LoadBuiltinCatalog()
        {
            m_BuiltinCatalog.Clear();
            if (m_Config.catalog == null)
            {
                return;
            }

            for (int i = 0; i < m_Config.catalog.Length; i++)
            {
                ClubFurnitureCatalogEntry raw = m_Config.catalog[i];
                if (raw == null || string.IsNullOrWhiteSpace(raw.id))
                {
                    continue;
                }

                ClubFurnitureCatalogEntry copy = raw.Clone();
                copy.id = copy.id.Trim();
                copy.displayName = copy.displayName.Trim();
                copy.category = copy.category.Trim();
                copy.resourceGlbPath = (copy.resourceGlbPath ?? string.Empty).Trim();
                copy.diyGlbAbsolutePath = string.Empty;
                copy.isDiy = false;
                m_BuiltinCatalog.Add(copy);
            }
        }

        bool TryGetSelected(out ClubPlacedItemRecord record, out GameObject spawnedObj)
        {
            if (SelectedIndex < 0 || SelectedIndex >= m_PlacedItems.Count)
            {
                record = null;
                spawnedObj = null;
                return false;
            }

            record = m_PlacedItems[SelectedIndex];
            spawnedObj = SelectedIndex < m_PlacedObjects.Count ? m_PlacedObjects[SelectedIndex] : null;
            return record != null;
        }

        static string ResolveRecordLabel(ClubPlacedItemRecord record)
        {
            if (record == null)
            {
                return string.Empty;
            }

            return string.IsNullOrWhiteSpace(record.displayName) ? record.itemId : record.displayName;
        }

        string ResolveThemeDisplayName(string themeId)
        {
            return themeId switch
            {
                ClubStudioConfig.ThemeNaiwaGallery => m_Config.ui.themeNameNaiwaGallery,
                ClubStudioConfig.ThemeCozyLounge => m_Config.ui.themeNameCozyLounge,
                ClubStudioConfig.ThemeEmpty => m_Config.ui.themeNameEmpty,
                _ => themeId
            };
        }

        void SetToast(string message, bool isError)
        {
            StatusToast = message ?? string.Empty;
            LastToastIsError = isError;
            ToastRemaining = string.IsNullOrEmpty(StatusToast) ? 0f : ToastDurationSeconds;
        }

        void DestroyAllSpawnedItemsOnly()
        {
            for (int i = 0; i < m_PlacedObjects.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_PlacedObjects[i]);
            }

            m_PlacedObjects.Clear();
            m_PlacedItems.Clear();
            SelectedIndex = -1;
        }

        Mesh CreateControllerBoxMesh()
        {
            const float h = 0.5f;
            Vector3[] c =
            {
                new Vector3(-h, -h,  h), new Vector3( h, -h,  h), new Vector3( h, -h, -h), new Vector3(-h, -h, -h),
                new Vector3(-h,  h,  h), new Vector3( h,  h,  h), new Vector3( h,  h, -h), new Vector3(-h,  h, -h)
            };

            Vector3[] vertices =
            {
                c[0], c[1], c[2], c[3],
                c[7], c[4], c[0], c[3],
                c[4], c[5], c[1], c[0],
                c[6], c[7], c[3], c[2],
                c[5], c[6], c[2], c[1],
                c[7], c[6], c[5], c[4]
            };

            Vector3[] normals =
            {
                Vector3.down, Vector3.down, Vector3.down, Vector3.down,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.up, Vector3.up, Vector3.up, Vector3.up
            };

            var uvs = new Vector2[24];
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int vBase = face * 4;
                uvs[vBase] = new Vector2(0f, 1f);
                uvs[vBase + 1] = new Vector2(1f, 1f);
                uvs[vBase + 2] = new Vector2(1f, 0f);
                uvs[vBase + 3] = new Vector2(0f, 0f);

                int tBase = face * 6;
                triangles[tBase] = vBase + 3;
                triangles[tBase + 1] = vBase + 1;
                triangles[tBase + 2] = vBase;
                triangles[tBase + 3] = vBase + 3;
                triangles[tBase + 4] = vBase + 2;
                triangles[tBase + 5] = vBase + 1;
            }

            var mesh = new Mesh
            {
                name = "ClubControllerFallbackBox",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_ControllerMeshes.Add(mesh);
            return mesh;
        }

        Mesh CreateControllerCylinderMesh(int segments)
        {
            var verts = new List<Vector3>((segments + 1) * 4 + 2);
            var norms = new List<Vector3>((segments + 1) * 4 + 2);
            var uvs = new List<Vector2>((segments + 1) * 4 + 2);
            var tris = new List<int>(segments * 12);

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector3 radial = new Vector3(cos, 0f, sin);

                verts.Add(new Vector3(cos * 0.5f, -0.5f, sin * 0.5f));
                norms.Add(radial);
                uvs.Add(new Vector2(u, 0f));

                verts.Add(new Vector3(cos * 0.5f, 0.5f, sin * 0.5f));
                norms.Add(radial);
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;

                tris.Add(b0);
                tris.Add(t0);
                tris.Add(b1);

                tris.Add(b1);
                tris.Add(t0);
                tris.Add(t1);
            }

            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * 0.5f, 0.5f, sin * 0.5f));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + i + 1);
                tris.Add(topCenter + 1 + i);
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f));
            norms.Add(Vector3.down);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * 0.5f, -0.5f, sin * 0.5f));
                norms.Add(Vector3.down);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + i + 1);
            }

            var mesh = new Mesh
            {
                name = "ClubControllerFallbackCylinder",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray()
            };
            mesh.RecalculateBounds();
            m_ControllerMeshes.Add(mesh);
            return mesh;
        }

        Mesh CreateControllerSphereMesh(int lonSegments, int latSegments)
        {
            int cols = lonSegments + 1;
            int rows = latSegments + 1;
            var vertices = new Vector3[cols * rows];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[lonSegments * latSegments * 6];

            int vIdx = 0;
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = (float)lat / latSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = (float)lon / lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta));
                    normals[vIdx] = n;
                    vertices[vIdx] = n * 0.5f;
                    uvs[vIdx] = new Vector2(u, v);
                    vIdx++;
                }
            }

            int tIdx = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int cur = lat * cols + lon;
                    int nxt = cur + cols;

                    triangles[tIdx++] = cur;
                    triangles[tIdx++] = cur + 1;
                    triangles[tIdx++] = nxt;

                    triangles[tIdx++] = cur + 1;
                    triangles[tIdx++] = nxt + 1;
                    triangles[tIdx++] = nxt;
                }
            }

            var mesh = new Mesh
            {
                name = "ClubControllerFallbackSphere",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_ControllerMeshes.Add(mesh);
            return mesh;
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ClubStudioController));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            if (IsInside)
            {
                ExitStudioInternal(restoreGuestLayout: false, out _);
            }
            Shader.SetGlobalVector(VinylStudioId, Vector4.zero);

            m_Disposed = true;
            m_LayoutGeneration++;
            m_WasGuestVisiting = false;
            m_LastGuestLayoutJson = null;
            m_LastAdvertisedHostAvatarId = null;
            m_LastAdvertisedHostAccessoriesKey = null;
            m_ActiveChatBubbles.Clear();
            StopAndResetDiySyncState(disposePeerSync: true);
            m_PhotoWall?.Dispose();
            m_VisitService.Dispose();
            DestroyAllRemoteVisitors();
            DestroyAllSpawnedItemsOnly();

            if (m_SelectionRingObject != null)
            {
                ClubUnityObject.DestroySafe(m_SelectionRingObject);
                m_SelectionRingObject = null;
            }

            m_RoomBuilder.Dispose();

            for (int i = 0; i < m_ControllerMeshes.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_ControllerMeshes[i]);
            }

            m_ControllerMeshes.Clear();
            m_FallbackBoxMesh = null;
            m_FallbackCylinderMesh = null;
            m_FallbackSphereMesh = null;
        }
    }
}
