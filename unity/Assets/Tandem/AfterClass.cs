using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

// The itinerary uses the same named entrances as the authored 3D campus. No stage-space coordinates.
[Serializable]
internal sealed class AfterClass
{
    internal enum Activity { Search, Cipher, Flight, Exposure, Reunion, Supper }
    [Serializable] internal sealed class Stop
    {
        public string title,placeA,placeB,a,b,next,taskA,taskB,lineA,lineB,reply;
        public float ax,az,bx,bz;
        public int codeA,codeB;
        public Activity kind;
        public Vector3 Goal(bool first) => Entrance(first?a:b)+
            (first?new Vector3(ax,0,az):new Vector3(bx,0,bz));
    }
    public Stop[] stops;
    public string title,series,tagline,shortName,route,lan,ready,waiting,book,reach,near,walking,stalled,received,
        open,hint,knot,match,say,caption,solo,help,stamp,delivered,join,final,sent,launch,land,light,again,signal,depart,turn;
    public string[] names,signs,keys,focus,menus,replies;
    public float speed,reachRadius,holdTime,readTime,windSeconds,clockSeconds;
    public int saveVersion;
    public float[] ringU,ringX;
    public float steerSpeed,ringRadius,arcHeight;
    public string steer,miss,wind,aim;
    internal static AfterClass Read()
    {
        var copy=JsonUtility.FromJson<AfterClass>(Resources.Load<TextAsset>("AfterClassZh").text);
        if(copy?.stops?.Length!=8 || copy.keys?.Length!=2 || copy.menus?.Length!=2 || copy.focus?.Length!=3 ||
            copy.ringX?.Length!=2 || copy.ringU?.Length!=2 || !(copy.ringU[0]>0 && copy.ringU[1]>copy.ringU[0] && copy.ringU[1]<1) ||
            !(copy.ringRadius>0 && copy.arcHeight>0 && copy.steerSpeed>0) || copy.signs?.Length!=3 || copy.replies?.Length!=3 || copy.names?.Length!=2 || copy.saveVersion!=1 ||
            !(copy.speed>0 && copy.reachRadius>0 && copy.holdTime>0 && copy.windSeconds>0 && copy.readTime>0 && copy.clockSeconds>0))
            throw new InvalidDataException("Incomplete campus itinerary");
        foreach(var stop in copy.stops)
        {
            if(stop==null || !Enum.IsDefined(typeof(Activity),stop.kind) || stop.codeA is <0 or >2 || stop.codeB is <0 or >2 ||
                !float.IsFinite(stop.Goal(true).sqrMagnitude+stop.Goal(false).sqrMagnitude))
                throw new InvalidDataException("Invalid stop");
            if(stop.kind==Activity.Flight)Entrance(stop.next);
        }
        return copy;
    }
    internal static Vector3 Entrance(string key)
    {
        var atlas=CampusAtlas.Current;
        foreach(var site in atlas.site)if(site.id==key)return site.origin+site.entry;
        foreach(var place in atlas.places)if(place.id==key)return place.Front;
        throw new InvalidDataException("Unknown itinerary stop "+key);
    }
    internal Stop At(TandemScene s)=>stops[s.chapter*2+s.beat];
    internal bool Near(Vector3 feet,Vector3 target)=>Vector3.Distance(feet,target)<=reachRadius;
    internal bool Lit(float seconds)=>Repeat(seconds,clockSeconds)<clockSeconds*.42f;
}

// Only the owning peer moves the two collision-tested travellers and advances the joint bookmark.
internal sealed class CampusJourney
{
    readonly AfterClass story;
    readonly TandemRecord record;
    readonly string slot;
    readonly ExploreTrail left,right;
    readonly ExploreGround ground;
    readonly TandemBook motion;
    readonly TandemScene s;
    float jumpA,jumpB;
    internal TandemScene Scene=>s;
    internal bool Failed {get;private set;}
    internal CampusJourney(Letter.ExploreStage world,AfterClass story,TandemBook motion,TandemRecord record,
        string slot,int chapter,int owner,int guest)
    {
        this.story=story;
        this.record=record;
        this.motion=motion;
        this.slot=slot;
        ground=new ExploreGround(world.World,world.Floors);
        int page=Clamp(chapter,0,record.chapter);
        int beat=page==record.chapter&&!record.complete?record.bookmark:0;
        s=new TandemScene{chapter=page,beat=beat,fireSkin=owner,waterSkin=guest,waiting=true,speech=-1};
        int step=page*2+beat;
        var start=AfterClass.Entrance("FlightGate");
        Vector3 Spawn(bool fire)
        {
            if(step==0)return start+Vector3.right*(fire?.68f:-.68f);
            var prior=story.stops[step-1];
            return Grounded(!fire&&prior.kind==AfterClass.Activity.Flight?AfterClass.Entrance(prior.next):prior.Goal(fire));
        }
        left=new ExploreTrail(world.World,world.Floors,Spawn(true),null);
        right=new ExploreTrail(world.World,world.Floors,Spawn(false),null);
        s.fire=left.Position;s.water=right.Position;
        Begin();
    }
    Vector3 Grounded(Vector3 p)
    {
        if(!ground.Sample(p,out float h)&&!ExploreRelocation.Nearest(ground,ref p,out h))
            throw new InvalidDataException("Unreachable campus lantern at "+p);
        p.y=h;
        return p;
    }
    void Begin()
    {
        var stop=story.At(s);
        s.epoch++;
        s.fireGoal=Grounded(stop.Goal(true));
        s.waterGoal=Grounded(stop.Goal(false));
        s.beatTime=s.turn=s.progress=s.primed=s.exit=0;
        s.fireVote=s.waterVote=s.gates=0;
        s.drift=s.retry=0;
        s.nearA=s.nearB=false;
        s.fireReady=s.waterReady=s.clear=s.handed=s.firePress=s.waterPress=s.shield=false;
        s.blockedA=s.blockedB=s.movingA=s.movingB=false;
        left.Cancel();right.Cancel();
    }
    internal void Reinvite()
    {
        s.fireReady=s.waterReady=false;
        s.epoch++;
    }
    void Store()
    {
        try{record.Save(slot);Failed=false;}
        catch(PlayerPrefsException){Failed=true;}
    }
    void Forward()
    {
        int n=s.chapter*2+s.beat+1;
        if(n==story.stops.Length)
        {
            s.finished=true;
            record.complete=true;
            record.supper=s.ending+1;
            Store();
            return;
        }
        s.chapter=n/2;
        s.beat=n%2;
        if(n>record.chapter*2+record.bookmark)
        {
            record.chapter=s.chapter;
            record.bookmark=s.beat;
            Store();
        }
        Begin();
    }
    float Step(ExploreTrail walker,TandemKeys input,Vector3 goal,ref float jump,ref float yaw,ref bool blocked,float dt)
    {
        if(input.jump && jump<=0)jump=motion.jumpDuration;
        jump=Max(0,jump-dt);
        float u=jump/motion.jumpDuration;
        float air=4*motion.jumpHeight*u*(1-u);
        if(input.meet)
        {
            if(walker.Moving)walker.Cancel();
            else if(!story.Near(walker.Position,goal))blocked=!walker.Aim(goal);
        }
        yaw=Repeat(yaw+input.turn*100*dt,360);
        var dir=Quaternion.Euler(0,yaw,0)*new Vector3(input.x,0,input.z);
        if(dir.sqrMagnitude>0)blocked=false;
        walker.Step(dir,story.speed*dt,air);
        if(walker.Moving&&story.Near(walker.Position,goal))walker.Cancel();
        return air;
    }
    internal void Advance(TandemKeys a,TandemKeys b,float dt)
    {
        if(s.finished)return;
        if(a.toggle||b.toggle){s.paused=!s.paused;s.epoch++;return;}
        if(s.paused)return;
        if(s.waiting)
        {
            if(!s.fireReady)s.fireSkin=a.skin;
            if(!s.waterReady)s.waterSkin=b.skin;
            if(a.enter)s.fireReady=!s.fireReady;
            if(b.enter)s.waterReady=!s.waterReady;
            if(s.fireReady&&s.waterReady){s.waiting=false;Reinvite();}
            return;
        }
        s.time+=dt;
        s.beatTime+=dt;
        if(a.emote is >=1 and <=6) s.fireEmote=a.emote;
        else if(a.x!=0 || a.z!=0 || a.jump) s.fireEmote=0;
        if(b.emote is >=1 and <=6) s.waterEmote=b.emote;
        else if(b.x!=0 || b.z!=0 || b.jump) s.waterEmote=0;
        if(s.clear)
        {
            s.exit=Min(1,s.exit+dt/story.readTime);
            if(s.exit<1)return;
            if(a.enter)s.fireReady=true;
            if(b.enter)s.waterReady=true;
            if(s.fireReady&&s.waterReady)Forward();
            return;
        }
        bool flying=s.handed&&s.primed<1;
        if(!flying)s.fireAir=Step(left,a,s.fireGoal,ref jumpA,ref s.yawA,ref s.blockedA,dt);
        s.waterAir=Step(right,b,s.waterGoal,ref jumpB,ref s.yawB,ref s.blockedB,dt);
        s.fire=left.Position;s.water=right.Position;
        s.movingA=left.Moving;s.movingB=right.Moving;
        bool hereA=story.Near(s.fire,s.fireGoal)&&s.fireAir<=0;
        bool hereB=story.Near(s.water,s.waterGoal)&&s.waterAir<=0;
        s.firing=a.tool&&hereA;s.pouring=b.tool&&hereB;
        s.nearA=hereA;s.nearB=hereB;
        bool actA=hereA&&a.enter,actB=hereB&&b.enter;
        var stop=story.At(s);
        void Hold(bool ready)=>s.progress=MoveTowards(s.progress,ready?1:0,dt/story.holdTime);
        switch(stop.kind)
        {
            case AfterClass.Activity.Search:
                s.firePress|=actA;s.waterPress|=actB;
                s.progress=(s.firePress?.5f:0)+(s.waterPress?.5f:0);
                break;
            case AfterClass.Activity.Cipher:
                if(actA)s.fireVote=(s.fireVote+1)%story.signs.Length;
                if(actB)s.waterVote=(s.waterVote+1)%story.signs.Length;
                s.firePress=s.fireVote==stop.codeA;s.waterPress=s.waterVote==stop.codeB;
                Hold(s.firing&&s.pouring&&s.firePress&&s.waterPress);
                break;
            case AfterClass.Activity.Flight:
                if(!s.handed && s.firing && actB)
                {
                    s.handed=true;
                    left.Cancel();
                    s.epoch++;
                    s.waterGoal=Grounded(AfterClass.Entrance(stop.next));
                    s.nearB=false;
                    return;
                }
                if(s.handed)
                {
                    s.retry=Max(0,s.retry-dt);
                    if(s.gates<story.ringU.Length)
                    {
                        s.drift=Clamp(s.drift+a.x*dt*story.steerSpeed,-3,3);
                        float gate=story.ringU[s.gates];
                        if(s.firing)s.primed=Min(gate,s.primed+dt/story.windSeconds);
                        if(s.primed>=gate)
                        {
                            if(Abs(s.drift-story.ringX[s.gates])<=story.ringRadius)
                            {s.gates++;s.retry=0;}
                            else
                            {
                                s.retry=story.holdTime;
                                s.primed=Max(0,gate-.19f);
                            }
                        }
                    }
                    else
                    {
                        s.drift=MoveTowards(s.drift,0,dt*story.steerSpeed);
                        if(s.firing)s.primed=Min(1,s.primed+dt/story.windSeconds);
                    }
                    s.progress=s.primed*.85f;
                    if(s.primed>=1&&actB)s.progress=1;
                }
                break;
            case AfterClass.Activity.Exposure:
                s.shield=story.Lit(s.beatTime);
                if(!s.shield){s.firePress=s.waterPress=false;}
                else {s.firePress|=actA;s.waterPress|=actB;}
                s.progress=s.firePress&&s.waterPress?1:s.firePress||s.waterPress?.5f:0;
                break;
            case AfterClass.Activity.Reunion:
                Hold(s.firing&&s.pouring);
                break;
            case AfterClass.Activity.Supper:
                if(actA)s.fireVote=1-s.fireVote;
                if(actB)s.waterVote=1-s.waterVote;
                Hold(s.firing&&s.pouring);
                if(s.progress>=1)s.ending=s.fireVote==s.waterVote?s.fireVote:2;
                break;
        }
        if(s.progress<1)return;
        left.Cancel();right.Cancel();
        s.clear=true;
        s.fireReady=s.waterReady=false;
        s.epoch++;
    }
}
