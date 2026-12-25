// Module responsibility: State machine, indoor museum walking with obstacle clearance, wall-clipped 3D orbital camera,
// exhibit proximity detection, chapter selection/teleportation, and commemorative plaque reader state for the History Hall.
// Adjacent modules: Owns HistoryHallBuilder; loads UniversityHistoryPack & HistoryHallUiConfig; rendered by HistoryHallGui.

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.HistoryHall
{
    /// <summary>
    /// Controller for the full-3D University History Hall.
    /// Manages entering and exiting the hall with camera state restoration, walkable indoor movement along the
    /// ceremonial nave and exhibition colonnades, wall-clipped orbital camera framing, exhibit proximity detection,
    /// keyboard shortcuts (1-8, E, Left/Right, I/Esc), and archival plaque reading state.
    /// </summary>
    public sealed class HistoryHallController : IDisposable
    {
        public const float DefaultCameraPitchDegrees = 14.5f;
        public const float MinCameraPitchDegrees = 8f;
        public const float MaxCameraPitchDegrees = 48f;

        public const float DefaultCameraDistanceMeters = 4.55f;
        public const float MinCameraDistanceMeters = 1.95f;
        public const float MaxCameraDistanceMeters = 6.20f;
        public const float CameraFocusHeightMeters = 1.05f;
        public const float IndoorFieldOfViewDegrees = 48f;

        const float OrbitYawKeySpeed = 78f;
        const float ZoomKeySpeed = 2.6f;
        const float MouseYawSensitivity = 0.26f;
        const float MousePitchSensitivity = 0.19f;
        const float ScrollZoomStepMeters = 0.42f;
        const float CameraSmoothRate = 13f;
        const float CameraWallClearanceMeters = 0.30f;
        const float ToastDurationSeconds = 3.4f;

        readonly HistoryHallUiConfig m_Config;
        readonly HistoryHallBuilder m_Builder;

        Vector3 m_HallOrigin;
        Vector3 m_ReturnCampusPosition;

        Camera m_CapturedCamera;
        bool m_HasCapturedCameraState;
        bool m_SavedOrthographic;
        float m_SavedFieldOfView;
        float m_SavedNearClipPlane;

        float m_TargetYawDegrees;
        float m_TargetPitchDegrees = DefaultCameraPitchDegrees;
        float m_TargetDistanceMeters = DefaultCameraDistanceMeters;

        int m_EnteredFrame = -1;
        int m_PointerOverUiFrame = -1;
        bool m_PointerOverUiHint;
        bool m_RightDragBlockedByUi;
        bool m_Disposed;

        public event Action<Vector3> HallExited;

        public bool IsInside { get; private set; }
        public bool IsPlaqueOpen { get; private set; }
        public int SelectedChapterIndex { get; private set; }
        public int NearbyExhibitIndex { get; private set; } = -1;
        public UniversityHistoryPack ActivePack { get; private set; }

        public HistoryHallUiConfig Config => m_Config;
        public HistoryHallBuilder Builder => m_Builder;
        public Vector3 HallOrigin => m_HallOrigin;
        public Vector3 PlayerLocalPos { get; private set; }
        public Vector3 PlayerWorldPos => m_HallOrigin + PlayerLocalPos;
        public Vector3 PlayerForwardLocal { get; private set; } = Vector3.forward;
        public Vector3 LastReturnCampusPosition => m_ReturnCampusPosition;

        public string StatusToast { get; private set; } = string.Empty;
        public float ToastRemaining { get; private set; }
        public bool LastToastIsError { get; private set; }

        public float CameraYawDegrees { get; private set; }
        public float CameraPitchDegrees { get; private set; } = DefaultCameraPitchDegrees;
        public float CameraDistanceMeters { get; private set; } = DefaultCameraDistanceMeters;

        public HistoryChapterRecord SelectedChapter =>
            ActivePack != null &&
            ActivePack.chapters != null &&
            SelectedChapterIndex >= 0 &&
            SelectedChapterIndex < ActivePack.chapters.Length
                ? ActivePack.chapters[SelectedChapterIndex]
                : null;

        public HistoryChapterRecord NearbyChapter =>
            ActivePack != null &&
            ActivePack.chapters != null &&
            NearbyExhibitIndex >= 0 &&
            NearbyExhibitIndex < ActivePack.chapters.Length
                ? ActivePack.chapters[NearbyExhibitIndex]
                : null;

        public HistoryHallController(Transform parent = null, HistoryHallUiConfig config = null)
        {
            m_Config = config ?? HistoryHallUiConfig.LoadFromResources();
            m_Config.Validate();

            m_HallOrigin = m_Config.defaultHallOrigin;
            PlayerLocalPos = ClampWalkLocalPosition(m_Config.entranceLocalPos);
            m_Builder = new HistoryHallBuilder(m_HallOrigin, parent, m_Config.hallInnerSize);
        }

        public void EnterHall(
            Vector3 returnCampusPosition,
            Camera cam,
            string universityId = UniversityHistoryPack.DefaultUniversityId)
        {
            ThrowIfDisposed();

            m_ReturnCampusPosition = returnCampusPosition;
            ActivePack = UniversityHistoryPack.LoadForUniversity(universityId);

            m_Builder.RoomOrigin = m_HallOrigin;
            m_Builder.BuildIfNeeded(ActivePack);
            m_Builder.SetActive(true);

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

            IsPlaqueOpen = false;
            SelectedChapterIndex = 0;
            m_RightDragBlockedByUi = false;
            m_EnteredFrame = Time.frameCount;
            IsInside = true;

            RefreshNearbyExhibitAndHighlight();
            ApplyIndoorCameraTransform(cam);

            SetToast(
                HistoryHallUiConfig.FormatSafe(
                    m_Config.toastEnteredFormat,
                    ActivePack.universityName,
                    ActivePack.foundingYear),
                isError: false);
        }

        public bool ExitHall(out Vector3 returnCampusPosition)
        {
            returnCampusPosition = m_ReturnCampusPosition;
            if (m_Disposed || !IsInside)
            {
                return false;
            }

            IsInside = false;
            IsPlaqueOpen = false;
            NearbyExhibitIndex = -1;
            m_RightDragBlockedByUi = false;
            m_PointerOverUiHint = false;

            RestoreSavedCameraState();
            m_Builder.SetActive(false);

            HallExited?.Invoke(returnCampusPosition);
            return true;
        }

        public void SelectChapter(int index, bool teleportNearExhibit = false)
        {
            ThrowIfDisposed();

            if (ActivePack == null)
            {
                ActivePack = UniversityHistoryPack.LoadForUniversity();
            }

            HistoryChapterRecord[] chapters = ActivePack.chapters;
            if (chapters == null || chapters.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, chapters.Length - 1);
            SelectedChapterIndex = clamped;

            if (teleportNearExhibit && m_Builder.IsBuilt)
            {
                Vector3 standPos = ClampWalkLocalPosition(m_Builder.GetExhibitStandLocalPosition(clamped));
                Vector3 faceDir = m_Builder.GetExhibitFaceForwardLocal(clamped);
                PlayerLocalPos = standPos;
                PlayerForwardLocal = faceDir;

                // Gently frame the vitrine over the visitor's shoulder with a small angle toward the grand hall nave.
                float baseYaw = Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg;
                float naveBias = standPos.x < 0f ? -12f : 12f;
                m_TargetYawDegrees = Mathf.Repeat(baseYaw + naveBias, 360f);
                m_TargetPitchDegrees = 13.5f;
                m_TargetDistanceMeters = 3.85f;
                NearbyExhibitIndex = clamped;
            }

            m_Builder.SetHighlightedExhibit(clamped);

            HistoryChapterRecord chapter = chapters[clamped];
            SetToast(
                HistoryHallUiConfig.FormatSafe(
                    m_Config.toastChapterFocusFormat,
                    chapter.chapterNumber,
                    chapter.period,
                    chapter.title),
                isError: false);
        }

        public void StepChapter(int delta, bool teleportNearExhibit = false)
        {
            ThrowIfDisposed();

            if (ActivePack == null || ActivePack.chapters == null || ActivePack.chapters.Length == 0)
            {
                return;
            }

            int count = ActivePack.chapters.Length;
            int next = ((SelectedChapterIndex + delta) % count + count) % count;
            SelectChapter(next, teleportNearExhibit);
        }

        public void OpenSelectedPlaque()
        {
            ThrowIfDisposed();

            if (ActivePack == null)
            {
                ActivePack = UniversityHistoryPack.LoadForUniversity();
            }

            IsPlaqueOpen = true;
            m_Builder.SetHighlightedExhibit(SelectedChapterIndex);
        }

        public void ClosePlaque()
        {
            ThrowIfDisposed();
            IsPlaqueOpen = false;
            RefreshNearbyExhibitAndHighlight();
        }

        public void TogglePlaque()
        {
            ThrowIfDisposed();

            if (IsPlaqueOpen)
            {
                ClosePlaque();
                return;
            }

            if (NearbyExhibitIndex >= 0 && NearbyExhibitIndex != SelectedChapterIndex)
            {
                SelectChapter(NearbyExhibitIndex, teleportNearExhibit: false);
            }

            OpenSelectedPlaque();
        }

        public void NotifyPointerOverUi(bool pointerOverUi)
        {
            m_PointerOverUiHint = pointerOverUi;
            m_PointerOverUiFrame = Time.frameCount;
        }

        public void ShowStatusToast(string message, bool isError = false)
        {
            SetToast(message, isError);
        }

        public void StepTimers(float dt)
        {
            float safeDt = Mathf.Max(0f, dt);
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

        public void StepWalkAndCamera(
            Camera cam,
            Keyboard keys,
            Mouse mouse,
            float walkSpeed,
            float dt,
            out Vector3 worldTravelDelta,
            bool pointerOverUi = false)
        {
            ThrowIfDisposed();

            float safeDt = Mathf.Max(0f, dt);
            StepTimers(safeDt);

            if (!IsInside)
            {
                worldTravelDelta = Vector3.zero;
                return;
            }

            bool effectivePointerOverUi = pointerOverUi || (m_PointerOverUiHint && m_PointerOverUiFrame == Time.frameCount);
            Vector2 moveInput = Vector2.zero;

            if (keys != null)
            {
                bool allowSameFrameToggleExit = !(Application.isPlaying && Time.frameCount == m_EnteredFrame);

                if (keys.escapeKey.wasPressedThisFrame)
                {
                    if (IsPlaqueOpen)
                    {
                        ClosePlaque();
                    }
                    else if (allowSameFrameToggleExit)
                    {
                        ExitHall(out _);
                        worldTravelDelta = Vector3.zero;
                        return;
                    }
                }

                if (allowSameFrameToggleExit && keys.iKey.wasPressedThisFrame)
                {
                    ExitHall(out _);
                    worldTravelDelta = Vector3.zero;
                    return;
                }

                if (keys.eKey.wasPressedThisFrame)
                {
                    TogglePlaque();
                }

                int hotkeyChapter = ReadPressedChapterHotkey(keys);
                if (hotkeyChapter >= 0)
                {
                    SelectChapter(hotkeyChapter, teleportNearExhibit: true);
                    OpenSelectedPlaque();
                }

                if (IsPlaqueOpen)
                {
                    if (keys.leftArrowKey.wasPressedThisFrame)
                    {
                        StepChapter(-1, teleportNearExhibit: true);
                    }
                    else if (keys.rightArrowKey.wasPressedThisFrame)
                    {
                        StepChapter(1, teleportNearExhibit: true);
                    }
                }
                else
                {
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

                    // Q and R orbit yaw smoothly while keeping E dedicated to reading exhibit plaques.
                    float orbitDir = 0f;
                    if (keys.qKey.isPressed)
                    {
                        orbitDir -= 1f;
                    }

                    if (keys.rKey.isPressed)
                    {
                        orbitDir += 1f;
                    }

                    if (Mathf.Abs(orbitDir) > 0f)
                    {
                        AdjustCameraOrbit(orbitDir * OrbitYawKeySpeed * safeDt, 0f);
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
            }

            if (mouse != null)
            {
                bool rightDown = mouse.rightButton.isPressed;
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    m_RightDragBlockedByUi = effectivePointerOverUi || IsPlaqueOpen;
                }
                else if (!rightDown)
                {
                    m_RightDragBlockedByUi = false;
                }

                if (rightDown && !m_RightDragBlockedByUi && !IsPlaqueOpen)
                {
                    float pixelScale = 720f / Mathf.Max(Screen.height, 320);
                    Vector2 delta = mouse.delta.ReadValue() * pixelScale;
                    if (delta.sqrMagnitude > 1e-6f)
                    {
                        AdjustCameraOrbit(delta.x * MouseYawSensitivity, -delta.y * MousePitchSensitivity);
                    }
                }

                if (!effectivePointerOverUi && !IsPlaqueOpen)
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
            if (!IsPlaqueOpen && moveInput.sqrMagnitude > 1e-5f && safeDt > 0f)
            {
                if (moveInput.sqrMagnitude > 1f)
                {
                    moveInput.Normalize();
                }

                float effectiveSpeed = float.IsFinite(walkSpeed) && walkSpeed > 0.05f ? walkSpeed : 2.75f;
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

                Vector3 actualStep = PlayerLocalPos - previousLocal;
                actualStep.y = 0f;
                if (actualStep.sqrMagnitude > 1e-7f)
                {
                    PlayerForwardLocal = actualStep.normalized;
                }
                else if (localMoveDir.sqrMagnitude > 1e-6f)
                {
                    PlayerForwardLocal = localMoveDir;
                }
            }

            RefreshNearbyExhibitAndHighlight();
            worldTravelDelta = PlayerWorldPos - previousWorld;
            ApplyIndoorCameraTransform(cam);
        }

        static int ReadPressedChapterHotkey(Keyboard keys)
        {
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) return 0;
            if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) return 1;
            if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) return 2;
            if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) return 3;
            if (keys.digit5Key.wasPressedThisFrame || keys.numpad5Key.wasPressedThisFrame) return 4;
            if (keys.digit6Key.wasPressedThisFrame || keys.numpad6Key.wasPressedThisFrame) return 5;
            if (keys.digit7Key.wasPressedThisFrame || keys.numpad7Key.wasPressedThisFrame) return 6;
            if (keys.digit8Key.wasPressedThisFrame || keys.numpad8Key.wasPressedThisFrame) return 7;
            return -1;
        }

        void RefreshNearbyExhibitAndHighlight()
        {
            int count = m_Builder.IsBuilt ? m_Builder.ExhibitCount : 0;
            if (count <= 0)
            {
                NearbyExhibitIndex = -1;
                return;
            }

            float maxDistSq = m_Config.interactRadiusMeters * m_Config.interactRadiusMeters;
            int bestIndex = -1;
            float bestDistSq = maxDistSq;

            for (int i = 0; i < count; i++)
            {
                Vector3 vitrinePos = m_Builder.GetExhibitLocalPosition(i);
                float dx = PlayerLocalPos.x - vitrinePos.x;
                float dz = PlayerLocalPos.z - vitrinePos.z;
                float distSq = dx * dx + dz * dz;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    bestIndex = i;
                }
            }

            NearbyExhibitIndex = bestIndex;

            int highlightIdx = IsPlaqueOpen
                ? SelectedChapterIndex
                : (NearbyExhibitIndex >= 0 ? NearbyExhibitIndex : SelectedChapterIndex);
            m_Builder.SetHighlightedExhibit(highlightIdx);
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

            // Clip camera ray smoothly inside the 14.0m x 4.6m x 11.2m museum enclosure so orbiting never leaves the hall.
            float halfW = m_Config.hallInnerSize.x * 0.5f - CameraWallClearanceMeters;
            float halfD = m_Config.hallInnerSize.z * 0.5f - CameraWallClearanceMeters;
            float minY = 0.42f;
            float maxY = m_Config.hallInnerSize.y - CameraWallClearanceMeters;

            float maxT = 1f;
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.x, desiredOffset.x, -halfW, halfW));
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.y, desiredOffset.y, minY, maxY));
            maxT = Mathf.Min(maxT, ClipAxisRay(localFocus.z, desiredOffset.z, -halfD, halfD));
            maxT = Mathf.Clamp(maxT, 0.18f, 1f);

            Vector3 localCamPos = localFocus + desiredOffset * maxT;
            localCamPos.x = Mathf.Clamp(localCamPos.x, -halfW, halfW);
            localCamPos.y = Mathf.Clamp(localCamPos.y, minY, maxY);
            localCamPos.z = Mathf.Clamp(localCamPos.z, -halfD, halfD);

            cam.transform.position = m_HallOrigin + localCamPos;
            cam.transform.LookAt(m_HallOrigin + localFocus, Vector3.up);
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

            // Keep the visitor outside the North Monument ceremonial plinth & stanchion zone.
            if (z > 3.22f && Mathf.Abs(x) < 2.75f)
            {
                z = 3.22f;
            }

            // Keep the visitor smoothly outside the 8 vitrine cabinet footprints along the West & East colonnades.
            int count = m_Builder != null && m_Builder.IsBuilt ? m_Builder.ExhibitCount : 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 vitrinePos = m_Builder.GetExhibitLocalPosition(i);
                float dx = x - vitrinePos.x;
                float dz = z - vitrinePos.z;
                float distSq = dx * dx + dz * dz;
                const float clearanceRadius = 0.88f;
                if (distSq < clearanceRadius * clearanceRadius)
                {
                    if (distSq < 1e-5f)
                    {
                        x = vitrinePos.x + (vitrinePos.x < 0f ? clearanceRadius : -clearanceRadius);
                    }
                    else
                    {
                        float dist = Mathf.Sqrt(distSq);
                        float push = clearanceRadius / dist;
                        x = vitrinePos.x + dx * push;
                        z = vitrinePos.z + dz * push;
                    }
                }
            }

            x = Mathf.Clamp(x, m_Config.walkBoundsX.x, m_Config.walkBoundsX.y);
            z = Mathf.Clamp(z, m_Config.walkBoundsZ.x, m_Config.walkBoundsZ.y);
            return new Vector3(x, 0f, z);
        }

        void RestoreSavedCameraState()
        {
            if (m_HasCapturedCameraState && m_CapturedCamera != null)
            {
                m_CapturedCamera.orthographic = m_SavedOrthographic;
                m_CapturedCamera.fieldOfView = m_SavedFieldOfView;
                m_CapturedCamera.nearClipPlane = m_SavedNearClipPlane;
            }

            m_CapturedCamera = null;
            m_HasCapturedCameraState = false;
        }

        void SetToast(string message, bool isError)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                StatusToast = string.Empty;
                ToastRemaining = 0f;
                LastToastIsError = false;
                return;
            }

            StatusToast = message.Trim();
            ToastRemaining = ToastDurationSeconds;
            LastToastIsError = isError;
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(HistoryHallController));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            IsInside = false;
            IsPlaqueOpen = false;
            NearbyExhibitIndex = -1;

            RestoreSavedCameraState();
            m_Builder.Dispose();
        }
    }
}
