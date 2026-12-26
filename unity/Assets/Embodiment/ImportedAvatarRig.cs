using System;
using System.Collections.Generic;
using GLTFast;
using OpenCampus.DIY;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>Node-index mappings captured from glTFast during a local avatar import.</summary>
    public sealed class ImportedAvatarRig : MonoBehaviour
    {
        public AvatarImportReport Report { get; private set; }
        public HumanoidBoneMap Bones { get; private set; }
        public bool HasExpressions => channels.Count > 0;
        public float YawDegrees { get; private set; }

        sealed class Channel
        {
            internal SkinnedMeshRenderer Renderer;
            internal int Index;
            internal float Last;
            internal readonly List<(string preset, float value, bool binary)> Binds = new();
        }

        readonly Dictionary<int, Transform> nodes = new();
        readonly Dictionary<int, List<SkinnedMeshRenderer>> faces = new();
        readonly HashSet<string> presets = new(StringComparer.Ordinal);
        readonly HashSet<string> overridesBlink = new(StringComparer.Ordinal);
        readonly List<Channel> channels = new();

        internal void TrackNodes(GameObjectInstantiator instantiator, AvatarImportReport report)
        {
            Report = report;
            instantiator.NodeCreated += (id, go) => nodes[(int)id] = go.transform;
            instantiator.MeshAdded += (go, id, name, result, joints, root, weights, part) =>
            {
                var renderer = go.GetComponent<SkinnedMeshRenderer>();
                if (renderer == null || renderer.sharedMesh.blendShapeCount == 0) return;
                if (!faces.TryGetValue((int)id, out var renderers)) faces[(int)id] = renderers = new();
                renderers.Add(renderer);
            };
        }

        internal void NormalizePose(Transform model, float yawOffset)
        {
            model.localRotation = Quaternion.identity;
            var map = Bones = UniversalRigMapper.TryDetect(model);
            // Authoritative VRM indices work with arbitrary or duplicate node names.
            Transform Resolve(string bone, Transform fallback) =>
                Report.Bones.TryGetValue(bone, out int id) && nodes.TryGetValue(id, out var node) ? node : fallback;

            if (Report.Bones.Count > 0)
            {
                map.IsAnalyticalActorArmature = false;
                map.Hips = Resolve("hips", map.Hips);
                map.Spine = Resolve("spine", map.Spine);
                map.Chest = Resolve("chest", map.Chest);
                map.UpperChest = Resolve("upperChest", map.UpperChest);
                map.Neck = Resolve("neck", map.Neck);
                map.Head = Resolve("head", map.Head);
                map.LeftUpperArm = Resolve("leftUpperArm", map.LeftUpperArm);
                map.LeftLowerArm = Resolve("leftLowerArm", map.LeftLowerArm);
                map.LeftHand = Resolve("leftHand", map.LeftHand);
                map.RightUpperArm = Resolve("rightUpperArm", map.RightUpperArm);
                map.RightLowerArm = Resolve("rightLowerArm", map.RightLowerArm);
                map.RightHand = Resolve("rightHand", map.RightHand);
                map.LeftUpperLeg = Resolve("leftUpperLeg", map.LeftUpperLeg);
                map.LeftLowerLeg = Resolve("leftLowerLeg", map.LeftLowerLeg);
                map.LeftFoot = Resolve("leftFoot", map.LeftFoot);
                map.RightUpperLeg = Resolve("rightUpperLeg", map.RightUpperLeg);
                map.RightLowerLeg = Resolve("rightLowerLeg", map.RightLowerLeg);
                map.RightFoot = Resolve("rightFoot", map.RightFoot);
            }
            if (Report.HasSkin && !map.IsRecognizedHumanoid && !map.IsAnalyticalActorArmature)
                Report.Warn("No recognized humanoid. Using fallback locomotion and sockets.");

            float facing = Report.Format == "VRM 0.x" || map.IsAnalyticalActorArmature ? 0f : 180f;
            YawDegrees = UniversalRigMapper.NormalizeImportedPose(map, facing) + yawOffset;
            model.localRotation = Quaternion.Euler(0f, YawDegrees, 0f);
            BindExpressions();
            nodes.Clear();
            faces.Clear();
            if (!string.IsNullOrEmpty(Report.Warning)) Debug.LogWarning(Report.Warning, this);
        }

        void BindExpressions()
        {
            var slots = new Dictionary<(SkinnedMeshRenderer, int), Channel>();
            foreach (var bind in Report.Bindings)
            {
                if (bind.preset is not ("neutral" or "happy" or "relaxed" or "angry" or "sad" or "surprised" or
                    "blink" or "blinkLeft" or "blinkRight" or "lookLeft" or "lookRight" or "lookUp" or "lookDown" or
                    "aa" or "ih" or "ou" or "ee" or "oh")) continue;
                if (!faces.TryGetValue(bind.node, out var renderers))
                {
                    Report.Warn("Missing morph renderer on a VRM expression node.");
                    continue;
                }
                foreach (var renderer in renderers)
                {
                    if (bind.index >= renderer.sharedMesh.blendShapeCount)
                    {
                        Report.Warn("A VRM morph target is unavailable in the imported mesh.");
                        continue;
                    }
                    var key = (renderer, bind.index);
                    if (!slots.TryGetValue(key, out var channel))
                    {
                        float initial = renderer.GetBlendShapeWeight(bind.index);
                        channel = new Channel { Renderer = renderer, Index = bind.index, Last = initial };
                        channels.Add(channel);
                        slots.Add(key, channel);
                    }
                    // glTFast registers morph frames at 1.0. The reader already converted VRM 0.x percentages.
                    channel.Binds.Add((bind.preset, bind.weight, bind.binary));
                    presets.Add(bind.preset);
                    if (bind.blockBlink) overridesBlink.Add(bind.preset);
                }
            }
        }

        public void ApplyExpression(NaiwaExpressionMood mood, float blink)
        {
            string preset = mood switch
            {
                NaiwaExpressionMood.SideGlance => "lookLeft",
                NaiwaExpressionMood.BellyLaugh => presets.Contains("happy") ? "happy" : "relaxed",
                NaiwaExpressionMood.MartialFocus or NaiwaExpressionMood.PuffedAngry => "angry",
                NaiwaExpressionMood.ShockPanic => presets.Contains("surprised") ? "surprised" : "sad",
                NaiwaExpressionMood.WinkTongue => presets.Contains("blinkLeft") ? "blinkLeft" : "blink",
                _ => "neutral"
            };
            ApplyExpression(preset, blink);
        }

        public void ApplyExpression(string preset, float blink)
        {
            if (!float.IsFinite(blink) || overridesBlink.Contains(preset)) blink = 0f;
            bool combined = presets.Contains("blink");
            foreach (var channel in channels)
            {
                if (channel.Renderer == null) continue;
                float value = 0f;
                foreach (var bind in channel.Binds)
                {
                    bool eye = bind.preset == "blink" || (!combined && bind.preset is "blinkLeft" or "blinkRight");
                    float weight = bind.preset == preset ? 1f : eye ? Mathf.Clamp01(blink) : 0f;
                    if (bind.binary) weight = weight > 0.5f ? 1f : 0f;
                    value += bind.value * weight;
                }
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, channel.Last)) continue;
                channel.Renderer.SetBlendShapeWeight(channel.Index, value);
                channel.Last = value;
            }
        }
    }
}
