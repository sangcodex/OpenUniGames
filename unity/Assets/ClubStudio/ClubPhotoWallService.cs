// Module responsibility: Local photo gallery discovery, fail-closed PNG/JPEG validation, atomic pin persistence,
// and cached Texture2D management for the 3D Club Studio north photo gallery wall.
// Adjacent modules: Applies textures onto ClubRoomBuilder gallery frames; owned by ClubStudioController.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using UnityEngine;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Manages local photo discovery, fail-closed PNG/JPEG validation, atomic per-frame pin persistence,
    /// and cached <see cref="Texture2D"/> ownership for the 3D Club Studio north photo gallery wall.
    /// <example>
    /// <code>
    /// using OpenCampus.ClubStudio;
    /// using UnityEngine;
    ///
    /// using var wallService = new ClubPhotoWallService("/tmp/photos", "/tmp/club_save");
    /// int discovered = wallService.RefreshPhotos();
    /// if (discovered > 0 &amp;&amp; wallService.CycleFramePhoto(0, out string fileName))
    /// {
    ///     Debug.Log("Pinned to frame 0: " + fileName);
    /// }
    /// </code>
    /// </example>
    /// </summary>
    public sealed class ClubPhotoWallService : IDisposable
    {
        public const int FrameCount = 3;
        public const string StateFileName = "studio_wall_photos.json";
        public const int MaxPhotoFileBytes = 16 * 1024 * 1024;

        const int MinPhotoFileBytes = 17;
        const string CoPhotoFilePrefix = "OrigamiCampus_CoPhoto_";

        static readonly byte[] PngMagic = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        static readonly byte[] JpegMagic = { 0xFF, 0xD8, 0xFF };

        [Serializable]
        sealed class WallPhotoStateFile
        {
            public int schemaVersion = 1;
            public string[] pinnedPaths = new string[FrameCount];
        }

        readonly struct DiscoveredPhotoEntry
        {
            public readonly string FullPath;
            public readonly long LastWriteTicksUtc;

            public DiscoveredPhotoEntry(string fullPath, long lastWriteTicksUtc)
            {
                FullPath = fullPath;
                LastWriteTicksUtc = lastWriteTicksUtc;
            }
        }

        readonly string m_PhotosDirectory;
        readonly string m_SaveDirectoryPath;
        readonly List<string> m_DiscoveredPhotos = new List<string>(16);
        readonly string[] m_PinnedPaths = new string[FrameCount];
        readonly string[] m_ActivePaths = new string[FrameCount];
        readonly string[] m_LoadedPaths = new string[FrameCount];
        readonly long[] m_LoadedWriteTicks = new long[FrameCount];
        readonly Texture2D[] m_SlotTextures = new Texture2D[FrameCount];

        bool m_Disposed;

        public string PhotosDirectory => m_PhotosDirectory;
        public string StateFilePath => Path.Combine(m_SaveDirectoryPath, StateFileName);
        public IReadOnlyList<string> DiscoveredPhotos => m_DiscoveredPhotos;

        public ClubPhotoWallService(string photosDirectory, string saveDirectoryPath)
        {
            if (string.IsNullOrWhiteSpace(photosDirectory))
            {
                throw new ArgumentException("Photos directory must not be empty.", nameof(photosDirectory));
            }

            if (string.IsNullOrWhiteSpace(saveDirectoryPath))
            {
                throw new ArgumentException("Save directory path must not be empty.", nameof(saveDirectoryPath));
            }

            m_PhotosDirectory = Path.GetFullPath(photosDirectory.Trim());
            m_SaveDirectoryPath = Path.GetFullPath(saveDirectoryPath.Trim());

            for (int i = 0; i < FrameCount; i++)
            {
                m_PinnedPaths[i] = string.Empty;
                m_ActivePaths[i] = string.Empty;
                m_LoadedPaths[i] = string.Empty;
            }

            LoadPersistedStateSafe();
        }

        /// <summary>
        /// Fail-closed validation of a local PNG or JPEG photo file before decoding with Unity's ImageConversion.
        /// Rejects non-local URIs, unsupported extensions, missing files, out-of-range sizes (17 bytes to 16 MB),
        /// and payloads lacking valid PNG or JPEG magic headers via a bounded stream read.
        /// </summary>
        public static bool TryValidatePhotoFile(string absolutePath, out byte[] bytes, out string errorReason)
        {
            bytes = null;
            errorReason = string.Empty;

            if (string.IsNullOrWhiteSpace(absolutePath))
            {
                errorReason = "Photo file path is empty.";
                return false;
            }

            string trimmed = absolutePath.Trim();
            if (absolutePath.IndexOf('\0') >= 0 ||
                trimmed.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                errorReason = "Only local file paths are permitted.";
                return false;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(trimmed);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
            {
                errorReason = "Invalid local photo file path.";
                return false;
            }

            if (!IsSupportedPhotoExtension(Path.GetExtension(fullPath)))
            {
                errorReason = "Unsupported photo extension; only .png, .jpg, and .jpeg are allowed.";
                return false;
            }

            if (!File.Exists(fullPath))
            {
                errorReason = "Photo file does not exist.";
                return false;
            }

            try
            {
                var info = new FileInfo(fullPath);
                if (info.Length < MinPhotoFileBytes)
                {
                    errorReason = "Photo file is too small to be a valid PNG or JPEG.";
                    return false;
                }

                if (info.Length > MaxPhotoFileBytes)
                {
                    errorReason = "Photo file exceeds the 16 MB size limit.";
                    return false;
                }

                byte[] buffer = ReadBoundedFileBytes(fullPath, MaxPhotoFileBytes, out bool exceededLimit);
                if (exceededLimit)
                {
                    errorReason = "Photo file exceeds the 16 MB size limit.";
                    return false;
                }

                if (buffer == null || buffer.Length < MinPhotoFileBytes)
                {
                    errorReason = "Photo file is empty or truncated.";
                    return false;
                }

                if (!HasPngMagic(buffer) && !HasJpegMagic(buffer))
                {
                    errorReason = "Photo file header does not match a valid PNG or JPEG signature.";
                    return false;
                }

                bytes = buffer;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or SecurityException)
            {
                errorReason = "Failed reading local photo file: " + ex.Message;
                return false;
            }
        }

        public int RefreshPhotos()
        {
            if (m_Disposed)
            {
                return 0;
            }

            ScanPhotosDirectory();

            var usedPaths = new HashSet<string>(StringComparer.Ordinal);

            // Step 1: Validate user-pinned slots first; clear a pin only if the file no longer exists on disk.
            for (int i = 0; i < FrameCount; i++)
            {
                string pinned = m_PinnedPaths[i];
                if (string.IsNullOrEmpty(pinned))
                {
                    continue;
                }

                if (!File.Exists(pinned))
                {
                    m_PinnedPaths[i] = string.Empty;
                    continue;
                }

                m_ActivePaths[i] = pinned;
                usedPaths.Add(pinned);
                EnsureSlotTextureLoaded(i, pinned);
            }

            // Step 2: Build prioritized unpinned candidate list (OrigamiCampus_CoPhoto_ first, then other photos).
            var autoCandidates = new List<string>(m_DiscoveredPhotos.Count);
            for (int i = 0; i < m_DiscoveredPhotos.Count; i++)
            {
                string candidate = m_DiscoveredPhotos[i];
                if (!usedPaths.Contains(candidate) && IsCoPhotoFile(candidate))
                {
                    autoCandidates.Add(candidate);
                }
            }

            for (int i = 0; i < m_DiscoveredPhotos.Count; i++)
            {
                string candidate = m_DiscoveredPhotos[i];
                if (!usedPaths.Contains(candidate) && !IsCoPhotoFile(candidate))
                {
                    autoCandidates.Add(candidate);
                }
            }

            // Step 3: Fill unpinned frame slots from the prioritized list without overwriting valid user pins.
            int candidateCursor = 0;
            for (int i = 0; i < FrameCount; i++)
            {
                if (!string.IsNullOrEmpty(m_PinnedPaths[i]))
                {
                    continue;
                }

                bool assigned = false;
                while (candidateCursor < autoCandidates.Count)
                {
                    string candidate = autoCandidates[candidateCursor++];
                    if (usedPaths.Contains(candidate))
                    {
                        continue;
                    }

                    if (EnsureSlotTextureLoaded(i, candidate))
                    {
                        m_ActivePaths[i] = candidate;
                        usedPaths.Add(candidate);
                        assigned = true;
                        break;
                    }
                }

                if (!assigned)
                {
                    ClearSlotTexture(i);
                    m_ActivePaths[i] = string.Empty;
                }
            }

            return m_DiscoveredPhotos.Count;
        }

        public bool PinPhotoToFrame(int frameIndex, string absolutePath, out string error)
        {
            error = string.Empty;
            if (m_Disposed)
            {
                error = "Photo wall service has been disposed.";
                return false;
            }

            if (frameIndex < 0 || frameIndex >= FrameCount)
            {
                error = $"Frame index {frameIndex} is out of range [0, {FrameCount - 1}].";
                return false;
            }

            if (!TryValidatePhotoFile(absolutePath, out byte[] bytes, out error))
            {
                return false;
            }

            if (!TryDecodeTexture(frameIndex, bytes, out Texture2D decodedTex, out error))
            {
                return false;
            }

            string fullPath = Path.GetFullPath(absolutePath.Trim());
            long writeTicks = GetLastWriteTicksUtcSafe(fullPath);

            ReplaceSlotTexture(frameIndex, decodedTex, fullPath, writeTicks);
            m_PinnedPaths[frameIndex] = fullPath;
            m_ActivePaths[frameIndex] = fullPath;

            PersistStateAtomically();
            return true;
        }

        public bool CycleFramePhoto(int frameIndex, out string pinnedFileName)
        {
            pinnedFileName = string.Empty;
            if (m_Disposed || frameIndex < 0 || frameIndex >= FrameCount)
            {
                return false;
            }

            ScanPhotosDirectory();
            if (m_DiscoveredPhotos.Count == 0)
            {
                return false;
            }

            string currentPath = !string.IsNullOrEmpty(m_ActivePaths[frameIndex])
                ? m_ActivePaths[frameIndex]
                : m_PinnedPaths[frameIndex];

            int currentIndex = -1;
            if (!string.IsNullOrEmpty(currentPath))
            {
                for (int i = 0; i < m_DiscoveredPhotos.Count; i++)
                {
                    if (string.Equals(m_DiscoveredPhotos[i], currentPath, StringComparison.Ordinal))
                    {
                        currentIndex = i;
                        break;
                    }
                }
            }

            int startIndex = currentIndex >= 0
                ? (currentIndex + 1) % m_DiscoveredPhotos.Count
                : 0;

            for (int step = 0; step < m_DiscoveredPhotos.Count; step++)
            {
                string candidate = m_DiscoveredPhotos[(startIndex + step) % m_DiscoveredPhotos.Count];
                if (PinPhotoToFrame(frameIndex, candidate, out _))
                {
                    pinnedFileName = Path.GetFileName(candidate);
                    return true;
                }
            }

            return false;
        }

        public string GetFramePhotoPath(int frameIndex)
        {
            if (m_Disposed || frameIndex < 0 || frameIndex >= FrameCount)
            {
                return string.Empty;
            }

            return m_ActivePaths[frameIndex] ?? string.Empty;
        }

        public string GetFrameDisplayName(int frameIndex)
        {
            string path = GetFramePhotoPath(frameIndex);
            return string.IsNullOrEmpty(path) ? string.Empty : Path.GetFileName(path);
        }

        public Texture2D GetFrameTexture(int frameIndex)
        {
            if (m_Disposed || frameIndex < 0 || frameIndex >= FrameCount)
            {
                return null;
            }

            return m_SlotTextures[frameIndex];
        }

        public void ApplyToRoom(ClubRoomBuilder roomBuilder)
        {
            if (m_Disposed || roomBuilder == null || !roomBuilder.IsBuilt)
            {
                return;
            }

            for (int i = 0; i < FrameCount; i++)
            {
                roomBuilder.SetGalleryFrameTexture(i, GetFrameTexture(i));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            m_DiscoveredPhotos.Clear();

            for (int i = 0; i < FrameCount; i++)
            {
                ClearSlotTexture(i);
                m_PinnedPaths[i] = string.Empty;
                m_ActivePaths[i] = string.Empty;
            }
        }

        void ScanPhotosDirectory()
        {
            m_DiscoveredPhotos.Clear();
            if (!Directory.Exists(m_PhotosDirectory))
            {
                return;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(m_PhotosDirectory, "*", SearchOption.TopDirectoryOnly);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException or ArgumentException or SecurityException)
            {
                Debug.LogWarning($"[ClubPhotoWallService] Failed scanning photos directory '{m_PhotosDirectory}': {ex.Message}");
                return;
            }

            var entries = new List<DiscoveredPhotoEntry>(files.Length);
            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                if (string.IsNullOrWhiteSpace(filePath) || !IsSupportedPhotoExtension(Path.GetExtension(filePath)))
                {
                    continue;
                }

                try
                {
                    string fullPath = Path.GetFullPath(filePath);
                    long ticks = File.GetLastWriteTimeUtc(fullPath).Ticks;
                    entries.Add(new DiscoveredPhotoEntry(fullPath, ticks));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
                {
                    Debug.LogWarning($"[ClubPhotoWallService] Skipping unreadable photo entry '{filePath}': {ex.Message}");
                }
            }

            entries.Sort((a, b) =>
            {
                int timeCmp = b.LastWriteTicksUtc.CompareTo(a.LastWriteTicksUtc);
                if (timeCmp != 0)
                {
                    return timeCmp;
                }

                return string.Compare(b.FullPath, a.FullPath, StringComparison.Ordinal);
            });

            for (int i = 0; i < entries.Count; i++)
            {
                m_DiscoveredPhotos.Add(entries[i].FullPath);
            }
        }

        bool EnsureSlotTextureLoaded(int frameIndex, string fullPath)
        {
            long currentTicks = GetLastWriteTicksUtcSafe(fullPath);
            if (m_SlotTextures[frameIndex] != null &&
                string.Equals(m_LoadedPaths[frameIndex], fullPath, StringComparison.Ordinal) &&
                m_LoadedWriteTicks[frameIndex] == currentTicks)
            {
                return true;
            }

            if (!TryValidatePhotoFile(fullPath, out byte[] bytes, out string error))
            {
                Debug.LogWarning($"[ClubPhotoWallService] Photo validation failed for slot {frameIndex} ('{fullPath}'): {error}");
                ClearSlotTexture(frameIndex);
                return false;
            }

            if (!TryDecodeTexture(frameIndex, bytes, out Texture2D decodedTex, out error))
            {
                Debug.LogWarning($"[ClubPhotoWallService] Photo decode failed for slot {frameIndex} ('{fullPath}'): {error}");
                ClearSlotTexture(frameIndex);
                return false;
            }

            ReplaceSlotTexture(frameIndex, decodedTex, fullPath, currentTicks);
            return true;
        }

        static bool TryDecodeTexture(int frameIndex, byte[] bytes, out Texture2D texture, out string error)
        {
            error = string.Empty;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
            {
                name = $"ClubPhotoWallSlot_{frameIndex}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            bool loaded;
            try
            {
                loaded = ImageConversion.LoadImage(texture, bytes, markNonReadable: false);
            }
            catch (UnityException ex)
            {
                error = "Image decode failed: " + ex.Message;
                loaded = false;
            }

            if (!loaded || texture.width <= 0 || texture.height <= 0)
            {
                ClubUnityObject.DestroySafe(texture);
                texture = null;
                if (string.IsNullOrEmpty(error))
                {
                    error = "Photo bytes could not be decoded into a valid texture.";
                }

                return false;
            }

            return true;
        }

        void ReplaceSlotTexture(int frameIndex, Texture2D newTexture, string fullPath, long writeTicks)
        {
            if (m_SlotTextures[frameIndex] != null && !ReferenceEquals(m_SlotTextures[frameIndex], newTexture))
            {
                ClubUnityObject.DestroySafe(m_SlotTextures[frameIndex]);
            }

            m_SlotTextures[frameIndex] = newTexture;
            m_LoadedPaths[frameIndex] = fullPath ?? string.Empty;
            m_LoadedWriteTicks[frameIndex] = writeTicks;
        }

        void ClearSlotTexture(int frameIndex)
        {
            if (m_SlotTextures[frameIndex] != null)
            {
                ClubUnityObject.DestroySafe(m_SlotTextures[frameIndex]);
                m_SlotTextures[frameIndex] = null;
            }

            m_LoadedPaths[frameIndex] = string.Empty;
            m_LoadedWriteTicks[frameIndex] = 0L;
        }

        void LoadPersistedStateSafe()
        {
            string statePath = StateFilePath;
            if (!File.Exists(statePath))
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(statePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                WallPhotoStateFile parsed = JsonUtility.FromJson<WallPhotoStateFile>(json);
                if (parsed == null || parsed.pinnedPaths == null)
                {
                    return;
                }

                int count = Math.Min(FrameCount, parsed.pinnedPaths.Length);
                for (int i = 0; i < count; i++)
                {
                    string raw = parsed.pinnedPaths[i];
                    if (string.IsNullOrWhiteSpace(raw))
                    {
                        continue;
                    }

                    string trimmed = raw.Trim();
                    if (raw.IndexOf('\0') >= 0 ||
                        trimmed.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                        trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        string normalized = Path.GetFullPath(trimmed);
                        if (!IsSupportedPhotoExtension(Path.GetExtension(normalized)))
                        {
                            continue;
                        }

                        m_PinnedPaths[i] = normalized;
                        m_ActivePaths[i] = normalized;
                    }
                    catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
                    {
                        Debug.LogWarning($"[ClubPhotoWallService] Ignoring invalid persisted photo path for slot {i}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
            {
                Debug.LogWarning($"[ClubPhotoWallService] Ignoring unreadable or corrupt wall state '{statePath}': {ex.Message}");
                for (int i = 0; i < FrameCount; i++)
                {
                    m_PinnedPaths[i] = string.Empty;
                    m_ActivePaths[i] = string.Empty;
                }
            }
        }

        void PersistStateAtomically()
        {
            var payload = new WallPhotoStateFile
            {
                schemaVersion = 1,
                pinnedPaths = new string[FrameCount]
            };
            for (int i = 0; i < FrameCount; i++)
            {
                payload.pinnedPaths[i] = m_PinnedPaths[i] ?? string.Empty;
            }

            string json = JsonUtility.ToJson(payload, prettyPrint: true);
            string destinationPath = StateFilePath;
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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or SecurityException)
            {
                Debug.LogWarning($"[ClubPhotoWallService] Failed persisting wall photo state '{destinationPath}': {ex.Message}");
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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"[ClubPhotoWallService] Failed cleaning temporary file '{tempPath}': {ex.Message}");
            }
        }

        static bool IsCoPhotoFile(string fullPath)
        {
            string fileName = Path.GetFileName(fullPath);
            return !string.IsNullOrEmpty(fileName) &&
                   fileName.StartsWith(CoPhotoFilePrefix, StringComparison.OrdinalIgnoreCase);
        }

        static bool IsSupportedPhotoExtension(string extension)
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

        static long GetLastWriteTicksUtcSafe(string fullPath)
        {
            try
            {
                return File.GetLastWriteTimeUtc(fullPath).Ticks;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
            {
                Debug.LogWarning($"[ClubPhotoWallService] Failed reading last-write timestamp for '{fullPath}': {ex.Message}");
                return 0L;
            }
        }
    }
}
