// Module responsibility: Runtime binary GLB 2.0 loading via glTFast, bounds/height normalization, triangle budget enforcement, vinyl material conversion, and deterministic asset disposal.
// Adjacent modules: Implements OpenCampus.Embodiment.IGlbModelLoader; consumed by EmbodiedActor, ActorSockets, and DiyPropPlacer.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using GLTFast;
using GLTFast.Loading;
using GLTFast.Logging;
using GLTFast.Materials;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Runtime binary GLB 2.0 model loader backed by <see cref="GltfImport"/>.
    /// Normalizes every instantiated model under a <c>ModelNormalized</c> child (uniformly scaled to
    /// <c>targetHeightMeters</c>, centered at X/Z = 0, bottom resting at local Y = 0), enforces triangle
    /// budgets, optionally swaps materials to <c>OpenCampus/VinylSurface</c>, and tracks <see cref="GltfImport"/>
    /// plus created <see cref="Material"/> instances for deterministic cleanup on destroy or dispose.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    /// using UnityEngine;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// using var loader = new DiyGlbLoader(config);
    /// GameObject prop = await loader.LoadGlbFileAsync(
    ///     "/path/to/prop.glb",
    ///     parent: null,
    ///     targetHeightMeters: 0.85f,
    ///     maxTriangles: config.maxPropTriangles,
    ///     applyVinylMaterial: true);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyGlbLoader : IGlbModelLoader, IDisposable
    {
        public const string NormalizedChildName = "ModelNormalized";
        public const string VinylShaderName = "OpenCampus/VinylSurface";

        static readonly string[] MainTexCandidateProps = { "_BaseColorTexture", "baseColorTexture", "_MainTex" };
        static readonly string[] ColorCandidateProps = { "_BaseColorFactor", "baseColorFactor", "_Color" };
        static readonly string[] NormalCandidateProps = { "_NormalTexture", "normalTexture", "_BumpMap" };
        static readonly string[] NormalScaleCandidateProps = { "normalTexture_scale", "_BumpScale" };

        static readonly StringComparer PathComparer =
            System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux)
                ? StringComparer.Ordinal
                : StringComparer.OrdinalIgnoreCase;

        readonly DiyConfig m_Config;
        readonly IDeferAgent m_DeferAgent;
        readonly VinylMaterialGenerator m_VinylMaterialGenerator = new VinylMaterialGenerator();
        readonly List<LoadedInstanceRecord> m_Records = new List<LoadedInstanceRecord>();
        readonly Dictionary<string, float> m_FileYawOffsets = new Dictionary<string, float>(PathComparer);
        readonly Dictionary<string, DiyPackageKind> m_FileKinds = new Dictionary<string, DiyPackageKind>(PathComparer);
        bool m_Disposed;

        public int ActiveInstanceCount => m_Records.Count;

        /// <summary>Validate local/generated avatar bytes before installing a DIY package.</summary>
        public static bool TryValidateAvatar(byte[] glb, out AvatarImportReport report, int maxTriangles = 65000) =>
            AvatarGeometry.TryValidate(glb, out report, maxTriangles);

        // A local GLB must never trigger a follow-up request, including through
        // a glTF extension or a later change to glTFast's loading behavior.
        sealed class EmbeddedOnly : IDownloadProvider
        {
            public static readonly EmbeddedOnly Instance = new EmbeddedOnly();
            public Task<IDownload> Request(Uri url) =>
                throw new InvalidDataException("External GLB resources are disabled.");
            public Task<ITextureDownload> RequestTexture(Uri url, bool nonReadable) =>
                throw new InvalidDataException("External GLB textures are disabled.");
        }

        public DiyGlbLoader(DiyConfig config = null, IDeferAgent deferAgent = null)
        {
            m_Config = config;
            m_DeferAgent = deferAgent ?? new UninterruptedDeferAgent();
        }

        public void SetFileYawOffset(string absolutePath, float yawDegrees)
        {
            if (string.IsNullOrWhiteSpace(absolutePath))
            {
                return;
            }

            string fullPath = Path.GetFullPath(absolutePath);
            if (!float.IsFinite(yawDegrees)) throw new ArgumentOutOfRangeException(nameof(yawDegrees));
            if (Mathf.Abs(yawDegrees) <= 0.001f)
            {
                m_FileYawOffsets.Remove(fullPath);
            }
            else
            {
                m_FileYawOffsets[fullPath] = yawDegrees;
            }
        }

        public void ApplyScanYawOffsets(DiyScanResult scanResult)
        {
            if (scanResult == null)
            {
                return;
            }

            m_FileYawOffsets.Clear();
            m_FileKinds.Clear();
            IReadOnlyList<DiyPackageReport> reports = scanResult.AllReports;
            for (int i = 0; i < reports.Count; i++)
            {
                DiyPackageReport report = reports[i];
                if (report != null && report.isValid && !string.IsNullOrEmpty(report.glbAbsolutePath))
                {
                    string path = Path.GetFullPath(report.glbAbsolutePath);
                    m_FileKinds[path] = report.kind;
                    SetFileYawOffset(path, report.yawDegrees);
                }
            }
        }

        public async Task<GameObject> LoadGlbBytesAsync(
            byte[] glbBytes,
            Transform parent,
            float targetHeightMeters,
            bool applyVinylMaterial)
        {
            ThrowIfDisposed();

            if (glbBytes == null || glbBytes.Length == 0)
            {
                throw new InvalidDataException("GLB byte buffer is null or empty.");
            }

            if (m_Config != null && glbBytes.LongLength > m_Config.maxFileBytes)
            {
                throw new InvalidDataException(
                    $"GLB byte buffer length ({glbBytes.Length}) exceeds configured limit ({m_Config.maxFileBytes}).");
            }

            if (!DiyValidator.TryValidateGlbBytesHeader(glbBytes, m_Config?.errors, out string headerError))
            {
                throw new InvalidDataException(headerError);
            }

            ValidateTargetHeight(targetHeightMeters);

            return await LoadAndNormalizeAsync(
                glbBytes,
                baseUri: null,
                instanceName: "GlbBytesModel",
                parent: parent,
                targetHeightMeters: targetHeightMeters,
                maxTriangles: 0,
                yawOffsetDegrees: 0f,
                applyVinylMaterial: applyVinylMaterial);
        }

        public async Task<GameObject> LoadGlbFileAsync(
            string absolutePath,
            Transform parent,
            float targetHeightMeters,
            int maxTriangles,
            bool applyVinylMaterial,
            bool? expectAvatar = null)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(absolutePath))
            {
                throw new ArgumentException("GLB file path must not be empty.", nameof(absolutePath));
            }

            string fullPath = Path.GetFullPath(absolutePath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"GLB file was not found at '{fullPath}'.", fullPath);
            }

            var fileInfo = new FileInfo(fullPath);
            if (fileInfo.Length <= 0)
            {
                throw new InvalidDataException($"GLB file '{fullPath}' is empty.");
            }

            if (m_Config != null && fileInfo.Length > m_Config.maxFileBytes)
            {
                throw new InvalidDataException(
                    $"GLB file '{fullPath}' size ({fileInfo.Length} bytes) exceeds limit ({m_Config.maxFileBytes} bytes).");
            }

            if (!DiyValidator.TryValidateGlbFileHeader(fullPath, fileInfo.Length, m_Config?.errors, out string headerError))
            {
                throw new InvalidDataException(headerError);
            }

            ValidateTargetHeight(targetHeightMeters);

            byte[] glbBytes = await File.ReadAllBytesAsync(fullPath);
            bool known = m_FileKinds.TryGetValue(fullPath, out var kind);
            bool validateAvatar = expectAvatar ?? (!known || kind == DiyPackageKind.Avatar);
            AvatarImportReport avatar = null;
            if (validateAvatar)
            {
                // Validate the actual bytes again. A file may change after the last scan.
                int budget = maxTriangles > 0 ? maxTriangles : m_Config?.maxAvatarTriangles ?? 65000;
                if (!AvatarGeometry.TryValidate(glbBytes, out var candidate, budget, allowDegenerateFaces: true))
                    throw new InvalidDataException(candidate.Error);
                if (expectAvatar == true || known || candidate.HasSkin || candidate.Format != "glTF 2.0" ||
                    fullPath.EndsWith(".vrm", StringComparison.OrdinalIgnoreCase))
                    avatar = candidate;
            }
            m_FileYawOffsets.TryGetValue(fullPath, out float yawOffset);
            string baseName = Path.GetFileNameWithoutExtension(fullPath);
            string rootName = string.IsNullOrWhiteSpace(baseName) ? "DiyGlbModel" : "DiyGlb_" + baseName;

            return await LoadAndNormalizeAsync(
                glbBytes,
                baseUri: new Uri(fullPath),
                instanceName: rootName,
                parent: parent,
                targetHeightMeters: targetHeightMeters,
                maxTriangles: maxTriangles,
                yawOffsetDegrees: yawOffset,
                applyVinylMaterial: applyVinylMaterial,
                avatar: avatar);
        }

        async Task<GameObject> LoadAndNormalizeAsync(
            byte[] glbBytes,
            Uri baseUri,
            string instanceName,
            Transform parent,
            float targetHeightMeters,
            int maxTriangles,
            float yawOffsetDegrees,
            bool applyVinylMaterial,
            AvatarImportReport avatar = null)
        {
            var logger = new CollectingLogger();
            IMaterialGenerator matGen = applyVinylMaterial ? m_VinylMaterialGenerator : null;
            var gltf = new GltfImport(EmbeddedOnly.Instance, m_DeferAgent, matGen, logger);
            var importSettings = new ImportSettings
            {
                GenerateMipMaps = true,
                AnisotropicFilterLevel = 2,
                NodeNameMethod = GLTFast.NameImportMethod.OriginalUnique
            };
            if (avatar != null) importSettings.AnimationMethod = AnimationMethod.None;

            GameObject rootGo = null;
            List<Material> ownedMaterials = null;

            try
            {
                bool loaded = await gltf.Load(glbBytes, baseUri, importSettings);
                if (!loaded)
                {
                    string diagnostics = FormatLoggerDiagnostics(logger);
                    gltf.Dispose();
                    throw new InvalidDataException($"glTFast failed to load GLB '{instanceName}': {diagnostics}");
                }

                ThrowIfDisposed();

                rootGo = new GameObject(instanceName);
                rootGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                rootGo.transform.localScale = Vector3.one;

                var normalizedGo = new GameObject(NormalizedChildName);
                Transform normalizedTransform = normalizedGo.transform;
                normalizedTransform.SetParent(rootGo.transform, worldPositionStays: false);
                normalizedTransform.localPosition = Vector3.zero;
                normalizedTransform.localRotation = Mathf.Abs(yawOffsetDegrees) > 0.001f
                    ? Quaternion.Euler(0f, yawOffsetDegrees, 0f)
                    : Quaternion.identity;
                normalizedTransform.localScale = Vector3.one;

                var instantiator = new GameObjectInstantiator(gltf, normalizedTransform, logger,
                    avatar == null ? null : new InstantiationSettings { Mask = GLTFast.ComponentType.Mesh });
                ImportedAvatarRig rig = null;
                if (avatar != null)
                {
                    rig = rootGo.AddComponent<ImportedAvatarRig>();
                    rig.TrackNodes(instantiator, avatar);
                }
                bool instantiated = gltf.DefaultSceneIndex.HasValue
                    ? await gltf.InstantiateMainSceneAsync(instantiator)
                    : (gltf.SceneCount > 0 && await gltf.InstantiateSceneAsync(instantiator, 0));

                if (!instantiated)
                {
                    string diagnostics = FormatLoggerDiagnostics(logger);
                    DestroyUnityObject(rootGo);
                    rootGo = null;
                    gltf.Dispose();
                    throw new InvalidDataException($"glTFast failed to instantiate GLB '{instanceName}': {diagnostics}");
                }

                if (rig != null)
                {
                    if (logger.Count > 0)
                    {
                        foreach (LogItem item in logger.Items)
                            if (item.Type == LogType.Error || item.Type == LogType.Warning)
                                avatar.Warn($"glTFast reported {item.Code}.");
                    }
                    rig.NormalizePose(normalizedTransform, yawOffsetDegrees);
                }
                int totalTriangles = MeasureTrianglesAndBounds(normalizedTransform, out Bounds combinedBounds,
                                                               out bool hasGeometry, rig != null);
                if (maxTriangles > 0 && totalTriangles > maxTriangles)
                {
                    DestroyUnityObject(rootGo);
                    rootGo = null;
                    gltf.Dispose();
                    throw new InvalidDataException(
                        $"GLB '{instanceName}' triangle count ({totalTriangles}) exceeds maximum limit ({maxTriangles}).");
                }

                if (!hasGeometry || !float.IsFinite(combinedBounds.size.sqrMagnitude) ||
                    !float.IsFinite(combinedBounds.center.sqrMagnitude) || combinedBounds.size.y <= 1e-5f)
                {
                    DestroyUnityObject(rootGo);
                    rootGo = null;
                    gltf.Dispose();
                    throw new InvalidDataException(
                        $"GLB '{instanceName}' contains no renderable 3D mesh geometry or has zero Y height.");
                }

                float uniformScale = targetHeightMeters / combinedBounds.size.y;
                normalizedTransform.localScale = new Vector3(uniformScale, uniformScale, uniformScale);
                normalizedTransform.localPosition = new Vector3(
                    -combinedBounds.center.x * uniformScale,
                    -combinedBounds.min.y * uniformScale,
                    -combinedBounds.center.z * uniformScale);

                ownedMaterials = new List<Material>();
                if (applyVinylMaterial)
                {
                    ApplyVinylVertexColors(normalizedTransform);
                }

                var record = new LoadedInstanceRecord(this, rootGo, gltf, ownedMaterials);
                m_Records.Add(record);

                var tracker = rootGo.AddComponent<DiyGlbInstanceTracker>();
                tracker.Bind(record);

                if (parent != null)
                {
                    rootGo.transform.SetParent(parent, worldPositionStays: false);
                    rootGo.transform.localPosition = Vector3.zero;
                    rootGo.transform.localRotation = Quaternion.identity;
                    rootGo.transform.localScale = Vector3.one;
                }

                return rootGo;
            }
            catch
            {
                if (ownedMaterials != null)
                {
                    for (int i = 0; i < ownedMaterials.Count; i++)
                    {
                        DestroyUnityObject(ownedMaterials[i]);
                    }
                }

                if (rootGo != null)
                {
                    DestroyUnityObject(rootGo);
                }

                gltf.Dispose();
                throw;
            }
        }

        static int MeasureTrianglesAndBounds(Transform hierarchyRoot, out Bounds combinedBounds, out bool hasBounds, bool exact)
        {
            combinedBounds = default;
            hasBounds = false;
            int totalTriangles = 0;
            var vertices = exact ? new List<Vector3>() : null;

            SkinnedMeshRenderer[] skinnedRenderers = hierarchyRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                SkinnedMeshRenderer smr = skinnedRenderers[i];
                if (smr == null || smr.sharedMesh == null)
                {
                    continue;
                }

                smr.updateWhenOffscreen = true;
                totalTriangles += CountMeshTriangles(smr.sharedMesh);

                var bakedMesh = new Mesh();
                try
                {
                    smr.BakeMesh(bakedMesh, useScale: false);
                    if (bakedMesh.vertexCount > 0)
                    {
                        bakedMesh.RecalculateBounds();
                        Matrix4x4 worldNoScale = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        MeasureMesh(ref combinedBounds, ref hasBounds, bakedMesh, worldNoScale, vertices);
                    }
                    else
                    {
                        EncapsulateTransformedBounds(ref combinedBounds, ref hasBounds, smr.sharedMesh.bounds, smr.transform.localToWorldMatrix);
                    }
                }
                finally
                {
                    DestroyUnityObject(bakedMesh);
                }
            }

            MeshFilter[] meshFilters = hierarchyRoot.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter mf = meshFilters[i];
                if (mf == null || mf.sharedMesh == null || mf.GetComponent<SkinnedMeshRenderer>() != null)
                {
                    continue;
                }

                totalTriangles += CountMeshTriangles(mf.sharedMesh);
                MeasureMesh(ref combinedBounds, ref hasBounds, mf.sharedMesh, mf.transform.localToWorldMatrix, vertices);
            }

            return totalTriangles;
        }

        static void MeasureMesh(ref Bounds bounds, ref bool valid, Mesh mesh, Matrix4x4 matrix, List<Vector3> vertices)
        {
            if (vertices == null || !mesh.isReadable)
            {
                EncapsulateTransformedBounds(ref bounds, ref valid, mesh.bounds, matrix);
                return;
            }
            // Rotating a local AABB can put its lowest corner below the actual soles.
            mesh.GetVertices(vertices);
            foreach (var vertex in vertices)
            {
                var point = matrix.MultiplyPoint3x4(vertex);
                if (!float.IsFinite(point.sqrMagnitude)) throw new InvalidDataException("Non-finite posed vertex.");
                if (valid) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                valid = true;
            }
        }

        static int CountMeshTriangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            int triangles = 0;
            int subMeshCount = mesh.subMeshCount;
            for (int sub = 0; sub < subMeshCount; sub++)
            {
                MeshTopology topology = mesh.GetTopology(sub);
                if (topology == MeshTopology.Triangles)
                {
                    triangles += (int)(mesh.GetIndexCount(sub) / 3u);
                }
                else if (topology == MeshTopology.Quads)
                {
                    triangles += (int)(mesh.GetIndexCount(sub) / 2u);
                }
            }

            return triangles;
        }

        static void EncapsulateTransformedBounds(
            ref Bounds accumulated,
            ref bool initialized,
            Bounds localBounds,
            Matrix4x4 matrix)
        {
            Vector3 min = localBounds.min;
            Vector3 max = localBounds.max;

            for (int ix = 0; ix < 2; ix++)
            {
                float x = ix == 0 ? min.x : max.x;
                for (int iy = 0; iy < 2; iy++)
                {
                    float y = iy == 0 ? min.y : max.y;
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float z = iz == 0 ? min.z : max.z;
                        Vector3 worldCorner = matrix.MultiplyPoint3x4(new Vector3(x, y, z));
                        if (!initialized)
                        {
                            accumulated = new Bounds(worldCorner, Vector3.zero);
                            initialized = true;
                        }
                        else
                        {
                            accumulated.Encapsulate(worldCorner);
                        }
                    }
                }
            }
        }

        static void ApplyVinylVertexColors(Transform hierarchyRoot)
        {
            Renderer[] renderers = hierarchyRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                {
                    continue;
                }

                Mesh mesh = ResolveRendererMesh(renderer);
                if (!HasActualVertexColors(mesh))
                {
                    continue;
                }

                Material[] mats = renderer.sharedMaterials;
                if (mats == null)
                {
                    continue;
                }

                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat != null && mat.HasProperty("_UseVertexColor"))
                    {
                        bool hasAlbedoTex = mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null;
                        mat.SetFloat("_UseVertexColor", hasAlbedoTex ? 0f : 1f);
                    }
                }
            }
        }

        sealed class VinylMaterialGenerator : MaterialGenerator
        {
            const string SurfaceTextureName = "OpenCampus.Surface.v1";
            static readonly int SurfaceMapId = Shader.PropertyToID("_SurfaceMap");
            static readonly int SurfaceMapStId = Shader.PropertyToID("_SurfaceMap_ST");
            static readonly int SurfaceLayoutId = Shader.PropertyToID("_SurfaceLayout");
            static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");
            static readonly int MainTexId = Shader.PropertyToID("_MainTex");
            static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");
            static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
            static readonly int BumpMapStId = Shader.PropertyToID("_BumpMap_ST");
            static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
            static readonly int HasNormalMapId = Shader.PropertyToID("_HasNormalMap");
            static readonly int NormalIsRgbId = Shader.PropertyToID("_NormalIsRgb");
            static readonly int ColorId = Shader.PropertyToID("_Color");
            static readonly int RoughnessId = Shader.PropertyToID("_Roughness");
            static readonly int SubsurfaceId = Shader.PropertyToID("_Subsurface");
            static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
            static readonly int UseVertexColorId = Shader.PropertyToID("_UseVertexColor");

            Shader m_VinylShader;

            Shader ResolveShader()
            {
                if (m_VinylShader == null)
                {
                    m_VinylShader = Resources.Load<Shader>("VinylSurface") ?? Shader.Find(VinylShaderName);
                }

                return m_VinylShader;
            }

            protected override UnityEngine.Material GenerateDefaultMaterial(bool pointsSupport = false)
            {
                Shader shader = ResolveShader() ?? Shader.Find("Standard");
                var mat = new UnityEngine.Material(shader)
                {
                    name = DefaultMaterialName + "_Vinyl",
                    enableInstancing = true
                };
                if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, Color.white);
                if (mat.HasProperty(RoughnessId)) mat.SetFloat(RoughnessId, 0.40f);
                if (mat.HasProperty(SubsurfaceId)) mat.SetFloat(SubsurfaceId, 0.34f);
                if (mat.HasProperty(RimStrengthId)) mat.SetFloat(RimStrengthId, 0.26f);
                if (mat.HasProperty(UseVertexColorId)) mat.SetFloat(UseVertexColorId, 0f);
                return mat;
            }

            public override UnityEngine.Material GenerateMaterial(
                GLTFast.Schema.MaterialBase gltfMaterial,
                IGltfReadable gltf,
                bool pointsSupport = false)
            {
                Shader shader = ResolveShader();
                if (shader == null)
                {
                    return GenerateDefaultMaterial(pointsSupport);
                }

                var mat = new UnityEngine.Material(shader)
                {
                    name = (string.IsNullOrEmpty(gltfMaterial.name) ? "GlbSurface" : gltfMaterial.name) + "_Vinyl",
                    enableInstancing = true
                };

                Color baseColorLinear = Color.white;
                float roughness = 0.40f;
                GLTFast.Schema.TextureInfoBase baseColorTex = null;

                GLTFast.Schema.PbrSpecularGlossiness specGloss = gltfMaterial.Extensions?.KHR_materials_pbrSpecularGlossiness;
                if (specGloss != null)
                {
                    baseColorLinear = specGloss.DiffuseColor;
                    roughness = Mathf.Clamp01(1f - specGloss.glossinessFactor);
                    baseColorTex = specGloss.diffuseTexture;
                }
                else if (gltfMaterial.PbrMetallicRoughness != null)
                {
                    baseColorLinear = gltfMaterial.PbrMetallicRoughness.BaseColor;
                    roughness = gltfMaterial.PbrMetallicRoughness.roughnessFactor;
                    baseColorTex = gltfMaterial.PbrMetallicRoughness.BaseColorTexture;
                }

                Color displayColor = QualitySettings.activeColorSpace == ColorSpace.Linear
                    ? baseColorLinear
                    : baseColorLinear.gamma;
                mat.SetColor(ColorId, displayColor);
                mat.SetFloat(RoughnessId, Mathf.Clamp(roughness, 0.05f, 1f));
                mat.SetFloat(SubsurfaceId, 0.42f);
                mat.SetFloat(RimStrengthId, 0.30f);
                mat.SetFloat(UseVertexColorId, 0f);
                mat.SetFloat(HasNormalMapId, 0f);
                mat.SetFloat(NormalIsRgbId, 1f);
                mat.SetFloat(BumpScaleId, 0.55f);

                BindTexture(baseColorTex, mat, gltf, MainTexId, MainTexStId);
                BindSurface(mat, gltf, gltfMaterial.OcclusionTexture,
                    specGloss == null ? gltfMaterial.PbrMetallicRoughness?.MetallicRoughnessTexture : null);
                if (BindTexture(gltfMaterial.NormalTexture, mat, gltf, BumpMapId, BumpMapStId))
                {
                    mat.SetFloat(HasNormalMapId, 1f);
                    float gltfNormalScale = gltfMaterial.NormalTexture != null && gltfMaterial.NormalTexture.scale > 0.001f
                        ? Mathf.Clamp(gltfMaterial.NormalTexture.scale * 0.55f, 0.15f, 0.85f)
                        : 0.55f;
                    mat.SetFloat(BumpScaleId, gltfNormalScale);
                    mat.EnableKeyword("_NORMALMAP");
                }

                return mat;
            }

            static bool UsesUv0(GLTFast.Schema.TextureInfoBase info)
            {
                if (info == null || info.index < 0) return false;
                var transform = info.Extensions?.KHR_texture_transform;
                int uv = transform != null && transform.texCoord >= 0 ? transform.texCoord : info.texCoord;
                return uv == 0 && (transform == null || transform.rotation == 0f);
            }

            static void BindSurface(
                Material mat, IGltfReadable gltf,
                GLTFast.Schema.OcclusionTextureInfoBase ao,
                GLTFast.Schema.TextureInfoBase metallicRoughness)
            {
                // Spend at most one additional texture fetch. Preserve AO when the
                // file supplies separate maps or different texture transforms.
                if (!UsesUv0(ao)) ao = null;
                if (!UsesUv0(metallicRoughness)) metallicRoughness = null;
                var info = ao ?? metallicRoughness;
                if (!BindTexture(info, mat, gltf, SurfaceMapId, SurfaceMapStId)) return;

                var format = mat.GetTexture(SurfaceMapId).graphicsFormat;
                if (QualitySettings.activeColorSpace == ColorSpace.Linear &&
                    UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(format))
                {
                    // A texture reused as base color may be sampled with sRGB decoding.
                    mat.SetTexture(SurfaceMapId, null);
                    return;
                }

                float layout = 1f;
                if (ao != null && gltf.GetSourceTexture(ao.index)?.name == SurfaceTextureName &&
                    UnityEngine.Experimental.Rendering.GraphicsFormatUtility.GetComponentCount(format) == 4)
                {
                    layout = 2f;
                }
                else if (metallicRoughness != null && (ao == null ||
                         (ao.index == metallicRoughness.index && ao.Extensions?.KHR_texture_transform == null &&
                          metallicRoughness.Extensions?.KHR_texture_transform == null)))
                {
                    layout = 3f;
                }
                mat.SetFloat(SurfaceLayoutId, layout);
                mat.SetFloat(OcclusionStrengthId, ao == null ? 0f : Mathf.Clamp01(ao.strength));
            }

            static bool BindTexture(
                GLTFast.Schema.TextureInfoBase texInfo,
                UnityEngine.Material mat,
                IGltfReadable gltf,
                int texPropId,
                int stPropId)
            {
                if (texInfo == null || texInfo.index < 0 || texInfo.index >= gltf.TextureCount)
                {
                    return false;
                }

                Texture2D tex = gltf.GetTexture(texInfo.index);
                if (tex == null)
                {
                    return false;
                }

                mat.SetTexture(texPropId, tex);

                Vector2 scale = Vector2.one;
                Vector2 offset = Vector2.zero;
                GLTFast.Schema.TextureTransform tt = texInfo.Extensions?.KHR_texture_transform;
                if (tt != null)
                {
                    if (tt.scale != null && tt.scale.Length >= 2)
                    {
                        scale = new Vector2(tt.scale[0], tt.scale[1]);
                    }

                    if (tt.offset != null && tt.offset.Length >= 2)
                    {
                        offset = new Vector2(tt.offset[0], 1f - tt.offset[1] - scale.y);
                    }
                }

                if (gltf.IsTextureYFlipped(texInfo.index))
                {
                    offset.y = 1f - offset.y;
                    scale.y = -scale.y;
                }

                mat.SetVector(stPropId, new Vector4(scale.x, scale.y, offset.x, offset.y));
                return true;
            }
        }

        static void ApplyVinylMaterials(Transform hierarchyRoot, List<Material> ownedMaterials)
        {
            Shader vinylShader = Resources.Load<Shader>("VinylSurface") ?? Shader.Find(VinylShaderName);
            if (vinylShader == null)
            {
                Debug.LogWarning($"Shader '{VinylShaderName}' was not found; retaining glTFast materials.");
                return;
            }

            Renderer[] renderers = hierarchyRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)
                {
                    continue;
                }

                Mesh mesh = ResolveRendererMesh(renderer);
                bool hasVertexColor = HasActualVertexColors(mesh);

                Material[] sourceMaterials = renderer.sharedMaterials;
                if (sourceMaterials == null || sourceMaterials.Length == 0)
                {
                    continue;
                }

                var replacementMaterials = new Material[sourceMaterials.Length];
                for (int m = 0; m < sourceMaterials.Length; m++)
                {
                    Material srcMat = sourceMaterials[m];
                    var vinylMat = new Material(vinylShader)
                    {
                        name = (srcMat != null && !string.IsNullOrEmpty(srcMat.name) ? srcMat.name : "GlbSurface") + "_Vinyl"
                    };
                    ownedMaterials.Add(vinylMat);

                    CopySurfaceProperties(srcMat, vinylMat, hasVertexColor);
                    replacementMaterials[m] = vinylMat;
                }

                renderer.sharedMaterials = replacementMaterials;
            }
        }

        static Mesh ResolveRendererMesh(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer smr)
            {
                return smr.sharedMesh;
            }

            return renderer.TryGetComponent<MeshFilter>(out MeshFilter mf) ? mf.sharedMesh : null;
        }

        static bool HasActualVertexColors(Mesh mesh)
        {
            if (mesh == null)
            {
                return false;
            }

            if (mesh.isReadable)
            {
                Color32[] colors = mesh.colors32;
                return colors != null && colors.Length > 0;
            }

            return mesh.HasVertexAttribute(VertexAttribute.Color);
        }

        static void CopySurfaceProperties(Material source, Material targetVinyl, bool hasVertexColor)
        {
            Color baseColor = ReadFirstColor(source, ColorCandidateProps, Color.white);
            if (targetVinyl.HasProperty("_Color"))
            {
                targetVinyl.SetColor("_Color", baseColor);
            }

            Texture mainTexture = ReadFirstTexture(source, MainTexCandidateProps, out string matchedMainProp);
            if (mainTexture == null && source != null)
            {
                mainTexture = source.mainTexture;
            }

            if (mainTexture != null && targetVinyl.HasProperty("_MainTex"))
            {
                targetVinyl.SetTexture("_MainTex", mainTexture);
                if (!string.IsNullOrEmpty(matchedMainProp))
                {
                    targetVinyl.SetTextureScale("_MainTex", source.GetTextureScale(matchedMainProp));
                    targetVinyl.SetTextureOffset("_MainTex", source.GetTextureOffset(matchedMainProp));
                }
            }

            Texture normalTexture = ReadFirstTexture(source, NormalCandidateProps, out string matchedNormalProp);
            if (normalTexture != null && targetVinyl.HasProperty("_BumpMap"))
            {
                targetVinyl.SetTexture("_BumpMap", normalTexture);
                if (!string.IsNullOrEmpty(matchedNormalProp))
                {
                    targetVinyl.SetTextureScale("_BumpMap", source.GetTextureScale(matchedNormalProp));
                    targetVinyl.SetTextureOffset("_BumpMap", source.GetTextureOffset(matchedNormalProp));
                }

                targetVinyl.EnableKeyword("_NORMALMAP");
            }

            if (source != null && targetVinyl.HasProperty("_BumpScale"))
            {
                for (int i = 0; i < NormalScaleCandidateProps.Length; i++)
                {
                    string prop = NormalScaleCandidateProps[i];
                    if (source.HasProperty(prop))
                    {
                        targetVinyl.SetFloat("_BumpScale", source.GetFloat(prop));
                        break;
                    }
                }
            }

            if (targetVinyl.HasProperty("_UseVertexColor"))
            {
                targetVinyl.SetFloat("_UseVertexColor", hasVertexColor ? 1f : 0f);
            }

            if (hasVertexColor)
            {
                targetVinyl.EnableKeyword("_USEVERTEXCOLOR_ON");
            }
            else
            {
                targetVinyl.DisableKeyword("_USEVERTEXCOLOR_ON");
            }
        }

        static Texture ReadFirstTexture(Material source, string[] candidateProperties, out string matchedProperty)
        {
            matchedProperty = null;
            if (source == null)
            {
                return null;
            }

            for (int i = 0; i < candidateProperties.Length; i++)
            {
                string prop = candidateProperties[i];
                if (source.HasProperty(prop))
                {
                    Texture tex = source.GetTexture(prop);
                    if (tex != null)
                    {
                        matchedProperty = prop;
                        return tex;
                    }
                }
            }

            return null;
        }

        static Color ReadFirstColor(Material source, string[] candidateProperties, Color fallback)
        {
            if (source == null)
            {
                return fallback;
            }

            for (int i = 0; i < candidateProperties.Length; i++)
            {
                string prop = candidateProperties[i];
                if (source.HasProperty(prop))
                {
                    return source.GetColor(prop);
                }
            }

            return fallback;
        }

        static string FormatLoggerDiagnostics(CollectingLogger logger)
        {
            if (logger == null || logger.Count == 0 || logger.Items == null)
            {
                return "No additional diagnostics reported by glTFast.";
            }

            var sb = new StringBuilder();
            foreach (LogItem item in logger.Items)
            {
                if (sb.Length > 0)
                {
                    sb.Append(" | ");
                }

                sb.Append(item);
            }

            return sb.ToString();
        }

        static void ValidateTargetHeight(float targetHeightMeters)
        {
            if (!float.IsFinite(targetHeightMeters) || targetHeightMeters <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(targetHeightMeters),
                    targetHeightMeters,
                    "Target height in meters must be a positive finite number.");
            }
        }

        void OnRecordDestroyed(LoadedInstanceRecord record)
        {
            m_Records.Remove(record);
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(DiyGlbLoader));
            }
        }

        internal static void DestroyUnityObject(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            var snapshot = new List<LoadedInstanceRecord>(m_Records);
            m_Records.Clear();
            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot[i].Release(destroyGameObject: true);
            }

            m_FileYawOffsets.Clear();
            m_FileKinds.Clear();
        }

        internal sealed class LoadedInstanceRecord
        {
            readonly DiyGlbLoader m_Owner;
            GameObject m_InstanceRoot;
            GltfImport m_GltfImport;
            List<Material> m_OwnedMaterials;
            bool m_Released;

            public LoadedInstanceRecord(
                DiyGlbLoader owner,
                GameObject instanceRoot,
                GltfImport gltfImport,
                List<Material> ownedMaterials)
            {
                m_Owner = owner;
                m_InstanceRoot = instanceRoot;
                m_GltfImport = gltfImport;
                m_OwnedMaterials = ownedMaterials;
            }

            public void Release(bool destroyGameObject)
            {
                if (m_Released)
                {
                    return;
                }

                m_Released = true;
                m_Owner?.OnRecordDestroyed(this);

                if (destroyGameObject && m_InstanceRoot != null)
                {
                    DestroyUnityObject(m_InstanceRoot);
                }

                m_InstanceRoot = null;

                if (m_OwnedMaterials != null)
                {
                    for (int i = 0; i < m_OwnedMaterials.Count; i++)
                    {
                        DestroyUnityObject(m_OwnedMaterials[i]);
                    }

                    m_OwnedMaterials.Clear();
                    m_OwnedMaterials = null;
                }

                if (m_GltfImport != null)
                {
                    m_GltfImport.Dispose();
                    m_GltfImport = null;
                }
            }
        }
    }

    /// <summary>
    /// Releases the associated <see cref="GltfImport"/> and cloned vinyl materials when a loaded GLB GameObject is destroyed.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DiyGlbInstanceTracker : MonoBehaviour
    {
        DiyGlbLoader.LoadedInstanceRecord m_Record;

        internal void Bind(DiyGlbLoader.LoadedInstanceRecord record)
        {
            m_Record = record;
        }

        void OnDestroy()
        {
            m_Record?.Release(destroyGameObject: false);
            m_Record = null;
        }
    }
}
