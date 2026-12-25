// Module responsibility: Validation and indexing of BuiltinActorsZh.json, legacy Figure/Gear mapping, and DIY hot-replacement.
// Adjacent modules: ActorManifest defines serialized types; EmbodiedActor consumes resolved ActorDefinition and AccessoryDefinition entries.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenCampus.Embodiment
{
    /// <summary>
    /// Validates and indexes built-in character and accessory definitions from <c>BuiltinActorsZh.json</c>,
    /// bridges legacy <c>Figure</c> (0..5) and <c>Gear</c> bitmask identifiers, and merges user DIY entries.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var catalog = new ActorCatalog();
    /// string naiwaId = catalog.LegacyFigureToActorId(5);
    /// bool found = catalog.TryGetActor(naiwaId, out ActorDefinition naiwa);
    /// Debug.Log($"{found}: {naiwa.id} ({naiwa.targetHeight}m)");
    /// </code>
    /// </example>
    public sealed class ActorCatalog
    {
        const string DefaultResourcePath = "BuiltinActorsZh";
        const int RequiredLegacyFigureCount = 6;

        static string _validatedResourcePath;
        static ActorDefinition[] _validatedBuiltinActors;
        static AccessoryDefinition[] _validatedBuiltinAccessories;

        readonly List<ActorDefinition> _builtinActors;
        readonly List<AccessoryDefinition> _builtinAccessories;
        readonly List<ActorDefinition> _allActors = new List<ActorDefinition>(16);
        readonly List<AccessoryDefinition> _allAccessories = new List<AccessoryDefinition>(16);

        readonly Dictionary<string, ActorDefinition> _actorsById =
            new Dictionary<string, ActorDefinition>(StringComparer.Ordinal);
        readonly Dictionary<int, ActorDefinition> _actorsByLegacyFigure =
            new Dictionary<int, ActorDefinition>();
        readonly Dictionary<string, AccessoryDefinition> _accessoriesById =
            new Dictionary<string, AccessoryDefinition>(StringComparer.Ordinal);
        readonly Dictionary<int, AccessoryDefinition> _accessoriesByLegacyGearBit =
            new Dictionary<int, AccessoryDefinition>();
        readonly HashSet<string> _builtinActorIds =
            new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> _builtinAccessoryIds =
            new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyList<ActorDefinition> Actors => _allActors;
        public IReadOnlyList<AccessoryDefinition> Accessories => _allAccessories;
        public IReadOnlyList<ActorDefinition> BuiltinActors => _builtinActors;
        public IReadOnlyList<AccessoryDefinition> BuiltinAccessories => _builtinAccessories;
        public ActorDefinition DefaultActor => _actorsByLegacyFigure.TryGetValue(0, out ActorDefinition cat) ? cat : _builtinActors[0];

        public ActorCatalog(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Resource path cannot be empty.", nameof(resourcePath));
            }

            EnsureBuiltinValidatedOnce(resourcePath.Trim(), out ActorDefinition[] actors, out AccessoryDefinition[] accessories);
            _builtinActors = CloneActorArray(actors);
            _builtinAccessories = CloneAccessoryArray(accessories);
            InitializeBuiltinSets();
            RebuildIndexes(diyActors: null, diyAccessories: null);
        }

        public ActorCatalog(BuiltinActorsBook book)
        {
            if (book == null)
            {
                throw new ArgumentNullException(nameof(book));
            }

            ValidateBuiltinBook(book, out ActorDefinition[] actors, out AccessoryDefinition[] accessories);
            _builtinActors = CloneActorArray(actors);
            _builtinAccessories = CloneAccessoryArray(accessories);
            InitializeBuiltinSets();
            RebuildIndexes(diyActors: null, diyAccessories: null);
        }

        public bool TryGetActor(string actorId, out ActorDefinition actor)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                actor = null;
                return false;
            }
            return _actorsById.TryGetValue(actorId.Trim(), out actor);
        }

        public ActorDefinition GetActorOrDefault(string actorId)
        {
            return TryGetActor(actorId, out ActorDefinition found) ? found : DefaultActor;
        }

        public bool TryGetActorByLegacyFigure(int legacyFigure, out ActorDefinition actor)
        {
            return _actorsByLegacyFigure.TryGetValue(legacyFigure, out actor);
        }

        public ActorDefinition GetActorByLegacyFigure(int legacyFigure)
        {
            return _actorsByLegacyFigure.TryGetValue(legacyFigure, out ActorDefinition found)
                ? found
                : DefaultActor;
        }

        public string LegacyFigureToActorId(int legacyFigure)
        {
            return _actorsByLegacyFigure.TryGetValue(legacyFigure, out ActorDefinition found)
                ? found.id
                : DefaultActor.id;
        }

        public int ActorIdToLegacyFigure(string actorId, int fallbackFigure = 0)
        {
            if (TryGetActor(actorId, out ActorDefinition found) && found.legacyFigure >= 0)
            {
                return found.legacyFigure;
            }
            return fallbackFigure;
        }

        public bool TryGetAccessory(string accessoryId, out AccessoryDefinition accessory)
        {
            if (string.IsNullOrWhiteSpace(accessoryId))
            {
                accessory = null;
                return false;
            }
            return _accessoriesById.TryGetValue(accessoryId.Trim(), out accessory);
        }

        public bool TryGetAccessoryByLegacyGearBit(int legacyGearBit, out AccessoryDefinition accessory)
        {
            if (legacyGearBit <= 0)
            {
                accessory = null;
                return false;
            }
            return _accessoriesByLegacyGearBit.TryGetValue(legacyGearBit, out accessory);
        }

        public string LegacyGearBitToAccessoryId(int legacyGearBit)
        {
            return TryGetAccessoryByLegacyGearBit(legacyGearBit, out AccessoryDefinition found)
                ? found.id
                : null;
        }

        public int AccessoryIdToLegacyGearBit(string accessoryId)
        {
            return TryGetAccessory(accessoryId, out AccessoryDefinition found) && found.legacyGearBit > 0
                ? found.legacyGearBit
                : 0;
        }

        public List<AccessoryDefinition> ResolveEquippedAccessories(int legacyGearMask, IEnumerable<string> accessoryIds = null)
        {
            var result = new List<AccessoryDefinition>(8);
            var added = new HashSet<string>(StringComparer.Ordinal);

            if (legacyGearMask > 0)
            {
                foreach (var kv in _accessoriesByLegacyGearBit)
                {
                    if ((legacyGearMask & kv.Key) != 0 && added.Add(kv.Value.id))
                    {
                        result.Add(kv.Value);
                    }
                }
            }

            if (accessoryIds != null)
            {
                foreach (string rawId in accessoryIds)
                {
                    if (TryGetAccessory(rawId, out AccessoryDefinition acc) && added.Add(acc.id))
                    {
                        result.Add(acc);
                    }
                }
            }

            return result;
        }

        public int ComputeLegacyGearMask(IEnumerable<string> accessoryIds)
        {
            if (accessoryIds == null)
            {
                return 0;
            }
            int mask = 0;
            foreach (string rawId in accessoryIds)
            {
                if (TryGetAccessory(rawId, out AccessoryDefinition acc) && acc.legacyGearBit > 0)
                {
                    mask |= acc.legacyGearBit;
                }
            }
            return mask;
        }

        public void ReplaceDiyEntries(
            IEnumerable<ActorDefinition> diyActors,
            IEnumerable<AccessoryDefinition> diyAccessories)
        {
            var validatedActors = new List<ActorDefinition>();
            var seenDiyActors = new HashSet<string>(StringComparer.Ordinal);

            if (diyActors != null)
            {
                foreach (ActorDefinition entry in diyActors)
                {
                    if (entry == null)
                    {
                        throw new ArgumentException("DIY actor collection contains a null entry.", nameof(diyActors));
                    }
                    ActorDefinition copy = NormalizeAndValidateDiyActor(entry);
                    if (_builtinActorIds.Contains(copy.id))
                    {
                        throw new ArgumentException($"DIY actor id '{copy.id}' collides with a built-in actor id.", nameof(diyActors));
                    }
                    if (!seenDiyActors.Add(copy.id))
                    {
                        throw new ArgumentException($"Duplicate DIY actor id '{copy.id}'.", nameof(diyActors));
                    }
                    validatedActors.Add(copy);
                }
            }

            var validatedAccessories = new List<AccessoryDefinition>();
            var seenDiyAccessories = new HashSet<string>(StringComparer.Ordinal);

            if (diyAccessories != null)
            {
                foreach (AccessoryDefinition entry in diyAccessories)
                {
                    if (entry == null)
                    {
                        throw new ArgumentException("DIY accessory collection contains a null entry.", nameof(diyAccessories));
                    }
                    AccessoryDefinition copy = NormalizeAndValidateDiyAccessory(entry);
                    if (_builtinAccessoryIds.Contains(copy.id))
                    {
                        throw new ArgumentException($"DIY accessory id '{copy.id}' collides with a built-in accessory id.", nameof(diyAccessories));
                    }
                    if (!seenDiyAccessories.Add(copy.id))
                    {
                        throw new ArgumentException($"Duplicate DIY accessory id '{copy.id}'.", nameof(diyAccessories));
                    }
                    validatedAccessories.Add(copy);
                }
            }

            RebuildIndexes(validatedActors, validatedAccessories);
        }

        void InitializeBuiltinSets()
        {
            _builtinActorIds.Clear();
            for (int i = 0; i < _builtinActors.Count; i++)
            {
                _builtinActorIds.Add(_builtinActors[i].id);
            }

            _builtinAccessoryIds.Clear();
            for (int i = 0; i < _builtinAccessories.Count; i++)
            {
                _builtinAccessoryIds.Add(_builtinAccessories[i].id);
            }
        }

        void RebuildIndexes(List<ActorDefinition> diyActors, List<AccessoryDefinition> diyAccessories)
        {
            _allActors.Clear();
            _actorsById.Clear();
            _actorsByLegacyFigure.Clear();

            for (int i = 0; i < _builtinActors.Count; i++)
            {
                ActorDefinition actor = _builtinActors[i];
                _allActors.Add(actor);
                _actorsById[actor.id] = actor;
                if (actor.legacyFigure >= 0)
                {
                    _actorsByLegacyFigure[actor.legacyFigure] = actor;
                }
            }

            if (diyActors != null)
            {
                for (int i = 0; i < diyActors.Count; i++)
                {
                    ActorDefinition actor = diyActors[i];
                    _allActors.Add(actor);
                    _actorsById[actor.id] = actor;
                }
            }

            _allAccessories.Clear();
            _accessoriesById.Clear();
            _accessoriesByLegacyGearBit.Clear();

            for (int i = 0; i < _builtinAccessories.Count; i++)
            {
                AccessoryDefinition acc = _builtinAccessories[i];
                _allAccessories.Add(acc);
                _accessoriesById[acc.id] = acc;
                if (acc.legacyGearBit > 0)
                {
                    _accessoriesByLegacyGearBit[acc.legacyGearBit] = acc;
                }
            }

            if (diyAccessories != null)
            {
                for (int i = 0; i < diyAccessories.Count; i++)
                {
                    AccessoryDefinition acc = diyAccessories[i];
                    _allAccessories.Add(acc);
                    _accessoriesById[acc.id] = acc;
                }
            }
        }

        static void EnsureBuiltinValidatedOnce(
            string resourcePath,
            out ActorDefinition[] actors,
            out AccessoryDefinition[] accessories)
        {
            if (_validatedBuiltinActors != null &&
                _validatedBuiltinAccessories != null &&
                string.Equals(_validatedResourcePath, resourcePath, StringComparison.Ordinal))
            {
                actors = _validatedBuiltinActors;
                accessories = _validatedBuiltinAccessories;
                return;
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new FormatException($"Missing or empty BuiltinActors resource at '{resourcePath}'.");
            }

            BuiltinActorsBook parsed = JsonUtility.FromJson<BuiltinActorsBook>(asset.text);
            ValidateBuiltinBook(parsed, out ActorDefinition[] validActors, out AccessoryDefinition[] validAccessories);

            _validatedResourcePath = resourcePath;
            _validatedBuiltinActors = validActors;
            _validatedBuiltinAccessories = validAccessories;
            actors = validActors;
            accessories = validAccessories;
        }

        static void ValidateBuiltinBook(
            BuiltinActorsBook book,
            out ActorDefinition[] validActors,
            out AccessoryDefinition[] validAccessories)
        {
            if (book == null || book.actors == null || book.actors.Length < RequiredLegacyFigureCount)
            {
                throw new FormatException("BuiltinActorsZh.json must define at least 6 built-in actors.");
            }
            if (book.accessories == null || book.accessories.Length < 7)
            {
                throw new FormatException("BuiltinActorsZh.json must define at least 7 built-in accessories.");
            }

            var actorIds = new HashSet<string>(StringComparer.Ordinal);
            var legacyFigures = new HashSet<int>();
            validActors = new ActorDefinition[book.actors.Length];

            for (int i = 0; i < book.actors.Length; i++)
            {
                ActorDefinition raw = book.actors[i];
                if (raw == null || string.IsNullOrWhiteSpace(raw.id) || string.IsNullOrWhiteSpace(raw.displayName))
                {
                    throw new FormatException($"Built-in actor at index {i} is missing id or displayName.");
                }
                ActorDefinition copy = raw.Clone();
                copy.id = copy.id.Trim();
                copy.isDiy = false;

                if (!actorIds.Add(copy.id))
                {
                    throw new FormatException($"Duplicate built-in actor id '{copy.id}'.");
                }
                if (copy.targetHeight is < 0.15f or > 5f)
                {
                    throw new FormatException($"Built-in actor '{copy.id}' has out-of-range targetHeight {copy.targetHeight}.");
                }
                if (!ActorDefinition.TryParseLocomotion(copy.locomotion, out _))
                {
                    throw new FormatException($"Built-in actor '{copy.id}' has invalid locomotion '{copy.locomotion}'.");
                }
                if (!copy.isLegacyPaperDoll && string.IsNullOrWhiteSpace(copy.resourceGlbPath))
                {
                    throw new FormatException($"Built-in 3D actor '{copy.id}' must specify resourceGlbPath.");
                }
                if (!string.IsNullOrWhiteSpace(copy.accentHex) &&
                    !ColorUtility.TryParseHtmlString("#" + copy.accentHex.TrimStart('#'), out _))
                {
                    throw new FormatException($"Built-in actor '{copy.id}' has invalid accentHex '{copy.accentHex}'.");
                }
                if (copy.legacyFigure >= 0 && !legacyFigures.Add(copy.legacyFigure))
                {
                    throw new FormatException($"Duplicate legacyFigure {copy.legacyFigure} on built-in actor '{copy.id}'.");
                }
                validActors[i] = copy;
            }

            for (int fig = 0; fig < RequiredLegacyFigureCount; fig++)
            {
                if (!legacyFigures.Contains(fig))
                {
                    throw new FormatException($"BuiltinActorsZh.json is missing legacyFigure mapping for {fig}.");
                }
            }

            var accessoryIds = new HashSet<string>(StringComparer.Ordinal);
            var gearBits = new HashSet<int>();
            validAccessories = new AccessoryDefinition[book.accessories.Length];

            for (int i = 0; i < book.accessories.Length; i++)
            {
                AccessoryDefinition raw = book.accessories[i];
                if (raw == null || string.IsNullOrWhiteSpace(raw.id) || string.IsNullOrWhiteSpace(raw.displayName))
                {
                    throw new FormatException($"Built-in accessory at index {i} is missing id or displayName.");
                }
                AccessoryDefinition copy = raw.Clone();
                copy.id = copy.id.Trim();
                copy.isDiy = false;

                if (!accessoryIds.Add(copy.id))
                {
                    throw new FormatException($"Duplicate built-in accessory id '{copy.id}'.");
                }
                if (!AccessoryDefinition.TryParseSlot(copy.slot, out _))
                {
                    throw new FormatException($"Built-in accessory '{copy.id}' has invalid slot '{copy.slot}'.");
                }
                if (copy.scale is <= 0f or > 10f)
                {
                    throw new FormatException($"Built-in accessory '{copy.id}' has invalid scale {copy.scale}.");
                }
                if (copy.legacyGearBit > 0 && !gearBits.Add(copy.legacyGearBit))
                {
                    throw new FormatException($"Duplicate legacyGearBit {copy.legacyGearBit} on accessory '{copy.id}'.");
                }
                validAccessories[i] = copy;
            }

            int[] requiredGearBits = { 1, 2, 4 };
            for (int i = 0; i < requiredGearBits.Length; i++)
            {
                if (!gearBits.Contains(requiredGearBits[i]))
                {
                    throw new FormatException($"BuiltinActorsZh.json is missing legacyGearBit mapping for {requiredGearBits[i]}.");
                }
            }
        }

        static ActorDefinition NormalizeAndValidateDiyActor(ActorDefinition entry)
        {
            if (string.IsNullOrWhiteSpace(entry.id))
            {
                throw new ArgumentException("DIY actor id cannot be empty.");
            }
            if (string.IsNullOrWhiteSpace(entry.diyGlbAbsolutePath) && string.IsNullOrWhiteSpace(entry.resourceGlbPath))
            {
                throw new ArgumentException($"DIY actor '{entry.id}' must specify diyGlbAbsolutePath or resourceGlbPath.");
            }

            ActorDefinition copy = entry.Clone();
            copy.id = copy.id.Trim();
            copy.displayName = string.IsNullOrWhiteSpace(copy.displayName) ? copy.id : copy.displayName.Trim();
            copy.subtitle = copy.subtitle ?? string.Empty;
            copy.legacyFigure = -1;
            copy.isLegacyPaperDoll = false;
            copy.isDiy = true;
            copy.targetHeight = Mathf.Clamp(copy.targetHeight > 0.05f ? copy.targetHeight : 0.85f, 0.15f, 4.5f);
            if (!ActorDefinition.TryParseLocomotion(copy.locomotion, out _))
            {
                copy.locomotion = LocomotionKind.BipedWaddle.ToString();
            }
            if (string.IsNullOrWhiteSpace(copy.accentHex) ||
                !ColorUtility.TryParseHtmlString("#" + copy.accentHex.TrimStart('#'), out _))
            {
                copy.accentHex = "F6B93B";
            }
            return copy;
        }

        static AccessoryDefinition NormalizeAndValidateDiyAccessory(AccessoryDefinition entry)
        {
            if (string.IsNullOrWhiteSpace(entry.id))
            {
                throw new ArgumentException("DIY accessory id cannot be empty.");
            }
            if (string.IsNullOrWhiteSpace(entry.diyGlbAbsolutePath) &&
                string.IsNullOrWhiteSpace(entry.resourceGlbPath) &&
                string.IsNullOrWhiteSpace(entry.proceduralKind))
            {
                throw new ArgumentException($"DIY accessory '{entry.id}' must specify a GLB path or proceduralKind.");
            }

            AccessoryDefinition copy = entry.Clone();
            copy.id = copy.id.Trim();
            copy.displayName = string.IsNullOrWhiteSpace(copy.displayName) ? copy.id : copy.displayName.Trim();
            copy.legacyGearBit = 0;
            copy.isDiy = true;
            copy.scale = Mathf.Clamp(copy.scale > 0.001f ? copy.scale : 0.25f, 0.02f, 5f);
            if (!AccessoryDefinition.TryParseSlot(copy.slot, out _))
            {
                copy.slot = SocketSlot.HeadTop.ToString();
            }
            return copy;
        }

        static List<ActorDefinition> CloneActorArray(ActorDefinition[] source)
        {
            var list = new List<ActorDefinition>(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                list.Add(source[i].Clone());
            }
            return list;
        }

        static List<AccessoryDefinition> CloneAccessoryArray(AccessoryDefinition[] source)
        {
            var list = new List<AccessoryDefinition>(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                list.Add(source[i].Clone());
            }
            return list;
        }
    }
}
