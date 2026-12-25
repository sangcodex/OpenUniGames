using System;
using UnityEngine;

// Optional per-campus micro-ecosystem sidecar loaded from Resources/<Scene>Life.json.
// Missing files fall back to Empty(scene) so existing and future campuses work with zero edits.
[Serializable]
internal sealed class CampusLifeSheet
{
    [Serializable]
    internal sealed class MascotEntry
    {
        public string id, name, status, temperament;
        public string baseStock, coatPattern;
        public int secondaryStock, pawMask, bibStyle, pawPadInk;
        public int eyeLeft, eyeRight, eyeShape, noseInk, beautyMark;
        public string earSwitch, tailStyle, keepsake;
        public string hauntDay, hauntDusk, hauntNight, hauntRain;
        public string bio, creditedTo;
    }

    [Serializable]
    internal sealed class MorningSlipData
    {
        public string clueSiteId;
        public string clueTitle;
        public string clueHint;
        public string targetSiteId;
        public string storyTitle;
        public string storyBody;
    }

    [Serializable]
    internal sealed class DuskSlipData
    {
        public string secretSiteId;
        public string catName;
        public string storyTitle;
        public string storyBody;
    }

    [Serializable]
    internal sealed class PopUpBookmarkData
    {
        public string title;
        public string motif;
        public string dedication;
        public string accentHex;
    }

    [Serializable]
    internal sealed class ThreeSlipsData
    {
        public bool enabled;
        public MorningSlipData morning;
        public DuskSlipData dusk;
        public PopUpBookmarkData bookmark;
    }

    [Serializable]
    internal sealed class HeritageEchoData
    {
        public string partnerScene;
        public string partnerSchool;
        public string title;
        public string body;
        public string unlockHint;
    }

    public int schema = 1;
    public string campus;
    public string schoolId;
    public int edition = 1;
    public MascotEntry[] mascots;
    public ThreeSlipsData threeSlips;
    public HeritageEchoData heritage;

    internal bool HasThreeSlips =>
        threeSlips != null && threeSlips.enabled &&
        threeSlips.morning != null && threeSlips.dusk != null &&
        !string.IsNullOrWhiteSpace(threeSlips.morning.clueSiteId) &&
        !string.IsNullOrWhiteSpace(threeSlips.morning.targetSiteId) &&
        !string.IsNullOrWhiteSpace(threeSlips.dusk.secretSiteId);

    internal bool HasHeritage =>
        heritage != null &&
        !string.IsNullOrWhiteSpace(heritage.title) &&
        !string.IsNullOrWhiteSpace(heritage.body);

    internal static CampusLifeSheet Empty(string scene) => new()
    {
        schema = 1,
        campus = scene ?? "",
        schoolId = SchoolIdForScene(scene),
        edition = 1,
        mascots = Array.Empty<MascotEntry>(),
        threeSlips = new ThreeSlipsData
        {
            enabled = false,
            morning = new MorningSlipData(),
            dusk = new DuskSlipData(),
            bookmark = new PopUpBookmarkData()
        },
        heritage = new HeritageEchoData()
    };

    internal static CampusLifeSheet ReadOrDefault(string scene)
    {
        if (string.IsNullOrEmpty(scene)) return Empty("");
        var asset = Resources.Load<TextAsset>(scene + "Life");
        if (!asset || string.IsNullOrWhiteSpace(asset.text)) return Empty(scene);
        try
        {
            var data = JsonUtility.FromJson<CampusLifeSheet>(asset.text);
            if (data == null || data.schema != 1)
            {
                Debug.LogWarning("Ignoring invalid campus life schema for " + scene);
                return Empty(scene);
            }
            if (!string.IsNullOrEmpty(data.campus) && data.campus != scene)
            {
                Debug.LogWarning($"Campus life mismatch: expected {scene}, found {data.campus}");
                return Empty(scene);
            }
            data.campus = scene;
            if (string.IsNullOrEmpty(data.schoolId)) data.schoolId = SchoolIdForScene(scene);
            if (data.edition <= 0) data.edition = 1;
            data.mascots ??= Array.Empty<MascotEntry>();
            NormalizeNarrative(data);
            return data;
        }
        catch (Exception e) when (e is ArgumentException or FormatException)
        {
            Debug.LogWarning("Cannot parse campus life sheet for " + scene + ": " + e.Message);
            return Empty(scene);
        }
    }

    internal CatVisualCore BuildVisual(MascotEntry entry)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        byte baseStock = CatStockPalette.ParseStockName(entry.baseStock);
        CatCoatPattern pattern = CatStockPalette.ParsePatternName(entry.coatPattern);
        byte secondary = pattern == CatCoatPattern.Solid
            ? (byte)0
            : (byte)Mathf.Clamp(entry.secondaryStock, 0, 7);
        byte pawMask = (byte)(entry.pawMask & 0x0F);
        byte bibStyle = (byte)Mathf.Clamp(entry.bibStyle, 0, 3);
        byte pawPad = (byte)(entry.pawPadInk != 0 ? 1 : 0);
        byte eyeL = (byte)Mathf.Clamp(entry.eyeLeft, 0, 3);
        byte eyeR = (byte)Mathf.Clamp(entry.eyeRight, 0, 3);
        byte eyeShape = (byte)Mathf.Clamp(entry.eyeShape, 0, 3);
        byte nose = (byte)(entry.noseInk != 0 ? 1 : 0);
        byte mark = (byte)Mathf.Clamp(entry.beautyMark, 0, 3);
        CatEarSwitch ear = CatStockPalette.ParseEarName(entry.earSwitch);
        CatTailStyle tail = CatStockPalette.ParseTailName(entry.tailStyle);
        byte keepsake = CatStockPalette.ParseKeepsakeName(entry.keepsake);

        return new CatVisualCore(
            baseStock, pattern, secondary, pawMask, bibStyle, pawPad,
            eyeL, eyeR, eyeShape, nose, mark, ear, tail, keepsake);
    }

    internal string BuildCanonicalCode(MascotEntry entry, CampusSheet sheet)
    {
        if (entry == null) throw new ArgumentNullException(nameof(entry));
        string sceneName = !string.IsNullOrEmpty(campus) ? campus : (sheet != null ? sheet.name : "Xiasha");
        ushort campusId = CatCodec.CampusIdForScene(sceneName);
        CatVisualCore visual = BuildVisual(entry);
        CatTemperament temperament = CatStockPalette.ParseTemperamentName(entry.temperament);
        CatMascotStatus status = CatStockPalette.ParseStatusName(entry.status);
        byte dayIdx = ResolveSiteIndex(entry.hauntDay, sheet);
        byte duskIdx = ResolveSiteIndex(entry.hauntDusk, sheet);
        byte nightIdx = ResolveSiteIndex(entry.hauntNight, sheet);
        byte rainIdx = ResolveSiteIndex(entry.hauntRain, sheet);
        PickAllowedNickname(entry.id ?? entry.name ?? sceneName, out byte prefixId, out byte stemId);
        byte palette = (byte)(campusId & 0x07);
        byte motif = (byte)((campusId >> 1) & 0x07);

        CatFrame frame = CatFrame.Create(
            campusId, palette, motif, visual, temperament, status,
            dayIdx, duskIdx, nightIdx, rainIdx, prefixId, stemId);
        return CatCodec.Encode(in frame);
    }

    internal static void PickAllowedNickname(string seedText, out byte prefixId, out byte stemId)
    {
        uint hash = 2166136261u;
        if (!string.IsNullOrEmpty(seedText))
        {
            for (int i = 0; i < seedText.Length; i++)
            {
                hash ^= seedText[i];
                hash *= 16777619u;
            }
        }
        byte p = (byte)((hash & 0x7Fu) == 0 ? 1u : (hash & 0x7Fu));
        byte s = (byte)((hash >> 7) & 0x7Fu);
        for (int attempt = 0; attempt < 16384; attempt++)
        {
            byte cp = (byte)((p + attempt / 128) & 0x7F);
            byte cs = (byte)((s + attempt) & 0x7F);
            if (CatNicknameTable.IsAllowed(cp, cs))
            {
                prefixId = cp;
                stemId = cs;
                return;
            }
        }
        prefixId = 0;
        stemId = 0;
    }

    internal static bool TryResolveSite(string siteId, CampusSheet sheet, out Vector3 position, out float yaw)
    {
        position = Vector3.zero;
        yaw = 0f;
        if (string.IsNullOrEmpty(siteId)) return false;

        if (sheet != null)
        {
            for (int i = 0; i < sheet.sites.Length; i++)
            {
                var site = sheet.sites[i];
                if (site == null || site.id != siteId) continue;
                position = site.Door;
                yaw = site.angle;
                return true;
            }
            return false;
        }

        var atlas = CampusAtlas.Current;
        for (int i = 0; i < atlas.site.Length; i++)
        {
            var s = atlas.site[i];
            if (s == null || s.id != siteId) continue;
            position = s.entry.sqrMagnitude > 1e-4f ? s.origin + s.entry : s.Waypoint;
            yaw = s.yaw;
            return true;
        }
        for (int i = 0; i < atlas.places.Length; i++)
        {
            var p = atlas.places[i];
            if (p == null || p.id != siteId) continue;
            position = p.Front;
            yaw = p.angle;
            return true;
        }
        return false;
    }

    internal static bool TryResolveSiteByIndex(byte siteIndex, CampusSheet sheet, out Vector3 position, out float yaw)
    {
        position = Vector3.zero;
        yaw = 0f;
        if (siteIndex == 255) return false;

        if (sheet != null)
        {
            if (siteIndex >= sheet.sites.Length) return false;
            var site = sheet.sites[siteIndex];
            position = site.Door;
            yaw = site.angle;
            return true;
        }

        var atlas = CampusAtlas.Current;
        if (siteIndex < atlas.site.Length)
        {
            var s = atlas.site[siteIndex];
            position = s.entry.sqrMagnitude > 1e-4f ? s.origin + s.entry : s.Waypoint;
            yaw = s.yaw;
            return true;
        }
        int placeIdx = siteIndex - atlas.site.Length;
        if (placeIdx >= 0 && placeIdx < atlas.places.Length)
        {
            var p = atlas.places[placeIdx];
            position = p.Front;
            yaw = p.angle;
            return true;
        }
        return false;
    }

    internal static byte ResolveSiteIndex(string siteId, CampusSheet sheet)
    {
        if (string.IsNullOrEmpty(siteId)) return 255;
        if (sheet != null)
        {
            for (int i = 0; i < sheet.sites.Length && i < 255; i++)
                if (sheet.sites[i] != null && sheet.sites[i].id == siteId) return (byte)i;
            return 255;
        }

        var atlas = CampusAtlas.Current;
        for (int i = 0; i < atlas.site.Length && i < 255; i++)
            if (atlas.site[i] != null && atlas.site[i].id == siteId) return (byte)i;
        for (int i = 0; i < atlas.places.Length && atlas.site.Length + i < 255; i++)
            if (atlas.places[i] != null && atlas.places[i].id == siteId) return (byte)(atlas.site.Length + i);
        return 255;
    }

    internal static string ResolveSiteTitle(string siteId, CampusSheet sheet)
    {
        if (string.IsNullOrEmpty(siteId)) return "";
        if (sheet != null)
        {
            for (int i = 0; i < sheet.sites.Length; i++)
                if (sheet.sites[i] != null && sheet.sites[i].id == siteId) return sheet.sites[i].title;
            return siteId;
        }

        var atlas = CampusAtlas.Current;
        for (int i = 0; i < atlas.places.Length; i++)
            if (atlas.places[i] != null && atlas.places[i].id == siteId)
                return string.IsNullOrEmpty(atlas.places[i].label) ? siteId : atlas.places[i].label;
        for (int i = 0; i < atlas.site.Length; i++)
        {
            if (atlas.site[i] == null || atlas.site[i].id != siteId) continue;
            if (CampusServices.Landmarks != null && i < CampusServices.Landmarks.Length)
                return CampusServices.Landmarks[i];
            if (Campus.Names != null && i < Campus.Names.Length)
                return Campus.Names[i];
            return siteId;
        }
        return siteId;
    }

    static string SchoolIdForScene(string scene)
    {
        if (string.IsNullOrEmpty(scene)) return "";
        try
        {
            var stock = CampusCatalog.Stock;
            if (stock?.services != null)
            {
                var found = Array.Find(stock.services, s => s != null && s.scene == scene);
                if (found != null) return found.schoolId ?? "";
            }
        }
        catch (Exception) { }
        return "";
    }

    static void NormalizeNarrative(CampusLifeSheet data)
    {
        data.threeSlips ??= new ThreeSlipsData { enabled = false };
        data.threeSlips.morning ??= new MorningSlipData();
        data.threeSlips.dusk ??= new DuskSlipData();
        data.threeSlips.bookmark ??= new PopUpBookmarkData();
        bool complete = !string.IsNullOrWhiteSpace(data.threeSlips.morning.clueSiteId) &&
                        !string.IsNullOrWhiteSpace(data.threeSlips.morning.targetSiteId) &&
                        !string.IsNullOrWhiteSpace(data.threeSlips.dusk.secretSiteId);
        if (!complete) data.threeSlips.enabled = false;
        data.heritage ??= new HeritageEchoData();
    }
}
