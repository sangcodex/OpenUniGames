using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using static UnityEngine.Mathf;

[Serializable]
internal sealed class CraneMusicText
{
    [Serializable]
    internal sealed class CampusStrip
    {
        public string scene;
        public string campusLabel;
        public string tuneTitle;
        public string tuneNote;
    }

    [Serializable]
    internal sealed class AmbientStrip
    {
        public string title;
        public string note;
    }

    public string musicBoxHud;
    public string musicBoxTitle;
    public string musicBoxSubtitle;
    public string labelMelodyList;
    public string labelAmbientA;
    public string labelAmbientB;
    public string labelAmbientOff;
    public string labelTempo;
    public string labelVolume;
    public string labelPoolMemory;
    public string btnPlay;
    public string btnPause;
    public string tempoSlow;
    public string tempoNormal;
    public string tempoFast;
    public string btnCloseDrawer;
    public string stripHint;

    public string cranePostHud;
    public string cranePostTitle;
    public string cranePostSubtitle;
    public string tabCompose;
    public string tabInbox;
    public string labelCampus;
    public string labelMomentEnv;
    public string labelTemplate;
    public string labelSite;
    public string labelMood;
    public string labelDish;
    public string labelInvite;
    public string labelStamps;
    public string labelPreview;
    public string labelShortCode;
    public string btnCopyCode;
    public string btnSelfReceive;
    public string btnRandomize;
    public string btnPasteOpen;
    public string btnDecodeField;
    public string btnRemoveLetter;
    public string btnClosePost;
    public string statusCopied;
    public string statusInvalidCode;
    public string statusClipboardEmpty;
    public string statusReceived;
    public string statusReceivedPackMissing;
    public string statusReceivedDistant;
    public string statusReceivedFuture;
    public string statusDuplicate;
    public string statusInboxFull;
    public string statusWriteFailed;
    public string statusRemoved;
    public string emptyInboxHint;
    public string inboxHeader;
    public string genericPostbox;
    public string distantCampusFormat;
    public string distantSiteFallback;
    public string distantDishFallback;
    public string packMissingHint;
    public string distantCampusHint;
    public string futureEnvelopeSentence;
    public string futureEnvelopeHint;
    public string stampNone;
    public string dayLabel;
    public string nightLabel;

    public CampusStrip[] campuses;
    public AmbientStrip[] ambients;
    public string[] inkPalettes;
    public string[] scenicMotifs;
    public string[] seasons;
    public string[] weathers;
    public string[] stampLabels;
    public string[] templates;
    public string[] siteSlots;
    public string[] moodSlots;
    public string[] dishSlots;
    public string[] inviteSlots;
    public string[] levelBadges;

    static CraneMusicText cached;

    internal static CraneMusicText Text => cached ??= LoadStrict();

    internal static CraneMusicText TryLoad()
    {
        if (cached != null) return cached;
        try
        {
            cached = LoadStrict();
            return cached;
        }
        catch (Exception)
        {
            return null;
        }
    }

    internal CampusStrip FindCampus(string scene)
    {
        if (campuses == null || string.IsNullOrEmpty(scene)) return null;
        for (int i = 0; i < campuses.Length; i++)
        {
            if (campuses[i] != null && string.Equals(campuses[i].scene, scene, StringComparison.OrdinalIgnoreCase))
                return campuses[i];
        }
        return null;
    }

    static CraneMusicText LoadStrict()
    {
        var asset = Resources.Load<TextAsset>("CraneMusicZh");
        if (!asset || string.IsNullOrWhiteSpace(asset.text))
            throw new FormatException("Missing CraneMusicZh resource.");

        var data = JsonUtility.FromJson<CraneMusicText>(asset.text);
        if (data == null
            || data.campuses == null || data.campuses.Length != 10
            || data.ambients == null || data.ambients.Length != 6
            || data.inkPalettes == null || data.inkPalettes.Length != 8
            || data.scenicMotifs == null || data.scenicMotifs.Length != 8
            || data.seasons == null || data.seasons.Length != 4
            || data.weathers == null || data.weathers.Length != 5
            || data.stampLabels == null || data.stampLabels.Length < 13
            || data.templates == null || data.templates.Length != CraneCodec.TemplateCount
            || data.siteSlots == null || data.siteSlots.Length != CraneCodec.SiteSlotCount
            || data.moodSlots == null || data.moodSlots.Length != CraneCodec.MoodSlotCount
            || data.dishSlots == null || data.dishSlots.Length != CraneCodec.DishSlotCount
            || data.inviteSlots == null || data.inviteSlots.Length != CraneCodec.InviteSlotCount
            || data.levelBadges == null || data.levelBadges.Length != 6)
            throw new FormatException("Invalid CraneMusicZh localization catalog.");

        return data;
    }
}

internal struct CraneFrame
{
    public byte Version;        // 4 bits  [0..3]   (v1 = 1)
    public ushort CampusId;     // 14 bits [4..17]  (1..16383)
    public byte InkPalette;     // 3 bits  [18..20] (0..7)
    public byte ScenicMotif;    // 3 bits  [21..23] (0..7)
    public bool Night;          // 1 bit   [24]
    public byte Season;         // 2 bits  [25..26] (0..3)
    public byte Weather;        // 3 bits  [27..29] (0..4)
    public byte TemplateId;     // 4 bits  [30..33] (0..3)
    public byte SiteSlot;       // 8 bits  [34..41] (0..23 or 255)
    public byte MoodSlot;       // 7 bits  [42..48] (0..23)
    public byte DishSlot;       // 6 bits  [49..54] (0..23)
    public byte InviteSlot;     // 6 bits  [55..60] (0..23)
    public byte Stamp0;         // 5 bits  [61..65] (0..31)
    public byte Stamp1;         // 5 bits  [66..70] (0..31)
    public byte Stamp2;         // 5 bits  [71..75] (0..31)
    public ushort LookSnapshot; // 14 bits [76..89]
    public ushort DayEpoch;     // 14 bits [90..103] (days since 2026-01-01 UTC)
    public byte[] RawBytes15;   // Canonical 15-byte payload + CRC-16

    internal static CraneFrame Create(
        ushort campusId,
        byte inkPalette,
        byte scenicMotif,
        bool night,
        byte season,
        byte weather,
        byte templateId,
        byte siteSlot,
        byte moodSlot,
        byte dishSlot,
        byte inviteSlot,
        byte stamp0,
        byte stamp1,
        byte stamp2,
        ushort lookSnapshot,
        ushort dayEpoch)
    {
        var frame = new CraneFrame
        {
            Version = CraneCodec.CurrentVersion,
            CampusId = (ushort)(campusId & 0x3FFF),
            InkPalette = (byte)(inkPalette & 0x07),
            ScenicMotif = (byte)(scenicMotif & 0x07),
            Night = night,
            Season = (byte)(season & 0x03),
            Weather = (byte)Clamp(weather, 0, CraneCodec.MaxWeather),
            TemplateId = (byte)Clamp(templateId, 0, CraneCodec.TemplateCount - 1),
            SiteSlot = siteSlot == CraneCodec.GenericSiteSlot
                ? CraneCodec.GenericSiteSlot
                : (byte)Clamp(siteSlot, 0, CraneCodec.SiteSlotCount - 1),
            MoodSlot = (byte)Clamp(moodSlot, 0, CraneCodec.MoodSlotCount - 1),
            DishSlot = (byte)Clamp(dishSlot, 0, CraneCodec.DishSlotCount - 1),
            InviteSlot = (byte)Clamp(inviteSlot, 0, CraneCodec.InviteSlotCount - 1),
            Stamp0 = (byte)(stamp0 & 0x1F),
            Stamp1 = (byte)(stamp1 & 0x1F),
            Stamp2 = (byte)(stamp2 & 0x1F),
            LookSnapshot = (ushort)(lookSnapshot & 0x3FFF),
            DayEpoch = (ushort)(dayEpoch & 0x3FFF)
        };
        frame.RawBytes15 = CraneCodec.PackBytes(in frame);
        return frame;
    }
}

// 120-bit (15-byte = 24 Crockford Base32 chars, zero padding slack) movable-type postcard codec.
// Header bits [0..23] are bit-for-bit isomorphic with CatCodec OC-CAT-v1 frames.
internal static class CraneCodec
{
    internal const string Prefix = "OC-POST-";
    internal const byte CurrentVersion = 1;
    internal const int PayloadBytes = 13;
    internal const int FrameBytes = 15;
    internal const int Base32CharCount = 24;
    internal const byte MaxWeather = 4;
    internal const byte GenericSiteSlot = 255;
    internal const int TemplateCount = 4;
    internal const int SiteSlotCount = 24;
    internal const int MoodSlotCount = 24;
    internal const int DishSlotCount = 24;
    internal const int InviteSlotCount = 24;
    internal const int KnownStampMax = 12;

    static readonly DateTime EpochUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    static readonly string[] InkPaletteHexes =
    {
        "b53023", // 0 Cinnabar seal
        "246769", // 1 Bamboo teal
        "173451", // 2 Academy navy
        "b07228", // 3 Osmanthus amber
        "c25c6b", // 4 Spring sakura
        "392536", // 5 Pine soot ink
        "52447a", // 6 Dian indigo
        "9a4d30"  // 7 Lingnan terracotta
    };

    internal static ushort TodayEpoch()
    {
        int days = (int)(DateTime.UtcNow.Date - EpochUtc).TotalDays;
        return (ushort)Clamp(days, 0, 16383);
    }

    internal static DateTime EpochToDate(ushort dayEpoch) => EpochUtc.AddDays(dayEpoch & 0x3FFF);

    internal static string FormatEpochDate(ushort dayEpoch)
    {
        DateTime dt = EpochToDate(dayEpoch);
        return dt.ToString("yyyy-MM-dd");
    }

    internal static Color InkPaletteColor(byte paletteIndex) =>
        Paper.Dye(InkPaletteHexes[paletteIndex & 0x07]);

    internal static ushort SnapshotFromProfile(PlayerProfile profile)
    {
        if (profile == null) return 0;
        if (profile.TryGetCustomCat(out CatFrame cat))
        {
            int packed = 1;
            packed |= (cat.Visual.BaseStock & 0x0F) << 1;
            packed |= ((int)cat.Visual.Pattern & 0x0F) << 5;
            packed |= ((int)cat.Visual.Ear & 0x07) << 9;
            packed |= (cat.Visual.EyeLeft & 0x03) << 12;
            return (ushort)(packed & 0x3FFF);
        }
        int stockLook = Clamp(profile.Look, 0, 63);
        return (ushort)((stockLook << 1) & 0x3FFF);
    }

    internal static string Encode(in CraneFrame frame)
    {
        if (frame.Version > CurrentVersion && frame.RawBytes15 != null && frame.RawBytes15.Length == FrameBytes)
            return EncodeRaw15(frame.RawBytes15);

        Span<byte> bytes15 = stackalloc byte[FrameBytes];
        PackInto(in frame, bytes15);
        return EncodeRaw15(bytes15);
    }

    internal static string EncodeRaw15(ReadOnlySpan<byte> bytes15)
    {
        if (bytes15.Length != FrameBytes)
            throw new ArgumentException("OC-POST-v1 requires exactly 15 bytes.", nameof(bytes15));

        string raw24 = CrockfordBase32.Encode(bytes15);
        var sb = new StringBuilder(Prefix.Length + Base32CharCount + 2);
        sb.Append(Prefix);
        sb.Append(raw24, 0, 8);
        sb.Append('-');
        sb.Append(raw24, 8, 8);
        sb.Append('-');
        sb.Append(raw24, 16, 8);
        return sb.ToString();
    }

    internal static byte[] PackBytes(in CraneFrame frame)
    {
        var bytes15 = new byte[FrameBytes];
        PackInto(in frame, bytes15);
        return bytes15;
    }

    internal static string ComputeFingerprint(ReadOnlySpan<byte> bytes15)
    {
        if (bytes15.Length != FrameBytes)
            throw new ArgumentException("Fingerprint requires a 15-byte canonical frame.", nameof(bytes15));

        byte[] copy = bytes15.ToArray();
        using var sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(copy);
        var sb = new StringBuilder(hash.Length * 2);
        for (int i = 0; i < hash.Length; i++)
            sb.Append(hash[i].ToString("x2"));
        return sb.ToString();
    }

    internal static FrameDegradeLevel TryDecode(string text, out CraneFrame frame)
    {
        frame = default;
        if (string.IsNullOrWhiteSpace(text)) return FrameDegradeLevel.L5_InvalidRejected;

        string trimmed = text.Trim();
        if (trimmed.StartsWith(CatCodec.Prefix, StringComparison.OrdinalIgnoreCase))
            return FrameDegradeLevel.L5_InvalidRejected;

        string payload = StripPrefix(trimmed);
        Span<byte> bytes15 = stackalloc byte[FrameBytes];
        if (!CrockfordBase32.TryDecode(payload, bytes15, out int written) || written != FrameBytes)
            return FrameDegradeLevel.L5_InvalidRejected;

        return DecodeBytesInternal(bytes15, out frame);
    }

    internal static string CampusTitle(in CraneFrame frame, FrameDegradeLevel level)
    {
        var text = CraneMusicText.TryLoad();
        string scene = CatCodec.SceneForCampusId(frame.CampusId);
        if (scene != null && level != FrameDegradeLevel.L2_UnknownCampusStamp)
        {
            var entry = text?.FindCampus(scene);
            if (entry != null && !string.IsNullOrEmpty(entry.campusLabel))
                return entry.campusLabel;
            return scene;
        }
        string fmt = text != null && !string.IsNullOrEmpty(text.distantCampusFormat)
            ? text.distantCampusFormat
            : "Campus #{0}";
        return string.Format(fmt, frame.CampusId);
    }

    internal static string RenderSentence(in CraneFrame frame, FrameDegradeLevel level)
    {
        var text = CraneMusicText.TryLoad();
        if (level == FrameDegradeLevel.L5_InvalidRejected)
            return text != null && !string.IsNullOrEmpty(text.statusInvalidCode)
                ? text.statusInvalidCode
                : "Invalid postcard code.";

        string campusName = CampusTitle(in frame, level);
        string palette = SafePick(text?.inkPalettes, frame.InkPalette, "Ink");
        string motif = SafePick(text?.scenicMotifs, frame.ScenicMotif, "Motif");

        if (level == FrameDegradeLevel.L4_FutureMajorEnvelope)
        {
            string futureTpl = text != null && !string.IsNullOrEmpty(text.futureEnvelopeSentence)
                ? text.futureEnvelopeSentence
                : "Sealed envelope from {0} ({1} / {2}).";
            return string.Format(futureTpl, campusName, palette, motif);
        }

        string template = SafePick(text?.templates, frame.TemplateId, "{0} / {1} / {2} / {3}");
        string site;
        string dish;

        if (level == FrameDegradeLevel.L2_UnknownCampusStamp)
        {
            site = text != null && !string.IsNullOrEmpty(text.distantSiteFallback)
                ? text.distantSiteFallback
                : campusName;
            dish = frame.DishSlot < 2 && text != null && !string.IsNullOrEmpty(text.distantDishFallback)
                ? text.distantDishFallback
                : SafePick(text?.dishSlots, frame.DishSlot, "Supper");
        }
        else if (level == FrameDegradeLevel.L1_CatalogKnownPackMissing)
        {
            site = frame.SiteSlot == GenericSiteSlot
                ? (text != null && !string.IsNullOrEmpty(text.genericPostbox) ? text.genericPostbox : campusName)
                : (text != null && !string.IsNullOrEmpty(text.distantSiteFallback) ? text.distantSiteFallback : campusName);
            dish = SafePick(text?.dishSlots, frame.DishSlot, "Supper");
        }
        else
        {
            site = frame.SiteSlot == GenericSiteSlot
                ? (text != null && !string.IsNullOrEmpty(text.genericPostbox) ? text.genericPostbox : campusName)
                : SafePick(text?.siteSlots, frame.SiteSlot, campusName);
            dish = SafePick(text?.dishSlots, frame.DishSlot, "Supper");
        }

        string mood = SafePick(text?.moodSlots, frame.MoodSlot, "Strolling");
        string invite = SafePick(text?.inviteSlots, frame.InviteSlot, "See you soon");
        return string.Format(template, site, mood, dish, invite);
    }

    static FrameDegradeLevel DecodeBytesInternal(ReadOnlySpan<byte> bytes15, out CraneFrame frame)
    {
        frame = default;
        if (bytes15.Length != FrameBytes) return FrameDegradeLevel.L5_InvalidRejected;

        ushort expectedCrc = (ushort)((bytes15[13] << 8) | bytes15[14]);
        ushort actualCrc = Crc16Ccitt.Compute(bytes15.Slice(0, PayloadBytes));
        if (expectedCrc != actualCrc) return FrameDegradeLevel.L5_InvalidRejected;

        byte version = (byte)ReadBits(bytes15, 0, 4);
        if (version == 0) return FrameDegradeLevel.L5_InvalidRejected;

        ushort campusId = (ushort)ReadBits(bytes15, 4, 14);
        byte inkPalette = (byte)ReadBits(bytes15, 18, 3);
        byte scenicMotif = (byte)ReadBits(bytes15, 21, 3);

        if (version > CurrentVersion)
        {
            frame = new CraneFrame
            {
                Version = version,
                CampusId = campusId,
                InkPalette = inkPalette,
                ScenicMotif = scenicMotif,
                RawBytes15 = bytes15.ToArray()
            };
            return FrameDegradeLevel.L4_FutureMajorEnvelope;
        }

        if (campusId == 0) return FrameDegradeLevel.L5_InvalidRejected;

        bool night = ReadBits(bytes15, 24, 1) != 0UL;
        byte season = (byte)ReadBits(bytes15, 25, 2);
        byte weather = (byte)ReadBits(bytes15, 27, 3);
        byte templateId = (byte)ReadBits(bytes15, 30, 4);
        byte siteSlot = (byte)ReadBits(bytes15, 34, 8);
        byte moodSlot = (byte)ReadBits(bytes15, 42, 7);
        byte dishSlot = (byte)ReadBits(bytes15, 49, 6);
        byte inviteSlot = (byte)ReadBits(bytes15, 55, 6);
        byte stamp0 = (byte)ReadBits(bytes15, 61, 5);
        byte stamp1 = (byte)ReadBits(bytes15, 66, 5);
        byte stamp2 = (byte)ReadBits(bytes15, 71, 5);
        ushort lookSnapshot = (ushort)ReadBits(bytes15, 76, 14);
        ushort dayEpoch = (ushort)ReadBits(bytes15, 90, 14);

        // Strict whitelist slot bounds enforcement (zero free-text or undefined slot injection).
        if (weather > MaxWeather) return FrameDegradeLevel.L5_InvalidRejected;
        if (templateId >= TemplateCount) return FrameDegradeLevel.L5_InvalidRejected;
        if (siteSlot != GenericSiteSlot && siteSlot >= SiteSlotCount) return FrameDegradeLevel.L5_InvalidRejected;
        if (moodSlot >= MoodSlotCount) return FrameDegradeLevel.L5_InvalidRejected;
        if (dishSlot >= DishSlotCount) return FrameDegradeLevel.L5_InvalidRejected;
        if (inviteSlot >= InviteSlotCount) return FrameDegradeLevel.L5_InvalidRejected;

        frame = new CraneFrame
        {
            Version = version,
            CampusId = campusId,
            InkPalette = inkPalette,
            ScenicMotif = scenicMotif,
            Night = night,
            Season = season,
            Weather = weather,
            TemplateId = templateId,
            SiteSlot = siteSlot,
            MoodSlot = moodSlot,
            DishSlot = dishSlot,
            InviteSlot = inviteSlot,
            Stamp0 = stamp0,
            Stamp1 = stamp1,
            Stamp2 = stamp2,
            LookSnapshot = lookSnapshot,
            DayEpoch = dayEpoch,
            RawBytes15 = bytes15.ToArray()
        };

        string scene = CatCodec.SceneForCampusId(campusId);
        if (scene == null)
            return FrameDegradeLevel.L2_UnknownCampusStamp;

        if (!IsShippedScene(scene))
            return FrameDegradeLevel.L1_CatalogKnownPackMissing;

        var pack = CampusPackages.Package(scene);
        if (pack != null && !CampusPackages.Installed(pack) && !CampusPackages.Ready(scene))
            return FrameDegradeLevel.L1_CatalogKnownPackMissing;

        return FrameDegradeLevel.L0_FullNative;
    }

    static bool IsShippedScene(string scene)
    {
        var scenes = CampusCatalog.Scenes;
        for (int i = 0; i < scenes.Count; i++)
        {
            if (string.Equals(scenes[i], scene, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static void PackInto(in CraneFrame frame, Span<byte> out15)
    {
        out15.Clear();
        byte version = frame.Version == 0 ? CurrentVersion : (byte)(frame.Version & 0x0F);

        WriteBits(out15, 0, 4, version);
        WriteBits(out15, 4, 14, (ulong)(frame.CampusId & 0x3FFF));
        WriteBits(out15, 18, 3, (ulong)(frame.InkPalette & 0x07));
        WriteBits(out15, 21, 3, (ulong)(frame.ScenicMotif & 0x07));
        WriteBits(out15, 24, 1, frame.Night ? 1UL : 0UL);
        WriteBits(out15, 25, 2, (ulong)(frame.Season & 0x03));
        WriteBits(out15, 27, 3, (ulong)(frame.Weather & 0x07));
        WriteBits(out15, 30, 4, (ulong)(frame.TemplateId & 0x0F));
        WriteBits(out15, 34, 8, frame.SiteSlot);
        WriteBits(out15, 42, 7, (ulong)(frame.MoodSlot & 0x7F));
        WriteBits(out15, 49, 6, (ulong)(frame.DishSlot & 0x3F));
        WriteBits(out15, 55, 6, (ulong)(frame.InviteSlot & 0x3F));
        WriteBits(out15, 61, 5, (ulong)(frame.Stamp0 & 0x1F));
        WriteBits(out15, 66, 5, (ulong)(frame.Stamp1 & 0x1F));
        WriteBits(out15, 71, 5, (ulong)(frame.Stamp2 & 0x1F));
        WriteBits(out15, 76, 14, (ulong)(frame.LookSnapshot & 0x3FFF));
        WriteBits(out15, 90, 14, (ulong)(frame.DayEpoch & 0x3FFF));

        ushort crc = Crc16Ccitt.Compute(out15.Slice(0, PayloadBytes));
        out15[13] = (byte)(crc >> 8);
        out15[14] = (byte)(crc & 0xFF);
    }

    static string StripPrefix(string trimmed)
    {
        if (trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return trimmed.Substring(Prefix.Length);
        if (trimmed.Length > 7 && trimmed.StartsWith("OC-POST", StringComparison.OrdinalIgnoreCase)
            && char.IsWhiteSpace(trimmed[7]))
            return trimmed.Substring(7);
        return trimmed;
    }

    static string SafePick(string[] table, int index, string fallback)
    {
        if (table == null || table.Length == 0) return fallback;
        int clamped = Clamp(index, 0, table.Length - 1);
        return string.IsNullOrEmpty(table[clamped]) ? fallback : table[clamped];
    }

    static void WriteBits(Span<byte> buffer, int bitOffset, int bitCount, ulong value)
    {
        for (int i = 0; i < bitCount; i++)
        {
            if (((value >> i) & 1UL) != 0UL)
            {
                int pos = bitOffset + i;
                buffer[pos >> 3] |= (byte)(1 << (pos & 7));
            }
        }
    }

    static ulong ReadBits(ReadOnlySpan<byte> buffer, int bitOffset, int bitCount)
    {
        ulong result = 0UL;
        for (int i = 0; i < bitCount; i++)
        {
            int pos = bitOffset + i;
            if (((buffer[pos >> 3] >> (pos & 7)) & 1) != 0)
                result |= 1UL << i;
        }
        return result;
    }
}
