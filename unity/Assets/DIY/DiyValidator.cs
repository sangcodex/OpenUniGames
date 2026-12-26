// Module responsibility: Directory bootstrapping and strict manifest + binary GLB/VRM (glTF 2.0) header validation for local and peer-cached DIY packages.
// Adjacent modules: DiyManifest defines the JSON contracts; DiyPeerSync installs verified LAN packages under PeerCache/; DiyGlbLoader performs runtime mesh loading and triangle budget enforcement; ActorCatalog merges validated entries.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using OpenCampus.Embodiment;
using UnityEngine;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Bootstraps the local DIY folder tree and validates user-authored GLB packages under
    /// <c>Avatars/</c>, <c>Accessories/</c>, and <c>Props/</c> without swallowing malformed manifests or bad files.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// var validator = new DiyValidator(config);
    /// DiyScanResult scan = validator.ScanAll();
    /// int validAvatars = scan.Avatars.Count;
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyValidator
    {
        public const uint GlbMagic = 0x46546C67u;
        public const uint GlbVersion2 = 2u;
        public const int GlbHeaderLength = 12;
        public const string PeerCacheFolderName = "PeerCache";

        const string AvatarsFolder = "Avatars";
        const string AccessoriesFolder = "Accessories";
        const string PropsFolder = "Props";
        const string PlacementsFolder = "Placements";
        const string ManifestFileName = "manifest.json";
        const string ReadmeFileName = "README.txt";
        const string DiyRootEnvVar = "OPENCAMPUS_DIY_ROOT";
        const string DiyRootCliFlag = "-diyroot";
        const string FallbackPeerCacheTag = "LAN P2P";
        const int MaxDisplayNameLength = 32;
        const int MaxSubtitleLength = 80;

        static readonly Regex SlugPattern = new Regex(@"\A[a-z0-9_-]{2,32}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex HexColorPattern = new Regex(@"\A[0-9A-Fa-f]{6}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex ControlCharPattern = new Regex(@"[\p{Cc}]", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex ExplicitLocomotionKeyPattern = new Regex("\"locomotion\"\\s*:", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        readonly DiyConfig m_Config;
        readonly string m_DiyRootPath;

        public string DiyRootPath => m_DiyRootPath;
        public string PeerCacheRootPath => Path.Combine(m_DiyRootPath, PeerCacheFolderName);
        public bool IncludePeerCache { get; set; } = true;

        public DiyValidator(DiyConfig config, string diyRootPath = null)
        {
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            m_Config.Validate();

            string resolved = string.IsNullOrWhiteSpace(diyRootPath)
                ? ResolveDefaultDiyRoot(m_Config)
                : diyRootPath.Trim();
            m_DiyRootPath = Path.GetFullPath(resolved);
        }

        public static string ResolveDefaultDiyRoot(DiyConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            string[] args = Environment.GetCommandLineArgs();
            int flagIndex = Array.IndexOf(args, DiyRootCliFlag);
            if (flagIndex >= 0 && flagIndex + 1 < args.Length && !string.IsNullOrWhiteSpace(args[flagIndex + 1]))
            {
                return Path.GetFullPath(args[flagIndex + 1].Trim());
            }

            string envRoot = Environment.GetEnvironmentVariable(DiyRootEnvVar);
            if (!string.IsNullOrWhiteSpace(envRoot))
            {
                return Path.GetFullPath(envRoot.Trim());
            }

            return Path.Combine(LocalRecords.Root, config.diyDirectoryName);
        }

        public void EnsureWorkspaceDirectories()
        {
            Directory.CreateDirectory(m_DiyRootPath);
            Directory.CreateDirectory(Path.Combine(m_DiyRootPath, AvatarsFolder));
            Directory.CreateDirectory(Path.Combine(m_DiyRootPath, AccessoriesFolder));
            Directory.CreateDirectory(Path.Combine(m_DiyRootPath, PropsFolder));
            Directory.CreateDirectory(Path.Combine(m_DiyRootPath, PlacementsFolder));

            string readmePath = Path.Combine(m_DiyRootPath, ReadmeFileName);
            if (!File.Exists(readmePath) && m_Config.readmeLines != null && m_Config.readmeLines.Length > 0)
            {
                string content = string.Join(Environment.NewLine, m_Config.readmeLines) + Environment.NewLine;
                WriteTextAtomically(readmePath, content);
            }
        }

        public static string GetCategoryFolderName(DiyPackageKind kind)
        {
            return kind switch
            {
                DiyPackageKind.Avatar => AvatarsFolder,
                DiyPackageKind.Accessory => AccessoriesFolder,
                DiyPackageKind.Prop => PropsFolder,
                _ => throw new InvalidOperationException($"Unsupported DIY package kind {kind}.")
            };
        }

        public DiyScanResult ScanAll()
        {
            EnsureWorkspaceDirectories();

            var allReports = new List<DiyPackageReport>();
            var invalidReports = new List<DiyPackageReport>();
            var avatars = new List<ActorDefinition>();
            var accessories = new List<AccessoryDefinition>();
            var props = new List<DiyPropDefinition>();

            var seenAvatarIds = new HashSet<string>(StringComparer.Ordinal);
            var seenAccessoryIds = new HashSet<string>(StringComparer.Ordinal);
            var seenPropIds = new HashSet<string>(StringComparer.Ordinal);

            ScanCategory(
                Path.Combine(m_DiyRootPath, AvatarsFolder),
                AvatarsFolder,
                DiyPackageKind.Avatar,
                isPeerCache: false,
                seenAvatarIds,
                allReports,
                invalidReports,
                avatars,
                accessories,
                props);
            ScanCategory(
                Path.Combine(m_DiyRootPath, AccessoriesFolder),
                AccessoriesFolder,
                DiyPackageKind.Accessory,
                isPeerCache: false,
                seenAccessoryIds,
                allReports,
                invalidReports,
                avatars,
                accessories,
                props);
            ScanCategory(
                Path.Combine(m_DiyRootPath, PropsFolder),
                PropsFolder,
                DiyPackageKind.Prop,
                isPeerCache: false,
                seenPropIds,
                allReports,
                invalidReports,
                avatars,
                accessories,
                props);

            if (IncludePeerCache)
            {
                string peerCacheRoot = PeerCacheRootPath;
                ScanCategory(
                    Path.Combine(peerCacheRoot, AvatarsFolder),
                    PeerCacheFolderName + "/" + AvatarsFolder,
                    DiyPackageKind.Avatar,
                    isPeerCache: true,
                    seenAvatarIds,
                    allReports,
                    invalidReports,
                    avatars,
                    accessories,
                    props);
                ScanCategory(
                    Path.Combine(peerCacheRoot, AccessoriesFolder),
                    PeerCacheFolderName + "/" + AccessoriesFolder,
                    DiyPackageKind.Accessory,
                    isPeerCache: true,
                    seenAccessoryIds,
                    allReports,
                    invalidReports,
                    avatars,
                    accessories,
                    props);
                ScanCategory(
                    Path.Combine(peerCacheRoot, PropsFolder),
                    PeerCacheFolderName + "/" + PropsFolder,
                    DiyPackageKind.Prop,
                    isPeerCache: true,
                    seenPropIds,
                    allReports,
                    invalidReports,
                    avatars,
                    accessories,
                    props);
            }

            return new DiyScanResult(m_DiyRootPath, allReports, invalidReports, avatars, accessories, props);
        }

        void ScanCategory(
            string categoryPath,
            string categoryFolderLabel,
            DiyPackageKind kind,
            bool isPeerCache,
            HashSet<string> seenIds,
            List<DiyPackageReport> allReports,
            List<DiyPackageReport> invalidReports,
            List<ActorDefinition> avatars,
            List<AccessoryDefinition> accessories,
            List<DiyPropDefinition> props)
        {
            if (!Directory.Exists(categoryPath))
            {
                return;
            }

            string[] packageDirs = Directory.GetDirectories(categoryPath);
            Array.Sort(packageDirs, StringComparer.Ordinal);

            for (int i = 0; i < packageDirs.Length; i++)
            {
                string packageDir = packageDirs[i];
                string dirName = Path.GetFileName(packageDir);
                if (string.IsNullOrEmpty(dirName) || dirName[0] == '.')
                {
                    continue;
                }

                DiyPackageReport report = ValidatePackageDirectory(packageDir, dirName, categoryFolderLabel, kind);
                if (report.isValid && !seenIds.Add(report.packageSlug))
                {
                    if (isPeerCache)
                    {
                        // Local authored packages shadow identical peer-cached slugs without flagging the cache copy as malformed.
                        continue;
                    }

                    report.isValid = false;
                    report.errorSummary = string.Format(m_Config.errors.errInvalidSlug, dirName, report.packageSlug);
                    report.actor = null;
                    report.accessory = null;
                    report.prop = null;
                }

                allReports.Add(report);
                if (!report.isValid)
                {
                    invalidReports.Add(report);
                    continue;
                }

                switch (kind)
                {
                    case DiyPackageKind.Avatar:
                        avatars.Add(report.actor);
                        break;
                    case DiyPackageKind.Accessory:
                        accessories.Add(report.accessory);
                        break;
                    case DiyPackageKind.Prop:
                        props.Add(report.prop);
                        break;
                }
            }
        }

        public DiyPackageReport ValidatePackageDirectory(
            string packageDir,
            DiyPackageKind expectedKind)
        {
            if (string.IsNullOrWhiteSpace(packageDir))
            {
                throw new ArgumentException("Package directory path must not be empty.", nameof(packageDir));
            }

            string fullDir = Path.GetFullPath(packageDir.Trim())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string dirName = Path.GetFileName(fullDir);
            string baseCategory = GetCategoryFolderName(expectedKind);
            string categoryLabel = IsUnderPeerCache(fullDir)
                ? PeerCacheFolderName + "/" + baseCategory
                : baseCategory;
            return ValidatePackageDirectory(fullDir, dirName, categoryLabel, expectedKind);
        }

        public DiyPackageReport ValidatePackageDirectory(
            string packageDir,
            string dirName,
            string categoryFolder,
            DiyPackageKind expectedKind)
        {
            string manifestPath = Path.Combine(packageDir, ManifestFileName);
            var report = new DiyPackageReport
            {
                kind = expectedKind,
                categoryFolder = categoryFolder,
                packageSlug = dirName,
                manifestPath = manifestPath,
                isValid = false
            };

            try
            {
                if (!File.Exists(manifestPath))
                {
                    return Fail(report, m_Config.errors.errManifestMissing);
                }

                var manifestInfo = new FileInfo(manifestPath);
                if (manifestInfo.Length <= 0 || manifestInfo.Length > m_Config.maxManifestBytes)
                {
                    return Fail(report, string.Format(m_Config.errors.errManifestEmptyOrTooLarge, m_Config.maxManifestBytes));
                }

                string rawJson = File.ReadAllText(manifestPath, Encoding.UTF8);
                string trimmedJson = rawJson.Trim();
                if (trimmedJson.Length < 2 || trimmedJson[0] != '{' || trimmedJson[trimmedJson.Length - 1] != '}')
                {
                    return Fail(report, string.Format(m_Config.errors.errManifestMalformed, "Root JSON element must be an object."));
                }

                DiyManifest manifest;
                try
                {
                    manifest = JsonUtility.FromJson<DiyManifest>(trimmedJson);
                }
                catch (ArgumentException ex)
                {
                    return Fail(report, string.Format(m_Config.errors.errManifestMalformed, ex.Message));
                }

                if (manifest == null)
                {
                    return Fail(report, string.Format(m_Config.errors.errManifestMalformed, "Deserialized manifest is null."));
                }

                string declaredId = !string.IsNullOrEmpty(manifest.id) ? manifest.id : manifest.slug;
                if (!string.IsNullOrEmpty(manifest.id) && !string.IsNullOrEmpty(manifest.slug) &&
                    !string.Equals(manifest.id, manifest.slug, StringComparison.Ordinal))
                {
                    return Fail(report, string.Format(m_Config.errors.errInvalidSlug, dirName, manifest.id + "/" + manifest.slug));
                }

                if (string.IsNullOrEmpty(declaredId) ||
                    !string.Equals(dirName, declaredId, StringComparison.Ordinal) ||
                    !SlugPattern.IsMatch(dirName))
                {
                    return Fail(report, string.Format(m_Config.errors.errInvalidSlug, dirName, declaredId ?? ""));
                }

                if (!MatchesCategoryKind(manifest.kind, expectedKind))
                {
                    return Fail(report, string.Format(m_Config.errors.errKindMismatch, manifest.kind, categoryFolder));
                }

                string displayTitle = !string.IsNullOrWhiteSpace(manifest.displayName)
                    ? manifest.displayName.Trim()
                    : (manifest.name ?? "").Trim();
                if (string.IsNullOrEmpty(displayTitle) ||
                    displayTitle.Length > MaxDisplayNameLength ||
                    ControlCharPattern.IsMatch(displayTitle))
                {
                    return Fail(report, m_Config.errors.errMissingDisplayName);
                }

                string subtitle = !string.IsNullOrWhiteSpace(manifest.subtitle)
                    ? manifest.subtitle.Trim()
                    : (manifest.description ?? "").Trim();
                if (subtitle.Length > MaxSubtitleLength)
                {
                    subtitle = subtitle.Substring(0, MaxSubtitleLength);
                }

                if (ControlCharPattern.IsMatch(subtitle))
                {
                    return Fail(report, m_Config.errors.errMissingDisplayName);
                }

                if (!IsSafeRelativeGlbFileName(manifest.glbFile))
                {
                    return Fail(report, string.Format(m_Config.errors.errInvalidGlbPath, manifest.glbFile ?? ""));
                }

                string fullPackageDir = Path.GetFullPath(packageDir);
                string resolvedGlbPath = Path.GetFullPath(Path.Combine(fullPackageDir, manifest.glbFile));
                if (!string.Equals(Path.GetDirectoryName(resolvedGlbPath), fullPackageDir, StringComparison.Ordinal))
                {
                    return Fail(report, string.Format(m_Config.errors.errInvalidGlbPath, manifest.glbFile));
                }

                report.glbAbsolutePath = resolvedGlbPath;
                if (!File.Exists(resolvedGlbPath))
                {
                    return Fail(report, string.Format(m_Config.errors.errGlbMissing, manifest.glbFile));
                }

                var glbInfo = new FileInfo(resolvedGlbPath);
                report.glbFileBytes = glbInfo.Length;
                if (glbInfo.Length <= 0 || glbInfo.Length > m_Config.maxFileBytes)
                {
                    return Fail(report, string.Format(m_Config.errors.errGlbSizeOutOfRange, glbInfo.Length, m_Config.maxFileBytes));
                }

                if (!TryValidateGlbFileHeader(resolvedGlbPath, glbInfo.Length, m_Config.errors, out string glbHeaderError))
                {
                    return Fail(report, glbHeaderError);
                }

                float heightMeters = manifest.ResolveTargetHeightMeters(trimmedJson);
                if (!float.IsFinite(heightMeters) ||
                    heightMeters < m_Config.minHeightMeters ||
                    heightMeters > m_Config.maxHeightMeters)
                {
                    return Fail(report, string.Format(
                        m_Config.errors.errHeightOutOfRange,
                        heightMeters,
                        m_Config.minHeightMeters,
                        m_Config.maxHeightMeters));
                }

                if (!float.IsFinite(manifest.yawDegrees) || manifest.yawDegrees < -360f || manifest.yawDegrees > 360f)
                {
                    return Fail(report, string.Format(m_Config.errors.errYawOutOfRange, manifest.yawDegrees));
                }

                report.yawDegrees = manifest.yawDegrees;
                report.localOnly = manifest.localOnly;
                bool isPeerCached = IsPeerCacheCategoryLabel(categoryFolder) || IsUnderPeerCache(fullPackageDir);
                string effectiveSubtitle = isPeerCached ? TagPeerCachedSubtitle(subtitle) : subtitle;

                switch (expectedKind)
                {
                    case DiyPackageKind.Avatar:
                        return PopulateAvatarReport(report, manifest, trimmedJson, dirName, displayTitle, effectiveSubtitle, resolvedGlbPath, heightMeters);
                    case DiyPackageKind.Accessory:
                        return PopulateAccessoryReport(report, manifest, dirName, displayTitle, resolvedGlbPath);
                    case DiyPackageKind.Prop:
                        return PopulatePropReport(report, manifest, dirName, displayTitle, effectiveSubtitle, resolvedGlbPath, heightMeters);
                    default:
                        throw new InvalidOperationException($"Unsupported DIY package kind {expectedKind}.");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return Fail(report, string.Format(m_Config.errors.errIoFailure, ex.Message));
            }
        }

        DiyPackageReport PopulateAvatarReport(
            DiyPackageReport report,
            DiyManifest manifest,
            string rawJson,
            string slug,
            string displayTitle,
            string subtitle,
            string resolvedGlbPath,
            float heightMeters)
        {
            string rawLocomotion = ResolveRawLocomotion(manifest, rawJson);
            if (!TryResolveAvatarLocomotion(rawLocomotion, out string canonicalLocomotion))
            {
                return Fail(report, string.Format(m_Config.errors.errInvalidLocomotion, rawLocomotion));
            }

            string normalizedHex = NormalizeHexColor(manifest.accentHex);
            if (normalizedHex == null)
            {
                return Fail(report, string.Format(m_Config.errors.errInvalidAccentHex, manifest.accentHex ?? ""));
            }

            if (!AvatarGeometry.TryValidate(File.ReadAllBytes(resolvedGlbPath), out var avatar,
                                            m_Config.maxAvatarTriangles, allowDegenerateFaces: true))
                return Fail(report, avatar.Error);
            report.importWarning = avatar.Warning;

            report.actor = new ActorDefinition
            {
                id = slug,
                legacyFigure = -1,
                displayName = displayTitle,
                subtitle = subtitle,
                resourceGlbPath = "",
                diyGlbAbsolutePath = resolvedGlbPath,
                targetHeight = heightMeters,
                locomotion = canonicalLocomotion,
                isLegacyPaperDoll = false,
                portraitResource = "",
                accentHex = normalizedHex,
                isDiy = true
            };
            report.isValid = true;
            report.errorSummary = "";
            return report;
        }

        DiyPackageReport PopulateAccessoryReport(
            DiyPackageReport report,
            DiyManifest manifest,
            string slug,
            string displayTitle,
            string resolvedGlbPath)
        {
            string rawSlot = string.IsNullOrWhiteSpace(manifest.slot) ? "HeadTop" : manifest.slot.Trim();
            if (!TryParseNamedEnum(rawSlot, out SocketSlot slotKind))
            {
                return Fail(report, string.Format(m_Config.errors.errInvalidSlot, rawSlot));
            }

            if (!float.IsFinite(manifest.scale) ||
                manifest.scale < m_Config.minAccessoryScale ||
                manifest.scale > m_Config.maxAccessoryScale)
            {
                return Fail(report, string.Format(
                    m_Config.errors.errScaleOutOfRange,
                    manifest.scale,
                    m_Config.minAccessoryScale,
                    m_Config.maxAccessoryScale));
            }

            if (!IsFiniteVector(manifest.localOffset) || !IsFiniteVector(manifest.localEuler))
            {
                return Fail(report, m_Config.errors.errVectorNotFinite);
            }

            report.accessory = new AccessoryDefinition
            {
                id = slug,
                legacyGearBit = 0,
                displayName = displayTitle,
                slot = slotKind.ToString(),
                resourceGlbPath = "",
                diyGlbAbsolutePath = resolvedGlbPath,
                proceduralKind = "",
                scale = manifest.scale,
                localOffset = manifest.localOffset,
                localEuler = manifest.localEuler,
                isDiy = true
            };
            report.isValid = true;
            report.errorSummary = "";
            return report;
        }

        static DiyPackageReport PopulatePropReport(
            DiyPackageReport report,
            DiyManifest manifest,
            string slug,
            string displayTitle,
            string subtitle,
            string resolvedGlbPath,
            float heightMeters)
        {
            report.prop = new DiyPropDefinition
            {
                id = slug,
                displayName = displayTitle,
                subtitle = subtitle,
                diyGlbAbsolutePath = resolvedGlbPath,
                resourceGlbPath = "",
                builtinShape = BuiltinPropShape.None,
                targetHeightMeters = heightMeters,
                yawDegrees = manifest.yawDegrees,
                applyVinylMaterial = manifest.applyVinylMaterial,
                isDiy = true
            };
            report.isValid = true;
            report.errorSummary = "";
            return report;
        }

        public static bool TryValidateGlbBytesHeader(
            byte[] data,
            DiyErrorTemplates templates,
            out string errorMessage)
        {
            if (data == null || data.Length < GlbHeaderLength)
            {
                errorMessage = templates != null
                    ? templates.errGlbHeaderTooShort
                    : "Binary GLB data is shorter than 12 bytes.";
                return false;
            }

            return ValidateHeaderBuffer(data, data.LongLength, templates, out errorMessage);
        }

        public static bool TryValidateGlbFileHeader(
            string filePath,
            long actualFileBytes,
            DiyErrorTemplates templates,
            out string errorMessage)
        {
            if (actualFileBytes < GlbHeaderLength)
            {
                errorMessage = templates?.errGlbHeaderTooShort ?? "GLB file is shorter than 12 bytes.";
                return false;
            }

            byte[] header = new byte[GlbHeaderLength];
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                int offset = 0;
                while (offset < GlbHeaderLength)
                {
                    int read = stream.Read(header, offset, GlbHeaderLength - offset);
                    if (read <= 0)
                    {
                        errorMessage = templates?.errGlbHeaderTooShort ?? "GLB file is shorter than 12 bytes.";
                        return false;
                    }

                    offset += read;
                }
            }

            return ValidateHeaderBuffer(header, actualFileBytes, templates, out errorMessage);
        }

        static bool ValidateHeaderBuffer(
            byte[] header,
            long actualLength,
            DiyErrorTemplates templates,
            out string errorMessage)
        {
            uint magic = ReadUInt32LittleEndian(header, 0);
            if (magic != GlbMagic)
            {
                errorMessage = templates != null
                    ? string.Format(templates.errGlbBadMagic, magic)
                    : $"Invalid GLB header magic 0x{magic:X8} (expected 0x{GlbMagic:X8}).";
                return false;
            }

            uint version = ReadUInt32LittleEndian(header, 4);
            if (version != GlbVersion2)
            {
                errorMessage = templates != null
                    ? string.Format(templates.errGlbBadVersion, version)
                    : $"Unsupported GLB version {version} (expected {GlbVersion2}).";
                return false;
            }

            uint declaredLength = ReadUInt32LittleEndian(header, 8);
            if (declaredLength < GlbHeaderLength || declaredLength != actualLength)
            {
                errorMessage = templates != null
                    ? string.Format(templates.errGlbLengthMismatch, declaredLength, actualLength)
                    : $"GLB declared byte length ({declaredLength}) does not match actual size ({actualLength}).";
                return false;
            }

            errorMessage = null;
            return true;
        }

        static uint ReadUInt32LittleEndian(byte[] buffer, int offset)
        {
            return (uint)(buffer[offset]
                | (buffer[offset + 1] << 8)
                | (buffer[offset + 2] << 16)
                | (buffer[offset + 3] << 24));
        }

        public static bool IsSafeRelativeGlbFileName(string glbFile)
        {
            if (string.IsNullOrWhiteSpace(glbFile))
            {
                return false;
            }

            if (!string.Equals(glbFile, glbFile.Trim(), StringComparison.Ordinal))
            {
                return false;
            }

            if (glbFile.Contains("..", StringComparison.Ordinal) ||
                glbFile.IndexOf('/') >= 0 ||
                glbFile.IndexOf('\\') >= 0 ||
                glbFile.IndexOf(':') >= 0 ||
                Path.IsPathRooted(glbFile))
            {
                return false;
            }

            if (glbFile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return false;
            }

            bool hasSupportedExtension =
                glbFile.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) ||
                glbFile.EndsWith(".vrm", StringComparison.OrdinalIgnoreCase);
            return glbFile.Length > 4 && hasSupportedExtension;
        }

        public static bool TryResolveAvatarLocomotion(string rawValue, out string canonicalLocomotion)
        {
            canonicalLocomotion = null;
            if (!TryResolveAvatarLocomotionKind(rawValue, out LocomotionKind resolvedKind))
            {
                return false;
            }

            canonicalLocomotion = resolvedKind.ToString();
            return true;
        }

        static bool TryResolveAvatarLocomotionKind(string rawValue, out LocomotionKind resolvedKind)
        {
            resolvedKind = default;
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return false;
            }

            string trimmed = rawValue.Trim();
            char first = trimmed[0];
            if (char.IsDigit(first) || first == '-' || first == '+' || trimmed.IndexOf(',') >= 0)
            {
                return false;
            }

            if (TryParseNamedEnum(trimmed, out resolvedKind))
            {
                return true;
            }

            string compact = NormalizeCompactAsciiToken(trimmed);
            if (compact == null)
            {
                return false;
            }

            switch (compact)
            {
                case "bipedwaddle":
                    resolvedKind = LocomotionKind.BipedWaddle;
                    return true;

                case "stylizedcat":
                case "quadrupedcat":
                    if (!TryParseNamedEnum("QuadrupedCat", out resolvedKind) &&
                        !ActorDefinition.TryParseLocomotion(trimmed, out resolvedKind))
                    {
                        resolvedKind = LocomotionKind.StylizedCat;
                    }
                    return true;

                case "humanoidstylized":
                case "vrmhumanoid":
                    if (!TryParseNamedEnum("HumanoidStylized", out resolvedKind) &&
                        !ActorDefinition.TryParseLocomotion(trimmed, out resolvedKind) &&
                        !ActorDefinition.TryParseLocomotion("HumanoidStylized", out resolvedKind))
                    {
                        resolvedKind = LocomotionKind.HumanoidPaper;
                    }
                    return true;

                case "humanoidpaper":
                    resolvedKind = LocomotionKind.HumanoidPaper;
                    return true;

                case "floatingmascot":
                    resolvedKind = LocomotionKind.FloatingMascot;
                    return true;

                default:
                    return ActorDefinition.TryParseLocomotion(trimmed, out resolvedKind);
            }
        }

        static string ResolveRawLocomotion(DiyManifest manifest, string rawJson)
        {
            if (manifest == null)
            {
                return "BipedWaddle";
            }

            bool hasExplicitLocomotionKey = !string.IsNullOrEmpty(rawJson) && ExplicitLocomotionKeyPattern.IsMatch(rawJson);
            if (!hasExplicitLocomotionKey && !string.IsNullOrWhiteSpace(manifest.locomotionProfile))
            {
                return manifest.locomotionProfile.Trim();
            }

            if (!string.IsNullOrWhiteSpace(manifest.locomotion))
            {
                return manifest.locomotion.Trim();
            }

            if (!string.IsNullOrWhiteSpace(manifest.locomotionProfile))
            {
                return manifest.locomotionProfile.Trim();
            }

            return "BipedWaddle";
        }

        static string NormalizeCompactAsciiToken(string value)
        {
            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch == '_' || ch == '-')
                {
                    continue;
                }

                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
                else
                {
                    return null;
                }
            }

            return sb.Length > 0 ? sb.ToString() : null;
        }

        static bool MatchesCategoryKind(string rawKind, DiyPackageKind expected)
        {
            if (string.IsNullOrWhiteSpace(rawKind))
            {
                return true;
            }

            string normalized = rawKind.Trim().ToLowerInvariant();
            return expected switch
            {
                DiyPackageKind.Avatar => normalized == "avatar" || normalized == "avatars" ||
                                         normalized == "naiwa" || normalized == "cat" ||
                                         normalized == "character" || normalized == "vrm" ||
                                         normalized == "humanoid",
                DiyPackageKind.Accessory => normalized == "accessory" || normalized == "accessories" ||
                                            normalized == "prop" || normalized == "gear",
                DiyPackageKind.Prop => normalized == "prop" || normalized == "props" || normalized == "ornament",
                _ => false
            };
        }

        bool IsUnderPeerCache(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                return false;
            }

            string peerRoot = Path.GetFullPath(PeerCacheRootPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string candidate = Path.GetFullPath(fullPath);
            return candidate.StartsWith(peerRoot, StringComparison.Ordinal);
        }

        static bool IsPeerCacheCategoryLabel(string categoryFolder)
        {
            if (string.IsNullOrWhiteSpace(categoryFolder))
            {
                return false;
            }

            return categoryFolder.StartsWith(PeerCacheFolderName + "/", StringComparison.Ordinal) ||
                   categoryFolder.StartsWith(PeerCacheFolderName + "\\", StringComparison.Ordinal);
        }

        static string TagPeerCachedSubtitle(string baseSubtitle)
        {
            string tag = ResolvePeerCacheTag();
            string prefix = "[" + tag + "]";
            if (string.IsNullOrWhiteSpace(baseSubtitle))
            {
                return prefix.Length <= MaxSubtitleLength ? prefix : prefix.Substring(0, MaxSubtitleLength);
            }

            if (baseSubtitle.StartsWith(prefix, StringComparison.Ordinal))
            {
                return baseSubtitle.Length <= MaxSubtitleLength ? baseSubtitle : baseSubtitle.Substring(0, MaxSubtitleLength);
            }

            string combined = prefix + " " + baseSubtitle;
            return combined.Length <= MaxSubtitleLength ? combined : combined.Substring(0, MaxSubtitleLength);
        }

        static string ResolvePeerCacheTag()
        {
            DiyPeerSyncLabels labels = DiyPeerSyncLabels.TryLoadFromResources();
            if (labels != null && !string.IsNullOrWhiteSpace(labels.peerCacheTag) && !ControlCharPattern.IsMatch(labels.peerCacheTag))
            {
                return labels.peerCacheTag.Trim();
            }

            return FallbackPeerCacheTag;
        }

        static bool TryParseNamedEnum<TEnum>(string value, out TEnum parsed) where TEnum : struct, Enum
        {
            parsed = default;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            char first = value[0];
            if (char.IsDigit(first) || first == '-' || first == '+')
            {
                return false;
            }

            return Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(typeof(TEnum), parsed);
        }

        static string NormalizeHexColor(string rawHex)
        {
            if (string.IsNullOrWhiteSpace(rawHex))
            {
                return "F6B93B";
            }

            string trimmed = rawHex.Trim();
            if (trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(1);
            }

            return HexColorPattern.IsMatch(trimmed) ? trimmed.ToUpperInvariant() : null;
        }

        static bool IsFiniteVector(Vector3 v)
        {
            return float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        }

        static DiyPackageReport Fail(DiyPackageReport report, string summary)
        {
            report.isValid = false;
            report.errorSummary = summary;
            return report;
        }

        internal static void WriteTextAtomically(string destinationPath, string content)
        {
            byte[] utf8Bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
            WriteBytesAtomically(destinationPath, utf8Bytes);
        }

        internal static void WriteBytesAtomically(string destinationPath, byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
            {
                throw new ArgumentException("Destination path must not be empty.", nameof(destinationPath));
            }

            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            string parentDir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            string tempPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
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
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }
    }
}
