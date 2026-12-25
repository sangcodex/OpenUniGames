// Module responsibility: Serializable configuration, furniture catalog definitions, persistent room layout schema,
// and localized UI string tables for the full-3D non-origami Club Studio room.
// Adjacent modules: Loaded from Resources/ClubStudioZh.json and consumed by ClubRoomBuilder, ClubStudioController, and ClubStudioGui.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OpenCampus.ClubStudio
{
    /// <summary>
    /// Localized Chinese UI strings for the 3D Club Studio loaded from <c>Resources/ClubStudioZh.json</c>
    /// so all C# source files remain 100% English.
    /// </summary>
    [Serializable]
    public sealed class ClubStudioUiLabels
    {
        public string hudBadgeLabel;
        public string headerTitle;
        public string headerSubtitle;
        public string themeNaiwaGalleryButton;
        public string themeCozyLoungeButton;
        public string themeEmptyButton;
        public string exitStudioButton;
        public string drawerToggleExpandButton;
        public string drawerToggleCollapseButton;
        public string drawerTitle;
        public string drawerPageUpButton;
        public string drawerPageDownButton;
        public string placedCountFormat;
        public string placeItemButton;
        public string builtinBadge;
        public string diyBadge;
        public string diyCategoryLabel;
        public string itemMetaFormat;
        public string selectedHeaderFormat;
        public string noSelectionHint;
        public string walkControlsHint;
        public string selectNextButton;
        public string nudgeLeftButton;
        public string nudgeRightButton;
        public string nudgeForwardButton;
        public string nudgeBackButton;
        public string rotateButton;
        public string scaleButton;
        public string removeButton;
        public string themeNameNaiwaGallery;
        public string themeNameCozyLounge;
        public string themeNameEmpty;
        public string toastEntered;
        public string toastThemeAppliedFormat;
        public string toastPlacedFormat;
        public string toastLimitReachedFormat;
        public string toastItemMissingFormat;
        public string toastLoadFailedFormat;
        public string toastSelectedFormat;
        public string toastNoItems;
        public string toastNudgedFormat;
        public string toastRotatedFormat;
        public string toastScaledFormat;
        public string toastRemovedFormat;
        public string toastCleared;
        public string toastSaveFailedFormat;

        public static ClubStudioUiLabels LoadFromResources(string resourcePath = ClubStudioConfig.DefaultResourcePath)
        {
            ClubStudioConfig config = ClubStudioConfig.LoadFromResources(resourcePath);
            return config.ui;
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(hudBadgeLabel) ||
                string.IsNullOrWhiteSpace(headerTitle) ||
                string.IsNullOrWhiteSpace(themeNaiwaGalleryButton) ||
                string.IsNullOrWhiteSpace(themeCozyLoungeButton) ||
                string.IsNullOrWhiteSpace(themeEmptyButton) ||
                string.IsNullOrWhiteSpace(exitStudioButton) ||
                string.IsNullOrWhiteSpace(drawerToggleExpandButton) ||
                string.IsNullOrWhiteSpace(drawerToggleCollapseButton) ||
                string.IsNullOrWhiteSpace(drawerTitle) ||
                string.IsNullOrWhiteSpace(placedCountFormat) ||
                string.IsNullOrWhiteSpace(placeItemButton) ||
                string.IsNullOrWhiteSpace(builtinBadge) ||
                string.IsNullOrWhiteSpace(diyBadge) ||
                string.IsNullOrWhiteSpace(diyCategoryLabel) ||
                string.IsNullOrWhiteSpace(itemMetaFormat) ||
                string.IsNullOrWhiteSpace(selectedHeaderFormat) ||
                string.IsNullOrWhiteSpace(noSelectionHint) ||
                string.IsNullOrWhiteSpace(walkControlsHint) ||
                string.IsNullOrWhiteSpace(selectNextButton) ||
                string.IsNullOrWhiteSpace(nudgeLeftButton) ||
                string.IsNullOrWhiteSpace(nudgeRightButton) ||
                string.IsNullOrWhiteSpace(nudgeForwardButton) ||
                string.IsNullOrWhiteSpace(nudgeBackButton) ||
                string.IsNullOrWhiteSpace(rotateButton) ||
                string.IsNullOrWhiteSpace(scaleButton) ||
                string.IsNullOrWhiteSpace(removeButton) ||
                string.IsNullOrWhiteSpace(themeNameNaiwaGallery) ||
                string.IsNullOrWhiteSpace(themeNameCozyLounge) ||
                string.IsNullOrWhiteSpace(themeNameEmpty) ||
                string.IsNullOrWhiteSpace(toastEntered) ||
                string.IsNullOrWhiteSpace(toastThemeAppliedFormat) ||
                string.IsNullOrWhiteSpace(toastPlacedFormat) ||
                string.IsNullOrWhiteSpace(toastLimitReachedFormat) ||
                string.IsNullOrWhiteSpace(toastItemMissingFormat) ||
                string.IsNullOrWhiteSpace(toastLoadFailedFormat) ||
                string.IsNullOrWhiteSpace(toastSelectedFormat) ||
                string.IsNullOrWhiteSpace(toastNoItems) ||
                string.IsNullOrWhiteSpace(toastNudgedFormat) ||
                string.IsNullOrWhiteSpace(toastRotatedFormat) ||
                string.IsNullOrWhiteSpace(toastScaledFormat) ||
                string.IsNullOrWhiteSpace(toastRemovedFormat) ||
                string.IsNullOrWhiteSpace(toastCleared) ||
                string.IsNullOrWhiteSpace(toastSaveFailedFormat))
            {
                throw new InvalidDataException("ClubStudioZh UI localization table is missing one or more required fields.");
            }
        }
    }

    /// <summary>
    /// Catalog definition for a placeable 3D furniture piece, vinyl statue, or user DIY prop inside the Club Studio.
    /// </summary>
    [Serializable]
    public sealed class ClubFurnitureCatalogEntry
    {
        public string id;
        public string displayName;
        public string category;
        public string resourceGlbPath;
        public float targetHeightMeters = 0.85f;
        public float defaultScale = 1f;
        public bool isDiy;
        public string diyGlbAbsolutePath;
        public float defaultYawDegrees;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidDataException("Club furniture catalog entry id must not be empty.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new InvalidDataException($"Club furniture catalog entry '{id}' is missing displayName.");
            }

            if (string.IsNullOrWhiteSpace(category))
            {
                throw new InvalidDataException($"Club furniture catalog entry '{id}' is missing category.");
            }

            if (!isDiy && string.IsNullOrWhiteSpace(resourceGlbPath))
            {
                throw new InvalidDataException($"Built-in club furniture catalog entry '{id}' is missing resourceGlbPath.");
            }

            if (!float.IsFinite(targetHeightMeters) || targetHeightMeters <= 0.05f || targetHeightMeters > 4.0f)
            {
                throw new InvalidDataException($"Club furniture catalog entry '{id}' has invalid targetHeightMeters ({targetHeightMeters}).");
            }

            if (!float.IsFinite(defaultScale) || defaultScale <= 0.05f || defaultScale > 4.0f)
            {
                throw new InvalidDataException($"Club furniture catalog entry '{id}' has invalid defaultScale ({defaultScale}).");
            }
        }

        public ClubFurnitureCatalogEntry Clone()
        {
            return new ClubFurnitureCatalogEntry
            {
                id = id,
                displayName = displayName,
                category = category,
                resourceGlbPath = resourceGlbPath,
                targetHeightMeters = targetHeightMeters,
                defaultScale = defaultScale,
                isDiy = isDiy,
                diyGlbAbsolutePath = diyGlbAbsolutePath,
                defaultYawDegrees = defaultYawDegrees
            };
        }
    }

    /// <summary>
    /// Serializable record for a single placed 3D furniture or collectible item persisted in <c>studio_layout.json</c>.
    /// </summary>
    [Serializable]
    public sealed class ClubPlacedItemRecord
    {
        public string instanceId;
        public string itemId;
        public string displayName;
        public bool isDiy;
        public string diyGlbAbsolutePath;
        public Vector3 localPosition;
        public float yawDegrees;
        public float scale = 1f;

        public ClubPlacedItemRecord Clone()
        {
            return new ClubPlacedItemRecord
            {
                instanceId = instanceId,
                itemId = itemId,
                displayName = displayName,
                isDiy = isDiy,
                diyGlbAbsolutePath = diyGlbAbsolutePath,
                localPosition = localPosition,
                yawDegrees = yawDegrees,
                scale = scale
            };
        }
    }

    /// <summary>
    /// On-disk JSON document storing the active Club Studio theme identifier and all placed 3D room items.
    /// </summary>
    [Serializable]
    public sealed class ClubLayoutFile
    {
        public int schemaVersion = 1;
        public string activeThemeId = ClubStudioConfig.ThemeNaiwaGallery;
        public List<ClubPlacedItemRecord> items = new List<ClubPlacedItemRecord>();
    }

    /// <summary>
    /// Boundary configuration, architectural room bounds, UI labels, and built-in 3D furniture catalog
    /// loaded and validated from <c>Resources/ClubStudioZh.json</c>.
    /// <example>
    /// <code>
    /// using OpenCampus.ClubStudio;
    ///
    /// ClubStudioConfig config = ClubStudioConfig.LoadFromResources();
    /// int builtinCount = config.catalog.Length;
    /// </code>
    /// </example>
    /// </summary>
    [Serializable]
    public sealed class ClubStudioConfig
    {
        public const string DefaultResourcePath = "ClubStudioZh";
        public const string ThemeNaiwaGallery = "naiwa_gallery";
        public const string ThemeCozyLounge = "cozy_lounge";
        public const string ThemeEmpty = "empty";
        public const string ThemeCustom = "custom";

        public int schemaVersion = 1;
        public Vector3 defaultRoomOrigin = new Vector3(0f, 320f, 0f);
        public Vector3 roomInnerSize = new Vector3(10.0f, 4.2f, 8.4f);
        public Vector2 walkBoundsX = new Vector2(-4.3f, 4.3f);
        public Vector2 walkBoundsZ = new Vector2(-3.6f, 3.6f);
        public Vector2 itemBoundsX = new Vector2(-4.45f, 4.45f);
        public Vector2 itemBoundsZ = new Vector2(-3.75f, 3.75f);
        public Vector3 entranceLocalPos = new Vector3(0f, 0f, -2.6f);
        public int maxPlacedItems = 24;
        public int maxDiyTriangles = 45000;
        public float placeAheadDistanceMeters = 1.25f;
        public float nudgeStepMeters = 0.25f;
        public float rotateStepDegrees = 45f;
        public string defaultThemeId = ThemeNaiwaGallery;
        public ClubStudioUiLabels ui;
        public ClubFurnitureCatalogEntry[] catalog;

        public static ClubStudioConfig LoadFromResources(string resourcePath = DefaultResourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                throw new ArgumentException("Club Studio resource path must not be empty.", nameof(resourcePath));
            }

            TextAsset asset = Resources.Load<TextAsset>(resourcePath.Trim());
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                throw new InvalidDataException($"Missing or empty Club Studio configuration resource '{resourcePath}'.");
            }

            return ParseAndValidate(asset.text);
        }

        public static ClubStudioConfig ParseAndValidate(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("Club Studio configuration JSON is empty.");
            }

            ClubStudioConfig parsed = JsonUtility.FromJson<ClubStudioConfig>(json);
            if (parsed == null)
            {
                throw new InvalidDataException("Failed to deserialize Club Studio configuration JSON.");
            }

            parsed.Validate();
            return parsed;
        }

        public void Validate()
        {
            if (schemaVersion != 1)
            {
                throw new InvalidDataException($"Unsupported Club Studio schemaVersion {schemaVersion}.");
            }

            if (!IsFiniteVector3(defaultRoomOrigin))
            {
                throw new InvalidDataException("Club Studio defaultRoomOrigin must be finite.");
            }

            if (!IsFiniteVector3(roomInnerSize) ||
                roomInnerSize.x < 4f || roomInnerSize.y < 2.4f || roomInnerSize.z < 4f)
            {
                throw new InvalidDataException("Club Studio roomInnerSize is out of valid architectural bounds.");
            }

            if (!IsValidRange(walkBoundsX) || !IsValidRange(walkBoundsZ))
            {
                throw new InvalidDataException("Club Studio walkBoundsX/walkBoundsZ must specify valid min < max intervals.");
            }

            if (!IsValidRange(itemBoundsX) || !IsValidRange(itemBoundsZ))
            {
                throw new InvalidDataException("Club Studio itemBoundsX/itemBoundsZ must specify valid min < max intervals.");
            }

            if (!IsFiniteVector3(entranceLocalPos))
            {
                throw new InvalidDataException("Club Studio entranceLocalPos must be finite.");
            }

            if (maxPlacedItems <= 0 || maxPlacedItems > 128)
            {
                throw new InvalidDataException($"Club Studio maxPlacedItems ({maxPlacedItems}) must be in [1, 128].");
            }

            if (maxDiyTriangles < 500)
            {
                throw new InvalidDataException("Club Studio maxDiyTriangles must be at least 500.");
            }

            if (!float.IsFinite(placeAheadDistanceMeters) || placeAheadDistanceMeters <= 0.1f ||
                !float.IsFinite(nudgeStepMeters) || nudgeStepMeters <= 0.01f ||
                !float.IsFinite(rotateStepDegrees) || Mathf.Abs(rotateStepDegrees) <= 0.1f)
            {
                throw new InvalidDataException("Club Studio placement step parameters must be positive finite values.");
            }

            if (string.IsNullOrWhiteSpace(defaultThemeId))
            {
                throw new InvalidDataException("Club Studio defaultThemeId must not be empty.");
            }

            if (ui == null)
            {
                throw new InvalidDataException("Club Studio UI localization table is missing.");
            }

            ui.Validate();

            if (catalog == null || catalog.Length == 0)
            {
                throw new InvalidDataException("Club Studio built-in furniture catalog must not be empty.");
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Length; i++)
            {
                ClubFurnitureCatalogEntry entry = catalog[i];
                if (entry == null)
                {
                    throw new InvalidDataException($"Club Studio catalog contains a null entry at index {i}.");
                }

                entry.Validate();
                if (!seenIds.Add(entry.id.Trim()))
                {
                    throw new InvalidDataException($"Duplicate Club Studio catalog item id '{entry.id}'.");
                }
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

    internal static class ClubUnityObject
    {
        internal static void DestroySafe(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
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
