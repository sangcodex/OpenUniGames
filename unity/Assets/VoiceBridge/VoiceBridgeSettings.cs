// Module responsibility: Opt-in in-game Voice Companion settings loaded strictly from
// environment variables overlaid by an untracked local JSON file under the player save root.
// Adjacent modules: VoiceBridgeClient consumes validated settings; VoiceBridgeSettingsGui edits them.

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace OpenCampus.VoiceBridge
{
    [Serializable]
    public sealed class VoiceBridgeLabels
    {
        public string pauseButtonOff = "Voice: Off";
        public string pauseButtonOn = "Voice: On";
        public string modalTitle = "Voice Companion Settings";
        public string modalSubtitle = "Opt-in voice companion bridge settings stored only locally.";
        public string toggleEnabled = "Enable Voice Companion";
        public string toggleActions = "Allow Voice Actions";
        public string toggleVoiceAudio = "Play Companion Voice";
        public string stateOn = "On";
        public string stateOff = "Off";
        public string urlLabel = "Bridge WebSocket URL";
        public string tokenLabel = "Access Token (masked)";
        public string statusLabel = "Status";
        public string statusDisabled = "Disabled";
        public string statusDisconnected = "Disconnected";
        public string statusConnecting = "Connecting...";
        public string statusConnected = "Connected";
        public string statusErrorPrefix = "Error: ";
        public string saveAndApply = "Save & Apply";
        public string closeButton = "Back";
        public string savedToast = "Voice settings saved";

        public static VoiceBridgeLabels Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("VoiceBridgeZh");
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return new VoiceBridgeLabels();
            }

            VoiceBridgeLabels parsed = JsonUtility.FromJson<VoiceBridgeLabels>(asset.text);
            return parsed ?? new VoiceBridgeLabels();
        }
    }

    /// <summary>
    /// Opt-in runtime settings for connecting Origami Campus to an external full-duplex voice bridge.
    /// Never embeds hardcoded URLs, ports, or tokens in code or repository assets.
    /// </summary>
    [Serializable]
    public sealed class VoiceBridgeSettings
    {
        public const string EnvUrl = "ORIGAMI_VOICE_GAME_WS_URL";
        public const string EnvToken = "ORIGAMI_VOICE_ACCESS_TOKEN";
        public const string EnvEnabled = "ORIGAMI_VOICE_ENABLED";
        public const string LocalFileName = "voice_bridge.local.json";

        public const string CodeDisabled = "DISABLED";
        public const string CodeMissingUrl = "MISSING_URL";
        public const string CodeInvalidUrl = "INVALID_URL";
        public const string CodeMissingToken = "MISSING_TOKEN";

        public bool enabled;
        public bool allowRemoteActions = true;
        public bool playCompanionVoice = true;
        public string bridgeUrl = string.Empty;
        public string accessToken = string.Empty;

        public static string GetLocalFilePath(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("Root path must not be empty.", nameof(rootPath));
            }

            return Path.Combine(Path.GetFullPath(rootPath.Trim()), LocalFileName);
        }

        public static VoiceBridgeSettings Load(string rootPath)
        {
            var settings = new VoiceBridgeSettings();
            ApplyEnvBool(EnvEnabled, ref settings.enabled);
            ApplyEnvString(EnvUrl, ref settings.bridgeUrl);
            ApplyEnvString(EnvToken, ref settings.accessToken);

            if (!string.IsNullOrWhiteSpace(rootPath))
            {
                string filePath = GetLocalFilePath(rootPath);
                if (File.Exists(filePath))
                {
                    try
                    {
                        string raw = File.ReadAllText(filePath, Encoding.UTF8);
                        VoiceBridgeSettings local = JsonUtility.FromJson<VoiceBridgeSettings>(raw);
                        if (local != null)
                        {
                            settings.enabled = local.enabled;
                            settings.allowRemoteActions = local.allowRemoteActions;
                            settings.playCompanionVoice = local.playCompanionVoice;
                            if (!string.IsNullOrWhiteSpace(local.bridgeUrl))
                            {
                                settings.bridgeUrl = local.bridgeUrl.Trim();
                            }
                            if (!string.IsNullOrWhiteSpace(local.accessToken))
                            {
                                settings.accessToken = local.accessToken.Trim();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[VoiceBridge] Failed to read local settings: {ex.GetType().Name}");
                    }
                }
            }

            return settings;
        }

        public bool Save(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                return false;
            }

            try
            {
                string fullRoot = Path.GetFullPath(rootPath.Trim());
                Directory.CreateDirectory(fullRoot);
                string filePath = Path.Combine(fullRoot, LocalFileName);
                string payload = JsonUtility.ToJson(this, prettyPrint: true);
                File.WriteAllText(filePath, payload, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VoiceBridge] Failed to save local settings: {ex.GetType().Name}");
                return false;
            }
        }

        public VoiceBridgeSettings Clone()
        {
            return new VoiceBridgeSettings
            {
                enabled = enabled,
                allowRemoteActions = allowRemoteActions,
                playCompanionVoice = playCompanionVoice,
                bridgeUrl = bridgeUrl ?? string.Empty,
                accessToken = accessToken ?? string.Empty,
            };
        }

        public bool TryValidateForConnect(out string errorCode)
        {
            if (!enabled)
            {
                errorCode = CodeDisabled;
                return false;
            }

            string url = (bridgeUrl ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(url))
            {
                errorCode = CodeMissingUrl;
                return false;
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri parsed) ||
                (parsed.Scheme != "ws" && parsed.Scheme != "wss") ||
                string.IsNullOrWhiteSpace(parsed.Host))
            {
                errorCode = CodeInvalidUrl;
                return false;
            }

            string token = (accessToken ?? string.Empty).Trim();
            if (token.Length < 16)
            {
                errorCode = CodeMissingToken;
                return false;
            }

            errorCode = string.Empty;
            return true;
        }

        static void ApplyEnvString(string key, ref string target)
        {
            string value = Environment.GetEnvironmentVariable(key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                target = value.Trim();
            }
        }

        static void ApplyEnvBool(string key, ref bool target)
        {
            string value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            string normalized = value.Trim().ToLowerInvariant();
            if (normalized is "1" or "true" or "yes" or "on")
            {
                target = true;
            }
            else if (normalized is "0" or "false" or "no" or "off")
            {
                target = false;
            }
        }
    }
}
