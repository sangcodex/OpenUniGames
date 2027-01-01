using System;
using UnityEngine;

[Serializable]
internal sealed class KiteWords
{
    public string title, close, hold, resume, paused, back, again, hint, undo, next, previous;
    public string[] tabs, winds, missions, letters, reactions, walk;
    public string flyKeys, flyTouch, post, snip, newWind, sketch;
    public string[] titles, notes, rules;
    public string printed, foldKeys, foldTouch, turns, blank, blocked, stranded, ink, hintMark;
    public string rim, dye, tools, template, tryIt, show, stow, print, copy, save, failed, cutKeys, cutTouch, repair, worn;
    [Serializable] internal sealed class Note { public string site, text; }
    public Note[] memories;
    public string[] punches;
    internal string Memory(string site)
    {
        foreach (var note in memories) if (note.site == site) return note.text;
        return walk[2];
    }

    internal static KiteWords Read()
    {
        var text = Resources.Load<TextAsset>("KiteClubZh");
        var w = text ? JsonUtility.FromJson<KiteWords>(text.text) : null;
        if (w?.tabs?.Length != 3 || w.titles?.Length != InkFold.Book.Length || w.notes?.Length != InkFold.Book.Length ||
            w.rules?.Length != InkFold.Book.Length || w.punches?.Length != 4 || w.missions?.Length != 4 ||
            w.winds?.Length != 4 || w.letters?.Length != 4 || w.reactions?.Length != 4 || w.walk?.Length != 3 || w.memories == null)
            throw new FormatException("Check the kite club text");
        return w;
    }
}
