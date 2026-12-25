// Module responsibility: Profile-scoped runtime coordinator connecting ActorCatalog, DiyValidator, and DiyGlbLoader for community UI and 3D walkers.
// Adjacent modules: PlayerProfile consumes catalog mappings; ExploreMode and CampusVisit attach DiyPropPlacer and DiyWorkshopGui to this bridge.

using System;
using OpenCampus.DIY;
using OpenCampus.Embodiment;
using UnityEngine;

internal static class EmbodimentBridge
{
    static string activeProfileRoot;
    static DiyConfig diyConfig;
    static ActorCatalog catalog;
    static DiyValidator validator;
    static DiyGlbLoader glbLoader;
    static DiyScanResult latestScan;

    internal static DiyConfig Config
    {
        get
        {
            EnsureInitialized();
            return diyConfig;
        }
    }

    internal static ActorCatalog Catalog
    {
        get
        {
            EnsureInitialized();
            return catalog;
        }
    }

    internal static DiyValidator Validator
    {
        get
        {
            EnsureInitialized();
            return validator;
        }
    }

    internal static DiyGlbLoader GlbLoader
    {
        get
        {
            EnsureInitialized();
            return glbLoader;
        }
    }

    internal static DiyScanResult LatestScan
    {
        get
        {
            EnsureInitialized();
            return latestScan;
        }
    }

    internal static void EnsureInitialized()
    {
        string currentRoot = LocalRecords.Root;
        if (catalog != null && glbLoader != null && string.Equals(activeProfileRoot, currentRoot, StringComparison.Ordinal))
        {
            return;
        }

        glbLoader?.Dispose();
        activeProfileRoot = currentRoot;
        diyConfig = DiyConfig.LoadFromResources();
        catalog = new ActorCatalog();
        validator = new DiyValidator(diyConfig);
        glbLoader = new DiyGlbLoader(diyConfig);
        RefreshDiyCatalog();
    }

    internal static DiyScanResult RefreshDiyCatalog()
    {
        if (catalog == null || validator == null || glbLoader == null)
        {
            EnsureInitialized();
            return latestScan;
        }

        latestScan = validator.ScanAll();
        glbLoader.ApplyScanYawOffsets(latestScan);
        try
        {
            catalog.ReplaceDiyEntries(latestScan.Avatars, latestScan.Accessories);
        }
        catch (ArgumentException ex)
        {
            Debug.LogWarning("DIY catalog refresh skipped invalid merge: " + ex.Message);
        }
        return latestScan;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticState()
    {
        glbLoader?.Dispose();
        glbLoader = null;
        catalog = null;
        validator = null;
        diyConfig = null;
        latestScan = null;
        activeProfileRoot = null;
    }
}
