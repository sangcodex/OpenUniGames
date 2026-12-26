// Module responsibility: Auto-detection of VRM, Mixamo, Unity Humanoid, Biped, and Rigify skeletons plus anatomical socket synthesis.
// Adjacent modules: EmbodiedActor invokes rig detection after GLB/VRM instantiation; CreatureLocomotion3D animates the resolved HumanoidBoneMap; ActorSockets binds synthesized sockets.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Resolved humanoid joint references across VRM 0.x/1.0, Mixamo, Unity Humanoid, 3ds Max Biped, and Blender Rigify hierarchies.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var root = new GameObject("VrmAvatar");
    /// var hips = new GameObject("J_Bip_C_Hips").transform;
    /// hips.SetParent(root.transform, false);
    /// var head = new GameObject("J_Bip_C_Head").transform;
    /// head.SetParent(hips, false);
    /// var armL = new GameObject("J_Bip_L_UpperArm").transform;
    /// armL.SetParent(hips, false);
    /// var legL = new GameObject("J_Bip_L_UpperLeg").transform;
    /// legL.SetParent(hips, false);
    ///
    /// HumanoidBoneMap map = UniversalRigMapper.TryDetect(root.transform);
    /// Debug.Log(map.IsRecognizedHumanoid);
    /// </code>
    /// </example>
    public sealed class HumanoidBoneMap
    {
        public Transform Hips { get; set; }
        public Transform Spine { get; set; }
        public Transform Chest { get; set; }
        public Transform UpperChest { get; set; }
        public Transform Neck { get; set; }
        public Transform Head { get; set; }

        public Transform LeftUpperArm { get; set; }
        public Transform LeftLowerArm { get; set; }
        public Transform LeftHand { get; set; }

        public Transform RightUpperArm { get; set; }
        public Transform RightLowerArm { get; set; }
        public Transform RightHand { get; set; }

        public Transform LeftUpperLeg { get; set; }
        public Transform LeftLowerLeg { get; set; }
        public Transform LeftFoot { get; set; }

        public Transform RightUpperLeg { get; set; }
        public Transform RightLowerLeg { get; set; }
        public Transform RightFoot { get; set; }

        public bool IsAnalyticalActorArmature { get; set; }

        public bool IsRecognizedHumanoid =>
            !IsAnalyticalActorArmature &&
            Hips != null &&
            Head != null &&
            (LeftUpperArm != null || RightUpperArm != null || LeftLowerArm != null || RightLowerArm != null) &&
            (LeftUpperLeg != null || RightUpperLeg != null || LeftLowerLeg != null || RightLowerLeg != null);

        public int MatchedBoneCount
        {
            get
            {
                int count = 0;
                if (Hips != null) count++;
                if (Spine != null) count++;
                if (Chest != null) count++;
                if (UpperChest != null) count++;
                if (Neck != null) count++;
                if (Head != null) count++;
                if (LeftUpperArm != null) count++;
                if (LeftLowerArm != null) count++;
                if (LeftHand != null) count++;
                if (RightUpperArm != null) count++;
                if (RightLowerArm != null) count++;
                if (RightHand != null) count++;
                if (LeftUpperLeg != null) count++;
                if (LeftLowerLeg != null) count++;
                if (LeftFoot != null) count++;
                if (RightUpperLeg != null) count++;
                if (RightLowerLeg != null) count++;
                if (RightFoot != null) count++;
                return count;
            }
        }
    }

    /// <summary>
    /// Normalized bone token detector and bounds-calibrated socket synthesizer for imported VRM and Humanoid GLB characters.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var model = new GameObject("MixamoCharacter");
    /// var hips = new GameObject("mixamorig:Hips").transform;
    /// hips.SetParent(model.transform, false);
    /// hips.localPosition = new Vector3(0f, 0.85f, 0f);
    /// var spine = new GameObject("mixamorig:Spine1").transform;
    /// spine.SetParent(hips, false);
    /// spine.localPosition = new Vector3(0f, 0.25f, 0f);
    /// var head = new GameObject("mixamorig:Head").transform;
    /// head.SetParent(spine, false);
    /// head.localPosition = new Vector3(0f, 0.30f, 0f);
    /// var armL = new GameObject("mixamorig:LeftArm").transform;
    /// armL.SetParent(spine, false);
    /// armL.localPosition = new Vector3(0.18f, 0.15f, 0f);
    /// var handL = new GameObject("mixamorig:LeftHand").transform;
    /// handL.SetParent(armL, false);
    /// handL.localPosition = new Vector3(0.42f, 0f, 0f);
    /// var legL = new GameObject("mixamorig:LeftUpLeg").transform;
    /// legL.SetParent(hips, false);
    /// legL.localPosition = new Vector3(0.10f, -0.05f, 0f);
    ///
    /// HumanoidBoneMap detected = UniversalRigMapper.TryDetect(model.transform);
    /// int createdSockets = UniversalRigMapper.SynthesizeSocketsIfMissing(model.transform, detected, 1.60f);
    /// Debug.Log($"{detected.IsRecognizedHumanoid}: sockets={createdSockets}");
    /// </code>
    /// </example>
    public static class UniversalRigMapper
    {
        static readonly string[] SocketSlotNames =
        {
            "Socket_HeadTop",
            "Socket_Face",
            "Socket_Neck",
            "Socket_Back",
            "Socket_HandL",
            "Socket_HandR"
        };

        static readonly HashSet<string> DisallowedTokens = new HashSet<string>(StringComparer.Ordinal)
        {
            "sec", "adj", "wgt", "ik", "fk", "pole", "target", "hint", "ctrl", "control",
            "end", "nub", "tip", "leaf", "goal", "helper", "dummy", "null", "collider", "spring",
            "hair", "ahoge", "bang", "bangs", "ponytail", "braid", "skirt", "dress", "coat",
            "cape", "cloak", "sleeve", "cuff", "ribbon", "bow", "tie", "scarf", "hood",
            "bust", "breast", "pectoral", "tail", "wing", "weapon", "prop", "shield", "sword",
            "thumb", "index", "middle", "ring", "pinky", "little", "finger", "fingers",
            "carpal", "metacarpal", "phalange", "toe", "toes", "toebase", "ball", "heel",
            "eye", "eyes", "eyeball", "eyelid", "lid", "brow", "eyebrow", "lash", "eyelash",
            "jaw", "chin", "tongue", "teeth", "tooth", "lip", "lips", "mouth", "cheek",
            "nose", "nostril", "ear", "ears", "face", "facial", "glasses", "visor", "hat", "helmet",
            "roll", "share", "corrective", "volume", "muscle"
        };

        static readonly HashSet<string> IgnoredNamespaceTokens = new HashSet<string>(StringComparer.Ordinal)
        {
            "mixamorig", "bip", "cc", "base", "vrm", "vroid", "rpm", "wolf",
            "rig", "armature", "skeleton", "skel", "bone", "bnd", "jnt", "joint"
        };

        enum BoneSide
        {
            None = 0,
            Center = 1,
            Left = 2,
            Right = 3
        }

        sealed class BoneCandidate
        {
            internal Transform transform;
            internal int hierarchyDepth;
            internal BoneSide side;
            internal string[] coreTokens;
            internal string joinedCore;
            internal int numericIndex;
            internal bool hasNumber;
            internal bool isSkinnedBone;
            internal bool isDefPrefix;
            internal bool isOrgOrMchPrefix;
            internal bool hasTwistToken;
        }

        public static HumanoidBoneMap TryDetect(Transform modelRoot)
        {
            var map = new HumanoidBoneMap();
            if (modelRoot == null)
            {
                return map;
            }
            var imported = modelRoot.GetComponent<ImportedAvatarRig>();
            if (imported != null && imported.Bones != null) return imported.Bones;

            Transform[] allNodes = modelRoot.GetComponentsInChildren<Transform>(includeInactive: true);
            if (allNodes == null || allNodes.Length <= 1)
            {
                return map;
            }

            if (DetectAnalyticalActorArmature(allNodes, modelRoot))
            {
                map.IsAnalyticalActorArmature = true;
                return map;
            }

            var skinnedBoneSet = new HashSet<Transform>();
            var meshContainerSet = new HashSet<Transform>();

            SkinnedMeshRenderer[] skinnedRenderers = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                SkinnedMeshRenderer smr = skinnedRenderers[i];
                if (smr == null)
                {
                    continue;
                }
                meshContainerSet.Add(smr.transform);
                if (smr.rootBone != null)
                {
                    skinnedBoneSet.Add(smr.rootBone);
                }
                Transform[] bones = smr.bones;
                if (bones != null)
                {
                    for (int b = 0; b < bones.Length; b++)
                    {
                        if (bones[b] != null)
                        {
                            skinnedBoneSet.Add(bones[b]);
                        }
                    }
                }
            }

            if (skinnedBoneSet.Count > 0)
            {
                MeshRenderer[] staticRenderers = modelRoot.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
                for (int i = 0; i < staticRenderers.Length; i++)
                {
                    if (staticRenderers[i] != null && !skinnedBoneSet.Contains(staticRenderers[i].transform))
                    {
                        meshContainerSet.Add(staticRenderers[i].transform);
                    }
                }
            }

            var candidates = new List<BoneCandidate>(allNodes.Length);
            for (int i = 0; i < allNodes.Length; i++)
            {
                Transform node = allNodes[i];
                if (node == null || node == modelRoot)
                {
                    continue;
                }
                if (meshContainerSet.Contains(node))
                {
                    continue;
                }
                if (IsInsideSocketHierarchy(node, modelRoot))
                {
                    continue;
                }

                BoneCandidate parsed = ParseCandidate(node, modelRoot, skinnedBoneSet);
                if (parsed != null)
                {
                    candidates.Add(parsed);
                }
            }

            if (candidates.Count == 0)
            {
                return map;
            }

            var claimed = new HashSet<Transform>();

            // 1. Central head and neck.
            map.Head = SelectBest(candidates, claimed, ScoreHead);
            Claim(claimed, map.Head);

            map.Neck = SelectBest(candidates, claimed, ScoreNeck);
            Claim(claimed, map.Neck);

            // 2. Arms (explicit upper/lower/hand before generic arm or clavicle fallback).
            map.LeftHand = SelectBest(candidates, claimed, c => ScoreHand(c, BoneSide.Left));
            Claim(claimed, map.LeftHand);
            map.RightHand = SelectBest(candidates, claimed, c => ScoreHand(c, BoneSide.Right));
            Claim(claimed, map.RightHand);

            map.LeftLowerArm = SelectBest(candidates, claimed, c => ScoreLowerArm(c, BoneSide.Left));
            Claim(claimed, map.LeftLowerArm);
            map.RightLowerArm = SelectBest(candidates, claimed, c => ScoreLowerArm(c, BoneSide.Right));
            Claim(claimed, map.RightLowerArm);

            map.LeftUpperArm = SelectBest(candidates, claimed, c => ScoreUpperArm(c, BoneSide.Left, allowClavicleFallback: false));
            if (map.LeftUpperArm == null)
            {
                map.LeftUpperArm = SelectBest(candidates, claimed, c => ScoreUpperArm(c, BoneSide.Left, allowClavicleFallback: true));
            }
            Claim(claimed, map.LeftUpperArm);

            map.RightUpperArm = SelectBest(candidates, claimed, c => ScoreUpperArm(c, BoneSide.Right, allowClavicleFallback: false));
            if (map.RightUpperArm == null)
            {
                map.RightUpperArm = SelectBest(candidates, claimed, c => ScoreUpperArm(c, BoneSide.Right, allowClavicleFallback: true));
            }
            Claim(claimed, map.RightUpperArm);

            // If generic "arm" bones existed alongside explicit "upperarm" and left LowerArm empty, pick child generic arm as LowerArm.
            if (map.LeftLowerArm == null && map.LeftUpperArm != null)
            {
                map.LeftLowerArm = SelectBest(candidates, claimed, c => ScoreChildGenericArm(c, BoneSide.Left, map.LeftUpperArm));
                Claim(claimed, map.LeftLowerArm);
            }
            if (map.RightLowerArm == null && map.RightUpperArm != null)
            {
                map.RightLowerArm = SelectBest(candidates, claimed, c => ScoreChildGenericArm(c, BoneSide.Right, map.RightUpperArm));
                Claim(claimed, map.RightLowerArm);
            }

            // 3. Legs (explicit thigh/upleg first, then shin/calf, then generic leg disambiguation).
            map.LeftFoot = SelectBest(candidates, claimed, c => ScoreFoot(c, BoneSide.Left));
            Claim(claimed, map.LeftFoot);
            map.RightFoot = SelectBest(candidates, claimed, c => ScoreFoot(c, BoneSide.Right));
            Claim(claimed, map.RightFoot);

            map.LeftUpperLeg = SelectBest(candidates, claimed, c => ScoreExplicitUpperLeg(c, BoneSide.Left));
            Claim(claimed, map.LeftUpperLeg);
            map.RightUpperLeg = SelectBest(candidates, claimed, c => ScoreExplicitUpperLeg(c, BoneSide.Right));
            Claim(claimed, map.RightUpperLeg);

            map.LeftLowerLeg = SelectBest(candidates, claimed, c => ScoreExplicitLowerLeg(c, BoneSide.Left));
            Claim(claimed, map.LeftLowerLeg);
            map.RightLowerLeg = SelectBest(candidates, claimed, c => ScoreExplicitLowerLeg(c, BoneSide.Right));
            Claim(claimed, map.RightLowerLeg);

            // Generic "leg" token (e.g. mixamorig:LeftLeg is LowerLeg when LeftUpLeg matched, or UpperLeg on minimal rigs).
            if (map.LeftUpperLeg == null)
            {
                map.LeftUpperLeg = SelectBest(candidates, claimed, c => ScoreGenericLeg(c, BoneSide.Left));
                Claim(claimed, map.LeftUpperLeg);
            }
            if (map.LeftLowerLeg == null)
            {
                map.LeftLowerLeg = SelectBest(candidates, claimed, c => ScoreGenericLeg(c, BoneSide.Left, map.LeftUpperLeg));
                Claim(claimed, map.LeftLowerLeg);
            }

            if (map.RightUpperLeg == null)
            {
                map.RightUpperLeg = SelectBest(candidates, claimed, c => ScoreGenericLeg(c, BoneSide.Right));
                Claim(claimed, map.RightUpperLeg);
            }
            if (map.RightLowerLeg == null)
            {
                map.RightLowerLeg = SelectBest(candidates, claimed, c => ScoreGenericLeg(c, BoneSide.Right, map.RightUpperLeg));
                Claim(claimed, map.RightLowerLeg);
            }

            // 4. Hips, Spine, Chest, UpperChest, plus Rigify DEF-spine..DEF-spine.006 chain resolution.
            map.Hips = SelectBest(candidates, claimed, ScoreHips);
            Claim(claimed, map.Hips);

            map.UpperChest = SelectBest(candidates, claimed, ScoreExplicitUpperChest);
            Claim(claimed, map.UpperChest);

            map.Chest = SelectBest(candidates, claimed, ScoreExplicitChest);
            Claim(claimed, map.Chest);

            ResolveSpineChain(candidates, claimed, map);

            return map;
        }

        public static int SynthesizeSocketsIfMissing(Transform modelRoot, HumanoidBoneMap map, float targetHeightMeters)
        {
            if (modelRoot == null)
            {
                throw new ArgumentNullException(nameof(modelRoot));
            }
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            Transform[] existingNodes = modelRoot.GetComponentsInChildren<Transform>(includeInactive: true);
            var existingSockets = new Transform[SocketSlotNames.Length];
            int existingCount = 0;

            for (int s = 0; s < SocketSlotNames.Length; s++)
            {
                string expected = SocketSlotNames[s];
                for (int i = 0; i < existingNodes.Length; i++)
                {
                    if (string.Equals(existingNodes[i].name, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        existingSockets[s] = existingNodes[i];
                        existingCount++;
                        break;
                    }
                }
            }

            if (existingCount == SocketSlotNames.Length)
            {
                return 0;
            }

            float safeHeight = Mathf.Max(0.2f, targetHeightMeters);
            SampleModelGeometry(
                modelRoot,
                safeHeight,
                out Bounds modelBounds,
                out List<Vector3> sampledLocalPoints);

            float minY = modelBounds.min.y;
            float maxY = modelBounds.max.y;
            float measuredHeight = Mathf.Max(0.15f, modelBounds.size.y);
            float forwardSignZ = DetermineForwardSignZ(modelRoot, map);

            Transform torsoParent = map.UpperChest != null
                ? map.UpperChest
                : (map.Chest != null ? map.Chest : (map.Spine != null ? map.Spine : (map.Hips != null ? map.Hips : modelRoot)));
            Transform neckParent = map.Neck != null
                ? map.Neck
                : (torsoParent != modelRoot ? torsoParent : (map.Head != null ? map.Head : modelRoot));
            Transform headParent = map.Head != null ? map.Head : neckParent;

            Vector3 headPivotLocal = headParent != modelRoot
                ? modelRoot.InverseTransformPoint(headParent.position)
                : new Vector3(modelBounds.center.x, minY + measuredHeight * 0.84f, modelBounds.center.z);
            Vector3 hipsPivotLocal = map.Hips != null
                ? modelRoot.InverseTransformPoint(map.Hips.position)
                : new Vector3(modelBounds.center.x, minY + measuredHeight * 0.50f, modelBounds.center.z);
            Vector3 torsoPivotLocal = torsoParent != modelRoot
                ? modelRoot.InverseTransformPoint(torsoParent.position)
                : new Vector3(modelBounds.center.x, minY + measuredHeight * 0.66f, modelBounds.center.z);

            Vector3 neckPivotLocal;
            if (map.Neck != null)
            {
                neckPivotLocal = modelRoot.InverseTransformPoint(map.Neck.position);
            }
            else if (map.Head != null && torsoParent != modelRoot)
            {
                neckPivotLocal = Vector3.Lerp(torsoPivotLocal, headPivotLocal, 0.76f);
            }
            else
            {
                neckPivotLocal = new Vector3(modelBounds.center.x, minY + measuredHeight * 0.78f, modelBounds.center.z);
            }

            // Crown and face surface measurement around the head bone column.
            float crownSearchRadius = Mathf.Max(0.08f, measuredHeight * 0.18f);
            float crownY = maxY;
            bool foundCrown = false;
            float bestCrownY = headPivotLocal.y;

            for (int i = 0; i < sampledLocalPoints.Count; i++)
            {
                Vector3 p = sampledLocalPoints[i];
                if (p.y >= headPivotLocal.y &&
                    Mathf.Abs(p.x - headPivotLocal.x) <= crownSearchRadius &&
                    Mathf.Abs(p.z - headPivotLocal.z) <= crownSearchRadius)
                {
                    if (!foundCrown || p.y > bestCrownY)
                    {
                        bestCrownY = p.y;
                        foundCrown = true;
                    }
                }
            }
            if (foundCrown && bestCrownY > headPivotLocal.y + 0.02f * measuredHeight)
            {
                crownY = bestCrownY;
            }

            float headSpanY = Mathf.Max(measuredHeight * 0.10f, crownY - headPivotLocal.y);
            float faceY = Mathf.Clamp(headPivotLocal.y + headSpanY * 0.36f, minY + measuredHeight * 0.55f, crownY - headSpanY * 0.15f);
            float faceSearchHalfW = Mathf.Max(0.05f, Mathf.Min(modelBounds.extents.x * 0.55f, headSpanY * 0.52f));
            float faceBandMinY = headPivotLocal.y + headSpanY * 0.08f;
            float faceBandMaxY = headPivotLocal.y + headSpanY * 0.74f;

            bool foundFaceFront = false;
            float bestFaceForwardProj = float.NegativeInfinity;
            for (int i = 0; i < sampledLocalPoints.Count; i++)
            {
                Vector3 p = sampledLocalPoints[i];
                if (p.y >= faceBandMinY && p.y <= faceBandMaxY &&
                    Mathf.Abs(p.x - headPivotLocal.x) <= faceSearchHalfW)
                {
                    float proj = p.z * forwardSignZ;
                    if (!foundFaceFront || proj > bestFaceForwardProj)
                    {
                        bestFaceForwardProj = proj;
                        foundFaceFront = true;
                    }
                }
            }

            float faceZ = foundFaceFront
                ? forwardSignZ * (bestFaceForwardProj + 0.004f * measuredHeight)
                : headPivotLocal.z + forwardSignZ * Mathf.Max(0.06f, headSpanY * 0.44f);

            // Back surface measurement across the upper ribcage, excluding wide outstretched arms.
            float backY = Mathf.Lerp(hipsPivotLocal.y, neckPivotLocal.y, 0.62f);
            float backBandMinY = Mathf.Lerp(hipsPivotLocal.y, neckPivotLocal.y, 0.34f);
            float backBandMaxY = Mathf.Lerp(hipsPivotLocal.y, neckPivotLocal.y, 0.84f);
            float torsoHalfWidthLimit = ComputeTorsoHalfWidthLimit(modelRoot, map, modelBounds, measuredHeight);

            bool foundBackSurface = false;
            float bestBackProj = float.NegativeInfinity;
            for (int i = 0; i < sampledLocalPoints.Count; i++)
            {
                Vector3 p = sampledLocalPoints[i];
                if (p.y >= backBandMinY && p.y <= backBandMaxY &&
                    Mathf.Abs(p.x - torsoPivotLocal.x) <= torsoHalfWidthLimit)
                {
                    float backProj = p.z * (-forwardSignZ);
                    if (!foundBackSurface || backProj > bestBackProj)
                    {
                        bestBackProj = backProj;
                        foundBackSurface = true;
                    }
                }
            }

            float backZ = foundBackSurface
                ? (-forwardSignZ) * (bestBackProj + 0.006f * measuredHeight)
                : torsoPivotLocal.z - forwardSignZ * Mathf.Max(0.06f, measuredHeight * 0.075f);

            int layer = modelRoot.gameObject.layer;
            int synthesizedCount = 0;

            if (existingSockets[(int)SocketSlot.HeadTop] == null)
            {
                Vector3 localPos = new Vector3(headPivotLocal.x, crownY, headPivotLocal.z);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.HeadTop], headParent, modelRoot, localPos, layer);
                synthesizedCount++;
            }

            if (existingSockets[(int)SocketSlot.Face] == null)
            {
                Vector3 localPos = new Vector3(headPivotLocal.x, faceY, faceZ);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.Face], headParent, modelRoot, localPos, layer);
                synthesizedCount++;
            }

            if (existingSockets[(int)SocketSlot.Neck] == null)
            {
                Vector3 localPos = new Vector3(neckPivotLocal.x, neckPivotLocal.y, neckPivotLocal.z);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.Neck], neckParent, modelRoot, localPos, layer);
                synthesizedCount++;
            }

            if (existingSockets[(int)SocketSlot.Back] == null)
            {
                Vector3 localPos = new Vector3(torsoPivotLocal.x, backY, backZ);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.Back], torsoParent, modelRoot, localPos, layer);
                synthesizedCount++;
            }

            if (existingSockets[(int)SocketSlot.HandL] == null)
            {
                Transform handParentL = map.LeftHand != null
                    ? map.LeftHand
                    : (map.LeftLowerArm != null ? map.LeftLowerArm : (map.LeftUpperArm != null ? map.LeftUpperArm : modelRoot));
                Vector3 handLocalL = ComputeHandGripLocalPosition(
                    modelRoot,
                    map.LeftUpperArm,
                    map.LeftLowerArm,
                    map.LeftHand,
                    modelBounds,
                    measuredHeight,
                    defaultSideSignX: -forwardSignZ);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.HandL], handParentL, modelRoot, handLocalL, layer);
                synthesizedCount++;
            }

            if (existingSockets[(int)SocketSlot.HandR] == null)
            {
                Transform handParentR = map.RightHand != null
                    ? map.RightHand
                    : (map.RightLowerArm != null ? map.RightLowerArm : (map.RightUpperArm != null ? map.RightUpperArm : modelRoot));
                Vector3 handLocalR = ComputeHandGripLocalPosition(
                    modelRoot,
                    map.RightUpperArm,
                    map.RightLowerArm,
                    map.RightHand,
                    modelBounds,
                    measuredHeight,
                    defaultSideSignX: forwardSignZ);
                CreateSocketNode(SocketSlotNames[(int)SocketSlot.HandR], handParentR, modelRoot, handLocalR, layer);
                synthesizedCount++;
            }

            return synthesizedCount;
        }

        static void CreateSocketNode(
            string socketName,
            Transform boneParent,
            Transform modelRoot,
            Vector3 modelLocalPosition,
            int layer)
        {
            var go = new GameObject(socketName);
            go.layer = layer;
            Transform t = go.transform;
            Vector3 worldPos = modelRoot.TransformPoint(modelLocalPosition);
            t.SetPositionAndRotation(worldPos, modelRoot.rotation);
            t.SetParent(boneParent != null ? boneParent : modelRoot, worldPositionStays: true);
        }

        static Vector3 ComputeHandGripLocalPosition(
            Transform modelRoot,
            Transform upperArm,
            Transform lowerArm,
            Transform hand,
            Bounds modelBounds,
            float measuredHeight,
            float defaultSideSignX)
        {
            if (hand != null)
            {
                Vector3 wristLocal = modelRoot.InverseTransformPoint(hand.position);
                Vector3 childAccum = Vector3.zero;
                int fingerChildren = 0;

                for (int i = 0; i < hand.childCount; i++)
                {
                    Transform child = hand.GetChild(i);
                    if (child == null || child.name.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    Vector3 childLocal = modelRoot.InverseTransformPoint(child.position);
                    if ((childLocal - wristLocal).sqrMagnitude > 1e-6f)
                    {
                        childAccum += childLocal;
                        fingerChildren++;
                    }
                }

                if (fingerChildren > 0)
                {
                    Vector3 knuckleAvg = childAccum / fingerChildren;
                    return Vector3.Lerp(wristLocal, knuckleAvg, 0.52f);
                }

                if (lowerArm != null)
                {
                    Vector3 elbowLocal = modelRoot.InverseTransformPoint(lowerArm.position);
                    Vector3 forearmVec = wristLocal - elbowLocal;
                    if (forearmVec.sqrMagnitude > 1e-6f)
                    {
                        return wristLocal + forearmVec.normalized * (measuredHeight * 0.028f);
                    }
                }

                return wristLocal;
            }

            if (lowerArm != null)
            {
                Vector3 elbowLocal = modelRoot.InverseTransformPoint(lowerArm.position);
                if (upperArm != null)
                {
                    Vector3 shoulderLocal = modelRoot.InverseTransformPoint(upperArm.position);
                    Vector3 upperVec = elbowLocal - shoulderLocal;
                    if (upperVec.sqrMagnitude > 1e-6f)
                    {
                        return elbowLocal + upperVec.normalized * Mathf.Max(0.06f, upperVec.magnitude * 0.92f);
                    }
                }
                return elbowLocal + new Vector3(defaultSideSignX * measuredHeight * 0.12f, -measuredHeight * 0.04f, 0f);
            }

            if (upperArm != null)
            {
                Vector3 shoulderLocal = modelRoot.InverseTransformPoint(upperArm.position);
                return shoulderLocal + new Vector3(defaultSideSignX * measuredHeight * 0.22f, -measuredHeight * 0.10f, 0f);
            }

            return new Vector3(
                modelBounds.center.x + defaultSideSignX * modelBounds.extents.x * 0.85f,
                modelBounds.min.y + measuredHeight * 0.48f,
                modelBounds.center.z);
        }

        internal static float NormalizeImportedPose(HumanoidBoneMap map, float fallbackYaw)
        {
            if (!map.IsRecognizedHumanoid) return fallbackYaw;
            if (map.Head.position.y <= map.Hips.position.y)
                throw new System.IO.InvalidDataException("Expected an upright humanoid with head above hips.");

            // glTFast mirrors X. In Unity a character looking towards -Z has
            // anatomical left on +X. Measure the whole lateral axis, including Z.
            float yaw = fallbackYaw;
            Transform left = map.LeftUpperArm, right = map.RightUpperArm;
            if (left == null || right == null)
            {
                left = map.LeftUpperLeg;
                right = map.RightUpperLeg;
            }
            if (left != null && right != null)
            {
                Vector3 span = left.position - right.position;
                if (span.x * span.x + span.z * span.z <= 1e-12f)
                    throw new System.IO.InvalidDataException("Cannot establish the humanoid lateral axis.");
                yaw = Mathf.Atan2(span.z, span.x) * Mathf.Rad2Deg;
            }

            // Match the locomotion rest angle before measuring or binding sockets.
            // Arms already hanging naturally are left alone.
            void Relax(Transform arm, Transform distal)
            {
                if (arm == null || distal == null || !distal.IsChildOf(arm)) return;
                Vector3 direction = distal.position - arm.position;
                Vector3 across = new Vector3(direction.x, 0f, direction.z);
                float down = Mathf.Atan2(-direction.y, across.magnitude) * Mathf.Rad2Deg;
                if (across.sqrMagnitude < 1e-12f || down < -10f || down >= 58f) return;
                const float target = 58f * Mathf.Deg2Rad;
                Vector3 relaxed = across.normalized * Mathf.Cos(target) + Vector3.down * Mathf.Sin(target);
                arm.rotation = Quaternion.FromToRotation(direction, relaxed) * arm.rotation;
            }
            Relax(map.LeftUpperArm, map.LeftLowerArm ?? map.LeftHand);
            Relax(map.RightUpperArm, map.RightLowerArm ?? map.RightHand);
            return yaw;
        }

        static float DetermineForwardSignZ(Transform modelRoot, HumanoidBoneMap map)
        {
            // When facing local -Z in Unity's left-handed space, anatomical Left is at +X and Right is at -X.
            if (map.LeftUpperArm != null && map.RightUpperArm != null)
            {
                float lx = modelRoot.InverseTransformPoint(map.LeftUpperArm.position).x;
                float rx = modelRoot.InverseTransformPoint(map.RightUpperArm.position).x;
                if (Mathf.Abs(lx - rx) > 0.005f)
                {
                    return lx > rx ? -1f : 1f;
                }
            }
            if (map.LeftUpperLeg != null && map.RightUpperLeg != null)
            {
                float lx = modelRoot.InverseTransformPoint(map.LeftUpperLeg.position).x;
                float rx = modelRoot.InverseTransformPoint(map.RightUpperLeg.position).x;
                if (Mathf.Abs(lx - rx) > 0.005f)
                {
                    return lx > rx ? -1f : 1f;
                }
            }
            return -1f;
        }

        static float ComputeTorsoHalfWidthLimit(
            Transform modelRoot,
            HumanoidBoneMap map,
            Bounds modelBounds,
            float measuredHeight)
        {
            if (map.LeftUpperArm != null && map.RightUpperArm != null)
            {
                float lx = modelRoot.InverseTransformPoint(map.LeftUpperArm.position).x;
                float rx = modelRoot.InverseTransformPoint(map.RightUpperArm.position).x;
                float shoulderSpan = Mathf.Abs(lx - rx) * 0.46f;
                if (shoulderSpan > 0.03f)
                {
                    return shoulderSpan;
                }
            }
            return Mathf.Clamp(measuredHeight * 0.14f, 0.05f, Mathf.Max(0.06f, modelBounds.extents.x * 0.48f));
        }

        static void SampleModelGeometry(
            Transform modelRoot,
            float fallbackHeight,
            out Bounds combinedLocalBounds,
            out List<Vector3> sampledLocalPoints)
        {
            var localPoints = new List<Vector3>(512);
            sampledLocalPoints = localPoints;
            bool hasBounds = false;
            Bounds bounds = default;

            void EncapsulateLocalPoint(Vector3 localPt)
            {
                if (!hasBounds)
                {
                    bounds = new Bounds(localPt, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(localPt);
                }
            }

            void CollectMeshSamples(Mesh mesh, Matrix4x4 meshToWorld)
            {
                if (mesh == null)
                {
                    return;
                }

                Bounds lb = mesh.bounds;
                Vector3 min = lb.min;
                Vector3 max = lb.max;
                for (int ix = 0; ix < 2; ix++)
                {
                    float x = ix == 0 ? min.x : max.x;
                    for (int iy = 0; iy < 2; iy++)
                    {
                        float y = iy == 0 ? min.y : max.y;
                        for (int iz = 0; iz < 2; iz++)
                        {
                            float z = iz == 0 ? min.z : max.z;
                            Vector3 worldCorner = meshToWorld.MultiplyPoint3x4(new Vector3(x, y, z));
                            EncapsulateLocalPoint(modelRoot.InverseTransformPoint(worldCorner));
                        }
                    }
                }

                if (!mesh.isReadable)
                {
                    return;
                }

                Vector3[] verts = mesh.vertices;
                if (verts == null || verts.Length == 0)
                {
                    return;
                }

                int stride = Mathf.Max(1, verts.Length / 480);
                for (int i = 0; i < verts.Length; i += stride)
                {
                    Vector3 worldPt = meshToWorld.MultiplyPoint3x4(verts[i]);
                    Vector3 localPt = modelRoot.InverseTransformPoint(worldPt);
                    localPoints.Add(localPt);
                    EncapsulateLocalPoint(localPt);
                }
            }

            SkinnedMeshRenderer[] skinned = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            for (int i = 0; i < skinned.Length; i++)
            {
                SkinnedMeshRenderer smr = skinned[i];
                if (smr == null || smr.sharedMesh == null || IsInsideSocketHierarchy(smr.transform, modelRoot))
                {
                    continue;
                }

                var baked = new Mesh();
                try
                {
                    smr.BakeMesh(baked, useScale: false);
                    if (baked.vertexCount > 0)
                    {
                        baked.RecalculateBounds();
                        Matrix4x4 worldNoScale = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        CollectMeshSamples(baked, worldNoScale);
                    }
                    else
                    {
                        CollectMeshSamples(smr.sharedMesh, smr.transform.localToWorldMatrix);
                    }
                }
                finally
                {
                    EmbodimentUnityObject.DestroySafe(baked);
                }
            }

            MeshFilter[] filters = modelRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null || mf.GetComponent<SkinnedMeshRenderer>() != null ||
                    IsInsideSocketHierarchy(mf.transform, modelRoot))
                {
                    continue;
                }
                CollectMeshSamples(mf.sharedMesh, mf.transform.localToWorldMatrix);
            }

            if (!hasBounds || bounds.size.y < 0.02f)
            {
                float width = fallbackHeight * 0.42f;
                combinedLocalBounds = new Bounds(
                    new Vector3(0f, fallbackHeight * 0.5f, 0f),
                    new Vector3(width, fallbackHeight, width));
                return;
            }

            combinedLocalBounds = bounds;
        }

        static bool DetectAnalyticalActorArmature(Transform[] allNodes, Transform modelRoot)
        {
            bool hasBelly = false;
            bool hasExactArmL = false;
            bool hasExactArmR = false;
            bool hasExactLegL = false;
            bool hasExactLegR = false;
            bool hasMultiJointLimb = false;

            for (int i = 0; i < allNodes.Length; i++)
            {
                Transform node = allNodes[i];
                if (node == null || node == modelRoot)
                {
                    continue;
                }

                string name = node.name;
                if (name.StartsWith("ActorArmature", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (string.Equals(name, "Belly", StringComparison.OrdinalIgnoreCase)) hasBelly = true;
                else if (string.Equals(name, "ArmL", StringComparison.OrdinalIgnoreCase)) hasExactArmL = true;
                else if (string.Equals(name, "ArmR", StringComparison.OrdinalIgnoreCase)) hasExactArmR = true;
                else if (string.Equals(name, "LegL", StringComparison.OrdinalIgnoreCase)) hasExactLegL = true;
                else if (string.Equals(name, "LegR", StringComparison.OrdinalIgnoreCase)) hasExactLegR = true;
                else if (name.IndexOf("LowerArm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("ForeArm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("LowerLeg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Calf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Shin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("UpLeg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Thigh", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasMultiJointLimb = true;
                }
            }

            return hasBelly && hasExactArmL && hasExactArmR && hasExactLegL && hasExactLegR && !hasMultiJointLimb;
        }

        static bool IsInsideSocketHierarchy(Transform node, Transform stopAt)
        {
            Transform current = node;
            while (current != null && current != stopAt)
            {
                if (current.name.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                current = current.parent;
            }
            return false;
        }

        static BoneCandidate ParseCandidate(Transform node, Transform modelRoot, HashSet<Transform> skinnedBoneSet)
        {
            string raw = node.name;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            List<string> rawTokens = SplitIdentifierTokens(raw);
            if (rawTokens.Count == 0)
            {
                return null;
            }

            bool isDef = false;
            bool isOrgOrMch = false;
            bool hasTwist = false;
            BoneSide side = BoneSide.None;
            int numericIndex = 0;
            bool hasNumber = false;

            var core = new List<string>(rawTokens.Count);

            for (int i = 0; i < rawTokens.Count; i++)
            {
                string tok = rawTokens[i];

                if (tok == "j" && i + 1 < rawTokens.Count &&
                    (rawTokens[i + 1] == "bip" || rawTokens[i + 1] == "sec" || rawTokens[i + 1] == "adj"))
                {
                    continue;
                }

                if (tok == "def" && i == 0)
                {
                    isDef = true;
                    continue;
                }
                if ((tok == "org" || tok == "mch") && i == 0)
                {
                    isOrgOrMch = true;
                    continue;
                }

                if (tok == "twist")
                {
                    hasTwist = true;
                    continue;
                }

                if (DisallowedTokens.Contains(tok))
                {
                    return null;
                }

                if (IsAllDigits(tok))
                {
                    // Skip numbers attached directly to namespace prefixes (e.g. Bip001, mixamorig9, Wolf3D).
                    string prev = i > 0 ? rawTokens[i - 1] : string.Empty;
                    if (prev == "bip" || prev == "mixamorig" || prev == "wolf")
                    {
                        continue;
                    }
                    if (int.TryParse(tok, out int parsedNum))
                    {
                        numericIndex = parsedNum;
                        hasNumber = true;
                    }
                    continue;
                }

                if (tok == "d" && i > 0 && rawTokens[i - 1] == "3" && i >= 2 && rawTokens[i - 2] == "wolf")
                {
                    continue;
                }

                if (IgnoredNamespaceTokens.Contains(tok))
                {
                    continue;
                }

                if (tok == "left" || tok == "lft" || tok == "l")
                {
                    if (side == BoneSide.None || side == BoneSide.Center)
                    {
                        side = BoneSide.Left;
                    }
                    continue;
                }
                if (tok == "right" || tok == "rgt" || tok == "r")
                {
                    if (side == BoneSide.None || side == BoneSide.Center)
                    {
                        side = BoneSide.Right;
                    }
                    continue;
                }
                if (tok == "c" || tok == "center" || tok == "centre" || tok == "mid")
                {
                    if (side == BoneSide.None)
                    {
                        side = BoneSide.Center;
                    }
                    continue;
                }

                core.Add(tok);
            }

            if (core.Count == 0)
            {
                return null;
            }

            // Reject limb twist helpers; only allow twist token when attached to neck (e.g. CC_Base_NeckTwist01).
            string joined = string.Concat(core);
            if (hasTwist && joined != "neck")
            {
                return null;
            }

            return new BoneCandidate
            {
                transform = node,
                hierarchyDepth = ComputeDepth(node, modelRoot),
                side = side,
                coreTokens = core.ToArray(),
                joinedCore = joined,
                numericIndex = numericIndex,
                hasNumber = hasNumber,
                isSkinnedBone = skinnedBoneSet.Count == 0 || skinnedBoneSet.Contains(node),
                isDefPrefix = isDef,
                isOrgOrMchPrefix = isOrgOrMch,
                hasTwistToken = hasTwist
            };
        }

        static List<string> SplitIdentifierTokens(string raw)
        {
            var result = new List<string>(8);
            int n = raw.Length;
            int start = -1;

            void Flush(int endExclusive)
            {
                if (start >= 0 && endExclusive > start)
                {
                    result.Add(raw.Substring(start, endExclusive - start).ToLowerInvariant());
                }
                start = -1;
            }

            for (int i = 0; i < n; i++)
            {
                char ch = raw[i];
                if (!char.IsLetterOrDigit(ch))
                {
                    Flush(i);
                    continue;
                }

                if (start < 0)
                {
                    start = i;
                    continue;
                }

                char prev = raw[i - 1];
                bool prevDigit = char.IsDigit(prev);
                bool currDigit = char.IsDigit(ch);

                if (prevDigit != currDigit)
                {
                    Flush(i);
                    start = i;
                    continue;
                }

                if (!currDigit)
                {
                    bool prevLower = char.IsLower(prev);
                    bool currUpper = char.IsUpper(ch);
                    bool prevUpper = char.IsUpper(prev);
                    bool nextLower = (i + 1 < n) && char.IsLower(raw[i + 1]);

                    if ((prevLower && currUpper) || (prevUpper && currUpper && nextLower))
                    {
                        Flush(i);
                        start = i;
                    }
                }
            }

            Flush(n);
            return result;
        }

        static bool IsAllDigits(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (!char.IsDigit(s[i]))
                {
                    return false;
                }
            }
            return s.Length > 0;
        }

        static int ComputeDepth(Transform node, Transform root)
        {
            int depth = 0;
            Transform cur = node;
            while (cur != null && cur != root)
            {
                depth++;
                cur = cur.parent;
            }
            return depth;
        }

        static bool IsAncestorOf(Transform ancestor, Transform descendant)
        {
            if (ancestor == null || descendant == null || ancestor == descendant)
            {
                return false;
            }
            Transform cur = descendant.parent;
            while (cur != null)
            {
                if (cur == ancestor)
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        static void Claim(HashSet<Transform> claimed, Transform matched)
        {
            if (matched != null)
            {
                claimed.Add(matched);
            }
        }

        static Transform SelectBest(
            List<BoneCandidate> candidates,
            HashSet<Transform> claimed,
            Func<BoneCandidate, int> scorer)
        {
            BoneCandidate best = null;
            int bestScore = 0;

            for (int i = 0; i < candidates.Count; i++)
            {
                BoneCandidate c = candidates[i];
                if (claimed.Contains(c.transform))
                {
                    continue;
                }

                int score = scorer(c);
                if (score <= 0)
                {
                    continue;
                }

                score += ComputeQualityAdjustment(c);
                if (score <= 0)
                {
                    continue;
                }

                if (best == null ||
                    score > bestScore ||
                    (score == bestScore && IsAncestorOf(c.transform, best.transform)) ||
                    (score == bestScore && !IsAncestorOf(best.transform, c.transform) && c.hierarchyDepth < best.hierarchyDepth))
                {
                    best = c;
                    bestScore = score;
                }
            }

            return best?.transform;
        }

        static int ComputeQualityAdjustment(BoneCandidate c)
        {
            int bonus = 0;
            if (c.isSkinnedBone) bonus += 45;
            if (c.isDefPrefix) bonus += 20;
            if (c.isOrgOrMchPrefix) bonus -= 40;
            if (c.hasTwistToken) bonus -= 25;
            if (c.hasNumber && c.numericIndex > 0) bonus -= Mathf.Min(15, c.numericIndex * 3);
            return bonus;
        }

        static bool IsCenterSide(BoneSide side) => side == BoneSide.None || side == BoneSide.Center;

        static int ScoreHips(BoneCandidate c)
        {
            if (!IsCenterSide(c.side))
            {
                return 0;
            }
            if (c.joinedCore == "hips" || c.joinedCore == "hip") return 220;
            if (c.joinedCore == "pelvis") return 215;
            if (c.joinedCore == "root" && ContainsAnyToken(c, "hips", "pelvis")) return 180;
            if (c.joinedCore == "waist" && !c.hasNumber) return 150;
            return 0;
        }

        static int ScoreHead(BoneCandidate c)
        {
            if (!IsCenterSide(c.side))
            {
                return 0;
            }
            if (c.joinedCore == "head") return 220;
            if (c.joinedCore == "cranium" || c.joinedCore == "skull") return 190;
            return 0;
        }

        static int ScoreNeck(BoneCandidate c)
        {
            if (!IsCenterSide(c.side))
            {
                return 0;
            }
            if (c.joinedCore == "neck") return 220;
            if (c.joinedCore == "cervical") return 185;
            return 0;
        }

        static int ScoreExplicitUpperChest(BoneCandidate c)
        {
            if (!IsCenterSide(c.side))
            {
                return 0;
            }
            if (c.joinedCore == "upperchest" || c.joinedCore == "upchest") return 225;
            return 0;
        }

        static int ScoreExplicitChest(BoneCandidate c)
        {
            if (!IsCenterSide(c.side))
            {
                return 0;
            }
            if (c.joinedCore == "chest" || c.joinedCore == "ribcage" || c.joinedCore == "thorax") return 220;
            if (c.joinedCore == "torso" || c.joinedCore == "upperbody") return 185;
            return 0;
        }

        static int ScoreUpperArm(BoneCandidate c, BoneSide expectedSide, bool allowClavicleFallback)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "upperarm" || c.joinedCore == "uparm" || c.joinedCore == "bicep" || c.joinedCore == "humerus")
            {
                return 230;
            }
            if (c.joinedCore == "arm")
            {
                return 205;
            }
            if (allowClavicleFallback && (c.joinedCore == "clavicle" || c.joinedCore == "shoulder" || c.joinedCore == "collar"))
            {
                return 135;
            }
            return 0;
        }

        static int ScoreChildGenericArm(BoneCandidate c, BoneSide expectedSide, Transform upperArm)
        {
            if (c.side != expectedSide || !IsAncestorOf(upperArm, c.transform))
            {
                return 0;
            }
            if (c.joinedCore == "arm") return 180;
            return 0;
        }

        static int ScoreLowerArm(BoneCandidate c, BoneSide expectedSide)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "lowerarm" || c.joinedCore == "lowarm" || c.joinedCore == "forearm" ||
                c.joinedCore == "elbow" || c.joinedCore == "ulna")
            {
                return 230;
            }
            return 0;
        }

        static int ScoreHand(BoneCandidate c, BoneSide expectedSide)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "hand" || c.joinedCore == "wrist" || c.joinedCore == "palm")
            {
                return 230;
            }
            return 0;
        }

        static int ScoreExplicitUpperLeg(BoneCandidate c, BoneSide expectedSide)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "upperleg" || c.joinedCore == "upleg" || c.joinedCore == "thigh" || c.joinedCore == "femur")
            {
                return 230;
            }
            return 0;
        }

        static int ScoreExplicitLowerLeg(BoneCandidate c, BoneSide expectedSide)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "lowerleg" || c.joinedCore == "lowleg" || c.joinedCore == "shin" ||
                c.joinedCore == "calf" || c.joinedCore == "knee" || c.joinedCore == "tibia" || c.joinedCore == "foreleg")
            {
                return 230;
            }
            return 0;
        }

        static int ScoreGenericLeg(BoneCandidate c, BoneSide expectedSide, Transform requiredAncestor = null)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (requiredAncestor != null && !IsAncestorOf(requiredAncestor, c.transform))
            {
                return 0;
            }
            if (c.joinedCore == "leg")
            {
                return 200;
            }
            return 0;
        }

        static int ScoreFoot(BoneCandidate c, BoneSide expectedSide)
        {
            if (c.side != expectedSide)
            {
                return 0;
            }
            if (c.joinedCore == "foot" || c.joinedCore == "ankle")
            {
                return 230;
            }
            return 0;
        }

        static void ResolveSpineChain(List<BoneCandidate> candidates, HashSet<Transform> claimed, HumanoidBoneMap map)
        {
            var spineNodes = new List<BoneCandidate>(8);
            for (int i = 0; i < candidates.Count; i++)
            {
                BoneCandidate c = candidates[i];
                if (claimed.Contains(c.transform) || !IsCenterSide(c.side))
                {
                    continue;
                }
                if (c.joinedCore == "spine" || c.joinedCore == "abdomen" || c.joinedCore == "stomach" || c.joinedCore == "waist")
                {
                    // Prefer DEF- or unprefixed deform spine bones over ORG-/MCH- duplicates in Rigify exports.
                    if (c.isOrgOrMchPrefix)
                    {
                        continue;
                    }
                    spineNodes.Add(c);
                }
            }

            if (spineNodes.Count == 0)
            {
                return;
            }

            spineNodes.Sort((a, b) =>
            {
                if (IsAncestorOf(a.transform, b.transform)) return -1;
                if (IsAncestorOf(b.transform, a.transform)) return 1;
                int depthCmp = a.hierarchyDepth.CompareTo(b.hierarchyDepth);
                if (depthCmp != 0) return depthCmp;
                return a.numericIndex.CompareTo(b.numericIndex);
            });

            // Deduplicate same-depth alias bones if any, keeping highest quality adjustment.
            int startIdx = 0;
            int endExclusive = spineNodes.Count;

            // Blender Rigify convention: DEF-spine is the pelvis/hips root (parent of DEF-thigh.L/R),
            // DEF-spine.001..003 are torso vertebrae, DEF-spine.004..005 are neck, and DEF-spine.006 is head.
            if (map.Hips == null && endExclusive > startIdx)
            {
                Transform lowest = spineNodes[startIdx].transform;
                bool isLegAncestor = (map.LeftUpperLeg != null && IsAncestorOf(lowest, map.LeftUpperLeg)) ||
                                     (map.RightUpperLeg != null && IsAncestorOf(lowest, map.RightUpperLeg));
                if (isLegAncestor || spineNodes[startIdx].isDefPrefix || (endExclusive - startIdx) >= 2)
                {
                    map.Hips = lowest;
                    Claim(claimed, map.Hips);
                    startIdx++;
                }
            }

            if (map.Head == null && (endExclusive - startIdx) >= 3)
            {
                Transform armRef = map.LeftUpperArm != null ? map.LeftUpperArm : map.RightUpperArm;
                Transform highest = spineNodes[endExclusive - 1].transform;
                bool aboveArms = armRef == null || !IsAncestorOf(highest, armRef);
                if (aboveArms)
                {
                    map.Head = highest;
                    Claim(claimed, map.Head);
                    endExclusive--;

                    if (map.Neck == null && (endExclusive - startIdx) >= 3)
                    {
                        Transform neckCand = spineNodes[endExclusive - 1].transform;
                        if (armRef == null || !IsAncestorOf(neckCand, armRef))
                        {
                            map.Neck = neckCand;
                            Claim(claimed, map.Neck);
                            endExclusive--;
                        }
                    }
                }
            }

            int remaining = endExclusive - startIdx;
            if (remaining <= 0)
            {
                return;
            }

            if (map.Spine == null)
            {
                map.Spine = spineNodes[startIdx].transform;
                Claim(claimed, map.Spine);
                startIdx++;
                remaining--;
            }

            if (remaining > 0 && map.Chest == null)
            {
                map.Chest = spineNodes[startIdx].transform;
                Claim(claimed, map.Chest);
                startIdx++;
                remaining--;
            }

            if (remaining > 0 && map.UpperChest == null)
            {
                map.UpperChest = spineNodes[startIdx].transform;
                Claim(claimed, map.UpperChest);
            }
        }

        static bool ContainsAnyToken(BoneCandidate c, string a, string b)
        {
            for (int i = 0; i < c.coreTokens.Length; i++)
            {
                if (c.coreTokens[i] == a || c.coreTokens[i] == b)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
