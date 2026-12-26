// Module responsibility: Exploration-mode 3D prop placement, built-in Naiwa meme prop assembly, and per-campus JSON persistence under <diyRoot>/Placements/<campusKey>.json.
// Adjacent modules: Uses IGlbModelLoader (DiyGlbLoader) for GLB instantiation and DiyConfig for placement limits; driven by DiyWorkshopGui.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using OpenCampus.Embodiment;
using UnityEngine;

namespace OpenCampus.DIY
{
    /// <summary>
    /// Snapshot of the player's ground position and world-space forward direction used when placing a 3D prop.
    /// Note that in OpenCampus, an actor root's front face is local <c>-Z</c>, so its world facing direction is <c>-actorRoot.forward</c>.
    /// </summary>
    public readonly struct DiyPlayerPose
    {
        public readonly Vector3 GroundPosition;
        public readonly Vector3 WorldFacingDirection;
        public readonly DiyPropPlacer.GroundHeightSampler GroundSampler;

        public DiyPlayerPose(
            Vector3 groundPosition,
            Vector3 worldFacingDirection,
            DiyPropPlacer.GroundHeightSampler groundSampler = null)
        {
            GroundPosition = groundPosition;
            WorldFacingDirection = worldFacingDirection;
            GroundSampler = groundSampler;
        }

        public static DiyPlayerPose FromActorRoot(
            Vector3 groundPosition,
            Transform actorRoot,
            DiyPropPlacer.GroundHeightSampler groundSampler = null)
        {
            Vector3 facing = actorRoot != null ? -actorRoot.forward : Vector3.forward;
            return new DiyPlayerPose(groundPosition, facing, groundSampler);
        }
    }

    /// <summary>
    /// Outcome of placing, removing, or clearing personal campus 3D props.
    /// </summary>
    public readonly struct DiyPlacementOutcome
    {
        public readonly bool Succeeded;
        public readonly string StatusMessage;
        public readonly GameObject SpawnedObject;

        public DiyPlacementOutcome(bool succeeded, string statusMessage, GameObject spawnedObject = null)
        {
            Succeeded = succeeded;
            StatusMessage = statusMessage ?? "";
            SpawnedObject = spawnedObject;
        }
    }

    /// <summary>
    /// Serializable entry persisted per placed 3D prop inside <c>&lt;diyRoot&gt;/Placements/&lt;campusKey&gt;.json</c>.
    /// </summary>
    [Serializable]
    public sealed class DiyPlacedPropRecord
    {
        public string instanceId;
        public string propId;
        public string displayName;
        public bool isDiy;
        public Vector3 position;
        public float yawDegrees;
        public float scale = 1f;
    }

    /// <summary>
    /// On-disk JSON document storing all personal 3D props placed within a single campus.
    /// </summary>
    [Serializable]
    public sealed class DiyCampusPlacementsFile
    {
        public int schemaVersion = 1;
        public string campusKey;
        public List<DiyPlacedPropRecord> placements = new List<DiyPlacedPropRecord>();
    }

    /// <summary>
    /// Places, restores, and clears personal 3D DIY props and built-in campus meme props in front of the player,
    /// persisting placements per campus in <c>&lt;diyRoot&gt;/Placements/&lt;campusKey&gt;.json</c>.
    /// <example>
    /// <code>
    /// using OpenCampus.DIY;
    /// using UnityEngine;
    ///
    /// DiyConfig config = DiyConfig.LoadFromResources();
    /// var validator = new DiyValidator(config);
    /// using var loader = new DiyGlbLoader(config);
    /// using var placer = new DiyPropPlacer(config, loader, validator.DiyRootPath);
    /// await placer.RestoreCampusPlacementsAsync("zjs_xiasha");
    /// DiyPlacementOutcome result = await placer.PlacePropInFrontAsync(
    ///     placer.AvailableProps[0],
    ///     new Vector3(0f, 0f, 0f),
    ///     Vector3.forward);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class DiyPropPlacer : IDisposable
    {
        public delegate bool GroundHeightSampler(Vector3 worldPoint, out float groundY);

        const string PlacementsFolderName = "Placements";
        const float MaxAllowedGroundDeltaMeters = 1.25f;
        const float MinPropScale = 0.4f;
        const float MaxPropScale = 3.0f;
        static readonly float[] ScalePresets = { 0.65f, 1.0f, 1.45f, 2.0f };

        readonly DiyConfig m_Config;
        readonly IGlbModelLoader m_GlbLoader;
        readonly string m_PlacementsDirPath;
        readonly Transform m_Container;
        readonly bool m_OwnsContainer;

        readonly List<DiyPropDefinition> m_BuiltinProps = new List<DiyPropDefinition>();
        readonly List<DiyPropDefinition> m_AvailableProps = new List<DiyPropDefinition>();
        readonly Dictionary<string, DiyPropDefinition> m_PropsById = new Dictionary<string, DiyPropDefinition>(StringComparer.Ordinal);
        readonly List<DiyPlacedPropRecord> m_ActiveRecords = new List<DiyPlacedPropRecord>();
        readonly List<GameObject> m_ActiveObjects = new List<GameObject>();
        readonly List<UnityEngine.Object> m_ProceduralAssets = new List<UnityEngine.Object>();

        Mesh m_SharedUnitSphereMesh;
        Mesh m_SharedUnitBoxMesh;
        string m_CurrentCampusKey;
        bool m_Disposed;

        public IReadOnlyList<DiyPropDefinition> AvailableProps => m_AvailableProps;
        public IReadOnlyList<DiyPlacedPropRecord> CurrentPlacements => m_ActiveRecords;
        public string CurrentCampusKey => m_CurrentCampusKey;
        public int PlacedCount => m_ActiveRecords.Count;
        public int MaxPlacedProps => m_Config.maxPlacedPropsPerCampus;

        public DiyPropPlacer(
            DiyConfig config,
            IGlbModelLoader glbLoader,
            string diyRootPath,
            Transform propContainer = null)
        {
            m_Config = config ?? throw new ArgumentNullException(nameof(config));
            m_Config.Validate();
            m_GlbLoader = glbLoader ?? throw new ArgumentNullException(nameof(glbLoader));

            if (string.IsNullOrWhiteSpace(diyRootPath))
            {
                throw new ArgumentException("DIY root path must not be empty.", nameof(diyRootPath));
            }

            m_PlacementsDirPath = Path.Combine(Path.GetFullPath(diyRootPath), PlacementsFolderName);
            Directory.CreateDirectory(m_PlacementsDirPath);

            if (propContainer != null)
            {
                m_Container = propContainer;
                m_OwnsContainer = false;
            }
            else
            {
                var containerGo = new GameObject("DiyCampusProps");
                m_Container = containerGo.transform;
                m_OwnsContainer = true;
            }

            m_CurrentCampusKey = SanitizeCampusKey(CampusServices.Scope);
            LoadBuiltinPropDefinitions();
            RefreshAvailableProps(Array.Empty<DiyPropDefinition>());
        }

        public static string SanitizeCampusKey(string rawCampusKey)
        {
            string source = string.IsNullOrWhiteSpace(rawCampusKey) ? CampusServices.Scope : rawCampusKey.Trim();
            if (string.IsNullOrWhiteSpace(source))
            {
                return "default_campus";
            }

            var sb = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length && sb.Length < 64; i++)
            {
                char c = source[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
                else if (c == '/' || c == '\\' || c == '.' || c == ' ')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                    {
                        sb.Append('_');
                    }
                }
            }

            string cleaned = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(cleaned) ? "default_campus" : cleaned;
        }

        public string GetPlacementFilePath(string campusKey = null)
        {
            string safeKey = SanitizeCampusKey(campusKey ?? m_CurrentCampusKey);
            return Path.Combine(m_PlacementsDirPath, safeKey + ".json");
        }

        public void RefreshAvailableProps(IReadOnlyList<DiyPropDefinition> diyProps)
        {
            m_AvailableProps.Clear();
            m_PropsById.Clear();

            for (int i = 0; i < m_BuiltinProps.Count; i++)
            {
                DiyPropDefinition builtin = m_BuiltinProps[i];
                m_AvailableProps.Add(builtin);
                m_PropsById[builtin.id] = builtin;
            }

            if (diyProps == null)
            {
                return;
            }

            for (int i = 0; i < diyProps.Count; i++)
            {
                DiyPropDefinition diy = diyProps[i];
                if (diy == null || string.IsNullOrEmpty(diy.id) || m_PropsById.ContainsKey(diy.id))
                {
                    continue;
                }

                m_AvailableProps.Add(diy);
                m_PropsById[diy.id] = diy;
            }
        }

        public async Task RestoreCampusPlacementsAsync(string campusKey = null)
        {
            ThrowIfDisposed();

            m_CurrentCampusKey = SanitizeCampusKey(campusKey);
            ClearSpawnedSceneObjectsOnly();

            string filePath = GetPlacementFilePath(m_CurrentCampusKey);
            if (!File.Exists(filePath))
            {
                return;
            }

            DiyCampusPlacementsFile saved;
            try
            {
                string rawJson = File.ReadAllText(filePath, Encoding.UTF8);
                saved = JsonUtility.FromJson<DiyCampusPlacementsFile>(rawJson);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Failed to read campus prop placements '{filePath}': {ex.Message}");
                return;
            }

            if (saved == null || saved.placements == null)
            {
                return;
            }

            int limit = Mathf.Min(saved.placements.Count, m_Config.maxPlacedPropsPerCampus);
            for (int i = 0; i < limit; i++)
            {
                DiyPlacedPropRecord record = saved.placements[i];
                if (record == null || string.IsNullOrEmpty(record.propId))
                {
                    continue;
                }

                if (!m_PropsById.TryGetValue(record.propId, out DiyPropDefinition propDef))
                {
                    Debug.LogWarning(
                        $"Skipping saved campus prop '{record.propId}' in '{m_CurrentCampusKey}' because its DIY package is not currently available.");
                    continue;
                }

                try
                {
                    float appliedScale = float.IsFinite(record.scale) && record.scale > 0.05f
                        ? Mathf.Clamp(record.scale, MinPropScale, MaxPropScale)
                        : 1f;
                    record.scale = appliedScale;

                    GameObject instance = await InstantiatePropVisualAsync(
                        propDef,
                        record.position,
                        record.yawDegrees,
                        appliedScale);
                    if (m_Disposed)
                    {
                        DiyGlbLoader.DestroyUnityObject(instance);
                        return;
                    }

                    m_ActiveRecords.Add(record);
                    m_ActiveObjects.Add(instance);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
                {
                    Debug.LogWarning($"Failed to restore campus prop '{record.propId}': {ex.Message}");
                }
            }
        }

        public Task<DiyPlacementOutcome> PlacePropInFrontAsync(DiyPropDefinition prop, DiyPlayerPose playerPose)
        {
            return PlacePropInFrontAsync(
                prop,
                playerPose.GroundPosition,
                playerPose.WorldFacingDirection,
                playerPose.GroundSampler);
        }

        public async Task<DiyPlacementOutcome> PlacePropInFrontAsync(
            DiyPropDefinition prop,
            Vector3 playerGroundPosition,
            Vector3 worldFacingDirection,
            GroundHeightSampler groundSampler = null)
        {
            ThrowIfDisposed();

            if (prop == null)
            {
                throw new ArgumentNullException(nameof(prop));
            }

            if (m_ActiveRecords.Count >= m_Config.maxPlacedPropsPerCampus)
            {
                string limitMsg = string.Format(m_Config.ui.statusPropLimitFormat, m_Config.maxPlacedPropsPerCampus);
                return new DiyPlacementOutcome(succeeded: false, statusMessage: limitMsg);
            }

            Vector3 planarFacing = new Vector3(worldFacingDirection.x, 0f, worldFacingDirection.z);
            if (planarFacing.sqrMagnitude <= 1e-5f)
            {
                planarFacing = Vector3.forward;
            }
            else
            {
                planarFacing.Normalize();
            }

            Vector3 targetPosition = ComputePlacementGroundPoint(playerGroundPosition, planarFacing, groundSampler);

            // Every prop's front face is local -Z. Aligning +Z with planarFacing aims local -Z back toward the player.
            float yawDegrees = Mathf.Repeat(Mathf.Atan2(planarFacing.x, planarFacing.z) * Mathf.Rad2Deg, 360f);

            GameObject instance;
            try
            {
                instance = await InstantiatePropVisualAsync(prop, targetPosition, yawDegrees);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            {
                string failMsg = string.Format(m_Config.ui.statusLoadFailedFormat, ex.Message);
                return new DiyPlacementOutcome(succeeded: false, statusMessage: failMsg);
            }

            if (m_Disposed)
            {
                DiyGlbLoader.DestroyUnityObject(instance);
                return new DiyPlacementOutcome(succeeded: false, statusMessage: "Prop placer was disposed.");
            }

            var record = new DiyPlacedPropRecord
            {
                instanceId = Guid.NewGuid().ToString("N").Substring(0, 12),
                propId = prop.id,
                displayName = prop.displayName,
                isDiy = prop.isDiy,
                position = targetPosition,
                yawDegrees = yawDegrees,
                scale = 1f
            };

            m_ActiveRecords.Add(record);
            m_ActiveObjects.Add(instance);
            SaveCurrentCampusPlacements();

            string okMsg = string.Format(
                m_Config.ui.statusPropPlacedFormat,
                prop.displayName,
                m_ActiveRecords.Count,
                m_Config.maxPlacedPropsPerCampus);
            return new DiyPlacementOutcome(succeeded: true, statusMessage: okMsg, spawnedObject: instance);
        }

        public DiyPlacementOutcome RotateLastProp(float deltaYawDegrees)
        {
            ThrowIfDisposed();

            if (!float.IsFinite(deltaYawDegrees))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaYawDegrees),
                    deltaYawDegrees,
                    "Rotation delta must be a finite angle in degrees.");
            }

            if (m_ActiveRecords.Count == 0)
            {
                return new DiyPlacementOutcome(succeeded: false, statusMessage: m_Config.ui.statusNoPropsToRemove);
            }

            int lastIndex = m_ActiveRecords.Count - 1;
            DiyPlacedPropRecord record = m_ActiveRecords[lastIndex];
            GameObject lastObj = lastIndex < m_ActiveObjects.Count ? m_ActiveObjects[lastIndex] : null;

            float nextYaw = Mathf.Repeat(record.yawDegrees + deltaYawDegrees, 360f);
            record.yawDegrees = nextYaw;

            if (lastObj != null)
            {
                lastObj.transform.rotation = Quaternion.Euler(0f, nextYaw, 0f);
            }

            SaveCurrentCampusPlacements();

            string label = string.IsNullOrWhiteSpace(record.displayName) ? record.propId : record.displayName;
            string status = string.Format(CultureInfo.InvariantCulture, "{0} ({1:F0} deg)", label, nextYaw);
            return new DiyPlacementOutcome(succeeded: true, statusMessage: status, spawnedObject: lastObj);
        }

        public DiyPlacementOutcome CycleLastPropScale()
        {
            ThrowIfDisposed();

            if (m_ActiveRecords.Count == 0)
            {
                return new DiyPlacementOutcome(succeeded: false, statusMessage: m_Config.ui.statusNoPropsToRemove);
            }

            int lastIndex = m_ActiveRecords.Count - 1;
            DiyPlacedPropRecord record = m_ActiveRecords[lastIndex];
            GameObject lastObj = lastIndex < m_ActiveObjects.Count ? m_ActiveObjects[lastIndex] : null;

            float currentScale = float.IsFinite(record.scale) && record.scale > 0.01f ? record.scale : 1f;
            int nearestIndex = 0;
            float bestDelta = float.MaxValue;
            for (int i = 0; i < ScalePresets.Length; i++)
            {
                float delta = Mathf.Abs(ScalePresets[i] - currentScale);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    nearestIndex = i;
                }
            }

            float nextScale = ScalePresets[(nearestIndex + 1) % ScalePresets.Length];
            record.scale = nextScale;

            if (lastObj != null)
            {
                lastObj.transform.localScale = Vector3.one * nextScale;
            }

            SaveCurrentCampusPlacements();

            string label = string.IsNullOrWhiteSpace(record.displayName) ? record.propId : record.displayName;
            string status = string.Format(CultureInfo.InvariantCulture, "{0} ({1:F2}x)", label, nextScale);
            return new DiyPlacementOutcome(succeeded: true, statusMessage: status, spawnedObject: lastObj);
        }

        public DiyPlacementOutcome RemoveLastProp()
        {
            ThrowIfDisposed();

            if (m_ActiveRecords.Count == 0)
            {
                return new DiyPlacementOutcome(succeeded: false, statusMessage: m_Config.ui.statusNoPropsToRemove);
            }

            int lastIndex = m_ActiveRecords.Count - 1;
            GameObject lastObj = m_ActiveObjects[lastIndex];
            m_ActiveObjects.RemoveAt(lastIndex);
            m_ActiveRecords.RemoveAt(lastIndex);

            DiyGlbLoader.DestroyUnityObject(lastObj);
            SaveCurrentCampusPlacements();

            return new DiyPlacementOutcome(succeeded: true, statusMessage: m_Config.ui.statusLastPropRemoved);
        }

        public DiyPlacementOutcome ClearCurrentCampusProps()
        {
            ThrowIfDisposed();

            if (m_ActiveRecords.Count == 0)
            {
                return new DiyPlacementOutcome(succeeded: false, statusMessage: m_Config.ui.statusNoPropsToRemove);
            }

            ClearSpawnedSceneObjectsOnly();
            SaveCurrentCampusPlacements();

            return new DiyPlacementOutcome(succeeded: true, statusMessage: m_Config.ui.statusPropsCleared);
        }

        Vector3 ComputePlacementGroundPoint(
            Vector3 playerGroundPosition,
            Vector3 planarFacing,
            GroundHeightSampler groundSampler)
        {
            float fullDist = m_Config.propPlaceDistanceMeters;
            Vector3 candidate = playerGroundPosition + planarFacing * fullDist;
            if (groundSampler == null)
            {
                return candidate;
            }

            if (groundSampler(candidate, out float groundY) &&
                Mathf.Abs(groundY - playerGroundPosition.y) <= MaxAllowedGroundDeltaMeters)
            {
                candidate.y = groundY;
                return candidate;
            }

            Vector3 closer = playerGroundPosition + planarFacing * (fullDist * 0.5f);
            if (groundSampler(closer, out float closerY) &&
                Mathf.Abs(closerY - playerGroundPosition.y) <= MaxAllowedGroundDeltaMeters)
            {
                closer.y = closerY;
                return closer;
            }

            return playerGroundPosition;
        }

        async Task<GameObject> InstantiatePropVisualAsync(
            DiyPropDefinition prop,
            Vector3 worldPosition,
            float yawDegrees,
            float scale = 1f)
        {
            GameObject propRoot;

            if (prop.isDiy && !string.IsNullOrWhiteSpace(prop.diyGlbAbsolutePath))
            {
                propRoot = await m_GlbLoader.LoadGlbFileAsync(
                    prop.diyGlbAbsolutePath,
                    m_Container,
                    prop.targetHeightMeters,
                    m_Config.maxPropTriangles,
                    prop.applyVinylMaterial,
                    expectAvatar: false);
            }
            else if (!string.IsNullOrWhiteSpace(prop.resourceGlbPath))
            {
                TextAsset glbAsset = Resources.Load<TextAsset>(prop.resourceGlbPath);
                if (glbAsset != null && glbAsset.bytes != null && glbAsset.bytes.Length >= DiyValidator.GlbHeaderLength)
                {
                    propRoot = await m_GlbLoader.LoadGlbBytesAsync(
                        glbAsset.bytes,
                        m_Container,
                        prop.targetHeightMeters,
                        prop.applyVinylMaterial);
                }
                else
                {
                    propRoot = BuildProceduralBuiltinProp(prop);
                }
            }
            else
            {
                propRoot = BuildProceduralBuiltinProp(prop);
            }

            float appliedScale = float.IsFinite(scale) && scale > 0.05f
                ? Mathf.Clamp(scale, MinPropScale, MaxPropScale)
                : 1f;
            propRoot.name = "CampusProp_" + prop.id;
            propRoot.transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f, yawDegrees, 0f));
            propRoot.transform.localScale = Vector3.one * appliedScale;
            return propRoot;
        }

        void LoadBuiltinPropDefinitions()
        {
            m_BuiltinProps.Clear();
            if (m_Config.builtinProps == null)
            {
                return;
            }

            for (int i = 0; i < m_Config.builtinProps.Length; i++)
            {
                DiyBuiltinPropEntry entry = m_Config.builtinProps[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || string.IsNullOrWhiteSpace(entry.displayName))
                {
                    continue;
                }

                if (!Enum.TryParse(entry.builtinShape ?? "", ignoreCase: true, out BuiltinPropShape shape))
                {
                    shape = BuiltinPropShape.None;
                }

                float clampedHeight = Mathf.Clamp(
                    entry.targetHeightMeters,
                    m_Config.minHeightMeters,
                    m_Config.maxHeightMeters);

                m_BuiltinProps.Add(new DiyPropDefinition
                {
                    id = entry.id.Trim(),
                    displayName = entry.displayName.Trim(),
                    subtitle = (entry.subtitle ?? "").Trim(),
                    diyGlbAbsolutePath = "",
                    resourceGlbPath = (entry.resourceGlbPath ?? "").Trim(),
                    builtinShape = shape,
                    targetHeightMeters = clampedHeight,
                    yawDegrees = 0f,
                    applyVinylMaterial = true,
                    isDiy = false
                });
            }
        }

        GameObject BuildProceduralBuiltinProp(DiyPropDefinition prop)
        {
            var rootGo = new GameObject("BuiltinProp_" + prop.id);
            rootGo.transform.SetParent(m_Container, worldPositionStays: false);

            var wrapperGo = new GameObject(DiyGlbLoader.NormalizedChildName);
            Transform wrapper = wrapperGo.transform;
            wrapper.SetParent(rootGo.transform, worldPositionStays: false);

            switch (prop.builtinShape)
            {
                case BuiltinPropShape.MortarboardCap:
                    AssembleMortarboardCap(wrapper);
                    break;
                case BuiltinPropShape.GreenCheckSign:
                    AssembleGreenCheckSign(wrapper);
                    break;
                default:
                    throw new InvalidDataException($"Unsupported built-in prop shape '{prop.builtinShape}' for '{prop.id}'.");
            }

            float scale = prop.targetHeightMeters;
            wrapper.localScale = new Vector3(scale, scale, scale);
            wrapper.localPosition = Vector3.zero;
            wrapper.localRotation = Quaternion.identity;
            return rootGo;
        }

        // Assembled in a 1.0m canonical height range [0, 1] facing local -Z (0, 0, -1).
        void AssembleMortarboardCap(Transform parent)
        {
            Material matCream = CreateVinylColorMaterial("FFF7E2");
            Material matGold = CreateVinylColorMaterial("F5C242");
            Material matWood = CreateVinylColorMaterial("8C5535");
            Material matCharcoal = CreateVinylColorMaterial("222428");
            Material matSkullcap = CreateVinylColorMaterial("1B1D21");

            AddSpherePart(parent, "PedestalRim", matGold, new Vector3(0f, 0.035f, 0f), new Vector3(0.58f, 0.07f, 0.58f), Vector3.zero);
            AddSpherePart(parent, "PedestalTop", matCream, new Vector3(0f, 0.075f, 0f), new Vector3(0.48f, 0.065f, 0.48f), Vector3.zero);
            AddBoxPart(parent, "StandPost", matWood, new Vector3(0f, 0.27f, 0f), new Vector3(0.10f, 0.34f, 0.10f), Vector3.zero);
            AddSpherePart(parent, "StandCushion", matCream, new Vector3(0f, 0.45f, 0f), new Vector3(0.28f, 0.10f, 0.28f), Vector3.zero);

            AddSpherePart(parent, "SkullcapBand", matCharcoal, new Vector3(0f, 0.52f, 0f), new Vector3(0.58f, 0.11f, 0.58f), Vector3.zero);
            AddSpherePart(parent, "SkullcapCrown", matSkullcap, new Vector3(0f, 0.66f, 0f), new Vector3(0.55f, 0.32f, 0.55f), Vector3.zero);

            AddBoxPart(parent, "MortarBoardTop", matCharcoal, new Vector3(0f, 0.84f, 0f), new Vector3(0.92f, 0.07f, 0.92f), new Vector3(4f, 0f, 0f));
            AddSpherePart(parent, "CenterButton", matGold, new Vector3(0f, 0.90f, 0f), new Vector3(0.10f, 0.055f, 0.10f), Vector3.zero);

            AddBoxPart(parent, "TasselCordTop", matGold, new Vector3(-0.24f, 0.885f, -0.04f), new Vector3(0.48f, 0.03f, 0.035f), new Vector3(4f, 0f, 0f));
            AddSpherePart(parent, "TasselKnot", matGold, new Vector3(-0.47f, 0.83f, -0.04f), new Vector3(0.068f, 0.068f, 0.068f), Vector3.zero);
            AddBoxPart(parent, "TasselDrop", matGold, new Vector3(-0.475f, 0.65f, -0.04f), new Vector3(0.036f, 0.32f, 0.036f), Vector3.zero);
            AddSpherePart(parent, "TasselFringe", matGold, new Vector3(-0.475f, 0.46f, -0.04f), new Vector3(0.088f, 0.16f, 0.088f), Vector3.zero);
        }

        // Assembled in a 1.0m canonical height range [0, 1] facing local -Z (0, 0, -1).
        void AssembleGreenCheckSign(Transform parent)
        {
            Material matWoodBase = CreateVinylColorMaterial("945738");
            Material matCreamPost = CreateVinylColorMaterial("FFF9EC");
            Material matEmeraldRim = CreateVinylColorMaterial("1E8449");
            Material matEmeraldFace = CreateVinylColorMaterial("2ECC71");
            Material matWhiteCheck = CreateVinylColorMaterial("FFFFFF");
            Material matGoldPin = CreateVinylColorMaterial("F6B93B");

            AddBoxPart(parent, "PlinthBottom", matWoodBase, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.06f, 0.26f), Vector3.zero);
            AddBoxPart(parent, "PlinthCollar", matCreamPost, new Vector3(0f, 0.075f, 0f), new Vector3(0.22f, 0.04f, 0.16f), Vector3.zero);
            AddBoxPart(parent, "SignPost", matCreamPost, new Vector3(0f, 0.34f, 0f), new Vector3(0.075f, 0.52f, 0.075f), Vector3.zero);

            AddBoxPart(parent, "PlaqueRim", matEmeraldRim, new Vector3(0f, 0.76f, 0f), new Vector3(0.50f, 0.44f, 0.085f), Vector3.zero);
            AddBoxPart(parent, "PlaqueFaceFront", matEmeraldFace, new Vector3(0f, 0.76f, -0.046f), new Vector3(0.44f, 0.38f, 0.02f), Vector3.zero);
            AddBoxPart(parent, "PlaqueFaceBack", matEmeraldFace, new Vector3(0f, 0.76f, 0.046f), new Vector3(0.44f, 0.38f, 0.02f), Vector3.zero);
            AddSpherePart(parent, "TopFinial", matGoldPin, new Vector3(0f, 0.99f, 0f), new Vector3(0.08f, 0.05f, 0.08f), Vector3.zero);

            // Front (-Z) check mark: when viewed looking toward +Z, left is -X and right is +X.
            AddBoxPart(parent, "CheckShortFront", matWhiteCheck, new Vector3(-0.085f, 0.725f, -0.066f), new Vector3(0.14f, 0.062f, 0.032f), new Vector3(0f, 0f, -42f));
            AddBoxPart(parent, "CheckLongFront", matWhiteCheck, new Vector3(0.058f, 0.775f, -0.066f), new Vector3(0.27f, 0.062f, 0.032f), new Vector3(0f, 0f, 46f));

            // Back (+Z) mirrored check mark so the signpost reads cleanly from behind as well.
            AddBoxPart(parent, "CheckShortBack", matWhiteCheck, new Vector3(0.085f, 0.725f, 0.066f), new Vector3(0.14f, 0.062f, 0.032f), new Vector3(0f, 0f, 42f));
            AddBoxPart(parent, "CheckLongBack", matWhiteCheck, new Vector3(-0.058f, 0.775f, 0.066f), new Vector3(0.27f, 0.062f, 0.032f), new Vector3(0f, 0f, -46f));
        }

        void AddSpherePart(
            Transform parent,
            string partName,
            Material material,
            Vector3 localPosition,
            Vector3 scaleDiameter,
            Vector3 localEuler)
        {
            m_SharedUnitSphereMesh ??= BuildUnitSphereMesh(20, 14);
            var go = new GameObject(partName);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPosition;
            t.localRotation = Quaternion.Euler(localEuler);
            t.localScale = scaleDiameter;
            go.AddComponent<MeshFilter>().sharedMesh = m_SharedUnitSphereMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        void AddBoxPart(
            Transform parent,
            string partName,
            Material material,
            Vector3 localPosition,
            Vector3 size,
            Vector3 localEuler)
        {
            m_SharedUnitBoxMesh ??= BuildUnitBoxMesh();
            var go = new GameObject(partName);
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = localPosition;
            t.localRotation = Quaternion.Euler(localEuler);
            t.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = m_SharedUnitBoxMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        Material CreateVinylColorMaterial(string hexRgb)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hexRgb, out Color color))
            {
                color = Color.white;
            }

            Shader shader = Resources.Load<Shader>("VinylSurface") ?? Shader.Find(DiyGlbLoader.VinylShaderName);
            if (shader == null)
            {
                shader = Resources.Load<Shader>("Card");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var mat = new Material(shader)
            {
                name = "BuiltinVinyl_" + hexRgb,
                enableInstancing = true
            };
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (mat.HasProperty("_UseVertexColor"))
            {
                mat.SetFloat("_UseVertexColor", 0f);
            }

            m_ProceduralAssets.Add(mat);
            return mat;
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
                    var normal = new Vector3(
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
                name = "DiyUnitSphere",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_ProceduralAssets.Add(mesh);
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
                c[0], c[1], c[2], c[3], // Bottom (-Y)
                c[7], c[4], c[0], c[3], // Left (-X)
                c[4], c[5], c[1], c[0], // Back (+Z)
                c[6], c[7], c[3], c[2], // Front (-Z)
                c[5], c[6], c[2], c[1], // Right (+X)
                c[7], c[6], c[5], c[4]  // Top (+Y)
            };

            Vector3 up = Vector3.up, down = Vector3.down;
            Vector3 left = Vector3.left, right = Vector3.right;
            Vector3 fwd = Vector3.forward, back = Vector3.back;

            Vector3[] normals =
            {
                down, down, down, down,
                left, left, left, left,
                fwd,  fwd,  fwd,  fwd,
                back, back, back, back,
                right, right, right, right,
                up,   up,   up,   up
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
                name = "DiyUnitBox",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            m_ProceduralAssets.Add(mesh);
            return mesh;
        }

        void SaveCurrentCampusPlacements()
        {
            string filePath = GetPlacementFilePath(m_CurrentCampusKey);
            var payload = new DiyCampusPlacementsFile
            {
                schemaVersion = 1,
                campusKey = m_CurrentCampusKey,
                placements = new List<DiyPlacedPropRecord>(m_ActiveRecords)
            };

            string json = JsonUtility.ToJson(payload, prettyPrint: true);
            DiyValidator.WriteTextAtomically(filePath, json);
        }

        void ClearSpawnedSceneObjectsOnly()
        {
            for (int i = 0; i < m_ActiveObjects.Count; i++)
            {
                DiyGlbLoader.DestroyUnityObject(m_ActiveObjects[i]);
            }

            m_ActiveObjects.Clear();
            m_ActiveRecords.Clear();
        }

        void ThrowIfDisposed()
        {
            if (m_Disposed)
            {
                throw new ObjectDisposedException(nameof(DiyPropPlacer));
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
            {
                return;
            }

            m_Disposed = true;
            ClearSpawnedSceneObjectsOnly();

            if (m_OwnsContainer && m_Container != null)
            {
                DiyGlbLoader.DestroyUnityObject(m_Container.gameObject);
            }

            for (int i = 0; i < m_ProceduralAssets.Count; i++)
            {
                DiyGlbLoader.DestroyUnityObject(m_ProceduralAssets[i]);
            }

            m_ProceduralAssets.Clear();
            m_SharedUnitSphereMesh = null;
            m_SharedUnitBoxMesh = null;
        }
    }
}
