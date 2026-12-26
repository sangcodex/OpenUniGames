// Module responsibility: Complete runtime lifecycle of a 3D embodied character, including async GLB loading, contact shadow, sockets, accessories, and locomotion stepping.
// Adjacent modules: ActorCatalog supplies definitions; IGlbModelLoader decodes GLB bytes/files; ActorSockets and CreatureLocomotion3D drive attachments and animation.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Concrete runtime controller owning an instantiated 3D vinyl character, its soft contact shadow,
    /// socket attachments, equipped accessories, and 360-degree procedural locomotion.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var catalog = new ActorCatalog();
    /// ActorDefinition def = catalog.GetActorByLegacyFigure(1); // Legacy paper doll requires no GLB bytes
    /// using var actor = new EmbodiedActor(null, def, loader: null);
    /// var frame = new ActorPoseFrame { position = Vector3.zero, roomScale = 1f, emote = EmoteBonePose.Identity };
    /// actor.ApplyFrame(in frame, 0.016f);
    /// Debug.Log(actor.Root != null);
    /// </code>
    /// </example>
    public sealed class EmbodiedActor : IDisposable
    {
        const float ShadowElevationMeters = 0.012f;

        sealed class ActiveAccessorySlot
        {
            internal string id;
            internal string signature;
            internal AccessoryDefinition definition;
            internal readonly List<GameObject> spawned = new List<GameObject>(2);
            internal int generation;
        }

        static Mesh _cachedShadowDiscMesh;
        static Material _cachedShadowMaterial;

        readonly Transform _visualRoot;
        readonly Transform _shadowTransform;
        readonly MeshRenderer _shadowRenderer;
        readonly float _baseShadowRadius;
        readonly IGlbModelLoader _loader;
        readonly LocomotionKind _locomotionKind;
        readonly float _targetHeight;
        readonly int _maxDiyActorTriangles;
        readonly int _maxDiyAccessoryTriangles;
        readonly CreatureLocomotion3D _locomotion;

        readonly List<AccessoryDefinition> _desiredAccessories = new List<AccessoryDefinition>(8);
        readonly Dictionary<string, ActiveAccessorySlot> _activeAccessories =
            new Dictionary<string, ActiveAccessorySlot>(StringComparer.Ordinal);

        ImportedAvatarRig _importedExpressions;
        float _blinkTime;
        Transform _loadedModelTransform;
        NaiwaExpressionOverlay _expressionOverlay;
        NaiwaFaceDriver _face;
        NaiwaExpressionMood? _expressionOverride;
        NaiwaExpressionMood _activeExpressionMood = NaiwaExpressionMood.Neutral;
        int _layer;
        int _accessoryGenerationCounter;
        bool _lastTemporaryBlush;
        bool _disposed;

        public Transform Root { get; }
        public ActorDefinition Definition { get; }
        public ActorSockets Sockets { get; private set; }
        public HumanoidBoneMap HumanoidRig { get; private set; }
        public bool FootDown => _locomotion.FootDown;
        public string LoadError { get; private set; }
        public bool IsLoaded { get; private set; }
        public NaiwaExpressionMood ActiveExpressionMood => _activeExpressionMood;

        public Vector3 BodyCenter
        {
            get
            {
                Transform basis = _loadedModelTransform != null ? _loadedModelTransform : _visualRoot;
                if (basis != null && Sockets != null)
                {
                    return basis.TransformPoint(Sockets.LocalBodyCenter);
                }
                return Root != null
                    ? Root.position + Vector3.up * (_targetHeight * 0.52f)
                    : Vector3.zero;
            }
        }

        public Transform RightHandSocket => Sockets.RightHandGrip;

        public EmbodiedActor(
            Transform parent,
            ActorDefinition definition,
            IGlbModelLoader loader,
            int maxDiyActorTriangles = 60000,
            int maxDiyAccessoryTriangles = 20000)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (!definition.isLegacyPaperDoll && loader == null)
            {
                throw new ArgumentNullException(nameof(loader), "A non-null IGlbModelLoader is required for 3D GLB actors.");
            }
            if (maxDiyActorTriangles < 100)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDiyActorTriangles), "Triangle limit must be at least 100.");
            }
            if (maxDiyAccessoryTriangles < 100)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDiyAccessoryTriangles), "Accessory triangle limit must be at least 100.");
            }

            _loader = loader;
            _targetHeight = Mathf.Max(0.2f, definition.targetHeight);
            _locomotionKind = definition.ParseLocomotion();
            _maxDiyActorTriangles = maxDiyActorTriangles;
            _maxDiyAccessoryTriangles = maxDiyAccessoryTriangles;
            _layer = parent != null ? parent.gameObject.layer : 0;

            var rootGo = new GameObject($"Actor_{definition.id}");
            rootGo.layer = _layer;
            Root = rootGo.transform;
            if (parent != null)
            {
                Root.SetParent(parent, worldPositionStays: false);
            }

            var visualGo = new GameObject("Visual");
            visualGo.layer = _layer;
            _visualRoot = visualGo.transform;
            _visualRoot.SetParent(Root, worldPositionStays: false);

            _baseShadowRadius = Mathf.Clamp(_targetHeight * 0.33f, 0.16f, 0.45f);
            _shadowRenderer = CreateContactShadow(Root, _baseShadowRadius, _layer);
            _shadowTransform = _shadowRenderer.transform;

            Sockets = new ActorSockets(_visualRoot, _targetHeight);
            Sockets.SetLayer(_layer);
            _locomotion = new CreatureLocomotion3D(Root, _visualRoot, _locomotionKind, _targetHeight);
            // The egg shares the cast skeleton and rests directly on its shell.
            _locomotion.BodyContact = definition.id == "naiwa.naidan";

            if (definition.isLegacyPaperDoll)
            {
                IsLoaded = true;
            }
            else
            {
                _ = LoadBodyAsync();
            }
        }

        /// <summary>Refresh each frame while another actor has our attention.</summary>
        public void SetGazeTarget(Vector3 worldPoint, float influence = 1f)
        {
            if (!_disposed && _face != null) _face.LookAt(worldPoint, influence);
        }

        /// <summary>Optional, local 0..1 voice envelope. Send zero at the end of speech.</summary>
        public void SetMouthOpen(float amount)
        {
            if (!_disposed && _face != null) _face.Motion.MouthOpen = amount;
        }

        public void SetSmile(float amount)
        {
            if (!_disposed && _face != null) _face.Motion.Smile = amount;
        }

        public void SetExpressionOverride(NaiwaExpressionMood? mood)
        {
            _expressionOverride = mood;
            if (_disposed)
            {
                return;
            }

            _activeExpressionMood = mood ?? NaiwaExpressionMood.Neutral;
            if (_face != null) _face.Motion.Mood = _activeExpressionMood;
            _expressionOverlay?.SetMood(_activeExpressionMood);
            UpdateImportedExpression(0f);
        }

        void UpdateImportedExpression(float dt)
        {
            if (_importedExpressions == null) return;
            _blinkTime = Mathf.Repeat(_blinkTime + Mathf.Clamp(dt, 0f, 0.1f), 3.8f);
            float blink = Mathf.Clamp01(1f - Mathf.Abs(_blinkTime - 3.60f) / 0.095f);
            _importedExpressions.ApplyExpression(_activeExpressionMood, Mathf.SmoothStep(0f, 1f, blink));
        }

        public void ApplyFrame(in ActorPoseFrame frame, float dt)
        {
            if (_disposed || Root == null)
            {
                return;
            }

            Sockets?.Motion?.Restore();
            _locomotion.Step(in frame, dt);
            Sockets?.Motion?.Step(dt, Mathf.Max(frame.seated, _locomotion.SeatProgress));

            NaiwaExpressionMood resolvedMood;
            if (_expressionOverride.HasValue)
            {
                resolvedMood = _expressionOverride.Value;
            }
            else if (frame.emote.expressionMood != NaiwaExpressionMood.Neutral &&
                     (frame.emote.weight > 0.15f || frame.emote.emoteId == 0))
            {
                resolvedMood = frame.emote.expressionMood;
            }
            else
            {
                resolvedMood = NaiwaExpressionMood.Neutral;
            }

            _activeExpressionMood = resolvedMood;
            if (_face != null) _face.Motion.Mood = _activeExpressionMood;
            _expressionOverlay?.SetMood(_activeExpressionMood);
            UpdateImportedExpression(dt);

            bool suppressBlushForOverlay = _expressionOverlay != null && _activeExpressionMood != NaiwaExpressionMood.Neutral;
            bool tempBlush = !suppressBlushForOverlay && frame.emote.weight > 0.15f && frame.emote.temporaryBlush;
            _lastTemporaryBlush = tempBlush;
            Sockets?.SetTemporaryBlush(tempBlush);

            if (_shadowRenderer != null)
            {
                bool showShadow = !frame.riding && !Definition.isLegacyPaperDoll;
                if (_shadowRenderer.enabled != showShadow)
                {
                    _shadowRenderer.enabled = showShadow;
                }
                if (showShadow)
                {
                    float scale = frame.roomScale > 0.001f ? frame.roomScale : 1f;
                    float localGroundY = ShadowElevationMeters - (frame.air / scale);
                    _shadowTransform.localPosition = new Vector3(0f, localGroundY, 0f);
                    float airShrink = 1f / (1f + Mathf.Max(0f, frame.air) * 1.45f);
                    float r = _baseShadowRadius * airShrink;
                    _shadowTransform.localScale = new Vector3(r, 1f, r * 0.88f);
                }
            }
        }

        public void SyncAccessories(IReadOnlyList<AccessoryDefinition> equipped)
        {
            if (_disposed)
            {
                return;
            }

            _desiredAccessories.Clear();
            if (equipped != null)
            {
                for (int i = 0; i < equipped.Count; i++)
                {
                    if (equipped[i] != null && !string.IsNullOrWhiteSpace(equipped[i].id))
                    {
                        _desiredAccessories.Add(equipped[i].Clone());
                    }
                }
            }

            ApplyAccessoryDiff();
        }

        public void SetLayer(int layer)
        {
            _layer = layer;
            if (Root != null)
            {
                ActorSockets.ApplyLayerRecursive(Root, layer);
            }
            Sockets?.SetLayer(layer);
            _expressionOverlay?.SetLayer(layer);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _face = null;
            _importedExpressions = null;

            _expressionOverlay?.Dispose();
            _expressionOverlay = null;
            ClearAllEquippedAccessories();
            if (Root != null)
            {
                Root.gameObject.SetActive(false);
                EmbodimentUnityObject.DestroySafe(Root.gameObject);
            }
        }

        async Task LoadBodyAsync()
        {
            GameObject loaded = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(Definition.diyGlbAbsolutePath))
                {
                    loaded = await _loader.LoadGlbFileAsync(
                        Definition.diyGlbAbsolutePath,
                        _visualRoot,
                        _targetHeight,
                        _maxDiyActorTriangles,
                        applyVinylMaterial: true,
                        expectAvatar: true);
                }
                else if (!string.IsNullOrWhiteSpace(Definition.resourceGlbPath))
                {
                    TextAsset glbAsset = LoadGlbTextAsset(Definition.resourceGlbPath);
                    if (glbAsset == null || glbAsset.bytes == null || glbAsset.bytes.Length == 0)
                    {
                        LoadError = $"Missing GLB TextAsset resource at '{Definition.resourceGlbPath}'.";
                        return;
                    }
                    loaded = await _loader.LoadGlbBytesAsync(
                        glbAsset.bytes,
                        _visualRoot,
                        _targetHeight,
                        applyVinylMaterial: true);
                }
                else
                {
                    LoadError = $"Actor '{Definition.id}' has neither resourceGlbPath nor diyGlbAbsolutePath.";
                    return;
                }

                if (_disposed || _visualRoot == null)
                {
                    if (loaded != null)
                    {
                        EmbodimentUnityObject.DestroySafe(loaded);
                    }
                    return;
                }

                if (loaded == null)
                {
                    LoadError = $"GLB loader returned null for actor '{Definition.id}'.";
                    return;
                }

                if (loaded.transform.parent != _visualRoot)
                {
                    loaded.transform.SetParent(_visualRoot, worldPositionStays: false);
                }

                ClearAllEquippedAccessories();

                Transform loadedRoot = loaded.transform;
                _loadedModelTransform = loadedRoot;
                ActorSockets.ApplyLayerRecursive(loadedRoot, _layer);

                HumanoidBoneMap humanoid = UniversalRigMapper.TryDetect(loadedRoot);
                if (humanoid.IsRecognizedHumanoid)
                {
                    HumanoidRig = humanoid;
                    UniversalRigMapper.SynthesizeSocketsIfMissing(loadedRoot, humanoid, _targetHeight);
                }
                else
                {
                    HumanoidRig = null;
                }

                Sockets = new ActorSockets(loadedRoot, _targetHeight, Definition.isDiy ? null : Definition.id);
                Sockets.SetLayer(_layer);
                Sockets.SetTemporaryBlush(_lastTemporaryBlush);

                if (humanoid.IsRecognizedHumanoid)
                {
                    _locomotion.BindLoadedHierarchy(loadedRoot, humanoid);
                }
                else
                {
                    _locomotion.BindModel(loadedRoot, _locomotionKind, _targetHeight);
                }

                _importedExpressions = null;
                if (Definition.isDiy && loaded.TryGetComponent(out ImportedAvatarRig rig) && rig.HasExpressions)
                {
                    _importedExpressions = rig;
                    _blinkTime = ((Definition.id?.GetHashCode() ?? 0) & 1023) * (3f / 1024f);
                    UpdateImportedExpression(0f);
                }

                _face = _importedExpressions == null ? NaiwaFaceDriver.TryBind(loadedRoot, HumanoidRig?.Head) : null;
                RebuildExpressionOverlay();
                IsLoaded = true;

                ApplyAccessoryDiff();
            }
            catch (Exception ex)
            {
                if (loaded != null)
                {
                    EmbodimentUnityObject.DestroySafe(loaded);
                }
                LoadError = $"{ex.GetType().Name}: {ex.Message}";
                Debug.LogWarning($"[EmbodiedActor] Failed loading '{Definition.id}': {LoadError}");
            }
        }

        void RebuildExpressionOverlay()
        {
            _expressionOverlay?.Dispose();
            _expressionOverlay = null;

            if (_disposed || Sockets == null) return;
            if (_face != null)
            {
                _face.Motion.Mood = _expressionOverride ?? _activeExpressionMood;
                return;
            }
            if (_importedExpressions != null)
            {
                UpdateImportedExpression(0f);
                return;
            }

            bool diyFallback = Definition.isDiy && _loadedModelTransform != null &&
                               Sockets.GetSocket(SocketSlot.Face) != null;
            if (!diyFallback && !NaiwaExpressionOverlay.SupportsActor(Definition.id)) return;

            _expressionOverlay = new NaiwaExpressionOverlay(Definition.id, Sockets, _layer);
            _expressionOverlay.SetLayer(_layer);
            NaiwaExpressionMood targetMood = _expressionOverride ?? _activeExpressionMood;
            _activeExpressionMood = targetMood;
            _expressionOverlay.SetMood(targetMood);
        }

        void ApplyAccessoryDiff()
        {
            if (_disposed || Sockets == null)
            {
                return;
            }

            bool hasBlush = false;
            AccessoryDefinition blushDef = null;
            var keepIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < _desiredAccessories.Count; i++)
            {
                AccessoryDefinition acc = _desiredAccessories[i];
                if (string.Equals(acc.proceduralKind, "blush", StringComparison.OrdinalIgnoreCase))
                {
                    hasBlush = true;
                    blushDef = acc;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(acc.diyGlbAbsolutePath) &&
                    string.IsNullOrWhiteSpace(acc.resourceGlbPath) &&
                    string.IsNullOrWhiteSpace(acc.proceduralKind))
                {
                    continue;
                }

                keepIds.Add(acc.id);
            }

            Sockets.SetEquippedBlush(hasBlush, blushDef);

            if (_activeAccessories.Count > 0)
            {
                var toRemove = new List<string>();
                foreach (var kv in _activeAccessories)
                {
                    if (!keepIds.Contains(kv.Key))
                    {
                        toRemove.Add(kv.Key);
                    }
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    DestroyAccessorySlot(_activeAccessories[toRemove[i]]);
                    _activeAccessories.Remove(toRemove[i]);
                }
            }

            for (int i = 0; i < _desiredAccessories.Count; i++)
            {
                AccessoryDefinition acc = _desiredAccessories[i];
                if (!keepIds.Contains(acc.id))
                {
                    continue;
                }

                acc = Sockets.FitAccessory(acc);
                string sig = BuildAccessorySignature(acc);
                if (_activeAccessories.TryGetValue(acc.id, out ActiveAccessorySlot existing))
                {
                    if (string.Equals(existing.signature, sig, StringComparison.Ordinal))
                    {
                        UpdateAccessoryLocalTransform(existing, acc);
                        continue;
                    }
                    DestroyAccessorySlot(existing);
                    _activeAccessories.Remove(acc.id);
                }

                var slotState = new ActiveAccessorySlot
                {
                    id = acc.id,
                    signature = sig,
                    definition = acc,
                    generation = ++_accessoryGenerationCounter
                };
                _activeAccessories[acc.id] = slotState;
                SpawnAccessoryIntoSlot(slotState);
            }
        }

        void UpdateAccessoryLocalTransform(ActiveAccessorySlot slotState, AccessoryDefinition acc)
        {
            slotState.definition = acc;
            if (!string.IsNullOrWhiteSpace(acc.proceduralKind) &&
                string.Equals(acc.proceduralKind, "hoodie_mask", StringComparison.OrdinalIgnoreCase))
            {
                if (slotState.spawned.Count > 0 && slotState.spawned[0] != null)
                {
                    slotState.spawned[0].transform.localPosition = acc.localOffset;
                    slotState.spawned[0].transform.localRotation = Sockets.GetActorAlignedLocalRotation(SocketSlot.Face, acc.localEuler);
                }
                return;
            }

            if (slotState.spawned.Count > 0 && slotState.spawned[0] != null)
            {
                SocketSlot parsedSlot = acc.ParseSlot();
                slotState.spawned[0].transform.localPosition = acc.localOffset;
                slotState.spawned[0].transform.localRotation = Sockets.GetActorAlignedLocalRotation(parsedSlot, acc.localEuler);
            }
        }

        void SpawnAccessoryIntoSlot(ActiveAccessorySlot slotState)
        {
            AccessoryDefinition acc = slotState.definition;

            if (!string.IsNullOrWhiteSpace(acc.diyGlbAbsolutePath))
            {
                GameObject holder = CreateSocketHolder(acc);
                slotState.spawned.Add(holder);
                _ = LoadAccessoryGlbFileAsync(slotState, holder.transform);
                return;
            }

            if (!string.IsNullOrWhiteSpace(acc.resourceGlbPath))
            {
                TextAsset glbAsset = LoadGlbTextAsset(acc.resourceGlbPath);
                if (glbAsset != null && glbAsset.bytes != null && glbAsset.bytes.Length > 0 && _loader != null)
                {
                    GameObject holder = CreateSocketHolder(acc);
                    slotState.spawned.Add(holder);
                    _ = LoadAccessoryGlbBytesAsync(slotState, holder.transform, glbAsset.bytes);
                    return;
                }

                string fallbackKind = ResolveMissingGlbProceduralFallback(acc);
                if (!string.IsNullOrEmpty(fallbackKind))
                {
                    AccessoryDefinition fallbackDef = acc.Clone();
                    fallbackDef.proceduralKind = fallbackKind;
                    GameObject[] fallbackParts = Sockets.AttachProceduralAccessory(fallbackDef);
                    slotState.spawned.AddRange(fallbackParts);
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(acc.proceduralKind))
            {
                GameObject[] parts = Sockets.AttachProceduralAccessory(acc);
                slotState.spawned.AddRange(parts);
            }
        }

        GameObject CreateSocketHolder(AccessoryDefinition acc)
        {
            SocketSlot slot = acc.ParseSlot();
            Transform socket = Sockets.GetSocket(slot);
            var holder = new GameObject($"Acc_{acc.id}");
            holder.layer = _layer;
            Transform t = holder.transform;
            t.SetParent(socket, worldPositionStays: false);
            t.localPosition = acc.localOffset;
            t.localRotation = Sockets.GetActorAlignedLocalRotation(slot, acc.localEuler);
            t.localScale = Vector3.one;
            return holder;
        }

        async Task LoadAccessoryGlbBytesAsync(ActiveAccessorySlot slotState, Transform holder, byte[] glbBytes)
        {
            int expectedGen = slotState.generation;
            GameObject loaded = null;
            try
            {
                float targetSize = slotState.definition.scale > 0.001f ? slotState.definition.scale : 0.25f;
                loaded = await _loader.LoadGlbBytesAsync(glbBytes, holder, targetSize, applyVinylMaterial: true);
                if (!IsSlotStillValid(slotState, expectedGen, holder))
                {
                    if (loaded != null)
                    {
                        EmbodimentUnityObject.DestroySafe(loaded);
                    }
                    return;
                }
                if (loaded != null)
                {
                    ActorSockets.ApplyLayerRecursive(loaded.transform, _layer);
                    Sockets.BindLoadedAccessory(slotState.definition, holder, loaded.transform);
                }
            }
            catch (Exception ex)
            {
                if (loaded != null)
                {
                    EmbodimentUnityObject.DestroySafe(loaded);
                }
                Debug.LogWarning($"[EmbodiedActor] Failed loading accessory '{slotState.id}': {ex.Message}");
            }
        }

        async Task LoadAccessoryGlbFileAsync(ActiveAccessorySlot slotState, Transform holder)
        {
            int expectedGen = slotState.generation;
            GameObject loaded = null;
            try
            {
                if (_loader == null)
                {
                    return;
                }
                float targetSize = slotState.definition.scale > 0.001f ? slotState.definition.scale : 0.25f;
                loaded = await _loader.LoadGlbFileAsync(
                    slotState.definition.diyGlbAbsolutePath,
                    holder,
                    targetSize,
                    _maxDiyAccessoryTriangles,
                    applyVinylMaterial: true,
                    expectAvatar: false);
                if (!IsSlotStillValid(slotState, expectedGen, holder))
                {
                    if (loaded != null)
                    {
                        EmbodimentUnityObject.DestroySafe(loaded);
                    }
                    return;
                }
                if (loaded != null)
                {
                    ActorSockets.ApplyLayerRecursive(loaded.transform, _layer);
                }
            }
            catch (Exception ex)
            {
                if (loaded != null)
                {
                    EmbodimentUnityObject.DestroySafe(loaded);
                }
                Debug.LogWarning($"[EmbodiedActor] Failed loading DIY accessory '{slotState.id}': {ex.Message}");
            }
        }

        bool IsSlotStillValid(ActiveAccessorySlot slotState, int expectedGeneration, Transform holder)
        {
            return !_disposed &&
                   holder != null &&
                   _activeAccessories.TryGetValue(slotState.id, out ActiveAccessorySlot current) &&
                   ReferenceEquals(current, slotState) &&
                   current.generation == expectedGeneration;
        }

        void ClearAllEquippedAccessories()
        {
            foreach (var kv in _activeAccessories)
            {
                DestroyAccessorySlot(kv.Value);
            }
            _activeAccessories.Clear();
            Sockets?.SetEquippedBlush(false);
        }

        static void DestroyAccessorySlot(ActiveAccessorySlot slotState)
        {
            slotState.generation = -1;
            for (int i = 0; i < slotState.spawned.Count; i++)
            {
                if (slotState.spawned[i] != null)
                {
                    EmbodimentUnityObject.DestroySafe(slotState.spawned[i]);
                }
            }
            slotState.spawned.Clear();
        }

        static string BuildAccessorySignature(AccessoryDefinition acc)
        {
            return $"{acc.id}|{acc.slot}|{acc.resourceGlbPath}|{acc.diyGlbAbsolutePath}|{acc.proceduralKind}|{acc.scale:F4}";
        }

        static string ResolveMissingGlbProceduralFallback(AccessoryDefinition acc)
        {
            if (!string.IsNullOrWhiteSpace(acc.proceduralKind))
            {
                return acc.proceduralKind;
            }
            string id = acc.id ?? string.Empty;
            string res = acc.resourceGlbPath ?? string.Empty;
            if (string.Equals(id, "naiwa.mortarboard", StringComparison.OrdinalIgnoreCase) ||
                res.IndexOf("mortarboard", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "mortarboard_fallback";
            }
            if (string.Equals(id, "naiwa.check_sign", StringComparison.OrdinalIgnoreCase) ||
                res.IndexOf("check_sign", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "check_sign_fallback";
            }
            return string.Empty;
        }

        internal static TextAsset LoadGlbTextAsset(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }
            string trimmed = resourcePath.Trim();
            TextAsset direct = Resources.Load<TextAsset>(trimmed);
            if (direct != null)
            {
                return direct;
            }

            if (trimmed.EndsWith(".bytes", StringComparison.OrdinalIgnoreCase))
            {
                string withoutBytes = trimmed.Substring(0, trimmed.Length - 6);
                direct = Resources.Load<TextAsset>(withoutBytes);
                if (direct != null)
                {
                    return direct;
                }
            }

            if (!trimmed.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                direct = Resources.Load<TextAsset>(trimmed + ".glb");
                if (direct != null)
                {
                    return direct;
                }
            }
            else
            {
                string withoutGlb = trimmed.Substring(0, trimmed.Length - 4);
                direct = Resources.Load<TextAsset>(withoutGlb);
                if (direct != null)
                {
                    return direct;
                }
            }

            return null;
        }

        static MeshRenderer CreateContactShadow(Transform parent, float radius, int layer)
        {
            if (_cachedShadowDiscMesh == null)
            {
                // One shared mesh. A dense core under the two soles transitions
                // into a softer penumbra using Veil's existing vertex alpha.
                const int segments = 20;
                float[] radii = { 0.45f, 0.76f, 1f };
                int count = radii.Length * segments + 1;
                var verts = new Vector3[count];
                var norms = new Vector3[count];
                var uvs = new Vector2[count];
                var cols = new Color[count];
                var tris = new int[segments * (2 * radii.Length - 1) * 3];

                verts[0] = Vector3.zero;
                norms[0] = Vector3.up;
                uvs[0] = new Vector2(0.5f, 0.5f);
                cols[0] = new Color(1f, 1f, 1f, 0.89f);

                int tIndex = 0;
                for (int i = 0; i < segments; i++)
                {
                    float angle = (i / (float)segments) * Mathf.PI * 2f;
                    float x = Mathf.Cos(angle);
                    float z = Mathf.Sin(angle);
                    for (int ring = 0; ring < radii.Length; ring++)
                    {
                        int start = 1 + ring * segments;
                        int current = start + i;
                        int next = start + (i + 1) % segments;
                        float r = radii[ring];
                        float alpha = ring == 0 ? 0.70f + 0.30f * x * x : ring == 1 ? 0.20f : 0f;
                        verts[current] = new Vector3(x * r, 0f, z * r);
                        norms[current] = Vector3.up;
                        uvs[current] = new Vector2(x * r * 0.5f + 0.5f, z * r * 0.5f + 0.5f);
                        cols[current] = new Color(1f, 1f, 1f, alpha);

                        tris[tIndex++] = ring == 0 ? 0 : current - segments;
                        tris[tIndex++] = next;
                        tris[tIndex++] = current;
                        if (ring > 0)
                        {
                            tris[tIndex++] = current - segments;
                            tris[tIndex++] = next - segments;
                            tris[tIndex++] = next;
                        }
                    }
                }

                _cachedShadowDiscMesh = new Mesh
                {
                    name = "EmbodiedContactShadowDisc",
                    vertices = verts,
                    normals = norms,
                    uv = uvs,
                    colors = cols,
                    triangles = tris
                };
                _cachedShadowDiscMesh.RecalculateBounds();
            }

            if (_cachedShadowMaterial == null)
            {
                Shader veil = Resources.Load<Shader>("Veil");
                if (veil == null)
                {
                    veil = Shader.Find("Foldbook/Veil");
                }
                if (veil != null)
                {
                    _cachedShadowMaterial = new Material(veil)
                    {
                        name = "EmbodiedContactShadowMat",
                        enableInstancing = true
                    };
                    _cachedShadowMaterial.SetColor("_Color", new Color(0.14f, 0.10f, 0.16f, 1f));
                    _cachedShadowMaterial.SetFloat("_Opacity", 0.62f);
                    _cachedShadowMaterial.SetFloat("_Grain", 0f);
                    _cachedShadowMaterial.SetFloat("_Glow", 0f);
                    _cachedShadowMaterial.SetFloat("_Mask", 0f);
                }
                else
                {
                    Shader spriteShader = Shader.Find("Sprites/Default");
                    _cachedShadowMaterial = new Material(spriteShader)
                    {
                        name = "EmbodiedContactShadowFallbackMat",
                        color = new Color(0.14f, 0.10f, 0.16f, 0.56f)
                    };
                }
            }

            var go = new GameObject("ContactShadow");
            go.layer = layer;
            Transform t = go.transform;
            t.SetParent(parent, worldPositionStays: false);
            t.localPosition = new Vector3(0f, ShadowElevationMeters, 0f);
            t.localScale = new Vector3(radius, 1f, radius * 0.88f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _cachedShadowDiscMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _cachedShadowMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }
    }
}
