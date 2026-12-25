// Module responsibility: Serializable UI configuration, university history pack data models,
// scene-to-university resolution, validation, and safe Unity object disposal for the 3D University History Hall.
// Adjacent modules: Loaded from Resources/HistoryHallZh.json and Resources/HistoryHall/<id>.json;
// consumed by HistoryHallBuilder, HistoryHallController, and HistoryHallGui.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OpenCampus.HistoryHall
{
    /// <summary>
    /// Deterministic UnityEngine.Object disposal helper safe for both EditMode tests and PlayMode runtime.
    /// </summary>
    internal static class HistoryHallUnityObject
    {
        public static void DestroySafe(UnityEngine.Object obj)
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
    }

    /// <summary>
    /// Architectural bounds, spatial origin, interaction radius, and localized UI strings for the
    /// full-3D University History Hall loaded from <c>Resources/HistoryHallZh.json</c>.
    /// </summary>
    [Serializable]
    public sealed class HistoryHallUiConfig
    {
        public const string DefaultResourcePath = "HistoryHallZh";

        public int schemaVersion = 1;
        public Vector3 defaultHallOrigin = new Vector3(0f, 380f, 0f);
        public Vector3 hallInnerSize = new Vector3(14.0f, 4.6f, 11.2f);
        public Vector2 walkBoundsX = new Vector2(-5.4f, 5.4f);
        public Vector2 walkBoundsZ = new Vector2(-4.4f, 4.0f);
        public Vector3 entranceLocalPos = new Vector3(0f, 0f, -3.55f);
        public float interactRadiusMeters = 2.45f;

        public string hudBadgeLabel;
        public string hallSubtitleFormat;
        public string exitButton;
        public string photoHintButton;
        public string timelineTitle;
        public string readPlaqueButton;
        public string closePlaqueButton;
        public string prevChapterButton;
        public string nextChapterButton;
        public string visitExhibitButton;
        public string mottoBadgePrefix;
        public string campusLineageTitle;
        public string proximityPromptFormat;
        public string walkControlsHint;
        public string inauguralHallNotice;
        public string toastEnteredFormat;
        public string toastChapterFocusFormat;
        public string chapterCounterFormat;
        public string sourceCreditNote;

        public static HistoryHallUiConfig LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("History Hall UI resource path must not be empty.", nameof(resourcePath));
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcePath.Trim());
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty History Hall UI configuration resource '{resourcePath}'.");
            }

            return ParseAndValidate(asset.text);
        }

        public static HistoryHallUiConfig ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("History Hall UI configuration JSON is empty.");
            }

            HistoryHallUiConfig parsed = JsonUtility.FromJson<HistoryHallUiConfig>(json);
            if (parsed == null)
            {
                throw new InvalidDataException("Failed to deserialize History Hall UI configuration JSON.");
            }

            parsed.Validate();
            return parsed;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported History Hall UI config schemaVersion {schemaVersion}.");
            }

            if (!IsFiniteVector3(defaultHallOrigin))
            {
                throw new InvalidDataException("History Hall defaultHallOrigin must be finite.");
            }

            if (!IsFiniteVector3(hallInnerSize) ||
                hallInnerSize.x < 8f || hallInnerSize.y < 3.2f || hallInnerSize.z < 8f)
            {
                throw new InvalidDataException("History Hall hallInnerSize is outside valid architectural bounds.");
            }

            if (!IsValidRange(walkBoundsX) || !IsValidRange(walkBoundsZ))
            {
                throw new InvalidDataException("History Hall walkBoundsX and walkBoundsZ must specify finite min < max intervals.");
            }

            if (!IsFiniteVector3(entranceLocalPos))
            {
                throw new InvalidDataException("History Hall entranceLocalPos must be finite.");
            }

            if (!float.IsFinite(interactRadiusMeters) || interactRadiusMeters < 0.5f || interactRadiusMeters > 8f)
            {
                throw new InvalidDataException($"History Hall interactRadiusMeters ({interactRadiusMeters}) must be in [0.5, 8.0].");
            }

            if (string.IsNullOrWhiteSpace(hudBadgeLabel) ||
                string.IsNullOrWhiteSpace(hallSubtitleFormat) ||
                string.IsNullOrWhiteSpace(exitButton) ||
                string.IsNullOrWhiteSpace(photoHintButton) ||
                string.IsNullOrWhiteSpace(timelineTitle) ||
                string.IsNullOrWhiteSpace(readPlaqueButton) ||
                string.IsNullOrWhiteSpace(closePlaqueButton) ||
                string.IsNullOrWhiteSpace(prevChapterButton) ||
                string.IsNullOrWhiteSpace(nextChapterButton) ||
                string.IsNullOrWhiteSpace(visitExhibitButton) ||
                string.IsNullOrWhiteSpace(mottoBadgePrefix) ||
                string.IsNullOrWhiteSpace(campusLineageTitle) ||
                string.IsNullOrWhiteSpace(proximityPromptFormat) ||
                string.IsNullOrWhiteSpace(walkControlsHint) ||
                string.IsNullOrWhiteSpace(inauguralHallNotice) ||
                string.IsNullOrWhiteSpace(toastEnteredFormat) ||
                string.IsNullOrWhiteSpace(toastChapterFocusFormat) ||
                string.IsNullOrWhiteSpace(chapterCounterFormat) ||
                string.IsNullOrWhiteSpace(sourceCreditNote))
            {
                throw new InvalidDataException("HistoryHallZh UI configuration is missing one or more required localized labels.");
            }
        }

        internal static string FormatSafe(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, format, args ?? Array.Empty<object>());
            }
            catch (FormatException ex)
            {
                Debug.LogWarning($"[HistoryHall] Invalid format string '{format}': {ex.Message}");
                return format;
            }
        }

        static bool IsFiniteVector3(Vector3 v)
        {
            return float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        }

        static bool IsValidRange(Vector2 minMax)
        {
            return float.IsFinite(minMax.x) && float.IsFinite(minMax.y) && minMax.y > minMax.x;
        }
    }

    /// <summary>
    /// Serializable record for a single chronological exhibition chapter displayed inside one of the
    /// eight illuminated vitrines along the West and East colonnades of the University History Hall.
    /// </summary>
    [Serializable]
    public sealed class HistoryChapterRecord
    {
        public int chapterNumber;
        public string id;
        public string period;
        public string title;
        public string locationTag;
        public string milestoneTag;
        public string summary;
        public string body;
        public string accentHex;
        public string side;
        public int slotIndex;

        public void Validate()
        {
            if (chapterNumber < 1 || chapterNumber > HistoryHallBuilder.MaxExhibits)
            {
                throw new InvalidDataException($"History chapter number {chapterNumber} must be in [1, {HistoryHallBuilder.MaxExhibits}].");
            }

            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidDataException($"History chapter #{chapterNumber} is missing id.");
            }

            if (string.IsNullOrWhiteSpace(period) ||
                string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(locationTag) ||
                string.IsNullOrWhiteSpace(milestoneTag) ||
                string.IsNullOrWhiteSpace(summary) ||
                string.IsNullOrWhiteSpace(body))
            {
                throw new InvalidDataException($"History chapter '{id}' is missing one or more required narrative fields.");
            }

            string cleanHex = (accentHex ?? string.Empty).Trim().TrimStart('#');
            if (cleanHex.Length != 6 || !ColorUtility.TryParseHtmlString("#" + cleanHex, out _))
            {
                throw new InvalidDataException($"History chapter '{id}' has invalid RGB accentHex '{accentHex}'.");
            }

            string normalizedSide = (side ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.Equals(normalizedSide, "west", StringComparison.Ordinal) &&
                !string.Equals(normalizedSide, "east", StringComparison.Ordinal))
            {
                throw new InvalidDataException($"History chapter '{id}' has invalid side '{side}'; expected 'west' or 'east'.");
            }

            if (slotIndex < 0 || slotIndex > 3)
            {
                throw new InvalidDataException($"History chapter '{id}' has invalid slotIndex {slotIndex}; expected 0..3.");
            }
        }
    }

    /// <summary>
    /// Serializable entry describing one historic or active campus in a university's lineage.
    /// </summary>
    [Serializable]
    public sealed class HistoryCampusLineage
    {
        public string id;
        public string name;
        public string years;
        public string addressTag;
        public string note;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(years) ||
                string.IsNullOrWhiteSpace(addressTag) ||
                string.IsNullOrWhiteSpace(note))
            {
                throw new InvalidDataException("History campus lineage entry is missing one or more required fields.");
            }
        }
    }

    /// <summary>
    /// Complete university history exhibition pack loaded from <c>Resources/HistoryHall/&lt;universityId&gt;.json</c>.
    /// Contains founding metadata, school motto, multi-campus lineage, and eight chronological chapters.
    /// </summary>
    [Serializable]
    public sealed class UniversityHistoryPack
    {
        public const string DefaultUniversityId = "zjsu";
        public const string ResourceFolderPrefix = "HistoryHall/";

        public int schemaVersion = 1;
        public string universityId;
        public string universityName;
        public string schoolName;
        public string englishName;
        public int foundingYear;
        public string motto;
        public string mottoInterpretation;
        public string heritageStats;
        public string overview;
        public HistoryCampusLineage[] campusLineage;
        public HistoryChapterRecord[] chapters;

        public static UniversityHistoryPack LoadForUniversity(string universityId = DefaultUniversityId)
        {
            string normalizedSlug = NormalizeUniversitySlug(universityId);
            TextAsset asset = Resources.Load<TextAsset>(ResourceFolderPrefix + normalizedSlug);

            if ((asset == null || string.IsNullOrWhiteSpace(asset.text)) &&
                !string.Equals(normalizedSlug, DefaultUniversityId, StringComparison.Ordinal))
            {
                asset = Resources.Load<TextAsset>(ResourceFolderPrefix + DefaultUniversityId);
            }

            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException(
                    $"Missing or empty University History pack resource for '{normalizedSlug}' (fallback '{DefaultUniversityId}' also unavailable).");
            }

            return ParseAndValidate(asset.text);
        }

        public static UniversityHistoryPack ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("University History pack JSON is empty.");
            }

            UniversityHistoryPack parsed = JsonUtility.FromJson<UniversityHistoryPack>(json);
            if (parsed == null)
            {
                throw new InvalidDataException("Failed to deserialize University History pack JSON.");
            }

            parsed.Validate();
            return parsed;
        }

        public static string ResolveUniversityIdForScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return DefaultUniversityId;
            }

            string normalized = sceneName.Trim().ToLowerInvariant();
            if (normalized.Contains("xiasha", StringComparison.Ordinal) ||
                normalized.Contains("jiaogong", StringComparison.Ordinal) ||
                normalized.Contains("tonglu", StringComparison.Ordinal) ||
                normalized.Contains("zjsu", StringComparison.Ordinal))
            {
                return DefaultUniversityId;
            }

            // Inaugural bundled exhibition hall is ZJSU until additional university packs are added.
            return DefaultUniversityId;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported University History pack schemaVersion {schemaVersion}.");
            }

            if (string.IsNullOrWhiteSpace(universityId) ||
                string.IsNullOrWhiteSpace(universityName) ||
                string.IsNullOrWhiteSpace(schoolName) ||
                string.IsNullOrWhiteSpace(englishName) ||
                string.IsNullOrWhiteSpace(motto) ||
                string.IsNullOrWhiteSpace(mottoInterpretation) ||
                string.IsNullOrWhiteSpace(heritageStats) ||
                string.IsNullOrWhiteSpace(overview))
            {
                throw new InvalidDataException("University History pack is missing one or more required header metadata fields.");
            }

            if (foundingYear < 1800 || foundingYear > 2100)
            {
                throw new InvalidDataException($"University History pack foundingYear ({foundingYear}) is out of valid historical bounds.");
            }

            if (campusLineage == null || campusLineage.Length == 0)
            {
                throw new InvalidDataException("University History pack campusLineage must contain at least one entry.");
            }

            var seenCampusIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < campusLineage.Length; i++)
            {
                HistoryCampusLineage lineage = campusLineage[i];
                if (lineage == null)
                {
                    throw new InvalidDataException($"University History pack campusLineage contains a null entry at index {i}.");
                }

                lineage.Validate();
                if (!seenCampusIds.Add(lineage.id.Trim()))
                {
                    throw new InvalidDataException($"Duplicate campusLineage id '{lineage.id}'.");
                }
            }

            if (chapters == null || chapters.Length == 0)
            {
                throw new InvalidDataException("University History pack chapters must not be empty.");
            }

            if (chapters.Length > HistoryHallBuilder.MaxExhibits)
            {
                throw new InvalidDataException($"University History pack contains {chapters.Length} chapters, exceeding maximum {HistoryHallBuilder.MaxExhibits}.");
            }

            var seenChapterIds = new HashSet<string>(StringComparer.Ordinal);
            var seenChapterNumbers = new HashSet<int>();
            var seenSlots = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < chapters.Length; i++)
            {
                HistoryChapterRecord chapter = chapters[i];
                if (chapter == null)
                {
                    throw new InvalidDataException($"University History pack chapters contains a null entry at index {i}.");
                }

                chapter.Validate();
                if (!seenChapterIds.Add(chapter.id.Trim()))
                {
                    throw new InvalidDataException($"Duplicate history chapter id '{chapter.id}'.");
                }

                if (!seenChapterNumbers.Add(chapter.chapterNumber))
                {
                    throw new InvalidDataException($"Duplicate history chapter number {chapter.chapterNumber}.");
                }

                string slotKey = chapter.side.Trim().ToLowerInvariant() + ":" + chapter.slotIndex;
                if (!seenSlots.Add(slotKey))
                {
                    throw new InvalidDataException($"Duplicate history vitrine colonnade slot '{slotKey}'.");
                }
            }
        }

        static string NormalizeUniversitySlug(string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId))
            {
                return DefaultUniversityId;
            }

            string trimmed = rawId.Trim().ToLowerInvariant();
            var chars = new List<char>(trimmed.Length);
            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-')
                {
                    chars.Add(ch);
                }
            }

            return chars.Count > 0 ? new string(chars.ToArray()) : DefaultUniversityId;
        }
    }
}
