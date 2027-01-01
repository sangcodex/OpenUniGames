using UnityEngine;
using static UnityEngine.Mathf;

internal readonly struct HopAim
{
    internal readonly Vector3 Span, Landing;
    internal readonly LakeSkip? Skip;

    internal HopAim(ExploreTrail trail, Letter.PaperHop hop)
    {
        Span = hop.Direction * hop.Range;
        Skip = trail.AcrossLake(hop.Direction, hop.Range);
        Landing = Skip?.Bank ?? trail.Preview(hop.Direction, hop.Range);
    }
}

internal readonly struct LakeSkip
{
    internal readonly Vector3 Start, Pad, Bank;

    internal LakeSkip(Vector3 start, Vector3 pad, Vector3 bank)
    {
        Start = start;
        Pad = pad;
        Bank = bank;
    }
}

public partial class Letter
{
    internal sealed class PaperHop
    {
        internal enum Beat { None, Jump, Fold, Launch, Land, Settle, Bounce }
        enum Phase { Foot, Jump, Aim, Leap, ToPad }
        const float JumpTime = .76f, Buffer = .19f, PressTime = .46f;
        Phase phase;
        float elapsed, duration;
        bool buffered, interrupted;

        internal bool Active => phase != Phase.Foot;
        internal bool Aiming => phase == Phase.Aim;
        internal bool Leaping => phase is Phase.Leap or Phase.ToPad;
        internal bool ToPad => phase == Phase.ToPad;
        internal LakeSkip? Crossing { get; private set; }
        internal Vector3? WaterFoot => Crossing is not LakeSkip path ? null :
            phase == Phase.ToPad ? Vector3.Lerp(path.Start, path.Pad, Progress) :
                                   Vector3.Lerp(path.Pad, path.Bank, Progress);
        internal float Charge { get; private set; }
        internal float Height { get; private set; }
        internal Vector3 Direction { get; private set; }
        internal float Distance { get; private set; }
        internal float Range => Lerp(2.05f, 5.45f, Charge);
        internal float Peak => Lerp(1.16f, 2.08f, Charge);
        internal float Progress => Leaping ? elapsed / duration : 0;
        internal float Fold { get; private set; }

        internal void Interrupt()
        {
            if (Aiming) phase = Phase.Foot;
            interrupted = true;
            buffered = false;
            if (!Leaping) Fold = 0;
        }

        internal Beat Step(bool pressed, bool held, Vector3 input, float stride, float dt, LakeSkip? skip = null)
        {
            var beat = Beat.None;
            if (!held || pressed) interrupted = false;
            held &= !interrupted;
            Distance = stride;
            if (phase == Phase.Foot)
            {
                Direction = input;
                if (!pressed) return beat;
                phase = Phase.Jump;
                duration = JumpTime;
                elapsed = Charge = 0;
                beat = Beat.Jump;
            }
            else if (Aiming)
            {
                if (held || input != Vector3.zero) Direction = input.normalized;
                if (held)
                {
                    Distance = 0;
                    Charge = Min(1, Charge + dt / PressTime);
                    return beat;
                }
                Launch();
                if (skip is LakeSkip plan && Vector3.Dot(Direction, Vector3.ProjectOnPlane(plan.Pad - plan.Start, Vector3.up).normalized) > .999f)
                {
                    Crossing = plan;
                    phase = Phase.ToPad;
                }
                beat = Beat.Launch;
            }
            else if (pressed && duration - elapsed <= Buffer) buffered = true;

            float next = Min(duration, elapsed + dt);
            if (Leaping)
            {
                if (!Crossing.HasValue && input != Vector3.zero)
                    Direction = Vector3.MoveTowards(Direction, input.normalized, dt * 2.7f);
                Distance = Range * (next - elapsed) / duration * Direction.magnitude;
                float t = next / duration;
                Height = Peak * 4 * t * (1 - t);
            }
            else
            {
                Direction = input;
                Height = JumpHeight(duration - next);
                Fold = MoveTowards(Fold, (held && next > .26f || buffered) ? 1 : 0, dt * 4.8f);
            }
            elapsed = next;
            if (elapsed < duration) return beat;

            if (phase == Phase.ToPad)
            {
                var path = Crossing.Value;
                if (Vector3.Dot(Direction, input) < -.5f)
                {
                    Direction = -Direction;
                    Crossing = new LakeSkip(path.Start, path.Pad, path.Start);
                }
                phase = Phase.Leap;
                buffered = false;
                elapsed = 0;
                return Beat.Bounce;
            }
            Crossing = null;
            bool leap = Leaping;
            if (!held && !buffered)
            {
                phase = Phase.Foot;
                Fold = 0;
                return leap ? Beat.Settle : Beat.Land;
            }
            phase = Phase.Aim;
            if (!leap) Direction = input.normalized;
            Charge = buffered ? .52f : 0;
            Fold = 1;
            buffered = false;
            if (held) return Beat.Fold;
            Launch();
            return Beat.Launch;
        }

        void Launch()
        {
            elapsed = 0;
            duration = Lerp(.58f, .86f, Charge);
            Direction = Direction.normalized;
            phase = Phase.Leap;
        }
    }
}
