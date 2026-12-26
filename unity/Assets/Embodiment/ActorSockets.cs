// Module responsibility: Socket discovery, anatomical fallback socket placement, and procedural 3D vinyl accessories.
// Adjacent modules: EmbodiedActor coordinates GLB and procedural accessory lifecycles; CreatureLocomotion3D animates the underlying skeleton.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Resolves named attachment sockets inside an instantiated 3D character hierarchy, synthesizes
    /// bounds-calibrated fallback sockets when missing, and builds procedural 3D vinyl meme props.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var model = new GameObject("NaiwaRoot");
    /// var sockets = new ActorSockets(model.transform, 0.92f);
    /// Transform headTop = sockets.GetSocket(SocketSlot.HeadTop);
    /// sockets.SetTemporaryBlush(true);
    /// Debug.Log(headTop != null);
    /// </code>
    /// </example>
    public sealed class ActorSockets
    {
        static readonly string[] SlotTransformNames =
        {
            "Socket_HeadTop",
            "Socket_Face",
            "Socket_Neck",
            "Socket_Back",
            "Socket_HandL",
            "Socket_HandR"
        };

        readonly Transform _modelRoot;
        readonly AccessoryFit _fit;
        readonly float _height;
        internal AccessoryMotion Motion { get; }
        internal Transform RightHandGrip { get; }
        readonly Transform[] _sockets = new Transform[6];
        readonly Quaternion[] _socketAlignLocalRot = new Quaternion[6];
        readonly Bounds _combinedLocalBounds;
        readonly Vector3 _localBodyCenter;
        readonly float _headHalfWidth;
        readonly float _headHalfDepth;
        readonly float _neckRadius;
        readonly float _neckAxisZ;
        readonly float _torsoHalfWidth;

        GameObject _blushRoot;
        bool _temporaryBlush;
        bool _equippedBlush;
        Vector3 _equippedBlushOffset;
        Vector3 _equippedBlushEuler;
        float _equippedBlushScale = 1f;
        int _layer;

        public Bounds CombinedLocalBounds => _combinedLocalBounds;
        public Vector3 LocalBodyCenter => _localBodyCenter;
        public float HeadHalfWidth => _headHalfWidth;
        public float HeadHalfDepth => _headHalfDepth;
        public Transform ModelRoot => _modelRoot;

        public ActorSockets(Transform modelRoot, float fallbackHeightMeters = 0.85f, string actorId = null)
        {
            _modelRoot = modelRoot ? modelRoot : throw new ArgumentNullException(nameof(modelRoot));
            _layer = _modelRoot.gameObject.layer;

            float safeHeight = Mathf.Max(0.2f, fallbackHeightMeters);
            _height = safeHeight;
            _combinedLocalBounds = ComputeCombinedLocalBounds(_modelRoot, safeHeight);

            MeasureAnatomicalSlices(
                _modelRoot,
                _combinedLocalBounds,
                out Vector3 headCenter,
                out _headHalfWidth,
                out _headHalfDepth,
                out float headFrontZ,
                out Vector3 neckCenter,
                out _neckRadius,
                out _neckAxisZ,
                out Vector3 torsoCenter,
                out _torsoHalfWidth,
                out float torsoBackZ);

            _localBodyCenter = new Vector3(
                _combinedLocalBounds.center.x,
                Mathf.Lerp(_combinedLocalBounds.min.y, _combinedLocalBounds.max.y, 0.52f),
                _combinedLocalBounds.center.z);

            var allNodes = _modelRoot.GetComponentsInChildren<Transform>(includeInactive: true);
            for (int slotIndex = 0; slotIndex < _sockets.Length; slotIndex++)
            {
                string expected = SlotTransformNames[slotIndex];
                for (int i = 0; i < allNodes.Length; i++)
                {
                    if (string.Equals(allNodes[i].name, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        _sockets[slotIndex] = allNodes[i];
                        break;
                    }
                }
            }

            Transform headBone = FindBoneCandidate(allNodes, "Head", "mixamorig:Head");
            Transform chestBone = FindBoneCandidate(allNodes, "Chest", "UpperChest", "Torso", "Spine2", "Spine1", "Belly", "Spine");
            Transform hipsBone = FindBoneCandidate(allNodes, "Hips", "Pelvis", "mixamorig:Hips");
            Transform handLBone = FindBoneCandidate(allNodes, "HandL", "Hand_L", "Hand.L", "LeftHand", "mixamorig:LeftHand");
            Transform armLBone = FindBoneCandidate(allNodes, "ArmL", "Arm_L", "Arm.L", "LeftArm", "UpperArm_L", "L_Arm", "mixamorig:LeftArm");
            Transform handRBone = FindBoneCandidate(allNodes, "HandR", "Hand_R", "Hand.R", "RightHand", "mixamorig:RightHand");
            Transform armRBone = FindBoneCandidate(allNodes, "ArmR", "Arm_R", "Arm.R", "RightArm", "UpperArm_R", "R_Arm", "mixamorig:RightArm");

            float minY = _combinedLocalBounds.min.y;
            float maxY = _combinedLocalBounds.max.y;

            if (_sockets[(int)SocketSlot.HeadTop] == null)
            {
                Vector3 localPos = new Vector3(headCenter.x, maxY, headCenter.z);
                _sockets[(int)SocketSlot.HeadTop] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.HeadTop],
                    headBone != null ? headBone : _modelRoot,
                    _modelRoot.TransformPoint(localPos));
            }

            if (_sockets[(int)SocketSlot.Face] == null)
            {
                float faceY = headBone != null
                    ? Mathf.Clamp(_modelRoot.InverseTransformPoint(headBone.position).y, Mathf.Lerp(minY, maxY, 0.62f), Mathf.Lerp(minY, maxY, 0.84f))
                    : Mathf.Lerp(minY, maxY, 0.71f);
                Vector3 localPos = new Vector3(headCenter.x, faceY, headFrontZ);
                _sockets[(int)SocketSlot.Face] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.Face],
                    headBone != null ? headBone : _modelRoot,
                    _modelRoot.TransformPoint(localPos));
            }

            if (_sockets[(int)SocketSlot.Neck] == null)
            {
                Vector3 localPos = new Vector3(neckCenter.x, Mathf.Lerp(minY, maxY, 0.57f), _neckAxisZ);
                Transform parent = chestBone != null ? chestBone : (headBone != null ? headBone : _modelRoot);
                _sockets[(int)SocketSlot.Neck] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.Neck],
                    parent,
                    _modelRoot.TransformPoint(localPos));
            }

            if (_sockets[(int)SocketSlot.Back] == null)
            {
                Vector3 localPos = new Vector3(torsoCenter.x, Mathf.Lerp(minY, maxY, 0.49f), torsoBackZ);
                Transform parent = chestBone != null ? chestBone : (hipsBone != null ? hipsBone : _modelRoot);
                _sockets[(int)SocketSlot.Back] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.Back],
                    parent,
                    _modelRoot.TransformPoint(localPos));
            }

            if (_sockets[(int)SocketSlot.HandL] == null)
            {
                Transform parent = handLBone != null ? handLBone : (armLBone != null ? armLBone : _modelRoot);
                Vector3 worldPos;
                if (handLBone != null)
                {
                    worldPos = handLBone.position;
                }
                else if (armLBone != null)
                {
                    Vector3 armLocal = _modelRoot.InverseTransformPoint(armLBone.position);
                    Vector3 tipLocal = armLocal + new Vector3(Mathf.Max(0.04f, _torsoHalfWidth * 0.36f), -safeHeight * 0.11f, -0.03f * safeHeight);
                    worldPos = _modelRoot.TransformPoint(tipLocal);
                }
                else
                {
                    Vector3 localPos = new Vector3(
                        _combinedLocalBounds.center.x + _combinedLocalBounds.extents.x * 0.86f,
                        Mathf.Lerp(minY, maxY, 0.43f),
                        _combinedLocalBounds.center.z - _combinedLocalBounds.extents.z * 0.18f);
                    worldPos = _modelRoot.TransformPoint(localPos);
                }
                _sockets[(int)SocketSlot.HandL] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.HandL],
                    parent,
                    worldPos);
            }

            if (_sockets[(int)SocketSlot.HandR] == null)
            {
                Transform parent = handRBone != null ? handRBone : (armRBone != null ? armRBone : _modelRoot);
                Vector3 worldPos;
                if (handRBone != null)
                {
                    worldPos = handRBone.position;
                }
                else if (armRBone != null)
                {
                    Vector3 armLocal = _modelRoot.InverseTransformPoint(armRBone.position);
                    Vector3 tipLocal = armLocal + new Vector3(-Mathf.Max(0.04f, _torsoHalfWidth * 0.36f), -safeHeight * 0.11f, -0.03f * safeHeight);
                    worldPos = _modelRoot.TransformPoint(tipLocal);
                }
                else
                {
                    Vector3 localPos = new Vector3(
                        _combinedLocalBounds.center.x - _combinedLocalBounds.extents.x * 0.86f,
                        Mathf.Lerp(minY, maxY, 0.43f),
                        _combinedLocalBounds.center.z - _combinedLocalBounds.extents.z * 0.18f);
                    worldPos = _modelRoot.TransformPoint(localPos);
                }
                _sockets[(int)SocketSlot.HandR] = CreateFallbackSocket(
                    SlotTransformNames[(int)SocketSlot.HandR],
                    parent,
                    worldPos);
            }

            for (int i = 0; i < _sockets.Length; i++)
            {
                _socketAlignLocalRot[i] = Quaternion.Inverse(_sockets[i].rotation) * _modelRoot.rotation;
            }

            RightHandGrip = GetSocket(SocketSlot.HandR);
            _fit = AccessoryFit.Find(actorId, allNodes);
            if (_fit == null) return;

            Motion = new AccessoryMotion(_modelRoot, _height, _fit, allNodes,
                GetSocket(SocketSlot.Back), GetSocket(SocketSlot.HandL));
            if (_fit.rightHand.sqrMagnitude > 1e-8f)
            {
                // Keep authored sockets intact for imported accessories.
                RightHandGrip = CreateAlignedContainer("LanternGrip", RightHandGrip,
                    _socketAlignLocalRot[(int)SocketSlot.HandR] * (_fit.rightHand * _height),
                    Vector3.zero, 1f).transform;
            }
            foreach (Transform t in allNodes)
            {
                if (t.name == "Tail")
                    Motion.Track(t, Vector3.up, new Vector3(.12f, .04f, .16f), 9f, 17f,
                        fromBindPose: true, restEuler: _fit.tailRest);
                else if (t.name == "EarL" || t.name == "EarR")
                    Motion.Track(t, Vector3.right, new Vector3(0f, .09f, -.025f), 7f, 26f, fromBindPose: true);
                else if (t.name == "Cowlick")
                    Motion.Track(t, Vector3.forward, Vector3.up * .06f, 5f, 23f, fromBindPose: true);
            }
        }

        internal AccessoryDefinition FitAccessory(AccessoryDefinition original)
        {
            if (_fit == null || original.isDiy || !string.IsNullOrWhiteSpace(original.diyGlbAbsolutePath)
                || !_fit.TryPlacement(original.id, out AccessoryFit.Placement fit))
            {
                return original;
            }

            // The catalog and desired set may both outlive this loaded model.
            AccessoryDefinition copy = original.Clone();
            copy.localOffset = _socketAlignLocalRot[(int)copy.ParseSlot()] * (fit.offset * _height);
            copy.localEuler = fit.euler;
            if (copy.id == "naiwa.mortarboard" || copy.id == "naiwa.check_sign")
                copy.scale = fit.size * _height;
            return copy;
        }

        internal void BindLoadedAccessory(AccessoryDefinition definition, Transform holder, Transform loaded)
        {
            if (Motion == null || definition.isDiy) return;
            if (definition.id == "naiwa.mortarboard")
            {
                foreach (Transform node in loaded.GetComponentsInChildren<Transform>(true))
                {
                    if (node.name != "Tassel") continue;
                    // Swing tangent to the outside of the band.
                    Vector3 radial = node.localPosition;
                    radial.y = 0f;
                    Motion.Track(node, radial, Vector3.down * .08f, 12f, 24f);
                    break;
                }
            }
            else if (definition.id == "naiwa.check_sign")
            {
                Motion.HoldSign(holder);

                var surface = new MaterialPropertyBlock();
                foreach (Renderer renderer in loaded.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.GetPropertyBlock(surface);
                    surface.SetFloat("_Roughness", .26f);
                    surface.SetFloat("_Subsurface", .01f);
                    renderer.SetPropertyBlock(surface);
                }
            }
        }

        public Transform GetSocket(SocketSlot slot)
        {
            int index = (int)slot;
            if (index < 0 || index >= _sockets.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unsupported socket slot.");
            }
            return _sockets[index];
        }

        public Quaternion GetActorAlignedLocalRotation(SocketSlot slot, Vector3 localEuler)
        {
            int index = (int)slot;
            if (index < 0 || index >= _socketAlignLocalRot.Length)
            {
                return Quaternion.Euler(localEuler);
            }
            return _socketAlignLocalRot[index] * Quaternion.Euler(localEuler);
        }

        public void SetLayer(int layer)
        {
            _layer = layer;
            if (_blushRoot != null)
            {
                ApplyLayerRecursive(_blushRoot.transform, layer);
            }
        }

        public void SetTemporaryBlush(bool active)
        {
            if (_temporaryBlush == active)
            {
                return;
            }
            _temporaryBlush = active;
            RefreshBlushVisibility();
        }

        public void SetEquippedBlush(bool equipped, AccessoryDefinition definition = null)
        {
            _equippedBlush = equipped;
            if (equipped && definition != null)
            {
                _equippedBlushOffset = definition.localOffset;
                _equippedBlushEuler = definition.localEuler;
                _equippedBlushScale = definition.scale > 0.001f ? definition.scale : 1f;
            }
            else if (!equipped)
            {
                _equippedBlushOffset = Vector3.zero;
                _equippedBlushEuler = Vector3.zero;
                _equippedBlushScale = 1f;
            }
            RefreshBlushVisibility();
        }

        public GameObject[] AttachProceduralAccessory(AccessoryDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            string kind = (definition.proceduralKind ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(kind))
            {
                return Array.Empty<GameObject>();
            }

            if (string.Equals(kind, "blush", StringComparison.OrdinalIgnoreCase))
            {
                SetEquippedBlush(true, definition);
                return Array.Empty<GameObject>();
            }

            float scale = definition.scale > 0.001f ? definition.scale : 1f;

            if (string.Equals(kind, "hoodie_mask", StringComparison.OrdinalIgnoreCase))
            {
                GameObject maskPart = BuildFaceMask(_sockets[(int)SocketSlot.Face], scale, definition.localOffset, definition.localEuler);
                GameObject collarPart = BuildHoodieCollar(_sockets[(int)SocketSlot.Neck], scale);
                ApplyLayerRecursive(maskPart.transform, _layer);
                ApplyLayerRecursive(collarPart.transform, _layer);
                return new[] { maskPart, collarPart };
            }

            SocketSlot slot = definition.ParseSlot();
            Transform socket = GetSocket(slot);
            GameObject created;

            if (string.Equals(kind, "mortarboard_fallback", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildMortarboardFallback(socket, scale, definition.localOffset, definition.localEuler);
            }
            else if (string.Equals(kind, "parted_hair", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildPartedHair(socket, scale, definition.localOffset, definition.localEuler);
            }
            else if (string.Equals(kind, "sunglasses", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildSunglasses(socket, scale, definition.localOffset, definition.localEuler);
            }
            else if (string.Equals(kind, "check_sign_fallback", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildCheckSignFallback(socket, scale, definition.localOffset, definition.localEuler);
            }
            else if (string.Equals(kind, "scarf", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildScarf(socket, scale, definition.localOffset, definition.localEuler);
            }
            else if (string.Equals(kind, "backpack", StringComparison.OrdinalIgnoreCase))
            {
                created = BuildBackpack(socket, scale, definition.localOffset, definition.localEuler);
            }
            else
            {
                throw new ArgumentException($"Unsupported procedural accessory kind: '{kind}'.", nameof(definition));
            }

            ApplyLayerRecursive(created.transform, _layer);
            return new[] { created };
        }

        void RefreshBlushVisibility()
        {
            bool shouldShow = _equippedBlush || _temporaryBlush;
            if (!shouldShow)
            {
                if (_blushRoot != null && _blushRoot.activeSelf)
                {
                    _blushRoot.SetActive(false);
                }
                return;
            }

            if (_blushRoot == null)
            {
                _blushRoot = BuildBlushCushions(_sockets[(int)SocketSlot.Face]);
                ApplyLayerRecursive(_blushRoot.transform, _layer);
            }

            _blushRoot.transform.localPosition = _equippedBlush ? _equippedBlushOffset : Vector3.zero;
            _blushRoot.transform.localRotation = GetActorAlignedLocalRotation(
                SocketSlot.Face,
                _equippedBlush ? _equippedBlushEuler : Vector3.zero);
            _blushRoot.transform.localScale = Vector3.one * (_equippedBlush ? _equippedBlushScale : 1f);
            if (!_blushRoot.activeSelf)
            {
                _blushRoot.SetActive(true);
            }
        }

        Transform CreateFallbackSocket(string socketName, Transform parent, Vector3 worldPosition)
        {
            var go = new GameObject(socketName);
            go.layer = _layer;
            Transform t = go.transform;
            t.SetPositionAndRotation(worldPosition, _modelRoot.rotation);
            t.SetParent(parent, worldPositionStays: true);
            return t;
        }

        static Transform FindBoneCandidate(Transform[] nodes, params string[] names)
        {
            for (int n = 0; n < names.Length; n++)
            {
                string target = names[n];
                for (int i = 0; i < nodes.Length; i++)
                {
                    string candidate = nodes[i].name;
                    if (candidate.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (string.Equals(candidate, target, StringComparison.OrdinalIgnoreCase))
                    {
                        return nodes[i];
                    }
                }
            }
            return null;
        }

        static Bounds ComputeCombinedLocalBounds(Transform modelRoot, float fallbackHeight)
        {
            bool hasBounds = false;
            Bounds combined = default;

            void EncapsulateMesh(Mesh mesh, Transform meshTransform)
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
                            Vector3 worldPt = meshTransform.TransformPoint(new Vector3(x, y, z));
                            Vector3 localPt = modelRoot.InverseTransformPoint(worldPt);
                            if (!hasBounds)
                            {
                                combined = new Bounds(localPt, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                combined.Encapsulate(localPt);
                            }
                        }
                    }
                }
            }

            var filters = modelRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (IsSocketHierarchy(filters[i].transform, modelRoot))
                {
                    continue;
                }
                EncapsulateMesh(filters[i].sharedMesh, filters[i].transform);
            }

            var skinned = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            for (int i = 0; i < skinned.Length; i++)
            {
                if (IsSocketHierarchy(skinned[i].transform, modelRoot))
                {
                    continue;
                }
                if (skinned[i].sharedMesh != null)
                {
                    EncapsulateMesh(skinned[i].sharedMesh, skinned[i].transform);
                }
            }

            if (!hasBounds || combined.size.y < 0.02f)
            {
                float width = fallbackHeight * 0.48f;
                return new Bounds(
                    new Vector3(0f, fallbackHeight * 0.5f, 0f),
                    new Vector3(width, fallbackHeight, width));
            }
            return combined;
        }

        static void MeasureAnatomicalSlices(
            Transform modelRoot,
            Bounds bounds,
            out Vector3 headCenter,
            out float headHalfWidth,
            out float headHalfDepth,
            out float headFrontZ,
            out Vector3 neckCenter,
            out float neckRadius,
            out float neckAxisZ,
            out Vector3 torsoCenter,
            out float torsoHalfWidth,
            out float torsoBackZ)
        {
            float minY = bounds.min.y;
            float height = Mathf.Max(0.1f, bounds.size.y);

            headCenter = new Vector3(bounds.center.x, minY + height * 0.76f, bounds.center.z);
            headHalfWidth = Mathf.Max(0.06f, bounds.extents.x * 0.72f);
            headHalfDepth = Mathf.Max(0.06f, bounds.extents.z * 0.72f);
            headFrontZ = bounds.min.z * 0.92f;

            neckCenter = new Vector3(bounds.center.x, minY + height * 0.57f, bounds.center.z);
            neckRadius = Mathf.Max(0.045f, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.56f);
            neckAxisZ = bounds.center.z;

            torsoCenter = new Vector3(bounds.center.x, minY + height * 0.46f, bounds.center.z);
            torsoHalfWidth = Mathf.Max(0.07f, bounds.extents.x * 0.76f);
            torsoBackZ = bounds.max.z * 0.90f;

            bool hasHead = false, hasNeck = false, hasTorso = false;
            Bounds headB = default, neckB = default, torsoB = default;

            void SampleMeshVertices(Mesh mesh, Transform t)
            {
                if (mesh == null || !mesh.isReadable)
                {
                    return;
                }
                Vector3[] verts = mesh.vertices;
                if (verts == null || verts.Length == 0)
                {
                    return;
                }
                int stride = Mathf.Max(1, verts.Length / 320);
                for (int i = 0; i < verts.Length; i += stride)
                {
                    Vector3 p = modelRoot.InverseTransformPoint(t.TransformPoint(verts[i]));
                    float ny = (p.y - minY) / height;
                    if (ny >= 0.63f && ny <= 0.94f)
                    {
                        if (!hasHead) { headB = new Bounds(p, Vector3.zero); hasHead = true; }
                        else { headB.Encapsulate(p); }
                    }
                    if (ny >= 0.50f && ny <= 0.63f)
                    {
                        if (!hasNeck) { neckB = new Bounds(p, Vector3.zero); hasNeck = true; }
                        else { neckB.Encapsulate(p); }
                    }
                    if (ny >= 0.28f && ny <= 0.55f)
                    {
                        if (!hasTorso) { torsoB = new Bounds(p, Vector3.zero); hasTorso = true; }
                        else { torsoB.Encapsulate(p); }
                    }
                }
            }

            var filters = modelRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (!IsSocketHierarchy(filters[i].transform, modelRoot))
                {
                    SampleMeshVertices(filters[i].sharedMesh, filters[i].transform);
                }
            }
            var skinned = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            for (int i = 0; i < skinned.Length; i++)
            {
                if (!IsSocketHierarchy(skinned[i].transform, modelRoot))
                {
                    SampleMeshVertices(skinned[i].sharedMesh, skinned[i].transform);
                }
            }

            if (hasHead && headB.extents.x > 0.02f)
            {
                headCenter = headB.center;
                headHalfWidth = Mathf.Clamp(headB.extents.x, 0.05f, bounds.extents.x);
                headHalfDepth = Mathf.Clamp(headB.extents.z, 0.05f, bounds.extents.z);
                headFrontZ = headB.min.z;
            }
            if (hasNeck && neckB.extents.x > 0.02f)
            {
                neckCenter = neckB.center;
                neckRadius = Mathf.Clamp(Mathf.Max(neckB.extents.x * 0.82f, neckB.extents.z * 0.86f), 0.04f, bounds.extents.x * 0.92f);
                neckAxisZ = neckB.center.z;
            }
            if (hasTorso && torsoB.extents.x > 0.02f)
            {
                torsoCenter = torsoB.center;
                torsoHalfWidth = Mathf.Clamp(torsoB.extents.x, 0.06f, bounds.extents.x);
                torsoBackZ = torsoB.max.z;
            }
        }

        static bool IsSocketHierarchy(Transform node, Transform stopAt)
        {
            Transform cur = node;
            while (cur != null && cur != stopAt)
            {
                if (cur.name.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        GameObject BuildBlushCushions(Transform faceSocket)
        {
            var root = CreateAlignedContainer("Prop_VinylBlush", faceSocket, Vector3.zero, Vector3.zero, 1f);
            Material roseMat = VinylMaterialPalette.Get("F78C9A", roughness: 0.44f, subsurface: 0.85f, rim: 0.22f, glow: 0.14f, sssHex: "FFB5C0");
            Material glintMat = VinylMaterialPalette.Get("FFEFF2", roughness: 0.22f, subsurface: 0.50f, rim: 0.18f, glow: 0.20f);

            float rx = Mathf.Max(0.022f, _headHalfWidth * 0.24f);
            float ry = rx * 0.58f;
            float rz = rx * 0.36f;
            Mesh cushionMesh = VinylProceduralMeshes.Ellipsoid(rx, ry, rz, 12, 18);
            Mesh glintMesh = VinylProceduralMeshes.Ellipsoid(rx * 0.24f, ry * 0.24f, rz * 0.45f, 8, 10);

            Vector3 faceInModel = _modelRoot.InverseTransformPoint(faceSocket.position);
            float cheekRatio = 0.56f;
            float cheekX = _headHalfWidth * cheekRatio;
            float headCenterZ = _combinedLocalBounds.center.z;
            float idealCheekZ = headCenterZ - _headHalfDepth * Mathf.Sqrt(Mathf.Max(0.15f, 1f - cheekRatio * cheekRatio));
            float zRel = Mathf.Clamp(idealCheekZ - faceInModel.z - rz * 0.35f, -0.04f, _headHalfDepth * 0.65f);
            float yRel = -_headHalfWidth * 0.04f;

            for (int side = -1; side <= 1; side += 2)
            {
                var cheek = AddMeshChild(root.transform, side > 0 ? "BlushL" : "BlushR", cushionMesh, roseMat);
                cheek.localPosition = new Vector3(side * cheekX, yRel, zRel);
                cheek.localRotation = Quaternion.Euler(4f, -side * 24f, -side * 7f);

                var glint = AddMeshChild(cheek, "Glint", glintMesh, glintMat);
                glint.localPosition = new Vector3(side * rx * 0.28f, ry * 0.26f, -rz * 0.76f);
            }
            return root;
        }

        GameObject BuildFaceMask(Transform faceSocket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            var root = CreateAlignedContainer("Prop_HoodieFaceMask", faceSocket, localOffset, localEuler, scale);
            Material charcoal = VinylMaterialPalette.Get("23252A", roughness: 0.54f, subsurface: 0.14f, rim: 0.34f, glow: 0f, sssHex: "3A3E47");
            Material seamDark = VinylMaterialPalette.Get("181A1E", roughness: 0.46f, subsurface: 0.10f, rim: 0.28f, glow: 0f);

            float maskHalfW = Mathf.Max(0.055f, _headHalfWidth * 0.74f);
            float maskHalfH = Mathf.Max(0.034f, _headHalfWidth * 0.42f);
            float curveBack = Mathf.Max(0.025f, _headHalfDepth * 0.44f);
            float thickness = Mathf.Max(0.008f, _headHalfWidth * 0.075f);

            Mesh shellMesh = VinylProceduralMeshes.CurvedMaskShell(maskHalfW, maskHalfH, curveBack, thickness, 18, 10);
            var shell = AddMeshChild(root.transform, "MaskShell", shellMesh, charcoal);
            float yShift = -_headHalfWidth * 0.16f;
            float zShift = -thickness * 0.9f;
            shell.localPosition = new Vector3(0f, yShift, zShift);

            Mesh seamMesh = VinylProceduralMeshes.CapsuleRod(
                new Vector3(0f, -maskHalfH * 0.82f, -thickness * 0.72f),
                new Vector3(0f, maskHalfH * 0.88f, -thickness * 0.82f),
                thickness * 0.36f,
                10);
            var seam = AddMeshChild(shell, "CenterSeam", seamMesh, seamDark);
            seam.localPosition = new Vector3(0f, 0f, -maskHalfW * 0.12f);

            float strapRadius = Mathf.Max(0.0045f, thickness * 0.42f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 topAnchor = new Vector3(side * maskHalfW * 0.95f, maskHalfH * 0.56f, curveBack * 0.88f);
                Vector3 earBack = new Vector3(side * (_headHalfWidth * 0.94f), maskHalfH * 0.12f, curveBack * 1.55f);
                Vector3 botAnchor = new Vector3(side * maskHalfW * 0.92f, -maskHalfH * 0.52f, curveBack * 0.88f);

                AddMeshChild(shell, side > 0 ? "StrapUpperL" : "StrapUpperR",
                    VinylProceduralMeshes.CapsuleRod(topAnchor, earBack, strapRadius, 8), seamDark);
                AddMeshChild(shell, side > 0 ? "StrapLowerL" : "StrapLowerR",
                    VinylProceduralMeshes.CapsuleRod(earBack, botAnchor, strapRadius, 8), seamDark);
            }

            return root;
        }

        GameObject BuildHoodieCollar(Transform neckSocket, float scale)
        {
            var root = CreateAlignedContainer("Prop_HoodieCollar", neckSocket, Vector3.zero, Vector3.zero, scale);
            Material charcoal = VinylMaterialPalette.Get("23252A", roughness: 0.56f, subsurface: 0.15f, rim: 0.34f, glow: 0f, sssHex: "3A3E47");
            Material trim = VinylMaterialPalette.Get("2D3037", roughness: 0.50f, subsurface: 0.16f, rim: 0.32f, glow: 0f);
            Material aglet = VinylMaterialPalette.Get("D9DCE2", roughness: 0.25f, subsurface: 0.10f, rim: 0.35f, glow: 0f);

            Vector3 neckInModel = _modelRoot.InverseTransformPoint(neckSocket.position);
            float centerZOffset = _neckAxisZ - neckInModel.z;

            float majorR = Mathf.Max(0.065f, _neckRadius * 1.08f);
            float tubeR = Mathf.Max(0.022f, majorR * 0.30f);

            var collarRing = AddMeshChild(
                root.transform,
                "CollarTorus",
                VinylProceduralMeshes.Torus(majorR, tubeR, 24, 14),
                charcoal);
            collarRing.localPosition = new Vector3(0f, 0f, centerZOffset);
            collarRing.localRotation = Quaternion.Euler(7f, 0f, 0f);

            var backHood = AddMeshChild(
                root.transform,
                "FoldedHoodCowl",
                VinylProceduralMeshes.Ellipsoid(majorR * 0.96f, tubeR * 1.38f, majorR * 0.62f, 12, 18),
                trim);
            backHood.localPosition = new Vector3(0f, tubeR * 0.55f, centerZOffset + majorR * 0.62f);
            backHood.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            float cordR = Mathf.Max(0.0055f, tubeR * 0.22f);
            float cordLen = Mathf.Max(0.045f, majorR * 0.62f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 cordTop = new Vector3(side * majorR * 0.26f, -tubeR * 0.35f, centerZOffset - majorR - tubeR * 0.48f);
                Vector3 cordBot = cordTop + new Vector3(side * cordR * 0.6f, -cordLen, -cordR * 0.8f);
                AddMeshChild(root.transform, side > 0 ? "CordL" : "CordR",
                    VinylProceduralMeshes.CapsuleRod(cordTop, cordBot, cordR, 8), trim);
                AddMeshChild(root.transform, side > 0 ? "AgletL" : "AgletR",
                    VinylProceduralMeshes.CapsuleRod(cordBot, cordBot + new Vector3(0f, -cordR * 2.4f, 0f), cordR * 1.15f, 8), aglet);
            }

            return root;
        }

        GameObject BuildMortarboardFallback(Transform socket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            float unitScale = _fit != null ? scale / .10f
                : Mathf.Abs(scale - .42f) < .05f ? 1f : Mathf.Clamp(scale, .25f, 3f);
            var root = CreateAlignedContainer("Prop_MortarboardFallback", socket, localOffset, localEuler, unitScale);
            Material charcoalBoard = VinylMaterialPalette.Get("222428", roughness: 0.76f, subsurface: 0.04f, rim: 0.28f, glow: 0f, sssHex: "363A42");
            Material skullcapMat = VinylMaterialPalette.Get("1B1D21", roughness: 0.76f, subsurface: 0.04f, rim: 0.25f, glow: 0f, sssHex: "2F333B");
            Material goldTassel = VinylMaterialPalette.Get("F5C242", roughness: 0.30f, subsurface: 0.32f, rim: 0.36f, glow: 0.08f, sssHex: "FFE082");

            float capR = _fit != null ? .10f : Mathf.Clamp(_headHalfWidth * .64f, .072f, .102f);
            float baseY = _fit != null ? .038f : 0f;
            var skullcap = AddMeshChild(root.transform, "SkullcapBand",
                VinylProceduralMeshes.Cylinder(capR * 0.94f, capR, 0.052f, 20), skullcapMat);
            skullcap.localPosition = new Vector3(0f, baseY - .012f, 0f);

            var board = AddMeshChild(root.transform, "MortarBoard",
                VinylProceduralMeshes.Box(0.28f, 0.02f, 0.28f), charcoalBoard);
            board.localPosition = new Vector3(0f, baseY + .022f, 0f);

            var button = AddMeshChild(root.transform, "CenterButton",
                VinylProceduralMeshes.Cylinder(0.014f, 0.016f, 0.010f, 12), goldTassel);
            button.localPosition = new Vector3(0f, baseY + .036f, 0f);

            Vector3 topCenter = button.localPosition;
            Vector3 rightEdge = new Vector3(-.142f, baseY + .030f, -.018f);
            Vector3 dropKnot = new Vector3(-.004f, -.088f, 0f);

            AddMeshChild(root.transform, "TasselCordTop",
                VinylProceduralMeshes.CapsuleRod(topCenter, rightEdge, 0.0045f, 8), goldTassel);
            Transform cord = AddMeshChild(root.transform, "TasselCordDrop",
                VinylProceduralMeshes.CapsuleRod(Vector3.zero, dropKnot, .005f, 8), goldTassel);
            cord.localPosition = rightEdge;
            Motion?.Track(cord, Vector3.right, Vector3.down * .08f, 12f, 24f);

            var knot = AddMeshChild(cord, "TasselKnot",
                VinylProceduralMeshes.Ellipsoid(0.010f, 0.010f, 0.010f, 8, 12), goldTassel);
            knot.localPosition = dropKnot;

            var fringe = AddMeshChild(cord, "TasselFringe",
                VinylProceduralMeshes.Cylinder(0.007f, 0.016f, 0.044f, 12), goldTassel);
            fringe.localPosition = dropKnot + new Vector3(0f, -0.024f, 0f);

            return root;
        }

        GameObject BuildPartedHair(Transform socket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            var root = CreateAlignedContainer("Prop_PartedHair", socket, localOffset, localEuler, scale);
            Material espresso = VinylMaterialPalette.Get("1E1714", roughness: 0.34f, subsurface: 0.12f, rim: 0.38f, glow: 0f, sssHex: "3A2B24");
            Material deepSeam = VinylMaterialPalette.Get("140F0D", roughness: 0.42f, subsurface: 0.08f, rim: 0.24f, glow: 0f, sssHex: "2A1E19");

            float hw = Mathf.Clamp(_headHalfWidth, 0.08f, 0.24f);
            float hd = Mathf.Clamp(_headHalfDepth, 0.08f, 0.24f);

            var crownDome = AddMeshChild(root.transform, "CrownDome",
                VinylProceduralMeshes.Ellipsoid(hw * 1.05f, hw * 0.56f, hd * 1.04f, 14, 20), espresso);
            crownDome.localPosition = new Vector3(0f, -hw * 0.18f, hd * 0.10f);

            var backSweep = AddMeshChild(root.transform, "BackNapeSweep",
                VinylProceduralMeshes.Ellipsoid(hw * 0.96f, hw * 0.48f, hd * 0.62f, 12, 18), espresso);
            backSweep.localPosition = new Vector3(0f, -hw * 0.42f, hd * 0.46f);
            backSweep.localRotation = Quaternion.Euler(10f, 0f, 0f);

            var majorWave = AddMeshChild(root.transform, "MajorSweep70",
                VinylProceduralMeshes.Ellipsoid(hw * 0.74f, hw * 0.30f, hd * 0.68f, 12, 18), espresso);
            majorWave.localPosition = new Vector3(hw * 0.22f, hw * 0.04f, -hd * 0.22f);
            majorWave.localRotation = Quaternion.Euler(8f, -10f, -11f);

            Vector3 lockRoot = new Vector3(-hw * .26f, hw * .02f, -hd * .56f);
            Vector3 tip = new Vector3(hw * .68f, -hw * .14f, -hd * .40f);
            Transform forelock = AddMeshChild(root.transform, "ForelockSweep",
                VinylProceduralMeshes.CapsuleRod(Vector3.zero, tip - lockRoot, hw * .19f, 12), espresso);
            forelock.localPosition = lockRoot;
            Motion?.Track(forelock, Vector3.forward, Vector3.right * .12f, 6f, 26f);

            var minorWave = AddMeshChild(root.transform, "MinorSide30",
                VinylProceduralMeshes.Ellipsoid(hw * 0.42f, hw * 0.25f, hd * 0.62f, 10, 16), espresso);
            minorWave.localPosition = new Vector3(-hw * 0.58f, -hw * 0.08f, -hd * 0.16f);
            minorWave.localRotation = Quaternion.Euler(6f, 12f, 16f);

            AddMeshChild(root.transform, "PartGroove",
                VinylProceduralMeshes.CapsuleRod(
                    new Vector3(-hw * 0.34f, hw * 0.06f, -hd * 0.52f),
                    new Vector3(-hw * 0.30f, hw * 0.12f, hd * 0.28f),
                    hw * 0.045f,
                    8),
                deepSeam);

            AddMeshChild(root.transform, "TempleLeft",
                VinylProceduralMeshes.CapsuleRod(
                    new Vector3(hw * 0.88f, -hw * 0.12f, -hd * 0.14f),
                    new Vector3(hw * 0.94f, -hw * 0.54f, hd * 0.06f),
                    hw * 0.17f,
                    10),
                espresso);

            AddMeshChild(root.transform, "TempleRight",
                VinylProceduralMeshes.CapsuleRod(
                    new Vector3(-hw * 0.86f, -hw * 0.14f, -hd * 0.12f),
                    new Vector3(-hw * 0.92f, -hw * 0.52f, hd * 0.06f),
                    hw * 0.16f,
                    10),
                espresso);

            return root;
        }

        GameObject BuildSunglasses(Transform socket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            var root = CreateAlignedContainer("Prop_RoundSunglasses", socket, localOffset, localEuler, scale);
            Material glossyLens = VinylMaterialPalette.Get("181B20", roughness: 0.14f, subsurface: 0.02f, rim: 0.48f, glow: 0.04f, sssHex: "2C3440");
            Material darkGold = VinylMaterialPalette.Get("B8892D", roughness: 0.22f, subsurface: 0.02f, rim: 0.42f, glow: 0.06f, sssHex: "E6BE6A");

            float hw = Mathf.Clamp(_headHalfWidth, 0.08f, 0.24f);
            float hd = Mathf.Clamp(_headHalfDepth, 0.08f, 0.24f);
            float lensX = _fit != null ? _fit.glasses.size * _height * .5f : hw * .44f;
            float lensR = _fit != null ? lensX * .66f : hw * .31f;
            float lensThick = Mathf.Max(0.009f, lensR * 0.22f);
            float rimTube = Mathf.Max(0.004f, lensR * 0.11f);
            float frontZ = -lensThick * 0.55f;

            Mesh lensMesh = VinylProceduralMeshes.Cylinder(lensR, lensR, lensThick, 22);
            Mesh rimMesh = VinylProceduralMeshes.Torus(lensR * 1.03f, rimTube, 24, 10);

            for (int side = -1; side <= 1; side += 2)
            {
                string suffix = side > 0 ? "L" : "R";
                var lens = AddMeshChild(root.transform, "Lens" + suffix, lensMesh, glossyLens);
                lens.localPosition = new Vector3(side * lensX, 0f, frontZ);
                lens.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var rim = AddMeshChild(root.transform, "Rim" + suffix, rimMesh, darkGold);
                rim.localPosition = new Vector3(side * lensX, 0f, frontZ);
                rim.localRotation = Quaternion.Euler(90f, 0f, 0f);

                Vector3 hinge = new Vector3(side * (lensX + lensR * 1.04f), lensR * 0.10f, frontZ + lensThick * 0.15f);
                Vector3 templeBack = new Vector3(side * hw * 0.94f, lensR * 0.08f, Mathf.Max(0.045f, hd * 0.58f));
                if (_fit != null)
                {
                    templeBack = _fit.temple * _height;
                    templeBack.x *= side;
                    // Turn outside the cheek before running back along the ear.
                    Vector3 bend = new Vector3(templeBack.x * 1.025f, hinge.y, templeBack.z * .44f);
                    AddMeshChild(root.transform, "Hinge" + suffix,
                        VinylProceduralMeshes.CapsuleRod(hinge, bend, rimTube * .85f, 8), darkGold);
                    hinge = bend;
                }
                AddMeshChild(root.transform, "TempleArm" + suffix,
                    VinylProceduralMeshes.CapsuleRod(hinge, templeBack, rimTube * 0.85f, 8), darkGold);
            }

            AddMeshChild(root.transform, "NoseBridge",
                VinylProceduralMeshes.CapsuleRod(
                    new Vector3(-lensX + lensR * 0.96f, lensR * 0.14f, frontZ),
                    new Vector3(lensX - lensR * 0.96f, lensR * 0.14f, frontZ),
                    rimTube * 0.90f,
                    8),
                darkGold);

            return root;
        }

        GameObject BuildCheckSignFallback(Transform socket, float targetHeight, Vector3 localOffset, Vector3 localEuler)
        {
            float h = Mathf.Max(0.12f, targetHeight);
            var root = CreateAlignedContainer("Prop_CheckSignFallback", socket, localOffset, localEuler, 1f);
            Motion?.HoldSign(root.transform);
            Material handleMat = VinylMaterialPalette.Get("FFF6E5", roughness: 0.36f, subsurface: 0.30f, rim: 0.25f, glow: 0f);
            Material greenMat = VinylMaterialPalette.Get("2ECC71", roughness: 0.30f, subsurface: 0.40f, rim: 0.32f, glow: 0.08f, sssHex: "7BED9F");
            Material rimMat = VinylMaterialPalette.Get("FFFFFF", roughness: 0.26f, subsurface: 0.25f, rim: 0.28f, glow: 0.10f);

            float handleH = h * 0.44f;
            float discR = h * 0.31f;
            float discHalfThick = h * 0.055f;

            AddMeshChild(root.transform, "Handle",
                VinylProceduralMeshes.CapsuleRod(Vector3.zero, new Vector3(0f, handleH, 0f), h * 0.036f, 10), handleMat);

            Vector3 discCenter = new Vector3(0f, handleH + discR * 0.86f, 0f);
            var badgeRim = AddMeshChild(root.transform, "BadgeRim",
                VinylProceduralMeshes.Ellipsoid(discR * 1.08f, discR * 1.08f, discHalfThick * 0.88f, 12, 22), rimMat);
            badgeRim.localPosition = discCenter;

            var badgeFace = AddMeshChild(root.transform, "BadgeCore",
                VinylProceduralMeshes.Ellipsoid(discR * 0.94f, discR * 0.94f, discHalfThick * 1.05f, 12, 22), greenMat);
            badgeFace.localPosition = discCenter;

            float strokeR = h * 0.034f;
            for (int faceSign = -1; faceSign <= 1; faceSign += 2)
            {
                float z = faceSign * discHalfThick * 0.95f;
                float xDir = -faceSign;
                Vector3 pStart = discCenter + new Vector3(-0.34f * discR * xDir, -0.04f * discR, z);
                Vector3 pMid = discCenter + new Vector3(-0.08f * discR * xDir, -0.30f * discR, z);
                Vector3 pEnd = discCenter + new Vector3(0.40f * discR * xDir, 0.32f * discR, z);

                AddMeshChild(root.transform, faceSign < 0 ? "CheckShortFront" : "CheckShortBack",
                    VinylProceduralMeshes.CapsuleRod(pStart, pMid, strokeR, 8), rimMat);
                AddMeshChild(root.transform, faceSign < 0 ? "CheckLongFront" : "CheckLongBack",
                    VinylProceduralMeshes.CapsuleRod(pMid, pEnd, strokeR, 8), rimMat);
            }

            return root;
        }

        GameObject BuildScarf(Transform neckSocket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            var root = CreateAlignedContainer("Prop_VinylScarf", neckSocket, localOffset, localEuler, scale);
            Material poppy = VinylMaterialPalette.Get("ED5031", roughness: 0.48f, subsurface: 0.42f, rim: 0.28f, glow: 0f, sssHex: "FF8A65");
            Material wheat = VinylMaterialPalette.Get("FFCC63", roughness: 0.40f, subsurface: 0.38f, rim: 0.26f, glow: 0f);

            Vector3 neckInModel = _modelRoot.InverseTransformPoint(neckSocket.position);
            float centerZOffset = _neckAxisZ - neckInModel.z;
            float majorR = Mathf.Max(0.062f, _neckRadius * 1.06f);
            float tubeR = Mathf.Max(0.020f, majorR * 0.28f);
            if (_fit != null)
            {
                majorR = _fit.scarf.size * _height * .5f;
                tubeR = Mathf.Min(.04f * _height, .155f * majorR);
                centerZOffset = 0f;
            }

            var loop = AddMeshChild(root.transform, "ScarfLoop",
                VinylProceduralMeshes.Torus(majorR, tubeR, 24, 12), poppy);
            loop.localPosition = new Vector3(0f, 0f, centerZOffset);
            loop.localRotation = Quaternion.Euler(_fit != null ? 0f : 5f, 0f, 0f);

            Vector3 knotPos = new Vector3(majorR * 0.42f, -tubeR * 0.35f, centerZOffset + majorR * 0.88f);
            if (_fit != null)
            {
                // Put the knot in front. The backpack and tail use the rear.
                loop.localScale = new Vector3(1f, 1f, _fit.neckDepth / _fit.scarf.size);
                knotPos = new Vector3(-majorR * .42f, -tubeR * .35f,
                    -.475f * _fit.neckDepth * _height - .8f * tubeR);
            }
            var knot = AddMeshChild(root.transform, "ScarfKnot",
                VinylProceduralMeshes.Ellipsoid(tubeR * 1.18f, tubeR * 1.08f, tubeR * 1.12f, 10, 14), wheat);
            knot.localPosition = knotPos;

            void End(string name, Vector3 drop, float radius, float frequency)
            {
                Transform tail = AddMeshChild(root.transform, name,
                    VinylProceduralMeshes.CapsuleRod(Vector3.zero, drop, radius, 10), poppy);
                tail.localPosition = knotPos;
                Motion?.Track(tail, Vector3.forward, drop / _height, 11f, frequency);
            }

            float length = _fit != null ? Mathf.Min(.18f * _height, majorR) : majorR;
            float forward = _fit != null ? -length * .74f : tubeR;
            End("TailA", new Vector3(length * .22f, -length * .92f, forward * .7f), tubeR * .72f, 17f);
            End("TailB", new Vector3(-length * .14f, -length * .74f, forward * .85f), tubeR * .66f, 21f);

            return root;
        }

        GameObject BuildBackpack(Transform backSocket, float scale, Vector3 localOffset, Vector3 localEuler)
        {
            var root = CreateAlignedContainer("Prop_EnvelopeBackpack", backSocket, localOffset, localEuler, scale);
            Material cream = VinylMaterialPalette.Get("FFF4CF", roughness: 0.42f, subsurface: 0.34f, rim: 0.24f, glow: 0f);
            Material tan = VinylMaterialPalette.Get("E6C78B", roughness: 0.46f, subsurface: 0.30f, rim: 0.22f, glow: 0f);
            Material sealRed = VinylMaterialPalette.Get("E53C2A", roughness: 0.30f, subsurface: 0.40f, rim: 0.30f, glow: 0f);

            float w = _fit != null ? _fit.backpack.size * _height * .5f : Mathf.Max(.08f, _torsoHalfWidth * .68f);
            float h = w * .78f;
            float d = _fit != null ? w * .34f : Mathf.Max(.032f, w * .34f);

            var pouch = AddMeshChild(root.transform, "EnvelopeBody",
                VinylProceduralMeshes.Ellipsoid(w, h, d, 12, 18), cream);
            pouch.localPosition = new Vector3(0f, 0f, d * (_fit != null ? .825f : .75f));

            var flap = AddMeshChild(root.transform, "EnvelopeFlap",
                VinylProceduralMeshes.Ellipsoid(w * 0.92f, h * 0.48f, d * 0.55f, 10, 16), tan);
            flap.localPosition = new Vector3(0f, h * .38f, d * (_fit != null ? 1.225f : 1.15f));

            var waxSeal = AddMeshChild(root.transform, "WaxSeal",
                VinylProceduralMeshes.Ellipsoid(w * 0.22f, w * 0.22f, d * 0.28f, 10, 14), sealRed);
            waxSeal.localPosition = new Vector3(0f, h * .04f, d * (_fit != null ? 1.635f : 1.56f));

            if (Motion != null)
            {
                Motion.WearPack(root.transform);
                Vector3 drop = new Vector3(.05f * w, -.49f * h, .09f * d);
                Transform cord = AddMeshChild(root.transform, "CharmCord",
                    VinylProceduralMeshes.CapsuleRod(Vector3.zero, drop, .024f * w, 8), tan);
                cord.localPosition = waxSeal.localPosition + Vector3.forward * (.18f * d);
                Transform charm = AddMeshChild(cord, "Charm",
                    VinylProceduralMeshes.Ellipsoid(w * .12f, w * .14f, d * .2f, 8, 12), sealRed);
                charm.localPosition = drop;
                Motion.Track(cord, Vector3.forward, drop / _height, 14f, 23f);
            }
            return root;
        }

        GameObject CreateAlignedContainer(string name, Transform socket, Vector3 localOffset, Vector3 localEuler, float scale)
        {
            var go = new GameObject(name);
            go.layer = _layer;
            Transform t = go.transform;
            t.SetParent(socket, worldPositionStays: false);
            Quaternion align = Quaternion.identity;
            for (int i = 0; i < _sockets.Length; i++)
            {
                if (_sockets[i] == socket)
                {
                    align = _socketAlignLocalRot[i];
                    break;
                }
            }
            t.localPosition = localOffset;
            t.localRotation = align * Quaternion.Euler(localEuler);
            t.localScale = Vector3.one * scale;
            return go;
        }

        Transform AddMeshChild(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.layer = _layer;
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return t;
        }

        internal static void ApplyLayerRecursive(Transform root, int layer)
        {
            if (root == null)
            {
                return;
            }
            var nodes = root.GetComponentsInChildren<Transform>(includeInactive: true);
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i].gameObject.layer = layer;
            }
        }
    }

    internal static class VinylMaterialPalette
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>(StringComparer.Ordinal);
        static Shader _vinylShader;

        internal static Shader LoadVinylShader()
        {
            if (_vinylShader == null)
            {
                _vinylShader = Resources.Load<Shader>("VinylSurface");
                if (_vinylShader == null)
                {
                    _vinylShader = Shader.Find("OpenCampus/VinylSurface");
                }
                if (_vinylShader == null)
                {
                    throw new InvalidOperationException("Shader 'OpenCampus/VinylSurface' could not be loaded from Resources.");
                }
            }
            return _vinylShader;
        }

        internal static Material Get(string hex, float roughness, float subsurface, float rim, float glow, string sssHex = "FFB873")
        {
            string key = $"{hex}_{roughness:F2}_{subsurface:F2}_{rim:F2}_{glow:F2}_{sssHex}";
            if (Cache.TryGetValue(key, out Material existing) && existing != null)
            {
                return existing;
            }

            if (!ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color tint))
            {
                throw new FormatException($"Invalid hex color '{hex}'.");
            }
            if (!ColorUtility.TryParseHtmlString("#" + sssHex.TrimStart('#'), out Color sssTint))
            {
                sssTint = new Color(1f, 0.72f, 0.45f, 1f);
            }

            var mat = new Material(LoadVinylShader())
            {
                name = "Vinyl_" + hex,
                enableInstancing = true
            };
            mat.SetColor("_Color", tint);
            mat.SetFloat("_Roughness", roughness);
            mat.SetFloat("_Subsurface", subsurface);
            mat.SetColor("_SubsurfaceColor", sssTint);
            mat.SetFloat("_RimStrength", rim);
            mat.SetFloat("_Glow", glow);
            mat.SetFloat("_UseVertexColor", 0f);
            Cache[key] = mat;
            return mat;
        }
    }

    internal static class VinylProceduralMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>(StringComparer.Ordinal);

        internal static Mesh Ellipsoid(float rx, float ry, float rz, int latSegments, int lonSegments)
        {
            string key = $"E_{rx:F4}_{ry:F4}_{rz:F4}_{latSegments}_{lonSegments}";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            var verts = new List<Vector3>((latSegments + 1) * (lonSegments + 1));
            var norms = new List<Vector3>((latSegments + 1) * (lonSegments + 1));
            var uvs = new List<Vector2>((latSegments + 1) * (lonSegments + 1));
            var tris = new List<int>(latSegments * lonSegments * 6);

            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = (float)lat / latSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = (float)lon / lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    float sinTheta = Mathf.Sin(theta);
                    float cosTheta = Mathf.Cos(theta);

                    Vector3 unit = new Vector3(sinPhi * cosTheta, cosPhi, sinPhi * sinTheta);
                    verts.Add(new Vector3(unit.x * rx, unit.y * ry, unit.z * rz));
                    Vector3 n = new Vector3(
                        unit.x / Mathf.Max(1e-4f, rx),
                        unit.y / Mathf.Max(1e-4f, ry),
                        unit.z / Mathf.Max(1e-4f, rz)).normalized;
                    norms.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }

            int stride = lonSegments + 1;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int i0 = lat * stride + lon;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;

                    if (lat > 0)
                    {
                        AddOutwardTriangle(tris, verts, norms, i0, i2, i1);
                    }
                    if (lat < latSegments - 1)
                    {
                        AddOutwardTriangle(tris, verts, norms, i1, i2, i3);
                    }
                }
            }

            Mesh mesh = FinalizeMesh("VinylEllipsoid", verts, norms, uvs, tris);
            Cache[key] = mesh;
            return mesh;
        }

        internal static Mesh Torus(float majorRadius, float minorRadius, int majorSegs, int minorSegs)
        {
            string key = $"T_{majorRadius:F4}_{minorRadius:F4}_{majorSegs}_{minorSegs}";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            var verts = new List<Vector3>((majorSegs + 1) * (minorSegs + 1));
            var norms = new List<Vector3>((majorSegs + 1) * (minorSegs + 1));
            var uvs = new List<Vector2>((majorSegs + 1) * (minorSegs + 1));
            var tris = new List<int>(majorSegs * minorSegs * 6);

            for (int i = 0; i <= majorSegs; i++)
            {
                float u = (float)i / majorSegs;
                float theta = u * Mathf.PI * 2f;
                Vector3 ringCenter = new Vector3(Mathf.Cos(theta) * majorRadius, 0f, Mathf.Sin(theta) * majorRadius);
                Vector3 radialOut = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));

                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = (float)j / minorSegs;
                    float phi = v * Mathf.PI * 2f;
                    Vector3 n = (radialOut * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi)).normalized;
                    verts.Add(ringCenter + n * minorRadius);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = minorSegs + 1;
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int i0 = i * stride + j;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    AddOutwardTriangle(tris, verts, norms, i0, i2, i1);
                    AddOutwardTriangle(tris, verts, norms, i1, i2, i3);
                }
            }

            Mesh mesh = FinalizeMesh("VinylTorus", verts, norms, uvs, tris);
            Cache[key] = mesh;
            return mesh;
        }

        internal static Mesh CapsuleRod(Vector3 p0, Vector3 p1, float radius, int radialSegs)
        {
            Vector3 axis = p1 - p0;
            float len = axis.magnitude;
            Vector3 dir = len > 1e-5f ? axis / len : Vector3.up;
            Vector3 refUp = Mathf.Abs(dir.y) < 0.92f ? Vector3.up : Vector3.right;
            Vector3 sideA = Vector3.Cross(refUp, dir).normalized;
            Vector3 sideB = Vector3.Cross(dir, sideA).normalized;

            int capRings = 4;
            int totalRings = capRings * 2 + 2;
            var verts = new List<Vector3>(totalRings * (radialSegs + 1));
            var norms = new List<Vector3>(totalRings * (radialSegs + 1));
            var uvs = new List<Vector2>(totalRings * (radialSegs + 1));
            var tris = new List<int>((totalRings - 1) * radialSegs * 6);

            for (int r = 0; r < totalRings; r++)
            {
                Vector3 ringOrigin;
                float ringScale;
                float axialNormal;

                if (r <= capRings)
                {
                    float t = (float)r / capRings;
                    float angle = (t - 1f) * (Mathf.PI * 0.5f);
                    ringOrigin = p0;
                    ringScale = Mathf.Cos(angle);
                    axialNormal = Mathf.Sin(angle);
                }
                else
                {
                    float t = (float)(r - capRings - 1) / capRings;
                    float angle = t * (Mathf.PI * 0.5f);
                    ringOrigin = p1;
                    ringScale = Mathf.Cos(angle);
                    axialNormal = Mathf.Sin(angle);
                }

                float vCoord = (float)r / (totalRings - 1);
                for (int s = 0; s <= radialSegs; s++)
                {
                    float uCoord = (float)s / radialSegs;
                    float theta = uCoord * Mathf.PI * 2f;
                    Vector3 radial = sideA * Mathf.Cos(theta) + sideB * Mathf.Sin(theta);
                    Vector3 n = (radial * ringScale + dir * axialNormal).normalized;
                    verts.Add(ringOrigin + n * radius);
                    norms.Add(n);
                    uvs.Add(new Vector2(uCoord, vCoord));
                }
            }

            int stride = radialSegs + 1;
            for (int r = 0; r < totalRings - 1; r++)
            {
                for (int s = 0; s < radialSegs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    AddOutwardTriangle(tris, verts, norms, i0, i2, i1);
                    AddOutwardTriangle(tris, verts, norms, i1, i2, i3);
                }
            }

            return FinalizeMesh("VinylCapsuleRod", verts, norms, uvs, tris);
        }

        internal static Mesh CurvedMaskShell(float halfWidth, float halfHeight, float curveBack, float thickness, int cols, int rows)
        {
            string key = $"M_{halfWidth:F4}_{halfHeight:F4}_{curveBack:F4}_{thickness:F4}_{cols}_{rows}";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            var verts = new List<Vector3>((cols + 1) * (rows + 1) * 2);
            var norms = new List<Vector3>((cols + 1) * (rows + 1) * 2);
            var uvs = new List<Vector2>((cols + 1) * (rows + 1) * 2);
            var tris = new List<int>(cols * rows * 12 + (cols + rows) * 12);

            Vector3 EvalMidSurface(float uNorm, float vNorm, out Vector3 frontOutNormal)
            {
                float s = uNorm * 2f - 1f;
                float t = vNorm * 2f - 1f;
                float verticalTaper = 1f - 0.14f * t * t;
                float x = s * halfWidth * verticalTaper;

                float nosePeak = Mathf.Exp(-s * s * 4.5f) * Mathf.Max(0f, t) * halfHeight * 0.22f;
                float chinTuck = Mathf.Exp(-s * s * 2.5f) * Mathf.Max(0f, -t) * halfHeight * 0.10f;
                float y = t * halfHeight * (1f - 0.16f * s * s) + nosePeak - chinTuck;

                float centerRidge = (1f - Mathf.Abs(s)) * halfWidth * 0.14f * (1f - 0.35f * t * t);
                float z = s * s * curveBack - centerRidge + t * t * thickness * 0.45f;

                Vector3 tangentX = new Vector3(halfWidth, 0f, 2f * s * curveBack + Mathf.Sign(s) * halfWidth * 0.14f);
                Vector3 tangentY = new Vector3(0f, halfHeight, 2f * t * thickness * 0.45f);
                Vector3 n = Vector3.Cross(tangentY, tangentX).normalized;
                if (n.z > 0f)
                {
                    n = -n;
                }
                frontOutNormal = n;
                return new Vector3(x, y, z);
            }

            int gridCount = (cols + 1) * (rows + 1);
            for (int layer = 0; layer < 2; layer++)
            {
                float sign = layer == 0 ? 1f : -1f;
                for (int r = 0; r <= rows; r++)
                {
                    float v = (float)r / rows;
                    for (int c = 0; c <= cols; c++)
                    {
                        float u = (float)c / cols;
                        Vector3 mid = EvalMidSurface(u, v, out Vector3 frontNormal);
                        verts.Add(mid + frontNormal * (sign * thickness * 0.5f));
                        norms.Add(frontNormal * sign);
                        uvs.Add(new Vector2(u, v));
                    }
                }
            }

            int stride = cols + 1;
            for (int layer = 0; layer < 2; layer++)
            {
                int baseIdx = layer * gridCount;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int i0 = baseIdx + r * stride + c;
                        int i1 = i0 + 1;
                        int i2 = i0 + stride;
                        int i3 = i2 + 1;
                        AddOutwardTriangle(tris, verts, norms, i0, i2, i1);
                        AddOutwardTriangle(tris, verts, norms, i1, i2, i3);
                    }
                }
            }

            for (int c = 0; c < cols; c++)
            {
                int bF0 = c, bF1 = c + 1;
                int bB0 = gridCount + c, bB1 = gridCount + c + 1;
                AddQuadByOutwardDir(tris, verts, bF0, bF1, bB1, bB0, Vector3.down);

                int tRow = rows * stride;
                int tF0 = tRow + c, tF1 = tRow + c + 1;
                int tB0 = gridCount + tRow + c, tB1 = gridCount + tRow + c + 1;
                AddQuadByOutwardDir(tris, verts, tF0, tF1, tB1, tB0, Vector3.up);
            }

            for (int r = 0; r < rows; r++)
            {
                int lF0 = r * stride, lF1 = (r + 1) * stride;
                int lB0 = gridCount + lF0, lB1 = gridCount + lF1;
                AddQuadByOutwardDir(tris, verts, lF0, lF1, lB1, lB0, Vector3.left);

                int rF0 = r * stride + cols, rF1 = (r + 1) * stride + cols;
                int rB0 = gridCount + rF0, rB1 = gridCount + rF1;
                AddQuadByOutwardDir(tris, verts, rF0, rF1, rB1, rB0, Vector3.right);
            }

            Mesh mesh = FinalizeMesh("VinylMaskShell", verts, norms, uvs, tris);
            Cache[key] = mesh;
            return mesh;
        }

        internal static Mesh Box(float sizeX, float sizeY, float sizeZ)
        {
            string key = $"B_{sizeX:F4}_{sizeY:F4}_{sizeZ:F4}";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            float hx = sizeX * 0.5f;
            float hy = sizeY * 0.5f;
            float hz = sizeZ * 0.5f;

            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outward)
            {
                int baseIdx = verts.Count;
                verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
                norms.Add(outward); norms.Add(outward); norms.Add(outward); norms.Add(outward);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));
                AddQuadByOutwardDir(tris, verts, baseIdx, baseIdx + 1, baseIdx + 2, baseIdx + 3, outward);
            }

            AddFace(new Vector3(-hx, -hy, -hz), new Vector3(-hx, hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, -hy, -hz), Vector3.back);
            AddFace(new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, -hy, hz), Vector3.forward);
            AddFace(new Vector3(-hx, hy, -hz), new Vector3(-hx, hy, hz), new Vector3(hx, hy, hz), new Vector3(hx, hy, -hz), Vector3.up);
            AddFace(new Vector3(-hx, -hy, hz), new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), Vector3.down);
            AddFace(new Vector3(hx, -hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, hy, hz), new Vector3(hx, -hy, hz), Vector3.right);
            AddFace(new Vector3(-hx, -hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy, -hz), new Vector3(-hx, -hy, -hz), Vector3.left);

            Mesh mesh = FinalizeMesh("VinylBox", verts, norms, uvs, tris);
            Cache[key] = mesh;
            return mesh;
        }

        internal static Mesh Cylinder(float radiusTop, float radiusBottom, float height, int radialSegs)
        {
            string key = $"C_{radiusTop:F4}_{radiusBottom:F4}_{height:F4}_{radialSegs}";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            float halfH = height * 0.5f;
            float dr = radiusBottom - radiusTop;
            var verts = new List<Vector3>((radialSegs + 1) * 4 + 2);
            var norms = new List<Vector3>((radialSegs + 1) * 4 + 2);
            var uvs = new List<Vector2>((radialSegs + 1) * 4 + 2);
            var tris = new List<int>(radialSegs * 12);

            for (int i = 0; i <= radialSegs; i++)
            {
                float u = (float)i / radialSegs;
                float theta = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(theta);
                float sin = Mathf.Sin(theta);
                Vector3 sideNorm = new Vector3(cos * height, dr, sin * height).normalized;

                verts.Add(new Vector3(cos * radiusBottom, -halfH, sin * radiusBottom));
                norms.Add(sideNorm);
                uvs.Add(new Vector2(u, 0f));

                verts.Add(new Vector3(cos * radiusTop, halfH, sin * radiusTop));
                norms.Add(sideNorm);
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < radialSegs; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;
                AddOutwardTriangle(tris, verts, norms, b0, t0, b1);
                AddOutwardTriangle(tris, verts, norms, b1, t0, t1);
            }

            if (radiusTop > 1e-5f)
            {
                int topCenter = verts.Count;
                verts.Add(new Vector3(0f, halfH, 0f));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= radialSegs; i++)
                {
                    float theta = ((float)i / radialSegs) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(theta);
                    float sin = Mathf.Sin(theta);
                    verts.Add(new Vector3(cos * radiusTop, halfH, sin * radiusTop));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
                }
                for (int i = 0; i < radialSegs; i++)
                {
                    AddOutwardTriangle(tris, verts, norms, topCenter, topCenter + 1 + i, topCenter + 2 + i);
                }
            }

            if (radiusBottom > 1e-5f)
            {
                int botCenter = verts.Count;
                verts.Add(new Vector3(0f, -halfH, 0f));
                norms.Add(Vector3.down);
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= radialSegs; i++)
                {
                    float theta = ((float)i / radialSegs) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(theta);
                    float sin = Mathf.Sin(theta);
                    verts.Add(new Vector3(cos * radiusBottom, -halfH, sin * radiusBottom));
                    norms.Add(Vector3.down);
                    uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
                }
                for (int i = 0; i < radialSegs; i++)
                {
                    AddOutwardTriangle(tris, verts, norms, botCenter, botCenter + 1 + i, botCenter + 2 + i);
                }
            }

            Mesh mesh = FinalizeMesh("VinylCylinder", verts, norms, uvs, tris);
            Cache[key] = mesh;
            return mesh;
        }

        static void AddOutwardTriangle(List<int> tris, List<Vector3> verts, List<Vector3> norms, int a, int b, int c)
        {
            Vector3 expected = norms[a] + norms[b] + norms[c];
            Vector3 actual = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(actual, expected) >= 0f)
            {
                tris.Add(a);
                tris.Add(b);
                tris.Add(c);
            }
            else
            {
                tris.Add(a);
                tris.Add(c);
                tris.Add(b);
            }
        }

        static void AddQuadByOutwardDir(List<int> tris, List<Vector3> verts, int a, int b, int c, int d, Vector3 outward)
        {
            Vector3 n1 = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n1, outward) >= 0f)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
            else
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        }

        static Mesh FinalizeMesh(string name, List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
