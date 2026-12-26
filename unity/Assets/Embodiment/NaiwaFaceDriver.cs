// Native GLB expressions continue during photo mode, when locomotion is paused.
using UnityEngine;

namespace OpenCampus.Embodiment
{
    [DisallowMultipleComponent]
    internal sealed class NaiwaFaceDriver : MonoBehaviour
    {
        // A camera sample is valid for the current frame only. No scene references
        // survive a photo session, and portrait layers outside the mask ignore it.
        static int s_PhotoFrame = -1;
        static int s_CameraMask;
        static Vector3 s_CameraPosition;
        static int s_Seed;

        internal static void PhotoCamera(Camera camera)
        {
            s_PhotoFrame = Time.frameCount;
            s_CameraMask = camera.cullingMask;
            s_CameraPosition = camera.transform.position;
        }

        internal readonly NaiwaFaceMotion Motion = new NaiwaFaceMotion(++s_Seed);
        SkinnedMeshRenderer _skin;
        Mesh _mesh;
        Transform _head;
        int[] _indices;
        float[] _scale;
        float[] _last;
        int _targetFrame = -1;
        float _influence;
        Vector3 _target;
        Quaternion _base, _written;
        bool _looking;

        internal static NaiwaFaceDriver TryBind(Transform model, Transform head)
        {
            if (model == null) return null;
            int count = NaiwaFaceMotion.Names.Length;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = skin.sharedMesh;
                if (mesh == null || mesh.blendShapeCount < count) continue;
                int[] indices = new int[count];
                float[] scale = new float[count];
                int i = 0;
                for (; i < count; i++)
                {
                    int index = mesh.GetBlendShapeIndex(NaiwaFaceMotion.Names[i]);
                    if (index < 0) break;
                    int frames = mesh.GetBlendShapeFrameCount(index);
                    if (frames < 1) break;
                    // glTFast uses a full weight of 1. Other importers often use 100.
                    float full = mesh.GetBlendShapeFrameWeight(index, frames - 1);
                    if (!(full > 0f) || float.IsInfinity(full)) break;
                    indices[i] = index;
                    scale[i] = full;
                }
                if (i != count) continue;

                var face = model.gameObject.AddComponent<NaiwaFaceDriver>();
                face._skin = skin;
                face._mesh = mesh;
                face._head = head;
                face._indices = indices;
                face._scale = scale;
                face._last = new float[count];
                for (i = 0; i < count; i++) face._last[i] = -1f;
                return face;
            }
            return null;
        }

        internal void LookAt(Vector3 point, float influence)
        {
            _target = point;
            _influence = Mathf.Clamp01(influence);
            _targetFrame = Time.frameCount;
        }

        void ReleaseLook()
        {
            // Discard our previous additive layer unless a new animation sample
            // has already replaced it. Prevent drift while the body is frozen.
            if (_looking && _head != null && _head.localRotation == _written)
                _head.localRotation = _base;
            _looking = false;
        }

        void OnDisable() => ReleaseLook();

        void LateUpdate() => Sample(Time.unscaledDeltaTime);

        internal void Sample(float seconds)
        {
            ReleaseLook();
            if (_skin == null || _skin.sharedMesh != _mesh || _mesh == null) return;

            bool photo = s_PhotoFrame == Time.frameCount && (s_CameraMask & (1 << gameObject.layer)) != 0;
            float influence = photo ? .72f : _targetFrame == Time.frameCount ? _influence : 0f;
            float x = 0f, y = 0f;
            if (influence > 0f)
            {
                Vector3 origin = _head != null ? _head.position : transform.position;
                Vector3 offset = (photo ? s_CameraPosition : _target) - origin;
                Vector3 local = transform.InverseTransformDirection(offset.normalized);
                // A character faces -Z. Avoid turning the eyes through the back of the head.
                float visible = Mathf.Clamp01(-local.z * 3f) * Mathf.Clamp01((12f - offset.magnitude) / 4f);
                x = Mathf.Clamp(1.8f * local.x, -1f, 1f) * influence * visible;
                y = Mathf.Clamp(1.8f * local.y, -1f, 1f) * influence * visible;
            }
            Motion.Step(seconds, x, y);
            if (_head != null && Mathf.Abs(Motion.GazeX) + Mathf.Abs(Motion.GazeY) > .001f)
            {
                _base = _head.localRotation;
                Quaternion delta = Quaternion.Euler(5f * Motion.GazeY, -8f * Motion.GazeX, 0f);
                Quaternion basis = transform.rotation;
                _head.rotation = basis * delta * Quaternion.Inverse(basis) * _head.rotation;
                _written = _head.localRotation;
                _looking = true;
            }
            for (int i = 0; i < _indices.Length; ++i)
            {
                float w = Motion.Weights[i];
                if (w < .0005f) w = 0f;
                if (w == _last[i] || (w > 0f && Mathf.Abs(_last[i] - w) < .0005f)) continue;
                _skin.SetBlendShapeWeight(_indices[i], w * _scale[i]);
                _last[i] = w;
            }
        }
    }
}
