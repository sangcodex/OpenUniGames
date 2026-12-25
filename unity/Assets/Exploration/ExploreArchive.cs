using System;
using UnityEngine;

// Never marshal a letter into a walk. The prefix belongs to the existing local profile.
internal sealed class ExploreArchive
{
    [Serializable]
    internal sealed class Entry
    {
        public int version, edition, lens, season, weather;
        public SkyTheme theme;
        public bool night, hasMusic, music, shuffled;
        public Vector3 position;
        public int[] finds, lamps;
        public ExploreTrailData trail;
        public ExploreVoyage.Entry passage;
    }

    const int Version = 2;
    readonly string key;
    readonly int walkingEdition;
    string previous;
    public bool Recovered { get; private set; }
    public bool Damaged { get; private set; }
    public Entry Last { get; private set; }

    public ExploreArchive(string prefix)
    {
        walkingEdition=CampusAtlas.Current.edition;
        key = prefix + "Foldbook.Exploration.1";
        Last = Read(key);
        Damaged = Last == null && LocalRecords.HasKey(key);
        if (Last == null)
        {
            Last = Read(key + ".previous");
            Recovered = Last != null;
        }
    }

    Entry Read(string slot)
    {
        if (!LocalRecords.HasKey(slot)) return null;
        string raw = LocalRecords.GetString(slot);
        Entry item;
        try { item = JsonUtility.FromJson<Entry>(raw); }
        catch (ArgumentException)
        {
            Debug.LogWarning("Malformed exploration archive. Preserving the original entry.");
            return null;
        }
        if(item==null || item.version<1 || item.version>Version || item.edition<1 || item.edition>walkingEdition)
            return null;
        // Two edition-four printings differ at East Gate. Re-seat valid older tracks before loading.
        if (item.lens is <0 or >2 || item.trail==null || !item.trail.IsValid(legacy:true) ||
            item.version>=2 && (item.season is <0 or >3 || item.weather is <0 or >4) ||
            !float.IsFinite(item.position.x) || !float.IsFinite(item.position.y) || !float.IsFinite(item.position.z) ||
            item.finds == null || item.lamps == null ||
            !Array.TrueForAll(item.finds, n => n >= 0) || !Array.TrueForAll(item.lamps, n => n >= 0))
            return null;

        previous = raw;
        return item;
    }

    public bool Store(ExploreTrail trail, ExploreClimate climate, int lens, ExploreDay day, bool music,
                      ExploreVoyage.Entry passage)
    {
        var entry = new Entry
        {
            version = Version,
            edition = CampusAtlas.Current.edition,
            position = trail.Position,
            lens = lens, theme = day.theme, night = day.night, season=day.season, weather=(int)day.weather,
            shuffled=day.shuffled, hasMusic = true, music = music,
            finds = climate.Finds, lamps = climate.Lamps, trail = trail.Data, passage = passage
        };
        string json = JsonUtility.ToJson(entry);
        if (!Damaged && !Recovered && json == previous) return true;
        try
        {
            if(Last!=null && (Last.edition<walkingEdition||Last.version<Version||!Last.trail.IsValid()) && previous!=null &&
                !LocalRecords.HasKey(key+".beforeSurvey"))
                LocalRecords.SetString(key+".beforeSurvey",previous);
            if (Damaged) LocalRecords.SetString(key + ".unreadable", LocalRecords.GetString(key));
            if (previous != null && json != previous) LocalRecords.SetString(key + ".previous", previous);
            LocalRecords.SetString(key, json);
            LocalRecords.Save();
        }
        catch (PlayerPrefsException error)
        {
            Debug.LogWarning("Could not save the exploration archive. " + error.Message);
            return false;
        }
        previous = json;
        Damaged = Recovered = false;
        Last = entry;
        return true;
    }
}
