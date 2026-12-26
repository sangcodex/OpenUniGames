// Module responsibility: Pure state machine, orbital camera math, input stepping, real-person
// co-photo coordination, and PNG snapshot persistence for the 3D Campus Photo Mode.
// Adjacent modules: PhotoCoPhotoService handles local webcam/selfie input, 3D standee, and postcard
// compositing; PhotoModeGui renders the viewfinder overlay, Co-Photo drawer, and HUD badge;
// localized Chinese UI strings live in Resources/PhotoModeZh.json.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Localized UI strings loaded from <c>Resources/PhotoModeZh.json</c> so C# source stays 100% English.
    /// </summary>
    [Serializable]
    public sealed class PhotoModeLabels
    {
        public const string DefaultResourcePath = "PhotoModeZh";

        public string title;
        public string badgeLabel;
        public string hintControls;
        public string shutterButton;
        public string poseButton = "Pose [V]";
        public string poseControls;
        public string resetButton;
        public string exitButton;
        public string savedToastFormat;
        public string saveFailedFormat;
        public string orbitLabel;
        public string zoomLabel;

        // Real-Person Co-Photo localized labels
        public string coPhotoToggleButton;
        public string coPhotoModeOff;
        public string coPhotoModeStandee;
        public string coPhotoModePostcard;
        public string coPhotoTabOff;
        public string coPhotoTabStandee;
        public string coPhotoTabPostcard;
        public string coPhotoWebcamStart;
        public string coPhotoWebcamStop;
        public string coPhotoImportSelfie;
        public string coPhotoPastePath;
        public string coPhotoNextSelfie;
        public string coPhotoMirrorButton;
        public string coPhotoMoveLeft;
        public string coPhotoMoveRight;
        public string coPhotoScaleUp;
        public string coPhotoScaleDown;
        public string coPhotoPanelTitle;
        public string coPhotoPrivacyNote;
        public string coPhotoSelfieFolderHint;
        public string coPhotoNoCameraError;
        public string coPhotoNoSelfieError;
        public string coPhotoInvalidFileError;
        public string coPhotoWebcamStarted;
        public string coPhotoWebcamStopped;
        public string coPhotoLoadedSelfieFormat;
        public string coPhotoSavedFormat;
        public string coPhotoPostcardCaption;
        public string coPhotoPostcardDatePrefix;

        // Live color filters, corner stamp stickers, and local photo album labels
        public string filterSectionTitle;
        public string filterNone;
        public string filterWarmFilm;
        public string filterSakuraGlow;
        public string filterVintageFoldbook;
        public string stickerSectionTitle;
        public string stickerNone;
        public string stickerExamPass;
        public string stickerNaiwaFamily;
        public string stickerClubMemory;
        public string albumToggleButton;
        public string albumDrawerTitle;
        public string albumEmptyHint;
        public string albumPrevButton;
        public string albumNextButton;
        public string albumPinFrame1;
        public string albumPinFrame2;
        public string albumPinFrame3;
        public string albumPinnedToastFormat;
        public string albumNoClubWallToast;
        public string albumCountFormat;
        public string filterChangedToastFormat;
        public string stickerChangedToastFormat;

        public static PhotoModeLabels LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Photo mode resource path must not be empty.", nameof(resourcePath));
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcePath.Trim());
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty Photo Mode localization resource '{resourcePath}'.");
            }

            PhotoModeLabels parsed = JsonUtility.FromJson<PhotoModeLabels>(asset.text);
            if (parsed == null)
            {
                throw new InvalidDataException($"Failed to deserialize Photo Mode localization resource '{resourcePath}'.");
            }

            parsed.Validate();
            return parsed;
        }

        public string GetCoPhotoModeLabel(CoPhotoCompositionMode mode)
        {
            switch (mode)
            {
                case CoPhotoCompositionMode.Standee3D:
                    return coPhotoModeStandee;
                case CoPhotoCompositionMode.PostcardPip:
                    return coPhotoModePostcard;
                default:
                    return coPhotoModeOff;
            }
        }

        public string GetCoPhotoTabLabel(CoPhotoCompositionMode mode)
        {
            switch (mode)
            {
                case CoPhotoCompositionMode.Standee3D:
                    return !string.IsNullOrWhiteSpace(coPhotoTabStandee) ? coPhotoTabStandee : coPhotoModeStandee;
                case CoPhotoCompositionMode.PostcardPip:
                    return !string.IsNullOrWhiteSpace(coPhotoTabPostcard) ? coPhotoTabPostcard : coPhotoModePostcard;
                default:
                    return !string.IsNullOrWhiteSpace(coPhotoTabOff) ? coPhotoTabOff : coPhotoModeOff;
            }
        }

        public string GetFilterLabel(CoPhotoFilterKind filter)
        {
            switch (filter)
            {
                case CoPhotoFilterKind.WarmFilm:
                    return !string.IsNullOrWhiteSpace(filterWarmFilm) ? filterWarmFilm : "Warm Film";
                case CoPhotoFilterKind.SakuraGlow:
                    return !string.IsNullOrWhiteSpace(filterSakuraGlow) ? filterSakuraGlow : "Sakura Glow";
                case CoPhotoFilterKind.VintageFoldbook:
                    return !string.IsNullOrWhiteSpace(filterVintageFoldbook) ? filterVintageFoldbook : "Vintage";
                default:
                    return !string.IsNullOrWhiteSpace(filterNone) ? filterNone : "Original";
            }
        }

        public string GetStickerLabel(CoPhotoStickerKind sticker)
        {
            switch (sticker)
            {
                case CoPhotoStickerKind.ExamPass:
                    return !string.IsNullOrWhiteSpace(stickerExamPass) ? stickerExamPass : "Exam Pass";
                case CoPhotoStickerKind.NaiwaFamily:
                    return !string.IsNullOrWhiteSpace(stickerNaiwaFamily) ? stickerNaiwaFamily : "Naiwa Family";
                case CoPhotoStickerKind.ClubMemory:
                    return !string.IsNullOrWhiteSpace(stickerClubMemory) ? stickerClubMemory : "Club Memory";
                default:
                    return !string.IsNullOrWhiteSpace(stickerNone) ? stickerNone : "No Sticker";
            }
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(badgeLabel) ||
                string.IsNullOrWhiteSpace(hintControls) ||
                string.IsNullOrWhiteSpace(shutterButton) ||
                string.IsNullOrWhiteSpace(resetButton) ||
                string.IsNullOrWhiteSpace(exitButton) ||
                string.IsNullOrWhiteSpace(savedToastFormat) ||
                string.IsNullOrWhiteSpace(saveFailedFormat) ||
                string.IsNullOrWhiteSpace(orbitLabel) ||
                string.IsNullOrWhiteSpace(zoomLabel) ||
                string.IsNullOrWhiteSpace(coPhotoToggleButton) ||
                string.IsNullOrWhiteSpace(coPhotoModeOff) ||
                string.IsNullOrWhiteSpace(coPhotoModeStandee) ||
                string.IsNullOrWhiteSpace(coPhotoModePostcard) ||
                string.IsNullOrWhiteSpace(coPhotoWebcamStart) ||
                string.IsNullOrWhiteSpace(coPhotoWebcamStop) ||
                string.IsNullOrWhiteSpace(coPhotoImportSelfie) ||
                string.IsNullOrWhiteSpace(coPhotoPastePath) ||
                string.IsNullOrWhiteSpace(coPhotoNextSelfie) ||
                string.IsNullOrWhiteSpace(coPhotoMirrorButton) ||
                string.IsNullOrWhiteSpace(coPhotoMoveLeft) ||
                string.IsNullOrWhiteSpace(coPhotoMoveRight) ||
                string.IsNullOrWhiteSpace(coPhotoScaleUp) ||
                string.IsNullOrWhiteSpace(coPhotoScaleDown) ||
                string.IsNullOrWhiteSpace(coPhotoPanelTitle) ||
                string.IsNullOrWhiteSpace(coPhotoPrivacyNote) ||
                string.IsNullOrWhiteSpace(coPhotoSelfieFolderHint) ||
                string.IsNullOrWhiteSpace(coPhotoNoCameraError) ||
                string.IsNullOrWhiteSpace(coPhotoNoSelfieError) ||
                string.IsNullOrWhiteSpace(coPhotoInvalidFileError) ||
                string.IsNullOrWhiteSpace(coPhotoWebcamStarted) ||
                string.IsNullOrWhiteSpace(coPhotoWebcamStopped) ||
                string.IsNullOrWhiteSpace(coPhotoLoadedSelfieFormat) ||
                string.IsNullOrWhiteSpace(coPhotoSavedFormat) ||
                string.IsNullOrWhiteSpace(coPhotoPostcardCaption) ||
                string.IsNullOrWhiteSpace(coPhotoPostcardDatePrefix))
            {
                throw new InvalidDataException("PhotoModeZh localization table is missing one or more required labels.");
            }

            if (string.IsNullOrWhiteSpace(filterSectionTitle)) filterSectionTitle = "Color Filter [F]";
            if (string.IsNullOrWhiteSpace(filterNone)) filterNone = "Original";
            if (string.IsNullOrWhiteSpace(filterWarmFilm)) filterWarmFilm = "Warm Film";
            if (string.IsNullOrWhiteSpace(filterSakuraGlow)) filterSakuraGlow = "Sakura Glow";
            if (string.IsNullOrWhiteSpace(filterVintageFoldbook)) filterVintageFoldbook = "Vintage";
            if (string.IsNullOrWhiteSpace(stickerSectionTitle)) stickerSectionTitle = "Stamp Sticker";
            if (string.IsNullOrWhiteSpace(stickerNone)) stickerNone = "No Sticker";
            if (string.IsNullOrWhiteSpace(stickerExamPass)) stickerExamPass = "Exam Pass";
            if (string.IsNullOrWhiteSpace(stickerNaiwaFamily)) stickerNaiwaFamily = "Naiwa Family";
            if (string.IsNullOrWhiteSpace(stickerClubMemory)) stickerClubMemory = "Club Memory";
            if (string.IsNullOrWhiteSpace(albumToggleButton)) albumToggleButton = "Album [L]";
            if (string.IsNullOrWhiteSpace(albumDrawerTitle)) albumDrawerTitle = "Campus Photo Album";
            if (string.IsNullOrWhiteSpace(albumEmptyHint)) albumEmptyHint = "No photos in Photos/ yet. Press Space to capture!";
            if (string.IsNullOrWhiteSpace(albumPrevButton)) albumPrevButton = "Prev";
            if (string.IsNullOrWhiteSpace(albumNextButton)) albumNextButton = "Next";
            if (string.IsNullOrWhiteSpace(albumPinFrame1)) albumPinFrame1 = "Pin Left";
            if (string.IsNullOrWhiteSpace(albumPinFrame2)) albumPinFrame2 = "Pin Center";
            if (string.IsNullOrWhiteSpace(albumPinFrame3)) albumPinFrame3 = "Pin Right";
            if (string.IsNullOrWhiteSpace(albumPinnedToastFormat)) albumPinnedToastFormat = "Mounted to 3D Club Wall Frame #{0}";
            if (string.IsNullOrWhiteSpace(albumNoClubWallToast)) albumNoClubWallToast = "Visit a campus to mount photos onto the 3D Club Wall.";
            if (string.IsNullOrWhiteSpace(albumCountFormat)) albumCountFormat = "{0} / {1}";
            if (string.IsNullOrWhiteSpace(filterChangedToastFormat)) filterChangedToastFormat = "Filter: {0}";
            if (string.IsNullOrWhiteSpace(stickerChangedToastFormat)) stickerChangedToastFormat = "Sticker: {0}";
        }
    }

    /// <summary>
    /// Pure state machine, orbital camera rig, real-person co-photo coordinator, and PNG capture
    /// manager for the 3D Campus Photo Mode. Accepts the output directory via constructor so capture
    /// persistence and orbit math stay decoupled and unit-testable.
    /// </summary>
    /// <example>
    /// <code>
    /// using System.IO;
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// string outDir = Path.Combine(Application.temporaryCachePath, "OrigamiPhotos");
    /// using var photoMode = new PhotoModeController(outDir);
    /// var camGo = new GameObject("PhotoCam");
    /// Camera cam = camGo.AddComponent&lt;Camera&gt;();
    /// cam.transform.position = new Vector3(0f, 1.8f, -3.5f);
    /// photoMode.Enter(cam, Vector3.zero);
    /// photoMode.AdjustOrbit(30f, 5f);
    /// photoMode.StepInputAndCamera(cam, Vector3.zero, keys: null, mouse: null, dt: 0.5f);
    /// Debug.Log($"Active={photoMode.IsActive}, Yaw={photoMode.OrbitYawDegrees:F1}");
    /// photoMode.Exit();
    /// </code>
    /// </example>
    public sealed class PhotoModeController : IDisposable
    {
        public const float MinPitchDegrees = 4f;
        public const float MaxPitchDegrees = 62f;
        public const float MinDistanceMeters = 1.6f;
        public const float MaxDistanceMeters = 9.5f;
        public const float DefaultTargetHeightOffset = 0.55f;
        public const float DefaultPitchDegrees = 18f;
        public const float DefaultDistanceMeters = 3.8f;

        const float OrbitYawKeySpeed = 75f;
        const float OrbitPitchKeySpeed = 45f;
        const float ZoomKeySpeed = 3.2f;
        const float StandeeNudgeTapStep = 0.16f;
        const float StandeeNudgeHoldSpeed = 1.2f;
        const float MouseYawSensitivity = 0.28f;
        const float MousePitchSensitivity = 0.20f;
        const float ScrollZoomStepMeters = 0.52f;
        const float SmoothDampRate = 14f;
        const float ShutterFlashFadeSpeed = 3.6f;
        const float ToastDurationSeconds = 3.5f;

        readonly string m_PhotosDirectory;
        readonly PhotoModeLabels m_Labels;
        readonly PhotoCoPhotoService m_CoPhoto;
        readonly List<string> m_AlbumPhotoPaths = new List<string>(32);

        Texture2D m_SelectedAlbumTexture;

        Camera m_ActiveCamera;
        bool m_SavedOrthographic;
        bool m_HasSavedCameraProjection;

        float m_InitialYawDegrees;
        float m_InitialPitchDegrees = DefaultPitchDegrees;
        float m_InitialDistanceMeters = DefaultDistanceMeters;

        float m_TargetYawDegrees;
        float m_TargetPitchDegrees = DefaultPitchDegrees;
        float m_TargetDistanceMeters = DefaultDistanceMeters;

        int m_EnteredFrame = -1;
        bool m_DragBlockedByUi;
        bool m_Disposed;

        public string PhotosDirectory => m_PhotosDirectory;
        public PhotoModeLabels Labels => m_Labels;
        internal bool CanPose { get; set; }
        internal int ActorPose { get; private set; }
        internal void NextPose()
        {
            if (CanPose) ActorPose = (ActorPose + 1) % 4;
        }
        public PhotoCoPhotoService CoPhoto => m_CoPhoto;

        public event Action<string> PhotoSaved;
        public Action<int, string> OnPinPhotoToClubFrame { get; set; }

        public CoPhotoCompositionMode CoPhotoMode { get; private set; } = CoPhotoCompositionMode.Off;
        public bool IsCoPhotoPanelOpen { get; set; }
        public CoPhotoFilterKind ActiveFilter => m_CoPhoto.ActiveFilter;
        public CoPhotoStickerKind ActiveSticker => m_CoPhoto.ActiveSticker;

        public bool IsAlbumOpen { get; set; }
        public IReadOnlyList<string> AlbumPhotoPaths => m_AlbumPhotoPaths;
        public int SelectedAlbumIndex { get; private set; } = -1;
        public Texture2D SelectedAlbumTexture => m_SelectedAlbumTexture;
        public string SelectedAlbumPath =>
            (SelectedAlbumIndex >= 0 && SelectedAlbumIndex < m_AlbumPhotoPaths.Count)
                ? m_AlbumPhotoPaths[SelectedAlbumIndex]
                : string.Empty;
        public string SelectedAlbumFileName =>
            string.IsNullOrEmpty(SelectedAlbumPath)
                ? string.Empty
                : Path.GetFileName(SelectedAlbumPath);

        public bool IsActive { get; private set; }
        public float OrbitYawDegrees { get; private set; }
        public float OrbitPitchDegrees { get; private set; } = DefaultPitchDegrees;
        public float DistanceMeters { get; private set; } = DefaultDistanceMeters;
        public float TargetHeightOffset { get; set; } = DefaultTargetHeightOffset;

        public float ShutterFlashAlpha { get; private set; }
        public string StatusToast { get; private set; } = string.Empty;
        public float ToastRemaining { get; private set; }
        public bool LastToastIsError { get; private set; }
        public bool PendingCapture { get; set; }
        public bool HideUiForCapture { get; private set; }
        public bool IsCapturing { get; private set; }
        public string LastSavedPath { get; private set; } = string.Empty;

        public PhotoModeController(string photosDirectory, PhotoModeLabels labels = null)
        {
            if (string.IsNullOrWhiteSpace(photosDirectory))
            {
                throw new ArgumentException("Photos directory must not be empty.", nameof(photosDirectory));
            }

            m_PhotosDirectory = Path.GetFullPath(photosDirectory.Trim());
            m_Labels = labels ?? PhotoModeLabels.LoadFromResources();
            m_Labels.Validate();
            m_CoPhoto = new PhotoCoPhotoService(m_PhotosDirectory);
        }

        public void Enter(Camera cam, Vector3 focusPoint)
        {
            if (m_Disposed)
            {
                return;
            }

            Vector3 target = focusPoint + Vector3.up * TargetHeightOffset;
            float yaw = 0f;
            float pitch = DefaultPitchDegrees;
            float distance = DefaultDistanceMeters;

            if (cam != null)
            {
                m_ActiveCamera = cam;
                m_SavedOrthographic = cam.orthographic;
                m_HasSavedCameraProjection = true;
                cam.orthographic = false;

                Vector3 offset = cam.transform.position - target;
                float rawDistance = offset.magnitude;
                if (rawDistance > 0.05f)
                {
                    Vector3 dir = offset / rawDistance;
                    pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg, MinPitchDegrees, MaxPitchDegrees);
                    yaw = Mathf.Repeat(Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg, 360f);
                    distance = Mathf.Clamp(rawDistance, MinDistanceMeters, MaxDistanceMeters);
                }
                else
                {
                    yaw = Mathf.Repeat(cam.transform.eulerAngles.y, 360f);
                }
            }
            else
            {
                m_ActiveCamera = null;
                m_HasSavedCameraProjection = false;
            }

            m_InitialYawDegrees = yaw;
            m_InitialPitchDegrees = pitch;
            m_InitialDistanceMeters = distance;

            OrbitYawDegrees = yaw;
            OrbitPitchDegrees = pitch;
            DistanceMeters = distance;
            m_TargetYawDegrees = yaw;
            m_TargetPitchDegrees = pitch;
            m_TargetDistanceMeters = distance;

            PendingCapture = false;
            m_DragBlockedByUi = false;
            m_EnteredFrame = Time.frameCount;
            ActorPose = 0;
            IsActive = true;

            if (cam != null)
            {
                ApplyCameraTransform(cam, focusPoint);
            }

            Vector3 camPos = cam != null ? cam.transform.position : ComputeCameraPosition(focusPoint);
            m_CoPhoto.SyncStandeeTransform(
                focusPoint,
                camPos,
                visible: IsActive && CoPhotoMode == CoPhotoCompositionMode.Standee3D);
        }

        public void Exit()
        {
            m_CoPhoto.HideStandee();
            m_CoPhoto.StopWebcam();
            IsAlbumOpen = false;
            ClearSelectedAlbumTexture();

            if (!IsActive)
            {
                IsCoPhotoPanelOpen = false;
                return;
            }

            IsActive = false;
            IsCoPhotoPanelOpen = false;
            PendingCapture = false;
            m_DragBlockedByUi = false;

            if (m_HasSavedCameraProjection && m_ActiveCamera != null)
            {
                m_ActiveCamera.orthographic = m_SavedOrthographic;
            }

            m_ActiveCamera = null;
            m_HasSavedCameraProjection = false;
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            Exit();
            m_AlbumPhotoPaths.Clear();
            SelectedAlbumIndex = -1;
            ClearSelectedAlbumTexture();
            m_CoPhoto.Dispose();
        }

        public void ResetFraming()
        {
            m_TargetYawDegrees = m_InitialYawDegrees;
            m_TargetPitchDegrees = Mathf.Clamp(m_InitialPitchDegrees, MinPitchDegrees, MaxPitchDegrees);
            m_TargetDistanceMeters = Mathf.Clamp(m_InitialDistanceMeters, MinDistanceMeters, MaxDistanceMeters);
        }

        public void RequestCapture()
        {
            if (IsActive && !IsCapturing)
            {
                PendingCapture = true;
            }
        }

        public void SetCoPhotoMode(CoPhotoCompositionMode mode)
        {
            if (m_Disposed)
            {
                return;
            }

            CoPhotoMode = mode;
            if (mode != CoPhotoCompositionMode.Off && !m_CoPhoto.HasPortrait)
            {
                m_CoPhoto.TryLoadFromSelfieDirectory(out _);
            }

            if (mode != CoPhotoCompositionMode.Standee3D)
            {
                m_CoPhoto.HideStandee();
            }

            SetInfoToast(m_Labels.GetCoPhotoModeLabel(mode));
        }

        public CoPhotoCompositionMode CycleCoPhotoMode()
        {
            CoPhotoCompositionMode next;
            switch (CoPhotoMode)
            {
                case CoPhotoCompositionMode.Off:
                    next = CoPhotoCompositionMode.Standee3D;
                    break;
                case CoPhotoCompositionMode.Standee3D:
                    next = CoPhotoCompositionMode.PostcardPip;
                    break;
                default:
                    next = CoPhotoCompositionMode.Off;
                    break;
            }

            SetCoPhotoMode(next);
            return CoPhotoMode;
        }

        public void ToggleCoPhotoPanel()
        {
            if (m_Disposed)
            {
                return;
            }

            IsCoPhotoPanelOpen = !IsCoPhotoPanelOpen;
            if (IsCoPhotoPanelOpen && CoPhotoMode == CoPhotoCompositionMode.Off)
            {
                if (!m_CoPhoto.HasPortrait)
                {
                    m_CoPhoto.TryLoadFromSelfieDirectory(out _);
                }

                if (m_CoPhoto.HasPortrait)
                {
                    CoPhotoMode = CoPhotoCompositionMode.Standee3D;
                }
            }
        }

        public bool ToggleWebcam()
        {
            if (m_Disposed)
            {
                return false;
            }

            if (m_CoPhoto.IsWebcamRunning)
            {
                m_CoPhoto.StopWebcam();
                if (!m_CoPhoto.HasPortrait)
                {
                    m_CoPhoto.HideStandee();
                }

                SetInfoToast(m_Labels.coPhotoWebcamStopped);
                return false;
            }

            if (m_CoPhoto.TryStartWebcam(out _))
            {
                if (CoPhotoMode == CoPhotoCompositionMode.Off)
                {
                    CoPhotoMode = CoPhotoCompositionMode.Standee3D;
                }

                SetInfoToast(m_Labels.coPhotoWebcamStarted);
                return true;
            }

            SetDirectErrorToast(m_Labels.coPhotoNoCameraError);
            return false;
        }

        public bool LoadLocalSelfieFromDirectory()
        {
            if (m_Disposed)
            {
                return false;
            }

            if (m_CoPhoto.TryLoadFromSelfieDirectory(out _))
            {
                if (CoPhotoMode == CoPhotoCompositionMode.Off)
                {
                    CoPhotoMode = CoPhotoCompositionMode.Standee3D;
                }

                SetInfoToast(string.Format(m_Labels.coPhotoLoadedSelfieFormat, m_CoPhoto.SourceDisplayName));
                return true;
            }

            SetDirectErrorToast(
                m_CoPhoto.DiscoveredSelfieCount > 0
                    ? m_Labels.coPhotoInvalidFileError
                    : m_Labels.coPhotoNoSelfieError);
            return false;
        }

        public bool CycleLocalSelfie()
        {
            if (m_Disposed)
            {
                return false;
            }

            if (m_CoPhoto.CycleSelfieImage(out _))
            {
                if (CoPhotoMode == CoPhotoCompositionMode.Off)
                {
                    CoPhotoMode = CoPhotoCompositionMode.Standee3D;
                }

                SetInfoToast(string.Format(m_Labels.coPhotoLoadedSelfieFormat, m_CoPhoto.SourceDisplayName));
                return true;
            }

            SetDirectErrorToast(
                m_CoPhoto.DiscoveredSelfieCount > 0
                    ? m_Labels.coPhotoInvalidFileError
                    : m_Labels.coPhotoNoSelfieError);
            return false;
        }

        public bool ImportLocalSelfiePath(string path)
        {
            if (m_Disposed)
            {
                return false;
            }

            if (m_CoPhoto.TryLoadImageFile(path, out _))
            {
                if (CoPhotoMode == CoPhotoCompositionMode.Off)
                {
                    CoPhotoMode = CoPhotoCompositionMode.Standee3D;
                }

                SetInfoToast(string.Format(m_Labels.coPhotoLoadedSelfieFormat, m_CoPhoto.SourceDisplayName));
                return true;
            }

            SetDirectErrorToast(m_Labels.coPhotoInvalidFileError);
            return false;
        }

        public bool ImportSelfieFromPath(string path)
        {
            return ImportLocalSelfiePath(path);
        }

        public void AdjustStandeeOffset(float delta)
        {
            if (float.IsFinite(delta))
            {
                m_CoPhoto.StandeeLateralOffset = m_CoPhoto.StandeeLateralOffset + delta;
            }
        }

        public void AdjustStandeeScale(float delta)
        {
            if (float.IsFinite(delta))
            {
                m_CoPhoto.StandeeScale = m_CoPhoto.StandeeScale + delta;
            }
        }

        public void ToggleSelfieMirror()
        {
            m_CoPhoto.MirrorSelfie = !m_CoPhoto.MirrorSelfie;
        }

        public void SetFilter(CoPhotoFilterKind filter)
        {
            if (m_Disposed)
            {
                return;
            }

            if (!Enum.IsDefined(typeof(CoPhotoFilterKind), filter))
            {
                filter = CoPhotoFilterKind.None;
            }

            m_CoPhoto.ActiveFilter = filter;
            SetInfoToast(string.Format(
                CultureInfo.InvariantCulture,
                m_Labels.filterChangedToastFormat,
                m_Labels.GetFilterLabel(filter)));
        }

        public CoPhotoFilterKind CycleFilter()
        {
            if (m_Disposed)
            {
                return CoPhotoFilterKind.None;
            }

            int next = ((int)m_CoPhoto.ActiveFilter + 1) % 4;
            SetFilter((CoPhotoFilterKind)next);
            return m_CoPhoto.ActiveFilter;
        }

        public void SetSticker(CoPhotoStickerKind sticker)
        {
            if (m_Disposed)
            {
                return;
            }

            if (!Enum.IsDefined(typeof(CoPhotoStickerKind), sticker))
            {
                sticker = CoPhotoStickerKind.None;
            }

            m_CoPhoto.ActiveSticker = sticker;
            SetInfoToast(string.Format(
                CultureInfo.InvariantCulture,
                m_Labels.stickerChangedToastFormat,
                m_Labels.GetStickerLabel(sticker)));
        }

        public CoPhotoStickerKind CycleSticker()
        {
            if (m_Disposed)
            {
                return CoPhotoStickerKind.None;
            }

            int next = ((int)m_CoPhoto.ActiveSticker + 1) % 4;
            SetSticker((CoPhotoStickerKind)next);
            return m_CoPhoto.ActiveSticker;
        }

        public int RefreshAlbum()
        {
            m_AlbumPhotoPaths.Clear();

            if (m_Disposed)
            {
                SelectedAlbumIndex = -1;
                ClearSelectedAlbumTexture();
                return 0;
            }

            if (Directory.Exists(m_PhotosDirectory))
            {
                var entries = new List<AlbumFileEntry>(32);
                try
                {
                    string[] topLevelFiles = Directory.GetFiles(m_PhotosDirectory, "*", SearchOption.TopDirectoryOnly);
                    for (int i = 0; i < topLevelFiles.Length; i++)
                    {
                        string filePath = topLevelFiles[i];
                        if (!IsAlbumSupportedImageExtension(Path.GetExtension(filePath)))
                        {
                            continue;
                        }

                        try
                        {
                            DateTime modifiedUtc = File.GetLastWriteTimeUtc(filePath);
                            entries.Add(new AlbumFileEntry(filePath, modifiedUtc));
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                        {
                            Debug.LogWarning($"[PhotoModeController] Skipping unreadable album entry '{filePath}': {ex.Message}");
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
                {
                    Debug.LogWarning($"[PhotoModeController] Failed to scan album directory '{m_PhotosDirectory}': {ex.Message}");
                }

                entries.Sort((a, b) =>
                {
                    int cmp = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                    return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(b.Path, a.Path);
                });

                for (int i = 0; i < entries.Count; i++)
                {
                    m_AlbumPhotoPaths.Add(entries[i].Path);
                }
            }

            if (m_AlbumPhotoPaths.Count == 0)
            {
                SelectedAlbumIndex = -1;
                ClearSelectedAlbumTexture();
                return 0;
            }

            SelectedAlbumIndex = 0;
            LoadSelectedAlbumTexture();
            return m_AlbumPhotoPaths.Count;
        }

        public void ToggleAlbum()
        {
            if (m_Disposed)
            {
                return;
            }

            IsAlbumOpen = !IsAlbumOpen;
            if (IsAlbumOpen)
            {
                RefreshAlbum();
            }
        }

        public bool SelectAlbumPhoto(int delta)
        {
            if (m_Disposed || m_AlbumPhotoPaths.Count == 0)
            {
                SelectedAlbumIndex = -1;
                ClearSelectedAlbumTexture();
                return false;
            }

            int count = m_AlbumPhotoPaths.Count;
            int baseIndex = SelectedAlbumIndex < 0 ? 0 : SelectedAlbumIndex;
            int nextIndex = ((baseIndex + delta) % count + count) % count;
            SelectedAlbumIndex = nextIndex;
            return LoadSelectedAlbumTexture();
        }

        public bool PinSelectedAlbumPhotoToClubFrame(int frameIndex)
        {
            if (m_Disposed || frameIndex < 0 || frameIndex > 2)
            {
                return false;
            }

            string path = SelectedAlbumPath;
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            if (OnPinPhotoToClubFrame != null)
            {
                OnPinPhotoToClubFrame.Invoke(frameIndex, path);
                SetInfoToast(string.Format(
                    CultureInfo.InvariantCulture,
                    m_Labels.albumPinnedToastFormat,
                    frameIndex + 1));
                return true;
            }

            SetInfoToast(m_Labels.albumNoClubWallToast);
            return false;
        }

        public void AdjustOrbit(float deltaYawDegrees, float deltaPitchDegrees)
        {
            if (float.IsFinite(deltaYawDegrees))
            {
                m_TargetYawDegrees = Mathf.Repeat(m_TargetYawDegrees + deltaYawDegrees, 360f);
            }

            if (float.IsFinite(deltaPitchDegrees))
            {
                m_TargetPitchDegrees = Mathf.Clamp(m_TargetPitchDegrees + deltaPitchDegrees, MinPitchDegrees, MaxPitchDegrees);
            }
        }

        public void AdjustZoom(float deltaDistanceMeters)
        {
            if (float.IsFinite(deltaDistanceMeters))
            {
                m_TargetDistanceMeters = Mathf.Clamp(
                    m_TargetDistanceMeters + deltaDistanceMeters,
                    MinDistanceMeters,
                    MaxDistanceMeters);
            }
        }

        public void StepTimers(float dt)
        {
            float safeDt = Mathf.Max(0f, dt);
            if (ShutterFlashAlpha > 0f)
            {
                ShutterFlashAlpha = Mathf.Max(0f, ShutterFlashAlpha - ShutterFlashFadeSpeed * safeDt);
            }

            if (ToastRemaining > 0f)
            {
                ToastRemaining = Mathf.Max(0f, ToastRemaining - safeDt);
                if (ToastRemaining <= 0f)
                {
                    StatusToast = string.Empty;
                    LastToastIsError = false;
                }
            }
        }

        public void StepInputAndCamera(Camera cam, Vector3 focusPoint, Keyboard keys, Mouse mouse, float dt)
        {
            StepInputAndCamera(cam, focusPoint, keys, mouse, dt, pointerOverUi: false);
        }

        public void StepInputAndCamera(
            Camera cam,
            Vector3 focusPoint,
            Keyboard keys,
            Mouse mouse,
            float dt,
            bool pointerOverUi)
        {
            float safeDt = Mathf.Max(0f, dt);
            StepTimers(safeDt);

            if (!IsActive)
            {
                m_CoPhoto.HideStandee();
                return;
            }

            if (keys != null)
            {
                bool allowSameFrameToggleExit = !(Application.isPlaying && Time.frameCount == m_EnteredFrame);
                if (keys.escapeKey.wasPressedThisFrame || (allowSameFrameToggleExit && keys.pKey.wasPressedThisFrame))
                {
                    Exit();
                    return;
                }

                if (keys.vKey.wasPressedThisFrame) NextPose();

                if (keys.cKey.wasPressedThisFrame)
                {
                    ToggleCoPhotoPanel();
                }

                if (keys.lKey.wasPressedThisFrame)
                {
                    ToggleAlbum();
                }

                if (keys.fKey.wasPressedThisFrame)
                {
                    CycleFilter();
                }

                if (keys.spaceKey.wasPressedThisFrame ||
                    keys.enterKey.wasPressedThisFrame ||
                    keys.numpadEnterKey.wasPressedThisFrame)
                {
                    RequestCapture();
                }

                if (keys.rKey.wasPressedThisFrame)
                {
                    ResetFraming();
                }

                if (CoPhotoMode == CoPhotoCompositionMode.Standee3D)
                {
                    if (keys.leftBracketKey.wasPressedThisFrame)
                    {
                        AdjustStandeeOffset(-StandeeNudgeTapStep);
                    }
                    else if (keys.leftBracketKey.isPressed)
                    {
                        AdjustStandeeOffset(-StandeeNudgeHoldSpeed * safeDt);
                    }

                    if (keys.rightBracketKey.wasPressedThisFrame)
                    {
                        AdjustStandeeOffset(StandeeNudgeTapStep);
                    }
                    else if (keys.rightBracketKey.isPressed)
                    {
                        AdjustStandeeOffset(StandeeNudgeHoldSpeed * safeDt);
                    }
                }

                float yawDir = 0f;
                if (keys.qKey.isPressed || keys.aKey.isPressed || keys.leftArrowKey.isPressed)
                {
                    yawDir -= 1f;
                }

                if (keys.eKey.isPressed || keys.dKey.isPressed || keys.rightArrowKey.isPressed)
                {
                    yawDir += 1f;
                }

                float pitchDir = 0f;
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed)
                {
                    pitchDir += 1f;
                }

                if (keys.sKey.isPressed || keys.downArrowKey.isPressed)
                {
                    pitchDir -= 1f;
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

                if (Mathf.Abs(yawDir) > 0f || Mathf.Abs(pitchDir) > 0f)
                {
                    AdjustOrbit(yawDir * OrbitYawKeySpeed * safeDt, pitchDir * OrbitPitchKeySpeed * safeDt);
                }

                if (Mathf.Abs(zoomDir) > 0f)
                {
                    AdjustZoom(zoomDir * ZoomKeySpeed * safeDt);
                }
            }

            if (mouse != null)
            {
                bool leftDown = mouse.leftButton.isPressed;
                bool rightDown = mouse.rightButton.isPressed;
                bool dragPressed = leftDown || rightDown;
                bool dragBegan = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;

                if (dragBegan)
                {
                    m_DragBlockedByUi = pointerOverUi;
                }
                else if (!dragPressed)
                {
                    m_DragBlockedByUi = false;
                }

                if (dragPressed && !m_DragBlockedByUi)
                {
                    float pixelScale = 720f / Mathf.Max(Screen.height, 320);
                    Vector2 drag = mouse.delta.ReadValue() * pixelScale;
                    if (drag.sqrMagnitude > 1e-6f)
                    {
                        AdjustOrbit(drag.x * MouseYawSensitivity, -drag.y * MousePitchSensitivity);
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
                        AdjustZoom(-Mathf.Clamp(scroll, -5f, 5f) * ScrollZoomStepMeters);
                    }
                }
            }

            float blend = safeDt >= 0.5f ? 1f : 1f - Mathf.Exp(-SmoothDampRate * safeDt);
            OrbitYawDegrees = Mathf.Repeat(Mathf.LerpAngle(OrbitYawDegrees, m_TargetYawDegrees, blend), 360f);
            OrbitPitchDegrees = Mathf.Clamp(
                Mathf.Lerp(OrbitPitchDegrees, m_TargetPitchDegrees, blend),
                MinPitchDegrees,
                MaxPitchDegrees);
            DistanceMeters = Mathf.Clamp(
                Mathf.Lerp(DistanceMeters, m_TargetDistanceMeters, blend),
                MinDistanceMeters,
                MaxDistanceMeters);

            ApplyCameraTransform(cam, focusPoint);

            Vector3 camPos = cam != null ? cam.transform.position : ComputeCameraPosition(focusPoint);
            m_CoPhoto.SyncStandeeTransform(
                focusPoint,
                camPos,
                visible: IsActive && CoPhotoMode == CoPhotoCompositionMode.Standee3D);
        }

        public Vector3 ComputeCameraPosition(Vector3 focusPoint)
        {
            Vector3 target = focusPoint + Vector3.up * TargetHeightOffset;
            float clampedPitch = Mathf.Clamp(OrbitPitchDegrees, MinPitchDegrees, MaxPitchDegrees);
            float clampedDistance = Mathf.Clamp(DistanceMeters, MinDistanceMeters, MaxDistanceMeters);
            Vector3 offset = Quaternion.Euler(clampedPitch, OrbitYawDegrees, 0f) * Vector3.back * clampedDistance;
            return target + offset;
        }

        public void ApplyCameraTransform(Camera cam, Vector3 focusPoint)
        {
            if (cam == null)
            {
                return;
            }

            Vector3 target = focusPoint + Vector3.up * TargetHeightOffset;
            Vector3 position = ComputeCameraPosition(focusPoint);
            cam.transform.position = position;
            cam.transform.LookAt(target, Vector3.up);
            if (IsActive) NaiwaFaceDriver.PhotoCamera(cam);
        }

        public bool SaveCapturedTexture(Texture2D capturedTex)
        {
            return SaveCapturedTexture(capturedTex, out _);
        }

        public bool SaveCapturedTexture(Texture2D capturedTex, out string savedPath)
        {
            savedPath = string.Empty;

            if (capturedTex == null)
            {
                SetErrorToast("Captured texture is null.");
                return false;
            }

            bool isPostcardCoPhoto = CoPhotoMode == CoPhotoCompositionMode.PostcardPip && m_CoPhoto.HasPortrait;
            bool needsFilterOrSticker = ActiveFilter != CoPhotoFilterKind.None || ActiveSticker != CoPhotoStickerKind.None;
            Texture2D composited = null;
            string tempPath = null;
            string destinationPath = null;
            bool savedSuccessfully = false;
            try
            {
                Texture2D textureToEncode = capturedTex;
                if (isPostcardCoPhoto)
                {
                    string dateLabel = m_Labels.coPhotoPostcardDatePrefix +
                        DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    composited = m_CoPhoto.CompositePostcardOnto(
                        capturedTex,
                        m_Labels.coPhotoPostcardCaption,
                        dateLabel);
                    if (composited != null)
                    {
                        textureToEncode = composited;
                    }
                }
                else if (needsFilterOrSticker)
                {
                    composited = m_CoPhoto.ApplyFilterAndSticker(capturedTex, ActiveFilter, ActiveSticker);
                    if (composited != null)
                    {
                        textureToEncode = composited;
                    }
                }

                byte[] pngBytes = textureToEncode.EncodeToPNG();
                if (pngBytes == null || pngBytes.Length == 0)
                {
                    SetErrorToast("PNG encoding returned no data.");
                    return false;
                }

                Directory.CreateDirectory(m_PhotosDirectory);
                destinationPath = BuildUniqueSnapshotPath(isCoPhoto: isPostcardCoPhoto);
                tempPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(pngBytes, 0, pngBytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(tempPath, destinationPath);
                tempPath = null;

                savedPath = destinationPath;
                LastSavedPath = destinationPath;
                ShutterFlashAlpha = 1f;
                string toastFormat = isPostcardCoPhoto ? m_Labels.coPhotoSavedFormat : m_Labels.savedToastFormat;
                SetInfoToast(string.Format(toastFormat, Path.GetFileName(destinationPath)));
                savedSuccessfully = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or UnityException)
            {
                if (!string.IsNullOrEmpty(tempPath))
                {
                    TryDeleteTempFile(tempPath);
                }

                SetErrorToast(ex.Message);
                Debug.LogWarning($"[PhotoModeController] Failed to save snapshot to '{m_PhotosDirectory}': {ex.Message}");
                return false;
            }
            finally
            {
                if (composited != null)
                {
                    EmbodimentUnityObject.DestroySafe(composited);
                }
            }

            if (savedSuccessfully)
            {
                if (IsAlbumOpen)
                {
                    RefreshAlbum();
                }

                PhotoSaved?.Invoke(destinationPath);
            }

            return savedSuccessfully;
        }

        public bool TryStartCapture(MonoBehaviour host)
        {
            if (!PendingCapture || IsCapturing || host == null)
            {
                return false;
            }

            PendingCapture = false;
            host.StartCoroutine(CaptureCoroutine(host));
            return true;
        }

        public IEnumerator CaptureCoroutine(MonoBehaviour host)
        {
            if (IsCapturing)
            {
                yield break;
            }

            IsCapturing = true;
            PendingCapture = false;
            HideUiForCapture = true;
            Texture2D captured = null;

            try
            {
                // Yield one frame so OnGUI skips drawing HUD/viewfinder elements before backbuffer capture.
                yield return null;
                if (host == null)
                {
                    yield break;
                }

                yield return new WaitForEndOfFrame();
                if (host == null)
                {
                    yield break;
                }

                captured = ScreenCapture.CaptureScreenshotAsTexture();
                SaveCapturedTexture(captured);
            }
            finally
            {
                if (captured != null)
                {
                    EmbodimentUnityObject.DestroySafe(captured);
                }

                HideUiForCapture = false;
                IsCapturing = false;
            }
        }

        string BuildUniqueSnapshotPath(bool isCoPhoto)
        {
            string prefix = isCoPhoto ? "OrigamiCampus_CoPhoto_" : "OrigamiCampus_";
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string basePath = Path.Combine(m_PhotosDirectory, $"{prefix}{stamp}.png");
            if (!File.Exists(basePath))
            {
                return basePath;
            }

            for (int suffix = 1; suffix < 1000; suffix++)
            {
                string candidate = Path.Combine(m_PhotosDirectory, $"{prefix}{stamp}_{suffix}.png");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return Path.Combine(m_PhotosDirectory, $"{prefix}{stamp}_{Guid.NewGuid():N}.png");
        }

        void SetInfoToast(string message)
        {
            LastToastIsError = false;
            StatusToast = message ?? string.Empty;
            ToastRemaining = ToastDurationSeconds;
        }

        void SetDirectErrorToast(string message)
        {
            LastToastIsError = true;
            StatusToast = message ?? string.Empty;
            ToastRemaining = ToastDurationSeconds;
        }

        void SetErrorToast(string detail)
        {
            LastToastIsError = true;
            StatusToast = string.Format(m_Labels.saveFailedFormat, detail ?? "Unknown I/O error");
            ToastRemaining = ToastDurationSeconds;
        }

        readonly struct AlbumFileEntry
        {
            public readonly string Path;
            public readonly DateTime LastWriteTimeUtc;

            public AlbumFileEntry(string path, DateTime lastWriteTimeUtc)
            {
                Path = path;
                LastWriteTimeUtc = lastWriteTimeUtc;
            }
        }

        bool LoadSelectedAlbumTexture()
        {
            string path = SelectedAlbumPath;
            if (string.IsNullOrEmpty(path))
            {
                ClearSelectedAlbumTexture();
                return false;
            }

            if (!PhotoCoPhotoService.TryValidateImageFile(path, out byte[] bytes, out string reason))
            {
                Debug.LogWarning($"[PhotoModeController] Rejected album photo '{path}': {reason}");
                ClearSelectedAlbumTexture();
                return false;
            }

            Texture2D decoded = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                name = "PhotoModeAlbumPreview",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            bool loaded = false;
            try
            {
                loaded = ImageConversion.LoadImage(decoded, bytes, markNonReadable: false);
            }
            catch (UnityException ex)
            {
                Debug.LogWarning($"[PhotoModeController] Failed to decode album photo '{path}': {ex.Message}");
                loaded = false;
            }

            if (!loaded || decoded.width <= 0 || decoded.height <= 0)
            {
                EmbodimentUnityObject.DestroySafe(decoded);
                ClearSelectedAlbumTexture();
                return false;
            }

            ClearSelectedAlbumTexture();
            m_SelectedAlbumTexture = decoded;
            return true;
        }

        void ClearSelectedAlbumTexture()
        {
            if (m_SelectedAlbumTexture != null)
            {
                EmbodimentUnityObject.DestroySafe(m_SelectedAlbumTexture);
                m_SelectedAlbumTexture = null;
            }
        }

        static bool IsAlbumSupportedImageExtension(string extension)
        {
            return string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase);
        }

        static void TryDeleteTempFile(string tempPath)
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (IOException ex)
            {
                Debug.LogWarning($"[PhotoModeController] Failed to clean up temporary file '{tempPath}': {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogWarning($"[PhotoModeController] Permission error cleaning up temporary file '{tempPath}': {ex.Message}");
            }
        }
    }
}
