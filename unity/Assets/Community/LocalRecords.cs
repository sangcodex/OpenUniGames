using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Existing game modes keep their original keys and validators. Each key lives
// in its own file. Migration receipts live outside the map directories.
internal static class LocalRecords
{
    internal static readonly string Prefix = Profile();
    static readonly Dictionary<string,string> pending = new();
    static readonly HashSet<string> checkedLegacy = new();
    static string folder;
    static string SaveParent
    {
        get
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library","Application Support");
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#else
            return Application.persistentDataPath;
#endif
        }
    }
    internal static string Root => folder ??= Path.Combine(
        SaveParent, "OrigamiCampus",
        Prefix.Length == 0 ? "Player" : Prefix.TrimEnd('.'));

    static string Profile()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args,"-foldprofile");
        if (i < 0) return "";
        if (++i >= args.Length || args[i].Length is 0 or > 40 || !Array.TrueForAll(args[i].ToCharArray(), char.IsLetterOrDigit))
            throw new ArgumentException("Use an alphanumeric profile name.");
        return "Foldbook.QA." + args[i] + ".";
    }

    internal static void Write(string destination, string raw)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        string tmp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var bytes = Encoding.UTF8.GetBytes(raw);
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(destination)) File.Replace(tmp,destination,null);
            else File.Move(tmp,destination);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    static string FileFor(string key)
    {
        if (!key.StartsWith(Prefix+"Foldbook.",StringComparison.Ordinal) || key.Length > 200 ||
            key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || key.Contains('/') || key.Contains('\\'))
            throw new ArgumentException("Invalid or unscoped record key");
        string id = key.Substring(Prefix.Length);
        string mode=ModeFor(id);
        string group=mode!=null ? "Maps/"+mode+"/"+CampusServices.Scope : "Settings";
        return Path.Combine(Root,group,id+".json");
    }

    static string ModeFor(string id)
    {
        if(id.StartsWith("Foldbook.Exploration.") || id.StartsWith("Foldbook.Library.") || id.StartsWith("Foldbook.Supper.") || id.StartsWith("Foldbook.Mascots.") || id.StartsWith("Foldbook.Slips.")) return "Explore";
        for(int i=1;i<CampusDoor.Scenes.Count;i++)
            if (id.StartsWith("Foldbook."+CampusDoor.Scenes[i]+".",StringComparison.Ordinal)) return "Explore";
        if(id.StartsWith("Foldbook.Inbox.") || id.StartsWith("Foldbook.Pair.") || id.StartsWith("Foldbook.Tandem.") || id.StartsWith("Foldbook.Visit."))return "Duo";
        return id.StartsWith("Foldbook.3") ? "Story" : null;
    }

    // Only read the retired parallel slot when there is no matching campus record.
    static string LegacyFile(string key,string mode)
    {
        string id=key.Substring(Prefix.Length);
        if(mode!=null)
        {
            var old=Path.Combine(Root,"Maps",mode,"paper","lake",id+".json");
            if(File.Exists(old))return old;
        }
        return PriorFile(key);
    }

    static string PriorFile(string key)
    {
        string id=key.Substring(Prefix.Length);
        string group=id.StartsWith("Foldbook.Inbox.") ? "Letters" : ModeFor(id)!=null && ModeFor(id)!="Explore" ? "Story" :
            id.StartsWith("Foldbook.Jiaogong.") ? "Maps/Grove" :
            id.StartsWith("Foldbook.Tonglu.") ? "Maps/Valley" : "Maps/Lake";
        return Path.Combine(Root,group,id+".json");
    }

    internal static bool EarlierProgress
    {
        get
        {
            foreach(var id in new[]{"Foldbook.3.Atlas","Foldbook.3","Foldbook.Pair.1.Atlas","Foldbook.Pair.1",
                "Foldbook.Tandem.1","Foldbook.Exploration.1","Foldbook.Tonglu.1","Foldbook.Jiaogong.1"})
            {
                string key=Prefix+id;
                if(File.Exists(LegacyFile(key,ModeFor(id))) || LegacyRecords.Read(key)!=null)return true;
            }
            return false;
        }
    }

    internal static void RestoreOptions(CampusServices.Service service,ref ExploreDay day,ref int lens,ref bool sound)
    {
        bool lake=service.scene=="Xiasha";
        string key="Foldbook."+(lake?"Exploration":service.scene)+".1";
        string file=Path.Combine(Root,"Maps","Explore",service.Scope,key+".json");
        try
        {
            string raw=File.Exists(file)?File.ReadAllText(file):null;
            if(raw==null && service.schoolId=="zjs" &&
                !File.Exists(Path.Combine(Root,"Imported",service.Scope,key+".json.done")))
            {
                string prior=LegacyFile(Prefix+key,"Explore");
                raw=File.Exists(prior)?File.ReadAllText(prior):LegacyRecords.Read(Prefix+key);
            }
            if(raw==null)return;
            if(lake)
            {
                var entry=JsonUtility.FromJson<ExploreArchive.Entry>(raw);
                if(entry!=null && entry.version==2 && entry.season is >=0 and <=3 && entry.weather is >=0 and <=4)
                    day=ExploreDay.From(entry);
                day.shuffled=false;
                return;
            }
            var page=JsonUtility.FromJson<CampusArchive.Page>(raw);
            if(page==null||page.campus!=service.scene||page.lens is <0 or >2)return;
            day.night=page.night;
            lens=page.lens;
            sound=page.audio;
        }
        catch(Exception e) when(e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot preview saved preferences: "+e.Message);
        }
    }

    static string Locate(string key)
    {
        string file = FileFor(key);
        if (File.Exists(file)) return file;
        string id=key.Substring(Prefix.Length);
        bool scoped=ModeFor(id)!=null;
        string former=id.StartsWith("Foldbook.Jiaogong.") ? "zjs/grove" :
            id.StartsWith("Foldbook.Tonglu.") ? "zjs/valley" : "zjs/xiasha";
        if(scoped && CampusServices.Scope!=former)return file;
        string receipt = Path.Combine(Root,"Imported",scoped ? former : "common",Path.GetFileName(file)+".done");
        if (!checkedLegacy.Add(key) || File.Exists(receipt)) return file;
        string prior=LegacyFile(key,ModeFor(id));
        var raw=scoped && File.Exists(prior) ? File.ReadAllText(prior) : LegacyRecords.Read(key);
        if (raw == null) return file;
        try
        {
            // Import the companion backup before marking the first import complete.
            // Otherwise removing a map later could restore its older legacy position.
            if (!key.EndsWith(".previous",StringComparison.Ordinal) &&
                (key.Contains("Foldbook.Exploration.") || key.Contains("Foldbook.Jiaogong.") ||
                 key.Contains("Foldbook.Tonglu."))) Locate(key+".previous");
            Write(file,raw);
            Write(receipt,"1");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            checkedLegacy.Remove(key);
            Debug.LogWarning("Legacy record remains intact. Import failed: " + e.Message);
        }
        return file;
    }

    internal static bool HasKey(string key) => pending.ContainsKey(FileFor(key)) || File.Exists(Locate(key));
    internal static string GetString(string key,string fallback = "")
    {
        if (pending.TryGetValue(FileFor(key),out var raw)) return raw;
        string file = Locate(key);
        return File.Exists(file) ? File.ReadAllText(file) : fallback;
    }
    internal static int GetInt(string key,int fallback = 0) =>
        int.TryParse(GetString(key),out int n) ? n : fallback;
    internal static void SetString(string key,string value) => pending[FileFor(key)] = value;
    internal static void SetInt(string key,int value) => SetString(key,value.ToString());
    internal static void Save()
    {
        try
        {
            foreach (var pair in pending) Write(pair.Key,pair.Value);
            pending.Clear();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            pending.Clear();
            throw new PlayerPrefsException("Could not save local record: " + e.Message);
        }
    }
}
