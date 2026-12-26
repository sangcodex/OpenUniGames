// Module responsibility: Cross-module data contracts and narrow loader interface for 3D character embodiment.
// Adjacent modules: ActorCatalog owns manifest indexing and validation; EmbodiedActor owns runtime instantiation; external GLB loaders implement IGlbModelLoader.

using System;

namespace OpenCampus.Embodiment
{
    public enum LocomotionKind
    {
        BipedWaddle = 0,
        StylizedCat = 1,
        HumanoidPaper = 2,
        FloatingMascot = 3,
        HumanoidStylized = 4
    }

    public enum SocketSlot
    {
        HeadTop = 0,
        Face = 1,
        Neck = 2,
        Back = 3,
        HandL = 4,
        HandR = 5
    }

    public enum NaiwaExpressionMood
    {
        Neutral = 0,
        SideGlance = 1,
        BellyLaugh = 2,
        MartialFocus = 3,
        ShockPanic = 4,
        WinkTongue = 5,
        PuffedAngry = 6
    }

    /// <summary>
    /// Procedural bone offset and rotation blend target driven by social emotes.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var wave = EmoteBonePose.Identity;
    /// wave.emoteId = 1;
    /// wave.weight = 1f;
    /// wave.armREuler = new Vector3(-20f, 0f, -110f);
    /// wave.temporaryBlush = true;
    /// wave.expressionMood = NaiwaExpressionMood.SideGlance;
    /// Debug.Log(wave.bellyScale);
    /// </code>
    /// </example>
    [Serializable]
    public struct EmoteBonePose
    {
        public int emoteId;
        public float weight;
        public UnityEngine.Vector3 hipsOffset;
        public UnityEngine.Vector3 hipsEuler;
        public UnityEngine.Vector3 bellyScale;
        public UnityEngine.Vector3 chestEuler;
        public UnityEngine.Vector3 headEuler;
        public UnityEngine.Vector3 armLEuler;
        public UnityEngine.Vector3 armREuler;
        public UnityEngine.Vector3 legLEuler;
        public UnityEngine.Vector3 legREuler;
        public float rootYawOffset;
        public bool temporaryBlush;
        public NaiwaExpressionMood expressionMood;

        public static EmoteBonePose Identity => new EmoteBonePose
        {
            emoteId = 0,
            weight = 0f,
            bellyScale = UnityEngine.Vector3.one,
            expressionMood = NaiwaExpressionMood.Neutral
        };
    }

    /// <summary>
    /// Per-frame kinematic and environmental state applied to an <see cref="EmbodiedActor"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var frame = new ActorPoseFrame
    /// {
    ///     position = Vector3.zero,
    ///     travel = new Vector3(0f, 0f, -0.05f),
    ///     cameraYaw = 0f,
    ///     roomScale = 1f,
    ///     emote = EmoteBonePose.Identity
    /// };
    /// Debug.Log(frame.roomScale);
    /// </code>
    /// </example>
    public struct ActorPoseFrame
    {
        public UnityEngine.Vector3 position;
        public float air;
        public UnityEngine.Vector3 travel;
        public float cameraYaw;
        public float cameraPitch;
        public bool night;
        public bool riding;
        public float seated;
        public float lean;
        public float roomScale;
        public EmoteBonePose emote;
        // Optional world-space terrain query (point, ceiling, radius) and local player controls.
        public Func<UnityEngine.Vector3, float, float, float> support;
        public bool turnToCamera;
        public UnityEngine.Vector3? seat;
        public float seatYaw;
        public int photoPose;
    }

    /// <summary>
    /// Narrow asynchronous loader boundary for binary glTF 2.0 (.glb) character and accessory assets.
    /// Any loaded GameObject returned under parent faces local -Z with feet resting at local y = 0.
    /// </summary>
    public interface IGlbModelLoader
    {
        System.Threading.Tasks.Task<UnityEngine.GameObject> LoadGlbBytesAsync(
            byte[] glbBytes,
            UnityEngine.Transform parent,
            float targetHeightMeters,
            bool applyVinylMaterial);

        System.Threading.Tasks.Task<UnityEngine.GameObject> LoadGlbFileAsync(
            string absolutePath,
            UnityEngine.Transform parent,
            float targetHeightMeters,
            int maxTriangles,
            bool applyVinylMaterial,
            bool? expectAvatar = null);
    }

    /// <summary>
    /// Serializable manifest entry describing a built-in or user DIY playable character.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    ///
    /// var actor = new ActorDefinition
    /// {
    ///     id = "naiwa.classic",
    ///     legacyFigure = 5,
    ///     displayName = "Naiwa",
    ///     resourceGlbPath = "Models3D/naiwa_classic",
    ///     targetHeight = 0.92f,
    ///     locomotion = "BipedWaddle"
    /// };
    /// Debug.Log(actor.ParseLocomotion());
    /// </code>
    /// </example>
    [Serializable]
    public sealed class ActorDefinition
    {
        public string id;
        public int legacyFigure = -1;
        public string displayName;
        public string subtitle;
        public string resourceGlbPath;
        public string diyGlbAbsolutePath;
        public float targetHeight = 0.85f;
        public string locomotion = "BipedWaddle";
        public bool isLegacyPaperDoll;
        public string portraitResource;
        public string accentHex = "F6B93B";
        public bool isDiy;

        public LocomotionKind ParseLocomotion()
        {
            return TryParseLocomotion(locomotion, out var parsed)
                ? parsed
                : LocomotionKind.BipedWaddle;
        }

        public static bool TryParseLocomotion(string raw, out LocomotionKind parsed)
        {
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string trimmed = raw.Trim();
                string normalized = NormalizeLocomotionToken(trimmed);
                switch (normalized)
                {
                    case "bipedwaddle":
                        parsed = LocomotionKind.BipedWaddle;
                        return true;
                    case "stylizedcat":
                        parsed = LocomotionKind.StylizedCat;
                        return true;
                    case "humanoidpaper":
                        parsed = LocomotionKind.HumanoidPaper;
                        return true;
                    case "floatingmascot":
                        parsed = LocomotionKind.FloatingMascot;
                        return true;
                    case "humanoidstylized":
                    case "humanoid":
                    case "vrmhumanoid":
                        parsed = LocomotionKind.HumanoidStylized;
                        return true;
                }

                if (Enum.TryParse(trimmed, ignoreCase: true, out parsed) &&
                    Enum.IsDefined(typeof(LocomotionKind), parsed))
                {
                    return true;
                }
            }
            parsed = LocomotionKind.BipedWaddle;
            return false;
        }

        static string NormalizeLocomotionToken(string token)
        {
            char[] buffer = new char[token.Length];
            int len = 0;
            for (int i = 0; i < token.Length; i++)
            {
                char ch = token[i];
                if (ch == '_' || ch == '-' || char.IsWhiteSpace(ch))
                {
                    continue;
                }
                buffer[len++] = char.ToLowerInvariant(ch);
            }
            return new string(buffer, 0, len);
        }

        public ActorDefinition Clone()
        {
            return new ActorDefinition
            {
                id = id,
                legacyFigure = legacyFigure,
                displayName = displayName,
                subtitle = subtitle,
                resourceGlbPath = resourceGlbPath,
                diyGlbAbsolutePath = diyGlbAbsolutePath,
                targetHeight = targetHeight,
                locomotion = locomotion,
                isLegacyPaperDoll = isLegacyPaperDoll,
                portraitResource = portraitResource,
                accentHex = accentHex,
                isDiy = isDiy
            };
        }
    }

    /// <summary>
    /// Serializable manifest entry describing a built-in or user DIY wearable 3D socket accessory.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    ///
    /// var prop = new AccessoryDefinition
    /// {
    ///     id = "naiwa.mortarboard",
    ///     displayName = "Mortarboard",
    ///     slot = "HeadTop",
    ///     resourceGlbPath = "Models3D/prop_mortarboard",
    ///     scale = 0.42f
    /// };
    /// Debug.Log(prop.ParseSlot());
    /// </code>
    /// </example>
    [Serializable]
    public sealed class AccessoryDefinition
    {
        public string id;
        public int legacyGearBit;
        public string displayName;
        public string slot = "HeadTop";
        public string resourceGlbPath;
        public string diyGlbAbsolutePath;
        public string proceduralKind;
        public float scale = 1f;
        public UnityEngine.Vector3 localOffset;
        public UnityEngine.Vector3 localEuler;
        public bool isDiy;

        public SocketSlot ParseSlot()
        {
            return TryParseSlot(slot, out var parsed)
                ? parsed
                : SocketSlot.HeadTop;
        }

        public static bool TryParseSlot(string raw, out SocketSlot parsed)
        {
            if (!string.IsNullOrWhiteSpace(raw) && Enum.TryParse(raw.Trim(), ignoreCase: true, out parsed) &&
                Enum.IsDefined(typeof(SocketSlot), parsed))
            {
                return true;
            }
            parsed = SocketSlot.HeadTop;
            return false;
        }

        public AccessoryDefinition Clone()
        {
            return new AccessoryDefinition
            {
                id = id,
                legacyGearBit = legacyGearBit,
                displayName = displayName,
                slot = slot,
                resourceGlbPath = resourceGlbPath,
                diyGlbAbsolutePath = diyGlbAbsolutePath,
                proceduralKind = proceduralKind,
                scale = scale,
                localOffset = localOffset,
                localEuler = localEuler,
                isDiy = isDiy
            };
        }
    }

    /// <summary>
    /// Root JsonUtility wrapper for BuiltinActorsZh.json containing built-in actors and accessories.
    /// </summary>
    /// <example>
    /// <code>
    /// using OpenCampus.Embodiment;
    /// using UnityEngine;
    ///
    /// var asset = Resources.Load&lt;TextAsset&gt;("BuiltinActorsZh");
    /// var book = JsonUtility.FromJson&lt;BuiltinActorsBook&gt;(asset.text);
    /// Debug.Log(book.actors.Length);
    /// </code>
    /// </example>
    [Serializable]
    public sealed class BuiltinActorsBook
    {
        public ActorDefinition[] actors;
        public AccessoryDefinition[] accessories;
    }

    internal static class EmbodimentUnityObject
    {
        internal static void DestroySafe(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
