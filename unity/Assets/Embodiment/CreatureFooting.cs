using UnityEngine;
using static UnityEngine.Mathf;

namespace OpenCampus.Embodiment
{
    public sealed partial class CreatureLocomotion3D
    {
        // Bind in visual metres after GLB normalization. A legacy LegL/R
        // uses a single link with a virtual sole.
        struct Leg
        {
            internal BoneSlot thigh, shin, foot;
            internal Vector3 hip, ankle, plant;
            internal Quaternion upperAim, lowerAim;
            internal float reach;
            internal bool planted;
            internal float lastLift, floor;
            internal Vector3 lastSwing, normal;

            internal void Release()
            {
                planted = false;
                lastSwing = Vector3.zero;
                lastLift = 0f;
                normal = Vector3.up;
            }

            internal Leg(Transform visual, BoneSlot thigh, BoneSlot shin, BoneSlot foot)
            {
                this = default;
                if (!thigh.IsValid) return;
                this.thigh = thigh;
                hip = visual.InverseTransformPoint(thigh.node.position);
                ankle = new Vector3(hip.x, 0f, hip.z);
                reach = hip.y;
                if (!shin.IsValid || !foot.IsValid) return;
                Vector3 knee = visual.InverseTransformPoint(shin.node.position);
                Vector3 end = visual.InverseTransformPoint(foot.node.position);
                if ((hip - knee).sqrMagnitude < 0.00001f || (knee - end).sqrMagnitude < 0.00001f) return;
                this.shin = shin;
                this.foot = foot;
                upperAim = Quaternion.Inverse(Quaternion.LookRotation(Vector3.right, knee - hip)) * thigh.bindBoneActorRot;
                lowerAim = Quaternion.Inverse(Quaternion.LookRotation(Vector3.right, end - knee)) * shin.bindBoneActorRot;
                ankle = end;
                reach = (hip - knee).magnitude + (knee - end).magnitude;
            }
        }

        struct Goal
        {
            internal Vector3 ankle;
            internal Quaternion rotation;
            internal float floor, ankleHeight;
        }

        LocomotionKind _style;
        internal bool BodyContact { get; set; }
        Leg _left, _right;
        bool _grounded, _seatMeasured;
        float _floor, _seatFit, _seatOffset;

        void BindFeet(LocomotionKind kind)
        {
            _style = kind;
            _left = new Leg(_visualRoot, _legL, _shinL, _footL);
            _right = new Leg(_visualRoot, _legR, _shinR, _footR);
            _grounded = false;
            _seatMeasured = false;
            _seatOffset = _seatFit = 0f;
        }

        // Only on the first settled sit of this rig. Long coats and fused
        // rounded bodies have different undersides even at equal bind height.
        void MeasureSeat()
        {
            if (!_visualRoot.gameObject.activeInHierarchy) return;
            _seatMeasured = true;
            if (!_hips.IsValid || !_left.thigh.IsValid || !_right.thigh.IsValid) return;
            float centre = (_left.hip.x + _right.hip.x) * 0.5f;
            float bottom = float.PositiveInfinity;
            foreach (var skin in _visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Accessories have their own skeleton. Keep only the patch
                // under the pelvis, inside the front paws and behind the lap.
                if (!skin.sharedMesh || System.Array.IndexOf(skin.bones, _hips.node) < 0) continue;
                var baked = new Mesh();
                try
                {
                    skin.BakeMesh(baked, useScale: false);
                    var toSeat = _actorRoot.worldToLocalMatrix * Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                    foreach (var vertex in baked.vertices)
                    {
                        var point = toSeat.MultiplyPoint3x4(vertex);
                        if (Abs(point.x - centre) > _targetHeight * 0.16f ||
                            point.z < -_targetHeight * 0.075f || point.z > _targetHeight * 0.13f) continue;
                        bottom = Min(bottom, point.y);
                    }
                }
                finally
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(baked);
                    else UnityEngine.Object.DestroyImmediate(baked);
                }
            }
            if (float.IsFinite(bottom)) _seatFit = Clamp(-bottom, -_targetHeight * 0.04f, _targetHeight * 0.07f);
        }

        void GroundFeet(in ActorPoseFrame frame, float dt, bool snap, float cycle, float step, bool moving)
        {
            if (_kind == LocomotionKind.FloatingMascot || _left.reach <= 0f || _right.reach <= 0f) return;
            _legL.node.localPosition = _legL.bindLocalPos;
            _legR.node.localPosition = _legR.bindLocalPos;
            if (frame.riding || frame.air > 0.005f || frame.seated > 0f)
            {
                _grounded = false;
                return;
            }

            if (snap || !_grounded)
            {
                _left.Release();
                _right.Release();
            }
            float scale = _actorRoot.localScale.y;
            float height = _targetHeight * scale;
            float response = snap || !_grounded ? 1f : 1f - Exp(-34f * dt);
            var left = Target(in frame, ref _left, cycle, step, scale, response, moving);
            var right = Target(in frame, ref _right, Repeat(cycle + 0.5f, 1f), step, scale, response, moving);
            // Smooth the render hierarchy only. Collision, camera and network
            // positions stay on the continuous navigation surface.
            float support = _left.planted ? left.floor : _right.planted ? right.floor : (left.floor + right.floor) * 0.5f;
            float delta = support - _actorRoot.position.y;
            bool articulated = _left.foot.IsValid && _right.foot.IsValid && !BodyContact;
            if (articulated && Sitting > 0f)
            {
                // Fold the thighs up beside the belly on the cushion.
                float seatHeight = _style == LocomotionKind.StylizedCat ? 0.056f : 0.069f;
                Vector3 tuck = Vector3.up * (height * Sitting * 0.069f);
                _legL.node.position += tuck;
                _legR.node.position += tuck;
                delta -= Sitting * (_left.hip.y - _targetHeight * seatHeight) * scale;
            }
            float capL = ReachLimit(in _left, in left, scale), capR = ReachLimit(in _right, in right, scale);
            if (articulated)
            {
                float cap = _left.planted ? capL : _right.planted ? capR : Min(capL, capR);
                delta = Min(delta, cap);
                // Neither knee may flip past its hip on a tall riser.
                float minimum = Max(left.floor - _legL.node.position.y + _left.reach * scale * 0.42f,
                                    right.floor - _legR.node.position.y + _right.reach * scale * 0.42f);
                delta = Max(delta, minimum);
            }
            float desiredY = _actorRoot.position.y + delta;
            _floor = _seatTime > 0f ? desiredY : Lerp(_floor, desiredY, response);
            _grounded = true;
            delta = _floor - _actorRoot.position.y;
            if (!articulated) delta += _motion * height * 0.016f;
            // On a drop the trailing foot may still be on the higher tread.
            // Bound the smoothing lag by what the new stance leg can reach.
            if (_left.planted && !BodyContact) delta = Min(delta, ReachLimit(in _left, in left, scale * 1.54f));
            if (_right.planted && !BodyContact) delta = Min(delta, ReachLimit(in _right, in right, scale * 1.54f));
            if (!articulated && !BodyContact)
                delta -= Sitting * height * (_style == LocomotionKind.StylizedCat ? 0.056f : 0.024f);
            float weight = 1f - Clamp01(frame.emote.weight) * 0.85f;
            _visualRoot.position += Vector3.up * (Clamp(delta, -height * 0.19f, height * 0.23f) * weight);
            if (_seatMeasured && _seatTime > 0f)
            {
                _seatOffset = Lerp(_seatOffset, _seatFit, response);
                _visualRoot.position += Vector3.up * (_seatOffset * Sitting * scale);
            }
            if (BodyContact) return;
            Solve(in _left, in left, scale, weight);
            Solve(in _right, in right, scale, weight);
        }

        Goal Target(in ActorPoseFrame frame, ref Leg leg, float phase, float step, float scale, float response, bool moving)
        {
            float reach = leg.reach * scale;
            float height = _targetHeight * scale;
            float slope = InverseLerp(0.98f, 0.7f, leg.normal.y);
            float contactTravel = Min(step, reach * Lerp(0.95f, 0.76f, _runBlend) * (1f - slope * 0.32f));
            float duty = contactTravel / (2f * step);
            float swing = Clamp01((phase - duty) / (1f - duty));
            float advance = (SmoothStep(0f, 1f, swing) - 0.5f) * contactTravel;
            float lift = 4f * swing * (1f - swing) * _motion;
            Vector3 forward = -_actorRoot.forward;
            var direction = moving ? new Vector3(frame.travel.x, 0f, frame.travel.z).normalized : forward;
            var sole = _actorRoot.TransformPoint(new Vector3(leg.ankle.x, 0f, Lerp(leg.ankle.z, leg.hip.z, 0.72f * _motion)));
            var origin = sole;
            bool touchdown = moving && phase < duty && !leg.planted;

            if (moving && phase < duty)
            {
                // Recover the exact touchdown instant within this frame. The
                // world anchor then remains unchanged through weight transfer.
                if (touchdown) leg.plant = origin + direction * (0.5f * contactTravel - 2f * phase * step);
                leg.planted = true;
                sole = leg.plant;
                leg.lastSwing = sole - origin;
                leg.lastSwing.y = 0f;
                leg.lastLift = 0f;
            }
            else
            {
                leg.planted = false;
                if (moving)
                {
                    leg.lastSwing = direction * (advance * _motion);
                    leg.lastLift = lift;
                }
                else
                {
                    float pivot = Repeat(_pivotCycle + (leg.thigh.node == _legR.node ? 0.5f : 0f), 1f);
                    leg.lastSwing *= 1f - response * 0.5f;
                    leg.lastLift *= 1f - response * 0.5f;
                    lift = leg.lastLift + Abs(_turn) * Max(0f, Sin(pivot * 2f * PI));
                }
                sole += leg.lastSwing;
            }

            // A thick coat lifts the pelvis, leaving less horizontal reach.
            float tuck = leg.foot.IsValid ? height * 0.14f - Max(0f, _seatOffset) * scale : height * 0.033f;
            sole = Vector3.Lerp(sole, origin + forward * tuck, Sitting);
            float floor = _actorRoot.position.y;
            Vector3 normal = Vector3.up;
            if (frame.support != null && _seatTime <= 0f)
            {
                float ceiling = frame.position.y + 0.266f;
                float edge = height * 0.073f;
                const float radius = 0.0025f;
                Vector3 right = _actorRoot.right;
                float toe = frame.support(sole + forward * edge, ceiling, radius);
                float heel = frame.support(sole - forward * edge, ceiling, radius);
                float outer = frame.support(sole + right * edge, ceiling, radius);
                float inner = frame.support(sole - right * edge, ceiling, radius);
                float middle = frame.support(sole, ceiling, radius);
                floor = middle;
                // Classify by curvature. Xiasha's folded leaves
                // are continuous 45-degree slopes separated by sharp creases.
                if (Max(Abs(toe + heel - 2f * floor), Abs(outer + inner - 2f * floor)) < edge * 0.6f)
                    normal = (Vector3.up * (2f * edge) - forward * (toe - heel) - right * (outer - inner)).normalized;
                else
                {
                    float high = Max(Max(toe, heel), Max(outer, inner));
                    if (touchdown && high - floor > edge)
                    {
                        // Land on a single tread at a vertical face.
                        Vector3 toward = high == toe ? forward : high == heel ? -forward : high == outer ? right : -right;
                        sole += toward * edge;
                        leg.plant = sole;
                    }
                    floor = Max(floor, high);
                }
                if (floor < frame.position.y - 0.266f) floor = frame.position.y;
                if (!leg.planted && response < 1f)
                {
                    floor = Max(middle, Min(floor + 0.12f * reach, Lerp(leg.floor, floor, response)));
                    normal = Vector3.Lerp(leg.normal, normal, response).normalized;
                }
            }
            leg.floor = floor;
            leg.normal = normal;

            float clearance = _style == LocomotionKind.StylizedCat ? 0.34f : 0.26f;
            sole.y = floor + reach * Lerp(clearance, 0.52f, _runBlend) * lift * (1f - Sitting);
            // Include toe roll in the ankle offset. Otherwise the centre of
            // the swinging sole drifts across a riser before its probe does.
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) * _actorRoot.rotation * Quaternion.Euler(lift * 8f, 0f, 0f);
            Vector3 offset = rotation * Vector3.up * (leg.ankle.y * scale);
            return new Goal { ankle = sole + offset, rotation = rotation, floor = floor, ankleHeight = offset.y };
        }

        static float ReachLimit(in Leg leg, in Goal goal, float scale)
        {
            Vector3 gap = goal.ankle - leg.thigh.node.position;
            float r = leg.reach * scale;
            float vertical = Sqrt(Max(r * r * 0.45f, r * r - gap.x * gap.x - gap.z * gap.z));
            return gap.y + vertical;
        }

        void Solve(in Leg leg, in Goal goal, float scale, float weight)
        {
            Transform thigh = leg.thigh.node;
            Vector3 target = goal.ankle;
            Vector3 delta = target - thigh.position;
            if (!leg.foot.IsValid)
            {
                Vector3 down = thigh.rotation * Quaternion.Inverse(leg.thigh.bindBoneActorRot) * -Vector3.up;
                Vector3 projected = Vector3.Lerp(-Vector3.up, delta.normalized, 0.5f).normalized;
                Vector3 seated = _actorRoot.rotation * Quaternion.Euler(50f, 0f, 0f) * -Vector3.up;
                projected = Vector3.Lerp(projected, seated, Sitting).normalized;
                Quaternion align = Quaternion.FromToRotation(down, projected);
                thigh.rotation = Quaternion.Slerp(thigh.rotation, align * thigh.rotation, weight);
                Vector3 stride = Vector3.ClampMagnitude(delta - projected * (leg.reach * scale), leg.reach * scale * 0.56f);
                stride.y = Max(stride.y, goal.floor - thigh.position.y - projected.y * leg.reach * scale);
                float raise = _style == LocomotionKind.StylizedCat ? 0.026f : 0.05f;
                thigh.position += Vector3.Lerp(stride, Vector3.up * (_targetHeight * scale * raise), Sitting) * weight;
                return;
            }

            Transform shin = leg.shin.node, foot = leg.foot.node;
            Vector3 upper = shin.position - thigh.position;
            Vector3 lower = foot.position - shin.position;
            float a = upper.magnitude, b = lower.magnitude;
            if (a < 0.001f || b < 0.001f || delta.sqrMagnitude < 0.000001f) return;
            delta.y = Min(delta.y, -(a + b) * 0.28f);
            target = thigh.position + delta;
            float d = Clamp(delta.magnitude, Max(Abs(a - b) + 0.0001f, (a + b) * 0.54f), a + b - 0.0001f);
            float along = (a * a - b * b + d * d) / (2f * d);
            Vector3 axis = delta.normalized;
            // Project the hinge axis rather than a forward pole. A forward
            // pole would flip when the ankle passes the hip on a steep stair.
            Vector3 hinge = Vector3.ProjectOnPlane(_actorRoot.right, axis).normalized;
            Vector3 bend = Vector3.Cross(hinge, axis);
            Vector3 knee = axis * along + bend * Sqrt(Max(0f, a * a - along * along));
            Quaternion thighGoal = Quaternion.LookRotation(hinge, knee) * leg.upperAim;
            thigh.rotation = Quaternion.Slerp(thigh.rotation, thighGoal, weight);
            Quaternion shinGoal = Quaternion.LookRotation(hinge, axis * d - knee) * leg.lowerAim;
            shin.rotation = Quaternion.Slerp(shin.rotation, shinGoal, weight);
            float limit = leg.planted ? 0.56f : 0.34f;
            var correction = Vector3.ClampMagnitude(goal.ankle - foot.position, (a + b) * limit);
            correction.y = Max(correction.y, goal.floor + goal.ankleHeight - foot.position.y);
            thigh.position += correction * weight;
            foot.rotation = Quaternion.Slerp(foot.rotation, goal.rotation * leg.foot.bindBoneActorRot, weight);
        }
    }
}
