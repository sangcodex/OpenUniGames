using System;
using System.Collections.Generic;
using System.IO;
using OpenCampus.ClubStudio;
using OpenCampus.DIY;
using OpenCampus.Embodiment;
using OpenCampus.HistoryHall;
using OpenCampus.Naiwa;
using OpenCampus.VoiceBridge;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;
using Site = CampusSheet.Site;

[DisallowMultipleComponent]
public sealed partial class CampusVisit : MonoBehaviour
{
    public Camera eye;
    public Light sun;
    public PaperModel gardens, halls, inlaysModel, eggsModel;
    public Texture2D ink, seals;

    readonly Wardrobe wardrobe=new();
    CampusSupper supper;
    KiteClub kites;
    enum Page { Walking, Supper, Kite, Outfit, Map, Reading, Floors, Activities, Event, ActivityDone, Album, Campuses, Travel, Pause, Leaving, ScutAlbum, ScutShuttle, Recess }
    CampusSheet sheet;
    CampusWalk spec;
    CampusArchive archive;
    CampusCamera rig;
    KemingFlock flock;
    DongluSquirrels squirrels;
    DesignWheel wheel;
    CampusSprigs sprigs;
    EntranceDetails trim;
    CampusInlays inlays;
    CampusTrail trail;
    CampusMap map;
    ExploreJournal ui;
    PocketMap pocket;
    ExploreSettings settings;
    ExploreWalker walker;
    ExploreVoyage voyage;
    ExplorePass pass;
    TravelDesk desk;
    VisitSound sound;
    MemeEmoteController emoteController;
    MemeEmoteWheelGui emoteWheelGui;
    NaiwaCampusSpots naiwaSpots;
    DiyPropPlacer diyPropPlacer;
    DiyWorkshopGui diyWorkshop;
    PhotoModeController photoMode;
    PhotoModeGui photoModeGui;
    CampusPigeonFlock pigeonFlock;
    ClubStudioController clubStudio;
    ClubStudioGui clubStudioGui;
    HistoryHallController historyHall;
    HistoryHallGui historyHallGui;
    VoiceBridgeClient voiceBridge;
    VoiceBridgeSettingsGui voiceBridgeGui;
    Vector3 voiceMoveDir;
    float voiceMoveUntil;
    bool voiceSprint;
    // Row 3 HUD strip below Day/Pause/Door/MouseLook (y=75..108) and left of ActivityTag (x=642..1047, y=120..159).
    static readonly Rect EmoteBadgeRect = new(24f, 116f, 145f, 36f);
    static readonly Rect DiyBadgeRect = new(177f, 116f, 145f, 36f);
    static readonly Rect PhotoBadgeRect = new(330f, 116f, 128f, 36f);
    static readonly Rect ClubBadgeRect = new(466f, 116f, 136f, 36f);
    static readonly Rect HistoryHallBadgeRect = HistoryHallGui.DefaultHudBadgeRect;
    string naiwaSpeech;
    CampusWords W => CampusWords.Text;
    CampusArchive.Page Data => archive.Data;
    Vector3 Here => voyage.Riding ? voyage.Position : trail.Position;
    Page page;
    int choice;
    bool ready, dirty, failed, resumeFirstPerson;
    float jump, rising, entered, nextSave, until, opened;
    Site nearest, room, note, target;
    CampusDirectory.Activity eventAt, activeEvent, selectedEvent;
    ScutGuide.Stop scutEventAt, scutActiveEvent, scutSelectedEvent;
    string message;
    string Notice => failed ? W.error : Time.unscaledTime<until ? message : null;

    void Awake()
    {
        Time.timeScale=1;
        if (!font)font=CampusFont(42);
        PrepareType();
        CampusServices.Arrive(gameObject.scene.name);
        sheet=CampusServices.Take(gameObject.scene.name);
        if (!halls || !gardens || !sun || !eye || halls.document!=sheet.name+"Halls" ||
            gardens.document!=sheet.name+"Gardens") throw new InvalidOperationException("Check scene bindings");
        sheet.BindPrints(ink,seals);
        spec=CampusWalk.Read();
        settings=JsonUtility.FromJson<ExploreSettings>(Resources.Load<TextAsset>("ExploreTuning").text);
        settings.Check();
        archive=new CampusArchive(sheet,spec);
        if(CampusDoor.Take())
        {
            Data.Theme=CampusDoor.Day.theme;
            Data.lens=CampusDoor.Lens;
            Data.audio=CampusDoor.Sound;
        }
        ui=new ExploreJournal();
        map=new CampusMap(sheet,archive);
        pocket=new PocketMap(sheet);
        if (inlaysModel) inlays=CampusInlays.Bind(inlaysModel,gardens.transform);
        var floors=new Footprints(spec.RouteRadius);
        trail=new CampusTrail(sheet,spec,floors,Data.position);
        CampusCamera.BindPaper(halls,gardens);
        rig=new CampusCamera(eye,sun,spec,sheet,Data);
        walker=new ExploreWalker(transform,eye,floors,settings.footfall,settings.walk,sheet);
        sprigs=new CampusSprigs(gardens);
        if (sheet.name==CampusDoor.Ncut) eye.gameObject.AddComponent<NcutFoliage>().Initialize(eye,gardens);
        var audio=JsonUtility.FromJson<VisitAudio>(Resources.Load<TextAsset>("VisitAudio").text);
        sound=new VisitSound(gameObject,audio,Data.audio,Data.audio,Data.audio);
        kites = new KiteClub(transform, eye, ui, sound.Turn, sound.Fold, sound.Letter,
            LocalRecords.GetInt(LocalRecords.Prefix + "Foldbook.SlowPaper", 0) != 0);
        var flight=ExploreFlightPlan.Read();
        pass=ExplorePass.Read(sheet);
        flock=KemingFlock.Bind(gardens,Data.passage);
        if (sheet.name==CampusDoor.YnuDonglu) squirrels=new DongluSquirrels(gardens);
        wheel=DesignWheel.Bind(halls);
        var sky=new ExploreAirspace(sheet,trail,flight,new[]{gardens,halls},flock);
        voyage=new ExploreVoyage(transform,trail,sky,null,flight,pass,Tell,sound.Turn,sound.Lift);
        desk=new TravelDesk(ui,pass,voyage);
        supper=new CampusSupper(transform,eye,trail,sheet);
        recess=RecessGame.Bind(sheet,ui,sound);
        voyage.Resume(Data.passage,sheet.edition==Data.edition);
        trim=new EntranceDetails(settings.trimRange);
        LetterSigns();
        InitNaiwaAndDiy();
        ResumeActivity();
        ScutBindCampus();
        ReadAlbum();
        if (archive.Recovered) Tell(archive.Damaged ? MenuText.Text.repair : W.recovered);
        entered=Time.unscaledTime;
        Frame(Vector3.zero,1);
        ready=dirty=true;
        Save();
    }

    bool HasBuiltPorch(Site site) =>
        site.house!=null ||
        sheet.name==CampusDoor.ScutGzic && site.id is "Stacks" or "Core" ||
        sheet.name==CampusDoor.GdutLongdong && site.id is "Waterside" or "Inside" or "Clinic" or "Reading" ||
        sheet.name==CampusDoor.GdutDongfeng && site.id is "Five" or "Cameras" or "Exhibit" or "Seven" ||
        sheet.name==CampusDoor.YnuDonglu && site.id is "Zhigong" or "Zeqing" or "EastCells" or "Residence" or
            "Yingqiu" or "Huize" or "Physics" or "Biology" or "Chemistry" or "DongluLibrary" ||
        sheet.name==CampusDoor.GdufeGz && (site.id is "Industry" or "IndustryB" ||
            site.form is "library" or "gym" or "teaching" or "law" or "lab" or "admin" or "dining") ||
        sheet.name==CampusDoor.GdufeFs && (site.id is "Library" or "Tongxin" ||
            site.form is "college" or "dining" or "shop");

    void LetterSigns()
    {
        void Write(Transform board,string text)
        {
            var box=board.GetComponent<MeshFilter>().sharedMesh.bounds;
            var size=box.size;
            float front=box.min.z-.013f;
            void Print(string word,float y,float height,string color)
            {
                var ink=Label(board,word,0,y,front,height,color);
                var print=ink.GetComponent<MeshRenderer>();
                print.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                print.receiveShadows=false;
            }
            var signInk=(sheet.name==CampusDoor.ScutGzic && board.name=="Plate_SouthGate") ||
                board.name is "Plate_EastArch" or "Inscription_GzicSouth" ? "51483e" :
                board.name=="Inscription_GzicCafe" ? "3b231a" : Cream;
            if (size.y>size.x)
            {
                // Rectangular tablets and facade banners center vertically;
                // leave extra headroom for tapered stone boulders elsewhere.
                float step=size.y*.73f/Max(1,text.Length);
                float top=sheet.name is CampusDoor.YnuDonglu or CampusDoor.GdutLongdong ? .365f : .276f;
                float glyph=Min(step*.9f,size.x*.68f);
                for (int i=0;i<text.Length;i++)
                    Print(text[i].ToString(),size.y*top-(i+.5f)*step,glyph,board.name=="Inscription_GcFalls"?"ffe090":"932c23");
                return;
            }
            Print(text,.007f,Min(size.y*.62f,(size.x-.31f)/Max(1,text.Length)),signInk);
        }
        void PrintGuide(PaperModel model, ScutGuide.Print[] prints)
        {
            foreach(var mark in prints)
            {
                if(!model.Find(mark.part,out var parent))throw new FormatException("Missing printed surface "+mark.part);
                var print=Label(parent,mark.text,mark.x,mark.y,mark.z,mark.size,mark.ink);
                print.localRotation=Quaternion.Euler(0,mark.yaw,0);
                var mesh=print.GetComponent<MeshRenderer>();
                mesh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mesh.receiveShadows=false;
            }
        }
        if(sheet.guide!=null)
        {
            PrintGuide(halls,sheet.guide.prints);
            PrintGuide(gardens,sheet.guide.street);
        }
        foreach (var site in sheet.sites)
        {
            if (!halls.Find("Plate_"+site.id,out var board)) continue;
            Write(board,site.Label);
            var bounds=board.GetComponent<MeshFilter>().sharedMesh.bounds;
            if(site.Open && !HasBuiltPorch(site))trim.Add(board,bounds.size.x,bounds.size.y,bounds.min.z);
            site.signTop=board.TransformPoint(new Vector3(0,bounds.max.y,0));
            for (int n=1; halls.Find($"Plate_{site.id}_Wing{n}",out var wing); n++)
                Write(wing,site.Label);
        }
        foreach (var label in W.signs)
            if (halls.Find("Inscription_"+label.name,out var sign) ||
                gardens.Find("Inscription_"+label.name,out sign)) Write(sign,label.text);
        if (sheet.directory!=null) LetterDirectory();
    }

    void Update()
    {
        if (!ready || page==Page.Leaving) return;
        var keys=TouchDeck.Keys;
        var mouse=TouchDeck.Pointer;
        StepVoiceBridge();
        if (voiceBridgeGui != null && voiceBridgeGui.ProcessEscape(keys)) return;
        bool walking=page==Page.Walking;
        bool overlayActive=walking &&
            ((photoMode != null && photoMode.IsActive) ||
             (clubStudio != null && clubStudio.IsInside) ||
             (historyHall != null && historyHall.IsInside) ||
             (diyWorkshop != null && diyWorkshop.IsOpen));
        ui.Read(walking && !overlayActive && rig.LookMode.Enabled ? null : mouse,
            walking && !overlayActive && keys!=null && keys.hKey.isPressed);
        if (walking && keys != null && keys.yKey.wasPressedThisFrame &&
            (emoteWheelGui == null || !emoteWheelGui.IsOpen) &&
            (!overlayActive || (clubStudio != null && clubStudio.IsInside) || (photoMode != null && photoMode.IsActive)))
            walker.ToggleSeat(clubStudio);
        if (walking && photoMode != null && photoMode.IsActive)
        {
            bool insideStudio = clubStudio != null && clubStudio.IsInside;
            bool insideHistory = historyHall != null && historyHall.IsInside;
            Vector3 focus = walker.PhotoFocus(insideStudio ? clubStudio.PlayerWorldPos : (insideHistory ? historyHall.PlayerWorldPos : Here));
            photoMode.CanPose = walker.CanPose;
            bool overPhotoUi = photoModeGui != null && (photoModeGui.ProcessActiveButtons(mouse) || photoModeGui.IsPointerOverActiveUi(mouse));
            photoMode.StepInputAndCamera(eye, focus, keys, mouse, Time.unscaledDeltaTime, overPhotoUi);
            walker.StepPhotoPose(photoMode.ActorPose, photoMode.OrbitYawDegrees, Mathf.Min(settings.maxStep, Time.unscaledDeltaTime));
            if (!insideStudio && !insideHistory)
            {
                rig.LightWalker(walker);
                kites.Photo(walker);
            }
            if (insideStudio)
            {
                float studioDt = Mathf.Min(settings.maxStep, Time.unscaledDeltaTime);
                clubStudio.StepTimers(studioDt);
                clubStudio.StepVisitSync(BuildLocalClubVisitAvatar(isMoving: false), studioDt);
            }
            photoMode.TryStartCapture(this);
            return;
        }
        if (walking && clubStudio != null && clubStudio.IsInside)
        {
            StepClubStudio(keys, mouse);
            return;
        }
        if (walking && historyHall != null && historyHall.IsInside)
        {
            StepHistoryHall(keys, mouse);
            return;
        }
        if (walking && diyWorkshop != null && diyWorkshop.IsOpen)
        {
            diyWorkshop.ProcessInput(keys, mouse, allowShortcutToggle: true);
            return;
        }
        switch (page)
        {
            case Page.Kite:
                if (kites.Input(keys, mouse))
                {
                    kites.CloseBook();
                    Turn(Page.Walking);
                }
                break;
            case Page.Supper: if(supper.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Outfit: if(wardrobe.Input(ui,keys,walker)) Turn(Page.Walking); break;
            case Page.Walking: Walk(keys,mouse); break;
            case Page.Campuses:
                int campus=CampusDoor.Selection(ui,keys);
                if (campus==CampusDoor.Cancel) Turn(Page.Walking);
                else if (campus>=0) Leave(campus);
                break;
            case Page.Travel:
                Travel(desk.Input(keys));
                break;
            case Page.Map: Navigate(keys); break;
            case Page.Reading:
                if (ui.Hit(ReadBack) || keys!=null && (keys.escapeKey.wasPressedThisFrame ||
                    keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) Turn(Page.Walking);
                break;
            case Page.Floors:
            case Page.Activities:
                if (sheet.guide!=null) ScutDirectoryInput(keys);
                else DirectoryInput(keys);
                break;
            case Page.Album: AlbumInput(keys); break;
            case Page.ScutAlbum: ScutAlbumInput(keys,mouse); break;
            case Page.ScutShuttle: ScutShuttleInput(keys); break;
            case Page.Event:
                if (sheet.guide!=null) ScutEventInput(keys);
                else EventInput(keys);
                break;
            case Page.ActivityDone:
                if (ui.Hit(ActivityBack) || keys!=null && (keys.escapeKey.wasPressedThisFrame ||
                    keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) Turn(Page.Walking);
                break;
            case Page.Pause: PauseInput(keys); break;
            case Page.Recess: RecessInput(keys); break;
        }
        sound.Mix(Data.audio,Data.audio,Data.audio,room!=null,page!=Page.Walking,Time.unscaledDeltaTime);
        if (dirty && Time.unscaledTime>=nextSave) Save();
    }

    void ReleaseLookModeForOverlay()
    {
        resumeFirstPerson = false;
        if (rig == null) return;
        bool wasAtEye = rig.LookMode.AtEye;
        if (rig.LookMode.Enabled)
        {
            rig.LookMode.Switch(false, true);
        }
        rig.LookMode.Release();
        if (wasAtEye)
        {
            Frame(Vector3.zero, 1);
        }
        walker?.Visible(true);
    }

    void Turn(Page next)
    {
        if(next is Page.Map or Page.Campuses or Page.Travel or Page.Floors or Page.Activities or Page.Event or Page.Reading or Page.Album or Page.ScutAlbum or Page.ScutShuttle)supper.Stop();
        if (next==Page.Outfit && rig.LookMode.AtEye)
        {
            resumeFirstPerson=true;
            rig.LookMode.Switch(false,true);
            rig.LookMode.Release();
            Frame(Vector3.zero,1);
        }
        else if (next!=Page.Walking)
        {
            if (next!=Page.Outfit) resumeFirstPerson=false;
            rig.LookMode.Release();
        }
        if (page==Page.Outfit && next==Page.Walking && resumeFirstPerson)
        {
            resumeFirstPerson=false;
            if (diyWorkshop == null || !diyWorkshop.IsOpen)
            {
                rig.LookMode.Switch(true,false);
            }
        }
        if(next==Page.Campuses) CampusDoor.Open(CampusMode.Explore);
        if (page==Page.Album) ClearPrint();
        if (page is Page.Walking or Page.Event or Page.ActivityDone or Page.ScutAlbum) Save();
        if (page==Page.ScutAlbum && next!=Page.ScutAlbum) ScutClosePreview();
        choice=0;
        if (next==Page.Map)
        {
            map.Open(Here);
            until=0;
        }
        page=next;
        sound.Turn();
    }

    void Tell(string text)
    {
        message=text;
        until=Time.unscaledTime+settings.notice;
    }

    void Travel(int request)
    {
        if (request==TravelDesk.None) return;
        if (voyage.Busy || jump>0) { Tell(pass.wait); return; }
        if (request==TravelDesk.List) { Turn(Page.Travel); return; }
        if (page!=Page.Walking) Turn(Page.Walking);
        if (request<0) return;
        until=0;
        supper.Stop();
        if (!voyage.Choose((ExploreRide)request,rig.Bearing)) return;
        goingToGame=false;
        target=null;
        dirty=true;
        sound.Turn();
    }

    bool followRoad;

    void FaceRoad(float dt)
    {
        if (!followRoad || target==null || !trail.Moving || rig.LookMode.Enabled) return;
        var forward=trail.Heading;
        if (forward.sqrMagnitude<.0001f) return;
        // Start turning several strides before arrival so the entrance stays in view.
        float yaw=(Here-target.Door).sqrMagnitude<81 ? target.angle :
            Atan2(forward.x,forward.z)*Rad2Deg;
        Data.bearing=Repeat(MoveTowardsAngle(Data.bearing,yaw,dt*168),360);
    }

    void Navigate(Keyboard k)
    {
        var site=map.Input(ui,k,out var close);
        if (close) { Turn(Page.Walking); return; }
        if (site==null) return;
        if (voyage.Riding)
        {
            if (!archive.Visited(site.id)) { Tell(W.unknown); return; }
            if (!voyage.Aim(site.Door)) { Tell(pass.meet); return; }
        }
        else
        {
            if (!trail.Aim(site.Door)) { Tell(W.blocked); return; }
        }
        goingToGame=false;
        followRoad=!voyage.Riding && sheet.name==CampusDoor.Ncut;
        target=site;
        until=0;
        Turn(Page.Walking);
    }

    bool AtDoor => !voyage.Riding && jump<=0 && !trail.Moving &&
        (room!=null || nearest.Open && ((Here-nearest.Door).sqrMagnitude<=spec.reach*spec.reach ||
            // The supper guide stops just outside normal door reach. Keep F available there.
            (nearest.house!=null || nearest.directory!=null) && supper.Available && supper.Destination==nearest.Door && supper.Arrived));

    // A door is a short, cancellable walking route. Both directions still use
    // the same floor sampling and jamb clearance as manual movement.
    void ThroughDoor()
    {
        supper.Stop();
        var site=room ?? nearest;
        bool enter=room==null;
        if (!trail.Aim(enter ? site.Foyer : site.Door)) { Tell(W.blocked); return; }
        Data.bearing=Repeat(site.angle+(enter?0:180),360);
        target=site;
        until=0;
        dirty=true;
    }

    void Walk(Keyboard k, Mouse mouse)
    {
        Mouse hudMouse = rig.LookMode.Enabled ? null : mouse;
        if (clubStudio != null && !voyage.Riding &&
            ((k != null && k.jKey.wasPressedThisFrame) || (clubStudioGui != null && clubStudioGui.CheckBadgeClicked(hudMouse, ClubBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            if (diyPropPlacer != null)
            {
                clubStudio.SyncDiyProps(diyPropPlacer.AvailableProps);
            }
            clubStudio.EnterStudio(Here, eye);
            walker.SetIndoors(true);
            walker.Draw(clubStudio.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
            return;
        }
        if (historyHall != null && !voyage.Riding &&
            ((k != null && k.iKey.wasPressedThisFrame) || (historyHallGui != null && historyHallGui.CheckBadgeClicked(hudMouse, HistoryHallBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            string universityId = UniversityHistoryPack.ResolveUniversityIdForScene(sheet.name);
            historyHall.EnterHall(Here, eye, universityId);
            walker.SetIndoors(true);
            walker.Draw(historyHall.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
            return;
        }
        if (photoMode != null && !voyage.Riding &&
            ((k != null && k.pKey.wasPressedThisFrame) || (photoModeGui != null && photoModeGui.CheckBadgeClicked(hudMouse, PhotoBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            photoMode.Enter(eye, walker.PhotoFocus(Here));
            return;
        }
        bool activityPromptActive = eventAt != null;
        if (diyWorkshop != null && (diyWorkshop.ProcessInput(k, hudMouse, allowShortcutToggle: !activityPromptActive && !GdufeActivityShortcut) || diyWorkshop.CheckHudBadgeClicked(hudMouse, DiyBadgeRect)))
        {
            if (diyWorkshop.IsOpen)
            {
                emoteWheelGui?.Close();
                ReleaseLookModeForOverlay();
            }
            return;
        }
        if (emoteWheelGui != null)
        {
            bool wheelWasOpen = emoteWheelGui.IsOpen;
            Mouse emoteMouse = wheelWasOpen ? mouse : hudMouse;
            if (emoteWheelGui.ProcessInput(k, emoteMouse, canInteract: !voyage.Riding))
            {
                if (!wheelWasOpen && emoteWheelGui.IsOpen)
                {
                    ReleaseLookModeForOverlay();
                }
                return;
            }
        }
        if (!voyage.Riding && kites.Request(k, hudMouse))
        {
            if (voyage.Busy || jump > 0) { Tell(pass.wait); return; }
            Turn(Page.Kite);
            kites.Open();
            return;
        }
        if (RequestRecess(k,hudMouse)) return;
        if(supper.Request(ui,k,mouse))
        {
            goingToGame=false;
            supper.Show(voyage.Riding||voyage.Busy||jump>0);
            Turn(Page.Supper);
            return;
        }
        bool cycleLens=rig.LookMode.Control(k,mouse,ui);
        if (MouseLook.AdjustKeys(k)) Tell(MouseLook.Label);
        if(Wardrobe.Requested(ui,k,mouse)) { Turn(Page.Outfit); return; }
        bool click=!rig.LookMode.Enabled && mouse!=null && mouse.leftButton.wasPressedThisFrame;
        if (k!=null && k.escapeKey.wasPressedThisFrame || click && !TouchDeck.Enabled && ui.Over(PauseTag)) { Turn(Page.Pause); return; }
        if (CampusDoor.Requested(ui,k,mouse))
        {
            if (voyage.Busy || jump>0) Tell(pass.wait);
            else Turn(Page.Campuses);
            return;
        }
        if (click && ui.OnPocket || k!=null && (k.mKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame))
        {
            Turn(Page.Map);
            return;
        }
        if (desk.Request(k,out var request)) { Travel(request); return; }
        if (k!=null && k.nKey.wasPressedThisFrame || click && !TouchDeck.Enabled && ui.Over(DayTag))
        {
            Data.Theme=Data.Theme.Next();
            rig.Day();
            dirty=true;
            sound.Turn();
            return;
        }
        if (cycleLens)
        {
            Data.lens=(Data.lens+1)%3;
            Tell(MenuText.Text.lenses[Data.lens]);
            dirty=true;
        }
        if (rig.Look(mouse,voyage.Riding))
        {
            followRoad=false;
            dirty=true;
        }
        float dt=Min(settings.maxStep,Time.deltaTime);
        if (dt<=0) return;
        flock?.Step(Here,voyage,dt);
        squirrels?.Step(Here,dt);
        var before=Here;
        if (voyage.Riding)
        {
            voyage.Step(k,dt);
            dirty=true;
            Frame(Vector3.zero,dt);
            return;
        }
        if (AtDoor && (click && ui.Over(DoorTag) || k!=null && k.fKey.wasPressedThisFrame))
        {
            ThroughDoor();
            return;
        }
        if (DirectoryRequest(k,click) || ScutDirectoryRequest(k,click)) return;
        if (note!=null && jump<=0 && (click && ui.Over(NoteTag) || k!=null && k.eKey.wasPressedThisFrame))
        {
            trail.Cancel();
            if (!archive.Has(note.id))
            {
                Data.stamps.Add(note.id);
                dirty=true;
                sound.Pick(true);
            }
            opened=Time.unscaledTime;
            Turn(Page.Reading);
            return;
        }
        if (click)
        {
            supper.Stop();
            target=null;
            if (!trail.Click(eye.ScreenPointToRay(mouse.position.ReadValue()))) Tell(W.blocked);
        }
        Vector3 d=Vector3.zero;
        float gait=settings.walk;
        if (k!=null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) d.z++;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) d.z--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) d.x++;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) d.x--;
            if (k.shiftKey.isPressed) gait=settings.run;
            if (k.ctrlKey.isPressed) gait=settings.stroll;
            if (k.spaceKey.wasPressedThisFrame && jump<=0)
            {
                rising=4.15f;
                sound.Lift();
            }
        }
        if(TouchDeck.Enabled)
        {
            var stick=TouchDeck.Motion;
            d=new Vector3(stick.x,0,stick.y);
            if(stick.sqrMagnitude>0)gait*=Lerp(.37f,1,stick.magnitude);
        }
        if (d.sqrMagnitude == 0f && Time.unscaledTime < voiceMoveUntil)
        {
            d = voiceMoveDir;
            if (voiceSprint) gait = settings.run;
        }
        if(d.sqrMagnitude>0){target=null;supper.Stop();}
        if (d.sqrMagnitude==0 && room?.house!=null && trail.Moving &&
            !rig.LookMode.Enabled && (mouse==null || !mouse.rightButton.isPressed))
        {
            var forward=trail.Heading;
            if(forward.sqrMagnitude>.001f)
                Data.bearing=Repeat(MoveTowardsAngle(Data.bearing,Atan2(forward.x,forward.z)*Rad2Deg,dt*163),360);
        }
        if (jump>0 || rising>0)
        {
            rising-=15.9f*dt;
            jump=Max(0,jump+rising*dt);
            if (jump==0) sound.Land();
        }
        FaceRoad(dt);
        trail.Step(rig.Direction(d),gait*dt);
        dirty|=Here!=before;
        Frame(Here-before,dt);
        CheckRecessWalk();
        if (!trail.Moving) target=null;
        if(supper.Step(trail.Moving,Here-before))Turn(Page.Supper);
    }

    void Frame(Vector3 delta, float dt)
    {
        room=voyage.Riding?null:sheet.Room(Here);
        Nearby();
        rig.Frame(Here,jump,room,nearest,voyage,dt);
        if (sheet.guide!=null) ScutUpdateCampus();
        walker.Visible(!rig.LookMode.AtEye);
        bool movingNow = delta.sqrMagnitude > 0.00001f;
        if (emoteController != null)
        {
            walker.SetEmote(emoteController.Step(movingNow, voyage.Riding, dt));
        }
        if (naiwaSpots != null)
        {
            var spotSpeech = naiwaSpots.Step(Here, dt, emoteController != null ? emoteController.ActiveEmoteId : 0, Data.night);
            naiwaSpeech = spotSpeech.HasSpeech ? spotSpeech.ActiveBanner : null;
        }
        pigeonFlock?.Step(Here, dt);
        voyage.Draw(walker,jump,delta,Data.night,dt);
        kites.Walk(Here, walker, delta, jump, dt,
            !voyage.Riding && !rig.LookMode.AtEye && room == null);
        sprigs.Brush(Here+Vector3.up*jump,dt);
        wheel?.Step(Here,dt);
        trim.Step(Here,Here,dt);
        inlays?.Approach(Here,dt);
        rig.LightWalker(walker);
        if (!voyage.Riding && walker.FootDown) sound.Step(room!=null);
    }

    void Nearby()
    {
        float best=float.PositiveInfinity;
        note=null;
        nearest=null;
        eventAt=null;
        scutEventAt=null;
        var p=Here;
        if (!voyage.Riding) dirty|=archive.Record(p);
        foreach (var site in sheet.sites)
        {
            var diff=p-site.Door;
            float d=diff.x*diff.x+diff.z*diff.z;
            bool inside=room==site;
            if (inside) d=-1;
            if (d<best) { best=d; nearest=site; }
            if (voyage.Riding || d>spec.reach*spec.reach || room!=null && !inside) continue;
            if (site==sheet.bridge && p.y<2) continue;
            if (!archive.Visited(site.id)) { Data.seen.Add(site.id); dirty=true; }
            if (site.Collectible && (inside || !site.Open) &&
                (note==null || inside || d<(p-note.Door).sqrMagnitude)) note=site;
        }
        if (!voyage.Riding && sheet.directory!=null) FindActivity();
        if (!voyage.Riding && sheet.guide!=null) ScutFindActivity();
    }

    bool Save()
    {
        if (!ready || !dirty) return !failed;
        nextSave=Time.unscaledTime+settings.saveDelay;
        failed=!archive.Store(trail.Position,voyage.Snapshot());
        dirty=failed;
        return !failed;
    }

    void Leave(int campus)
    {
        dirty=true;
        if (!Save()) return;
        page=Page.Leaving;
        CampusDoor.Enter(campus);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && page == Page.Kite) kites.Pause();
        if (ready && !focused && page==Page.Walking) Turn(Page.Pause);
        if (ready && !focused && page==Page.Recess) recess.Pause();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && page == Page.Kite) kites.Pause();
        if (paused && ready && page==Page.Recess) recess.Pause();
        if (paused && ready && page==Page.Walking && rig.LookMode.Enabled) Turn(Page.Pause);
        else if (paused && ready) Save();
    }

    void OnDisable() => rig?.LookMode.Release();
    void OnApplicationQuit() => Save();

    void InitNaiwaAndDiy()
    {
        EmbodimentBridge.EnsureInitialized();
        emoteController = new MemeEmoteController();
        emoteWheelGui = new MemeEmoteWheelGui(emoteController, EmoteBadgeRect);

        var campusSites = new List<(string siteId, Vector3 doorPos)>(sheet.sites.Length);
        for (int i = 0; i < sheet.sites.Length; i++)
            campusSites.Add((sheet.sites[i].id, sheet.sites[i].Door));
        naiwaSpots = new NaiwaCampusSpots(
            transform,
            EmbodimentBridge.Catalog,
            EmbodimentBridge.GlbLoader,
            campusSites,
            probe => (trail.Sample(probe, out float y), y),
            emoteController.Config);

        diyPropPlacer = new DiyPropPlacer(
            EmbodimentBridge.Config,
            EmbodimentBridge.GlbLoader,
            EmbodimentBridge.Validator.DiyRootPath,
            transform);
        _ = diyPropPlacer.RestoreCampusPlacementsAsync(CampusServices.Scope);

        diyWorkshop = new DiyWorkshopGui(
            EmbodimentBridge.Config,
            EmbodimentBridge.Validator,
            diyPropPlacer,
            EmbodimentBridge.GlbLoader,
            EmbodimentBridge.Catalog,
            onEquipAvatar: def =>
            {
                if (PlayerProfile.Current.SaveAvatar(PlayerProfile.Current.id, def.id))
                {
                    walker.SwitchAvatar(def);
                }
            },
            onToggleAccessory: acc =>
            {
                if (PlayerProfile.Current.ToggleAccessory(acc.id))
                {
                    walker.Dress();
                }
            },
            isAvatarEquipped: id => string.Equals(PlayerProfile.Current.ResolvedAvatarId, id, StringComparison.Ordinal),
            isAccessoryEquipped: id => PlayerProfile.Current.HasAccessory(id),
            playerPoseProvider: () => new DiyPlayerPose(Here, walker.ForwardDirection, trail.Sample));

        wardrobe.OnRequestDiyWorkshop = () =>
        {
            ReleaseLookModeForOverlay();
            diyWorkshop.Open();
        };
        string photosDirectory = Path.Combine(LocalRecords.Root, "Photos");
        photoMode = new PhotoModeController(photosDirectory);
        photoModeGui = new PhotoModeGui(photoMode);
        pigeonFlock = new CampusPigeonFlock(
            transform,
            sheet.Start + new Vector3(2.8f, 0f, 1.8f),
            trail.Sample,
            count: 3);
        clubStudio = new ClubStudioController(
            Path.Combine(LocalRecords.Root, "ClubStudio"),
            EmbodimentBridge.GlbLoader,
            transform,
            config: null,
            actorCatalog: EmbodimentBridge.Catalog,
            photosDirectory: photosDirectory,
            diyValidator: EmbodimentBridge.Validator,
            diyConfig: EmbodimentBridge.Config);
        if (diyPropPlacer != null)
        {
            clubStudio.SyncDiyProps(diyPropPlacer.AvailableProps);
        }
        photoMode.PhotoSaved += _ => clubStudio?.RefreshPhotoWall();
        photoMode.OnPinPhotoToClubFrame = (frameIndex, path) =>
        {
            if (clubStudio != null)
            {
                clubStudio.PinPhotoToGalleryFrame(frameIndex, path, out _);
            }
        };
        clubStudioGui = new ClubStudioGui(clubStudio);
        clubStudioGui.LocalAvatarProvider = BuildLocalClubVisitAvatar;
        historyHall = new HistoryHallController(transform);
        historyHallGui = new HistoryHallGui(historyHall);
        historyHallGui.OnExitClicked = () =>
        {
            if (historyHall != null && historyHall.IsInside)
            {
                historyHall.ExitHall(out _);
            }
        };
        historyHallGui.OnRequestPhotoMode = () =>
        {
            if (photoMode != null && historyHall.IsInside)
            {
                emoteWheelGui?.Close();
                photoMode.Enter(eye, walker.PhotoFocus(historyHall.PlayerWorldPos));
            }
        };
        voiceBridge = new VoiceBridgeClient(LocalRecords.Root);
        voiceBridgeGui = new VoiceBridgeSettingsGui(voiceBridge, Tell);
    }

    void StepVoiceBridge()
    {
        if (voiceBridge == null) return;
        voiceBridge.TickAudioOnMainThread();
        string overlay = photoMode != null && photoMode.IsActive ? "PhotoMode"
            : clubStudio != null && clubStudio.IsInside ? "ClubStudio"
            : historyHall != null && historyHall.IsInside ? "HistoryHall"
            : diyWorkshop != null && diyWorkshop.IsOpen ? "DiyWorkshop"
            : "None";
        voiceBridge.ReportGameState(sheet != null ? sheet.name : gameObject.scene.name, page.ToString(), overlay, Data.Theme.ToString());
        while (voiceBridge.TryDequeueAction(out VoiceActionPacket packet))
        {
            if (!string.IsNullOrWhiteSpace(packet.ReplyText))
            {
                Tell(packet.ReplyText);
            }
            if (!voiceBridge.Settings.allowRemoteActions || packet.Actions == null) continue;
            for (int i = 0; i < packet.Actions.Length; i++)
            {
                ApplyVoiceAction(packet.Actions[i]);
            }
        }
    }

    void ApplyVoiceAction(string action)
    {
        if (string.IsNullOrWhiteSpace(action)) return;
        if (page == Page.Kite) { if (action == "pause_or_back") kites.Pause(); return; }
        if (page==Page.Recess) { if (action=="pause_or_back") recess.Pause(); return; }
        switch (action)
        {
            case "cycle_sky":
                Data.Theme = Data.Theme.Next();
                rig.Day();
                dirty = true;
                sound.Turn();
                return;
            case "toggle_map":
                if (page == Page.Map) Turn(Page.Walking);
                else if (page == Page.Walking) Turn(Page.Map);
                return;
            case "toggle_photo_mode":
                if (photoMode == null) return;
                if (photoMode.IsActive) photoMode.Exit();
                else if (page == Page.Walking && !voyage.Riding)
                {
                    emoteWheelGui?.Close();
                    ReleaseLookModeForOverlay();
                    Vector3 focus = clubStudio != null && clubStudio.IsInside ? clubStudio.PlayerWorldPos
                        : historyHall != null && historyHall.IsInside ? historyHall.PlayerWorldPos
                        : Here;
                    photoMode.Enter(eye, walker.PhotoFocus(focus));
                }
                return;
            case "enter_or_exit_building":
                if (photoMode != null && photoMode.IsActive) photoMode.CycleFilter();
                return;
            case "toggle_first_person":
                if (photoMode != null && photoMode.IsActive) photoMode.ToggleCoPhotoPanel();
                return;
            case "toggle_club_studio":
                if (clubStudio == null || voyage.Riding) return;
                if (clubStudio.IsInside)
                {
                    clubStudio.ExitStudio(out _);
                    walker.SetIndoors(false);
                    Frame(Vector3.zero, 1f);
                }
                else if (page == Page.Walking)
                {
                    emoteWheelGui?.Close();
                    ReleaseLookModeForOverlay();
                    if (diyPropPlacer != null) clubStudio.SyncDiyProps(diyPropPlacer.AvailableProps);
                    clubStudio.EnterStudio(Here, eye);
                    walker.SetIndoors(true);
                    walker.Draw(clubStudio.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
                }
                return;
            case "toggle_history_hall":
                if (historyHall == null || voyage.Riding) return;
                if (historyHall.IsInside)
                {
                    historyHall.ExitHall(out _);
                    walker.SetIndoors(false);
                    Frame(Vector3.zero, 1f);
                }
                else if (page == Page.Walking)
                {
                    emoteWheelGui?.Close();
                    ReleaseLookModeForOverlay();
                    historyHall.EnterHall(Here, eye, "zjsu");
                    walker.SetIndoors(true);
                    walker.Draw(historyHall.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
                }
                return;
            case "toggle_emote_wheel":
                emoteWheelGui?.Toggle();
                return;
            case "toggle_wardrobe":
                if (page == Page.Outfit) Turn(Page.Walking);
                else if (page == Page.Walking) Turn(Page.Outfit);
                return;
            case "open_campus_switcher":
                if (page == Page.Walking && !voyage.Busy && jump <= 0f) Turn(Page.Campuses);
                return;
            case "follow_cat_or_music":
                Data.audio = !Data.audio;
                dirty = true;
                return;
            case "move_forward":
                voiceMoveDir = Vector3.forward; voiceSprint = false; voiceMoveUntil = Time.unscaledTime + 0.7f;
                return;
            case "move_forward_long":
                voiceMoveDir = Vector3.forward; voiceSprint = false; voiceMoveUntil = Time.unscaledTime + 1.6f;
                return;
            case "sprint_forward":
                voiceMoveDir = Vector3.forward; voiceSprint = true; voiceMoveUntil = Time.unscaledTime + 1.0f;
                return;
            case "move_backward":
                voiceMoveDir = Vector3.back; voiceSprint = false; voiceMoveUntil = Time.unscaledTime + 0.7f;
                return;
            case "move_left":
                voiceMoveDir = Vector3.left; voiceSprint = false; voiceMoveUntil = Time.unscaledTime + 0.55f;
                return;
            case "move_right":
                voiceMoveDir = Vector3.right; voiceSprint = false; voiceMoveUntil = Time.unscaledTime + 0.55f;
                return;
            case "pause_or_back":
                if (photoMode != null && photoMode.IsActive) photoMode.Exit();
                else if (historyHall != null && historyHall.IsInside) { historyHall.ExitHall(out _); walker.SetIndoors(false); }
                else if (clubStudio != null && clubStudio.IsInside) { clubStudio.ExitStudio(out _); walker.SetIndoors(false); }
                else if (page != Page.Walking) Turn(Page.Walking);
                else Turn(Page.Pause);
                return;
        }
        if (action.StartsWith("select_option_", StringComparison.Ordinal) &&
            int.TryParse(action.Substring("select_option_".Length), out int slot) && slot >= 1)
        {
            if (historyHall != null && historyHall.IsInside && slot <= 8)
            {
                historyHall.SelectChapter(slot - 1, teleportNearExhibit: true);
            }
            else if (emoteController != null && slot <= 6)
            {
                emoteController.Trigger(slot);
            }
        }
    }

    ClubVisitAvatarState BuildLocalClubVisitAvatar() => BuildLocalClubVisitAvatar(isMoving: false);

    ClubVisitAvatarState BuildLocalClubVisitAvatar(bool isMoving)
    {
        var profile = PlayerProfile.Current;
        var equippedDefs = profile.ResolveEquippedAccessoryDefinitions();
        var accessoryIds = new string[equippedDefs.Count];
        for (int i = 0; i < equippedDefs.Count; i++)
        {
            accessoryIds[i] = equippedDefs[i].id;
        }

        string displayName = !string.IsNullOrWhiteSpace(profile.id)
            ? profile.id
            : profile.AvatarDisplayName;

        return new ClubVisitAvatarState
        {
            peerId = clubStudio != null ? clubStudio.VisitService.LocalPeerId : string.Empty,
            displayName = displayName ?? string.Empty,
            actorId = profile.ClubActorId,
            accessoryIds = accessoryIds,
            localPos = clubStudio != null ? clubStudio.PlayerLocalPos : Vector3.zero,
            forward = clubStudio != null ? clubStudio.PlayerForwardLocal : Vector3.forward,
            emoteId = emoteController != null ? emoteController.ActiveEmoteId : 0,
            expressionMood = emoteController != null ? (int)emoteController.EffectiveExpressionMood : 0,
            isMoving = isMoving
        };
    }

    void StepClubStudio(Keyboard keys, Mouse mouse)
    {
        if (photoMode != null && keys != null && keys.pKey.wasPressedThisFrame)
        {
            emoteWheelGui?.Close();
            photoMode.Enter(eye, walker.PhotoFocus(clubStudio.PlayerWorldPos));
            return;
        }
        if (emoteWheelGui != null && emoteWheelGui.ProcessInput(keys, mouse, canInteract: true))
        {
            return;
        }
        bool consumedUi = clubStudioGui != null && clubStudioGui.ProcessInput(keys, mouse);
        if (!clubStudio.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, 1f);
            return;
        }
        float dt = Mathf.Min(settings.maxStep, Time.unscaledDeltaTime);
        if (dt <= 0f) dt = 0.016f;
        bool overUi = consumedUi || (clubStudioGui != null && clubStudioGui.IsPointerOverActiveUi(mouse));
        clubStudio.StepWalkAndCamera(eye, keys, mouse, settings.walk, dt, out Vector3 studioDelta, overUi);
        if (!clubStudio.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, 1f);
            return;
        }
        bool isMovingInStudio = studioDelta.sqrMagnitude > 0.00001f;
        if (emoteController != null)
        {
            walker.SetEmote(emoteController.Step(isMovingInStudio, false, dt));
        }
        walker.SetIndoors(true);
        walker.Draw(clubStudio.PlayerWorldPos, 0f, 0f, studioDelta, false, dt, null);
        clubStudio.StepVisitSync(BuildLocalClubVisitAvatar(isMovingInStudio), dt);
    }

    void StepHistoryHall(Keyboard keys, Mouse mouse)
    {
        if (photoMode != null && !historyHall.IsPlaqueOpen && keys != null && keys.pKey.wasPressedThisFrame)
        {
            emoteWheelGui?.Close();
            photoMode.Enter(eye, walker.PhotoFocus(historyHall.PlayerWorldPos));
            return;
        }
        if (emoteWheelGui != null)
        {
            if (historyHall.IsPlaqueOpen)
            {
                emoteWheelGui.Close();
            }
            else if (emoteWheelGui.ProcessInput(keys, mouse, canInteract: true))
            {
                return;
            }
        }
        bool consumedUi = historyHallGui != null && historyHallGui.ProcessInput(keys, mouse);
        if (!historyHall.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, 1f);
            return;
        }
        if (photoMode != null && photoMode.IsActive)
        {
            return;
        }
        float dt = Mathf.Min(settings.maxStep, Time.unscaledDeltaTime);
        if (dt <= 0f) dt = 0.016f;
        bool overUi = consumedUi || (historyHallGui != null && historyHallGui.IsPointerOverActiveUi(mouse));
        historyHall.StepWalkAndCamera(eye, keys, mouse, settings.walk, dt, out Vector3 hallDelta, overUi);
        if (!historyHall.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, 1f);
            return;
        }
        bool isMovingInHall = hallDelta.sqrMagnitude > 0.00001f;
        if (emoteController != null)
        {
            walker.SetEmote(emoteController.Step(isMovingInHall, false, dt));
        }
        walker.SetIndoors(true);
        walker.Draw(historyHall.PlayerWorldPos, 0f, 0f, hallDelta, false, dt, null);
    }

    void OnDestroy()
    {
        kites?.Dispose();
        ScutClosePreview();
        diyWorkshop?.Dispose();
        ClearPrint();
        voiceBridge?.Dispose();
        historyHall?.Dispose();
        clubStudio?.Dispose();
        pigeonFlock?.Dispose();
        photoMode?.Dispose();
        naiwaSpots?.Dispose();
        diyPropPlacer?.Dispose();
        supper?.Dispose();
        trim?.Dispose();
        pocket?.Dispose();
        voyage?.Dispose();
        rig?.Dispose();
        sound?.Dispose();
        walker?.Dispose();
        ui?.Dispose();
    }
}
