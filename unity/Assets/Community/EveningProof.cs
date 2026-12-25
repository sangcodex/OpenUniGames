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
        Check(room.State.fireSkin==PaperCast.Skin(Figure.Pilot) && room.State.waterSkin==PaperCast.Skin(Figure.Lion),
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
        Check(room.State.fireSkin==PaperCast.Skin(Figure.Panda),"select a new stage reader");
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
}

public partial class Letter
{
    internal void JoinWalkTest()=>SelectMode(1);
}
internal sealed partial class ExploreMode
{
    internal CampusSupper TestMeal=>supper;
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
