using System.Collections.Generic;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    // Each pivot has one permitted swing plane. Sample a point offset from the
    // joint so that turns and animated parents drive it as well as translation.
    internal sealed class AccessoryMotion
    {
        sealed class Pivot
        {
            internal Transform node;
            internal Quaternion pose, restOffset;
            internal Vector3 axis, tip, lastPoint, lastVelocity;
            internal float limit, frequency, angle, angularSpeed;
            internal bool started;
        }

        // A socket alone slides over soft skin during a torso twist. Sample
        // the few bind-space influences measured at the attachment point.
        sealed class Contact
        {
            readonly (Transform joint, Vector3 point, Quaternion orientation, float weight)[] _samples;

            internal Contact(Transform model, Transform[] nodes, Transform socket,
                Vector3 offset, AccessoryFit.Influence[] weights)
            {
                Vector3 bindPoint = socket.position + model.TransformVector(offset);
                int count = weights?.Length ?? 0;
                _samples = new (Transform, Vector3, Quaternion, float)[Mathf.Max(count, 1)];
                for (int i = 0; i < _samples.Length; i++)
                {
                    Transform joint = socket;
                    if (count > 0)
                    {
                        string name = weights[i].joint;
                        joint = System.Array.Find(nodes, t => t.name == name) ?? socket;
                    }
                    _samples[i] = (joint, joint.InverseTransformPoint(bindPoint),
                        Quaternion.Inverse(joint.rotation) * model.rotation, count > 0 ? weights[i].weight : 1f);
                }
            }

            internal void Resolve(out Vector3 position, out Quaternion rotation)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                float total = 0f;
                foreach (var sample in _samples)
                {
                    total += sample.weight;
                    position += sample.joint.TransformPoint(sample.point) * sample.weight;
                    rotation = Quaternion.Slerp(rotation, sample.joint.rotation * sample.orientation,
                        sample.weight / total);
                }
                position /= total;
            }
        }

        readonly List<Pivot> _pivots = new(8);
        readonly Transform _model;
        readonly float _height;
        readonly Contact _grip, _back;
        readonly Quaternion _signAngle, _raisedAngle, _packAngle;
        readonly Vector3 _handle, _gripOffset, _seatedOffset;
        readonly bool _flank, _articulated;
        Transform _sign, _pack;
        Vector3 _packScale;

        internal AccessoryMotion(Transform model, float height, AccessoryFit fit,
            Transform[] nodes, Transform back, Transform hand)
        {
            _model = model;
            _height = height;
            _flank = fit.flank;
            _articulated = fit.rig == "CampusRig";
            _signAngle = Quaternion.Euler(fit.sign.euler);
            _raisedAngle = Quaternion.Euler(fit.raisedSign.sqrMagnitude > 0f
                ? fit.raisedSign : new Vector3(-28f, -8f, -68f));
            _handle = Vector3.up * (height * fit.sign.size * (_flank ? .038f : .119f));
            _gripOffset = fit.sign.offset * height + _signAngle * _handle;
            _grip = new Contact(model, nodes, hand, _gripOffset, fit.sign.contact);
            _back = new Contact(model, nodes, back, fit.backpack.offset * height, fit.backpack.contact);
            _packAngle = Quaternion.Euler(fit.backpack.euler);
            _seatedOffset = new Vector3(0f, .025f, fit.seatedDepth) * height;
        }

        internal void Track(Transform node, Vector3 axis, Vector3 tip, float limit, float frequency,
            bool fromBindPose = false, Vector3 restEuler = default)
        {
            // Props may arrive asynchronously, mid-emote. Their swing axes
            // already belong to the parent and must follow its animated pose.
            Quaternion parentFromModel = fromBindPose
                ? Quaternion.Inverse(node.parent.rotation) * _model.rotation
                : Quaternion.identity;
            _pivots.Add(new Pivot
            {
                node = node, pose = node.localRotation,
                axis = parentFromModel * axis.normalized, tip = parentFromModel * tip,
                // Keep a long tail clear of the torso even in a deep backbend.
                restOffset = restEuler.sqrMagnitude > 0f
                    ? parentFromModel * Quaternion.Euler(restEuler) * Quaternion.Inverse(parentFromModel)
                    : Quaternion.identity,
                limit = limit, frequency = frequency
            });
        }

        internal void HoldSign(Transform sign) => _sign = sign;

        internal void WearPack(Transform pack)
        {
            _pack = pack;
            _packScale = pack.localScale;
        }

        internal void Restore()
        {
            // Undo only our previous layer before locomotion writes this frame.
            for (int i = _pivots.Count - 1; i >= 0; --i)
            {
                Pivot p = _pivots[i];
                if (p.node == null) _pivots.RemoveAt(i);
                else p.node.localRotation = p.pose;
            }
        }

        internal void Step(float dt, float seated)
        {
            if (_sign != null)
            {
                _grip.Resolve(out Vector3 point, out Quaternion wrist);
                Quaternion hold = wrist * _signAngle;
                if (!_flank)
                {
                    // Turn the board away from the cheek as the hand rises.
                    float lift = Mathf.Clamp01((_model.InverseTransformPoint(point).y / _height - .30f) / .20f);
                    hold = Quaternion.RotateTowards(_model.rotation * _signAngle, hold, 16f);
                    hold = Quaternion.Slerp(hold, _model.rotation * _raisedAngle, lift);
                    if (_articulated)
                    {
                        Vector3 outside = _sign.parent.position + _model.TransformVector(_gripOffset);
                        point = Vector3.Lerp(point, outside, lift * .5f);
                    }
                }
                _sign.rotation = hold;
                _sign.position = point - _sign.TransformVector(_handle);
            }
            if (_pack != null)
            {
                _back.Resolve(out Vector3 point, out Quaternion facing);
                float sit = Mathf.SmoothStep(0f, 1f, seated);
                _pack.rotation = facing * _packAngle;
                _pack.position = point + facing * _seatedOffset * (_model.lossyScale.y * sit);
                _pack.localScale = Vector3.Scale(_packScale, new Vector3(1f, 1f, 1f - .42f * sit));
            }

            float height = Mathf.Max(.01f, _height * Mathf.Abs(_model.lossyScale.y));
            bool reset = !float.IsFinite(dt) || dt <= .0001f || dt > .1f;
            int steps = reset ? 1 : Mathf.CeilToInt(dt * 120f);
            foreach (Pivot p in _pivots)
            {
                Transform node = p.node;
                if (node == null) continue;
                p.pose = node.localRotation;
                Quaternion parent = node.parent.rotation;
                Vector3 point = node.position + parent * p.tip * height;
                Vector3 travel = point - p.lastPoint;
                p.lastPoint = point;
                if (!p.started || reset || travel.sqrMagnitude > .25f * height * height)
                {
                    p.started = true;
                    p.angle = p.angularSpeed = 0f;
                    p.lastVelocity = Vector3.zero;
                    node.localRotation = p.restOffset * p.pose;
                    continue;
                }

                Vector3 velocity = travel / dt;
                Vector3 acceleration = (velocity - p.lastVelocity) / (dt * height);
                p.lastVelocity = velocity;
                Vector3 tangent = parent * Vector3.Cross(p.axis, p.tip).normalized;
                float target = Mathf.Clamp(-.36f * Vector3.Dot(acceleration, tangent), -p.limit, p.limit);
                float h = dt / steps;
                for (int i = 0; i < steps; ++i)
                {
                    float force = p.frequency * (p.frequency * (target - p.angle) - 1.34f * p.angularSpeed);
                    p.angularSpeed = Mathf.Clamp(p.angularSpeed + h * force, -300f, 300f);
                    p.angle = Mathf.Clamp(p.angle + h * p.angularSpeed, -p.limit, p.limit);
                }
                node.localRotation = p.restOffset * Quaternion.AngleAxis(p.angle, p.axis) * p.pose;
            }
        }
    }
}
