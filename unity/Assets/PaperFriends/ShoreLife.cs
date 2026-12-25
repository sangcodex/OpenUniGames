// Module responsibility: 3D Ink Lake shoreline wildlife (Mallard duck family and Koi carp)
// using runtime GLB models with procedural 3D vinyl locomotion and automatic ellipsoid fallbacks.
// Adjacent modules: Driven by CampusFriends; loads Models3D/wildlife_mallard and Models3D/wildlife_koi
// via EmbodimentBridge.GlbLoader and cleans up automatically when parent bay is destroyed.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpenCampus.DIY;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Paper;
using static CutStock;
using Object = UnityEngine.Object;

internal sealed class Mallard
{
    const string ResourceGlbPath = "Models3D/wildlife_mallard";
    const float AdultTargetHeight = 0.42f;
    const float MinDucklingHeight = 0.18f;

    readonly Transform root;
    readonly Transform visual;
    readonly Transform modelAnchor;
    readonly float phaseOffset;
    GameObject fallbackRoot;

    internal Transform Root => root;

    internal Mallard(ExploreWalkerPaper p, Transform parent, int index)
    {
        phaseOffset = index * 1.17f;
        float targetHeight = index == 0
            ? AdultTargetHeight
            : Max(MinDucklingHeight, 0.33f - 0.015f * index);
        float shadowScale = targetHeight / AdultTargetHeight;

        root = Group(parent, title: "Mallard " + index);
        p.Shade(root, 0.278f * shadowScale, 0.113f * shadowScale);

        visual = Group(root, title: "Visual");
        modelAnchor = Group(visual, title: "ModelAnchor");
        // ShoreLife forward is local +X; GLB front face is local -Z.
        // Rotating -90 deg around Y maps local -Z onto local +X.
        modelAnchor.localRotation = Quaternion.Euler(0f, -90f, 0f);

        fallbackRoot = ShoreLifeAssets.BuildMallardFallback(modelAnchor, targetHeight, index);

        TextAsset glbAsset = ShoreLifeAssets.LoadGlbAsset(ResourceGlbPath);
        if (glbAsset != null && glbAsset.bytes != null && glbAsset.bytes.Length >= DiyValidator.GlbHeaderLength)
        {
            _ = LoadModelAsync(glbAsset.bytes, targetHeight);
        }
    }

    async Task LoadModelAsync(byte[] glbBytes, float targetHeight)
    {
        GameObject loaded = null;
        try
        {
            loaded = await EmbodimentBridge.GlbLoader.LoadGlbBytesAsync(
                glbBytes,
                modelAnchor,
                targetHeight,
                applyVinylMaterial: true);

            if (!root || !modelAnchor)
            {
                ShoreLifeAssets.DestroySafe(loaded);
                return;
            }

            if (loaded != null)
            {
                ShoreLifeAssets.DestroySafe(fallbackRoot);
                fallbackRoot = null;
            }
        }
        catch (Exception ex)
        {
            ShoreLifeAssets.DestroySafe(loaded);
            Debug.LogWarning($"[ShoreLife] Failed to load Mallard GLB; retaining vinyl fallback: {ex.Message}");
        }
    }

    internal void Step(Vector3 position, float yaw, float pace, float t, float watch)
    {
        if (!root || !visual)
        {
            return;
        }

        root.localPosition = position;
        root.localEulerAngles = V(0f, yaw, 0f);

        float stride = Abs(pace);
        float excited = watch * Sin(t * 9.2f + phaseOffset);
        float roll = 8.5f * pace + 2.4f * excited;
        float pitch = 4.2f * pace - 5.2f * watch * (0.5f + 0.5f * Sin(t * 4.4f + phaseOffset));
        float lookYaw = 26f * watch + 5.5f * Sin(t * 2.1f + phaseOffset);
        float hop = 0.028f * stride + 0.011f * watch * Max(0f, Sin(t * 9.2f + phaseOffset));

        visual.localPosition = new Vector3(0f, hop, 0f);
        visual.localEulerAngles = new Vector3(roll, lookYaw, pitch);

        float stretchY = 1f + 0.036f * stride + 0.018f * Max(0f, excited);
        float squashXZ = 1f / Sqrt(stretchY);
        visual.localScale = new Vector3(squashXZ, stretchY, squashXZ);
    }
}

internal sealed class PaperCarp
{
    const string ResourceGlbPath = "Models3D/wildlife_koi";
    const float KoiTargetHeight = 0.22f;
    const float SubmergeOffsetY = -0.105f;

    readonly Transform root;
    readonly Transform visual;
    readonly Transform modelAnchor;
    readonly Transform wake;
    readonly float phaseOffset;
    GameObject fallbackRoot;

    internal Transform Root => root;

    internal PaperCarp(ExploreWalkerPaper p, Transform parent, int index)
    {
        phaseOffset = index * 0.93f;
        root = Group(parent, title: "Goldfish " + index);

        visual = Group(root, title: "Visual");
        modelAnchor = Group(visual, 0f, SubmergeOffsetY, 0f, title: "ModelAnchor");
        // ShoreLife swim forward is local +X; GLB front face is local -Z.
        // Rotating -90 deg around Y maps local -Z onto local +X.
        modelAnchor.localRotation = Quaternion.Euler(0f, -90f, 0f);

        fallbackRoot = ShoreLifeAssets.BuildKoiFallback(modelAnchor, KoiTargetHeight, index);

        p.PoolRing(Foam, V(), 0.281f, 0.171f, 0.018f, 1.76f, 2.81f, 14);
        wake = p.Print(root, "Fish wake", V(0f, 0.039f, 0f), "Cellophane");

        TextAsset glbAsset = ShoreLifeAssets.LoadGlbAsset(ResourceGlbPath);
        if (glbAsset != null && glbAsset.bytes != null && glbAsset.bytes.Length >= DiyValidator.GlbHeaderLength)
        {
            _ = LoadModelAsync(glbAsset.bytes, KoiTargetHeight);
        }
    }

    async Task LoadModelAsync(byte[] glbBytes, float targetHeight)
    {
        GameObject loaded = null;
        try
        {
            loaded = await EmbodimentBridge.GlbLoader.LoadGlbBytesAsync(
                glbBytes,
                modelAnchor,
                targetHeight,
                applyVinylMaterial: true);

            if (!root || !modelAnchor)
            {
                ShoreLifeAssets.DestroySafe(loaded);
                return;
            }

            if (loaded != null)
            {
                ShoreLifeAssets.DestroySafe(fallbackRoot);
                fallbackRoot = null;
            }
        }
        catch (Exception ex)
        {
            ShoreLifeAssets.DestroySafe(loaded);
            Debug.LogWarning($"[ShoreLife] Failed to load Koi GLB; retaining vinyl fallback: {ex.Message}");
        }
    }

    internal void Swim(Vector3 point, float t, float yaw, float watch)
    {
        if (!root || !visual)
        {
            return;
        }

        float bob = 0.013f * Sin(t * 2.3f + phaseOffset);
        root.localPosition = point + V(0f, bob, 0f);
        root.localEulerAngles = V(0f, yaw, 0f);

        float frequency = 7.6f + 3.4f * watch;
        float sway = Sin(t * frequency + phaseOffset);
        float glide = Cos(t * frequency * 0.5f + phaseOffset);

        float yawSway = sway * (11.5f + 7.5f * watch);
        float bankRoll = sway * (6.8f + 3.8f * watch);
        float pitchWave = 3.2f * glide;

        visual.localPosition = new Vector3(0f, 0.008f * glide, 0.015f * sway);
        visual.localEulerAngles = new Vector3(bankRoll, yawSway, pitchWave);

        float flex = 0.024f * Abs(sway);
        visual.localScale = new Vector3(1f + flex, 1f, 1f - flex * 0.8f);

        if (wake)
        {
            wake.localScale = Vector3.one * (1.08f + 0.21f * sway);
        }
    }
}

internal static class ShoreLifeAssets
{
    static Mesh cachedUnitSphere;
    static readonly Dictionary<string, Material> cachedVinylMaterials =
        new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticCache()
    {
        cachedUnitSphere = null;
        cachedVinylMaterials.Clear();
    }

    internal static TextAsset LoadGlbAsset(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return null;
        }

        TextAsset asset = Resources.Load<TextAsset>(resourcePath);
        if (asset != null)
        {
            return asset;
        }

        return Resources.Load<TextAsset>(resourcePath + ".glb");
    }

    internal static GameObject BuildMallardFallback(Transform parent, float targetHeight, int index)
    {
        var fallback = new GameObject("MallardFallback");
        Transform root = fallback.transform;
        root.SetParent(parent, worldPositionStays: false);
        root.localScale = Vector3.one * targetHeight;

        bool adult = index == 0;
        Material bodyMat = GetVinylMaterial(adult ? "C8AE7D" : "E9C46A");
        Material chestMat = GetVinylMaterial(adult ? "9C4B29" : "DFB154");
        Material headMat = GetVinylMaterial(adult ? "166849" : "E9C46A");
        Material billMat = GetVinylMaterial("F4A236");
        Material wingMat = GetVinylMaterial(adult ? "5674AC" : "D6A241");

        // Oriented in local -Z front space with bottom resting at y = 0 and total height = 1.0 before scaling.
        AddEllipsoid(root, "Body", bodyMat, new Vector3(0f, 0.36f, 0.05f), new Vector3(0.56f, 0.46f, 0.86f));
        AddEllipsoid(root, "Breast", chestMat, new Vector3(0f, 0.38f, -0.22f), new Vector3(0.46f, 0.40f, 0.44f));
        AddEllipsoid(root, "Head", headMat, new Vector3(0f, 0.78f, -0.26f), new Vector3(0.38f, 0.40f, 0.40f));
        AddEllipsoid(root, "Bill", billMat, new Vector3(0f, 0.72f, -0.50f), new Vector3(0.20f, 0.11f, 0.24f));
        AddEllipsoid(root, "WingL", wingMat, new Vector3(-0.27f, 0.39f, 0.08f), new Vector3(0.14f, 0.24f, 0.50f));
        AddEllipsoid(root, "WingR", wingMat, new Vector3(0.27f, 0.39f, 0.08f), new Vector3(0.14f, 0.24f, 0.50f));
        return fallback;
    }

    internal static GameObject BuildKoiFallback(Transform parent, float targetHeight, int index)
    {
        var fallback = new GameObject("KoiFallback");
        Transform root = fallback.transform;
        root.SetParent(parent, worldPositionStays: false);
        root.localScale = Vector3.one * targetHeight;

        string primaryHex = index % 3 == 0 ? "F47929" : index % 3 == 1 ? "E53C2A" : "FFAD36";
        Material bodyMat = GetVinylMaterial(primaryHex);
        Material creamMat = GetVinylMaterial("FFFBED");
        Material finMat = GetVinylMaterial("FFD246");

        // Oriented in local -Z front space with bottom at y = 0 and total height = 1.0 before scaling.
        AddEllipsoid(root, "Body", bodyMat, new Vector3(0f, 0.50f, -0.06f), new Vector3(0.58f, 0.64f, 1.38f));
        AddEllipsoid(root, "CrownPatch", creamMat, new Vector3(0f, 0.68f, -0.20f), new Vector3(0.34f, 0.30f, 0.52f));
        AddEllipsoid(root, "TailL", finMat, new Vector3(-0.14f, 0.50f, 0.76f), new Vector3(0.18f, 0.42f, 0.54f), new Vector3(0f, 18f, 0f));
        AddEllipsoid(root, "TailR", finMat, new Vector3(0.14f, 0.50f, 0.76f), new Vector3(0.18f, 0.42f, 0.54f), new Vector3(0f, -18f, 0f));
        AddEllipsoid(root, "FinL", finMat, new Vector3(-0.36f, 0.42f, -0.18f), new Vector3(0.28f, 0.08f, 0.34f), new Vector3(0f, -24f, 12f));
        AddEllipsoid(root, "FinR", finMat, new Vector3(0.36f, 0.42f, -0.18f), new Vector3(0.28f, 0.08f, 0.34f), new Vector3(0f, 24f, -12f));
        return fallback;
    }

    internal static void DestroySafe(Object target)
    {
        if (!target)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Object.Destroy(target);
        }
        else
        {
            Object.DestroyImmediate(target);
        }
    }

    static void AddEllipsoid(
        Transform parent,
        string name,
        Material material,
        Vector3 localPosition,
        Vector3 localScale,
        Vector3 localEuler = default)
    {
        var part = new GameObject(name);
        Transform t = part.transform;
        t.SetParent(parent, worldPositionStays: false);
        t.localPosition = localPosition;
        t.localRotation = Quaternion.Euler(localEuler);
        t.localScale = localScale;
        part.AddComponent<MeshFilter>().sharedMesh = GetUnitSphereMesh();
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    static Material GetVinylMaterial(string hexRgb)
    {
        if (cachedVinylMaterials.TryGetValue(hexRgb, out Material existing) && existing)
        {
            return existing;
        }

        Shader shader = Resources.Load<Shader>("VinylSurface")
            ?? Shader.Find(DiyGlbLoader.VinylShaderName)
            ?? Resources.Load<Shader>("Card")
            ?? Shader.Find("Standard");

        var mat = new Material(shader)
        {
            name = "ShoreLifeVinyl_" + hexRgb,
            enableInstancing = true
        };

        if (ColorUtility.TryParseHtmlString("#" + hexRgb, out Color color) && mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", color);
        }

        if (mat.HasProperty("_UseVertexColor"))
        {
            mat.SetFloat("_UseVertexColor", 0f);
        }

        if (mat.HasProperty("_Roughness"))
        {
            mat.SetFloat("_Roughness", 0.38f);
        }

        if (mat.HasProperty("_Subsurface"))
        {
            mat.SetFloat("_Subsurface", 0.32f);
        }

        cachedVinylMaterials[hexRgb] = mat;
        return mat;
    }

    static Mesh GetUnitSphereMesh()
    {
        if (cachedUnitSphere)
        {
            return cachedUnitSphere;
        }

        const int lonSegments = 18;
        const int latSegments = 12;
        int cols = lonSegments + 1;
        int rows = latSegments + 1;
        var vertices = new Vector3[cols * rows];
        var normals = new Vector3[vertices.Length];
        var uvs = new Vector2[vertices.Length];
        var triangles = new int[lonSegments * latSegments * 6];

        int v = 0;
        for (int lat = 0; lat <= latSegments; lat++)
        {
            float vf = (float)lat / latSegments;
            float phi = vf * PI;
            float sinPhi = Sin(phi);
            float cosPhi = Cos(phi);

            for (int lon = 0; lon <= lonSegments; lon++)
            {
                float uf = (float)lon / lonSegments;
                float theta = uf * PI * 2f;
                var normal = new Vector3(sinPhi * Cos(theta), cosPhi, sinPhi * Sin(theta));
                normals[v] = normal;
                vertices[v] = normal * 0.5f;
                uvs[v] = new Vector2(uf, vf);
                v++;
            }
        }

        int ti = 0;
        for (int lat = 0; lat < latSegments; lat++)
        {
            for (int lon = 0; lon < lonSegments; lon++)
            {
                int current = lat * cols + lon;
                int next = current + cols;

                triangles[ti++] = current;
                triangles[ti++] = current + 1;
                triangles[ti++] = next;

                triangles[ti++] = current + 1;
                triangles[ti++] = next + 1;
                triangles[ti++] = next;
            }
        }

        cachedUnitSphere = new Mesh
        {
            name = "ShoreLifeUnitSphere",
            vertices = vertices,
            normals = normals,
            uv = uvs,
            triangles = triangles
        };
        cachedUnitSphere.RecalculateBounds();
        return cachedUnitSphere;
    }
}
