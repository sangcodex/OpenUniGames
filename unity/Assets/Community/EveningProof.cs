#if CAMPUS_PLAYTEST || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Opt-in Player checks. No default profile or previously used QA directory may be touched.
internal sealed class EveningProof : MonoBehaviour
{
    string folder;
    Keyboard keys;
    string run;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Open()
    {
        string[] args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-eveningProof");
        if(at<0 || at+2>=args.Length)return;
        if(!LocalRecords.Prefix.StartsWith("Foldbook.QA.OCCheck",StringComparison.Ordinal)||Directory.Exists(LocalRecords.Root))
            throw new InvalidOperationException("Use an unused OCCheck profile for the campus playthrough");
        Application.runInBackground=true;
        var root=new GameObject("Evening playthrough");
        DontDestroyOnLoad(root);
        var proof=root.AddComponent<EveningProof>();
        proof.run=args[at+1];
        proof.folder=Directory.CreateDirectory(args[at+2]).FullName;
        Application.logMessageReceived+=proof.Log;
    }
    void Log(string message,string trace,LogType severity)
    {
        if(severity is LogType.Exception or LogType.Assert or LogType.Error)Application.Quit(23);
    }
    void OnDestroy()=>Application.logMessageReceived-=Log;
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var capture=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),capture.EncodeToPNG());
        Destroy(capture);
        Debug.Log("PROOF frame "+name);
    }
    IEnumerator Press(params Key[] controls)
    {
        InputSystem.QueueStateEvent(keys,new KeyboardState(controls));
        yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return null;
        yield return null;
    }
    static void Check(bool value,string mark)
    {
        if(!value)throw new InvalidOperationException("Proof failed: "+mark);
        Debug.Log("PROOF passed "+mark);
    }
    IEnumerator WaitFor(Func<bool> test,string mark)
    {
        var start=Time.realtimeSinceStartup;
        while(!test()&&Time.realtimeSinceStartup-start<25)yield return null;
        Check(test(),mark);
        for(int i=0;i<5;i++)yield return null;
    }
    IEnumerator Start()
    {
        while(!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;
        keys=InputSystem.AddDevice<Keyboard>("Proof keys");
        yield return new WaitForSecondsRealtime(3.45f);
        if(run=="host"||run=="guest")
        {
            yield return Network();
            Debug.Log("PROOF complete "+run);
            Application.Quit();
            yield break;
        }
        yield return Shot("cover");
        yield return Press(Key.U);
        yield return Shot("cast");
        if(run=="readers")yield return Readers();
        else yield return Press(Key.Escape);
        if(run=="journey")yield return Journey();
        else if(run=="delivery")yield return Delivery();
        else if(run=="duo")yield return Duo();
        else if(run=="campus")yield return Visit();
        else if(run=="naiwa")yield return NaiwaShowcase();
        else if(run!="cover" && run!="readers")throw new ArgumentException("Unknown proof");
        Debug.Log("PROOF complete "+run);
        Application.Quit();
    }
    IEnumerator Readers()
    {
        var readers=PaperCast.Readers;
        // Start with the previous reader, then walk through the whole card, including the wrap.
        yield return Press(Key.LeftShift,Key.Tab);
        for(int i=0;i<=readers.Length;i++)
        {
            var expected=readers[(i+readers.Length-1)%readers.Length];
            yield return Shot("reader-"+expected);
            yield return Press(Key.Enter);
            Check(PlayerProfile.Current.model==expected && PlayerProfile.Valid(PlayerProfile.Current.id),"confirm "+expected);
            if(i==readers.Length)break;
            yield return Press(Key.U);
            yield return Press(Key.Tab);
        }
        yield return Shot("saved");
    }
    IEnumerator SelectCampus(int targetSlot)
    {
        int start=CampusServices.InitialSelection;
        var origin=CampusServices.At(start);
        var target=CampusServices.At(targetSlot);
        Check(origin.region==target.region,"same catalog region "+target.scene);
        var schools=new System.Collections.Generic.List<string>();
        for(int i=0;i<CampusServices.Count;i++)
        {
            var s=CampusServices.At(i);
            if(s.region==target.region && !schools.Contains(s.schoolId))schools.Add(s.schoolId);
        }
        int fromSchool=schools.IndexOf(origin.schoolId);
        int toSchool=schools.IndexOf(target.schoolId);
        int schoolSteps=(toSchool-fromSchool+schools.Count)%schools.Count;
        for(int s=0;s<schoolSteps;s++)yield return Press(Key.RightArrow);
        var campuses=new System.Collections.Generic.List<int>();
        for(int i=0;i<CampusServices.Count;i++)
        {
            var s=CampusServices.At(i);
            if(s.region==target.region && s.schoolId==target.schoolId)campuses.Add(i);
        }
        int fromCampus=schoolSteps==0?campuses.IndexOf(start):0;
        int toCampus=campuses.IndexOf(targetSlot);
        int campusSteps=(toCampus-fromCampus+campuses.Count)%campuses.Count;
        for(int c=0;c<campusSteps;c++)yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
    }
    IEnumerator Visit()
    {
        for(int i=0;i<CampusDoor.Scenes.Count;i++)
        {
            string scene=CampusDoor.Scenes[i];
            Check(PlayerProfile.Current.Save("CampusProof",PaperCast.Readers[(i+4)%PaperCast.Readers.Length],Gear.Lantern|Gear.Scarf),"profile "+scene);
            yield return Press(Key.Digit1);
            if(i==0)yield return Shot("catalog");
            yield return SelectCampus(i);
            yield return WaitFor(()=>!CampusPackages.Busy,"finished delivery "+scene);
            yield return Shot(scene+"-start");
            Check(CampusPackages.Ready(scene),"ready "+scene);
            yield return Press(Key.Enter);
            yield return WaitFor(()=>SceneManager.GetActiveScene().name==scene,"enter "+scene);
            yield return new WaitForSecondsRealtime(.65f);
            yield return Shot(scene);
            if(i==0||i==4)
            {
                for(int n=0;n<3;n++)
                {
                    yield return Press(Key.V);
                    yield return new WaitForSecondsRealtime(.54f);
                    yield return Shot(scene+"-lens"+n);
                }
            }
            yield return Press(Key.M);
            yield return Shot(scene+"-map");
            yield return Press(Key.M);
            yield return Press(Key.B);
            yield return Shot(scene+"-meal");
            yield return Press(Key.E);
            var local=FindAnyObjectByType<ExploreMode>();
            var visitor=FindAnyObjectByType<CampusVisit>();
            var supper=local?local.TestMeal:visitor.TestMeal;
            Check(supper!=null && supper.Following,"guide "+scene);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shot(scene+"-guide");
            for(int frame=0;frame<1400 && supper.Following;frame++)
            {
                if(local)local.WalkMeal();else visitor.WalkMeal();
                if(frame%80==0)yield return null;
            }
            Check(supper.Arrived,"arrive "+scene+" at "+supper.Destination);
            yield return null;
            yield return Shot(scene+"-menu");
            yield return Press(Key.RightArrow);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.51f);
            yield return Press(Key.E);
            yield return Shot(scene+"-reply");
            Check(supper.Meal==1,"dinner "+scene);
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            for(int n=0;n<(local?2:3);n++)yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            yield return WaitFor(()=>SceneManager.GetActiveScene().name==CampusDoor.Cover,"return "+scene);
            var file=CampusPackages.Package(scene);
            if(file!=null)
            {
                Check(CampusPackages.Installed(file),"cache "+scene);
                CampusPackages.Remove(file);
                Check(!CampusPackages.Installed(file),"uninstall "+scene);
                yield return Press(Key.Digit1);
                yield return SelectCampus(i);
                yield return WaitFor(()=>!CampusPackages.Busy,"reinstall "+scene);
                yield return Press(Key.Enter);
                yield return WaitFor(()=>SceneManager.GetActiveScene().name==scene,"revisit "+scene);
                var returned=FindAnyObjectByType<CampusVisit>().TestMeal;
                Check(returned.Meal==1 && returned.Arrived,"restored meal and position "+scene);
                yield return Press(Key.B);
                yield return Shot(scene+"-restored");
                yield return Press(Key.Escape);
                yield return Press(Key.Escape);
                yield return Press(Key.UpArrow);
                yield return Press(Key.Enter);
                yield return WaitFor(()=>SceneManager.GetActiveScene().name==CampusDoor.Cover,"revisit complete "+scene);
            }
        }
    }
    IEnumerator Delivery()
    {
        yield return Press(Key.Digit1);
        var entry=CampusPackages.Package(CampusDoor.YnuChenggong);
        Check(entry!=null,"package descriptor");
        var task=CampusPackages.Prepare(entry);
        CampusPackages.Cancel();
        while(!task.IsCompleted)yield return null;
        Check(!CampusPackages.Installed(entry)&&!CampusPackages.Ready(entry.scene),"cancel without partial install");
        task=CampusPackages.Prepare(entry);
        while(!task.IsCompleted)yield return null;
        Check(CampusPackages.Ready(entry.scene),"downloaded package");
        CampusPackages.Cancel();
        var destination=Path.Combine(LocalRecords.Root,"Services",CampusDelivery.DirectoryName,entry.Name);
        using(var stream=File.OpenWrite(destination))stream.WriteByte(0);
        task=CampusPackages.Prepare(entry);
        while(!task.IsCompleted)yield return null;
        Check(CampusPackages.Ready(entry.scene)&&CampusDelivery.Digest(destination)==entry.digest,"repair corrupted cache");
        CampusPackages.Cancel();
        CampusPackages.Remove(entry);
        Check(!CampusPackages.Installed(entry),"remove cache");
    }
    IEnumerator Network()
    {
        bool host=run=="host";
        Check(PlayerProfile.Current.Save("PairProof",host?Figure.Fox:Figure.Pilot,Gear.Scarf),"network reader");
        FindAnyObjectByType<Letter>().JoinWalkTest();
        yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Xiasha","network campus");
        FindAnyObjectByType<Letter>().OpenTandem(true);
        var room=FindAnyObjectByType<TandemDriver>();
        string invitation=Path.Combine(folder,"local.invite");
        room.ProofNetwork=true;
        if(host)
        {
            room.Seat(true);
            LocalRecords.Write(invitation,room.LocalOffer);
        }
        else
        {
            yield return WaitFor(()=>File.Exists(invitation),"host listening");
            room.Address=File.ReadAllText(invitation);
            room.Seat(false);
        }
        yield return WaitFor(()=>room.Active,"connected");
        float since=Time.realtimeSinceStartup;
        int step=-1;
        while(room.Active&&!room.State.finished&&Time.realtimeSinceStartup-since<260)
        {
            int current=room.State.chapter*2+room.State.beat;
            if(step!=current)
            {
                step=current;
                Debug.Log("PROOF online "+step);
                if(step==1||step==5)yield return Shot(run+"-"+step);
            }
            yield return null;
        }
        Check(room.Active&&room.State.finished,"connected ending");
        Check(room.State.fireSkin==PaperCast.Skin(Figure.Fox) && room.State.waterSkin==PaperCast.Skin(Figure.Pilot),
            "network readers");
        yield return Shot(run+"-ending");
        if(host)yield return new WaitForSecondsRealtime(1.5f);
    }
    IEnumerator Journey()
    {
        yield return Press(Key.Digit2);
        yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Xiasha","adventure campus");
        yield return Shot("choice");
        yield return Press(Key.Enter);
        yield return WaitFor(()=>FindAnyObjectByType<TandemDriver>(),"adventure lobby");
        yield return Shot("lobby");
        yield return Press(Key.C);
        var room=FindAnyObjectByType<TandemDriver>();
        Check(room.Local&&room.Adventure,"campus split");
        yield return Press(Key.A,Key.RightArrow);
        Check(room.State.fireSkin==PaperCast.Skin(PaperCast.Readers[PaperCast.Readers.Length-1]) && room.State.waterSkin==PaperCast.Skin(Figure.Lion),
            "select both campus readers");
        yield return Shot("seats");
        yield return Press(Key.E,Key.Enter);
        yield return Shot("open");
        var s=room.State;
        Check(!s.waiting,"two ready");
        yield return Press(Key.F,Key.Period);
        yield return new WaitForSecondsRealtime(.32f);
        yield return Shot("south");
        bool captured=false,table=false;
        for(int frame=0;frame<9000&&!s.finished;frame++)
        {
            int index=s.chapter*2+s.beat;
            bool wasClear=s.clear;
            room.JourneyStep();
            if(s.blockedA||s.blockedB || frame%1200==1199)
                Debug.Log("PROOF routing "+index+" "+s.fire+" -> "+s.fireGoal+" | "+s.water+" -> "+s.waterGoal+" reach "+s.nearA+"/"+s.nearB);
            if(s.blockedA||s.blockedB)throw new InvalidOperationException("Journey approach blocked");
            if(index==1 && s.beatTime>.8f && s.beatTime<.855f)
            {
                yield return Shot("diverge");
                yield return Press(Key.V);
                yield return Shot("angle");
                yield return Press(Key.V);
                yield return Shot("flat");
                yield return Press(Key.V);
            }
            if(index==3 && !captured && s.primed>.52f){captured=true;room.RefreshProof();yield return Shot("glider");}
            if(!table&&index==7&&s.exit>.93f){table=true;room.RefreshProof();yield return Shot("supper");}
            if(wasClear!=s.clear)
            {
                room.RefreshProof();
                yield return Shot("stop"+index+(s.clear?"-letter":"-walk"));
            }
            if(frame%4==0)yield return null;
        }
        Check(s.finished&&room.Record.complete&&room.Record.supper!=0,"eight stops and ending");
        var saved=TandemRecord.Load(LocalRecords.Prefix+"Foldbook.Tandem.Walk.1");
        Check(saved.complete&&saved.supper==room.Record.supper&&saved.bookmark==1,"joint bookmark recovery");
        yield return Shot("ticket");
    }
    IEnumerator Duo()
    {
        yield return Press(Key.Digit2);
        yield return WaitFor(()=>SceneManager.GetActiveScene().name=="Xiasha","duo campus");
        yield return Shot("routes");
        yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        yield return WaitFor(()=>FindAnyObjectByType<TandemDriver>(),"lobby");
        yield return Shot("lobby");
        yield return Press(Key.C);
        var room=FindAnyObjectByType<TandemDriver>();
        Check(room.Local,"shared keyboard");
        yield return Press(Key.A,Key.RightArrow);
        yield return Press(Key.A);
        Check(room.State.fireSkin==PaperCast.Skin(PaperCast.Readers[PaperCast.Readers.Length-2]),"select a new stage reader");
        yield return Shot("pair");
        yield return Press(Key.E,Key.Enter);
        yield return new WaitForSecondsRealtime(1.1f);
        Check(!room.State.waiting,"ready");
        yield return Shot("gate");
        var motion=new KeyboardState(Key.W,Key.UpArrow);
        InputSystem.QueueStateEvent(keys,motion);
        yield return new WaitForSecondsRealtime(.48f);
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return null;
        Check(room.State.fire.z>room.Book.spawn.y && room.State.water.z>room.Book.spawn.y,"dual controls");
        for(int frame=0;frame<4600&&!room.State.finished;frame++)
        {
            int chapter=room.State.chapter,beat=room.State.beat;
            bool handed=room.State.handed;
            room.ProofStep();
            if(handed!=room.State.handed&&room.State.handed || beat!=room.State.beat||chapter!=room.State.chapter)
            {
                room.RefreshProof();
                yield return Shot("chapter-"+room.State.chapter+"-"+room.State.beat+(room.State.handed?"-relay":""));
            }
            if(frame%5==0)yield return null;
        }
        Check(room.State.finished && room.Record.complete && room.Record.supper!=0,"four chapters and letter");
        yield return Shot("ending");
    }

    IEnumerator NaiwaShowcase()
    {
        var naiwaAsset = Resources.Load<TextAsset>("Models3D/naiwa_classic");
        Check(naiwaAsset != null && naiwaAsset.bytes.Length > 1000, "bundled 3D Naiwa GLB bytes");
        string diyAvatarDir = Path.Combine(LocalRecords.Root, "DIY", "Avatars", "proof_diy_naiwa");
        Directory.CreateDirectory(diyAvatarDir);
        File.WriteAllBytes(Path.Combine(diyAvatarDir, "model.glb"), naiwaAsset.bytes);
        File.WriteAllText(Path.Combine(diyAvatarDir, "manifest.json"),
            "{\"schemaVersion\":1,\"slug\":\"proof_diy_naiwa\",\"kind\":\"avatar\",\"displayName\":\"Proof DIY Naiwa\",\"glbFile\":\"model.glb\",\"targetHeightMeters\":0.92,\"locomotion\":\"BipedWaddle\",\"yawDegrees\":0,\"applyVinylMaterial\":true}");

        Check(PlayerProfile.Current.SaveAvatar("NaiwaProof", "naiwa.classic"), "save Naiwa profile");
        Check(PlayerProfile.Current.ToggleAccessory("naiwa.check_sign"), "equip check sign");

        yield return Press(Key.Digit1);
        yield return new WaitForSecondsRealtime(0.25f);
        yield return SelectCampus(0);
        yield return WaitFor(() => !CampusPackages.Busy, "xiasha ready");
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Press(Key.Enter);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Xiasha", "enter Xiasha");
        yield return WaitFor(() => FindAnyObjectByType<ExploreMode>() != null, "explore mode active");
        var explore = FindAnyObjectByType<ExploreMode>();
        yield return new WaitForSecondsRealtime(1.6f);
        explore.TestEnsureWalking();
        yield return new WaitForSecondsRealtime(0.35f);

        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
        yield return new WaitForSecondsRealtime(0.35f);
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.S, Key.A));
        yield return new WaitForSecondsRealtime(0.22f);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        yield return new WaitForSecondsRealtime(0.30f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-naiwa-wide");

        explore.TestEnsureWalking();
        yield return Press(Key.V);
        yield return new WaitForSecondsRealtime(0.45f);
        yield return Press(Key.V);
        yield return new WaitForSecondsRealtime(0.55f);
        yield return Shot("xiasha-naiwa-closeup");

        explore.TestEnsureWalking();
        yield return Press(Key.X);
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Shot("xiasha-emote-wheel");

        yield return Press(Key.Digit4);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-emote-shock");

        explore.TestSwitchAvatar("cat.orange");
        yield return new WaitForSecondsRealtime(1.0f);
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.S, Key.D));
        yield return new WaitForSecondsRealtime(0.26f);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        yield return new WaitForSecondsRealtime(0.35f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-cat-3d-closeup");

        // Showcase Exam-blessing Naidan wearing the 3D mortarboard accessory in Xiasha.
        explore.TestSwitchAvatar("naiwa.naidan", "naiwa.mortarboard");
        Check(PlayerProfile.Current.HasAccessory("naiwa.mortarboard"), "equip mortarboard on Naidan");
        yield return new WaitForSecondsRealtime(0.95f);
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.S));
        yield return new WaitForSecondsRealtime(0.24f);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        yield return new WaitForSecondsRealtime(0.35f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-naidan-mortarboard");

        // Showcase Naidan dynamic face expression: Wink & Tongue (dot-naiwa-1567)
        explore.TestSetExpressionMood(OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-naidan-wink-tongue");
        explore.TestSetExpressionMood(OpenCampus.Embodiment.NaiwaExpressionMood.Neutral);

        // Showcase Youth Naiwa live in Xiasha.
        explore.TestSwitchAvatar("naiwa.youth");
        yield return new WaitForSecondsRealtime(0.95f);
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.S));
        yield return new WaitForSecondsRealtime(0.24f);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        yield return new WaitForSecondsRealtime(0.35f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-youth-naiwa");

        // Showcase Youth Naiwa dynamic face expression: Puffed Angry (dot-naiwa-0235)
        explore.TestSetExpressionMood(OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-youth-puffed-angry");
        explore.TestSetExpressionMood(OpenCampus.Embodiment.NaiwaExpressionMood.Neutral);

        // Showcase extended canonical Naiwa family members: NaiShu, NaiDou, and NaiFen!
        explore.TestSwitchAvatar("naiwa.naishu");
        yield return new WaitForSecondsRealtime(0.90f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-naishu");

        explore.TestSwitchAvatar("naiwa.naidou");
        yield return new WaitForSecondsRealtime(0.90f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-naidou");

        explore.TestSwitchAvatar("naiwa.naifen");
        yield return new WaitForSecondsRealtime(0.90f);
        explore.TestEnsureWalking();
        yield return Shot("xiasha-naifen");

        // Switch to combed-hair Dapper Naiwa, open DIY & AI workshops, then place canonical Naiwa statues on campus.
        explore.TestSwitchAvatar("naiwa.dapper");
        yield return new WaitForSecondsRealtime(0.95f);
        explore.TestEnsureWalking();
        yield return Press(Key.K);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-diy-workshop");

        explore.TestSelectDiyTab(OpenCampus.DIY.DiyWorkshopGui.TabKind.AiGenerator);
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Shot("xiasha-ai-workshop");

        yield return Press(Key.Escape);
        yield return new WaitForSecondsRealtime(0.25f);
        explore.TestEnsureWalking();
        yield return explore.TestPlacePropById("prop.naiwa_sword_seal");
        explore.TestRotateLastProp(25f);
        yield return new WaitForSecondsRealtime(0.35f);

        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.D));
        yield return new WaitForSecondsRealtime(0.28f);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        yield return new WaitForSecondsRealtime(0.20f);

        yield return explore.TestPlacePropById("prop.naiwa_panic");
        explore.TestRotateLastProp(-25f);
        yield return new WaitForSecondsRealtime(0.55f);
        yield return Shot("xiasha-diy-placed-prop");

        // Enter 3D Photo Mode (P), orbit 28 degrees, test Player Real-Person Co-Photo (Standee3D + PostcardPip)!
        string selfieDir = Path.Combine(LocalRecords.Root, "Photos", "Selfie");
        Directory.CreateDirectory(selfieDir);
        string proofSelfiePath = Path.Combine(selfieDir, "player_selfie.png");
        WriteProofPlayerPortraitPng(proofSelfiePath);

        yield return Press(Key.P);
        yield return new WaitForSecondsRealtime(0.25f);
        explore.TestOrbitPhotoMode(168f, 4f, -0.6f);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-photo-mode");

        // Co-Photo Mode 1: 3D Foldbook Polaroid Standee right beside Dapper Naiwa with WarmFilm filter + ExamPass sticker + Co-Photo panel visible.
        Check(explore.TestLoadCoPhotoSelfie(proofSelfiePath), "load local player selfie for Co-Photo");
        explore.TestSetPhotoFilterAndSticker(
            OpenCampus.Embodiment.CoPhotoFilterKind.WarmFilm,
            OpenCampus.Embodiment.CoPhotoStickerKind.ExamPass);
        explore.TestSetCoPhoto(OpenCampus.Embodiment.CoPhotoCompositionMode.Standee3D, panelOpen: true);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("xiasha-cophoto-standee");

        // Capture a real Standee3D photo too so Photos/ has multiple distinct snapshots for the 3-frame North gallery wall!
        yield return Press(Key.Space);
        yield return new WaitForSecondsRealtime(0.55f);
        string standeePhotoPath = explore.TestLastSavedPhotoPath();

        // Co-Photo Mode 2: PostcardPip live viewfinder + export genuine composited Co-Photo PNG with WarmFilm + ExamPass seal!
        explore.TestSetCoPhoto(OpenCampus.Embodiment.CoPhotoCompositionMode.PostcardPip, panelOpen: false);
        yield return new WaitForSecondsRealtime(0.30f);
        yield return Shot("xiasha-cophoto-postcard");
        yield return Press(Key.Space);
        yield return new WaitForSecondsRealtime(0.55f);
        Check(explore.TestPhotoSavedExists(), "photo mode saved Co-Photo PNG snapshot on disk");
        string exportedCoPhotoPath = explore.TestLastSavedPhotoPath();
        File.Copy(exportedCoPhotoPath, Path.Combine(folder, "xiasha-cophoto-exported.png"), overwrite: true);

        // Capture In-Game Photo Album drawer ([L]) and pin the real Co-Photo to Center Club Gallery Frame #1!
        explore.TestSetCoPhoto(OpenCampus.Embodiment.CoPhotoCompositionMode.Off, panelOpen: false);
        explore.TestSetPhotoFilterAndSticker(
            OpenCampus.Embodiment.CoPhotoFilterKind.None,
            OpenCampus.Embodiment.CoPhotoStickerKind.None);
        explore.TestSetPhotoAlbumOpen(true);
        yield return new WaitForSecondsRealtime(0.30f);
        yield return Shot("xiasha-cophoto-album");
        Check(explore.TestPinSelectedAlbumPhotoToFrame(1), "pin Co-Photo from in-game Album to Club Wall center frame");
        explore.TestSetPhotoAlbumOpen(false);
        yield return Press(Key.Escape);
        yield return new WaitForSecondsRealtime(0.2f);

        // Keep Dapper Naiwa active and enter the Non-Origami Full-3D Club Studio Room (J).
        explore.TestEnsureWalking();
        yield return Press(Key.J);
        yield return new WaitForSecondsRealtime(1.8f);
        if (!string.IsNullOrEmpty(standeePhotoPath) && File.Exists(standeePhotoPath))
        {
            explore.TestPinClubGalleryFrame(0, standeePhotoPath);
            explore.TestPinClubGalleryFrame(2, standeePhotoPath);
        }
        explore.TestRefreshClubPhotoWall();
        yield return new WaitForSecondsRealtime(0.30f);
        yield return Shot("xiasha-club-studio-ui");

        // Collapse furniture drawer (Tab) for an unobstructed 3D Club Studio interior showcase.
        yield return Press(Key.Tab);
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Shot("xiasha-club-studio-3d");

        // Real loopback LAN Club Studio visiting & co-posing proof:
        // Host (Dapper Naiwa) hosts on 127.0.0.1:0 while TWO real TCP guests (Naidan + Mortarboard + WinkTongue
        // and Youth Naiwa + PuffedAngry) join, receive the SHA-256 layout_snapshot, co-pose live beside Host,
        // and exchange live quick-chat speech bubbles preserved in 3D Photo Mode!
        int clubHostPort = explore.TestStartClubLanHost();
        Check(clubHostPort > 0, "club studio LAN host bound ephemeral port");
        using (var proofGuestNaidan = new OpenCampus.ClubStudio.ClubStudioVisitService())
        using (var proofGuestYouth = new OpenCampus.ClubStudio.ClubStudioVisitService())
        {
            var naidanAvatar = new OpenCampus.ClubStudio.ClubVisitAvatarState
            {
                displayName = "ProofNaidan",
                actorId = "naiwa.naidan",
                accessoryIds = new[] { "naiwa.mortarboard" },
                localPos = new Vector3(0.86f, 0f, -1.90f),
                forward = new Vector3(-0.20f, 0f, -1f).normalized,
                emoteId = 0,
                expressionMood = (int)OpenCampus.Embodiment.NaiwaExpressionMood.WinkTongue,
                isMoving = false
            };
            var youthAvatar = new OpenCampus.ClubStudio.ClubVisitAvatarState
            {
                displayName = "ProofYouth",
                actorId = "naiwa.youth",
                accessoryIds = Array.Empty<string>(),
                localPos = new Vector3(-0.86f, 0f, -1.90f),
                forward = new Vector3(0.20f, 0f, -1f).normalized,
                emoteId = 0,
                expressionMood = (int)OpenCampus.Embodiment.NaiwaExpressionMood.PuffedAngry,
                isMoving = false
            };
            var hostEp = new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, clubHostPort);
            var connectTask1 = proofGuestNaidan.ConnectToHostAsync(hostEp, naidanAvatar, System.Threading.CancellationToken.None);
            var connectTask2 = proofGuestYouth.ConnectToHostAsync(hostEp, youthAvatar, System.Threading.CancellationToken.None);
            float connectStart = Time.realtimeSinceStartup;
            while ((!connectTask1.IsCompleted || !connectTask2.IsCompleted) && Time.realtimeSinceStartup - connectStart < 8f)
            {
                yield return null;
            }
            Check(connectTask1.IsCompleted && connectTask1.Result.Succeeded &&
                  connectTask2.IsCompleted && connectTask2.Result.Succeeded,
                  "both loopback club studio guests connected");

            // Host strikes Dapper Sword Seal while Naidan (WinkTongue) & Youth Naiwa (PuffedAngry) co-pose on either side
            // AND exchange real loopback quick-chat speech bubbles!
            explore.TestTriggerEmote(OpenCampus.Naiwa.MemeEmoteController.DapperSwordSealId);
            explore.TestSendClubQuickChat(0);
            var visitLabels = OpenCampus.ClubStudio.ClubStudioVisitLabels.LoadFromResources();
            string guestNaidanPhrase = visitLabels.quickChatPhrases.Length > 2 ? visitLabels.quickChatPhrases[2] : visitLabels.quickChatPhrases[0];
            string guestYouthPhrase = visitLabels.quickChatPhrases.Length > 3 ? visitLabels.quickChatPhrases[3] : visitLabels.quickChatPhrases[0];
            proofGuestNaidan.BroadcastChatBubble(2, guestNaidanPhrase, "ProofNaidan");
            proofGuestYouth.BroadcastChatBubble(3, guestYouthPhrase, "ProofYouth");
            for (int tick = 0; tick < 20; tick++)
            {
                proofGuestNaidan.BroadcastLocalAvatarState(naidanAvatar);
                proofGuestYouth.BroadcastLocalAvatarState(youthAvatar);
                yield return new WaitForSecondsRealtime(0.08f);
            }
            Check(explore.TestClubVisitorCount() >= 2, "two remote visitors spawned inside Club Studio");
            Check(explore.TestClubBubbleCount() >= 3, "host and both remote visitors display live quick-chat speech bubbles");
            yield return Shot("xiasha-club-studio-visit");

            // Enter 3D Photo Mode inside Club Studio and capture a real PNG preserving all 3 floating speech bubbles + North wall gallery frames!
            yield return Press(Key.P);
            yield return new WaitForSecondsRealtime(0.25f);
            explore.TestSetPhotoFilterAndSticker(
                OpenCampus.Embodiment.CoPhotoFilterKind.WarmFilm,
                OpenCampus.Embodiment.CoPhotoStickerKind.ClubMemory);
            explore.TestSendClubQuickChat(0);
            proofGuestNaidan.BroadcastChatBubble(2, guestNaidanPhrase, "ProofNaidan");
            proofGuestYouth.BroadcastChatBubble(3, guestYouthPhrase, "ProofYouth");
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Press(Key.Space);
            yield return new WaitForSecondsRealtime(0.55f);
            if (explore.TestPhotoSavedExists())
            {
                File.Copy(explore.TestLastSavedPhotoPath(), Path.Combine(folder, "xiasha-club-studio-bubble-photo.png"), overwrite: true);
            }
            explore.TestSetPhotoFilterAndSticker(
                OpenCampus.Embodiment.CoPhotoFilterKind.None,
                OpenCampus.Embodiment.CoPhotoStickerKind.None);
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.20f);

            // Also capture the LAN visiting drawer UI overlay (now with 6 quick-chat pills!) while actively hosting 2 visitors.
            explore.TestSetClubVisitDrawerOpen(true);
            yield return new WaitForSecondsRealtime(0.20f);
            yield return Shot("xiasha-club-studio-visit-ui");
            explore.TestSetClubVisitDrawerOpen(false);
            proofGuestNaidan.Stop();
            proofGuestYouth.Stop();
        }
        explore.TestStopClubLanVisit();
        yield return new WaitForSecondsRealtime(0.25f);

        yield return Press(Key.J);
        yield return new WaitForSecondsRealtime(0.3f);

        // Enter the 3D University History Hall (I) and capture the full interior view.
        explore.TestEnsureWalking();
        yield return Press(Key.I);
        yield return new WaitForSecondsRealtime(0.50f);
        Check(explore.TestIsInsideHistoryHall(), "entered 3D University History Hall via Key.I");
        yield return Shot("xiasha-history-hall-3d");

        // Select Chapter 0 (1911-1913) and open its commemorative archival plaque.
        explore.TestOpenHistoryHallChapter(0);
        yield return new WaitForSecondsRealtime(0.25f);
        Check(explore.TestIsHistoryPlaqueOpen(), "opened History Hall chapter 0 archival plaque");
        yield return Shot("xiasha-history-hall-plaque");

        // Exit the History Hall cleanly via Key.I.
        yield return Press(Key.I);
        yield return new WaitForSecondsRealtime(0.25f);
        if (explore.TestIsInsideHistoryHall())
        {
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.20f);
            if (explore.TestIsInsideHistoryHall())
            {
                yield return Press(Key.I);
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }
        Check(!explore.TestIsInsideHistoryHall(), "exited 3D University History Hall cleanly");

        var scan = EmbodimentBridge.RefreshDiyCatalog();
        Check(scan.Avatars.Count == 1 && scan.InvalidReports.Count == 0, "valid DIY avatar package loaded");
    }

    static void WriteProofPlayerPortraitPng(string path)
    {
        const int w = 256, h = 256;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    // Sunny campus sky & blossom backdrop
                    Color bg = Color.Lerp(new Color(0.98f, 0.89f, 0.78f), new Color(0.62f, 0.80f, 0.94f), ny);
                    // Stylized cheerful player silhouette (navy hoodie, warm face, glasses, happy smile)
                    float dxBody = (nx - 0.50f) / 0.34f;
                    float dyBody = (ny - 0.14f) / 0.30f;
                    if (dxBody * dxBody + dyBody * dyBody <= 1f) bg = new Color(0.16f, 0.28f, 0.44f);
                    float dxNeck = (nx - 0.50f) / 0.08f;
                    float dyNeck = (ny - 0.40f) / 0.08f;
                    if (dxNeck * dxNeck + dyNeck * dyNeck <= 1f) bg = new Color(0.95f, 0.78f, 0.66f);
                    float dxHair = (nx - 0.50f) / 0.22f;
                    float dyHair = (ny - 0.65f) / 0.24f;
                    if (dxHair * dxHair + dyHair * dyHair <= 1f) bg = new Color(0.18f, 0.14f, 0.13f);
                    float dxHead = (nx - 0.50f) / 0.18f;
                    float dyHead = (ny - 0.58f) / 0.20f;
                    if (dxHead * dxHead + dyHead * dyHead <= 1f)
                    {
                        bg = new Color(0.97f, 0.82f, 0.70f);
                        if (ny > 0.69f + 0.05f * Mathf.Sin((nx - 0.5f) * 14f)) bg = new Color(0.18f, 0.14f, 0.13f);
                    }
                    // Eyes & smile
                    float el = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.43f, 0.59f));
                    float er = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.57f, 0.59f));
                    if (el < 0.022f || er < 0.022f) bg = new Color(0.14f, 0.12f, 0.12f);
                    float bl = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.39f, 0.54f));
                    float br = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.61f, 0.54f));
                    if (bl < 0.032f || br < 0.032f) bg = Color.Lerp(bg, new Color(0.95f, 0.56f, 0.54f), 0.45f);
                    float smileY = 0.51f + 0.25f * (nx - 0.50f) * (nx - 0.50f) * 8f;
                    if (Mathf.Abs(nx - 0.50f) < 0.065f && Mathf.Abs(ny - smileY) < 0.010f) bg = new Color(0.72f, 0.25f, 0.22f);
                    pixels[y * w + x] = (Color32)bg;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
        }
        finally
        {
            DestroyImmediate(tex);
        }
    }
}

public partial class Letter
{
    internal void JoinWalkTest()=>SelectMode(1);
}
internal sealed partial class ExploreMode
{
    internal CampusSupper TestMeal=>supper;
    internal void TestEnsureWalking()
    {
        if (page == Page.Pause || page == Page.Prepare) Turn(Page.Walking);
    }
    internal void TestSwitchAvatar(string actorId, params string[] desiredAccessories)
    {
        if (EmbodimentBridge.Catalog.TryGetActor(actorId, out var def))
        {
            string[] knownAccessories =
            {
                "naiwa.check_sign",
                "naiwa.mortarboard",
                "naiwa.parted_hair",
                "naiwa.sunglasses",
                "naiwa.hoodie_mask",
                "naiwa.blush"
            };
            PlayerProfile.Current.SaveAvatar(PlayerProfile.Current.id, def.id);
            for (int i = 0; i < knownAccessories.Length; i++)
            {
                bool shouldEquip = desiredAccessories != null && Array.IndexOf(desiredAccessories, knownAccessories[i]) >= 0;
                if (PlayerProfile.Current.HasAccessory(knownAccessories[i]) != shouldEquip)
                {
                    PlayerProfile.Current.ToggleAccessory(knownAccessories[i]);
                }
            }
            walker.SwitchAvatar(def);
            climate.RefreshLantern();
        }
    }
    internal void TestSelectDiyTab(OpenCampus.DIY.DiyWorkshopGui.TabKind tab)
    {
        diyWorkshop?.SelectTab(tab);
    }
    internal IEnumerator TestPlacePropById(string propId)
    {
        if (diyPropPlacer == null) yield break;
        OpenCampus.DIY.DiyPropDefinition found = null;
        for (int i = 0; i < diyPropPlacer.AvailableProps.Count; i++)
        {
            if (diyPropPlacer.AvailableProps[i].id == propId) { found = diyPropPlacer.AvailableProps[i]; break; }
        }
        found ??= diyPropPlacer.AvailableProps.Count > 0 ? diyPropPlacer.AvailableProps[0] : null;
        if (found == null) yield break;
        var task = diyPropPlacer.PlacePropInFrontAsync(
            found,
            new OpenCampus.DIY.DiyPlayerPose(Here, walker.ForwardDirection, trail.Sample));
        while (!task.IsCompleted) yield return null;
        if (!task.Result.Succeeded)
            throw new InvalidOperationException("DIY prop placement failed: " + task.Result.StatusMessage);
    }
    internal void TestRotateLastProp(float deltaYaw)
    {
        diyPropPlacer?.RotateLastProp(deltaYaw);
    }
    internal void TestOrbitPhotoMode(float yaw, float pitch, float zoom)
    {
        photoMode?.AdjustOrbit(yaw, pitch);
        photoMode?.AdjustZoom(zoom);
    }
    internal void TestSetExpressionMood(OpenCampus.Embodiment.NaiwaExpressionMood mood)
    {
        emoteController?.SetExpressionMood(mood);
    }
    internal void TestTriggerEmote(int emoteId)
    {
        emoteController?.Trigger(emoteId);
    }
    internal int TestStartClubLanHost()
    {
        return clubStudio != null ? clubStudio.StartLanHosting(System.Net.IPAddress.Loopback, 0) : 0;
    }
    internal void TestStopClubLanVisit()
    {
        clubStudio?.StopLanVisit();
    }
    internal void TestSetClubVisitDrawerOpen(bool open)
    {
        if (clubStudio != null) clubStudio.IsVisitDrawerOpen = open;
    }
    internal int TestClubVisitorCount()
    {
        return clubStudio != null ? clubStudio.RemoteVisitorCount : 0;
    }
    internal bool TestPhotoSavedExists()
    {
        return photoMode != null && !string.IsNullOrEmpty(photoMode.LastSavedPath) && File.Exists(photoMode.LastSavedPath);
    }
    internal string TestLastSavedPhotoPath()
    {
        return photoMode != null ? photoMode.LastSavedPath : string.Empty;
    }
    internal bool TestLoadCoPhotoSelfie(string path)
    {
        return photoMode != null && photoMode.CoPhoto.TryLoadImageFile(path, out _);
    }
    internal void TestSetCoPhoto(OpenCampus.Embodiment.CoPhotoCompositionMode mode, bool panelOpen)
    {
        if (photoMode == null) return;
        photoMode.SetCoPhotoMode(mode);
        photoMode.IsCoPhotoPanelOpen = panelOpen;
    }
    internal void TestSetPhotoFilterAndSticker(
        OpenCampus.Embodiment.CoPhotoFilterKind filter,
        OpenCampus.Embodiment.CoPhotoStickerKind sticker)
    {
        if (photoMode == null) return;
        photoMode.SetFilter(filter);
        photoMode.SetSticker(sticker);
    }
    internal void TestSetPhotoAlbumOpen(bool open)
    {
        if (photoMode == null) return;
        if (open) photoMode.RefreshAlbum();
        photoMode.IsAlbumOpen = open;
    }
    internal bool TestPinSelectedAlbumPhotoToFrame(int frameIndex)
    {
        return photoMode != null && photoMode.PinSelectedAlbumPhotoToClubFrame(frameIndex);
    }
    internal void TestSendClubQuickChat(int phraseIndex)
    {
        clubStudio?.SendQuickChat(phraseIndex, PlayerProfile.Current.id);
    }
    internal int TestClubBubbleCount()
    {
        return clubStudio != null ? clubStudio.ActiveChatBubbles.Count : 0;
    }
    internal bool TestPinClubGalleryFrame(int frameIndex, string path)
    {
        return clubStudio != null && clubStudio.PinPhotoToGalleryFrame(frameIndex, path, out _);
    }
    internal void TestRefreshClubPhotoWall()
    {
        clubStudio?.RefreshPhotoWall();
    }
    internal bool TestIsInsideHistoryHall()
    {
        return historyHall != null && historyHall.IsInside;
    }
    internal bool TestIsHistoryPlaqueOpen()
    {
        return historyHall != null && historyHall.IsPlaqueOpen;
    }
    internal void TestOpenHistoryHallChapter(int chapterIndex)
    {
        if (historyHall == null || !historyHall.IsInside) return;
        historyHall.SelectChapter(chapterIndex, teleportNearExhibit: true);
        historyHall.OpenSelectedPlaque();
    }
    internal IEnumerator TestPlaceFirstProp()
    {
        if (diyPropPlacer == null || diyPropPlacer.AvailableProps.Count == 0) yield break;
        var task = diyPropPlacer.PlacePropInFrontAsync(
            diyPropPlacer.AvailableProps[0],
            new OpenCampus.DIY.DiyPlayerPose(Here, walker.ForwardDirection, trail.Sample));
        while (!task.IsCompleted) yield return null;
        if (!task.Result.Succeeded)
            throw new InvalidOperationException("DIY prop placement failed: " + task.Result.StatusMessage);
    }
    internal void WalkMeal()
    {
        Vector3 old=trail.Position;
        trail.Step(Vector3.zero,.42f,0);
        if(supper.Step(trail.Moving,trail.Position-old))Turn(Page.Supper);
        Frame(trail.Position-old,false,.06f);
    }
}
public sealed partial class CampusVisit
{
    internal CampusSupper TestMeal=>supper;
    internal void WalkMeal()
    {
        Vector3 old=trail.Position;
        trail.Step(Vector3.zero,.42f);
        if(supper.Step(trail.Moving,trail.Position-old))Turn(Page.Supper);
        Frame(Here-old,.06f);
    }
}
#endif
