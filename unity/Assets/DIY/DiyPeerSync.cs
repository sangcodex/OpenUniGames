// Module responsibility: LAN-only peer-to-peer 3D DIY package synchronization over length-prefixed TCP with SHA-256 verification and sandbox validation.
// Adjacent modules: DiyValidator enforces manifest + binary GLB/VRM header contracts and scans PeerCache/; DiyManifest defines DiyConfig and package metadata; Resources/DiyPeerSyncZh.json stores localized strings.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Localized UI copy, diagnostic message templates, and non-secret framing defaults for LAN peer DIY sync.
    /// Loaded from <c>Resources/DiyPeerSyncZh.json</c> so C# source stays 100% English with zero hardcoded endpoints or ports.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    ///
    /// DiyPeerSyncLabels labels = DiyPeerSyncLabels.LoadFromResources();
    /// string tag = labels.peerCacheTag;
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class DiyPeerSyncLabels
    {
        public const string DefaultResourcePath = "DiyPeerSyncZh";

        public int schemaVersion = 1;
        public int defaultConnectTimeoutMs = 5000;
        public int defaultIoTimeoutMs = 15000;
        public int maxHeaderBytes = 16384;

        public string panelTitle;
        public string panelSubtitle;
        public string toggleSyncLabel;
        public string clearCacheButton;
        public string peerCacheTag;

        public string statusHostingFormat;
        public string statusDisabled;
        public string statusTransferringFormat;
        public string statusInstalledFormat;
        public string statusCacheClearedFormat;

        public string errPeerSyncDisabled;
        public string errNonLanEndpointFormat;
        public string errInvalidSlugFormat;
        public string errInvalidExpectedHash;
        public string errSizeLimitExceededFormat;
        public string errSha256MismatchFormat;
        public string errInvalidGlbHeaderFormat;
        public string errSandboxValidationFailedFormat;
        public string errRemoteRejectedFormat;
        public string errPackageNotFoundFormat;
        public string errProtocolMalformedFormat;
        public string errNetworkFailureFormat;
        public string errTransferCancelled;
        public string errTransferTimedOutFormat;

        static string s_CachedResourcePath;
        static DiyPeerSyncLabels s_CachedLabels;

        public static DiyPeerSyncLabels LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Resource path must not be empty.", nameof(resourcePath));
            }

            string trimmed = resourcePath.Trim();
            if (s_CachedLabels != null && string.Equals(s_CachedResourcePath, trimmed, StringComparison.Ordinal))
            {
                return s_CachedLabels;
            }

            TextAsset asset = Resources.Load<TextAsset>(trimmed);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty DIY peer sync labels resource '{trimmed}'.");
            }

            DiyPeerSyncLabels parsed = ParseAndValidate(asset.text);
            s_CachedResourcePath = trimmed;
            s_CachedLabels = parsed;
            return parsed;
        }

        public static DiyPeerSyncLabels TryLoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            string trimmed = resourcePath.Trim();
            if (s_CachedLabels != null && string.Equals(s_CachedResourcePath, trimmed, StringComparison.Ordinal))
            {
                return s_CachedLabels;
            }

            TextAsset asset = Resources.Load<TextAsset>(trimmed);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return null;
            }

            try
            {
                DiyPeerSyncLabels parsed = ParseAndValidate(asset.text);
                s_CachedResourcePath = trimmed;
                s_CachedLabels = parsed;
                return parsed;
            }
            catch (InvalidDataException ex)
            {
                Debug.LogWarning($"Skipped invalid DIY peer sync labels resource '{trimmed}': {ex.Message}");
                return null;
            }
        }

        public static DiyPeerSyncLabels ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("DIY peer sync labels JSON is empty.");
            }

            DiyPeerSyncLabels labels = JsonUtility.FromJson<DiyPeerSyncLabels>(json);
            if (labels == null)
            {
                throw new InvalidDataException("Failed to deserialize DIY peer sync labels JSON.");
            }

            labels.Validate();
            return labels;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported DIY peer sync schemaVersion {schemaVersion}.");
            }

            if (defaultConnectTimeoutMs <= 0 || defaultIoTimeoutMs <= 0)
            {
                throw new InvalidDataException("DIY peer sync timeouts must be positive.");
            }

            if (maxHeaderBytes < 512 || maxHeaderBytes > 1024 * 1024)
            {
                throw new InvalidDataException("DIY peer sync maxHeaderBytes is outside allowed bounds.");
            }

            if (string.IsNullOrWhiteSpace(panelTitle) ||
                string.IsNullOrWhiteSpace(peerCacheTag) ||
                string.IsNullOrWhiteSpace(errPeerSyncDisabled) ||
                string.IsNullOrWhiteSpace(errSha256MismatchFormat))
            {
                throw new InvalidDataException("DIY peer sync label table is incomplete.");
            }
        }
    }

    /// <summary>
    /// Metadata descriptor advertised by a LAN host for a validated local DIY package prior to binary transfer.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    ///
    /// var offer = new DiyPeerOffer
    /// {
    ///     slug = "campus_cat",
    ///     kind = DiyPackageKind.Avatar,
    ///     displayName = "Campus Cat",
    ///     manifestBytesLength = 240,
    ///     glbBytesLength = 4096,
    ///     sha256Hex = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef"
    /// };
    /// int total = offer.TotalBytesLength;
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class DiyPeerOffer
    {
        public string slug = "";
        public DiyPackageKind kind;
        public string displayName = "";
        public int manifestBytesLength;
        public int glbBytesLength;
        public string sha256Hex = "";

        public int TotalBytesLength => manifestBytesLength + glbBytesLength;
    }

    /// <summary>
    /// Structured outcome returned by <see cref="DiyPeerSyncService.RequestAndInstallPackageAsync"/>.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    ///
    /// DiyPeerTransferResult rejected = DiyPeerTransferResult.Failure(
    ///     DiyPeerSyncService.ErrorPeerSyncDisabled,
    ///     "Peer sync is disabled.");
    /// bool ok = rejected.Succeeded;
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyPeerTransferResult
    {
        public bool Succeeded { get; }
        public string ErrorCode { get; }
        public string Message { get; }
        public DiyPackageReport ValidatedReport { get; }

        public DiyPeerTransferResult(
            bool succeeded,
            string errorCode,
            string message,
            DiyPackageReport validatedReport = null)
        {
            Succeeded = succeeded;
            ErrorCode = errorCode ?? "";
            Message = message ?? "";
            ValidatedReport = validatedReport;
        }

        public static DiyPeerTransferResult Success(string message, DiyPackageReport validatedReport)
        {
            if (validatedReport == null)
            {
                throw new ArgumentNullException(nameof(validatedReport));
            }

            return new DiyPeerTransferResult(
                succeeded: true,
                errorCode: "",
                message: message,
                validatedReport: validatedReport);
        }

        public static DiyPeerTransferResult Failure(
            string errorCode,
            string message,
            DiyPackageReport validatedReport = null)
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                throw new ArgumentException("Failure error code must not be empty.", nameof(errorCode));
            }

            return new DiyPeerTransferResult(
                succeeded: false,
                errorCode: errorCode,
                message: message,
                validatedReport: validatedReport);
        }
    }

    /// <summary>
    /// Wire-level JSON request header framed with a 4-byte little-endian byte-count prefix over a LAN TCP stream.
    /// </summary>
    [Serializable]
    public sealed class DiyPeerWireRequestHeader
    {
        public int protocolVersion = DiyPeerSyncService.ProtocolVersion;
        public string kind = "";
        public string slug = "";
        public int maxTransferBytes;
    }

    /// <summary>
    /// Wire-level JSON response header framed with a 4-byte little-endian byte-count prefix, followed on <c>ok == true</c>
    /// by raw UTF-8 <c>manifest.json</c> bytes and raw binary GLB/VRM bytes.
    /// </summary>
    [Serializable]
    public sealed class DiyPeerWireResponseHeader
    {
        public int protocolVersion = DiyPeerSyncService.ProtocolVersion;
        public bool ok;
        public string errorCode = "";
        public string errorMessage = "";
        public string slug = "";
        public string kind = "";
        public string displayName = "";
        public int manifestBytesLength;
        public int glbBytesLength;
        public string sha256Hex = "";
    }

    /// <summary>
    /// LAN-only peer-to-peer DIY 3D asset synchronization service over length-prefixed asynchronous TCP.
    /// Enforces RFC1918 / loopback / IPv6 link-local IP filtering, transfer byte caps, pre-disk SHA-256 verification,
    /// binary glTF 2.0 header verification, and sandboxed <see cref="DiyValidator"/> validation inside <c>PeerCache/</c>.
    /// <example>
    /// <code>
    /// using System.Net;
    /// using System.Threading;
    /// using System.Threading.Tasks;
    /// using OpenCampus.DIY;
    ///
    /// public static class DiyPeerSyncExample
    /// {
    ///     public static async Task&lt;DiyPeerTransferResult&gt; SyncOverLoopbackAsync(
    ///         DiyConfig config,
    ///         string hostRoot,
    ///         string clientRoot,
    ///         string slug)
    ///     {
    ///         var hostValidator = new DiyValidator(config, hostRoot);
    ///         var clientValidator = new DiyValidator(config, clientRoot);
    ///         using var host = new DiyPeerSyncService(hostValidator, config);
    ///         using var client = new DiyPeerSyncService(clientValidator, config);
    ///
    ///         host.TryBuildOffer(DiyPackageKind.Avatar, slug, out DiyPeerOffer offer, out _, out _);
    ///         host.StartHostServer(IPAddress.Loopback, port: 0);
    ///         var endpoint = new IPEndPoint(IPAddress.Loopback, host.ListeningPort);
    ///         return await client.RequestAndInstallPackageAsync(
    ///             endpoint,
    ///             DiyPackageKind.Avatar,
    ///             slug,
    ///             offer.sha256Hex,
    ///             CancellationToken.None);
    ///     }
    /// }
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyPeerSyncService : IDisposable
    {
        public const int ProtocolVersion = 1;
        public const int DefaultMaxTransferBytes = 8 * 1024 * 1024;

        public const string ErrorPeerSyncDisabled = "PEER_SYNC_DISABLED";
        public const string ErrorNonLanEndpointRejected = "NON_LAN_ENDPOINT_REJECTED";
        public const string ErrorInvalidSlug = "INVALID_SLUG";
        public const string ErrorSizeLimitExceeded = "SIZE_LIMIT_EXCEEDED";
        public const string ErrorSha256Mismatch = "SHA256_MISMATCH";
        public const string ErrorInvalidGlbHeader = "INVALID_GLB_HEADER";
        public const string ErrorSandboxValidationFailed = "SANDBOX_VALIDATION_FAILED";
        public const string ErrorPackageNotFound = "PACKAGE_NOT_FOUND";
        public const string ErrorProtocolError = "PROTOCOL_ERROR";
        public const string ErrorNetworkError = "NETWORK_ERROR";
        public const string ErrorTransferTimeout = "TRANSFER_TIMEOUT";
        public const string ErrorTransferCancelled = "TRANSFER_CANCELLED";

        const string ManifestFileName = "manifest.json";
        const string DefaultModelFileName = "model.glb";
        const int FallbackConnectTimeoutMs = 5000;
        const int FallbackIoTimeoutMs = 15000;
        const int FallbackMaxHeaderBytes = 16384;

        static readonly Regex SlugPattern = new Regex(@"\A[a-z0-9_-]{2,32}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly Regex Sha256HexPattern = new Regex(@"\A[0-9a-f]{64}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        static readonly char[] LowerHexAlphabet = "0123456789abcdef".ToCharArray();

        sealed class HostedPackageRecord
        {
            public DiyPeerOffer Offer;
            public string ManifestPath;
            public byte[] ManifestBytes;
            public byte[] GlbBytes;
        }

        readonly DiyValidator m_Validator;
        readonly DiyConfig m_Config;
        readonly DiyPeerSyncLabels m_Labels;
        readonly int m_MaxTransferBytes;
        readonly int m_MaxHeaderBytes;
        readonly object m_ServerGate = new object();
        readonly object m_RegistryGate = new object();
        readonly Dictionary<string, HostedPackageRecord> m_RegisteredPackages =
            new Dictionary<string, HostedPackageRecord>(StringComparer.Ordinal);
        readonly HashSet<string> m_ExplicitlyUnregisteredKeys =
            new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<TcpClient> m_ActiveConnections = new HashSet<TcpClient>();
        readonly SemaphoreSlim m_InstallLock = new SemaphoreSlim(1, 1);

        volatile bool m_Enabled;
        volatile bool m_Disposed;
        int m_ConnectTimeoutMs;
        int m_IoTimeoutMs;
        TcpListener m_Listener;
        CancellationTokenSource m_ServerCts;
        Task m_AcceptLoopTask;
        int m_ListeningPort;

        public bool Enabled
        {
            get => m_Enabled;
            set => m_Enabled = value;
        }

        public int MaxTransferBytes => m_MaxTransferBytes;
        public DiyPeerSyncLabels Labels => m_Labels;
        public bool IsHosting
        {
            get
            {
                lock (m_ServerGate)
                {
                    return m_Listener != null;
                }
            }
        }

        public int ListeningPort
        {
            get
            {
                lock (m_ServerGate)
                {
                    return m_Listener != null ? m_ListeningPort : 0;
                }
            }
        }

        public int ConnectTimeoutMs
        {
            get => Volatile.Read(ref m_ConnectTimeoutMs);
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Connect timeout must be positive.");
                }

                Volatile.Write(ref m_ConnectTimeoutMs, value);
            }
        }

        public int IoTimeoutMs
        {
            get => Volatile.Read(ref m_IoTimeoutMs);
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "I/O timeout must be positive.");
                }

                Volatile.Write(ref m_IoTimeoutMs, value);
            }
        }

        public DiyPeerSyncService(
            DiyValidator validator,
            DiyConfig config,
            bool enabledByDefault = true,
            int maxTransferBytes = DefaultMaxTransferBytes)
        {
            m_Validator = validator ?? throw new ArgumentNullException(nameof(validator));
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            m_Config.Validate();

            if (maxTransferBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTransferBytes), "Maximum transfer byte limit must be positive.");
            }

            m_Enabled = enabledByDefault;
            m_MaxTransferBytes = maxTransferBytes;
            m_Labels = DiyPeerSyncLabels.TryLoadFromResources();
            m_ConnectTimeoutMs = m_Labels != null && m_Labels.defaultConnectTimeoutMs > 0
                ? m_Labels.defaultConnectTimeoutMs
                : FallbackConnectTimeoutMs;
            m_IoTimeoutMs = m_Labels != null && m_Labels.defaultIoTimeoutMs > 0
                ? m_Labels.defaultIoTimeoutMs
                : FallbackIoTimeoutMs;
            m_MaxHeaderBytes = m_Labels != null && m_Labels.maxHeaderBytes >= 512
                ? m_Labels.maxHeaderBytes
                : FallbackMaxHeaderBytes;
        }

        /// <summary>
        /// Enforces strict fail-closed LAN/loopback address verification matching loopback (<c>127.0.0.0/8</c>, <c>::1</c>),
        /// RFC1918 private IPv4 (<c>10.0.0.0/8</c>, <c>172.16.0.0/12</c>, <c>192.168.0.0/16</c>),
        /// IPv4 link-local (<c>169.254.0.0/16</c>), and IPv6 link-local (<c>fe80::/10</c>).
        /// </summary>
        public static bool IsAllowedLanAddress(IPAddress ip)
        {
            if (ip == null)
            {
                return false;
            }

            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            if (IPAddress.IsLoopback(ip))
            {
                return true;
            }

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] b = ip.GetAddressBytes();
                if (b.Length != 4)
                {
                    return false;
                }

                if (b[0] == 127 || b[0] == 10)
                {
                    return true;
                }

                if (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                {
                    return true;
                }

                if (b[0] == 192 && b[1] == 168)
                {
                    return true;
                }

                if (b[0] == 169 && b[1] == 254)
                {
                    return true;
                }

                return false;
            }

            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                byte[] b = ip.GetAddressBytes();
                if (b.Length != 16)
                {
                    return false;
                }

                return b[0] == 0xFE && (b[1] & 0xC0) == 0x80;
            }

            return false;
        }

        /// <summary>
        /// Computes the lowercase 64-character hexadecimal SHA-256 digest over UTF-8 <c>manifest.json</c> bytes
        /// followed by binary GLB/VRM bytes.
        /// </summary>
        public static string ComputePackageSha256(byte[] manifestUtf8, byte[] glbBytes)
        {
            if (manifestUtf8 == null)
            {
                throw new ArgumentNullException(nameof(manifestUtf8));
            }

            if (glbBytes == null)
            {
                throw new ArgumentNullException(nameof(glbBytes));
            }

            using (SHA256 sha256 = SHA256.Create())
            {
                if (manifestUtf8.Length > 0)
                {
                    sha256.TransformBlock(manifestUtf8, 0, manifestUtf8.Length, outputBuffer: null, outputOffset: 0);
                }

                sha256.TransformFinalBlock(glbBytes, 0, glbBytes.Length);
                return EncodeLowerHex(sha256.Hash);
            }
        }

        /// <summary>
        /// Reads and validates a local DIY package, returning its <see cref="DiyPeerOffer"/> descriptor and raw bytes,
        /// and registers the package for LAN serving.
        /// </summary>
        public bool TryBuildOffer(
            DiyPackageKind kind,
            string slug,
            out DiyPeerOffer offer,
            out byte[] manifestBytes,
            out byte[] glbBytes)
        {
            ThrowIfDisposed();

            offer = null;
            manifestBytes = null;
            glbBytes = null;

            string trimmedSlug = (slug ?? "").Trim();
            if (!SlugPattern.IsMatch(trimmedSlug))
            {
                return false;
            }

            string categoryFolder = DiyValidator.GetCategoryFolderName(kind);
            string localPackageDir = Path.Combine(m_Validator.DiyRootPath, categoryFolder, trimmedSlug);
            string packageDir = localPackageDir;
            string categoryLabel = categoryFolder;

            if (!Directory.Exists(packageDir) && m_Validator.IncludePeerCache)
            {
                string cachedPackageDir = Path.Combine(m_Validator.PeerCacheRootPath, categoryFolder, trimmedSlug);
                if (Directory.Exists(cachedPackageDir))
                {
                    packageDir = cachedPackageDir;
                    categoryLabel = DiyValidator.PeerCacheFolderName + "/" + categoryFolder;
                }
            }

            if (!Directory.Exists(packageDir))
            {
                return false;
            }

            DiyPackageReport report = m_Validator.ValidatePackageDirectory(packageDir, trimmedSlug, categoryLabel, kind);
            if (report != null && report.localOnly)
            {
                UnregisterPackage(kind, trimmedSlug);
                return false;
            }
            if (report == null ||
                !report.isValid ||
                string.IsNullOrEmpty(report.manifestPath) ||
                string.IsNullOrEmpty(report.glbAbsolutePath))
            {
                return false;
            }

            byte[] rawManifest;
            byte[] rawGlb;
            try
            {
                rawManifest = File.ReadAllBytes(report.manifestPath);
                // The file could have changed since validation. Check the bytes being offered.
                if (rawManifest.Length > m_Config.maxManifestBytes ||
                    JsonUtility.FromJson<DiyManifest>(Encoding.UTF8.GetString(rawManifest).TrimStart('\uFEFF'))?.localOnly != false)
                {
                    UnregisterPackage(kind, trimmedSlug);
                    return false;
                }
                rawGlb = File.ReadAllBytes(report.glbAbsolutePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
            {
                Debug.LogWarning($"Failed to read DIY package '{categoryLabel}/{trimmedSlug}' for peer offer: {ex.Message}");
                return false;
            }

            if (rawManifest.Length <= 0 ||
                rawGlb.Length < DiyValidator.GlbHeaderLength ||
                (long)rawManifest.Length + rawGlb.Length > m_MaxTransferBytes)
            {
                return false;
            }

            if (!DiyValidator.TryValidateGlbBytesHeader(rawGlb, m_Config.errors, out _))
            {
                return false;
            }

            string displayName = ResolveReportDisplayName(report, kind, trimmedSlug);
            string sha256Hex = ComputePackageSha256(rawManifest, rawGlb);

            var builtOffer = new DiyPeerOffer
            {
                slug = trimmedSlug,
                kind = kind,
                displayName = displayName,
                manifestBytesLength = rawManifest.Length,
                glbBytesLength = rawGlb.Length,
                sha256Hex = sha256Hex
            };

            string registryKey = MakePackageKey(kind, trimmedSlug);
            lock (m_RegistryGate)
            {
                m_ExplicitlyUnregisteredKeys.Remove(registryKey);
                m_RegisteredPackages[registryKey] = new HostedPackageRecord
                {
                    Offer = CloneOffer(builtOffer),
                    ManifestPath = report.manifestPath,
                    ManifestBytes = CloneBytes(rawManifest),
                    GlbBytes = CloneBytes(rawGlb)
                };
            }

            offer = builtOffer;
            manifestBytes = rawManifest;
            glbBytes = rawGlb;
            return true;
        }

        public bool UnregisterPackage(DiyPackageKind kind, string slug)
        {
            ThrowIfDisposed();

            string trimmedSlug = (slug ?? "").Trim();
            if (!SlugPattern.IsMatch(trimmedSlug))
            {
                return false;
            }

            string key = MakePackageKey(kind, trimmedSlug);
            lock (m_RegistryGate)
            {
                m_ExplicitlyUnregisteredKeys.Add(key);
                return m_RegisteredPackages.Remove(key);
            }
        }

        public IReadOnlyList<DiyPeerOffer> RefreshRegisteredOffers()
        {
            ThrowIfDisposed();

            DiyScanResult scan = m_Validator.ScanAll();
            var offers = new List<DiyPeerOffer>();

            for (int i = 0; i < scan.AllReports.Count; i++)
            {
                DiyPackageReport report = scan.AllReports[i];
                if (report != null && report.isValid &&
                    TryBuildOffer(report.kind, report.packageSlug, out DiyPeerOffer offer, out _, out _))
                {
                    offers.Add(offer);
                }
            }

            return offers;
        }

        /// <summary>
        /// Starts the asynchronous LAN TCP host listener on <paramref name="bindAddress"/> (defaults to <see cref="IPAddress.Any"/>)
        /// and <paramref name="port"/> (defaults to OS ephemeral port <c>0</c>), updating <see cref="ListeningPort"/>.
        /// </summary>
        public int StartHostServer(IPAddress bindAddress = null, int port = 0)
        {
            ThrowIfDisposed();

            if (port < 0 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 0 and 65535.");
            }

            IPAddress resolvedBind = bindAddress ?? IPAddress.Any;
            if (!IsAllowedBindAddress(resolvedBind))
            {
                throw new ArgumentException(
                    $"Bind address '{resolvedBind}' must be loopback, wildcard, or a private LAN address.",
                    nameof(bindAddress));
            }

            StopHostServer();

            lock (m_ServerGate)
            {
                ThrowIfDisposed();

                var listener = new TcpListener(resolvedBind, port);
                listener.Start();

                int boundPort = ((IPEndPoint)listener.LocalEndpoint).Port;
                var cts = new CancellationTokenSource();

                m_Listener = listener;
                m_ListeningPort = boundPort;
                m_ServerCts = cts;
                m_AcceptLoopTask = Task.Run(() => AcceptLoopAsync(listener, cts.Token));
                return boundPort;
            }
        }

        public void StopHostServer()
        {
            TcpListener listenerToStop;
            CancellationTokenSource ctsToCancel;
            TcpClient[] activeClients;

            lock (m_ServerGate)
            {
                listenerToStop = m_Listener;
                ctsToCancel = m_ServerCts;
                m_Listener = null;
                m_ServerCts = null;
                m_AcceptLoopTask = null;
                m_ListeningPort = 0;

                activeClients = new TcpClient[m_ActiveConnections.Count];
                m_ActiveConnections.CopyTo(activeClients);
                m_ActiveConnections.Clear();
            }

            if (ctsToCancel != null)
            {
                try
                {
                    ctsToCancel.Cancel();
                }
                finally
                {
                    ctsToCancel.Dispose();
                }
            }

            if (listenerToStop != null)
            {
                try
                {
                    listenerToStop.Stop();
                }
                catch (SocketException ex)
                {
                    Debug.LogWarning($"Socket warning while stopping DIY peer listener: {ex.Message}");
                }
            }

            for (int i = 0; i < activeClients.Length; i++)
            {
                SafeCloseClient(activeClients[i]);
            }
        }

        /// <summary>
        /// Requests a DIY package from <paramref name="hostEndpoint"/> over LAN TCP, verifies enabled status,
        /// LAN IP safety, slug format, byte-size budget, SHA-256 integrity, and GLB 2.0 header in memory before
        /// writing atomically into <c>PeerCache/</c> and running <see cref="DiyValidator.ValidatePackageDirectory(string, string, string, DiyPackageKind)"/>.
        /// </summary>
        public async Task<DiyPeerTransferResult> RequestAndInstallPackageAsync(
            IPEndPoint hostEndpoint,
            DiyPackageKind kind,
            string slug,
            string expectedSha256Hex,
            CancellationToken ct = default)
        {
            ThrowIfDisposed();

            if (!m_Enabled)
            {
                return DiyPeerTransferResult.Failure(ErrorPeerSyncDisabled, FormatDisabledMessage());
            }

            if (hostEndpoint == null ||
                hostEndpoint.Port <= 0 ||
                hostEndpoint.Port > 65535 ||
                !IsAllowedLanAddress(hostEndpoint.Address))
            {
                return DiyPeerTransferResult.Failure(
                    ErrorNonLanEndpointRejected,
                    FormatNonLanMessage(hostEndpoint));
            }

            string trimmedSlug = (slug ?? "").Trim();
            if (!SlugPattern.IsMatch(trimmedSlug))
            {
                return DiyPeerTransferResult.Failure(ErrorInvalidSlug, FormatInvalidSlugMessage(slug));
            }

            string normalizedExpectedSha = NormalizeSha256Hex(expectedSha256Hex);
            if (normalizedExpectedSha == null)
            {
                return DiyPeerTransferResult.Failure(ErrorSha256Mismatch, FormatInvalidExpectedHashMessage());
            }

            if (!Enum.IsDefined(typeof(DiyPackageKind), kind))
            {
                return DiyPeerTransferResult.Failure(
                    ErrorProtocolError,
                    FormatProtocolErrorMessage($"Unsupported DIY package kind '{kind}'."));
            }

            if (ct.IsCancellationRequested)
            {
                return DiyPeerTransferResult.Failure(ErrorTransferCancelled, FormatCancelledMessage());
            }

            byte[] manifestBytes;
            byte[] glbBytes;
            int connectTimeoutMs = ConnectTimeoutMs;
            int ioTimeoutMs = IoTimeoutMs;

            using (var tcpClient = new TcpClient(hostEndpoint.AddressFamily))
            {
                tcpClient.NoDelay = true;
                tcpClient.ReceiveTimeout = ioTimeoutMs;
                tcpClient.SendTimeout = ioTimeoutMs;

                DiyPeerTransferResult connectFailure = await ConnectWithTimeoutAsync(
                    tcpClient,
                    hostEndpoint,
                    connectTimeoutMs,
                    ct).ConfigureAwait(false);
                if (connectFailure != null)
                {
                    return connectFailure;
                }

                if (tcpClient.Client?.RemoteEndPoint is IPEndPoint remoteEp &&
                    !IsAllowedLanAddress(remoteEp.Address))
                {
                    return DiyPeerTransferResult.Failure(
                        ErrorNonLanEndpointRejected,
                        FormatNonLanMessage(remoteEp));
                }

                try
                {
                    NetworkStream stream = tcpClient.GetStream();
                    var requestHeader = new DiyPeerWireRequestHeader
                    {
                        protocolVersion = ProtocolVersion,
                        kind = kind.ToString(),
                        slug = trimmedSlug,
                        maxTransferBytes = m_MaxTransferBytes
                    };

                    await WriteJsonFrameAsync(
                        tcpClient,
                        stream,
                        requestHeader,
                        m_MaxHeaderBytes,
                        ioTimeoutMs,
                        ct).ConfigureAwait(false);

                    DiyPeerWireResponseHeader responseHeader = await ReadJsonFrameAsync<DiyPeerWireResponseHeader>(
                        tcpClient,
                        stream,
                        m_MaxHeaderBytes,
                        ioTimeoutMs,
                        ct).ConfigureAwait(false);

                    if (responseHeader == null)
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorProtocolError,
                            FormatProtocolErrorMessage("Empty response header from peer."));
                    }

                    if (!responseHeader.ok)
                    {
                        string remoteCode = !string.IsNullOrWhiteSpace(responseHeader.errorCode)
                            ? responseHeader.errorCode.Trim()
                            : ErrorProtocolError;
                        string remoteMsg = !string.IsNullOrWhiteSpace(responseHeader.errorMessage)
                            ? responseHeader.errorMessage.Trim()
                            : remoteCode;
                        return DiyPeerTransferResult.Failure(remoteCode, FormatRemoteRejectedMessage(remoteCode, remoteMsg));
                    }

                    if (responseHeader.protocolVersion != ProtocolVersion)
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorProtocolError,
                            FormatProtocolErrorMessage($"Unsupported peer protocol version {responseHeader.protocolVersion}."));
                    }

                    if (!string.Equals(responseHeader.slug, trimmedSlug, StringComparison.Ordinal))
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorProtocolError,
                            FormatProtocolErrorMessage($"Response slug '{responseHeader.slug}' did not match requested '{trimmedSlug}'."));
                    }

                    if (!string.IsNullOrWhiteSpace(responseHeader.kind) &&
                        (!TryParsePackageKind(responseHeader.kind, out DiyPackageKind responseKind) || responseKind != kind))
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorProtocolError,
                            FormatProtocolErrorMessage($"Response kind '{responseHeader.kind}' did not match requested '{kind}'."));
                    }

                    if (responseHeader.manifestBytesLength < 0 || responseHeader.glbBytesLength < 0)
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorProtocolError,
                            FormatProtocolErrorMessage("Negative byte length declared in peer response header."));
                    }

                    long declaredTotalBytes = (long)responseHeader.manifestBytesLength + responseHeader.glbBytesLength;
                    if (declaredTotalBytes > m_MaxTransferBytes)
                    {
                        return DiyPeerTransferResult.Failure(
                            ErrorSizeLimitExceeded,
                            FormatSizeLimitMessage(declaredTotalBytes, m_MaxTransferBytes));
                    }

                    manifestBytes = await ReadExactBytesAsync(
                        tcpClient,
                        stream,
                        responseHeader.manifestBytesLength,
                        ioTimeoutMs,
                        ct).ConfigureAwait(false);

                    glbBytes = await ReadExactBytesAsync(
                        tcpClient,
                        stream,
                        responseHeader.glbBytesLength,
                        ioTimeoutMs,
                        ct).ConfigureAwait(false);

                    if (!string.IsNullOrWhiteSpace(responseHeader.sha256Hex))
                    {
                        string normalizedRemoteSha = NormalizeSha256Hex(responseHeader.sha256Hex);
                        if (normalizedRemoteSha == null ||
                            !string.Equals(normalizedRemoteSha, normalizedExpectedSha, StringComparison.Ordinal))
                        {
                            return DiyPeerTransferResult.Failure(
                                ErrorSha256Mismatch,
                                FormatShaMismatchMessage(normalizedExpectedSha, responseHeader.sha256Hex));
                        }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return DiyPeerTransferResult.Failure(ErrorTransferCancelled, FormatCancelledMessage());
                }
                catch (TimeoutException)
                {
                    return DiyPeerTransferResult.Failure(ErrorTransferTimeout, FormatTimeoutMessage(ioTimeoutMs));
                }
                catch (InvalidDataException ex)
                {
                    return DiyPeerTransferResult.Failure(ErrorProtocolError, FormatProtocolErrorMessage(ex.Message));
                }
                catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
                {
                    if (ct.IsCancellationRequested)
                    {
                        return DiyPeerTransferResult.Failure(ErrorTransferCancelled, FormatCancelledMessage());
                    }

                    return DiyPeerTransferResult.Failure(ErrorNetworkError, FormatNetworkFailureMessage(ex.Message));
                }
            }

            return await ValidateAndInstallPayloadAsync(
                kind,
                trimmedSlug,
                normalizedExpectedSha,
                manifestBytes,
                glbBytes,
                ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes <c>&lt;DiyRootPath&gt;/PeerCache/</c> recursively and returns the number of cached packages removed.
        /// </summary>
        public int ClearPeerCache()
        {
            ThrowIfDisposed();

            string diyRootFull = Path.GetFullPath(m_Validator.DiyRootPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string peerCacheFull = Path.GetFullPath(m_Validator.PeerCacheRootPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (string.Equals(diyRootFull, peerCacheFull, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("PeerCache path must not resolve to the DIY root directory.");
            }

            m_InstallLock.Wait();
            try
            {
                if (!Directory.Exists(peerCacheFull))
                {
                    return 0;
                }

                int removedPackageCount = CountCachedPackageDirectories(peerCacheFull);
                Directory.Delete(peerCacheFull, recursive: true);
                return removedPackageCount;
            }
            finally
            {
                m_InstallLock.Release();
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            m_Enabled = false;
            StopHostServer();
            m_InstallLock.Dispose();
        }

        async Task<DiyPeerTransferResult> ValidateAndInstallPayloadAsync(
            DiyPackageKind kind,
            string slug,
            string normalizedExpectedSha,
            byte[] manifestBytes,
            byte[] glbBytes,
            CancellationToken ct)
        {
            if (!m_Enabled)
            {
                return DiyPeerTransferResult.Failure(ErrorPeerSyncDisabled, FormatDisabledMessage());
            }

            long totalBytes = (long)manifestBytes.Length + glbBytes.Length;
            if (totalBytes > m_MaxTransferBytes)
            {
                return DiyPeerTransferResult.Failure(
                    ErrorSizeLimitExceeded,
                    FormatSizeLimitMessage(totalBytes, m_MaxTransferBytes));
            }

            string actualSha = ComputePackageSha256(manifestBytes, glbBytes);
            if (!string.Equals(actualSha, normalizedExpectedSha, StringComparison.Ordinal))
            {
                return DiyPeerTransferResult.Failure(
                    ErrorSha256Mismatch,
                    FormatShaMismatchMessage(normalizedExpectedSha, actualSha));
            }

            if (!DiyValidator.TryValidateGlbBytesHeader(glbBytes, m_Config.errors, out string glbHeaderError))
            {
                return DiyPeerTransferResult.Failure(
                    ErrorInvalidGlbHeader,
                    FormatInvalidGlbHeaderMessage(glbHeaderError));
            }

            try
            {
                await m_InstallLock.WaitAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return DiyPeerTransferResult.Failure(ErrorTransferCancelled, FormatCancelledMessage());
            }

            try
            {
                if (!m_Enabled)
                {
                    return DiyPeerTransferResult.Failure(ErrorPeerSyncDisabled, FormatDisabledMessage());
                }

                string categoryName = DiyValidator.GetCategoryFolderName(kind);
                string categoryRoot = Path.GetFullPath(Path.Combine(m_Validator.PeerCacheRootPath, categoryName));
                string finalPackageDir = Path.GetFullPath(Path.Combine(categoryRoot, slug));

                if (!string.Equals(Path.GetDirectoryName(finalPackageDir), categoryRoot, StringComparison.Ordinal))
                {
                    return DiyPeerTransferResult.Failure(
                        ErrorInvalidSlug,
                        FormatInvalidSlugMessage(slug));
                }

                Directory.CreateDirectory(categoryRoot);

                string targetModelFileName = ResolveSafeSandboxModelFileName(manifestBytes);
                string stagingDir = Path.Combine(categoryRoot, ".staging_" + slug + "_" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(stagingDir);
                    DiyValidator.WriteBytesAtomically(Path.Combine(stagingDir, targetModelFileName), glbBytes);
                    DiyValidator.WriteBytesAtomically(Path.Combine(stagingDir, ManifestFileName), manifestBytes);

                    if (Directory.Exists(finalPackageDir))
                    {
                        Directory.Delete(finalPackageDir, recursive: true);
                    }

                    Directory.Move(stagingDir, finalPackageDir);
                }
                finally
                {
                    DeleteDirectoryQuietly(stagingDir);
                }

                string categoryLabel = DiyValidator.PeerCacheFolderName + "/" + categoryName;
                DiyPackageReport report = m_Validator.ValidatePackageDirectory(
                    finalPackageDir,
                    slug,
                    categoryLabel,
                    kind);

                if (report == null || !report.isValid)
                {
                    DeleteDirectoryQuietly(finalPackageDir);
                    string reason = report != null && !string.IsNullOrWhiteSpace(report.errorSummary)
                        ? report.errorSummary
                        : "Package failed sandbox validation.";
                    return DiyPeerTransferResult.Failure(
                        ErrorSandboxValidationFailed,
                        FormatSandboxFailedMessage(reason),
                        report);
                }

                return DiyPeerTransferResult.Success(
                    FormatInstalledMessage(slug, totalBytes),
                    report);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                string categoryName = DiyValidator.GetCategoryFolderName(kind);
                string finalPackageDir = Path.Combine(m_Validator.PeerCacheRootPath, categoryName, slug);
                DeleteDirectoryQuietly(finalPackageDir);
                return DiyPeerTransferResult.Failure(
                    ErrorSandboxValidationFailed,
                    FormatSandboxFailedMessage(ex.Message));
            }
            finally
            {
                m_InstallLock.Release();
            }
        }

        async Task AcceptLoopAsync(TcpListener listener, CancellationToken serverToken)
        {
            while (!serverToken.IsCancellationRequested)
            {
                TcpClient acceptedClient;
                try
                {
                    acceptedClient = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException ex)
                {
                    if (!serverToken.IsCancellationRequested)
                    {
                        Debug.LogWarning($"DIY peer listener disposed unexpectedly: {ex.Message}");
                    }
                    break;
                }
                catch (SocketException ex)
                {
                    if (!serverToken.IsCancellationRequested)
                    {
                        Debug.LogWarning($"DIY peer listener accept failure ({ex.SocketErrorCode}): {ex.Message}");
                    }
                    break;
                }

                if (!(acceptedClient.Client?.RemoteEndPoint is IPEndPoint remoteEp) ||
                    !IsAllowedLanAddress(remoteEp.Address))
                {
                    SafeCloseClient(acceptedClient);
                    continue;
                }

                bool registered = false;
                lock (m_ServerGate)
                {
                    if (!serverToken.IsCancellationRequested && m_Listener == listener)
                    {
                        m_ActiveConnections.Add(acceptedClient);
                        registered = true;
                    }
                }

                if (!registered)
                {
                    SafeCloseClient(acceptedClient);
                    continue;
                }

                _ = HandleAcceptedClientAsync(acceptedClient, serverToken);
            }
        }

        async Task HandleAcceptedClientAsync(TcpClient client, CancellationToken serverToken)
        {
            int ioTimeoutMs = IoTimeoutMs;
            try
            {
                client.NoDelay = true;
                client.ReceiveTimeout = ioTimeoutMs;
                client.SendTimeout = ioTimeoutMs;

                NetworkStream stream = client.GetStream();
                DiyPeerWireRequestHeader request = await ReadJsonFrameAsync<DiyPeerWireRequestHeader>(
                    client,
                    stream,
                    m_MaxHeaderBytes,
                    ioTimeoutMs,
                    serverToken).ConfigureAwait(false);

                if (request == null || request.protocolVersion != ProtocolVersion)
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorProtocolError,
                        "Unsupported or malformed DIY peer sync request header.",
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                if (!m_Enabled)
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorPeerSyncDisabled,
                        FormatDisabledMessage(),
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                string requestedSlug = (request.slug ?? "").Trim();
                if (!SlugPattern.IsMatch(requestedSlug))
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorInvalidSlug,
                        FormatInvalidSlugMessage(request.slug),
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                if (!TryParsePackageKind(request.kind, out DiyPackageKind requestedKind))
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorProtocolError,
                        $"Unknown DIY package kind '{request.kind}'.",
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                if (!TryResolveHostedPackage(
                        requestedKind,
                        requestedSlug,
                        out DiyPeerOffer offer,
                        out byte[] manifestBytes,
                        out byte[] glbBytes))
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorPackageNotFound,
                        FormatPackageNotFoundMessage(requestedKind, requestedSlug),
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                long totalBytes = (long)manifestBytes.Length + glbBytes.Length;
                int effectiveCap = request.maxTransferBytes > 0
                    ? Math.Min(m_MaxTransferBytes, request.maxTransferBytes)
                    : m_MaxTransferBytes;
                if (totalBytes > effectiveCap)
                {
                    await SendErrorResponseAsync(
                        client,
                        stream,
                        ErrorSizeLimitExceeded,
                        FormatSizeLimitMessage(totalBytes, effectiveCap),
                        ioTimeoutMs,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                var response = new DiyPeerWireResponseHeader
                {
                    protocolVersion = ProtocolVersion,
                    ok = true,
                    slug = offer.slug,
                    kind = offer.kind.ToString(),
                    displayName = offer.displayName,
                    manifestBytesLength = manifestBytes.Length,
                    glbBytesLength = glbBytes.Length,
                    sha256Hex = offer.sha256Hex
                };

                await WriteJsonFrameAsync(
                    client,
                    stream,
                    response,
                    m_MaxHeaderBytes,
                    ioTimeoutMs,
                    serverToken).ConfigureAwait(false);

                await WriteExactBytesAsync(client, stream, manifestBytes, ioTimeoutMs, serverToken).ConfigureAwait(false);
                await WriteExactBytesAsync(client, stream, glbBytes, ioTimeoutMs, serverToken).ConfigureAwait(false);
                await FlushWithTimeoutAsync(client, stream, ioTimeoutMs, serverToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (
                ex is OperationCanceledException ||
                ex is TimeoutException ||
                ex is InvalidDataException ||
                ex is IOException ||
                ex is SocketException ||
                ex is ObjectDisposedException)
            {
                if (!serverToken.IsCancellationRequested && !(ex is OperationCanceledException))
                {
                    Debug.LogWarning($"DIY peer host connection terminated early: {ex.Message}");
                }
            }
            finally
            {
                lock (m_ServerGate)
                {
                    m_ActiveConnections.Remove(client);
                }

                SafeCloseClient(client);
            }
        }

        async Task SendErrorResponseAsync(
            TcpClient client,
            NetworkStream stream,
            string errorCode,
            string errorMessage,
            int ioTimeoutMs,
            CancellationToken ct)
        {
            var errResponse = new DiyPeerWireResponseHeader
            {
                protocolVersion = ProtocolVersion,
                ok = false,
                errorCode = errorCode ?? ErrorProtocolError,
                errorMessage = errorMessage ?? ""
            };

            await WriteJsonFrameAsync(
                client,
                stream,
                errResponse,
                m_MaxHeaderBytes,
                ioTimeoutMs,
                ct).ConfigureAwait(false);
            await FlushWithTimeoutAsync(client, stream, ioTimeoutMs, ct).ConfigureAwait(false);
        }

        bool TryResolveHostedPackage(
            DiyPackageKind kind,
            string slug,
            out DiyPeerOffer offer,
            out byte[] manifestBytes,
            out byte[] glbBytes)
        {
            string key = MakePackageKey(kind, slug);
            offer = null;
            manifestBytes = glbBytes = null;
            HostedPackageRecord record;
            lock (m_RegistryGate)
            {
                if (m_ExplicitlyUnregisteredKeys.Contains(key)) return false;
                m_RegisteredPackages.TryGetValue(key, out record);
            }

            // Revoke cached offers as soon as the manifest changes (including localOnly).
            if (record != null)
            {
                try
                {
                    if (new FileInfo(record.ManifestPath).Length == record.ManifestBytes.Length &&
                        File.ReadAllBytes(record.ManifestPath).AsSpan().SequenceEqual(record.ManifestBytes))
                    {
                        offer = CloneOffer(record.Offer);
                        manifestBytes = record.ManifestBytes;
                        glbBytes = record.GlbBytes;
                        return true;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                {
                    return false;
                }
            }

            return TryBuildOffer(kind, slug, out offer, out manifestBytes, out glbBytes);
        }

        async Task<DiyPeerTransferResult> ConnectWithTimeoutAsync(
            TcpClient tcpClient,
            IPEndPoint hostEndpoint,
            int timeoutMs,
            CancellationToken ct)
        {
            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeoutCts.CancelAfter(timeoutMs);
                using (timeoutCts.Token.Register(() => SafeCloseClient(tcpClient)))
                {
                    try
                    {
                        await tcpClient.ConnectAsync(hostEndpoint.Address, hostEndpoint.Port).ConfigureAwait(false);
                        return null;
                    }
                    catch (Exception ex) when (
                        ex is SocketException ||
                        ex is ObjectDisposedException ||
                        ex is OperationCanceledException ||
                        ex is InvalidOperationException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            return DiyPeerTransferResult.Failure(ErrorTransferCancelled, FormatCancelledMessage());
                        }

                        if (timeoutCts.IsCancellationRequested)
                        {
                            return DiyPeerTransferResult.Failure(ErrorTransferTimeout, FormatTimeoutMessage(timeoutMs));
                        }

                        return DiyPeerTransferResult.Failure(ErrorNetworkError, FormatNetworkFailureMessage(ex.Message));
                    }
                }
            }
        }

        static async Task WriteJsonFrameAsync<THeader>(
            TcpClient client,
            NetworkStream stream,
            THeader header,
            int maxHeaderBytes,
            int timeoutMs,
            CancellationToken ct)
        {
            string json = JsonUtility.ToJson(header, prettyPrint: false);
            byte[] payload = Utf8NoBom.GetBytes(json);
            if (payload.Length <= 0 || payload.Length > maxHeaderBytes)
            {
                throw new InvalidDataException($"Serialized peer header size ({payload.Length} bytes) exceeds {maxHeaderBytes}.");
            }

            byte[] frame = new byte[4 + payload.Length];
            WriteInt32LittleEndian(frame, 0, payload.Length);
            Buffer.BlockCopy(payload, 0, frame, 4, payload.Length);
            await WriteExactBytesAsync(client, stream, frame, timeoutMs, ct).ConfigureAwait(false);
        }

        static async Task<THeader> ReadJsonFrameAsync<THeader>(
            TcpClient client,
            NetworkStream stream,
            int maxHeaderBytes,
            int timeoutMs,
            CancellationToken ct) where THeader : class
        {
            byte[] lengthBytes = await ReadExactBytesAsync(client, stream, 4, timeoutMs, ct).ConfigureAwait(false);
            int headerLength = ReadInt32LittleEndian(lengthBytes, 0);
            if (headerLength <= 0 || headerLength > maxHeaderBytes)
            {
                throw new InvalidDataException($"Peer header frame length ({headerLength}) is outside [1, {maxHeaderBytes}].");
            }

            byte[] jsonBytes = await ReadExactBytesAsync(client, stream, headerLength, timeoutMs, ct).ConfigureAwait(false);
            string json;
            try
            {
                json = Utf8NoBom.GetString(jsonBytes);
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidDataException($"Peer header contains invalid UTF-8 bytes: {ex.Message}");
            }

            string trimmed = json.Trim();
            if (trimmed.Length < 2 || trimmed[0] != '{' || trimmed[trimmed.Length - 1] != '}')
            {
                throw new InvalidDataException("Peer header JSON must be an object.");
            }

            try
            {
                return JsonUtility.FromJson<THeader>(trimmed);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Malformed peer header JSON: {ex.Message}");
            }
        }

        static async Task<byte[]> ReadExactBytesAsync(
            TcpClient client,
            NetworkStream stream,
            int byteCount,
            int timeoutMs,
            CancellationToken ct)
        {
            if (byteCount == 0)
            {
                return Array.Empty<byte>();
            }

            byte[] buffer = new byte[byteCount];
            int offset = 0;

            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeoutCts.CancelAfter(timeoutMs);
                using (timeoutCts.Token.Register(() => SafeCloseClient(client)))
                {
                    while (offset < byteCount)
                    {
                        int read;
                        try
                        {
                            read = await stream.ReadAsync(buffer, offset, byteCount - offset, timeoutCts.Token).ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                        {
                            if (ct.IsCancellationRequested)
                            {
                                throw new OperationCanceledException(ct);
                            }

                            if (timeoutCts.IsCancellationRequested)
                            {
                                throw new TimeoutException($"Peer stream read timed out after {timeoutMs} ms.");
                            }

                            throw;
                        }

                        if (read <= 0)
                        {
                            if (ct.IsCancellationRequested)
                            {
                                throw new OperationCanceledException(ct);
                            }

                            if (timeoutCts.IsCancellationRequested)
                            {
                                throw new TimeoutException($"Peer stream read timed out after {timeoutMs} ms.");
                            }

                            throw new InvalidDataException(
                                $"Unexpected end of peer stream after {offset} of {byteCount} expected bytes.");
                        }

                        offset += read;
                    }
                }
            }

            return buffer;
        }

        static async Task WriteExactBytesAsync(
            TcpClient client,
            NetworkStream stream,
            byte[] data,
            int timeoutMs,
            CancellationToken ct)
        {
            if (data == null || data.Length == 0)
            {
                return;
            }

            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeoutCts.CancelAfter(timeoutMs);
                using (timeoutCts.Token.Register(() => SafeCloseClient(client)))
                {
                    try
                    {
                        await stream.WriteAsync(data, 0, data.Length, timeoutCts.Token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(ct);
                        }

                        if (timeoutCts.IsCancellationRequested)
                        {
                            throw new TimeoutException($"Peer stream write timed out after {timeoutMs} ms.");
                        }

                        throw;
                    }
                }
            }
        }

        static async Task FlushWithTimeoutAsync(
            TcpClient client,
            NetworkStream stream,
            int timeoutMs,
            CancellationToken ct)
        {
            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeoutCts.CancelAfter(timeoutMs);
                using (timeoutCts.Token.Register(() => SafeCloseClient(client)))
                {
                    try
                    {
                        await stream.FlushAsync(timeoutCts.Token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(ct);
                        }

                        if (timeoutCts.IsCancellationRequested)
                        {
                            throw new TimeoutException($"Peer stream flush timed out after {timeoutMs} ms.");
                        }

                        throw;
                    }
                }
            }
        }

        static string ResolveSafeSandboxModelFileName(byte[] manifestBytes)
        {
            if (manifestBytes == null || manifestBytes.Length == 0)
            {
                return DefaultModelFileName;
            }

            try
            {
                string json = Encoding.UTF8.GetString(manifestBytes).Trim();
                if (json.Length >= 2 && json[0] == '{' && json[json.Length - 1] == '}')
                {
                    DiyManifest parsed = JsonUtility.FromJson<DiyManifest>(json);
                    if (parsed != null && DiyValidator.IsSafeRelativeGlbFileName(parsed.glbFile))
                    {
                        return parsed.glbFile;
                    }
                }
            }
            catch (ArgumentException ex)
            {
                Debug.LogWarning($"Peer manifest preliminary glbFile inspection failed; falling back to default filename for sandbox validator: {ex.Message}");
            }

            return DefaultModelFileName;
        }

        static int CountCachedPackageDirectories(string peerCacheRoot)
        {
            int count = 0;
            DiyPackageKind[] kinds = { DiyPackageKind.Avatar, DiyPackageKind.Accessory, DiyPackageKind.Prop };
            for (int k = 0; k < kinds.Length; k++)
            {
                string catPath = Path.Combine(peerCacheRoot, DiyValidator.GetCategoryFolderName(kinds[k]));
                if (!Directory.Exists(catPath))
                {
                    continue;
                }

                string[] dirs = Directory.GetDirectories(catPath);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string name = Path.GetFileName(dirs[i]);
                    if (!string.IsNullOrEmpty(name) && name[0] != '.')
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        static bool IsAllowedBindAddress(IPAddress ip)
        {
            if (ip == null)
            {
                return false;
            }

            return IPAddress.Any.Equals(ip) ||
                   IPAddress.IPv6Any.Equals(ip) ||
                   IsAllowedLanAddress(ip);
        }

        static bool TryParsePackageKind(string raw, out DiyPackageKind kind)
        {
            kind = default;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string trimmed = raw.Trim();
            char first = trimmed[0];
            if (char.IsDigit(first) || first == '-' || first == '+' || trimmed.IndexOf(',') >= 0)
            {
                return false;
            }

            return Enum.TryParse(trimmed, ignoreCase: true, out kind) && Enum.IsDefined(typeof(DiyPackageKind), kind);
        }

        static string NormalizeSha256Hex(string sha256Hex)
        {
            if (string.IsNullOrWhiteSpace(sha256Hex))
            {
                return null;
            }

            string normalized = sha256Hex.Trim().ToLowerInvariant();
            return Sha256HexPattern.IsMatch(normalized) ? normalized : null;
        }

        static string EncodeLowerHex(byte[] hash)
        {
            char[] chars = new char[hash.Length * 2];
            for (int i = 0; i < hash.Length; i++)
            {
                byte b = hash[i];
                chars[i * 2] = LowerHexAlphabet[b >> 4];
                chars[i * 2 + 1] = LowerHexAlphabet[b & 0x0F];
            }

            return new string(chars);
        }

        static void WriteInt32LittleEndian(byte[] buffer, int offset, int value)
        {
            uint u = (uint)value;
            buffer[offset] = (byte)(u & 0xFFu);
            buffer[offset + 1] = (byte)((u >> 8) & 0xFFu);
            buffer[offset + 2] = (byte)((u >> 16) & 0xFFu);
            buffer[offset + 3] = (byte)((u >> 24) & 0xFFu);
        }

        static int ReadInt32LittleEndian(byte[] buffer, int offset)
        {
            return buffer[offset]
                | (buffer[offset + 1] << 8)
                | (buffer[offset + 2] << 16)
                | (buffer[offset + 3] << 24);
        }

        static string ResolveReportDisplayName(DiyPackageReport report, DiyPackageKind kind, string fallbackSlug)
        {
            string candidate = kind switch
            {
                DiyPackageKind.Avatar => report.actor?.displayName,
                DiyPackageKind.Accessory => report.accessory?.displayName,
                DiyPackageKind.Prop => report.prop?.displayName,
                _ => null
            };
            return !string.IsNullOrWhiteSpace(candidate) ? candidate : fallbackSlug;
        }

        static string MakePackageKey(DiyPackageKind kind, string slug)
        {
            return kind + ":" + slug;
        }

        static DiyPeerOffer CloneOffer(DiyPeerOffer source)
        {
            return new DiyPeerOffer
            {
                slug = source.slug,
                kind = source.kind,
                displayName = source.displayName,
                manifestBytesLength = source.manifestBytesLength,
                glbBytesLength = source.glbBytesLength,
                sha256Hex = source.sha256Hex
            };
        }

        static byte[] CloneBytes(byte[] source)
        {
            byte[] copy = new byte[source.Length];
            Buffer.BlockCopy(source, 0, copy, 0, source.Length);
            return copy;
        }

        static void SafeCloseClient(TcpClient client)
        {
            if (client == null)
            {
                return;
            }

            try
            {
                client.Close();
            }
            catch (ObjectDisposedException ex)
            {
                Debug.LogWarning($"TCP client already disposed during peer cleanup: {ex.Message}");
            }
        }

        static void DeleteDirectoryQuietly(string directoryPath)
        {
            if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            {
                return;
            }

            try
            {
                Directory.Delete(directoryPath, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                Debug.LogWarning($"Failed to delete temporary or rejected DIY peer directory '{directoryPath}': {ex.Message}");
            }
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(DiyPeerSyncService));
            }
        }

        string FormatDisabledMessage()
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errPeerSyncDisabled)
                ? m_Labels.errPeerSyncDisabled
                : "LAN peer DIY synchronization is disabled.";
        }

        string FormatNonLanMessage(IPEndPoint endpoint)
        {
            string target = endpoint != null ? endpoint.ToString() : "null";
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errNonLanEndpointFormat)
                ? string.Format(m_Labels.errNonLanEndpointFormat, target)
                : $"Rejected non-LAN endpoint '{target}'.";
        }

        string FormatInvalidSlugMessage(string rawSlug)
        {
            string safe = rawSlug ?? "";
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errInvalidSlugFormat)
                ? string.Format(m_Labels.errInvalidSlugFormat, safe)
                : $"Invalid DIY package slug '{safe}'.";
        }

        string FormatInvalidExpectedHashMessage()
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errInvalidExpectedHash)
                ? m_Labels.errInvalidExpectedHash
                : "Expected SHA-256 digest must be a 64-character hexadecimal string.";
        }

        string FormatSizeLimitMessage(long actualBytes, int limitBytes)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errSizeLimitExceededFormat)
                ? string.Format(m_Labels.errSizeLimitExceededFormat, actualBytes, limitBytes)
                : $"Transfer size ({actualBytes} bytes) exceeds limit ({limitBytes} bytes).";
        }

        string FormatShaMismatchMessage(string expectedSha, string actualSha)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errSha256MismatchFormat)
                ? string.Format(m_Labels.errSha256MismatchFormat, expectedSha, actualSha ?? "")
                : $"SHA-256 mismatch (expected {expectedSha}, actual {actualSha}).";
        }

        string FormatInvalidGlbHeaderMessage(string detail)
        {
            string reason = detail ?? "Invalid binary GLB 2.0 header.";
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errInvalidGlbHeaderFormat)
                ? string.Format(m_Labels.errInvalidGlbHeaderFormat, reason)
                : $"Invalid binary GLB/VRM header: {reason}";
        }

        string FormatSandboxFailedMessage(string detail)
        {
            string reason = detail ?? "Validation failed.";
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errSandboxValidationFailedFormat)
                ? string.Format(m_Labels.errSandboxValidationFailedFormat, reason)
                : $"Sandbox validation failed; directory removed: {reason}";
        }

        string FormatRemoteRejectedMessage(string code, string detail)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errRemoteRejectedFormat)
                ? string.Format(m_Labels.errRemoteRejectedFormat, code, detail)
                : $"Remote peer rejected transfer ({code}): {detail}";
        }

        string FormatPackageNotFoundMessage(DiyPackageKind kind, string slug)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errPackageNotFoundFormat)
                ? string.Format(m_Labels.errPackageNotFoundFormat, kind, slug)
                : $"Local DIY package '{kind}/{slug}' was not found or failed validation.";
        }

        string FormatProtocolErrorMessage(string detail)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errProtocolMalformedFormat)
                ? string.Format(m_Labels.errProtocolMalformedFormat, detail)
                : $"Malformed peer transfer protocol frame: {detail}";
        }

        string FormatNetworkFailureMessage(string detail)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errNetworkFailureFormat)
                ? string.Format(m_Labels.errNetworkFailureFormat, detail)
                : $"LAN TCP transfer failed: {detail}";
        }

        string FormatCancelledMessage()
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errTransferCancelled)
                ? m_Labels.errTransferCancelled
                : "LAN DIY transfer was cancelled.";
        }

        string FormatTimeoutMessage(int timeoutMs)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.errTransferTimedOutFormat)
                ? string.Format(m_Labels.errTransferTimedOutFormat, timeoutMs)
                : $"LAN DIY transfer timed out after {timeoutMs} ms.";
        }

        string FormatInstalledMessage(string slug, long totalBytes)
        {
            return m_Labels != null && !string.IsNullOrWhiteSpace(m_Labels.statusInstalledFormat)
                ? string.Format(m_Labels.statusInstalledFormat, slug, totalBytes)
                : $"Verified and installed LAN DIY package '{slug}' ({totalBytes} bytes).";
        }
    }
}
