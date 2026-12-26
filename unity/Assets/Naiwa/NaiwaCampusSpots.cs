// Module responsibility: multi-campus Naiwa NPC spot placement, distance-culled
// EmbodiedActor lifecycle, player-facing glance tracking, looping signature meme
// poses, and proximity/emote-sync encounter status banners.
// Local player emote state lives in MemeEmoteController; IMGUI wheel rendering
// lives in MemeEmoteWheelGui.

using System;
using System.Collections.Generic;
using System.IO;
using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;

namespace OpenCampus.Naiwa
{
    /// <summary>
    /// Ready-to-render encounter status banner returned each frame by <see cref="NaiwaCampusSpots.Step"/>.
    /// </summary>
    public struct SpotSpeechResult
    {
        public string spotId;
        public int spotEmoteId;
        public bool isNearby;
        public bool isExactMatch;
        public string npcLine;
        public string syncPrompt;
        public string syncedCelebration;

        public static SpotSpeechResult None => default;

        public bool HasSpeech =>
            !string.IsNullOrEmpty(syncedCelebration) ||
            !string.IsNullOrEmpty(npcLine) ||
            !string.IsNullOrEmpty(syncPrompt);

        public string ActiveBanner =>
            !string.IsNullOrEmpty(syncedCelebration)
                ? syncedCelebration
                : !string.IsNullOrEmpty(npcLine) && !string.IsNullOrEmpty(syncPrompt)
                    ? npcLine + "  " + syncPrompt
                    : !string.IsNullOrEmpty(npcLine)
                        ? npcLine
                        : syncPrompt;
    }

    /// <summary>
    /// Immutable snapshot of a resolved Naiwa encounter spot on the active campus.
    /// </summary>
    public readonly struct ResolvedNaiwaSpot
    {
        public readonly string SpotId;
        public readonly string MatchedSiteId;
        public readonly string NpcTitle;
        public readonly int EmoteId;
        public readonly Vector3 Position;
        public readonly float DefaultYaw;

        public ResolvedNaiwaSpot(
            string spotId,
            string matchedSiteId,
            string npcTitle,
            int emoteId,
            Vector3 position,
            float defaultYaw)
        {
            SpotId = spotId;
            MatchedSiteId = matchedSiteId;
            NpcTitle = npcTitle;
            EmoteId = emoteId;
            Position = position;
            DefaultYaw = defaultYaw;
        }
    }

    /// <summary>
    /// Resolves up to 8 non-overlapping campus Naiwa family encounter spots beside landmark doors,
    /// lazily spawns lightweight <see cref="EmbodiedActor"/> instances within visible range,
    /// turns/glances toward nearby players, loops each spot's signature meme pose, and reports
    /// greeting and emote-sync celebration lines.
    /// <example>
    /// <code>
    /// var catalog = new ActorCatalog();
    /// var sites = new List&lt;(string siteId, Vector3 doorPos)&gt;
    /// {
    ///     ("FlightGate", new Vector3(2.3f, 0f, 0.1f)),
    ///     ("Library", new Vector3(18.8f, 0f, 80.25f))
    /// };
    /// using var spots = new NaiwaCampusSpots(
    ///     parent: null,
    ///     catalog: catalog,
    ///     loader: glbLoader,
    ///     campusSites: sites,
    ///     groundSampler: p =&gt; (true, 0f));
    /// SpotSpeechResult speech = spots.Step(new Vector3(4.2f, 0f, -1.8f), 0.016f, playerActiveEmoteId: 4);
    /// Debug.Log(speech.syncedCelebration);
    /// </code>
    /// </example>
    /// </summary>
    public sealed class NaiwaCampusSpots : IDisposable
    {
        const int MaxCampusSpots = 8;
        const float VisibilityExitMarginMeters = 3.5f;
        const float MaxAnchorElevationDeltaMeters = 2.2f;
        const float CelebrationHoldDurationSeconds = 3.2f;
        const float TurnRateDegPerSecond = 165f;

        static readonly float[] RadialSweepAnglesDeg =
        {
            0f, 22.5f, -22.5f, 45f, -45f, 67.5f, -67.5f, 90f,
            -90f, 112.5f, -112.5f, 135f, -135f, 157.5f, -157.5f, 180f
        };

        sealed class SpotRuntime
        {
            internal NaiwaSpotTemplate template;
            internal ActorDefinition actorDefinition;
            internal List<AccessoryDefinition> accessories;
            internal string matchedSiteId;
            internal Vector3 position;
            internal float defaultYaw;
            internal float currentYaw;
            internal float spawnYaw;
            internal float phaseOffset;
            internal int greetingCursor;
            internal EmbodiedActor actor;
        }

        readonly Transform spotsRoot;
        readonly IGlbModelLoader loader;
        readonly NaiwaMemesConfig config;
        readonly List<SpotRuntime> spots = new(MaxCampusSpots);
        readonly List<ResolvedNaiwaSpot> resolvedViews = new(MaxCampusSpots);

        float elapsedTime;
        int activeApproachSpotIndex = -1;
        string activeGreetingLine;
        float greetingCycleRemaining;
        int celebrationSpotIndex = -1;
        int lastCelebratedPlayerEmoteId;
        bool celebrationWasExact;
        string celebrationLine;
        float celebrationHoldRemaining;
        bool disposed;

        public NaiwaCampusSpots(
            Transform parent,
            ActorCatalog catalog,
            IGlbModelLoader loader,
            IReadOnlyList<(string siteId, Vector3 doorPos)> campusSites,
            Func<Vector3, (bool ok, float y)> groundSampler,
            NaiwaMemesConfig config = null)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            this.loader = loader ?? throw new ArgumentNullException(nameof(loader));
            if (campusSites == null) throw new ArgumentNullException(nameof(campusSites));
            if (groundSampler == null) throw new ArgumentNullException(nameof(groundSampler));

            if (config == null)
            {
                var asset = Resources.Load<TextAsset>(MemeEmoteController.DefaultResourceName);
                if (!asset)
                {
                    throw new InvalidDataException(
                        $"Missing TextAsset resource '{MemeEmoteController.DefaultResourceName}'.");
                }

                config = JsonUtility.FromJson<NaiwaMemesConfig>(asset.text);
                if (config == null)
                {
                    throw new InvalidDataException(
                        $"Failed to deserialize '{MemeEmoteController.DefaultResourceName}'.");
                }
            }

            config.Validate();
            this.config = config;

            var rootObject = new GameObject("NaiwaCampusSpots");
            if (parent != null)
            {
                rootObject.layer = parent.gameObject.layer;
                rootObject.transform.SetParent(parent, worldPositionStays: false);
            }
            spotsRoot = rootObject.transform;

            ResolveCampusSpots(catalog, campusSites, groundSampler);
        }

        public IReadOnlyList<ResolvedNaiwaSpot> Spots => resolvedViews;

        public int SpawnedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < spots.Count; i++)
                {
                    if (spots[i].actor != null)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public SpotSpeechResult Step(
            Vector3 playerPosition,
            float dt,
            int playerActiveEmoteId = 0,
            bool night = false)
        {
            if (disposed || spots.Count == 0)
            {
                return SpotSpeechResult.None;
            }

            float clampedDt = Max(0f, dt);
            elapsedTime += clampedDt;

            if (celebrationHoldRemaining > 0f)
            {
                celebrationHoldRemaining = Max(0f, celebrationHoldRemaining - clampedDt);
                if (celebrationHoldRemaining <= 0f)
                {
                    celebrationSpotIndex = -1;
                    celebrationLine = null;
                    lastCelebratedPlayerEmoteId = 0;
                }
            }

            float enterVisibleSq = config.spotVisibleRange * config.spotVisibleRange;
            float exitRange = config.spotVisibleRange + VisibilityExitMarginMeters;
            float exitVisibleSq = exitRange * exitRange;

            int nearestIndex = -1;
            float nearestApproachDistance = config.spotApproachRange;

            for (int i = 0; i < spots.Count; i++)
            {
                SpotRuntime spot = spots[i];
                Vector3 toPlayer = playerPosition - spot.position;
                float planarDistSq = toPlayer.x * toPlayer.x + toPlayer.z * toPlayer.z;
                float fullDistSq = toPlayer.sqrMagnitude;

                bool shouldRender = spot.actor == null || !spot.actor.Root.gameObject.activeSelf
                    ? fullDistSq <= enterVisibleSq
                    : fullDistSq <= exitVisibleSq;

                if (!shouldRender)
                {
                    if (spot.actor != null && spot.actor.Root != null && spot.actor.Root.gameObject.activeSelf)
                    {
                        spot.actor.Root.gameObject.SetActive(false);
                    }
                    continue;
                }

                float planarDistance = Sqrt(planarDistSq);
                float fullDistance = Sqrt(fullDistSq);

                if (fullDistance < nearestApproachDistance)
                {
                    nearestApproachDistance = fullDistance;
                    nearestIndex = i;
                }

                float glanceWeight = SmoothStep(
                    1f,
                    0f,
                    InverseLerp(1.05f, config.spotGlanceRange, planarDistance));

                float yawToPlayer = planarDistSq > 0.0004f
                    ? Atan2(-toPlayer.x, -toPlayer.z) * Rad2Deg
                    : spot.defaultYaw;

                float desiredBodyYaw = LerpAngle(spot.defaultYaw, yawToPlayer, glanceWeight * 0.84f);
                spot.currentYaw = clampedDt > 0f
                    ? MoveTowardsAngle(spot.currentYaw, desiredBodyYaw, TurnRateDegPerSecond * clampedDt)
                    : desiredBodyYaw;

                bool firstSpawnFrame = false;
                if (spot.actor == null)
                {
                    spot.spawnYaw = spot.currentYaw;
                    spot.actor = new EmbodiedActor(spotsRoot, spot.actorDefinition, loader);
                    spot.actor.SyncAccessories(spot.accessories);
                    firstSpawnFrame = true;
                }
                else if (!spot.actor.Root.gameObject.activeSelf)
                {
                    spot.actor.Root.gameObject.SetActive(true);
                }

                float animTime = elapsedTime + spot.phaseOffset;
                EmoteBonePose memePose = MemeEmoteController.EvaluateMemePose(
                    spot.template.emoteId,
                    animTime,
                    weight: 1f);

                float baseMemeYawOffset = memePose.rootYawOffset;
                float bodyTurnFromSpawn = DeltaAngle(spot.spawnYaw, spot.currentYaw);
                memePose.rootYawOffset = bodyTurnFromSpawn + baseMemeYawOffset;

                if (glanceWeight > 0.01f)
                {
                    float effectiveFacingYaw = spot.currentYaw + baseMemeYawOffset;
                    float headGlanceDelta = Clamp(
                        DeltaAngle(effectiveFacingYaw, yawToPlayer) * 0.42f * glanceWeight,
                        -26f,
                        26f);
                    memePose.headEuler.y += headGlanceDelta;
                }

                bool playerSyncingHere = fullDistance < config.spotApproachRange && playerActiveEmoteId > 0;
                float hopAir = playerSyncingHere
                    ? 0.042f * Abs(Sin(animTime * 9.6f))
                    : 0f;

                var frame = new ActorPoseFrame
                {
                    position = spot.position,
                    air = hopAir,
                    travel = Vector3.zero,
                    cameraYaw = firstSpawnFrame ? spot.spawnYaw : yawToPlayer,
                    cameraPitch = 0f,
                    night = night,
                    riding = false,
                    seated = 0f,
                    lean = 0f,
                    roomScale = 1f,
                    emote = memePose
                };

                spot.actor.SetGazeTarget(playerPosition + Vector3.up, glanceWeight);
                spot.actor.ApplyFrame(in frame, firstSpawnFrame ? 1f : Max(0.0001f, clampedDt));
            }

            if (nearestIndex < 0)
            {
                activeApproachSpotIndex = -1;
                activeGreetingLine = null;
                greetingCycleRemaining = 0f;

                if (celebrationHoldRemaining > 0f &&
                    celebrationSpotIndex >= 0 &&
                    celebrationSpotIndex < spots.Count)
                {
                    SpotRuntime recent = spots[celebrationSpotIndex];
                    return new SpotSpeechResult
                    {
                        spotId = recent.template.id,
                        spotEmoteId = recent.template.emoteId,
                        isNearby = false,
                        isExactMatch = celebrationWasExact,
                        npcLine = null,
                        syncPrompt = null,
                        syncedCelebration = celebrationLine
                    };
                }

                return SpotSpeechResult.None;
            }

            SpotRuntime activeSpot = spots[nearestIndex];
            if (activeApproachSpotIndex != nearestIndex)
            {
                activeApproachSpotIndex = nearestIndex;
                activeGreetingLine = NextGreeting(activeSpot);
                greetingCycleRemaining = config.spotGreetingCooldownSeconds;
            }
            else
            {
                greetingCycleRemaining -= clampedDt;
                if (greetingCycleRemaining <= 0f)
                {
                    activeGreetingLine = NextGreeting(activeSpot);
                    greetingCycleRemaining = config.spotGreetingCooldownSeconds;
                }
            }

            if (playerActiveEmoteId > 0)
            {
                bool exact = playerActiveEmoteId == activeSpot.template.emoteId;
                if (celebrationSpotIndex != nearestIndex ||
                    lastCelebratedPlayerEmoteId != playerActiveEmoteId ||
                    celebrationHoldRemaining <= 0f)
                {
                    celebrationSpotIndex = nearestIndex;
                    lastCelebratedPlayerEmoteId = playerActiveEmoteId;
                    celebrationWasExact = exact;
                    celebrationLine = exact
                        ? activeSpot.template.exactSyncCelebration
                        : activeSpot.template.anySyncCelebration;
                }
                celebrationHoldRemaining = CelebrationHoldDurationSeconds;
            }

            bool showCelebration = celebrationHoldRemaining > 0f && celebrationSpotIndex == nearestIndex;

            return new SpotSpeechResult
            {
                spotId = activeSpot.template.id,
                spotEmoteId = activeSpot.template.emoteId,
                isNearby = true,
                isExactMatch = showCelebration && celebrationWasExact,
                npcLine = activeGreetingLine,
                syncPrompt = activeSpot.template.syncPrompt,
                syncedCelebration = showCelebration ? celebrationLine : null
            };
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;

            for (int i = 0; i < spots.Count; i++)
            {
                spots[i].actor?.Dispose();
                spots[i].actor = null;
            }
            spots.Clear();

            if (spotsRoot != null)
            {
                spotsRoot.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(spotsRoot.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(spotsRoot.gameObject);
                }
            }
        }

        void ResolveCampusSpots(
            ActorCatalog catalog,
            IReadOnlyList<(string siteId, Vector3 doorPos)> campusSites,
            Func<Vector3, (bool ok, float y)> groundSampler)
        {
            var claimedSiteIndices = new HashSet<int>();
            float[] candidateRadii =
            {
                config.spotDoorOffsetMeters,
                config.spotDoorOffsetMeters + 0.45f,
                config.spotDoorOffsetMeters + 0.95f,
                config.spotDoorOffsetMeters + 1.55f,
                Max(config.spotMinDoorClearanceMeters + 0.10f, config.spotDoorOffsetMeters - 0.25f)
            };

            for (int t = 0; t < config.spots.Length && spots.Count < MaxCampusSpots; t++)
            {
                NaiwaSpotTemplate template = config.spots[t];
                if (!catalog.TryGetActor(template.actorId, out ActorDefinition actorDef))
                {
                    throw new InvalidOperationException(
                        $"Required actor '{template.actorId}' for spot '{template.id}' is missing from ActorCatalog.");
                }

                var candidateSites = CollectCandidateSiteIndices(template, campusSites, claimedSiteIndices);
                bool placed = false;

                for (int c = 0; c < candidateSites.Count; c++)
                {
                    int siteIndex = candidateSites[c];
                    var (siteId, doorPos) = campusSites[siteIndex];
                    if (TryFindWalkableOffset(
                            doorPos,
                            isDoorAnchor: true,
                            template.preferredAngleDeg,
                            candidateRadii,
                            campusSites,
                            groundSampler,
                            out Vector3 resolvedPos,
                            out float defaultYaw))
                    {
                        claimedSiteIndices.Add(siteIndex);
                        RegisterSpot(template, actorDef, catalog, siteId, resolvedPos, defaultYaw, spots.Count);
                        placed = true;
                        break;
                    }
                }

                if (!placed &&
                    TryFindWalkableOffset(
                        template.xiashaFallback,
                        isDoorAnchor: false,
                        template.preferredAngleDeg,
                        candidateRadii,
                        campusSites,
                        groundSampler,
                        out Vector3 fallbackPos,
                        out float fallbackYaw))
                {
                    RegisterSpot(
                        template,
                        actorDef,
                        catalog,
                        "XiashaFallback:" + template.id,
                        fallbackPos,
                        fallbackYaw,
                        spots.Count);
                    placed = true;
                }

                if (!placed)
                {
                    for (int s = 0; s < campusSites.Count; s++)
                    {
                        if (claimedSiteIndices.Contains(s))
                        {
                            continue;
                        }

                        var (siteId, doorPos) = campusSites[s];
                        if (TryFindWalkableOffset(
                                doorPos,
                                isDoorAnchor: true,
                                template.preferredAngleDeg,
                                candidateRadii,
                                campusSites,
                                groundSampler,
                                out Vector3 sparePos,
                                out float spareYaw))
                        {
                            claimedSiteIndices.Add(s);
                            RegisterSpot(template, actorDef, catalog, siteId, sparePos, spareYaw, spots.Count);
                            break;
                        }
                    }
                }
            }
        }

        static List<int> CollectCandidateSiteIndices(
            NaiwaSpotTemplate template,
            IReadOnlyList<(string siteId, Vector3 doorPos)> campusSites,
            HashSet<int> claimedSiteIndices)
        {
            var matches = new List<int>(8);
            if (campusSites.Count == 0)
            {
                return matches;
            }

            // First pass: exact case-insensitive siteId match in keyword priority order.
            for (int k = 0; k < template.siteKeywords.Length; k++)
            {
                string keyword = template.siteKeywords[k];
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    continue;
                }

                for (int s = 0; s < campusSites.Count; s++)
                {
                    if (claimedSiteIndices.Contains(s) || matches.Contains(s))
                    {
                        continue;
                    }

                    string siteId = campusSites[s].siteId;
                    if (!string.IsNullOrEmpty(siteId) &&
                        string.Equals(siteId, keyword, StringComparison.OrdinalIgnoreCase))
                    {
                        matches.Add(s);
                    }
                }
            }

            // Second pass: substring case-insensitive match in keyword priority order.
            for (int k = 0; k < template.siteKeywords.Length; k++)
            {
                string keyword = template.siteKeywords[k];
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    continue;
                }

                for (int s = 0; s < campusSites.Count; s++)
                {
                    if (claimedSiteIndices.Contains(s) || matches.Contains(s))
                    {
                        continue;
                    }

                    string siteId = campusSites[s].siteId;
                    if (!string.IsNullOrEmpty(siteId) &&
                        siteId.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matches.Add(s);
                    }
                }
            }

            return matches;
        }

        bool TryFindWalkableOffset(
            Vector3 anchor,
            bool isDoorAnchor,
            float preferredAngleDeg,
            float[] radii,
            IReadOnlyList<(string siteId, Vector3 doorPos)> campusSites,
            Func<Vector3, (bool ok, float y)> groundSampler,
            out Vector3 resolvedPosition,
            out float defaultYaw)
        {
            var (anchorHasGround, anchorGroundY) = groundSampler(anchor);
            float referenceY = anchorHasGround ? anchorGroundY : anchor.y;

            if (!isDoorAnchor && anchorHasGround &&
                IsClearOfDoorsAndSpots(anchor.x, anchor.z, campusSites))
            {
                resolvedPosition = new Vector3(anchor.x, anchorGroundY, anchor.z);
                defaultYaw = Repeat(preferredAngleDeg, 360f);
                return true;
            }

            for (int r = 0; r < radii.Length; r++)
            {
                float radius = radii[r];
                for (int a = 0; a < RadialSweepAnglesDeg.Length; a++)
                {
                    float angleRad = (preferredAngleDeg + RadialSweepAnglesDeg[a]) * Deg2Rad;
                    float candidateX = anchor.x + Sin(angleRad) * radius;
                    float candidateZ = anchor.z + Cos(angleRad) * radius;

                    if (!IsClearOfDoorsAndSpots(candidateX, candidateZ, campusSites))
                    {
                        continue;
                    }

                    var probe = new Vector3(candidateX, referenceY, candidateZ);
                    var (ok, sampledY) = groundSampler(probe);
                    if (!ok)
                    {
                        continue;
                    }

                    if (isDoorAnchor && (anchorHasGround || Abs(anchor.y) > 0.01f) &&
                        Abs(sampledY - referenceY) > MaxAnchorElevationDeltaMeters)
                    {
                        continue;
                    }

                    resolvedPosition = new Vector3(candidateX, sampledY, candidateZ);

                    // Orient local -Z (character front) outward along the walkway beside the door.
                    Vector3 outward = resolvedPosition - anchor;
                    defaultYaw = (outward.x * outward.x + outward.z * outward.z) > 0.001f
                        ? Repeat(Atan2(-outward.x, -outward.z) * Rad2Deg, 360f)
                        : 0f;
                    return true;
                }
            }

            resolvedPosition = default;
            defaultYaw = 0f;
            return false;
        }

        bool IsClearOfDoorsAndSpots(
            float x,
            float z,
            IReadOnlyList<(string siteId, Vector3 doorPos)> campusSites)
        {
            float minDoorSq = config.spotMinDoorClearanceMeters * config.spotMinDoorClearanceMeters;
            for (int i = 0; i < campusSites.Count; i++)
            {
                Vector3 door = campusSites[i].doorPos;
                float dx = x - door.x;
                float dz = z - door.z;
                if (dx * dx + dz * dz < minDoorSq)
                {
                    return false;
                }
            }

            float minSpotSq = config.spotMinSeparationMeters * config.spotMinSeparationMeters;
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 existing = spots[i].position;
                float dx = x - existing.x;
                float dz = z - existing.z;
                if (dx * dx + dz * dz < minSpotSq)
                {
                    return false;
                }
            }

            return true;
        }

        void RegisterSpot(
            NaiwaSpotTemplate template,
            ActorDefinition actorDef,
            ActorCatalog catalog,
            string matchedSiteId,
            Vector3 position,
            float defaultYaw,
            int index)
        {
            List<AccessoryDefinition> resolvedAccessories =
                catalog.ResolveEquippedAccessories(legacyGearMask: 0, accessoryIds: template.accessories);

            var runtime = new SpotRuntime
            {
                template = template,
                actorDefinition = actorDef.Clone(),
                accessories = resolvedAccessories,
                matchedSiteId = matchedSiteId,
                position = position,
                defaultYaw = defaultYaw,
                currentYaw = defaultYaw,
                spawnYaw = defaultYaw,
                phaseOffset = index * 1.37f
            };

            spots.Add(runtime);
            resolvedViews.Add(new ResolvedNaiwaSpot(
                template.id,
                matchedSiteId,
                template.npcTitle,
                template.emoteId,
                position,
                defaultYaw));
        }

        static string NextGreeting(SpotRuntime spot)
        {
            string[] lines = spot.template.greetings;
            string selected = lines[spot.greetingCursor % lines.Length];
            spot.greetingCursor++;
            return selected;
        }
    }
}
