#if CAMPUS_PLAYTEST || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class TandemDriver
{
    internal void RefreshProof()=>letter.ShowTandem(this);
    bool proofDriving;
    internal bool ProofNetwork;
    float nextInput;
    internal TandemKeys WalkInput(bool fire,bool overNetwork)
    {
        var s=State;
        var input=new TandemKeys{skin=fire?s.fireSkin:s.waterSkin,epoch=s.epoch};
        if(s.finished)return input;
        if(s.waiting || s.clear)
        {
            input.enter=(s.waiting||s.exit>=1)&&!(fire?s.fireReady:s.waterReady);
        }
        else
        {
            var stop=Story.At(s);
            int choice=fire?s.fireVote:s.waterVote;
            bool near=fire?s.nearA:s.nearB;
            bool moving=fire?s.movingA:s.movingB;
            bool received=fire?s.firePress:s.waterPress;
            input.meet=!near&&!moving;
            input.tool=near;
            if(fire&&s.handed&&s.gates<Story.ringU.Length)
            {
                float offset=Story.ringX[s.gates]-s.drift;
                if(Abs(offset)>.23f)input.x=offset<0?-1:1;
            }
            input.enter=near && stop.kind switch
            {
                AfterClass.Activity.Search=>!received,
                AfterClass.Activity.Cipher=>choice!=(fire?stop.codeA:stop.codeB),
                AfterClass.Activity.Exposure=>Story.Lit(s.beatTime)&&!received,
                AfterClass.Activity.Supper=>choice!=(fire?0:1),
                AfterClass.Activity.Flight=>!fire && (!s.handed?s.firing:s.primed>=1),
                _=>false
            };
        }
        if(overNetwork&&(input.meet||input.enter))
        {
            if(Time.realtimeSinceStartup<nextInput)input.meet=input.enter=false;
            else nextInput=Time.realtimeSinceStartup+.34f;
        }
        return input;
    }
    internal void JourneyStep()
    {
        proofDriving=true;
        Journey.Advance(WalkInput(true,false),WalkInput(false,false),.055f);
    }
    internal void ProofStep(){ proofDriving=true;Progress(game,Book); }
    static void Progress(TandemGame game,TandemBook book)
    {
        var s=game.Scene;
        TandemKeys Hands(bool fire)
        {
            var spot=fire?s.fireGoal:s.waterGoal;
            var at=fire?s.fire:s.water;
            if(s.chapter==1 && at.x*spot.x<0 && !s.clear)
                spot=at.z<=-2?new Vector3(spot.x,0,-2.4f):new Vector3(at.x,0,-2.6f);
            if(s.chapter==1&&Abs(at.x)<book.pier.x+.3f&&!s.clear)spot.z=-2.35f;
            int Axis(float v)=>Abs(v)<.22f?0:v>0?1:-1;
            return new TandemKeys {skin=fire?s.fireSkin:s.waterSkin,outfit=fire?2:1,
                x=Axis(spot.x-at.x),z=Axis(spot.z-at.z),tool=!(s.chapter==0&&s.beat==0&&fire),hold=true,
                enter=s.waiting || s.clear&&s.exit>=1};
        }
        game.Advance(Hands(true),Hands(false),.04f);
    }
#if UNITY_EDITOR
    public static void CheckLetters()
    {
        if(!Application.isBatchMode || !LocalRecords.Prefix.StartsWith("Foldbook.QA.OCCheck",StringComparison.Ordinal) ||
            Directory.Exists(LocalRecords.Root))throw new ArgumentException("Use an unused OCCheck profile");
        var book=TandemBook.Read();
        var record=new TandemRecord();
        string slot=LocalRecords.Prefix+"Foldbook.Tandem.1";
        var game=new TandemGame(book,record,slot,0,2,3);
        for(int i=0;i<400;i++)game.Advance(new TandemKeys{enter=i==0},new TandemKeys(),.04f);
        if(!game.Scene.waiting)throw new InvalidDataException("One player started alone");
        game.Advance(new TandemKeys(),new TandemKeys{enter=true},.04f);
        int flags=0;
        for(int i=0;i<5000&&!game.Scene.finished;i++)
        {
            var s=game.Scene;
            if(s.retry>0||s.fireHurt!=0||s.waterHurt!=0)
                throw new InvalidDataException($"Unprotected player: {s.chapter}/{s.beat} at {s.fire} / {s.water}");
            if(s.handed)flags|=1<<s.chapter;
            Progress(game,book);
        }
        var done=TandemRecord.Load(slot);
        var state=game.Scene;
        if(!state.finished || flags!=5 || done.chapter!=3 || !done.complete || done.supper!=3)
            throw new InvalidDataException($"Missing ending: {state.chapter}/{state.beat}, {state.fire}, {state.water}, {flags}, {done.supper}");
        foreach(Figure actor in PaperCast.Readers)
        {
            var p=new PlayerProfile{model=actor};
            if(PlayerProfile.Costume(p.Look).model!=actor || PaperCast.Reader(PaperCast.Skin(actor))!=actor)
                throw new InvalidDataException("Lost costume "+actor);
        }
        Debug.Log($"CHECK Four chapters, two handoffs, meal votes and {PaperCast.Readers.Length} saved appearances passed");
    }
#endif
}
#endif
