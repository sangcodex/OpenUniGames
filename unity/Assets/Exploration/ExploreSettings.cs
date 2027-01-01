using System;
using UnityEngine;

// Only the exploration controller consumes these resources. Validate once before taking control.
[Serializable]
internal sealed class ExploreSettings
{
    [Serializable]
    internal struct Lens
    {
        public float angle, height, behind;
        public bool Valid => angle is > 0 and < 100 && Positive(height, behind);
    }

    public float trimRange, walk, run, stroll, maxStep, footfall, saveDelay, notice, confirm, cursorPulse;
    public float lookTime, focusTime, lensTime, horizon, lead, aperture;
    public Lens[] views;
    public Lens interior;

    static bool Positive(params float[] numbers) =>
        Array.TrueForAll(numbers, value => value > 0 && float.IsFinite(value));

    internal void Check()
    {
        if (!Positive(trimRange, walk, run, stroll, maxStep, footfall, saveDelay, notice, confirm, cursorPulse,
                      lookTime, focusTime, lensTime, horizon, lead, aperture)
            || walk <= stroll || walk >= run || maxStep > 1 || aperture > 1
            || views?.Length != 3 || !Array.TrueForAll(views, lens => lens.Valid) || !interior.Valid)
            throw new FormatException("Invalid walking or lens values in ExploreTuning.");
    }
}

[Serializable]
internal sealed class ExploreWords
{
    public string cameraHelp, avenue, east, west, water, musicOn, musicOff, adjusted, index, sheet, locate, browse, manual, journal, nextPage, lastPage;
    public string start, again, replace, damaged, restored, saveIssue, saving, leave, returning, pause, pausedHelp;
    public string map, early, route, flyRoute, landingPin, north, here, pocket, lit, lamp, pieces, glimmer, picked, pick, light;
    public string blocked, lost, auto, toward, controls, walking, guidance, fold, run, stroll, day, night;
    public string[] seasons, sites, views, finds;
    public string hop, touchHop, aimHop, touchAim, catchHop, waitHop, replyHop, skimHop, backHop, shoreHop, touchShore, landFirst;
    [Serializable] internal sealed class Note { public string front, back; }
    public Note homeNote;
    public Note[] frogNotes;

    internal void Check()
    {
        bool Invalid(Note note) => string.IsNullOrWhiteSpace(note?.front) || string.IsNullOrWhiteSpace(note.back);
        if (seasons?.Length != Paper.Season.Length || sites?.Length != Campus.Names.Length
            || views?.Length != 3 || finds?.Length != 9 || frogNotes?.Length != CampusAtlas.Current.site.Length
            || Invalid(homeNote) || Array.Exists(frogNotes, Invalid))
            throw new FormatException("Invalid exploration labels in ExploreZh.");
    }
}
