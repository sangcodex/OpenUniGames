#if UNITY_EDITOR
using System;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    internal static class NaiwaFaceAudit
    {
        internal static void Check(Action<bool, string> check)
        {
            var motion = new NaiwaFaceMotion(17);
            bool blinked = false, safe = true;
            for (int i = 0; i < 1800; i++)
            {
                motion.Mood = i < 600 ? NaiwaExpressionMood.Neutral : (NaiwaExpressionMood)(i / 53 % 7);
                motion.MouthOpen = i < 600 ? .5f : 2f;
                motion.Step(1f / 60f, 1f, .65f);
                float[] w = motion.Weights;
                float expression = 0f;
                for (int j = 2; j <= 8; j++) expression += w[j];
                blinked |= i < 600 && w[0] > .9f;
                safe &= expression + Mathf.Max(w[0], w[1]) + w[10] + w[11] + w[12] + w[13] <= 1.0001f;
                safe &= expression + w[9] <= 1.0001f;
                foreach (float value in w) safe &= value >= 0f && value <= 1.0001f;
            }
            check(blinked && safe, "Native blink, mood, gaze and speech stay within per-region limits");

            foreach (float full in new[] { 1f, 100f })
            {
                var actor = new GameObject("Face check");
                var mesh = new Mesh();
                try
                {
                    var head = new GameObject("Head").transform;
                    head.SetParent(actor.transform, false);
                    var skin = actor.AddComponent<SkinnedMeshRenderer>();
                    mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
                    mesh.triangles = new[] { 0, 1, 2 };
                    skin.sharedMesh = mesh;
                    string[] names = NaiwaFaceMotion.Names;
                    var delta = new[] { Vector3.up, Vector3.zero, Vector3.zero };
                    for (int i = names.Length - 1; i > 0; i--)
                        mesh.AddBlendShapeFrame(names[i], full, delta, null, null);
                    check(NaiwaFaceDriver.TryBind(actor.transform, head) == null,
                          "A partial face remains eligible for the overlay");
                    mesh.AddBlendShapeFrame(names[0], full, delta, null, null);
                    var driver = NaiwaFaceDriver.TryBind(actor.transform, head);
                    driver.Motion.Mood = NaiwaExpressionMood.WinkTongue;
                    driver.LookAt(new Vector3(1f, 0f, -1f), 1f);
                    driver.Sample(1f / 60f);
                    int wink = mesh.GetBlendShapeIndex("WinkTongue");
                    float first = skin.GetBlendShapeWeight(wink);
                    check(first > 0f && first < full, "Expression begins with a crossfade");
                    for (int i = 0; i < 240; i++) driver.Sample(1f / 60f);
                    check(Mathf.Abs(skin.GetBlendShapeWeight(wink) / full - 1f) < .001f &&
                          skin.GetBlendShapeWeight(mesh.GetBlendShapeIndex("Blink_L")) == 0f,
                          "Reordered shapes use the imported frame weight and preserve the wink");
                    float angle = Quaternion.Angle(Quaternion.identity, head.localRotation);
                    check(angle > 1f && angle < 8.1f, "Photo gaze does not accumulate on a frozen pose");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(actor);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
            }
        }
    }
}
#endif
