// Per-instance face timing. Deliberately independent of the scene and global Random.
using System;

namespace OpenCampus.Embodiment
{
    internal sealed class NaiwaFaceMotion
    {
        // Order matches the authoring tool, never assumed to be the imported order.
        internal static readonly string[] Names = {
            "Blink_L", "Blink_R", "Smile", "BellyLaugh", "SideGlance", "ShockPanic",
            "WinkTongue", "PuffedAngry", "MartialFocus", "MouthOpen",
            "LookLeft", "LookRight", "LookUp", "LookDown"
        };

        internal readonly float[] Weights = new float[Names.Length];
        internal NaiwaExpressionMood Mood;
        internal float Smile;
        internal float MouthOpen;
        internal float GazeX { get; private set; }
        internal float GazeY { get; private set; }

        readonly Random _random;
        float _blinkTime;
        float _voice;

        internal NaiwaFaceMotion(int seed)
        {
            _random = new Random(seed);
            _blinkTime = -(.6f + 3f * (float)_random.NextDouble());
        }

        static float Clamp(float x, float min = 0f, float max = 1f)
        {
            return float.IsNaN(x) ? 0f : Math.Min(max, Math.Max(min, x));
        }

        static float CloseLid(float t)
        {
            // Close in 65 ms, hold 30 ms, reopen over 115 ms.
            float u = Clamp(t < .095f ? t / .065f : (.21f - t) / .115f);
            return u * u * (3f - 2f * u);
        }

        internal void Step(float seconds, float aimX, float aimY)
        {
            float dt = Clamp(seconds, 0f, .08f);
            _blinkTime += dt;
            if (_blinkTime >= .22f)
                _blinkTime = -2.1f - 3.4f * (float)_random.NextDouble();

            float blend = 1f - (float)Math.Exp(-14f * dt);
            GazeX += (Clamp(aimX, -1f) - GazeX) * blend;
            GazeY += (Clamp(aimY, -1f) - GazeY) * blend;
            _voice += (Clamp(MouthOpen) - _voice) * blend;

            int active = Mood switch
            {
                NaiwaExpressionMood.BellyLaugh => 3,
                NaiwaExpressionMood.SideGlance => 4,
                NaiwaExpressionMood.ShockPanic => 5,
                NaiwaExpressionMood.WinkTongue => 6,
                NaiwaExpressionMood.PuffedAngry => 7,
                NaiwaExpressionMood.MartialFocus => 8,
                _ => 2
            };
            float remaining = 1f;
            for (int i = 2; i <= 8; ++i)
            {
                float goal = i != active ? 0f : i == 2 ? Clamp(Smile) : 1f;
                Weights[i] += (goal - Weights[i]) * blend;
                remaining -= Weights[i];
            }

            // Each eyelid and the mouth have disjoint support. Only the unused
            // part of a region can blink, look around or respond to speech.
            remaining = Clamp(remaining);
            Weights[0] = remaining * CloseLid(_blinkTime);
            Weights[1] = remaining * CloseLid(_blinkTime - .008f);
            Weights[9] = remaining * _voice;
            float eyes = (remaining - Math.Max(Weights[0], Weights[1])) /
                         Math.Max(1f, Math.Abs(GazeX) + Math.Abs(GazeY));
            Weights[10] = eyes * Math.Max(0f, GazeX);
            Weights[11] = eyes * Math.Max(0f, -GazeX);
            Weights[12] = eyes * Math.Max(0f, GazeY);
            Weights[13] = eyes * Math.Max(0f, -GazeY);
        }
    }
}
