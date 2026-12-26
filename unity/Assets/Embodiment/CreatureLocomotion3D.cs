// Module responsibility: 3D heading tracking, distance-driven skeletal motion, and social emote blending.
// Adjacent modules: EmbodiedActor supplies per-frame ActorPoseFrame inputs; ActorSockets manages socket attachments on the animated hierarchy.

using System;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Procedural 360-degree locomotion and skeletal/root animation driver for 3D vinyl characters.
    /// Aligns local -Z toward travel velocity and blends <see cref="EmoteBonePose"/> targets over stance motion.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var actorRoot = new GameObject("Actor").transform;
    /// var visualRoot = new GameObject("Visual").transform;
    /// visualRoot.SetParent(actorRoot, false);
    /// var driver = new CreatureLocomotion3D(actorRoot, visualRoot, LocomotionKind.BipedWaddle, 0.92f);
    /// var frame = new ActorPoseFrame { travel = new Vector3(0f, 0f, -0.06f), roomScale = 1f, emote = EmoteBonePose.Identity };
    /// driver.Step(in frame, 0.016f);
    /// Debug.Log(driver.Heading);
    /// </code>
    /// </example>
    public sealed partial class CreatureLocomotion3D
    {
        const float ReferenceWalkSpeed = 2.62f;
        const float IdleGlanceDelay = 0.72f;
        const float IdleGlanceDuration = 1.25f;
        const float TPoseHorizontalThreshold = 0.72f;
        const float TPoseTargetDownAngleDeg = 58f;
        const float ReferenceEmoteHeightMeters = 0.92f;

        readonly struct BoneSlot
        {
            internal readonly Transform node;
            internal readonly Vector3 bindLocalPos;
            internal readonly Vector3 bindLocalScale;
            internal readonly Quaternion invBindParentActorRot;
            internal readonly Quaternion bindBoneActorRot;

            internal bool IsValid => node != null;

            internal BoneSlot(Transform actorSpaceRef, Transform bone)
            {
                node = bone;
                bindLocalPos = bone.localPosition;
                bindLocalScale = bone.localScale;
                Quaternion invRef = Quaternion.Inverse(actorSpaceRef.rotation);
                Quaternion parentActorRot = bone.parent != null
                    ? invRef * bone.parent.rotation
                    : Quaternion.identity;
                invBindParentActorRot = Quaternion.Inverse(parentActorRot);
                bindBoneActorRot = invRef * bone.rotation;
            }

            internal void ApplyRotation(Quaternion actorSpaceDelta)
            {
                if (node != null)
                {
                    node.localRotation = invBindParentActorRot * actorSpaceDelta * bindBoneActorRot;
                }
            }

            internal void ApplyOffset(Vector3 actorSpaceOffset)
            {
                if (node != null)
                {
                    node.localPosition = bindLocalPos + invBindParentActorRot * actorSpaceOffset;
                }
            }

            internal void ApplyScale(Vector3 scaleMultiplier)
            {
                if (node != null)
                {
                    node.localScale = Vector3.Scale(bindLocalScale, scaleMultiplier);
                }
            }
        }

        // Each support joint shares a pivot and parent with its driver. Keep
        // their bind rotations separate so an imported rest roll is harmless.
        readonly struct BendSupport
        {
            readonly Transform driver;
            readonly Transform support;
            readonly Quaternion inverseBind;
            readonly Quaternion supportBind;

            public BendSupport(Transform driver, Transform support)
            {
                this.driver = driver;
                this.support = support;
                inverseBind = Quaternion.Inverse(driver.localRotation);
                supportBind = support.localRotation;
            }

            public void Apply()
            {
                if (driver == null || support == null) return;
                // A seated thigh can translate as well as rotate. Both joints share the full pivot.
                support.localPosition = driver.localPosition;
                Quaternion delta = driver.localRotation * inverseBind;
                support.localRotation = Quaternion.Slerp(Quaternion.identity, delta, 0.5f) * supportBind;
            }
        }

        readonly Transform _actorRoot;
        readonly Transform _visualRoot;

        LocomotionKind _kind;
        float _targetHeight;
        float _strideLength;

        readonly System.Collections.Generic.List<BendSupport> _bendSupports = new(8);
        BoneSlot _hips;
        BoneSlot _belly;
        BoneSlot _spine;
        BoneSlot _chest;
        BoneSlot _upperChest;
        BoneSlot _neck;
        BoneSlot _head;
        BoneSlot _armL;
        BoneSlot _foreArmL;
        BoneSlot _handL;
        BoneSlot _armR;
        BoneSlot _foreArmR;
        BoneSlot _handR;
        BoneSlot _legL;
        BoneSlot _shinL;
        BoneSlot _footL;
        BoneSlot _legR;
        BoneSlot _shinR;
        BoneSlot _footR;
        BoneSlot _tail;
        BoneSlot _earL;
        BoneSlot _earR;
        bool _hasLimbOrSpineBones;
        bool _isHumanoidRig;

        bool _relaxLeftTPose;
        bool _relaxRightTPose;
        Quaternion _armLRelaxRot = Quaternion.identity;
        Quaternion _invArmLRelaxRot = Quaternion.identity;
        Quaternion _armRRelaxRot = Quaternion.identity;
        Quaternion _invArmRRelaxRot = Quaternion.identity;

        bool _initialized;
        float _heading;
        float _course;
        float _phase;
        float _time;
        float _restTime;
        float _motion;
        float _runBlend;
        float _headGlanceYaw;
        float _headGlancePitch;
        float _chestTwistYaw;
        float _turnBank;

        bool _wasAirborne;
        float _prevAir;
        float _landSquash;
        float _landSquashVel;
        float _bellyJiggle;
        float _bellyJiggleVel;

        public bool FootDown { get; private set; }
        public float Heading => _heading;
        public bool IsHumanoidRig => _isHumanoidRig;
        public bool HasTPoseArmRelaxation => _relaxLeftTPose || _relaxRightTPose;

        public CreatureLocomotion3D(
            Transform actorRoot,
            Transform visualRoot,
            LocomotionKind kind,
            float targetHeightMeters = 0.85f)
        {
            _actorRoot = actorRoot ? actorRoot : throw new ArgumentNullException(nameof(actorRoot));
            _visualRoot = visualRoot ? visualRoot : throw new ArgumentNullException(nameof(visualRoot));
            BindModel(_visualRoot, kind, targetHeightMeters);
        }

        public void BindLoadedHierarchy(Transform modelHierarchyRoot, HumanoidBoneMap humanoid)
        {
            BindLoadedHierarchy(modelHierarchyRoot, humanoid, _kind, _targetHeight);
        }

        public void BindLoadedHierarchy(
            Transform modelHierarchyRoot,
            HumanoidBoneMap humanoid,
            LocomotionKind kind,
            float targetHeightMeters)
        {
            if (humanoid == null || !humanoid.IsRecognizedHumanoid)
            {
                BindModel(modelHierarchyRoot, kind, targetHeightMeters);
                return;
            }

            ResetBoneSlots();
            _targetHeight = Mathf.Max(0.2f, targetHeightMeters);
            _kind = (kind == LocomotionKind.BipedWaddle || kind == LocomotionKind.HumanoidPaper)
                ? LocomotionKind.HumanoidStylized
                : kind;
            _strideLength = Mathf.Clamp(_targetHeight * 0.62f, 0.34f, 1.08f);
            _isHumanoidRig = true;

            if (modelHierarchyRoot == null)
            {
                return;
            }

            if (humanoid.Hips != null)
            {
                _hips = new BoneSlot(_visualRoot, humanoid.Hips);
            }
            if (humanoid.Spine != null && humanoid.Spine != humanoid.Hips)
            {
                _spine = new BoneSlot(_visualRoot, humanoid.Spine);
            }
            if (humanoid.Chest != null &&
                humanoid.Chest != humanoid.Hips &&
                humanoid.Chest != humanoid.Spine)
            {
                _chest = new BoneSlot(_visualRoot, humanoid.Chest);
            }
            if (humanoid.UpperChest != null &&
                humanoid.UpperChest != humanoid.Hips &&
                humanoid.UpperChest != humanoid.Spine &&
                humanoid.UpperChest != humanoid.Chest)
            {
                _upperChest = new BoneSlot(_visualRoot, humanoid.UpperChest);
            }
            if (humanoid.Neck != null &&
                humanoid.Neck != humanoid.Head &&
                humanoid.Neck != humanoid.UpperChest &&
                humanoid.Neck != humanoid.Chest &&
                humanoid.Neck != humanoid.Spine)
            {
                _neck = new BoneSlot(_visualRoot, humanoid.Neck);
            }
            if (humanoid.Head != null)
            {
                _head = new BoneSlot(_visualRoot, humanoid.Head);
            }

            if (humanoid.LeftUpperArm != null) _armL = new BoneSlot(_visualRoot, humanoid.LeftUpperArm);
            if (humanoid.LeftLowerArm != null && humanoid.LeftLowerArm != humanoid.LeftUpperArm)
            {
                _foreArmL = new BoneSlot(_visualRoot, humanoid.LeftLowerArm);
            }
            if (humanoid.LeftHand != null) _handL = new BoneSlot(_visualRoot, humanoid.LeftHand);

            if (humanoid.RightUpperArm != null) _armR = new BoneSlot(_visualRoot, humanoid.RightUpperArm);
            if (humanoid.RightLowerArm != null && humanoid.RightLowerArm != humanoid.RightUpperArm)
            {
                _foreArmR = new BoneSlot(_visualRoot, humanoid.RightLowerArm);
            }
            if (humanoid.RightHand != null) _handR = new BoneSlot(_visualRoot, humanoid.RightHand);

            if (humanoid.LeftUpperLeg != null) _legL = new BoneSlot(_visualRoot, humanoid.LeftUpperLeg);
            if (humanoid.LeftLowerLeg != null && humanoid.LeftLowerLeg != humanoid.LeftUpperLeg)
            {
                _shinL = new BoneSlot(_visualRoot, humanoid.LeftLowerLeg);
            }
            if (humanoid.LeftFoot != null) _footL = new BoneSlot(_visualRoot, humanoid.LeftFoot);

            if (humanoid.RightUpperLeg != null) _legR = new BoneSlot(_visualRoot, humanoid.RightUpperLeg);
            if (humanoid.RightLowerLeg != null && humanoid.RightLowerLeg != humanoid.RightUpperLeg)
            {
                _shinR = new BoneSlot(_visualRoot, humanoid.RightLowerLeg);
            }
            if (humanoid.RightFoot != null) _footR = new BoneSlot(_visualRoot, humanoid.RightFoot);

            BindFeet(kind);

            _hasLimbOrSpineBones = _hips.IsValid || _spine.IsValid || _chest.IsValid || _upperChest.IsValid ||
                                   _head.IsValid || _legL.IsValid || _legR.IsValid || _armL.IsValid || _armR.IsValid;

            bool isCampusRig = BindCampusRig(humanoid);
            if (!isCampusRig)
            {
                DetectAndConfigureTPoseArmRelaxation(
                    humanoid.LeftUpperArm,
                    humanoid.LeftLowerArm,
                    humanoid.LeftHand,
                    out _relaxLeftTPose,
                    out _armLRelaxRot,
                    out _invArmLRelaxRot);

                DetectAndConfigureTPoseArmRelaxation(
                    humanoid.RightUpperArm,
                    humanoid.RightLowerArm,
                    humanoid.RightHand,
                    out _relaxRightTPose,
                    out _armRRelaxRot,
                    out _invArmRRelaxRot);

                // Apply initial relaxed arm stance immediately so socket alignment and first visible frame are natural.
                if (_relaxLeftTPose)
                {
                    _armL.ApplyRotation(_armLRelaxRot);
                    if (_foreArmL.IsValid)
                    {
                        _foreArmL.ApplyRotation(_invArmLRelaxRot * Quaternion.Euler(10f, -4f, 0f) * _armLRelaxRot);
                    }
                }
                if (_relaxRightTPose)
                {
                    _armR.ApplyRotation(_armRRelaxRot);
                    if (_foreArmR.IsValid)
                    {
                        _foreArmR.ApplyRotation(_invArmRRelaxRot * Quaternion.Euler(10f, 4f, 0f) * _armRRelaxRot);
                    }
                }
            }
            ApplyBendSupports();
        }

        bool BindCampusRig(HumanoidBoneMap map)
        {
            // Leave foreign VRM/Mixamo twist and spring drivers alone. Only
            // the exported CampusRig uses this half-angle sibling convention.
            Transform root = map.Hips != null ? map.Hips.parent : null;
            if (root == null || root.name != "Root" || root.parent == null || root.parent.name != "CampusRig")
            {
                return false;
            }

            void AddSupport(Transform driver)
            {
                if (driver == null || driver.parent == null) return;
                Transform joint = driver.parent.Find(driver.name + "Twist");
                if (joint != null) _bendSupports.Add(new BendSupport(driver, joint));
            }

            AddSupport(map.LeftUpperArm);
            AddSupport(map.LeftLowerArm);
            AddSupport(map.RightUpperArm);
            AddSupport(map.RightLowerArm);
            AddSupport(map.LeftUpperLeg);
            AddSupport(map.LeftLowerLeg);
            AddSupport(map.RightUpperLeg);
            AddSupport(map.RightLowerLeg);

            Transform belly = map.Spine != null ? map.Spine.Find("Belly") : null;
            if (belly != null) _belly = new BoneSlot(_visualRoot, belly);
            Transform tail = map.Hips != null ? map.Hips.Find("Tail") : null;
            Transform left = map.Head != null ? map.Head.Find("EarL") : null;
            Transform right = map.Head != null ? map.Head.Find("EarR") : null;
            if (tail != null) _tail = new BoneSlot(_visualRoot, tail);
            if (left != null) _earL = new BoneSlot(_visualRoot, left);
            if (right != null) _earR = new BoneSlot(_visualRoot, right);
            return true;
        }

        void ApplyBendSupports()
        {
            for (int i = 0; i < _bendSupports.Count; i++)
            {
                _bendSupports[i].Apply();
            }
        }

        public void BindModel(Transform modelHierarchyRoot, LocomotionKind kind, float targetHeightMeters)
        {
            if (modelHierarchyRoot != null && modelHierarchyRoot != _visualRoot)
            {
                HumanoidBoneMap detectedHumanoid = UniversalRigMapper.TryDetect(modelHierarchyRoot);
                if (detectedHumanoid.IsRecognizedHumanoid)
                {
                    BindLoadedHierarchy(modelHierarchyRoot, detectedHumanoid, kind, targetHeightMeters);
                    return;
                }
            }

            ResetBoneSlots();
            _kind = kind;
            _targetHeight = Mathf.Max(0.2f, targetHeightMeters);
            _strideLength = Mathf.Clamp(_targetHeight * 0.68f, 0.34f, 0.90f);

            if (modelHierarchyRoot == null)
            {
                return;
            }

            var nodes = modelHierarchyRoot.GetComponentsInChildren<Transform>(includeInactive: true);
            Transform hipsTf = FindBone(nodes, modelHierarchyRoot, "Hips", "Pelvis", "Root_Hips", "mixamorig:Hips");
            Transform chestTf = FindBone(nodes, modelHierarchyRoot, "Chest", "UpperChest", "Torso", "Spine2", "Spine1", "mixamorig:Spine2");
            Transform bellyTf = FindBone(nodes, modelHierarchyRoot, "Belly", "Stomach", "Abdomen", "Spine");
            if (bellyTf == chestTf || bellyTf == hipsTf)
            {
                bellyTf = null;
            }

            Transform headTf = FindBone(nodes, modelHierarchyRoot, "Head", "mixamorig:Head");
            Transform armLTf = FindBone(nodes, modelHierarchyRoot, "ArmL", "Arm_L", "Arm.L", "LeftArm", "UpperArm_L", "L_Arm", "Shoulder_L", "mixamorig:LeftArm");
            Transform armRTf = FindBone(nodes, modelHierarchyRoot, "ArmR", "Arm_R", "Arm.R", "RightArm", "UpperArm_R", "R_Arm", "Shoulder_R", "mixamorig:RightArm");
            Transform legLTf = FindBone(nodes, modelHierarchyRoot, "LegL", "Leg_L", "Leg.L", "LeftUpLeg", "Thigh_L", "UpLeg_L", "L_Leg", "Foot_L", "mixamorig:LeftUpLeg");
            Transform legRTf = FindBone(nodes, modelHierarchyRoot, "LegR", "Leg_R", "Leg.R", "RightUpLeg", "Thigh_R", "UpLeg_R", "R_Leg", "Foot_R", "mixamorig:RightUpLeg");
            Transform tailTf = FindBone(nodes, modelHierarchyRoot, "Tail", "Tail1", "Tail_01", "TailBase");
            Transform earLTf = FindBone(nodes, modelHierarchyRoot, "EarL", "Ear_L", "Ear.L", "LeftEar", "L_Ear");
            Transform earRTf = FindBone(nodes, modelHierarchyRoot, "EarR", "Ear_R", "Ear.R", "RightEar", "R_Ear");

            if (hipsTf != null) _hips = new BoneSlot(_visualRoot, hipsTf);
            if (bellyTf != null) _belly = new BoneSlot(_visualRoot, bellyTf);
            if (chestTf != null) _chest = new BoneSlot(_visualRoot, chestTf);
            if (headTf != null) _head = new BoneSlot(_visualRoot, headTf);
            if (armLTf != null) _armL = new BoneSlot(_visualRoot, armLTf);
            if (armRTf != null) _armR = new BoneSlot(_visualRoot, armRTf);
            if (legLTf != null) _legL = new BoneSlot(_visualRoot, legLTf);
            if (legRTf != null) _legR = new BoneSlot(_visualRoot, legRTf);
            if (tailTf != null) _tail = new BoneSlot(_visualRoot, tailTf);
            if (earLTf != null) _earL = new BoneSlot(_visualRoot, earLTf);
            if (earRTf != null) _earR = new BoneSlot(_visualRoot, earRTf);

            BindFeet(kind);

            _hasLimbOrSpineBones = _hips.IsValid || _chest.IsValid || _head.IsValid ||
                                   _legL.IsValid || _legR.IsValid || _armL.IsValid || _armR.IsValid;
        }

        void ResetBoneSlots()
        {
            _bendSupports.Clear();
            _hips = default;
            _belly = default;
            _spine = default;
            _chest = default;
            _upperChest = default;
            _neck = default;
            _head = default;
            _armL = default;
            _foreArmL = default;
            _handL = default;
            _armR = default;
            _foreArmR = default;
            _handR = default;
            _left = _right = default;
            _grounded = _seatMeasured = false;
            _legL = default;
            _shinL = default;
            _footL = default;
            _legR = default;
            _shinR = default;
            _footR = default;
            _tail = default;
            _earL = default;
            _earR = default;
            _hasLimbOrSpineBones = false;
            _isHumanoidRig = false;
            _relaxLeftTPose = false;
            _relaxRightTPose = false;
            _armLRelaxRot = Quaternion.identity;
            _invArmLRelaxRot = Quaternion.identity;
            _armRRelaxRot = Quaternion.identity;
            _invArmRRelaxRot = Quaternion.identity;
        }

        void DetectAndConfigureTPoseArmRelaxation(
            Transform upperArm,
            Transform lowerArm,
            Transform hand,
            out bool isRelaxed,
            out Quaternion relaxRot,
            out Quaternion invRelaxRot)
        {
            isRelaxed = false;
            relaxRot = Quaternion.identity;
            invRelaxRot = Quaternion.identity;

            if (upperArm == null)
            {
                return;
            }

            Transform distal = lowerArm != null ? lowerArm : hand;
            if (distal == null)
            {
                for (int i = 0; i < upperArm.childCount; i++)
                {
                    Transform child = upperArm.GetChild(i);
                    if (child != null && !child.name.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                    {
                        distal = child;
                        break;
                    }
                }
            }

            if (distal == null)
            {
                return;
            }

            Vector3 shoulderActor = _visualRoot.InverseTransformPoint(upperArm.position);
            Vector3 distalActor = _visualRoot.InverseTransformPoint(distal.position);
            Vector3 delta = distalActor - shoulderActor;
            if (delta.sqrMagnitude <= 1e-7f)
            {
                return;
            }

            Vector3 armDir = delta.normalized;
            if (Mathf.Abs(armDir.x) > TPoseHorizontalThreshold)
            {
                float currentDownDeg = Mathf.Atan2(-armDir.y, Mathf.Abs(armDir.x)) * Mathf.Rad2Deg;
                float relaxDegrees = Mathf.Clamp(TPoseTargetDownAngleDeg - currentDownDeg, 24f, 64f);
                float rollSign = -Mathf.Sign(armDir.x);
                relaxRot = Quaternion.Euler(0f, 0f, rollSign * relaxDegrees);
                invRelaxRot = Quaternion.Inverse(relaxRot);
                isRelaxed = true;
            }
        }

        public void Step(in ActorPoseFrame frame, float dt)
        {
            FootDown = false;
            if (dt <= 0f)
            {
                return;
            }

            bool snap = dt >= 1f || !_initialized;
            float simDt = Mathf.Min(dt, 0.05f);
            if (!snap)
            {
                _time += dt;
            }

            Vector3 planarTravel = new Vector3(frame.travel.x, 0f, frame.travel.z);
            float distance = planarTravel.magnitude;
            float speed = distance / Mathf.Max(0.0001f, dt);
            bool moving = !snap && speed > 0.015f;

            if (!_initialized)
            {
                _course = moving
                    ? Mathf.Atan2(-planarTravel.x, -planarTravel.z) * Mathf.Rad2Deg
                    : frame.cameraYaw;
                _heading = _course;
                _initialized = true;
            }
            else if (snap)
            {
                _heading = _course = frame.cameraYaw;
            }

            if (moving)
            {
                _course = Mathf.Atan2(-planarTravel.x, -planarTravel.z) * Mathf.Rad2Deg;
            }

            _restTime = (moving || snap) ? 0f : _restTime + dt;

            if (frame.turnToCamera && !frame.riding && !frame.seat.HasValue &&
                (frame.photoPose != 0 || (_restTime > IdleGlanceDelay && Mathf.Abs(Mathf.DeltaAngle(_course, frame.cameraYaw)) > 65f)))
            {
                _course = frame.cameraYaw;
            }

            float turnDelta = Mathf.DeltaAngle(_heading, _course);
            float maxTurnSpeed = _kind == LocomotionKind.BipedWaddle ? 580f : 690f;
            float smoothTurn = snap ? turnDelta : turnDelta * (1f - Mathf.Exp(-dt * 17f));
            float turned = Mathf.Clamp(smoothTurn, -maxTurnSpeed * dt, maxTurnSpeed * dt);
            _heading = Mathf.Repeat(_heading + turned, 360f);

            float emoteWeight = Mathf.Clamp01(frame.emote.weight) * (1f - Mathf.Clamp01(_photo.x + _photo.y + _photo.z));
            float appliedYaw = _heading + frame.emote.rootYawOffset * emoteWeight;
            float roomScale = frame.roomScale > 0.001f ? frame.roomScale : 1f;

            PlaceRoot(in frame, dt, snap, appliedYaw);
            _actorRoot.localScale = Vector3.one * roomScale;

            float speedRatio = speed / (ReferenceWalkSpeed * roomScale);
            float targetMotion = moving ? Mathf.Clamp01(Mathf.Lerp(0.28f, 1f, speedRatio * 0.62f)) : 0f;
            _motion = snap ? targetMotion : Mathf.Lerp(_motion, targetMotion, 1f - Mathf.Exp(-dt * 15f));
            float targetRun = moving ? Mathf.Clamp01((speedRatio - 0.82f) / 0.85f) : 0f;
            _runBlend = snap ? targetRun : Mathf.Lerp(_runBlend, targetRun, 1f - Mathf.Exp(-dt * 10f));

            float dynamicTurnLean = Mathf.Clamp(turnDelta / 72f, -1f, 1f) * _motion;
            float desiredBank = Mathf.Clamp(dynamicTurnLean + frame.lean * 0.65f, -1.1f, 1.1f);
            _turnBank = snap ? desiredBank : Mathf.Lerp(_turnBank, desiredBank, 1f - Mathf.Exp(-dt * 12f));

            float stepLength = roomScale * _strideLength * Mathf.Clamp(Mathf.Pow(speedRatio, 0.60f), 0.28f, 1.55f);
            if (snap) _phase = Mathf.PI * 0.5f;
            float nextPhase = _phase + (moving ? distance * Mathf.PI / stepLength : 0f);
            bool grounded = frame.air <= 0.005f && !frame.riding;
            FootDown = grounded && moving &&
                       (Mathf.FloorToInt(nextPhase / Mathf.PI + 0.5f) > Mathf.FloorToInt(_phase / Mathf.PI + 0.5f));
            _phase = Mathf.Repeat(nextPhase, Mathf.PI * 2f);

            bool airborne = frame.air > 0.01f;
            if (_wasAirborne && !airborne && !snap)
            {
                float dropSpeed = Mathf.Clamp((_prevAir - frame.air) / Mathf.Max(0.004f, dt), 0.4f, 4.2f);
                _landSquashVel += dropSpeed * 2.4f;
                _bellyJiggleVel -= dropSpeed * 3.1f;
            }
            if (FootDown && _kind == LocomotionKind.BipedWaddle)
            {
                _bellyJiggleVel += 1.45f * _motion;
            }
            _wasAirborne = airborne;
            _prevAir = frame.air;

            _landSquashVel -= (_landSquash * 320f + _landSquashVel * 19f) * simDt;
            _landSquash = Mathf.Clamp(_landSquash + _landSquashVel * simDt, -0.35f, 0.55f);

            _bellyJiggleVel -= (_bellyJiggle * 440f + _bellyJiggleVel * 16f) * simDt;
            _bellyJiggle = Mathf.Clamp(_bellyJiggle + _bellyJiggleVel * simDt, -0.55f, 0.55f);

            float airLift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(frame.air / 0.34f));
            float walkWeight = _motion * (1f - airLift * 0.7f) * (1f - Mathf.Clamp01(frame.seated));
            float cycle = Mathf.Repeat(_phase / (Mathf.PI * 2f) - 0.25f, 1f);
            // Left contact, load, pass, reach, then the corresponding right half-cycle.
            float stride = Track(cycle, 1f, 0.44f, -0.32f, -0.96f) * walkWeight;
            float pedal = Track(cycle, 0f, 0.76f, 1f, 0.38f) * walkWeight;
            float breath = Mathf.Sin(_time * 2.45f);

            UpdateIdleCameraGlance(in frame, dt, snap);

            float stretchY = 1f + airLift * 0.05f - _landSquash * 0.08f;
            stretchY = Mathf.Clamp(stretchY, 0.80f, 1.16f);
            float stretchXZ = 1f / Mathf.Sqrt(stretchY);

            Vector3 visualOffset = new Vector3(0f, -Mathf.Clamp01(frame.seated) * (_targetHeight * 0.12f), 0f);
            Vector3 visualEuler = Vector3.zero;
            Vector3 visualScale = new Vector3(stretchXZ, stretchY, stretchXZ);

            Vector3 hipsOffset = Vector3.zero;
            Quaternion hipsRot = Quaternion.identity;
            Vector3 bellyScale = Vector3.one;
            Quaternion chestRot = Quaternion.identity;
            Quaternion headRot = Quaternion.identity;
            Quaternion armLRot = Quaternion.identity;
            Quaternion armRRot = Quaternion.identity;
            Quaternion elbowLRelaxedRot = Quaternion.identity;
            Quaternion elbowRRelaxedRot = Quaternion.identity;
            Quaternion legLRot = Quaternion.identity;
            Quaternion legRRot = Quaternion.identity;
            Quaternion shinLRot = Quaternion.identity;
            Quaternion shinRRot = Quaternion.identity;
            Quaternion footLRot = Quaternion.identity;
            Quaternion footRRot = Quaternion.identity;
            Quaternion tailRot = Quaternion.identity;
            Quaternion earLRot = Quaternion.identity;
            Quaternion earRRot = Quaternion.identity;

            bool useBonelessFallback = !_hasLimbOrSpineBones || _kind == LocomotionKind.FloatingMascot;

            if (useBonelessFallback)
            {
                float hoverBase = _kind == LocomotionKind.FloatingMascot
                    ? _targetHeight * (0.045f + 0.024f * Mathf.Sin(_time * 2.5f))
                    : 0f;
                float hopArc = Mathf.Abs(Mathf.Sin(_phase)) * (_targetHeight * 0.068f) * walkWeight;
                visualOffset.y += hoverBase + hopArc;
                visualEuler = new Vector3(
                    -_motion * 7f + Mathf.Sin(_phase * 2f) * 5.5f * walkWeight - frame.lean * 12f,
                    0f,
                    stride * 6.5f + _turnBank * 11f);
                float breathPulse = 1f + breath * 0.018f * (1f - walkWeight * 0.5f);
                visualScale = Vector3.Scale(visualScale, new Vector3(breathPulse, 2f - breathPulse, breathPulse));
            }

            if (_hasLimbOrSpineBones)
            {
                switch (_kind)
                {
                    case LocomotionKind.BipedWaddle:
                        EvaluateBipedWaddle(
                            in frame, airLift, walkWeight, stride, pedal, breath,
                            ref hipsOffset, ref hipsRot, ref bellyScale, ref chestRot,
                            ref headRot, ref armLRot, ref armRRot, ref legLRot, ref legRRot);
                        break;

                    case LocomotionKind.StylizedCat:
                        EvaluateStylizedCat(
                            in frame, airLift, walkWeight, stride, pedal, breath,
                            ref hipsOffset, ref hipsRot, ref bellyScale, ref chestRot,
                            ref headRot, ref armLRot, ref armRRot, ref legLRot, ref legRRot,
                            ref tailRot, ref earLRot, ref earRRot);
                        break;

                    case LocomotionKind.FloatingMascot:
                        EvaluateFloatingSkeleton(
                            airLift, walkWeight, stride, breath,
                            ref hipsRot, ref bellyScale, ref chestRot, ref headRot,
                            ref armLRot, ref armRRot, ref legLRot, ref legRRot);
                        break;

                    case LocomotionKind.HumanoidStylized:
                        EvaluateHumanoidStylized(
                            in frame, airLift, walkWeight, stride, pedal, breath,
                            ref hipsOffset, ref hipsRot, ref chestRot, ref headRot,
                            ref armLRot, ref armRRot, ref elbowLRelaxedRot, ref elbowRRelaxedRot,
                            ref legLRot, ref legRRot, ref shinLRot, ref shinRRot,
                            ref footLRot, ref footRRot);
                        break;

                    default:
                        if (_isHumanoidRig)
                        {
                            EvaluateHumanoidStylized(
                                in frame, airLift, walkWeight, stride, pedal, breath,
                                ref hipsOffset, ref hipsRot, ref chestRot, ref headRot,
                                ref armLRot, ref armRRot, ref elbowLRelaxedRot, ref elbowRRelaxedRot,
                                ref legLRot, ref legRRot, ref shinLRot, ref shinRRot,
                                ref footLRot, ref footRRot);
                        }
                        else
                        {
                            EvaluateHumanoidBiped(
                                in frame, airLift, walkWeight, stride, pedal, breath,
                                ref hipsOffset, ref hipsRot, ref chestRot, ref headRot,
                                ref armLRot, ref armRRot, ref legLRot, ref legRRot);
                        }
                        break;
                }
            }

            if (!useBonelessFallback)
            {
                LayerMotion(in frame, dt, snap, targetMotion, turned, walkWeight, cycle,
                    ref hipsOffset, ref hipsRot, ref chestRot, ref headRot, ref armLRot, ref armRRot,
                    ref elbowLRelaxedRot, ref elbowRRelaxedRot);
            }

            if (emoteWeight > 0.0001f)
            {
                float emoteOffsetScale = _isHumanoidRig
                    ? Mathf.Clamp(_targetHeight / ReferenceEmoteHeightMeters, 0.65f, 2.0f)
                    : 1f;
                Vector3 scaledEmoteHipsOffset = frame.emote.hipsOffset * emoteOffsetScale;

                if (_hips.IsValid)
                {
                    hipsOffset = Vector3.Lerp(hipsOffset, hipsOffset + scaledEmoteHipsOffset, emoteWeight);
                    hipsRot = Quaternion.Slerp(hipsRot, Quaternion.Euler(frame.emote.hipsEuler), emoteWeight);
                }
                else
                {
                    visualOffset = Vector3.Lerp(visualOffset, visualOffset + scaledEmoteHipsOffset, emoteWeight);
                    Quaternion baseVisRot = Quaternion.Euler(visualEuler);
                    visualEuler = Quaternion.Slerp(baseVisRot, baseVisRot * Quaternion.Euler(frame.emote.hipsEuler), emoteWeight).eulerAngles;
                }

                Vector3 targetBellyScale = frame.emote.bellyScale.sqrMagnitude > 0.001f
                    ? frame.emote.bellyScale
                    : Vector3.one;
                bellyScale = Vector3.Lerp(bellyScale, Vector3.Scale(bellyScale, targetBellyScale), emoteWeight);

                chestRot = Quaternion.Slerp(chestRot, Quaternion.Euler(frame.emote.chestEuler), emoteWeight);
                headRot = Quaternion.Slerp(headRot, Quaternion.Euler(frame.emote.headEuler), emoteWeight);
                armLRot = Quaternion.Slerp(armLRot, Quaternion.Euler(frame.emote.armLEuler), emoteWeight);
                armRRot = Quaternion.Slerp(armRRot, Quaternion.Euler(frame.emote.armREuler), emoteWeight);
                legLRot = Quaternion.Slerp(legLRot, Quaternion.Euler(frame.emote.legLEuler), emoteWeight);
                legRRot = Quaternion.Slerp(legRRot, Quaternion.Euler(frame.emote.legREuler), emoteWeight);

                if (_isHumanoidRig)
                {
                    EvaluateHumanoidEmoteSecondaryJoints(
                        in frame.emote,
                        out Quaternion emoteElbowL,
                        out Quaternion emoteElbowR,
                        out Quaternion emoteShinL,
                        out Quaternion emoteShinR,
                        out Quaternion emoteFootL,
                        out Quaternion emoteFootR);

                    elbowLRelaxedRot = Quaternion.Slerp(elbowLRelaxedRot, emoteElbowL, emoteWeight);
                    elbowRRelaxedRot = Quaternion.Slerp(elbowRRelaxedRot, emoteElbowR, emoteWeight);
                    shinLRot = Quaternion.Slerp(shinLRot, emoteShinL, emoteWeight);
                    shinRRot = Quaternion.Slerp(shinRRot, emoteShinR, emoteWeight);
                    footLRot = Quaternion.Slerp(footLRot, emoteFootL, emoteWeight);
                    footRRot = Quaternion.Slerp(footRRot, emoteFootR, emoteWeight);
                }
            }

            _visualRoot.localPosition = visualOffset;
            _visualRoot.localRotation = Quaternion.Euler(visualEuler);
            _visualRoot.localScale = visualScale;

            if (Sitting > 0f) tailRot *= Quaternion.Euler(-9f * Sitting, 0f, 0f);
            _hips.ApplyOffset(hipsOffset);
            _hips.ApplyRotation(hipsRot);
            _belly.ApplyScale(bellyScale);

            if (_isHumanoidRig)
            {
                ApplyDistributedTorsoRotation(chestRot);
                ApplyDistributedHeadRotation(headRot);

                _armL.ApplyRotation(_relaxLeftTPose ? armLRot * _armLRelaxRot : armLRot);
                _armR.ApplyRotation(_relaxRightTPose ? armRRot * _armRRelaxRot : armRRot);

                if (_foreArmL.IsValid)
                {
                    Quaternion foreArmDeltaL = _relaxLeftTPose
                        ? _invArmLRelaxRot * elbowLRelaxedRot * _armLRelaxRot
                        : elbowLRelaxedRot;
                    _foreArmL.ApplyRotation(foreArmDeltaL);
                }
                if (_foreArmR.IsValid)
                {
                    Quaternion foreArmDeltaR = _relaxRightTPose
                        ? _invArmRRelaxRot * elbowRRelaxedRot * _armRRelaxRot
                        : elbowRRelaxedRot;
                    _foreArmR.ApplyRotation(foreArmDeltaR);
                }
                if (_handL.IsValid)
                {
                    _handL.ApplyRotation(Quaternion.identity);
                }
                if (_handR.IsValid)
                {
                    _handR.ApplyRotation(Quaternion.identity);
                }

                _legL.ApplyRotation(legLRot);
                _legR.ApplyRotation(legRRot);
                if (_shinL.IsValid) _shinL.ApplyRotation(shinLRot);
                if (_shinR.IsValid) _shinR.ApplyRotation(shinRRot);
                if (_footL.IsValid) _footL.ApplyRotation(footLRot);
                if (_footR.IsValid) _footR.ApplyRotation(footRRot);
                GroundFeet(in frame, dt, snap, cycle, stepLength, moving);
            }
            else
            {
                _chest.ApplyRotation(chestRot);
                _head.ApplyRotation(headRot);
                _armL.ApplyRotation(armLRot);
                _armR.ApplyRotation(armRRot);
                _legL.ApplyRotation(legLRot);
                _legR.ApplyRotation(legRRot);
                GroundFeet(in frame, dt, snap, cycle, stepLength, moving);
            }

            ApplyBendSupports();
            _tail.ApplyRotation(tailRot);
            _earL.ApplyRotation(earLRot);
            _earR.ApplyRotation(earRRot);
            if (!_seatMeasured && Sitting >= 1f && emoteWeight <= 0.001f) MeasureSeat();
        }

        void UpdateIdleCameraGlance(in ActorPoseFrame frame, float dt, bool snap)
        {
            float lookDelta = Mathf.DeltaAngle(_heading, frame.cameraYaw);
            if (Mathf.Abs(lookDelta) > 160f)
            {
                lookDelta = (_headGlanceYaw < 0f ? -1f : 1f) * Mathf.Abs(lookDelta);
            }

            float idleFactor = Mathf.SmoothStep(0f, 1f, (_restTime - IdleGlanceDelay) / IdleGlanceDuration);
            float behindDampen = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(lookDelta) - 108f) / 58f);

            float targetChestYaw = lookDelta * Mathf.Lerp(0.06f * (1f - behindDampen), 0.16f, idleFactor) + _turnBank * 9f;
            float targetHeadYaw = Mathf.Clamp(
                lookDelta * Mathf.Lerp(0.16f * (1f - behindDampen), 0.48f, idleFactor) + _turnBank * 11f,
                -56f,
                56f);

            float frontFacing = Mathf.Cos((lookDelta - _chestTwistYaw - _headGlanceYaw) * Mathf.Deg2Rad);
            float targetHeadPitch = Mathf.Clamp(frame.cameraPitch * (0.14f + 0.46f * frontFacing) * idleFactor, -24f, 24f);

            float k = snap ? 1f : 1f - Mathf.Exp(-dt * 11f);
            _chestTwistYaw = Mathf.Lerp(_chestTwistYaw, targetChestYaw, k);
            _headGlanceYaw = Mathf.Lerp(_headGlanceYaw, targetHeadYaw, snap ? 1f : 1f - Mathf.Exp(-dt * 13f));
            _headGlancePitch = Mathf.Lerp(_headGlancePitch, targetHeadPitch, k);
        }

        void EvaluateBipedWaddle(
            in ActorPoseFrame frame,
            float airLift,
            float walkWeight,
            float stride,
            float pedal,
            float breath,
            ref Vector3 hipsOffset,
            ref Quaternion hipsRot,
            ref Vector3 bellyScale,
            ref Quaternion chestRot,
            ref Quaternion headRot,
            ref Quaternion armLRot,
            ref Quaternion armRRot,
            ref Quaternion legLRot,
            ref Quaternion legRRot)
        {
            float waddleRoll = stride * 8.2f + _turnBank * 8.5f;
            float verticalBob = Mathf.Abs(Mathf.Sin(_phase)) * (_targetHeight * 0.032f) * walkWeight + breath * 0.004f;
            float sideSway = pedal * (_targetHeight * 0.016f);

            hipsOffset = new Vector3(sideSway, verticalBob, 0f);
            float forwardTilt = -_motion * 7.5f - frame.lean * 12f;
            hipsRot = Quaternion.Euler(forwardTilt, stride * 6.5f, waddleRoll);

            float bellyPulse = breath * 0.028f + _bellyJiggle * 0.14f;
            bellyScale = new Vector3(1f + bellyPulse * 0.9f, 1f - bellyPulse * 0.55f, 1f + bellyPulse * 1.15f);

            chestRot = Quaternion.Euler(
                -forwardTilt * 0.35f + breath * 1.4f,
                _chestTwistYaw - stride * 4.5f,
                -waddleRoll * 0.32f);

            headRot = Quaternion.Euler(
                _headGlancePitch + Mathf.Cos(_phase * 2f) * 2.8f * walkWeight + (frame.night ? 2.5f : 0f),
                _headGlanceYaw,
                -waddleRoll * 0.45f + Mathf.Sin(_time * 1.8f) * 1.6f);

            float armPump = Mathf.Lerp(17f, 44f, _runBlend);
            float armTuckPitch = Mathf.Lerp(12f, 4f, _runBlend);
            float armOutRoll = Mathf.Lerp(10f, 24f, _runBlend) + airLift * 28f;

            armLRot = Quaternion.Euler(
                -armTuckPitch - stride * armPump + airLift * 22f,
                pedal * 6f,
                armOutRoll + breath * 2.2f);
            armRRot = Quaternion.Euler(
                -armTuckPitch + stride * armPump + airLift * 22f,
                -pedal * 6f,
                -armOutRoll - breath * 2.2f);

            float seatPitch = Mathf.Clamp01(frame.seated) * 68f;
            float legSwing = 32f;
            legLRot = Quaternion.Euler(
                stride * legSwing + seatPitch - airLift * 18f,
                0f,
                3.5f * walkWeight);
            legRRot = Quaternion.Euler(
                -stride * legSwing + seatPitch + airLift * 14f,
                0f,
                -3.5f * walkWeight);
        }

        void EvaluateStylizedCat(
            in ActorPoseFrame frame,
            float airLift,
            float walkWeight,
            float stride,
            float pedal,
            float breath,
            ref Vector3 hipsOffset,
            ref Quaternion hipsRot,
            ref Vector3 bellyScale,
            ref Quaternion chestRot,
            ref Quaternion headRot,
            ref Quaternion armLRot,
            ref Quaternion armRRot,
            ref Quaternion legLRot,
            ref Quaternion legRRot,
            ref Quaternion tailRot,
            ref Quaternion earLRot,
            ref Quaternion earRRot)
        {
            float stepBounce = Mathf.Abs(Mathf.Sin(_phase)) * (_targetHeight * 0.042f) * walkWeight + breath * 0.003f;
            hipsOffset = new Vector3(pedal * (_targetHeight * 0.011f), stepBounce, 0f);
            float leanForward = -_motion * 9.5f - frame.lean * 14f;
            hipsRot = Quaternion.Euler(leanForward, stride * 5f, stride * 3.8f + _turnBank * 11f);

            bellyScale = new Vector3(1f + breath * 0.016f, 1f - breath * 0.010f, 1f + breath * 0.018f);

            chestRot = Quaternion.Euler(
                -leanForward * 0.42f + breath * 1.2f,
                _chestTwistYaw,
                _turnBank * 4f);

            float curiousTilt = Mathf.Clamp(_headGlanceYaw * 0.14f, -8.5f, 8.5f) * (1f - walkWeight * 0.7f);
            headRot = Quaternion.Euler(
                _headGlancePitch - leanForward * 0.35f + Mathf.Sin(_phase * 2f) * 2.2f * walkWeight,
                _headGlanceYaw,
                curiousTilt);

            float pawSwing = Mathf.Lerp(28f, 46f, _runBlend);
            armLRot = Quaternion.Euler(-stride * pawSwing + airLift * 28f, 0f, 6f + airLift * 18f);
            armRRot = Quaternion.Euler(stride * pawSwing + airLift * 28f, 0f, -6f - airLift * 18f);

            float seatPitch = Mathf.Clamp01(frame.seated) * 70f;
            float legSwing = Mathf.Lerp(34f, 50f, _runBlend);
            legLRot = Quaternion.Euler(stride * legSwing + seatPitch - airLift * 20f, 0f, 0f);
            legRRot = Quaternion.Euler(-stride * legSwing + seatPitch + airLift * 16f, 0f, 0f);

            float wagRate = Mathf.Lerp(2.7f, 5.2f, _motion);
            float wagAmp = Mathf.Lerp(17f, 28f, _motion);
            tailRot = Quaternion.Euler(
                16f + Mathf.Cos(_time * wagRate * 0.7f) * 8f - _motion * 10f,
                Mathf.Sin(_time * wagRate + _phase * 0.25f) * wagAmp,
                Mathf.Cos(_time * wagRate) * (wagAmp * 0.38f));

            float twitchCycleL = Mathf.Repeat(_time, 4.1f);
            float twitchL = (twitchCycleL < 0.22f ? Mathf.Sin(twitchCycleL / 0.22f * Mathf.PI * 2f) : 0f) * 14f;
            float twitchCycleR = Mathf.Repeat(_time + 1.7f, 4.9f);
            float twitchR = (twitchCycleR < 0.18f ? Mathf.Sin(twitchCycleR / 0.18f * Mathf.PI) : 0f) * -16f;

            earLRot = Quaternion.Euler(-_motion * 6f, 0f, twitchL);
            earRRot = Quaternion.Euler(-_motion * 6f, 0f, twitchR);
        }

        void EvaluateFloatingSkeleton(
            float airLift,
            float walkWeight,
            float stride,
            float breath,
            ref Quaternion hipsRot,
            ref Vector3 bellyScale,
            ref Quaternion chestRot,
            ref Quaternion headRot,
            ref Quaternion armLRot,
            ref Quaternion armRRot,
            ref Quaternion legLRot,
            ref Quaternion legRRot)
        {
            hipsRot = Quaternion.Euler(-_motion * 8f, 0f, _turnBank * 9f);
            bellyScale = new Vector3(1f + breath * 0.02f, 1f - breath * 0.015f, 1f + breath * 0.02f);
            chestRot = Quaternion.Euler(breath * 2f, _chestTwistYaw, 0f);
            headRot = Quaternion.Euler(_headGlancePitch, _headGlanceYaw, Mathf.Sin(_time * 1.9f) * 2.5f);
            armLRot = Quaternion.Euler(-stride * 18f, 0f, 16f + breath * 5f + airLift * 18f);
            armRRot = Quaternion.Euler(stride * 18f, 0f, -16f - breath * 5f - airLift * 18f);
            legLRot = Quaternion.Euler(8f + stride * 16f * walkWeight, 0f, 3f);
            legRRot = Quaternion.Euler(8f - stride * 16f * walkWeight, 0f, -3f);
        }

        void EvaluateHumanoidBiped(
            in ActorPoseFrame frame,
            float airLift,
            float walkWeight,
            float stride,
            float pedal,
            float breath,
            ref Vector3 hipsOffset,
            ref Quaternion hipsRot,
            ref Quaternion chestRot,
            ref Quaternion headRot,
            ref Quaternion armLRot,
            ref Quaternion armRRot,
            ref Quaternion legLRot,
            ref Quaternion legRRot)
        {
            hipsOffset = new Vector3(pedal * 0.014f, Mathf.Abs(stride) * -0.014f + breath * 0.004f, 0f);
            float forwardBend = -_motion * 10f - frame.lean * 14f;
            hipsRot = Quaternion.Euler(forwardBend, stride * 4f, _turnBank * 6f);
            chestRot = Quaternion.Euler(-forwardBend * 0.4f, _chestTwistYaw, 0f);
            headRot = Quaternion.Euler(_headGlancePitch, _headGlanceYaw, 0f);
            armLRot = Quaternion.Euler(-stride * 36f + airLift * 25f, 0f, 7f + airLift * 20f);
            armRRot = Quaternion.Euler(stride * 36f + airLift * 25f, 0f, -7f - airLift * 20f);
            float seatPitch = Mathf.Clamp01(frame.seated) * 72f;
            legLRot = Quaternion.Euler(stride * 34f + seatPitch - airLift * 18f, 0f, 0f);
            legRRot = Quaternion.Euler(-stride * 34f + seatPitch + airLift * 15f, 0f, 0f);
        }

        void EvaluateHumanoidStylized(
            in ActorPoseFrame frame,
            float airLift,
            float walkWeight,
            float stride,
            float pedal,
            float breath,
            ref Vector3 hipsOffset,
            ref Quaternion hipsRot,
            ref Quaternion chestRot,
            ref Quaternion headRot,
            ref Quaternion armLRot,
            ref Quaternion armRRot,
            ref Quaternion elbowLRelaxedRot,
            ref Quaternion elbowRRelaxedRot,
            ref Quaternion legLRot,
            ref Quaternion legRRot,
            ref Quaternion shinLRot,
            ref Quaternion shinRRot,
            ref Quaternion footLRot,
            ref Quaternion footRRot)
        {
            float doubleSupportDip = -Mathf.Abs(Mathf.Sin(_phase)) * (_targetHeight * 0.017f) * walkWeight;
            float runBounce = Mathf.Abs(Mathf.Cos(_phase)) * (_targetHeight * 0.022f) * _runBlend * walkWeight;
            float verticalBob = doubleSupportDip + runBounce + breath * (_targetHeight * 0.0028f);
            float lateralSway = pedal * (_targetHeight * 0.011f);
            hipsOffset = new Vector3(lateralSway, verticalBob, 0f);

            float forwardLean = -_motion * Mathf.Lerp(4.5f, 11.5f, _runBlend) - frame.lean * 12f;
            float pelvisYaw = stride * Mathf.Lerp(4.8f, 7.2f, _runBlend);
            float pelvisRoll = stride * 2.4f + _turnBank * 6.5f;
            hipsRot = Quaternion.Euler(forwardLean, pelvisYaw, pelvisRoll);

            chestRot = Quaternion.Euler(
                -forwardLean * 0.52f + breath * 1.15f,
                _chestTwistYaw - stride * Mathf.Lerp(5.2f, 8.5f, _runBlend),
                -stride * 1.6f + _turnBank * 3.2f);

            headRot = Quaternion.Euler(
                _headGlancePitch - forwardLean * 0.18f + Mathf.Cos(_phase * 2f) * 1.5f * walkWeight + (frame.night ? 2.0f : 0f),
                _headGlanceYaw,
                Mathf.Sin(_time * 1.6f) * 1.1f * (1f - walkWeight * 0.6f) - _turnBank * 2.2f);

            // Contralateral arm swing: left arm swings backward (-stride) when left leg swings forward (+stride).
            float armSwing = Mathf.Lerp(26f, 48f, _runBlend);
            float armOutRoll = Mathf.Lerp(3f, 9f, _runBlend) + airLift * 24f + breath * 1.2f;
            armLRot = Quaternion.Euler(
                -stride * armSwing + airLift * 20f,
                pedal * 4.5f,
                armOutRoll);
            armRRot = Quaternion.Euler(
                stride * armSwing + airLift * 20f,
                -pedal * 4.5f,
                -armOutRoll);

            // Natural elbow bend in relaxed arm space, peaking during each arm's forward swing.
            float idleElbowFlex = 10f + breath * 1.4f;
            float walkBaseElbow = Mathf.Lerp(16f, 44f, _runBlend);
            float forwardPumpAmp = Mathf.Lerp(14f, 24f, _runBlend);
            float elbowFlexL = Mathf.Lerp(idleElbowFlex, walkBaseElbow + Mathf.Max(0f, -stride) * forwardPumpAmp, walkWeight) + airLift * 18f;
            float elbowFlexR = Mathf.Lerp(idleElbowFlex, walkBaseElbow + Mathf.Max(0f, stride) * forwardPumpAmp, walkWeight) + airLift * 18f;
            elbowLRelaxedRot = Quaternion.Euler(elbowFlexL, -5f, -3f);
            elbowRRelaxedRot = Quaternion.Euler(elbowFlexR, 5f, 3f);

            // Alternating thigh swing and swing-phase knee flexion.
            float seatedBlend = Mathf.Clamp01(frame.seated);
            float seatPitch = seatedBlend * 74f;
            float thighSwing = Mathf.Lerp(28f, 44f, _runBlend);

            float swingWaveL = Mathf.Max(0f, Mathf.Cos(_phase + 0.38f));
            float swingWaveR = Mathf.Max(0f, -Mathf.Cos(_phase + 0.38f));
            float thighLiftL = swingWaveL * Mathf.Lerp(7f, 14f, _runBlend) * walkWeight;
            float thighLiftR = swingWaveR * Mathf.Lerp(7f, 14f, _runBlend) * walkWeight;

            legLRot = Quaternion.Euler(
                stride * thighSwing + thighLiftL + seatPitch + airLift * 14f,
                0f,
                1.4f * walkWeight);
            legRRot = Quaternion.Euler(
                -stride * thighSwing + thighLiftR + seatPitch - airLift * 10f,
                0f,
                -1.4f * walkWeight);

            // Negative X pitch bends a downward-hanging shin backward (+Z) for anatomical knee flexion.
            float stanceKneeCushion = 4f * walkWeight;
            float peakKneeFlex = Mathf.Lerp(36f, 60f, _runBlend) * walkWeight;
            float kneeFlexL = stanceKneeCushion + swingWaveL * peakKneeFlex + seatedBlend * 78f + airLift * 24f;
            float kneeFlexR = stanceKneeCushion + swingWaveR * peakKneeFlex + seatedBlend * 78f + airLift * 18f;
            shinLRot = Quaternion.Euler(-kneeFlexL, 0f, 0f);
            shinRRot = Quaternion.Euler(-kneeFlexR, 0f, 0f);

            float ankleCompL = (swingWaveL * 12f - stride * 8f) * walkWeight;
            float ankleCompR = (swingWaveR * 12f + stride * 8f) * walkWeight;
            footLRot = Quaternion.Euler(ankleCompL, 0f, 0f);
            footRRot = Quaternion.Euler(ankleCompR, 0f, 0f);
        }

        static void EvaluateHumanoidEmoteSecondaryJoints(
            in EmoteBonePose emote,
            out Quaternion elbowL,
            out Quaternion elbowR,
            out Quaternion shinL,
            out Quaternion shinR,
            out Quaternion footL,
            out Quaternion footR)
        {
            switch (emote.emoteId)
            {
                case 1: // Classic Belly: hands resting gently on round abdomen.
                    elbowL = Quaternion.Euler(42f, -18f, -14f);
                    elbowR = Quaternion.Euler(42f, 18f, 14f);
                    shinL = Quaternion.Euler(-12f, 0f, 0f);
                    shinR = Quaternion.Euler(-5f, 0f, 0f);
                    break;

                case 2: // Belly Laugh: hands cupping bouncing belly while laughing.
                    elbowL = Quaternion.Euler(48f, -20f, -16f);
                    elbowR = Quaternion.Euler(48f, 20f, 16f);
                    shinL = Quaternion.Euler(-16f, 0f, 0f);
                    shinR = Quaternion.Euler(-16f, 0f, 0f);
                    break;

                case 3: // Martial Palm-Fist: wide horse-stance squat, left fist tucked, right palm thrust up.
                    elbowL = Quaternion.Euler(54f, -22f, -18f);
                    elbowR = Quaternion.Euler(18f, 6f, 4f);
                    shinL = Quaternion.Euler(-46f, 0f, 0f);
                    shinR = Quaternion.Euler(-46f, 0f, 0f);
                    break;

                case 4: // Report Salute: crisp right-hand forehead salute, relaxed left arm.
                    elbowL = Quaternion.Euler(12f, -4f, 0f);
                    elbowR = Quaternion.Euler(78f, 28f, 24f);
                    shinL = Quaternion.Euler(-4f, 0f, 0f);
                    shinR = Quaternion.Euler(-4f, 0f, 0f);
                    break;

                case 5: // Study Cheek Tilt: both hands framing/cupping cheeks with head tilt.
                    elbowL = Quaternion.Euler(74f, -24f, -20f);
                    elbowR = Quaternion.Euler(74f, 24f, 20f);
                    shinL = Quaternion.Euler(-14f, 0f, 0f);
                    shinR = Quaternion.Euler(-10f, 0f, 0f);
                    break;

                case 6: // Giant Thumb / Peace: energetic forward right-arm thrust toward camera.
                    elbowL = Quaternion.Euler(24f, -8f, 0f);
                    elbowR = Quaternion.Euler(14f, 4f, 0f);
                    shinL = Quaternion.Euler(-8f, 0f, 0f);
                    shinR = Quaternion.Euler(-26f, 0f, 0f);
                    break;

                default:
                    float autoElbowL = Mathf.Clamp(Mathf.Max(0f, emote.armLEuler.x) * 0.28f + 10f, 10f, 48f);
                    float autoElbowR = Mathf.Clamp(Mathf.Max(0f, emote.armREuler.x) * 0.28f + 10f, 10f, 48f);
                    float squatFlex = Mathf.Clamp(-emote.hipsOffset.y * 340f, 0f, 48f);
                    float kneeL = Mathf.Max(squatFlex, Mathf.Clamp(emote.legLEuler.x * 0.65f, 4f, 45f));
                    float kneeR = Mathf.Max(squatFlex, Mathf.Clamp(emote.legREuler.x * 0.65f, 4f, 45f));
                    elbowL = Quaternion.Euler(autoElbowL, -6f, 0f);
                    elbowR = Quaternion.Euler(autoElbowR, 6f, 0f);
                    shinL = Quaternion.Euler(-kneeL, 0f, 0f);
                    shinR = Quaternion.Euler(-kneeR, 0f, 0f);
                    break;
            }

            // Counter-pitch ankles slightly when knees bend in squat stances so feet stay level with ground.
            float shinPitchL = NormalizeSignedAngle(shinL.eulerAngles.x);
            float shinPitchR = NormalizeSignedAngle(shinR.eulerAngles.x);
            footL = Quaternion.Euler(-shinPitchL * 0.35f, 0f, 0f);
            footR = Quaternion.Euler(-shinPitchR * 0.35f, 0f, 0f);
        }

        static float NormalizeSignedAngle(float degrees)
        {
            float wrapped = Mathf.Repeat(degrees + 180f, 360f) - 180f;
            return wrapped;
        }

        void ApplyDistributedTorsoRotation(Quaternion totalChestRot)
        {
            bool hasSpine = _spine.IsValid;
            bool hasChest = _chest.IsValid;
            bool hasUpper = _upperChest.IsValid;

            if (hasSpine && hasChest && hasUpper)
            {
                _spine.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.34f));
                _chest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.40f));
                _upperChest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.26f));
            }
            else if (hasSpine && hasChest)
            {
                _spine.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.45f));
                _chest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.55f));
            }
            else if (hasChest && hasUpper)
            {
                _chest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.58f));
                _upperChest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.42f));
            }
            else if (hasSpine && hasUpper)
            {
                _spine.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.48f));
                _upperChest.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalChestRot, 0.52f));
            }
            else if (hasChest)
            {
                _chest.ApplyRotation(totalChestRot);
            }
            else if (hasUpper)
            {
                _upperChest.ApplyRotation(totalChestRot);
            }
            else if (hasSpine)
            {
                _spine.ApplyRotation(totalChestRot);
            }
        }

        void ApplyDistributedHeadRotation(Quaternion totalHeadRot)
        {
            if (_neck.IsValid && _head.IsValid)
            {
                _neck.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalHeadRot, 0.32f));
                _head.ApplyRotation(Quaternion.Slerp(Quaternion.identity, totalHeadRot, 0.68f));
            }
            else if (_head.IsValid)
            {
                _head.ApplyRotation(totalHeadRot);
            }
            else if (_neck.IsValid)
            {
                _neck.ApplyRotation(totalHeadRot);
            }
        }

        static Transform FindBone(Transform[] nodes, Transform rootToSkip, params string[] candidates)
        {
            for (int c = 0; c < candidates.Length; c++)
            {
                string target = candidates[c];
                for (int i = 0; i < nodes.Length; i++)
                {
                    Transform node = nodes[i];
                    if (node == rootToSkip || node.name.StartsWith("Socket_", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (string.Equals(node.name, target, StringComparison.OrdinalIgnoreCase))
                    {
                        return node;
                    }
                }
            }
            return null;
        }
    }
}
