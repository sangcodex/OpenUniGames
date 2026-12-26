using UnityEngine;
using static UnityEngine.Mathf;

namespace OpenCampus.Embodiment
{
    public sealed partial class CreatureLocomotion3D
    {
        float _turn, _pivotCycle, _seatTime;
        Vector3 _seatPoint, _photo;
        float _seatYaw;
        float Sitting => SmoothStep(0f, 1f, _seatTime);
        internal float SeatProgress => Sitting;

        // Four authored keys per step. The opposite step mirrors them, so the loop
        // closes with the same value and tangent even if dt spans several keys.
        static float Track(float cycle, float contact, float load, float pass, float reach)
        {
            float t = Repeat(cycle, 0.5f) * 8f;
            float value = t < 1f ? SmoothStep(contact, load, t) :
                          t < 2f ? SmoothStep(load, pass, t - 1f) :
                          t < 3f ? SmoothStep(pass, reach, t - 2f) :
                                   SmoothStep(reach, -contact, t - 3f);
            return cycle < 0.5f ? value : -value;
        }

        void PlaceRoot(in ActorPoseFrame frame, float dt, bool snap, float yaw)
        {
            Vector3 position = frame.position + Vector3.up * frame.air;
            if (frame.seat.HasValue)
            {
                _seatPoint = frame.seat.Value;
                _seatYaw = frame.seatYaw;
            }

            float desired = frame.seat.HasValue ? 1f : 0f;
            _seatTime = snap ? desired : MoveTowards(_seatTime, desired, dt * 3.6f);
            if (_seatTime > 0f)
            {
                // Approach from above so the knees clear the lip of the cushion.
                position = Vector3.Lerp(position, _seatPoint, Sitting);
                position.y += Sin(PI * Sitting) * _targetHeight * 0.1f;
                yaw += DeltaAngle(yaw, _seatYaw) * Sitting;
            }
            _actorRoot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        void LayerMotion(in ActorPoseFrame frame, float dt, bool snap, float desiredMotion, float turned,
            float walk, float cycle, ref Vector3 offset, ref Quaternion pelvis, ref Quaternion chest,
            ref Quaternion head, ref Quaternion left, ref Quaternion right, ref Quaternion elbowL, ref Quaternion elbowR)
        {
            // Load before pushing off, then brake on the opposite side of the step.
            float brake = _motion - desiredMotion;
            float tilt = brake * 8f;
            float pivot = desiredMotion == 0f && !frame.riding ? Clamp(turned / (dt * 300f), -1f, 1f) : 0f;
            _turn = snap ? 0f : Lerp(_turn, pivot, 1f - Exp(-18f * dt));
            if (pivot != 0f) _pivotCycle = Repeat(_pivotCycle + Abs(turned) / 145f, 1f);

            float idle = SmoothStep(0f, 1f, _restTime * 2f) * (1f - Sitting) * (1f - frame.seated);
            float shift = Track(Repeat(_time / 6.4f, 1f), 0f, 0.46f, 1f, 0.82f) * idle;
            float step = Repeat(cycle * 2f, 1f);
            float load = step < 0.23f ? SmoothStep(0f, 1f, step / 0.23f) :
                                         SmoothStep(1f, 0f, (step - 0.23f) / 0.46f);
            float rise = SmoothStep(0f, 1f, step * 2f) * SmoothStep(1f, 0f, step * 2f - 1f);
            float sway = _style == LocomotionKind.BipedWaddle ? 0.023f : 0.012f;
            offset.x += _targetHeight * (sway * shift - _turn * 0.01f);
            offset.y = _targetHeight * ((rise * Lerp(0.009f, 0.032f, _runBlend) - load * 0.013f) * walk
                       - Abs(brake) * 0.014f) + offset.y * 0.15f;
            pelvis *= Quaternion.Euler(tilt, _turn * 9f, shift * 1.3f);
            chest *= Quaternion.Euler(-tilt * 0.6f, _turn * 12f, shift * -2.6f);
            head *= Quaternion.Euler(-tilt * 0.4f, _turn * 8f + shift * 4f, shift * 2f);

            if (Sitting > 0f)
            {
                offset = Vector3.Lerp(offset, Vector3.zero, Sitting);
                pelvis = Quaternion.Slerp(pelvis, Quaternion.identity, Sitting);
                chest = Quaternion.Slerp(chest, Quaternion.Euler(-5f, 0f, 0f), Sitting);
                left = Quaternion.Slerp(left, Quaternion.Euler(48f, 18f, -14f), Sitting);
                right = Quaternion.Slerp(right, Quaternion.Euler(48f, -18f, 14f), Sitting);
                elbowL = Quaternion.Slerp(elbowL, Quaternion.Euler(36f, -8f, -10f), Sitting);
                elbowR = Quaternion.Slerp(elbowR, Quaternion.Euler(36f, 8f, 10f), Sitting);
            }

            // Wave, open arms, and a group cheer. Cross-fade all three weights so
            // a second click can interrupt the first transition without a pop.
            Vector3 pose = frame.photoPose switch
            {
                1 => Vector3.right,
                2 => Vector3.up,
                3 => Vector3.forward,
                _ => Vector3.zero
            };
            _photo = snap ? pose : Vector3.Lerp(_photo, pose, 1f - Exp(-16f * dt));
            if (_photo.sqrMagnitude < 0.000001f) return;
            float wave = _photo.x, open = _photo.y, cheer = _photo.z;
            float spread = 58f * open + 98f * cheer;
            chest *= Quaternion.Euler(-open * 5f, 12f * wave, 8f * open);
            head *= Quaternion.Euler(9f * cheer, -14f * wave, wave * 12f - open * 16f);
            left *= Quaternion.Euler(wave * 16f + cheer * 14f, 0f, spread);
            right *= Quaternion.Euler(wave * 32f + cheer * 14f, 0f, -spread - wave * 92f);
            elbowL *= Quaternion.Euler(20f * cheer, 0f, 12f * cheer);
            elbowR *= Quaternion.Euler(20f * cheer + 18f * wave, 0f, -12f * cheer - 32f * wave);
        }
    }
}
