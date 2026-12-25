using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

internal enum CampusMode { Explore, Duo, Story }

// A local pack supplies the content layer of a saved scene. Identity,
// transforms, door colliders and traversable surfaces remain in the template.
internal static class CampusServices
{
    [Serializable] internal sealed class Service
    {
        public string id, schoolId, school, campus, scene, repository, branch, path, maintenance;
        public string[] modes;
        public string description, highlights, art;
        public bool download;
        public int region, since;
        internal string Name => school+" · "+campus;
        internal string Scope => schoolId+"/"+id;
        internal bool Allows(CampusMode mode) => !string.IsNullOrEmpty(scene) && Array.IndexOf(modes,mode.ToString())>=0;
    }
    [Serializable] internal sealed class Catalog
    {
        public int schema, revision, installTimeout;
        public string deliveryUrl;
        public string repository, defaultBranch;
        public Service[] services;
    }
    [Serializable] sealed class Pack
    {
        public int schema, edition;
        public string service, branch, scene;
        public Caption[] sites;
        public string[] landmarks;
    }
    [Serializable] sealed class Caption { public string id, title, caption, note; }

    // Local text corrections remain separate from the versioned scene cache.
    internal interface IPackSource
    {
        string Load(Service service);
    }

    sealed class InstalledPacks : IPackSource
    {
        public string Load(Service service)
        {
            string file=Path.Combine(Folder,service.path);
            return File.Exists(file) ? Read(file) : null;
        }
    }

    internal static IPackSource Source { get; set; } = new InstalledPacks();
    internal static Service Active {get; private set;}
    internal static string Scope => Active?.Scope ?? "zjs/xiasha";
    internal static string[] Landmarks {get; private set;}
    internal static int Count => catalog.services.Length;
    static string[] pendingNames;
    static Service scheduled;
    static Catalog catalog, stock;
    static bool useStock;

    static string Bundled(Service service)
    {
        string path="Services/"+Path.ChangeExtension(service.path,null);
        var text=Resources.Load<TextAsset>(path);
        if(!text)throw new InvalidDataException("Missing built-in map pack: "+path);
        return text.text;
    }

    internal static void Schedule(int index) => scheduled=index<0 ? null : useStock && index==0 ? stock.services[0] : At(index);
    internal static void Reopen()
    {
        scheduled=Active;
        pendingNames=Landmarks;
    }
    internal static void Arrive(string scene)
    {
        if(scheduled!=null && scheduled.scene!=scene) throw new InvalidDataException("Mismatched map");
        CampusPackages.Arrived(scene);
        Active=scheduled;
        // Opening a visiting scene directly in the editor bypasses the picker.
        // Its autosave still belongs to that school's own map directory.
        if(Active==null && scene!="Xiasha")
        {
            if(stock==null) Refresh();
            Active=Array.Find(stock.services,s=>s.scene==scene);
        }
        scheduled=null;
        Landmarks=scene=="Xiasha" && Active!=null ? pendingNames : null;
        pendingNames=null;
        if(Active!=null)Debug.Log("Entered campus "+Active.Scope+" in "+CampusDoor.Mode);
        CampusTickets.RecordArrival(scene);
    }

    internal static void ClearNotice() => Notice=null;
    static CampusSheet pending;
    static string Folder => Path.Combine(LocalRecords.Root,"Services");
    internal static string Notice { get; private set; }
    internal static Service At(int slot)
    {
        if (catalog==null) Refresh();
        return catalog.services[slot];
    }
    internal static int InitialSelection
    {
        get
        {
            for (int i=0;i<Count;i++)
                if (At(i).id==DesktopPlatform.RequestedService) return i;
            return 0;
        }
    }

    static string Read(string file)
    {
        if (new FileInfo(file).Length > 1024*1024) throw new InvalidDataException("Content file too large");
        return File.ReadAllText(file);
    }

    static Catalog Parse(string json)
    {
        var c=JsonUtility.FromJson<Catalog>(json);
        if (c==null || c.schema!=3 || c.services==null || c.services.Length is <1 or >32 || string.IsNullOrWhiteSpace(c.defaultBranch))
            throw new InvalidDataException("Incomplete service catalog");
        var ids=new HashSet<string>();
        var groups=new Dictionary<string,Service>();
        for(int i=0;i<c.services.Length;i++)
        {
            var s=c.services[i];
            if (s==null || s.region is <0 or >1 || s.modes==null ||
                !Regex.IsMatch(s.schoolId??"",@"\A[a-z0-9-]{1,24}\z") ||
                (!string.IsNullOrEmpty(s.scene) && !CampusDoor.Scenes.Contains(s.scene)) ||
                (s.scene!="Xiasha" && Array.Exists(s.modes,m=>m!="Explore")) ||
                (i==0 && (s.id!="xiasha" || s.schoolId!="zjs" || s.region!=0 || s.scene!="Xiasha" ||
                    !s.Allows(CampusMode.Explore) || !s.Allows(CampusMode.Story) || !s.Allows(CampusMode.Duo))) || !ids.Add(s.id) || !Regex.IsMatch(s.id??"",@"\A[a-z0-9-]{1,24}\z") ||
                !Text(s.school,15) || !Text(s.campus,12) || !Text(s.maintenance,42)) throw new InvalidDataException("Invalid map entry");
            if(groups.TryGetValue(s.schoolId,out var group) && (s.region!=group.region || s.school!=group.school))
                throw new InvalidDataException("Inconsistent university labels");
            groups[s.schoolId]=s;
            if (string.IsNullOrWhiteSpace(s.repository)) s.repository=c.repository;
            if (string.IsNullOrWhiteSpace(s.branch)) s.branch=c.defaultBranch;
            if (!Regex.IsMatch(s.repository??"",@"\Ahttps://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+\z") ||
                !Text(s.repository,65) || !Text(s.branch,52) || s.branch.Contains("..") ||
                (!Regex.IsMatch(s.path??"",@"\A(?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.json\z") || s.path.Length>60))
                throw new InvalidDataException("Invalid service source");
        }
        return c;
    }

    internal static void Refresh()
    {
        Notice=null;
        string template=Resources.Load<TextAsset>("ServiceCatalogZh").text;
        catalog=stock=Parse(template);
        useStock=false;
        CampusPackages.Configure(stock);
        try
        {
            Directory.CreateDirectory(Path.Combine(Folder,"Staging"));
            var marker=Path.Combine(Folder,"installed-v3");
            var file=Path.Combine(Folder,"catalog-v3.json");
            if (!File.Exists(file) && !File.Exists(marker)) LocalRecords.Write(file,template);
            var local=Parse(Read(file));
            // Older v3 catalogs predate the revision field. Overlay only newly
            // shipped campuses, preserving the user's file, order and overrides.
            var entries=new List<Service>(local.services);
            foreach (var s in stock.services)
            {
                if (s.since<=local.revision || entries.Count==32 || entries.Exists(e=>
                    e.id==s.id || string.Equals(e.path,s.path,StringComparison.OrdinalIgnoreCase) ||
                    e.schoolId==s.schoolId && (e.school!=s.school || e.region!=s.region))) continue;
                entries.Add(s);
            }
            foreach(var entry in entries)
            {
                var original=Array.Find(stock.services,s=>s.scene==entry.scene);
                if(original==null)continue;
                entry.download=original.download;
                entry.description=original.description;
                entry.highlights=original.highlights;
                entry.art=original.art;
            }
            local.services=entries.ToArray();
            // The old installed-v3 marker contained "1". Install each new pack
            // once. Removing an installed pack must still surface a missing file.
            int installed=-1;
            if (File.Exists(marker) && (!int.TryParse(Read(marker),out installed) || installed<1))
                installed=1;
            if (installed<stock.revision)
            {
                foreach (var s in stock.services)
                {
                    if (s.since<=installed || !entries.Exists(e=>e.Scope==s.Scope && e.scene==s.scene &&
                        e.path==s.path && e.branch==s.branch && e.repository==s.repository)) continue;
                    var target=Path.Combine(Folder,s.path);
                    if (!File.Exists(target)) LocalRecords.Write(target,Bundled(s));
                }
                LocalRecords.Write(marker,stock.revision.ToString());
            }
            catalog=local;
        }
        catch(Exception error) when (ContentError(error))
        {
            Notice=Edition.Text.badCatalog;
            Debug.LogWarning("Using built-in catalog: "+error.Message);
        }
    }

    static bool ContentError(Exception e) => e is IOException or UnauthorizedAccessException or
        InvalidDataException or ArgumentException or FormatException;
    static bool Text(string text,int limit) => !string.IsNullOrWhiteSpace(text) && text.Length<=limit &&
        !Regex.IsMatch(text,@"[<>\p{Cc}]");

    internal static bool Select(int slot,bool builtIn=false)
    {
        Notice=null;
        pending=null;
        pendingNames=null;
        useStock=builtIn && slot==0;
        var service=useStock ? stock.services[0] : At(slot);
        try
        {
            string raw=useStock ? Bundled(service) : Source.Load(service);
            if (raw==null) { Notice=Edition.Text.absent; return false; }
            var pack=JsonUtility.FromJson<Pack>(raw);
            if (pack==null || pack.schema!=1 || pack.service!=service.id || pack.scene!=service.scene ||
                string.IsNullOrWhiteSpace(pack.branch)) throw new InvalidDataException("Incompatible pack");
            if (pack.branch!=service.branch) { Notice=Edition.Text.mismatch; return false; }
            if (service.scene=="Xiasha")
            {
                if (pack.edition!=4 || pack.landmarks?.Length!=12 || !Array.TrueForAll(pack.landmarks,t=>Text(t,24)))
                    throw new InvalidDataException("Incomplete story landmarks");
                pendingNames=pack.landmarks;
                Debug.Log("Loaded map pack "+service.id+" (12 landmarks)");
                return true;
            }
            var sheet=CampusSheet.Read(service.scene);
            if (pack.edition!=sheet.edition || pack.sites?.Length!=sheet.sites.Length)
                throw new InvalidDataException("Check the map edition and site count");
            var byId=new Dictionary<string,Caption>();
            foreach (var entry in pack.sites)
            {
                if (entry==null || !Text(entry.id,64) || !Text(entry.title,32) ||
                    !string.IsNullOrEmpty(entry.caption) && !Text(entry.caption,32))
                    throw new InvalidDataException("Invalid site data");
                byId.Add(entry.id,entry);
            }
            foreach (var site in sheet.sites)
            {
                if (!byId.TryGetValue(site.id,out var entry) ||
                    (site.Collectible ? !Text(entry.note,120) : !string.IsNullOrEmpty(entry.note)))
                    throw new InvalidDataException("Incompatible site: "+site.id);
                site.title=entry.title;
                site.caption=entry.caption;
                site.note=entry.note;
            }
            sheet.title=service.campus;
            pending=sheet;
            Debug.Log("Loaded map pack "+service.id+" ("+sheet.sites.Length+" sites)");
            return true;
        }
        catch(Exception error) when (ContentError(error))
        {
            Notice=Edition.Text.corrupt;
            Debug.LogWarning("Content rejected: "+error.Message);
            return false;
        }
    }

    internal static CampusSheet Take(string scene)
    {
        var sheet=pending;
        pending=null;
        return sheet!=null && sheet.name==scene ? sheet : CampusSheet.Read(scene);
    }
}
