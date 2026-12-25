using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

[Serializable]
internal sealed class StoriesText
{
    [Serializable]
    internal sealed class RouteNote
    {
        public string from;
        public string to;
        public bool sameSchool;
        public string note;
    }

    public string hudLabel, hudDone, journalTitle;
    public string tabSlips, tabBookmark, tabHeritage, tabTickets, btnClose, footerKeys, storyWatermark;
    public string morningTag, morningSub, duskTag, duskSub, nightTag, nightSub;
    public string statusDone, statusClue, statusPending;
    public string clueLocationFmt, targetLocationFmt, secretLocationFmt, catGuideFmt;
    public string nightPendingHint, nightDoneHint, morningUndiscoveredHint, duskUndiscoveredHint;
    public string toastMorningClueFmt, toastMorningDoneFmt, toastDuskDoneFmt, toastPopUpFmt, saveError;
    public string bookmarkUnlockedBadge, bookmarkLockedBadge, bookmarkLockedHint;
    public string bookmarkMotifLabel, bookmarkDedicationLabel;
    public string heritageTitlePrefix, heritagePartnerFmt, heritageUnlockedBadge, heritageWaitingBadge;
    public string heritageNoneTitle, heritageNoneBody;
    public string ticketsHeading, ticketsSummaryFmt, ticketsEmpty;
    public string shuttleTag, craneTag, ticketCountFmt, pageFmt, prevPage, nextPage;
    public string bannerShuttleFmt, bannerCraneFmt;
    public RouteNote[] routeNotes;
    public string[] fallbackShuttleNotes;
    public string[] fallbackCraneNotes;

    static StoriesText cached;
    static bool loaded;

    internal static StoriesText Current
    {
        get
        {
            if (loaded) return cached;
            loaded = true;
            try
            {
                var asset = Resources.Load<TextAsset>("StoriesZh");
                if (asset && !string.IsNullOrWhiteSpace(asset.text))
                    cached = JsonUtility.FromJson<StoriesText>(asset.text);
            }
            catch (Exception e) when (e is ArgumentException or FormatException)
            {
                Debug.LogWarning("Unable to parse StoriesZh: " + e.Message);
            }
            cached ??= new StoriesText();
            cached.routeNotes ??= Array.Empty<RouteNote>();
            cached.fallbackShuttleNotes ??= Array.Empty<string>();
            cached.fallbackCraneNotes ??= Array.Empty<string>();
            return cached;
        }
    }

    internal static string Or(string value, string fallback) =>
        string.IsNullOrEmpty(value) ? fallback : value;

    internal static string Fmt(string template, string fallback, params object[] args)
    {
        string fmt = string.IsNullOrEmpty(template) ? fallback : template;
        try { return string.Format(fmt, args); }
        catch (FormatException) { return fmt; }
    }
}

// Persistent cross-campus train and intra-university shuttle ticket pocket.
// Stored under User/tickets.json with atomic writes and a .previous backup.
internal sealed class CampusTickets
{
    [Serializable]
    internal sealed class Ticket
    {
        public string fromScene, toScene, fromName, toName, lineNote;
        public bool sameSchool;
        public int count;
    }

    [Serializable]
    sealed class Ledger
    {
        public int version = 1;
        public string lastScene = "";
        public Ticket[] tickets = Array.Empty<Ticket>();
    }

    const int MaxTickets = 128;

    static string FileName => Path.Combine(LocalRecords.Root, "User", "tickets.json");
    static CampusTickets current;

    readonly List<Ticket> tickets = new();
    string lastScene = "";
    string latestBanner = "";

    internal static CampusTickets Current => current ??= Load();

    internal static void Reload() => current = Load();

    internal Ticket[] All
    {
        get
        {
            var copy = new Ticket[tickets.Count];
            for (int i = 0; i < tickets.Count; i++)
                copy[i] = Clone(tickets[i]);
            return copy;
        }
    }

    internal string LatestBanner => latestBanner ?? "";
    internal string LastScene => lastScene ?? "";

    internal int TotalTrips
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < tickets.Count; i++) sum += Math.Max(0, tickets[i].count);
            return sum;
        }
    }

    internal bool HasTouched(string scene)
    {
        if (string.IsNullOrWhiteSpace(scene)) return false;
        if (string.Equals(lastScene, scene, StringComparison.Ordinal)) return true;
        for (int i = 0; i < tickets.Count; i++)
        {
            var t = tickets[i];
            if (string.Equals(t.fromScene, scene, StringComparison.Ordinal) ||
                string.Equals(t.toScene, scene, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    internal static void RecordArrival(string scene)
    {
        if (string.IsNullOrWhiteSpace(scene)) return;
        try
        {
            Current.RecordArrivalInternal(scene.Trim());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Debug.LogWarning("Could not record campus ticket arrival: " + e.Message);
        }
    }

    void RecordArrivalInternal(string scene)
    {
        latestBanner = "";
        bool changed = false;

        if (!string.IsNullOrEmpty(lastScene) && !string.Equals(lastScene, scene, StringComparison.Ordinal))
        {
            var fromInfo = LookupService(lastScene);
            var toInfo = LookupService(scene);
            string fromName = FormatCampusName(fromInfo, lastScene);
            string toName = FormatCampusName(toInfo, scene);
            bool sameSchool = fromInfo != null && toInfo != null &&
                !string.IsNullOrEmpty(fromInfo.schoolId) &&
                string.Equals(fromInfo.schoolId, toInfo.schoolId, StringComparison.Ordinal);

            int index = FindDirected(lastScene, scene);
            if (index >= 0)
            {
                var existing = tickets[index];
                existing.count = Math.Max(1, existing.count) + 1;
                existing.fromName = fromName;
                existing.toName = toName;
                existing.sameSchool = sameSchool;
                if (string.IsNullOrWhiteSpace(existing.lineNote))
                    existing.lineNote = PickLineNote(lastScene, scene, sameSchool);
            }
            else if (tickets.Count < MaxTickets)
            {
                tickets.Add(new Ticket
                {
                    fromScene = lastScene,
                    toScene = scene,
                    fromName = fromName,
                    toName = toName,
                    sameSchool = sameSchool,
                    lineNote = PickLineNote(lastScene, scene, sameSchool),
                    count = 1
                });
            }

            var text = StoriesText.Current;
            latestBanner = sameSchool
                ? StoriesText.Fmt(text.bannerShuttleFmt, "{0} -> {1}", fromName, toName)
                : StoriesText.Fmt(text.bannerCraneFmt, "{0} -> {1}", fromName, toName);
            changed = true;
        }

        if (!string.Equals(lastScene, scene, StringComparison.Ordinal))
        {
            lastScene = scene;
            changed = true;
        }

        if (changed) SaveToDisk();
    }

    int FindDirected(string fromScene, string toScene)
    {
        for (int i = 0; i < tickets.Count; i++)
        {
            var t = tickets[i];
            if (string.Equals(t.fromScene, fromScene, StringComparison.Ordinal) &&
                string.Equals(t.toScene, toScene, StringComparison.Ordinal))
                return i;
        }
        return -1;
    }

    static CampusServices.Service LookupService(string scene)
    {
        if (string.IsNullOrWhiteSpace(scene)) return null;
        try
        {
            var stock = CampusCatalog.Stock;
            if (stock?.services != null)
            {
                for (int i = 0; i < stock.services.Length; i++)
                {
                    var s = stock.services[i];
                    if (s != null && string.Equals(s.scene, scene, StringComparison.Ordinal))
                        return s;
                }
            }
        }
        catch (Exception) { }
        return null;
    }

    static string FormatCampusName(CampusServices.Service service, string fallbackScene)
    {
        if (service == null) return fallbackScene;
        if (!string.IsNullOrWhiteSpace(service.school) && !string.IsNullOrWhiteSpace(service.campus))
            return service.school + " · " + service.campus;
        return !string.IsNullOrWhiteSpace(service.campus) ? service.campus : fallbackScene;
    }

    static string PickLineNote(string fromScene, string toScene, bool sameSchool)
    {
        var text = StoriesText.Current;
        if (text.routeNotes != null)
        {
            for (int i = 0; i < text.routeNotes.Length; i++)
            {
                var r = text.routeNotes[i];
                if (r == null || string.IsNullOrWhiteSpace(r.note)) continue;
                bool forward = string.Equals(r.from, fromScene, StringComparison.Ordinal) &&
                               string.Equals(r.to, toScene, StringComparison.Ordinal);
                bool reverse = string.Equals(r.from, toScene, StringComparison.Ordinal) &&
                               string.Equals(r.to, fromScene, StringComparison.Ordinal);
                if (forward || reverse) return r.note;
            }
        }

        string[] pool = sameSchool ? text.fallbackShuttleNotes : text.fallbackCraneNotes;
        if (pool != null && pool.Length > 0)
        {
            uint hash = 2166136261u;
            string key = fromScene + ">" + toScene;
            for (int i = 0; i < key.Length; i++)
            {
                hash ^= key[i];
                hash *= 16777619u;
            }
            string candidate = pool[hash % (uint)pool.Length];
            if (!string.IsNullOrWhiteSpace(candidate)) return candidate;
        }
        return fromScene + " -> " + toScene;
    }

    static CampusTickets Load()
    {
        var instance = new CampusTickets();
        foreach (string path in new[] { FileName, FileName + ".previous" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                var doc = JsonUtility.FromJson<Ledger>(raw);
                if (doc == null || doc.version != 1)
                {
                    Debug.LogWarning("Invalid ticket ledger file; checking backup.");
                    continue;
                }

                instance.lastScene = doc.lastScene ?? "";
                if (doc.tickets != null)
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < doc.tickets.Length && instance.tickets.Count < MaxTickets; i++)
                    {
                        var item = doc.tickets[i];
                        if (item == null || string.IsNullOrWhiteSpace(item.fromScene) ||
                            string.IsNullOrWhiteSpace(item.toScene) ||
                            string.Equals(item.fromScene, item.toScene, StringComparison.Ordinal))
                            continue;
                        string pairKey = item.fromScene + "\n" + item.toScene;
                        if (!seen.Add(pairKey)) continue;
                        instance.tickets.Add(new Ticket
                        {
                            fromScene = item.fromScene,
                            toScene = item.toScene,
                            fromName = string.IsNullOrWhiteSpace(item.fromName) ? item.fromScene : item.fromName,
                            toName = string.IsNullOrWhiteSpace(item.toName) ? item.toScene : item.toName,
                            lineNote = item.lineNote ?? "",
                            sameSchool = item.sameSchool,
                            count = Math.Max(1, item.count)
                        });
                    }
                }
                return instance;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Cannot read campus ticket ledger: " + e.Message);
            }
        }
        return instance;
    }

    void SaveToDisk()
    {
        var doc = new Ledger
        {
            version = 1,
            lastScene = lastScene ?? "",
            tickets = tickets.ToArray()
        };
        string nextJson = JsonUtility.ToJson(doc, true);
        if (File.Exists(FileName))
        {
            try
            {
                string prior = File.ReadAllText(FileName, Encoding.UTF8);
                LocalRecords.Write(FileName + ".previous", prior);
            }
            catch (Exception backupErr) when (backupErr is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Unable to refresh ticket ledger backup: " + backupErr.Message);
            }
        }
        LocalRecords.Write(FileName, nextJson);
    }

    static Ticket Clone(Ticket source) => new()
    {
        fromScene = source.fromScene,
        toScene = source.toScene,
        fromName = source.fromName,
        toName = source.toName,
        lineNote = source.lineNote,
        sameSchool = source.sameSchool,
        count = source.count
    };
}
