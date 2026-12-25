using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;
using Activity = CampusDirectory.Activity;
using Building = CampusDirectory.Building;

public sealed partial class CampusVisit
{
    static readonly Rect FloorsTag=new(642,75,187,36), BulletinTag=new(842,75,205,36);
    static readonly Rect ActivityTag=new(642,120,405,39);
    static readonly Rect DirectoryBack=new(849,90,117,41), ActivityBack=new(406,481,192,49);
    static readonly Rect ActivityGo=new(620,481,247,49);
    static Rect DirectoryRow(int i) => new(312,172+i*52,656,46);
    Building lastBuilding;
    int lastStorey=-1;
    bool fromBulletin;
    Activity[] Events => sheet.directory.streets.events;
    string Progress => Data.completed.Count+" / "+Events.Length;

    void LetterDirectory()
    {
        void Set(Transform parent,CampusDirectory.Label l,float offset)
        {
            var turn=Quaternion.Euler(0,l.yaw,0);
            var p=new Vector3(l.x,l.y,l.z)+turn*Vector3.back*offset;
            // The bookplate dimensions are in metres. Count the thin Latin
            // characters in a floor number separately from full-width CJK.
            float units=0;
            foreach (char c in l.text) units+=c==' '?.33f:c<128?.62f:1;
            var ink=Paper.Label(parent,l.text,p.x,p.y,p.z,Min(l.height,l.width/Max(1,units)),l.ink);
            ink.localRotation=turn;
            var print=ink.GetComponent<MeshRenderer>();
            print.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            print.receiveShadows=false;
        }
        foreach (var b in sheet.directory.buildings)
        {
            var root=halls.Part(b.site);
            foreach (var l in b.labels) Set(root,l,.04f);
        }
        foreach (var label in sheet.directory.streets.labels)
            Set(gardens.Part(label.site),label,.014f);
    }

    void ResumeActivity()
    {
        activeEvent=sheet.directory==null || Data.accepted.Count==0 ? null :
            Array.Find(Events,a=>a.id==Data.accepted[^1]);
    }

    static string FloorId(Building b,int i) => b.site+"/"+(i+1);
    void FindActivity()
    {
        var b=room?.directory;
        if (b!=null && !b.OnStairs(Here.y))
        {
            int i=b.Index(Here.y);
            if (lastBuilding!=b || lastStorey!=i)
            {
                lastBuilding=b;
                lastStorey=i;
                string key=FloorId(b,i);
                if (!Data.floors.Contains(key)) { Data.floors.Add(key); dirty=true; }
            }
        }
        float best=spec.reach*spec.reach;
        foreach (var a in Events)
        {
            if (room==null)
            {
                float d=(Here-a.Board).sqrMagnitude;
                if (d<best) { eventAt=a; best=d; }
            }
            else if (a.building==b && a.AtGoal(Here) && Data.accepted.Contains(a.id))
            {
                eventAt=a;
                return;
            }
        }
    }

    bool DirectoryRequest(Keyboard k,bool click)
    {
        if (sheet.directory==null || voyage.Busy || jump>0) return false;
        var b=room?.directory;
        bool free=!rig.LookMode.Enabled;
        if (b!=null && (k!=null && k.lKey.wasPressedThisFrame || free && ui.Hit(FloorsTag)))
        {
            Turn(Page.Floors);
            choice=b.Index(Here.y);
            return true;
        }
        if (b!=null && k!=null && (k.pageUpKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame))
        {
            bool up=k.pageUpKey.wasPressedThisFrame;
            int i=b.Index(Here.y);
            if (up ? Here.y>=b.At(i,0,0).y-.02f : Here.y<=b.At(i,0,0).y+.02f) i+=up?1:-1;
            if ((uint)i<b.Count) SelectFloor(i);
            else Tell(up?W.directory.topFloor:W.directory.groundFloor);
            return true;
        }
        if (k!=null && k.kKey.wasPressedThisFrame || free && ui.Hit(BulletinTag))
        {
            Turn(Page.Activities);
            choice=Max(0,Array.IndexOf(Events,eventAt??activeEvent));
            return true;
        }
        if ((eventAt??activeEvent)!=null && (free && ui.Hit(ActivityTag) || k!=null && k.qKey.wasPressedThisFrame))
        {
            ShowEvent(eventAt??activeEvent,false);
            return true;
        }
        if (click && free && (b!=null && ui.Over(FloorsTag) || ui.Over(BulletinTag) ||
            (eventAt??activeEvent)!=null && ui.Over(ActivityTag)))
            return true;
        return false;
    }

    void ShowEvent(Activity a,bool listed)
    {
        selectedEvent=a;
        fromBulletin=listed;
        Turn(Page.Event);
    }

    void SelectFloor(int i)
    {
        var b=room.directory;
        supper.Stop();
        if (page!=Page.Walking) Turn(Page.Walking);
        target=null;
        if (!trail.AimFloor(b,i)) { Tell(W.blocked); return; }
        Data.bearing=Repeat(room.angle,360);
        dirty=true;
        Tell(string.Format(W.directory.goFloor,i+1,b.titles[i]));
    }

    void DirectoryInput(Keyboard k)
    {
        bool levels=page==Page.Floors;
        int count=levels?room.directory.Count:Events.Length;
        if (ui.Hit(DirectoryBack) || k!=null && (k.escapeKey.wasPressedThisFrame ||
            (levels?k.lKey:k.kKey).wasPressedThisFrame)) { Turn(Page.Walking); return; }
        int id=-1;
        if (k!=null)
        {
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) choice=(choice+count-1)%count;
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) choice=(choice+1)%count;
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) id=choice;
        }
        for (int i=0;i<count;i++)
            if (ui.Hit(DirectoryRow(i)) || k!=null && i<9 && k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) id=i;
        if (id<0) return;
        if (levels) SelectFloor(id);
        else ShowEvent(Events[id],true);
    }

    bool CanFinish(Activity a) => Data.accepted.Contains(a.id) && a.AtGoal(Here) && jump<=0;
    bool CanRead(Activity a) => eventAt==a && room==null && jump<=0;

    void EventInput(Keyboard k)
    {
        var a=selectedEvent;
        bool back=ui.Hit(ActivityBack) || k!=null && k.escapeKey.wasPressedThisFrame;
        bool submit=ui.Hit(ActivityGo) || k!=null && (k.enterKey.wasPressedThisFrame ||
                    k.eKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame);
        if (back || submit && Data.completed.Contains(a.id))
        {
            Turn(fromBulletin?Page.Activities:Page.Walking);
            if (fromBulletin) choice=Array.IndexOf(Events,a);
            return;
        }
        if (!submit) return;
        target=null;
        if (CanFinish(a))
        {
            trail.Cancel();
            Data.accepted.Remove(a.id);
            Data.completed.Add(a.id);
            ResumeActivity();
            dirty=true;
            sound.Pick(true);
            Turn(Page.ActivityDone);
            return;
        }
        bool accepted=Data.accepted.Contains(a.id);
        if (accepted || CanRead(a))
        {
            supper.Stop();
            Data.accepted.Remove(a.id);
            Data.accepted.Add(a.id);
            activeEvent=a;
            dirty=true;
            Turn(Page.Walking);
            if (trail.AimFloor(a.building,a.floor-1,a.Goal,false)) Tell(a.hint);
            else Tell(W.blocked);
            return;
        }
        supper.Stop();
        Turn(Page.Walking);
        if (trail.Top(a.Approach(),out var first,true) && trail.Aim(first) ||
            trail.Top(a.Approach(true),out var second,true) && trail.Aim(second))
            Tell(string.Format(W.directory.readPosterHint,a.heading));
        else Tell(W.blocked);
    }

    void DirectoryHud()
    {
        var d=W.directory;
        var b=room?.directory;
        if (b!=null) ui.Button(TouchDeck.Enabled?d.floorsTab:"L   "+d.floorsTab,FloorsTag,ui.Over(FloorsTag),16);
        ui.Button((TouchDeck.Enabled?"":"K   ")+d.activitiesTab+"    "+Progress,BulletinTag,ui.Over(BulletinTag),16);
        var a=eventAt??activeEvent;
        if (a==null || jump>0) return;
        string verb=CanFinish(a)?d.submitRecord:CanRead(a)?d.readPoster:d.viewProgress;
        ui.Button((TouchDeck.Enabled?"":"Q   ")+verb+"    \u00b7    "+a.title,ActivityTag,eventAt!=null,16);
    }

    string DirectoryHint()
    {
        if (sheet.directory==null || voyage.Riding) return null;
        var d=W.directory;
        var b=room?.directory;
        if (eventAt!=null && CanFinish(eventAt)) return d.activityGoalHint;
        if (activeEvent!=null && !trail.Moving && b==activeEvent.building) return activeEvent.hint;
        if (b==null) return null;
        if (b.OnStairs(Here.y)) return d.stairTurnHint;
        int i=b.Index(Here.y);
        var head=(i+1)+"F    "+b.titles[i];
        if (b.Count>1 && (Here-b.At(i,b.stairX,b.startZ)).sqrMagnitude<12)
            head+=i==0?d.stairUp:i+1==b.Count?d.stairDown:d.stairBoth;
        return head;
    }

    void DirectoryPage()
    {
        var d=W.directory;
        bool levels=page==Page.Floors;
        var b=room?.directory;
        int count=levels?b.Count:Events.Length;
        ui.Dim();
        ui.Tab(new Rect(275,60,730,594),PaperWhite);
        ui.Box(new Rect(275,60,10,594),levels?Teal:Seal);
        ui.Text(levels?room.title:sheet.title+"  \u00b7  "+d.activitiesTab+"     "+Progress,new Rect(313,81,518,54),26,Navy,TextAnchor.MiddleLeft);
        ui.Button(d.back,DirectoryBack,false,17);
        ui.Box(new Rect(313,149,652,2),Rule);
        for (int i=0;i<count;i++)
        {
            Rect r=DirectoryRow(i);
            var a=levels?null:Events[i];
            bool focus=i==choice, hover=ui.Over(r);
            ui.Box(r,focus?Navy:hover?Wheat:Alpha(Wheat,.35f));
            ui.Box(new Rect(r.x,r.y,5,r.height),focus?Gold:Fawn);
            string name=levels?b.titles[i]:a.heading+"    \u00b7    "+a.title;
            string state=levels ? i==b.Index(Here.y) && !b.OnStairs(Here.y)?d.currentFloor:Data.floors.Contains(FloorId(b,i))?d.visited:d.unvisited :
                Data.completed.Contains(a.id)?d.done:Data.accepted.Contains(a.id)?d.active:d.findPoster;
            ui.Text((i+1)+(levels?"F":""),new Rect(r.x+9,r.y,54,r.height),17,focus?Gold:Rust);
            ui.Text(name,new Rect(r.x+72,r.y,466,r.height),18,focus?PaperWhite:Navy,TextAnchor.MiddleLeft);
            ui.Text(state,new Rect(r.xMax-112,r.y,108,r.height),16,focus?Gold:Teal);
        }
        string hint=levels?d.floorsFooter:d.activitiesFooter;
        ui.Text(hint,new Rect(313,594,652,40),16,Rust);
    }

    void EventPage()
    {
        var d=W.directory;
        var a=selectedEvent;
        bool done=Data.completed.Contains(a.id), accepted=Data.accepted.Contains(a.id);
        bool here=CanRead(a), finish=CanFinish(a);
        string action=done?d.closeNote:finish?d.submitRecord:accepted?d.continueGo:here?d.joinAndGo:d.walkToPoster;
        string line=done?a.ending:accepted || here?a.hint:string.Format(d.findBoardLine,a.source.title);
        ui.Dim();
        ui.Tab(new Rect(293,128,694,464),PaperWhite);
        ui.Box(new Rect(293,128,10,464),done?Seal:Teal);
        ui.Text(sheet.title+"    /    "+a.heading,new Rect(345,162,427,40),19,Teal,TextAnchor.MiddleLeft);
        ui.Text(done?d.done+"   "+Progress:accepted?d.active:d.clubActivity,new Rect(767,162,165,40),17,Seal,TextAnchor.MiddleRight);
        ui.Text(a.title,new Rect(345,214,560,53),30,Navy,TextAnchor.MiddleLeft);
        ui.Box(new Rect(345,283,587,2),Rule);
        CampusStampBook.Write(ui,line,new Rect(345,306,587,38),25,21);
        if (accepted || done || here) ui.Text(a.building.owner.title+"  \u00b7  "+a.floor+"F    "+a.building.titles[a.floor-1],new Rect(345,405,587,43),16,Rust,TextAnchor.MiddleLeft);
        if (!done) ui.Button(fromBulletin?d.backList:d.later,ActivityBack);
        ui.Button(action,done?ActivityBack:ActivityGo,true);
    }
}
