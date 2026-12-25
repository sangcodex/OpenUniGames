using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

internal sealed class CatRoster
{
    internal const int MaxCats = 64;
    internal const int MaxActivePerCampus = 2;
    const int MaxRemarkLength = 24;

    [Serializable]
    internal sealed class Entry
    {
        public string frame;
        public string localRemark;
        public bool active;
    }

    [Serializable]
    sealed class RosterDocument
    {
        public int version = 1;
        public Entry[] entries = Array.Empty<Entry>();
    }

    static string FileName => Path.Combine(LocalRecords.Root, "User", "cat_roster.json");
    static CatRoster current;

    readonly List<Entry> entries = new List<Entry>();

    internal static CatRoster Current => current ??= Load();

    internal static void Reload() => current = Load();

    internal Entry[] Entries
    {
        get
        {
            var snapshot = new Entry[entries.Count];
            for (int i = 0; i < entries.Count; i++)
                snapshot[i] = CloneEntry(entries[i]);
            return snapshot;
        }
    }

    internal bool TryAddOrUpdate(string ocCatCode, string localRemark, bool activeInCampus, out string error)
    {
        error = null;
        var level = CatCodec.TryDecode(ocCatCode, out CatFrame decoded, out _);
        if (level >= FrameDegradeLevel.L4_FutureMajorEnvelope)
        {
            error = SafeText(t => t.codeInvalid, "Invalid cat claim code.");
            return false;
        }

        string canonical = CatCodec.Encode(in decoded);
        string sanitizedRemark = SanitizeRemark(localRemark);

        var backup = SnapshotInternal();
        int existingIndex = FindIndexByCanonical(canonical);
        if (existingIndex >= 0)
        {
            entries[existingIndex].localRemark = sanitizedRemark;
            entries[existingIndex].active = activeInCampus;
        }
        else
        {
            if (entries.Count >= MaxCats)
            {
                error = SafeText(t => t.saveError, "Cat roster capacity reached.");
                return false;
            }
            entries.Add(new Entry
            {
                frame = canonical,
                localRemark = sanitizedRemark,
                active = activeInCampus
            });
            existingIndex = entries.Count - 1;
        }

        if (activeInCampus)
            EnforceCampusActiveCap(decoded.CampusId, existingIndex);

        if (!SaveToDisk())
        {
            RestoreInternal(backup);
            error = SafeText(t => t.saveError, "Unable to write cat roster to disk.");
            return false;
        }

        return true;
    }

    internal bool Remove(string ocCatCode)
    {
        int index = FindIndex(ocCatCode);
        if (index < 0) return false;

        var backup = SnapshotInternal();
        entries.RemoveAt(index);
        if (!SaveToDisk())
        {
            RestoreInternal(backup);
            return false;
        }
        return true;
    }

    internal bool SetActiveInCampus(string ocCatCode, bool active)
    {
        int index = FindIndex(ocCatCode);
        if (index < 0) return false;

        var level = CatCodec.TryDecode(entries[index].frame, out CatFrame decoded, out _);
        if (level >= FrameDegradeLevel.L4_FutureMajorEnvelope) return false;

        var backup = SnapshotInternal();
        entries[index].active = active;
        if (active)
            EnforceCampusActiveCap(decoded.CampusId, index);

        if (!SaveToDisk())
        {
            RestoreInternal(backup);
            return false;
        }
        return true;
    }

    internal Entry[] ActiveForCampus(ushort campusId)
    {
        if (campusId == 0 || entries.Count == 0) return Array.Empty<Entry>();
        var list = new List<Entry>(MaxActivePerCampus);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!e.active) continue;
            var level = CatCodec.TryDecode(e.frame, out CatFrame decoded, out _);
            if (level < FrameDegradeLevel.L4_FutureMajorEnvelope && decoded.CampusId == campusId)
            {
                list.Add(CloneEntry(e));
                if (list.Count >= MaxActivePerCampus) break;
            }
        }
        return list.ToArray();
    }

    internal string DisplayName(Entry entry)
    {
        if (entry == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(entry.localRemark))
            return entry.localRemark.Trim();

        var level = CatCodec.TryDecode(entry.frame, out CatFrame decoded, out _);
        if (level < FrameDegradeLevel.L4_FutureMajorEnvelope)
            return CatNicknameTable.Format(decoded.NickPrefixId, decoded.NickStemId);

        return string.Empty;
    }

    internal bool TryFind(string ocCatCode, out Entry entry)
    {
        int index = FindIndex(ocCatCode);
        if (index >= 0)
        {
            entry = CloneEntry(entries[index]);
            return true;
        }
        entry = null;
        return false;
    }

    static CatRoster Load()
    {
        var roster = new CatRoster();
        foreach (string path in new[] { FileName, FileName + ".previous" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                var doc = JsonUtility.FromJson<RosterDocument>(raw);
                if (doc == null || doc.version != 1 || doc.entries == null)
                {
                    Debug.LogWarning("Invalid cat roster file; checking backup.");
                    continue;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var activeCounts = new Dictionary<ushort, int>();
                for (int i = 0; i < doc.entries.Length && roster.entries.Count < MaxCats; i++)
                {
                    var item = doc.entries[i];
                    if (item == null || string.IsNullOrWhiteSpace(item.frame)) continue;
                    var level = CatCodec.TryDecode(item.frame, out CatFrame decoded, out _);
                    if (level >= FrameDegradeLevel.L4_FutureMajorEnvelope) continue;

                    string canonical = CatCodec.Encode(in decoded);
                    if (!seen.Add(canonical)) continue;

                    bool active = item.active;
                    if (active)
                    {
                        activeCounts.TryGetValue(decoded.CampusId, out int count);
                        if (count >= MaxActivePerCampus)
                            active = false;
                        else
                            activeCounts[decoded.CampusId] = count + 1;
                    }

                    roster.entries.Add(new Entry
                    {
                        frame = canonical,
                        localRemark = SanitizeRemark(item.localRemark),
                        active = active
                    });
                }
                return roster;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Cannot read cat roster: " + e.Message);
            }
        }
        return roster;
    }

    bool SaveToDisk()
    {
        try
        {
            var doc = new RosterDocument
            {
                version = 1,
                entries = entries.ToArray()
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
                    Debug.LogWarning("Unable to refresh cat roster backup: " + backupErr.Message);
                }
            }
            LocalRecords.Write(FileName, nextJson);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot write cat roster: " + e.Message);
            return false;
        }
    }

    int FindIndex(string ocCatCode)
    {
        if (string.IsNullOrWhiteSpace(ocCatCode)) return -1;
        var level = CatCodec.TryDecode(ocCatCode, out CatFrame decoded, out _);
        if (level < FrameDegradeLevel.L4_FutureMajorEnvelope)
        {
            string canonical = CatCodec.Encode(in decoded);
            int idx = FindIndexByCanonical(canonical);
            if (idx >= 0) return idx;
        }
        string trimmed = ocCatCode.Trim();
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].frame, trimmed, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    int FindIndexByCanonical(string canonical)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].frame, canonical, StringComparison.Ordinal))
                return i;
        }
        return -1;
    }

    void EnforceCampusActiveCap(ushort campusId, int protectedIndex)
    {
        var activeIndices = new List<int>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].active) continue;
            var level = CatCodec.TryDecode(entries[i].frame, out CatFrame decoded, out _);
            if (level < FrameDegradeLevel.L4_FutureMajorEnvelope && decoded.CampusId == campusId)
                activeIndices.Add(i);
        }

        int excess = activeIndices.Count - MaxActivePerCampus;
        for (int k = 0; k < activeIndices.Count && excess > 0; k++)
        {
            int idx = activeIndices[k];
            if (idx == protectedIndex) continue;
            entries[idx].active = false;
            excess--;
        }
    }

    List<Entry> SnapshotInternal()
    {
        var copy = new List<Entry>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
            copy.Add(CloneEntry(entries[i]));
        return copy;
    }

    void RestoreInternal(List<Entry> snapshot)
    {
        entries.Clear();
        entries.AddRange(snapshot);
    }

    static Entry CloneEntry(Entry source) => new Entry
    {
        frame = source.frame,
        localRemark = source.localRemark,
        active = source.active
    };

    static string SanitizeRemark(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string trimmed = raw.Trim();
        var sb = new StringBuilder(Math.Min(trimmed.Length, MaxRemarkLength));
        for (int i = 0; i < trimmed.Length && sb.Length < MaxRemarkLength; i++)
        {
            char c = trimmed[i];
            if (char.IsControl(c) || c == '<' || c == '>') continue;
            sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    static string SafeText(Func<CatAtelierText, string> selector, string fallback)
    {
        var text = CatAtelierText.TryLoad();
        if (text == null) return fallback;
        string value = selector(text);
        return string.IsNullOrEmpty(value) ? fallback : value;
    }
}
