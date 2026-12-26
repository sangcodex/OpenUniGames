#if UNITY_EDITOR
using System;
using OpenCampus.Embodiment;
using UnityEngine;

public partial class Letter
{
    // Exercise the player solver, independent of asynchronous GLB loading.
    static void CheckCreatureMotion(Action<bool, string> check)
    {
        Transform Bone(Transform parent, string name, float x, float y)
        {
            var bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.localPosition = new Vector3(x, y, 0f);
            return bone;
        }

        var root = new GameObject("Gait audit").transform;
        try
        {
            var visual = Bone(root, "Visual", 0f, 0f);
            var hips = Bone(visual, "Hips", 0f, .28f);
            var left = Bone(hips, "LeftUpperLeg", .1f, 0f);
            var right = Bone(hips, "RightUpperLeg", -.1f, 0f);
            var kneeL = Bone(left, "LeftLowerLeg", 0f, -.12f);
            var kneeR = Bone(right, "RightLowerLeg", 0f, -.12f);
            var map = new HumanoidBoneMap
            {
                Hips = hips,
                Head = Bone(hips, "Head", 0f, .45f),
                LeftUpperArm = Bone(hips, "LeftUpperArm", .14f, .31f),
                LeftUpperLeg = left, LeftLowerLeg = kneeL,
                RightUpperLeg = right, RightLowerLeg = kneeR,
                LeftFoot = Bone(kneeL, "LeftFoot", 0f, -.11f),
                RightFoot = Bone(kneeR, "RightFoot", 0f, -.11f)
            };
            var driver = new CreatureLocomotion3D(root, visual, LocomotionKind.HumanoidStylized, 1f);
            driver.BindLoadedHierarchy(visual, map);
            var frame = new ActorPoseFrame { roomScale = 1f };
            foreach (int fps in new[] { 30, 120 })
            {
                frame.position = frame.travel = Vector3.zero;
                driver.Step(in frame, 1f);
                frame.travel = -Vector3.forward * (2.62f / fps);
                int landings = 0;
                float slip = 0f;
                Transform planted = null;
                Vector3 anchor = default;
                for (int i = 0; i < fps * 2; ++i)
                {
                    frame.position += frame.travel;
                    driver.Step(in frame, 1f / fps);
                    if (planted != null)
                    {
                        slip = Mathf.Max(slip, (anchor - planted.position).magnitude);
                        planted = null;
                    }
                    if (!driver.FootDown) continue;
                    planted = ++landings % 2 == 0 ? map.LeftFoot : map.RightFoot;
                    anchor = planted.position;
                }
                check(landings == 8 && slip < .002f, $"grounded distance and stance at {fps} Hz");
            }

            frame = new ActorPoseFrame { support = (p, ceiling, r) => p.x > 0f ? .111f : 0f };
            driver.Step(in frame, 1f);
            check(Mathf.Abs(map.LeftFoot.position.y - .161f) < .002f &&
                  Mathf.Abs(map.RightFoot.position.y - .05f) < .002f, "feet straddle one snow tread");
            frame.support = (p, ceiling, r) => -p.z;
            driver.Step(in frame, 1f);
            var slope = (Vector3.up + Vector3.forward).normalized;
            check(Vector3.Dot(map.LeftFoot.rotation * Vector3.up, slope) > .999f &&
                  Vector3.Dot(map.RightFoot.rotation * Vector3.up, slope) > .999f, "45-degree folded bridge");
            frame.seat = new Vector3(0f, .5f, .2f);
            for (int i = 0; i < 30; ++i) driver.Step(in frame, 1f / 60f);
            check((root.position - frame.seat.Value).sqrMagnitude < .00001f &&
                  Mathf.Abs(map.LeftFoot.position.y - .55f) < .002f &&
                  Mathf.Abs(map.RightFoot.position.y - .55f) < .002f, "settle on studio seat");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
}
#endif
