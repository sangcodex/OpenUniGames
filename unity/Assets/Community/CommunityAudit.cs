#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

// Batch only. An unused, explicit QA profile is mandatory for this test.
public partial class Letter
{
    public static void CheckCommunity()
    {
        string prefix=LocalRecords.Prefix;
        string root=LocalRecords.Root;
        if (!Application.isBatchMode || !prefix.StartsWith("Foldbook.QA.OCCheck",StringComparison.Ordinal) ||
            Directory.Exists(root)) throw new InvalidOperationException("Use a new OCCheck profile");
        void Check(bool good,string test)
        {
            if (!good) throw new InvalidDataException("Community check failed: "+test);
            Debug.Log("COMMUNITY "+test+" passed");
        }

        string[] keys={prefix+FormerSolo,prefix+FormerPair,prefix+"Foldbook.Exploration.1",
            prefix+"Foldbook.Memory.1",prefix+"Foldbook.Tandem.1",prefix+"Foldbook.Exploration.1.previous"};
        foreach(string key in keys)
            if (PlayerPrefs.HasKey(key)) throw new InvalidOperationException("Test profile in use");
        var host=new GameObject("Community check");
        try
        {
            Check(MenuText.Text.day.Length==ExploreSky.Count,"sky theme labels");
            Check(ExploreDay.From(new ExploreArchive.Entry {version=2,night=true}).theme==SkyTheme.Night &&
                new CampusArchive.Page {night=true}.Theme==SkyTheme.Night,"legacy night skies");
            var skyPage=new CampusArchive.Page();
            for(int i=0;i<ExploreSky.Count;i++)
            {
                var restored=JsonUtility.FromJson<CampusArchive.Page>(JsonUtility.ToJson(skyPage));
                Check((int)restored.Theme==i && restored.night==restored.Theme.IsNight(),"sky save "+i);
                skyPage.Theme=restored.Theme.Next();
            }
            Check(skyPage.Theme==SkyTheme.Day,"sky cycle");
            var archived=Path.Combine(root,"Services","Packs","grove.json");
            LocalRecords.Write(archived,"previous edition");
            var pad=TouchText.Load();
            Check(TouchDeck.StickAxis(Vector2.one,pad.radius,pad.deadzone)==Vector2.zero &&
                TouchDeck.StickAxis(Vector2.up*pad.radius*2,pad.radius,pad.deadzone)==Vector2.up,"thumbstick limits");
            var viewport=new Rect(10,20,140,90);
            Check(PocketMap.Project(Vector3.zero,Vector3.zero,viewport,2)==viewport.center &&
                PocketMap.Project(Vector3.forward,Vector3.zero,viewport,2)==viewport.center-2*Vector2.up,"north-up map");
            Check(FlyleafText.Read().touchControls.Length==5,"touch guide");
            var look=new MouseLook();
            var eye=host.AddComponent<Camera>();
            eye.orthographic=true;
            float near=eye.nearClipPlane, fov=eye.fieldOfView;
            Check(!look.Switch(true,false) && look.Enabled,"C enters mouse view");
            look.Frame(eye,true,Vector3.zero,90);
            Check(look.AtEye && !eye.orthographic && eye.transform.forward.x>.99f,"perspective at eye level");
            Check(!look.Switch(false,true) && !look.Enabled,"V returns without advancing the lens");
            look.Frame(eye,true,Vector3.zero,90);
            Check(!look.AtEye && Mathf.Approximately(eye.nearClipPlane,near) && Mathf.Approximately(eye.fieldOfView,fov),
                "restore lens clipping and field of view");
            Check(look.Switch(false,true) && !look.Enabled,"next V cycles regular lenses");
            look.Switch(true,false);
            look.Frame(eye,false,Vector3.zero,0);
            Check(look.Enabled && !look.AtEye,"free look while riding");
            Check(!look.Switch(true,false) && !look.Enabled,"C returns to the previous view");
            foreach(var edges in new[]{new Rect(0,-120,1280,960),new Rect(0,0,1280,720),new Rect(-150,0,1580,720)})
            {
                var back=TouchPad.PuzzleBack(edges);
                Check(!back.Overlaps(new Rect(27,29,315,210)) && edges.Contains(back.min)
                    && edges.Contains(back.max),"puzzle header at "+edges.width+" x "+edges.height);
            }
            CampusServices.Refresh();
            Check(File.ReadAllText(archived)=="previous edition" && CampusServices.Select(1) &&
                CampusServices.At(0).schoolId==CampusServices.At(1).schoolId &&
                CampusServices.At(1).schoolId==CampusServices.At(2).schoolId,"isolated catalog upgrade");
            CampusServices.Schedule(0);
            CampusServices.Arrive("Xiasha");
            var story=host.AddComponent<Letter>();
            story.saveSpace=prefix;
            var trail=new ExploreTrailData {marks=new int[Campus.Names.Length]};
            trail.points.Add(new Mail().pos);
            var walk=new ExploreArchive.Entry {version=1,edition=CampusAtlas.Current.edition,position=trail.points[0],
                trail=trail,finds=new[]{7},lamps=Array.Empty<int>()};
            PlayerPrefs.SetString(keys[0],JsonUtility.ToJson(new Mail {stage=3,bridges=3,edition=walk.edition}));
            PlayerPrefs.SetString(keys[1],JsonUtility.ToJson(new Mail {stage=7,bridges=7,hasPartner=true,edition=walk.edition}));
            PlayerPrefs.SetString(keys[2],JsonUtility.ToJson(walk));
            PlayerPrefs.SetString(keys[3],"{}");
            PlayerPrefs.SetString(keys[4],JsonUtility.ToJson(new TandemRecord {chapter=2}));
            PlayerPrefs.SetString(keys[5],JsonUtility.ToJson(walk));
            Check(story.LoadTravel(false).stage==3 && story.LoadTravel(true).stage==7 &&
                new ExploreArchive(prefix).Last?.finds[0]==7 && TandemRecord.Load(keys[4]).chapter==2 &&
                LegacyRecords.Retired, "old solo, couple, exploration, tandem and retired notice");
            string limit=new string('x',Edition.Text.idLimit);
            Check(!PlayerProfile.Valid("") && !PlayerProfile.Valid(" ") && !PlayerProfile.Valid("id/other") &&
                !PlayerProfile.Valid(limit+"a") && PlayerProfile.Valid(limit) && PlayerProfile.Valid("Ab_2-x"),
                "ID boundaries and characters");
            Check(PlayerProfile.Current.Save("Sheet7",Figure.Cat,Gear.Scarf|Gear.Lantern) &&
                !PlayerProfile.Current.Save("Sheet7",Figure.Cat,(Gear)8),"ownership");
            string card=Path.Combine(root,"User","player.json");
            string before=File.ReadAllText(card);
            CampusServices.Schedule(1);
            CampusServices.Arrive("Jiaogong");
            Check(new ExploreArchive(prefix).Last==null && before==File.ReadAllText(card),"campus scope isolation");
            string grove=prefix+"Foldbook.Jiaogong.1";
            LocalRecords.SetString(grove,"scope-test");
            CampusServices.Schedule(0);
            CampusServices.Arrive("Xiasha");
            LocalRecords.Save();
            Check(story.LoadTravel(false).stage==3 && story.LoadTravel(true).stage==7 &&
                File.Exists(Path.Combine(root,"Maps","Explore","zjs","grove","Foldbook.Jiaogong.1.json")),
                "pending records remain scoped across scene changes");
            string oldPath=Path.Combine(root,"Maps","Story","paper","lake","Foldbook.3.Upgrade.json");
            LocalRecords.Write(oldPath,"retained");
            Check(LocalRecords.GetString(prefix+"Foldbook.3.Upgrade")=="retained" && File.Exists(oldPath),
                "previous parallel progress is copied on first access");
            string current=Path.Combine(root,"Maps","Story","zjs","xiasha","Foldbook.3.Protected.json");
            LocalRecords.Write(current,"newer");
            LocalRecords.Write(Path.Combine(Path.GetDirectoryName(oldPath),"Foldbook.3.Protected.json"),"earlier");
            Check(LocalRecords.GetString(prefix+"Foldbook.3.Protected")=="newer","current campus takes precedence");
            Check(Postbox.Local(System.Net.IPAddress.Loopback) && Postbox.Local(System.Net.IPAddress.Parse("192.168.1.2")) &&
                !Postbox.Local(System.Net.IPAddress.Parse("203.0.113.7")),"LAN address filter");
            CheckReaders(Check);
            Check(ExplorePass.Read().places.Length==6 &&
                ExploreFlightPlan.Read().speed.Length==6,"playable figures and travel list");
            string lake=Path.Combine(root,"Maps","Explore","zjs","xiasha");
            Directory.Move(lake,lake+"-removed");
            Check(new ExploreArchive(prefix).Last==null && PlayerPrefs.HasKey(keys[2]) && PlayerPrefs.HasKey(keys[5]) &&
                before==File.ReadAllText(card) && story.LoadTravel(true).stage==7,"map removal and legacy receipts");
            CampusServices.Refresh();
            Check(CampusServices.Count==CampusDoor.Scenes.Count && CampusServices.At(0).Allows(CampusMode.Duo) &&
                !CampusServices.At(2).Allows(CampusMode.Story),"shipped services");
            for (int i=0;i<CampusServices.Count;i++)
                Check(CampusServices.At(i).scene==CampusDoor.Scenes[i] && CampusServices.Select(i),
                    "load "+CampusDoor.Scenes[i]);
            var catalog=Path.Combine(root,"Services","catalog-v3.json");
            foreach (var school in CampusCatalog.Stock.services)
            {
                if (school.schoolId!="gdufe") continue;
                bool gz=school.scene=="GdufeGz";
                CheckLibraryCampus(root,catalog,Check,school.scene,school.since,school.Scope,
                    gz?"Books":"Library",gz?"RedWall":"EastArch",gz?"Qiaoxin":"StoneSpan");
            }
            CheckLibraryCampus(root,catalog,Check,CampusDoor.ScutGzic,4,"scut/scut-gzic","Stacks","Core","CoreBridge");
            CheckLibraryCampus(root,catalog,Check,CampusDoor.ScutDxc,11,"scut/scut-dxc","Library","Music","Crossing");
            CheckGdut(root,catalog,Check);
            CheckChenggong(root,catalog,Check);
            CheckLongdong(root,catalog,Check);
            CheckJieyang(root,catalog,Check);
            CheckDongfeng(root,catalog,Check);
            CheckDonglu(root,catalog,Check);
            string path=Path.Combine(root,"Services",CampusServices.At(0).path);
            string pack=File.ReadAllText(path);
            File.Move(path,path+".held");
            Check(!CampusServices.Select(0) && CampusServices.Notice==Edition.Text.absent && CampusServices.Select(0,true),"missing pack and fallback");
            LocalRecords.Write(path,"{");
            Check(!CampusServices.Select(0) && CampusServices.Notice==Edition.Text.corrupt && CampusServices.Select(0,true),"corrupt pack and fallback");
            LocalRecords.Write(path,pack.Replace(CampusServices.At(0).branch,"unrelated"));
            Check(!CampusServices.Select(0) && CampusServices.Notice==Edition.Text.mismatch && CampusServices.Select(0,true),"wrong branch and fallback");
            LocalRecords.Write(path,pack);
            LocalRecords.Write(catalog,"{}");
            CampusServices.Refresh();
            Check(CampusServices.Notice==Edition.Text.badCatalog && CampusServices.Select(0,true),"catalog recovery");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            foreach(string key in keys)PlayerPrefs.DeleteKey(key);
        }
    }

    static void CheckReaders(Action<bool,string> check)
    {
        var cast=PaperCast.Readers;
        var stage=TandemBook.Read().looks;
        check(cast.Length==Enum.GetValues(typeof(Figure)).Length && stage.Length==cast.Length+1 &&
            !PaperCast.IsReader(PaperCast.Swan) && !PaperCast.IsReader(-1) && !PaperCast.IsReader(stage.Length) &&
            !PlayerProfile.ValidLook(-1) && !PlayerProfile.ValidLook(cast.Length<<3),"reader and guest limits");
        int[] legacy={0,5,1,2,3};
        for(int i=0;i<legacy.Length;i++)
            check(PaperCast.Skin((Figure)i)==legacy[i],"legacy reader "+i);
        foreach(var reader in cast)
        {
            int skin=PaperCast.Skin(reader);
            check(PaperCast.Reader(skin)==reader && stage[skin]==Edition.Text.models[(int)reader] &&
                Resources.Load<Texture2D>("Stationery/"+PaperCast.Portrait(reader)),"reader card "+reader);
            for(int gear=0;gear<8;gear++)
            {
                int look=((int)reader<<3)|gear;
                var card=PlayerProfile.Costume(look);
                if(!PlayerProfile.ValidLook(look) || card.model!=reader || (int)card.equipped!=gear || card.Look!=look)
                    throw new InvalidDataException("Costume round trip failed for "+reader+" / "+gear);
            }
            if(PaperCast.IsCat(reader) || reader==Figure.Doll)continue;
            var prefab=Resources.Load<GameObject>("Readers/Classmate"+reader);
            var model=prefab?prefab.GetComponent<PaperModel>():null;
            check(model && model.document=="Classmate"+reader,"model "+reader);
            foreach(string joint in new[]{"Coat","Hood","Eyes","Crest","Flair","Loose","Grip","BootL","BootR","ShinL","ShinR"})
            {
                var part=model.Part(joint);
                if(!part.GetComponent<MeshFilter>().sharedMesh || !part.GetComponent<MeshRenderer>().sharedMaterial)
                    throw new InvalidDataException("Missing mesh or stock on "+reader+" / "+joint);
            }
        }
    }

    static void CheckLibraryCampus(string root,string catalog,Action<bool,string> check,string scene,
        int since,string scope,string libraryId,string landmarkId,string bridgeId)
    {
        var shipped=File.ReadAllText(catalog);
        var old=JsonUtility.FromJson<CampusServices.Catalog>(shipped);
        int index=Array.FindIndex(old.services,s=>s.scene==scene);
        check(index>0 && old.revision>=since,scene+" catalog revision");
        var service=CampusServices.At(index);
        check(service.since==since && service.Scope==scope && service.download &&
            Array.IndexOf(CampusDelivery.OptionalScenes(),scene)>=0 && service.Allows(CampusMode.Explore) &&
            !service.Allows(CampusMode.Duo) && !service.Allows(CampusMode.Story),scene+" exploration only");

        // Start with a locally edited catalog from the previous release.
        string marker=Path.Combine(root,"Services","installed-v3");
        string pack=Path.Combine(root,"Services",service.path);
        string revision=File.ReadAllText(marker);
        old.revision=since-1;
        old.services=Array.FindAll(old.services,s=>s.since<=old.revision);
        old.services[1].maintenance="Keep this local edit";
        string edited=JsonUtility.ToJson(old);
        LocalRecords.Write(catalog,edited);
        LocalRecords.Write(marker,old.revision.ToString());
        File.Move(pack,pack+".first");
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && CampusServices.At(1).maintenance==old.services[1].maintenance &&
            File.ReadAllText(catalog)==edited && CampusServices.Select(index),"add "+scene+" once on upgrade");
        CampusServices.Schedule(index);
        CampusServices.Arrive(scene);
        var sheet=CampusServices.Take(scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var library=Array.Find(sheet.sites,s=>s.id==libraryId);
        check(archive.Count==0 && library?.Open==true && sheet.Room(library.Foyer)==library,
            scene+" fresh page and library entrance");
        foreach(var site in sheet.sites)
            if(site.Collectible) archive.Data.stamps.Add(site.id);
        archive.Data.seen.Add(library.id);
        archive.Record(library.Foyer);
        check(sheet.total==20 && archive.Store(library.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore",scope,"Foldbook."+scene+".1.json")),
            scene+" archive");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        check(new CampusArchive(sheet,walk).Count==0,scene+" receipts do not travel to Xiasha");
        CampusServices.Arrive(scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==sheet.total && resumed.Has(libraryId) && resumed.Has(landmarkId) &&
            resumed.Has(bridgeId) && resumed.Visited(library.id) && resumed.Data.trail.Count==1 &&
            sheet.Room(resumed.Data.position)==library,scene+" library, trail and stamps on resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(index) && CampusServices.Notice==Edition.Text.absent,
            "do not reinstall "+scene+" after removal");
        File.Move(pack+".first",pack);
        LocalRecords.Write(catalog,shipped);
        LocalRecords.Write(marker,revision);
        CampusServices.Refresh();
    }

    static void CheckGdut(string root,string catalog,Action<bool,string> check)
    {
        var gdut=CampusServices.At(3);
        check(gdut.Scope=="gdut/gdut-dxc" && gdut.scene==CampusDoor.GdutDxc &&
            gdut.Allows(CampusMode.Explore) && !gdut.Allows(CampusMode.Duo) &&
            !gdut.Allows(CampusMode.Story),"university town exploration only");

        var old=JsonUtility.FromJson<CampusServices.Catalog>(File.ReadAllText(catalog));
        var marker=Path.Combine(root,"Services","installed-v3");
        var pack=Path.Combine(root,"Services",gdut.path);
        File.Move(pack,pack+".first");
        old.services[3].branch="local/gdut";
        LocalRecords.Write(catalog,JsonUtility.ToJson(old));
        LocalRecords.Write(marker,"1");
        CampusServices.Refresh();
        check(CampusServices.At(3).branch=="local/gdut" && !File.Exists(pack),
            "respect a local source using the same pack path");
        Array.Resize(ref old.services,3);
        LocalRecords.Write(catalog,JsonUtility.ToJson(old));
        CampusServices.Refresh();
        check(CampusServices.Count==3,"respect removal from a current catalog");

        // Simulate the original three-campus install with a locally edited catalog.
        old.revision=0;
        old.services[1].maintenance="Local notes";
        var custom=JsonUtility.ToJson(old);
        LocalRecords.Write(catalog,custom);
        LocalRecords.Write(marker,"1");
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && CampusServices.At(1).maintenance=="Local notes" &&
            File.ReadAllText(catalog)==custom && CampusServices.Select(3),"add new service without rewriting local edits");

        CampusServices.Schedule(3);
        CampusServices.Arrive(gdut.scene);
        var sheet=CampusServices.Take(gdut.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        foreach (var site in sheet.sites)
            if (site.Collectible) archive.Data.stamps.Add(site.id);
        archive.Data.Theme=SkyTheme.Aurora;
        archive.Data.lens=2;
        archive.Data.audio=false;
        check(sheet.total==20 && archive.Store(sheet.Start,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","gdut","gdut-dxc","Foldbook.GdutDxc.1.json")),
            "university town stamp archive");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        var day=default(ExploreDay);
        int lens=0;
        bool sound=true;
        LocalRecords.RestoreOptions(gdut,ref day,ref lens,ref sound);
        check(day.theme==SkyTheme.Aurora && day.night && lens==2 && !sound && new CampusArchive(sheet,walk).Count==0,
            "preview launch settings without crossing save scopes");
        CampusServices.Arrive(gdut.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==20 && resumed.Has("SouthGate") && resumed.Has("Cube"),"direct scene resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(3) && CampusServices.Notice==Edition.Text.absent,
            "do not reinstall a removed campus on refresh");
    }

    static void CheckChenggong(string root,string catalog,Action<bool,string> check)
    {
        // A revision-two install may have removed GDUT or edited its entry.
        // Add Chenggong once without repairing the removed pack or rewriting the catalog.
        var ynu=CampusServices.At(4);
        check(ynu.Scope=="ynu/ynu-chenggong" && ynu.scene==CampusDoor.YnuChenggong &&
            ynu.Allows(CampusMode.Explore) && !ynu.Allows(CampusMode.Duo) &&
            !ynu.Allows(CampusMode.Story),"Chenggong exploration only");
        var previous=JsonUtility.FromJson<CampusServices.Catalog>(Resources.Load<TextAsset>("ServiceCatalogZh").text);
        Array.Resize(ref previous.services,4);
        previous.revision=2;
        previous.services[3].maintenance="Local notes";
        string original=JsonUtility.ToJson(previous);
        string pack=Path.Combine(root,"Services",ynu.path);
        File.Move(pack,pack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),"2");
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && CampusServices.At(3).maintenance=="Local notes" &&
            File.ReadAllText(catalog)==original && !CampusServices.Select(3) &&
            CampusServices.Notice==Edition.Text.absent && CampusServices.Select(4),"revision two to Chenggong");

        CampusServices.Schedule(4);
        CampusServices.Arrive(ynu.scene);
        var sheet=CampusServices.Take(ynu.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var summit=Array.Find(sheet.sites,s=>s.id=="Observatory");
        check(archive.Count==0 && sheet.total==20 && summit?.Open==true && summit.plinth>6 &&
            sheet.Room(summit.Foyer)==summit,"fresh Chenggong page and raised observatory");
        archive.Data.stamps.Add(summit.id);
        check(archive.Store(summit.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","ynu","ynu-chenggong","Foldbook.YnuChenggong.1.json")),
            "Chenggong stamp archive");
        CampusServices.Arrive(CampusDoor.GdutDxc);
        check(new CampusArchive(CampusSheet.Read(CampusDoor.GdutDxc),walk).Count==20 &&
            new CampusArchive(sheet,walk).Count==0,"preserve GDUT progress separately");
        CampusServices.Arrive(ynu.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==1 && resumed.Has(summit.id) && sheet.Room(resumed.Data.position)==summit,
            "direct Chenggong scene resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(4) && CampusServices.Notice==Edition.Text.absent,
            "respect a removed Chenggong pack");
    }

    static void CheckLongdong(string root,string catalog,Action<bool,string> check)
    {
        var previous=JsonUtility.FromJson<CampusServices.Catalog>(Resources.Load<TextAsset>("ServiceCatalogZh").text);
        int slot=Array.FindIndex(previous.services,s=>s.scene==CampusDoor.GdutLongdong);
        int townSlot=Array.FindIndex(previous.services,s=>s.scene==CampusDoor.GdutDxc);
        check(slot>0 && townSlot>0,"both GDUT campuses are registered");
        var service=CampusServices.At(slot);
        check(service.Scope=="gdut/gdut-longdong" && service.schoolId==CampusServices.At(townSlot).schoolId &&
            service.Allows(CampusMode.Explore) && !service.Allows(CampusMode.Duo) &&
            !service.Allows(CampusMode.Story),"Longdong under GDUT, exploration only");
        check(service.download && Array.IndexOf(CampusDelivery.OptionalScenes(),service.scene)>=0 &&
            !string.IsNullOrEmpty(service.art) && Resources.Load<Texture2D>("Stationery/Places/"+service.scene),
            "Longdong campus pack and portrait");

        // Upgrade a catalog with an existing GDUT source and the older packs removed.
        previous.revision=service.since-1;
        previous.services=Array.FindAll(previous.services,s=>s.since<=previous.revision);
        previous.services[townSlot].branch="local/university-town";
        string original=JsonUtility.ToJson(previous);
        string pack=Path.Combine(root,"Services",service.path);
        File.Move(pack,pack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),previous.revision.ToString());
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && File.ReadAllText(catalog)==original &&
            CampusServices.At(townSlot).branch=="local/university-town" && !CampusServices.Select(townSlot) &&
            CampusServices.Notice==Edition.Text.absent && CampusServices.Select(slot),"upgrade to Longdong once");

        CampusServices.Schedule(slot);
        CampusServices.Arrive(service.scene);
        var sheet=CampusServices.Take(service.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var library=Array.Find(sheet.sites,s=>s.id=="Reading");
        check(archive.Count==0 && sheet.total==20 && library?.Open==true && library.Collectible &&
            sheet.Room(library.Foyer)==library,"Longdong reading room");
        archive.Data.stamps.Add(library.id);
        check(archive.Store(library.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","gdut","gdut-longdong","Foldbook.GdutLongdong.1.json")),
            "Longdong stamp archive");
        CampusServices.Arrive(CampusDoor.GdutDxc);
        var town=new CampusArchive(CampusSheet.Read(CampusDoor.GdutDxc),walk);
        check(town.Count==20 && town.Has("Cube") && new CampusArchive(sheet,walk).Count==0,
            "isolate the two GDUT campuses");
        CampusServices.Arrive(service.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==1 && resumed.Has(library.id) && sheet.Room(resumed.Data.position)==library,
            "direct Longdong scene resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(slot) && CampusServices.Notice==Edition.Text.absent,
            "respect a removed Longdong pack");
    }

    static void CheckJieyang(string root,string catalog,Action<bool,string> check)
    {
        var prior=JsonUtility.FromJson<CampusServices.Catalog>(Resources.Load<TextAsset>("ServiceCatalogZh").text);
        int index=Array.FindIndex(prior.services,s=>s.scene==CampusDoor.GdutJieyang);
        var campus=prior.services[index];
        var town=Array.Find(prior.services,s=>s.scene==CampusDoor.GdutDxc);
        check(campus.schoolId==town.schoolId && campus.school==town.school && campus.Scope=="gdut/gdut-jieyang" &&
            campus.Allows(CampusMode.Explore) && !campus.Allows(CampusMode.Duo) &&
            !campus.Allows(CampusMode.Story),"Jieyang under GDUT, exploration only");
        check(campus.download && Array.IndexOf(CampusDelivery.OptionalScenes(),campus.scene)>=0 &&
            !string.IsNullOrWhiteSpace(campus.description) && !string.IsNullOrWhiteSpace(campus.highlights) &&
            campus.art=="RoundLibrary" && Resources.Load<Texture2D>("Stationery/Places/"+campus.scene),
            "Jieyang campus pack and library portrait");
        prior.revision=campus.since-1;
        prior.services=Array.FindAll(prior.services,s=>s.since<=prior.revision);
        town.maintenance="My own notes";
        string original=JsonUtility.ToJson(prior);
        string pack=Path.Combine(root,"Services",campus.path);
        File.Move(pack,pack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),prior.revision.ToString());
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && File.ReadAllText(catalog)==original &&
            CampusServices.At(Array.IndexOf(prior.services,town)).maintenance==town.maintenance &&
            !File.Exists(Path.Combine(root,"Services",town.path)) &&
            CampusServices.At(index).scene==campus.scene && CampusServices.Select(index),"add Jieyang once");

        CampusServices.Schedule(index);
        CampusServices.Arrive(campus.scene);
        var sheet=CampusServices.Take(campus.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var library=Array.Find(sheet.sites,s=>s.id=="RoundLibrary");
        check(archive.Count==0 && sheet.total==20 && library?.Open==true && library.Collectible &&
            library.plinth>2 && sheet.Room(library.Foyer)==library,"Jieyang reading room");
        archive.Data.stamps.Add(library.id);
        archive.Data.seen.Add(library.id);
        check(archive.Store(library.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","gdut","gdut-jieyang","Foldbook.GdutJieyang.1.json")),
            "Jieyang stamp archive");
        CampusServices.Arrive(town.scene);
        var other=new CampusArchive(CampusSheet.Read(town.scene),walk);
        check(other.Count==20 && other.Has("Cube") && !other.Has(library.id) &&
            new CampusArchive(sheet,walk).Count==0,"university town stamps are independent");
        CampusServices.Arrive(campus.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==1 && resumed.Has(library.id) && resumed.Visited(library.id) &&
            sheet.Room(resumed.Data.position)==library,"direct Jieyang scene resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(index) && CampusServices.Notice==Edition.Text.absent,
            "respect a removed Jieyang pack");
    }

    static void CheckDongfeng(string root,string catalog,Action<bool,string> check)
    {
        var stock=CampusCatalog.Stock;
        int index=Array.FindIndex(stock.services,s=>s.scene==CampusDoor.GdutDongfeng);
        var east=stock.services[index];
        var town=CampusServices.At(3);
        check(east.Scope=="gdut/gdut-dongfeng" && east.schoolId==town.schoolId && east.school==town.school &&
            east.Allows(CampusMode.Explore) && !east.Allows(CampusMode.Duo) && !east.Allows(CampusMode.Story),
            "Dongfeng Road shares GDUT in exploration only");
        check(Array.IndexOf(CampusDelivery.OptionalScenes(),east.scene)>=0 &&
            !string.IsNullOrWhiteSpace(east.description) && !string.IsNullOrWhiteSpace(east.highlights) &&
            !string.IsNullOrEmpty(east.art) && Resources.Load<Texture2D>("Stationery/Places/"+east.scene),
            "Dongfeng Road desktop package and selection card");

        stock.revision=east.since-1;
        stock.services=Array.FindAll(stock.services,s=>s.since<=stock.revision);
        stock.services[3].maintenance="My university town notes";
        string original=JsonUtility.ToJson(stock);
        string pack=Path.Combine(root,"Services",east.path);
        File.Move(pack,pack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),stock.revision.ToString());
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && File.ReadAllText(catalog)==original &&
            CampusServices.At(3).maintenance==stock.services[3].maintenance && !CampusServices.Select(3) &&
            CampusServices.Notice==Edition.Text.absent && CampusServices.Select(index),
            "add Dongfeng Road once without restoring a removed University Town pack");

        CampusServices.Schedule(index);
        CampusServices.Arrive(east.scene);
        var sheet=CampusServices.Take(east.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var gallery=Array.Find(sheet.sites,s=>s.id=="Exhibit");
        check(archive.Count==0 && sheet.total==20 && gallery?.Open==true && gallery.Collectible &&
            sheet.Room(gallery.Foyer)==gallery,"new Dongfeng Road exhibition hall");
        archive.Data.stamps.Add(gallery.id);
        check(archive.Store(gallery.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","gdut","gdut-dongfeng","Foldbook.GdutDongfeng.1.json")),
            "Dongfeng Road archive");
        CampusServices.Arrive(town.scene);
        var old=new CampusArchive(CampusSheet.Read(town.scene),walk);
        check(old.Count==20 && old.Has("Cube") && !old.Has(gallery.id) && new CampusArchive(sheet,walk).Count==0,
            "preserve University Town and isolate the GDUT campuses");
        CampusServices.Arrive(east.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==1 && resumed.Has(gallery.id) && sheet.Room(resumed.Data.position)==gallery,
            "resume in the exhibition hall from a direct scene launch");

        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(index) && CampusServices.Notice==Edition.Text.absent,
            "respect a removed Dongfeng Road pack");
    }

    static void CheckDonglu(string root,string catalog,Action<bool,string> check)
    {
        var old=JsonUtility.FromJson<CampusServices.Catalog>(Resources.Load<TextAsset>("ServiceCatalogZh").text);
        int slot=Array.FindIndex(old.services,s=>s.scene==CampusDoor.YnuDonglu);
        var campus=CampusServices.At(slot);
        check(campus.Scope=="ynu/ynu-donglu" && campus.scene==CampusDoor.YnuDonglu &&
            campus.Allows(CampusMode.Explore) && !campus.Allows(CampusMode.Duo) &&
            !campus.Allows(CampusMode.Story),"Donglu exploration only");
        check(campus.download && Array.IndexOf(CampusDelivery.OptionalScenes(),campus.scene)>=0 &&
            !string.IsNullOrEmpty(campus.art) && Resources.Load<Texture2D>("Stationery/Places/"+campus.scene),
            "Donglu desktop package and catalog portrait");

        // Keep the previous campus even when its local pack has been removed.
        old.revision=campus.since-1;
        old.services=Array.FindAll(old.services,s=>s.since<=old.revision);
        old.services[4].maintenance="Local notes";
        old.services[4].download=false;
        old.services[4].art=null;
        string original=JsonUtility.ToJson(old);
        string pack=Path.Combine(root,"Services",campus.path);
        File.Move(pack,pack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),old.revision.ToString());
        CampusServices.Refresh();
        CampusServices.Refresh();
        var previous=CampusServices.At(4);
        check(CampusServices.Count==CampusDoor.Scenes.Count && previous.maintenance=="Local notes" &&
            previous.download && !string.IsNullOrEmpty(previous.art) &&
            File.ReadAllText(catalog)==original && !CampusServices.Select(4) &&
            CampusServices.Notice==Edition.Text.absent && CampusServices.Select(slot),"upgrade catalog to Donglu");

        CampusServices.Schedule(slot);
        CampusServices.Arrive(campus.scene);
        var sheet=CampusServices.Take(campus.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var hall=Array.Find(sheet.sites,s=>s.id=="Huize");
        check(archive.Count==0 && sheet.total==20 && hall?.Open==true && hall.plinth>9 &&
            sheet.Room(hall.Foyer)==hall,"fresh Donglu page and Huize entrance");
        archive.Data.stamps.Add(hall.id);
        check(archive.Store(hall.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","ynu","ynu-donglu","Foldbook.YnuDonglu.1.json")),
            "Donglu stamp archive");
        CampusServices.Arrive(CampusDoor.YnuChenggong);
        var first=new CampusArchive(CampusSheet.Read(CampusDoor.YnuChenggong),walk);
        check(first.Count==1 && first.Has("Observatory") && new CampusArchive(sheet,walk).Count==0,
            "independent albums within one school");
        CampusServices.Arrive(campus.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==1 && resumed.Has(hall.id) && sheet.Room(resumed.Data.position)==hall,
            "direct Donglu scene resume");
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(slot) && CampusServices.Notice==Edition.Text.absent,"respect a removed Donglu pack");
    }
}
#endif
