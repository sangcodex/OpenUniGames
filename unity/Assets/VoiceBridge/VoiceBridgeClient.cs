// Module responsibility: Asynchronous ClientWebSocket bridge to the external full-duplex
// voice server plus main-thread command dequeuing and sequential PCM16 voice playback.
// Adjacent modules: VoiceBridgeSettings supplies opt-in config; VoiceBridgeSettingsGui edits config.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace OpenCampus.VoiceBridge
{
    public enum VoiceConnectionState
    {
        Disabled,
        Disconnected,
        Connecting,
        Connected,
        Error,
    }

    public readonly struct VoiceActionPacket
    {
        public readonly string ActionId;
        public readonly string[] Actions;
        public readonly string Transcript;
        public readonly string ReplyText;

        public VoiceActionPacket(string actionId, string[] actions, string transcript, string replyText)
        {
            ActionId = actionId ?? string.Empty;
            Actions = actions ?? Array.Empty<string>();
            Transcript = transcript ?? string.Empty;
            ReplyText = replyText ?? string.Empty;
        }
    }

    [Serializable]
    sealed class WireAuthMessage
    {
        public string type = "auth";
        public string token = string.Empty;
        public WireGameState state = new WireGameState();
    }

    [Serializable]
    sealed class WireGameState
    {
        public string type = "game.state";
        public string campus = string.Empty;
        public string page = string.Empty;
        public string overlay = string.Empty;
        public string sky_theme = string.Empty;
        public bool allow_remote_actions;
        public bool play_companion_voice = true;
    }

    [Serializable]
    sealed class WireIncomingFrame
    {
        public string type = string.Empty;
        public string action_id = string.Empty;
        public string[] actions = Array.Empty<string>();
        public string transcript = string.Empty;
        public string reply_text = string.Empty;
        public string detail = string.Empty;
        public int sample_rate = 24000;
        public int pre_roll_ms = 200;
    }

    /// <summary>
    /// Non-blocking Unity WebSocket client for receiving voice-planned Origami Campus actions
    /// and streaming 24 kHz mono PCM16 companion speech without external SDK packages.
    /// Uses dual alternating AudioSources with AudioSettings.dspTime PlayScheduled for gapless playback.
    /// </summary>
    public sealed class VoiceBridgeClient : IDisposable
    {
        const int DefaultSampleRate = 24000;
        const int TargetChunkBytes = 11520; // 240 ms at 24 kHz mono s16le
        const int MinPreRollMs = 40;
        const int MaxPreRollMs = 600;
        const double ScheduleLeadSeconds = 0.06;

        readonly string rootPath;
        readonly ConcurrentQueue<VoiceActionPacket> actionQueue = new ConcurrentQueue<VoiceActionPacket>();
        readonly ConcurrentQueue<byte[]> pcmQueue = new ConcurrentQueue<byte[]>();
        readonly Queue<AudioClip> pendingClips = new Queue<AudioClip>();
        readonly List<byte> pcmAccumulator = new List<byte>(TargetChunkBytes * 4);

        VoiceBridgeSettings settings;
        readonly AudioSource[] audioSources = new AudioSource[2];
        readonly AudioClip[] slotClips = new AudioClip[2];
        readonly double[] slotEndDspTimes = new double[2];
        GameObject audioHost;
        CancellationTokenSource cts;
        Task workerTask;
        ClientWebSocket activeSocket;
        readonly object socketLock = new object();

        volatile int connectionState = (int)VoiceConnectionState.Disabled;
        volatile string lastError = string.Empty;
        volatile int streamSampleRate = DefaultSampleRate;
        volatile int requestedPreRollMs = 200;
        volatile bool startAudioRequested;
        volatile bool clearAudioRequested;
        volatile bool flushAudioRequested;

        string lastSentStateJson = string.Empty;
        WireGameState latestState = new WireGameState();
        int nextSlot;
        double scheduledEndDspTime;
        bool playbackPrimed;
        bool applyTurnFadeIn;
        bool turnEnded;
        bool disposed;

        public VoiceBridgeClient(string saveRootPath)
        {
            rootPath = saveRootPath ?? string.Empty;
            settings = VoiceBridgeSettings.Load(rootPath);
            if (settings.enabled)
            {
                StartWorker();
            }
        }

        public VoiceBridgeSettings Settings => settings;
        public VoiceConnectionState ConnectionState => (VoiceConnectionState)connectionState;
        public string LastError => lastError;

        public bool ApplySettings(VoiceBridgeSettings updated, bool saveToDisk)
        {
            if (updated == null)
            {
                return false;
            }

            settings = updated.Clone();
            latestState.allow_remote_actions = settings.allowRemoteActions;
            latestState.play_companion_voice = settings.playCompanionVoice;
            bool saved = !saveToDisk || settings.Save(rootPath);

            StopWorker();
            clearAudioRequested = true;
            if (settings.enabled)
            {
                StartWorker();
            }
            else
            {
                connectionState = (int)VoiceConnectionState.Disabled;
                lastError = string.Empty;
            }

            return saved;
        }

        public void ReportGameState(string campus, string page, string overlay, string skyTheme)
        {
            var next = new WireGameState
            {
                type = "game.state",
                campus = campus ?? string.Empty,
                page = page ?? string.Empty,
                overlay = overlay ?? string.Empty,
                sky_theme = skyTheme ?? string.Empty,
                allow_remote_actions = settings.allowRemoteActions,
                play_companion_voice = settings.playCompanionVoice,
            };
            string json = JsonUtility.ToJson(next);
            if (string.Equals(json, lastSentStateJson, StringComparison.Ordinal))
            {
                return;
            }

            latestState = next;
            lastSentStateJson = json;
            _ = SendTextIfConnectedAsync(json);
        }

        public bool TryDequeueAction(out VoiceActionPacket packet)
        {
            return actionQueue.TryDequeue(out packet);
        }

        public void TickAudioOnMainThread()
        {
            if (clearAudioRequested)
            {
                clearAudioRequested = false;
                startAudioRequested = false;
                flushAudioRequested = false;
                ClearPlaybackNow();
            }

            if (startAudioRequested)
            {
                startAudioRequested = false;
                turnEnded = false;
                applyTurnFadeIn = !playbackPrimed;
            }

            while (pcmQueue.TryDequeue(out byte[] chunk))
            {
                if (!settings.playCompanionVoice)
                {
                    continue;
                }
                pcmAccumulator.AddRange(chunk);
            }

            if (flushAudioRequested)
            {
                flushAudioRequested = false;
                turnEnded = true;
            }

            int rate = streamSampleRate > 0 ? streamSampleRate : DefaultSampleRate;
            int preRollMs = Mathf.Clamp(requestedPreRollMs, MinPreRollMs, MaxPreRollMs);
            int preRollBytes = Math.Max(2, ((rate * preRollMs) / 1000) * 2);

            if (settings.playCompanionVoice)
            {
                if (!playbackPrimed)
                {
                    if (pcmAccumulator.Count >= preRollBytes || (turnEnded && pcmAccumulator.Count >= 2))
                    {
                        FlushAccumulatorToClip(flushAll: true);
                        playbackPrimed = pendingClips.Count > 0;
                    }
                }
                else
                {
                    if (pcmAccumulator.Count >= TargetChunkBytes)
                    {
                        FlushAccumulatorToClip(flushAll: true);
                    }
                    else if (turnEnded && pcmAccumulator.Count >= 2)
                    {
                        FlushAccumulatorToClip(flushAll: true);
                    }
                }
            }

            SchedulePendingClips();
            ReleaseFinishedSlotClips();
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            StopWorker();
            ClearPlaybackNow();
            if (audioHost != null)
            {
                UnityEngine.Object.Destroy(audioHost);
                audioHost = null;
                audioSources[0] = null;
                audioSources[1] = null;
            }
        }

        void StartWorker()
        {
            if (!settings.TryValidateForConnect(out string code))
            {
                connectionState = (int)VoiceConnectionState.Error;
                lastError = code;
                return;
            }

            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;
            VoiceBridgeSettings snapshot = settings.Clone();
            workerTask = Task.Run(() => RunLoopAsync(snapshot, token), token);
        }

        void StopWorker()
        {
            if (cts != null)
            {
                try { cts.Cancel(); } catch { }
                cts.Dispose();
                cts = null;
            }

            lock (socketLock)
            {
                if (activeSocket != null)
                {
                    try { activeSocket.Abort(); } catch { }
                    activeSocket.Dispose();
                    activeSocket = null;
                }
            }

            workerTask = null;
        }

        async Task RunLoopAsync(VoiceBridgeSettings cfg, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                connectionState = (int)VoiceConnectionState.Connecting;
                lastError = string.Empty;
                using var ws = new ClientWebSocket();
                try
                {
                    await ws.ConnectAsync(new Uri(cfg.bridgeUrl.Trim()), ct).ConfigureAwait(false);
                    lock (socketLock)
                    {
                        activeSocket = ws;
                    }

                    var auth = new WireAuthMessage
                    {
                        token = cfg.accessToken.Trim(),
                        state = new WireGameState
                        {
                            campus = latestState.campus,
                            page = latestState.page,
                            overlay = latestState.overlay,
                            sky_theme = latestState.sky_theme,
                            allow_remote_actions = cfg.allowRemoteActions,
                            play_companion_voice = cfg.playCompanionVoice,
                        },
                    };
                    byte[] authBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(auth));
                    await ws.SendAsync(
                        new ArraySegment<byte>(authBytes),
                        WebSocketMessageType.Text,
                        endOfMessage: true,
                        cancellationToken: ct
                    ).ConfigureAwait(false);

                    await ReceiveLoopAsync(ws, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    lastError = ex.GetType().Name;
                    connectionState = (int)VoiceConnectionState.Error;
                }
                finally
                {
                    lock (socketLock)
                    {
                        if (ReferenceEquals(activeSocket, ws))
                        {
                            activeSocket = null;
                        }
                    }
                }

                if (ct.IsCancellationRequested)
                {
                    break;
                }

                if (connectionState == (int)VoiceConnectionState.Connected)
                {
                    connectionState = (int)VoiceConnectionState.Disconnected;
                }

                try
                {
                    await Task.Delay(2500, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        async Task ReceiveLoopAsync(ClientWebSocket ws, CancellationToken ct)
        {
            byte[] buffer = new byte[16384];
            using var ms = new MemoryStream();
            while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                ms.SetLength(0);
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        return;
                    }
                    if (result.Count > 0)
                    {
                        ms.Write(buffer, 0, result.Count);
                    }
                } while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Binary)
                {
                    byte[] pcm = ms.ToArray();
                    if (pcm.Length >= 2)
                    {
                        pcmQueue.Enqueue(pcm);
                    }
                    continue;
                }

                string rawText = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                HandleJsonFrame(rawText);
            }
        }

        void HandleJsonFrame(string rawText)
        {
            WireIncomingFrame frame;
            try
            {
                frame = JsonUtility.FromJson<WireIncomingFrame>(rawText);
            }
            catch
            {
                return;
            }

            if (frame == null || string.IsNullOrEmpty(frame.type))
            {
                return;
            }

            switch (frame.type)
            {
                case "auth.ok":
                    connectionState = (int)VoiceConnectionState.Connected;
                    lastError = string.Empty;
                    break;
                case "auth.error":
                    connectionState = (int)VoiceConnectionState.Error;
                    lastError = string.IsNullOrEmpty(frame.detail) ? "UNAUTHORIZED" : frame.detail;
                    break;
                case "game.action":
                    actionQueue.Enqueue(
                        new VoiceActionPacket(
                            frame.action_id,
                            frame.actions,
                            frame.transcript,
                            frame.reply_text
                        )
                    );
                    break;
                case "audio.start":
                    if (frame.sample_rate > 0)
                    {
                        streamSampleRate = frame.sample_rate;
                    }
                    if (frame.pre_roll_ms > 0)
                    {
                        requestedPreRollMs = frame.pre_roll_ms;
                    }
                    startAudioRequested = true;
                    break;
                case "audio.end":
                    flushAudioRequested = true;
                    break;
                case "audio.clear":
                    clearAudioRequested = true;
                    break;
            }
        }

        async Task SendTextIfConnectedAsync(string json)
        {
            ClientWebSocket ws;
            lock (socketLock)
            {
                ws = activeSocket;
            }

            if (ws == null || ws.State != WebSocketState.Open || connectionState != (int)VoiceConnectionState.Connected)
            {
                return;
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await ws.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    cancellationToken: CancellationToken.None
                ).ConfigureAwait(false);
            }
            catch
            {
                // Receive loop handles reconnects.
            }
        }

        void EnsureAudioSources()
        {
            if (audioSources[0] != null && audioSources[1] != null)
            {
                return;
            }

            audioHost = new GameObject("OrigamiVoiceAudio");
            UnityEngine.Object.DontDestroyOnLoad(audioHost);
            for (int i = 0; i < audioSources.Length; i++)
            {
                AudioSource src = audioHost.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.volume = 0.95f;
                audioSources[i] = src;
            }
        }

        void FlushAccumulatorToClip(bool flushAll)
        {
            int targetBytes = flushAll ? pcmAccumulator.Count : Math.Min(pcmAccumulator.Count, TargetChunkBytes);
            int usableBytes = targetBytes - (targetBytes % 2);
            if (usableBytes < 2)
            {
                return;
            }

            int sampleCount = usableBytes / 2;
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                short sample = (short)(pcmAccumulator[i * 2] | (pcmAccumulator[i * 2 + 1] << 8));
                samples[i] = sample / 32768f;
            }

            int rate = streamSampleRate > 0 ? streamSampleRate : DefaultSampleRate;
            if (applyTurnFadeIn)
            {
                int fadeSamples = Math.Min(sampleCount, Math.Max(1, (rate * 3) / 1000));
                for (int i = 0; i < fadeSamples; i++)
                {
                    float gain = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / fadeSamples);
                    samples[i] *= gain;
                }
                applyTurnFadeIn = false;
            }

            pcmAccumulator.RemoveRange(0, usableBytes);
            EnsureAudioSources();
            AudioClip clip = AudioClip.Create("VoiceChunk", sampleCount, 1, rate, stream: false);
            clip.SetData(samples, 0);
            pendingClips.Enqueue(clip);
        }

        void SchedulePendingClips()
        {
            if (pendingClips.Count == 0 || audioSources[0] == null)
            {
                return;
            }

            double now = AudioSettings.dspTime;
            while (pendingClips.Count > 0)
            {
                int slot = nextSlot;
                AudioSource src = audioSources[slot];
                if (src == null)
                {
                    break;
                }

                // Wait until this alternating slot finishes its previous scheduled clip.
                if (slotClips[slot] != null && now < slotEndDspTimes[slot] + 0.02)
                {
                    break;
                }

                if (slotClips[slot] != null)
                {
                    UnityEngine.Object.Destroy(slotClips[slot]);
                    slotClips[slot] = null;
                    slotEndDspTimes[slot] = 0.0;
                }

                AudioClip clip = pendingClips.Dequeue();
                double startAt = Math.Max(scheduledEndDspTime, now + ScheduleLeadSeconds);
                double duration = (double)clip.samples / Math.Max(1, clip.frequency);

                src.clip = clip;
                src.PlayScheduled(startAt);
                slotClips[slot] = clip;
                slotEndDspTimes[slot] = startAt + duration;
                scheduledEndDspTime = startAt + duration;
                nextSlot = 1 - slot;
            }
        }

        void ReleaseFinishedSlotClips()
        {
            double now = AudioSettings.dspTime;
            bool anyActive = pendingClips.Count > 0;
            for (int i = 0; i < slotClips.Length; i++)
            {
                if (slotClips[i] == null)
                {
                    continue;
                }
                if (now > slotEndDspTimes[i] + 0.08 && (audioSources[i] == null || !audioSources[i].isPlaying))
                {
                    UnityEngine.Object.Destroy(slotClips[i]);
                    slotClips[i] = null;
                    slotEndDspTimes[i] = 0.0;
                }
                else
                {
                    anyActive = true;
                }
            }

            if (!anyActive && turnEnded && pcmAccumulator.Count == 0)
            {
                playbackPrimed = false;
                scheduledEndDspTime = 0.0;
                turnEnded = false;
            }
        }

        void ClearPlaybackNow()
        {
            while (pcmQueue.TryDequeue(out _)) { }
            pcmAccumulator.Clear();
            for (int i = 0; i < audioSources.Length; i++)
            {
                if (audioSources[i] != null)
                {
                    audioSources[i].Stop();
                    audioSources[i].clip = null;
                }
                if (slotClips[i] != null)
                {
                    UnityEngine.Object.Destroy(slotClips[i]);
                    slotClips[i] = null;
                }
                slotEndDspTimes[i] = 0.0;
            }
            while (pendingClips.Count > 0)
            {
                AudioClip clip = pendingClips.Dequeue();
                if (clip != null)
                {
                    UnityEngine.Object.Destroy(clip);
                }
            }
            nextSlot = 0;
            scheduledEndDspTime = 0.0;
            playbackPrimed = false;
            applyTurnFadeIn = false;
            turnEnded = false;
        }
    }
}
