// Module responsibility: 100% local real-person co-photo service managing webcam capture, fail-closed
// local portrait import, the 3D Foldbook Polaroid standee rig, and high-res postcard PNG compositing.
// Adjacent modules: Owned by PhotoModeController; rendered in viewfinder preview by PhotoModeGui.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Composition modes for combining a local player portrait with the 3D campus scene.
    /// </summary>
    public enum CoPhotoCompositionMode
    {
        Off = 0,
        Standee3D = 1,
        PostcardPip = 2
    }

    /// <summary>
    /// Active local source supplying the player's portrait texture.
    /// </summary>
    public enum CoPhotoSourceKind
    {
        None = 0,
        LocalImage = 1,
        Webcam = 2
    }

    /// <summary>
    /// Live and baked color grading filters available in 3D Campus Photo Mode.
    /// </summary>
    public enum CoPhotoFilterKind
    {
        None = 0,
        WarmFilm = 1,
        SakuraGlow = 2,
        VintageFoldbook = 3
    }

    /// <summary>
    /// Editorial Foldbook corner stamp stickers available in 3D Campus Photo Mode.
    /// </summary>
    public enum CoPhotoStickerKind
    {
        None = 0,
        ExamPass = 1,
        NaiwaFamily = 2,
        ClubMemory = 3
    }

    /// <summary>
    /// Manages 100% local real-person co-photo inputs (webcam and local PNG/JPEG selfies),
    /// constructs and aligns the 3D Foldbook Polaroid standee next to the character, and composites
    /// editorial Polaroid postcard PNGs with zero network access.
    /// </summary>
    public sealed class PhotoCoPhotoService : IDisposable
    {
        public const int MaxImportFileBytes = 16 * 1024 * 1024;
        public const string SelfieFolderName = "Selfie";
        public const float MinStandeeOffset = -2.2f;
        public const float MaxStandeeOffset = 2.2f;
        public const float DefaultStandeeOffset = 1.05f;
        public const float MinStandeeScale = 0.55f;
        public const float MaxStandeeScale = 1.65f;
        public const float DefaultStandeeScale = 1.0f;

        const int MinImportFileBytes = 17;
        const int WebcamRequestWidth = 1280;
        const int WebcamRequestHeight = 720;
        const int WebcamRequestFps = 30;
        const float PortraitUpperCropBias = 0.55f;
        const float StandeeShadowElevation = 0.010f;
        const float DefaultStandeeDistance = 3.8f;

        static readonly byte[] PngMagic = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        static readonly byte[] JpegMagic = { 0xFF, 0xD8, 0xFF };

        static readonly Color32 PaperCream32 = new Color32(0xFF, 0xFB, 0xED, 0xFF);
        static readonly Color32 PaperOchre32 = new Color32(0xBC, 0x89, 0x36, 0xFF);
        static readonly Color32 PaperNavy32 = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color32 PaperCrimson32 = new Color32(0xB5, 0x30, 0x23, 0xFF);
        static readonly Color32 PaperGold32 = new Color32(0xFF, 0xD2, 0x46, 0xFF);
        static readonly Color32 DropShadow32 = new Color32(0x14, 0x20, 0x33, 0xFF);
        static readonly Color32 StickerNaiwaBelly32 = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
        static readonly Color32 StickerNaiwaEye32 = new Color32(0x5F, 0xB8, 0x6B, 0xFF);
        static readonly Color32 StickerNaiwaBlush32 = new Color32(0xF5, 0xA0, 0x7E, 0xFF);
        static readonly Color32 StickerTeal32 = new Color32(0x24, 0x67, 0x69, 0xFF);
        static readonly Color32 StickerBrass32 = new Color32(0xE0, 0xAD, 0x45, 0xFF);

        static readonly Color ColorOakBase = new Color32(0xC6, 0x8B, 0x4E, 0xFF);
        static readonly Color ColorWalnutTrim = new Color32(0x7A, 0x4E, 0x2A, 0xFF);
        static readonly Color ColorCreamFrame = new Color32(0xFF, 0xFB, 0xED, 0xFF);
        static readonly Color ColorLinenWell = new Color32(0xF2, 0xEB, 0xDA, 0xFF);
        static readonly Color ColorCrimsonSeal = new Color32(0xB5, 0x30, 0x23, 0xFF);
        static readonly Color ColorNavyAccent = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color ColorGoldAccent = new Color32(0xFF, 0xD2, 0x46, 0xFF);

        static readonly int ColorPropId = Shader.PropertyToID("_Color");
        static readonly int RoughnessPropId = Shader.PropertyToID("_Roughness");
        static readonly int SubsurfacePropId = Shader.PropertyToID("_Subsurface");
        static readonly int SubsurfaceColorPropId = Shader.PropertyToID("_SubsurfaceColor");
        static readonly int RimStrengthPropId = Shader.PropertyToID("_RimStrength");
        static readonly int GlowPropId = Shader.PropertyToID("_Glow");
        static readonly int UseVertexColorPropId = Shader.PropertyToID("_UseVertexColor");

        readonly string m_SelfieDirectoryPath;
        readonly List<string> m_SelfieFiles = new List<string>(16);
        readonly List<UnityEngine.Object> m_OwnedStandeeAssets = new List<UnityEngine.Object>(16);
        readonly Dictionary<CoPhotoStickerKind, Texture2D> m_StickerPreviewCache =
            new Dictionary<CoPhotoStickerKind, Texture2D>(4);

        Texture2D m_LocalTexture;
        string m_LocalDisplayName = string.Empty;
        string m_LocalFilePath = string.Empty;
        WebCamTexture m_WebcamTexture;
        int m_CurrentSelfieIndex = -1;

        GameObject m_StandeeRoot;
        Mesh m_PortraitMesh;
        Material m_PortraitMaterial;

        int m_CachedUvWidth = -1;
        int m_CachedUvHeight = -1;
        bool m_CachedUvMirrorH;
        bool m_CachedUvMirrorV;

        bool m_MirrorSelfie;
        float m_StandeeLateralOffset = DefaultStandeeOffset;
        float m_StandeeScale = DefaultStandeeScale;
        bool m_Disposed;

        public Texture ActiveTexture => m_WebcamTexture != null ? (Texture)m_WebcamTexture : m_LocalTexture;
        public CoPhotoSourceKind SourceKind { get; private set; } = CoPhotoSourceKind.None;
        public string SourceDisplayName { get; private set; } = string.Empty;
        public bool HasPortrait => ActiveTexture != null && SourceKind != CoPhotoSourceKind.None;
        public bool IsWebcamRunning => m_WebcamTexture != null && m_WebcamTexture.isPlaying;
        public string SelfieDirectoryPath => m_SelfieDirectoryPath;
        public GameObject StandeeRoot => m_StandeeRoot;
        public int DiscoveredSelfieCount => m_SelfieFiles.Count;
        public CoPhotoFilterKind ActiveFilter { get; set; } = CoPhotoFilterKind.None;
        public CoPhotoStickerKind ActiveSticker { get; set; } = CoPhotoStickerKind.None;

        public bool MirrorSelfie
        {
            get => m_MirrorSelfie;
            set
            {
                if (m_MirrorSelfie == value)
                {
                    return;
                }

                m_MirrorSelfie = value;
                UpdateStandeePortraitUvs(force: true);
            }
        }

        public float StandeeLateralOffset
        {
            get => m_StandeeLateralOffset;
            set
            {
                if (float.IsFinite(value))
                {
                    m_StandeeLateralOffset = Mathf.Clamp(value, MinStandeeOffset, MaxStandeeOffset);
                }
            }
        }

        public float StandeeScale
        {
            get => m_StandeeScale;
            set
            {
                if (float.IsFinite(value))
                {
                    m_StandeeScale = Mathf.Clamp(value, MinStandeeScale, MaxStandeeScale);
                }
            }
        }

        public PhotoCoPhotoService(string photosDirectory)
        {
            if (string.IsNullOrWhiteSpace(photosDirectory))
            {
                throw new ArgumentException("Photos directory must not be empty.", nameof(photosDirectory));
            }

            string normalizedRoot = Path.GetFullPath(photosDirectory.Trim());
            m_SelfieDirectoryPath = Path.Combine(normalizedRoot, SelfieFolderName);
        }

        /// <summary>
        /// Sanitizes a raw user-provided local file path (trimming whitespace and surrounding quotes
        /// from Finder "Copy as Pathname" or shell paste) while rejecting network URLs.
        /// </summary>
        public static string SanitizeRawPath(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return string.Empty;
            }

            string candidate = rawPath.Trim();
            if (candidate.Length >= 2)
            {
                char first = candidate[0];
                char last = candidate[candidate.Length - 1];
                if ((first == '"' && last == '"') || (first == '\'' && last == '\''))
                {
                    candidate = candidate.Substring(1, candidate.Length - 2).Trim();
                }
            }

            if (candidate.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                if (Uri.TryCreate(candidate, UriKind.Absolute, out Uri fileUri) && fileUri.IsFile)
                {
                    candidate = fileUri.LocalPath;
                }
                else
                {
                    return string.Empty;
                }
            }

            if (candidate.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                candidate.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                candidate.IndexOf('\0') >= 0)
            {
                return string.Empty;
            }

            if (!File.Exists(candidate) && candidate.Contains("\\ "))
            {
                string unescaped = candidate.Replace("\\ ", " ");
                if (File.Exists(unescaped))
                {
                    candidate = unescaped;
                }
            }

            return candidate;
        }

        /// <summary>
        /// Fail-closed validation of a local portrait file before decoding with Unity's ImageConversion.
        /// Verifies local path validity, allowed extension (.png/.jpg/.jpeg), bounded file size
        /// (17 bytes to 16 MB), and PNG or JPEG magic header bytes.
        /// </summary>
        public static bool TryValidateImageFile(string absolutePath, out byte[] bytes, out string errorReason)
        {
            bytes = null;
            errorReason = string.Empty;

            if (string.IsNullOrWhiteSpace(absolutePath))
            {
                errorReason = "Image file path is empty.";
                return false;
            }

            if (absolutePath.IndexOf('\0') >= 0 ||
                absolutePath.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                absolutePath.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                errorReason = "Only local file paths are permitted.";
                return false;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(absolutePath.Trim());
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
            {
                errorReason = "Invalid local file path.";
                return false;
            }

            if (!IsSupportedImageExtension(Path.GetExtension(fullPath)))
            {
                errorReason = "Unsupported file extension; only .png, .jpg, and .jpeg are allowed.";
                return false;
            }

            if (!File.Exists(fullPath))
            {
                errorReason = "Image file does not exist.";
                return false;
            }

            try
            {
                var info = new FileInfo(fullPath);
                if (info.Length < MinImportFileBytes)
                {
                    errorReason = "Image file is too small to be a valid PNG or JPEG.";
                    return false;
                }

                if (info.Length > MaxImportFileBytes)
                {
                    errorReason = "Image file exceeds the 16 MB local import limit.";
                    return false;
                }

                byte[] buffer = ReadBoundedFileBytes(fullPath, MaxImportFileBytes, out bool exceededLimit);
                if (exceededLimit)
                {
                    errorReason = "Image file exceeds the 16 MB local import limit.";
                    return false;
                }

                if (buffer == null || buffer.Length < MinImportFileBytes)
                {
                    errorReason = "Image file is empty or truncated.";
                    return false;
                }

                if (!HasPngMagic(buffer) && !HasJpegMagic(buffer))
                {
                    errorReason = "File header does not match a valid PNG or JPEG signature.";
                    return false;
                }

                bytes = buffer;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
            {
                errorReason = "Failed to read local image file: " + ex.Message;
                return false;
            }
        }

        public bool TryLoadImageFile(string rawPath, out string error)
        {
            error = string.Empty;
            if (m_Disposed)
            {
                error = "Co-photo service has been disposed.";
                return false;
            }

            string sanitized = SanitizeRawPath(rawPath);
            if (!TryValidateImageFile(sanitized, out byte[] bytes, out error))
            {
                return false;
            }

            Texture2D decodedTex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CoPhotoLocalPortrait",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            bool loaded = false;
            try
            {
                loaded = ImageConversion.LoadImage(decodedTex, bytes, markNonReadable: false);
            }
            catch (UnityException ex)
            {
                error = "Image decode failed: " + ex.Message;
                loaded = false;
            }

            if (!loaded || decodedTex.width <= 0 || decodedTex.height <= 0)
            {
                EmbodimentUnityObject.DestroySafe(decodedTex);
                if (string.IsNullOrEmpty(error))
                {
                    error = "Image bytes could not be decoded into a valid texture.";
                }

                return false;
            }

            StopWebcamInternal(restoreLocalFallback: false);

            if (m_LocalTexture != null)
            {
                EmbodimentUnityObject.DestroySafe(m_LocalTexture);
                m_LocalTexture = null;
            }

            string fullPath = Path.GetFullPath(sanitized);
            m_LocalTexture = decodedTex;
            m_LocalFilePath = fullPath;
            m_LocalDisplayName = Path.GetFileName(fullPath);
            SourceKind = CoPhotoSourceKind.LocalImage;
            SourceDisplayName = m_LocalDisplayName;

            SyncCurrentSelfieIndexForPath(fullPath);
            ApplyPortraitToStandeeMaterial();
            UpdateStandeePortraitUvs(force: true);
            return true;
        }

        public bool TryLoadFromSelfieDirectory(out string error)
        {
            return TryLoadFromSelfieDirectory(m_SelfieDirectoryPath, out error);
        }

        public bool TryLoadFromSelfieDirectory(string selfieDir, out string error)
        {
            error = string.Empty;
            if (m_Disposed)
            {
                error = "Co-photo service has been disposed.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(selfieDir))
            {
                error = "Selfie directory path is empty.";
                return false;
            }

            if (!RefreshSelfieDirectory(selfieDir, out error))
            {
                return false;
            }

            if (m_SelfieFiles.Count == 0)
            {
                error = "No PNG or JPEG selfie files found in Selfie directory.";
                return false;
            }

            int startIndex = m_CurrentSelfieIndex >= 0 && m_CurrentSelfieIndex < m_SelfieFiles.Count
                ? m_CurrentSelfieIndex
                : 0;

            string lastError = "No valid PNG or JPEG selfie files found.";
            for (int step = 0; step < m_SelfieFiles.Count; step++)
            {
                int candidateIndex = (startIndex + step) % m_SelfieFiles.Count;
                if (TryLoadImageFile(m_SelfieFiles[candidateIndex], out lastError))
                {
                    m_CurrentSelfieIndex = candidateIndex;
                    return true;
                }
            }

            error = lastError;
            return false;
        }

        public bool CycleSelfieImage()
        {
            return CycleSelfieImage(out _);
        }

        public bool CycleSelfieImage(out string error)
        {
            error = string.Empty;
            if (m_Disposed)
            {
                error = "Co-photo service has been disposed.";
                return false;
            }

            if (!RefreshSelfieDirectory(m_SelfieDirectoryPath, out error))
            {
                return false;
            }

            if (m_SelfieFiles.Count == 0)
            {
                error = "No PNG or JPEG selfie files found in Selfie directory.";
                return false;
            }

            SyncCurrentSelfieIndexForPath(m_LocalFilePath);
            int startIndex = m_CurrentSelfieIndex >= 0
                ? (m_CurrentSelfieIndex + 1) % m_SelfieFiles.Count
                : 0;

            string lastError = "No valid PNG or JPEG selfie files found.";
            for (int step = 0; step < m_SelfieFiles.Count; step++)
            {
                int candidateIndex = (startIndex + step) % m_SelfieFiles.Count;
                if (TryLoadImageFile(m_SelfieFiles[candidateIndex], out lastError))
                {
                    m_CurrentSelfieIndex = candidateIndex;
                    return true;
                }
            }

            error = lastError;
            return false;
        }

        public bool TryStartWebcam(out string error)
        {
            error = string.Empty;
            if (m_Disposed)
            {
                error = "Co-photo service has been disposed.";
                return false;
            }

            WebCamDevice[] devices;
            try
            {
                devices = WebCamTexture.devices;
            }
            catch (Exception ex) when (ex is UnityException or InvalidOperationException)
            {
                error = "Unable to enumerate local webcam devices: " + ex.Message;
                return false;
            }

            if (devices == null || devices.Length == 0)
            {
                error = "No local webcam device was detected.";
                return false;
            }

            string selectedDevice = devices[0].name;
            for (int i = 0; i < devices.Length; i++)
            {
                if (devices[i].isFrontFacing && !string.IsNullOrEmpty(devices[i].name))
                {
                    selectedDevice = devices[i].name;
                    break;
                }
            }

            StopWebcamInternal(restoreLocalFallback: false);

            WebCamTexture camTex = null;
            try
            {
                camTex = new WebCamTexture(selectedDevice, WebcamRequestWidth, WebcamRequestHeight, WebcamRequestFps)
                {
                    name = "CoPhotoLocalWebcam",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                camTex.Play();
            }
            catch (Exception ex) when (ex is UnityException or InvalidOperationException or ArgumentException)
            {
                if (camTex != null)
                {
                    TryStopAndDestroyWebcam(camTex);
                }

                error = "Failed to start local webcam: " + ex.Message;
                return false;
            }

            m_WebcamTexture = camTex;
            SourceKind = CoPhotoSourceKind.Webcam;
            SourceDisplayName = string.IsNullOrWhiteSpace(selectedDevice) ? "Webcam" : selectedDevice.Trim();
            ApplyPortraitToStandeeMaterial();
            UpdateStandeePortraitUvs(force: true);
            return true;
        }

        public void StopWebcam()
        {
            StopWebcamInternal(restoreLocalFallback: true);
        }

        public void HideStandee()
        {
            if (m_StandeeRoot != null && m_StandeeRoot.activeSelf)
            {
                m_StandeeRoot.SetActive(false);
            }
        }

        public void SyncStandeeTransform(Vector3 focusWorldPos, Vector3 cameraForward, float lateralOffset, float scale)
        {
            StandeeLateralOffset = lateralOffset;
            StandeeScale = scale;

            Vector3 flatForward = new Vector3(cameraForward.x, 0f, cameraForward.z);
            if (flatForward.sqrMagnitude < 1e-5f)
            {
                flatForward = Vector3.forward;
            }
            else
            {
                flatForward.Normalize();
            }

            Vector3 syntheticCameraPos = focusWorldPos - flatForward * DefaultStandeeDistance;
            SyncStandeeTransform(focusWorldPos, syntheticCameraPos, visible: true);
        }

        public void SyncStandeeTransform(Vector3 focusWorldPos, Vector3 cameraWorldPos, bool visible)
        {
            if (m_Disposed || !visible || !HasPortrait)
            {
                HideStandee();
                return;
            }

            EnsureStandeeBuilt();
            if (m_StandeeRoot == null)
            {
                return;
            }

            if (!m_StandeeRoot.activeSelf)
            {
                m_StandeeRoot.SetActive(true);
            }

            Vector3 camToFocus = focusWorldPos - cameraWorldPos;
            camToFocus.y = 0f;
            if (camToFocus.sqrMagnitude < 1e-5f)
            {
                camToFocus = Vector3.forward;
            }

            Vector3 camForwardFlat = camToFocus.normalized;
            Vector3 camRightFlat = Vector3.Cross(Vector3.up, camForwardFlat);
            if (camRightFlat.sqrMagnitude < 1e-5f)
            {
                camRightFlat = Vector3.right;
            }
            else
            {
                camRightFlat.Normalize();
            }

            Vector3 standeePos = new Vector3(
                focusWorldPos.x + camRightFlat.x * m_StandeeLateralOffset,
                focusWorldPos.y,
                focusWorldPos.z + camRightFlat.z * m_StandeeLateralOffset);

            Vector3 standeeToCam = cameraWorldPos - standeePos;
            standeeToCam.y = 0f;
            if (standeeToCam.sqrMagnitude < 1e-5f)
            {
                standeeToCam = -camForwardFlat;
            }
            else
            {
                standeeToCam.Normalize();
            }

            Transform rootTf = m_StandeeRoot.transform;
            rootTf.position = standeePos;
            // Standee portrait front face points along local -Z, so +Z faces away from the camera.
            rootTf.rotation = Quaternion.LookRotation(-standeeToCam, Vector3.up);
            rootTf.localScale = new Vector3(m_StandeeScale, m_StandeeScale, m_StandeeScale);

            ApplyPortraitToStandeeMaterial();
            UpdateStandeePortraitUvs(force: false);
        }

        /// <summary>
        /// Computes aspect-preserving center-cropped UV bounds shared by the 3D standee, IMGUI live
        /// preview, and high-res postcard PNG compositor.
        /// </summary>
        public static void ComputePortraitUvBounds(
            int srcWidth,
            int srcHeight,
            float dstAspect,
            bool mirrorHorizontal,
            bool mirrorVertical,
            out float uLeft,
            out float uRight,
            out float vBottom,
            out float vTop)
        {
            float safeSrcW = Mathf.Max(1, srcWidth);
            float safeSrcH = Mathf.Max(1, srcHeight);
            float safeDstAspect = Mathf.Max(0.05f, dstAspect);
            float srcAspect = safeSrcW / safeSrcH;

            float uMin = 0f;
            float uSpan = 1f;
            float vMin = 0f;
            float vSpan = 1f;

            if (srcAspect > safeDstAspect)
            {
                uSpan = Mathf.Clamp01(safeDstAspect / srcAspect);
                uMin = (1f - uSpan) * 0.5f;
            }
            else if (srcAspect < safeDstAspect)
            {
                vSpan = Mathf.Clamp01(srcAspect / safeDstAspect);
                vMin = (1f - vSpan) * PortraitUpperCropBias;
            }

            if (mirrorHorizontal)
            {
                uLeft = uMin + uSpan;
                uRight = uMin;
            }
            else
            {
                uLeft = uMin;
                uRight = uMin + uSpan;
            }

            if (mirrorVertical)
            {
                vBottom = vMin + vSpan;
                vTop = vMin;
            }
            else
            {
                vBottom = vMin;
                vTop = vMin + vSpan;
            }
        }

        /// <summary>
        /// Applies a photographic color filter grade in place to an RGBA32 pixel buffer.
        /// </summary>
        public static void ApplyColorFilterInPlace(Color32[] pixels, int width, int height, CoPhotoFilterKind filter)
        {
            if (pixels == null || width <= 0 || height <= 0 || filter == CoPhotoFilterKind.None)
            {
                return;
            }

            long requiredPixels = (long)width * height;
            if (pixels.Length < requiredPixels)
            {
                return;
            }

            float invWidthMinusOne = width > 1 ? 1f / (width - 1) : 0f;
            float invHeightMinusOne = height > 1 ? 1f / (height - 1) : 0f;

            switch (filter)
            {
                case CoPhotoFilterKind.WarmFilm:
                {
                    for (int y = 0; y < height; y++)
                    {
                        float ny = height > 1 ? (y * invHeightMinusOne) * 2f - 1f : 0f;
                        float ny2 = ny * ny;
                        int row = y * width;
                        for (int x = 0; x < width; x++)
                        {
                            float nx = width > 1 ? (x * invWidthMinusOne) * 2f - 1f : 0f;
                            float radial = Mathf.Clamp01((nx * nx + ny2) * 0.5f);
                            float vig = 1f - 0.12f * radial;

                            Color32 c = pixels[row + x];
                            float r = (c.r * 1.08f + 6f) * vig;
                            float g = (c.g * 1.02f + 3f) * vig;
                            float b = (c.b * 0.90f) * vig;

                            pixels[row + x] = new Color32(
                                ClampChannelToByte(r),
                                ClampChannelToByte(g),
                                ClampChannelToByte(b),
                                255);
                        }
                    }

                    break;
                }

                case CoPhotoFilterKind.SakuraGlow:
                {
                    for (int y = 0; y < height; y++)
                    {
                        float uy = height > 1 ? y * invHeightMinusOne : 1f;
                        float topWeight = uy * uy;
                        int row = y * width;
                        for (int x = 0; x < width; x++)
                        {
                            float nx = width > 1 ? (x * invWidthMinusOne) * 2f - 1f : 0f;
                            float sideWeight = nx * nx;
                            float glowAlpha = topWeight * (0.24f + 0.76f * sideWeight) * 0.16f;
                            float invGlow = 1f - glowAlpha;

                            Color32 c = pixels[row + x];
                            float r = (c.r * 1.07f + 8f) * invGlow + 255f * glowAlpha;
                            float g = (c.g * 1.00f + 3f) * invGlow + 210f * glowAlpha;
                            float b = (c.b * 1.06f + 10f) * invGlow + 228f * glowAlpha;

                            pixels[row + x] = new Color32(
                                ClampChannelToByte(r),
                                ClampChannelToByte(g),
                                ClampChannelToByte(b),
                                255);
                        }
                    }

                    break;
                }

                case CoPhotoFilterKind.VintageFoldbook:
                {
                    for (int y = 0; y < height; y++)
                    {
                        float ny = height > 1 ? (y * invHeightMinusOne) * 2f - 1f : 0f;
                        float ny2 = ny * ny;
                        int row = y * width;
                        for (int x = 0; x < width; x++)
                        {
                            float nx = width > 1 ? (x * invWidthMinusOne) * 2f - 1f : 0f;
                            float radial = Mathf.Clamp01((nx * nx + ny2) * 0.5f);
                            float vigR = 1f - 0.145f * radial;
                            float vigG = 1f - 0.160f * radial;
                            float vigB = 1f - 0.185f * radial;

                            Color32 c = pixels[row + x];
                            float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                            float rDesat = c.r + (lum - c.r) * 0.24f;
                            float gDesat = c.g + (lum - c.g) * 0.24f;
                            float bDesat = c.b + (lum - c.b) * 0.24f;

                            float r = (rDesat * 1.06f + 9f) * vigR;
                            float g = (gDesat * 1.01f + 4f) * vigG;
                            float b = (bDesat * 0.86f - 4f) * vigB;

                            pixels[row + x] = new Color32(
                                ClampChannelToByte(r),
                                ClampChannelToByte(g),
                                ClampChannelToByte(b),
                                255);
                        }
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// Stamps a Foldbook editorial corner medallion into the bottom-left corner of an RGBA32 pixel buffer.
        /// </summary>
        public static void StampCornerStickerInPlace(Color32[] pixels, int width, int height, CoPhotoStickerKind sticker)
        {
            if (pixels == null || width < 32 || height < 32 || sticker == CoPhotoStickerKind.None)
            {
                return;
            }

            long requiredPixels = (long)width * height;
            if (pixels.Length < requiredPixels)
            {
                return;
            }

            int maxSide = Math.Min(width, height) - 4;
            int badgeSize = Mathf.Clamp(Mathf.RoundToInt(height * 0.145f), 24, 180);
            if (badgeSize > maxSide)
            {
                badgeSize = maxSide;
            }

            int margin = Mathf.Clamp(Mathf.RoundToInt(width * 0.028f), 6, 48);
            int maxMargin = Math.Max(2, Math.Min(width - badgeSize - 2, height - badgeSize - 2));
            if (margin > maxMargin)
            {
                margin = maxMargin;
            }

            switch (sticker)
            {
                case CoPhotoStickerKind.ExamPass:
                    DrawExamPassSticker(pixels, width, height, margin, margin, badgeSize);
                    break;
                case CoPhotoStickerKind.NaiwaFamily:
                    DrawNaiwaFamilySticker(pixels, width, height, margin, margin, badgeSize);
                    break;
                case CoPhotoStickerKind.ClubMemory:
                    DrawClubMemorySticker(pixels, width, height, margin, margin, badgeSize);
                    break;
            }
        }

        /// <summary>
        /// Returns a cached antialiased transparent SDF preview texture matching the exported PNG sticker badge.
        /// Owned and disposed by this <see cref="PhotoCoPhotoService"/> instance.
        /// </summary>
        public Texture2D GetStickerPreviewTexture(CoPhotoStickerKind sticker, int size = 128)
        {
            if (m_Disposed || sticker == CoPhotoStickerKind.None)
            {
                return null;
            }

            if (m_StickerPreviewCache.TryGetValue(sticker, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            int dim = Mathf.Clamp(size, 64, 256);
            int pad = Mathf.Max(6, dim / 10);
            int badgeSize = dim - pad * 2;
            var pixels = new Color32[dim * dim];
            switch (sticker)
            {
                case CoPhotoStickerKind.ExamPass:
                    DrawExamPassSticker(pixels, dim, dim, pad, pad, badgeSize);
                    break;
                case CoPhotoStickerKind.NaiwaFamily:
                    DrawNaiwaFamilySticker(pixels, dim, dim, pad, pad, badgeSize);
                    break;
                case CoPhotoStickerKind.ClubMemory:
                    DrawClubMemorySticker(pixels, dim, dim, pad, pad, badgeSize);
                    break;
                default:
                    return null;
            }

            var tex = new Texture2D(dim, dim, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CoPhotoStickerPreview_" + sticker,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            m_StickerPreviewCache[sticker] = tex;
            m_OwnedStandeeAssets.Add(tex);
            return tex;
        }

        /// <summary>
        /// Produces a new RGBA32 texture with the requested color filter and corner stamp sticker applied.
        /// Caller owns and must destroy the returned <see cref="Texture2D"/>.
        /// </summary>
        public Texture2D ApplyFilterAndSticker(Texture2D baseShot, CoPhotoFilterKind filter, CoPhotoStickerKind sticker)
        {
            if (baseShot == null)
            {
                return null;
            }

            int width = baseShot.width;
            int height = baseShot.height;
            if (width <= 0 || height <= 0)
            {
                return null;
            }

            Color32[] pixels = ReadBaseShotPixels(baseShot);
            if (pixels == null || pixels.Length != width * height)
            {
                return null;
            }

            ApplyColorFilterInPlace(pixels, width, height, filter);
            StampCornerStickerInPlace(pixels, width, height, sticker);

            Texture2D output = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CoPhotoFilteredShot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            output.SetPixels32(pixels);
            output.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return output;
        }

        public Texture2D CompositePostcardOnto(Texture2D baseShot, string caption, bool mirror)
        {
            return CompositePostcardInternal(baseShot, caption, dateLabel: null, mirror);
        }

        public Texture2D CompositePostcardOnto(Texture2D baseShot, string caption = null, string dateLabel = null)
        {
            return CompositePostcardInternal(baseShot, caption, dateLabel, m_MirrorSelfie);
        }

        Texture2D CompositePostcardInternal(Texture2D baseShot, string caption, string dateLabel, bool mirror)
        {
            if (baseShot == null)
            {
                return null;
            }

            int width = baseShot.width;
            int height = baseShot.height;
            if (width <= 0 || height <= 0)
            {
                return null;
            }

            Color32[] canvas = ReadBaseShotPixels(baseShot);
            if (canvas == null || canvas.Length != width * height)
            {
                return null;
            }

            ApplyColorFilterInPlace(canvas, width, height, ActiveFilter);

            Texture2D output = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CoPhotoPostcardComposite",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            if (!TryReadPortraitPixels(out Color32[] srcPixels, out int srcW, out int srcH, out bool srcVertMirror))
            {
                StampCornerStickerInPlace(canvas, width, height, ActiveSticker);
                output.SetPixels32(canvas);
                output.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                return output;
            }

            int cardW = Mathf.Clamp(Mathf.RoundToInt(width * 0.245f), 28, Math.Max(28, width - 8));
            int cardH = Mathf.Clamp(Mathf.RoundToInt(height * 0.42f), 36, Math.Max(36, height - 8));
            int marginX = Mathf.Max(4, Mathf.RoundToInt(width * 0.03f));
            int marginTop = Mathf.Max(4, Mathf.RoundToInt(height * 0.055f));

            int cardLeft = Mathf.Clamp(width - marginX - cardW, 2, Math.Max(2, width - cardW - 2));
            int cardTop = Mathf.Clamp(height - 1 - marginTop, cardH + 1, height - 2);
            int cardBottom = Mathf.Max(2, cardTop - cardH + 1);
            cardH = cardTop - cardBottom + 1;

            int shadowOffX = Mathf.Clamp(Mathf.RoundToInt(cardW * 0.030f), 2, 14);
            int shadowOffY = Mathf.Clamp(Mathf.RoundToInt(cardH * 0.028f), 2, 14);
            int shadowFeather = Mathf.Clamp(Mathf.RoundToInt(cardW * 0.026f), 2, 12);

            DrawFeatheredDropShadow(
                canvas,
                width,
                height,
                cardLeft + shadowOffX,
                cardBottom - shadowOffY,
                cardW,
                cardH,
                shadowFeather,
                DropShadow32,
                maxAlpha: 0.36f);

            // Warm cream Polaroid paper body
            FillRectOpaque(canvas, width, height, cardLeft, cardBottom, cardW, cardH, PaperCream32);

            // Crisp warm ochre hairline outline around the Polaroid frame
            int borderPx = Mathf.Clamp(Mathf.RoundToInt(cardW * 0.006f), 1, 3);
            DrawRectOutline(canvas, width, height, cardLeft, cardBottom, cardW, cardH, borderPx, PaperOchre32);

            // Portrait viewport inside the Polaroid card (authentic taller chin on the bottom)
            int padSide = Mathf.Clamp(Mathf.RoundToInt(cardW * 0.065f), 2, Math.Max(2, cardW / 4));
            int padTop = Mathf.Clamp(Mathf.RoundToInt(cardH * 0.068f), 2, Math.Max(2, cardH / 4));
            int padBottom = Mathf.Clamp(Mathf.RoundToInt(cardH * 0.22f), 6, Math.Max(6, cardH / 2));

            int photoLeft = cardLeft + padSide;
            int photoW = Mathf.Max(4, cardW - padSide * 2);
            int photoBottom = cardBottom + padBottom;
            int photoH = Mathf.Max(4, cardH - padTop - padBottom);

            // Subtle inset outline framing the portrait window
            DrawRectOutline(
                canvas,
                width,
                height,
                photoLeft - 1,
                photoBottom - 1,
                photoW + 2,
                photoH + 2,
                1,
                new Color32(0xD9, 0xCA, 0xAE, 0xFF));

            BlitPortraitBilinear(
                canvas,
                width,
                height,
                photoLeft,
                photoBottom,
                photoW,
                photoH,
                srcPixels,
                srcW,
                srcH,
                mirror,
                srcVertMirror);

            // Top crimson & gold washi tape strip straddling the upper Polaroid edge
            int tapeW = Mathf.Clamp(Mathf.RoundToInt(cardW * 0.34f), 12, cardW - 6);
            int tapeH = Mathf.Clamp(Mathf.RoundToInt(cardH * 0.062f), 4, 24);
            int tapeLeft = cardLeft + (cardW - tapeW) / 2;
            int tapeBottom = cardTop - (tapeH * 2) / 3;
            FillRectBlended(canvas, width, height, tapeLeft, tapeBottom, tapeW, tapeH, PaperCrimson32, alpha: 0.90f);
            int pinstripeH = Mathf.Max(1, tapeH / 5);
            FillRectBlended(
                canvas,
                width,
                height,
                tapeLeft,
                tapeBottom + (tapeH - pinstripeH) / 2,
                tapeW,
                pinstripeH,
                PaperGold32,
                alpha: 0.85f);

            // Subtle Foldbook editorial chin band (navy rule + crimson seal + gold accent)
            int chinCenterY = cardBottom + padBottom / 2;
            int ruleH = Mathf.Clamp(Mathf.RoundToInt(cardH * 0.015f), 2, 6);
            int sealSize = Mathf.Clamp(Mathf.RoundToInt(padBottom * 0.36f), 4, 22);
            int sealLeft = photoLeft + photoW - sealSize;
            int sealBottom = chinCenterY - sealSize / 2;
            int ruleMaxW = Math.Max(4, photoW - sealSize - Math.Max(4, padSide));

            bool hasCaption = !string.IsNullOrWhiteSpace(caption);
            bool hasDate = !string.IsNullOrWhiteSpace(dateLabel);
            int primaryRuleW = hasCaption ? ruleMaxW : Mathf.Max(4, (ruleMaxW * 3) / 4);
            int primaryRuleY = hasDate ? chinCenterY + Math.Max(2, ruleH) : chinCenterY - ruleH / 2;
            FillRectOpaque(canvas, width, height, photoLeft, primaryRuleY, primaryRuleW, ruleH, PaperNavy32);

            if (hasDate)
            {
                int secondaryRuleW = Mathf.Max(4, (ruleMaxW * 2) / 3);
                int secondaryRuleH = Mathf.Max(1, ruleH - 1);
                int secondaryRuleY = chinCenterY - Math.Max(2, ruleH + secondaryRuleH);
                FillRectOpaque(canvas, width, height, photoLeft, secondaryRuleY, secondaryRuleW, secondaryRuleH, PaperOchre32);
            }

            // Crimson & gold corner seal badge in the Polaroid chin
            FillRectOpaque(canvas, width, height, sealLeft, sealBottom, sealSize, sealSize, PaperCrimson32);
            int innerGold = Mathf.Max(2, sealSize / 3);
            FillRectOpaque(
                canvas,
                width,
                height,
                sealLeft + (sealSize - innerGold) / 2,
                sealBottom + (sealSize - innerGold) / 2,
                innerGold,
                innerGold,
                PaperGold32);

            StampCornerStickerInPlace(canvas, width, height, ActiveSticker);
            output.SetPixels32(canvas);
            output.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return output;
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            StopWebcamInternal(restoreLocalFallback: false);

            if (m_LocalTexture != null)
            {
                EmbodimentUnityObject.DestroySafe(m_LocalTexture);
                m_LocalTexture = null;
            }

            m_LocalDisplayName = string.Empty;
            m_LocalFilePath = string.Empty;
            SourceKind = CoPhotoSourceKind.None;
            SourceDisplayName = string.Empty;
            m_SelfieFiles.Clear();

            if (m_StandeeRoot != null)
            {
                EmbodimentUnityObject.DestroySafe(m_StandeeRoot);
                m_StandeeRoot = null;
            }

            for (int i = 0; i < m_OwnedStandeeAssets.Count; i++)
            {
                if (m_OwnedStandeeAssets[i] != null)
                {
                    EmbodimentUnityObject.DestroySafe(m_OwnedStandeeAssets[i]);
                }
            }

            m_OwnedStandeeAssets.Clear();
            m_StickerPreviewCache.Clear();
            m_PortraitMesh = null;
            m_PortraitMaterial = null;
        }

        void EnsureStandeeBuilt()
        {
            if (m_StandeeRoot != null)
            {
                return;
            }

            m_StandeeRoot = new GameObject("CoPhotoPolaroidStandee");
            Transform rootTf = m_StandeeRoot.transform;

            Mesh boxMesh = CreateUnitBoxMesh();
            Mesh shadowDiscMesh = CreateContactShadowDiscMesh();
            m_PortraitMesh = CreateUnitQuadMesh();

            m_OwnedStandeeAssets.Add(boxMesh);
            m_OwnedStandeeAssets.Add(shadowDiscMesh);
            m_OwnedStandeeAssets.Add(m_PortraitMesh);

            Material oakMat = CreateVinylStandeeMaterial("CoPhotoOakBaseMat", ColorOakBase, roughness: 0.56f, subsurface: 0.16f, rimStrength: 0.14f);
            Material walnutMat = CreateVinylStandeeMaterial("CoPhotoWalnutTrimMat", ColorWalnutTrim, roughness: 0.52f, subsurface: 0.10f, rimStrength: 0.12f);
            Material creamMat = CreateVinylStandeeMaterial("CoPhotoCreamFrameMat", ColorCreamFrame, roughness: 0.64f, subsurface: 0.14f, rimStrength: 0.18f);
            Material linenMat = CreateVinylStandeeMaterial("CoPhotoLinenWellMat", ColorLinenWell, roughness: 0.72f, subsurface: 0.08f, rimStrength: 0.08f);
            Material crimsonMat = CreateVinylStandeeMaterial("CoPhotoCrimsonSealMat", ColorCrimsonSeal, roughness: 0.48f, subsurface: 0.20f, rimStrength: 0.16f);
            Material navyMat = CreateVinylStandeeMaterial("CoPhotoNavyAccentMat", ColorNavyAccent, roughness: 0.54f, subsurface: 0.08f, rimStrength: 0.10f);
            Material goldMat = CreateVinylStandeeMaterial("CoPhotoGoldAccentMat", ColorGoldAccent, roughness: 0.36f, subsurface: 0.18f, rimStrength: 0.24f);
            Material shadowMat = CreateContactShadowMaterial();
            m_PortraitMaterial = CreatePortraitMaterial();

            m_OwnedStandeeAssets.Add(oakMat);
            m_OwnedStandeeAssets.Add(walnutMat);
            m_OwnedStandeeAssets.Add(creamMat);
            m_OwnedStandeeAssets.Add(linenMat);
            m_OwnedStandeeAssets.Add(crimsonMat);
            m_OwnedStandeeAssets.Add(navyMat);
            m_OwnedStandeeAssets.Add(goldMat);
            m_OwnedStandeeAssets.Add(shadowMat);
            m_OwnedStandeeAssets.Add(m_PortraitMaterial);

            // Soft ground contact shadow disc
            CreateVisualPart(
                "ContactShadow",
                rootTf,
                shadowDiscMesh,
                shadowMat,
                new Vector3(0f, StandeeShadowElevation, 0.01f),
                Vector3.zero,
                new Vector3(0.46f, 1f, 0.22f),
                castShadows: false,
                receiveShadows: false);

            // Weighted honey-oak wooden stand base resting solidly at y = 0 (0.68m x 0.045m x 0.22m)
            CreateVisualPart(
                "StandeeBase",
                rootTf,
                boxMesh,
                oakMat,
                new Vector3(0f, 0.0225f, 0.01f),
                Vector3.zero,
                new Vector3(0.68f, 0.045f, 0.22f),
                castShadows: true,
                receiveShadows: true);

            // Walnut cradle lip where the Polaroid card slots into the wooden stand
            CreateVisualPart(
                "StandeeGrooveTrim",
                rootTf,
                boxMesh,
                walnutMat,
                new Vector3(0f, 0.048f, 0.0f),
                Vector3.zero,
                new Vector3(0.70f, 0.012f, 0.070f),
                castShadows: true,
                receiveShadows: true);

            // Crisp warm cream Polaroid frame slab (0.78m x 0.96m x 0.036m), bottom seated at y = 0.042m
            CreateVisualPart(
                "PolaroidFrame",
                rootTf,
                boxMesh,
                creamMat,
                new Vector3(0f, 0.522f, 0f),
                Vector3.zero,
                new Vector3(0.78f, 0.96f, 0.036f),
                castShadows: true,
                receiveShadows: true);

            // Warm linen backing recessed slightly in front of the Polaroid slab
            CreateVisualPart(
                "PortraitBacking",
                rootTf,
                boxMesh,
                linenMat,
                new Vector3(0f, 0.607f, -0.0185f),
                Vector3.zero,
                new Vector3(0.686f, 0.686f, 0.002f),
                castShadows: false,
                receiveShadows: false);

            // Front portrait quad (0.68m x 0.68m) cleanly offset -0.020m in front of the frame
            CreateVisualPart(
                "PortraitQuad",
                rootTf,
                m_PortraitMesh,
                m_PortraitMaterial,
                new Vector3(0f, 0.607f, -0.020f),
                Vector3.zero,
                new Vector3(0.68f, 0.68f, 1f),
                castShadows: false,
                receiveShadows: false);

            // Subtle crimson seal tab at top of Polaroid frame (0.10m x 0.04m)
            CreateVisualPart(
                "PolaroidSealTab",
                rootTf,
                boxMesh,
                crimsonMat,
                new Vector3(0f, 0.992f, -0.0195f),
                new Vector3(0f, 0f, -3.5f),
                new Vector3(0.10f, 0.04f, 0.008f),
                castShadows: false,
                receiveShadows: true);

            // Subtle Foldbook chin accents on front lower margin
            CreateVisualPart(
                "PolaroidChinRule",
                rootTf,
                boxMesh,
                navyMat,
                new Vector3(-0.045f, 0.145f, -0.0195f),
                Vector3.zero,
                new Vector3(0.52f, 0.016f, 0.004f),
                castShadows: false,
                receiveShadows: false);

            CreateVisualPart(
                "PolaroidChinSeal",
                rootTf,
                boxMesh,
                crimsonMat,
                new Vector3(0.285f, 0.145f, -0.0195f),
                Vector3.zero,
                new Vector3(0.056f, 0.056f, 0.004f),
                castShadows: false,
                receiveShadows: false);

            CreateVisualPart(
                "PolaroidChinSealCore",
                rootTf,
                boxMesh,
                goldMat,
                new Vector3(0.285f, 0.145f, -0.0218f),
                Vector3.zero,
                new Vector3(0.022f, 0.022f, 0.002f),
                castShadows: false,
                receiveShadows: false);

            // Back-face Foldbook stamp so 360-degree orbiting behind the standee looks crafted
            CreateVisualPart(
                "PolaroidBackBand",
                rootTf,
                boxMesh,
                navyMat,
                new Vector3(0f, 0.522f, 0.019f),
                Vector3.zero,
                new Vector3(0.54f, 0.022f, 0.003f),
                castShadows: false,
                receiveShadows: false);

            CreateVisualPart(
                "PolaroidBackSeal",
                rootTf,
                boxMesh,
                crimsonMat,
                new Vector3(0f, 0.595f, 0.0195f),
                Vector3.zero,
                new Vector3(0.095f, 0.095f, 0.004f),
                castShadows: false,
                receiveShadows: false);

            ApplyPortraitToStandeeMaterial();
            UpdateStandeePortraitUvs(force: true);
        }

        void ApplyPortraitToStandeeMaterial()
        {
            if (m_PortraitMaterial == null)
            {
                return;
            }

            Texture active = ActiveTexture;
            if (m_PortraitMaterial.mainTexture != active)
            {
                m_PortraitMaterial.mainTexture = active;
            }
        }

        void UpdateStandeePortraitUvs(bool force)
        {
            if (m_PortraitMesh == null)
            {
                return;
            }

            Texture active = ActiveTexture;
            int srcW = active != null ? active.width : 1;
            int srcH = active != null ? active.height : 1;
            bool vMirror = m_WebcamTexture != null && m_WebcamTexture.videoVerticallyMirrored;

            if (!force &&
                srcW == m_CachedUvWidth &&
                srcH == m_CachedUvHeight &&
                m_MirrorSelfie == m_CachedUvMirrorH &&
                vMirror == m_CachedUvMirrorV)
            {
                return;
            }

            m_CachedUvWidth = srcW;
            m_CachedUvHeight = srcH;
            m_CachedUvMirrorH = m_MirrorSelfie;
            m_CachedUvMirrorV = vMirror;

            ComputePortraitUvBounds(
                srcW,
                srcH,
                dstAspect: 1f,
                mirrorHorizontal: m_MirrorSelfie,
                mirrorVertical: vMirror,
                out float uLeft,
                out float uRight,
                out float vBottom,
                out float vTop);

            m_PortraitMesh.uv = new[]
            {
                new Vector2(uLeft, vBottom),
                new Vector2(uRight, vBottom),
                new Vector2(uRight, vTop),
                new Vector2(uLeft, vTop)
            };
        }

        void StopWebcamInternal(bool restoreLocalFallback)
        {
            if (m_WebcamTexture != null)
            {
                TryStopAndDestroyWebcam(m_WebcamTexture);
                m_WebcamTexture = null;
            }

            if (restoreLocalFallback && m_LocalTexture != null)
            {
                SourceKind = CoPhotoSourceKind.LocalImage;
                SourceDisplayName = m_LocalDisplayName;
                ApplyPortraitToStandeeMaterial();
                UpdateStandeePortraitUvs(force: true);
            }
            else if (SourceKind == CoPhotoSourceKind.Webcam)
            {
                SourceKind = CoPhotoSourceKind.None;
                SourceDisplayName = string.Empty;
                ApplyPortraitToStandeeMaterial();
            }
        }

        static void TryStopAndDestroyWebcam(WebCamTexture camTex)
        {
            if (camTex == null)
            {
                return;
            }

            try
            {
                if (camTex.isPlaying)
                {
                    camTex.Stop();
                }
            }
            catch (UnityException ex)
            {
                Debug.LogWarning($"[PhotoCoPhotoService] Error while stopping webcam: {ex.Message}");
            }

            EmbodimentUnityObject.DestroySafe(camTex);
        }

        bool RefreshSelfieDirectory(string directoryPath, out string error)
        {
            error = string.Empty;
            m_SelfieFiles.Clear();

            string fullDir;
            try
            {
                fullDir = Path.GetFullPath(directoryPath.Trim());
                Directory.CreateDirectory(fullDir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
            {
                error = "Failed to access Selfie directory: " + ex.Message;
                return false;
            }

            try
            {
                string[] files = Directory.GetFiles(fullDir);
                for (int i = 0; i < files.Length; i++)
                {
                    if (IsSupportedImageExtension(Path.GetExtension(files[i])))
                    {
                        m_SelfieFiles.Add(files[i]);
                    }
                }

                m_SelfieFiles.Sort(StringComparer.Ordinal);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                error = "Failed to enumerate Selfie directory: " + ex.Message;
                return false;
            }
        }

        void SyncCurrentSelfieIndexForPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath) || m_SelfieFiles.Count == 0)
            {
                return;
            }

            for (int i = 0; i < m_SelfieFiles.Count; i++)
            {
                if (string.Equals(m_SelfieFiles[i], fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    m_CurrentSelfieIndex = i;
                    return;
                }
            }
        }

        bool TryReadPortraitPixels(out Color32[] pixels, out int width, out int height, out bool vertMirror)
        {
            pixels = null;
            width = 0;
            height = 0;
            vertMirror = false;

            if (m_WebcamTexture != null)
            {
                try
                {
                    int w = m_WebcamTexture.width;
                    int h = m_WebcamTexture.height;
                    if (w > 0 && h > 0)
                    {
                        Color32[] camPixels = m_WebcamTexture.GetPixels32();
                        if (camPixels != null && camPixels.Length == w * h)
                        {
                            pixels = camPixels;
                            width = w;
                            height = h;
                            vertMirror = m_WebcamTexture.videoVerticallyMirrored;
                            return true;
                        }
                    }
                }
                catch (UnityException)
                {
                    return false;
                }
            }

            if (m_LocalTexture != null)
            {
                int w = m_LocalTexture.width;
                int h = m_LocalTexture.height;
                if (w > 0 && h > 0)
                {
                    pixels = ReadBaseShotPixels(m_LocalTexture);
                    if (pixels != null && pixels.Length == w * h)
                    {
                        width = w;
                        height = h;
                        return true;
                    }
                }
            }

            return false;
        }

        static Color32[] ReadBaseShotPixels(Texture2D source)
        {
            if (source == null || source.width <= 0 || source.height <= 0)
            {
                return null;
            }

            if (source.isReadable)
            {
                return source.GetPixels32();
            }

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Texture2D readableCopy = null;
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                readableCopy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, mipChain: false);
                readableCopy.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
                readableCopy.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                return readableCopy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (readableCopy != null)
                {
                    EmbodimentUnityObject.DestroySafe(readableCopy);
                }
            }
        }

        static void BlitPortraitBilinear(
            Color32[] dst,
            int dstW,
            int dstH,
            int rectLeft,
            int rectBottom,
            int rectW,
            int rectH,
            Color32[] src,
            int srcW,
            int srcH,
            bool mirrorH,
            bool mirrorV)
        {
            ComputePortraitUvBounds(
                srcW,
                srcH,
                (float)rectW / Mathf.Max(1, rectH),
                mirrorH,
                mirrorV,
                out float uLeft,
                out float uRight,
                out float vBottom,
                out float vTop);

            float maxSrcX = Math.Max(0, srcW - 1);
            float maxSrcY = Math.Max(0, srcH - 1);

            int yStart = Math.Max(0, rectBottom);
            int yEnd = Math.Min(dstH - 1, rectBottom + rectH - 1);
            int xStart = Math.Max(0, rectLeft);
            int xEnd = Math.Min(dstW - 1, rectLeft + rectW - 1);

            for (int py = yStart; py <= yEnd; py++)
            {
                float ty = (py - rectBottom + 0.5f) / rectH;
                float v = vBottom + (vTop - vBottom) * ty;
                float sy = Mathf.Clamp(v * maxSrcY, 0f, maxSrcY);
                int y0 = (int)sy;
                int y1 = Math.Min(srcH - 1, y0 + 1);
                float fy = sy - y0;
                int srcRow0 = y0 * srcW;
                int srcRow1 = y1 * srcW;
                int dstRow = py * dstW;

                for (int px = xStart; px <= xEnd; px++)
                {
                    float tx = (px - rectLeft + 0.5f) / rectW;
                    float u = uLeft + (uRight - uLeft) * tx;
                    float sx = Mathf.Clamp(u * maxSrcX, 0f, maxSrcX);
                    int x0 = (int)sx;
                    int x1 = Math.Min(srcW - 1, x0 + 1);
                    float fx = sx - x0;

                    Color32 c00 = src[srcRow0 + x0];
                    Color32 c10 = src[srcRow0 + x1];
                    Color32 c01 = src[srcRow1 + x0];
                    Color32 c11 = src[srcRow1 + x1];

                    float w00 = (1f - fx) * (1f - fy);
                    float w10 = fx * (1f - fy);
                    float w01 = (1f - fx) * fy;
                    float w11 = fx * fy;

                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(c00.r * w00 + c10.r * w10 + c01.r * w01 + c11.r * w11), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(c00.g * w00 + c10.g * w10 + c01.g * w01 + c11.g * w11), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(c00.b * w00 + c10.b * w10 + c01.b * w01 + c11.b * w11), 0, 255);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(c00.a * w00 + c10.a * w10 + c01.a * w01 + c11.a * w11), 0, 255);

                    if (a >= 254)
                    {
                        dst[dstRow + px] = new Color32(r, g, b, 255);
                    }
                    else
                    {
                        float alpha = a / 255f;
                        float inv = 1f - alpha;
                        dst[dstRow + px] = new Color32(
                            (byte)Mathf.RoundToInt(r * alpha + PaperCream32.r * inv),
                            (byte)Mathf.RoundToInt(g * alpha + PaperCream32.g * inv),
                            (byte)Mathf.RoundToInt(b * alpha + PaperCream32.b * inv),
                            255);
                    }
                }
            }
        }

        static void DrawFeatheredDropShadow(
            Color32[] canvas,
            int canvasW,
            int canvasH,
            int left,
            int bottom,
            int rectW,
            int rectH,
            int feather,
            Color32 shadowColor,
            float maxAlpha)
        {
            int xMin = Math.Max(0, left - feather);
            int xMax = Math.Min(canvasW - 1, left + rectW - 1 + feather);
            int yMin = Math.Max(0, bottom - feather);
            int yMax = Math.Min(canvasH - 1, bottom + rectH - 1 + feather);
            int right = left + rectW - 1;
            int top = bottom + rectH - 1;
            float invFeather = 1f / Math.Max(1, feather);

            for (int y = yMin; y <= yMax; y++)
            {
                int dy = y < bottom ? bottom - y : (y > top ? y - top : 0);
                int row = y * canvasW;
                for (int x = xMin; x <= xMax; x++)
                {
                    int dx = x < left ? left - x : (x > right ? x - right : 0);
                    float alpha;
                    if (dx == 0 && dy == 0)
                    {
                        alpha = maxAlpha;
                    }
                    else
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) * invFeather;
                        if (dist >= 1f)
                        {
                            continue;
                        }

                        float falloff = 1f - dist;
                        alpha = maxAlpha * falloff * falloff;
                    }

                    int idx = row + x;
                    Color32 bg = canvas[idx];
                    float inv = 1f - alpha;
                    canvas[idx] = new Color32(
                        (byte)Mathf.RoundToInt(shadowColor.r * alpha + bg.r * inv),
                        (byte)Mathf.RoundToInt(shadowColor.g * alpha + bg.g * inv),
                        (byte)Mathf.RoundToInt(shadowColor.b * alpha + bg.b * inv),
                        255);
                }
            }
        }

        static void FillRectOpaque(
            Color32[] canvas,
            int canvasW,
            int canvasH,
            int left,
            int bottom,
            int rectW,
            int rectH,
            Color32 color)
        {
            int xStart = Math.Max(0, left);
            int xEnd = Math.Min(canvasW - 1, left + rectW - 1);
            int yStart = Math.Max(0, bottom);
            int yEnd = Math.Min(canvasH - 1, bottom + rectH - 1);

            for (int y = yStart; y <= yEnd; y++)
            {
                int row = y * canvasW;
                for (int x = xStart; x <= xEnd; x++)
                {
                    canvas[row + x] = color;
                }
            }
        }

        static void FillRectBlended(
            Color32[] canvas,
            int canvasW,
            int canvasH,
            int left,
            int bottom,
            int rectW,
            int rectH,
            Color32 color,
            float alpha)
        {
            float clampedAlpha = Mathf.Clamp01(alpha);
            float inv = 1f - clampedAlpha;
            int xStart = Math.Max(0, left);
            int xEnd = Math.Min(canvasW - 1, left + rectW - 1);
            int yStart = Math.Max(0, bottom);
            int yEnd = Math.Min(canvasH - 1, bottom + rectH - 1);

            for (int y = yStart; y <= yEnd; y++)
            {
                int row = y * canvasW;
                for (int x = xStart; x <= xEnd; x++)
                {
                    int idx = row + x;
                    Color32 bg = canvas[idx];
                    canvas[idx] = new Color32(
                        (byte)Mathf.RoundToInt(color.r * clampedAlpha + bg.r * inv),
                        (byte)Mathf.RoundToInt(color.g * clampedAlpha + bg.g * inv),
                        (byte)Mathf.RoundToInt(color.b * clampedAlpha + bg.b * inv),
                        255);
                }
            }
        }

        static void DrawRectOutline(
            Color32[] canvas,
            int canvasW,
            int canvasH,
            int left,
            int bottom,
            int rectW,
            int rectH,
            int thickness,
            Color32 color)
        {
            if (thickness <= 0 || rectW <= 0 || rectH <= 0)
            {
                return;
            }

            FillRectOpaque(canvas, canvasW, canvasH, left, bottom, rectW, thickness, color);
            FillRectOpaque(canvas, canvasW, canvasH, left, bottom + rectH - thickness, rectW, thickness, color);
            FillRectOpaque(canvas, canvasW, canvasH, left, bottom, thickness, rectH, color);
            FillRectOpaque(canvas, canvasW, canvasH, left + rectW - thickness, bottom, thickness, rectH, color);
        }

        static byte ClampChannelToByte(float value)
        {
            if (value <= 0f)
            {
                return 0;
            }

            if (value >= 255f)
            {
                return 255;
            }

            return (byte)(value + 0.5f);
        }

        static void BlendPixel(Color32[] pixels, int canvasW, int canvasH, int x, int y, Color32 color, float alpha)
        {
            if (x < 0 || x >= canvasW || y < 0 || y >= canvasH || alpha <= 0.001f)
            {
                return;
            }

            int idx = y * canvasW + x;
            if (alpha >= 0.999f)
            {
                pixels[idx] = new Color32(color.r, color.g, color.b, 255);
                return;
            }

            Color32 bg = pixels[idx];
            if (bg.a == 0)
            {
                pixels[idx] = new Color32(color.r, color.g, color.b, ClampChannelToByte(alpha * 255f));
                return;
            }

            if (bg.a < 255)
            {
                float bgA = bg.a / 255f;
                float outA = alpha + bgA * (1f - alpha);
                if (outA <= 0.001f)
                {
                    pixels[idx] = new Color32(0, 0, 0, 0);
                    return;
                }

                float bgWeight = bgA * (1f - alpha);
                pixels[idx] = new Color32(
                    ClampChannelToByte((color.r * alpha + bg.r * bgWeight) / outA),
                    ClampChannelToByte((color.g * alpha + bg.g * bgWeight) / outA),
                    ClampChannelToByte((color.b * alpha + bg.b * bgWeight) / outA),
                    ClampChannelToByte(outA * 255f));
                return;
            }

            float inv = 1f - alpha;
            pixels[idx] = new Color32(
                ClampChannelToByte(color.r * alpha + bg.r * inv),
                ClampChannelToByte(color.g * alpha + bg.g * inv),
                ClampChannelToByte(color.b * alpha + bg.b * inv),
                255);
        }

        static float RoundedRectSdf(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
        {
            float r = Mathf.Clamp(radius, 0f, Math.Min(halfW, halfH));
            float qx = Mathf.Abs(px - cx) - (halfW - r);
            float qy = Mathf.Abs(py - cy) - (halfH - r);
            float ox = Math.Max(qx, 0f);
            float oy = Math.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
        }

        static void FillRoundedRectAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float halfW,
            float halfH,
            float radius,
            Color32 color,
            float alpha)
        {
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - halfW - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + halfW + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - halfH - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + halfH + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dist = RoundedRectSdf(x + 0.5f, py, cx, cy, halfW, halfH, radius);
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void StrokeRoundedRectAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float halfW,
            float halfH,
            float radius,
            float thickness,
            Color32 color,
            float alpha)
        {
            float halfStroke = Math.Max(0.5f, thickness * 0.5f);
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - halfW - halfStroke - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + halfW + halfStroke + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - halfH - halfStroke - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + halfH + halfStroke + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dist = Mathf.Abs(RoundedRectSdf(x + 0.5f, py, cx, cy, halfW, halfH, radius)) - halfStroke;
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void FillCircleAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float radius,
            Color32 color,
            float alpha)
        {
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - radius - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + radius + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - radius - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + radius + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float dy = (y + 0.5f) - cy;
                float dy2 = dy * dy;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy2) - radius;
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void FillEllipseClippedByCircleAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float ex,
            float ey,
            float rx,
            float ry,
            float clipCx,
            float clipCy,
            float clipR,
            Color32 color,
            float alpha)
        {
            if (rx <= 0.1f || ry <= 0.1f)
            {
                return;
            }

            int xMin = Math.Max(0, Mathf.FloorToInt(Math.Max(ex - rx, clipCx - clipR) - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(Math.Min(ex + rx, clipCx + clipR) + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(Math.Max(ey - ry, clipCy - clipR) - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(Math.Min(ey + ry, clipCy + clipR) + 2f));
            float invRx = 1f / rx;
            float invRy = 1f / ry;
            float scaleApprox = Math.Min(rx, ry);

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                float cdy = py - clipCy;
                float ny = (py - ey) * invRy;
                for (int x = xMin; x <= xMax; x++)
                {
                    float px = x + 0.5f;
                    float cdx = px - clipCx;
                    float clipCov = Mathf.Clamp01(0.5f - (Mathf.Sqrt(cdx * cdx + cdy * cdy) - clipR));
                    if (clipCov <= 0f)
                    {
                        continue;
                    }

                    float nx = (px - ex) * invRx;
                    float eDist = (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * scaleApprox;
                    float eCov = Mathf.Clamp01(0.5f - eDist);
                    float cov = clipCov * eCov;
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void DrawCapsuleAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float x0,
            float y0,
            float x1,
            float y1,
            float halfWidth,
            Color32 color,
            float alpha)
        {
            float pad = halfWidth + 2f;
            int xMin = Math.Max(0, Mathf.FloorToInt(Math.Min(x0, x1) - pad));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(Math.Max(x0, x1) + pad));
            int yMin = Math.Max(0, Mathf.FloorToInt(Math.Min(y0, y1) - pad));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(Math.Max(y0, y1) + pad));

            float vx = x1 - x0;
            float vy = y1 - y0;
            float lenSq = vx * vx + vy * vy;

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float px = x + 0.5f;
                    float t = lenSq > 1e-5f ? Mathf.Clamp01(((px - x0) * vx + (py - y0) * vy) / lenSq) : 0f;
                    float dx = px - (x0 + vx * t);
                    float dy = py - (y0 + vy * t);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - halfWidth;
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static float OctagonSdf(float px, float py, float cx, float cy, float apothem)
        {
            float ax = Mathf.Abs(px - cx);
            float ay = Mathf.Abs(py - cy);
            float axisDist = Math.Max(ax, ay);
            float diagDist = (ax + ay) * 0.70710678f;
            return Math.Max(axisDist, diagDist) - apothem;
        }

        static void FillOctagonAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float apothem,
            Color32 color,
            float alpha)
        {
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - apothem - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + apothem + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - apothem - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + apothem + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dist = OctagonSdf(x + 0.5f, py, cx, cy, apothem);
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void StrokeOctagonAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float apothem,
            float thickness,
            Color32 color,
            float alpha)
        {
            float halfStroke = Math.Max(0.5f, thickness * 0.5f);
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - apothem - halfStroke - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + apothem + halfStroke + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - apothem - halfStroke - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + apothem + halfStroke + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dist = Mathf.Abs(OctagonSdf(x + 0.5f, py, cx, cy, apothem)) - halfStroke;
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void FillStar5AA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float cx,
            float cy,
            float outerR,
            float innerR,
            Color32 color,
            float alpha)
        {
            int xMin = Math.Max(0, Mathf.FloorToInt(cx - outerR - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + outerR + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(cy - outerR - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(cy + outerR + 2f));

            const float sectorAngle = (Mathf.PI * 2f) / 5f;
            const float halfSector = sectorAngle * 0.5f;
            float cosHalf = Mathf.Cos(halfSector);
            float sinHalf = Mathf.Sin(halfSector);

            // Edge from top outer vertex (0, outerR) to adjacent inner vertex (innerR * sinHalf, innerR * cosHalf)
            float ex = innerR * sinHalf;
            float ey = innerR * cosHalf - outerR;
            float eLen = Mathf.Sqrt(ex * ex + ey * ey);
            float nx = eLen > 1e-5f ? -ey / eLen : 1f;
            float ny = eLen > 1e-5f ? ex / eLen : 0f;

            for (int y = yMin; y <= yMax; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = xMin; x <= xMax; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR + 1.5f)
                    {
                        continue;
                    }

                    // Fold into a single 36-degree half-sector around +Y
                    float angle = Mathf.Atan2(dx, dy);
                    if (angle < 0f)
                    {
                        angle += Mathf.PI * 2f;
                    }

                    float localAngle = angle % sectorAngle;
                    if (localAngle > halfSector)
                    {
                        localAngle = sectorAngle - localAngle;
                    }

                    float fx = r * Mathf.Sin(localAngle);
                    float fy = r * Mathf.Cos(localAngle);
                    float signedDist = (fx * nx + (fy - outerR) * ny);
                    float cov = Mathf.Clamp01(0.5f - signedDist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, color, alpha * cov);
                    }
                }
            }
        }

        static void DrawSwallowtailRibbonAA(
            Color32[] pixels,
            int canvasW,
            int canvasH,
            float tailCx,
            float tailBottom,
            float tailTop,
            float tailHalfW,
            Color32 bodyColor,
            Color32 stripeColor)
        {
            int xMin = Math.Max(0, Mathf.FloorToInt(tailCx - tailHalfW - 2f));
            int xMax = Math.Min(canvasW - 1, Mathf.CeilToInt(tailCx + tailHalfW + 2f));
            int yMin = Math.Max(0, Mathf.FloorToInt(tailBottom - 2f));
            int yMax = Math.Min(canvasH - 1, Mathf.CeilToInt(tailTop + 2f));
            float notchDepth = tailHalfW * 0.72f;
            float stripeHalfW = Math.Max(0.75f, tailHalfW * 0.18f);

            for (int y = yMin; y <= yMax; y++)
            {
                float py = y + 0.5f;
                for (int x = xMin; x <= xMax; x++)
                {
                    float px = x + 0.5f;
                    float ax = Mathf.Abs(px - tailCx);
                    float notchFloor = tailBottom + Math.Max(0f, 1f - ax / Math.Max(1f, tailHalfW)) * notchDepth;
                    float dSide = ax - tailHalfW;
                    float dTop = py - tailTop;
                    float dBottom = notchFloor - py;
                    float dist = Math.Max(Math.Max(dSide, dTop), dBottom);
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, bodyColor, cov);
                        float stripeCov = Mathf.Clamp01(0.5f - (ax - stripeHalfW)) * cov;
                        if (stripeCov > 0f)
                        {
                            BlendPixel(pixels, canvasW, canvasH, x, y, stripeColor, stripeCov * 0.90f);
                        }
                    }
                }
            }
        }

        static void DrawExamPassSticker(Color32[] pixels, int canvasW, int canvasH, int left, int bottom, int size)
        {
            float cx = left + size * 0.5f;
            float sealHalf = size * 0.39f;
            float sealCy = bottom + size - sealHalf - size * 0.04f;
            float cornerR = sealHalf * 0.24f;
            float shadowOff = Math.Max(1.5f, size * 0.032f);

            // Soft drop shadow beneath crimson stamp
            FillRoundedRectAA(
                pixels,
                canvasW,
                canvasH,
                cx + shadowOff,
                sealCy - shadowOff,
                sealHalf,
                sealHalf,
                cornerR,
                DropShadow32,
                0.32f);

            // Twin Foldbook ribbon tails emerging from bottom of stamp
            float tailHalfW = Math.Max(2.2f, sealHalf * 0.27f);
            float tailTop = sealCy - sealHalf * 0.35f;
            DrawSwallowtailRibbonAA(pixels, canvasW, canvasH, cx - sealHalf * 0.42f, bottom, tailTop, tailHalfW, PaperCrimson32, PaperGold32);
            DrawSwallowtailRibbonAA(pixels, canvasW, canvasH, cx + sealHalf * 0.42f, bottom, tailTop, tailHalfW, PaperCrimson32, PaperGold32);

            // Traditional crimson rounded-square stamp body with crisp cream inner border
            FillRoundedRectAA(pixels, canvasW, canvasH, cx, sealCy, sealHalf, sealHalf, cornerR, PaperCrimson32, 1f);
            StrokeRoundedRectAA(
                pixels,
                canvasW,
                canvasH,
                cx,
                sealCy,
                sealHalf * 0.84f,
                sealHalf * 0.84f,
                cornerR * 0.72f,
                Math.Max(1.2f, size * 0.028f),
                PaperCream32,
                0.96f);

            // Bold gold check mark emblem + crowning 5-point gold star accent
            float strokeHalf = Math.Max(1.3f, size * 0.044f);
            float p0x = cx - sealHalf * 0.44f;
            float p0y = sealCy - sealHalf * 0.04f;
            float p1x = cx - sealHalf * 0.12f;
            float p1y = sealCy - sealHalf * 0.36f;
            float p2x = cx + sealHalf * 0.46f;
            float p2y = sealCy + sealHalf * 0.28f;

            DrawCapsuleAA(pixels, canvasW, canvasH, p0x, p0y, p1x, p1y, strokeHalf, PaperGold32, 1f);
            DrawCapsuleAA(pixels, canvasW, canvasH, p1x, p1y, p2x, p2y, strokeHalf, PaperGold32, 1f);
            FillStar5AA(
                pixels,
                canvasW,
                canvasH,
                cx - sealHalf * 0.24f,
                sealCy + sealHalf * 0.34f,
                sealHalf * 0.25f,
                sealHalf * 0.105f,
                PaperGold32,
                1f);
        }

        static void DrawNaiwaFamilySticker(Color32[] pixels, int canvasW, int canvasH, int left, int bottom, int size)
        {
            float cx = left + size * 0.5f;
            float cy = bottom + size * 0.5f;
            float outerR = size * 0.47f;
            float faceR = outerR * 0.85f;
            float shadowOff = Math.Max(1.5f, size * 0.032f);

            // Drop shadow, navy outer coin ring, and sunny-yellow plump Naiwa face
            FillCircleAA(pixels, canvasW, canvasH, cx + shadowOff, cy - shadowOff, outerR, DropShadow32, 0.32f);
            FillCircleAA(pixels, canvasW, canvasH, cx, cy, outerR, PaperNavy32, 1f);
            FillCircleAA(pixels, canvasW, canvasH, cx, cy, faceR, PaperGold32, 1f);

            // Warm cream lower belly arc clipped neatly inside the golden face
            FillEllipseClippedByCircleAA(
                pixels,
                canvasW,
                canvasH,
                cx,
                cy - faceR * 0.72f,
                faceR * 0.76f,
                faceR * 0.56f,
                cx,
                cy,
                faceR * 0.99f,
                StickerNaiwaBelly32,
                1f);

            // Soft rosy cheeks
            FillEllipseClippedByCircleAA(
                pixels,
                canvasW,
                canvasH,
                cx - faceR * 0.46f,
                cy - faceR * 0.02f,
                faceR * 0.15f,
                faceR * 0.09f,
                cx,
                cy,
                faceR * 0.96f,
                StickerNaiwaBlush32,
                0.38f);
            FillEllipseClippedByCircleAA(
                pixels,
                canvasW,
                canvasH,
                cx + faceR * 0.46f,
                cy - faceR * 0.02f,
                faceR * 0.15f,
                faceR * 0.09f,
                cx,
                cy,
                faceR * 0.96f,
                StickerNaiwaBlush32,
                0.38f);

            // Cute emerald-green circular eyes with navy pupils and crisp catchlights
            float eyeOffsetX = faceR * 0.28f;
            float eyeY = cy + faceR * 0.17f;
            float eyeR = Math.Max(1.6f, faceR * 0.175f);
            float pupilR = Math.Max(0.95f, eyeR * 0.55f);
            float glintR = Math.Max(0.55f, eyeR * 0.23f);

            for (int side = -1; side <= 1; side += 2)
            {
                float ex = cx + side * eyeOffsetX;
                FillCircleAA(pixels, canvasW, canvasH, ex, eyeY, eyeR, StickerNaiwaEye32, 1f);
                FillCircleAA(pixels, canvasW, canvasH, ex, eyeY, pupilR, PaperNavy32, 1f);
                FillCircleAA(pixels, canvasW, canvasH, ex - eyeR * 0.26f, eyeY + eyeR * 0.28f, glintR, PaperCream32, 0.95f);
            }

            // Cute small curved smile
            float smileW = faceR * 0.19f;
            float smileY = cy - faceR * 0.01f;
            float smileDip = faceR * 0.095f;
            float smileStroke = Math.Max(0.85f, faceR * 0.052f);
            const int smileSegs = 4;
            for (int i = 0; i < smileSegs; i++)
            {
                float t0 = -1f + (2f * i) / smileSegs;
                float t1 = -1f + (2f * (i + 1)) / smileSegs;
                float sx0 = cx + t0 * smileW;
                float sy0 = smileY - (1f - t0 * t0) * smileDip;
                float sx1 = cx + t1 * smileW;
                float sy1 = smileY - (1f - t1 * t1) * smileDip;
                DrawCapsuleAA(pixels, canvasW, canvasH, sx0, sy0, sx1, sy1, smileStroke, PaperNavy32, 1f);
            }
        }

        static void DrawClubMemorySticker(Color32[] pixels, int canvasW, int canvasH, int left, int bottom, int size)
        {
            float cx = left + size * 0.5f;
            float cy = bottom + size * 0.5f;
            float outerR = size * 0.47f;
            float shadowOff = Math.Max(1.5f, size * 0.032f);

            // Drop shadow, forest-teal Atelier chamfered octagon crest, and brass double border
            FillOctagonAA(pixels, canvasW, canvasH, cx + shadowOff, cy - shadowOff, outerR, DropShadow32, 0.32f);
            FillOctagonAA(pixels, canvasW, canvasH, cx, cy, outerR, StickerTeal32, 1f);
            StrokeOctagonAA(pixels, canvasW, canvasH, cx, cy, outerR * 0.90f, Math.Max(1.1f, size * 0.032f), StickerBrass32, 0.98f);
            StrokeOctagonAA(pixels, canvasW, canvasH, cx, cy, outerR * 0.77f, Math.Max(0.85f, size * 0.019f), StickerBrass32, 0.90f);

            // Cream architectural studio archway motif
            float plinthY = cy - outerR * 0.36f;
            float plinthHalfW = outerR * 0.44f;
            float plinthHalfH = Math.Max(1.1f, outerR * 0.062f);
            FillRoundedRectAA(pixels, canvasW, canvasH, cx, plinthY, plinthHalfW, plinthHalfH, plinthHalfH * 0.4f, PaperCream32, 1f);

            float archOuterR = outerR * 0.33f;
            float archInnerR = outerR * 0.185f;
            float springY = cy + outerR * 0.07f;
            float pillarBottom = plinthY + plinthHalfH * 0.7f;
            float pillarCenterR = (archOuterR + archInnerR) * 0.5f;
            float pillarHalfW = (archOuterR - archInnerR) * 0.5f;
            float pillarCy = (pillarBottom + springY) * 0.5f;
            float pillarHalfH = Math.Max(1f, (springY - pillarBottom) * 0.5f);

            FillRoundedRectAA(pixels, canvasW, canvasH, cx - pillarCenterR, pillarCy, pillarHalfW, pillarHalfH, 0.4f, PaperCream32, 1f);
            FillRoundedRectAA(pixels, canvasW, canvasH, cx + pillarCenterR, pillarCy, pillarHalfW, pillarHalfH, 0.4f, PaperCream32, 1f);

            // Semicircular upper arch crown
            int axMin = Math.Max(0, Mathf.FloorToInt(cx - archOuterR - 2f));
            int axMax = Math.Min(canvasW - 1, Mathf.CeilToInt(cx + archOuterR + 2f));
            int ayMin = Math.Max(0, Mathf.FloorToInt(springY - 1f));
            int ayMax = Math.Min(canvasH - 1, Mathf.CeilToInt(springY + archOuterR + 2f));
            for (int y = ayMin; y <= ayMax; y++)
            {
                float dy = (y + 0.5f) - springY;
                float topClip = Mathf.Clamp01(dy + 0.5f);
                if (topClip <= 0f)
                {
                    continue;
                }

                for (int x = axMin; x <= axMax; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float dRing = Math.Max(r - archOuterR, archInnerR - r);
                    float cov = Mathf.Clamp01(0.5f - dRing) * topClip;
                    if (cov > 0f)
                    {
                        BlendPixel(pixels, canvasW, canvasH, x, y, PaperCream32, cov);
                    }
                }
            }

            // Brass keystone gem at arch apex and subtle threshold dot
            FillCircleAA(pixels, canvasW, canvasH, cx, springY + pillarCenterR, Math.Max(1.1f, pillarHalfW * 0.72f), StickerBrass32, 1f);
            FillCircleAA(pixels, canvasW, canvasH, cx, cy - outerR * 0.08f, Math.Max(0.95f, outerR * 0.055f), StickerBrass32, 0.92f);
        }

        static bool IsSupportedImageExtension(string extension)
        {
            return string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase);
        }

        static bool HasPngMagic(byte[] data)
        {
            if (data == null || data.Length < PngMagic.Length)
            {
                return false;
            }

            for (int i = 0; i < PngMagic.Length; i++)
            {
                if (data[i] != PngMagic[i])
                {
                    return false;
                }
            }

            return true;
        }

        static bool HasJpegMagic(byte[] data)
        {
            if (data == null || data.Length < JpegMagic.Length)
            {
                return false;
            }

            for (int i = 0; i < JpegMagic.Length; i++)
            {
                if (data[i] != JpegMagic[i])
                {
                    return false;
                }
            }

            return true;
        }

        static byte[] ReadBoundedFileBytes(string fullPath, int maxBytes, out bool exceededLimit)
        {
            exceededLimit = false;
            using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var mem = new MemoryStream())
            {
                byte[] chunk = new byte[16384];
                int total = 0;
                int read;
                while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
                {
                    total += read;
                    if (total > maxBytes)
                    {
                        exceededLimit = true;
                        return null;
                    }

                    mem.Write(chunk, 0, read);
                }

                return mem.ToArray();
            }
        }

        static GameObject CreateVisualPart(
            string name,
            Transform parent,
            Mesh mesh,
            Material material,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            bool castShadows,
            bool receiveShadows)
        {
            var go = new GameObject(name);
            Transform tf = go.transform;
            tf.SetParent(parent, worldPositionStays: false);
            tf.localPosition = localPos;
            tf.localRotation = Quaternion.Euler(localEuler);
            tf.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        static Material CreateVinylStandeeMaterial(
            string matName,
            Color color,
            float roughness,
            float subsurface,
            float rimStrength)
        {
            Shader shader = Resources.Load<Shader>("VinylSurface")
                ?? Shader.Find("OpenCampus/VinylSurface")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");

            var mat = new Material(shader)
            {
                name = matName,
                enableInstancing = true
            };

            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, color);
            }

            if (mat.HasProperty(RoughnessPropId))
            {
                mat.SetFloat(RoughnessPropId, Mathf.Clamp(roughness, 0.05f, 1f));
            }

            if (mat.HasProperty(SubsurfacePropId))
            {
                mat.SetFloat(SubsurfacePropId, Mathf.Clamp01(subsurface));
            }

            if (mat.HasProperty(SubsurfaceColorPropId))
            {
                mat.SetColor(SubsurfaceColorPropId, new Color(1f, 0.78f, 0.54f, 1f));
            }

            if (mat.HasProperty(RimStrengthPropId))
            {
                mat.SetFloat(RimStrengthPropId, Mathf.Clamp01(rimStrength));
            }

            if (mat.HasProperty(GlowPropId))
            {
                mat.SetFloat(GlowPropId, 0f);
            }

            if (mat.HasProperty(UseVertexColorPropId))
            {
                mat.SetFloat(UseVertexColorPropId, 0f);
            }

            return mat;
        }

        static Material CreatePortraitMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Texture");
            var mat = new Material(shader)
            {
                name = "CoPhotoPortraitMat"
            };
            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, Color.white);
            }

            return mat;
        }

        static Material CreateContactShadowMaterial()
        {
            Shader veil = Resources.Load<Shader>("Veil") ?? Shader.Find("Foldbook/Veil");
            if (veil != null)
            {
                var mat = new Material(veil)
                {
                    name = "CoPhotoContactShadowMat",
                    enableInstancing = true
                };
                mat.SetColor("_Color", new Color(0.20f, 0.13f, 0.17f, 1f));
                mat.SetFloat("_Opacity", 0.50f);
                mat.SetFloat("_Grain", 0f);
                mat.SetFloat("_Glow", 0f);
                mat.SetFloat("_Mask", 0f);
                return mat;
            }

            Shader spriteShader = Shader.Find("Sprites/Default");
            return new Material(spriteShader)
            {
                name = "CoPhotoContactShadowFallbackMat",
                color = new Color(0.14f, 0.10f, 0.13f, 0.40f)
            };
        }

        static Mesh CreateUnitQuadMesh()
        {
            var mesh = new Mesh
            {
                name = "CoPhotoPortraitQuadMesh",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f)
                },
                normals = new[]
                {
                    Vector3.back,
                    Vector3.back,
                    Vector3.back,
                    Vector3.back
                },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f)
                },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateUnitBoxMesh()
        {
            var verts = new Vector3[]
            {
                // Front (-Z)
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                // Back (+Z)
                new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, -0.5f, 0.5f),
                // Left (-X)
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f),
                // Right (+X)
                new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f),
                // Top (+Y)
                new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f),
                // Bottom (-Y)
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, 0.5f)
            };

            var norms = new Vector3[]
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                Vector3.down, Vector3.down, Vector3.down, Vector3.down
            };

            var uvs = new Vector2[24];
            var tris = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int v = face * 4;
                uvs[v + 0] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(0f, 1f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(1f, 0f);

                int t = face * 6;
                tris[t + 0] = v + 0;
                tris[t + 1] = v + 1;
                tris[t + 2] = v + 2;
                tris[t + 3] = v + 0;
                tris[t + 4] = v + 2;
                tris[t + 5] = v + 3;
            }

            var mesh = new Mesh
            {
                name = "CoPhotoUnitBoxMesh",
                vertices = verts,
                normals = norms,
                uv = uvs,
                triangles = tris
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateContactShadowDiscMesh()
        {
            const int segments = 24;
            var verts = new Vector3[segments + 1];
            var norms = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var cols = new Color[segments + 1];
            var tris = new int[segments * 3];

            verts[0] = Vector3.zero;
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);
            cols[0] = new Color(1f, 1f, 1f, 1f);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                verts[i + 1] = new Vector3(x, 0f, z);
                norms[i + 1] = Vector3.up;
                uvs[i + 1] = new Vector2(x * 0.5f + 0.5f, z * 0.5f + 0.5f);
                cols[i + 1] = new Color(1f, 1f, 1f, 0f);

                int next = (i + 1) % segments + 1;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }

            var mesh = new Mesh
            {
                name = "CoPhotoShadowDiscMesh",
                vertices = verts,
                normals = norms,
                uv = uvs,
                colors = cols,
                triangles = tris
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
