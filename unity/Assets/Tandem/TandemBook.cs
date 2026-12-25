using System;
using UnityEngine;

[Serializable]
public sealed class TandemBook
{
    [Serializable]
    public sealed class Script
    {
        public string[] lines;
    }

    [Serializable]
    public sealed class Beat
    {
        public string heading, ember, bowl;
        public Vector2 left, right, relay;
        public bool handoff;
        public float hold, attack;
        public int cue;
    }

    [Serializable]
    public sealed class Chapter
    {
        public string title, change;
        public Script[] dialogue;
        public Beat[] beats;
        public Vector2 monster;
        public int backdrop;
        public Vector3 offset;
        public float scale, pitch;
    }

    public string shared, deskFire, deskWater, deskReady, deskTogether, deskTurn, choose, anchor, received, seal;
    public string[] endings, meals;
    public Chapter[] chapters;
    public Script[] rescueLines;
    public string[] looks, alerts;
    public string padHint, keyboardHint, noPad, padControls;
    public string[] ink;
    public string title, subtitle, lobby, identity, host, join, invitation, clipboard, copied, pinned, copyFailed;
    public string fireRole, waterRole, connect, retry, paste, rotate, paper, ready, unready, agreement;
    public string withdraw, lost, invalid, connecting, refresh, frozen, saved, continueStory, replay;
    public string end, hold, close, wait, skip, fireName, waterName, together, hints, rescue, injured;
    public string pause, resume, goHome, recovery, far, flame, water, thisPlayer, saveFault;
    public string fall, dry, wave, timed, waitHelp, complete, leaf, treasured, joinHint, after, begin;
    public float speed, radius, reunion, rescueReach, rescueWindow, rescueHold, charLimit, cool;
    public float speechTime, jumpDuration, jumpHeight, endTime, retryTime, warm, fade, freeze, timeout, hz;
    public float wetDelay, barkDry, lightDelay, frameLimit, sprayAt, alarmAt, shieldTime, entryTime;
    public Vector2 pier, bounds, spawn;
    public float back, stick;

    public static TandemBook Read()
    {
        var data = Resources.Load<TextAsset>("TandemZh");
        if (!data) throw new InvalidOperationException("Missing tandem chapter book");
        var book = JsonUtility.FromJson<TandemBook>(data.text);
        if (book?.chapters?.Length != 4 || book.looks == null || book.looks.Length < 6 || book.looks.Length > PaperCast.Readers.Length + 1 ||
            book.endings?.Length != 3 || book.meals?.Length != 2 || book.rescueLines?.Length != 6 ||
            book.alerts?.Length != 4 || book.ink?.Length != 5 || book.hz is < 10 or > 60 || book.speed <= 0 || book.radius <= 0 ||
            book.freeze <= 0 || book.timeout <= book.freeze || book.rescueWindow <= book.rescueHold ||
            book.frameLimit <= 0 || book.endTime <= 0 || book.speechTime <= 0 || book.jumpDuration <= 0 ||
            book.stick is <= 0 or > 1 ||
            book.sprayAt is <= 0 or >= 1 || book.alarmAt is <= 0 or >= 1 || book.shieldTime is <= 0 or > .5f)
            throw new FormatException("Incomplete tandem book");
        // Use the same names as the reader card, preserving the stage-only swan.
        Array.Resize(ref book.looks, PaperCast.Readers.Length + 1);
        foreach (var reader in PaperCast.Readers)
            book.looks[PaperCast.Skin(reader)] = Edition.Text.models[(int)reader];
        int[] counts = { 3, 4, 3, 3 };
        for (int c = 0; c < counts.Length; c++)
        {
            var page = book.chapters[c];
            if (page?.beats?.Length != counts[c] || page.dialogue?.Length != 4 || page.scale <= 0 || page.pitch <= 0 ||
                page.backdrop is < 0 or > 10) throw new FormatException("Incomplete two-player chapter");
            foreach (var beat in page.beats)
                if (beat.hold <= 0 || beat.attack < 0 || beat.cue is < -1 or > 2 ||
                    beat.handoff && (!book.InBounds(beat.relay) || Vector2.Distance(beat.relay, c == 2 ? beat.left : beat.right) <= 2 * book.radius) ||
                    !book.InBounds(beat.left) || !book.InBounds(beat.right))
                    throw new FormatException("Invalid tandem cue");
            foreach (var speech in page.dialogue) Check(speech);
        }
        foreach (var speech in book.rescueLines) Check(speech);
        return book;
    }

    bool InBounds(Vector2 mark) => Mathf.Abs(mark.x) <= bounds.x && mark.y >= back && mark.y <= bounds.y;
    static void Check(Script script)
    {
        if (script?.lines == null || script.lines.Length == 0 ||
            Array.Exists(script.lines, s => string.IsNullOrWhiteSpace(s) || s[0] is not ('+' or '-')))
            throw new FormatException("Missing tandem lines or speakers");
    }
    public string[] Lines(TandemScene scene) => scene.speech < 4 ?
        chapters[scene.chapter].dialogue[scene.speech].lines : rescueLines[scene.speech - 4].lines;
}

[Serializable]
public sealed class TandemRecord
{
    [NonSerialized] internal bool recovered;
    public int edition = 1, chapter, supper, bookmark;
    public bool leaf, complete;

    static bool Read(string slot, out TandemRecord result)
    {
        result = null;
        if (!LocalRecords.HasKey(slot)) return false;
        try
        {
            result = JsonUtility.FromJson<TandemRecord>(LocalRecords.GetString(slot));
            return result != null && result.edition == 1 && result.chapter is >= 0 and < 4 && result.bookmark is 0 or 1 && result.supper is >= 0 and <= 3 && (!result.complete || result.chapter == 3);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("An unreadable tandem record was left intact");
            return false;
        }
    }
    public static TandemRecord Load(string slot)
    {
        if (Read(slot, out var saved)) return saved;
        if (!Read(slot + ".previous", out saved)) saved = new TandemRecord();
        saved.recovered = LocalRecords.HasKey(slot);
        return saved;
    }
    public void Save(string slot)
    {
        if (LocalRecords.HasKey(slot))
        {
            string backup = Read(slot, out _) ? ".previous" : ".unreadable";
            LocalRecords.SetString(slot + backup, LocalRecords.GetString(slot));
        }
        LocalRecords.SetString(slot, JsonUtility.ToJson(this));
        LocalRecords.Save();
    }
}
