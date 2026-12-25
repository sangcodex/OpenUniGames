// Module responsibility: LAN-only real-time 3D Club Studio visiting, layout snapshot SHA-256 syncing,
// and bidirectional peer avatar pose/emote/expression state replication over length-prefixed async TCP.
// Adjacent modules: ClubStudioController owns runtime lifecycle and remote EmbodiedActor spawning;
// ClubStudioGui renders the LAN visiting drawer; Resources/ClubStudioVisitZh.json stores localized copy and limits.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Localized Chinese UI labels, diagnostic error templates, and protocol safety limits
    /// loaded and validated from <c>Resources/ClubStudioVisitZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class ClubStudioVisitLabels
    {
        public const string DefaultResourcePath = "ClubStudioVisitZh";

        public int schemaVersion = 1;
        public int connectTimeoutMs = 5000;
        public int ioTimeoutMs = 12000;
        public int maxFrameBytes = 262144;
        public int maxGuests = 4;
        public int stateBroadcastIntervalMs = 66;

        public string visitToggleButton;
        public string visitToggleActiveFormat;
        public string visitDrawerTitle;
        public string visitDrawerSubtitle;

        public string hostSectionTitle;
        public string startHostButton;
        public string stopHostButton;
        public string copyEndpointButton;
        public string hostStatusFormat;
        public string hostStoppedStatus;

        public string guestSectionTitle;
        public string pasteEndpointButton;
        public string connectButton;
        public string disconnectButton;
        public string endpointPlaceholder;
        public string guestVisitingFormat;
        public string guestIdleStatus;

        public string toastHostStartedFormat;
        public string toastHostStopped;
        public string toastCopiedEndpoint;
        public string toastPastedEndpointFormat;
        public string toastClipboardEmpty;
        public string toastGuestConnectedFormat;
        public string toastGuestDisconnected;
        public string toastGuestReadOnly;
        public string toastLayoutSyncedFormat;

        public string errNonLanEndpoint;
        public string errInvalidEndpoint;
        public string errLayoutHashMismatch;
        public string errConnectionFailedFormat;
        public string errProtocolError;
        public string errRoomFull;

        public float chatBubbleDurationSeconds = 4.5f;
        public string[] quickChatPhrases;
        public string chatSectionTitle;
        public string photoWallSectionTitle;
        public string photoWallFrameButtonFormat;
        public string toastPhotoWallCycledFormat;
        public string toastPhotoWallPinnedFormat;
        public string toastPhotoWallEmpty;
        public string toastDiyAssetSyncedFormat;
        public string toastDiySyncFailedFormat;

        static string s_CachedPath;
        static ClubStudioVisitLabels s_CachedLabels;

        public static ClubStudioVisitLabels LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Club Studio visit resource path must not be empty.", nameof(resourcePath));
            }

            string trimmed = resourcePath.Trim();
            if (s_CachedLabels != null && string.Equals(s_CachedPath, trimmed, StringComparison.Ordinal))
            {
                return s_CachedLabels;
            }

            TextAsset asset = Resources.Load<TextAsset>(trimmed);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty Club Studio visit resource '{trimmed}'.");
            }

            ClubStudioVisitLabels parsed = ParseAndValidate(asset.text);
            s_CachedPath = trimmed;
            s_CachedLabels = parsed;
            return parsed;
        }

        public static ClubStudioVisitLabels ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("Club Studio visit configuration JSON is empty.");
            }

            ClubStudioVisitLabels parsed = JsonUtility.FromJson<ClubStudioVisitLabels>(json);
            if (parsed == null)
            {
                throw new InvalidDataException("Failed to deserialize Club Studio visit configuration JSON.");
            }

            parsed.Validate();
            return parsed;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported Club Studio visit schemaVersion {schemaVersion}.");
            }

            if (connectTimeoutMs < 100 || connectTimeoutMs > 60000)
            {
                throw new InvalidDataException($"Invalid connectTimeoutMs ({connectTimeoutMs}); must be in [100, 60000].");
            }

            if (ioTimeoutMs < 500 || ioTimeoutMs > 120000)
            {
                throw new InvalidDataException($"Invalid ioTimeoutMs ({ioTimeoutMs}); must be in [500, 120000].");
            }

            if (maxFrameBytes < 4096 || maxFrameBytes > 1024 * 1024)
            {
                throw new InvalidDataException($"Invalid maxFrameBytes ({maxFrameBytes}); must be in [4096, 1048576].");
            }

            if (maxGuests < 1 || maxGuests > 16)
            {
                throw new InvalidDataException($"Invalid maxGuests ({maxGuests}); must be in [1, 16].");
            }

            if (stateBroadcastIntervalMs < 16 || stateBroadcastIntervalMs > 2000)
            {
                throw new InvalidDataException(
                    $"Invalid stateBroadcastIntervalMs ({stateBroadcastIntervalMs}); must be in [16, 2000].");
            }

            if (!float.IsFinite(chatBubbleDurationSeconds) ||
                chatBubbleDurationSeconds < 1f ||
                chatBubbleDurationSeconds > 30f)
            {
                throw new InvalidDataException(
                    $"Invalid chatBubbleDurationSeconds ({chatBubbleDurationSeconds}); must be in [1, 30].");
            }

            if (quickChatPhrases == null || quickChatPhrases.Length == 0)
            {
                throw new InvalidDataException("ClubStudioVisitZh quickChatPhrases must contain at least one phrase.");
            }

            for (int i = 0; i < quickChatPhrases.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(quickChatPhrases[i]))
                {
                    throw new InvalidDataException($"ClubStudioVisitZh quickChatPhrases[{i}] must not be empty.");
                }
            }

            if (string.IsNullOrWhiteSpace(visitToggleButton) ||
                string.IsNullOrWhiteSpace(visitToggleActiveFormat) ||
                string.IsNullOrWhiteSpace(visitDrawerTitle) ||
                string.IsNullOrWhiteSpace(visitDrawerSubtitle) ||
                string.IsNullOrWhiteSpace(hostSectionTitle) ||
                string.IsNullOrWhiteSpace(startHostButton) ||
                string.IsNullOrWhiteSpace(stopHostButton) ||
                string.IsNullOrWhiteSpace(copyEndpointButton) ||
                string.IsNullOrWhiteSpace(hostStatusFormat) ||
                string.IsNullOrWhiteSpace(hostStoppedStatus) ||
                string.IsNullOrWhiteSpace(guestSectionTitle) ||
                string.IsNullOrWhiteSpace(pasteEndpointButton) ||
                string.IsNullOrWhiteSpace(connectButton) ||
                string.IsNullOrWhiteSpace(disconnectButton) ||
                string.IsNullOrWhiteSpace(endpointPlaceholder) ||
                string.IsNullOrWhiteSpace(guestVisitingFormat) ||
                string.IsNullOrWhiteSpace(toastHostStartedFormat) ||
                string.IsNullOrWhiteSpace(toastHostStopped) ||
                string.IsNullOrWhiteSpace(toastCopiedEndpoint) ||
                string.IsNullOrWhiteSpace(toastPastedEndpointFormat) ||
                string.IsNullOrWhiteSpace(toastClipboardEmpty) ||
                string.IsNullOrWhiteSpace(toastGuestConnectedFormat) ||
                string.IsNullOrWhiteSpace(toastGuestDisconnected) ||
                string.IsNullOrWhiteSpace(toastGuestReadOnly) ||
                string.IsNullOrWhiteSpace(toastLayoutSyncedFormat) ||
                string.IsNullOrWhiteSpace(errNonLanEndpoint) ||
                string.IsNullOrWhiteSpace(errInvalidEndpoint) ||
                string.IsNullOrWhiteSpace(errLayoutHashMismatch) ||
                string.IsNullOrWhiteSpace(errConnectionFailedFormat) ||
                string.IsNullOrWhiteSpace(errProtocolError) ||
                string.IsNullOrWhiteSpace(chatSectionTitle) ||
                string.IsNullOrWhiteSpace(photoWallSectionTitle) ||
                string.IsNullOrWhiteSpace(photoWallFrameButtonFormat) ||
                string.IsNullOrWhiteSpace(toastPhotoWallCycledFormat) ||
                string.IsNullOrWhiteSpace(toastPhotoWallPinnedFormat) ||
                string.IsNullOrWhiteSpace(toastPhotoWallEmpty) ||
                string.IsNullOrWhiteSpace(toastDiyAssetSyncedFormat) ||
                string.IsNullOrWhiteSpace(toastDiySyncFailedFormat))
            {
                throw new InvalidDataException("ClubStudioVisitZh localization table is missing required fields.");
            }
        }
    }

    /// <summary>
    /// Active LAN visiting session role for a 3D Club Studio instance.
    /// </summary>
    public enum ClubVisitMode
    {
        Offline = 0,
        Hosting = 1,
        Visiting = 2
    }

    /// <summary>
    /// Serializable real-time avatar identity, accessories, room-local transform, emote, and facial mood
    /// synchronized between LAN host and guest participants.
    /// </summary>
    [Serializable]
    public sealed class ClubVisitAvatarState
    {
        public string peerId = string.Empty;
        public string displayName = string.Empty;
        public string actorId = string.Empty;
        public string[] accessoryIds = Array.Empty<string>();
        public Vector3 localPos;
        public Vector3 forward = Vector3.forward;
        public int emoteId;
        public int expressionMood;
        public bool isMoving;

        public ClubVisitAvatarState Clone()
        {
            string[] accCopy = Array.Empty<string>();
            if (accessoryIds != null && accessoryIds.Length > 0)
            {
                accCopy = new string[accessoryIds.Length];
                Array.Copy(accessoryIds, accCopy, accessoryIds.Length);
            }

            return new ClubVisitAvatarState
            {
                peerId = peerId ?? string.Empty,
                displayName = displayName ?? string.Empty,
                actorId = actorId ?? string.Empty,
                accessoryIds = accCopy,
                localPos = localPos,
                forward = forward,
                emoteId = emoteId,
                expressionMood = expressionMood,
                isMoving = isMoving
            };
        }
    }

    /// <summary>
    /// SHA-256 verified host layout payload delivered to visiting guests for isolated in-memory rendering.
    /// </summary>
    [Serializable]
    public sealed class ClubVisitLayoutSnapshot
    {
        public string layoutJson = string.Empty;
        public string layoutSha256 = string.Empty;
        public string senderPeerId = string.Empty;
    }

    /// <summary>
    /// Synchronized quick-chat bubble emitted by a local or remote Club Studio participant.
    /// </summary>
    [Serializable]
    public sealed class ClubVisitChatBubble
    {
        public string peerId = string.Empty;
        public string displayName = string.Empty;
        public int phraseIndex;
        public string text = string.Empty;
    }

    /// <summary>
    /// Host-advertised LAN P2P DIY asset descriptor triggering verified transfer on visiting guests.
    /// </summary>
    [Serializable]
    public sealed class ClubVisitDiyAssetOffer
    {
        public string senderPeerId = string.Empty;
        public string slug = string.Empty;
        public string kind = string.Empty;
        public string displayName = string.Empty;
        public string sha256Hex = string.Empty;
        public int diyPeerSyncPort;
    }

    /// <summary>
    /// Length-prefixed JSON wire envelope exchanged between host and guest peers over LAN TCP.
    /// </summary>
    [Serializable]
    public sealed class ClubVisitWireEnvelope
    {
        public int protocolVersion = ClubStudioVisitService.ProtocolVersion;
        public string type = string.Empty;
        public string peerId = string.Empty;
        public string displayName = string.Empty;
        public string actorId = string.Empty;
        public string[] accessoryIds = Array.Empty<string>();
        public Vector3 localPos;
        public Vector3 forward = Vector3.forward;
        public int emoteId;
        public int expressionMood;
        public bool isMoving;
        public string layoutJson = string.Empty;
        public string layoutSha256 = string.Empty;
        public string errorCode = string.Empty;
        public string errorMessage = string.Empty;
        public int phraseIndex;
        public string chatText = string.Empty;
        public string diySlug = string.Empty;
        public string diyKind = string.Empty;
        public string diySha256 = string.Empty;
        public int diyPeerSyncPort;
    }

    /// <summary>
    /// Structured result returned by <see cref="ClubStudioVisitService.ConnectToHostAsync"/>.
    /// </summary>
    public sealed class ClubVisitConnectResult
    {
        public bool Succeeded { get; }
        public string ErrorCode { get; }
        public string Message { get; }
        public ClubVisitLayoutSnapshot InitialLayoutSnapshot { get; }

        public ClubVisitConnectResult(
            bool succeeded,
            string errorCode,
            string message,
            ClubVisitLayoutSnapshot initialLayoutSnapshot = null)
        {
            Succeeded = succeeded;
            ErrorCode = errorCode ?? string.Empty;
            Message = message ?? string.Empty;
            InitialLayoutSnapshot = initialLayoutSnapshot;
        }

        public static ClubVisitConnectResult Success(string message, ClubVisitLayoutSnapshot initialLayoutSnapshot)
        {
            return new ClubVisitConnectResult(
                succeeded: true,
                errorCode: string.Empty,
                message: message,
                initialLayoutSnapshot: initialLayoutSnapshot);
        }

        public static ClubVisitConnectResult Failure(string errorCode, string message)
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                throw new ArgumentException("Failure error code must not be empty.", nameof(errorCode));
            }

            return new ClubVisitConnectResult(
                succeeded: false,
                errorCode: errorCode,
                message: message,
                initialLayoutSnapshot: null);
        }
    }

    /// <summary>
    /// Strictly LAN-only asynchronous TCP host and guest synchronization service for 3D Club Studio visiting.
    /// Rejects non-LAN public IP addresses fail-closed before socket creation, binds ephemeral OS ports by default,
    /// verifies SHA-256 digests on every incoming <c>layout_snapshot</c> prior to deserialization, and relays
    /// peer avatar positions, emotes, and facial expressions without blocking the Unity main thread.
    /// <example>
    /// <code>
    /// using System.Net;
    /// using System.Threading;
    /// using System.Threading.Tasks;
    /// using OpenCampus.ClubStudio;
    ///
    /// public static class ClubVisitLoopbackDemo
    /// {
    ///     public static async Task&lt;ClubVisitConnectResult&gt; ConnectLoopbackAsync(string layoutJson)
    ///     {
    ///         using var host = new ClubStudioVisitService();
    ///         using var guest = new ClubStudioVisitService();
    ///         int port = host.StartHost(layoutJson, IPAddress.Loopback, port: 0);
    ///         var ep = new IPEndPoint(IPAddress.Loopback, port);
    ///         return await guest.ConnectToHostAsync(ep, new ClubVisitAvatarState { actorId = "naiwa.classic" }, CancellationToken.None);
    ///     }
    /// }
    /// </code>
    /// </example>
    /// </summary>
    public sealed class ClubStudioVisitService : IDisposable
    {
        public const int ProtocolVersion = 1;

        public const string ErrorNonLanEndpointRejected = "NON_LAN_ENDPOINT_REJECTED";
        public const string ErrorInvalidEndpoint = "INVALID_ENDPOINT";
        public const string ErrorLayoutHashMismatch = "LAYOUT_HASH_MISMATCH";
        public const string ErrorFrameTooLarge = "FRAME_TOO_LARGE";
        public const string ErrorProtocolError = "PROTOCOL_ERROR";
        public const string ErrorNetworkError = "NETWORK_ERROR";
        public const string ErrorRoomFull = "ROOM_FULL";

        public const string MsgHello = "hello";
        public const string MsgLayoutSnapshot = "layout_snapshot";
        public const string MsgAvatarState = "avatar_state";
        public const string MsgChatBubble = "chat_bubble";
        public const string MsgDiyOffer = "diy_offer";
        public const string MsgGoodbye = "goodbye";
        public const string MsgError = "error";

        const int MaxSanitizedAccessories = 16;
        const int MaxDisplayNameChars = 32;
        const int MaxActorIdChars = 64;
        const int MaxPeerIdChars = 48;
        const int MaxChatTextChars = 40;
        const int MaxDiySlugChars = 32;
        const int MaxDiyKindChars = 16;
        const int MaxEmoteId = 6;
        const int MaxExpressionMood = 6;

        static readonly UTF8Encoding Utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);
        static readonly Regex Sha256HexPattern = new Regex(@"\A[0-9a-f]{64}\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        static readonly char[] LowerHexAlphabet = "0123456789abcdef".ToCharArray();

        sealed class FrameTooLargeException : Exception
        {
            public FrameTooLargeException(string message) : base(message) { }
        }

        sealed class PeerSession
        {
            public readonly TcpClient Client;
            public readonly NetworkStream Stream;
            public readonly SemaphoreSlim SendLock = new SemaphoreSlim(1, 1);
            public string PeerId = string.Empty;
            public volatile bool Closed;

            public PeerSession(TcpClient client)
            {
                Client = client;
                Stream = client.GetStream();
            }

            public void CloseQuietly()
            {
                Closed = true;
                SafeCloseClient(Client);
            }
        }

        readonly ClubStudioVisitLabels m_Labels;
        readonly string m_LocalPeerId;
        readonly object m_SessionGate = new object();
        readonly List<PeerSession> m_Peers = new List<PeerSession>(8);
        readonly Dictionary<string, ClubVisitAvatarState> m_RemoteAvatars =
            new Dictionary<string, ClubVisitAvatarState>(StringComparer.Ordinal);
        readonly ConcurrentQueue<ClubVisitLayoutSnapshot> m_PendingLayoutSnapshots =
            new ConcurrentQueue<ClubVisitLayoutSnapshot>();
        readonly ConcurrentQueue<ClubVisitChatBubble> m_IncomingChatBubbles =
            new ConcurrentQueue<ClubVisitChatBubble>();
        readonly ConcurrentQueue<ClubVisitDiyAssetOffer> m_PendingDiyOffers =
            new ConcurrentQueue<ClubVisitDiyAssetOffer>();
        readonly Dictionary<string, ClubVisitDiyAssetOffer> m_HostedDiyOffers =
            new Dictionary<string, ClubVisitDiyAssetOffer>(StringComparer.Ordinal);
        readonly ConcurrentQueue<(string Message, bool IsError)> m_StatusEvents =
            new ConcurrentQueue<(string, bool)>();

        ClubVisitMode m_Mode = ClubVisitMode.Offline;
        TcpListener m_Listener;
        CancellationTokenSource m_SessionCts;
        long m_SessionGeneration;
        int m_ListeningPort;
        IPAddress m_ConnectedHostAddress;
        string m_HostEndpointDisplay = string.Empty;
        string m_ConnectedEndpointText = string.Empty;
        string m_CurrentHostedLayoutJson = "{}";
        string m_CurrentHostedLayoutSha256 = string.Empty;
        string m_HostPeerId = string.Empty;
        ClubVisitAvatarState m_LastLocalAvatar;
        volatile bool m_Disposed;

        public ClubVisitMode Mode
        {
            get
            {
                lock (m_SessionGate)
                {
                    return m_Mode;
                }
            }
        }

        public int ListeningPort
        {
            get
            {
                lock (m_SessionGate)
                {
                    return m_Mode == ClubVisitMode.Hosting ? m_ListeningPort : 0;
                }
            }
        }

        public string LocalPeerId => m_LocalPeerId;

        public int ConnectedPeerCount
        {
            get
            {
                lock (m_SessionGate)
                {
                    if (m_Mode == ClubVisitMode.Hosting)
                    {
                        return m_Peers.Count;
                    }

                    if (m_Mode == ClubVisitMode.Visiting)
                    {
                        return Math.Max(m_Peers.Count, m_RemoteAvatars.Count);
                    }

                    return 0;
                }
            }
        }

        public string ConnectedEndpointText
        {
            get
            {
                lock (m_SessionGate)
                {
                    return m_ConnectedEndpointText;
                }
            }
        }

        public IPAddress ConnectedHostAddress
        {
            get
            {
                lock (m_SessionGate)
                {
                    return m_Mode == ClubVisitMode.Visiting ? m_ConnectedHostAddress : null;
                }
            }
        }

        public ClubStudioVisitLabels Labels => m_Labels;

        public string HostEndpointDisplay
        {
            get
            {
                lock (m_SessionGate)
                {
                    return m_Mode == ClubVisitMode.Hosting ? m_HostEndpointDisplay : string.Empty;
                }
            }
        }

        public ClubStudioVisitService(ClubStudioVisitLabels labels = null, string localPeerId = null)
        {
            m_Labels = labels ?? ClubStudioVisitLabels.LoadFromResources();
            m_Labels.Validate();
            m_LocalPeerId = !string.IsNullOrWhiteSpace(localPeerId)
                ? TruncateClean(localPeerId, MaxPeerIdChars)
                : "peer_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            m_CurrentHostedLayoutSha256 = ComputeUtf8Sha256Hex(m_CurrentHostedLayoutJson);
        }

        /// <summary>
        /// Enforces strict fail-closed LAN/loopback IP verification covering loopback (<c>127.0.0.0/8</c>, <c>::1</c>),
        /// RFC1918 private ranges (<c>10.0.0.0/8</c>, <c>172.16.0.0/12</c>, <c>192.168.0.0/16</c>),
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
        /// Computes a 64-character lowercase hexadecimal SHA-256 digest over UTF-8 bytes without BOM.
        /// </summary>
        public static string ComputeUtf8Sha256Hex(string utf8Text)
        {
            if (utf8Text == null)
            {
                throw new ArgumentNullException(nameof(utf8Text));
            }

            byte[] bytes = Utf8NoBom.GetBytes(utf8Text);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(bytes);
                return EncodeLowerHex(digest);
            }
        }

        /// <summary>
        /// Parses an <c>ip:port</c> or <c>[ipv6]:port</c> endpoint string, validates port range <c>1..65535</c>,
        /// and rejects non-LAN public IP addresses fail-closed with <see cref="ErrorNonLanEndpointRejected"/>.
        /// </summary>
        public static bool TryParseLanEndpoint(string raw, out IPEndPoint endpoint, out string errorCode)
        {
            endpoint = null;
            errorCode = string.Empty;

            if (string.IsNullOrWhiteSpace(raw))
            {
                errorCode = ErrorInvalidEndpoint;
                return false;
            }

            string trimmed = raw.Trim();
            string hostPart;
            string portPart;

            if (trimmed[0] == '[')
            {
                int closeBracket = trimmed.IndexOf(']');
                if (closeBracket <= 1 || closeBracket + 2 > trimmed.Length || trimmed[closeBracket + 1] != ':')
                {
                    errorCode = ErrorInvalidEndpoint;
                    return false;
                }

                hostPart = trimmed.Substring(1, closeBracket - 1);
                portPart = trimmed.Substring(closeBracket + 2);
                if (hostPart.IndexOf(':') < 0)
                {
                    errorCode = ErrorInvalidEndpoint;
                    return false;
                }
            }
            else
            {
                int colon = trimmed.LastIndexOf(':');
                if (colon <= 0 || colon >= trimmed.Length - 1 || trimmed.IndexOf(':') != colon)
                {
                    errorCode = ErrorInvalidEndpoint;
                    return false;
                }

                hostPart = trimmed.Substring(0, colon);
                portPart = trimmed.Substring(colon + 1);
                if (CountChar(hostPart, '.') != 3)
                {
                    errorCode = ErrorInvalidEndpoint;
                    return false;
                }
            }

            if (!int.TryParse(portPart, NumberStyles.None, CultureInfo.InvariantCulture, out int port) ||
                port < 1 ||
                port > 65535)
            {
                errorCode = ErrorInvalidEndpoint;
                return false;
            }

            if (!IPAddress.TryParse(hostPart, out IPAddress ip))
            {
                errorCode = ErrorInvalidEndpoint;
                return false;
            }

            if (!IsAllowedLanAddress(ip))
            {
                errorCode = ErrorNonLanEndpointRejected;
                return false;
            }

            endpoint = new IPEndPoint(ip, port);
            return true;
        }

        /// <summary>
        /// Inspects active local network interfaces for a non-loopback RFC1918 IPv4 LAN address,
        /// falling back to <see cref="IPAddress.Loopback"/> without hardcoding any LAN IP address.
        /// </summary>
        public static string GetSuggestedLanHostIp()
        {
            IPAddress linkLocalFallback = null;
            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < interfaces.Length; i++)
                {
                    NetworkInterface iface = interfaces[i];
                    if (iface == null ||
                        iface.OperationalStatus != OperationalStatus.Up ||
                        iface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        iface.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    {
                        continue;
                    }

                    IPInterfaceProperties props;
                    try
                    {
                        props = iface.GetIPProperties();
                    }
                    catch (NetworkInformationException)
                    {
                        continue;
                    }

                    if (props == null || props.UnicastAddresses == null)
                    {
                        continue;
                    }

                    for (int a = 0; a < props.UnicastAddresses.Count; a++)
                    {
                        UnicastIPAddressInformation uni = props.UnicastAddresses[a];
                        IPAddress addr = uni?.Address;
                        if (addr == null || addr.AddressFamily != AddressFamily.InterNetwork)
                        {
                            continue;
                        }

                        if (IPAddress.IsLoopback(addr) || !IsAllowedLanAddress(addr))
                        {
                            continue;
                        }

                        byte[] b = addr.GetAddressBytes();
                        if (b.Length == 4 && b[0] == 169 && b[1] == 254)
                        {
                            linkLocalFallback ??= addr;
                            continue;
                        }

                        return addr.ToString();
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // Fall back safely to loopback when network interface enumeration is unavailable.
            }

            return (linkLocalFallback ?? IPAddress.Loopback).ToString();
        }

        /// <summary>
        /// Starts hosting the current Club Studio room over LAN TCP on <paramref name="bindAddress"/>
        /// (defaults to <see cref="IPAddress.Any"/>) and <paramref name="port"/> (defaults to OS ephemeral port <c>0</c>).
        /// </summary>
        public int StartHost(string initialLayoutJson, IPAddress bindAddress = null, int port = 0)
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
                    $"Bind address '{resolvedBind}' must be wildcard, loopback, or a private LAN address.",
                    nameof(bindAddress));
            }

            string normalizedLayout = string.IsNullOrWhiteSpace(initialLayoutJson) ? "{}" : initialLayoutJson;
            string layoutSha = ComputeUtf8Sha256Hex(normalizedLayout);

            Stop();

            lock (m_SessionGate)
            {
                ThrowIfDisposed();

                var listener = new TcpListener(resolvedBind, port);
                listener.Start();

                int boundPort = ((IPEndPoint)listener.LocalEndpoint).Port;
                string displayHost = FormatBindDisplayEndpoint(resolvedBind, boundPort);
                var cts = new CancellationTokenSource();
                long sessionGen = ++m_SessionGeneration;

                m_Mode = ClubVisitMode.Hosting;
                m_Listener = listener;
                m_ListeningPort = boundPort;
                m_HostEndpointDisplay = displayHost;
                m_ConnectedEndpointText = displayHost;
                m_CurrentHostedLayoutJson = normalizedLayout;
                m_CurrentHostedLayoutSha256 = layoutSha;
                m_HostPeerId = m_LocalPeerId;
                m_SessionCts = cts;

                _ = Task.Run(() => AcceptLoopAsync(listener, sessionGen, cts.Token));
                return boundPort;
            }
        }

        /// <summary>
        /// Updates the hosted room layout snapshot, recomputes its UTF-8 SHA-256 hash,
        /// and broadcasts a <c>layout_snapshot</c> frame asynchronously to every connected guest.
        /// </summary>
        public void UpdateHostedLayout(string layoutJson)
        {
            if (m_Disposed)
            {
                return;
            }

            string normalized = string.IsNullOrWhiteSpace(layoutJson) ? "{}" : layoutJson;
            string sha = ComputeUtf8Sha256Hex(normalized);

            PeerSession[] targets;
            CancellationToken token;
            byte[] frameBytes;

            lock (m_SessionGate)
            {
                m_CurrentHostedLayoutJson = normalized;
                m_CurrentHostedLayoutSha256 = sha;

                if (m_Mode != ClubVisitMode.Hosting || m_Peers.Count == 0 || m_SessionCts == null)
                {
                    return;
                }

                var envelope = new ClubVisitWireEnvelope
                {
                    protocolVersion = ProtocolVersion,
                    type = MsgLayoutSnapshot,
                    peerId = m_LocalPeerId,
                    layoutJson = normalized,
                    layoutSha256 = sha
                };

                if (!TryBuildFrameBytes(envelope, m_Labels.maxFrameBytes, out frameBytes))
                {
                    Debug.LogWarning("[ClubStudioVisitService] Hosted layout snapshot exceeded maxFrameBytes and was not broadcast.");
                    return;
                }

                targets = m_Peers.ToArray();
                token = m_SessionCts.Token;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                PeerSession peer = targets[i];
                _ = SendFrameAsync(peer, frameBytes, isEphemeral: false, m_Labels.ioTimeoutMs, token);
            }
        }

        /// <summary>
        /// Broadcasts the local player's latest avatar pose, emote, and facial expression to active peers
        /// without blocking the Unity main thread.
        /// </summary>
        public void BroadcastLocalAvatarState(ClubVisitAvatarState localState)
        {
            if (m_Disposed || localState == null)
            {
                return;
            }

            ClubVisitAvatarState sanitized = SanitizeAvatarState(localState, m_LocalPeerId);
            PeerSession[] targets;
            CancellationToken token;

            lock (m_SessionGate)
            {
                m_LastLocalAvatar = sanitized;
                if (m_Mode == ClubVisitMode.Offline || m_Peers.Count == 0 || m_SessionCts == null)
                {
                    return;
                }

                targets = m_Peers.ToArray();
                token = m_SessionCts.Token;
            }

            ClubVisitWireEnvelope envelope = BuildAvatarEnvelope(MsgAvatarState, sanitized);
            if (!TryBuildFrameBytes(envelope, m_Labels.maxFrameBytes, out byte[] frameBytes))
            {
                return;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                PeerSession peer = targets[i];
                _ = SendFrameAsync(peer, frameBytes, isEphemeral: true, m_Labels.ioTimeoutMs, token);
            }
        }

        /// <summary>
        /// Sanitizes and broadcasts a quick-chat bubble frame asynchronously to all connected peers
        /// (host pushes directly to guests; guest sends to host which relays to all other guests).
        /// </summary>
        public void BroadcastChatBubble(int phraseIndex, string text, string displayName = null)
        {
            if (m_Disposed)
            {
                return;
            }

            string sanitizedText = SanitizeChatText(text, MaxChatTextChars);
            if (string.IsNullOrEmpty(sanitizedText))
            {
                return;
            }

            PeerSession[] targets;
            CancellationToken token;
            string resolvedDisplayName;

            lock (m_SessionGate)
            {
                if (m_Mode == ClubVisitMode.Offline || m_Peers.Count == 0 || m_SessionCts == null)
                {
                    return;
                }

                resolvedDisplayName = !string.IsNullOrWhiteSpace(displayName)
                    ? TruncateClean(displayName, MaxDisplayNameChars)
                    : (m_LastLocalAvatar != null ? TruncateClean(m_LastLocalAvatar.displayName, MaxDisplayNameChars) : string.Empty);

                targets = m_Peers.ToArray();
                token = m_SessionCts.Token;
            }

            var envelope = new ClubVisitWireEnvelope
            {
                protocolVersion = ProtocolVersion,
                type = MsgChatBubble,
                peerId = m_LocalPeerId,
                displayName = resolvedDisplayName,
                phraseIndex = phraseIndex,
                chatText = sanitizedText
            };

            if (!TryBuildFrameBytes(envelope, m_Labels.maxFrameBytes, out byte[] frameBytes))
            {
                return;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                PeerSession peer = targets[i];
                _ = SendFrameAsync(peer, frameBytes, isEphemeral: false, m_Labels.ioTimeoutMs, token);
            }
        }

        /// <summary>
        /// Validates and registers a host-side DIY package offer for automatic LAN P2P transfer,
        /// advertising it immediately to all currently connected guests and storing it for future arrivals.
        /// </summary>
        public void AdvertiseHostedDiyOffer(ClubVisitDiyAssetOffer offer)
        {
            if (m_Disposed || offer == null)
            {
                return;
            }

            string slug = SanitizeDiySlug(offer.slug);
            string kind = TruncateClean(offer.kind, MaxDiyKindChars).ToLowerInvariant();
            string sha = offer.sha256Hex != null ? offer.sha256Hex.Trim() : string.Empty;
            int syncPort = offer.diyPeerSyncPort;

            if (string.IsNullOrEmpty(slug) ||
                string.IsNullOrEmpty(kind) ||
                syncPort < 1 || syncPort > 65535 ||
                !Sha256HexPattern.IsMatch(sha))
            {
                return;
            }

            var sanitized = new ClubVisitDiyAssetOffer
            {
                senderPeerId = m_LocalPeerId,
                slug = slug,
                kind = kind,
                displayName = TruncateClean(string.IsNullOrWhiteSpace(offer.displayName) ? slug : offer.displayName, MaxDisplayNameChars),
                sha256Hex = sha,
                diyPeerSyncPort = syncPort
            };

            PeerSession[] targets;
            CancellationToken token;

            lock (m_SessionGate)
            {
                if (m_Mode != ClubVisitMode.Hosting || m_SessionCts == null)
                {
                    return;
                }

                m_HostedDiyOffers[kind + ":" + slug] = sanitized;
                if (m_Peers.Count == 0)
                {
                    return;
                }

                targets = m_Peers.ToArray();
                token = m_SessionCts.Token;
            }

            ClubVisitWireEnvelope envelope = BuildDiyOfferEnvelope(sanitized);
            if (!TryBuildFrameBytes(envelope, m_Labels.maxFrameBytes, out byte[] frameBytes))
            {
                return;
            }

            for (int i = 0; i < targets.Length; i++)
            {
                PeerSession peer = targets[i];
                _ = SendFrameAsync(peer, frameBytes, isEphemeral: false, m_Labels.ioTimeoutMs, token);
            }
        }

        /// <summary>
        /// Connects as a visiting guest to a LAN host endpoint, performs strict LAN IP checks before socket creation,
        /// sends <c>hello</c>, validates the initial <c>layout_snapshot</c> SHA-256 before trusting it, and starts
        /// the background reader loop for live layout and avatar updates.
        /// </summary>
        public async Task<ClubVisitConnectResult> ConnectToHostAsync(
            IPEndPoint hostEndpoint,
            ClubVisitAvatarState initialAvatar,
            CancellationToken ct = default)
        {
            ThrowIfDisposed();

            if (hostEndpoint == null)
            {
                return ClubVisitConnectResult.Failure(ErrorInvalidEndpoint, m_Labels.errInvalidEndpoint);
            }

            // Fail closed BEFORE touching TcpClient or opening any socket.
            if (!IsAllowedLanAddress(hostEndpoint.Address))
            {
                return ClubVisitConnectResult.Failure(ErrorNonLanEndpointRejected, m_Labels.errNonLanEndpoint);
            }

            if (hostEndpoint.Port < 1 || hostEndpoint.Port > 65535)
            {
                return ClubVisitConnectResult.Failure(ErrorInvalidEndpoint, m_Labels.errInvalidEndpoint);
            }

            Stop();

            ClubVisitAvatarState helloAvatar = SanitizeAvatarState(initialAvatar ?? new ClubVisitAvatarState(), m_LocalPeerId);
            int connectTimeoutMs = m_Labels.connectTimeoutMs;
            int ioTimeoutMs = m_Labels.ioTimeoutMs;
            int maxFrameBytes = m_Labels.maxFrameBytes;

            var tcpClient = new TcpClient(hostEndpoint.AddressFamily);
            tcpClient.NoDelay = true;
            tcpClient.ReceiveTimeout = ioTimeoutMs;
            tcpClient.SendTimeout = ioTimeoutMs;

            bool ownershipTransferred = false;
            try
            {
                ClubVisitConnectResult connectFailure = await ConnectWithTimeoutAsync(
                    tcpClient,
                    hostEndpoint,
                    connectTimeoutMs,
                    ct).ConfigureAwait(false);
                if (connectFailure != null)
                {
                    return connectFailure;
                }

                if (!(tcpClient.Client?.RemoteEndPoint is IPEndPoint remoteEp) ||
                    !IsAllowedLanAddress(remoteEp.Address))
                {
                    return ClubVisitConnectResult.Failure(ErrorNonLanEndpointRejected, m_Labels.errNonLanEndpoint);
                }

                NetworkStream stream = tcpClient.GetStream();
                ClubVisitWireEnvelope helloEnvelope = BuildAvatarEnvelope(MsgHello, helloAvatar);
                if (!TryBuildFrameBytes(helloEnvelope, maxFrameBytes, out byte[] helloFrame))
                {
                    return ClubVisitConnectResult.Failure(ErrorFrameTooLarge, m_Labels.errProtocolError);
                }

                await WriteExactBytesAsync(tcpClient, stream, helloFrame, ioTimeoutMs, ct).ConfigureAwait(false);
                await FlushWithTimeoutAsync(tcpClient, stream, ioTimeoutMs, ct).ConfigureAwait(false);

                ClubVisitWireEnvelope firstEnvelope = await ReadEnvelopeAsync(
                    tcpClient,
                    stream,
                    maxFrameBytes,
                    headerTimeoutMs: ioTimeoutMs,
                    bodyTimeoutMs: ioTimeoutMs,
                    ct).ConfigureAwait(false);

                if (firstEnvelope == null)
                {
                    return ClubVisitConnectResult.Failure(ErrorProtocolError, m_Labels.errProtocolError);
                }

                if (string.Equals(firstEnvelope.type, MsgError, StringComparison.Ordinal))
                {
                    string remoteCode = !string.IsNullOrWhiteSpace(firstEnvelope.errorCode)
                        ? firstEnvelope.errorCode.Trim()
                        : ErrorProtocolError;
                    string remoteMsg = !string.IsNullOrWhiteSpace(firstEnvelope.errorMessage)
                        ? firstEnvelope.errorMessage.Trim()
                        : FormatErrorCodeMessage(remoteCode);
                    return ClubVisitConnectResult.Failure(remoteCode, remoteMsg);
                }

                if (firstEnvelope.protocolVersion != ProtocolVersion ||
                    !string.Equals(firstEnvelope.type, MsgLayoutSnapshot, StringComparison.Ordinal))
                {
                    return ClubVisitConnectResult.Failure(ErrorProtocolError, m_Labels.errProtocolError);
                }

                string rawLayoutJson = firstEnvelope.layoutJson ?? string.Empty;
                if (!VerifyLayoutSnapshotHash(rawLayoutJson, firstEnvelope.layoutSha256, out string verifiedSha))
                {
                    return ClubVisitConnectResult.Failure(ErrorLayoutHashMismatch, m_Labels.errLayoutHashMismatch);
                }

                var snapshot = new ClubVisitLayoutSnapshot
                {
                    layoutJson = rawLayoutJson,
                    layoutSha256 = verifiedSha,
                    senderPeerId = TruncateClean(firstEnvelope.peerId, MaxPeerIdChars)
                };

                string endpointText = FormatEndpoint(hostEndpoint);
                PeerSession hostSession;
                CancellationToken sessionToken;
                long sessionGen;

                lock (m_SessionGate)
                {
                    if (m_Disposed || ct.IsCancellationRequested)
                    {
                        return ClubVisitConnectResult.Failure(
                            ErrorNetworkError,
                            string.Format(CultureInfo.InvariantCulture, m_Labels.errConnectionFailedFormat, "Cancelled"));
                    }

                    hostSession = new PeerSession(tcpClient)
                    {
                        PeerId = snapshot.senderPeerId
                    };

                    var cts = new CancellationTokenSource();
                    sessionGen = ++m_SessionGeneration;
                    m_Mode = ClubVisitMode.Visiting;
                    m_ConnectedHostAddress = hostEndpoint.Address;
                    m_ConnectedEndpointText = endpointText;
                    m_HostEndpointDisplay = string.Empty;
                    m_ListeningPort = 0;
                    m_HostPeerId = snapshot.senderPeerId;
                    m_LastLocalAvatar = helloAvatar;
                    m_SessionCts = cts;
                    m_Peers.Add(hostSession);
                    DrainQueue(m_PendingLayoutSnapshots);
                    DrainQueue(m_IncomingChatBubbles);
                    DrainQueue(m_PendingDiyOffers);
                    m_PendingLayoutSnapshots.Enqueue(snapshot);
                    sessionToken = cts.Token;
                    ownershipTransferred = true;
                }

                _ = Task.Run(() => GuestReadLoopAsync(hostSession, sessionGen, sessionToken));

                string connectedToast = string.Format(
                    CultureInfo.InvariantCulture,
                    m_Labels.toastGuestConnectedFormat,
                    endpointText);
                return ClubVisitConnectResult.Success(connectedToast, snapshot);
            }
            catch (FrameTooLargeException)
            {
                return ClubVisitConnectResult.Failure(ErrorFrameTooLarge, m_Labels.errProtocolError);
            }
            catch (InvalidDataException)
            {
                return ClubVisitConnectResult.Failure(ErrorProtocolError, m_Labels.errProtocolError);
            }
            catch (TimeoutException ex)
            {
                return ClubVisitConnectResult.Failure(
                    ErrorNetworkError,
                    string.Format(CultureInfo.InvariantCulture, m_Labels.errConnectionFailedFormat, ex.Message));
            }
            catch (OperationCanceledException)
            {
                return ClubVisitConnectResult.Failure(
                    ErrorNetworkError,
                    string.Format(CultureInfo.InvariantCulture, m_Labels.errConnectionFailedFormat, "Cancelled"));
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                return ClubVisitConnectResult.Failure(
                    ErrorNetworkError,
                    string.Format(CultureInfo.InvariantCulture, m_Labels.errConnectionFailedFormat, ex.Message));
            }
            finally
            {
                if (!ownershipTransferred)
                {
                    SafeCloseClient(tcpClient);
                }
            }
        }

        /// <summary>
        /// Stops any active host listener or guest connection, cancels background loops, closes all sockets,
        /// and clears all remote peer state.
        /// </summary>
        public void Stop()
        {
            TcpListener listenerToStop;
            CancellationTokenSource ctsToCancel;
            PeerSession[] peersToClose;

            lock (m_SessionGate)
            {
                m_SessionGeneration++;
                m_Mode = ClubVisitMode.Offline;
                m_ListeningPort = 0;
                m_ConnectedHostAddress = null;
                m_HostEndpointDisplay = string.Empty;
                m_ConnectedEndpointText = string.Empty;
                m_HostPeerId = string.Empty;

                listenerToStop = m_Listener;
                m_Listener = null;

                ctsToCancel = m_SessionCts;
                m_SessionCts = null;

                peersToClose = m_Peers.ToArray();
                m_Peers.Clear();
                m_RemoteAvatars.Clear();
                m_HostedDiyOffers.Clear();
                DrainQueue(m_PendingLayoutSnapshots);
                DrainQueue(m_IncomingChatBubbles);
                DrainQueue(m_PendingDiyOffers);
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
                    Debug.LogWarning($"[ClubStudioVisitService] Socket warning stopping listener: {ex.Message}");
                }
            }

            for (int i = 0; i < peersToClose.Length; i++)
            {
                peersToClose[i].CloseQuietly();
            }
        }

        public bool TryDequeueLayoutSnapshot(out ClubVisitLayoutSnapshot snapshot)
        {
            return m_PendingLayoutSnapshots.TryDequeue(out snapshot);
        }

        public bool TryDequeueIncomingChatBubble(out ClubVisitChatBubble bubble)
        {
            return m_IncomingChatBubbles.TryDequeue(out bubble);
        }

        public bool TryDequeueDiyOffer(out ClubVisitDiyAssetOffer offer)
        {
            return m_PendingDiyOffers.TryDequeue(out offer);
        }

        public void CopyRemoteAvatars(List<ClubVisitAvatarState> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            lock (m_SessionGate)
            {
                if (m_Mode == ClubVisitMode.Offline || m_RemoteAvatars.Count == 0)
                {
                    return;
                }

                foreach (var kv in m_RemoteAvatars)
                {
                    if (kv.Value != null)
                    {
                        destination.Add(kv.Value.Clone());
                    }
                }
            }
        }

        public bool TryDequeueStatusEvent(out string message, out bool isError)
        {
            if (m_StatusEvents.TryDequeue(out var ev))
            {
                message = ev.Message;
                isError = ev.IsError;
                return true;
            }

            message = string.Empty;
            isError = false;
            return false;
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            Stop();
        }

        async Task AcceptLoopAsync(TcpListener listener, long sessionGen, CancellationToken serverToken)
        {
            while (!serverToken.IsCancellationRequested)
            {
                TcpClient accepted;
                try
                {
                    accepted = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException)
                {
                    break;
                }

                if (!(accepted.Client?.RemoteEndPoint is IPEndPoint remoteEp) ||
                    !IsAllowedLanAddress(remoteEp.Address))
                {
                    SafeCloseClient(accepted);
                    continue;
                }

                bool stillActive;
                bool roomFull;
                lock (m_SessionGate)
                {
                    stillActive = !serverToken.IsCancellationRequested &&
                                  m_SessionGeneration == sessionGen &&
                                  m_Mode == ClubVisitMode.Hosting &&
                                  m_Listener == listener;
                    roomFull = m_Peers.Count >= m_Labels.maxGuests;
                }

                if (!stillActive)
                {
                    SafeCloseClient(accepted);
                    continue;
                }

                if (roomFull)
                {
                    _ = RejectRoomFullAsync(accepted, serverToken);
                    continue;
                }

                _ = HandleHostGuestAsync(accepted, sessionGen, serverToken);
            }
        }

        async Task RejectRoomFullAsync(TcpClient client, CancellationToken ct)
        {
            try
            {
                client.NoDelay = true;
                NetworkStream stream = client.GetStream();
                var errEnv = new ClubVisitWireEnvelope
                {
                    protocolVersion = ProtocolVersion,
                    type = MsgError,
                    peerId = m_LocalPeerId,
                    errorCode = ErrorRoomFull,
                    errorMessage = !string.IsNullOrWhiteSpace(m_Labels.errRoomFull)
                        ? m_Labels.errRoomFull
                        : ErrorRoomFull
                };

                if (TryBuildFrameBytes(errEnv, m_Labels.maxFrameBytes, out byte[] frame))
                {
                    await WriteExactBytesAsync(client, stream, frame, m_Labels.ioTimeoutMs, ct).ConfigureAwait(false);
                    await FlushWithTimeoutAsync(client, stream, m_Labels.ioTimeoutMs, ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (
                ex is IOException or SocketException or ObjectDisposedException or TimeoutException or OperationCanceledException)
            {
                // Best-effort rejection notice.
            }
            finally
            {
                SafeCloseClient(client);
            }
        }

        async Task HandleHostGuestAsync(TcpClient client, long sessionGen, CancellationToken serverToken)
        {
            PeerSession session = null;
            string registeredPeerId = string.Empty;
            int ioTimeoutMs = m_Labels.ioTimeoutMs;
            int maxFrameBytes = m_Labels.maxFrameBytes;

            try
            {
                client.NoDelay = true;
                client.ReceiveTimeout = ioTimeoutMs;
                client.SendTimeout = ioTimeoutMs;

                session = new PeerSession(client);

                ClubVisitWireEnvelope hello = await ReadEnvelopeAsync(
                    client,
                    session.Stream,
                    maxFrameBytes,
                    headerTimeoutMs: ioTimeoutMs,
                    bodyTimeoutMs: ioTimeoutMs,
                    serverToken).ConfigureAwait(false);

                if (hello == null ||
                    hello.protocolVersion != ProtocolVersion ||
                    !string.Equals(hello.type, MsgHello, StringComparison.Ordinal))
                {
                    await SendHostErrorAndCloseAsync(session, ErrorProtocolError, m_Labels.errProtocolError, serverToken)
                        .ConfigureAwait(false);
                    return;
                }

                string layoutJson;
                string layoutSha;
                ClubVisitAvatarState hostAvatarSnapshot;
                List<ClubVisitAvatarState> existingGuestAvatars;
                List<ClubVisitDiyAssetOffer> hostedDiyOffers;
                List<PeerSession> otherGuests;
                ClubVisitAvatarState guestInitialAvatar;

                lock (m_SessionGate)
                {
                    if (serverToken.IsCancellationRequested ||
                        m_SessionGeneration != sessionGen ||
                        m_Mode != ClubVisitMode.Hosting)
                    {
                        return;
                    }

                    if (m_Peers.Count >= m_Labels.maxGuests)
                    {
                        layoutJson = null;
                        layoutSha = null;
                        hostAvatarSnapshot = null;
                        existingGuestAvatars = null;
                        hostedDiyOffers = null;
                        otherGuests = null;
                        guestInitialAvatar = null;
                    }
                    else
                    {
                        registeredPeerId = ResolveUniqueGuestPeerIdLocked(hello.peerId);
                        session.PeerId = registeredPeerId;
                        guestInitialAvatar = ExtractAvatarFromEnvelope(hello, registeredPeerId);

                        otherGuests = new List<PeerSession>(m_Peers);
                        existingGuestAvatars = new List<ClubVisitAvatarState>(m_RemoteAvatars.Count);
                        foreach (var kv in m_RemoteAvatars)
                        {
                            if (kv.Value != null)
                            {
                                existingGuestAvatars.Add(kv.Value.Clone());
                            }
                        }

                        hostedDiyOffers = new List<ClubVisitDiyAssetOffer>(m_HostedDiyOffers.Count);
                        foreach (var kv in m_HostedDiyOffers)
                        {
                            if (kv.Value != null)
                            {
                                hostedDiyOffers.Add(kv.Value);
                            }
                        }

                        m_Peers.Add(session);
                        m_RemoteAvatars[registeredPeerId] = guestInitialAvatar.Clone();

                        layoutJson = m_CurrentHostedLayoutJson;
                        layoutSha = m_CurrentHostedLayoutSha256;
                        hostAvatarSnapshot = m_LastLocalAvatar?.Clone();
                    }
                }

                if (layoutJson == null)
                {
                    await SendHostErrorAndCloseAsync(
                        session,
                        ErrorRoomFull,
                        !string.IsNullOrWhiteSpace(m_Labels.errRoomFull) ? m_Labels.errRoomFull : ErrorRoomFull,
                        serverToken).ConfigureAwait(false);
                    return;
                }

                // Send verified initial layout_snapshot to the newly connected guest.
                var layoutEnv = new ClubVisitWireEnvelope
                {
                    protocolVersion = ProtocolVersion,
                    type = MsgLayoutSnapshot,
                    peerId = m_LocalPeerId,
                    layoutJson = layoutJson,
                    layoutSha256 = layoutSha
                };

                if (!TryBuildFrameBytes(layoutEnv, maxFrameBytes, out byte[] layoutFrame))
                {
                    await SendHostErrorAndCloseAsync(session, ErrorFrameTooLarge, m_Labels.errProtocolError, serverToken)
                        .ConfigureAwait(false);
                    return;
                }

                await SendFrameAsync(session, layoutFrame, isEphemeral: false, ioTimeoutMs, serverToken)
                    .ConfigureAwait(false);

                // Send host's current avatar state and other guests' states so the newcomer sees everyone immediately.
                if (hostAvatarSnapshot != null &&
                    TryBuildFrameBytes(BuildAvatarEnvelope(MsgAvatarState, hostAvatarSnapshot), maxFrameBytes, out byte[] hostAvatarFrame))
                {
                    await SendFrameAsync(session, hostAvatarFrame, isEphemeral: false, ioTimeoutMs, serverToken)
                        .ConfigureAwait(false);
                }

                for (int i = 0; i < existingGuestAvatars.Count; i++)
                {
                    if (TryBuildFrameBytes(BuildAvatarEnvelope(MsgAvatarState, existingGuestAvatars[i]), maxFrameBytes, out byte[] peerFrame))
                    {
                        await SendFrameAsync(session, peerFrame, isEphemeral: false, ioTimeoutMs, serverToken)
                            .ConfigureAwait(false);
                    }
                }

                // Send every currently active hosted DIY asset offer so the newcomer auto-syncs host DIY models.
                for (int i = 0; i < hostedDiyOffers.Count; i++)
                {
                    if (TryBuildFrameBytes(BuildDiyOfferEnvelope(hostedDiyOffers[i]), maxFrameBytes, out byte[] offerFrame))
                    {
                        await SendFrameAsync(session, offerFrame, isEphemeral: false, ioTimeoutMs, serverToken)
                            .ConfigureAwait(false);
                    }
                }

                // Announce this newly joined guest to all other online guests.
                if (otherGuests.Count > 0 &&
                    TryBuildFrameBytes(BuildAvatarEnvelope(MsgAvatarState, guestInitialAvatar), maxFrameBytes, out byte[] joinFrame))
                {
                    for (int i = 0; i < otherGuests.Count; i++)
                    {
                        _ = SendFrameAsync(otherGuests[i], joinFrame, isEphemeral: true, ioTimeoutMs, serverToken);
                    }
                }

                // Continuous receive loop for guest avatar updates and goodbye.
                while (!serverToken.IsCancellationRequested && !session.Closed)
                {
                    ClubVisitWireEnvelope incoming = await ReadEnvelopeAsync(
                        client,
                        session.Stream,
                        maxFrameBytes,
                        headerTimeoutMs: Timeout.Infinite,
                        bodyTimeoutMs: ioTimeoutMs,
                        serverToken).ConfigureAwait(false);

                    if (incoming == null)
                    {
                        break;
                    }

                    if (incoming.protocolVersion != ProtocolVersion)
                    {
                        break;
                    }

                    if (string.Equals(incoming.type, MsgGoodbye, StringComparison.Ordinal))
                    {
                        break;
                    }

                    if (string.Equals(incoming.type, MsgAvatarState, StringComparison.Ordinal))
                    {
                        ClubVisitAvatarState updated = ExtractAvatarFromEnvelope(incoming, registeredPeerId);
                        PeerSession[] relayTargets = null;

                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Hosting)
                            {
                                break;
                            }

                            m_RemoteAvatars[registeredPeerId] = updated;
                            if (m_Peers.Count > 1)
                            {
                                var list = new List<PeerSession>(m_Peers.Count - 1);
                                for (int i = 0; i < m_Peers.Count; i++)
                                {
                                    if (!ReferenceEquals(m_Peers[i], session))
                                    {
                                        list.Add(m_Peers[i]);
                                    }
                                }

                                relayTargets = list.ToArray();
                            }
                        }

                        if (relayTargets != null &&
                            relayTargets.Length > 0 &&
                            TryBuildFrameBytes(BuildAvatarEnvelope(MsgAvatarState, updated), maxFrameBytes, out byte[] relayFrame))
                        {
                            for (int i = 0; i < relayTargets.Length; i++)
                            {
                                _ = SendFrameAsync(relayTargets[i], relayFrame, isEphemeral: true, ioTimeoutMs, serverToken);
                            }
                        }
                    }
                    else if (string.Equals(incoming.type, MsgChatBubble, StringComparison.Ordinal))
                    {
                        string sanitizedText = SanitizeChatText(incoming.chatText, MaxChatTextChars);
                        if (string.IsNullOrEmpty(sanitizedText))
                        {
                            continue;
                        }

                        string senderDisplay = TruncateClean(incoming.displayName, MaxDisplayNameChars);
                        PeerSession[] relayTargets = null;

                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Hosting)
                            {
                                break;
                            }

                            if (string.IsNullOrEmpty(senderDisplay) &&
                                m_RemoteAvatars.TryGetValue(registeredPeerId, out ClubVisitAvatarState knownAvatar) &&
                                knownAvatar != null)
                            {
                                senderDisplay = TruncateClean(knownAvatar.displayName, MaxDisplayNameChars);
                            }

                            if (m_Peers.Count > 1)
                            {
                                var list = new List<PeerSession>(m_Peers.Count - 1);
                                for (int i = 0; i < m_Peers.Count; i++)
                                {
                                    if (!ReferenceEquals(m_Peers[i], session))
                                    {
                                        list.Add(m_Peers[i]);
                                    }
                                }

                                relayTargets = list.ToArray();
                            }
                        }

                        m_IncomingChatBubbles.Enqueue(new ClubVisitChatBubble
                        {
                            peerId = registeredPeerId,
                            displayName = senderDisplay,
                            phraseIndex = incoming.phraseIndex,
                            text = sanitizedText
                        });

                        if (relayTargets != null && relayTargets.Length > 0)
                        {
                            var relayEnv = new ClubVisitWireEnvelope
                            {
                                protocolVersion = ProtocolVersion,
                                type = MsgChatBubble,
                                peerId = registeredPeerId,
                                displayName = senderDisplay,
                                phraseIndex = incoming.phraseIndex,
                                chatText = sanitizedText
                            };

                            if (TryBuildFrameBytes(relayEnv, maxFrameBytes, out byte[] relayFrame))
                            {
                                for (int i = 0; i < relayTargets.Length; i++)
                                {
                                    _ = SendFrameAsync(relayTargets[i], relayFrame, isEphemeral: false, ioTimeoutMs, serverToken);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) when (
                ex is OperationCanceledException ||
                ex is TimeoutException ||
                ex is FrameTooLargeException ||
                ex is InvalidDataException ||
                ex is IOException ||
                ex is SocketException ||
                ex is ObjectDisposedException)
            {
                // Guest disconnected or sent invalid frame; handled in finally cleanup.
            }
            finally
            {
                PeerSession[] remainingGuests = null;
                lock (m_SessionGate)
                {
                    if (m_SessionGeneration == sessionGen && session != null)
                    {
                        m_Peers.Remove(session);
                        if (!string.IsNullOrEmpty(registeredPeerId))
                        {
                            m_RemoteAvatars.Remove(registeredPeerId);
                            if (m_Peers.Count > 0)
                            {
                                remainingGuests = m_Peers.ToArray();
                            }
                        }
                    }
                }

                if (session != null)
                {
                    session.CloseQuietly();
                }
                else
                {
                    SafeCloseClient(client);
                }

                if (remainingGuests != null &&
                    !string.IsNullOrEmpty(registeredPeerId) &&
                    !serverToken.IsCancellationRequested)
                {
                    var bye = new ClubVisitWireEnvelope
                    {
                        protocolVersion = ProtocolVersion,
                        type = MsgGoodbye,
                        peerId = registeredPeerId
                    };

                    if (TryBuildFrameBytes(bye, maxFrameBytes, out byte[] byeFrame))
                    {
                        for (int i = 0; i < remainingGuests.Length; i++)
                        {
                            _ = SendFrameAsync(remainingGuests[i], byeFrame, isEphemeral: false, ioTimeoutMs, serverToken);
                        }
                    }
                }
            }
        }

        async Task GuestReadLoopAsync(PeerSession hostSession, long sessionGen, CancellationToken sessionToken)
        {
            int ioTimeoutMs = m_Labels.ioTimeoutMs;
            int maxFrameBytes = m_Labels.maxFrameBytes;
            bool reportedError = false;

            try
            {
                while (!sessionToken.IsCancellationRequested && !hostSession.Closed)
                {
                    ClubVisitWireEnvelope env = await ReadEnvelopeAsync(
                        hostSession.Client,
                        hostSession.Stream,
                        maxFrameBytes,
                        headerTimeoutMs: Timeout.Infinite,
                        bodyTimeoutMs: ioTimeoutMs,
                        sessionToken).ConfigureAwait(false);

                    if (env == null)
                    {
                        break;
                    }

                    if (env.protocolVersion != ProtocolVersion)
                    {
                        m_StatusEvents.Enqueue((m_Labels.errProtocolError, true));
                        reportedError = true;
                        break;
                    }

                    if (string.Equals(env.type, MsgLayoutSnapshot, StringComparison.Ordinal))
                    {
                        string rawLayoutJson = env.layoutJson ?? string.Empty;
                        if (!VerifyLayoutSnapshotHash(rawLayoutJson, env.layoutSha256, out string verifiedSha))
                        {
                            m_StatusEvents.Enqueue((m_Labels.errLayoutHashMismatch, true));
                            reportedError = true;
                            break;
                        }

                        var snapshot = new ClubVisitLayoutSnapshot
                        {
                            layoutJson = rawLayoutJson,
                            layoutSha256 = verifiedSha,
                            senderPeerId = TruncateClean(env.peerId, MaxPeerIdChars)
                        };

                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Visiting)
                            {
                                break;
                            }

                            m_PendingLayoutSnapshots.Enqueue(snapshot);
                        }
                    }
                    else if (string.Equals(env.type, MsgAvatarState, StringComparison.Ordinal))
                    {
                        string senderId = TruncateClean(env.peerId, MaxPeerIdChars);
                        if (string.IsNullOrEmpty(senderId) || string.Equals(senderId, m_LocalPeerId, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        ClubVisitAvatarState remoteState = ExtractAvatarFromEnvelope(env, senderId);
                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Visiting)
                            {
                                break;
                            }

                            m_RemoteAvatars[senderId] = remoteState;
                        }
                    }
                    else if (string.Equals(env.type, MsgChatBubble, StringComparison.Ordinal))
                    {
                        string senderId = TruncateClean(env.peerId, MaxPeerIdChars);
                        if (string.IsNullOrEmpty(senderId) || string.Equals(senderId, m_LocalPeerId, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        string sanitizedText = SanitizeChatText(env.chatText, MaxChatTextChars);
                        if (string.IsNullOrEmpty(sanitizedText))
                        {
                            continue;
                        }

                        string senderDisplay = TruncateClean(env.displayName, MaxDisplayNameChars);
                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Visiting)
                            {
                                break;
                            }

                            if (string.IsNullOrEmpty(senderDisplay) &&
                                m_RemoteAvatars.TryGetValue(senderId, out ClubVisitAvatarState knownAvatar) &&
                                knownAvatar != null)
                            {
                                senderDisplay = TruncateClean(knownAvatar.displayName, MaxDisplayNameChars);
                            }

                            m_IncomingChatBubbles.Enqueue(new ClubVisitChatBubble
                            {
                                peerId = senderId,
                                displayName = senderDisplay,
                                phraseIndex = env.phraseIndex,
                                text = sanitizedText
                            });
                        }
                    }
                    else if (string.Equals(env.type, MsgDiyOffer, StringComparison.Ordinal))
                    {
                        string slug = SanitizeDiySlug(env.diySlug);
                        string kind = TruncateClean(env.diyKind, MaxDiyKindChars).ToLowerInvariant();
                        string sha = env.diySha256 != null ? env.diySha256.Trim() : string.Empty;
                        int syncPort = env.diyPeerSyncPort;

                        if (string.IsNullOrEmpty(slug) ||
                            string.IsNullOrEmpty(kind) ||
                            syncPort < 1 || syncPort > 65535 ||
                            !Sha256HexPattern.IsMatch(sha))
                        {
                            continue;
                        }

                        var offer = new ClubVisitDiyAssetOffer
                        {
                            senderPeerId = TruncateClean(env.peerId, MaxPeerIdChars),
                            slug = slug,
                            kind = kind,
                            displayName = TruncateClean(string.IsNullOrWhiteSpace(env.displayName) ? slug : env.displayName, MaxDisplayNameChars),
                            sha256Hex = sha,
                            diyPeerSyncPort = syncPort
                        };

                        lock (m_SessionGate)
                        {
                            if (m_SessionGeneration != sessionGen || m_Mode != ClubVisitMode.Visiting)
                            {
                                break;
                            }

                            m_PendingDiyOffers.Enqueue(offer);
                        }
                    }
                    else if (string.Equals(env.type, MsgGoodbye, StringComparison.Ordinal))
                    {
                        string leavingPeerId = TruncateClean(env.peerId, MaxPeerIdChars);
                        bool hostLeaving;
                        lock (m_SessionGate)
                        {
                            hostLeaving = string.IsNullOrEmpty(leavingPeerId) ||
                                          string.Equals(leavingPeerId, m_HostPeerId, StringComparison.Ordinal);
                            if (!hostLeaving)
                            {
                                m_RemoteAvatars.Remove(leavingPeerId);
                            }
                        }

                        if (hostLeaving)
                        {
                            break;
                        }
                    }
                    else if (string.Equals(env.type, MsgError, StringComparison.Ordinal))
                    {
                        string msg = !string.IsNullOrWhiteSpace(env.errorMessage)
                            ? env.errorMessage.Trim()
                            : FormatErrorCodeMessage(env.errorCode);
                        m_StatusEvents.Enqueue((msg, true));
                        reportedError = true;
                        break;
                    }
                }
            }
            catch (FrameTooLargeException)
            {
                if (!sessionToken.IsCancellationRequested)
                {
                    m_StatusEvents.Enqueue((m_Labels.errProtocolError, true));
                    reportedError = true;
                }
            }
            catch (InvalidDataException)
            {
                if (!sessionToken.IsCancellationRequested)
                {
                    m_StatusEvents.Enqueue((m_Labels.errProtocolError, true));
                    reportedError = true;
                }
            }
            catch (Exception ex) when (
                ex is OperationCanceledException ||
                ex is TimeoutException ||
                ex is IOException ||
                ex is SocketException ||
                ex is ObjectDisposedException)
            {
                // Host socket closed or network dropped; cleaned up in finally.
            }
            finally
            {
                bool transitionedOffline = false;
                CancellationTokenSource ctsToDispose = null;

                lock (m_SessionGate)
                {
                    if (m_SessionGeneration == sessionGen && m_Mode == ClubVisitMode.Visiting)
                    {
                        m_Mode = ClubVisitMode.Offline;
                        m_ConnectedHostAddress = null;
                        m_ConnectedEndpointText = string.Empty;
                        m_HostPeerId = string.Empty;
                        m_Peers.Clear();
                        m_RemoteAvatars.Clear();
                        DrainQueue(m_PendingLayoutSnapshots);
                        DrainQueue(m_IncomingChatBubbles);
                        DrainQueue(m_PendingDiyOffers);
                        ctsToDispose = m_SessionCts;
                        m_SessionCts = null;
                        transitionedOffline = true;
                    }
                }

                hostSession.CloseQuietly();
                if (ctsToDispose != null)
                {
                    try
                    {
                        ctsToDispose.Cancel();
                    }
                    finally
                    {
                        ctsToDispose.Dispose();
                    }
                }

                if (transitionedOffline && !reportedError && !sessionToken.IsCancellationRequested)
                {
                    m_StatusEvents.Enqueue((m_Labels.toastGuestDisconnected, false));
                }
            }
        }

        async Task SendHostErrorAndCloseAsync(PeerSession session, string errorCode, string errorMessage, CancellationToken ct)
        {
            try
            {
                var errEnv = new ClubVisitWireEnvelope
                {
                    protocolVersion = ProtocolVersion,
                    type = MsgError,
                    peerId = m_LocalPeerId,
                    errorCode = errorCode ?? ErrorProtocolError,
                    errorMessage = errorMessage ?? string.Empty
                };

                if (TryBuildFrameBytes(errEnv, m_Labels.maxFrameBytes, out byte[] frame))
                {
                    await SendFrameAsync(session, frame, isEphemeral: false, m_Labels.ioTimeoutMs, ct).ConfigureAwait(false);
                }
            }
            finally
            {
                session.CloseQuietly();
            }
        }

        static async Task SendFrameAsync(
            PeerSession peer,
            byte[] frameBytes,
            bool isEphemeral,
            int ioTimeoutMs,
            CancellationToken ct)
        {
            if (peer == null || peer.Closed || frameBytes == null || frameBytes.Length == 0 || ct.IsCancellationRequested)
            {
                return;
            }

            bool acquired = false;
            try
            {
                if (isEphemeral)
                {
                    acquired = peer.SendLock.Wait(0);
                    if (!acquired)
                    {
                        return;
                    }
                }
                else
                {
                    await peer.SendLock.WaitAsync(ct).ConfigureAwait(false);
                    acquired = true;
                }

                if (peer.Closed || ct.IsCancellationRequested)
                {
                    return;
                }

                await WriteExactBytesAsync(peer.Client, peer.Stream, frameBytes, ioTimeoutMs, ct).ConfigureAwait(false);
                await FlushWithTimeoutAsync(peer.Client, peer.Stream, ioTimeoutMs, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is SocketException ||
                ex is ObjectDisposedException ||
                ex is TimeoutException ||
                ex is OperationCanceledException)
            {
                if (!isEphemeral && !ct.IsCancellationRequested)
                {
                    peer.CloseQuietly();
                }
            }
            finally
            {
                if (acquired)
                {
                    try
                    {
                        peer.SendLock.Release();
                    }
                    catch (ObjectDisposedException)
                    {
                        // Ignored during teardown.
                    }
                }
            }
        }

        async Task<ClubVisitConnectResult> ConnectWithTimeoutAsync(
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
                        string reason = ct.IsCancellationRequested
                            ? "Cancelled"
                            : timeoutCts.IsCancellationRequested
                                ? $"Timeout ({timeoutMs} ms)"
                                : ex.Message;
                        return ClubVisitConnectResult.Failure(
                            ErrorNetworkError,
                            string.Format(CultureInfo.InvariantCulture, m_Labels.errConnectionFailedFormat, reason));
                    }
                }
            }
        }

        static bool TryBuildFrameBytes(ClubVisitWireEnvelope envelope, int maxFrameBytes, out byte[] frame)
        {
            frame = null;
            string json = JsonUtility.ToJson(envelope, prettyPrint: false);
            byte[] payload = Utf8NoBom.GetBytes(json);
            if (payload.Length <= 0 || payload.Length > maxFrameBytes)
            {
                return false;
            }

            frame = new byte[4 + payload.Length];
            WriteInt32LittleEndian(frame, 0, payload.Length);
            Buffer.BlockCopy(payload, 0, frame, 4, payload.Length);
            return true;
        }

        static async Task<ClubVisitWireEnvelope> ReadEnvelopeAsync(
            TcpClient client,
            NetworkStream stream,
            int maxFrameBytes,
            int headerTimeoutMs,
            int bodyTimeoutMs,
            CancellationToken ct)
        {
            byte[] lengthBytes = await ReadExactBytesAsync(
                client,
                stream,
                4,
                headerTimeoutMs,
                allowCleanEofAtStart: true,
                ct).ConfigureAwait(false);

            if (lengthBytes == null)
            {
                return null;
            }

            int frameLength = ReadInt32LittleEndian(lengthBytes, 0);
            if (frameLength > maxFrameBytes)
            {
                throw new FrameTooLargeException($"Frame length {frameLength} exceeds maxFrameBytes ({maxFrameBytes}).");
            }

            if (frameLength <= 0)
            {
                throw new InvalidDataException($"Invalid frame length ({frameLength}).");
            }

            byte[] payloadBytes = await ReadExactBytesAsync(
                client,
                stream,
                frameLength,
                bodyTimeoutMs,
                allowCleanEofAtStart: false,
                ct).ConfigureAwait(false);

            string json;
            try
            {
                json = Utf8Strict.GetString(payloadBytes);
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidDataException($"Invalid UTF-8 frame payload: {ex.Message}");
            }

            string trimmed = json.Trim();
            if (trimmed.Length < 2 || trimmed[0] != '{' || trimmed[trimmed.Length - 1] != '}')
            {
                throw new InvalidDataException("Wire envelope payload must be a JSON object.");
            }

            try
            {
                ClubVisitWireEnvelope parsed = JsonUtility.FromJson<ClubVisitWireEnvelope>(trimmed);
                if (parsed == null)
                {
                    throw new InvalidDataException("Wire envelope deserialized to null.");
                }

                return parsed;
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Malformed wire envelope JSON: {ex.Message}");
            }
        }

        static async Task<byte[]> ReadExactBytesAsync(
            TcpClient client,
            NetworkStream stream,
            int byteCount,
            int timeoutMs,
            bool allowCleanEofAtStart,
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
                if (timeoutMs != Timeout.Infinite)
                {
                    timeoutCts.CancelAfter(timeoutMs);
                }

                using (timeoutCts.Token.Register(() => SafeCloseClient(client)))
                {
                    while (offset < byteCount)
                    {
                        int read;
                        try
                        {
                            read = await stream.ReadAsync(buffer, offset, byteCount - offset, timeoutCts.Token)
                                .ConfigureAwait(false);
                        }
                        catch (Exception ex) when (
                            ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                        {
                            if (ct.IsCancellationRequested)
                            {
                                throw new OperationCanceledException(ct);
                            }

                            if (timeoutMs != Timeout.Infinite && timeoutCts.IsCancellationRequested)
                            {
                                throw new TimeoutException($"LAN visit stream read timed out after {timeoutMs} ms.");
                            }

                            throw;
                        }

                        if (read <= 0)
                        {
                            if (ct.IsCancellationRequested)
                            {
                                throw new OperationCanceledException(ct);
                            }

                            if (timeoutMs != Timeout.Infinite && timeoutCts.IsCancellationRequested)
                            {
                                throw new TimeoutException($"LAN visit stream read timed out after {timeoutMs} ms.");
                            }

                            if (offset == 0 && allowCleanEofAtStart)
                            {
                                return null;
                            }

                            throw new InvalidDataException(
                                $"Unexpected EOF after {offset} of {byteCount} bytes on LAN visit stream.");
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
                    catch (Exception ex) when (
                        ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(ct);
                        }

                        if (timeoutCts.IsCancellationRequested)
                        {
                            throw new TimeoutException($"LAN visit stream write timed out after {timeoutMs} ms.");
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
                    catch (Exception ex) when (
                        ex is ObjectDisposedException or IOException or SocketException or OperationCanceledException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(ct);
                        }

                        if (timeoutCts.IsCancellationRequested)
                        {
                            throw new TimeoutException($"LAN visit stream flush timed out after {timeoutMs} ms.");
                        }

                        throw;
                    }
                }
            }
        }

        string ResolveUniqueGuestPeerIdLocked(string requestedPeerId)
        {
            string candidate = TruncateClean(requestedPeerId, MaxPeerIdChars);
            if (!string.IsNullOrEmpty(candidate) &&
                !string.Equals(candidate, m_LocalPeerId, StringComparison.Ordinal) &&
                !m_RemoteAvatars.ContainsKey(candidate))
            {
                return candidate;
            }

            return "guest_" + Guid.NewGuid().ToString("N").Substring(0, 10);
        }

        static ClubVisitWireEnvelope BuildAvatarEnvelope(string type, ClubVisitAvatarState avatar)
        {
            return new ClubVisitWireEnvelope
            {
                protocolVersion = ProtocolVersion,
                type = type,
                peerId = avatar.peerId ?? string.Empty,
                displayName = avatar.displayName ?? string.Empty,
                actorId = avatar.actorId ?? string.Empty,
                accessoryIds = avatar.accessoryIds ?? Array.Empty<string>(),
                localPos = avatar.localPos,
                forward = avatar.forward,
                emoteId = avatar.emoteId,
                expressionMood = avatar.expressionMood,
                isMoving = avatar.isMoving
            };
        }

        static ClubVisitWireEnvelope BuildDiyOfferEnvelope(ClubVisitDiyAssetOffer offer)
        {
            return new ClubVisitWireEnvelope
            {
                protocolVersion = ProtocolVersion,
                type = MsgDiyOffer,
                peerId = offer.senderPeerId ?? string.Empty,
                displayName = offer.displayName ?? string.Empty,
                diySlug = offer.slug ?? string.Empty,
                diyKind = offer.kind ?? string.Empty,
                diySha256 = offer.sha256Hex ?? string.Empty,
                diyPeerSyncPort = offer.diyPeerSyncPort
            };
        }

        static ClubVisitAvatarState ExtractAvatarFromEnvelope(ClubVisitWireEnvelope env, string enforcedPeerId)
        {
            return SanitizeAvatarState(
                new ClubVisitAvatarState
                {
                    peerId = enforcedPeerId,
                    displayName = env.displayName,
                    actorId = env.actorId,
                    accessoryIds = env.accessoryIds,
                    localPos = env.localPos,
                    forward = env.forward,
                    emoteId = env.emoteId,
                    expressionMood = env.expressionMood,
                    isMoving = env.isMoving
                },
                enforcedPeerId);
        }

        static ClubVisitAvatarState SanitizeAvatarState(ClubVisitAvatarState raw, string enforcedPeerId)
        {
            Vector3 pos = raw.localPos;
            float px = float.IsFinite(pos.x) ? Mathf.Clamp(pos.x, -12f, 12f) : 0f;
            float py = float.IsFinite(pos.y) ? Mathf.Clamp(pos.y, -1f, 5f) : 0f;
            float pz = float.IsFinite(pos.z) ? Mathf.Clamp(pos.z, -12f, 12f) : 0f;

            Vector3 fwd = raw.forward;
            float fx = float.IsFinite(fwd.x) ? fwd.x : 0f;
            float fz = float.IsFinite(fwd.z) ? fwd.z : 1f;
            Vector3 safeForward = new Vector3(fx, 0f, fz);
            safeForward = safeForward.sqrMagnitude > 1e-5f ? safeForward.normalized : Vector3.forward;

            string[] sanitizedAccessories = Array.Empty<string>();
            if (raw.accessoryIds != null && raw.accessoryIds.Length > 0)
            {
                var list = new List<string>(Math.Min(raw.accessoryIds.Length, MaxSanitizedAccessories));
                for (int i = 0; i < raw.accessoryIds.Length && list.Count < MaxSanitizedAccessories; i++)
                {
                    string acc = TruncateClean(raw.accessoryIds[i], MaxActorIdChars);
                    if (!string.IsNullOrEmpty(acc))
                    {
                        list.Add(acc);
                    }
                }

                sanitizedAccessories = list.ToArray();
            }

            return new ClubVisitAvatarState
            {
                peerId = enforcedPeerId,
                displayName = TruncateClean(raw.displayName, MaxDisplayNameChars),
                actorId = TruncateClean(raw.actorId, MaxActorIdChars),
                accessoryIds = sanitizedAccessories,
                localPos = new Vector3(px, py, pz),
                forward = safeForward,
                emoteId = Mathf.Clamp(raw.emoteId, 0, MaxEmoteId),
                expressionMood = Mathf.Clamp(raw.expressionMood, 0, MaxExpressionMood),
                isMoving = raw.isMoving
            };
        }

        static bool VerifyLayoutSnapshotHash(string rawLayoutJson, string declaredSha, out string verifiedSha)
        {
            verifiedSha = string.Empty;
            string normalizedDeclared = NormalizeSha256Hex(declaredSha);
            if (normalizedDeclared == null)
            {
                return false;
            }

            string computed = ComputeUtf8Sha256Hex(rawLayoutJson ?? string.Empty);
            if (!string.Equals(normalizedDeclared, computed, StringComparison.Ordinal))
            {
                return false;
            }

            verifiedSha = computed;
            return true;
        }

        string FormatErrorCodeMessage(string errorCode)
        {
            if (string.Equals(errorCode, ErrorNonLanEndpointRejected, StringComparison.Ordinal))
            {
                return m_Labels.errNonLanEndpoint;
            }

            if (string.Equals(errorCode, ErrorInvalidEndpoint, StringComparison.Ordinal))
            {
                return m_Labels.errInvalidEndpoint;
            }

            if (string.Equals(errorCode, ErrorLayoutHashMismatch, StringComparison.Ordinal))
            {
                return m_Labels.errLayoutHashMismatch;
            }

            if (string.Equals(errorCode, ErrorRoomFull, StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(m_Labels.errRoomFull))
            {
                return m_Labels.errRoomFull;
            }

            return m_Labels.errProtocolError;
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

        static string FormatBindDisplayEndpoint(IPAddress bindAddress, int port)
        {
            if (bindAddress != null &&
                !IPAddress.Any.Equals(bindAddress) &&
                !IPAddress.IPv6Any.Equals(bindAddress))
            {
                return FormatEndpoint(new IPEndPoint(bindAddress, port));
            }

            return GetSuggestedLanHostIp() + ":" + port.ToString(CultureInfo.InvariantCulture);
        }

        static string FormatEndpoint(IPEndPoint ep)
        {
            if (ep == null)
            {
                return string.Empty;
            }

            return ep.AddressFamily == AddressFamily.InterNetworkV6
                ? $"[{ep.Address}]:{ep.Port.ToString(CultureInfo.InvariantCulture)}"
                : $"{ep.Address}:{ep.Port.ToString(CultureInfo.InvariantCulture)}";
        }

        static string NormalizeSha256Hex(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            string normalized = raw.Trim().ToLowerInvariant();
            return Sha256HexPattern.IsMatch(normalized) ? normalized : null;
        }

        static string EncodeLowerHex(byte[] bytes)
        {
            char[] chars = new char[bytes.Length * 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                byte b = bytes[i];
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

        static int CountChar(string value, char target)
        {
            int count = 0;
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == target)
                {
                    count++;
                }
            }

            return count;
        }

        static string TruncateClean(string raw, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string trimmed = raw.Trim();
            return trimmed.Length > maxLen ? trimmed.Substring(0, maxLen) : trimmed;
        }

        static string SanitizeChatText(string raw, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (!char.IsControl(c))
                {
                    sb.Append(c);
                }
            }

            string cleaned = sb.ToString().Trim();
            return cleaned.Length > maxLen ? cleaned.Substring(0, maxLen) : cleaned;
        }

        static string SanitizeDiySlug(string raw)
        {
            string cleaned = TruncateClean(raw, MaxDiySlugChars);
            if (string.IsNullOrEmpty(cleaned) ||
                cleaned.Contains("..", StringComparison.Ordinal) ||
                cleaned.IndexOf('/') >= 0 ||
                cleaned.IndexOf('\\') >= 0)
            {
                return string.Empty;
            }

            for (int i = 0; i < cleaned.Length; i++)
            {
                if (char.IsControl(cleaned[i]))
                {
                    return string.Empty;
                }
            }

            return cleaned;
        }

        static void DrainQueue<T>(ConcurrentQueue<T> queue)
        {
            while (queue.TryDequeue(out _))
            {
            }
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
            catch (ObjectDisposedException)
            {
                // Already closed.
            }
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ClubStudioVisitService));
            }
        }
    }
}
