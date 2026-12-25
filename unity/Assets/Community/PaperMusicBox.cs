using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

// 30-note punched paper strip music box DSP & 6-track procedural ambient synth.
// Pure offline mono 22,050 Hz PCM via AudioClip.Create with a strict 3-slot LRU pool (<= 4.23 MB).
// Fully offline WebGL-safe rendering without real-time DSP callbacks or convolution reverb.
internal sealed class PaperMusicBox : IDisposable
{
    internal const int SampleRate = 22050;
    internal const int MaxStripSeconds = 16;
    internal const long MaxPoolPcmBytes = 4439296;
    internal const int StripSeconds = 12;
    internal const int AmbientCount = 6;
    internal const int CombTineCount = 30;
    internal const int StepCount = 48;

    const int PoolCapacity = 3;
    const int PreWarmSamples = 2205;   // 100 ms biquad steady-state warm-up
    const int OlaFadeSamples = 17640;  // 800 ms quarter-cosine equal-power OLA
    const float SafeMelodyPeak = 0.70f;
    const float SafeAmbientPeak = 0.66f;
    const float MinTempo = 0.75f;
    const float MaxTempo = 1.25f;

    internal static readonly string[] SupportedScenes =
    {
        "Xiasha",
        "Jiaogong",
        "Tonglu",
        "GdutDxc",
        "YnuChenggong",
        "ScutGzic",
        "GdutLongdong",
        "GdutJieyang",
        "GdutDongfeng",
        "YnuDonglu"
    };

    // Standard Sankyo 30-note steel comb MIDI layout (C4 to E7).
    static readonly int[] CombMidi =
    {
        60, 62, 67, 69, 71,                                 // 0..4   Low: C4, D4, G4, A4, B4
        72, 74, 76, 77, 78, 79, 80, 81, 82, 83,             // 5..14  Mid: C5..B5
        84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95,     // 15..26 High: C6..B6
        96, 98, 100                                         // 27..29 Top: C7, D7, E7
    };

    readonly struct NoteEvent
    {
        internal readonly int step;
        internal readonly int tine;
        internal readonly float vel;

        internal NoteEvent(int step, int tine, float vel)
        {
            this.step = step;
            this.tine = tine;
            this.vel = vel;
        }
    }

    struct Biquad
    {
        float b0, b1, b2, a1, a2;
        float d1, d2;

        internal static Biquad FromCoeffs(float b0, float b1, float b2, float a1, float a2) =>
            new() { b0 = b0, b1 = b1, b2 = b2, a1 = a1, a2 = a2 };

        internal static Biquad LowPass(float freq, float q)
        {
            float w0 = 2f * PI * Clamp(freq, 20f, SampleRate * 0.45f) / SampleRate;
            float cosW = Cos(w0);
            float alpha = Sin(w0) / (2f * Max(0.1f, q));
            float a0 = 1f + alpha;
            return FromCoeffs(
                (1f - cosW) * 0.5f / a0,
                (1f - cosW) / a0,
                (1f - cosW) * 0.5f / a0,
                -2f * cosW / a0,
                (1f - alpha) / a0);
        }

        internal static Biquad BandPass(float freq, float q)
        {
            float w0 = 2f * PI * Clamp(freq, 30f, SampleRate * 0.45f) / SampleRate;
            float cosW = Cos(w0);
            float alpha = Sin(w0) / (2f * Max(0.1f, q));
            float a0 = 1f + alpha;
            return FromCoeffs(
                alpha / a0,
                0f,
                -alpha / a0,
                -2f * cosW / a0,
                (1f - alpha) / a0);
        }

        internal void Reset()
        {
            d1 = 0f;
            d2 = 0f;
        }

        internal float Process(float x)
        {
            float y = b0 * x + d1;
            d1 = b1 * x - a1 * y + d2;
            d2 = b2 * x - a2 * y;
            return y;
        }
    }

    struct XorRng
    {
        uint state;

        internal XorRng(uint seed)
        {
            state = seed == 0u ? 0x9E3779B9u : seed;
        }

        internal uint NextUInt()
        {
            uint x = state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x;
            return x;
        }

        internal float NextFloat() => (NextUInt() & 0x00FFFFFFu) / 16777216f;
        internal float NextSigned() => NextFloat() * 2f - 1f;
    }

    sealed class PoolSlot
    {
        internal string key;
        internal AudioClip clip;
        internal long pcmBytes;
        internal long lastUsedTick;
    }

    readonly List<PoolSlot> pool = new(PoolCapacity);
    readonly AudioSource melodySource;
    readonly AudioSource ambientSourceA;
    readonly AudioSource ambientSourceB;

    string currentMelodyScene;
    string melodyKey;
    string ambientKeyA;
    string ambientKeyB;
    int ambientA = -1;
    int ambientB = -1;
    bool playing;
    bool disposed;
    float tempo = 1f;
    float masterVolume = 0.80f;
    float stripPhase;
    long lruClock;

    internal bool Playing => playing;
    internal string CurrentMelodyScene => currentMelodyScene;
    internal int AmbientA => ambientA;
    internal int AmbientB => ambientB;
    internal long CurrentPcmBytes { get; private set; }
    internal float Tempo => tempo;
    internal float Volume => masterVolume;
    internal float StripPhase => stripPhase;

    internal PaperMusicBox(GameObject owner, string initialScene)
    {
        if (!owner) throw new ArgumentNullException(nameof(owner));

        melodySource = CreateSource(owner);
        ambientSourceA = CreateSource(owner);
        ambientSourceB = CreateSource(owner);

        string normalized = NormalizeScene(initialScene);
        SetMelody(normalized);
    }

    static AudioSource CreateSource(GameObject owner)
    {
        var src = owner.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        src.pitch = 1f;
        return src;
    }

    internal void SetMelody(string scene)
    {
        if (disposed) return;
        string target = NormalizeScene(scene);
        if (string.Equals(currentMelodyScene, target, StringComparison.Ordinal) && melodySource && melodySource.clip)
            return;

        string key = "M:" + target;
        AudioClip clip = AcquireClip(key, () => CreateClip("MusicBox_" + target, SynthesizeMelody(target, out _)), ambientKeyA, ambientKeyB);
        currentMelodyScene = target;
        melodyKey = key;

        if (melodySource)
        {
            melodySource.Stop();
            melodySource.clip = clip;
            melodySource.pitch = tempo;
            melodySource.time = 0f;
            stripPhase = 0f;
            if (playing && clip) melodySource.Play();
        }
    }

    internal void SetAmbient(int slot, int ambientIndex)
    {
        if (disposed) return;
        if (slot != 0 && slot != 1) return;

        bool valid = ambientIndex >= 0 && ambientIndex < AmbientCount;
        int nextIdx = valid ? ambientIndex : -1;
        AudioSource targetSource = slot == 0 ? ambientSourceA : ambientSourceB;

        if (slot == 0 && ambientA == nextIdx && (!valid || (targetSource && targetSource.clip))) return;
        if (slot == 1 && ambientB == nextIdx && (!valid || (targetSource && targetSource.clip))) return;

        if (!valid)
        {
            if (slot == 0)
            {
                ambientA = -1;
                ambientKeyA = null;
            }
            else
            {
                ambientB = -1;
                ambientKeyB = null;
            }

            if (targetSource)
            {
                targetSource.Stop();
                targetSource.clip = null;
                targetSource.volume = 0f;
            }
            return;
        }

        string key = "A:" + nextIdx;
        string otherPinned = slot == 0 ? ambientKeyB : ambientKeyA;
        AudioClip clip = AcquireClip(key, () => CreateClip("Ambient_" + nextIdx, SynthesizeAmbient(nextIdx, out _)), melodyKey, otherPinned);

        if (slot == 0)
        {
            ambientA = nextIdx;
            ambientKeyA = key;
        }
        else
        {
            ambientB = nextIdx;
            ambientKeyB = key;
        }

        if (targetSource)
        {
            targetSource.Stop();
            targetSource.clip = clip;
            targetSource.pitch = 1f;
            targetSource.time = slot == 1 ? 4.3f : 0f;
            if (playing && clip) targetSource.Play();
        }
    }

    internal void SetPlaying(bool on)
    {
        if (disposed || playing == on) return;
        playing = on;
        if (playing)
        {
            EnsurePlaying(melodySource);
            if (ambientA >= 0) EnsurePlaying(ambientSourceA);
            if (ambientB >= 0) EnsurePlaying(ambientSourceB);
        }
    }

    internal void SetTempo(float pitch)
    {
        if (disposed) return;
        tempo = Clamp(pitch, MinTempo, MaxTempo);
        if (melodySource) melodySource.pitch = tempo;
    }

    internal void SetMasterVolume(float vol)
    {
        if (disposed) return;
        masterVolume = Clamp01(vol);
    }

    internal void Step(float dt)
    {
        if (disposed) return;
        float stepDt = Clamp(dt, 0f, 0.25f);
        float blend = stepDt > 0f ? 1f - Exp(-5.5f * stepDt) : 1f;
        float perceptual = masterVolume * masterVolume;

        // Perceptual -18 LUFS balanced mix weights across melody + 2 ambient beds.
        float targetMelody = playing ? 0.54f * perceptual : 0f;
        float targetAmbA = playing && ambientA >= 0 ? 0.36f * perceptual : 0f;
        float targetAmbB = playing && ambientB >= 0 ? 0.30f * perceptual : 0f;

        if (melodySource)
        {
            melodySource.pitch = Lerp(melodySource.pitch, tempo, blend);
            melodySource.volume = Lerp(melodySource.volume, targetMelody, blend);
            if (!playing && melodySource.isPlaying && melodySource.volume < 0.001f)
            {
                melodySource.volume = 0f;
                melodySource.Pause();
            }
            else if (playing && melodySource.clip && !melodySource.isPlaying)
            {
                melodySource.Play();
            }
        }

        StepAmbientSource(ambientSourceA, ambientA >= 0, targetAmbA, blend);
        StepAmbientSource(ambientSourceB, ambientB >= 0, targetAmbB, blend);

        if (playing)
            stripPhase = Repeat(stripPhase + stepDt * tempo / StripSeconds, 1f);
    }

    void StepAmbientSource(AudioSource src, bool enabled, float targetVolume, float blend)
    {
        if (!src) return;
        src.volume = Lerp(src.volume, targetVolume, blend);
        if ((!playing || !enabled) && src.isPlaying && src.volume < 0.001f)
        {
            src.volume = 0f;
            src.Pause();
        }
        else if (playing && enabled && src.clip && !src.isPlaying)
        {
            src.Play();
        }
    }

    static void EnsurePlaying(AudioSource src)
    {
        if (src && src.clip && !src.isPlaying) src.Play();
    }

    AudioClip AcquireClip(string key, Func<AudioClip> factory, string pinnedA, string pinnedB)
    {
        lruClock++;
        for (int i = 0; i < pool.Count; i++)
        {
            if (string.Equals(pool[i].key, key, StringComparison.Ordinal))
            {
                pool[i].lastUsedTick = lruClock;
                return pool[i].clip;
            }
        }

        long expectedBytes = (long)SampleRate * StripSeconds * sizeof(float);
        while (pool.Count >= PoolCapacity || CurrentPcmBytes + expectedBytes > MaxPoolPcmBytes)
        {
            int victim = FindEvictionVictim(pinnedA, pinnedB);
            if (victim < 0) break;
            EvictSlot(victim);
        }

        AudioClip clip = factory();
        long pcmBytes = (long)clip.samples * clip.channels * sizeof(float);
        if (CurrentPcmBytes + pcmBytes > MaxPoolPcmBytes && pool.Count > 0)
        {
            int victim = FindEvictionVictim(pinnedA, pinnedB);
            if (victim >= 0) EvictSlot(victim);
        }

        pool.Add(new PoolSlot
        {
            key = key,
            clip = clip,
            pcmBytes = pcmBytes,
            lastUsedTick = lruClock
        });
        CurrentPcmBytes += pcmBytes;
        return clip;
    }

    int FindEvictionVictim(string pinnedA, string pinnedB)
    {
        int bestUnpinned = -1;
        long bestUnpinnedTick = long.MaxValue;
        int bestAny = -1;
        long bestAnyTick = long.MaxValue;

        for (int i = 0; i < pool.Count; i++)
        {
            var entry = pool[i];
            if (entry.lastUsedTick < bestAnyTick)
            {
                bestAnyTick = entry.lastUsedTick;
                bestAny = i;
            }
            bool pinned = string.Equals(entry.key, pinnedA, StringComparison.Ordinal)
                || string.Equals(entry.key, pinnedB, StringComparison.Ordinal);
            if (!pinned && entry.lastUsedTick < bestUnpinnedTick)
            {
                bestUnpinnedTick = entry.lastUsedTick;
                bestUnpinned = i;
            }
        }
        return bestUnpinned >= 0 ? bestUnpinned : bestAny;
    }

    void EvictSlot(int index)
    {
        var entry = pool[index];
        DetachClipIfUnused(melodySource, entry.clip);
        DetachClipIfUnused(ambientSourceA, entry.clip);
        DetachClipIfUnused(ambientSourceB, entry.clip);
        DestroySafe(entry.clip);
        CurrentPcmBytes = Math.Max(0L, CurrentPcmBytes - entry.pcmBytes);
        pool.RemoveAt(index);
    }

    static void DetachClipIfUnused(AudioSource src, AudioClip clip)
    {
        if (src && src.clip == clip)
        {
            src.Stop();
            src.clip = null;
        }
    }

    static AudioClip CreateClip(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        if (!clip.SetData(samples, 0))
            throw new InvalidOperationException("Failed to write synthesized PCM to AudioClip: " + name);
        return clip;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        playing = false;

        StopAndClear(melodySource);
        StopAndClear(ambientSourceA);
        StopAndClear(ambientSourceB);

        for (int i = 0; i < pool.Count; i++)
            DestroySafe(pool[i].clip);
        pool.Clear();
        CurrentPcmBytes = 0L;

        DestroySafe(melodySource);
        DestroySafe(ambientSourceA);
        DestroySafe(ambientSourceB);
    }

    static void StopAndClear(AudioSource src)
    {
        if (!src) return;
        src.Stop();
        src.clip = null;
    }

    static void DestroySafe(Object obj)
    {
        if (!obj) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    internal static string NormalizeScene(string scene)
    {
        if (!string.IsNullOrWhiteSpace(scene))
        {
            string trimmed = scene.Trim();
            for (int i = 0; i < SupportedScenes.Length; i++)
            {
                if (string.Equals(SupportedScenes[i], trimmed, StringComparison.OrdinalIgnoreCase))
                    return SupportedScenes[i];
            }
        }
        return SupportedScenes[0];
    }

    internal static int SceneIndex(string scene)
    {
        string norm = NormalizeScene(scene);
        for (int i = 0; i < SupportedScenes.Length; i++)
            if (SupportedScenes[i] == norm) return i;
        return 0;
    }

    internal static int GetStripHoles(string scene, out int[] steps, out int[] tines)
    {
        int idx = SceneIndex(scene);
        NoteEvent[] score = BuildCampusScore(idx, out _);
        steps = new int[score.Length];
        tines = new int[score.Length];
        for (int i = 0; i < score.Length; i++)
        {
            steps[i] = score[i].step;
            tines[i] = score[i].tine;
        }
        return score.Length;
    }

    // =========================================================================
    // 30-Note Euler-Bernoulli Cantilever Steel Comb Physical Synthesizer
    // =========================================================================

    internal static float[] SynthesizeMelody(string scene, out float loopDiscontinuity)
    {
        int campusIdx = SceneIndex(scene);
        NoteEvent[] score = BuildCampusScore(campusIdx, out float[] detuneCents);
        int totalSamples = SampleRate * StripSeconds;
        var dry = new float[totalSamples];
        var rng = new XorRng((uint)(1911 + campusIdx * 7919));

        float stepSeconds = (float)StripSeconds / StepCount;
        var pluckFilter = Biquad.BandPass(3400f, 2.2f);

        for (int e = 0; e < score.Length; e++)
        {
            NoteEvent ev = score[e];
            int tine = Clamp(ev.tine, 0, CombTineCount - 1);
            float vel = Clamp(ev.vel, 0.25f, 1f);
            float cents = detuneCents != null && tine < detuneCents.Length ? detuneCents[tine] : 0f;
            float f1 = 440f * Pow(2f, (CombMidi[tine] - 69f) / 12f + cents / 1200f);

            // Euler-Bernoulli cantilever beam modal ratios: 1 : 6.2669 : 17.5475
            const float r2 = 6.2669f;
            const float r3 = 17.5475f;
            float w1 = NyquistWindow(f1);
            float w2 = NyquistWindow(r2 * f1);
            float w3 = NyquistWindow(r3 * f1);
            float wh2 = NyquistWindow(2f * f1);
            float wh3 = NyquistWindow(3f * f1);

            float alpha1 = 2.15f * Pow(f1 / 440f, 0.52f);
            float alpha2 = 12f * alpha1 + 22f;
            float alpha3 = 30f * alpha1 + 80f;
            float beta2 = 2.4f * alpha1;
            float beta3 = 4.2f * alpha1;

            float a2 = (0.14f + 0.12f * vel) * w2;
            float a3 = (0.04f + 0.05f * vel) * w3;
            float b2 = 0.18f * Pow(vel, 0.8f) * wh2;
            float b3 = 0.06f * vel * wh3;

            int startSample = RoundToInt(ev.step * stepSeconds * SampleRate) % totalSamples;
            float decaySec = Clamp(5.2f / alpha1, 1.2f, 3.6f);
            int noteLen = Min(totalSamples, RoundToInt(decaySec * SampleRate));

            float invFs = 1f / SampleRate;
            float atkDecay = Exp(-invFs / 0.0018f);
            float bendDecay = Exp(-invFs / 0.014f);
            float plkDecay = Exp(-invFs / 0.0024f);
            float e1Step = Exp(-alpha1 * invFs);
            float e2Step = Exp(-alpha2 * invFs);
            float e3Step = Exp(-alpha3 * invFs);
            float eh2Step = Exp(-beta2 * invFs);
            float eh3Step = Exp(-beta3 * invFs);

            float atkRem = 1f;
            float bendRem = 1f;
            float plkEnv = 0.16f * Pow(vel, 1.2f);
            float e1 = 1f, e2 = 1f, e3 = 1f, eh2 = 1f, eh3 = 1f;
            float omega1 = 2f * PI * f1 * invFs;
            float bendDepth = 0.08f * vel;

            pluckFilter.Reset();

            for (int i = 0; i < noteLen; i++)
            {
                float atk = 1f - atkRem;
                float phi = omega1 * i + bendDepth * (1f - bendRem);

                float modal = w1 * e1 * Sin(phi);
                if (a2 > 0.0001f && e2 > 0.0005f) modal += a2 * e2 * Sin(r2 * phi);
                if (a3 > 0.0001f && e3 > 0.0005f) modal += a3 * e3 * Sin(r3 * phi);
                if (b2 > 0.0001f && eh2 > 0.0005f) modal += b2 * eh2 * Sin(2f * phi + 0.31f);
                if (b3 > 0.0001f && eh3 > 0.0005f) modal += b3 * eh3 * Sin(3f * phi + 1.17f);

                float sample = vel * atk * modal;
                if (plkEnv > 0.0004f)
                {
                    float impulse = pluckFilter.Process(rng.NextSigned());
                    sample += plkEnv * impulse;
                }

                // Circular modulo-N accumulation preserves seamless decay wrap-around.
                int pos = startSample + i;
                if (pos >= totalSamples) pos -= totalSamples;
                dry[pos] += sample;

                atkRem *= atkDecay;
                bendRem *= bendDecay;
                plkEnv *= plkDecay;
                e1 *= e1Step;
                e2 *= e2Step;
                e3 *= e3Step;
                eh2 *= eh2Step;
                eh3 *= eh3Step;
            }
        }

        // Three-stage wooden/cardstock resonance box (MODEL-09 fs = 22,050 Hz RBJ coefficients).
        var cav = Biquad.FromCoeffs(1.00814f, -1.97040f, 0.96790f, -1.97040f, 0.97603f);
        var plate = Biquad.FromCoeffs(1.02809f, -1.75946f, 0.83575f, -1.75946f, 0.86384f);
        var warm = Biquad.FromCoeffs(0.70173f, -0.03792f, 0.12076f, -0.41807f, 0.20264f);

        // Pre-warm biquad states on tail samples for periodic steady-state continuity.
        int preStart = totalSamples - PreWarmSamples;
        for (int i = preStart; i < totalSamples; i++)
        {
            float s = cav.Process(dry[i]);
            s = plate.Process(s);
            warm.Process(s);
        }

        var wet = new float[totalSamples];
        float peak = 0f;
        for (int i = 0; i < totalSamples; i++)
        {
            float s = cav.Process(dry[i]);
            s = plate.Process(s);
            s = warm.Process(s);
            wet[i] = s;
            float a = Abs(s);
            if (a > peak) peak = a;
        }

        if (!(peak > 1e-6f) || !float.IsFinite(peak))
            throw new InvalidOperationException("Silent synthesized melody for scene: " + scene);

        float invPeak = SafeMelodyPeak / peak;
        for (int i = 0; i < totalSamples; i++)
        {
            float scaled = wet[i] * invPeak;
            if (Abs(scaled) > 0.65f)
                scaled = SafeMelodyPeak * (float)Math.Tanh(scaled / SafeMelodyPeak);
            wet[i] = scaled;
        }

        float[] aligned = RotateToCalmestSeam(wet, 512);
        loopDiscontinuity = Abs(aligned[0] - aligned[aligned.Length - 1]);
        return aligned;
    }

    // =========================================================================
    // 6 Procedural Royalty-Free Ambient Loops (Quarter-Cosine Equal-Power OLA)
    // =========================================================================

    internal static float[] SynthesizeAmbient(int ambientIndex, out float loopDiscontinuity)
    {
        int idx = ((ambientIndex % AmbientCount) + AmbientCount) % AmbientCount;
        int n = SampleRate * StripSeconds;
        int rawLen = n + OlaFadeSamples;
        var raw = new float[rawLen];
        var rng = new XorRng((uint)(4129 + idx * 65537));

        switch (idx)
        {
            case 0: FillCorridorDrizzle(raw, ref rng); break;
            case 1: FillShelteredRain(raw, ref rng); break;
            case 2: FillLakesideRipples(raw, ref rng); break;
            case 3: FillGinkgoLeaves(raw, ref rng); break;
            case 4: FillTrackGuitarNight(raw, ref rng); break;
            default: FillOldLibraryClock(raw, ref rng); break;
        }

        // Quarter-cosine equal-power OLA crossfade into N-sample seamless loop.
        var looped = new float[n];
        for (int i = 0; i < OlaFadeSamples; i++)
        {
            float theta = (PI * 0.5f) * i / OlaFadeSamples;
            looped[i] = Sin(theta) * raw[i] + Cos(theta) * raw[n + i];
        }
        Array.Copy(raw, OlaFadeSamples, looped, OlaFadeSamples, n - OlaFadeSamples);

        // Normalize to safe peak <= 0.66f with soft-knee limiting.
        float peak = 0f;
        for (int i = 0; i < n; i++)
        {
            float a = Abs(looped[i]);
            if (a > peak) peak = a;
        }
        if (!(peak > 1e-6f) || !float.IsFinite(peak))
            throw new InvalidOperationException("Silent synthesized ambient strip: " + idx);

        float scale = SafeAmbientPeak / peak;
        for (int i = 0; i < n; i++)
        {
            float v = looped[i] * scale;
            if (Abs(v) > 0.60f)
                v = SafeAmbientPeak * (float)Math.Tanh(v / SafeAmbientPeak);
            looped[i] = v;
        }

        float[] aligned = RotateToCalmestSeam(looped, 512);
        loopDiscontinuity = Abs(aligned[0] - aligned[aligned.Length - 1]);
        return aligned;
    }

    static void FillCorridorDrizzle(float[] buf, ref XorRng rng)
    {
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var midBand = Biquad.BandPass(1750f, 1.0f);
        var lowBed = Biquad.LowPass(620f, 0.7f);
        float dropEnv = 0f, dropPhase = 0f, dropFreq = 1800f, dropDecay = 0.985f;
        int nextDrop = 220;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pink = NextPink(ref p0, ref p1, ref p2, rng.NextSigned());
            float breeze = 0.84f + 0.16f * Sin(2f * PI * t / 6f);

            if (i >= nextDrop)
            {
                dropEnv = 0.24f + 0.28f * rng.NextFloat();
                dropFreq = 1250f + 2250f * rng.NextFloat();
                dropPhase = 0f;
                dropDecay = Exp(-1f / (SampleRate * (0.0045f + 0.0055f * rng.NextFloat())));
                nextDrop = i + 180 + (int)(rng.NextFloat() * 1450f);
            }

            float drop = 0f;
            if (dropEnv > 0.0005f)
            {
                drop = dropEnv * Sin(dropPhase);
                dropPhase += 2f * PI * dropFreq / SampleRate;
                dropEnv *= dropDecay;
            }

            buf[i] = (0.55f * midBand.Process(pink) + 0.45f * lowBed.Process(pink)) * breeze + drop * 0.42f;
        }
    }

    static void FillShelteredRain(float[] buf, ref XorRng rng)
    {
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var roofLow = Biquad.LowPass(245f, 0.75f);
        var roofLow2 = Biquad.LowPass(320f, 0.70f);
        var eavesRes = Biquad.BandPass(175f, 2.6f);
        float dripEnv = 0f, dripPhase = 0f, dripFreq = 520f;
        int nextDrip = 1800;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pink = NextPink(ref p0, ref p1, ref p2, rng.NextSigned());
            float muffled = roofLow2.Process(roofLow.Process(pink));
            float cavity = eavesRes.Process(pink);
            float swell = 0.88f + 0.12f * Sin(2f * PI * t / 4f + 0.7f);

            if (i >= nextDrip)
            {
                dripEnv = 0.14f + 0.12f * rng.NextFloat();
                dripFreq = 420f + 340f * rng.NextFloat();
                dripPhase = 0f;
                nextDrip = i + 2800 + (int)(rng.NextFloat() * 5200f);
            }

            float drip = 0f;
            if (dripEnv > 0.0004f)
            {
                drip = dripEnv * Sin(dripPhase);
                dripPhase += 2f * PI * dripFreq / SampleRate;
                dripEnv *= 0.994f;
            }

            buf[i] = (muffled * 0.78f + cavity * 0.28f) * swell + drip * 0.25f;
        }
    }

    static void FillLakesideRipples(float[] buf, ref XorRng rng)
    {
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var waterLp = Biquad.LowPass(370f, 0.72f);
        var airBp = Biquad.BandPass(1150f, 1.3f);
        float bubEnv = 0f, bubT = 0f, bubF0 = 780f;
        int nextBub = 1200;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pink = NextPink(ref p0, ref p1, ref p2, rng.NextSigned());
            float waveEnv = 0.54f + 0.26f * Sin(2f * PI * 3f * t / StripSeconds)
                + 0.16f * Sin(2f * PI * 5f * t / StripSeconds + 1.3f);

            if (i >= nextBub)
            {
                bubEnv = 0.18f + 0.14f * rng.NextFloat();
                bubF0 = 680f + 850f * rng.NextFloat();
                bubT = 0f;
                nextBub = i + 3200 + (int)(rng.NextFloat() * 7200f);
            }

            float bubble = 0f;
            if (bubEnv > 0.0004f)
            {
                bubble = bubEnv * Exp(-85f * bubT) * Sin(2f * PI * (bubF0 * bubT + 780f * bubT * bubT));
                bubT += 1f / SampleRate;
                if (bubT > 0.08f) bubEnv = 0f;
            }

            buf[i] = waterLp.Process(pink) * waveEnv * 0.85f + airBp.Process(pink) * (0.14f + 0.10f * waveEnv) + bubble * 0.30f;
        }
    }

    static void FillGinkgoLeaves(float[] buf, ref XorRng rng)
    {
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var leafLow = Biquad.BandPass(1450f, 1.4f);
        var leafHigh = Biquad.BandPass(2850f, 1.6f);
        var airLow = Biquad.LowPass(260f, 0.7f);
        float tickEnv = 0f;
        int nextTick = 600;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float white = rng.NextSigned();
            float pink = NextPink(ref p0, ref p1, ref p2, white);
            float gust = 0.44f + 0.32f * Sin(2f * PI * 2f * t / StripSeconds)
                + 0.18f * Sin(2f * PI * 3f * t / StripSeconds + 0.9f);
            float flutter = 0.70f + 0.30f * Sin(38f * t + 3.2f * Sin(11f * t));

            if (i >= nextTick)
            {
                tickEnv = 0.18f + 0.22f * rng.NextFloat();
                nextTick = i + 900 + (int)(rng.NextFloat() * 3400f);
            }

            float tick = tickEnv * white;
            tickEnv *= 0.965f;

            buf[i] = airLow.Process(pink) * 0.42f
                + (leafLow.Process(pink) * 0.58f + leafHigh.Process(pink) * 0.36f) * gust * flutter
                + leafHigh.Process(tick) * 0.45f;
        }
    }

    static void FillTrackGuitarNight(float[] buf, ref XorRng rng)
    {
        // Warm summer night air bed + soft distant plucked acoustic pentatonic arpeggio.
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var nightAir = Biquad.LowPass(320f, 0.7f);
        var cricketBp = Biquad.BandPass(3450f, 5.5f);
        var guitarLp = Biquad.LowPass(920f, 0.75f);

        // Distant pentatonic guitar arpeggio (D3, A3, D4, F#4, A4, E4, B3, G3)
        float[] freqs = { 146.83f, 220.00f, 293.66f, 369.99f, 440.00f, 329.63f, 246.94f, 196.00f };
        int[] pattern = { 0, 1, 2, 3, 4, 3, 2, 1, 7, 1, 6, 2, 5, 2, 6, 1 };
        int stepSamples = (SampleRate * StripSeconds) / pattern.Length;

        var guitarDry = new float[buf.Length];
        for (int k = 0; k < pattern.Length + 2; k++)
        {
            int start = k * stepSamples;
            if (start >= buf.Length) break;
            float f = freqs[pattern[k % pattern.Length]];
            int len = Min(buf.Length - start, SampleRate * 2);
            float invFs = 1f / SampleRate;
            for (int j = 0; j < len; j++)
            {
                float t = j * invFs;
                float env = (1f - Exp(-t / 0.008f)) * Exp(-t * 2.2f);
                float tone = Sin(2f * PI * f * t) + 0.36f * Sin(4f * PI * f * t) + 0.14f * Sin(6f * PI * f * t);
                guitarDry[start + j] += env * tone * 0.34f;
            }
        }

        // Add soft 95 ms distant track echo to the guitar stem.
        int delay = RoundToInt(0.095f * SampleRate);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pink = NextPink(ref p0, ref p1, ref p2, rng.NextSigned());
            float g = guitarDry[i] + (i >= delay ? 0.32f * guitarDry[i - delay] : 0f);
            float gWarm = guitarLp.Process(g);
            float cricketPulse = Max(0f, Sin(2f * PI * 3.5f * t)) * (0.5f + 0.5f * Sin(2f * PI * t / 3f));
            float cricket = cricketBp.Process(pink) * cricketPulse * 0.065f;
            buf[i] = nightAir.Process(pink) * 0.32f + cricket + gWarm * 0.72f;
        }
    }

    static void FillOldLibraryClock(float[] buf, ref XorRng rng)
    {
        float p0 = 0f, p1 = 0f, p2 = 0f;
        var roomLp = Biquad.LowPass(230f, 0.72f);
        var paperBp = Biquad.BandPass(1350f, 1.2f);
        var pageArch = Biquad.BandPass(420f, 1.5f);

        float[] pageTimes = { 2.2f, 6.4f, 10.1f };
        float bellTime = 4.6f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pink = NextPink(ref p0, ref p1, ref p2, rng.NextSigned());
            float sample = roomLp.Process(pink) * 0.34f;

            // Gentle 3-phase page-turn gestures.
            for (int p = 0; p < pageTimes.Length; p++)
            {
                float dt = t - pageTimes[p];
                if (dt > -0.05f && dt < 0.55f)
                {
                    float lift = GaussPulse(dt, 0.07f, 0.028f);
                    float arch = GaussPulse(dt, 0.22f, 0.090f);
                    float settle = GaussPulse(dt, 0.39f, 0.026f);
                    sample += paperBp.Process(pink) * (0.45f * lift + 0.28f * settle)
                        + pageArch.Process(pink) * (0.62f * arch);
                }
            }

            // Distant soft wooden clock bell chime (1 : 2.0 : 2.756 soft partials).
            float bt = t - bellTime;
            if (bt >= 0f && bt < 3.6f)
            {
                float atk = 1f - Exp(-bt / 0.012f);
                float bell = atk * (
                    0.22f * Exp(-1.35f * bt) * Sin(2f * PI * 392f * bt) +
                    0.09f * Exp(-2.60f * bt) * Sin(2f * PI * 784f * bt) +
                    0.04f * Exp(-4.20f * bt) * Sin(2f * PI * 1080.35f * bt));
                sample += bell;
            }

            buf[i] = sample;
        }
    }

    static float NextPink(ref float p0, ref float p1, ref float p2, float white)
    {
        p0 = 0.99765f * p0 + 0.0990460f * white;
        p1 = 0.96300f * p1 + 0.2965164f * white;
        p2 = 0.57000f * p2 + 1.0526913f * white;
        return 0.18f * (p0 + p1 + p2 + 0.1848f * white);
    }

    static float GaussPulse(float t, float center, float width)
    {
        float d = (t - center) / width;
        return Exp(-d * d);
    }

    static float NyquistWindow(float freq)
    {
        const float lo = SampleRate * 0.40f; // 8820.0 Hz
        const float hi = SampleRate * 0.47f; // 10363.5 Hz
        if (freq <= lo) return 1f;
        if (freq >= hi) return 0f;
        float u = (freq - lo) / (hi - lo);
        return 1f - u * u * (3f - 2f * u);
    }

    // Cyclically rotates a periodic waveform by <= searchWindow samples to the calmest seam
    // where adjacent boundary delta |x[0] - x[N-1]| is near zero with zero waveform distortion.
    static float[] RotateToCalmestSeam(float[] data, int searchWindow)
    {
        int n = data.Length;
        int limit = Min(n, Max(16, searchWindow));
        int best = 0;
        float bestScore = float.PositiveInfinity;

        for (int k = 0; k < limit; k++)
        {
            int prev = k == 0 ? n - 1 : k - 1;
            float diff = Abs(data[k] - data[prev]);
            float score = diff + 0.05f * Abs(data[k]);
            if (score < bestScore)
            {
                bestScore = score;
                best = k;
            }
        }

        if (best == 0) return data;
        var rotated = new float[n];
        int tail = n - best;
        Array.Copy(data, best, rotated, 0, tail);
        Array.Copy(data, 0, rotated, tail, best);
        return rotated;
    }

    // =========================================================================
    // 10-Campus Regional Mode Punched Strip Scores (48 steps = 12.0 seconds)
    // =========================================================================

    static NoteEvent[] BuildCampusScore(int campusIndex, out float[] detuneCents)
    {
        detuneCents = null;
        int[] melody;
        int[] bass;

        switch (campusIndex)
        {
            case 0: // Xiasha - D major Jiangnan pentatonic (D, E, F#, A, B)
                melody = new[]
                {
                    17, -1, 19, -1, 21, -1, 19, 17, 14, -1, 12, -1, 14, -1, -1, -1,
                    17, -1, 21, -1, 24, -1, 21, 19, 17, -1, 14, -1, 12, -1, -1, -1,
                    19, -1, 21, -1, 17, -1, 14, -1, 12, -1, 14, 17, 14, -1, 12, -1
                };
                bass = new[] { 1, 3, 4, 3, 1, 4, 3, 1, 6, 3, 4, 1 };
                break;

            case 1: // Jiaogong - G Zhi warm old-town pentatonic (G, A, B, D, E)
                melody = new[]
                {
                    10, -1, 12, -1, 14, -1, 17, -1, 14, -1, 12, 10, 12, -1, -1, -1,
                    17, -1, 19, -1, 22, -1, 19, -1, 17, -1, 14, -1, 12, -1, -1, -1,
                    14, -1, 17, 14, 12, -1, 10, -1, 12, -1, 14, -1, 10, -1, -1, -1
                };
                bass = new[] { 2, 1, 3, 2, 2, 4, 3, 1, 2, 3, 1, 2 };
                break;

            case 2: // Tonglu - A Yu Fuchun mountain-water pentatonic (A, C, D, E, G)
                melody = new[]
                {
                    12, -1, 15, -1, 17, -1, 19, -1, 17, 15, 12, -1, 10, -1, -1, -1,
                    15, -1, 17, -1, 22, -1, 19, -1, 17, -1, 15, -1, 12, -1, -1, -1,
                    19, -1, 17, -1, 15, -1, 12, 10, 12, -1, 15, -1, 12, -1, -1, -1
                };
                bass = new[] { 3, 0, 1, 2, 3, 0, 2, 3, 1, 2, 0, 3 };
                break;

            case 3: // GdutDxc - C Gong Lingnan breezy summer night (microtonal F+18c, B-22c)
                detuneCents = new float[CombTineCount];
                detuneCents[8] = 18f;
                detuneCents[20] = 18f;
                detuneCents[14] = -22f;
                detuneCents[26] = -22f;
                melody = new[]
                {
                    15, -1, 17, 19, 22, -1, 19, -1, 17, -1, 15, 12, 10, -1, -1, -1,
                    15, -1, 19, -1, 20, -1, 19, 17, 15, -1, 14, -1, 12, -1, -1, -1,
                    17, -1, 19, -1, 22, -1, 19, 17, 15, -1, 12, -1, 15, -1, -1, -1
                };
                bass = new[] { 0, 2, 3, 2, 0, 2, 3, 5, 2, 3, 2, 0 };
                break;

            case 4: // YnuChenggong - D Yu plateau starlit pentatonic (D, F, G, A, C)
                melody = new[]
                {
                    17, -1, 20, -1, 22, -1, 24, -1, 22, -1, 20, 17, 15, -1, -1, -1,
                    17, -1, 15, -1, 12, -1, 15, 17, 20, -1, 17, -1, 15, -1, -1, -1,
                    22, -1, 20, -1, 17, -1, 15, -1, 12, -1, 15, -1, 17, -1, -1, -1
                };
                bass = new[] { 1, 0, 2, 3, 1, 2, 0, 1, 3, 2, 0, 1 };
                break;

            case 5: // ScutGzic - F Gong Pearl River bright pentatonic + Bb suspension
                melody = new[]
                {
                    20, -1, 22, -1, 24, -1, 22, 20, 17, -1, 15, -1, 13, -1, 15, -1,
                    17, -1, 20, -1, 22, -1, 20, -1, 17, 15, 12, -1, 15, -1, -1, -1,
                    20, -1, 17, -1, 15, -1, 13, 12, 15, -1, 17, -1, 20, -1, -1, -1
                };
                bass = new[] { 0, 1, 2, 3, 0, 2, 3, 0, 1, 2, 0, 3 };
                break;

            case 6: // GdutLongdong - F Shang sunlit mango lane pentatonic (F, G, Bb, C, D)
                melody = new[]
                {
                    15, 17, 20, -1, 22, -1, 20, -1, 17, 15, 13, -1, 15, -1, -1, -1,
                    20, -1, 22, 25, 22, -1, 20, -1, 17, -1, 15, -1, 17, -1, -1, -1,
                    20, -1, 17, 15, 13, -1, 10, -1, 13, -1, 15, -1, 17, -1, -1, -1
                };
                bass = new[] { 0, 2, 1, 0, 5, 2, 1, 0, 2, 1, 5, 0 };
                break;

            case 7: // GdutJieyang - G Chaoshan Qingliu pentatonic (B+10c shimmer)
                detuneCents = new float[CombTineCount];
                detuneCents[4] = 10f;
                detuneCents[14] = 10f;
                detuneCents[26] = 10f;
                melody = new[]
                {
                    22, -1, 24, -1, 26, -1, 24, 22, 19, -1, 17, -1, 14, -1, -1, -1,
                    17, -1, 19, -1, 22, -1, 19, -1, 17, -1, 14, 12, 10, -1, -1, -1,
                    14, -1, 17, -1, 19, -1, 17, 14, 12, -1, 14, -1, 10, -1, -1, -1
                };
                bass = new[] { 2, 4, 1, 2, 3, 1, 4, 2, 2, 1, 3, 2 };
                break;

            case 8: // GdutDongfeng - E Yu warm atelier waltz (E, G, A, B, D)
                melody = new[]
                {
                    19, -1, 22, 19, 17, -1, 14, -1, 12, 14, 17, -1,
                    19, -1, 24, 22, 19, -1, 17, -1, 14, -1, -1, -1,
                    22, -1, 19, 17, 14, -1, 17, -1, 14, 12, 10, -1,
                    12, -1, 14, -1, 17, -1, 14, -1, 12, -1, -1, -1
                };
                bass = new[] { 2, 1, 4, 3, 2, 4, 1, 3, 2, 1, 4, 2 };
                break;

            default: // YnuDonglu - A Zhi Dianchi heritage pentatonic (A, B, D, E, F#)
                melody = new[]
                {
                    12, -1, 14, -1, 17, -1, 19, -1, 21, -1, 19, 17, 14, -1, -1, -1,
                    24, -1, 21, -1, 19, -1, 17, -1, 14, -1, 12, -1, 14, -1, -1, -1,
                    17, -1, 19, -1, 21, -1, 17, -1, 14, -1, 12, -1, 14, -1, -1, -1
                };
                bass = new[] { 3, 1, 4, 3, 6, 4, 1, 3, 1, 4, 3, 6 };
                break;
        }

        var list = new List<NoteEvent>(64);
        for (int s = 0; s < StepCount; s++)
        {
            if (s % 4 == 0)
            {
                int b = bass[(s / 4) % bass.Length];
                list.Add(new NoteEvent(s, b, 0.56f));
            }
            int m = melody[s];
            if (m >= 0)
            {
                float accent = (s % 8 == 0) ? 0.88f : (s % 4 == 0 ? 0.78f : 0.68f);
                list.Add(new NoteEvent(s, m, accent));
            }
        }
        return list.ToArray();
    }
}
