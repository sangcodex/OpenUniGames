// Module responsibility: Serializable configuration, manifest schema, prop definitions, and scan result data types for 3D DIY assets.
// Adjacent modules: DiyValidator validates folders and produces DiyScanResult; DiyGlbLoader imports binary GLBs; DiyPropPlacer and DiyWorkshopGui consume validated definitions.

using System;
using System.Collections.Generic;
using System.IO;
using OpenCampus.Embodiment;
using UnityEngine;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Classifies user-authored 3D DIY packages scanned under the local DIY root directory.
    /// </summary>
    public enum DiyPackageKind
    {
        Avatar = 0,
        Accessory = 1,
        Prop = 2
    }

    /// <summary>
    /// Identifies fallback procedural 3D vinyl meme prop geometry shipped alongside user GLB props.
    /// </summary>
    public enum BuiltinPropShape
    {
        None = 0,
        MortarboardCap = 1,
        GreenCheckSign = 2
    }

    /// <summary>
    /// Localized UI strings loaded from <c>Resources/DiyConfigZh.json</c> so C# source stays 100% English.
    /// </summary>
    [Serializable]
    public sealed class DiyUiLabels
    {
        public string workshopTitle;
        public string workshopSubtitle;
        public string hudBadgeLabel;
        public string wardrobeOpenButton;
        public string activePathPrefix;
        public string refreshButton;
        public string closeButton;
        public string tabAvatars;
        public string tabAccessories;
        public string tabProps;
        public string tabDiagnostics;
        public string equipAvatarButton;
        public string equippedAvatarBadge;
        public string equipAccessoryButton;
        public string unequipAccessoryButton;
        public string placePropButton;
        public string rotateLastPropButton;
        public string cycleLastPropScaleButton;
        public string clearLastPropButton;
        public string clearCampusPropsButton;
        public string placedCountFormat;
        public string builtinTag;
        public string diyTag;
        public string avatarMetaFormat;
        public string accessoryMetaFormat;
        public string propMetaFormat;
        public string emptyAvatarsHint;
        public string emptyAccessoriesHint;
        public string emptyPropsHint;
        public string noInvalidPackagesHint;
        public string invalidSectionTitle;
        public string commandHintTitle;
        public string commandHintLine;
        public string statusRefreshedFormat;
        public string statusAvatarEquippedFormat;
        public string statusAvatarCallbackMissing;
        public string statusAccessoryToggledFormat;
        public string statusAccessoryCallbackMissing;
        public string statusPropPlacedFormat;
        public string statusPropLimitFormat;
        public string statusPropsCleared;
        public string statusLastPropRemoved;
        public string statusNoPropsToRemove;
        public string statusLoadFailedFormat;
    }

    /// <summary>
    /// One-click preset prompt template displayed in the in-game AI 3D Generator tab.
    /// </summary>
    [Serializable]
    public sealed class DiyAiPresetPrompt
    {
        public string label;
        public string slug;
        public string displayName;
        public string kind;
        public string prompt;
        public float targetHeightMeters = 0.85f;
    }

    /// <summary>
    /// Localized labels, preset prompt chips, and non-secret protocol defaults for the in-game AI 3D Generator tab.
    /// Loaded from <c>Resources/DiyConfigZh.json</c> so C# source stays 100% English and holds zero hardcoded endpoints or keys.
    /// </summary>
    [Serializable]
    public sealed class DiyAiUiLabels
    {
        public string defaultSubmitPath;
        public string defaultQueryPath;
        public float defaultPollIntervalSeconds;
        public float defaultTimeoutSeconds;
        public int maxReferenceImageBytes;

        public string tabTitle;
        public string sectionTitle;
        public string sectionSubtitle;
        public string kindLabel;
        public string kindAvatar;
        public string kindAccessory;
        public string kindProp;
        public string presetsLabel;
        public string slugLabel;
        public string displayNameLabel;
        public string promptLabel;
        public string imagePathLabel;
        public string baseUrlLabel;
        public string apiKeyLabel;
        public string apiKeyUnsetHint;
        public string pasteButton;
        public string pasteKeyButton;
        public string clearFieldButton;
        public string saveEndpointButton;
        public string generateButton;
        public string generatingButton;
        public string cancelButton;
        public string activeInputHint;
        public string placeholderPrompt;
        public string placeholderImagePath;
        public string placeholderBaseUrl;
        public string placeholderSlug;
        public string placeholderDisplayName;
        public string generatedSubtitle;
        public string commandHintTitle;
        public string commandHintLine;

        public string statusIdle;
        public string statusPastedFormat;
        public string statusClipboardEmpty;
        public string statusEndpointSaved;
        public string statusEndpointSaveFailedFormat;
        public string statusPresetAppliedFormat;
        public string statusSubmitting;
        public string statusSubmittedFormat;
        public string statusPollingFormat;
        public string statusRateLimitedFormat;
        public string statusDownloading;
        public string statusValidating;
        public string statusSucceededFormat;
        public string statusSucceededAndAppliedFormat;
        public string statusCancelled;
        public string statusFailedFormat;

        public string errMissingBaseUrl;
        public string errInvalidBaseUrl;
        public string errMissingSubmitPath;
        public string errInvalidSubmitPath;
        public string errMissingQueryPath;
        public string errInvalidQueryPath;
        public string errMissingApiKey;
        public string errInvalidApiKey;
        public string errInvalidTiming;
        public string errInvalidSlug;
        public string errInvalidDisplayName;
        public string errMissingPromptOrImage;
        public string errImageNotFound;
        public string errImageUnsupportedFormat;
        public string errImageTooLarge;
        public string errImageCorrupt;
        public string errConsentRequired;
        public string errPackageExists;
        public string reviewTitle;
        public string reviewPrivacy;
        public string reviewGateway;
        public string reviewImage;
        public string reviewNoImage;
        public string reviewNoPrompt;
        public string reviewConfirm;
        public string reviewBack;
        public string reviewCost;
        public string statusReview;

        public DiyAiPresetPrompt[] presetPrompts;
    }

    /// <summary>
    /// Localized diagnostic format templates for <see cref="DiyValidator"/> loaded from <c>Resources/DiyConfigZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class DiyErrorTemplates
    {
        public string errManifestMissing;
        public string errManifestEmptyOrTooLarge;
        public string errManifestMalformed;
        public string errInvalidSlug;
        public string errMissingDisplayName;
        public string errKindMismatch;
        public string errInvalidGlbPath;
        public string errGlbMissing;
        public string errGlbSizeOutOfRange;
        public string errGlbHeaderTooShort;
        public string errGlbBadMagic;
        public string errGlbBadVersion;
        public string errGlbLengthMismatch;
        public string errHeightOutOfRange;
        public string errYawOutOfRange;
        public string errScaleOutOfRange;
        public string errVectorNotFinite;
        public string errInvalidLocomotion;
        public string errInvalidSlot;
        public string errInvalidAccentHex;
        public string errIoFailure;
    }

    /// <summary>
    /// Configuration entry for a built-in campus meme prop defined in <c>Resources/DiyConfigZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class DiyBuiltinPropEntry
    {
        public string id;
        public string displayName;
        public string subtitle;
        public string builtinShape;
        public string resourceGlbPath;
        public float targetHeightMeters = 0.8f;
    }

    /// <summary>
    /// Boundary configuration for the 3D DIY system loaded from <c>Resources/DiyConfigZh.json</c>.
    /// Owns file-size, triangle, height, and placement limits plus localized UI and error templates.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// int limit = config.maxPlacedPropsPerCampus;
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class DiyConfig
    {
        public const string DefaultResourcePath = "DiyConfigZh";

        public int schemaVersion = 1;
        public string diyDirectoryName = "DIY";
        public long maxFileBytes;
        public int maxManifestBytes;
        public int maxAvatarTriangles;
        public int maxAccessoryTriangles;
        public int maxPropTriangles;
        public float minHeightMeters;
        public float maxHeightMeters;
        public float minAccessoryScale;
        public float maxAccessoryScale;
        public int maxPlacedPropsPerCampus;
        public float propPlaceDistanceMeters;
        public DiyUiLabels ui;
        public DiyAiUiLabels ai;
        public DiyErrorTemplates errors;
        public DiyBuiltinPropEntry[] builtinProps;
        public string[] readmeLines;

        public static DiyConfig LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Resource path must not be empty.", nameof(resourcePath));
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty DIY configuration resource '{resourcePath}'.");
            }

            return ParseAndValidate(asset.text);
        }

        public static DiyConfig ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("DIY configuration JSON is empty.");
            }

            DiyConfig cfg = JsonUtility.FromJson<DiyConfig>(json);
            if (cfg == null)
            {
                throw new InvalidDataException("Failed to deserialize DIY configuration JSON.");
            }

            cfg.Validate();
            return cfg;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported DIY config schemaVersion {schemaVersion}.");
            }

            if (string.IsNullOrWhiteSpace(diyDirectoryName))
            {
                throw new InvalidDataException("DIY directory name must not be empty.");
            }

            if (maxFileBytes < 1024 || maxManifestBytes < 256)
            {
                throw new InvalidDataException("DIY byte limits must be positive.");
            }

            if (maxAvatarTriangles <= 0 || maxAccessoryTriangles <= 0 || maxPropTriangles <= 0)
            {
                throw new InvalidDataException("DIY triangle limits must be positive.");
            }

            if (!float.IsFinite(minHeightMeters) || !float.IsFinite(maxHeightMeters) ||
                minHeightMeters <= 0f || maxHeightMeters < minHeightMeters)
            {
                throw new InvalidDataException("DIY height bounds are invalid.");
            }

            if (!float.IsFinite(minAccessoryScale) || !float.IsFinite(maxAccessoryScale) ||
                minAccessoryScale <= 0f || maxAccessoryScale < minAccessoryScale)
            {
                throw new InvalidDataException("DIY accessory scale bounds are invalid.");
            }

            if (maxPlacedPropsPerCampus <= 0 || !float.IsFinite(propPlaceDistanceMeters) || propPlaceDistanceMeters <= 0f)
            {
                throw new InvalidDataException("DIY campus prop placement limits are invalid.");
            }

            if (ui == null || string.IsNullOrWhiteSpace(ui.workshopTitle) || string.IsNullOrWhiteSpace(ui.refreshButton))
            {
                throw new InvalidDataException("DIY UI label table is incomplete.");
            }

            if (errors == null || string.IsNullOrWhiteSpace(errors.errManifestMissing) ||
                string.IsNullOrWhiteSpace(errors.errGlbBadMagic))
            {
                throw new InvalidDataException("DIY error template table is incomplete.");
            }
        }
    }

    /// <summary>
    /// On-disk <c>manifest.json</c> contract for user DIY packages in <c>Avatars/</c>, <c>Accessories/</c>, and <c>Props/</c>.
    /// Compatible with packages generated by <c>Atelier/mesh3d/diy_pack.py</c> as well as hand-written manifests.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    /// using UnityEngine;
    ///
    /// DiyManifest manifest = JsonUtility.FromJson&lt;DiyManifest&gt;(
    ///     "{\"slug\":\"mortarboard_hat\",\"displayName\":\"Mortarboard Hat\",\"glbFile\":\"model.glb\",\"targetHeightMeters\":0.35}");
    /// string file = manifest.glbFile;
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class DiyManifest
    {
        public int schemaVersion = 1;
        public string id;
        public string slug;
        public string kind;
        public string displayName;
        public string name;
        public string subtitle;
        public string description;
        public string glbFile;
        public float targetHeightMeters = 0.85f;
        public float targetHeight = float.NaN;
        public int maxTriangles;
        public string locomotion = "BipedWaddle";
        public string locomotionProfile;
        public string accentHex = "F6B93B";
        public string slot = "HeadTop";
        public float scale = 1f;
        public Vector3 localOffset;
        public Vector3 localEuler;
        public float yawDegrees;
        public bool applyVinylMaterial = true;
        public bool localOnly;

        public float ResolveTargetHeightMeters(string rawJson)
        {
            if (!string.IsNullOrEmpty(rawJson) &&
                !rawJson.Contains("\"targetHeightMeters\"", StringComparison.Ordinal) &&
                rawJson.Contains("\"targetHeight\"", StringComparison.Ordinal) &&
                !float.IsNaN(targetHeight))
            {
                return targetHeight;
            }

            return targetHeightMeters;
        }
    }

    /// <summary>
    /// Validated definition for a placeable 3D prop (either a built-in campus meme prop or a local DIY GLB prop).
    /// </summary>
    [Serializable]
    public sealed class DiyPropDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public string diyGlbAbsolutePath;
        public string resourceGlbPath;
        public BuiltinPropShape builtinShape;
        public float targetHeightMeters = 0.85f;
        public float yawDegrees;
        public bool applyVinylMaterial = true;
        public bool isDiy;
    }

    /// <summary>
    /// Per-package validation outcome emitted by <see cref="DiyValidator"/>. Invalid packages populate <see cref="errorSummary"/>.
    /// </summary>
    [Serializable]
    public sealed class DiyPackageReport
    {
        public bool localOnly;
        public string importWarning;
        public DiyPackageKind kind;
        public string categoryFolder;
        public string packageSlug;
        public string manifestPath;
        public string glbAbsolutePath;
        public long glbFileBytes;
        public float yawDegrees;
        public bool isValid;
        public string errorSummary;
        public ActorDefinition actor;
        public AccessoryDefinition accessory;
        public DiyPropDefinition prop;
    }

    /// <summary>
    /// Immutable snapshot of a full DIY directory scan, pre-sorted and partitioned for render-only UI consumption.
    /// </summary>
    public sealed class DiyScanResult
    {
        public string DiyRootPath { get; }
        public IReadOnlyList<DiyPackageReport> AllReports { get; }
        public IReadOnlyList<DiyPackageReport> InvalidReports { get; }
        public IReadOnlyList<DiyPackageReport> DiagnosticReports { get; }
        public IReadOnlyList<ActorDefinition> Avatars { get; }
        public IReadOnlyList<AccessoryDefinition> Accessories { get; }
        public IReadOnlyList<DiyPropDefinition> Props { get; }
        public int ValidCount => Avatars.Count + Accessories.Count + Props.Count;

        public DiyScanResult(
            string diyRootPath,
            IReadOnlyList<DiyPackageReport> allReports,
            IReadOnlyList<DiyPackageReport> invalidReports,
            IReadOnlyList<ActorDefinition> avatars,
            IReadOnlyList<AccessoryDefinition> accessories,
            IReadOnlyList<DiyPropDefinition> props)
        {
            DiyRootPath = diyRootPath ?? throw new ArgumentNullException(nameof(diyRootPath));
            AllReports = allReports ?? throw new ArgumentNullException(nameof(allReports));
            InvalidReports = invalidReports ?? throw new ArgumentNullException(nameof(invalidReports));
            var diagnostics = new List<DiyPackageReport>(invalidReports);
            foreach (var report in allReports)
                if (report.isValid && !string.IsNullOrWhiteSpace(report.importWarning))
                    diagnostics.Add(report);
            DiagnosticReports = diagnostics;
            Avatars = avatars ?? throw new ArgumentNullException(nameof(avatars));
            Accessories = accessories ?? throw new ArgumentNullException(nameof(accessories));
            Props = props ?? throw new ArgumentNullException(nameof(props));
        }
    }
}
