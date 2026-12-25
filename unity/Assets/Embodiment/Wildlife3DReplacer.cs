// Module responsibility: Safe runtime 3D GLB visual mounting over existing PaperModel wildlife anchors
// without mutating serialized scene hierarchy, colliders, or edit-mode audit geometry.
// Adjacent modules: Used by BlackSwans, KemingFlock, and DongluSquirrels; delegates decoding to EmbodimentBridge.GlbLoader.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Attaches a normalized 3D vinyl GLB model under an existing campus wildlife anchor at runtime,
    /// hiding the legacy paper <see cref="MeshRenderer"/> surfaces only after the 3D mesh is ready so
    /// edit-mode audits and boat/branch clearance transforms stay completely intact.
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var anchor = new GameObject("SwanAnchor").transform;
    /// Wildlife3DReplacer.TryMount(
    ///     anchor,
    ///     "Models3D/wildlife_black_swan",
    ///     targetHeightMeters: 0.62f,
    ///     localOffset: Vector3.zero,
    ///     localEuler: new Vector3(0f, -90f, 0f),
    ///     paperRenderRoots: new[] { anchor });
    /// </code>
    /// </example>
    /// </summary>
    public static class Wildlife3DReplacer
    {
        /// <summary>
        /// Asynchronously loads <paramref name="resourceGlbPath"/> during Play Mode and mounts it beneath
        /// <paramref name="anchor"/>, disabling paper <see cref="MeshRenderer"/> components on
        /// <paramref name="paperRenderRoots"/> once the 3D mesh instantiates cleanly.
        /// </summary>
        public static void TryMount(
            Transform anchor,
            string resourceGlbPath,
            float targetHeightMeters,
            Vector3 localOffset,
            Vector3 localEuler,
            params Transform[] paperRenderRoots)
        {
            if (!Application.isPlaying || anchor == null || string.IsNullOrWhiteSpace(resourceGlbPath))
            {
                return;
            }

            TextAsset glbAsset = EmbodiedActor.LoadGlbTextAsset(resourceGlbPath);
            if (glbAsset == null || glbAsset.bytes == null || glbAsset.bytes.Length < 12)
            {
                return;
            }

            IGlbModelLoader loader = EmbodimentBridge.GlbLoader;
            if (loader == null)
            {
                return;
            }

            _ = MountAsync(
                anchor,
                glbAsset.bytes,
                resourceGlbPath,
                Mathf.Max(0.1f, targetHeightMeters),
                localOffset,
                localEuler,
                paperRenderRoots);
        }

        static async Task MountAsync(
            Transform anchor,
            byte[] glbBytes,
            string resourceGlbPath,
            float targetHeightMeters,
            Vector3 localOffset,
            Vector3 localEuler,
            Transform[] paperRenderRoots)
        {
            var holderGo = new GameObject("Wildlife3D_" + ExtractSlug(resourceGlbPath));
            Transform holder = holderGo.transform;
            holder.SetParent(anchor, worldPositionStays: false);
            holder.localPosition = localOffset;
            holder.localRotation = Quaternion.Euler(localEuler);
            holder.localScale = Vector3.one;
            holderGo.layer = anchor.gameObject.layer;

            try
            {
                GameObject model = await EmbodimentBridge.GlbLoader.LoadGlbBytesAsync(
                    glbBytes,
                    holder,
                    targetHeightMeters,
                    applyVinylMaterial: true);

                if (anchor == null || holder == null)
                {
                    if (model != null)
                    {
                        EmbodimentUnityObject.DestroySafe(model);
                    }
                    return;
                }

                SetLayerRecursive(holder, anchor.gameObject.layer);
                DisablePaperRenderers(paperRenderRoots, holder);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Wildlife3DReplacer] Failed to mount '{resourceGlbPath}': {ex.Message}");
                if (holderGo != null)
                {
                    EmbodimentUnityObject.DestroySafe(holderGo);
                }
            }
        }

        static void DisablePaperRenderers(Transform[] paperRoots, Transform keep3DRoot)
        {
            if (paperRoots == null || paperRoots.Length == 0)
            {
                return;
            }

            var seen = new HashSet<MeshRenderer>();
            for (int i = 0; i < paperRoots.Length; i++)
            {
                Transform root = paperRoots[i];
                if (root == null)
                {
                    continue;
                }

                MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    MeshRenderer mr = renderers[r];
                    if (mr == null || mr.transform.IsChildOf(keep3DRoot))
                    {
                        continue;
                    }

                    // Keep water ripple / wake rings visible beneath aquatic birds.
                    if (mr.name.IndexOf("Wave", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mr.name.IndexOf("Wake", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    if (seen.Add(mr))
                    {
                        mr.enabled = false;
                    }
                }
            }
        }

        static void SetLayerRecursive(Transform root, int layer)
        {
            Transform[] nodes = root.GetComponentsInChildren<Transform>(includeInactive: true);
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i].gameObject.layer = layer;
            }
        }

        static string ExtractSlug(string resourcePath)
        {
            int slash = resourcePath.LastIndexOf('/');
            return slash >= 0 && slash + 1 < resourcePath.Length
                ? resourcePath.Substring(slash + 1)
                : resourcePath;
        }
    }
}
