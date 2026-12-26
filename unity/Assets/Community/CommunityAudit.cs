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
            Check(CampusServices.Count==15 && CampusServices.Count==CampusDoor.Scenes.Count &&
                CampusDelivery.OptionalScenes().Length==12 && CampusServices.At(0).Allows(CampusMode.Duo) &&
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
            CheckChangan(root,catalog,Check);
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
            CheckEmbodimentAndDiy(root, Check);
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
        check(cast.Length==13 && cast.Length==Enum.GetValues(typeof(Figure)).Length && stage.Length==cast.Length+1 &&
            PaperCast.Skin(Figure.Ajian3D)==13 &&
            !PaperCast.IsReader(PaperCast.Swan) && !PaperCast.IsReader(-1) && !PaperCast.IsReader(stage.Length) &&
            !PlayerProfile.ValidLook(-1) && !PlayerProfile.ValidLook(cast.Length<<3),"reader and guest limits");
        int[] legacy={0,5,1,2,3,6,7,8,9,10,11,12};
        for(int i=0;i<legacy.Length;i++)
            check(PaperCast.Skin((Figure)i)==legacy[i],"legacy reader "+i);
        foreach(var reader in cast)
        {
            int skin=PaperCast.Skin(reader);
            var visitor=PlayerProfile.Costume((int)reader<<3);
            bool paper=PaperCast.TryPaperVisitor(visitor.ClubActorId,out var remote);
            check(paper==(PaperCast.IsClassmate(reader)||reader==Figure.Doll) && (!paper||remote==reader),
                  "Club Studio visitor "+reader);
            check(PaperCast.Reader(skin)==reader && stage[skin]==Edition.Text.models[(int)reader] &&
                Resources.Load<Texture2D>("Stationery/"+PaperCast.Portrait(reader)),"reader card "+reader);
            for(int gear=0;gear<8;gear++)
            {
                int look=((int)reader<<3)|gear;
                var card=PlayerProfile.Costume(look);
                if(!PlayerProfile.ValidLook(look) || card.model!=reader || (int)card.equipped!=gear || card.Look!=look)
                    throw new InvalidDataException("Costume round trip failed for "+reader+" / "+gear);
            }
            if(!PaperCast.IsClassmate(reader))continue;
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

    static void CheckChangan(string root,string catalog,Action<bool,string> check)
    {
        var previous=JsonUtility.FromJson<CampusServices.Catalog>(Resources.Load<TextAsset>("ServiceCatalogZh").text);
        int changan=Array.FindIndex(previous.services,s=>s.scene==CampusDoor.XisuChangan);
        int yantaSlot=Array.FindIndex(previous.services,s=>s.scene==CampusDoor.XisuYanta);
        check(changan>0 && yantaSlot>changan,"both XISU campuses are registered");
        var xisu=CampusServices.At(changan);
        var yanta=CampusServices.At(yantaSlot);
        check(xisu.Scope=="xisu/xisu-changan" && xisu.scene==CampusDoor.XisuChangan &&
            xisu.download && Array.IndexOf(CampusDelivery.OptionalScenes(),xisu.scene)>=0 &&
            xisu.Allows(CampusMode.Explore) && !xisu.Allows(CampusMode.Duo) &&
            !xisu.Allows(CampusMode.Story),"Changan exploration only");
        check(yanta.Scope=="xisu/xisu-yanta" && yanta.scene==CampusDoor.XisuYanta &&
            yanta.download && Array.IndexOf(CampusDelivery.OptionalScenes(),yanta.scene)>=0 &&
            yanta.schoolId==xisu.schoolId && yanta.Allows(CampusMode.Explore) &&
            !yanta.Allows(CampusMode.Duo) && !yanta.Allows(CampusMode.Story),"Yanta dual-campus exploration only");
        previous.revision=xisu.since-1;
        previous.services=Array.FindAll(previous.services,s=>s.since<=previous.revision);
        previous.services[4].maintenance="Chenggong local";
        string original=JsonUtility.ToJson(previous);
        string pack=Path.Combine(root,"Services",xisu.path);
        string yantaPack=Path.Combine(root,"Services",yanta.path);
        File.Move(pack,pack+".first");
        File.Move(yantaPack,yantaPack+".first");
        LocalRecords.Write(catalog,original);
        LocalRecords.Write(Path.Combine(root,"Services","installed-v3"),previous.revision.ToString());
        CampusServices.Refresh();
        CampusServices.Refresh();
        check(CampusServices.Count==CampusDoor.Scenes.Count && CampusServices.At(4).maintenance=="Chenggong local" &&
            File.ReadAllText(catalog)==original && !CampusServices.Select(4) &&
            CampusServices.Notice==Edition.Text.absent && CampusServices.Select(changan) &&
            CampusServices.Select(yantaSlot),"add both XISU campuses once to an older catalog");

        CampusServices.Schedule(changan);
        CampusServices.Arrive(xisu.scene);
        var sheet=CampusServices.Take(xisu.scene);
        var walk=CampusWalk.Read();
        var archive=new CampusArchive(sheet,walk);
        var library=Array.Find(sheet.sites,s=>s.id=="Library");
        check(archive.Count==0 && sheet.total==20 && library?.Open==true &&
            sheet.Room(library.Foyer)==library,"fresh Changan page and multilingual library");
        foreach (var site in sheet.sites)
            if (site.Collectible) archive.Data.stamps.Add(site.id);
        check(archive.Store(library.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","xisu","xisu-changan","Foldbook.XisuChangan.1.json")),
            "Changan stamp archive");

        CampusServices.Schedule(yantaSlot);
        CampusServices.Arrive(yanta.scene);
        var yantaSheet=CampusServices.Take(yanta.scene);
        var yantaArchive=new CampusArchive(yantaSheet,walk);
        var han=Array.Find(yantaSheet.sites,s=>s.id=="HanCollege");
        check(yantaArchive.Count==0 && yantaSheet.total==20 && han?.Open==true &&
            yantaSheet.Room(han.Foyer)==han,"fresh Yanta page and Han College interior");
        foreach (var site in yantaSheet.sites)
            if (site.Collectible) yantaArchive.Data.stamps.Add(site.id);
        check(yantaArchive.Store(han.Foyer,null) &&
            File.Exists(Path.Combine(root,"Maps","Explore","xisu","xisu-yanta","Foldbook.XisuYanta.1.json")),
            "Yanta stamp archive");

        CampusServices.Arrive(CampusDoor.GdutDxc);
        check(new CampusArchive(CampusSheet.Read(CampusDoor.GdutDxc),walk).Count==20 &&
            new CampusArchive(sheet,walk).Count==0 && new CampusArchive(yantaSheet,walk).Count==0,
            "preserve GDUT progress across XISU dual-campus visits");
        CampusServices.Arrive(xisu.scene);
        var resumed=new CampusArchive(sheet,walk);
        check(resumed.Count==20 && resumed.Has("EastGate") && resumed.Has("Library") &&
            sheet.Room(resumed.Data.position)==library,"direct Changan scene resume");
        CampusServices.Arrive(yanta.scene);
        var yantaResumed=new CampusArchive(yantaSheet,walk);
        check(yantaResumed.Count==20 && yantaResumed.Has("YantaMainGate") && yantaResumed.Has("HanCollege") &&
            yantaSheet.Room(yantaResumed.Data.position)==han,"direct Yanta scene resume");

        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        File.Move(yantaPack,yantaPack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(yantaSlot) && CampusServices.Notice==Edition.Text.absent &&
            CampusServices.Select(changan),"remove Yanta pack independently of Changan");
        File.Move(pack,pack+".removed");
        CampusServices.Refresh();
        check(!CampusServices.Select(changan) && CampusServices.Notice==Edition.Text.absent,
            "respect a removed Changan pack");
    }

    static void CheckEmbodimentAndDiy(string root, Action<bool, string> check)
    {
        var catalog = EmbodimentBridge.Catalog;
        string[] requiredModels =
        {
            "naiwa_classic", "naiwa_naidan", "naiwa_youth", "naiwa_dapper",
            "naiwa_naishu", "naiwa_naidou", "naiwa_naifen",
            "cat_orange", "cat_teal", "cat_snow", "cat_inkwell", "matcha_cat",
            "wildlife_mallard", "wildlife_koi", "wildlife_black_swan", "wildlife_white_goose", "wildlife_squirrel", "wildlife_pigeon",
            "prop_mortarboard", "prop_check_sign", "prop_naiwa_martial", "prop_naiwa_panic", "prop_naiwa_sword_seal",
            "prop_campus_bench", "prop_club_sofa", "prop_club_bookshelf", "prop_retro_coffee_table", "prop_sakura_lantern", "prop_potted_plant"
        };
        bool allModelsPresent = true;
        foreach (string slug in requiredModels)
            allModelsPresent &= Resources.Load<TextAsset>("Models3D/" + slug) != null;

        check(catalog.BuiltinActors.Count >= 14 &&
              catalog.TryGetActor("naiwa.classic", out var naiwa) &&
              catalog.TryGetActor("naiwa.naidan", out var naidan) &&
              catalog.TryGetActor("naiwa.youth", out var youthNaiwa) &&
              catalog.TryGetActor("naiwa.dapper", out var dapperNaiwa) &&
              catalog.TryGetActor("naiwa.naishu", out var naishu) &&
              catalog.TryGetActor("naiwa.naidou", out var naidou) &&
              catalog.TryGetActor("naiwa.naifen", out var naifen) &&
              catalog.TryGetActor("cat.matcha", out var matchaCat) &&
              catalog.TryGetActor("cat.orange", out var orange) &&
              !naiwa.isLegacyPaperDoll && !naidan.isLegacyPaperDoll &&
              !youthNaiwa.isLegacyPaperDoll && !dapperNaiwa.isLegacyPaperDoll &&
              !naishu.isLegacyPaperDoll && !naidou.isLegacyPaperDoll && !naifen.isLegacyPaperDoll &&
              !matchaCat.isLegacyPaperDoll && !orange.isLegacyPaperDoll &&
              allModelsPresent &&
              Resources.Load<Texture2D>("Stationery/Places/Naidan") != null &&
              Resources.Load<Texture2D>("Stationery/Places/YouthNaiwa") != null &&
              Resources.Load<Texture2D>("Stationery/Places/DapperNaiwa") != null &&
              Resources.Load<Texture2D>("Stationery/Places/Naishu") != null &&
              Resources.Load<Texture2D>("Stationery/Places/Naidou") != null &&
              Resources.Load<Texture2D>("Stationery/Places/Naifen") != null &&
              Resources.Load<Texture2D>("Stationery/Places/MatchaCat") != null &&
              Resources.Load<Shader>("VinylSurface") != null,
              "all 29 3D models, 13 built-in actors, die-cut portraits and VinylSurface shader bundled");

        var diyCfg = EmbodimentBridge.Config;
        var emptyEndpoint = new OpenCampus.DIY.HunyuanEndpointSettings();
        string masked = OpenCampus.DIY.HunyuanEndpointSettings.MaskKey("demo-token-secret-123456");
        check(diyCfg.builtinProps != null && diyCfg.builtinProps.Length >= 11 &&
              diyCfg.ai != null && !string.IsNullOrEmpty(diyCfg.ai.tabTitle) &&
              !string.IsNullOrEmpty(emptyEndpoint.ValidateForRequest()) &&
              !masked.Contains("token-secret") && masked.EndsWith("3456"),
              "in-game Hunyuan 3D settings fail-closed validation, 11 sandbox props and key masking");

        CheckCreatureMotion(check);

        // Verify UniversalRigMapper VRM / Mixamo humanoid skeleton detection & socket synthesis
        var vrmRoot = new GameObject("AuditVrmAvatar");
        try
        {
            var hips = new GameObject("J_Bip_C_Hips").transform; hips.SetParent(vrmRoot.transform, false);
            var chest = new GameObject("J_Bip_C_Chest").transform; chest.SetParent(hips, false);
            var head = new GameObject("J_Bip_C_Head").transform; head.SetParent(chest, false);
            var armL = new GameObject("J_Bip_L_UpperArm").transform; armL.SetParent(chest, false);
            var handL = new GameObject("J_Bip_L_Hand").transform; handL.SetParent(armL, false);
            var armR = new GameObject("J_Bip_R_UpperArm").transform; armR.SetParent(chest, false);
            var handR = new GameObject("J_Bip_R_Hand").transform; handR.SetParent(armR, false);
            var legL = new GameObject("J_Bip_L_UpperLeg").transform; legL.SetParent(hips, false);
            var legR = new GameObject("J_Bip_R_UpperLeg").transform; legR.SetParent(hips, false);
            var boneMap = OpenCampus.Embodiment.UniversalRigMapper.TryDetect(vrmRoot.transform);
            int socketsAdded = OpenCampus.Embodiment.UniversalRigMapper.SynthesizeSocketsIfMissing(vrmRoot.transform, boneMap, 1.35f);
            check(boneMap.IsRecognizedHumanoid && boneMap.MatchedBoneCount >= 9 && socketsAdded == 6,
                  "UniversalRigMapper VRM/Mixamo humanoid detection and 6-socket synthesis");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(vrmRoot);
        }

        // Verify .vrm validator support + LAN P2P DIY SHA-256 loopback transfer & tamper/WAN rejection
        string hostDiyRoot = Path.Combine(root, "PeerHostDiy");
        string clientDiyRoot = Path.Combine(root, "PeerClientDiy");
        string vrmPkgDir = Path.Combine(hostDiyRoot, "Avatars", "peer_vrm_hero");
        Directory.CreateDirectory(vrmPkgDir);
        File.WriteAllBytes(Path.Combine(vrmPkgDir, "model.vrm"), Resources.Load<TextAsset>("Models3D/naiwa_dapper").bytes);
        File.WriteAllText(Path.Combine(vrmPkgDir, "manifest.json"),
            "{\"schemaVersion\":1,\"slug\":\"peer_vrm_hero\",\"kind\":\"avatar\",\"displayName\":\"Peer VRM Hero\",\"glbFile\":\"model.vrm\",\"targetHeightMeters\":1.25,\"locomotion\":\"HumanoidStylized\"}");
        var hostValidator = new OpenCampus.DIY.DiyValidator(diyCfg, hostDiyRoot);
        var clientValidator = new OpenCampus.DIY.DiyValidator(diyCfg, clientDiyRoot);
        check(hostValidator.ScanAll().Avatars.Count == 1, "DiyValidator accepts .vrm and HumanoidStylized avatar");
        var endpoint = new OpenCampus.DIY.HunyuanEndpointSettings
        {
            baseUrl = "https://review.invalid", submitPath = "/submit", queryPath = "/poll", apiKey = "audit"
        };
        var generation = new OpenCampus.DIY.Hunyuan3DRuntimeClient(diyCfg, endpoint, clientValidator);
        var request = new OpenCampus.DIY.HunyuanGenerateRequest
        {
            kind = OpenCampus.DIY.DiyPackageKind.Avatar, slug = "private_test", displayName = "Audit", prompt = "Sample"
        };
        var implicitUpload = generation.GenerateAndPackageAsync(request);
        check(implicitUpload.IsCompleted && !implicitUpload.Result.Succeeded &&
              implicitUpload.Result.StatusMessage == diyCfg.ai.errConsentRequired,
              "generation without an explicit one-shot approval stays offline");

        var photo = new Texture2D(4, 3, TextureFormat.RGB24, false);
        try
        {
            request.localImagePath = Path.Combine(root,"test-reference.png");
            File.WriteAllBytes(request.localImagePath, ImageConversion.EncodeToPNG(photo));
            bool seen = false;
            var cancelled = generation.GenerateAndPackageAsync(request, confirmUpload: (review, ct) =>
            {
                seen = review.Prompt == request.prompt && review.ImageName == "test-reference.png" &&
                       review.Gateway == endpoint.baseUrl && review.Preview != null &&
                       review.Preview.width == 4 && review.Preview.height == 3;
                return System.Threading.Tasks.Task.FromResult(false);
            });
            check(seen && cancelled.IsCompleted && !cancelled.Result.Succeeded &&
                  cancelled.Result.StatusMessage == diyCfg.ai.statusCancelled,
                  "cancelled local PNG preview does not submit");
            endpoint.apiKey = "";
            var noKey = generation.GenerateAndPackageAsync(request, confirmUpload: (review, ct) =>
                throw new InvalidOperationException("review called without a key"));
            check(noKey.IsCompleted && noKey.Result.StatusMessage == diyCfg.ai.errMissingApiKey,
                  "key required before decoding or reviewing the file");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(photo);
        }
        using (var peerHost = new OpenCampus.DIY.DiyPeerSyncService(hostValidator, diyCfg))
        using (var peerClient = new OpenCampus.DIY.DiyPeerSyncService(clientValidator, diyCfg))
        {
            check(peerHost.TryBuildOffer(OpenCampus.DIY.DiyPackageKind.Avatar, "peer_vrm_hero", out var offer, out _, out _),
                  "DiyPeerSync builds SHA-256 offer for local VRM package");
            peerHost.StartHostServer(System.Net.IPAddress.Loopback, port: 0);
            var loopbackEp = new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, peerHost.ListeningPort);
            var wanEp = new System.Net.IPEndPoint(System.Net.IPAddress.Parse("203.0.113.9"), peerHost.ListeningPort);

            var wanBlocked = System.Threading.Tasks.Task.Run(() => peerClient.RequestAndInstallPackageAsync(
                wanEp, OpenCampus.DIY.DiyPackageKind.Avatar, "peer_vrm_hero", offer.sha256Hex, System.Threading.CancellationToken.None)).GetAwaiter().GetResult();
            check(!wanBlocked.Succeeded && wanBlocked.ErrorCode == OpenCampus.DIY.DiyPeerSyncService.ErrorNonLanEndpointRejected,
                  "DiyPeerSync blocks non-LAN public IP fail-closed");

            string badSha = (offer.sha256Hex[0] == 'a' ? "b" : "a") + offer.sha256Hex.Substring(1);
            var tampered = System.Threading.Tasks.Task.Run(() => peerClient.RequestAndInstallPackageAsync(
                loopbackEp, OpenCampus.DIY.DiyPackageKind.Avatar, "peer_vrm_hero", badSha, System.Threading.CancellationToken.None)).GetAwaiter().GetResult();
            check(!tampered.Succeeded && tampered.ErrorCode == OpenCampus.DIY.DiyPeerSyncService.ErrorSha256Mismatch,
                  "DiyPeerSync rejects SHA-256 mismatch before writing to disk");

            var okSync = System.Threading.Tasks.Task.Run(() => peerClient.RequestAndInstallPackageAsync(
                loopbackEp, OpenCampus.DIY.DiyPackageKind.Avatar, "peer_vrm_hero", offer.sha256Hex, System.Threading.CancellationToken.None)).GetAwaiter().GetResult();
            check(okSync.Succeeded && clientValidator.ScanAll().Avatars.Count == 1,
                  "DiyPeerSync installs verified SHA-256 VRM package into PeerCache");

            string privacyPath = Path.Combine(vrmPkgDir, "manifest.json");
            string sharedManifest = File.ReadAllText(privacyPath);
            File.WriteAllText(privacyPath, sharedManifest.Insert(1, "\"localOnly\":true,"));
            check(!peerHost.TryBuildOffer(OpenCampus.DIY.DiyPackageKind.Avatar, "peer_vrm_hero",
                      out var privateOffer, out var privateManifest, out var privateMesh) &&
                  privateOffer == null && privateManifest == null && privateMesh == null &&
                  peerHost.RefreshRegisteredOffers().Count == 0 && hostValidator.ScanAll().Avatars.Count == 1,
                  "local-only models remain usable without being offered to peers");
            File.WriteAllText(privacyPath, sharedManifest);
        }

        // Verify non-origami 3D ClubStudioController room construction, catalog, and LAN visiting security/sync
        using (var club = new OpenCampus.ClubStudio.ClubStudioController(Path.Combine(root, "ClubStudioAudit"), EmbodimentBridge.GlbLoader))
        {
            check(club.CatalogItems.Count >= 11 && !string.IsNullOrEmpty(club.Labels.headerTitle),
                  "3D Non-Origami ClubStudioController catalog and ClubStudioZh loaded");
        }

        // Verify LAN ClubStudioVisitService: fail-closed public WAN rejection, SHA-256 tamper rejection,
        // guest local studio_layout.json isolation, and real loopback host/guest avatar + emote + mood sync.
        {
            var visitLabels = OpenCampus.ClubStudio.ClubStudioVisitLabels.LoadFromResources();
            check(visitLabels != null && !string.IsNullOrEmpty(visitLabels.visitDrawerTitle),
                  "ClubStudioVisitZh localization and framing limits loaded");

            bool wanParseRejected = !OpenCampus.ClubStudio.ClubStudioVisitService.TryParseLanEndpoint(
                "203.0.113.9:45123", out _, out string wanParseErr) &&
                wanParseErr == OpenCampus.ClubStudio.ClubStudioVisitService.ErrorNonLanEndpointRejected;
            check(wanParseRejected, "ClubStudioVisitService rejects public WAN address in endpoint parser");

            using var wanTestGuest = new OpenCampus.ClubStudio.ClubStudioVisitService(visitLabels);
            var wanConnect = System.Threading.Tasks.Task.Run(() => wanTestGuest.ConnectToHostAsync(
                new System.Net.IPEndPoint(System.Net.IPAddress.Parse("203.0.113.9"), 45123),
                new OpenCampus.ClubStudio.ClubVisitAvatarState { actorId = "naiwa.naidan" },
                System.Threading.CancellationToken.None)).GetAwaiter().GetResult();
            check(!wanConnect.Succeeded && wanConnect.ErrorCode == OpenCampus.ClubStudio.ClubStudioVisitService.ErrorNonLanEndpointRejected,
                  "ClubStudioVisitService rejects public WAN endpoint fail-closed before socket connect");

            // Tampered SHA-256 layout_snapshot test via rogue loopback TCP listener
            var rogueListener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            rogueListener.Start();
            int roguePort = ((System.Net.IPEndPoint)rogueListener.LocalEndpoint).Port;
            var rogueTask = System.Threading.Tasks.Task.Run(async () =>
            {
                using var accepted = await rogueListener.AcceptTcpClientAsync();
                using var stream = accepted.GetStream();
                byte[] lenBuf = new byte[4];
                int got = 0;
                while (got < 4)
                {
                    int n = await stream.ReadAsync(lenBuf, got, 4 - got);
                    if (n <= 0) return;
                    got += n;
                }
                int helloLen = System.BitConverter.ToInt32(lenBuf, 0);
                if (helloLen > 0 && helloLen <= 65536)
                {
                    byte[] helloBuf = new byte[helloLen];
                    int r = 0;
                    while (r < helloLen)
                    {
                        int n = await stream.ReadAsync(helloBuf, r, helloLen - r);
                        if (n <= 0) return;
                        r += n;
                    }
                }
                string fakeLayout = "{\"schemaVersion\":1,\"activeThemeId\":\"empty\",\"items\":[]}";
                string realSha = OpenCampus.ClubStudio.ClubStudioVisitService.ComputeUtf8Sha256Hex(fakeLayout);
                string badSha = (realSha[0] == 'a' ? "b" : "a") + realSha.Substring(1);
                var badEnv = new OpenCampus.ClubStudio.ClubVisitWireEnvelope
                {
                    protocolVersion = OpenCampus.ClubStudio.ClubStudioVisitService.ProtocolVersion,
                    type = "layout_snapshot",
                    peerId = "rogue",
                    layoutJson = fakeLayout,
                    layoutSha256 = badSha
                };
                byte[] payload = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(badEnv));
                byte[] header = System.BitConverter.GetBytes(payload.Length);
                await stream.WriteAsync(header, 0, header.Length);
                await stream.WriteAsync(payload, 0, payload.Length);
                await stream.FlushAsync();
            });
            using (var shaGuest = new OpenCampus.ClubStudio.ClubStudioVisitService(visitLabels))
            {
                var tamperedRes = System.Threading.Tasks.Task.Run(() => shaGuest.ConnectToHostAsync(
                    new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, roguePort),
                    new OpenCampus.ClubStudio.ClubVisitAvatarState { actorId = "naiwa.youth" },
                    System.Threading.CancellationToken.None)).GetAwaiter().GetResult();
                check(!tamperedRes.Succeeded && tamperedRes.ErrorCode == OpenCampus.ClubStudio.ClubStudioVisitService.ErrorLayoutHashMismatch,
                      "ClubStudioVisitService rejects tampered SHA-256 layout_snapshot fail-closed");
            }
            rogueListener.Stop();
            try { rogueTask.Wait(1500); } catch { }

            // Genuine loopback host + guest TCP visit test:
            // 1) ClubStudioVisitService direct host/guest handshake, live layout push, and bidirectional avatar+emote+mood sync.
            // 2) ClubStudioController host remote visitor spawning + guest read-only studio_layout.json isolation
            //    (avoiding main-thread sync-over-async UnitySynchronizationContext deadlocks in batchmode).
            string hostLayoutV1 = "{\"schemaVersion\":1,\"activeThemeId\":\"naiwa_gallery\",\"items\":[{\"instanceId\":\"a1\",\"itemId\":\"prop.club_sofa\",\"displayName\":\"Sofa\",\"isDiy\":false,\"diyGlbAbsolutePath\":\"\",\"localPosition\":{\"x\":0,\"y\":0,\"z\":1.2},\"yawDegrees\":0,\"scale\":1}]}";
            string hostLayoutV2 = "{\"schemaVersion\":1,\"activeThemeId\":\"custom\",\"items\":[{\"instanceId\":\"a1\",\"itemId\":\"prop.club_sofa\",\"displayName\":\"Sofa\",\"isDiy\":false,\"diyGlbAbsolutePath\":\"\",\"localPosition\":{\"x\":0.5,\"y\":0,\"z\":1.2},\"yawDegrees\":45,\"scale\":1.1}]}";
            var guestAvatar = new OpenCampus.ClubStudio.ClubVisitAvatarState
            {
                displayName = "AuditGuestNaidan",
                actorId = "naiwa.naidan",
                accessoryIds = new[] { "naiwa.mortarboard" },
                localPos = new Vector3(0.95f, 0f, -1.65f),
                forward = new Vector3(0f, 0f, -1f),
                emoteId = OpenCampus.Naiwa.MemeEmoteController.YouthHeadTiltId,
                expressionMood = (int)OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue,
                isMoving = false
            };
            var hostAvatar = new OpenCampus.ClubStudio.ClubVisitAvatarState
            {
                displayName = "AuditHostDapper",
                actorId = "naiwa.dapper",
                accessoryIds = Array.Empty<string>(),
                localPos = new Vector3(0f, 0f, -1.95f),
                forward = new Vector3(0f, 0f, -1f),
                emoteId = OpenCampus.Naiwa.MemeEmoteController.DapperSwordSealId,
                expressionMood = (int)OpenCampus.Embodiment.NaiwaExpressionMood.MartialFocus,
                isMoving = false
            };

            using (var svcHost = new OpenCampus.ClubStudio.ClubStudioVisitService(visitLabels))
            using (var svcGuest = new OpenCampus.ClubStudio.ClubStudioVisitService(visitLabels))
            {
                int svcPort = svcHost.StartHost(hostLayoutV1, System.Net.IPAddress.Loopback, 0);
                var svcConn = System.Threading.Tasks.Task.Run(() => svcGuest.ConnectToHostAsync(
                    new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, svcPort),
                    guestAvatar,
                    System.Threading.CancellationToken.None)).GetAwaiter().GetResult();

                bool livePushReceived = false;
                bool avatarsSynced = false;
                if (svcConn.Succeeded)
                {
                    svcHost.UpdateHostedLayout(hostLayoutV2);
                    var hostRemotes = new System.Collections.Generic.List<OpenCampus.ClubStudio.ClubVisitAvatarState>();
                    var guestRemotes = new System.Collections.Generic.List<OpenCampus.ClubStudio.ClubVisitAvatarState>();
                    var swSvc = System.Diagnostics.Stopwatch.StartNew();
                    while (swSvc.ElapsedMilliseconds < 2500)
                    {
                        svcHost.BroadcastLocalAvatarState(hostAvatar);
                        svcGuest.BroadcastLocalAvatarState(guestAvatar);
                        while (svcGuest.TryDequeueLayoutSnapshot(out var snap))
                        {
                            if (string.Equals(snap.layoutJson, hostLayoutV2, StringComparison.Ordinal))
                            {
                                livePushReceived = true;
                            }
                        }
                        svcHost.CopyRemoteAvatars(hostRemotes);
                        svcGuest.CopyRemoteAvatars(guestRemotes);
                        if (hostRemotes.Count >= 1 && guestRemotes.Count >= 1 &&
                            hostRemotes[0].actorId == "naiwa.naidan" &&
                            hostRemotes[0].expressionMood == (int)OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue &&
                            guestRemotes[0].actorId == "naiwa.dapper")
                        {
                            avatarsSynced = true;
                        }
                        if (livePushReceived && avatarsSynced) break;
                        System.Threading.Thread.Sleep(25);
                    }
                }
                svcGuest.Stop();
                svcHost.Stop();
                check(svcConn.Succeeded &&
                      svcConn.InitialLayoutSnapshot != null &&
                      string.Equals(svcConn.InitialLayoutSnapshot.layoutJson, hostLayoutV1, StringComparison.Ordinal) &&
                      livePushReceived && avatarsSynced,
                      "ClubStudioVisitService loopback TCP syncs SHA-256 layout snapshots, live updates, and avatar emotes/moods");
            }

            string hostDir = Path.Combine(root, "ClubVisitHost");
            string guestDir = Path.Combine(root, "ClubVisitGuest");
            Directory.CreateDirectory(guestDir);
            string guestLayoutPath = Path.Combine(guestDir, OpenCampus.ClubStudio.ClubStudioController.LayoutFileName);
            string guestSentinelJson = "{\n  \"schemaVersion\": 1,\n  \"activeThemeId\": \"empty\",\n  \"items\": []\n}";
            File.WriteAllText(guestLayoutPath, guestSentinelJson, new System.Text.UTF8Encoding(false));

            using (var hostClub = new OpenCampus.ClubStudio.ClubStudioController(
                hostDir, EmbodimentBridge.GlbLoader, null, null, EmbodimentBridge.Catalog))
            using (var guestClub = new OpenCampus.ClubStudio.ClubStudioController(
                guestDir, EmbodimentBridge.GlbLoader, null, null, EmbodimentBridge.Catalog))
            {
                int hostPort = hostClub.StartLanHosting(System.Net.IPAddress.Loopback, 0);
                var guestConn = System.Threading.Tasks.Task.Run(() => guestClub.VisitService.ConnectToHostAsync(
                    new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, hostPort),
                    guestAvatar,
                    System.Threading.CancellationToken.None)).GetAwaiter().GetResult();

                bool visitorSpawnedOnHost = false;
                var swClub = System.Diagnostics.Stopwatch.StartNew();
                while (swClub.ElapsedMilliseconds < 2500)
                {
                    hostClub.StepVisitSync(hostAvatar, 0.05f);
                    guestClub.VisitService.BroadcastLocalAvatarState(guestAvatar);
                    if (hostClub.RemoteVisitorCount >= 1)
                    {
                        visitorSpawnedOnHost = true;
                        break;
                    }
                    System.Threading.Thread.Sleep(25);
                }

                bool guestReadOnlyBlocked = guestClub.IsGuestVisiting && !guestClub.RemoveSelected();
                string guestDiskAfterVisit = File.ReadAllText(guestLayoutPath, System.Text.Encoding.UTF8);
                guestClub.StopLanVisit();
                hostClub.StopLanVisit();
                check(guestConn.Succeeded && visitorSpawnedOnHost && guestReadOnlyBlocked &&
                      string.Equals(guestDiskAfterVisit, guestSentinelJson, StringComparison.Ordinal),
                      "ClubStudioController LAN visit spawns remote visitor while isolating guest studio_layout.json");
            }

            // Phase 8 verification:
            // 1) ClubPhotoWallService fail-closed validation, atomic persistence, and ClubRoomBuilder 3 North gallery frames
            string wallPhotosDir = Path.Combine(root, "WallPhotos");
            string wallSaveDir = Path.Combine(root, "WallSave");
            Directory.CreateDirectory(wallPhotosDir);
            Directory.CreateDirectory(wallSaveDir);

            string badWallPng = Path.Combine(wallPhotosDir, "fake_header.png");
            File.WriteAllBytes(badWallPng, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 });
            bool wallRejectedBad = !OpenCampus.ClubStudio.ClubPhotoWallService.TryValidatePhotoFile(badWallPng, out _, out _) &&
                                   !OpenCampus.ClubStudio.ClubPhotoWallService.TryValidatePhotoFile("https://example.com/a.png", out _, out _);
            File.Delete(badWallPng);

            string wallPhoto1 = Path.Combine(wallPhotosDir, "OrigamiCampus_CoPhoto_audit1.png");
            string wallPhoto2 = Path.Combine(wallPhotosDir, "OrigamiCampus_audit2.png");
            var wallTexProbe = new Texture2D(32, 20, TextureFormat.RGBA32, false);
            try
            {
                var pix = new Color32[32 * 20];
                for (int i = 0; i < pix.Length; i++) pix[i] = new Color32(224, 180, 96, 255);
                wallTexProbe.SetPixels32(pix);
                wallTexProbe.Apply();
                byte[] validPng = wallTexProbe.EncodeToPNG();
                File.WriteAllBytes(wallPhoto1, validPng);
                File.WriteAllBytes(wallPhoto2, validPng);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wallTexProbe);
            }

            bool wallRoundTripOk;
            using (var wallSvc = new OpenCampus.ClubStudio.ClubPhotoWallService(wallPhotosDir, wallSaveDir))
            using (var room = new OpenCampus.ClubStudio.ClubRoomBuilder(new Vector3(0f, 320f, 0f)))
            {
                room.BuildIfNeeded();
                int found = wallSvc.RefreshPhotos();
                bool pinned = wallSvc.PinPhotoToFrame(1, wallPhoto2, out _);
                wallSvc.ApplyToRoom(room);
                bool validApply = room.GalleryFrameSlotsCount == OpenCampus.ClubStudio.ClubRoomBuilder.GalleryFrameCount &&
                                  room.SetGalleryFrameTexture(0, wallSvc.GetFrameTexture(0)) &&
                                  !room.SetGalleryFrameTexture(99, wallSvc.GetFrameTexture(0));
                wallRoundTripOk = wallRejectedBad && found == 2 && pinned && validApply &&
                                  File.Exists(wallSvc.StateFilePath) &&
                                  wallSvc.GetFrameTexture(1) != null;
            }

            using (var wallReloaded = new OpenCampus.ClubStudio.ClubPhotoWallService(wallPhotosDir, wallSaveDir))
            {
                wallReloaded.RefreshPhotos();
                wallRoundTripOk &= string.Equals(wallReloaded.GetFramePhotoPath(1), Path.GetFullPath(wallPhoto2), StringComparison.Ordinal);
            }
            check(wallRoundTripOk,
                  "ClubPhotoWallService validates PNG/JPEG fail-closed, persists pins atomically, and binds ClubRoomBuilder 3 North gallery frames");

            // 2) ClubStudioVisitService quick-chat bubble loopback relay + automatic LAN DiyPeerSyncService handoff
            string diyHostRoot = Path.Combine(root, "ClubDiyHostRoot");
            string diyGuestRoot = Path.Combine(root, "ClubDiyGuestRoot");
            string diyHostSave = Path.Combine(root, "ClubDiyHostSave");
            string diyGuestSave = Path.Combine(root, "ClubDiyGuestSave");
            string hostedAvatarDir = Path.Combine(diyHostRoot, "DIY", "Avatars", "audit_peer_naiwa");
            Directory.CreateDirectory(hostedAvatarDir);
            Directory.CreateDirectory(diyGuestRoot);

            TextAsset sampleGlb = Resources.Load<TextAsset>("Models3D/prop_mortarboard");
            bool diySyncHandoffOk = false;
            bool chatBubbleRelayOk = false;
            if (sampleGlb != null && sampleGlb.bytes != null && sampleGlb.bytes.Length >= 12)
            {
                File.WriteAllText(
                    Path.Combine(hostedAvatarDir, "manifest.json"),
                    "{\"schemaVersion\":1,\"slug\":\"audit_peer_naiwa\",\"displayName\":\"AuditPeerNaiwa\",\"glbFile\":\"model.glb\",\"targetHeightMeters\":0.9}",
                    new System.Text.UTF8Encoding(false));
                File.WriteAllBytes(Path.Combine(hostedAvatarDir, "model.glb"), sampleGlb.bytes);

                var clubDiyCfg = OpenCampus.DIY.DiyConfig.LoadFromResources();
                var hostVal = new OpenCampus.DIY.DiyValidator(clubDiyCfg, Path.Combine(diyHostRoot, "DIY"));
                var guestVal = new OpenCampus.DIY.DiyValidator(clubDiyCfg, Path.Combine(diyGuestRoot, "DIY"));
                var hostCat = new OpenCampus.Embodiment.ActorCatalog();
                var guestCat = new OpenCampus.Embodiment.ActorCatalog();
                var hostScan = hostVal.ScanAll();
                hostCat.ReplaceDiyEntries(hostScan.Avatars, hostScan.Accessories);

                using (var hostDiyClub = new OpenCampus.ClubStudio.ClubStudioController(
                    diyHostSave, EmbodimentBridge.GlbLoader, null, null, hostCat, wallPhotosDir, hostVal, clubDiyCfg))
                using (var guestDiyClub = new OpenCampus.ClubStudio.ClubStudioController(
                    diyGuestSave, EmbodimentBridge.GlbLoader, null, null, guestCat, wallPhotosDir, guestVal, clubDiyCfg))
                {
                    int p = hostDiyClub.StartLanHosting(System.Net.IPAddress.Loopback, 0);
                    bool syncPortBound = hostDiyClub.DiyPeerSyncPort > 0;
                    var diyHostAvatar = new OpenCampus.ClubStudio.ClubVisitAvatarState
                    {
                        displayName = "HostDiy",
                        actorId = "diy.avatar.audit_peer_naiwa",
                        accessoryIds = Array.Empty<string>(),
                        localPos = Vector3.zero,
                        forward = Vector3.back
                    };

                    var conn = System.Threading.Tasks.Task.Run(() => guestDiyClub.ConnectToLanHostAsync(
                        new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, p),
                        guestAvatar,
                        System.Threading.CancellationToken.None)).GetAwaiter().GetResult();

                    if (conn.Succeeded)
                    {
                        hostDiyClub.SendQuickChat(0, "HostDiy");
                        guestDiyClub.SendQuickChat(2, "AuditGuestNaidan");
                        var swDiy = System.Diagnostics.Stopwatch.StartNew();
                        while (swDiy.ElapsedMilliseconds < 4000)
                        {
                            hostDiyClub.StepVisitSync(diyHostAvatar, 0.05f);
                            guestDiyClub.StepVisitSync(guestAvatar, 0.05f);

                            if (!chatBubbleRelayOk &&
                                hostDiyClub.ActiveChatBubbles.Count >= 2 &&
                                guestDiyClub.ActiveChatBubbles.Count >= 2)
                            {
                                chatBubbleRelayOk = true;
                            }

                            string cachedGlb = Path.Combine(guestVal.PeerCacheRootPath, "Avatars", "audit_peer_naiwa", "model.glb");
                            if (guestDiyClub.SyncedPeerDiyCount >= 1 && File.Exists(cachedGlb))
                            {
                                diySyncHandoffOk = syncPortBound;
                            }

                            if (chatBubbleRelayOk && diySyncHandoffOk)
                            {
                                break;
                            }

                            System.Threading.Thread.Sleep(30);
                        }
                    }

                    guestDiyClub.StopLanVisit();
                    hostDiyClub.StopLanVisit();
                }
            }

            check(chatBubbleRelayOk,
                  "ClubStudioVisitService relays live quick-chat bubbles bidirectionally over LAN loopback");
            check(diySyncHandoffOk,
                  "ClubStudioController automatically triggers DiyPeerSyncService SHA-256 sync into guest PeerCache/");
        }

        OpenCampus.Embodiment.NaiwaFaceAudit.Check(check);

        // Verify Naiwa family dynamic face expression overlay shader, overlay switching, and mood cycling
        {
            check(Resources.Load<Shader>("NaiwaFaceOverlay") != null,
                  "NaiwaFaceOverlay shader bundled in Resources");
            check(OpenCampus.Embodiment.NaiwaExpressionOverlay.SupportsActor("naiwa.naidan") &&
                  OpenCampus.Embodiment.NaiwaExpressionOverlay.SupportsActor("naiwa.youth") &&
                  OpenCampus.Embodiment.NaiwaExpressionOverlay.SupportsActor("naiwa.naifen") &&
                  !OpenCampus.Embodiment.NaiwaExpressionOverlay.SupportsActor("cat.orange"),
                  "NaiwaExpressionOverlay scopes cleanly to canonical Naiwa family actors");

            var dummyFaceRoot = new GameObject("AuditNaiwaFaceRoot");
            try
            {
                var dummySockets = new OpenCampus.Embodiment.ActorSockets(dummyFaceRoot.transform, 0.72f);
                using var overlay = new OpenCampus.Embodiment.NaiwaExpressionOverlay("naiwa.naidan", dummySockets, 0);
                bool neutralHidden = !overlay.IsOverlayVisible && overlay.CurrentMood == OpenCampus.Embodiment.NaiwaExpressionMood.Neutral;
                overlay.SetMood(OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue);
                bool winkVisible = overlay.IsOverlayVisible && overlay.CurrentMood == OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue;
                overlay.SetMood(OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry);
                bool angryVisible = overlay.IsOverlayVisible && overlay.CurrentMood == OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry;
                overlay.SetMood(OpenCampus.Embodiment.NaiwaExpressionMood.Neutral);
                bool backHidden = !overlay.IsOverlayVisible;
                check(neutralHidden && winkVisible && angryVisible && backHidden,
                      "NaiwaExpressionOverlay switches Neutral / WinkTongue (dot-naiwa-1567) / PuffedAngry (dot-naiwa-0235)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummyFaceRoot);
            }
        }

        // Also run once with a graphics device to compile the active target's passes.
        {
            var vinylShader = Resources.Load<Shader>("VinylSurface");
            bool hasVinylProps = false;
            if (vinylShader != null)
            {
                var probeMat = new Material(vinylShader);
                try
                {
                    hasVinylProps = probeMat.HasProperty("_HasNormalMap") &&
                                    probeMat.HasProperty("_NormalIsRgb") &&
                                    probeMat.HasProperty("_BumpScale") &&
                                    probeMat.HasProperty("_SurfaceMap") &&
                                    probeMat.HasProperty("_OcclusionStrength") &&
                                    probeMat.HasProperty("_SurfaceLayout") && probeMat.GetFloat("_SurfaceLayout") == 0f &&
                                    probeMat.HasProperty("_PaperEdge") && probeMat.GetFloat("_PaperEdge") == 0f;
                    if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                    {
                        check(probeMat.passCount == 3 && probeMat.FindPass("FORWARDBASE") >= 0 &&
                              probeMat.FindPass("FORWARDADD") >= 0 && probeMat.FindPass("SHADOWCASTER") >= 0,
                              "VinylSurface uses only the forward and shadow passes");
                        for (int pass = 0; pass < probeMat.passCount; pass++)
                            UnityEditor.ShaderUtil.CompilePass(probeMat, pass, true);
                    }
                    check(!UnityEditor.ShaderUtil.ShaderHasError(vinylShader), "VinylSurface has no shader errors");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(probeMat);
                }
            }
            check(hasVinylProps, "VinylSurface supports RGB normals and defaults to uniform shading without a mask");
        }

        using (var photoCtrl = new OpenCampus.Embodiment.PhotoModeController(Path.Combine(root, "Photos")))
        {
            photoCtrl.Enter(null, Vector3.zero);
            photoCtrl.NextPose();
            check(photoCtrl.ActorPose == 0, "unavailable actor pose is ignored");
            photoCtrl.CanPose = true;
            for (int i = 1; i <= 4; ++i)
            {
                photoCtrl.NextPose();
                check(photoCtrl.ActorPose == i % 4, "three group poses and reset");
            }
            photoCtrl.AdjustOrbit(35f, 8f);
            photoCtrl.AdjustZoom(-1.0f);
            photoCtrl.StepInputAndCamera(null, Vector3.zero, null, null, 0.5f);
            bool photoActive = photoCtrl.IsActive && photoCtrl.DistanceMeters < OpenCampus.Embodiment.PhotoModeController.DefaultDistanceMeters;

            // Verify fail-closed local selfie validation + 3D Standee + PostcardPip PNG compositing
            string selfieDir = photoCtrl.CoPhoto.SelfieDirectoryPath;
            Directory.CreateDirectory(selfieDir);
            string badPng = Path.Combine(selfieDir, "corrupt.png");
            File.WriteAllBytes(badPng, new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0xAA, 0xBB, 0xCC, 0xDD, 0xEE, 0xFF, 0x10 });
            bool badRejected = !OpenCampus.Embodiment.PhotoCoPhotoService.TryValidateImageFile(badPng, out _, out _);
            File.Delete(badPng);

            var portraitTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var baseShot = new Texture2D(320, 180, TextureFormat.RGBA32, false);
            try
            {
                var pCols = new Color32[64 * 64];
                for (int i = 0; i < pCols.Length; i++) pCols[i] = new Color32(235, 165, 118, 255);
                portraitTex.SetPixels32(pCols);
                portraitTex.Apply();
                string validSelfie = Path.Combine(selfieDir, "audit_selfie.png");
                File.WriteAllBytes(validSelfie, portraitTex.EncodeToPNG());

                bool loadedSelfie = photoCtrl.CoPhoto.TryLoadImageFile(validSelfie, out _);
                photoCtrl.SetCoPhotoMode(OpenCampus.Embodiment.CoPhotoCompositionMode.Standee3D);
                photoCtrl.StepInputAndCamera(null, Vector3.zero, null, null, 0.05f);
                bool standeeActive = photoCtrl.CoPhoto.StandeeRoot != null && photoCtrl.CoPhoto.StandeeRoot.activeSelf;

                var bCols = new Color32[320 * 180];
                for (int i = 0; i < bCols.Length; i++) bCols[i] = new Color32(42, 74, 96, 255);
                baseShot.SetPixels32(bCols);
                baseShot.Apply();

                // Verify live color filter & corner stamp sticker CPU pixel transforms
                var filteredPixels = new Color32[320 * 180];
                Array.Copy(bCols, filteredPixels, bCols.Length);
                OpenCampus.Embodiment.PhotoCoPhotoService.ApplyColorFilterInPlace(
                    filteredPixels, 320, 180, OpenCampus.Embodiment.CoPhotoFilterKind.WarmFilm);
                OpenCampus.Embodiment.PhotoCoPhotoService.StampCornerStickerInPlace(
                    filteredPixels, 320, 180, OpenCampus.Embodiment.CoPhotoStickerKind.ExamPass);
                int centerIdx = 90 * 320 + 160;
                bool filterChangedCenter = filteredPixels[centerIdx].r > bCols[centerIdx].r &&
                                           filteredPixels[centerIdx].b < bCols[centerIdx].b;
                int stickerPixelDiffs = 0;
                for (int sy = 0; sy < 48; sy++)
                {
                    for (int sx = 0; sx < 48; sx++)
                    {
                        int idx = sy * 320 + sx;
                        if (filteredPixels[idx].r != filteredPixels[centerIdx].r ||
                            filteredPixels[idx].g != filteredPixels[centerIdx].g)
                        {
                            stickerPixelDiffs++;
                        }
                    }
                }

                string savedEventPath = string.Empty;
                int pinnedFrameIdx = -1;
                string pinnedPhotoPath = string.Empty;
                photoCtrl.PhotoSaved += p => savedEventPath = p;
                photoCtrl.OnPinPhotoToClubFrame = (frameIdx, path) =>
                {
                    pinnedFrameIdx = frameIdx;
                    pinnedPhotoPath = path;
                };

                photoCtrl.SetFilter(OpenCampus.Embodiment.CoPhotoFilterKind.WarmFilm);
                photoCtrl.SetSticker(OpenCampus.Embodiment.CoPhotoStickerKind.ExamPass);
                photoCtrl.SetCoPhotoMode(OpenCampus.Embodiment.CoPhotoCompositionMode.PostcardPip);
                bool savedCoPhoto = photoCtrl.SaveCapturedTexture(baseShot, out string coPhotoPath);
                bool coPhotoValid = savedCoPhoto && !string.IsNullOrEmpty(coPhotoPath) &&
                                    File.Exists(coPhotoPath) &&
                                    Path.GetFileName(coPhotoPath).Contains("CoPhoto") &&
                                    new FileInfo(coPhotoPath).Length > 1000 &&
                                    string.Equals(savedEventPath, coPhotoPath, StringComparison.Ordinal);

                int albumCount = photoCtrl.RefreshAlbum();
                bool albumPinned = photoCtrl.PinSelectedAlbumPhotoToClubFrame(1);
                bool albumOk = albumCount >= 1 && photoCtrl.SelectedAlbumTexture != null &&
                               albumPinned && pinnedFrameIdx == 1 &&
                               string.Equals(pinnedPhotoPath, photoCtrl.SelectedAlbumPath, StringComparison.Ordinal);

                check(badRejected && loadedSelfie && standeeActive && coPhotoValid &&
                      filterChangedCenter && stickerPixelDiffs > 40 && albumOk,
                      "PhotoCoPhotoService validates selfies, applies filters/stickers, exports Co-Photo PNG, and drives in-game Album pinning");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(portraitTex);
                UnityEngine.Object.DestroyImmediate(baseShot);
            }

            photoCtrl.Exit();
            check(photoActive && !photoCtrl.IsActive && !string.IsNullOrEmpty(photoCtrl.Labels.title) &&
                  !string.IsNullOrEmpty(photoCtrl.Labels.coPhotoPanelTitle),
                  "3D Campus Photo Mode orbit, zoom, Co-Photo localization, and PhotoModeZh loaded");
        }

        var emotes = new OpenCampus.Naiwa.MemeEmoteController();
        bool allEmotesValid = emotes.Config.spots != null && emotes.Config.spots.Length == 9;
        for (int emoteId = 1; emoteId <= OpenCampus.Naiwa.MemeEmoteController.MemeCount; emoteId++)
        {
            emotes.Trigger(emoteId);
            var pose = emotes.Step(isMoving: false, isRiding: false, dt: 0.25f);
            allEmotesValid &= emotes.ActiveEmoteId == emoteId &&
                              pose.emoteId == emoteId &&
                              pose.weight > 0.1f &&
                              pose.expressionMood != OpenCampus.Embodiment.NaiwaExpressionMood.Neutral &&
                              !string.IsNullOrEmpty(emotes.ActiveToast);
        }
        var shockPose = OpenCampus.Naiwa.MemeEmoteController.EvaluateMemePose(
            OpenCampus.Naiwa.MemeEmoteController.HeadClutchShockId, 0.25f, 1f);
        var youthPose = OpenCampus.Naiwa.MemeEmoteController.EvaluateMemePose(
            OpenCampus.Naiwa.MemeEmoteController.YouthHeadTiltId, 0.25f, 1f);
        var swordPose = OpenCampus.Naiwa.MemeEmoteController.EvaluateMemePose(
            OpenCampus.Naiwa.MemeEmoteController.DapperSwordSealId, 0.25f, 1f);
        emotes.Cancel();
        var cycle1 = emotes.CycleExpressionMood();
        var cycle2 = emotes.CycleExpressionMood();
        var walkMoodPose = emotes.Step(isMoving: true, isRiding: false, dt: 0.1f);
        check(allEmotesValid &&
              shockPose.expressionMood == OpenCampus.Embodiment.NaiwaExpressionMood.ShockPanic &&
              youthPose.expressionMood == OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue &&
              swordPose.expressionMood == OpenCampus.Embodiment.NaiwaExpressionMood.MartialFocus &&
              cycle1 == OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue &&
              cycle2 == OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry &&
              walkMoodPose.expressionMood == OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry,
              "Naiwa 6 meme emotes, 9 family campus spots, and dynamic expression mood cycling");

        check(!PaperCast.TryPaperVisitor("", out _) &&
              !PaperCast.TryPaperVisitor("student.unknown", out _), "unknown Club Studio visitor");
        check(PlayerProfile.Current.SaveAvatar("Sheet7", "student.ajian3d") &&
              PlayerProfile.Current.model == Figure.Ajian3D &&
              PlayerProfile.Current.PortraitResource == PaperCast.Portrait(Figure.Ajian3D) &&
              PlayerProfile.Costume(PlayerProfile.Current.Look).ResolvedAvatarId == "student.ajian3d" &&
              !PlayerProfile.Current.ResolvedActor.isLegacyPaperDoll &&
              Resources.Load<TextAsset>(PlayerProfile.Current.ResolvedActor.resourceGlbPath) != null &&
              PlayerProfile.Current.Save("Sheet7", Figure.Doll, Gear.Scarf) &&
              PlayerProfile.Current.ResolvedAvatarId == "student.ajian" &&
              PlayerProfile.Current.ResolvedActor.isLegacyPaperDoll,
              "Ajian 3D, LAN costume and classic paper switch");
        check(PlayerProfile.Current.SaveAvatar("Sheet7", "naiwa.classic") &&
              PlayerProfile.Current.ToggleAccessory("naiwa.mortarboard") &&
              PlayerProfile.Current.HasAccessory("naiwa.mortarboard") &&
              PlayerProfile.Current.model == Figure.Naiwa &&
              PlayerProfile.Costume(PlayerProfile.Current.Look).model == Figure.Naiwa &&
              PlayerProfile.Costume(PlayerProfile.Current.Look).HasAccessory("naiwa.mortarboard") &&
              PlayerProfile.Current.ToggleAccessory("naiwa.mortarboard") &&
              !PlayerProfile.Current.HasAccessory("naiwa.mortarboard"),
              "PlayerProfile v2 Naiwa avatar, mortarboard accessory and LAN Look round-trip");

        string badDir = Path.Combine(root, "DIY", "Avatars", "corrupt_pkg");
        Directory.CreateDirectory(badDir);
        File.WriteAllText(Path.Combine(badDir, "manifest.json"),
            "{\"schemaVersion\":1,\"slug\":\"corrupt_pkg\",\"displayName\":\"Bad\",\"glbFile\":\"model.glb\",\"targetHeightMeters\":0.9}");
        File.WriteAllBytes(Path.Combine(badDir, "model.glb"), new byte[] { 0x00, 0x01, 0x02, 0x03 });
        var scan = EmbodimentBridge.RefreshDiyCatalog();
        check(scan.InvalidReports.Count >= 1 && scan.Avatars.Count == 0,
              "DIY validator explicitly rejects corrupt GLB header");
        Directory.Delete(badDir, true);
        EmbodimentBridge.RefreshDiyCatalog();
        // Verify 3D University History Hall pack loading, procedural exhibit hall construction, chapter selection, plaque toggle, and clean disposal
        {
            var historyUi = OpenCampus.HistoryHall.HistoryHallUiConfig.LoadFromResources();
            var zjsuPack = OpenCampus.HistoryHall.UniversityHistoryPack.LoadForUniversity("zjsu");
            string resolvedXiashaId = OpenCampus.HistoryHall.UniversityHistoryPack.ResolveUniversityIdForScene("Xiasha");
            check(historyUi != null &&
                  zjsuPack != null &&
                  zjsuPack.foundingYear == 1911 &&
                  zjsuPack.chapters != null && zjsuPack.chapters.Length == 8 &&
                  zjsuPack.campusLineage != null && zjsuPack.campusLineage.Length == 3 &&
                  !string.IsNullOrEmpty(zjsuPack.motto) &&
                  !string.IsNullOrEmpty(zjsuPack.universityName) &&
                  string.Equals(resolvedXiashaId, "zjsu", StringComparison.OrdinalIgnoreCase),
                  "HistoryHallUiConfig and ZJSU 1911 8-chapter 3-campus UniversityHistoryPack loaded");

            var hallHost = new GameObject("AuditHistoryHallHost");
            OpenCampus.HistoryHall.HistoryHallController hallCtrl = null;
            try
            {
                hallCtrl = new OpenCampus.HistoryHall.HistoryHallController(hallHost.transform);
                hallCtrl.EnterHall(Vector3.zero, null, "zjsu");
                bool enteredHall = hallCtrl.IsInside &&
                                   hallCtrl.Builder != null &&
                                   hallCtrl.Builder.IsBuilt &&
                                   hallCtrl.Builder.ExhibitCount == 8 &&
                                   hallCtrl.ActivePack != null &&
                                   hallCtrl.ActivePack.foundingYear == 1911;

                hallCtrl.SelectChapter(0);
                bool chapterZeroSelected = hallCtrl.SelectedChapterIndex == 0;
                hallCtrl.SelectChapter(7, teleportNearExhibit: true);
                bool chapterSevenSelected = hallCtrl.SelectedChapterIndex == 7;
                bool distinctExhibitCoords = (hallCtrl.Builder.GetExhibitLocalPosition(0) -
                                              hallCtrl.Builder.GetExhibitLocalPosition(7)).sqrMagnitude > 0.1f;

                hallCtrl.OpenSelectedPlaque();
                bool plaqueOpened = hallCtrl.IsPlaqueOpen;
                hallCtrl.ClosePlaque();
                bool plaqueClosed = !hallCtrl.IsPlaqueOpen;

                hallCtrl.ExitHall(out Vector3 ret);
                bool exitedCleanly = !hallCtrl.IsInside && (ret - Vector3.zero).sqrMagnitude < 0.0001f;

                check(enteredHall && chapterZeroSelected && chapterSevenSelected && distinctExhibitCoords &&
                      plaqueOpened && plaqueClosed && exitedCleanly,
                      "3D HistoryHallController enters ZJSU hall with 8 exhibits, selects chapters 0 and 7, opens/closes plaques, and exits cleanly");
            }
            finally
            {
                hallCtrl?.Dispose();
                UnityEngine.Object.DestroyImmediate(hallHost);
            }
        }

        {
            var voiceLabels = OpenCampus.VoiceBridge.VoiceBridgeLabels.Load();
            check(voiceLabels != null && !string.IsNullOrWhiteSpace(voiceLabels.modalTitle),
                  "VoiceBridgeZh resource labels load cleanly");

            string voiceTmpRoot = Path.Combine(root, "VoiceBridgeAudit");
            var defSettings = OpenCampus.VoiceBridge.VoiceBridgeSettings.Load(voiceTmpRoot);
            check(!defSettings.enabled && !defSettings.TryValidateForConnect(out string disabledCode) &&
                  disabledCode == OpenCampus.VoiceBridge.VoiceBridgeSettings.CodeDisabled,
                  "VoiceBridgeSettings defaults to disabled and fails closed");

            defSettings.enabled = true;
            defSettings.bridgeUrl = "http://invalid-scheme.example/ws";
            defSettings.accessToken = "short";
            check(!defSettings.TryValidateForConnect(out string badUrlCode) &&
                  badUrlCode == OpenCampus.VoiceBridge.VoiceBridgeSettings.CodeInvalidUrl,
                  "VoiceBridgeSettings rejects non-WebSocket URLs");

            defSettings.bridgeUrl = "wss://example.invalid/origami-voice/ws/game";
            defSettings.accessToken = "0123456789abcdef0123456789abcdef";
            check(defSettings.TryValidateForConnect(out _),
                  "VoiceBridgeSettings accepts valid wss URL and 32-char token");
            check(defSettings.Save(voiceTmpRoot),
                  "VoiceBridgeSettings persists to untracked local JSON");

            var reloadedVoice = OpenCampus.VoiceBridge.VoiceBridgeSettings.Load(voiceTmpRoot);
            check(reloadedVoice.enabled &&
                  reloadedVoice.bridgeUrl == defSettings.bridgeUrl &&
                  reloadedVoice.accessToken == defSettings.accessToken,
                  "VoiceBridgeSettings round-trips cleanly from local JSON");
        }

        check(PlayerProfile.Current.Save("Sheet7", Figure.Cat, Gear.Scarf | Gear.Lantern),
              "restore baseline profile after embodiment check");
    }
}
#endif
