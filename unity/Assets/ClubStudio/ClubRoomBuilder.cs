// Module responsibility: Procedural assembly and deterministic asset disposal for the full-3D, explicitly
// non-origami indoor architectural Club Studio / Vinyl Atelier room.
// Adjacent modules: Uses OpenCampus/VinylSurface shader; owned and toggled by ClubStudioController.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Builds and owns the full-3D, non-origami architectural Club Studio interior (10.0m x 4.2m x 8.4m inner volume),
    /// including honey-oak grooved plank flooring, a rounded woven center rug, cream plaster walls with raised
    /// forest-teal wainscoting, semicircular 3D arched panoramic south and west windows with sunlit glass and floor
    /// sunbeams, exposed oak ceiling beams with warm indoor point lights, a stepped north collectible display podium,
    /// and framed club chalkboard and corkboard wall accents.
    /// <example>
    /// <code>
    /// using OpenCampus.ClubStudio;
    /// using UnityEngine;
    ///
    /// using var room = new ClubRoomBuilder(new Vector3(0f, 320f, 0f));
    /// room.BuildIfNeeded();
    /// room.SetActive(true);
    /// Debug.Log(room.Root.position);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class ClubRoomBuilder : IDisposable
    {
        public const string VinylShaderResourceName = "VinylSurface";
        public const string VinylShaderFullName = "OpenCampus/VinylSurface";

        public const float DefaultWidthMeters = 10.0f;
        public const float DefaultHeightMeters = 4.2f;
        public const float DefaultDepthMeters = 8.4f;
        public const int GalleryFrameCount = 3;

        const float WallThickness = 0.22f;

        static readonly int MainTexPropId = Shader.PropertyToID("_MainTex");
        static readonly int ColorPropId = Shader.PropertyToID("_Color");
        static readonly int RoughnessPropId = Shader.PropertyToID("_Roughness");
        static readonly int SubsurfacePropId = Shader.PropertyToID("_Subsurface");
        static readonly int SubsurfaceColorPropId = Shader.PropertyToID("_SubsurfaceColor");
        static readonly int RimStrengthPropId = Shader.PropertyToID("_RimStrength");
        static readonly int GlowPropId = Shader.PropertyToID("_Glow");
        static readonly int UseVertexColorPropId = Shader.PropertyToID("_UseVertexColor");

        readonly Transform m_Parent;
        readonly Vector3 m_InnerSize;
        readonly List<Mesh> m_OwnedMeshes = new List<Mesh>(12);
        readonly List<Material> m_OwnedMaterials = new List<Material>(32);
        readonly List<Texture2D> m_OwnedTextures = new List<Texture2D>(4);
        readonly List<Light> m_IndoorLights = new List<Light>(4);
        readonly Dictionary<string, Material> m_MaterialCache = new Dictionary<string, Material>(StringComparer.Ordinal);
        readonly List<Mesh> m_GalleryFrameMeshes = new List<Mesh>(GalleryFrameCount);
        readonly List<Material> m_GalleryFrameMaterials = new List<Material>(GalleryFrameCount);
        readonly List<Texture2D> m_GalleryPlaceholderTextures = new List<Texture2D>(GalleryFrameCount);
        readonly List<float> m_GalleryFrameAspects = new List<float>(GalleryFrameCount);

        Shader m_VinylShader;
        Mesh m_BoxMesh;
        Mesh m_CylinderMesh;
        Mesh m_SphereMesh;
        Mesh m_FloorQuadMesh;
        Material m_SunbeamFloorMaterial;

        Vector3 m_RoomOrigin;
        Transform m_Root;
        Transform m_ArchitectureRoot;
        Transform m_ItemsRoot;
        bool m_IsBuilt;
        bool m_Disposed;

        public Transform Root => m_Root;
        public Transform ArchitectureRoot => m_ArchitectureRoot;
        public Transform ItemsRoot => m_ItemsRoot;
        public IReadOnlyList<Light> IndoorLights => m_IndoorLights;
        public bool IsBuilt => m_IsBuilt;
        public Vector3 InnerSize => m_InnerSize;
        public int GalleryFrameSlotsCount => m_GalleryFrameMaterials.Count;

        public Vector3 RoomOrigin
        {
            get => m_RoomOrigin;
            set
            {
                m_RoomOrigin = value;
                if (m_Root != null)
                {
                    m_Root.position = m_RoomOrigin;
                }
            }
        }

        public ClubRoomBuilder(
            Vector3 roomOrigin,
            Transform parent = null,
            Vector3? innerSize = null)
        {
            m_RoomOrigin = roomOrigin;
            m_Parent = parent;
            Vector3 requestedSize = innerSize ?? new Vector3(DefaultWidthMeters, DefaultHeightMeters, DefaultDepthMeters);
            m_InnerSize = new Vector3(
                Mathf.Max(6f, requestedSize.x),
                Mathf.Max(3.2f, requestedSize.y),
                Mathf.Max(6f, requestedSize.z));
        }

        public void BuildIfNeeded()
        {
            ThrowIfDisposed();
            if (m_IsBuilt && m_Root != null)
            {
                m_Root.position = m_RoomOrigin;
                return;
            }

            var rootGo = new GameObject("ClubStudio3DRoom");
            m_Root = rootGo.transform;
            if (m_Parent != null)
            {
                m_Root.SetParent(m_Parent, worldPositionStays: false);
            }

            m_Root.SetPositionAndRotation(m_RoomOrigin, Quaternion.identity);
            m_Root.localScale = Vector3.one;

            var archGo = new GameObject("StudioArchitecture");
            m_ArchitectureRoot = archGo.transform;
            m_ArchitectureRoot.SetParent(m_Root, worldPositionStays: false);

            var itemsGo = new GameObject("PlacedFurniture");
            m_ItemsRoot = itemsGo.transform;
            m_ItemsRoot.SetParent(m_Root, worldPositionStays: false);

            BuildHoneyOakFloorAndBaseboards();
            BuildWovenCenterAreaRug();
            BuildNorthGalleryWall();
            BuildEastGalleryWall();
            BuildWestPanoramicArchedWindowWall();
            BuildSouthPanoramicEntranceAndWindowWall();
            BuildCeilingBeamsPendantsAndLights();
            BuildNorthCollectibleDisplayPodium();
            BuildChalkboardAndCorkboardAccents();
            BuildNorthPhotoGalleryWall();

            m_IsBuilt = true;
        }

        public bool SetGalleryFrameTexture(int frameIndex, Texture texture)
        {
            if (!m_IsBuilt || m_Disposed || frameIndex < 0 || frameIndex >= m_GalleryFrameMaterials.Count)
            {
                return false;
            }

            Material frameMat = m_GalleryFrameMaterials[frameIndex];
            Mesh frameMesh = m_GalleryFrameMeshes[frameIndex];
            if (frameMat == null || frameMesh == null)
            {
                return false;
            }

            if (texture == null)
            {
                Texture2D placeholder = m_GalleryPlaceholderTextures[frameIndex];
                ApplyMaterialTexture(frameMat, placeholder);
                ApplyGalleryQuadUvs(frameMesh, 0f, 1f, 0f, 1f);
                return true;
            }

            ApplyMaterialTexture(frameMat, texture);

            float uMin = 0f;
            float uMax = 1f;
            float vMin = 0f;
            float vMax = 1f;
            float frameAspect = m_GalleryFrameAspects[frameIndex];
            if (texture.width > 0 && texture.height > 0 && frameAspect > 0.001f)
            {
                float texAspect = texture.width / (float)texture.height;
                if (texAspect > frameAspect + 0.0005f)
                {
                    float visibleU = Mathf.Clamp01(frameAspect / texAspect);
                    float uPad = (1f - visibleU) * 0.5f;
                    uMin = uPad;
                    uMax = 1f - uPad;
                }
                else if (texAspect < frameAspect - 0.0005f)
                {
                    float visibleV = Mathf.Clamp01(texAspect / frameAspect);
                    float vPad = (1f - visibleV) * 0.5f;
                    vMin = vPad;
                    vMax = 1f - vPad;
                }
            }

            ApplyGalleryQuadUvs(frameMesh, uMin, uMax, vMin, vMax);
            return true;
        }

        public void SetActive(bool active)
        {
            if (m_Disposed || m_Root == null)
            {
                return;
            }

            if (m_Root.gameObject.activeSelf != active)
            {
                m_Root.gameObject.SetActive(active);
            }
        }

        public Shader ResolveVinylShader()
        {
            if (m_VinylShader == null)
            {
                m_VinylShader = Resources.Load<Shader>(VinylShaderResourceName) ?? Shader.Find(VinylShaderFullName);
                if (m_VinylShader == null)
                {
                    m_VinylShader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
                }
            }

            return m_VinylShader;
        }

        public Material GetOrCreateVinylMaterial(
            string hexRgb,
            float roughness = 0.42f,
            float subsurface = 0.28f,
            float rimStrength = 0.22f,
            float glow = 0f)
        {
            ThrowIfDisposed();

            string cleanHex = (hexRgb ?? "FFFFFF").Trim().TrimStart('#').ToUpperInvariant();
            string cacheKey = $"{cleanHex}|{roughness:F2}|{subsurface:F2}|{rimStrength:F2}|{glow:F2}";
            if (m_MaterialCache.TryGetValue(cacheKey, out Material cached) && cached != null)
            {
                return cached;
            }

            if (!ColorUtility.TryParseHtmlString("#" + cleanHex, out Color color))
            {
                color = Color.white;
            }

            Shader shader = ResolveVinylShader();
            var mat = new Material(shader)
            {
                name = "ClubStudioVinyl_" + cleanHex,
                enableInstancing = true
            };

            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, color);
            }

            if (mat.HasProperty(RoughnessPropId))
            {
                mat.SetFloat(RoughnessPropId, Mathf.Clamp(roughness, 0.05f, 1f));
            }

            if (mat.HasProperty(SubsurfacePropId))
            {
                mat.SetFloat(SubsurfacePropId, Mathf.Clamp01(subsurface));
            }

            if (mat.HasProperty(SubsurfaceColorPropId))
            {
                mat.SetColor(SubsurfaceColorPropId, new Color(1f, 0.76f, 0.48f, 1f));
            }

            if (mat.HasProperty(RimStrengthPropId))
            {
                mat.SetFloat(RimStrengthPropId, Mathf.Clamp01(rimStrength));
            }

            if (mat.HasProperty(GlowPropId))
            {
                mat.SetFloat(GlowPropId, Mathf.Clamp01(glow));
            }

            if (mat.HasProperty(UseVertexColorPropId))
            {
                mat.SetFloat(UseVertexColorPropId, 0f);
            }

            m_MaterialCache[cacheKey] = mat;
            m_OwnedMaterials.Add(mat);
            return mat;
        }

        void BuildHoneyOakFloorAndBaseboards()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;

            var floorGroup = CreateGroup(m_ArchitectureRoot, "HoneyOakFloor");

            Material grooveSubfloorMat = GetOrCreateVinylMaterial("6B4429", roughness: 0.52f, subsurface: 0.16f, rimStrength: 0.10f);
            Material plankPrimaryMat = GetOrCreateVinylMaterial("C9965B", roughness: 0.34f, subsurface: 0.24f, rimStrength: 0.20f);
            Material plankWarmMat = GetOrCreateVinylMaterial("D3A268", roughness: 0.32f, subsurface: 0.26f, rimStrength: 0.22f);
            Material plankDeepMat = GetOrCreateVinylMaterial("BC884E", roughness: 0.36f, subsurface: 0.22f, rimStrength: 0.18f);
            Material baseboardMat = GetOrCreateVinylMaterial("5C3B24", roughness: 0.36f, subsurface: 0.18f, rimStrength: 0.22f);

            // Recessed dark-oak subfloor slab leaves 4mm shadow grooves between top-flush honey-oak planks (top strictly at Y = 0).
            AddBox(
                floorGroup,
                "SubfloorSlab",
                grooveSubfloorMat,
                new Vector3(0f, -0.094f, 0f),
                new Vector3(m_InnerSize.x + WallThickness * 2f, 0.18f, m_InnerSize.z + WallThickness * 2f));

            Material[] plankPalette = { plankPrimaryMat, plankWarmMat, plankDeepMat, plankPrimaryMat, plankWarmMat };
            const int plankColumns = 16;
            const float grooveGap = 0.008f;
            float colStep = m_InnerSize.x / plankColumns;
            float plankWidth = colStep - grooveGap;
            const float plankThickness = 0.014f;

            for (int col = 0; col < plankColumns; col++)
            {
                float centerX = -halfW + colStep * (col + 0.5f);
                float stagger = (col % 3) * 0.65f - 0.65f;
                float splitA = -1.35f + stagger * 0.45f;
                float splitB = 1.45f + stagger * 0.35f;

                float[] zEdges = { -halfD, splitA, splitB, halfD };
                for (int seg = 0; seg < 3; seg++)
                {
                    float z0 = zEdges[seg] + grooveGap * 0.5f;
                    float z1 = zEdges[seg + 1] - grooveGap * 0.5f;
                    float segLen = Mathf.Max(0.2f, z1 - z0);
                    float segCenterZ = (z0 + z1) * 0.5f;
                    Material mat = plankPalette[(col * 3 + seg) % plankPalette.Length];
                    AddBox(
                        floorGroup,
                        $"OakPlank_{col}_{seg}",
                        mat,
                        new Vector3(centerX, -plankThickness * 0.5f, segCenterZ),
                        new Vector3(plankWidth, plankThickness, segLen));
                }
            }

            // Dark walnut-oak perimeter baseboards with rounded top cap molding.
            const float baseH = 0.14f;
            const float baseT = 0.042f;
            AddBox(floorGroup, "BaseboardNorth", baseboardMat, new Vector3(0f, baseH * 0.5f, halfD - baseT * 0.5f), new Vector3(m_InnerSize.x, baseH, baseT));
            AddBox(floorGroup, "BaseboardEast", baseboardMat, new Vector3(halfW - baseT * 0.5f, baseH * 0.5f, 0f), new Vector3(baseT, baseH, m_InnerSize.z));
            AddBox(floorGroup, "BaseboardWest", baseboardMat, new Vector3(-halfW + baseT * 0.5f, baseH * 0.5f, 0f), new Vector3(baseT, baseH, m_InnerSize.z));

            // South baseboards split cleanly around the central double-leaf entrance (X: -0.90..+0.90).
            float southSegmentWidth = halfW - 0.90f;
            float southSegmentCenter = 0.90f + southSegmentWidth * 0.5f;
            AddBox(floorGroup, "BaseboardSouthWest", baseboardMat, new Vector3(-southSegmentCenter, baseH * 0.5f, -halfD + baseT * 0.5f), new Vector3(southSegmentWidth, baseH, baseT));
            AddBox(floorGroup, "BaseboardSouthEast", baseboardMat, new Vector3(southSegmentCenter, baseH * 0.5f, -halfD + baseT * 0.5f), new Vector3(southSegmentWidth, baseH, baseT));
        }

        void BuildWovenCenterAreaRug()
        {
            var rugGroup = CreateGroup(m_ArchitectureRoot, "WovenCenterRug");

            Material tealBorderMat = GetOrCreateVinylMaterial("1F5C5E", roughness: 0.84f, subsurface: 0.08f, rimStrength: 0.06f);
            Material goldPipingMat = GetOrCreateVinylMaterial("C89A3F", roughness: 0.68f, subsurface: 0.08f, rimStrength: 0.08f);
            Material creamWeaveMat = CreateWovenRugCenterMaterial();

            const float rugCenterZ = 0.18f;
            const float outerW = 4.76f;
            const float outerD = 3.26f;
            const float cornerR = 0.24f;

            // Rounded outer teal border using crossed boxes + 4 smooth cylindrical corner discs.
            AddBox(rugGroup, "RugTealCoreX", tealBorderMat, new Vector3(0f, 0.0045f, rugCenterZ), new Vector3(outerW, 0.009f, outerD - cornerR * 2f), castShadows: false);
            AddBox(rugGroup, "RugTealCoreZ", tealBorderMat, new Vector3(0f, 0.0045f, rugCenterZ), new Vector3(outerW - cornerR * 2f, 0.009f, outerD), castShadows: false);

            float cx = outerW * 0.5f - cornerR;
            float cz = outerD * 0.5f - cornerR;
            AddCylinder(rugGroup, "RugCornerNW", tealBorderMat, new Vector3(-cx, 0.0045f, rugCenterZ + cz), new Vector3(cornerR * 2f, 0.009f, cornerR * 2f), Vector3.zero, castShadows: false);
            AddCylinder(rugGroup, "RugCornerNE", tealBorderMat, new Vector3(cx, 0.0045f, rugCenterZ + cz), new Vector3(cornerR * 2f, 0.009f, cornerR * 2f), Vector3.zero, castShadows: false);
            AddCylinder(rugGroup, "RugCornerSW", tealBorderMat, new Vector3(-cx, 0.0045f, rugCenterZ - cz), new Vector3(cornerR * 2f, 0.009f, cornerR * 2f), Vector3.zero, castShadows: false);
            AddCylinder(rugGroup, "RugCornerSE", tealBorderMat, new Vector3(cx, 0.0045f, rugCenterZ - cz), new Vector3(cornerR * 2f, 0.009f, cornerR * 2f), Vector3.zero, castShadows: false);

            // Warm gold inner piping and soft woven cream centerpiece.
            AddBox(rugGroup, "RugGoldPiping", goldPipingMat, new Vector3(0f, 0.0068f, rugCenterZ), new Vector3(4.36f, 0.010f, 2.86f), castShadows: false);
            AddBox(rugGroup, "RugCreamCenter", creamWeaveMat, new Vector3(0f, 0.0092f, rugCenterZ), new Vector3(4.22f, 0.011f, 2.72f), castShadows: false);
        }

        void BuildNorthGalleryWall()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            float h = m_InnerSize.y;

            var northGroup = CreateGroup(m_ArchitectureRoot, "NorthGalleryWall");

            Material plasterMat = GetOrCreateVinylMaterial("FAF1DF", roughness: 0.68f, subsurface: 0.36f, rimStrength: 0.14f);
            Material wainscotMat = GetOrCreateVinylMaterial("265C5E", roughness: 0.44f, subsurface: 0.28f, rimStrength: 0.22f);
            Material wainscotPanelMat = GetOrCreateVinylMaterial("2E6B6D", roughness: 0.40f, subsurface: 0.30f, rimStrength: 0.24f);
            Material oakTrimMat = GetOrCreateVinylMaterial("6A452C", roughness: 0.35f, subsurface: 0.20f, rimStrength: 0.24f);

            AddBox(
                northGroup,
                "NorthPlasterWall",
                plasterMat,
                new Vector3(0f, h * 0.5f, halfD + WallThickness * 0.5f),
                new Vector3(m_InnerSize.x + WallThickness * 2f, h, WallThickness));

            // Forest-teal wainscoting with 8 raised architectural stile-and-rail panels.
            const float wainscotBottom = 0.14f;
            const float wainscotTop = 1.28f;
            float wainscotH = wainscotTop - wainscotBottom;
            AddBox(
                northGroup,
                "NorthWainscotBack",
                wainscotMat,
                new Vector3(0f, wainscotBottom + wainscotH * 0.5f, halfD - 0.014f),
                new Vector3(m_InnerSize.x, wainscotH, 0.028f));

            const int panelCount = 8;
            float panelStride = (m_InnerSize.x - 0.40f) / panelCount;
            for (int i = 0; i < panelCount; i++)
            {
                float px = -halfW + 0.20f + panelStride * (i + 0.5f);
                AddBox(
                    northGroup,
                    $"NorthWainscotPanel_{i}",
                    wainscotPanelMat,
                    new Vector3(px, wainscotBottom + wainscotH * 0.5f, halfD - 0.031f),
                    new Vector3(panelStride - 0.14f, wainscotH - 0.22f, 0.016f));
            }

            // Chair rail molding and crown cornice.
            AddBox(northGroup, "NorthChairRail", oakTrimMat, new Vector3(0f, 1.31f, halfD - 0.028f), new Vector3(m_InnerSize.x, 0.065f, 0.056f));
            AddBox(northGroup, "NorthCrownCornice", oakTrimMat, new Vector3(0f, h - 0.05f, halfD - 0.035f), new Vector3(m_InnerSize.x, 0.10f, 0.07f));
        }

        void BuildEastGalleryWall()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float h = m_InnerSize.y;

            var eastGroup = CreateGroup(m_ArchitectureRoot, "EastGalleryWall");

            Material plasterMat = GetOrCreateVinylMaterial("FAF1DF", roughness: 0.68f, subsurface: 0.36f, rimStrength: 0.14f);
            Material wainscotMat = GetOrCreateVinylMaterial("265C5E", roughness: 0.44f, subsurface: 0.28f, rimStrength: 0.22f);
            Material wainscotPanelMat = GetOrCreateVinylMaterial("2E6B6D", roughness: 0.40f, subsurface: 0.30f, rimStrength: 0.24f);
            Material oakTrimMat = GetOrCreateVinylMaterial("6A452C", roughness: 0.35f, subsurface: 0.20f, rimStrength: 0.24f);

            AddBox(
                eastGroup,
                "EastPlasterWall",
                plasterMat,
                new Vector3(halfW + WallThickness * 0.5f, h * 0.5f, 0f),
                new Vector3(WallThickness, h, m_InnerSize.z));

            const float wainscotBottom = 0.14f;
            const float wainscotTop = 1.28f;
            float wainscotH = wainscotTop - wainscotBottom;
            AddBox(
                eastGroup,
                "EastWainscotBack",
                wainscotMat,
                new Vector3(halfW - 0.014f, wainscotBottom + wainscotH * 0.5f, 0f),
                new Vector3(0.028f, wainscotH, m_InnerSize.z));

            const int panelCount = 7;
            float panelStride = (m_InnerSize.z - 0.40f) / panelCount;
            for (int i = 0; i < panelCount; i++)
            {
                float pz = -m_InnerSize.z * 0.5f + 0.20f + panelStride * (i + 0.5f);
                AddBox(
                    eastGroup,
                    $"EastWainscotPanel_{i}",
                    wainscotPanelMat,
                    new Vector3(halfW - 0.031f, wainscotBottom + wainscotH * 0.5f, pz),
                    new Vector3(0.016f, wainscotH - 0.22f, panelStride - 0.14f));
            }

            AddBox(eastGroup, "EastChairRail", oakTrimMat, new Vector3(halfW - 0.028f, 1.31f, 0f), new Vector3(0.056f, 0.065f, m_InnerSize.z));
            AddBox(eastGroup, "EastCrownCornice", oakTrimMat, new Vector3(halfW - 0.035f, h - 0.05f, 0f), new Vector3(0.07f, 0.10f, m_InnerSize.z));
        }

        void BuildWestPanoramicArchedWindowWall()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            float h = m_InnerSize.y;

            var westGroup = CreateGroup(m_ArchitectureRoot, "WestPanoramicWindowWall");

            Material plasterMat = GetOrCreateVinylMaterial("FAF1DF", roughness: 0.68f, subsurface: 0.36f, rimStrength: 0.14f);
            Material wainscotMat = GetOrCreateVinylMaterial("265C5E", roughness: 0.44f, subsurface: 0.28f, rimStrength: 0.22f);
            Material oakTrimMat = GetOrCreateVinylMaterial("6A452C", roughness: 0.34f, subsurface: 0.20f, rimStrength: 0.24f);
            Material brassMat = GetOrCreateVinylMaterial("DFAD44", roughness: 0.18f, subsurface: 0.16f, rimStrength: 0.45f, glow: 0.10f);
            Material sunlitGlassMat = GetOrCreateVinylMaterial("FFF3CF", roughness: 0.18f, subsurface: 0.35f, rimStrength: 0.25f, glow: 0.86f);
            Material sunbeamFloorMat = GetOrCreateSoftSunbeamFloorMaterial();
            Mesh floorQuadMesh = GetOrCreateHorizontalFloorQuadMesh();

            // Lower apron wall below window sills (Y: 0..0.92m) and upper header band (Y: 3.56..4.2m).
            const float sillY = 0.92f;
            const float springY = 2.34f;
            const float archOuterR = 1.22f;
            const float archInnerR = 1.08f;

            AddBox(westGroup, "WestLowerWall", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, sillY * 0.5f, 0f), new Vector3(WallThickness, sillY, m_InnerSize.z));
            AddBox(westGroup, "WestWainscotSkirt", wainscotMat, new Vector3(-halfW + 0.014f, 0.14f + (sillY - 0.14f) * 0.5f, 0f), new Vector3(0.028f, sillY - 0.14f, m_InnerSize.z));
            AddBox(westGroup, "WestUpperHeader", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, 3.56f + (h - 3.56f) * 0.5f, 0f), new Vector3(WallThickness, h - 3.56f, m_InnerSize.z));
            AddBox(westGroup, "WestCrownCornice", oakTrimMat, new Vector3(-halfW + 0.035f, h - 0.05f, 0f), new Vector3(0.07f, 0.10f, m_InnerSize.z));

            // Three vertical structural plaster piers flanking two 2.44m-wide panoramic arched windows at Z = -1.72 and Z = +1.72.
            float midSpanH = 3.56f - sillY;
            float midSpanCenterY = sillY + midSpanH * 0.5f;
            AddBox(westGroup, "WestPierSouth", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, midSpanCenterY, -3.57f), new Vector3(WallThickness, midSpanH, 1.26f));
            AddBox(westGroup, "WestPierCenter", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, midSpanCenterY, 0f), new Vector3(WallThickness, midSpanH, 1.00f));
            AddBox(westGroup, "WestPierNorth", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, midSpanCenterY, 3.57f), new Vector3(WallThickness, midSpanH, 1.26f));

            // Exterior warm sunlit backdrop behind the window openings so no dark void ever shows through corners.
            AddBox(westGroup, "WestSunlitBackdrop", sunlitGlassMat, new Vector3(-halfW - WallThickness - 0.04f, 2.24f, 0f), new Vector3(0.03f, 2.80f, m_InnerSize.z - 0.4f), castShadows: false);

            Mesh archFrameMesh = BuildSemicircularArchMesh(archInnerR, archOuterR, 0.14f, 22);
            Mesh archGlassMesh = BuildFilledHalfDiscMesh(archInnerR + 0.01f, 0.03f, 22);

            float[] windowCentersZ = { -1.72f, 1.72f };
            for (int i = 0; i < windowCentersZ.Length; i++)
            {
                float wz = windowCentersZ[i];
                var winRoot = CreateGroup(westGroup, $"WestArchedWindow_{i}", new Vector3(-halfW, 0f, wz), new Vector3(0f, 90f, 0f));

                // Window sill, vertical oak jambs, glowing glass pane, semicircular 3D arch, and brass mullions.
                AddBox(winRoot, "OakSill", oakTrimMat, new Vector3(0f, sillY - 0.02f, 0.05f), new Vector3(archOuterR * 2f + 0.14f, 0.065f, 0.22f));
                float jambH = springY - sillY;
                AddBox(winRoot, "JambLeft", oakTrimMat, new Vector3(-(archInnerR + archOuterR) * 0.5f, sillY + jambH * 0.5f, 0f), new Vector3(archOuterR - archInnerR, jambH, 0.14f));
                AddBox(winRoot, "JambRight", oakTrimMat, new Vector3((archInnerR + archOuterR) * 0.5f, sillY + jambH * 0.5f, 0f), new Vector3(archOuterR - archInnerR, jambH, 0.14f));

                AddBox(winRoot, "LowerSunlitGlass", sunlitGlassMat, new Vector3(0f, sillY + jambH * 0.5f, -0.02f), new Vector3(archInnerR * 2f, jambH, 0.03f), castShadows: false);
                AddCustomMesh(winRoot, "ArchOakFrame", archFrameMesh, oakTrimMat, new Vector3(0f, springY, 0f), Quaternion.identity, Vector3.one);
                AddCustomMesh(winRoot, "ArchLunetteGlass", archGlassMesh, sunlitGlassMat, new Vector3(0f, springY, -0.02f), Quaternion.identity, Vector3.one, castShadows: false);

                // Slender mullions & transom bar.
                AddBox(winRoot, "TransomBar", oakTrimMat, new Vector3(0f, springY, 0.01f), new Vector3(archInnerR * 2f, 0.055f, 0.08f));
                AddCylinder(winRoot, "MullionCenter", brassMat, new Vector3(0f, sillY + ( jambH + archInnerR ) * 0.5f, 0.015f), new Vector3(0.035f, jambH + archInnerR, 0.035f), Vector3.zero);
                AddCylinder(winRoot, "MullionLeft", oakTrimMat, new Vector3(-archInnerR * 0.5f, sillY + jambH * 0.5f, 0.01f), new Vector3(0.032f, jambH, 0.032f), Vector3.zero);
                AddCylinder(winRoot, "MullionRight", oakTrimMat, new Vector3(archInnerR * 0.5f, sillY + jambH * 0.5f, 0.01f), new Vector3(0.032f, jambH, 0.032f), Vector3.zero);

                // Soft translucent golden afternoon sunbeam floor wash across the honey-oak planks.
                AddCustomMesh(
                    westGroup,
                    $"WestSunbeamPatch_{i}",
                    floorQuadMesh,
                    sunbeamFloorMat,
                    new Vector3(-halfW + 1.38f, 0.0028f, wz - 0.18f),
                    Quaternion.Euler(0f, -8f, 0f),
                    new Vector3(1.95f, 1f, 1.72f),
                    castShadows: false,
                    receiveShadows: false);
            }
        }

        void BuildSouthPanoramicEntranceAndWindowWall()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            float h = m_InnerSize.y;

            var southGroup = CreateGroup(m_ArchitectureRoot, "SouthPanoramicWall");

            Material plasterMat = GetOrCreateVinylMaterial("FAF1DF", roughness: 0.68f, subsurface: 0.36f, rimStrength: 0.14f);
            Material wainscotMat = GetOrCreateVinylMaterial("265C5E", roughness: 0.44f, subsurface: 0.28f, rimStrength: 0.22f);
            Material oakTrimMat = GetOrCreateVinylMaterial("6A452C", roughness: 0.34f, subsurface: 0.20f, rimStrength: 0.24f);
            Material doorWoodMat = GetOrCreateVinylMaterial("7D5132", roughness: 0.34f, subsurface: 0.24f, rimStrength: 0.24f);
            Material brassMat = GetOrCreateVinylMaterial("E0AD45", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.48f, glow: 0.12f);
            Material sunlitGlassMat = GetOrCreateVinylMaterial("FFF3CF", roughness: 0.18f, subsurface: 0.35f, rimStrength: 0.25f, glow: 0.84f);
            Material sunbeamFloorMat = GetOrCreateSoftSunbeamFloorMaterial();
            Mesh floorQuadMesh = GetOrCreateHorizontalFloorQuadMesh();

            const float sillY = 0.92f;
            const float springY = 2.34f;

            // Upper header band across full south wall + flanking lower wall aprons outside the central doorway.
            AddBox(southGroup, "SouthUpperHeader", plasterMat, new Vector3(0f, 3.52f + (h - 3.52f) * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(m_InnerSize.x + WallThickness * 2f, h - 3.52f, WallThickness));
            AddBox(southGroup, "SouthCrownCornice", oakTrimMat, new Vector3(0f, h - 0.05f, -halfD + 0.035f), new Vector3(m_InnerSize.x, 0.10f, 0.07f));

            float flankW = halfW - 0.90f;
            float flankCenterX = 0.90f + flankW * 0.5f;
            AddBox(southGroup, "SouthLowerWest", plasterMat, new Vector3(-flankCenterX, sillY * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(flankW, sillY, WallThickness));
            AddBox(southGroup, "SouthLowerEast", plasterMat, new Vector3(flankCenterX, sillY * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(flankW, sillY, WallThickness));
            AddBox(southGroup, "SouthWainscotWest", wainscotMat, new Vector3(-flankCenterX, 0.14f + (sillY - 0.14f) * 0.5f, -halfD + 0.014f), new Vector3(flankW, sillY - 0.14f, 0.028f));
            AddBox(southGroup, "SouthWainscotEast", wainscotMat, new Vector3(flankCenterX, 0.14f + (sillY - 0.14f) * 0.5f, -halfD + 0.014f), new Vector3(flankW, sillY - 0.14f, 0.028f));

            // Structural plaster piers around the central doorway and two flanking 2.04m panoramic arched windows (X = -2.85, +2.85).
            float midSpanH = 3.52f - sillY;
            float midSpanY = sillY + midSpanH * 0.5f;
            AddBox(southGroup, "SouthPierFarWest", plasterMat, new Vector3(-4.46f, midSpanY, -halfD - WallThickness * 0.5f), new Vector3(1.08f, midSpanH, WallThickness));
            AddBox(southGroup, "SouthPierInnerWest", plasterMat, new Vector3(-1.33f, midSpanY, -halfD - WallThickness * 0.5f), new Vector3(0.86f, midSpanH, WallThickness));
            AddBox(southGroup, "SouthPierInnerEast", plasterMat, new Vector3(1.33f, midSpanY, -halfD - WallThickness * 0.5f), new Vector3(0.86f, midSpanH, WallThickness));
            AddBox(southGroup, "SouthPierFarEast", plasterMat, new Vector3(4.46f, midSpanY, -halfD - WallThickness * 0.5f), new Vector3(1.08f, midSpanH, WallThickness));
            AddBox(southGroup, "SouthSunlitBackdrop", sunlitGlassMat, new Vector3(0f, 2.10f, -halfD - WallThickness - 0.04f), new Vector3(m_InnerSize.x - 0.4f, 2.90f, 0.03f), castShadows: false);

            // Central double-leaf walnut-oak Club Studio entrance door with arched sunlit fanlight transom.
            var doorRoot = CreateGroup(southGroup, "ClubEntranceDoor", new Vector3(0f, 0f, -halfD));
            AddBox(doorRoot, "DoorThreshold", brassMat, new Vector3(0f, 0.012f, 0.02f), new Vector3(1.80f, 0.024f, 0.14f));
            AddBox(doorRoot, "DoorJambLeft", oakTrimMat, new Vector3(-0.86f, 1.18f, 0f), new Vector3(0.09f, 2.36f, 0.16f));
            AddBox(doorRoot, "DoorJambRight", oakTrimMat, new Vector3(0.86f, 1.18f, 0f), new Vector3(0.09f, 2.36f, 0.16f));
            AddBox(doorRoot, "DoorTransomBeam", oakTrimMat, new Vector3(0f, 2.36f, 0.01f), new Vector3(1.82f, 0.08f, 0.16f));
            AddBox(doorRoot, "DoorLeafLeft", doorWoodMat, new Vector3(-0.405f, 1.16f, -0.02f), new Vector3(0.79f, 2.30f, 0.065f));
            AddBox(doorRoot, "DoorLeafRight", doorWoodMat, new Vector3(0.405f, 1.16f, -0.02f), new Vector3(0.79f, 2.30f, 0.065f));
            AddSphere(doorRoot, "BrassKnobLeft", brassMat, new Vector3(-0.09f, 1.05f, 0.035f), new Vector3(0.06f, 0.06f, 0.06f));
            AddSphere(doorRoot, "BrassKnobRight", brassMat, new Vector3(0.09f, 1.05f, 0.035f), new Vector3(0.06f, 0.06f, 0.06f));

            Mesh doorFanlightArch = BuildSemicircularArchMesh(0.78f, 0.90f, 0.14f, 20);
            Mesh doorFanlightGlass = BuildFilledHalfDiscMesh(0.79f, 0.03f, 20);
            AddCustomMesh(doorRoot, "DoorFanlightArch", doorFanlightArch, oakTrimMat, new Vector3(0f, 2.38f, 0f), Quaternion.identity, Vector3.one);
            AddCustomMesh(doorRoot, "DoorFanlightGlass", doorFanlightGlass, sunlitGlassMat, new Vector3(0f, 2.38f, -0.02f), Quaternion.identity, Vector3.one, castShadows: false);

            // Flanking South panoramic arched windows.
            const float winInnerR = 0.94f;
            const float winOuterR = 1.07f;
            Mesh southArchFrame = BuildSemicircularArchMesh(winInnerR, winOuterR, 0.14f, 20);
            Mesh southArchGlass = BuildFilledHalfDiscMesh(winInnerR + 0.01f, 0.03f, 20);

            float[] southWinX = { -2.88f, 2.88f };
            for (int i = 0; i < southWinX.Length; i++)
            {
                float wx = southWinX[i];
                var winRoot = CreateGroup(southGroup, $"SouthArchedWindow_{i}", new Vector3(wx, 0f, -halfD));
                float jambH = springY - sillY;

                AddBox(winRoot, "OakSill", oakTrimMat, new Vector3(0f, sillY - 0.02f, 0.05f), new Vector3(winOuterR * 2f + 0.12f, 0.065f, 0.22f));
                AddBox(winRoot, "JambLeft", oakTrimMat, new Vector3(-(winInnerR + winOuterR) * 0.5f, sillY + jambH * 0.5f, 0f), new Vector3(winOuterR - winInnerR, jambH, 0.14f));
                AddBox(winRoot, "JambRight", oakTrimMat, new Vector3((winInnerR + winOuterR) * 0.5f, sillY + jambH * 0.5f, 0f), new Vector3(winOuterR - winInnerR, jambH, 0.14f));
                AddBox(winRoot, "LowerSunlitGlass", sunlitGlassMat, new Vector3(0f, sillY + jambH * 0.5f, -0.02f), new Vector3(winInnerR * 2f, jambH, 0.03f), castShadows: false);
                AddCustomMesh(winRoot, "ArchFrame", southArchFrame, oakTrimMat, new Vector3(0f, springY, 0f), Quaternion.identity, Vector3.one);
                AddCustomMesh(winRoot, "ArchGlass", southArchGlass, sunlitGlassMat, new Vector3(0f, springY, -0.02f), Quaternion.identity, Vector3.one, castShadows: false);
                AddBox(winRoot, "TransomBar", oakTrimMat, new Vector3(0f, springY, 0.01f), new Vector3(winInnerR * 2f, 0.05f, 0.08f));
                AddCylinder(winRoot, "MullionCenter", brassMat, new Vector3(0f, sillY + (jambH + winInnerR) * 0.5f, 0.015f), new Vector3(0.032f, jambH + winInnerR, 0.032f), Vector3.zero);

                AddCustomMesh(
                    southGroup,
                    $"SouthSunbeamPatch_{i}",
                    floorQuadMesh,
                    sunbeamFloorMat,
                    new Vector3(wx + 0.12f, 0.0028f, -halfD + 1.15f),
                    Quaternion.Euler(0f, 5f, 0f),
                    new Vector3(1.58f, 1f, 1.42f),
                    castShadows: false,
                    receiveShadows: false);
            }
        }

        void BuildCeilingBeamsPendantsAndLights()
        {
            float h = m_InnerSize.y;
            var ceilingGroup = CreateGroup(m_ArchitectureRoot, "CeilingBeamsAndLighting");

            Material ceilingPlasterMat = GetOrCreateVinylMaterial("FBF4E4", roughness: 0.72f, subsurface: 0.34f, rimStrength: 0.10f);
            Material beamOakMat = GetOrCreateVinylMaterial("6B452B", roughness: 0.38f, subsurface: 0.20f, rimStrength: 0.22f);
            Material brassMat = GetOrCreateVinylMaterial("E0AD45", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.48f, glow: 0.14f);
            Material globeMat = GetOrCreateVinylMaterial("FFF7DE", roughness: 0.18f, subsurface: 0.40f, rimStrength: 0.30f, glow: 0.94f);

            AddBox(
                ceilingGroup,
                "CeilingPlasterSlab",
                ceilingPlasterMat,
                new Vector3(0f, h + 0.10f, 0f),
                new Vector3(m_InnerSize.x + WallThickness * 2f, 0.20f, m_InnerSize.z + WallThickness * 2f));

            // Five transverse exposed oak rafters + two longitudinal oak purlins.
            float[] beamZPositions = { -3.25f, -1.62f, 0f, 1.62f, 3.25f };
            for (int i = 0; i < beamZPositions.Length; i++)
            {
                AddBox(
                    ceilingGroup,
                    $"ExposedOakBeam_{i}",
                    beamOakMat,
                    new Vector3(0f, h - 0.11f, beamZPositions[i]),
                    new Vector3(m_InnerSize.x, 0.22f, 0.18f));
            }

            AddBox(ceilingGroup, "OakPurlinWest", beamOakMat, new Vector3(-2.35f, h - 0.07f, 0f), new Vector3(0.14f, 0.14f, m_InnerSize.z));
            AddBox(ceilingGroup, "OakPurlinEast", beamOakMat, new Vector3(2.35f, h - 0.07f, 0f), new Vector3(0.14f, 0.14f, m_InnerSize.z));

            // Three sculpted brass-and-frosted-globe pendant lamps suspended from the center and gallery beams.
            Vector3[] pendantAnchors =
            {
                new Vector3(0f, h - 0.22f, 0f),
                new Vector3(-2.35f, h - 0.22f, 1.62f),
                new Vector3(2.35f, h - 0.22f, 1.62f)
            };

            for (int i = 0; i < pendantAnchors.Length; i++)
            {
                Vector3 anchor = pendantAnchors[i];
                var pendant = CreateGroup(ceilingGroup, $"PendantFixture_{i}", anchor);
                AddCylinder(pendant, "CanopyCup", brassMat, new Vector3(0f, -0.02f, 0f), new Vector3(0.16f, 0.04f, 0.16f), Vector3.zero);
                AddCylinder(pendant, "DownRod", brassMat, new Vector3(0f, -0.28f, 0f), new Vector3(0.024f, 0.52f, 0.024f), Vector3.zero);
                AddCylinder(pendant, "BrassCollar", brassMat, new Vector3(0f, -0.53f, 0f), new Vector3(0.13f, 0.05f, 0.13f), Vector3.zero);
                AddSphere(pendant, "FrostedGlassGlobe", globeMat, new Vector3(0f, -0.68f, 0f), new Vector3(0.32f, 0.30f, 0.32f), castShadows: false);
            }

            // Warm amber/cream point lights balanced to keep oatmeal linen rugs and pale vinyl bellies richly shaded without blowing out.
            AddIndoorPointLight(
                ceilingGroup,
                "AtelierCenterKeyLight",
                new Vector3(0f, 3.22f, 0.15f),
                new Color(1.0f, 0.92f, 0.80f, 1f),
                intensity: 0.96f,
                range: 15.5f,
                forcePixel: true);

            AddIndoorPointLight(
                ceilingGroup,
                "PodiumGalleryKeyLight",
                new Vector3(0f, 3.05f, 2.85f),
                new Color(1.0f, 0.89f, 0.74f, 1f),
                intensity: 0.88f,
                range: 11.5f,
                forcePixel: true);

            AddIndoorPointLight(
                ceilingGroup,
                "WestWindowWarmFillLight",
                new Vector3(-3.35f, 2.55f, -0.15f),
                new Color(1.0f, 0.94f, 0.84f, 1f),
                intensity: 0.64f,
                range: 12.0f,
                forcePixel: false);

            AddIndoorPointLight(
                ceilingGroup,
                "EastLoungeWarmFillLight",
                new Vector3(3.25f, 2.65f, -0.35f),
                new Color(1.0f, 0.90f, 0.78f, 1f),
                intensity: 0.60f,
                range: 12.0f,
                forcePixel: false);
        }

        void BuildNorthCollectibleDisplayPodium()
        {
            float halfD = m_InnerSize.z * 0.5f;
            var podiumRoot = CreateGroup(m_ArchitectureRoot, "NorthCollectiblePodium", new Vector3(0f, 0f, halfD - 0.52f));

            Material walnutMat = GetOrCreateVinylMaterial("6B442A", roughness: 0.32f, subsurface: 0.22f, rimStrength: 0.26f);
            Material honeyTopMat = GetOrCreateVinylMaterial("D5A36A", roughness: 0.28f, subsurface: 0.26f, rimStrength: 0.24f);
            Material creamPlinthMat = GetOrCreateVinylMaterial("FAF0DC", roughness: 0.36f, subsurface: 0.34f, rimStrength: 0.22f);
            Material brassMat = GetOrCreateVinylMaterial("E0AD45", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.48f, glow: 0.14f);
            Material ledStripMat = GetOrCreateVinylMaterial("FFEAB5", roughness: 0.20f, subsurface: 0.30f, rimStrength: 0.20f, glow: 0.76f);

            // Recessed glowing warm LED toe-kick base + rounded-end lower gallery stage.
            AddBox(podiumRoot, "ToeKickGlowBase", ledStripMat, new Vector3(0f, 0.022f, 0f), new Vector3(3.96f, 0.044f, 0.76f), castShadows: false);
            AddBox(podiumRoot, "LowerStageBody", walnutMat, new Vector3(0f, 0.095f, 0f), new Vector3(3.80f, 0.11f, 0.84f));
            AddCylinder(podiumRoot, "LowerStageRoundLeft", walnutMat, new Vector3(-1.90f, 0.095f, 0f), new Vector3(0.84f, 0.11f, 0.84f), Vector3.zero);
            AddCylinder(podiumRoot, "LowerStageRoundRight", walnutMat, new Vector3(1.90f, 0.095f, 0f), new Vector3(0.84f, 0.11f, 0.84f), Vector3.zero);

            AddBox(podiumRoot, "LowerStageOakDeck", honeyTopMat, new Vector3(0f, 0.158f, 0f), new Vector3(3.76f, 0.024f, 0.80f));
            AddCylinder(podiumRoot, "LowerDeckRoundLeft", honeyTopMat, new Vector3(-1.88f, 0.158f, 0f), new Vector3(0.80f, 0.024f, 0.80f), Vector3.zero);
            AddCylinder(podiumRoot, "LowerDeckRoundRight", honeyTopMat, new Vector3(1.88f, 0.158f, 0f), new Vector3(0.80f, 0.024f, 0.80f), Vector3.zero);
            AddBox(podiumRoot, "FrontBrassInlay", brassMat, new Vector3(0f, 0.12f, -0.422f), new Vector3(3.72f, 0.024f, 0.014f));

            // Stepped rear showcase riser with three cylindrical vinyl display pedestals.
            AddBox(podiumRoot, "UpperRiserBody", walnutMat, new Vector3(0f, 0.235f, 0.16f), new Vector3(3.10f, 0.13f, 0.44f));
            AddBox(podiumRoot, "UpperRiserTop", creamPlinthMat, new Vector3(0f, 0.308f, 0.16f), new Vector3(3.04f, 0.02f, 0.40f));

            float[] riserPlinthX = { -1.02f, 0f, 1.02f };
            for (int i = 0; i < riserPlinthX.Length; i++)
            {
                float px = riserPlinthX[i];
                AddCylinder(podiumRoot, $"MiniShowcasePlinth_{i}", creamPlinthMat, new Vector3(px, 0.365f, 0.16f), new Vector3(0.32f, 0.10f, 0.32f), Vector3.zero);
                AddCylinder(podiumRoot, $"MiniShowcaseBrassRing_{i}", brassMat, new Vector3(px, 0.420f, 0.16f), new Vector3(0.33f, 0.016f, 0.33f), Vector3.zero);
            }
        }

        void BuildChalkboardAndCorkboardAccents()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;

            Material oakFrameMat = GetOrCreateVinylMaterial("6F482D", roughness: 0.35f, subsurface: 0.20f, rimStrength: 0.24f);
            Material slateBoardMat = GetOrCreateVinylMaterial("1E3B34", roughness: 0.72f, subsurface: 0.22f, rimStrength: 0.14f);
            Material corkMat = GetOrCreateVinylMaterial("C88F56", roughness: 0.76f, subsurface: 0.34f, rimStrength: 0.14f);
            Material creamCardMat = GetOrCreateVinylMaterial("FFFBED", roughness: 0.52f, subsurface: 0.36f, rimStrength: 0.16f);
            Material goldPinMat = GetOrCreateVinylMaterial("FFD246", roughness: 0.18f, subsurface: 0.18f, rimStrength: 0.44f, glow: 0.12f);
            Material coralAccentMat = GetOrCreateVinylMaterial("E55947", roughness: 0.34f, subsurface: 0.32f, rimStrength: 0.24f);
            Material tealAccentMat = GetOrCreateVinylMaterial("398E91", roughness: 0.34f, subsurface: 0.32f, rimStrength: 0.24f);
            Material skyAccentMat = GetOrCreateVinylMaterial("67B7D1", roughness: 0.34f, subsurface: 0.32f, rimStrength: 0.24f);

            // 1. Cozy Club Chalkboard mounted on the East gallery wall with chalk ledge, colored chalks, and vinyl magnets.
            var chalkboard = CreateGroup(m_ArchitectureRoot, "ClubChalkboard", new Vector3(halfW - 0.025f, 2.22f, 0.25f), new Vector3(0f, -90f, 0f));
            AddBox(chalkboard, "OakBackingFrame", oakFrameMat, Vector3.zero, new Vector3(2.44f, 1.36f, 0.045f));
            AddBox(chalkboard, "SlateWritingSurface", slateBoardMat, new Vector3(0f, 0f, 0.018f), new Vector3(2.26f, 1.18f, 0.022f));
            AddBox(chalkboard, "ChalkLedge", oakFrameMat, new Vector3(0f, -0.64f, 0.065f), new Vector3(2.46f, 0.05f, 0.12f));

            AddCylinder(chalkboard, "ChalkWhite", creamCardMat, new Vector3(-0.48f, -0.60f, 0.08f), new Vector3(0.024f, 0.14f, 0.024f), new Vector3(0f, 12f, 90f));
            AddCylinder(chalkboard, "ChalkGold", goldPinMat, new Vector3(-0.24f, -0.60f, 0.08f), new Vector3(0.024f, 0.12f, 0.024f), new Vector3(0f, -8f, 90f));
            AddCylinder(chalkboard, "ChalkCoral", coralAccentMat, new Vector3(0.18f, -0.60f, 0.08f), new Vector3(0.024f, 0.13f, 0.024f), new Vector3(0f, 6f, 90f));
            AddBox(chalkboard, "FeltEraser", oakFrameMat, new Vector3(0.66f, -0.59f, 0.08f), new Vector3(0.18f, 0.05f, 0.07f));

            AddSphere(chalkboard, "MagnetGold", goldPinMat, new Vector3(-0.82f, 0.36f, 0.036f), new Vector3(0.075f, 0.075f, 0.04f));
            AddSphere(chalkboard, "MagnetCoral", coralAccentMat, new Vector3(-0.70f, 0.28f, 0.036f), new Vector3(0.065f, 0.065f, 0.04f));
            AddSphere(chalkboard, "MagnetTeal", tealAccentMat, new Vector3(0.78f, 0.34f, 0.036f), new Vector3(0.075f, 0.075f, 0.04f));
            AddBox(chalkboard, "PinnedScheduleNote", creamCardMat, new Vector3(0.74f, 0.16f, 0.032f), new Vector3(0.36f, 0.42f, 0.008f), new Vector3(0f, 0f, -4f));

            // 2. Cozy Club Corkboard mounted on the North-West wall with pinned Polaroid snapshots and gold thumbtacks.
            var corkboard = CreateGroup(m_ArchitectureRoot, "ClubCorkboard", new Vector3(-3.35f, 2.24f, halfD - 0.025f), new Vector3(0f, 180f, 0f));
            AddBox(corkboard, "CorkFrame", oakFrameMat, Vector3.zero, new Vector3(1.88f, 1.24f, 0.045f));
            AddBox(corkboard, "CorkSurface", corkMat, new Vector3(0f, 0f, 0.018f), new Vector3(1.72f, 1.08f, 0.020f));

            Material[] photoArtMats = { tealAccentMat, coralAccentMat, skyAccentMat, goldPinMat };
            Vector3[] cardPositions =
            {
                new Vector3(-0.52f, 0.18f, 0.032f),
                new Vector3(-0.04f, 0.22f, 0.032f),
                new Vector3(0.48f, 0.16f, 0.032f),
                new Vector3(-0.28f, -0.24f, 0.032f),
                new Vector3(0.26f, -0.22f, 0.032f)
            };
            float[] cardAngles = { 5f, -4f, 6f, -5f, 3f };

            for (int i = 0; i < cardPositions.Length; i++)
            {
                Vector3 pos = cardPositions[i];
                var card = CreateGroup(corkboard, $"PolaroidCard_{i}", pos, new Vector3(0f, 0f, cardAngles[i]));
                AddBox(card, "PhotoMat", creamCardMat, Vector3.zero, new Vector3(0.32f, 0.36f, 0.008f));
                AddBox(card, "PhotoArt", photoArtMats[i % photoArtMats.Length], new Vector3(0f, 0.03f, 0.005f), new Vector3(0.26f, 0.24f, 0.006f));
                AddSphere(card, "Thumbtack", goldPinMat, new Vector3(0f, 0.15f, 0.014f), new Vector3(0.038f, 0.038f, 0.038f));
            }

            // 3. Matching floating oak club trophy & artbook shelf on the North-East wall panel.
            var wallShelf = CreateGroup(m_ArchitectureRoot, "ClubTrophyShelf", new Vector3(3.35f, 2.08f, halfD - 0.14f));
            AddBox(wallShelf, "FloatingOakPlank", oakFrameMat, Vector3.zero, new Vector3(1.56f, 0.055f, 0.26f));
            AddBox(wallShelf, "ArtBookTeal", tealAccentMat, new Vector3(-0.46f, 0.16f, 0.02f), new Vector3(0.07f, 0.26f, 0.19f));
            AddBox(wallShelf, "ArtBookCoral", coralAccentMat, new Vector3(-0.38f, 0.15f, 0.02f), new Vector3(0.065f, 0.24f, 0.18f));
            AddBox(wallShelf, "ArtBookCream", creamCardMat, new Vector3(-0.29f, 0.14f, 0.02f), new Vector3(0.06f, 0.22f, 0.18f), new Vector3(0f, 0f, -11f));
            AddCylinder(wallShelf, "TrophyBase", oakFrameMat, new Vector3(0.36f, 0.055f, 0.01f), new Vector3(0.15f, 0.05f, 0.15f), Vector3.zero);
            AddCylinder(wallShelf, "TrophyStem", goldPinMat, new Vector3(0.36f, 0.13f, 0.01f), new Vector3(0.05f, 0.12f, 0.05f), Vector3.zero);
            AddSphere(wallShelf, "TrophyCup", goldPinMat, new Vector3(0.36f, 0.24f, 0.01f), new Vector3(0.18f, 0.18f, 0.18f));
        }

        void BuildNorthPhotoGalleryWall()
        {
            float halfD = m_InnerSize.z * 0.5f;
            var galleryRoot = CreateGroup(m_ArchitectureRoot, "NorthPhotoGalleryWall");

            Material walnutMat = GetOrCreateVinylMaterial("5B3923", roughness: 0.32f, subsurface: 0.18f, rimStrength: 0.26f);
            Material walnutRailMat = GetOrCreateVinylMaterial("6D462B", roughness: 0.30f, subsurface: 0.20f, rimStrength: 0.28f);
            Material linenMatBoard = GetOrCreateVinylMaterial("F7EFE0", roughness: 0.72f, subsurface: 0.28f, rimStrength: 0.10f);
            Material brassMat = GetOrCreateVinylMaterial("E0AE46", roughness: 0.16f, subsurface: 0.14f, rimStrength: 0.50f, glow: 0.12f);
            Material crimsonClaspMat = GetOrCreateVinylMaterial("B53023", roughness: 0.28f, subsurface: 0.24f, rimStrength: 0.28f);

            // Three museum-grade walnut-and-brass frames positioned across the open center of the North Gallery Wall,
            // hung cleanly above the oak chair rail (y = 1.31m) and sofa backrest so all three frames stay in eye-level view.
            float[] frameX = { -1.46f, 0.00f, 1.46f };
            float[] frameY = { 1.84f, 1.90f, 1.84f };
            float[] frameWidths = { 1.22f, 1.34f, 1.22f };
            float[] frameHeights = { 0.82f, 0.90f, 0.82f };
            float[] canvasWidths = { 0.98f, 1.10f, 0.98f };
            float[] canvasHeights = { 0.60f, 0.68f, 0.60f };

            const float railWidth = 0.068f;
            const float railDepth = 0.026f;
            const float bevelWidth = 0.014f;
            const float bevelDepth = 0.010f;
            const float pinDropHeight = 0.095f;
            const float cordSpreadHalfX = 0.14f;
            float cordLength = Mathf.Sqrt(cordSpreadHalfX * cordSpreadHalfX + pinDropHeight * pinDropHeight);
            float cordTiltDeg = Mathf.Atan2(cordSpreadHalfX, pinDropHeight) * Mathf.Rad2Deg;

            for (int i = 0; i < GalleryFrameCount; i++)
            {
                float fw = frameWidths[i];
                float fh = frameHeights[i];
                float cw = canvasWidths[i];
                float ch = canvasHeights[i];

                var frameGroup = CreateGroup(
                    galleryRoot,
                    $"ClubGalleryFrame_{i}",
                    new Vector3(frameX[i], frameY[i], halfD - 0.032f));

                // 1. Solid walnut backing slab flush against the north plaster wall.
                AddBox(frameGroup, "WalnutBackingSlab", walnutMat, new Vector3(0f, 0f, 0.010f), new Vector3(fw, fh, 0.044f));

                // 2. Four raised perimeter walnut molding rails for authentic 3D museum depth.
                AddBox(frameGroup, "WalnutRailTop", walnutRailMat, new Vector3(0f, fh * 0.5f - railWidth * 0.5f, -0.022f), new Vector3(fw, railWidth, railDepth));
                AddBox(frameGroup, "WalnutRailBottom", walnutRailMat, new Vector3(0f, -fh * 0.5f + railWidth * 0.5f, -0.022f), new Vector3(fw, railWidth, railDepth));
                float innerRailH = fh - railWidth * 2f;
                AddBox(frameGroup, "WalnutRailLeft", walnutRailMat, new Vector3(-fw * 0.5f + railWidth * 0.5f, 0f, -0.022f), new Vector3(railWidth, innerRailH, railDepth));
                AddBox(frameGroup, "WalnutRailRight", walnutRailMat, new Vector3(fw * 0.5f - railWidth * 0.5f, 0f, -0.022f), new Vector3(railWidth, innerRailH, railDepth));

                // 3. Warm cream linen inner mat board recessed inside the walnut molding.
                float matW = fw - railWidth * 2f + 0.004f;
                float matH = fh - railWidth * 2f + 0.004f;
                AddBox(frameGroup, "CreamLinenMatBoard", linenMatBoard, new Vector3(0f, 0f, -0.015f), new Vector3(matW, matH, 0.014f), castShadows: false);

                // 4. Delicate brass inner bevel strips framing the photo canvas opening.
                AddBox(frameGroup, "BrassBevelTop", brassMat, new Vector3(0f, ch * 0.5f + bevelWidth * 0.5f, -0.023f), new Vector3(cw + bevelWidth * 2f, bevelWidth, bevelDepth), castShadows: false);
                AddBox(frameGroup, "BrassBevelBottom", brassMat, new Vector3(0f, -ch * 0.5f - bevelWidth * 0.5f, -0.023f), new Vector3(cw + bevelWidth * 2f, bevelWidth, bevelDepth), castShadows: false);
                AddBox(frameGroup, "BrassBevelLeft", brassMat, new Vector3(-cw * 0.5f - bevelWidth * 0.5f, 0f, -0.023f), new Vector3(bevelWidth, ch, bevelDepth), castShadows: false);
                AddBox(frameGroup, "BrassBevelRight", brassMat, new Vector3(cw * 0.5f + bevelWidth * 0.5f, 0f, -0.023f), new Vector3(bevelWidth, ch, bevelDepth), castShadows: false);

                // 5. Top crimson-and-gold Foldbook hanging clasp, braided brass hanging cords, wall pin, and lower brass museum plaque.
                AddBox(frameGroup, "FoldbookClaspGold", brassMat, new Vector3(0f, fh * 0.5f, -0.036f), new Vector3(0.13f, 0.044f, 0.012f), castShadows: false);
                AddBox(frameGroup, "FoldbookClaspCrimson", crimsonClaspMat, new Vector3(0f, fh * 0.5f, -0.041f), new Vector3(0.088f, 0.026f, 0.008f), castShadows: false);
                AddBox(frameGroup, "MuseumBrassPlaque", brassMat, new Vector3(0f, -fh * 0.5f + railWidth * 0.5f, -0.036f), new Vector3(0.16f, 0.028f, 0.006f), castShadows: false);

                AddCylinder(
                    frameGroup,
                    "HangingCordLeft",
                    brassMat,
                    new Vector3(-cordSpreadHalfX * 0.5f, fh * 0.5f + pinDropHeight * 0.5f, 0.008f),
                    new Vector3(0.010f, cordLength, 0.010f),
                    new Vector3(0f, 0f, -cordTiltDeg),
                    castShadows: false);
                AddCylinder(
                    frameGroup,
                    "HangingCordRight",
                    brassMat,
                    new Vector3(cordSpreadHalfX * 0.5f, fh * 0.5f + pinDropHeight * 0.5f, 0.008f),
                    new Vector3(0.010f, cordLength, 0.010f),
                    new Vector3(0f, 0f, cordTiltDeg),
                    castShadows: false);
                AddSphere(
                    frameGroup,
                    "BrassWallPin",
                    brassMat,
                    new Vector3(0f, fh * 0.5f + pinDropHeight, 0.002f),
                    new Vector3(0.042f, 0.042f, 0.032f),
                    castShadows: false);

                // 6. Forward-facing (-Z) custom UV photo canvas quad positioned slightly in front of the linen mat.
                Mesh photoQuadMesh = BuildGalleryPhotoQuadMesh(cw, ch, i);
                Texture2D placeholderTex = CreateGalleryPlaceholderTexture(i);
                Shader photoShader = Shader.Find("Unlit/Texture")
                    ?? Shader.Find("Sprites/Default")
                    ?? ResolveVinylShader();
                var photoMat = new Material(photoShader)
                {
                    name = $"ClubGalleryPhotoMat_{i}"
                };
                if (photoMat.HasProperty(ColorPropId))
                {
                    photoMat.SetColor(ColorPropId, Color.white);
                }

                ApplyMaterialTexture(photoMat, placeholderTex);

                AddCustomMesh(
                    frameGroup,
                    "PhotoCanvasQuad",
                    photoQuadMesh,
                    photoMat,
                    new Vector3(0f, 0f, -0.0265f),
                    Quaternion.identity,
                    Vector3.one,
                    castShadows: false,
                    receiveShadows: false);

                m_GalleryFrameMeshes.Add(photoQuadMesh);
                m_GalleryFrameMaterials.Add(photoMat);
                m_GalleryPlaceholderTextures.Add(placeholderTex);
                m_GalleryFrameAspects.Add(cw / ch);
            }
        }

        static void ApplyMaterialTexture(Material mat, Texture texture)
        {
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty(MainTexPropId))
            {
                mat.SetTexture(MainTexPropId, texture);
            }
            else
            {
                mat.mainTexture = texture;
            }
        }

        static void ApplyGalleryQuadUvs(Mesh mesh, float uMin, float uMax, float vMin, float vMax)
        {
            mesh.uv = new[]
            {
                new Vector2(uMin, vMin),
                new Vector2(uMax, vMin),
                new Vector2(uMax, vMax),
                new Vector2(uMin, vMax)
            };
        }

        static Mesh BuildGalleryPhotoQuadMesh(float width, float height, int slotIndex)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            var mesh = new Mesh
            {
                name = $"ClubGalleryPhotoQuad_{slotIndex}",
                vertices = new[]
                {
                    new Vector3(-hw, -hh, 0f),
                    new Vector3(hw, -hh, 0f),
                    new Vector3(hw, hh, 0f),
                    new Vector3(-hw, hh, 0f)
                },
                normals = new[]
                {
                    Vector3.back,
                    Vector3.back,
                    Vector3.back,
                    Vector3.back
                },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f)
                },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Texture2D CreateGalleryPlaceholderTexture(int slotIndex)
        {
            const int width = 256;
            const int height = 160;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
            {
                name = $"ClubGalleryPlaceholder_{slotIndex}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color creamBg = new Color(0.965f, 0.935f, 0.865f, 1f);
            Color tealDeep = new Color(0.145f, 0.365f, 0.375f, 1f);
            Color tealSoft = new Color(0.245f, 0.515f, 0.520f, 1f);
            Color goldWarm = new Color(0.825f, 0.635f, 0.265f, 1f);
            Color ochreSoft = new Color(0.860f, 0.725f, 0.455f, 1f);
            Color crimsonSeal = new Color(0.710f, 0.210f, 0.165f, 1f);

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (float)(width - 1);
                    float grain = (Mathf.Sin(x * 0.43f + y * 0.29f) + Mathf.Cos(x * 0.19f - y * 0.51f)) * 0.008f;
                    Color c = new Color(
                        creamBg.r + grain - ny * 0.025f,
                        creamBg.g + grain - ny * 0.022f,
                        creamBg.b + grain - ny * 0.015f,
                        1f);

                    float edgeX = Mathf.Min(nx, 1f - nx);
                    float edgeY = Mathf.Min(ny, 1f - ny);
                    float edge = Mathf.Min(edgeX * 1.6f, edgeY);

                    if (edge > 0.042f && edge < 0.056f)
                    {
                        c = tealDeep;
                    }
                    else if (edge > 0.072f && edge < 0.082f)
                    {
                        c = goldWarm;
                    }
                    else if (edge >= 0.095f)
                    {
                        float cx = (nx - 0.5f) * (width / (float)height);
                        float cy = ny - 0.5f;

                        if (slotIndex == 0)
                        {
                            // Foldbook architectural arch & layered evening hills with golden sun.
                            float sunDist = Mathf.Sqrt((cx - 0.24f) * (cx - 0.24f) + (cy - 0.14f) * (cy - 0.14f));
                            if (sunDist < 0.125f)
                            {
                                c = goldWarm;
                            }

                            float archDist = Mathf.Sqrt(cx * cx + (cy + 0.08f) * (cy + 0.08f));
                            if (cy > -0.18f && archDist > 0.27f && archDist < 0.305f)
                            {
                                c = ochreSoft;
                            }

                            float hillBack = -0.10f + Mathf.Sin(nx * 5.2f + 0.5f) * 0.09f;
                            float hillFront = -0.22f + Mathf.Cos(nx * 4.4f - 0.8f) * 0.07f;
                            if (cy < hillBack)
                            {
                                c = tealSoft;
                            }

                            if (cy < hillFront)
                            {
                                c = tealDeep;
                            }
                        }
                        else if (slotIndex == 1)
                        {
                            // Centerpiece Foldbook geometric diamond emblem with crimson wax crest.
                            float diamond = Mathf.Abs(cx) * 0.72f + Mathf.Abs(cy);
                            if (diamond < 0.34f && diamond > 0.305f)
                            {
                                c = tealDeep;
                            }
                            else if (diamond < 0.27f)
                            {
                                c = (cx + cy) > 0f ? tealSoft : tealDeep;
                            }

                            float innerDiamond = Mathf.Abs(cx) * 0.72f + Mathf.Abs(cy);
                            if (innerDiamond < 0.155f)
                            {
                                c = creamBg;
                            }

                            if (innerDiamond < 0.125f && innerDiamond > 0.105f)
                            {
                                c = goldWarm;
                            }

                            float sealDist = Mathf.Sqrt(cx * cx + cy * cy);
                            if (sealDist < 0.062f)
                            {
                                c = crimsonSeal;
                            }
                        }
                        else
                        {
                            // Right editorial print: geometric stepped terrace & golden crescent.
                            float moonDist = Mathf.Sqrt((cx + 0.24f) * (cx + 0.24f) + (cy - 0.15f) * (cy - 0.15f));
                            float cutDist = Mathf.Sqrt((cx + 0.18f) * (cx + 0.18f) + (cy - 0.19f) * (cy - 0.19f));
                            if (moonDist < 0.12f && cutDist > 0.10f)
                            {
                                c = goldWarm;
                            }

                            float waveA = -0.06f + Mathf.Sin(nx * 6.0f - 1.1f) * 0.08f;
                            float waveB = -0.20f + Mathf.Sin(nx * 4.8f + 0.7f) * 0.06f;
                            if (cy < waveA)
                            {
                                c = ochreSoft;
                            }

                            if (cy < waveB)
                            {
                                c = tealDeep;
                            }

                            if (Mathf.Abs(cx - 0.18f) < 0.16f && Mathf.Abs(cy + 0.02f) < 0.012f)
                            {
                                c = tealDeep;
                            }
                        }
                    }

                    pixels[y * width + x] = new Color(
                        Mathf.Clamp01(c.r),
                        Mathf.Clamp01(c.g),
                        Mathf.Clamp01(c.b),
                        1f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return tex;
        }

        Material GetOrCreateSoftSunbeamFloorMaterial()
        {
            if (m_SunbeamFloorMaterial != null)
            {
                return m_SunbeamFloorMaterial;
            }

            m_SunbeamFloorMaterial = CreateSoftSunbeamFloorMaterial();
            return m_SunbeamFloorMaterial;
        }

        Material CreateSoftSunbeamFloorMaterial()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = "ClubStudioSoftSunbeamWash",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            // Warm golden afternoon daylight (#FFE6A3) with smooth cosine edge feathering and soft mullion shadow bands.
            const float sunR = 1.0f;
            const float sunG = 230f / 255f;
            const float sunB = 163f / 255f;
            const float peakAlpha = 0.24f;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float featherV = SmoothCosineEdgeFeather(v, 0.26f);

                // Soft primary center mullion shadow band running across the sunbeam width.
                float mullionV = 1f - 0.34f * Mathf.Exp(-((v - 0.50f) * (v - 0.50f)) / (2f * 0.042f * 0.042f));

                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float featherU = SmoothCosineEdgeFeather(u, 0.26f);

                    // Subtle transom shadow band and gentle radial warmth concentration.
                    float mullionU = 1f - 0.22f * Mathf.Exp(-((u - 0.52f) * (u - 0.52f)) / (2f * 0.048f * 0.048f));
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float radialSoftness = Mathf.Clamp01(1f - 0.22f * (dx * dx + dy * dy));

                    float alpha = peakAlpha * featherU * featherV * mullionU * mullionV * radialSoftness;
                    if (x == 0 || x == size - 1 || y == 0 || y == size - 1)
                    {
                        alpha = 0f;
                    }

                    pixels[y * size + x] = new Color(sunR, sunG, sunB, Mathf.Clamp01(alpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);

            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("UI/Default")
                ?? ResolveVinylShader();
            var mat = new Material(shader)
            {
                name = "ClubStudioSoftSunbeamFloorMat"
            };
            ApplyMaterialTexture(mat, tex);
            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, new Color(1f, 0.93f, 0.72f, 0.45f));
            }

            m_OwnedMaterials.Add(mat);
            return mat;
        }

        static float SmoothCosineEdgeFeather(float t, float margin)
        {
            if (t <= 0f || t >= 1f)
            {
                return 0f;
            }

            float distToEdge = Mathf.Min(t, 1f - t);
            if (distToEdge >= margin)
            {
                return 1f;
            }

            float normalized = Mathf.Clamp01(distToEdge / margin);
            return 0.5f - 0.5f * Mathf.Cos(Mathf.PI * normalized);
        }

        Mesh GetOrCreateHorizontalFloorQuadMesh()
        {
            if (m_FloorQuadMesh == null)
            {
                m_FloorQuadMesh = BuildHorizontalFloorQuadMesh();
            }

            return m_FloorQuadMesh;
        }

        Mesh BuildHorizontalFloorQuadMesh()
        {
            var mesh = new Mesh
            {
                name = "ClubStudioHorizontalFloorQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, 0.5f),
                    new Vector3(-0.5f, 0f, 0.5f)
                },
                normals = new[]
                {
                    Vector3.up,
                    Vector3.up,
                    Vector3.up,
                    Vector3.up
                },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f)
                },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        Material CreateWovenRugCenterMaterial()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = "ClubStudioWovenRug",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float ny = y / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));

                    // Warm woven oatmeal-linen threads with subtle herringbone alternation and double teal/gold inset frame.
                    int warp = (x / 4) & 1;
                    int weft = (y / 4) & 1;
                    float weave = ((warp ^ weft) == 0 ? 1.0f : -1.0f) * 0.026f;
                    float grain = Mathf.Sin(x * 0.55f) * 0.012f + Mathf.Cos(y * 0.58f) * 0.012f;

                    float r = 0.77f + weave + grain;
                    float g = 0.67f + weave * 0.95f + grain;
                    float b = 0.52f + weave * 0.85f + grain;

                    if (edge > 0.032f && edge < 0.048f)
                    {
                        r = 0.16f + weave * 0.4f;
                        g = 0.42f + weave * 0.4f;
                        b = 0.43f + weave * 0.4f;
                    }
                    else if (edge > 0.062f && edge < 0.072f)
                    {
                        r = 0.78f;
                        g = 0.60f;
                        b = 0.25f;
                    }
                    else
                    {
                        // Subtle geometric diamond lattice motif across the center field.
                        float u = Mathf.Repeat(nx * 6f, 1f) - 0.5f;
                        float v = Mathf.Repeat(ny * 4f, 1f) - 0.5f;
                        float diamond = Mathf.Abs(u) + Mathf.Abs(v);
                        if (Mathf.Abs(diamond - 0.36f) < 0.024f)
                        {
                            r -= 0.065f;
                            g -= 0.055f;
                            b -= 0.045f;
                        }
                    }

                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(r),
                        Mathf.Clamp01(g),
                        Mathf.Clamp01(b),
                        1f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);

            var mat = new Material(ResolveVinylShader())
            {
                name = "ClubStudioVinyl_WovenRug",
                enableInstancing = true
            };
            if (mat.HasProperty(MainTexPropId)) mat.SetTexture(MainTexPropId, tex);
            if (mat.HasProperty(ColorPropId)) mat.SetColor(ColorPropId, Color.white);
            if (mat.HasProperty(RoughnessPropId)) mat.SetFloat(RoughnessPropId, 0.92f);
            if (mat.HasProperty(SubsurfacePropId)) mat.SetFloat(SubsurfacePropId, 0.06f);
            if (mat.HasProperty(SubsurfaceColorPropId)) mat.SetColor(SubsurfaceColorPropId, new Color(0.95f, 0.76f, 0.50f, 1f));
            if (mat.HasProperty(RimStrengthPropId)) mat.SetFloat(RimStrengthPropId, 0.03f);
            if (mat.HasProperty(GlowPropId)) mat.SetFloat(GlowPropId, 0f);
            if (mat.HasProperty(UseVertexColorPropId)) mat.SetFloat(UseVertexColorPropId, 0f);
            m_OwnedMaterials.Add(mat);
            return mat;
        }

        void AddIndoorPointLight(
            Transform parent,
            string name,
            Vector3 localPos,
            Color color,
            float intensity,
            float range,
            bool forcePixel)
        {
            var go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPos;

            Light pointLight = go.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = color;
            pointLight.intensity = intensity;
            pointLight.range = range;
            pointLight.shadows = LightShadows.None;
            pointLight.renderMode = forcePixel ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            m_IndoorLights.Add(pointLight);
        }

        static Transform CreateGroup(Transform parent, string name, Vector3 localPos = default, Vector3 localEuler = default)
        {
            var go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(localEuler);
            t.localScale = Vector3.one;
            return t;
        }

        GameObject AddBox(
            Transform parent,
            string name,
            Material material,
            Vector3 localPos,
            Vector3 size,
            Vector3 localEuler = default,
            bool castShadows = true)
        {
            m_BoxMesh ??= BuildUnitBoxMesh();
            return AddCustomMesh(parent, name, m_BoxMesh, material, localPos, Quaternion.Euler(localEuler), size, castShadows);
        }

        GameObject AddCylinder(
            Transform parent,
            string name,
            Material material,
            Vector3 localPos,
            Vector3 diameterAndHeight,
            Vector3 localEuler,
            bool castShadows = true)
        {
            m_CylinderMesh ??= BuildUnitCylinderMesh(24);
            return AddCustomMesh(parent, name, m_CylinderMesh, material, localPos, Quaternion.Euler(localEuler), diameterAndHeight, castShadows);
        }

        GameObject AddSphere(
            Transform parent,
            string name,
            Material material,
            Vector3 localPos,
            Vector3 scaleDiameter,
            bool castShadows = true)
        {
            m_SphereMesh ??= BuildUnitSphereMesh(20, 14);
            return AddCustomMesh(parent, name, m_SphereMesh, material, localPos, Quaternion.identity, scaleDiameter, castShadows);
        }

        static GameObject AddCustomMesh(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            bool castShadows = true,
            bool receiveShadows = true)
        {
            var go = new GameObject(name);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            t.localScale = localScale;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            return go;
        }

        Mesh BuildUnitBoxMesh()
        {
            const float h = 0.5f;
            Vector3[] c =
            {
                new Vector3(-h, -h,  h), new Vector3( h, -h,  h), new Vector3( h, -h, -h), new Vector3(-h, -h, -h),
                new Vector3(-h,  h,  h), new Vector3( h,  h,  h), new Vector3( h,  h, -h), new Vector3(-h,  h, -h)
            };

            Vector3[] vertices =
            {
                c[0], c[1], c[2], c[3],
                c[7], c[4], c[0], c[3],
                c[4], c[5], c[1], c[0],
                c[6], c[7], c[3], c[2],
                c[5], c[6], c[2], c[1],
                c[7], c[6], c[5], c[4]
            };

            Vector3[] normals =
            {
                Vector3.down, Vector3.down, Vector3.down, Vector3.down,
                Vector3.left, Vector3.left, Vector3.left, Vector3.left,
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                Vector3.right, Vector3.right, Vector3.right, Vector3.right,
                Vector3.up, Vector3.up, Vector3.up, Vector3.up
            };

            var uvs = new Vector2[24];
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int vBase = face * 4;
                uvs[vBase] = new Vector2(0f, 1f);
                uvs[vBase + 1] = new Vector2(1f, 1f);
                uvs[vBase + 2] = new Vector2(1f, 0f);
                uvs[vBase + 3] = new Vector2(0f, 0f);

                int tBase = face * 6;
                triangles[tBase] = vBase + 3;
                triangles[tBase + 1] = vBase + 1;
                triangles[tBase + 2] = vBase;
                triangles[tBase + 3] = vBase + 3;
                triangles[tBase + 4] = vBase + 2;
                triangles[tBase + 5] = vBase + 1;
            }

            var mesh = new Mesh
            {
                name = "ClubStudioUnitBox",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        Mesh BuildUnitCylinderMesh(int segments)
        {
            int ringCols = segments + 1;
            var verts = new List<Vector3>(ringCols * 4 + 2);
            var norms = new List<Vector3>(ringCols * 4 + 2);
            var uvs = new List<Vector2>(ringCols * 4 + 2);
            var tris = new List<int>(segments * 12);

            // Smooth radial side wall (diameter 1.0 -> radius 0.5, height 1.0 -> y in [-0.5, +0.5]).
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector3 radial = new Vector3(cos, 0f, sin);

                verts.Add(new Vector3(cos * 0.5f, -0.5f, sin * 0.5f));
                norms.Add(radial);
                uvs.Add(new Vector2(u, 0f));

                verts.Add(new Vector3(cos * 0.5f, 0.5f, sin * 0.5f));
                norms.Add(radial);
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;

                tris.Add(b0);
                tris.Add(t0);
                tris.Add(b1);

                tris.Add(b1);
                tris.Add(t0);
                tris.Add(t1);
            }

            // Top cap (+Y)
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * 0.5f, 0.5f, sin * 0.5f));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + i + 1);
                tris.Add(topCenter + 1 + i);
            }

            // Bottom cap (-Y)
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f));
            norms.Add(Vector3.down);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * 0.5f, -0.5f, sin * 0.5f));
                norms.Add(Vector3.down);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin * 0.5f + 0.5f));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + i + 1);
            }

            var mesh = new Mesh
            {
                name = "ClubStudioUnitCylinder",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray()
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        Mesh BuildUnitSphereMesh(int longitudeSegments, int latitudeSegments)
        {
            int vertCols = longitudeSegments + 1;
            int vertRows = latitudeSegments + 1;
            var vertices = new Vector3[vertCols * vertRows];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[longitudeSegments * latitudeSegments * 6];

            int vIndex = 0;
            for (int lat = 0; lat <= latitudeSegments; lat++)
            {
                float v = (float)lat / latitudeSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= longitudeSegments; lon++)
                {
                    float u = (float)lon / longitudeSegments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 normal = new Vector3(
                        sinPhi * Mathf.Cos(theta),
                        cosPhi,
                        sinPhi * Mathf.Sin(theta));
                    normals[vIndex] = normal;
                    vertices[vIndex] = normal * 0.5f;
                    uvs[vIndex] = new Vector2(u, v);
                    vIndex++;
                }
            }

            int tIndex = 0;
            for (int lat = 0; lat < latitudeSegments; lat++)
            {
                for (int lon = 0; lon < longitudeSegments; lon++)
                {
                    int current = lat * vertCols + lon;
                    int next = current + vertCols;

                    triangles[tIndex++] = current;
                    triangles[tIndex++] = current + 1;
                    triangles[tIndex++] = next;

                    triangles[tIndex++] = current + 1;
                    triangles[tIndex++] = next + 1;
                    triangles[tIndex++] = next;
                }
            }

            var mesh = new Mesh
            {
                name = "ClubStudioUnitSphere",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        // Extruded 3D semicircular arch ring in XY plane (y >= 0), thickness along Z [-halfT, +halfT].
        Mesh BuildSemicircularArchMesh(float innerRadius, float outerRadius, float thickness, int segments)
        {
            float halfT = thickness * 0.5f;
            var verts = new List<Vector3>((segments + 1) * 8);
            var norms = new List<Vector3>((segments + 1) * 8);
            var uvs = new List<Vector2>((segments + 1) * 8);
            var tris = new List<int>(segments * 24);

            // 1. Front face (+Z, facing room interior)
            int frontBase = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                verts.Add(new Vector3(cos * innerRadius, sin * innerRadius, halfT));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(t, 0f));

                verts.Add(new Vector3(cos * outerRadius, sin * outerRadius, halfT));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = frontBase + i * 2;
                tris.Add(i0);
                tris.Add(i0 + 2);
                tris.Add(i0 + 1);

                tris.Add(i0 + 1);
                tris.Add(i0 + 2);
                tris.Add(i0 + 3);
            }

            // 2. Back face (-Z)
            int backBase = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                verts.Add(new Vector3(cos * innerRadius, sin * innerRadius, -halfT));
                norms.Add(Vector3.back);
                uvs.Add(new Vector2(t, 0f));

                verts.Add(new Vector3(cos * outerRadius, sin * outerRadius, -halfT));
                norms.Add(Vector3.back);
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = backBase + i * 2;
                tris.Add(i0);
                tris.Add(i0 + 1);
                tris.Add(i0 + 2);

                tris.Add(i0 + 1);
                tris.Add(i0 + 3);
                tris.Add(i0 + 2);
            }

            // 3. Smooth outer curved extrados
            int outerBase = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                verts.Add(radial * outerRadius + new Vector3(0f, 0f, halfT));
                norms.Add(radial);
                uvs.Add(new Vector2(t, 0f));

                verts.Add(radial * outerRadius + new Vector3(0f, 0f, -halfT));
                norms.Add(radial);
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = outerBase + i * 2;
                tris.Add(i0);
                tris.Add(i0 + 2);
                tris.Add(i0 + 1);

                tris.Add(i0 + 1);
                tris.Add(i0 + 2);
                tris.Add(i0 + 3);
            }

            // 4. Smooth inner curved intrados (soffit)
            int innerBase = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

                verts.Add(radial * innerRadius + new Vector3(0f, 0f, halfT));
                norms.Add(-radial);
                uvs.Add(new Vector2(t, 0f));

                verts.Add(radial * innerRadius + new Vector3(0f, 0f, -halfT));
                norms.Add(-radial);
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = innerBase + i * 2;
                tris.Add(i0);
                tris.Add(i0 + 1);
                tris.Add(i0 + 2);

                tris.Add(i0 + 1);
                tris.Add(i0 + 3);
                tris.Add(i0 + 2);
            }

            var mesh = new Mesh
            {
                name = "ClubStudioArchExtrusion",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray()
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        // Filled 3D double-sided semicircular glass lunette disc in XY plane (y >= 0).
        Mesh BuildFilledHalfDiscMesh(float radius, float thickness, int segments)
        {
            float halfT = thickness * 0.5f;
            var verts = new List<Vector3>((segments + 2) * 2);
            var norms = new List<Vector3>((segments + 2) * 2);
            var uvs = new List<Vector2>((segments + 2) * 2);
            var tris = new List<int>(segments * 6);

            // Front (+Z)
            int frontCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, halfT));
            norms.Add(Vector3.forward);
            uvs.Add(new Vector2(0.5f, 0f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * radius, sin * radius, halfT));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(frontCenter);
                tris.Add(frontCenter + 1 + i + 1);
                tris.Add(frontCenter + 1 + i);
            }

            // Back (-Z)
            int backCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, -halfT));
            norms.Add(Vector3.back);
            uvs.Add(new Vector2(0.5f, 0f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = ((float)i / segments) * Mathf.PI;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts.Add(new Vector3(cos * radius, sin * radius, -halfT));
                norms.Add(Vector3.back);
                uvs.Add(new Vector2(cos * 0.5f + 0.5f, sin));
            }

            for (int i = 0; i < segments; i++)
            {
                tris.Add(backCenter);
                tris.Add(backCenter + 1 + i);
                tris.Add(backCenter + 1 + i + 1);
            }

            var mesh = new Mesh
            {
                name = "ClubStudioLunetteGlass",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray()
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(ClubRoomBuilder));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            m_IsBuilt = false;
            m_IndoorLights.Clear();
            m_MaterialCache.Clear();

            if (m_Root != null)
            {
                m_Root.gameObject.SetActive(false);
                ClubUnityObject.DestroySafe(m_Root.gameObject);
                m_Root = null;
                m_ArchitectureRoot = null;
                m_ItemsRoot = null;
            }

            for (int i = 0; i < m_OwnedMeshes.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_OwnedMeshes[i]);
            }

            m_OwnedMeshes.Clear();
            m_BoxMesh = null;
            m_CylinderMesh = null;
            m_SphereMesh = null;
            m_FloorQuadMesh = null;

            for (int i = 0; i < m_OwnedMaterials.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_OwnedMaterials[i]);
            }

            m_OwnedMaterials.Clear();
            m_SunbeamFloorMaterial = null;

            for (int i = 0; i < m_OwnedTextures.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_OwnedTextures[i]);
            }

            m_OwnedTextures.Clear();

            for (int i = 0; i < m_GalleryFrameMeshes.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_GalleryFrameMeshes[i]);
            }

            m_GalleryFrameMeshes.Clear();

            for (int i = 0; i < m_GalleryFrameMaterials.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_GalleryFrameMaterials[i]);
            }

            m_GalleryFrameMaterials.Clear();

            for (int i = 0; i < m_GalleryPlaceholderTextures.Count; i++)
            {
                ClubUnityObject.DestroySafe(m_GalleryPlaceholderTextures[i]);
            }

            m_GalleryPlaceholderTextures.Clear();
            m_GalleryFrameAspects.Clear();
        }
    }
}
