// Module responsibility: Runtime 3D plaza pigeon flock that pecks peacefully on campus grounds and
// hops cheerfully aside as the player walks nearby, with zero scene serialization or colliders.
// Adjacent modules: Uses EmbodimentBridge.GlbLoader for Models3D/wildlife_pigeon; stepped by ExploreMode and CampusVisit.

using System;
using System.Threading.Tasks;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Spawns a compact, collider-free flock of 3D campus pigeons near an exploration plaza origin.
    /// Pigeons gently peck and turn in place, scattering in short grounded hops when a visitor approaches.
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// using var flock = new CampusPigeonFlock(
    ///     parent: null,
    ///     plazaOrigin: Vector3.zero,
    ///     groundSampler: (Vector3 p, out float y) => { y = 0f; return true; });
    /// flock.Step(new Vector3(5f, 0f, 5f), 0.016f);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class CampusPigeonFlock : IDisposable
    {
        public delegate bool GroundSampler(Vector3 point, out float groundY);

        const string PigeonResourcePath = "Models3D/wildlife_pigeon";
        const float PigeonHeightMeters = 0.28f;
        const float ScatterRadiusMeters = 2.6f;
        const float HomeRadiusMeters = 2.2f;

        sealed class PigeonUnit
        {
            internal Transform root;
            internal Transform visual;
            internal Vector3 homePos;
            internal Vector3 pos;
            internal Vector3 vel;
            internal float yaw;
            internal float phase;
            internal float hopTimer;
        }

        readonly Transform m_Container;
        readonly GroundSampler m_GroundSampler;
        readonly PigeonUnit[] m_Birds;
        float m_Clock;
        bool m_Disposed;

        public bool HasLoadedAssets { get; private set; }

        public CampusPigeonFlock(
            Transform parent,
            Vector3 plazaOrigin,
            GroundSampler groundSampler,
            int count = 3)
        {
            m_GroundSampler = groundSampler;
            int clampedCount = Mathf.Clamp(count, 1, 6);

            var containerGo = new GameObject("CampusPigeonFlock3D");
            m_Container = containerGo.transform;
            if (parent != null)
            {
                m_Container.SetParent(parent, worldPositionStays: false);
                containerGo.layer = parent.gameObject.layer;
            }

            m_Birds = new PigeonUnit[clampedCount];

            TextAsset glb = EmbodiedActor.LoadGlbTextAsset(PigeonResourcePath);
            if (!Application.isPlaying || glb == null || glb.bytes == null || glb.bytes.Length < 12 ||
                EmbodimentBridge.GlbLoader == null)
            {
                return;
            }

            for (int i = 0; i < clampedCount; i++)
            {
                float angle = (i / (float)clampedCount) * Mathf.PI * 2f + 0.55f;
                float radius = 1.65f + (i % 2) * 0.65f;
                Vector3 candidate = plazaOrigin + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (m_GroundSampler != null && m_GroundSampler(candidate, out float y))
                {
                    candidate.y = y;
                }
                else
                {
                    candidate.y = plazaOrigin.y;
                }

                var birdGo = new GameObject($"Pigeon3D_{i}");
                birdGo.layer = containerGo.layer;
                Transform root = birdGo.transform;
                root.SetParent(m_Container, worldPositionStays: false);
                root.position = candidate;

                var visualGo = new GameObject("Visual");
                visualGo.layer = containerGo.layer;
                Transform visual = visualGo.transform;
                visual.SetParent(root, worldPositionStays: false);

                var unit = new PigeonUnit
                {
                    root = root,
                    visual = visual,
                    homePos = candidate,
                    pos = candidate,
                    yaw = (angle * Mathf.Rad2Deg + 150f) % 360f,
                    phase = i * 2.17f
                };
                m_Birds[i] = unit;
                _ = LoadBirdAsync(unit, glb.bytes, containerGo.layer, 0.94f + 0.06f * (i % 2));
            }
        }

        async Task LoadBirdAsync(PigeonUnit unit, byte[] bytes, int layer, float scaleFactor)
        {
            try
            {
                GameObject model = await EmbodimentBridge.GlbLoader.LoadGlbBytesAsync(
                    bytes,
                    unit.visual,
                    PigeonHeightMeters * scaleFactor,
                    applyVinylMaterial: true);

                if (m_Disposed || unit.visual == null)
                {
                    if (model != null)
                    {
                        EmbodimentUnityObject.DestroySafe(model);
                    }
                    return;
                }

                Transform[] nodes = model.GetComponentsInChildren<Transform>(includeInactive: true);
                for (int i = 0; i < nodes.Length; i++)
                {
                    nodes[i].gameObject.layer = layer;
                }

                HasLoadedAssets = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CampusPigeonFlock] Failed to load pigeon GLB: {ex.Message}");
            }
        }

        public void Step(Vector3 playerPos, float dt)
        {
            if (m_Disposed || dt <= 0f || m_Birds == null)
            {
                return;
            }

            m_Clock += dt;
            for (int i = 0; i < m_Birds.Length; i++)
            {
                PigeonUnit b = m_Birds[i];
                if (b == null || b.root == null)
                {
                    continue;
                }

                Vector3 fromPlayer = b.pos - playerPos;
                fromPlayer.y = 0f;
                float dist = fromPlayer.magnitude;

                Vector3 desiredVel = Vector3.zero;
                if (dist < ScatterRadiusMeters && dist > 0.001f)
                {
                    Vector3 away = fromPlayer / dist;
                    float urgency = Mathf.InverseLerp(ScatterRadiusMeters, 0.7f, dist);
                    desiredVel = away * (1.35f + 1.15f * urgency);
                    b.hopTimer = Mathf.Max(b.hopTimer, 0.35f);
                }
                else
                {
                    Vector3 toHome = b.homePos - b.pos;
                    toHome.y = 0f;
                    float homeDist = toHome.magnitude;
                    if (homeDist > HomeRadiusMeters)
                    {
                        desiredVel = (toHome / homeDist) * 0.75f;
                    }
                }

                b.vel = Vector3.Lerp(b.vel, desiredVel, 1f - Mathf.Exp(-dt * 6f));
                float speed = b.vel.magnitude;
                if (speed > 0.04f)
                {
                    Vector3 next = b.pos + b.vel * dt;
                    float nextY = next.y;
                    if (m_GroundSampler == null || m_GroundSampler(next, out nextY))
                    {
                        next.y = nextY;
                        b.pos = next;
                    }

                    // Local -Z is front face in OpenCampus convention.
                    float targetYaw = Mathf.Atan2(-b.vel.x, -b.vel.z) * Mathf.Rad2Deg;
                    b.yaw = Mathf.LerpAngle(b.yaw, targetYaw, 1f - Mathf.Exp(-dt * 10f));
                }

                b.hopTimer = Mathf.Max(0f, b.hopTimer - dt);
                float t = m_Clock + b.phase;
                float hopArc = speed > 0.15f || b.hopTimer > 0f
                    ? Mathf.Abs(Mathf.Sin(t * 11f)) * Mathf.Clamp01(speed * 0.75f + b.hopTimer) * 0.14f
                    : 0f;
                float peckPitch = speed < 0.08f
                    ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.1f)), 6f) * 24f
                    : -8f * Mathf.Clamp01(speed);
                float waddleRoll = speed > 0.08f ? Mathf.Sin(t * 11f) * 7f : Mathf.Sin(t * 1.4f) * 1.5f;

                b.root.position = b.pos + Vector3.up * hopArc;
                b.root.rotation = Quaternion.Euler(0f, b.yaw, 0f);
                if (b.visual != null)
                {
                    b.visual.localRotation = Quaternion.Euler(peckPitch, 0f, waddleRoll);
                }
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            if (m_Container != null)
            {
                EmbodimentUnityObject.DestroySafe(m_Container.gameObject);
            }
        }
    }
}
