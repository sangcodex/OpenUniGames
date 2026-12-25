using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Paper;

public partial class Letter {
    [Serializable] class Walker {
        public Vector3 pos;
        public float jump,side,stride,slip,travel;
        public int sole=-1;
        public Vector3 lastHeel;
    }
    [Serializable] class Keys {
        public Delivery letter;
        public int look;
        public int x,z,step,turn,phase;
        public bool hand,thin,hop,use,back,hint,undo,meet;
        public void Consume(){step=turn=0;hand=hop=use=back=hint=undo=meet=false;}
    }
    [Serializable] class Page {
        public Delivery letter;
        public int look;
        public Mail book;
        public Walker orange,jade;
        public int[] folds;
        public int selected,ring,choice,miss,boarding,oars;
        public bool editing;
        public Hands link;
        public float timer,ride,notice;
        public string note;
    }

    Postbox box;
    Walker other=new();
    Keys remote=new();
    Yeye companion;
    bool panel,paired,asGuest;
    string address="",status="";
    float nextSend;
    int Phase=>(((S*10+I)*12+mail.bridges)*10+mail.repairs)*10+(edit!=null?1:ring>=0?2:choice>=0?3:ride>0?4:AlignPane?5:Erasing?6:Gardening?7:Mending?8:Patching?9:0);
    Walker Here()=>new(){pos=P,jump=jump,side=side,stride=stride,slip=slip,travel=travel,sole=sole,lastHeel=lastHeel};
    void Stand(Walker w){P=w.pos;jump=w.jump;side=w.side;stride=w.stride;slip=w.slip;travel=w.travel;sole=w.sole;lastHeel=w.lastHeel;}
    void OnDestroy(){entranceDetails?.Dispose();CloseCover();storyMap?.Dispose();serviceJournal?.Dispose();soloModel?.Dispose();partnerModel?.Dispose();if(replay)Application.logMessageReceived-=ProofFailed;box?.Dispose();cat?.Dispose();companion?.Dispose();CloseStudio();}
    void Leave(){
        if(paired)Save();box?.Dispose();box=null;paired=false;title=true;
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
    void StartRoom(bool host){
        try{
            box=host?new Postbox():new Postbox(address);
            status="";
        }catch(Exception ex) when(ex is FormatException or System.Net.Sockets.SocketException or System.Net.NetworkInformation.NetworkInformationException){status=StoryText.Get("Duet.002");}
    }
    void RoomGui(){
        Card(54,62,532,405);Fill(54,62,8,405,Red);
        Write(StoryText.Get("Duet.003"),74,87,498,51,27,Blue);
        if(box==null){
            if(Button(StoryText.Get("Duet.004"),105,157,428,50,true))StartRoom(true);
            Write(StoryText.Get("Duet.006"),85,226,465,28,16,Brown);
            var style=new GUIStyle(GUI.skin.textField){font=font,fontSize=20,alignment=TextAnchor.MiddleCenter};
            address=TouchEntry.Field("LAN",new Rect(105,260,340,42),address,96,style);
            if(Button(StoryText.Get("Duet.009"),451,260,82,42)){
                var pasted=GUIUtility.systemCopyBuffer.Trim();
                address=pasted;
            }
            if(Button(StoryText.Get("Duet.010"),105,316,428,45))StartRoom(false);
        }else if(box.Hosting){
                Write(StoryText.Get("Duet.017"),70,165,500,38,19,Brown);
                Write(StoryText.Get("Duet.018"),70,212,500,44,23,Blue);
                if(Button(StoryText.Get("Duet.019"),116,278,185,44,true))GUIUtility.systemCopyBuffer=box.Invitation;
                if(Button(StoryText.Get("Duet.020"),317,278,196,44))GUIUtility.systemCopyBuffer="127.0.0.1"+box.Invitation.Substring(box.Invitation.IndexOf(':'));
            Write(StoryText.Get("Duet.021"),70,335,500,30,16,Brown);
        }else Write(StoryText.Get("Duet.022"),70,204,500,50,22,Blue);
        Write(status.Length>0?status:PlayerProfile.Current.Label,65,370,510,31,15,status.Length>0?Red:Blue);
        if(Button(StoryText.Get("Duet.023"),228,408,172,38))CloseRoom();
    }
    bool reloadOnCancel;
    void CloseRoom(){if(paired||reloadOnCancel){Leave();return;}box?.Dispose();box=null;panel=false;status="";}
    void OpenBook(){
        if(!paired){
            paired=true;mail=new Mail();
            if(box.Hosting&&!replay)mail=LoadTravel(true);
            other=new Walker{pos=P+(S+I==0?Vector3.left:Vector3.zero)};
            companion=new Yeye(true);
            foreach(var b in campus.bridges){b.bound=false;Array.Clear(b.fold,0,b.fold.Length);b.fold[0]=1;if(b.fold.Length>1)b.fold[1]=-1;}
            SetBridges();if(box.Hosting){RestorePair();RecoverPlace();}won=S==12;
        }
        ResetPostcard();hands=Hands.Free;remote=new Keys();title=panel=paused=false;map=won;if(map)UnfoldMap();nextSend=0;status="";
        Say(dataRepaired ? MenuText.Text.repair : StoryText.Get("Duet.024"));
        dataRepaired=false;
    }
    void SetBridges(){
        for(int i=0;i<mail.bridges;i++){
            var b=campus.bridges[i];if(b.bound)continue;
            for(int j=0;j<b.fold.Length;j++)b.fold[j]=b.pattern[j]-(j==0?0:b.pattern[j-1]);
            b.bound=true;b.Pose(1,true);
        }
    }
    void Receive(string line){
        if(box.Hosting){
            var k=JsonUtility.FromJson<Keys>(line);
            if(k==null||!PlayerProfile.ValidLook(k.look)||k.step is <-1 or >1||k.turn is <-1 or >1||k.x is <-1 or >1||k.z is <-1 or >1)throw new FormatException();
            receivedLook=k.look;
            if(k.phase!=Phase)k.Consume();
            AcceptDelivery(k.letter);
            k.hand|=remote.hand;k.hop|=remote.hop;k.meet|=remote.meet;k.use|=remote.use;k.hint|=remote.hint;k.back|=remote.back;k.undo|=remote.undo;
            if(k.step==0)k.step=remote.step;if(k.turn==0)k.turn=remote.turn;remote=k;return;
        }
        var p=JsonUtility.FromJson<Page>(line);
        if(p?.book==null||!PlayerProfile.ValidLook(p.look)||p.jade==null||p.orange==null||p.book.stage<0||p.book.stage>12||p.book.bridges<0||p.book.bridges>11||p.book.sun?.Length!=3||p.book.part<0||p.book.part>=(p.book.stage==12?1:Parts[p.book.stage])||p.book.first is <-1 or >2||p.book.last is <-1 or >2||p.book.bits is <0 or >2047||p.book.repairs is <0 or >3||p.book.adhesion is <0 or >Campus.Ribs||p.miss is <0 or >3)throw new FormatException();
        receivedLook=p.look;
        if(!paired||panel)OpenBook();
        ApplySharedPage(p);
        AcceptDelivery(p.letter);
        StorePostcard();
    }
    void ApplySharedPage(Page p){
        if(p.book.stage!=S||p.book.bridges!=mail.bridges)Confetti();
        int oldStamps=Stamps;int chapter=S;bool audio=mail.music;mail=p.book;mail.music=audio;if(S==chapter+1)Inking(oldStamps);other=p.orange;Stand(p.jade);SetBridges();
        edit=null;
        if(Crossing){
            var b=campus.bridges[S-1];
            if(p.folds?.Length!=b.fold.Length||p.selected<0||p.selected>=b.fold.Length)throw new FormatException();
            Array.Copy(p.folds,b.fold,b.fold.Length);b.selected=p.selected;if(p.editing)edit=b;
        }
        boarding=p.boarding;oars=p.oars;hands=p.link;ring=p.ring;choice=p.choice;miss=p.miss;foldTimer=p.timer;ride=p.ride;notice=p.notice;note=p.note;
        PresentEnding();
    }
    void PairFrame(float dt,Keyboard k){
        try{
            if(panel&&k!=null&&k.escapeKey.wasPressedThisFrame){CloseRoom();return;}
            bool wasReady=box.Ready;box.Poll(Receive);
            if(!box.Ready){if(bookOpen)PutAway();if(wasReady){title=panel=true;remote=new Keys();}return;}
            if(!wasReady&&box.Hosting)OpenBook();
            if(!paired)return;
            Keys keys=replay?ReplayKeys():ReadKeys(k);
            if(!box.Hosting){keys.look=PlayerProfile.Current.Look;keys.letter=Outgoing();box.Send(JsonUtility.ToJson(keys));return;}
            if(composing){ExchangeStep();remote.Consume();}else Simulate(keys,dt);
            if(Time.realtimeSinceStartup<nextSend)return;
            nextSend=Time.realtimeSinceStartup+1f/30;
            var b=Crossing?campus.bridges[S-1]:null;
            box.Send(JsonUtility.ToJson(new Page{look=PlayerProfile.Current.Look,letter=Outgoing(),boarding=boarding,oars=oars,link=hands,book=mail,orange=Here(),jade=other,folds=b?.fold,selected=b?.selected??0,editing=edit!=null,ring=ring,choice=choice,miss=miss,timer=foldTimer,ride=ride,notice=notice,note=note}));
        }catch(Exception ex) when(ex is System.Net.Sockets.SocketException or TimeoutException or FormatException or ArgumentException){
            if(bookOpen)PutAway();
            status=StoryText.Get("Duet.025");
            if(box.Hosting){box.Drop();title=panel=true;remote=new Keys();}
            else if(paired){box.Dispose();box=null;paired=false;title=panel=true;companion.root.gameObject.SetActive(false);map=paused=false;edit=null;ring=choice=-1;won=false;reloadOnCancel=true;}
            else {box.Dispose();box=null;}
        }
    }
    Keys ReadKeys(Keyboard k){
        var a=new Keys{phase=Phase};
        if(k==null||!Application.isFocused)return a;
        bool esc=k.escapeKey.wasPressedThisFrame;
        if(composing){if(esc)paused=!paused;return a;}
        if(readingNote){if(esc||k.eKey.wasPressedThisFrame)readingNote=false;return a;}
        if(bookOpen){if(esc)PutAway();else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)TurnPage();return a;}
        if(map){JournalInput(k);return a;}
        if(paused){PauseInput(k);return a;}
        if(esc&&edit==null&&!AlignPane&&!Erasing&&!Gardening&&!Mending){PauseAtPage();return a;}
        if(k.mKey.wasPressedThisFrame&&edit==null&&choice<0&&ring<0){UnfoldMap();return a;}
        a.x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
        a.z=(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0);
        if((a.x!=0||a.z!=0)&&LensInput&&ride<=0)
        {
            // Send the closest of the existing eight movement bearings. Puzzle axes stay unmodified.
            var world=WalkHeading(V(a.x,0,a.z)).normalized;
            a.x=Mathf.Abs(world.x)>.38268f?(int)Mathf.Sign(world.x):0;
            a.z=Mathf.Abs(world.z)>.38268f?(int)Mathf.Sign(world.z):0;
        }
        a.step=(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0)-(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?1:0);
        a.turn=(k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame?1:0)-(k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame?1:0);
        a.use=k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame;a.thin=EdgeHeld(k);a.hop=k.spaceKey.wasPressedThisFrame;
        a.hand=k.gKey.wasPressedThisFrame;
        a.hint=k.hKey.wasPressedThisFrame;a.undo=k.zKey.wasPressedThisFrame;a.meet=k.fKey.wasPressedThisFrame;a.back=esc;return a;
    }
    void Simulate(Keys local,float dt){
        if(!won){
            if(Patching){
                bool both=remote.phase==Phase;
                int held=Mathf.Clamp(local.x+(both?remote.x:0),-1,1);
                PressTape(held,local.use||both&&remote.use,local.back||both&&remote.back,
                   local.undo||both&&remote.undo,local.hint||both&&remote.hint,dt);
            }else if(edit!=null||ring>=0||choice>=0||AlignPane||Erasing||Gardening||Mending){
                Puzzle(local);
                if(remote.phase==Phase)Puzzle(remote);
            }else if(ride>0){RowTogether(local.x,remote.phase==Phase?remote.x:0,dt);}
            else {
                int before=Phase;MoveCat(local,dt);
                if(Phase==before){
                    var host=Here();Stand(other);other=host;asGuest=true;
                    try{MoveCat(remote,dt);}finally{var guest=Here();Stand(other);other=guest;asGuest=false;}
                    CheckBoarding();CheckFlowerTime();
                    if(Phase!=before)Save();
                }
            }
        }
        TogetherStep(local,dt);remote.Consume();
    }
    void MoveCat(Keys a,float dt){
        if(a.meet&&Gap(P,other.pos)>.5f){Stand(other);return;}
        LeafKeys(a.undo,a.hint);if(a.hop)Jump();int before=Phase;
        for(int j=0;j<3&&Phase==before;j++)Walk(V(a.x,0,a.z),a.thin,dt/3);
        if(a.use&&before==Phase)Contact();
    }
    void Puzzle(Keys a){
        if(Mending){RepairWord(a.step,a.x,a.z,a.use,a.back,a.undo,a.hint);return;}
        if(Gardening){AdjustField(a.step,a.x,a.use,a.back,a.undo,a.hint);return;}
        if(Erasing){SlateControls(a.x,a.undo,a.use,a.back,a.hint);return;}
        if(AlignPane){PrismControls(a.turn,a.use,a.back,a.undo,a.hint);return;}
        if(edit!=null){
            if(a.back){edit=null;return;}
            edit.selected=(edit.selected+a.step+edit.fold.Length)%edit.fold.Length;
            if(a.turn!=0)Rotate(a.turn);if(a.undo)Revert();
            if(a.hint){int h=edit.Hint();Say(h==0?StoryText.Get("Duet.026"):h>0?StoryText.Get("Duet.027"):StoryText.Get("Duet.028"));}
            if(a.use)Bind();
        }else if(ring>=0)RingKey(a.step,a.use);
        else if(choice>=0){choice=(choice+a.step+3)%3;if(a.use)Paste();}
    }
    void DrawPair(){
        var pal=box.Hosting?companion:cat;
        pal.root.gameObject.SetActive(edit==null&&!Erasing&&!Gardening&&!Mending);
        var at=other.pos;
        if(Gap(P,at)<.35f)at.x+=box.Hosting?-.45f:.45f;
        float air=JumpHeight(other.jump);
        Perform(pal,false,at,air,other.side,other.stride,false);
        ShowPartner(pal,at,air,other.side);
        DrawTogether(at);
    }
}
