// Module responsibility: Procedural assembly, custom archival texture generation, exhibit highlighting,
// and deterministic Unity resource disposal for the full-3D University History Hall.
// Adjacent modules: Uses OpenCampus/VinylSurface shader; owned and driven by HistoryHallController.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.HistoryHall
{
    /// <summary>
    /// Builds and owns the full-3D museum-grade University History Hall (14.0m x 4.6m x 11.2m inner volume),
    /// featuring a travertine marble floor with bronze inlays and crimson ceremonial runner, fluted marble
    /// pilasters with brass capitals, an oak coffered ceiling with four bronze gallery chandeliers and soft
    /// translucent skylight washes, a North 1911 commemorative monument stele flanked by campus-lineage panels,
    /// and eight illuminated chronological exhibition vitrines along the West and East colonnades.
    /// </summary>
    public sealed class HistoryHallBuilder : IDisposable
    {
        public const string VinylShaderResourceName = "VinylSurface";
        public const string VinylShaderFullName = "OpenCampus/VinylSurface";

        public const float DefaultWidthMeters = 14.0f;
        public const float DefaultHeightMeters = 4.6f;
        public const float DefaultDepthMeters = 11.2f;
        public const int MaxExhibits = 8;

        const float WallThickness = 0.24f;
        const float ColonnadeOffsetX = 4.65f;
        const float ExhibitStandOffsetMeters = 1.45f;
        const float ColonnadeTiltDegrees = 14f;

        static readonly float[] ColonnadeSlotZ = { -2.75f, -0.95f, 0.85f, 2.65f };

        static readonly int MainTexPropId = Shader.PropertyToID("_MainTex");
        static readonly int ColorPropId = Shader.PropertyToID("_Color");
        static readonly int RoughnessPropId = Shader.PropertyToID("_Roughness");
        static readonly int SubsurfacePropId = Shader.PropertyToID("_Subsurface");
        static readonly int SubsurfaceColorPropId = Shader.PropertyToID("_SubsurfaceColor");
        static readonly int RimStrengthPropId = Shader.PropertyToID("_RimStrength");
        static readonly int GlowPropId = Shader.PropertyToID("_Glow");
        static readonly int UseVertexColorPropId = Shader.PropertyToID("_UseVertexColor");

        static readonly Color IdleMarkerColor = new Color32(0xC2, 0x92, 0x3C, 0xFF);
        static readonly Color HighlightMarkerColor = new Color32(0xFF, 0xD9, 0x5E, 0xFF);
        static readonly Color IdleHeaderBarColor = new Color32(0xC8, 0x97, 0x3D, 0xFF);
        static readonly Color HighlightHeaderBarColor = new Color32(0xFF, 0xDE, 0x6A, 0xFF);

        readonly Transform m_Parent;
        readonly Vector3 m_InnerSize;
        readonly List<Mesh> m_OwnedMeshes = new List<Mesh>(16);
        readonly List<Material> m_OwnedMaterials = new List<Material>(64);
        readonly List<Texture2D> m_OwnedTextures = new List<Texture2D>(16);
        readonly List<Light> m_IndoorLights = new List<Light>(4);
        readonly Dictionary<string, Material> m_MaterialCache = new Dictionary<string, Material>(StringComparer.Ordinal);

        readonly Vector3[] m_ExhibitPositions = new Vector3[MaxExhibits];
        readonly Vector3[] m_ExhibitStandPositions = new Vector3[MaxExhibits];
        readonly Vector3[] m_ExhibitFaceForwards = new Vector3[MaxExhibits];
        readonly Material[] m_ExhibitMarkerMaterials = new Material[MaxExhibits];
        readonly Material[] m_ExhibitHeaderMaterials = new Material[MaxExhibits];

        Shader m_VinylShader;
        Mesh m_BoxMesh;
        Mesh m_CylinderMesh;
        Mesh m_SphereMesh;
        Mesh m_FloorQuadMesh;
        Mesh m_SouthFacingQuadMesh;
        Mesh m_VitrineBoardQuadMesh;
        Material m_SkylightFloorWashMat;
        Material m_SkylightCeilingWashMat;

        Vector3 m_RoomOrigin;
        Transform m_Root;
        Transform m_ArchitectureRoot;
        Transform m_MonumentRoot;
        Transform m_ExhibitsRoot;
        string m_BuiltUniversityId;
        int m_ExhibitCount;
        int m_HighlightedExhibitIndex = -1;
        bool m_IsBuilt;
        bool m_Disposed;

        public bool IsBuilt => m_IsBuilt;
        public int ExhibitCount => m_ExhibitCount;
        public Transform Root => m_Root;
        public Vector3 InnerSize => m_InnerSize;
        public IReadOnlyList<Light> IndoorLights => m_IndoorLights;
        public int HighlightedExhibitIndex => m_HighlightedExhibitIndex;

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

        public HistoryHallBuilder(
            Vector3 roomOrigin,
            Transform parent = null,
            Vector3? innerSize = null)
        {
            m_RoomOrigin = roomOrigin;
            m_Parent = parent;
            Vector3 requested = innerSize ?? new Vector3(DefaultWidthMeters, DefaultHeightMeters, DefaultDepthMeters);
            m_InnerSize = new Vector3(
                Mathf.Max(10f, requested.x),
                Mathf.Max(3.6f, requested.y),
                Mathf.Max(8f, requested.z));

            PopulateDefaultExhibitSlots();
        }

        public void BuildIfNeeded(UniversityHistoryPack pack)
        {
            ThrowIfDisposed();

            UniversityHistoryPack resolvedPack = pack ?? UniversityHistoryPack.LoadForUniversity();
            resolvedPack.Validate();

            if (m_IsBuilt && m_Root != null)
            {
                m_Root.position = m_RoomOrigin;
                if (string.Equals(m_BuiltUniversityId, resolvedPack.universityId, StringComparison.Ordinal))
                {
                    return;
                }

                // Pack switched to another university: tear down prior geometry and rebuild cleanly.
                ClearOwnedSceneObjects();
            }

            var rootGo = new GameObject("UniversityHistoryHall3D");
            m_Root = rootGo.transform;
            if (m_Parent != null)
            {
                m_Root.SetParent(m_Parent, worldPositionStays: false);
            }

            m_Root.SetPositionAndRotation(m_RoomOrigin, Quaternion.identity);
            m_Root.localScale = Vector3.one;

            m_ArchitectureRoot = CreateGroup(m_Root, "HallArchitecture");
            m_MonumentRoot = CreateGroup(m_Root, "CommemorativeMonument");
            m_ExhibitsRoot = CreateGroup(m_Root, "ExhibitionColonnade");

            BuildTravertineFloorAndCeremonialRunner();
            BuildClassicalWallsAndPilasters();
            BuildSouthCeremonialPortal();
            BuildCofferedCeilingChandeliersAndLighting();
            BuildNorthMonumentAndLineagePanels(resolvedPack);
            BuildChronologicalExhibitionVitrines(resolvedPack);

            m_BuiltUniversityId = resolvedPack.universityId;
            m_IsBuilt = true;
            SetHighlightedExhibit(0);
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

        public Vector3 GetExhibitLocalPosition(int index)
        {
            int count = m_ExhibitCount > 0 ? m_ExhibitCount : MaxExhibits;
            int clamped = Mathf.Clamp(index, 0, count - 1);
            return m_ExhibitPositions[clamped];
        }

        public Vector3 GetExhibitStandLocalPosition(int index)
        {
            int count = m_ExhibitCount > 0 ? m_ExhibitCount : MaxExhibits;
            int clamped = Mathf.Clamp(index, 0, count - 1);
            return m_ExhibitStandPositions[clamped];
        }

        public Vector3 GetExhibitFaceForwardLocal(int index)
        {
            int count = m_ExhibitCount > 0 ? m_ExhibitCount : MaxExhibits;
            int clamped = Mathf.Clamp(index, 0, count - 1);
            Vector3 forward = m_ExhibitFaceForwards[clamped];
            return forward.sqrMagnitude > 1e-5f ? forward.normalized : Vector3.forward;
        }

        public void SetHighlightedExhibit(int index)
        {
            if (m_Disposed)
            {
                return;
            }

            int validIndex = (index >= 0 && index < m_ExhibitCount) ? index : -1;
            m_HighlightedExhibitIndex = validIndex;

            for (int i = 0; i < m_ExhibitCount; i++)
            {
                bool active = i == validIndex;
                Material markerMat = m_ExhibitMarkerMaterials[i];
                if (markerMat != null)
                {
                    if (markerMat.HasProperty(ColorPropId))
                    {
                        markerMat.SetColor(ColorPropId, active ? HighlightMarkerColor : IdleMarkerColor);
                    }

                    if (markerMat.HasProperty(GlowPropId))
                    {
                        markerMat.SetFloat(GlowPropId, active ? 0.84f : 0.14f);
                    }
                }

                Material headerMat = m_ExhibitHeaderMaterials[i];
                if (headerMat != null)
                {
                    if (headerMat.HasProperty(ColorPropId))
                    {
                        headerMat.SetColor(ColorPropId, active ? HighlightHeaderBarColor : IdleHeaderBarColor);
                    }

                    if (headerMat.HasProperty(GlowPropId))
                    {
                        headerMat.SetFloat(GlowPropId, active ? 0.62f : 0.12f);
                    }
                }
            }
        }

        void PopulateDefaultExhibitSlots()
        {
            for (int i = 0; i < MaxExhibits; i++)
            {
                bool isWest = i < 4;
                int slot = i % 4;
                ComputeSlotTransform(isWest, slot, out Vector3 vitrinePos, out _, out Vector3 standPos, out Vector3 faceForward);
                m_ExhibitPositions[i] = vitrinePos;
                m_ExhibitStandPositions[i] = standPos;
                m_ExhibitFaceForwards[i] = faceForward;
            }
        }

        static void ComputeSlotTransform(
            bool isWest,
            int slotIndex,
            out Vector3 vitrineLocalPos,
            out float vitrineYawDegrees,
            out Vector3 standLocalPos,
            out Vector3 faceForwardLocal)
        {
            int safeSlot = Mathf.Clamp(slotIndex, 0, ColonnadeSlotZ.Length - 1);
            float x = isWest ? -ColonnadeOffsetX : ColonnadeOffsetX;
            float z = ColonnadeSlotZ[safeSlot];
            vitrineLocalPos = new Vector3(x, 0f, z);

            // Local +Z points outward from the vitrine face toward the center aisle, angled slightly south toward arriving visitors.
            vitrineYawDegrees = isWest ? (90f + ColonnadeTiltDegrees) : (-90f - ColonnadeTiltDegrees);
            Vector3 outwardNormal = Quaternion.Euler(0f, vitrineYawDegrees, 0f) * Vector3.forward;
            outwardNormal.y = 0f;
            outwardNormal.Normalize();

            standLocalPos = vitrineLocalPos + outwardNormal * ExhibitStandOffsetMeters;
            standLocalPos.y = 0f;
            faceForwardLocal = -outwardNormal;
        }

        void BuildTravertineFloorAndCeremonialRunner()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            var floorGroup = CreateGroup(m_ArchitectureRoot, "TravertineMarbleFloor");

            Material bronzeInlaySubfloor = GetOrCreateVinylMaterial("876942", roughness: 0.42f, subsurface: 0.16f, rimStrength: 0.20f);
            Material marbleLightMat = GetOrCreateVinylMaterial("F1E5D1", roughness: 0.28f, subsurface: 0.26f, rimStrength: 0.20f);
            Material marbleWarmMat = GetOrCreateVinylMaterial("EADBC3", roughness: 0.30f, subsurface: 0.24f, rimStrength: 0.18f);
            Material marbleCreamMat = GetOrCreateVinylMaterial("F5ECDC", roughness: 0.26f, subsurface: 0.28f, rimStrength: 0.22f);
            Material marbleSandMat = GetOrCreateVinylMaterial("E2D1B6", roughness: 0.32f, subsurface: 0.22f, rimStrength: 0.18f);
            Material brassInlayMat = GetOrCreateVinylMaterial("D4A447", roughness: 0.20f, subsurface: 0.16f, rimStrength: 0.42f, glow: 0.08f);
            Material walnutBaseMat = GetOrCreateVinylMaterial("4B2D1E", roughness: 0.34f, subsurface: 0.16f, rimStrength: 0.22f);

            // Recessed bronze-tinted grout subfloor leaves crisp 10mm inlay seams between travertine slabs flush at Y = 0.
            AddBox(
                floorGroup,
                "BronzeGroutSubfloor",
                bronzeInlaySubfloor,
                new Vector3(0f, -0.095f, 0f),
                new Vector3(m_InnerSize.x + WallThickness * 2f, 0.18f, m_InnerSize.z + WallThickness * 2f));

            Material[] marblePalette = { marbleLightMat, marbleWarmMat, marbleCreamMat, marbleSandMat };
            const int cols = 10;
            const int rows = 8;
            const float seamGap = 0.012f;
            const float slabThickness = 0.014f;
            float tileW = m_InnerSize.x / cols;
            float tileD = m_InnerSize.z / rows;

            for (int c = 0; c < cols; c++)
            {
                float cx = -halfW + tileW * (c + 0.5f);
                for (int r = 0; r < rows; r++)
                {
                    float cz = -halfD + tileD * (r + 0.5f);
                    Material tileMat = marblePalette[(c * 3 + r * 2) % marblePalette.Length];
                    AddBox(
                        floorGroup,
                        $"TravertineTile_{c}_{r}",
                        tileMat,
                        new Vector3(cx, -slabThickness * 0.5f, cz),
                        new Vector3(tileW - seamGap, slabThickness, tileD - seamGap),
                        castShadows: false);
                }
            }

            // Longitudinal antique brass floor inlay strips framing the ceremonial nave and colonnade aisles.
            AddBox(floorGroup, "BrassNaveInlayWest", brassInlayMat, new Vector3(-1.54f, 0.002f, -0.60f), new Vector3(0.048f, 0.004f, 8.45f), castShadows: false);
            AddBox(floorGroup, "BrassNaveInlayEast", brassInlayMat, new Vector3(1.54f, 0.002f, -0.60f), new Vector3(0.048f, 0.004f, 8.45f), castShadows: false);
            AddBox(floorGroup, "BrassAisleInlayWest", brassInlayMat, new Vector3(-3.35f, 0.002f, -0.10f), new Vector3(0.036f, 0.004f, 7.60f), castShadows: false);
            AddBox(floorGroup, "BrassAisleInlayEast", brassInlayMat, new Vector3(3.35f, 0.002f, -0.10f), new Vector3(0.036f, 0.004f, 7.60f), castShadows: false);

            // Stately crimson-and-gold woven central ceremonial carpet runner (X: -1.35..+1.35, Z: -4.80..+3.50).
            var carpetGroup = CreateGroup(floorGroup, "CeremonialCarpetRunner");
            Material crimsonBorderMat = GetOrCreateVinylMaterial("7B1D19", roughness: 0.86f, subsurface: 0.08f, rimStrength: 0.06f);
            Material goldTrimMat = GetOrCreateVinylMaterial("CCA043", roughness: 0.54f, subsurface: 0.10f, rimStrength: 0.16f);
            Material carpetWeaveMat = CreateCeremonialCarpetMaterial();

            const float carpetCenterZ = -0.65f;
            const float carpetWidth = 2.70f;
            const float carpetLength = 8.30f;
            AddBox(carpetGroup, "CarpetOuterCrimson", crimsonBorderMat, new Vector3(0f, 0.0045f, carpetCenterZ), new Vector3(carpetWidth, 0.009f, carpetLength), castShadows: false);
            AddBox(carpetGroup, "CarpetGoldTrim", goldTrimMat, new Vector3(0f, 0.0068f, carpetCenterZ), new Vector3(carpetWidth - 0.16f, 0.010f, carpetLength - 0.18f), castShadows: false);
            AddBox(carpetGroup, "CarpetWovenField", carpetWeaveMat, new Vector3(0f, 0.0090f, carpetCenterZ), new Vector3(carpetWidth - 0.26f, 0.010f, carpetLength - 0.28f), castShadows: false);

            // Perimeter dark walnut baseboards with thin brass cap molding.
            const float baseH = 0.16f;
            const float baseT = 0.048f;
            AddBox(floorGroup, "BaseboardNorth", walnutBaseMat, new Vector3(0f, baseH * 0.5f, halfD - baseT * 0.5f), new Vector3(m_InnerSize.x, baseH, baseT));
            AddBox(floorGroup, "BaseboardWest", walnutBaseMat, new Vector3(-halfW + baseT * 0.5f, baseH * 0.5f, 0f), new Vector3(baseT, baseH, m_InnerSize.z));
            AddBox(floorGroup, "BaseboardEast", walnutBaseMat, new Vector3(halfW - baseT * 0.5f, baseH * 0.5f, 0f), new Vector3(baseT, baseH, m_InnerSize.z));

            float southFlankW = halfW - 1.15f;
            float southFlankX = 1.15f + southFlankW * 0.5f;
            AddBox(floorGroup, "BaseboardSouthWest", walnutBaseMat, new Vector3(-southFlankX, baseH * 0.5f, -halfD + baseT * 0.5f), new Vector3(southFlankW, baseH, baseT));
            AddBox(floorGroup, "BaseboardSouthEast", walnutBaseMat, new Vector3(southFlankX, baseH * 0.5f, -halfD + baseT * 0.5f), new Vector3(southFlankW, baseH, baseT));
        }

        void BuildClassicalWallsAndPilasters()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            float h = m_InnerSize.y;
            var wallGroup = CreateGroup(m_ArchitectureRoot, "MuseumWallsAndColonnade");

            Material plasterMat = GetOrCreateVinylMaterial("F7EEDC", roughness: 0.68f, subsurface: 0.34f, rimStrength: 0.12f);
            Material walnutRailMat = GetOrCreateVinylMaterial("553523", roughness: 0.34f, subsurface: 0.18f, rimStrength: 0.24f);
            Material crimsonDadoMat = GetOrCreateVinylMaterial("6F201C", roughness: 0.42f, subsurface: 0.22f, rimStrength: 0.20f);
            Material pilasterMarbleMat = GetOrCreateVinylMaterial("EFE3CE", roughness: 0.32f, subsurface: 0.26f, rimStrength: 0.20f);
            Material pilasterFluteMat = GetOrCreateVinylMaterial("DECBA9", roughness: 0.38f, subsurface: 0.22f, rimStrength: 0.16f);
            Material brassMat = GetOrCreateVinylMaterial("D8A744", roughness: 0.18f, subsurface: 0.16f, rimStrength: 0.46f, glow: 0.10f);

            // Outer structural enclosure walls (North, West, East).
            AddBox(wallGroup, "NorthPlasterWall", plasterMat, new Vector3(0f, h * 0.5f, halfD + WallThickness * 0.5f), new Vector3(m_InnerSize.x + WallThickness * 2f, h, WallThickness));
            AddBox(wallGroup, "WestPlasterWall", plasterMat, new Vector3(-halfW - WallThickness * 0.5f, h * 0.5f, 0f), new Vector3(WallThickness, h, m_InnerSize.z));
            AddBox(wallGroup, "EastPlasterWall", plasterMat, new Vector3(halfW + WallThickness * 0.5f, h * 0.5f, 0f), new Vector3(WallThickness, h, m_InnerSize.z));

            // Deep walnut & crimson architectural wainscoting (Y: 0.16..1.32m) + chair rail + brass fillet + crown entablature.
            const float wainscotBottom = 0.16f;
            const float wainscotTop = 1.32f;
            float wainscotH = wainscotTop - wainscotBottom;
            float wainscotCenterY = wainscotBottom + wainscotH * 0.5f;

            // North wainscoting
            AddBox(wallGroup, "NorthWainscotBack", walnutRailMat, new Vector3(0f, wainscotCenterY, halfD - 0.016f), new Vector3(m_InnerSize.x, wainscotH, 0.032f));
            AddBox(wallGroup, "NorthChairRail", walnutRailMat, new Vector3(0f, 1.35f, halfD - 0.032f), new Vector3(m_InnerSize.x, 0.072f, 0.064f));
            AddBox(wallGroup, "NorthBrassFillet", brassMat, new Vector3(0f, 1.40f, halfD - 0.038f), new Vector3(m_InnerSize.x, 0.020f, 0.026f));
            AddBox(wallGroup, "NorthCrownCornice", walnutRailMat, new Vector3(0f, h - 0.08f, halfD - 0.045f), new Vector3(m_InnerSize.x, 0.16f, 0.090f));
            AddBox(wallGroup, "NorthCrownBrass", brassMat, new Vector3(0f, h - 0.17f, halfD - 0.038f), new Vector3(m_InnerSize.x, 0.022f, 0.032f));

            const int northPanels = 8;
            float northStride = (m_InnerSize.x - 0.60f) / northPanels;
            for (int i = 0; i < northPanels; i++)
            {
                float px = -halfW + 0.30f + northStride * (i + 0.5f);
                AddBox(wallGroup, $"NorthCrimsonDado_{i}", crimsonDadoMat, new Vector3(px, wainscotCenterY, halfD - 0.036f), new Vector3(northStride - 0.18f, wainscotH - 0.20f, 0.018f));
            }

            // West & East wainscoting + chair rails + crowns.
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                string label = sideSign < 0 ? "West" : "East";
                float wallX = sideSign * halfW;
                float inward = -sideSign;

                AddBox(wallGroup, $"{label}WainscotBack", walnutRailMat, new Vector3(wallX + inward * 0.016f, wainscotCenterY, 0f), new Vector3(0.032f, wainscotH, m_InnerSize.z));
                AddBox(wallGroup, $"{label}ChairRail", walnutRailMat, new Vector3(wallX + inward * 0.032f, 1.35f, 0f), new Vector3(0.064f, 0.072f, m_InnerSize.z));
                AddBox(wallGroup, $"{label}BrassFillet", brassMat, new Vector3(wallX + inward * 0.038f, 1.40f, 0f), new Vector3(0.026f, 0.020f, m_InnerSize.z));
                AddBox(wallGroup, $"{label}CrownCornice", walnutRailMat, new Vector3(wallX + inward * 0.045f, h - 0.08f, 0f), new Vector3(0.090f, 0.16f, m_InnerSize.z));
                AddBox(wallGroup, $"{label}CrownBrass", brassMat, new Vector3(wallX + inward * 0.038f, h - 0.17f, 0f), new Vector3(0.032f, 0.022f, m_InnerSize.z));

                const int sidePanels = 6;
                float sideStride = (m_InnerSize.z - 0.60f) / sidePanels;
                for (int i = 0; i < sidePanels; i++)
                {
                    float pz = -halfD + 0.30f + sideStride * (i + 0.5f);
                    AddBox(wallGroup, $"{label}CrimsonDado_{i}", crimsonDadoMat, new Vector3(wallX + inward * 0.036f, wainscotCenterY, pz), new Vector3(0.018f, wainscotH - 0.20f, sideStride - 0.20f));
                }

                // Classical fluted cream-marble pilasters framing every exhibition bay along West & East colonnades.
                float[] pilasterZ = { -3.65f, -1.85f, -0.05f, 1.75f, 3.55f };
                for (int p = 0; p < pilasterZ.Length; p++)
                {
                    BuildFlutedMarblePilaster(
                        wallGroup,
                        $"{label}Pilaster_{p}",
                        new Vector3(wallX + inward * 0.09f, 0f, pilasterZ[p]),
                        sideSign < 0 ? 90f : -90f,
                        h - 0.18f,
                        pilasterMarbleMat,
                        pilasterFluteMat,
                        brassMat);
                }
            }

            // Twin classical marble pilasters framing the central North Monument bay.
            BuildFlutedMarblePilaster(wallGroup, "NorthMonumentPilasterWest", new Vector3(-2.35f, 0f, halfD - 0.09f), 180f, h - 0.18f, pilasterMarbleMat, pilasterFluteMat, brassMat);
            BuildFlutedMarblePilaster(wallGroup, "NorthMonumentPilasterEast", new Vector3(2.35f, 0f, halfD - 0.09f), 180f, h - 0.18f, pilasterMarbleMat, pilasterFluteMat, brassMat);
        }

        void BuildFlutedMarblePilaster(
            Transform parent,
            string name,
            Vector3 localPos,
            float yawDegrees,
            float totalHeight,
            Material marbleMat,
            Material fluteMat,
            Material brassMat)
        {
            var pilaster = CreateGroup(parent, name, localPos, new Vector3(0f, yawDegrees, 0f));

            // Stepped plinth base
            AddBox(pilaster, "PlinthLower", marbleMat, new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.24f, 0.22f));
            AddBox(pilaster, "PlinthUpper", marbleMat, new Vector3(0f, 0.29f, 0f), new Vector3(0.40f, 0.10f, 0.19f));
            AddBox(pilaster, "BaseBrassRing", brassMat, new Vector3(0f, 0.355f, 0.005f), new Vector3(0.41f, 0.032f, 0.20f));

            // Fluted shaft with three recessed vertical channel accents
            float shaftBottom = 0.37f;
            float shaftTop = totalHeight - 0.32f;
            float shaftH = Mathf.Max(1.0f, shaftTop - shaftBottom);
            float shaftY = shaftBottom + shaftH * 0.5f;

            AddBox(pilaster, "ShaftCore", marbleMat, new Vector3(0f, shaftY, -0.01f), new Vector3(0.34f, shaftH, 0.15f));
            float[] fluteX = { -0.10f, 0f, 0.10f };
            for (int f = 0; f < fluteX.Length; f++)
            {
                AddBox(pilaster, $"FluteRib_{f}", fluteMat, new Vector3(fluteX[f], shaftY, 0.068f), new Vector3(0.036f, shaftH - 0.16f, 0.018f));
            }

            // Classical neck ring + stepped antique brass capital
            AddBox(pilaster, "NeckBrassRing", brassMat, new Vector3(0f, shaftTop + 0.025f, 0.005f), new Vector3(0.39f, 0.045f, 0.19f));
            AddBox(pilaster, "CapitalBell", marbleMat, new Vector3(0f, shaftTop + 0.13f, 0.01f), new Vector3(0.44f, 0.16f, 0.21f));
            AddBox(pilaster, "CapitalBrassAbacus", brassMat, new Vector3(0f, shaftTop + 0.255f, 0.015f), new Vector3(0.50f, 0.085f, 0.24f));
        }

        void BuildSouthCeremonialPortal()
        {
            float halfW = m_InnerSize.x * 0.5f;
            float halfD = m_InnerSize.z * 0.5f;
            float h = m_InnerSize.y;
            var southGroup = CreateGroup(m_ArchitectureRoot, "SouthCeremonialEntranceWall");

            Material plasterMat = GetOrCreateVinylMaterial("F7EEDC", roughness: 0.68f, subsurface: 0.34f, rimStrength: 0.12f);
            Material walnutMat = GetOrCreateVinylMaterial("553523", roughness: 0.34f, subsurface: 0.18f, rimStrength: 0.24f);
            Material doorWoodMat = GetOrCreateVinylMaterial("6B3E26", roughness: 0.32f, subsurface: 0.20f, rimStrength: 0.24f);
            Material crimsonDadoMat = GetOrCreateVinylMaterial("6F201C", roughness: 0.42f, subsurface: 0.22f, rimStrength: 0.20f);
            Material brassMat = GetOrCreateVinylMaterial("D8A744", roughness: 0.18f, subsurface: 0.16f, rimStrength: 0.46f, glow: 0.12f);
            Material transomGlassMat = GetOrCreateVinylMaterial("FFF2CE", roughness: 0.22f, subsurface: 0.34f, rimStrength: 0.22f, glow: 0.72f);

            // Solid flanking wall piers + upper lintel band around the 2.30m wide ceremonial double portal.
            float sideWallW = halfW - 1.15f;
            float sideCenterX = 1.15f + sideWallW * 0.5f;
            AddBox(southGroup, "SouthWallWest", plasterMat, new Vector3(-sideCenterX, h * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(sideWallW + WallThickness, h, WallThickness));
            AddBox(southGroup, "SouthWallEast", plasterMat, new Vector3(sideCenterX, h * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(sideWallW + WallThickness, h, WallThickness));
            AddBox(southGroup, "SouthHeaderWall", plasterMat, new Vector3(0f, 3.60f + (h - 3.60f) * 0.5f, -halfD - WallThickness * 0.5f), new Vector3(2.40f, h - 3.60f, WallThickness));
            AddBox(southGroup, "SouthPortalBacking", plasterMat, new Vector3(0f, 1.85f, -halfD - WallThickness - 0.04f), new Vector3(2.60f, 3.70f, 0.04f));

            // Flanking wainscoting & cornice
            const float wainscotH = 1.16f;
            float wainscotY = 0.16f + wainscotH * 0.5f;
            AddBox(southGroup, "SouthWainscotWest", walnutMat, new Vector3(-sideCenterX, wainscotY, -halfD + 0.016f), new Vector3(sideWallW, wainscotH, 0.032f));
            AddBox(southGroup, "SouthWainscotEast", walnutMat, new Vector3(sideCenterX, wainscotY, -halfD + 0.016f), new Vector3(sideWallW, wainscotH, 0.032f));
            AddBox(southGroup, "SouthDadoWest", crimsonDadoMat, new Vector3(-sideCenterX, wainscotY, -halfD + 0.036f), new Vector3(sideWallW - 0.45f, wainscotH - 0.20f, 0.018f));
            AddBox(southGroup, "SouthDadoEast", crimsonDadoMat, new Vector3(sideCenterX, wainscotY, -halfD + 0.036f), new Vector3(sideWallW - 0.45f, wainscotH - 0.20f, 0.018f));
            AddBox(southGroup, "SouthChairRailWest", walnutMat, new Vector3(-sideCenterX, 1.35f, -halfD + 0.032f), new Vector3(sideWallW, 0.072f, 0.064f));
            AddBox(southGroup, "SouthChairRailEast", walnutMat, new Vector3(sideCenterX, 1.35f, -halfD + 0.032f), new Vector3(sideWallW, 0.072f, 0.064f));
            AddBox(southGroup, "SouthCrownCornice", walnutMat, new Vector3(0f, h - 0.08f, -halfD + 0.045f), new Vector3(m_InnerSize.x, 0.16f, 0.090f));

            // Double-leaf museum entrance portal with raised crimson panels, vertical brass pulls, and luminous transom fanlight.
            var portal = CreateGroup(southGroup, "HallEntrancePortal", new Vector3(0f, 0f, -halfD));
            AddBox(portal, "BrassThreshold", brassMat, new Vector3(0f, 0.012f, 0.02f), new Vector3(2.30f, 0.024f, 0.16f));
            AddBox(portal, "PortalJambLeft", walnutMat, new Vector3(-1.10f, 1.35f, 0.02f), new Vector3(0.14f, 2.70f, 0.20f));
            AddBox(portal, "PortalJambRight", walnutMat, new Vector3(1.10f, 1.35f, 0.02f), new Vector3(0.14f, 2.70f, 0.20f));
            AddBox(portal, "PortalTransomBeam", walnutMat, new Vector3(0f, 2.72f, 0.03f), new Vector3(2.42f, 0.12f, 0.22f));
            AddBox(portal, "PortalBrassLintels", brassMat, new Vector3(0f, 2.78f, 0.12f), new Vector3(2.34f, 0.03f, 0.04f));

            AddBox(portal, "DoorLeafLeft", doorWoodMat, new Vector3(-0.51f, 1.34f, -0.02f), new Vector3(0.99f, 2.64f, 0.07f));
            AddBox(portal, "DoorLeafRight", doorWoodMat, new Vector3(0.51f, 1.34f, -0.02f), new Vector3(0.99f, 2.64f, 0.07f));
            AddBox(portal, "DoorInsetLeft", crimsonDadoMat, new Vector3(-0.51f, 1.48f, 0.022f), new Vector3(0.68f, 1.62f, 0.02f));
            AddBox(portal, "DoorInsetRight", crimsonDadoMat, new Vector3(0.51f, 1.48f, 0.022f), new Vector3(0.68f, 1.62f, 0.02f));
            AddCylinder(portal, "BrassPullLeft", brassMat, new Vector3(-0.14f, 1.24f, 0.065f), new Vector3(0.034f, 0.54f, 0.034f), Vector3.zero);
            AddCylinder(portal, "BrassPullRight", brassMat, new Vector3(0.14f, 1.24f, 0.065f), new Vector3(0.034f, 0.54f, 0.034f), Vector3.zero);

            // Illuminated rectangular classical museum transom above the portal.
            AddBox(portal, "TransomFrame", walnutMat, new Vector3(0f, 3.18f, 0.01f), new Vector3(2.34f, 0.80f, 0.14f));
            AddBox(portal, "TransomLuminousGlass", transomGlassMat, new Vector3(0f, 3.18f, 0.03f), new Vector3(2.04f, 0.62f, 0.04f), castShadows: false);
            AddBox(portal, "TransomMullionCenter", brassMat, new Vector3(0f, 3.18f, 0.06f), new Vector3(0.04f, 0.64f, 0.04f));
            AddBox(portal, "TransomMullionLeft", brassMat, new Vector3(-0.52f, 3.18f, 0.06f), new Vector3(0.03f, 0.64f, 0.04f));
            AddBox(portal, "TransomMullionRight", brassMat, new Vector3(0.52f, 3.18f, 0.06f), new Vector3(0.03f, 0.64f, 0.04f));
        }

        void BuildCofferedCeilingChandeliersAndLighting()
        {
            float h = m_InnerSize.y;
            var ceilingGroup = CreateGroup(m_ArchitectureRoot, "CofferedCeilingAndLighting");

            Material ceilingPlasterMat = GetOrCreateVinylMaterial("F8F0DF", roughness: 0.72f, subsurface: 0.30f, rimStrength: 0.08f);
            Material oakBeamMat = GetOrCreateVinylMaterial("5A3824", roughness: 0.36f, subsurface: 0.18f, rimStrength: 0.22f);
            Material bronzeMat = GetOrCreateVinylMaterial("8E6A36", roughness: 0.24f, subsurface: 0.14f, rimStrength: 0.42f, glow: 0.06f);
            Material brassMat = GetOrCreateVinylMaterial("DDA946", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.48f, glow: 0.16f);
            Material globeMat = GetOrCreateVinylMaterial("FFF5D6", roughness: 0.20f, subsurface: 0.38f, rimStrength: 0.26f, glow: 0.88f);
            Material skylightCeilingWashMat = GetOrCreateSkylightCeilingWashMaterial();
            Material skylightFloorWashMat = GetOrCreateSkylightFloorWashMaterial();
            Mesh floorQuadMesh = GetOrCreateHorizontalFloorQuadMesh();

            AddBox(
                ceilingGroup,
                "CeilingPlasterSlab",
                ceilingPlasterMat,
                new Vector3(0f, h + 0.12f, 0f),
                new Vector3(m_InnerSize.x + WallThickness * 2f, 0.24f, m_InnerSize.z + WallThickness * 2f));

            // Five transverse oak coffered beams aligned with colonnade pilasters + two longitudinal nave beams.
            float[] beamZ = { -3.65f, -1.85f, -0.05f, 1.75f, 3.55f };
            for (int i = 0; i < beamZ.Length; i++)
            {
                AddBox(ceilingGroup, $"CofferedBeamZ_{i}", oakBeamMat, new Vector3(0f, h - 0.13f, beamZ[i]), new Vector3(m_InnerSize.x, 0.26f, 0.24f));
                AddBox(ceilingGroup, $"CofferedBeamTrim_{i}", brassMat, new Vector3(0f, h - 0.265f, beamZ[i]), new Vector3(m_InnerSize.x - 0.20f, 0.022f, 0.10f), castShadows: false);
            }

            AddBox(ceilingGroup, "CofferedPurlinWest", oakBeamMat, new Vector3(-2.35f, h - 0.11f, 0f), new Vector3(0.22f, 0.22f, m_InnerSize.z));
            AddBox(ceilingGroup, "CofferedPurlinEast", oakBeamMat, new Vector3(2.35f, h - 0.11f, 0f), new Vector3(0.22f, 0.22f, m_InnerSize.z));

            // Soft alpha-feathered translucent skylight washes inside central ceiling coffers & softly across the ceremonial floor.
            float[] cofferCentersZ = { -2.75f, -0.95f, 0.85f, 2.65f };
            for (int i = 0; i < cofferCentersZ.Length; i++)
            {
                float cz = cofferCentersZ[i];
                AddCustomMesh(
                    ceilingGroup,
                    $"SkylightCofferWash_{i}",
                    floorQuadMesh,
                    skylightCeilingWashMat,
                    new Vector3(0f, h - 0.015f, cz),
                    Quaternion.Euler(180f, 0f, 0f),
                    new Vector3(4.10f, 1f, 1.48f),
                    castShadows: false,
                    receiveShadows: false);

                AddCustomMesh(
                    ceilingGroup,
                    $"SkylightFloorWash_{i}",
                    floorQuadMesh,
                    skylightFloorWashMat,
                    new Vector3(0f, 0.016f, cz),
                    Quaternion.identity,
                    new Vector3(3.40f, 1f, 1.65f),
                    castShadows: false,
                    receiveShadows: false);
            }

            // Four suspended warm bronze gallery ring chandeliers flanking the ceremonial nave.
            Vector3[] chandelierPositions =
            {
                new Vector3(-1.90f, h - 0.22f, -1.85f),
                new Vector3(1.90f, h - 0.22f, -1.85f),
                new Vector3(-1.90f, h - 0.22f, 1.75f),
                new Vector3(1.90f, h - 0.22f, 1.75f)
            };

            for (int i = 0; i < chandelierPositions.Length; i++)
            {
                var chand = CreateGroup(ceilingGroup, $"GalleryChandelier_{i}", chandelierPositions[i]);
                AddCylinder(chand, "Canopy", bronzeMat, new Vector3(0f, -0.02f, 0f), new Vector3(0.22f, 0.04f, 0.22f), Vector3.zero);
                AddCylinder(chand, "DownRod", bronzeMat, new Vector3(0f, -0.34f, 0f), new Vector3(0.028f, 0.64f, 0.028f), Vector3.zero);
                AddCylinder(chand, "CentralHub", brassMat, new Vector3(0f, -0.66f, 0f), new Vector3(0.14f, 0.09f, 0.14f), Vector3.zero);

                // Octagonal bronze halo ring with 4 radial spokes and 4 frosted warm alabaster globes.
                const float ringRadius = 0.44f;
                const int ringSides = 8;
                for (int s = 0; s < ringSides; s++)
                {
                    float a0 = (s / (float)ringSides) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)ringSides) * Mathf.PI * 2f;
                    float midA = (a0 + a1) * 0.5f;
                    float segLen = 2f * ringRadius * Mathf.Sin(Mathf.PI / ringSides) + 0.02f;
                    float mx = Mathf.Cos(midA) * ringRadius;
                    float mz = Mathf.Sin(midA) * ringRadius;
                    float rotY = -midA * Mathf.Rad2Deg;
                    AddBox(chand, $"RingSeg_{s}", bronzeMat, new Vector3(mx, -0.68f, mz), new Vector3(0.036f, 0.055f, segLen), new Vector3(0f, rotY, 0f), castShadows: false);
                }

                for (int g = 0; g < 4; g++)
                {
                    float angle = (g * 90f + 45f) * Mathf.Deg2Rad;
                    float gx = Mathf.Cos(angle) * ringRadius;
                    float gz = Mathf.Sin(angle) * ringRadius;
                    AddBox(chand, $"Spoke_{g}", bronzeMat, new Vector3(gx * 0.5f, -0.67f, gz * 0.5f), new Vector3(0.022f, 0.024f, ringRadius), new Vector3(0f, Mathf.Atan2(gx, gz) * Mathf.Rad2Deg, 0f), castShadows: false);
                    AddCylinder(chand, $"GlobeCup_{g}", brassMat, new Vector3(gx, -0.62f, gz), new Vector3(0.09f, 0.04f, 0.09f), Vector3.zero, castShadows: false);
                    AddSphere(chand, $"AlabasterGlobe_{g}", globeMat, new Vector3(gx, -0.51f, gz), new Vector3(0.18f, 0.20f, 0.18f), castShadows: false);
                }
            }

            // Four balanced warm museum point lights calibrated for OpenCampus/VinylSurface without blowing out highlights.
            AddIndoorPointLight(
                ceilingGroup,
                "MuseumCenterLight",
                new Vector3(0f, 3.65f, -0.25f),
                new Color(1.0f, 0.93f, 0.82f, 1f),
                intensity: 0.94f,
                range: 17.5f,
                forcePixel: true);

            AddIndoorPointLight(
                ceilingGroup,
                "MonumentSpotLight",
                new Vector3(0f, 3.35f, 3.45f),
                new Color(1.0f, 0.90f, 0.74f, 1f),
                intensity: 0.90f,
                range: 11.5f,
                forcePixel: true);

            AddIndoorPointLight(
                ceilingGroup,
                "WestColonnadeLight",
                new Vector3(-4.05f, 3.10f, 0.0f),
                new Color(1.0f, 0.92f, 0.80f, 1f),
                intensity: 0.66f,
                range: 12.5f,
                forcePixel: false);

            AddIndoorPointLight(
                ceilingGroup,
                "EastColonnadeLight",
                new Vector3(4.05f, 3.10f, 0.0f),
                new Color(1.0f, 0.92f, 0.80f, 1f),
                intensity: 0.66f,
                range: 12.5f,
                forcePixel: false);
        }

        void BuildNorthMonumentAndLineagePanels(UniversityHistoryPack pack)
        {
            float halfD = m_InnerSize.z * 0.5f;

            Material marblePlatformMat = GetOrCreateVinylMaterial("F0E3CC", roughness: 0.28f, subsurface: 0.26f, rimStrength: 0.20f);
            Material marbleUpperMat = GetOrCreateVinylMaterial("F6ECDA", roughness: 0.26f, subsurface: 0.28f, rimStrength: 0.22f);
            Material crimsonLacquerMat = GetOrCreateVinylMaterial("7D1E1A", roughness: 0.28f, subsurface: 0.20f, rimStrength: 0.28f);
            Material walnutMat = GetOrCreateVinylMaterial("4F301F", roughness: 0.32f, subsurface: 0.16f, rimStrength: 0.24f);
            Material brassMat = GetOrCreateVinylMaterial("DCA944", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.50f, glow: 0.14f);
            Material warmUplightMat = GetOrCreateVinylMaterial("FFE7A8", roughness: 0.18f, subsurface: 0.30f, rimStrength: 0.20f, glow: 0.82f);
            Material velvetRopeMat = GetOrCreateVinylMaterial("9B221D", roughness: 0.74f, subsurface: 0.12f, rimStrength: 0.12f);

            // 1. Stepped warm cream-marble ceremonial platform anchored at North wall (front edge near Z = +3.72m).
            AddBox(m_MonumentRoot, "MonumentLowerStep", marblePlatformMat, new Vector3(0f, 0.07f, 4.65f), new Vector3(5.40f, 0.14f, 1.85f));
            AddBox(m_MonumentRoot, "MonumentLowerBrassNosing", brassMat, new Vector3(0f, 0.135f, 3.725f), new Vector3(5.42f, 0.022f, 0.025f), castShadows: false);
            AddBox(m_MonumentRoot, "MonumentUpperPlinth", marbleUpperMat, new Vector3(0f, 0.21f, 4.78f), new Vector3(3.80f, 0.14f, 1.25f));
            AddBox(m_MonumentRoot, "MonumentUpperBrassNosing", brassMat, new Vector3(0f, 0.275f, 4.155f), new Vector3(3.82f, 0.020f, 0.024f), castShadows: false);
            AddBox(m_MonumentRoot, "MonumentGlowRecess", warmUplightMat, new Vector3(0f, 0.150f, 4.17f), new Vector3(3.40f, 0.018f, 0.020f), castShadows: false);

            // 2. Deep crimson-lacquer & brass 1911 Commemorative Monument Stele (2.8m wide x 2.5m tall, front face Z = +4.45m).
            var stele = CreateGroup(m_MonumentRoot, "CommemorativeStele1911", new Vector3(0f, 1.53f, 4.62f));
            AddBox(stele, "SteleCrimsonCore", crimsonLacquerMat, Vector3.zero, new Vector3(2.80f, 2.50f, 0.34f));
            AddBox(stele, "SteleWalnutColumnLeft", walnutMat, new Vector3(-1.47f, 0f, -0.01f), new Vector3(0.18f, 2.56f, 0.38f));
            AddBox(stele, "SteleWalnutColumnRight", walnutMat, new Vector3(1.47f, 0f, -0.01f), new Vector3(0.18f, 2.56f, 0.38f));
            AddBox(stele, "SteleCrownCornice", walnutMat, new Vector3(0f, 1.33f, -0.02f), new Vector3(3.32f, 0.16f, 0.46f));
            AddBox(stele, "SteleCrownBrassCrest", brassMat, new Vector3(0f, 1.44f, -0.02f), new Vector3(2.96f, 0.075f, 0.30f));
            AddBox(stele, "SteleBaseMolding", brassMat, new Vector3(0f, -1.23f, -0.175f), new Vector3(2.86f, 0.055f, 0.04f));

            // Raised brass perimeter frame around the procedural 1911 crest plaque on front face (-Z).
            const float plaqueW = 2.46f;
            const float plaqueH = 2.14f;
            const float frameT = 0.055f;
            AddBox(stele, "PlaqueFrameTop", brassMat, new Vector3(0f, plaqueH * 0.5f + frameT * 0.5f, -0.182f), new Vector3(plaqueW + frameT * 2f, frameT, 0.030f), castShadows: false);
            AddBox(stele, "PlaqueFrameBottom", brassMat, new Vector3(0f, -plaqueH * 0.5f - frameT * 0.5f, -0.182f), new Vector3(plaqueW + frameT * 2f, frameT, 0.030f), castShadows: false);
            AddBox(stele, "PlaqueFrameLeft", brassMat, new Vector3(-plaqueW * 0.5f - frameT * 0.5f, 0f, -0.182f), new Vector3(frameT, plaqueH, 0.030f), castShadows: false);
            AddBox(stele, "PlaqueFrameRight", brassMat, new Vector3(plaqueW * 0.5f + frameT * 0.5f, 0f, -0.182f), new Vector3(frameT, plaqueH, 0.030f), castShadows: false);

            Texture2D monumentTex = CreateMonumentCrestTexture(pack);
            Material monumentPlaqueMat = CreateUnlitTexturedMaterial("HistoryHallMonumentCrestMat", monumentTex);
            Mesh southQuad = GetOrCreateSouthFacingQuadMesh();
            AddCustomMesh(
                stele,
                "MonumentCrestCanvas",
                southQuad,
                monumentPlaqueMat,
                new Vector3(0f, 0f, -0.178f),
                Quaternion.identity,
                new Vector3(plaqueW, plaqueH, 1f),
                castShadows: false,
                receiveShadows: false);

            // 3. Two ceremonial brass floor uplights + crimson-and-gold museum stanchions framing the monument.
            float[] uplightX = { -1.68f, 1.68f };
            for (int i = 0; i < uplightX.Length; i++)
            {
                var lamp = CreateGroup(m_MonumentRoot, $"MonumentBrassUplight_{i}", new Vector3(uplightX[i], 0.14f, 3.92f));
                AddCylinder(lamp, "LampBase", brassMat, new Vector3(0f, 0.025f, 0f), new Vector3(0.20f, 0.05f, 0.20f), Vector3.zero);
                AddCylinder(lamp, "LampHousing", walnutMat, new Vector3(0f, 0.12f, 0.03f), new Vector3(0.14f, 0.18f, 0.14f), new Vector3(-28f, 0f, 0f));
                AddCylinder(lamp, "LampLens", warmUplightMat, new Vector3(0f, 0.19f, 0.068f), new Vector3(0.11f, 0.02f, 0.11f), new Vector3(-28f, 0f, 0f), castShadows: false);
            }

            float[] stanchionX = { -2.45f, -1.30f, 1.30f, 2.45f };
            for (int i = 0; i < stanchionX.Length; i++)
            {
                var post = CreateGroup(m_MonumentRoot, $"CeremonialStanchion_{i}", new Vector3(stanchionX[i], 0f, 3.48f));
                AddCylinder(post, "StanchionBase", brassMat, new Vector3(0f, 0.025f, 0f), new Vector3(0.28f, 0.05f, 0.28f), Vector3.zero);
                AddCylinder(post, "StanchionPost", brassMat, new Vector3(0f, 0.44f, 0f), new Vector3(0.052f, 0.84f, 0.052f), Vector3.zero);
                AddSphere(post, "StanchionFinial", brassMat, new Vector3(0f, 0.89f, 0f), new Vector3(0.11f, 0.11f, 0.11f));
            }

            // Gently draped crimson velvet stanchion ropes between outer & inner brass posts.
            BuildVelvetRopeArc(m_MonumentRoot, "VelvetRopeWest", new Vector3(-2.45f, 0.80f, 3.48f), new Vector3(-1.30f, 0.80f, 3.48f), 0.16f, velvetRopeMat);
            BuildVelvetRopeArc(m_MonumentRoot, "VelvetRopeCenter", new Vector3(-1.30f, 0.80f, 3.48f), new Vector3(1.30f, 0.80f, 3.48f), 0.22f, velvetRopeMat);
            BuildVelvetRopeArc(m_MonumentRoot, "VelvetRopeEast", new Vector3(1.30f, 0.80f, 3.48f), new Vector3(2.45f, 0.80f, 3.48f), 0.16f, velvetRopeMat);

            // 4. Flanking North-West & North-East Heritage Wall Display Panels representing the 3-campus lineage.
            BuildNorthHeritagePanel(
                m_MonumentRoot,
                "NorthWestLineagePanel",
                new Vector3(-4.55f, 2.38f, halfD - 0.05f),
                CreateCampusLineagePanelTexture(isWestPanel: true, pack),
                walnutMat,
                brassMat,
                southQuad);

            BuildNorthHeritagePanel(
                m_MonumentRoot,
                "NorthEastCentennialPanel",
                new Vector3(4.55f, 2.38f, halfD - 0.05f),
                CreateCampusLineagePanelTexture(isWestPanel: false, pack),
                walnutMat,
                brassMat,
                southQuad);
        }

        void BuildVelvetRopeArc(Transform parent, string name, Vector3 start, Vector3 end, float sag, Material mat)
        {
            var ropeGroup = CreateGroup(parent, name);
            const int segments = 7;
            Vector3 prev = start;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 next = Vector3.Lerp(start, end, t);
                next.y -= Mathf.Sin(t * Mathf.PI) * sag;

                Vector3 mid = (prev + next) * 0.5f;
                Vector3 diff = next - prev;
                float len = diff.magnitude;
                if (len > 1e-4f)
                {
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, diff / len);
                    m_CylinderMesh ??= BuildUnitCylinderMesh(16);
                    AddCustomMesh(ropeGroup, $"Seg_{i}", m_CylinderMesh, mat, mid, rot, new Vector3(0.036f, len + 0.012f, 0.036f), castShadows: false);
                }

                prev = next;
            }
        }

        void BuildNorthHeritagePanel(
            Transform parent,
            string name,
            Vector3 localPos,
            Texture2D panelTexture,
            Material walnutMat,
            Material brassMat,
            Mesh southFacingQuad)
        {
            const float outerW = 2.36f;
            const float outerH = 1.46f;
            const float innerW = 2.06f;
            const float innerH = 1.18f;
            const float railW = 0.11f;

            var frame = CreateGroup(parent, name, localPos);
            AddBox(frame, "WalnutBacking", walnutMat, new Vector3(0f, 0f, 0.012f), new Vector3(outerW, outerH, 0.048f));
            AddBox(frame, "WalnutRailTop", walnutMat, new Vector3(0f, outerH * 0.5f - railW * 0.5f, -0.022f), new Vector3(outerW, railW, 0.030f));
            AddBox(frame, "WalnutRailBottom", walnutMat, new Vector3(0f, -outerH * 0.5f + railW * 0.5f, -0.022f), new Vector3(outerW, railW, 0.030f));
            AddBox(frame, "WalnutRailLeft", walnutMat, new Vector3(-outerW * 0.5f + railW * 0.5f, 0f, -0.022f), new Vector3(railW, outerH - railW * 2f, 0.030f));
            AddBox(frame, "WalnutRailRight", walnutMat, new Vector3(outerW * 0.5f - railW * 0.5f, 0f, -0.022f), new Vector3(railW, outerH - railW * 2f, 0.030f));

            AddBox(frame, "BrassInlayTop", brassMat, new Vector3(0f, innerH * 0.5f + 0.018f, -0.028f), new Vector3(innerW + 0.06f, 0.024f, 0.012f), castShadows: false);
            AddBox(frame, "BrassInlayBottom", brassMat, new Vector3(0f, -innerH * 0.5f - 0.018f, -0.028f), new Vector3(innerW + 0.06f, 0.024f, 0.012f), castShadows: false);
            AddBox(frame, "BrassPictureLightBar", brassMat, new Vector3(0f, outerH * 0.5f + 0.09f, -0.14f), new Vector3(0.68f, 0.036f, 0.055f), castShadows: false);

            Material panelMat = CreateUnlitTexturedMaterial(name + "_Mat", panelTexture);
            AddCustomMesh(
                frame,
                "HeritagePlateCanvas",
                southFacingQuad,
                panelMat,
                new Vector3(0f, 0f, -0.022f),
                Quaternion.identity,
                new Vector3(innerW, innerH, 1f),
                castShadows: false,
                receiveShadows: false);
        }

        void BuildChronologicalExhibitionVitrines(UniversityHistoryPack pack)
        {
            HistoryChapterRecord[] chapters = pack.chapters;
            int count = Mathf.Min(MaxExhibits, chapters.Length);
            m_ExhibitCount = count;

            Material walnutMat = GetOrCreateVinylMaterial("523220", roughness: 0.32f, subsurface: 0.18f, rimStrength: 0.24f);
            Material walnutDarkMat = GetOrCreateVinylMaterial("3E2316", roughness: 0.36f, subsurface: 0.14f, rimStrength: 0.22f);
            Material brassMat = GetOrCreateVinylMaterial("D8A744", roughness: 0.16f, subsurface: 0.16f, rimStrength: 0.48f, glow: 0.14f);
            Material linenDeckMat = GetOrCreateVinylMaterial("F6ECDA", roughness: 0.64f, subsurface: 0.26f, rimStrength: 0.10f);
            Material parchmentScrollMat = GetOrCreateVinylMaterial("FBF4E3", roughness: 0.54f, subsurface: 0.28f, rimStrength: 0.12f);
            Material lampGlowMat = GetOrCreateVinylMaterial("FFF1C6", roughness: 0.18f, subsurface: 0.34f, rimStrength: 0.22f, glow: 0.88f);
            Mesh boardQuadMesh = GetOrCreateVitrineBoardQuadMesh();

            for (int i = 0; i < count; i++)
            {
                HistoryChapterRecord chapter = chapters[i];
                bool isWest = string.Equals((chapter.side ?? string.Empty).Trim(), "west", StringComparison.OrdinalIgnoreCase);
                ComputeSlotTransform(
                    isWest,
                    chapter.slotIndex,
                    out Vector3 vitrinePos,
                    out float yawDeg,
                    out Vector3 standPos,
                    out Vector3 faceForward);

                m_ExhibitPositions[i] = vitrinePos;
                m_ExhibitStandPositions[i] = standPos;
                m_ExhibitFaceForwards[i] = faceForward;

                Material chapterAccentMat = GetOrCreateVinylMaterial(
                    chapter.accentHex,
                    roughness: 0.34f,
                    subsurface: 0.22f,
                    rimStrength: 0.24f);

                // Dedicated per-exhibit highlightable materials for floor waypoint marker & board header bar.
                Material markerMat = CreateUniqueVinylMaterial($"ExhibitWaypointMat_{i}", IdleMarkerColor, roughness: 0.22f, subsurface: 0.16f, rimStrength: 0.42f, glow: 0.14f);
                Material headerMat = CreateUniqueVinylMaterial($"ExhibitHeaderMat_{i}", IdleHeaderBarColor, roughness: 0.18f, subsurface: 0.16f, rimStrength: 0.46f, glow: 0.12f);
                m_ExhibitMarkerMaterials[i] = markerMat;
                m_ExhibitHeaderMaterials[i] = headerMat;

                var vitrine = CreateGroup(m_ExhibitsRoot, $"HistoryExhibit_{i}", vitrinePos, new Vector3(0f, yawDeg, 0f));

                // 1. Sculpted walnut pedestal base with stepped plinth, recessed era-colored cabinet panel, and brass trim strips.
                AddBox(vitrine, "PedestalPlinth", walnutDarkMat, new Vector3(0f, 0.045f, 0f), new Vector3(1.26f, 0.09f, 0.64f));
                AddBox(vitrine, "PedestalBody", walnutMat, new Vector3(0f, 0.465f, 0f), new Vector3(1.16f, 0.75f, 0.56f));
                AddBox(vitrine, "PedestalFrontPanel", chapterAccentMat, new Vector3(0f, 0.465f, 0.285f), new Vector3(0.92f, 0.52f, 0.020f));
                AddBox(vitrine, "PedestalBrassBottomTrim", brassMat, new Vector3(0f, 0.10f, 0.290f), new Vector3(1.18f, 0.024f, 0.020f));
                AddBox(vitrine, "PedestalBrassTopTrim", brassMat, new Vector3(0f, 0.855f, 0f), new Vector3(1.22f, 0.036f, 0.60f));

                // 2. Tilted archival showcase cradle with miniature 3D scroll, chronicle ledger, and brass museum seal.
                var showcase = CreateGroup(vitrine, "TiltedArchivalShowcase", new Vector3(0f, 0.96f, 0.07f), new Vector3(15f, 0f, 0f));
                AddBox(showcase, "ShowcaseTray", walnutDarkMat, new Vector3(0f, -0.025f, 0f), new Vector3(1.10f, 0.05f, 0.42f));
                AddBox(showcase, "LinenDisplayBed", linenDeckMat, new Vector3(0f, 0.008f, 0f), new Vector3(1.02f, 0.02f, 0.36f), castShadows: false);

                // Miniature 3D archival props inside vitrine tray.
                AddBox(showcase, "ChronicleLedgerCover", chapterAccentMat, new Vector3(-0.24f, 0.034f, 0.01f), new Vector3(0.32f, 0.034f, 0.22f), new Vector3(0f, 8f, 0f));
                AddBox(showcase, "ChronicleLedgerPages", parchmentScrollMat, new Vector3(-0.24f, 0.038f, 0.01f), new Vector3(0.29f, 0.028f, 0.19f), new Vector3(0f, 8f, 0f));
                AddCylinder(showcase, "ArchivalScrollBody", parchmentScrollMat, new Vector3(0.22f, 0.044f, 0.02f), new Vector3(0.055f, 0.28f, 0.055f), new Vector3(0f, -12f, 90f));
                AddCylinder(showcase, "ArchivalScrollTie", chapterAccentMat, new Vector3(0.22f, 0.044f, 0.02f), new Vector3(0.062f, 0.032f, 0.062f), new Vector3(0f, -12f, 90f));
                AddCylinder(showcase, "HeritageBrassSeal", brassMat, new Vector3(0.02f, 0.052f, -0.04f), new Vector3(0.07f, 0.07f, 0.07f), Vector3.zero);

                // Slender brass showcase hood corner rails giving crisp glass-case framing without occluding the props.
                AddBox(showcase, "CaseFrontLip", brassMat, new Vector3(0f, 0.075f, 0.20f), new Vector3(1.08f, 0.022f, 0.022f), castShadows: false);
                AddBox(showcase, "CaseLeftRail", brassMat, new Vector3(-0.53f, 0.075f, 0f), new Vector3(0.022f, 0.022f, 0.40f), castShadows: false);
                AddBox(showcase, "CaseRightRail", brassMat, new Vector3(0.53f, 0.075f, 0f), new Vector3(0.022f, 0.022f, 0.40f), castShadows: false);
                AddCylinder(showcase, "CasePostFL", brassMat, new Vector3(-0.53f, 0.035f, 0.195f), new Vector3(0.018f, 0.09f, 0.018f), Vector3.zero, castShadows: false);
                AddCylinder(showcase, "CasePostFR", brassMat, new Vector3(0.53f, 0.035f, 0.195f), new Vector3(0.018f, 0.09f, 0.018f), Vector3.zero, castShadows: false);

                // 3. Upright illuminated gallery display board rising behind showcase box, facing +Z toward visitor.
                var board = CreateGroup(vitrine, "GalleryDisplayBoard", new Vector3(0f, 1.72f, -0.17f));
                const float boardOuterW = 1.18f;
                const float boardOuterH = 1.12f;
                const float canvasW = 1.02f;
                const float canvasH = 0.94f;

                AddBox(board, "BoardWalnutBack", walnutMat, new Vector3(0f, 0f, -0.025f), new Vector3(boardOuterW, boardOuterH, 0.068f));
                AddBox(board, "BoardSupportPostLeft", walnutDarkMat, new Vector3(-0.50f, -0.72f, -0.025f), new Vector3(0.085f, 0.42f, 0.085f));
                AddBox(board, "BoardSupportPostRight", walnutDarkMat, new Vector3(0.50f, -0.72f, -0.025f), new Vector3(0.085f, 0.42f, 0.085f));
                AddBox(board, "BoardHighlightHeaderBar", headerMat, new Vector3(0f, boardOuterH * 0.5f + 0.032f, 0.005f), new Vector3(boardOuterW + 0.04f, 0.056f, 0.075f));

                // Overhead warm museum picture lamp illuminating the board.
                AddCylinder(board, "PictureLampStem", brassMat, new Vector3(0f, boardOuterH * 0.5f + 0.10f, 0.09f), new Vector3(0.024f, 0.22f, 0.024f), new Vector3(72f, 0f, 0f), castShadows: false);
                AddBox(board, "PictureLampShade", brassMat, new Vector3(0f, boardOuterH * 0.5f + 0.13f, 0.19f), new Vector3(0.54f, 0.042f, 0.075f), castShadows: false);
                AddBox(board, "PictureLampBulb", lampGlowMat, new Vector3(0f, boardOuterH * 0.5f + 0.106f, 0.19f), new Vector3(0.46f, 0.018f, 0.042f), castShadows: false);

                Texture2D boardTex = CreateExhibitBoardTexture(chapter);
                Material boardMat = CreateUnlitTexturedMaterial($"HistoryExhibitBoardMat_{i}", boardTex);
                AddCustomMesh(
                    board,
                    "ExhibitGraphicCanvas",
                    boardQuadMesh,
                    boardMat,
                    new Vector3(0f, 0f, 0.014f),
                    Quaternion.identity,
                    new Vector3(canvasW, canvasH, 1f),
                    castShadows: false,
                    receiveShadows: false);

                // 4. Subtle glowing brass floor waypoint disc positioned at the walkable viewing spot in front of the vitrine.
                AddCylinder(
                    vitrine,
                    "FloorWaypointOuter",
                    markerMat,
                    new Vector3(0f, 0.006f, ExhibitStandOffsetMeters - 0.18f),
                    new Vector3(0.68f, 0.012f, 0.68f),
                    Vector3.zero,
                    castShadows: false);
                AddCylinder(
                    vitrine,
                    "FloorWaypointCenter",
                    chapterAccentMat,
                    new Vector3(0f, 0.009f, ExhibitStandOffsetMeters - 0.18f),
                    new Vector3(0.46f, 0.012f, 0.46f),
                    Vector3.zero,
                    castShadows: false);
            }
        }

        Texture2D CreateMonumentCrestTexture(UniversityHistoryPack pack)
        {
            const int width = 512;
            const int height = 448;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
            {
                name = "HistoryHallMonumentCrestTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color crimsonTop = new Color(0.54f, 0.14f, 0.12f, 1f);
            Color crimsonBottom = new Color(0.39f, 0.09f, 0.08f, 1f);
            Color goldBright = new Color(0.95f, 0.80f, 0.42f, 1f);
            Color goldRich = new Color(0.84f, 0.64f, 0.26f, 1f);
            Color creamParchment = new Color(0.97f, 0.93f, 0.84f, 1f);
            Color darkShadow = new Color(0.24f, 0.05f, 0.05f, 1f);

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (float)(width - 1);
                    float grain = (Mathf.Sin(x * 0.27f + y * 0.19f) + Mathf.Cos(x * 0.13f - y * 0.31f)) * 0.009f;
                    float radial = Mathf.Clamp01(1f - ((nx - 0.5f) * (nx - 0.5f) * 1.4f + (ny - 0.58f) * (ny - 0.58f) * 1.2f));
                    Color bg = Color.Lerp(crimsonBottom, crimsonTop, ny * 0.65f + radial * 0.35f);
                    bg.r = Mathf.Clamp01(bg.r + grain);
                    bg.g = Mathf.Clamp01(bg.g + grain * 0.5f);
                    bg.b = Mathf.Clamp01(bg.b + grain * 0.5f);
                    pixels[y * width + x] = bg;
                }
            }

            // Double antique-gold architectural border + classical corner key-fret brackets.
            DrawRectOutline(pixels, width, height, 14, 14, width - 28, height - 28, 4, goldRich);
            DrawRectOutline(pixels, width, height, 26, 26, width - 52, height - 52, 2, goldBright);
            DrawCornerBracket(pixels, width, height, 32, 32, 1, 1, 22, 3, goldBright);
            DrawCornerBracket(pixels, width, height, width - 33, 32, -1, 1, 22, 3, goldBright);
            DrawCornerBracket(pixels, width, height, 32, height - 33, 1, -1, 22, 3, goldBright);
            DrawCornerBracket(pixels, width, height, width - 33, height - 33, -1, -1, 22, 3, goldBright);

            // Top heritage circular crest emblem (concentric gold rings + classical gateway pillar silhouette).
            int crestCx = width / 2;
            int crestCy = 352;
            DrawFilledCircle(pixels, width, height, crestCx, crestCy, 46, darkShadow);
            DrawCircleOutline(pixels, width, height, crestCx, crestCy, 44, 3, goldBright);
            DrawCircleOutline(pixels, width, height, crestCx, crestCy, 35, 2, goldRich);
            DrawFilledRect(pixels, width, height, crestCx - 22, crestCy - 18, 44, 5, goldBright);
            DrawFilledRect(pixels, width, height, crestCx - 17, crestCy - 13, 6, 22, goldBright);
            DrawFilledRect(pixels, width, height, crestCx - 3, crestCy - 13, 6, 22, goldBright);
            DrawFilledRect(pixels, width, height, crestCx + 11, crestCy - 13, 6, 22, goldBright);
            DrawFilledRect(pixels, width, height, crestCx - 24, crestCy + 9, 48, 6, goldBright);
            DrawFilledRect(pixels, width, height, crestCx - 14, crestCy + 15, 28, 5, goldRich);

            // Bold golden founding year numerals (e.g. "1911") with crisp drop shadow.
            string foundingStr = pack.foundingYear.ToString(CultureInfo.InvariantCulture);
            DrawCenteredBitmapText(pixels, width, height, foundingStr, width / 2 + 3, 228 - 3, 9, darkShadow);
            DrawCenteredBitmapText(pixels, width, height, foundingStr, width / 2, 228, 9, goldBright);

            // Horizontal gold divider with central diamond jewel.
            DrawFilledRect(pixels, width, height, 72, 200, width - 144, 3, goldRich);
            DrawFilledDiamond(pixels, width, height, width / 2, 201, 9, goldBright);

            // Four symmetrical architectural heritage seal cartouches representing the 4-character university motto.
            int sealSize = 58;
            int sealGap = 18;
            int totalSealsW = sealSize * 4 + sealGap * 3;
            int sealStartX = (width - totalSealsW) / 2;
            int sealY = 122;
            for (int s = 0; s < 4; s++)
            {
                int sx = sealStartX + s * (sealSize + sealGap);
                DrawFilledRect(pixels, width, height, sx, sealY, sealSize, sealSize, darkShadow);
                DrawRectOutline(pixels, width, height, sx, sealY, sealSize, sealSize, 3, goldBright);
                DrawRectOutline(pixels, width, height, sx + 6, sealY + 6, sealSize - 12, sealSize - 12, 2, goldRich);
                DrawGeometricSealMotif(pixels, width, height, sx + sealSize / 2, sealY + sealSize / 2, s, creamParchment);
            }

            // Bottom warm parchment ribbon band with university slug & heritage span.
            DrawFilledRect(pixels, width, height, 68, 56, width - 136, 40, creamParchment);
            DrawRectOutline(pixels, width, height, 68, 56, width - 136, 40, 2, goldRich);
            string ribbonLabel = (pack.universityId ?? UniversityHistoryPack.DefaultUniversityId).ToUpperInvariant() + "  " + foundingStr + " - 2026";
            DrawCenteredBitmapText(pixels, width, height, ribbonLabel, width / 2, 66, 3, crimsonBottom);

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);
            return tex;
        }

        Texture2D CreateCampusLineagePanelTexture(bool isWestPanel, UniversityHistoryPack pack)
        {
            const int width = 384;
            const int height = 224;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
            {
                name = isWestPanel ? "HistoryHallCampusMapPanelTex" : "HistoryHallTimelineArcPanelTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color creamBg = new Color(0.96f, 0.92f, 0.84f, 1f);
            Color crimson = new Color(0.60f, 0.17f, 0.14f, 1f);
            Color navy = new Color(0.11f, 0.22f, 0.34f, 1f);
            Color gold = new Color(0.82f, 0.62f, 0.24f, 1f);
            Color teal = new Color(0.17f, 0.38f, 0.39f, 1f);
            Color softSand = new Color(0.88f, 0.81f, 0.69f, 1f);

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float grain = (Mathf.Sin(x * 0.39f + y * 0.21f) + Mathf.Cos(x * 0.17f - y * 0.43f)) * 0.008f;
                    pixels[y * width + x] = new Color(
                        Mathf.Clamp01(creamBg.r + grain - ny * 0.02f),
                        Mathf.Clamp01(creamBg.g + grain - ny * 0.02f),
                        Mathf.Clamp01(creamBg.b + grain - ny * 0.015f),
                        1f);
                }
            }

            DrawRectOutline(pixels, width, height, 10, 10, width - 20, height - 20, 3, navy);
            DrawRectOutline(pixels, width, height, 18, 18, width - 36, height - 36, 2, gold);
            DrawFilledRect(pixels, width, height, 20, height - 54, width - 40, 34, isWestPanel ? navy : crimson);

            if (isWestPanel)
            {
                // Three-campus heritage lineage diagram (Jiaogong, Xiasha, Tonglu).
                DrawCenteredBitmapText(pixels, width, height, "CAMPUS LINEAGE", width / 2, height - 45, 2, creamBg);

                // Subtle Qiantang river wave curve across lower backdrop.
                for (int x = 24; x < width - 24; x++)
                {
                    float waveY = 64f + Mathf.Sin(x * 0.032f) * 14f;
                    for (int dy = -6; dy <= 6; dy++)
                    {
                        int py = Mathf.RoundToInt(waveY) + dy;
                        if (py > 22 && py < height - 58)
                        {
                            pixels[py * width + x] = Color.Lerp(teal, softSand, Mathf.Abs(dy) / 7f);
                        }
                    }
                }

                // Three connected golden campus beacons representing the 3 campuses in pack.campusLineage.
                int[] nodeX = { 84, 192, 300 };
                int[] nodeY = { 108, 128, 96 };
                DrawThickLine(pixels, width, height, nodeX[0], nodeY[0], nodeX[1], nodeY[1], 3, gold);
                DrawThickLine(pixels, width, height, nodeX[1], nodeY[1], nodeX[2], nodeY[2], 3, gold);

                string[] years = { "1960", "2003", "1999" };
                for (int i = 0; i < 3; i++)
                {
                    DrawFilledCircle(pixels, width, height, nodeX[i], nodeY[i], 18, creamBg);
                    DrawCircleOutline(pixels, width, height, nodeX[i], nodeY[i], 18, 3, crimson);
                    DrawFilledCircle(pixels, width, height, nodeX[i], nodeY[i], 8, gold);
                    DrawCenteredBitmapText(pixels, width, height, years[i], nodeX[i], nodeY[i] - 34, 2, navy);
                }

                DrawCenteredBitmapText(pixels, width, height, "1911 - 2026", width / 2, 28, 2, crimson);
            }
            else
            {
                // Centennial milestones timeline arc (1911 -> 1953 -> 1980 -> 2004 -> 2021).
                DrawCenteredBitmapText(pixels, width, height, "CENTENNIAL ARCHIVE", width / 2, height - 45, 2, creamBg);

                int[] mx = { 56, 124, 192, 260, 328 };
                int[] my = { 78, 108, 126, 110, 88 };
                for (int i = 0; i < mx.Length - 1; i++)
                {
                    DrawThickLine(pixels, width, height, mx[i], my[i], mx[i + 1], my[i + 1], 3, gold);
                }

                string[] milestoneYears = { "1911", "1953", "1980", "2004", "2021" };
                for (int i = 0; i < mx.Length; i++)
                {
                    DrawFilledCircle(pixels, width, height, mx[i], my[i], 11, i == 0 || i == 4 ? crimson : navy);
                    DrawFilledCircle(pixels, width, height, mx[i], my[i], 5, gold);
                    int labelY = (i % 2 == 0) ? my[i] - 28 : my[i] + 18;
                    DrawCenteredBitmapText(pixels, width, height, milestoneYears[i], mx[i], labelY, 2, navy);
                }

                // Bottom red seal mark.
                DrawFilledRect(pixels, width, height, width - 58, 28, 26, 26, crimson);
                DrawRectOutline(pixels, width, height, width - 54, 32, 18, 18, 1, creamBg);
                DrawCenteredBitmapText(pixels, width, height, pack.foundingYear.ToString(CultureInfo.InvariantCulture), 86, 28, 2, crimson);
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);
            return tex;
        }

        Texture2D CreateExhibitBoardTexture(HistoryChapterRecord chapter)
        {
            const int width = 384;
            const int height = 360;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: true)
            {
                name = $"HistoryExhibitBoardTex_{chapter.chapterNumber:D2}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            if (!ColorUtility.TryParseHtmlString("#" + (chapter.accentHex ?? "9B2C24").Trim().TrimStart('#'), out Color accent))
            {
                accent = new Color(0.61f, 0.17f, 0.14f, 1f);
            }

            Color parchment = new Color(0.97f, 0.94f, 0.87f, 1f);
            Color parchmentShade = new Color(0.91f, 0.86f, 0.76f, 1f);
            Color navy = new Color(0.10f, 0.21f, 0.33f, 1f);
            Color gold = new Color(0.85f, 0.65f, 0.25f, 1f);
            Color goldBright = new Color(0.97f, 0.83f, 0.44f, 1f);
            Color crimsonSeal = new Color(0.66f, 0.18f, 0.15f, 1f);
            Color mutedLine = new Color(0.75f, 0.68f, 0.56f, 1f);

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float grain = (Mathf.Sin(x * 0.33f + y * 0.23f) + Mathf.Cos(x * 0.19f - y * 0.37f)) * 0.008f;
                    pixels[y * width + x] = new Color(
                        Mathf.Clamp01(parchment.r + grain - ny * 0.025f),
                        Mathf.Clamp01(parchment.g + grain - ny * 0.022f),
                        Mathf.Clamp01(parchment.b + grain - ny * 0.015f),
                        1f);
                }
            }

            // Archival outer frame & chapter-accent header bar.
            DrawRectOutline(pixels, width, height, 10, 10, width - 20, height - 20, 3, accent);
            DrawRectOutline(pixels, width, height, 18, 18, width - 36, height - 36, 2, gold);
            DrawFilledRect(pixels, width, height, 20, height - 92, width - 40, 72, accent);
            DrawFilledRect(pixels, width, height, 20, height - 96, width - 40, 4, goldBright);

            // Chapter number badge ("01" .. "08") + sanitized ASCII period label ("1911-1913" .. "2004-NOW").
            string numBadge = chapter.chapterNumber.ToString("D2", CultureInfo.InvariantCulture);
            DrawFilledRect(pixels, width, height, 32, height - 80, 66, 48, navy);
            DrawRectOutline(pixels, width, height, 32, height - 80, 66, 48, 2, goldBright);
            DrawCenteredBitmapText(pixels, width, height, numBadge, 65, height - 70, 4, goldBright);

            string periodAscii = ExtractAsciiPeriod(chapter.period);
            DrawCenteredBitmapText(pixels, width, height, periodAscii, 232, height - 70, 4, parchment);

            // Central framed Foldbook architectural vignette unique to this chapter.
            int vigX = 36;
            int vigY = 104;
            int vigW = width - 72;
            int vigH = 144;
            DrawFilledRect(pixels, width, height, vigX, vigY, vigW, vigH, parchmentShade);
            DrawRectOutline(pixels, width, height, vigX, vigY, vigW, vigH, 2, gold);
            DrawChapterVignette(pixels, width, height, vigX, vigY, vigW, vigH, chapter.chapterNumber - 1, accent, navy, gold, parchment);

            // Archival scroll typography lines & bottom-right crimson museum seal.
            for (int line = 0; line < 3; line++)
            {
                int ly = 78 - line * 16;
                int lw = line == 2 ? 176 : 244;
                DrawFilledRect(pixels, width, height, 38, ly, lw, 4, line == 0 ? navy : mutedLine);
            }

            DrawFilledRect(pixels, width, height, width - 76, 36, 42, 42, crimsonSeal);
            DrawRectOutline(pixels, width, height, width - 70, 42, 30, 30, 2, parchment);
            DrawCenteredBitmapText(pixels, width, height, numBadge, width - 55, 50, 2, parchment);

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);
            return tex;
        }

        static string ExtractAsciiPeriod(string period)
        {
            if (string.IsNullOrWhiteSpace(period))
            {
                return "1911";
            }

            var digits = new List<string>(2);
            var current = new StringBuilder(4);
            for (int i = 0; i < period.Length; i++)
            {
                char c = period[i];
                if (c >= '0' && c <= '9')
                {
                    current.Append(c);
                }
                else if (current.Length > 0)
                {
                    digits.Add(current.ToString());
                    current.Clear();
                }
            }

            if (current.Length > 0)
            {
                digits.Add(current.ToString());
            }

            if (digits.Count >= 2)
            {
                return digits[0] + "-" + digits[1];
            }

            if (digits.Count == 1)
            {
                return digits[0] + "-NOW";
            }

            return "1911";
        }

        static void DrawChapterVignette(
            Color32[] pixels,
            int w,
            int h,
            int x,
            int y,
            int vw,
            int vh,
            int chapterIdx,
            Color accent,
            Color navy,
            Color gold,
            Color cream)
        {
            int cx = x + vw / 2;
            int cy = y + vh / 2;

            // Sun or celestial gold medallion behind each silhouette.
            DrawFilledCircle(pixels, w, h, cx + ((chapterIdx % 2 == 0) ? 56 : -56), y + vh - 40, 22, gold);

            switch (chapterIdx % 8)
            {
                case 0:
                    // 1911 Founding: Classical timber-and-brick commercial academy gatehouse.
                    DrawFilledRect(pixels, w, h, cx - 86, y + 18, 172, 14, navy);
                    DrawFilledRect(pixels, w, h, cx - 64, y + 32, 18, 62, accent);
                    DrawFilledRect(pixels, w, h, cx + 46, y + 32, 18, 62, accent);
                    DrawFilledRect(pixels, w, h, cx - 96, y + 92, 192, 16, navy);
                    DrawFilledRect(pixels, w, h, cx - 72, y + 108, 144, 14, accent);
                    DrawFilledRect(pixels, w, h, cx - 28, y + 32, 56, 46, cream);
                    break;
                case 1:
                    // 1913-1929 Reform: Classical double-story academy hall with pillars.
                    DrawFilledRect(pixels, w, h, cx - 92, y + 18, 184, 14, navy);
                    DrawFilledRect(pixels, w, h, cx - 84, y + 32, 168, 66, accent);
                    for (int p = -2; p <= 2; p++)
                    {
                        DrawFilledRect(pixels, w, h, cx + p * 32 - 6, y + 32, 12, 66, cream);
                    }
                    DrawFilledRect(pixels, w, h, cx - 94, y + 98, 188, 14, navy);
                    break;
                case 2:
                    // 1929-1942 Relocation: Layered mountain ridge and enduring path.
                    for (int px = x + 6; px < x + vw - 6; px++)
                    {
                        float t = (px - x) / (float)vw;
                        int ridgeA = y + 36 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(t * 5.2f)) * 56f);
                        int ridgeB = y + 20 + Mathf.RoundToInt(Mathf.Abs(Mathf.Cos(t * 4.1f + 0.6f)) * 34f);
                        for (int py = y + 4; py < ridgeA; py++)
                        {
                            pixels[py * w + px] = accent;
                        }
                        for (int py = y + 4; py < ridgeB; py++)
                        {
                            pixels[py * w + px] = navy;
                        }
                    }
                    break;
                case 3:
                    // 1942-1953 Reconstruction: Rising sun rays and rebuilt foundation plinth.
                    DrawFilledCircle(pixels, w, h, cx, y + 42, 34, gold);
                    DrawFilledRect(pixels, w, h, cx - 96, y + 16, 192, 26, navy);
                    DrawFilledRect(pixels, w, h, cx - 68, y + 42, 136, 18, accent);
                    DrawFilledRect(pixels, w, h, cx - 44, y + 60, 88, 16, cream);
                    break;
                case 4:
                    // 1953-1963 Jiaogong Road: Tree-lined campus boulevard & brick teaching hall.
                    DrawFilledRect(pixels, w, h, cx - 72, y + 26, 144, 62, navy);
                    DrawFilledRect(pixels, w, h, cx - 80, y + 88, 160, 12, accent);
                    DrawFilledCircle(pixels, w, h, cx - 96, y + 58, 22, accent);
                    DrawFilledCircle(pixels, w, h, cx + 96, y + 58, 22, accent);
                    DrawFilledRect(pixels, w, h, cx - 99, y + 20, 6, 32, navy);
                    DrawFilledRect(pixels, w, h, cx + 93, y + 20, 6, 32, navy);
                    break;
                case 5:
                    // 1963-1978 Perseverance: Glowing study lantern & open chronicle book.
                    DrawFilledRect(pixels, w, h, cx - 72, y + 24, 68, 36, navy);
                    DrawFilledRect(pixels, w, h, cx + 4, y + 24, 68, 36, navy);
                    DrawFilledRect(pixels, w, h, cx - 64, y + 30, 54, 26, cream);
                    DrawFilledRect(pixels, w, h, cx + 10, y + 30, 54, 26, cream);
                    DrawFilledDiamond(pixels, w, h, cx, cy + 22, 24, accent);
                    DrawFilledDiamond(pixels, w, h, cx, cy + 22, 12, gold);
                    break;
                case 6:
                    // 1978-2004 Hangzhou Institute of Commerce -> Multi-campus expansion: 3 rising towers.
                    DrawFilledRect(pixels, w, h, cx - 94, y + 22, 52, 68, accent);
                    DrawFilledRect(pixels, w, h, cx - 28, y + 22, 56, 92, navy);
                    DrawFilledRect(pixels, w, h, cx + 42, y + 22, 52, 76, accent);
                    DrawFilledRect(pixels, w, h, cx - 108, y + 14, 216, 12, gold);
                    break;
                default:
                    // 2004-Present ZJSU: Qiantang river waves & modern museum pavilion silhouette.
                    DrawFilledRect(pixels, w, h, cx - 92, y + 52, 184, 48, navy);
                    DrawFilledRect(pixels, w, h, cx - 104, y + 98, 208, 12, gold);
                    DrawFilledRect(pixels, w, h, cx - 54, y + 60, 108, 28, cream);
                    for (int px = x + 6; px < x + vw - 6; px++)
                    {
                        int wy = y + 26 + Mathf.RoundToInt(Mathf.Sin((px - x) * 0.08f) * 9f);
                        for (int py = y + 4; py < wy; py++)
                        {
                            pixels[py * w + px] = accent;
                        }
                    }
                    break;
            }
        }

        Material CreateCeremonialCarpetMaterial()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = "HistoryHallCeremonialCarpetTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    int warp = (x / 3) & 1;
                    int weft = (y / 3) & 1;
                    float weave = ((warp ^ weft) == 0 ? 1f : -1f) * 0.022f;

                    float r = 0.56f + weave;
                    float g = 0.14f + weave * 0.45f;
                    float b = 0.12f + weave * 0.40f;

                    float edgeX = Mathf.Min(nx, 1f - nx);
                    float edgeY = Mathf.Min(ny, 1f - ny);
                    float edge = Mathf.Min(edgeX, edgeY * 2.2f);

                    if ((edge > 0.036f && edge < 0.056f) || (edge > 0.082f && edge < 0.094f))
                    {
                        r = 0.80f + weave * 0.5f;
                        g = 0.62f + weave * 0.5f;
                        b = 0.25f + weave * 0.4f;
                    }
                    else
                    {
                        // Subtle damask diamond lattice across the ceremonial runner.
                        float u = Mathf.Repeat(nx * 4f, 1f) - 0.5f;
                        float v = Mathf.Repeat(ny * 10f, 1f) - 0.5f;
                        float diamond = Mathf.Abs(u) + Mathf.Abs(v);
                        if (Mathf.Abs(diamond - 0.34f) < 0.035f)
                        {
                            r += 0.065f;
                            g += 0.035f;
                            b += 0.015f;
                        }
                    }

                    pixels[y * size + x] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            m_OwnedTextures.Add(tex);

            var mat = new Material(ResolveVinylShader())
            {
                name = "HistoryHallVinyl_CeremonialCarpet",
                enableInstancing = true
            };
            if (mat.HasProperty(MainTexPropId)) mat.SetTexture(MainTexPropId, tex);
            if (mat.HasProperty(ColorPropId)) mat.SetColor(ColorPropId, Color.white);
            if (mat.HasProperty(RoughnessPropId)) mat.SetFloat(RoughnessPropId, 0.90f);
            if (mat.HasProperty(SubsurfacePropId)) mat.SetFloat(SubsurfacePropId, 0.06f);
            if (mat.HasProperty(SubsurfaceColorPropId)) mat.SetColor(SubsurfaceColorPropId, new Color(0.95f, 0.72f, 0.45f, 1f));
            if (mat.HasProperty(RimStrengthPropId)) mat.SetFloat(RimStrengthPropId, 0.04f);
            if (mat.HasProperty(GlowPropId)) mat.SetFloat(GlowPropId, 0f);
            if (mat.HasProperty(UseVertexColorPropId)) mat.SetFloat(UseVertexColorPropId, 0f);
            m_OwnedMaterials.Add(mat);
            return mat;
        }

        Material GetOrCreateSkylightCeilingWashMaterial()
        {
            if (m_SkylightCeilingWashMat == null)
            {
                m_SkylightCeilingWashMat = CreateSoftSkylightWashMaterial("HistoryHallSkylightCofferMat", peakAlpha: 0.24f, tintAlpha: 0.46f);
            }

            return m_SkylightCeilingWashMat;
        }

        Material GetOrCreateSkylightFloorWashMaterial()
        {
            if (m_SkylightFloorWashMat == null)
            {
                m_SkylightFloorWashMat = CreateSoftSkylightWashMaterial("HistoryHallSkylightFloorMat", peakAlpha: 0.16f, tintAlpha: 0.36f);
            }

            return m_SkylightFloorWashMat;
        }

        Material CreateSoftSkylightWashMaterial(string materialName, float peakAlpha, float tintAlpha)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = materialName + "_Tex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float featherV = SmoothCosineEdgeFeather(v, 0.28f);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float featherU = SmoothCosineEdgeFeather(u, 0.28f);
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float radial = Mathf.Clamp01(1f - 0.28f * (dx * dx + dy * dy));
                    float alpha = (x == 0 || x == size - 1 || y == 0 || y == size - 1)
                        ? 0f
                        : peakAlpha * featherU * featherV * radial;

                    pixels[y * size + x] = new Color(1.0f, 0.92f, 0.74f, Mathf.Clamp01(alpha));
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
                name = materialName
            };
            ApplyMaterialTexture(mat, tex);
            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, new Color(1.0f, 0.94f, 0.78f, tintAlpha));
            }

            m_OwnedMaterials.Add(mat);
            return mat;
        }

        Material CreateUnlitTexturedMaterial(string name, Texture2D texture)
        {
            Shader shader = Shader.Find("Unlit/Texture")
                ?? Shader.Find("Sprites/Default")
                ?? ResolveVinylShader();
            var mat = new Material(shader)
            {
                name = name
            };
            if (mat.HasProperty(ColorPropId))
            {
                mat.SetColor(ColorPropId, Color.white);
            }

            ApplyMaterialTexture(mat, texture);
            m_OwnedMaterials.Add(mat);
            return mat;
        }

        Material CreateUniqueVinylMaterial(
            string name,
            Color color,
            float roughness,
            float subsurface,
            float rimStrength,
            float glow)
        {
            var mat = new Material(ResolveVinylShader())
            {
                name = name,
                enableInstancing = false
            };

            if (mat.HasProperty(ColorPropId)) mat.SetColor(ColorPropId, color);
            if (mat.HasProperty(RoughnessPropId)) mat.SetFloat(RoughnessPropId, Mathf.Clamp(roughness, 0.05f, 1f));
            if (mat.HasProperty(SubsurfacePropId)) mat.SetFloat(SubsurfacePropId, Mathf.Clamp01(subsurface));
            if (mat.HasProperty(SubsurfaceColorPropId)) mat.SetColor(SubsurfaceColorPropId, new Color(1f, 0.78f, 0.48f, 1f));
            if (mat.HasProperty(RimStrengthPropId)) mat.SetFloat(RimStrengthPropId, Mathf.Clamp01(rimStrength));
            if (mat.HasProperty(GlowPropId)) mat.SetFloat(GlowPropId, Mathf.Clamp01(glow));
            if (mat.HasProperty(UseVertexColorPropId)) mat.SetFloat(UseVertexColorPropId, 0f);

            m_OwnedMaterials.Add(mat);
            return mat;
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
            float roughness = 0.40f,
            float subsurface = 0.24f,
            float rimStrength = 0.20f,
            float glow = 0f)
        {
            ThrowIfDisposed();

            string cleanHex = (hexRgb ?? "FFFFFF").Trim().TrimStart('#').ToUpperInvariant();
            string key = $"{cleanHex}|{roughness:F2}|{subsurface:F2}|{rimStrength:F2}|{glow:F2}";
            if (m_MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            if (!ColorUtility.TryParseHtmlString("#" + cleanHex, out Color color))
            {
                color = Color.white;
            }

            var mat = new Material(ResolveVinylShader())
            {
                name = "HistoryHallVinyl_" + cleanHex,
                enableInstancing = true
            };

            if (mat.HasProperty(ColorPropId)) mat.SetColor(ColorPropId, color);
            if (mat.HasProperty(RoughnessPropId)) mat.SetFloat(RoughnessPropId, Mathf.Clamp(roughness, 0.05f, 1f));
            if (mat.HasProperty(SubsurfacePropId)) mat.SetFloat(SubsurfacePropId, Mathf.Clamp01(subsurface));
            if (mat.HasProperty(SubsurfaceColorPropId)) mat.SetColor(SubsurfaceColorPropId, new Color(1f, 0.78f, 0.48f, 1f));
            if (mat.HasProperty(RimStrengthPropId)) mat.SetFloat(RimStrengthPropId, Mathf.Clamp01(rimStrength));
            if (mat.HasProperty(GlowPropId)) mat.SetFloat(GlowPropId, Mathf.Clamp01(glow));
            if (mat.HasProperty(UseVertexColorPropId)) mat.SetFloat(UseVertexColorPropId, 0f);

            m_MaterialCache[key] = mat;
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
            m_CylinderMesh ??= BuildUnitCylinderMesh(20);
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
            m_SphereMesh ??= BuildUnitSphereMesh(18, 12);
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
            if (m_FloorQuadMesh != null)
            {
                return m_FloorQuadMesh;
            }

            var mesh = new Mesh
            {
                name = "HistoryHallFloorQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, 0.5f),
                    new Vector3(-0.5f, 0f, 0.5f)
                },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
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
            m_FloorQuadMesh = mesh;
            return mesh;
        }

        // Front-facing (-Z) unit quad for North wall plaques viewed by a visitor facing +Z.
        Mesh GetOrCreateSouthFacingQuadMesh()
        {
            if (m_SouthFacingQuadMesh != null)
            {
                return m_SouthFacingQuadMesh;
            }

            var mesh = new Mesh
            {
                name = "HistoryHallSouthFacingQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f)
                },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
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
            m_SouthFacingQuadMesh = mesh;
            return mesh;
        }

        // Front-facing (+Z) unit quad with visitor-left at +X and visitor-right at -X so text is never mirrored.
        Mesh GetOrCreateVitrineBoardQuadMesh()
        {
            if (m_VitrineBoardQuadMesh != null)
            {
                return m_VitrineBoardQuadMesh;
            }

            var mesh = new Mesh
            {
                name = "HistoryHallVitrineBoardQuad",
                vertices = new[]
                {
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f)
                },
                normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward },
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
            m_VitrineBoardQuadMesh = mesh;
            return mesh;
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
                name = "HistoryHallUnitBox",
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

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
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

            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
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

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f));
            norms.Add(Vector3.down);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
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
                name = "HistoryHallUnitCylinder",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray()
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        Mesh BuildUnitSphereMesh(int lonSegments, int latSegments)
        {
            int cols = lonSegments + 1;
            int rows = latSegments + 1;
            var verts = new Vector3[cols * rows];
            var norms = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[lonSegments * latSegments * 6];

            int idx = 0;
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = lat / (float)latSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = lon / (float)lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 normal = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta));
                    norms[idx] = normal;
                    verts[idx] = normal * 0.5f;
                    uvs[idx] = new Vector2(u, v);
                    idx++;
                }
            }

            int tIdx = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int curr = lat * cols + lon;
                    int next = curr + cols;
                    tris[tIdx++] = curr;
                    tris[tIdx++] = curr + 1;
                    tris[tIdx++] = next;
                    tris[tIdx++] = curr + 1;
                    tris[tIdx++] = next + 1;
                    tris[tIdx++] = next;
                }
            }

            var mesh = new Mesh
            {
                name = "HistoryHallUnitSphere",
                vertices = verts,
                normals = norms,
                uv = uvs,
                triangles = tris
            };
            mesh.RecalculateBounds();
            m_OwnedMeshes.Add(mesh);
            return mesh;
        }

        // ---- Procedural 2D pixel-vector primitives for font-free museum plaques and exhibit plates ----

        static void SetPixelSafe(Color32[] pixels, int w, int h, int x, int y, Color32 color)
        {
            if (x >= 0 && x < w && y >= 0 && y < h)
            {
                pixels[y * w + x] = color;
            }
        }

        static void DrawFilledRect(Color32[] pixels, int w, int h, int x, int y, int rw, int rh, Color color)
        {
            Color32 c = color;
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(w, x + rw);
            int y1 = Mathf.Min(h, y + rh);
            for (int py = y0; py < y1; py++)
            {
                int row = py * w;
                for (int px = x0; px < x1; px++)
                {
                    pixels[row + px] = c;
                }
            }
        }

        static void DrawRectOutline(Color32[] pixels, int w, int h, int x, int y, int rw, int rh, int thickness, Color color)
        {
            DrawFilledRect(pixels, w, h, x, y, rw, thickness, color);
            DrawFilledRect(pixels, w, h, x, y + rh - thickness, rw, thickness, color);
            DrawFilledRect(pixels, w, h, x, y, thickness, rh, color);
            DrawFilledRect(pixels, w, h, x + rw - thickness, y, thickness, rh, color);
        }

        static void DrawCornerBracket(Color32[] pixels, int w, int h, int ox, int oy, int dx, int dy, int len, int thick, Color color)
        {
            int hx = dx > 0 ? ox : ox - len;
            int hy = dy > 0 ? oy : oy - thick;
            DrawFilledRect(pixels, w, h, hx, hy, len, thick, color);

            int vx = dx > 0 ? ox : ox - thick;
            int vy = dy > 0 ? oy : oy - len;
            DrawFilledRect(pixels, w, h, vx, vy, thick, len, color);
        }

        static void DrawFilledCircle(Color32[] pixels, int w, int h, int cx, int cy, int r, Color color)
        {
            Color32 c = color;
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy <= r2)
                    {
                        SetPixelSafe(pixels, w, h, cx + dx, cy + dy, c);
                    }
                }
            }
        }

        static void DrawCircleOutline(Color32[] pixels, int w, int h, int cx, int cy, int r, int thickness, Color color)
        {
            Color32 c = color;
            int outer2 = r * r;
            int innerR = Mathf.Max(0, r - thickness);
            int inner2 = innerR * innerR;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= outer2 && d2 >= inner2)
                    {
                        SetPixelSafe(pixels, w, h, cx + dx, cy + dy, c);
                    }
                }
            }
        }

        static void DrawFilledDiamond(Color32[] pixels, int w, int h, int cx, int cy, int radius, Color color)
        {
            Color32 c = color;
            for (int dy = -radius; dy <= radius; dy++)
            {
                int span = radius - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    SetPixelSafe(pixels, w, h, cx + dx, cy + dy, c);
                }
            }
        }

        static void DrawThickLine(Color32[] pixels, int w, int h, int x0, int y0, int x1, int y1, int radius, Color color)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                DrawFilledCircle(pixels, w, h, px, py, radius, color);
            }
        }

        // Four distinct symmetrical geometric architectural seal emblems for the 4 motto cartouches.
        static void DrawGeometricSealMotif(Color32[] pixels, int w, int h, int cx, int cy, int motifIndex, Color color)
        {
            switch (motifIndex % 4)
            {
                case 0:
                    DrawRectOutline(pixels, w, h, cx - 14, cy - 14, 28, 28, 3, color);
                    DrawFilledRect(pixels, w, h, cx - 2, cy - 14, 4, 28, color);
                    DrawFilledRect(pixels, w, h, cx - 14, cy - 2, 28, 4, color);
                    break;
                case 1:
                    DrawFilledDiamond(pixels, w, h, cx, cy, 15, color);
                    DrawFilledDiamond(pixels, w, h, cx, cy, 8, new Color(0.24f, 0.05f, 0.05f, 1f));
                    DrawFilledRect(pixels, w, h, cx - 3, cy - 3, 6, 6, color);
                    break;
                case 2:
                    DrawFilledRect(pixels, w, h, cx - 14, cy + 8, 28, 4, color);
                    DrawFilledRect(pixels, w, h, cx - 14, cy - 2, 28, 4, color);
                    DrawFilledRect(pixels, w, h, cx - 14, cy - 12, 28, 4, color);
                    DrawFilledRect(pixels, w, h, cx - 2, cy - 14, 4, 28, color);
                    break;
                default:
                    DrawCircleOutline(pixels, w, h, cx, cy, 14, 3, color);
                    DrawFilledRect(pixels, w, h, cx - 12, cy - 2, 24, 4, color);
                    DrawFilledRect(pixels, w, h, cx - 2, cy - 12, 4, 24, color);
                    break;
            }
        }

        static void DrawCenteredBitmapText(Color32[] pixels, int w, int h, string text, int centerX, int bottomY, int scale, Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            int advance = 6 * scale;
            int totalW = text.Length * advance - scale;
            int startX = centerX - totalW / 2;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = char.ToUpperInvariant(text[i]);
                string[] rows = ResolveGlyph5x7(ch);
                if (rows != null)
                {
                    int gx = startX + i * advance;
                    for (int r = 0; r < 7; r++)
                    {
                        string rowBits = rows[r];
                        int py = bottomY + (6 - r) * scale;
                        for (int c = 0; c < 5; c++)
                        {
                            if (rowBits[c] == '#')
                            {
                                DrawFilledRect(pixels, w, h, gx + c * scale, py, scale, scale, color);
                            }
                        }
                    }
                }
            }
        }

        static string[] ResolveGlyph5x7(char ch)
        {
            return ch switch
            {
                '0' => new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
                '1' => new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
                '2' => new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" },
                '3' => new[] { ".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###." },
                '4' => new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
                '5' => new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
                '6' => new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." },
                '7' => new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
                '8' => new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
                '9' => new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
                '-' => new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." },
                'A' => new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
                'B' => new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
                'C' => new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
                'D' => new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
                'E' => new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
                'F' => new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
                'G' => new[] { ".###.", "#...#", "#....", "#..##", "#...#", "#...#", ".###." },
                'H' => new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
                'I' => new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
                'J' => new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
                'K' => new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
                'L' => new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
                'M' => new[] { "#...#", "##.##", "#.#.#", "#...#", "#...#", "#...#", "#...#" },
                'N' => new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
                'O' => new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
                'P' => new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
                'Q' => new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
                'R' => new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
                'S' => new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
                'T' => new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
                'U' => new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
                'V' => new[] { "#...#", "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#.." },
                'W' => new[] { "#...#", "#...#", "#...#", "#...#", "#.#.#", "##.##", "#...#" },
                'X' => new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
                'Y' => new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
                'Z' => new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
                _ => null
            };
        }

        void ClearOwnedSceneObjects()
        {
            m_IsBuilt = false;
            m_ExhibitCount = 0;
            m_HighlightedExhibitIndex = -1;
            m_BuiltUniversityId = null;
            m_IndoorLights.Clear();
            m_MaterialCache.Clear();

            for (int i = 0; i < MaxExhibits; i++)
            {
                m_ExhibitMarkerMaterials[i] = null;
                m_ExhibitHeaderMaterials[i] = null;
            }

            if (m_Root != null)
            {
                m_Root.gameObject.SetActive(false);
                HistoryHallUnityObject.DestroySafe(m_Root.gameObject);
                m_Root = null;
                m_ArchitectureRoot = null;
                m_MonumentRoot = null;
                m_ExhibitsRoot = null;
            }

            for (int i = 0; i < m_OwnedMeshes.Count; i++)
            {
                HistoryHallUnityObject.DestroySafe(m_OwnedMeshes[i]);
            }

            m_OwnedMeshes.Clear();
            m_BoxMesh = null;
            m_CylinderMesh = null;
            m_SphereMesh = null;
            m_FloorQuadMesh = null;
            m_SouthFacingQuadMesh = null;
            m_VitrineBoardQuadMesh = null;

            for (int i = 0; i < m_OwnedMaterials.Count; i++)
            {
                HistoryHallUnityObject.DestroySafe(m_OwnedMaterials[i]);
            }

            m_OwnedMaterials.Clear();
            m_SkylightFloorWashMat = null;
            m_SkylightCeilingWashMat = null;

            for (int i = 0; i < m_OwnedTextures.Count; i++)
            {
                HistoryHallUnityObject.DestroySafe(m_OwnedTextures[i]);
            }

            m_OwnedTextures.Clear();
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(HistoryHallBuilder));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            ClearOwnedSceneObjects();
        }
    }
}
