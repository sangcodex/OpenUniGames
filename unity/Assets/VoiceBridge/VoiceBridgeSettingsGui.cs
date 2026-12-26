// Module responsibility: Foldbook-styled IMGUI Voice Companion settings modal opened from
// the in-game Pause menu. Zero Chinese literals in C#; all copy comes from VoiceBridgeZh.json.
// Adjacent modules: Edits VoiceBridgeSettings and applies changes directly to VoiceBridgeClient.

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenCampus.VoiceBridge
{
    public sealed class VoiceBridgeSettingsGui
    {
        const float VirtualWidth = 1280f;
        const float VirtualHeight = 720f;

        static readonly Rect ModalRect = new Rect(260f, 104f, 760f, 512f);
        static readonly Rect ToggleEnabledRect = new Rect(300f, 204f, 210f, 40f);
        static readonly Rect ToggleActionsRect = new Rect(526f, 204f, 224f, 40f);
        static readonly Rect ToggleAudioRect = new Rect(766f, 204f, 220f, 40f);
        static readonly Rect UrlLabelRect = new Rect(300f, 260f, 686f, 24f);
        static readonly Rect UrlFieldRect = new Rect(300f, 288f, 686f, 36f);
        static readonly Rect TokenLabelRect = new Rect(300f, 340f, 686f, 24f);
        static readonly Rect TokenFieldRect = new Rect(300f, 368f, 686f, 36f);
        static readonly Rect StatusRect = new Rect(300f, 424f, 686f, 34f);
        static readonly Rect SaveRect = new Rect(384f, 536f, 236f, 44f);
        static readonly Rect CloseRect = new Rect(660f, 536f, 236f, 44f);

        static readonly Color PaperWhite = new Color32(0xFA, 0xF5, 0xEA, 0xFA);
        static readonly Color Navy = new Color32(0x17, 0x34, 0x51, 0xFF);
        static readonly Color Seal = new Color32(0xAF, 0x33, 0x26, 0xFF);
        static readonly Color Teal = new Color32(0x22, 0x63, 0x69, 0xFF);
        static readonly Color Rust = new Color32(0x86, 0x4C, 0x34, 0xFF);
        static readonly Color FieldBg = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        readonly VoiceBridgeClient client;
        readonly VoiceBridgeLabels labels;
        readonly Action<string> onToast;

        VoiceBridgeSettings draft;
        GUIStyle titleStyle;
        GUIStyle bodyStyle;
        GUIStyle fieldStyle;
        GUIStyle buttonStyle;
        GUIStyle activeButtonStyle;
        Texture2D whiteTex;

        public VoiceBridgeSettingsGui(VoiceBridgeClient client, Action<string> onToast)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            this.onToast = onToast;
            labels = VoiceBridgeLabels.Load();
            draft = client.Settings.Clone();
        }

        public bool IsOpen { get; private set; }
        public string PauseButtonLabel => client.Settings.enabled ? labels.pauseButtonOn : labels.pauseButtonOff;

        public void Open()
        {
            draft = client.Settings.Clone();
            IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
        }

        public bool ProcessEscape(Keyboard keys)
        {
            if (!IsOpen)
            {
                return false;
            }

            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                IsOpen = false;
                return true;
            }

            return true;
        }

        public void DrawModalOnGui()
        {
            if (!IsOpen)
            {
                return;
            }

            EnsureStyles();
            Matrix4x4 prevMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / VirtualWidth, Screen.height / VirtualHeight);
            float offsetX = (Screen.width - VirtualWidth * scale) * 0.5f;
            float offsetY = (Screen.height - VirtualHeight * scale) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

            try
            {
                DrawSolid(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.06f, 0.1f, 0.15f, 0.62f));
                DrawSolid(ModalRect, PaperWhite);
                DrawSolid(new Rect(ModalRect.x, ModalRect.y, 10f, ModalRect.height), Seal);

                GUI.Label(new Rect(300f, 122f, 680f, 38f), labels.modalTitle, titleStyle);
                GUI.Label(new Rect(300f, 160f, 686f, 34f), labels.modalSubtitle, bodyStyle);

                if (GUI.Button(
                    ToggleEnabledRect,
                    $"{labels.toggleEnabled}: {(draft.enabled ? labels.stateOn : labels.stateOff)}",
                    draft.enabled ? activeButtonStyle : buttonStyle))
                {
                    draft.enabled = !draft.enabled;
                }

                if (GUI.Button(
                    ToggleActionsRect,
                    $"{labels.toggleActions}: {(draft.allowRemoteActions ? labels.stateOn : labels.stateOff)}",
                    draft.allowRemoteActions ? activeButtonStyle : buttonStyle))
                {
                    draft.allowRemoteActions = !draft.allowRemoteActions;
                }

                if (GUI.Button(
                    ToggleAudioRect,
                    $"{labels.toggleVoiceAudio}: {(draft.playCompanionVoice ? labels.stateOn : labels.stateOff)}",
                    draft.playCompanionVoice ? activeButtonStyle : buttonStyle))
                {
                    draft.playCompanionVoice = !draft.playCompanionVoice;
                }

                GUI.Label(UrlLabelRect, labels.urlLabel, bodyStyle);
                draft.bridgeUrl = GUI.TextField(UrlFieldRect, draft.bridgeUrl ?? string.Empty, 256, fieldStyle);

                GUI.Label(TokenLabelRect, labels.tokenLabel, bodyStyle);
                draft.accessToken = GUI.PasswordField(TokenFieldRect, draft.accessToken ?? string.Empty, '*', 128, fieldStyle);

                GUI.Label(StatusRect, $"{labels.statusLabel}: {FormatStatus()}", bodyStyle);

                if (GUI.Button(SaveRect, labels.saveAndApply, activeButtonStyle))
                {
                    client.ApplySettings(draft, saveToDisk: true);
                    onToast?.Invoke(labels.savedToast);
                }

                if (GUI.Button(CloseRect, labels.closeButton, buttonStyle))
                {
                    IsOpen = false;
                }
            }
            finally
            {
                GUI.matrix = prevMatrix;
            }
        }

        string FormatStatus()
        {
            switch (client.ConnectionState)
            {
                case VoiceConnectionState.Disabled: return labels.statusDisabled;
                case VoiceConnectionState.Disconnected: return labels.statusDisconnected;
                case VoiceConnectionState.Connecting: return labels.statusConnecting;
                case VoiceConnectionState.Connected: return labels.statusConnected;
                case VoiceConnectionState.Error: return labels.statusErrorPrefix + client.LastError;
                default: return labels.statusDisconnected;
            }
        }

        void EnsureStyles()
        {
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
            }

            Font font = Paper.font;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                };
                titleStyle.normal.textColor = Navy;
            }

            if (bodyStyle == null)
            {
                bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = 15,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft,
                };
                bodyStyle.normal.textColor = Rust;
            }

            if (fieldStyle == null)
            {
                fieldStyle = new GUIStyle(GUI.skin.textField)
                {
                    font = font,
                    fontSize = 15,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(10, 10, 6, 6),
                };
                fieldStyle.normal.textColor = Navy;
                fieldStyle.focused.textColor = Navy;
                fieldStyle.normal.background = MakeTintTex(FieldBg);
                fieldStyle.focused.background = MakeTintTex(FieldBg);
            }

            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    font = font,
                    fontSize = 15,
                    alignment = TextAnchor.MiddleCenter,
                };
                buttonStyle.normal.textColor = Color.white;
                buttonStyle.hover.textColor = Color.white;
                buttonStyle.normal.background = MakeTintTex(Navy);
                buttonStyle.hover.background = MakeTintTex(Rust);
            }

            if (activeButtonStyle == null)
            {
                activeButtonStyle = new GUIStyle(buttonStyle);
                activeButtonStyle.normal.background = MakeTintTex(Teal);
                activeButtonStyle.hover.background = MakeTintTex(Seal);
            }
        }

        static Texture2D MakeTintTex(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        void DrawSolid(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTex);
            GUI.color = prev;
        }
    }
}
