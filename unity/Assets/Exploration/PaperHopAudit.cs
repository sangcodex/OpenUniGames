#if UNITY_EDITOR
using System;
using UnityEngine;
using Hop = Letter.PaperHop;

public static class PaperHopAudit
{
    public static void Check()
    {
        foreach (float dt in new[] { 1f / 60, 1f / 30, 1f / 120, .06f })
        {
            var jump = new Hop();
            float peak = 0, elapsed = 0;
            do
            {
                jump.Step(elapsed == 0, elapsed < .1f, Vector3.right, 3 * dt, dt);
                Require(jump.Direction == Vector3.right && Mathf.Abs(jump.Distance - 3 * dt) < .000001f,
                    $"ordinary walk at {elapsed}, {jump.Direction}, {jump.Distance:R} over {dt:R}");
                peak = Mathf.Max(peak, jump.Height);
                elapsed += dt;
                Require(elapsed < 1, "ordinary landing");
            }
            while (jump.Active);
            Require(Mathf.Abs(peak - 1.24f) < .002f && Mathf.Abs(elapsed - .76f) <= dt, "tap arc");

            Hop Fold()
            {
                var h = new Hop();
                for (int n = 0; n < 200 && !h.Aiming; n++)
                    h.Step(n == 0, true, Vector3.left, dt, dt);
                Require(h.Aiming && h.Height == 0, "hold to fold");
                return h;
            }

            float Launch(Hop h)
            {
                float distance = 0;
                int count = 0;
                do
                {
                    h.Step(false, false, Vector3.zero, dt, dt);
                    distance += h.Distance;
                    Require(++count < 200 && h.Height >= 0, "finite flight");
                }
                while (h.Active);
                return distance;
            }

            var shortHop = Fold();
            float min = Launch(shortHop);
            var longHop = Fold();
            for (int n = 0; n < 100; n++)
            {
                longHop.Step(false, true, Vector3.forward, dt, dt);
                Require(longHop.Aiming && longHop.Distance == 0, "aim stays still");
            }
            Require(longHop.Direction == Vector3.forward, "change heading");
            float expected = longHop.Range;
            float max = Launch(longHop);
            Require(min > 1 && max > min * 1.8f && Mathf.Abs(expected - max) < .01f, "range follows pressure");

            var chain = Fold();
            float preview = chain.Range;
            chain.Step(false, false, Vector3.left, dt, dt);
            float caught = chain.Distance;
            for (int n = 0; n < 100 && !chain.Aiming; n++)
            {
                chain.Step(n == 0, true, Vector3.zero, dt, dt);
                caught -= chain.Direction.x * chain.Distance;
            }
            Require(chain.Aiming && Mathf.Abs(caught - preview) < .001f, "catch at predicted distance");
            chain.Interrupt();
            chain.Step(false, false, Vector3.zero, 0, dt);
            Require(!chain.Active && chain.Distance == 0, "menu release cannot fire");

            var early = new Hop();
            for (float t = 0; t < .85f; t += dt)
            {
                bool press = t == 0 || t >= .64f && t - dt < .64f;
                early.Step(press, press, Vector3.right, dt, dt);
            }
            Require(early.Leaping, "buffer a late tap");
            early.Step(false, false, Vector3.left, dt, dt);
            Require(early.Direction.x < 1, "brake in the air");

            foreach (bool reverse in new[] { false, true })
            {
                var lake = Fold();
                var path = new LakeSkip(Vector3.zero, 2 * Vector3.left, 4 * Vector3.left);
                lake.Step(false, false, Vector3.left, 0, dt, path);
                bool bounced = false;
                for (int n = 0; n < 200 && lake.Active; n++)
                {
                    var beat = lake.Step(false, false, reverse ? Vector3.right : Vector3.zero, 0, dt);
                    if (beat != Hop.Beat.Bounce) continue;
                    Require(!bounced && lake.WaterFoot == path.Pad && lake.Height == 0, "one bounce at pad");
                    Require(lake.Crossing.Value.Bank == (reverse ? path.Start : path.Bank), "choose a bank");
                    bounced = true;
                }
                Require(bounced && !lake.Active && !lake.WaterFoot.HasValue, "finish on land");
            }
        }
        Debug.Log("HOP verified tap, pressure, aim, range, chain, interruption, buffer and steering");
    }

    static void Require(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException("Paper hop failed " + name);
    }
}
#endif
