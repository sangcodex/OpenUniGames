using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed class LoopMail
{
    internal enum Result { None, Empty, Ink, Apart, Posted, Complete }
    internal static readonly Rect Field = Rect.MinMaxRect(65, 142, 1215, 590);
    readonly WindTrace line = new(7, 29, 2600);
    readonly Vector2[] letters = new Vector2[3];
    Vector2 velocity;
    bool steering;
    float elapsed, delay;
    int mask, posted;

    internal IReadOnlyList<Vector3> Trail => line.Trail;
    internal IReadOnlyList<Vector3> Loop => line.Loop;
    internal Vector2 Position { get; private set; }
    internal Vector2 Ink { get; private set; }
    internal int Round { get; private set; }
    internal int Kind => Round % 4;
    internal int Count => Kind == 3 ? 3 : Kind == 1 ? 2 : 1;
    internal bool Present(int i) => i < Count && (mask & (1 << i)) == 0;
    internal Vector2 Letter(int i) => letters[i];
    internal bool Delivered(int i) => Flash > 0 && (posted & 1 << i) != 0;
    internal int Sent { get; private set; }
    internal Result Feedback { get; private set; }
    internal float Flash { get; private set; }
    internal bool Waiting => delay > 0;
    internal float Bank => Clamp(-velocity.x * .064f, -24, 24);

    internal LoopMail() => Start(0);

    internal void Start(int round)
    {
        Round = round;
        Position = new Vector2(430, 358);
        velocity = Vector2.zero;
        steering = false;
        elapsed = delay = Flash = 0;
        mask = posted = 0;
        Feedback = Result.None;
        ClearLine();
        MoveLetters();
    }

    void MoveLetters()
    {
        float phase = (Round / 4) * 1.81f;
        float t = elapsed + phase, flip = Round / 4 % 2 == 0 ? 1 : -1;
        Vector2 Place(float x, float y) => new(640 + x * flip, 362 + y);
        switch (Kind)
        {
            case 0:
                letters[0] = Place(20 + 23 * Sin(t), 17 * Cos(.84f * t));
                break;
            case 1:
                letters[0] = Place(-111 + 32 * Sin(t), 48 * Cos(t));
                letters[1] = Place(111 - 32 * Sin(t), -48 * Cos(t));
                break;
            case 2:
                letters[0] = Place(-132 + 70 * Sin(1.3f * t), 59 * Cos(.93f * t));
                Ink = Place(75 + 60 * Cos(t), 75 * Sin(.74f * t));
                break;
            case 3:
                for (int i = 0; i < 3; i++)
                {
                    if (!Present(i)) continue;
                    float a = t * .43f + i * PI * 2 / 3;
                    letters[i] = Place(265 * Cos(a), 136 * Sin(a));
                }
                Ink = Place(42 * Sin(t), 31 * Cos(t));
                break;
        }
    }

    static Vector2 Bound(Vector2 point) => new(Clamp(point.x, Field.xMin, Field.xMax), Clamp(point.y, Field.yMin, Field.yMax));

    internal void Begin(Vector2 point)
    {
        Position = Bound(point);
        ClearLine();
    }

    internal void ClearLine() => line.Reset(Position);

    internal Result Step(Vector2 input, Vector2? pointer, bool slack, float dt)
    {
        if (dt <= 0) return Result.None;
        elapsed += dt;
        Flash = Max(0, Flash - dt);
        if (delay > 0)
        {
            delay -= dt;
            if (delay <= 0) Start(Round + 1);
            return Result.None;
        }
        MoveLetters();
        if (pointer.HasValue) steering = false;
        else if (input.sqrMagnitude > 0) steering = true;
        var motion = Vector2.ClampMagnitude(input, 1) * 355;
        velocity = pointer.HasValue ? Vector2.ClampMagnitude((pointer.Value - Position) / dt, 620) :
            Vector2.Lerp(velocity, motion, 1 - Exp(-dt * 16));
        Vector2 point = pointer ?? (Position + velocity * dt);
        Position = Bound(point);
        if (slack)
        {
            ClearLine();
            return Result.None;
        }
        // Keep the keyboard catch radius while the kite coasts after key-up.
        if (!line.Add(Position, steering ? 10 : 0)) return Result.None;
        posted = 0;
        Feedback = Post();
        Flash = 1.15f;
        if (Feedback == Result.Complete) delay = 2.6f;
        return Feedback;
    }

    Result Post()
    {
        if (Kind >= 2 && line.Contains(Ink)) return Result.Ink;
        int caught = 0;
        for (int i = 0; i < Count; ++i)
            if (Present(i) && line.Contains(letters[i])) caught |= 1 << i;
        if (caught == 0) return Result.Empty;
        if (Kind == 1 && caught != 3) return Result.Apart;
        mask |= caught;
        posted = caught;
        for (int n = caught; n > 0; n >>= 1) Sent += n & 1;
        return mask == (1 << Count) - 1 ? Result.Complete : Result.Posted;
    }
}
