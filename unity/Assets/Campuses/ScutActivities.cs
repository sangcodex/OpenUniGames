using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;
using Activity = ScutGuide.Stop;
using Building = ScutGuide.House;

public sealed partial class CampusVisit
{
    Building scutLastBuilding;
    int scutLastStorey=-1;
    bool scutFromBulletin;
    Activity[] ScutEvents => sheet.guide.stops;
    string ScutProgress => Data.completed.Count+" / "+ScutEvents.Length;

    void ScutResumeActivity()
    {
        scutActiveEvent=sheet.guide==null || Data.accepted.Count==0 ? null :
            Array.Find(ScutEvents,a=>a.key==Data.accepted[^1]);
    }

    static string ScutFloorId(Building b,int i) => b.id+"/"+(i+1);

    void ScutFindActivity()
    {
        var b=room?.house;
        if (b!=null && !b.OnStair(Here))
        {
            int i=b.Floor(Here);
            if (scutLastBuilding!=b || scutLastStorey!=i)
            {
                scutLastBuilding=b;
                scutLastStorey=i;
                string key=ScutFloorId(b,i);
                if (!Data.floors.Contains(key)) { Data.floors.Add(key); dirty=true; }
            }
        }
        float best=spec.reach*spec.reach;
        foreach (var a in ScutEvents)
        {
            if (room==null)
            {
                float d=(Here-a.Board).sqrMagnitude;
                if (d<best) { scutEventAt=a; best=d; }
            }
            else if (a.building==b && a.AtGoal(Here) && Data.accepted.Contains(a.key))
            {
                scutEventAt=a;
                return;
            }
        }
    }

    bool ScutDirectoryRequest(Keyboard k,bool click)
    {
        if (sheet.guide==null || voyage.Busy || jump>0) return false;
        var b=room?.house;
        bool free=!rig.LookMode.Enabled;
        if (b!=null && (k!=null && k.lKey.wasPressedThisFrame || free && ui.Hit(FloorsTag)))
        {
            Turn(Page.Floors);
            choice=b.Floor(Here);
            return true;
        }
        if (b!=null && k!=null && (k.pageUpKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame))
        {
            bool up=k.pageUpKey.wasPressedThisFrame;
            int i=b.Floor(Here);
            if (!b.OnStair(Here) || (up ? Here.y>=b.Aim(i).y-.02f : Here.y<=b.Aim(i).y+.02f)) i+=up?1:-1;
            if ((uint)i<b.Count) ScutSelectFloor(i);
            else Tell(up?W.directory.topFloor:W.directory.groundFloor);
            return true;
        }
        if (ScutEvents.Length>0 && (k!=null && k.kKey.wasPressedThisFrame || free && ui.Hit(BulletinTag)))
        {
            Turn(Page.Activities);
            choice=Max(0,Array.IndexOf(ScutEvents,scutEventAt??scutActiveEvent));
            return true;
        }
        if ((scutEventAt??scutActiveEvent)!=null && (free && ui.Hit(ActivityTag) || k!=null && k.qKey.wasPressedThisFrame))
        {
            ScutShowEvent(scutEventAt??scutActiveEvent,false);
            return true;
        }
        if (click && free && (b!=null && ui.Over(FloorsTag) || ScutEvents.Length>0 && ui.Over(BulletinTag) ||
            (scutEventAt??scutActiveEvent)!=null && ui.Over(ActivityTag)))
            return true;
        return false;
    }

    void ScutShowEvent(Activity a,bool listed)
    {
        scutSelectedEvent=a;
        incorrect=false;
        scutFromBulletin=listed;
        Turn(Page.Event);
    }

    void ScutSelectFloor(int i)
    {
        var b=room.house;
        if (page!=Page.Walking) Turn(Page.Walking);
        supper.Stop();
        target=null;
        if (!trail.Aim(b.Aim(i))) { Tell(W.blocked); return; }
        Data.bearing=Repeat(room.angle,360);
        dirty=true;
        Tell(string.Format(W.directory.goFloor,i+1,b.names[i]));
    }

    void ScutDirectoryInput(Keyboard k)
    {
        bool levels=page==Page.Floors;
        int count=levels?room.house.Count:ScutEvents.Length;
        if (ui.Hit(levels?ScutBack:DirectoryBack) || k!=null && (k.escapeKey.wasPressedThisFrame ||
            (levels?k.lKey:k.kKey).wasPressedThisFrame)) { Turn(Page.Walking); return; }
        int id=-1;
        if (k!=null)
        {
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) choice=(choice+count-1)%count;
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) choice=(choice+1)%count;
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) id=choice;
        }
        for (int i=0;i<count;i++)
            if (ui.Hit(levels?StoreyRow(i):DirectoryRow(i)) || k!=null && i<9 && k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) id=i;
        if (id<0) return;
        if (levels) ScutSelectFloor(id);
        else ScutShowEvent(ScutEvents[id],true);
    }

    bool ScutCanFinish(Activity a) => Data.accepted.Contains(a.key) && a.AtGoal(Here) && jump<=0;
    bool ScutCanRead(Activity a) => scutEventAt==a && room==null && jump<=0;

    void ScutEventInput(Keyboard k)
    {
        var a=scutSelectedEvent;
        bool back=ui.Hit(ActivityBack) || k!=null && k.escapeKey.wasPressedThisFrame;
        bool submit=ui.Hit(ActivityGo) || k!=null && (k.enterKey.wasPressedThisFrame ||
                    k.eKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame);
        if (back || submit && Data.completed.Contains(a.key))
        {
            Turn(scutFromBulletin?Page.Activities:Page.Walking);
            if (scutFromBulletin) choice=Array.IndexOf(ScutEvents,a);
            return;
        }
        if (ScutCanFinish(a))
        {
            if (!CheckTicket(k,a)) return;
            submit=true;
        }
        if (!submit) return;
        supper.Stop();
        target=null;
        if (ScutCanFinish(a))
        {
            trail.Cancel();
            Data.accepted.Remove(a.key);
            Data.completed.Add(a.key);
            ScutResumeActivity();
            dirty=true;
            sound.Pick(true);
            Turn(Page.ActivityDone);
            return;
        }
        bool accepted=Data.accepted.Contains(a.key);
        if (accepted || ScutCanRead(a))
        {
            Data.accepted.Remove(a.key);
            Data.accepted.Add(a.key);
            scutActiveEvent=a;
            dirty=true;
            Turn(Page.Walking);
            if (trail.Aim(a.Goal)) Tell(a.hint);
            else Tell(W.blocked);
            return;
        }
        Turn(Page.Walking);
        if (trail.Top(a.Approach(),out var first,true) && trail.Aim(first) ||
            trail.Top(a.Approach(true),out var second,true) && trail.Aim(second))
            Tell(string.Format(W.directory.readPosterHint,a.heading));
        else Tell(W.blocked);
    }

    void ScutDirectoryHud()
    {
        var d=W.directory;
        var b=room?.house;
        if (b!=null) ui.Button(TouchDeck.Enabled?d.floorsTab:"L   "+d.floorsTab,FloorsTag,ui.Over(FloorsTag),16);
        ui.Button((TouchDeck.Enabled?"":"K   ")+d.activitiesTab+"    "+ScutProgress,BulletinTag,ui.Over(BulletinTag),16);
        var a=scutEventAt??scutActiveEvent;
        if (a==null || jump>0) return;
        string verb=ScutCanFinish(a)?d.readTicket:ScutCanRead(a)?d.readPoster:d.viewProgress;
        ui.Button((TouchDeck.Enabled?"":"Q   ")+verb+"    \u00b7    "+a.title,ActivityTag,scutEventAt!=null,16);
    }

    string ScutDirectoryHint()
    {
        if (sheet.guide==null || voyage.Riding) return null;
        var d=W.directory;
        var b=room?.house;
        if (scutEventAt!=null && ScutCanFinish(scutEventAt)) return d.ticketHint;
        if (scutActiveEvent!=null && !trail.Moving && b==scutActiveEvent.building) return scutActiveEvent.hint;
        if (b==null) return null;
        if (b.OnStair(Here)) return d.stairTurnHint;
        int i=b.Floor(Here);
        var head=(i+1)+"F    "+b.names[i];
        if (b.Count>1 && (Here-b.OnFlight(0,b.heights[i],0)).sqrMagnitude<12)
            head+=i==0?d.stairUp:i+1==b.Count?d.stairDown:d.stairBoth;
        return head;
    }

    void ScutDirectoryPage()
    {
        if (page==Page.Floors) { ScutFloorPage(); return; }
        var d=W.directory;
        ui.Dim();
        ui.Tab(new Rect(275,60,730,594),PaperWhite);
        ui.Box(new Rect(275,60,10,594),Seal);
        ui.Text(sheet.title+"  \u00b7  "+d.activitiesTab+"     "+ScutProgress,new Rect(313,81,518,54),26,Navy,TextAnchor.MiddleLeft);
        ui.Button(d.back,DirectoryBack,false,17);
        ui.Box(new Rect(313,149,652,2),Rule);
        for (int i=0;i<ScutEvents.Length;i++)
        {
            Rect r=DirectoryRow(i);
            var a=ScutEvents[i];
            bool focus=i==choice, hover=ui.Over(r);
            ui.Box(r,focus?Navy:hover?Wheat:Alpha(Wheat,.35f));
            ui.Box(new Rect(r.x,r.y,5,r.height),focus?Gold:Fawn);
            string name=a.heading+"    \u00b7    "+a.title;
            string state=Data.completed.Contains(a.key)?d.done:Data.accepted.Contains(a.key)?d.active:d.findPoster;
            ui.Text((i+1).ToString(),new Rect(r.x+9,r.y,54,r.height),17,focus?Gold:Rust);
            ui.Text(name,new Rect(r.x+72,r.y,466,r.height),18,focus?PaperWhite:Navy,TextAnchor.MiddleLeft);
            ui.Text(state,new Rect(r.xMax-112,r.y,108,r.height),16,focus?Gold:Teal);
        }
        ui.Text(d.activitiesFooter,new Rect(313,594,652,40),16,Rust);
    }

    void ScutEventPage()
    {
        var d=W.directory;
        var a=scutSelectedEvent;
        if (ScutCanFinish(a)) { TicketPage(a); return; }
        bool done=Data.completed.Contains(a.key), accepted=Data.accepted.Contains(a.key);
        bool here=ScutCanRead(a);
        string action=done?d.closeNote:accepted?d.continueGo:here?d.joinAndGo:d.walkToPoster;
        string line=done?a.body:accepted || here?a.hint:string.Format(d.findBoardLine,a.place.title);
        ui.Dim();
        ui.Tab(new Rect(293,128,694,464),PaperWhite);
        ui.Box(new Rect(293,128,10,464),done?Seal:Teal);
        ui.Text(sheet.title+"    /    "+a.heading,new Rect(345,162,427,40),19,Teal,TextAnchor.MiddleLeft);
        ui.Text(done?d.done+"   "+ScutProgress:accepted?d.active:d.clubActivity,new Rect(767,162,165,40),17,Seal,TextAnchor.MiddleRight);
        ui.Text(a.title,new Rect(345,214,560,53),30,Navy,TextAnchor.MiddleLeft);
        ui.Box(new Rect(345,283,587,2),Rule);
        CampusStampBook.Write(ui,line,new Rect(345,306,587,38),25,21);
        if (accepted || done || here) ui.Text(a.building.site.title+"  \u00b7  "+a.floor+"F    "+a.building.names[a.floor-1],new Rect(345,405,587,43),16,Rust,TextAnchor.MiddleLeft);
        if (!done) ui.Button(scutFromBulletin?d.backList:d.later,ActivityBack);
        ui.Button(action,done?ActivityBack:ActivityGo,true);
    }
}
