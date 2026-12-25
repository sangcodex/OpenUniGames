// Module responsibility: In-game asynchronous Tencent Cloud AI3D (Hunyuan 3D) runtime client, untracked local endpoint settings, and immediate DIY package emission + validation.
// Adjacent modules: DiyManifest defines the manifest/config contracts; DiyValidator scans and validates written GLB packages; DiyWorkshopGui drives interactive generation.

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Runtime endpoint and credential settings for Tencent AI3D (Hunyuan 3D) generation gateways.
    /// Loaded strictly from environment variables overlaid by an untracked local file under the DIY root;
    /// never embeds any default URL, port, or secret in code or repository assets.
    /// </summary>
    [Serializable]
    public sealed class HunyuanEndpointSettings
    {
        public const string EnvBaseUrl = "HUNYUAN_3D_BASE_URL";
        public const string EnvSubmitPath = "HUNYUAN_3D_SUBMIT_PATH";
        public const string EnvQueryPath = "HUNYUAN_3D_QUERY_PATH";
        public const string EnvApiKey = "HUNYUAN_3D_API_KEY";
        public const string EnvPollIntervalSeconds = "HUNYUAN_3D_POLL_INTERVAL_S";
        public const string EnvTimeoutSeconds = "HUNYUAN_3D_JOB_TIMEOUT_S";
        public const string LocalFileName = "ai_endpoint.local.json";

        public const string CodeMissingBaseUrl = "MISSING_BASE_URL";
        public const string CodeInvalidBaseUrl = "INVALID_BASE_URL";
        public const string CodeMissingSubmitPath = "MISSING_SUBMIT_PATH";
        public const string CodeInvalidSubmitPath = "INVALID_SUBMIT_PATH";
        public const string CodeMissingQueryPath = "MISSING_QUERY_PATH";
        public const string CodeInvalidQueryPath = "INVALID_QUERY_PATH";
        public const string CodeMissingApiKey = "MISSING_API_KEY";
        public const string CodeInvalidApiKey = "INVALID_API_KEY";
        public const string CodeInvalidTiming = "INVALID_TIMING";

        public string baseUrl = "";
        public string submitPath = "";
        public string queryPath = "";
        public string apiKey = "";
        public float pollIntervalSeconds = 6f;
        public float timeoutSeconds = 420f;

        public static string GetLocalFilePath(string diyRootPath)
        {
            if (string.IsNullOrWhiteSpace(diyRootPath))
            {
                throw new ArgumentException("DIY root path must not be empty.", nameof(diyRootPath));
            }

            return Path.Combine(Path.GetFullPath(diyRootPath.Trim()), LocalFileName);
        }

        public static HunyuanEndpointSettings LoadFromEnvAndLocalFile(string diyRootPath)
        {
            return LoadFromEnvAndLocalFile(diyRootPath, TryLoadBundledConfig());
        }

        public static HunyuanEndpointSettings LoadFromEnvAndLocalFile(string diyRootPath, DiyConfig config)
        {
            var settings = new HunyuanEndpointSettings();
            settings.ApplyNonSecretProtocolDefaults(config?.ai, overrideTiming: true);

            ApplyEnvString(EnvBaseUrl, ref settings.baseUrl);
            ApplyEnvString(EnvSubmitPath, ref settings.submitPath);
            ApplyEnvString(EnvQueryPath, ref settings.queryPath);
            ApplyEnvString(EnvApiKey, ref settings.apiKey);
            ApplyEnvPositiveFloat(EnvPollIntervalSeconds, ref settings.pollIntervalSeconds);
            ApplyEnvPositiveFloat(EnvTimeoutSeconds, ref settings.timeoutSeconds);

            if (!string.IsNullOrWhiteSpace(diyRootPath))
            {
                string localPath = GetLocalFilePath(diyRootPath);
                if (File.Exists(localPath))
                {
                    try
                    {
                        string rawJson = File.ReadAllText(localPath, Encoding.UTF8);
                        HunyuanEndpointSettings local = JsonUtility.FromJson<HunyuanEndpointSettings>(rawJson);
                        if (local != null)
                        {
                            if (!string.IsNullOrWhiteSpace(local.baseUrl))
                            {
                                settings.baseUrl = local.baseUrl.Trim();
                            }

                            if (!string.IsNullOrWhiteSpace(local.submitPath))
                            {
                                settings.submitPath = local.submitPath.Trim();
                            }

                            if (!string.IsNullOrWhiteSpace(local.queryPath))
                            {
                                settings.queryPath = local.queryPath.Trim();
                            }

                            if (!string.IsNullOrWhiteSpace(local.apiKey))
                            {
                                settings.apiKey = local.apiKey.Trim();
                            }

                            if (float.IsFinite(local.pollIntervalSeconds) && local.pollIntervalSeconds > 0f)
                            {
                                settings.pollIntervalSeconds = local.pollIntervalSeconds;
                            }

                            if (float.IsFinite(local.timeoutSeconds) && local.timeoutSeconds > 0f)
                            {
                                settings.timeoutSeconds = local.timeoutSeconds;
                            }
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
                    {
                        Debug.LogWarning(
                            $"Failed to read local AI endpoint configuration '{localPath}': {SanitizeSecret(ex.Message, settings.apiKey)}");
                    }
                }
            }

            return settings;
        }

        public void ApplyNonSecretProtocolDefaults(DiyAiUiLabels aiConfig, bool overrideTiming = false)
        {
            if (aiConfig == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(submitPath) && !string.IsNullOrWhiteSpace(aiConfig.defaultSubmitPath))
            {
                submitPath = aiConfig.defaultSubmitPath.Trim();
            }

            if (string.IsNullOrWhiteSpace(queryPath) && !string.IsNullOrWhiteSpace(aiConfig.defaultQueryPath))
            {
                queryPath = aiConfig.defaultQueryPath.Trim();
            }

            if ((overrideTiming || !float.IsFinite(pollIntervalSeconds) || pollIntervalSeconds <= 0f) &&
                float.IsFinite(aiConfig.defaultPollIntervalSeconds) && aiConfig.defaultPollIntervalSeconds > 0f)
            {
                pollIntervalSeconds = aiConfig.defaultPollIntervalSeconds;
            }

            if ((overrideTiming || !float.IsFinite(timeoutSeconds) || timeoutSeconds <= 0f) &&
                float.IsFinite(aiConfig.defaultTimeoutSeconds) && aiConfig.defaultTimeoutSeconds > 0f)
            {
                timeoutSeconds = aiConfig.defaultTimeoutSeconds;
            }
        }

        public void SaveLocalFile(string diyRootPath)
        {
            string localPath = GetLocalFilePath(diyRootPath);
            var snapshot = new HunyuanEndpointSettings
            {
                baseUrl = (baseUrl ?? "").Trim(),
                submitPath = (submitPath ?? "").Trim(),
                queryPath = (queryPath ?? "").Trim(),
                apiKey = (apiKey ?? "").Trim(),
                pollIntervalSeconds = float.IsFinite(pollIntervalSeconds) && pollIntervalSeconds > 0f ? pollIntervalSeconds : 6f,
                timeoutSeconds = float.IsFinite(timeoutSeconds) && timeoutSeconds > 0f ? timeoutSeconds : 420f
            };

            string json = JsonUtility.ToJson(snapshot, prettyPrint: true) + Environment.NewLine;
            try
            {
                DiyValidator.WriteTextAtomically(localPath, json);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                throw new IOException(
                    $"Failed to save local AI endpoint configuration to '{localPath}': {SanitizeSecret(ex.Message, snapshot.apiKey)}");
            }
        }

        public string ValidateForRequest()
        {
            string trimmedBase = (baseUrl ?? "").Trim();
            if (string.IsNullOrEmpty(trimmedBase))
            {
                return CodeMissingBaseUrl;
            }

            if (!IsValidHttpUrl(trimmedBase))
            {
                return CodeInvalidBaseUrl;
            }

            string trimmedSubmit = (submitPath ?? "").Trim();
            if (string.IsNullOrEmpty(trimmedSubmit))
            {
                return CodeMissingSubmitPath;
            }

            if (!IsValidRelativeEndpointPath(trimmedSubmit))
            {
                return CodeInvalidSubmitPath;
            }

            string trimmedQuery = (queryPath ?? "").Trim();
            if (string.IsNullOrEmpty(trimmedQuery))
            {
                return CodeMissingQueryPath;
            }

            if (!IsValidRelativeEndpointPath(trimmedQuery))
            {
                return CodeInvalidQueryPath;
            }

            string trimmedKey = (apiKey ?? "").Trim();
            if (string.IsNullOrEmpty(trimmedKey))
            {
                return CodeMissingApiKey;
            }

            if (trimmedKey.IndexOf('\r') >= 0 || trimmedKey.IndexOf('\n') >= 0)
            {
                return CodeInvalidApiKey;
            }

            if (!float.IsFinite(pollIntervalSeconds) || pollIntervalSeconds <= 0f ||
                !float.IsFinite(timeoutSeconds) || timeoutSeconds <= 0f)
            {
                return CodeInvalidTiming;
            }

            return "";
        }

        public static string MaskKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return "";
            }

            string trimmed = key.Trim();
            if (trimmed.Length <= 4)
            {
                return "***";
            }

            if (trimmed.Length <= 7)
            {
                return trimmed.Substring(0, 1) + "***" + trimmed.Substring(trimmed.Length - 2);
            }

            return trimmed.Substring(0, 3) + "***" + trimmed.Substring(trimmed.Length - 4);
        }

        public override string ToString()
        {
            return $"HunyuanEndpointSettings(baseUrl='{(baseUrl ?? "").Trim()}', submitPath='{(submitPath ?? "").Trim()}', queryPath='{(queryPath ?? "").Trim()}', apiKey='{MaskKey(apiKey)}')";
        }

        internal static bool IsValidHttpUrl(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsWhiteSpace(value[i]) || char.IsControl(value[i]))
                {
                    return false;
                }
            }

            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri parsed))
            {
                return false;
            }

            bool schemeOk = string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
            return schemeOk && !string.IsNullOrWhiteSpace(parsed.Host);
        }

        internal static bool IsValidRelativeEndpointPath(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value[0] != '/')
            {
                return false;
            }

            if (value.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsWhiteSpace(value[i]) || char.IsControl(value[i]))
                {
                    return false;
                }
            }

            return true;
        }

        internal static string SanitizeSecret(string detail, string apiKey)
        {
            if (string.IsNullOrEmpty(detail))
            {
                return "";
            }

            string sanitized = detail;
            string trimmedKey = (apiKey ?? "").Trim();
            if (!string.IsNullOrEmpty(trimmedKey))
            {
                sanitized = sanitized.Replace(trimmedKey, "[REDACTED]");
                if (trimmedKey.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    string rawToken = trimmedKey.Substring(7).Trim();
                    if (!string.IsNullOrEmpty(rawToken))
                    {
                        sanitized = sanitized.Replace(rawToken, "[REDACTED]");
                    }
                }
            }

            return sanitized;
        }

        static void ApplyEnvString(string envName, ref string target)
        {
            string val = Environment.GetEnvironmentVariable(envName);
            if (!string.IsNullOrWhiteSpace(val))
            {
                target = val.Trim();
            }
        }

        static void ApplyEnvPositiveFloat(string envName, ref float target)
        {
            string val = Environment.GetEnvironmentVariable(envName);
            if (!string.IsNullOrWhiteSpace(val) &&
                float.TryParse(val.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) &&
                float.IsFinite(parsed) && parsed > 0f)
            {
                target = parsed;
            }
        }

        static DiyConfig TryLoadBundledConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>(DiyConfig.DefaultResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return null;
            }

            try
            {
                return DiyConfig.ParseAndValidate(asset.text);
            }
            catch (InvalidDataException ex)
            {
                Debug.LogWarning($"Skipped bundled DIY config defaults while loading endpoint settings: {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>
    /// Generation parameters submitted by the in-game DIY Workshop to <see cref="Hunyuan3DRuntimeClient"/>.
    /// </summary>
    [Serializable]
    public sealed class HunyuanGenerateRequest
    {
        public DiyPackageKind kind = DiyPackageKind.Prop;
        public string slug = "";
        public string displayName = "";
        public string prompt = "";
        public string localImagePath = "";
        public float targetHeightMeters = 0.85f;
        public string locomotion = "BipedWaddle";
        public string slot = "HeadTop";
        public string subtitle = "";
        public string accentHex = "F6B93B";
        public float accessoryScale = 1f;
    }

    /// <summary>
    /// Structured result returned by <see cref="Hunyuan3DRuntimeClient.GenerateAndPackageAsync"/>.
    /// </summary>
    public readonly struct HunyuanGenerateOutcome
    {
        public readonly bool Succeeded;
        public readonly string StatusMessage;
        public readonly string PackageDirectory;
        public readonly DiyPackageReport Report;

        public HunyuanGenerateOutcome(
            bool succeeded,
            string statusMessage,
            string packageDirectory = "",
            DiyPackageReport report = null)
        {
            Succeeded = succeeded;
            StatusMessage = statusMessage ?? "";
            PackageDirectory = packageDirectory ?? "";
            Report = report;
        }
    }

    /// <summary>
    /// Asynchronous Unity runtime client for Tencent AI3D (Hunyuan 3D) compatible gateways.
    /// Validates endpoint and request inputs, submits text/image 3D jobs via <see cref="UnityWebRequest"/>,
    /// polls until completion, downloads the resulting binary GLB 2.0 model into the local DIY folder tree,
    /// writes a standard <c>manifest.json</c>, and verifies the package immediately with <see cref="DiyValidator"/>.
    /// <example>
    /// <code>
    /// using System.Threading;
    /// using System.Threading.Tasks;
    /// using OpenCampus.DIY;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// var validator = new DiyValidator(config);
    /// HunyuanEndpointSettings settings = HunyuanEndpointSettings.LoadFromEnvAndLocalFile(validator.DiyRootPath, config);
    /// var client = new Hunyuan3DRuntimeClient(config);
    /// var request = new HunyuanGenerateRequest
    /// {
    ///     kind = DiyPackageKind.Prop,
    ///     slug = "campus_lamp_demo",
    ///     displayName = "Campus Lamp",
    ///     prompt = "Retro campus lantern post with warm paper glow",
    ///     targetHeightMeters = 1.4f
    /// };
    /// HunyuanGenerateOutcome outcome = await client.GenerateAndPackageAsync(
    ///     settings,
    ///     request,
    ///     validator,
    ///     progress => UnityEngine.Debug.Log(progress),
    ///     CancellationToken.None);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class Hunyuan3DRuntimeClient
    {
        public const int DefaultMaxReferenceImageBytes = 12 * 1024 * 1024;
        public const string CodeInvalidSlug = "INVALID_SLUG";
        public const string CodeInvalidDisplayName = "INVALID_DISPLAY_NAME";
        public const string CodeMissingPromptOrImage = "MISSING_PROMPT_OR_IMAGE";
        public const string CodeImageNotFound = "IMAGE_NOT_FOUND";
        public const string CodeImageUnsupportedFormat = "IMAGE_UNSUPPORTED_FORMAT";
        public const string CodeImageTooLarge = "IMAGE_TOO_LARGE";
        public const string CodeImageCorrupt = "IMAGE_CORRUPT";
        public const string CodeCancelled = "CANCELLED";

        const int RequestPollDelayMs = 50;
        const int SingleHttpRequestTimeoutCapSeconds = 60;
        const float MaxBackoffMultiplier = 4f;
        const string GlbFileName = "model.glb";
        const string ManifestFileName = "manifest.json";
        const int MaxDisplayNameLength = 32;
        const int MaxSubtitleLength = 80;

        static readonly Regex SlugPattern = new Regex(@"\A[a-z0-9_-]{2,32}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex HexColorPattern = new Regex(@"\A[0-9A-Fa-f]{6}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex ControlCharPattern = new Regex(@"[\p{Cc}]", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly string[] RetryableErrorTokens = { "LimitExceeded", "JobNumExceed" };

        readonly DiyConfig m_Config;
        readonly HunyuanEndpointSettings m_DefaultSettings;
        readonly DiyValidator m_DefaultValidator;

        [Serializable]
        sealed class Ai3DErrorDto
        {
            public string Code = "";
            public string Message = "";
        }

        [Serializable]
        sealed class Ai3DResultFileDto
        {
            public string Type = "";
            public string Url = "";
            public string PreviewImageUrl = "";
        }

        [Serializable]
        sealed class Ai3DBodyDto
        {
            public string JobId = "";
            public string Status = "";
            public string ErrorCode = "";
            public string ErrorMessage = "";
            public Ai3DErrorDto Error = null;
            public Ai3DResultFileDto[] ResultFile3Ds = null;
        }

        [Serializable]
        sealed class Ai3DEnvelopeDto
        {
            public Ai3DBodyDto Response = null;
            public string JobId = "";
            public string Status = "";
            public string ErrorCode = "";
            public string ErrorMessage = "";
            public Ai3DErrorDto Error = null;
            public Ai3DResultFileDto[] ResultFile3Ds = null;
        }

        sealed class ParsedAi3DResponse
        {
            public string JobId;
            public string Status;
            public string ErrorCode;
            public string ErrorMessage;
            public string EnvelopeErrorCode;
            public string EnvelopeErrorMessage;
            public Ai3DResultFileDto[] ResultFiles;
        }

        readonly struct HttpResult
        {
            public readonly bool Succeeded;
            public readonly long ResponseCode;
            public readonly string Text;
            public readonly byte[] Bytes;
            public readonly string ErrorMessage;

            public HttpResult(bool succeeded, long responseCode, string text, byte[] bytes, string errorMessage)
            {
                Succeeded = succeeded;
                ResponseCode = responseCode;
                Text = text ?? "";
                Bytes = bytes;
                ErrorMessage = errorMessage ?? "";
            }
        }

        public Hunyuan3DRuntimeClient()
            : this(null, null, null)
        {
        }

        public Hunyuan3DRuntimeClient(DiyConfig config)
            : this(config, null, null)
        {
        }

        public Hunyuan3DRuntimeClient(
            DiyConfig config,
            HunyuanEndpointSettings defaultSettings,
            DiyValidator defaultValidator)
        {
            m_Config = config;
            m_DefaultSettings = defaultSettings;
            m_DefaultValidator = defaultValidator;
        }

        public Task<HunyuanGenerateOutcome> GenerateAndPackageAsync(
            HunyuanGenerateRequest request,
            Action<string> onProgress = null,
            CancellationToken ct = default)
        {
            if (m_DefaultValidator == null)
            {
                throw new InvalidOperationException(
                    "Default validator was not configured on Hunyuan3DRuntimeClient. Call the overload taking settings and validator.");
            }

            HunyuanEndpointSettings settings = m_DefaultSettings ??
                HunyuanEndpointSettings.LoadFromEnvAndLocalFile(m_DefaultValidator.DiyRootPath, m_Config);
            return GenerateAndPackageAsync(settings, request, m_DefaultValidator, onProgress, ct);
        }

        public async Task<HunyuanGenerateOutcome> GenerateAndPackageAsync(
            HunyuanEndpointSettings settings,
            HunyuanGenerateRequest request,
            DiyValidator validator,
            Action<string> onProgress,
            CancellationToken ct)
        {
            if (validator == null)
            {
                throw new ArgumentNullException(nameof(validator));
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            DiyAiUiLabels labels = m_Config?.ai;
            if (settings == null)
            {
                return Fail(LocalizeDiagnosticCode(labels, HunyuanEndpointSettings.CodeMissingBaseUrl));
            }

            string endpointErr = settings.ValidateForRequest();
            if (!string.IsNullOrEmpty(endpointErr))
            {
                return Fail(LocalizeDiagnosticCode(labels, endpointErr));
            }

            if (!TryValidateRequestAndPreparePayload(
                    request,
                    labels,
                    out string cleanSlug,
                    out string cleanDisplayName,
                    out string cleanSubtitle,
                    out float clampedHeight,
                    out string locomotionName,
                    out string slotName,
                    out string accentHex,
                    out float accessoryScale,
                    out string submitJson,
                    out string requestError))
            {
                return Fail(requestError);
            }

            string trimmedBase = settings.baseUrl.Trim().TrimEnd('/');
            string submitUrl = trimmedBase + settings.submitPath.Trim();
            string queryUrl = trimmedBase + settings.queryPath.Trim();
            string apiKey = settings.apiKey.Trim();
            float pollInterval = settings.pollIntervalSeconds;
            float timeoutSeconds = settings.timeoutSeconds;
            var clock = Stopwatch.StartNew();

            try
            {
                ReportProgress(onProgress, labels != null && !string.IsNullOrWhiteSpace(labels.statusSubmitting)
                    ? labels.statusSubmitting
                    : "Submitting 3D generation job...");

                string jobId = await SubmitWithBackoffAsync(
                    submitUrl,
                    submitJson,
                    apiKey,
                    pollInterval,
                    timeoutSeconds,
                    clock,
                    labels,
                    onProgress,
                    ct);

                ReportProgress(onProgress, labels != null && !string.IsNullOrWhiteSpace(labels.statusSubmittedFormat)
                    ? string.Format(labels.statusSubmittedFormat, jobId)
                    : $"Job accepted (JobId: {jobId}), waiting for 3D synthesis...");

                string glbUrl = await PollForGlbUrlAsync(
                    queryUrl,
                    jobId,
                    apiKey,
                    pollInterval,
                    timeoutSeconds,
                    clock,
                    labels,
                    onProgress,
                    ct);

                ReportProgress(onProgress, labels != null && !string.IsNullOrWhiteSpace(labels.statusDownloading)
                    ? labels.statusDownloading
                    : "Downloading generated binary GLB 2.0 model...");

                int dlTimeoutSec = ComputeStepTimeoutSeconds(timeoutSeconds, clock);
                HttpResult download = await GetBytesAsync(glbUrl, dlTimeoutSec, apiKey, ct);
                if (!download.Succeeded)
                {
                    return Fail($"Failed to download generated GLB artifact: {download.ErrorMessage}");
                }

                byte[] glbBytes = download.Bytes;
                long maxBytes = m_Config != null && m_Config.maxFileBytes > 0 ? m_Config.maxFileBytes : 33554432L;
                if (glbBytes == null || glbBytes.Length < DiyValidator.GlbHeaderLength || glbBytes.LongLength > maxBytes)
                {
                    long len = glbBytes?.LongLength ?? 0L;
                    return Fail($"Downloaded GLB size ({len} bytes) is outside allowed bounds [12, {maxBytes}].");
                }

                if (!DiyValidator.TryValidateGlbBytesHeader(glbBytes, m_Config?.errors, out string glbHeaderError))
                {
                    return Fail(glbHeaderError);
                }

                ReportProgress(onProgress, labels != null && !string.IsNullOrWhiteSpace(labels.statusValidating)
                    ? labels.statusValidating
                    : "Writing DIY package and validating manifest + GLB...");

                validator.EnsureWorkspaceDirectories();
                string categoryFolder = GetCategoryFolderName(request.kind);
                string packageDir = Path.Combine(validator.DiyRootPath, categoryFolder, cleanSlug);
                Directory.CreateDirectory(packageDir);

                string glbPath = Path.Combine(packageDir, GlbFileName);
                string manifestPath = Path.Combine(packageDir, ManifestFileName);

                WriteBytesAtomically(glbPath, glbBytes);

                int maxTris = ResolveTriangleBudget(request.kind);
                string manifestJson = BuildManifestJson(
                    cleanSlug,
                    request.kind,
                    cleanDisplayName,
                    cleanSubtitle,
                    clampedHeight,
                    maxTris,
                    locomotionName,
                    slotName,
                    accessoryScale,
                    accentHex);
                DiyValidator.WriteTextAtomically(manifestPath, manifestJson);

                DiyScanResult scan = validator.ScanAll();
                DiyPackageReport matched = FindMatchingReport(scan, request.kind, cleanSlug);
                if (matched == null)
                {
                    return new HunyuanGenerateOutcome(
                        succeeded: false,
                        statusMessage: $"Generated package '{categoryFolder}/{cleanSlug}' was not discovered by DIY validator.",
                        packageDirectory: packageDir,
                        report: null);
                }

                if (!matched.isValid)
                {
                    return new HunyuanGenerateOutcome(
                        succeeded: false,
                        statusMessage: matched.errorSummary,
                        packageDirectory: packageDir,
                        report: matched);
                }

                string okMessage = labels != null && !string.IsNullOrWhiteSpace(labels.statusSucceededFormat)
                    ? string.Format(labels.statusSucceededFormat, cleanDisplayName)
                    : $"Generated and validated DIY package '{cleanDisplayName}'.";
                return new HunyuanGenerateOutcome(
                    succeeded: true,
                    statusMessage: okMessage,
                    packageDirectory: packageDir,
                    report: matched);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                string cancelledMsg = labels != null && !string.IsNullOrWhiteSpace(labels.statusCancelled)
                    ? labels.statusCancelled
                    : CodeCancelled;
                return Fail(cancelledMsg);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or InvalidDataException or InvalidOperationException or TimeoutException)
            {
                string safeMessage = HunyuanEndpointSettings.SanitizeSecret(ex.Message, apiKey);
                return Fail(safeMessage);
            }
        }

        public static string LocalizeDiagnosticCode(DiyAiUiLabels labels, string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return "";
            }

            if (labels != null)
            {
                string localized = code switch
                {
                    HunyuanEndpointSettings.CodeMissingBaseUrl => labels.errMissingBaseUrl,
                    HunyuanEndpointSettings.CodeInvalidBaseUrl => labels.errInvalidBaseUrl,
                    HunyuanEndpointSettings.CodeMissingSubmitPath => labels.errMissingSubmitPath,
                    HunyuanEndpointSettings.CodeInvalidSubmitPath => labels.errInvalidSubmitPath,
                    HunyuanEndpointSettings.CodeMissingQueryPath => labels.errMissingQueryPath,
                    HunyuanEndpointSettings.CodeInvalidQueryPath => labels.errInvalidQueryPath,
                    HunyuanEndpointSettings.CodeMissingApiKey => labels.errMissingApiKey,
                    HunyuanEndpointSettings.CodeInvalidApiKey => labels.errInvalidApiKey,
                    HunyuanEndpointSettings.CodeInvalidTiming => labels.errInvalidTiming,
                    CodeInvalidSlug => labels.errInvalidSlug,
                    CodeInvalidDisplayName => labels.errInvalidDisplayName,
                    CodeMissingPromptOrImage => labels.errMissingPromptOrImage,
                    CodeImageNotFound => labels.errImageNotFound,
                    CodeImageUnsupportedFormat => labels.errImageUnsupportedFormat,
                    CodeImageTooLarge => labels.errImageTooLarge,
                    CodeImageCorrupt => labels.errImageCorrupt,
                    CodeCancelled => labels.statusCancelled,
                    _ => null
                };

                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized;
                }
            }

            return code;
        }

        internal static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            var sb = new StringBuilder(value.Length + 16);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }

            return sb.ToString();
        }

        internal static string BuildSubmitPayloadJson(string prompt, string imageBase64, bool enablePbr = true)
        {
            var sb = new StringBuilder(128 + (prompt?.Length ?? 0) + (imageBase64?.Length ?? 0));
            sb.Append('{');
            bool hasField = false;

            if (!string.IsNullOrWhiteSpace(prompt))
            {
                sb.Append("\"Prompt\":\"");
                sb.Append(EscapeJsonString(prompt.Trim()));
                sb.Append('\"');
                hasField = true;
            }

            if (!string.IsNullOrEmpty(imageBase64))
            {
                if (hasField)
                {
                    sb.Append(',');
                }

                sb.Append("\"ImageBase64\":\"");
                sb.Append(EscapeJsonString(imageBase64));
                sb.Append('\"');
                hasField = true;
            }

            if (hasField)
            {
                sb.Append(',');
            }

            sb.Append("\"EnablePBR\":");
            sb.Append(enablePbr ? "true" : "false");
            sb.Append('}');
            return sb.ToString();
        }

        internal static string BuildQueryPayloadJson(string jobId)
        {
            return "{\"JobId\":\"" + EscapeJsonString(jobId ?? "") + "\"}";
        }

        bool TryValidateRequestAndPreparePayload(
            HunyuanGenerateRequest request,
            DiyAiUiLabels labels,
            out string cleanSlug,
            out string cleanDisplayName,
            out string cleanSubtitle,
            out float clampedHeight,
            out string locomotionName,
            out string slotName,
            out string accentHex,
            out float accessoryScale,
            out string submitJson,
            out string errorMessage)
        {
            cleanSlug = (request.slug ?? "").Trim();
            cleanDisplayName = (request.displayName ?? "").Trim();
            cleanSubtitle = "";
            clampedHeight = 0.85f;
            locomotionName = "BipedWaddle";
            slotName = "HeadTop";
            accentHex = "F6B93B";
            accessoryScale = 1f;
            submitJson = "";
            errorMessage = "";

            if (!SlugPattern.IsMatch(cleanSlug))
            {
                errorMessage = LocalizeDiagnosticCode(labels, CodeInvalidSlug);
                return false;
            }

            if (string.IsNullOrEmpty(cleanDisplayName) ||
                cleanDisplayName.Length > MaxDisplayNameLength ||
                ControlCharPattern.IsMatch(cleanDisplayName))
            {
                errorMessage = LocalizeDiagnosticCode(labels, CodeInvalidDisplayName);
                return false;
            }

            string cleanPrompt = (request.prompt ?? "").Trim();
            string cleanImagePath = (request.localImagePath ?? "").Trim();
            bool hasPrompt = !string.IsNullOrEmpty(cleanPrompt);
            bool hasImage = !string.IsNullOrEmpty(cleanImagePath);

            if (!hasPrompt && !hasImage)
            {
                errorMessage = LocalizeDiagnosticCode(labels, CodeMissingPromptOrImage);
                return false;
            }

            string imageBase64 = "";
            if (hasImage)
            {
                int maxImageBytes = labels != null && labels.maxReferenceImageBytes > 0
                    ? labels.maxReferenceImageBytes
                    : DefaultMaxReferenceImageBytes;
                if (!TryReadReferenceImageBase64(cleanImagePath, maxImageBytes, labels, out imageBase64, out errorMessage))
                {
                    return false;
                }
            }

            float minHeight = m_Config != null ? m_Config.minHeightMeters : 0.25f;
            float maxHeight = m_Config != null ? m_Config.maxHeightMeters : 2.50f;
            float requestedHeight = float.IsFinite(request.targetHeightMeters) && request.targetHeightMeters > 0f
                ? request.targetHeightMeters
                : 0.85f;
            clampedHeight = Mathf.Clamp(requestedHeight, minHeight, maxHeight);

            string rawLoco = string.IsNullOrWhiteSpace(request.locomotion) ? "BipedWaddle" : request.locomotion.Trim();
            if (!TryParseNamedEnum(rawLoco, out LocomotionKind parsedLoco))
            {
                errorMessage = $"Unsupported locomotion '{rawLoco}'.";
                return false;
            }

            locomotionName = parsedLoco.ToString();

            string rawSlot = string.IsNullOrWhiteSpace(request.slot) ? "HeadTop" : request.slot.Trim();
            if (!TryParseNamedEnum(rawSlot, out SocketSlot parsedSlot))
            {
                errorMessage = $"Unsupported accessory slot '{rawSlot}'.";
                return false;
            }

            slotName = parsedSlot.ToString();

            string rawHex = string.IsNullOrWhiteSpace(request.accentHex) ? "F6B93B" : request.accentHex.Trim().TrimStart('#');
            accentHex = HexColorPattern.IsMatch(rawHex) ? rawHex.ToUpperInvariant() : "F6B93B";

            float minScale = m_Config != null ? m_Config.minAccessoryScale : 0.10f;
            float maxScale = m_Config != null ? m_Config.maxAccessoryScale : 3.00f;
            float rawScale = float.IsFinite(request.accessoryScale) && request.accessoryScale > 0f ? request.accessoryScale : 1f;
            accessoryScale = Mathf.Clamp(rawScale, minScale, maxScale);

            string rawSubtitle = !string.IsNullOrWhiteSpace(request.subtitle)
                ? request.subtitle.Trim()
                : (labels != null && !string.IsNullOrWhiteSpace(labels.generatedSubtitle)
                    ? labels.generatedSubtitle.Trim()
                    : "AI 3D Generated");
            rawSubtitle = ControlCharPattern.Replace(rawSubtitle, " ").Trim();
            cleanSubtitle = rawSubtitle.Length > MaxSubtitleLength
                ? rawSubtitle.Substring(0, MaxSubtitleLength)
                : rawSubtitle;

            submitJson = BuildSubmitPayloadJson(cleanPrompt, imageBase64, enablePbr: true);
            return true;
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

        static bool TryReadReferenceImageBase64(
            string imagePath,
            int maxImageBytes,
            DiyAiUiLabels labels,
            out string base64,
            out string errorMessage)
        {
            base64 = "";
            errorMessage = "";

            if (!File.Exists(imagePath))
            {
                errorMessage = LocalizeDiagnosticCode(labels, CodeImageNotFound);
                return false;
            }

            string ext = Path.GetExtension(imagePath) ?? "";
            bool extOk = string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase);
            if (!extOk)
            {
                errorMessage = LocalizeDiagnosticCode(labels, CodeImageUnsupportedFormat);
                return false;
            }

            try
            {
                var info = new FileInfo(imagePath);
                if (info.Length <= 0 || info.Length > maxImageBytes)
                {
                    errorMessage = LocalizeDiagnosticCode(labels, CodeImageTooLarge);
                    return false;
                }

                byte[] bytes = File.ReadAllBytes(imagePath);
                if (!HasValidPngOrJpegSignature(bytes))
                {
                    errorMessage = LocalizeDiagnosticCode(labels, CodeImageCorrupt);
                    return false;
                }

                base64 = Convert.ToBase64String(bytes);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                errorMessage = $"Failed to read reference image: {ex.Message}";
                return false;
            }
        }

        static bool HasValidPngOrJpegSignature(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 4)
            {
                return false;
            }

            bool isPng = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            bool isJpeg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            return isPng || isJpeg;
        }

        async Task<string> SubmitWithBackoffAsync(
            string submitUrl,
            string submitJson,
            string apiKey,
            float pollInterval,
            float timeoutSeconds,
            Stopwatch clock,
            DiyAiUiLabels labels,
            Action<string> onProgress,
            CancellationToken ct)
        {
            int attempt = 0;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                int stepTimeoutSec = ComputeStepTimeoutSeconds(timeoutSeconds, clock);
                HttpResult http = await PostJsonAsync(submitUrl, submitJson, apiKey, stepTimeoutSec, ct);

                ParsedAi3DResponse parsed = TryParseResponse(http.Text, apiKey, out string parseError);
                if (!http.Succeeded)
                {
                    if (parsed != null && !string.IsNullOrEmpty(parsed.EnvelopeErrorCode))
                    {
                        if (IsRetryableErrorCode(parsed.EnvelopeErrorCode))
                        {
                            float retryDelay = ComputeBackoffDelaySeconds(attempt, pollInterval, timeoutSeconds, clock);
                            attempt++;
                            ReportProgress(onProgress, FormatRateLimitMessage(labels, parsed.EnvelopeErrorCode, retryDelay));
                            await DelaySecondsAsync(retryDelay, ct);
                            continue;
                        }

                        throw new InvalidOperationException(
                            $"Submit failed ({parsed.EnvelopeErrorCode}): {parsed.EnvelopeErrorMessage}");
                    }

                    throw new InvalidOperationException($"Submit HTTP error: {http.ErrorMessage}");
                }

                if (parsed == null)
                {
                    throw new InvalidDataException($"Submit returned malformed JSON: {parseError}");
                }

                if (!string.IsNullOrEmpty(parsed.EnvelopeErrorCode))
                {
                    if (IsRetryableErrorCode(parsed.EnvelopeErrorCode))
                    {
                        float retryDelay = ComputeBackoffDelaySeconds(attempt, pollInterval, timeoutSeconds, clock);
                        attempt++;
                        ReportProgress(onProgress, FormatRateLimitMessage(labels, parsed.EnvelopeErrorCode, retryDelay));
                        await DelaySecondsAsync(retryDelay, ct);
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"Submit failed ({parsed.EnvelopeErrorCode}): {parsed.EnvelopeErrorMessage}");
                }

                if (string.IsNullOrEmpty(parsed.JobId))
                {
                    throw new InvalidDataException("Submit response did not include JobId.");
                }

                return parsed.JobId;
            }
        }

        async Task<string> PollForGlbUrlAsync(
            string queryUrl,
            string jobId,
            string apiKey,
            float pollInterval,
            float timeoutSeconds,
            Stopwatch clock,
            DiyAiUiLabels labels,
            Action<string> onProgress,
            CancellationToken ct)
        {
            string queryJson = BuildQueryPayloadJson(jobId);
            int pollCount = 0;
            int backoffAttempt = 0;

            while (true)
            {
                ct.ThrowIfCancellationRequested();
                int stepTimeoutSec = ComputeStepTimeoutSeconds(timeoutSeconds, clock);
                HttpResult http = await PostJsonAsync(queryUrl, queryJson, apiKey, stepTimeoutSec, ct);

                ParsedAi3DResponse parsed = TryParseResponse(http.Text, apiKey, out string parseError);
                if (!http.Succeeded)
                {
                    if (parsed != null && !string.IsNullOrEmpty(parsed.EnvelopeErrorCode))
                    {
                        if (IsRetryableErrorCode(parsed.EnvelopeErrorCode))
                        {
                            float retryDelay = ComputeBackoffDelaySeconds(backoffAttempt, pollInterval, timeoutSeconds, clock);
                            backoffAttempt++;
                            ReportProgress(onProgress, FormatRateLimitMessage(labels, parsed.EnvelopeErrorCode, retryDelay));
                            await DelaySecondsAsync(retryDelay, ct);
                            continue;
                        }

                        throw new InvalidOperationException(
                            $"Query failed ({parsed.EnvelopeErrorCode}): {parsed.EnvelopeErrorMessage}");
                    }

                    throw new InvalidOperationException($"Query HTTP error: {http.ErrorMessage}");
                }

                if (parsed == null)
                {
                    throw new InvalidDataException($"Query returned malformed JSON: {parseError}");
                }

                if (!string.IsNullOrEmpty(parsed.EnvelopeErrorCode))
                {
                    if (IsRetryableErrorCode(parsed.EnvelopeErrorCode))
                    {
                        float retryDelay = ComputeBackoffDelaySeconds(backoffAttempt, pollInterval, timeoutSeconds, clock);
                        backoffAttempt++;
                        ReportProgress(onProgress, FormatRateLimitMessage(labels, parsed.EnvelopeErrorCode, retryDelay));
                        await DelaySecondsAsync(retryDelay, ct);
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"Query failed ({parsed.EnvelopeErrorCode}): {parsed.EnvelopeErrorMessage}");
                }

                backoffAttempt = 0;
                pollCount++;
                string status = (parsed.Status ?? "").Trim().ToUpperInvariant();

                if (status == "WAIT" || status == "RUN" || status == "PENDING" || status == "PROCESSING")
                {
                    float elapsed = (float)clock.Elapsed.TotalSeconds;
                    ReportProgress(onProgress, labels != null && !string.IsNullOrWhiteSpace(labels.statusPollingFormat)
                        ? string.Format(labels.statusPollingFormat, status, pollCount, elapsed)
                        : $"Generating 3D mesh (status={status}, poll #{pollCount}, {elapsed:F0}s)...");

                    float remaining = timeoutSeconds - elapsed;
                    if (remaining <= 0f)
                    {
                        throw new TimeoutException($"Generation job '{jobId}' timed out after {timeoutSeconds:F0}s (last status: {status}).");
                    }

                    await DelaySecondsAsync(Mathf.Min(pollInterval, remaining), ct);
                    continue;
                }

                if (status == "FAIL")
                {
                    string errCode = string.IsNullOrEmpty(parsed.ErrorCode) ? "FAIL" : parsed.ErrorCode;
                    string errMsg = string.IsNullOrEmpty(parsed.ErrorMessage) ? "Remote 3D worker reported job failure." : parsed.ErrorMessage;
                    throw new InvalidOperationException($"Generation job '{jobId}' failed ({errCode}): {errMsg}");
                }

                if (status != "DONE")
                {
                    throw new InvalidDataException($"Generation job '{jobId}' returned unexpected status '{status}'.");
                }

                string glbUrl = ExtractGlbUrl(parsed.ResultFiles);
                if (string.IsNullOrEmpty(glbUrl))
                {
                    throw new InvalidDataException($"Generation job '{jobId}' finished without a GLB URL in ResultFile3Ds.");
                }

                if (!HunyuanEndpointSettings.IsValidHttpUrl(glbUrl))
                {
                    throw new InvalidDataException($"Generation job '{jobId}' returned an invalid GLB download URL.");
                }

                return glbUrl;
            }
        }

        static async Task<HttpResult> PostJsonAsync(
            string url,
            string jsonBody,
            string apiKey,
            int timeoutSeconds,
            CancellationToken ct)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
            using (var webRequest = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                webRequest.uploadHandler = new UploadHandlerRaw(bodyBytes);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                webRequest.SetRequestHeader("Authorization", apiKey);
                webRequest.timeout = Mathf.Clamp(timeoutSeconds, 1, SingleHttpRequestTimeoutCapSeconds);

                return await SendWebRequestAsync(webRequest, apiKey, captureBytes: false, ct);
            }
        }

        static async Task<HttpResult> GetBytesAsync(
            string url,
            int timeoutSeconds,
            string apiKeyForSanitization,
            CancellationToken ct)
        {
            // Never forward the gateway Authorization header to third-party presigned artifact CDN URLs.
            using (var webRequest = UnityWebRequest.Get(url))
            {
                webRequest.timeout = Mathf.Clamp(timeoutSeconds, 1, SingleHttpRequestTimeoutCapSeconds);
                return await SendWebRequestAsync(webRequest, apiKeyForSanitization, captureBytes: true, ct);
            }
        }

        static async Task<HttpResult> SendWebRequestAsync(
            UnityWebRequest webRequest,
            string apiKeyForSanitization,
            bool captureBytes,
            CancellationToken ct)
        {
            UnityWebRequestAsyncOperation op = webRequest.SendWebRequest();
            while (!op.isDone)
            {
                if (ct.IsCancellationRequested)
                {
                    webRequest.Abort();
                    ct.ThrowIfCancellationRequested();
                }

                try
                {
                    await Task.Delay(RequestPollDelayMs, ct);
                }
                catch (OperationCanceledException)
                {
                    webRequest.Abort();
                    throw;
                }
            }

            long code = webRequest.responseCode;
            string bodyText = captureBytes ? "" : (webRequest.downloadHandler?.text ?? "");
            byte[] bodyBytes = captureBytes ? webRequest.downloadHandler?.data : null;

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                string rawErr = string.IsNullOrWhiteSpace(webRequest.error)
                    ? $"HTTP {code}"
                    : $"HTTP {code} ({webRequest.error})";
                string safeErr = HunyuanEndpointSettings.SanitizeSecret(rawErr, apiKeyForSanitization);
                return new HttpResult(succeeded: false, responseCode: code, text: bodyText, bytes: null, errorMessage: safeErr);
            }

            return new HttpResult(succeeded: true, responseCode: code, text: bodyText, bytes: bodyBytes, errorMessage: "");
        }

        static ParsedAi3DResponse TryParseResponse(string rawJson, string apiKey, out string parseError)
        {
            parseError = "";
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                parseError = "Response body is empty.";
                return null;
            }

            string trimmed = rawJson.Trim();
            if (trimmed.Length < 2 || trimmed[0] != '{' || trimmed[trimmed.Length - 1] != '}')
            {
                parseError = "Response root is not a JSON object.";
                return null;
            }

            Ai3DEnvelopeDto env;
            try
            {
                env = JsonUtility.FromJson<Ai3DEnvelopeDto>(trimmed);
            }
            catch (ArgumentException ex)
            {
                parseError = HunyuanEndpointSettings.SanitizeSecret(ex.Message, apiKey);
                return null;
            }

            if (env == null)
            {
                parseError = "Deserialized response object was null.";
                return null;
            }

            Ai3DBodyDto nested = env.Response;
            string jobId = PickFirstNonEmpty(nested?.JobId, env.JobId);
            string status = PickFirstNonEmpty(nested?.Status, env.Status);
            string errCode = HunyuanEndpointSettings.SanitizeSecret(PickFirstNonEmpty(nested?.ErrorCode, env.ErrorCode), apiKey);
            string errMsg = HunyuanEndpointSettings.SanitizeSecret(PickFirstNonEmpty(nested?.ErrorMessage, env.ErrorMessage), apiKey);

            string envErrCode = "";
            string envErrMsg = "";
            if (nested?.Error != null && (!string.IsNullOrWhiteSpace(nested.Error.Code) || !string.IsNullOrWhiteSpace(nested.Error.Message)))
            {
                envErrCode = HunyuanEndpointSettings.SanitizeSecret(nested.Error.Code?.Trim() ?? "API_ERROR", apiKey);
                envErrMsg = HunyuanEndpointSettings.SanitizeSecret(nested.Error.Message?.Trim() ?? "", apiKey);
            }
            else if (env.Error != null && (!string.IsNullOrWhiteSpace(env.Error.Code) || !string.IsNullOrWhiteSpace(env.Error.Message)))
            {
                envErrCode = HunyuanEndpointSettings.SanitizeSecret(env.Error.Code?.Trim() ?? "API_ERROR", apiKey);
                envErrMsg = HunyuanEndpointSettings.SanitizeSecret(env.Error.Message?.Trim() ?? "", apiKey);
            }

            Ai3DResultFileDto[] files = nested?.ResultFile3Ds != null && nested.ResultFile3Ds.Length > 0
                ? nested.ResultFile3Ds
                : env.ResultFile3Ds;

            return new ParsedAi3DResponse
            {
                JobId = jobId,
                Status = status,
                ErrorCode = errCode,
                ErrorMessage = errMsg,
                EnvelopeErrorCode = envErrCode,
                EnvelopeErrorMessage = envErrMsg,
                ResultFiles = files
            };
        }

        static string ExtractGlbUrl(Ai3DResultFileDto[] files)
        {
            if (files == null || files.Length == 0)
            {
                return "";
            }

            for (int i = 0; i < files.Length; i++)
            {
                Ai3DResultFileDto entry = files[i];
                if (entry == null)
                {
                    continue;
                }

                string fileType = (entry.Type ?? "").Trim();
                string fileUrl = (entry.Url ?? "").Trim();
                if (string.Equals(fileType, "GLB", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(fileUrl))
                {
                    return fileUrl;
                }
            }

            return "";
        }

        static bool IsRetryableErrorCode(string errorCode)
        {
            if (string.IsNullOrEmpty(errorCode))
            {
                return false;
            }

            for (int i = 0; i < RetryableErrorTokens.Length; i++)
            {
                if (errorCode.IndexOf(RetryableErrorTokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        static int ComputeStepTimeoutSeconds(float totalTimeoutSeconds, Stopwatch clock)
        {
            float remaining = totalTimeoutSeconds - (float)clock.Elapsed.TotalSeconds;
            if (remaining <= 0f)
            {
                throw new TimeoutException($"3D generation timed out after {totalTimeoutSeconds:F0}s.");
            }

            return Mathf.Clamp(Mathf.CeilToInt(remaining), 1, SingleHttpRequestTimeoutCapSeconds);
        }

        static float ComputeBackoffDelaySeconds(int attempt, float pollInterval, float totalTimeoutSeconds, Stopwatch clock)
        {
            float remaining = totalTimeoutSeconds - (float)clock.Elapsed.TotalSeconds;
            if (remaining <= 0f)
            {
                throw new TimeoutException($"3D generation timed out after {totalTimeoutSeconds:F0}s while retrying rate limit.");
            }

            float multiplier = Mathf.Min(Mathf.Pow(2f, attempt), MaxBackoffMultiplier);
            return Mathf.Min(pollInterval * multiplier, remaining);
        }

        static string FormatRateLimitMessage(DiyAiUiLabels labels, string code, float delaySeconds)
        {
            return labels != null && !string.IsNullOrWhiteSpace(labels.statusRateLimitedFormat)
                ? string.Format(labels.statusRateLimitedFormat, code, delaySeconds)
                : $"Gateway rate-limited ({code}), retrying in {delaySeconds:F0}s...";
        }

        static async Task DelaySecondsAsync(float seconds, CancellationToken ct)
        {
            int delayMs = Mathf.Max(50, Mathf.RoundToInt(seconds * 1000f));
            await Task.Delay(delayMs, ct);
        }

        static string GetCategoryFolderName(DiyPackageKind kind)
        {
            return kind switch
            {
                DiyPackageKind.Avatar => "Avatars",
                DiyPackageKind.Accessory => "Accessories",
                DiyPackageKind.Prop => "Props",
                _ => throw new InvalidOperationException($"Unsupported DIY package kind '{kind}'.")
            };
        }

        static string GetManifestKindValue(DiyPackageKind kind)
        {
            return kind switch
            {
                DiyPackageKind.Avatar => "avatar",
                DiyPackageKind.Accessory => "accessory",
                DiyPackageKind.Prop => "prop",
                _ => throw new InvalidOperationException($"Unsupported DIY package kind '{kind}'.")
            };
        }

        int ResolveTriangleBudget(DiyPackageKind kind)
        {
            if (m_Config == null)
            {
                return kind switch
                {
                    DiyPackageKind.Avatar => 65000,
                    DiyPackageKind.Accessory => 25000,
                    DiyPackageKind.Prop => 35000,
                    _ => 35000
                };
            }

            return kind switch
            {
                DiyPackageKind.Avatar => m_Config.maxAvatarTriangles,
                DiyPackageKind.Accessory => m_Config.maxAccessoryTriangles,
                DiyPackageKind.Prop => m_Config.maxPropTriangles,
                _ => m_Config.maxPropTriangles
            };
        }

        static string BuildManifestJson(
            string slug,
            DiyPackageKind kind,
            string displayName,
            string subtitle,
            float targetHeightMeters,
            int maxTriangles,
            string locomotion,
            string slot,
            float accessoryScale,
            string accentHex)
        {
            var sb = new StringBuilder(384);
            sb.AppendLine("{");
            sb.AppendLine("  \"schemaVersion\": 1,");
            sb.Append("  \"id\": \"").Append(EscapeJsonString(slug)).AppendLine("\",");
            sb.Append("  \"slug\": \"").Append(EscapeJsonString(slug)).AppendLine("\",");
            sb.Append("  \"kind\": \"").Append(GetManifestKindValue(kind)).AppendLine("\",");
            sb.Append("  \"displayName\": \"").Append(EscapeJsonString(displayName)).AppendLine("\",");
            sb.Append("  \"subtitle\": \"").Append(EscapeJsonString(subtitle)).AppendLine("\",");
            sb.Append("  \"glbFile\": \"").Append(GlbFileName).AppendLine("\",");
            sb.Append("  \"targetHeightMeters\": ").Append(targetHeightMeters.ToString("0.###", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"maxTriangles\": ").Append(maxTriangles.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"locomotion\": \"").Append(EscapeJsonString(locomotion)).AppendLine("\",");
            sb.Append("  \"slot\": \"").Append(EscapeJsonString(slot)).AppendLine("\",");
            sb.Append("  \"scale\": ").Append(accessoryScale.ToString("0.###", CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"accentHex\": \"").Append(EscapeJsonString(accentHex)).AppendLine("\",");
            sb.AppendLine("  \"yawDegrees\": 0,");
            sb.AppendLine("  \"applyVinylMaterial\": true");
            sb.AppendLine("}");
            return sb.ToString();
        }

        static DiyPackageReport FindMatchingReport(DiyScanResult scan, DiyPackageKind kind, string slug)
        {
            if (scan == null || scan.AllReports == null)
            {
                return null;
            }

            for (int i = 0; i < scan.AllReports.Count; i++)
            {
                DiyPackageReport report = scan.AllReports[i];
                if (report != null &&
                    report.kind == kind &&
                    string.Equals(report.packageSlug, slug, StringComparison.Ordinal))
                {
                    return report;
                }
            }

            return null;
        }

        static void WriteBytesAtomically(string destinationPath, byte[] bytes)
        {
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

        static string PickFirstNonEmpty(string first, string second)
        {
            if (!string.IsNullOrWhiteSpace(first))
            {
                return first.Trim();
            }

            return !string.IsNullOrWhiteSpace(second) ? second.Trim() : "";
        }

        static void ReportProgress(Action<string> onProgress, string message)
        {
            if (onProgress != null && !string.IsNullOrEmpty(message))
            {
                onProgress(message);
            }
        }

        static HunyuanGenerateOutcome Fail(string statusMessage)
        {
            return new HunyuanGenerateOutcome(succeeded: false, statusMessage: statusMessage);
        }
    }
}
