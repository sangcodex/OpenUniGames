using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Persistent inbox for received OC-POST-v1 paper crane letters.
// Stores ONLY canonical 24-char OC-POST- frames (never rendered or degraded fallback strings),
// capped at 64 entries and deduplicated idempotently by SHA-256 frame fingerprint.
internal sealed class CraneInbox
{
    internal const int MaxLetters = 64;

    [Serializable]
    internal sealed class Entry
    {
        public string frame;
        public string fingerprint;
        public string receivedUtc;
    }

    [Serializable]
    sealed class InboxDocument
    {
        public int version = 1;
        public Entry[] entries = Array.Empty<Entry>();
    }

    static string FileName => Path.Combine(LocalRecords.Root, "User", "crane_inbox.json");
    static CraneInbox current;

    readonly List<Entry> entries = new();

    internal static CraneInbox Current => current ??= Load();

    internal static void Reload() => current = Load();

    internal int Count => entries.Count;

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

    internal bool TryReceive(string code, out FrameDegradeLevel level, out string message)
    {
        level = CraneCodec.TryDecode(code, out CraneFrame decoded);
        if (level == FrameDegradeLevel.L5_InvalidRejected)
        {
            message = SafeText(t => t.statusInvalidCode, "Invalid paper crane code.");
            return false;
        }

        byte[] raw15 = decoded.RawBytes15 != null && decoded.RawBytes15.Length == CraneCodec.FrameBytes
            ? decoded.RawBytes15
            : CraneCodec.PackBytes(in decoded);
        string canonical = CraneCodec.EncodeRaw15(raw15);
        string fingerprint = CraneCodec.ComputeFingerprint(raw15);

        if (FindIndexByFingerprint(fingerprint) >= 0)
        {
            message = SafeText(t => t.statusDuplicate, "Paper crane already in inbox.");
            return true;
        }

        if (entries.Count >= MaxLetters)
        {
            message = SafeText(t => t.statusInboxFull, "Paper crane inbox is full.");
            return false;
        }

        var backup = SnapshotInternal();
        entries.Insert(0, new Entry
        {
            frame = canonical,
            fingerprint = fingerprint,
            receivedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        });

        if (!SaveToDisk())
        {
            RestoreInternal(backup);
            message = SafeText(t => t.statusWriteFailed, "Unable to write paper crane inbox.");
            return false;
        }

        message = level switch
        {
            FrameDegradeLevel.L1_CatalogKnownPackMissing => SafeText(t => t.statusReceivedPackMissing, "Saved; install campus pack for full details."),
            FrameDegradeLevel.L2_UnknownCampusStamp => SafeText(t => t.statusReceivedDistant, "Saved as distant commemorative stamp."),
            FrameDegradeLevel.L4_FutureMajorEnvelope => SafeText(t => t.statusReceivedFuture, "Saved sealed envelope for future update."),
            _ => SafeText(t => t.statusReceived, "Paper crane received.")
        };
        return true;
    }

    internal bool Remove(string canonicalCode)
    {
        int index = FindIndex(canonicalCode);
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

    static CraneInbox Load()
    {
        var inbox = new CraneInbox();
        foreach (string path in new[] { FileName, FileName + ".previous" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                var doc = JsonUtility.FromJson<InboxDocument>(raw);
                if (doc == null || doc.version != 1 || doc.entries == null)
                {
                    Debug.LogWarning("Invalid crane inbox file; checking backup.");
                    continue;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < doc.entries.Length && inbox.entries.Count < MaxLetters; i++)
                {
                    var item = doc.entries[i];
                    if (item == null || string.IsNullOrWhiteSpace(item.frame)) continue;

                    var level = CraneCodec.TryDecode(item.frame, out CraneFrame decoded);
                    if (level == FrameDegradeLevel.L5_InvalidRejected) continue;

                    byte[] raw15 = decoded.RawBytes15 != null && decoded.RawBytes15.Length == CraneCodec.FrameBytes
                        ? decoded.RawBytes15
                        : CraneCodec.PackBytes(in decoded);
                    string canonical = CraneCodec.EncodeRaw15(raw15);
                    string fingerprint = CraneCodec.ComputeFingerprint(raw15);
                    if (!seen.Add(fingerprint)) continue;

                    inbox.entries.Add(new Entry
                    {
                        frame = canonical,
                        fingerprint = fingerprint,
                        receivedUtc = string.IsNullOrWhiteSpace(item.receivedUtc) ? "" : item.receivedUtc.Trim()
                    });
                }
                return inbox;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Cannot read crane inbox: " + e.Message);
            }
        }
        return inbox;
    }

    bool SaveToDisk()
    {
        try
        {
            var doc = new InboxDocument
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
                    Debug.LogWarning("Unable to refresh crane inbox backup: " + backupErr.Message);
                }
            }
            LocalRecords.Write(FileName, nextJson);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot write crane inbox: " + e.Message);
            return false;
        }
    }

    int FindIndex(string canonicalCode)
    {
        if (string.IsNullOrWhiteSpace(canonicalCode)) return -1;
        var level = CraneCodec.TryDecode(canonicalCode, out CraneFrame decoded);
        if (level != FrameDegradeLevel.L5_InvalidRejected)
        {
            byte[] raw15 = decoded.RawBytes15 != null && decoded.RawBytes15.Length == CraneCodec.FrameBytes
                ? decoded.RawBytes15
                : CraneCodec.PackBytes(in decoded);
            string fp = CraneCodec.ComputeFingerprint(raw15);
            int byFp = FindIndexByFingerprint(fp);
            if (byFp >= 0) return byFp;
        }

        string trimmed = canonicalCode.Trim();
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].frame, trimmed, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    int FindIndexByFingerprint(string fingerprint)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].fingerprint, fingerprint, StringComparison.Ordinal))
                return i;
        }
        return -1;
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

    static Entry CloneEntry(Entry source) => new()
    {
        frame = source.frame,
        fingerprint = source.fingerprint,
        receivedUtc = source.receivedUtc
    };

    static string SafeText(Func<CraneMusicText, string> selector, string fallback)
    {
        var text = CraneMusicText.TryLoad();
        if (text == null) return fallback;
        string value = selector(text);
        return string.IsNullOrEmpty(value) ? fallback : value;
    }
}
