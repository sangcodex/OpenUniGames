using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;

public sealed partial class CampusVisit
{
    static readonly Rect ReadBack=new(512,463,256,48), NoteTag=new(501,577,278,48);
    static readonly Rect PauseTag=new(165,75,122,33), DayTag=new(24,75,128,33);
    static readonly Rect DoorTag=new(300,75,143,33);
    static readonly Rect VoiceSettingsBtn=new(672,166,192,38);
    static Rect Option(int n) => new(458,245+n*65,364,49);

    void PauseInput(Keyboard k)
    {
        if (voiceBridgeGui != null && voiceBridgeGui.IsOpen) return;
        MouseLook.PauseInput(ui,k);
        if (ui.Hit(VoiceSettingsBtn) && voiceBridgeGui != null)
        {
            voiceBridgeGui.Open();
            sound.Turn();
            return;
        }
        int selected=-1;
        if (k!=null)
        {
            if (k.escapeKey.wasPressedThisFrame) selected=0;
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) choice=(choice+1)%4;
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) choice=(choice+3)%4;
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) selected=choice;
        }
        for(int i=0;i<4;i++) if (ui.Hit(Option(i))) selected=i;
        switch(selected)
        {
            case 0: Turn(Page.Walking); break;
            case 1: Turn(Page.Campuses); break;
            case 2:
                Data.audio=!Data.audio;
                dirty=true;
                Save();
                break;
            case 3: Leave(-1); break;
        }
    }

    void OnGUI()
    {
        if (!ready || page==Page.Leaving) return;
        if (voiceBridgeGui != null && voiceBridgeGui.IsOpen)
        {
            GUI.depth=-20;
            voiceBridgeGui.DrawModalOnGui();
            return;
        }
        if (Event.current.type!=EventType.Repaint) return;
        GUI.depth=-10;
        ui.Begin();
        try
        {
            switch(page)
            {
                case Page.Supper: supper.Draw(ui); break;
                case Page.Outfit: wardrobe.Draw(ui); break;
                case Page.Walking: Hud(); DrawOverlayPanels(); break;
                case Page.Kite: kites.Draw(); break;
                case Page.Travel: desk.DrawPass(); break;

                case Page.Map: map.Paint(ui,voyage.Airborne,Notice); break;
                case Page.Campuses: CampusDoor.Paint(ui,failed?W.error:null); break;
                case Page.Reading: Read(); break;
                case Page.Album: AlbumPage(); break;
                case Page.ScutAlbum: ScutAlbumPage(); break;
                case Page.ScutShuttle: ScutShuttlePage(); break;
                case Page.Floors:
                case Page.Activities:
                    if (sheet.guide!=null) ScutDirectoryPage();
                    else DirectoryPage();
                    break;
                case Page.Event:
                case Page.ActivityDone:
                    if (sheet.guide!=null) ScutEventPage();
                    else EventPage();
                    break;
                case Page.Pause: Pause(); break;
                case Page.Recess: recess.Draw(); break;
            }
        }
        finally { ui.End(); }
    }

    void Pause()
    {
        ui.Dim();
        int extra=MouseLook.Available?86:0;
        ui.Tab(new Rect(396,136,488,437+extra),PaperWhite);
        ui.Box(new Rect(396,136,8,437+extra),Seal);
        ui.Text(W.pause,new Rect(412,158,250,63),29,Navy);
        if (voiceBridgeGui != null)
            ui.Button(voiceBridgeGui.PauseButtonLabel,VoiceSettingsBtn,voiceBridge!=null&&voiceBridge.Settings.enabled,16);
        ui.Button(W.resume,Option(0),choice==0);
        ui.Button(W.change,Option(1),choice==1);
        ui.Button(W.silence+"    ·    "+W.volume[Data.audio?1:0],Option(2),choice==2);
        ui.Button(W.home,Option(3),choice==3);
        MouseLook.DrawSettings(ui);
        ui.Text(failed?W.error:W.footer,new Rect(404,507+extra,472,38),16,failed?Seal:Rust);
    }

    void Read()
    {
        ui.Dim();
        ui.Tab(new Rect(300,155,680,409),PaperWhite);
        ui.Box(new Rect(300,155,12,409),Seal);
        ui.Text(sheet.title+"    /    "+W.mark,new Rect(363,192,440,40),19,Teal,TextAnchor.MiddleLeft);
        map.Book.Stamp(note,new Vector2(871,238),Time.unscaledTime-opened);
        ui.Text(archive.Count+" / "+sheet.total,new Rect(800,313,142,30),16,Rust);
        ui.Text(note.title,new Rect(359,245,455,54),note.title.Length>14?22:27,Navy,TextAnchor.MiddleLeft);
        ui.Box(new Rect(361,310,428,2),Rule);
        CampusStampBook.Write(ui,note.note,new Rect(363,347,552,41),24,21);
        ui.Button(W.read,ReadBack,true);
    }

    void Hud()
    {
        if (photoMode != null && photoMode.IsActive)
        {
            if (clubStudio != null && clubStudio.IsInside)
            {
                clubStudioGui?.DrawChatBubblesOverlay(eye);
            }
            photoModeGui?.DrawOnGui();
            return;
        }
        if (clubStudio != null && clubStudio.IsInside)
        {
            clubStudioGui?.DrawOnGui(eye);
            emoteWheelGui?.DrawInScaledSpace(drawHudBadge: false);
            return;
        }
        if (historyHall != null && historyHall.IsInside)
        {
            historyHallGui?.DrawOnGui();
            if (!historyHall.IsPlaqueOpen)
            {
                emoteWheelGui?.DrawInScaledSpace(drawHudBadge: false);
            }
            return;
        }
        if (ui.Scenic && !voyage.Calling && Notice==null) return;
        Color stock=Alpha(PaperWhite,.96f);
        string title=room!=null ? room.title+"   ·   "+W.inside : nearest.title;
        if (room?.directory is { } floorPlan)
            title=room.Label+"  \u00b7  "+(floorPlan.OnStairs(Here.y)?W.directory.stairwell:(floorPlan.Index(Here.y)+1)+"F");
        else if (room?.house is { } house)
            title=room.Label+"  \u00b7  "+(house.OnStair(Here)?W.directory.stairwell:(house.Floor(Here)+1)+"F");
        if (sheet.UnderDeck(Here)) title=sheet.name==CampusDoor.GdutDongfeng ? W.huanshi :
            sheet.name==CampusDoor.ScutDxc ? W.dxcUnderpass : W.underpass;
        else if (room==null && AtDoor) title+="   ·   "+W.enter;
        string campus=sheet.title;
        var box=new Rect(24,22,Min(414,145+title.Length*18),44);
        ui.Tab(box,stock);
        ui.Box(new Rect(24,22,115,44),sheet.Old?Seal:Teal);
        ui.Text(campus,new Rect(24,22,115,44),campus.Length>6?13:17,PaperWhite);
        ui.Text(title,new Rect(139,22,box.width-115,44),title.Length>24?12:title.Length>15?14:18,Navy);
        if(!TouchDeck.Enabled)
        {
            ui.Tab(DayTag,ui.Over(DayTag)?Wheat:stock);
            ui.Text(Data.Theme.Label(),DayTag,15,Navy);
            ui.Tab(PauseTag,ui.Over(PauseTag)?Wheat:stock);
            ui.Text(W.pauseTab,PauseTag,15,Navy);
        }
        if (AtDoor) ui.Button(room==null?W.goIn:W.goOut,DoorTag,true,16);
        ui.Tab(Pocket,ui.OnPocket?Wheat:stock);
        ui.Text(string.Format(W.button,archive.Count,sheet.total),Pocket,18,Navy);
        pocket.Draw(ui,Here,rig.Bearing,trail.Moving && !voyage.Riding ? trail.Destination : null);
        supper.Badge(ui);
        Wardrobe.Badge(ui);
        CampusDoor.PaintTab(ui);
        rig.LookMode.Badge(ui,voyage.Riding);
        desk.DrawMode(entered);
        if (!voyage.Riding && emoteWheelGui?.IsOpen != true && diyWorkshop?.IsOpen != true) kites.Badge();
        if (ShowRecess) recess.Badge(AtGame,goingToGame,Here,eye);
        if (sheet.directory!=null && !voyage.Riding) DirectoryHud();
        if (sheet.guide!=null && !voyage.Riding) ScutDirectoryHud();
        if (note!=null && !voyage.Riding && jump<=0)
            ui.Button(archive.Has(note.id)?W.reread:W.stamp,NoteTag,true,20);
        if (voyage.Calling && Notice==null) return;
        if (trail.Moving && !voyage.Riding)
        {
            var p=eye.WorldToScreenPoint(trail.Destination+Vector3.up*.068f);
            var cursor=ui.Local(p);
            var body=ui.Local(eye.WorldToScreenPoint(walker.BodyPosition));
            if (p.z>0 && cursor.y is >110 and <627 && (cursor-body).sqrMagnitude>95*95)
            {
                ui.Dot(cursor,12+2*Sin(Time.unscaledTime*6),PaperWhite);
                ui.Dot(cursor,9,Seal);
                ui.Dot(cursor,4,Gold);
            }
        }
        string hint=Notice ?? (voyage.Riding ? voyage.Hint :
            !string.IsNullOrEmpty(naiwaSpeech) ? naiwaSpeech :
            emoteController != null && !string.IsNullOrEmpty(emoteController.ActiveToast) ? emoteController.ActiveToast :
            target!=null ? string.Format(W.toward,target.Label) :
            DirectoryHint() ?? ScutDirectoryHint());
        if(string.IsNullOrEmpty(hint))return;
        float width=Clamp(hint.Length*17+58,253,1100);
        var plate=new Rect(640-width/2,654,width,42);
        ui.Box(plate,Alpha(Navy,.88f));
        if (Notice!=null) ui.Box(new Rect(plate.x,plate.y,6,42),Gold);
        ui.Text(hint,plate,17,PaperWhite);
    }

    void DrawOverlayPanels()
    {
        if (page != Page.Walking) return;
        if (photoMode != null && photoMode.IsActive) return;
        if (clubStudio != null && clubStudio.IsInside) return;
        if (historyHall != null && historyHall.IsInside) return;
        bool showBadges = !ui.Scenic && (diyWorkshop == null || !diyWorkshop.IsOpen);
        emoteWheelGui?.DrawInScaledSpace(drawHudBadge: showBadges);
        if (diyWorkshop != null)
        {
            if (showBadges && (emoteWheelGui == null || !emoteWheelGui.IsOpen))
            {
                diyWorkshop.DrawHudBadge(DiyBadgeRect, showShortcut: !GdufeActivityShortcut);
                if (!voyage.Riding)
                {
                    photoModeGui?.DrawHudBadge(PhotoBadgeRect);
                    clubStudioGui?.DrawHudBadge(ClubBadgeRect);
                    historyHallGui?.DrawHudBadge(HistoryHallBadgeRect);
                }
            }
            if (diyWorkshop.IsOpen)
            {
                diyWorkshop.DrawOnGui();
            }
        }
    }
}
