using System;
using System.Collections.Generic;
using UnityEngine;

// A visit has no Letter.Mail, bookmark stage or Memory index. A changed
// printing can be located by a nearby sign and the offset from its door.
internal sealed class CampusArchive
{
    [Serializable]
    internal sealed class Page
    {
        public string campus, anchor;
        public int edition, lens;
        public bool audio, night;
        public SkyTheme theme;
        internal SkyTheme Theme
        {
            get => ExploreSky.Restore(theme,night);
            set { theme=value; night=value.IsNight(); }
        }
        public float bearing, zoom;
        public Vector3 position, offset;
        public List<string> seen, stamps;
        public List<string> accepted, completed, floors;
        public List<Vector3> trail;
        public ExploreVoyage.Entry passage;
    }

    readonly string slot, previous;
    readonly CampusSheet sheet;
    readonly CampusWalk spec;
    readonly bool fresh;
    internal readonly Page Data;
    internal bool Recovered { get; private set; }
    internal bool Damaged => Recovered && fresh;
    internal int Count => Data.stamps.Count;
    internal bool Has(string id) => Data.stamps.Contains(id);
    internal bool Visited(string id) => Data.seen.Contains(id);

    internal CampusArchive(CampusSheet sheet, CampusWalk spec)
    {
        this.sheet = sheet;
        this.spec = spec;
        slot = LocalRecords.Prefix+"Foldbook."+sheet.name+".1";
        previous = slot+".previous";
        Data = Load(slot);
        if (Data == null)
        {
            Recovered = LocalRecords.HasKey(slot);
            Data = Load(previous);
        }
        if (Data == null)
        {
            fresh = true;
            Data = new Page {
                campus=sheet.name, edition=sheet.edition, position=sheet.Start,
                bearing=sheet.entry[2], zoom=1, audio=true, seen=new(), stamps=new(), trail=new()
            };
        }
        // Earlier pages had stamps only. Keep them and open a fresh activity list.
        Data.accepted ??= new();
        Data.completed ??= new();
        Data.floors ??= new();
        if (sheet.directory!=null)
        {
            bool Unknown(string id) => !Array.Exists(sheet.directory.streets.events,a=>a.id==id);
            Data.completed.RemoveAll(Unknown);
            Data.accepted.RemoveAll(id=>Unknown(id) || Data.completed.Contains(id));
        }
        if (sheet.guide!=null)
        {
            bool Unknown(string id) => !Array.Exists(sheet.guide.stops,a=>a.key==id);
            Data.completed.RemoveAll(Unknown);
            Data.accepted.RemoveAll(id=>Unknown(id) || Data.completed.Contains(id));
        }
    }

    static bool Finite(Vector3 point) =>
        float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);

    Page Load(string key)
    {
        if (!LocalRecords.HasKey(key)) return null;
        try
        {
            var p = JsonUtility.FromJson<Page>(LocalRecords.GetString(key));
            if (p == null || p.campus != sheet.name || p.edition <= 0 ||
                p.stamps == null || p.seen == null || p.trail == null ||
                p.lens is < 0 or > 2 || !float.IsFinite(p.bearing) || !(p.zoom>=.6f && p.zoom<=1.6f))
                return null;
            if (!Finite(p.position) || p.edition != sheet.edition || !sheet.border.Contains(p.position))
            {
                var site = Array.Find(sheet.sites,s=>s.id == p.anchor);
                p.position = site != null && Finite(p.offset) && p.offset.sqrMagnitude < 900
                    ? site.Door + site.rotation*p.offset : sheet.Start;
                if (!sheet.border.Contains(p.position)) p.position=sheet.Start;
                p.passage = null;
                Recovered = true;
            }
            p.Theme=ExploreSky.Restore(p.theme,p.night);
            p.trail.RemoveAll(at=>!Finite(at) || !sheet.border.Contains(at));
            return p;
        }
        catch (ArgumentException) { return null; }
    }

    internal bool Record(Vector3 here)
    {
        var list = Data.trail;
        if (list.Count > 0 && (list[^1]-here).sqrMagnitude < spec.record*spec.record) return false;
        list.Add(here);
        if (list.Count > spec.history) list.RemoveRange(0,list.Count-spec.history);
        return true;
    }

    internal bool Store(Vector3 position, ExploreVoyage.Entry passage)
    {
        if (!Finite(position) || !sheet.border.Contains(position)) return false;
        float best=float.PositiveInfinity;
        foreach (var site in sheet.sites)
        {
            float d=(position-site.Door).sqrMagnitude;
            if (d >= best) continue;
            best=d;
            Data.anchor=site.id;
            Data.offset=Quaternion.Inverse(site.rotation)*(position-site.Door);
        }
        Data.position=position;
        Data.edition=sheet.edition;
        Data.passage=passage;
        try
        {
            string json=JsonUtility.ToJson(Data);
            if(Recovered && LocalRecords.HasKey(slot)) LocalRecords.SetString(slot+".unreadable",LocalRecords.GetString(slot));
            if (LocalRecords.HasKey(slot) && !Recovered)
                LocalRecords.SetString(previous,LocalRecords.GetString(slot));
            else if (fresh && !LocalRecords.HasKey(previous))
                LocalRecords.SetString(previous,json);
            LocalRecords.SetString(slot,json);
            LocalRecords.Save();
            Recovered=false;
            return true;
        }
        catch (PlayerPrefsException) { return false; }
    }
}
