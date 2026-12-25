// Module responsibility: pure domain logic, configuration validation, view-model
// preparation, and animated EmoteBonePose synthesis for the 6 Naiwa meme emotes.
// Raw input reading and IMGUI rendering belong in MemeEmoteWheelGui; world NPC
// spot placement and proximity encounters belong in NaiwaCampusSpots.

using System;
using System.Collections.Generic;
using System.IO;
using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;

namespace OpenCampus.Naiwa
{
    /// <summary>
    /// Serializable definition of one Naiwa meme emote loaded from <c>NaiwaMemesZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class NaiwaMemeDefinition
    {
        public int id;
        public string code;
        public string badge;
        public string title;
        public string subtitle;
        public string toast;
    }

    /// <summary>
    /// Serializable template for one multi-campus Naiwa NPC encounter spot loaded from <c>NaiwaMemesZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class NaiwaSpotTemplate
    {
        public string id;
        public string actorId;
        public int emoteId;
        public string[] siteKeywords;
        public Vector3 xiashaFallback;
        public float preferredAngleDeg;
        public string[] accessories;
        public string npcTitle;
        public string[] greetings;
        public string syncPrompt;
        public string exactSyncCelebration;
        public string anySyncCelebration;
    }

    /// <summary>
    /// Validated localized text and tuning data for Naiwa meme emotes and campus spots.
    /// <example>
    /// <code>
    /// var asset = Resources.Load&lt;TextAsset&gt;("NaiwaMemesZh");
    /// var config = JsonUtility.FromJson&lt;NaiwaMemesConfig&gt;(asset.text);
    /// config.Validate();
    /// Debug.Log(config.memes.Length == MemeEmoteController.MemeCount);
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class NaiwaMemesConfig
    {
        public string hudBadge;
        public string hudBadgeTouch;
        public string hudActivePrefix;
        public string hudIdleCenter;
        public string wheelTitle;
        public string wheelSubtitle;
        public string closeLabel;
        public string cancelLabel;
        public string interruptHint;
        public string hotkeyPrefix;
        public string activeTag;
        public string expressionBarTitle;
        public string expressionHotkeyHint;
        public string expressionToastFormat;
        public string[] expressionLabels;
        public float blendInSpeed;
        public float blendOutSpeed;
        public float toastDurationSeconds;
        public float spotVisibleRange;
        public float spotGlanceRange;
        public float spotApproachRange;
        public float spotDoorOffsetMeters;
        public float spotMinDoorClearanceMeters;
        public float spotMinSeparationMeters;
        public float spotGreetingHoldSeconds;
        public float spotGreetingCooldownSeconds;
        public NaiwaMemeDefinition[] memes;
        public NaiwaSpotTemplate[] spots;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(hudBadge) ||
                string.IsNullOrWhiteSpace(hudBadgeTouch) ||
                string.IsNullOrWhiteSpace(hudActivePrefix) ||
                string.IsNullOrWhiteSpace(hudIdleCenter) ||
                string.IsNullOrWhiteSpace(wheelTitle) ||
                string.IsNullOrWhiteSpace(wheelSubtitle) ||
                string.IsNullOrWhiteSpace(closeLabel) ||
                string.IsNullOrWhiteSpace(cancelLabel) ||
                string.IsNullOrWhiteSpace(interruptHint) ||
                string.IsNullOrWhiteSpace(hotkeyPrefix) ||
                string.IsNullOrWhiteSpace(activeTag) ||
                string.IsNullOrWhiteSpace(expressionBarTitle) ||
                string.IsNullOrWhiteSpace(expressionHotkeyHint) ||
                string.IsNullOrWhiteSpace(expressionToastFormat))
            {
                throw new InvalidDataException("NaiwaMemesZh configuration is missing required UI labels.");
            }

            if (expressionLabels == null || expressionLabels.Length != MemeEmoteController.ExpressionMoodCount)
            {
                throw new InvalidDataException("NaiwaMemesZh must define exactly 7 expression mood labels.");
            }

            for (int i = 0; i < expressionLabels.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(expressionLabels[i]))
                {
                    throw new InvalidDataException($"Invalid Naiwa expression label at index {i}.");
                }
            }

            if (blendInSpeed <= 0f || blendOutSpeed <= 0f || toastDurationSeconds <= 0f)
            {
                throw new InvalidDataException("NaiwaMemesZh blend speeds and toast duration must be positive.");
            }

            if (spotApproachRange <= 0f ||
                spotGlanceRange < spotApproachRange ||
                spotVisibleRange <= spotGlanceRange ||
                spotMinDoorClearanceMeters <= 0f ||
                spotDoorOffsetMeters < spotMinDoorClearanceMeters ||
                spotMinSeparationMeters <= 0f ||
                spotGreetingHoldSeconds <= 0f ||
                spotGreetingCooldownSeconds < spotGreetingHoldSeconds)
            {
                throw new InvalidDataException("NaiwaMemesZh spot distance or timing parameters are invalid.");
            }

            if (memes == null || memes.Length != MemeEmoteController.MemeCount)
            {
                throw new InvalidDataException("NaiwaMemesZh must define exactly 6 meme emotes.");
            }

            for (int i = 0; i < memes.Length; i++)
            {
                var item = memes[i];
                int expectedId = i + 1;
                if (item == null ||
                    item.id != expectedId ||
                    string.IsNullOrWhiteSpace(item.code) ||
                    string.IsNullOrWhiteSpace(item.badge) ||
                    string.IsNullOrWhiteSpace(item.title) ||
                    string.IsNullOrWhiteSpace(item.subtitle) ||
                    string.IsNullOrWhiteSpace(item.toast))
                {
                    throw new InvalidDataException($"Invalid Naiwa meme definition at slot {expectedId}.");
                }
            }

            if (spots == null || spots.Length == 0 || spots.Length > 10)
            {
                throw new InvalidDataException("NaiwaMemesZh must define 1 to 10 campus spot templates.");
            }

            for (int i = 0; i < spots.Length; i++)
            {
                var spot = spots[i];
                if (spot == null ||
                    string.IsNullOrWhiteSpace(spot.id) ||
                    string.IsNullOrWhiteSpace(spot.actorId) ||
                    spot.emoteId < 1 ||
                    spot.emoteId > MemeEmoteController.MemeCount ||
                    spot.siteKeywords == null ||
                    spot.siteKeywords.Length == 0 ||
                    spot.greetings == null ||
                    spot.greetings.Length == 0 ||
                    string.IsNullOrWhiteSpace(spot.npcTitle) ||
                    string.IsNullOrWhiteSpace(spot.syncPrompt) ||
                    string.IsNullOrWhiteSpace(spot.exactSyncCelebration) ||
                    string.IsNullOrWhiteSpace(spot.anySyncCelebration))
                {
                    throw new InvalidDataException($"Invalid Naiwa spot template at index {i}.");
                }

                spot.accessories ??= Array.Empty<string>();
            }
        }
    }

    /// <summary>
    /// Pre-formatted, ready-to-render view model for a single slot on the meme emote wheel.
    /// </summary>
    public readonly struct MemeEmoteSlotView
    {
        public readonly int EmoteId;
        public readonly string Badge;
        public readonly string NumberKeyLabel;
        public readonly string QuickHotkeyLabel;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly string ActiveLabel;
        public readonly bool IsActive;

        public MemeEmoteSlotView(
            int emoteId,
            string badge,
            string numberKeyLabel,
            string quickHotkeyLabel,
            string title,
            string subtitle,
            string activeLabel,
            bool isActive)
        {
            EmoteId = emoteId;
            Badge = badge;
            NumberKeyLabel = numberKeyLabel;
            QuickHotkeyLabel = quickHotkeyLabel;
            Title = title;
            Subtitle = subtitle;
            ActiveLabel = activeLabel;
            IsActive = isActive;
        }
    }

    /// <summary>
    /// Pure domain state machine and procedural pose synthesizer for Naiwa's 6 meme emotes.
    /// Cancels local emotes automatically on walking or vehicle riding, supports remote forced
    /// emote playback, and exposes ready-to-render slot view models for <see cref="MemeEmoteWheelGui"/>.
    /// <example>
    /// <code>
    /// var controller = new MemeEmoteController();
    /// controller.Trigger(4);
    /// EmoteBonePose pose = controller.Step(isMoving: false, isRiding: false, dt: 0.016f);
    /// Debug.Log($"{controller.ActiveEmoteId}: weight={pose.weight:F2}");
    /// </code>
    /// </example>
    /// </summary>
    public sealed class MemeEmoteController
    {
        public const int MemeCount = 6;
        public const int ExpressionMoodCount = 7;
        public const int ClassicBellyId = 1;
        public const int BellyLaughId = 2;
        public const int MartialPalmFistId = 3;
        public const int HeadClutchShockId = 4;
        public const int YouthHeadTiltId = 5;
        public const int DapperSwordSealId = 6;
        public const int ReportSaluteId = HeadClutchShockId;
        public const int StudyCheekTiltId = YouthHeadTiltId;
        public const int GiantThumbPeaceId = DapperSwordSealId;
        public const string DefaultResourceName = "NaiwaMemesZh";

        static readonly NaiwaExpressionMood[] ExpressionCycleOrder =
        {
            NaiwaExpressionMood.Neutral,
            NaiwaExpressionMood.WinkTongue,
            NaiwaExpressionMood.PuffedAngry,
            NaiwaExpressionMood.BellyLaugh,
            NaiwaExpressionMood.ShockPanic,
            NaiwaExpressionMood.SideGlance,
            NaiwaExpressionMood.MartialFocus
        };

        readonly NaiwaMemesConfig config;
        readonly MemeEmoteSlotView[] slotViews;
        int displayedEmoteId;
        float elapsed;
        float blendWeight;
        float toastRemaining;
        string currentToast;
        string currentCenterSummary;
        string currentHudBadgeLabel;

        public MemeEmoteController(NaiwaMemesConfig config = null, string resourceName = DefaultResourceName)
        {
            if (config == null)
            {
                if (string.IsNullOrWhiteSpace(resourceName))
                {
                    throw new ArgumentException("Resource name must not be empty.", nameof(resourceName));
                }

                var asset = Resources.Load<TextAsset>(resourceName);
                if (!asset)
                {
                    throw new InvalidDataException($"Missing TextAsset resource '{resourceName}'.");
                }

                config = JsonUtility.FromJson<NaiwaMemesConfig>(asset.text);
                if (config == null)
                {
                    throw new InvalidDataException($"Failed to deserialize '{resourceName}'.");
                }
            }

            config.Validate();
            this.config = config;
            slotViews = new MemeEmoteSlotView[MemeCount];
            RefreshViewModels();
        }

        public NaiwaMemesConfig Config => config;
        public int ActiveEmoteId { get; private set; }
        public bool HasActiveEmote => ActiveEmoteId > 0;
        public NaiwaExpressionMood ManualExpressionMood { get; private set; } = NaiwaExpressionMood.Neutral;
        public NaiwaExpressionMood EffectiveExpressionMood { get; private set; } = NaiwaExpressionMood.Neutral;
        public IReadOnlyList<string> ExpressionLabels => config.expressionLabels;
        public static IReadOnlyList<NaiwaExpressionMood> ExpressionDisplayOrder => ExpressionCycleOrder;
        public string ExpressionBarTitle => config.expressionBarTitle;
        public string ExpressionHotkeyHint => config.expressionHotkeyHint;
        public string ActiveToast => toastRemaining > 0f ? currentToast : null;
        public IReadOnlyList<MemeEmoteSlotView> Slots => slotViews;
        public string HudBadgeText => currentHudBadgeLabel;
        public string HudBadgeTouchText => config.hudBadgeTouch;
        public string CenterSummaryText => currentCenterSummary;
        public string WheelTitle => config.wheelTitle;
        public string WheelSubtitle => config.wheelSubtitle;
        public string CloseButtonLabel => config.closeLabel;
        public string CancelButtonLabel => config.cancelLabel;
        public string InterruptHint => config.interruptHint;

        public string GetExpressionLabel(NaiwaExpressionMood mood)
        {
            int index = (int)mood;
            if (index < 0 || index >= config.expressionLabels.Length)
            {
                return config.expressionLabels[0];
            }

            return config.expressionLabels[index];
        }

        public void SetExpressionMood(NaiwaExpressionMood mood)
        {
            if (!Enum.IsDefined(typeof(NaiwaExpressionMood), mood))
            {
                throw new ArgumentOutOfRangeException(nameof(mood), mood, "Unsupported Naiwa expression mood.");
            }

            ManualExpressionMood = mood;
            if (mood != NaiwaExpressionMood.Neutral)
            {
                EffectiveExpressionMood = mood;
            }
            else if (ActiveEmoteId > 0)
            {
                EffectiveExpressionMood = EvaluateMemePose(ActiveEmoteId, elapsed, 1f).expressionMood;
            }
            else
            {
                EffectiveExpressionMood = NaiwaExpressionMood.Neutral;
            }

            currentToast = string.Format(config.expressionToastFormat, GetExpressionLabel(mood));
            toastRemaining = config.toastDurationSeconds;
        }

        public NaiwaExpressionMood CycleExpressionMood()
        {
            int currentIndex = 0;
            for (int i = 0; i < ExpressionCycleOrder.Length; i++)
            {
                if (ExpressionCycleOrder[i] == ManualExpressionMood)
                {
                    currentIndex = i;
                    break;
                }
            }

            NaiwaExpressionMood next = ExpressionCycleOrder[(currentIndex + 1) % ExpressionCycleOrder.Length];
            SetExpressionMood(next);
            return next;
        }

        public void Trigger(int emoteId)
        {
            if (emoteId == 0)
            {
                Cancel();
                return;
            }

            if (emoteId < 1 || emoteId > MemeCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(emoteId),
                    emoteId,
                    "Emote identifier must be between 1 and 6.");
            }

            ActiveEmoteId = emoteId;
            displayedEmoteId = emoteId;
            elapsed = 0f;
            var definition = config.memes[emoteId - 1];
            currentToast = definition.toast;
            toastRemaining = config.toastDurationSeconds;
            RefreshViewModels();
        }

        public void Cancel()
        {
            bool changed = ActiveEmoteId != 0;
            ActiveEmoteId = 0;
            toastRemaining = 0f;
            currentToast = null;
            if (changed)
            {
                RefreshViewModels();
            }
        }

        public EmoteBonePose Step(
            bool isMoving,
            bool isRiding,
            float dt,
            int forcedRemoteEmoteId = 0,
            NaiwaExpressionMood forcedRemoteMood = NaiwaExpressionMood.Neutral)
        {
            float clampedDt = Max(0f, dt);

            if (forcedRemoteEmoteId > 0 || forcedRemoteMood != NaiwaExpressionMood.Neutral)
            {
                EmoteBonePose remotePose = EmoteBonePose.Identity;
                if (forcedRemoteEmoteId > 0)
                {
                    if (forcedRemoteEmoteId <= MemeCount)
                    {
                        if (displayedEmoteId != forcedRemoteEmoteId)
                        {
                            displayedEmoteId = forcedRemoteEmoteId;
                            elapsed = 0f;
                        }

                        elapsed += clampedDt;
                        blendWeight = clampedDt > 0f
                            ? MoveTowards(blendWeight, 1f, config.blendInSpeed * clampedDt)
                            : 1f;
                        remotePose = EvaluateMemePose(displayedEmoteId, elapsed, SmoothStep(0f, 1f, blendWeight));
                    }
                }
                else
                {
                    blendWeight = MoveTowards(blendWeight, 0f, config.blendOutSpeed * clampedDt);
                    if (blendWeight > 0.001f && displayedEmoteId > 0)
                    {
                        elapsed += clampedDt;
                        remotePose = EvaluateMemePose(displayedEmoteId, elapsed, SmoothStep(0f, 1f, blendWeight));
                    }
                    else
                    {
                        blendWeight = 0f;
                        displayedEmoteId = 0;
                    }
                }

                if (forcedRemoteMood != NaiwaExpressionMood.Neutral)
                {
                    remotePose.expressionMood = forcedRemoteMood;
                }

                EffectiveExpressionMood = remotePose.expressionMood;
                return remotePose;
            }

            if ((isMoving || isRiding) && ActiveEmoteId != 0)
            {
                Cancel();
            }

            if (toastRemaining > 0f)
            {
                toastRemaining = Max(0f, toastRemaining - clampedDt);
                if (toastRemaining <= 0f)
                {
                    currentToast = null;
                }
            }

            EmoteBonePose pose;
            if (ActiveEmoteId > 0)
            {
                if (displayedEmoteId != ActiveEmoteId)
                {
                    displayedEmoteId = ActiveEmoteId;
                    elapsed = 0f;
                }

                elapsed += clampedDt;
                blendWeight = clampedDt > 0f
                    ? MoveTowards(blendWeight, 1f, config.blendInSpeed * clampedDt)
                    : 1f;
                pose = EvaluateMemePose(displayedEmoteId, elapsed, SmoothStep(0f, 1f, blendWeight));
            }
            else
            {
                blendWeight = MoveTowards(blendWeight, 0f, config.blendOutSpeed * clampedDt);
                if (blendWeight <= 0.001f || displayedEmoteId == 0)
                {
                    blendWeight = 0f;
                    displayedEmoteId = 0;
                    pose = EmoteBonePose.Identity;
                }
                else
                {
                    elapsed += clampedDt;
                    pose = EvaluateMemePose(displayedEmoteId, elapsed, SmoothStep(0f, 1f, blendWeight));
                }
            }

            if (ManualExpressionMood != NaiwaExpressionMood.Neutral)
            {
                pose.expressionMood = ManualExpressionMood;
            }
            else if (pose.emoteId > 0 && pose.weight <= 0.15f)
            {
                pose.expressionMood = NaiwaExpressionMood.Neutral;
            }

            EffectiveExpressionMood = pose.expressionMood;
            return pose;
        }

        public static EmoteBonePose EvaluateMemePose(int emoteId, float timeSeconds, float weight = 1f)
        {
            float w = Clamp01(weight);
            if (w <= 0.0001f || emoteId < 1 || emoteId > MemeCount)
            {
                return EmoteBonePose.Identity;
            }

            EmoteBonePose raw = emoteId switch
            {
                ClassicBellyId => PoseClassicBelly(timeSeconds),
                BellyLaughId => PoseBellyLaugh(timeSeconds),
                MartialPalmFistId => PoseMartialPalmFist(timeSeconds),
                HeadClutchShockId => PoseHeadClutchShock(timeSeconds),
                YouthHeadTiltId => PoseYouthHeadTilt(timeSeconds),
                DapperSwordSealId => PoseDapperSwordSeal(timeSeconds),
                _ => EmoteBonePose.Identity
            };

            // CreatureLocomotion3D blends base stance toward these target bone poses by pose.weight,
            // so target offsets/rotations stay at full amplitude to avoid quadratic double-attenuation.
            raw.emoteId = emoteId;
            raw.weight = w;
            raw.temporaryBlush = raw.temporaryBlush && w >= 0.35f;
            return raw;
        }

        // Meme 1: three-quarter turn, staggered round feet, calm side-eye glance, hands resting on round belly.
        static EmoteBonePose PoseClassicBelly(float t)
        {
            float breath = Sin(t * 2.2f);
            float pat = Sin(t * 2.6f);
            float slowSway = Sin(t * 1.35f);

            return new EmoteBonePose
            {
                emoteId = ClassicBellyId,
                weight = 1f,
                hipsOffset = new Vector3(0f, 0.008f * breath, 0f),
                hipsEuler = new Vector3(3.5f, 0f, 1.8f * slowSway),
                bellyScale = new Vector3(1.045f + 0.025f * breath, 1.015f - 0.015f * breath, 1.06f + 0.03f * breath),
                chestEuler = new Vector3(-2f, -10f, 0f),
                headEuler = new Vector3(-2.5f, -26f + 4f * Sin(t * 1.1f), -4f),
                armLEuler = new Vector3(39f + 4.5f * pat, -18f, -25f),
                armREuler = new Vector3(39f + 4.5f * Sin(t * 2.6f + 0.7f), 18f, 25f),
                legLEuler = new Vector3(10f, 6f, 4f),
                legREuler = new Vector3(-9f, -8f, -4f),
                rootYawOffset = 34f + 2.4f * slowSway,
                temporaryBlush = false,
                expressionMood = NaiwaExpressionMood.SideGlance
            };
        }

        // Meme 2: head thrown far back, rhythmic belly bounce, hands cupping belly, vigorous laughing shake.
        static EmoteBonePose PoseBellyLaugh(float t)
        {
            float laugh = Sin(t * 13.6f);
            float bounce = Abs(laugh);
            float rock = Sin(t * 5.3f);
            float headShake = Sin(t * 9.4f);

            return new EmoteBonePose
            {
                emoteId = BellyLaughId,
                weight = 1f,
                hipsOffset = new Vector3(0.016f * rock, 0.024f * bounce, 0.012f * laugh),
                hipsEuler = new Vector3(12f + 5f * laugh, 6f * rock, 7f * rock),
                bellyScale = new Vector3(1.10f + 0.085f * bounce, 0.95f + 0.06f * laugh, 1.14f + 0.105f * bounce),
                chestEuler = new Vector3(19f + 7.5f * bounce, 5f * rock, 8f * rock),
                headEuler = new Vector3(35f + 9.5f * laugh, 11f * headShake, 8f * rock),
                armLEuler = new Vector3(53f + 7.5f * laugh, -22f, -30f),
                armREuler = new Vector3(53f - 7.5f * laugh, 22f, 30f),
                legLEuler = new Vector3(-12f - 8f * bounce, 8f, 9f),
                legREuler = new Vector3(-12f - 8f * Abs(Cos(t * 13.6f)), -8f, -9f),
                rootYawOffset = 5.5f * rock,
                temporaryBlush = false,
                expressionMood = NaiwaExpressionMood.BellyLaugh
            };
        }

        // Meme 3: crisp wide horse-stance squat, lower fist tucked against abdomen, upper palm thrust diagonally up.
        static EmoteBonePose PoseMartialPalmFist(float t)
        {
            float focus = Sin(t * 2.8f);

            return new EmoteBonePose
            {
                emoteId = MartialPalmFistId,
                weight = 1f,
                hipsOffset = new Vector3(0f, -0.108f + 0.007f * focus, 0f),
                hipsEuler = new Vector3(-4f, -16f, 0f),
                bellyScale = new Vector3(1.06f, 0.95f, 1.05f + 0.02f * focus),
                chestEuler = new Vector3(-6f, -18f + 2f * focus, 4f),
                headEuler = new Vector3(11f + 2f * focus, 22f, -5f),
                armLEuler = new Vector3(44f, -25f, -32f),
                armREuler = new Vector3(125f + 3f * focus, -14f, -26f),
                legLEuler = new Vector3(27f, 14f, 28f),
                legREuler = new Vector3(27f, -14f, -28f),
                rootYawOffset = -14f,
                temporaryBlush = false,
                expressionMood = NaiwaExpressionMood.MartialFocus
            };
        }

        // Meme 4: head-clutching shock in disbelief, arms swept upward without pinching the round belly, rapid micro-tremor.
        static EmoteBonePose PoseHeadClutchShock(float t)
        {
            float tremor = Sin(t * 28f);
            float fastJitter = Cos(t * 35f);
            float gasp = Sin(t * 4.2f);

            return new EmoteBonePose
            {
                emoteId = HeadClutchShockId,
                weight = 1f,
                hipsOffset = new Vector3(0.005f * tremor, -0.012f + 0.006f * Abs(gasp), 0.016f),
                hipsEuler = new Vector3(5.0f + 1.0f * gasp, 1.6f * tremor, 1.2f * fastJitter),
                bellyScale = new Vector3(1.02f + 0.015f * gasp, 1.02f - 0.01f * gasp, 1.025f + 0.015f * gasp),
                chestEuler = new Vector3(7.5f + 1.4f * gasp, 2.0f * tremor, 1.8f * fastJitter),
                headEuler = new Vector3(11f + 2.0f * fastJitter, 3.8f * tremor, 2.4f * fastJitter),
                armLEuler = new Vector3(118f + 2.5f * fastJitter, -12f, -48f + 1.8f * tremor),
                armREuler = new Vector3(118f - 2.5f * fastJitter, 12f, 48f + 1.8f * tremor),
                legLEuler = new Vector3(-6f, 8f, 6f),
                legREuler = new Vector3(-6f, -8f, -6f),
                rootYawOffset = 1.5f * tremor,
                temporaryBlush = false,
                expressionMood = NaiwaExpressionMood.ShockPanic
            };
        }

        // Meme 5: Youth Naiwa charming 22-degree head tilt pitched slightly upward, gentle curious sway, short arms slightly flared out.
        static EmoteBonePose PoseYouthHeadTilt(float t)
        {
            float sway = Sin(t * 1.85f);
            float breath = Sin(t * 2.4f);

            return new EmoteBonePose
            {
                emoteId = YouthHeadTiltId,
                weight = 1f,
                hipsOffset = new Vector3(0.010f * sway, 0.006f * Abs(sway), 0f),
                hipsEuler = new Vector3(2.5f, 3.5f * sway, -3f * sway),
                bellyScale = new Vector3(1.03f + 0.015f * breath, 1.01f - 0.01f * breath, 1.04f + 0.015f * breath),
                chestEuler = new Vector3(4.5f, 4f * sway, -5.5f - 2f * sway),
                headEuler = new Vector3(11.5f + 2f * breath, -6f + 4f * sway, -22f - 2.5f * sway),
                armLEuler = new Vector3(14f + 2.5f * sway, -8f, 19f + 2.5f * Abs(sway)),
                armREuler = new Vector3(14f - 2.5f * sway, 8f, -19f - 2.5f * Abs(sway)),
                legLEuler = new Vector3(4f, 5f, 3f),
                legREuler = new Vector3(-4f, -5f, -3f),
                rootYawOffset = 6f + 2.5f * sway,
                temporaryBlush = true,
                expressionMood = NaiwaExpressionMood.WinkTongue
            };
        }

        // Meme 6: Dapper Naiwa two-finger sword seal, left arm raised vertically before chest, right arm folded across upper belly, calm nod.
        static EmoteBonePose PoseDapperSwordSeal(float t)
        {
            float breath = Sin(t * 1.9f);
            float nod = Sin(t * 1.9f - 0.4f);

            return new EmoteBonePose
            {
                emoteId = DapperSwordSealId,
                weight = 1f,
                hipsOffset = new Vector3(0f, 0.006f * breath, 0f),
                hipsEuler = new Vector3(1.5f, -4f, 0f),
                bellyScale = new Vector3(1.03f + 0.02f * breath, 1.01f - 0.01f * breath, 1.04f + 0.02f * breath),
                chestEuler = new Vector3(-2.5f + 1.2f * breath, -5f, 1.5f),
                headEuler = new Vector3(-3.5f + 3.2f * nod, 4f, 1.2f * breath),
                armLEuler = new Vector3(138f + 2f * breath, -18f, -36f),
                armREuler = new Vector3(58f + 1.5f * breath, 22f, 48f),
                legLEuler = new Vector3(3f, 6f, 5f),
                legREuler = new Vector3(-3f, -6f, -5f),
                rootYawOffset = 6f,
                temporaryBlush = false,
                expressionMood = NaiwaExpressionMood.MartialFocus
            };
        }

        void RefreshViewModels()
        {
            for (int i = 0; i < MemeCount; i++)
            {
                var def = config.memes[i];
                string digit = def.id.ToString();
                bool active = ActiveEmoteId == def.id;
                slotViews[i] = new MemeEmoteSlotView(
                    def.id,
                    def.badge,
                    digit,
                    config.hotkeyPrefix + digit,
                    def.title,
                    def.subtitle,
                    active ? config.activeTag : string.Empty,
                    active);
            }

            if (ActiveEmoteId > 0)
            {
                string activeTitle = config.memes[ActiveEmoteId - 1].title;
                currentCenterSummary = config.hudActivePrefix + activeTitle;
                currentHudBadgeLabel = config.hudBadge;
            }
            else
            {
                currentCenterSummary = config.hudIdleCenter;
                currentHudBadgeLabel = config.hudBadge;
            }
        }
    }
}
