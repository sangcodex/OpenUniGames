using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;

// A letter is owned by the campus, not by the shared profile or the legacy solo adventure.
internal sealed class CampusSupper : IDisposable
{
    [Serializable] sealed class EditionPage
    {
        public string scene,title,stop,note,letter;
        public int cat;
        public string[] dishes,answers;
    }
    [Serializable] sealed class Text
    {
        public float reach,period,tolerance,guideScale;
        public string ticket,visit,close,arrival,choose,cook,again,got,story,after,meet,blocked,failed,tap,miss,distance,follow,stop,look;
        public EditionPage[] pages;
    }
    enum Stage { Invite, Order, Fold, Reply }
    readonly ITravelTrail trail;
    readonly Text t;
    readonly EditionPage entry;
    readonly Yeye guide;
    readonly Texture2D portrait;
    Texture2D postcard;
    readonly string address,key;
    readonly Vector3 destination;
    readonly Transform eye;
    static readonly Rect Tag=new(892,22,162,44),Close=new(360,510,168,49),Go=new(596,510,300,49);
    static Rect Dish(int n)=>new(347+301*n,391,281,64);
    bool walking;
    string problem;
    float start,gait;
    int choice,focus;
    Stage stage;
    float Distance=>Vector3.Distance(trail.Position,destination);
    bool Near=>Distance<=t.reach;
    internal bool Available=>entry!=null;
    internal bool Following=>walking;
    internal bool Arrived=>Near;
    internal int Meal=>stage==Stage.Reply?choice:-1;
    internal Vector3 Destination=>destination;
    float Fold=>PingPong((Time.unscaledTime-start)*2/t.period,1);

    internal CampusSupper(Transform parent,Camera camera,ITravelTrail trail,CampusSheet sheet=null)
    {
        this.trail=trail;
        eye=camera.transform;
        t=JsonUtility.FromJson<Text>(Resources.Load<TextAsset>("SupperZh").text);
        if(t?.pages==null||!(t.period>0&&t.reach>0&&t.tolerance>0&&t.tolerance<.5f&&t.guideScale>0))
            throw new InvalidDataException("Invalid supper settings");
        string scene=sheet?.name??"Xiasha";
        entry=Array.Find(t.pages,p=>p.scene==scene);
        if(entry==null)return;
        if(entry.dishes?.Length!=2||entry.answers?.Length!=2||entry.cat<0||entry.cat>=PaperCast.Cats.Length)
            throw new InvalidDataException("Incomplete menu for "+scene);
        if(sheet==null)
        {
            var stop=Array.Find(CampusAtlas.Current.places,item=>item.id==entry.stop);
            destination=stop.Front;
            address=stop.label;
        }
        else
        {
            var stop=Array.Find(sheet.sites,item=>item.id==entry.stop);
            destination=stop.Door;
            address=stop.title;
        }
        key=LocalRecords.Prefix+"Foldbook.Supper."+scene+".1";
        int meal=LocalRecords.GetInt(key,-1);
        if(meal is 0 or 1){choice=meal;stage=Stage.Reply;}
        guide=new Yeye(entry.cat);
        guide.root.SetParent(parent,false);
        guide.root.localScale=Vector3.one*t.guideScale;
        guide.root.gameObject.SetActive(false);
        portrait=Resources.Load<Texture2D>("Stationery/Places/"+PaperCast.Cats[entry.cat]);
    }

    internal bool Request(ExploreJournal ui,Keyboard k,Mouse mouse) => Available &&
        (k!=null&&k.bKey.wasPressedThisFrame || mouse!=null&&mouse.leftButton.wasPressedThisFrame&&ui.Over(Tag));
    internal void Show(bool blocked)
    {
        problem=blocked?t.meet:null;
        if(stage!=Stage.Reply)stage=Near?Stage.Order:Stage.Invite;
        focus=0;
    }
    internal void Stop()
    {
        if(!walking)return;
        trail.Cancel();
        walking=false;
        guide.root.gameObject.SetActive(false);
    }
    bool Lead()
    {
        walking=trail.Aim(destination);
        if(!walking)problem=t.blocked;
        return walking;
    }
    internal bool Step(bool moving,Vector3 delta)
    {
        if(!walking)return false;
        if(!moving||Near)
        {
            Stop();
            if(!Near)return false;
            Show(false);
            return true;
        }
        gait+=delta.magnitude*10;
        var step=delta.normalized;
        var point=trail.Position+step*1.45f;
        if(!trail.Sample(point,out float y)||Abs(y-trail.Position.y)>.55f)
        {
            guide.root.gameObject.SetActive(false);
            return false;
        }
        point.y=y;
        guide.root.gameObject.SetActive(true);
        guide.Draw(point,eye.rotation,0,0,gait,false,false);
        return false;
    }
    internal void Badge(ExploreJournal ui)
    {
        if(!Available||ui.Scenic)return;
        string line=walking?CeilToInt(Distance)+" "+t.distance:stage==Stage.Reply?t.look:Near?t.arrival:t.ticket;
        ui.Tool(Tag,portrait,line,"B");
    }
    internal bool Input(ExploreJournal ui,Keyboard k)
    {
        bool back=ui.Hit(Close)||k!=null&&(k.escapeKey.wasPressedThisFrame||k.bKey.wasPressedThisFrame);
        if(back)return true;
        bool accept=ui.Hit(Go)||k!=null&&(k.enterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
        if(stage==Stage.Order)
        {
            if(k!=null&&(k.aKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame))focus=1-focus;
            for(int i=0;i<2;i++)if(ui.Hit(Dish(i))){focus=i;accept=true;}
        }
        if(!accept)return false;
        if(problem==t.meet)return true;
        switch(stage)
        {
            case Stage.Invite:
                if(walking){Stop();return true;}
                return Lead();
            case Stage.Order:
                stage=Stage.Fold;
                start=Time.unscaledTime;
                problem=null;
                return false;
            case Stage.Fold:
                if(Abs(Fold-.5f)>t.tolerance){problem=t.miss;return false;}
                return Seal(focus);
            case Stage.Reply:
                if(ui.Hit(Go)||k!=null&&k.eKey.wasPressedThisFrame){stage=Near?Stage.Order:Stage.Invite;problem=null;return false;}
                return true;
            default:throw new InvalidOperationException();
        }
    }
    bool Seal(int dish)
    {
        try {LocalRecords.SetInt(key,dish);LocalRecords.Save();}
        catch(PlayerPrefsException){problem=t.failed;return false;}
        choice=dish;
        stage=Stage.Reply;
        problem=null;
        return false;
    }
    internal void Draw(ExploreJournal ui)
    {
        ui.Dim();
        ui.Tab(new Rect(288,99,704,522),PaperWhite);
        ui.Box(new Rect(288,99,704,8),SealColor);
        ui.Text(t.story+"     /     "+address,new Rect(332,130,616,33),18,Teal);
        ui.Text(entry.title,new Rect(330,165,620,55),32,Navy);
        ui.Box(new Rect(342,226,596,2),Fawn);
        string action=t.visit;
        if(stage==Stage.Reply)
        {
            if(!postcard)postcard=Resources.Load<Texture2D>("Stationery/EveningPostcard");
            ui.Box(new Rect(338,247,282,188),Color.white,postcard);
            ui.Text(t.after,new Rect(637,255,303,45),18,Teal);
            ui.Text(entry.dishes[choice],new Rect(631,298,304,42),25,SealColor);
            var note=entry.answers[choice];
            int n=SplitReply(note);
            ui.Text(note.Substring(0,n),new Rect(636,355,299,35),17,Navy);
            ui.Text(note.Substring(n),new Rect(636,388,299,35),17,Navy);
            action=t.again;
        }
        else
        {
            ui.Box(new Rect(574,230,132,132),Color.white,portrait);
            ui.Text(stage==Stage.Invite?entry.note:stage==Stage.Order?entry.letter:t.tap,new Rect(328,341,624,42),18,Navy);
            if(stage==Stage.Invite)
            {
                ui.Text(address+"   /   "+CeilToInt(Distance)+" "+t.distance,new Rect(340,390,600,60),22,Teal);
                if(walking)action=t.stop;
            }
            if(stage==Stage.Order)
            {
                for(int i=0;i<2;i++)ui.Button(entry.dishes[i],Dish(i),focus==i,20);
                action=t.choose;
            }
            if(stage==Stage.Fold)
            {
                ui.Box(new Rect(366,410,548,14),Rule);
                ui.Box(new Rect(640-548*t.tolerance,410,1096*t.tolerance,14),SealColor);
                ui.Box(new Rect(358+548*Fold,398,16,38),Gold);
                action=t.cook;
            }
        }
        if(problem!=null)ui.Text(problem,new Rect(324,460,632,35),17,SealColor);
        ui.Button(stage==Stage.Reply?t.got:t.close,Close,false,17);
        ui.Button(problem==t.meet?t.close:action,Go,true,19);
    }
    static int SplitReply(string note)
    {
        if(string.IsNullOrEmpty(note)||note.Length<=15)return note?.Length??0;
        const string Stops="\u3002\uff01\uff1f\uff1b\uff0c\u3001\uff1a",
            Closing="\u3002\uff01\uff1f\uff1b\uff0c\u3001\uff1a\u201d\u2019\uff09";
        int low=Max(1,note.Length-17),high=Min(17,note.Length-1),best=-1,bestScore=int.MaxValue;
        if(low>high)
        {
            int center=note.Length/2;
            low=Max(1,center-4);
            high=Min(note.Length-1,center+4);
        }
        for(int i=low;i<=high;i++)
        {
            if(Stops.IndexOf(note[i-1])<0||Closing.IndexOf(note[i])>=0)continue;
            int score=Abs(i*2-note.Length);
            if(score<bestScore){bestScore=score;best=i;}
        }
        if(best>0)return best;
        int minMid=Max(1,note.Length-16),maxMid=Min(16,note.Length-1);
        int mid=minMid<=maxMid?Clamp(15,minMid,maxMid):note.Length/2;
        if(Closing.IndexOf(note[mid])>=0)mid=mid+1<note.Length&&mid+1<=Max(17,maxMid)?mid+1:Max(1,mid-1);
        return mid;
    }
    static Color SealColor=>ExploreJournal.Seal;
    public void Dispose()=>guide?.Dispose();
}
