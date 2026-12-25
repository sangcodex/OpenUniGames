using System;
using System.IO;
using UnityEngine;

[Serializable]
internal sealed class YnuStarsStory
{
    internal enum StopKind
    {
        Align = 0,
        Cipher = 1,
        Reflect = 2,
        StarTrack = 3,
        TimerPhoto = 4,
        Supper = 5
    }

    [Serializable]
    internal sealed class Stop
    {
        public string title, placeA, placeB, a, b, taskA, taskB, lineA, lineB, reply;
        public float ax, az, bx, bz;
        public int codeA, codeB;
        public StopKind kind;
    }

    public int saveVersion;
    public string title, series, tagline, entryButton, entryHint;
    public string ready, waiting, reach, near, walking, stalled, received, depart;
    public string light, again, signal, knot;
    public string timerTitle, timerPrompt, timerSnap, timerRetry;
    public string finalTitle, sent, xianHook, postcardSaved, postcardFailed;
    public string pauseTitle, resume, exit;
    public string[] names, signs, keys, menus, replies, xiashaEchoes;
    public float speed, reachRadius, holdTime, readTime, clockSeconds, timerSeconds;
    public Stop[] stops;

    static YnuStarsStory cached;
    internal static YnuStarsStory Text => cached ??= Read();

    internal static YnuStarsStory Read()
    {
        var asset = Resources.Load<TextAsset>("YnuStarsZh");
        if (!asset || string.IsNullOrWhiteSpace(asset.text))
            throw new InvalidDataException("Missing Resources/YnuStarsZh.json");
        var data = JsonUtility.FromJson<YnuStarsStory>(asset.text);
        if (data == null || data.saveVersion != 1 || data.stops?.Length != 8 ||
            data.names?.Length != 2 || data.signs?.Length != 3 || data.keys?.Length != 2 ||
            data.menus?.Length != 2 || data.replies?.Length != 3 || data.xiashaEchoes?.Length != 4 ||
            !(data.speed > 0 && data.reachRadius > 0 && data.holdTime > 0 &&
              data.readTime > 0 && data.clockSeconds > 0 && data.timerSeconds > 0))
            throw new InvalidDataException("Incomplete YnuStarsZh story data");
        foreach (var stop in data.stops)
        {
            if (stop == null || string.IsNullOrWhiteSpace(stop.a) || string.IsNullOrWhiteSpace(stop.b) ||
                !Enum.IsDefined(typeof(StopKind), stop.kind) ||
                stop.codeA is < 0 or > 2 || stop.codeB is < 0 or > 2 ||
                !float.IsFinite(stop.ax + stop.az + stop.bx + stop.bz))
                throw new InvalidDataException("Invalid YnuStars stop entry");
        }
        return data;
    }

    internal static bool ValidateStopsAgainst(CampusSheet sheet, YnuStarsStory story)
    {
        if (sheet?.sites == null || story?.stops == null || story.stops.Length != 8) return false;
        foreach (var stop in story.stops)
        {
            if (stop == null) return false;
            bool hasA = Array.Exists(sheet.sites, s => s != null && s.id == stop.a);
            bool hasB = Array.Exists(sheet.sites, s => s != null && s.id == stop.b);
            if (!hasA || !hasB) return false;
        }
        return true;
    }
}

// Soft epistolary continuity across campuses. Reads Xiasha strictly read-only without
// creating or mutating any Xiasha directory, and writes YnuStars strictly inside ynu/ynu-chenggong.
internal static class EpistolaryState
{
    const string XiashaFile = "Foldbook.Tandem.Walk.1.json";
    const string YnuStarsFile = "Foldbook.Tandem.YnuStars.1.json";

    internal static string XiashaWalkPath =>
        Path.Combine(LocalRecords.Root, "Maps", "Duo", "zjs", "xiasha", XiashaFile);

    internal static string YnuStarsPath =>
        Path.Combine(LocalRecords.Root, "Maps", "Duo", "ynu", "ynu-chenggong", YnuStarsFile);

    static bool IsValid(TandemRecord record) =>
        record != null &&
        record.edition == 1 &&
        record.chapter is >= 0 and < 4 &&
        record.bookmark is 0 or 1 &&
        record.supper is >= 0 and <= 3 &&
        (!record.complete || record.chapter == 3);

    static bool TryReadRecordFile(string path, out TandemRecord record)
    {
        record = null;
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
        try
        {
            string raw = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(raw)) return false;
            var parsed = JsonUtility.FromJson<TandemRecord>(raw);
            if (!IsValid(parsed)) return false;
            record = parsed;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Debug.LogWarning("EpistolaryState skipped unreadable record: " + e.Message);
            return false;
        }
    }

    // Strictly read-only inspection of the Xiasha duo supper vote (0 = unplayed/none, 1..3 = meal ending).
    internal static int ReadXiashaMeal()
    {
        string primary = XiashaWalkPath;
        if (TryReadRecordFile(primary, out var record)) return record.supper;
        if (TryReadRecordFile(primary + ".previous", out record)) return record.supper;
        return 0;
    }

    // Maps Xiasha meal index (0/1/2/3) to the matching cross-city opening line in YnuStarsZh.
    // Any out-of-range value or absent save gracefully falls back to index 0.
    internal static string ProjectYnuOpening(int xiashaMeal, YnuStarsStory story)
    {
        if (story?.xiashaEchoes == null || story.xiashaEchoes.Length == 0) return "";
        int index = xiashaMeal is >= 0 and <= 3 && xiashaMeal < story.xiashaEchoes.Length ? xiashaMeal : 0;
        return story.xiashaEchoes[index] ?? "";
    }

    internal static TandemRecord LoadYnuStars()
    {
        string primary = YnuStarsPath;
        if (TryReadRecordFile(primary, out var saved)) return saved;
        if (!TryReadRecordFile(primary + ".previous", out saved)) saved = new TandemRecord();
        saved.recovered = File.Exists(primary);
        return saved;
    }

    internal static bool HasCompletedYnuStars()
    {
        var record = LoadYnuStars();
        return record.complete && record.supper is >= 1 and <= 3;
    }

    // Persists YnuStars progress strictly under Maps/Duo/ynu/ynu-chenggong/.
    internal static bool SaveYnuStars(TandemRecord record)
    {
        if (!IsValid(record)) return false;
        string destination = YnuStarsPath;
        try
        {
            if (File.Exists(destination))
            {
                string suffix = TryReadRecordFile(destination, out _) ? ".previous" : ".unreadable";
                LocalRecords.Write(destination + suffix, File.ReadAllText(destination));
            }
            LocalRecords.Write(destination, JsonUtility.ToJson(record));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not write YnuStars record: " + e.Message);
            return false;
        }
    }
}
