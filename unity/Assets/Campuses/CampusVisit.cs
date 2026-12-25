using System;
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
    public PaperModel gardens, halls;
    public Texture2D ink, seals;

    readonly Wardrobe wardrobe=new();
    CampusSupper supper;
    CampusMascots mascots;
    CampusSlips slips;
    PaperMusicBox musicBox;
    MusicBoxOverlay musicUi;
    CranePostPage cranePost;
    VisitingDuoRuntime duo;
    enum Page { Walking, Supper, Outfit, Map, Reading, Campuses, Travel, Pause, Leaving, Mascot, Slips, MusicBox, CranePost }
    CampusSheet sheet;
    CampusWalk spec;
    CampusArchive archive;
    CampusCamera rig;
    KemingFlock flock;
    DongluSquirrels squirrels;
    DesignWheel wheel;
    CampusSprigs sprigs;
    EntranceDetails trim;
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
    CampusWords W => CampusWords.Text;
    CampusArchive.Page Data => archive.Data;
    Vector3 Here => voyage.Riding ? voyage.Position : trail.Position;
    Page page;
    int choice;
    bool ready, dirty, failed;
    float jump, rising, entered, nextSave, until, opened;
    Site nearest, room, note, target;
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
            Data.night=CampusDoor.Day.night;
            Data.lens=CampusDoor.Lens;
            Data.audio=CampusDoor.Sound;
        }
        ui=new ExploreJournal();
        map=new CampusMap(sheet,archive);
        pocket=new PocketMap(sheet);
        var floors=new Footprints(spec.RouteRadius);
        trail=new CampusTrail(sheet,spec,floors,Data.position);
        CampusCamera.BindPaper(halls,gardens);
        rig=new CampusCamera(eye,sun,spec,sheet,Data);
        walker=new ExploreWalker(transform,eye,floors,settings.footfall,settings.walk,sheet);
        sprigs=new CampusSprigs(gardens);
        var audio=JsonUtility.FromJson<VisitAudio>(Resources.Load<TextAsset>("VisitAudio").text);
        sound=new VisitSound(gameObject,audio,Data.audio,Data.audio,Data.audio);
        var flight=ExploreFlightPlan.Read();
        pass=ExplorePass.Read(sheet);
        flock=KemingFlock.Bind(gardens,Data.passage);
        if (sheet.name==CampusDoor.YnuDonglu) squirrels=new DongluSquirrels(gardens);
        wheel=DesignWheel.Bind(halls);
        var sky=new ExploreAirspace(sheet,trail,flight,new[]{gardens,halls},flock);
        voyage=new ExploreVoyage(transform,trail,sky,null,flight,pass,Tell,sound.Turn,sound.Lift);
        desk=new TravelDesk(ui,pass,voyage);
        supper=new CampusSupper(transform,eye,trail,sheet);
        var life=CampusLifeSheet.ReadOrDefault(sheet.name);
        mascots=new CampusMascots(transform,eye,trail,sheet,()=>supper!=null && supper.Meal>=0,()=>walker?.RefreshFigure());
        slips=new CampusSlips(transform,sheet,life,supper);
        musicBox=new PaperMusicBox(gameObject,sheet.name);
        musicUi=new MusicBoxOverlay();
        cranePost=new CranePostPage();
        var duoKind=DuoLaunchBridge.Consume(out ulong duoSeed);
        if (duoKind!=VisitingDuoKind.None)
            duo=new VisitingDuoRuntime(this,transform,eye,floors,sheet,spec,duoKind,duoSeed);
        voyage.Resume(Data.passage,sheet.edition==Data.edition);
        trim=new EntranceDetails(settings.trimRange);
        LetterSigns();
        if (archive.Recovered) Tell(archive.Damaged ? MenuText.Text.repair : W.recovered);
        else if (!string.IsNullOrEmpty(CampusTickets.Current.LatestBanner)) Tell(CampusTickets.Current.LatestBanner);
        entered=Time.unscaledTime;
        Frame(Vector3.zero,1);
        ready=dirty=true;
        Save();
    }

    bool HasBuiltPorch(Site site) =>
        sheet.name==CampusDoor.ScutGzic && site.id is "Stacks" or "Core" ||
        sheet.name==CampusDoor.GdutLongdong && site.id is "Waterside" or "Inside" or "Clinic" or "Reading" ||
        sheet.name==CampusDoor.GdutDongfeng && site.id is "Five" or "Cameras" or "Exhibit" or "Seven" ||
        sheet.name==CampusDoor.YnuDonglu && site.id is "Zhigong" or "Zeqing" or "EastCells" or "Residence" or
            "Yingqiu" or "Huize" or "Physics" or "Biology" or "Chemistry" or "DongluLibrary";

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
                board.name=="Inscription_GzicSouth" ? "51483e" :
                board.name=="Inscription_GzicCafe" ? "3b231a" : Cream;
            if (size.y>size.x)
            {
                // Rectangular tablets and facade banners center vertically;
                // leave extra headroom for tapered stone boulders elsewhere.
                float step=size.y*.73f/Max(1,text.Length);
                float top=sheet.name is CampusDoor.YnuDonglu or CampusDoor.GdutLongdong ? .365f : .276f;
                float glyph=Min(step*.9f,size.x*.68f);
                for (int i=0;i<text.Length;i++)
                    Print(text[i].ToString(),size.y*top-(i+.5f)*step,glyph,"932c23");
                return;
            }
            Print(text,.007f,Min(size.y*.62f,(size.x-.31f)/Max(1,text.Length)),signInk);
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
    }

    void Update()
    {
        if (!ready || page==Page.Leaving) return;
        var keys=TouchDeck.Keys;
        var mouse=TouchDeck.Pointer;
        musicBox?.Step(Time.unscaledDeltaTime);
        if (duo!=null && duo.Active)
        {
            ui.Read(mouse,false);
            if (duo.Step(keys,Min(settings.maxStep,Time.deltaTime)))
            {
                sound.Mix(Data.audio,Data.audio,Data.audio,room!=null,false,Time.unscaledDeltaTime);
                return;
            }
        }
        ui.Read(mouse, page==Page.Walking && keys!=null && keys.hKey.isPressed);
        switch (page)
        {
            case Page.Supper: if(supper.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Mascot: if(mascots!=null && mascots.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Slips: if(slips!=null && slips.Input(ui,keys))Turn(Page.Walking); break;
            case Page.MusicBox: if(musicUi!=null && musicUi.Input(ui,keys,musicBox))Turn(Page.Walking); break;
            case Page.CranePost: if(cranePost!=null && cranePost.Input(ui,keys))Turn(Page.Walking); break;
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
            case Page.Pause: PauseInput(keys); break;
        }
        sound.Mix(Data.audio,Data.audio,Data.audio,room!=null,page!=Page.Walking,Time.unscaledDeltaTime);
        if (dirty && Time.unscaledTime>=nextSave) Save();
    }

    void Turn(Page next)
    {
        if(next is Page.Map or Page.Campuses or Page.Travel or Page.Mascot or Page.Slips or Page.MusicBox or Page.CranePost)supper.Stop();
        if(next==Page.Campuses) CampusDoor.Open(CampusMode.Explore);
        if (page==Page.Walking) Save();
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
        target=null;
        dirty=true;
        sound.Turn();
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
        target=site;
        until=0;
        Turn(Page.Walking);
    }

    bool AtDoor => !voyage.Riding && jump<=0 && !trail.Moving &&
        (room!=null || nearest.Open && (Here-nearest.Door).sqrMagnitude<=spec.reach*spec.reach);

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
        if(supper.Request(ui,k,mouse))
        {
            supper.Show(voyage.Riding||voyage.Busy||jump>0);
            Turn(Page.Supper);
            return;
        }
        if(Wardrobe.Requested(ui,k,mouse)) { Turn(Page.Outfit); return; }
        if(slips!=null && slips.RequestOpen(ui,k,mouse)) { Turn(Page.Slips); return; }
        if(musicUi!=null && musicUi.RequestOpen(ui,k,mouse)) { Turn(Page.MusicBox); return; }
        if(cranePost!=null && cranePost.RequestOpen(ui,k,mouse)) { cranePost.Open(sheet.name,Data.night); Turn(Page.CranePost); return; }
        bool click=mouse!=null && mouse.leftButton.wasPressedThisFrame;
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
            Data.night=!Data.night;
            rig.Day();
            dirty=true;
            sound.Turn();
            return;
        }
        if (k!=null && k.vKey.wasPressedThisFrame)
        {
            Data.lens=(Data.lens+1)%3;
            Tell(MenuText.Text.lenses[Data.lens]);
            dirty=true;
        }
        dirty|=rig.Look(mouse,voyage.Riding);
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
        if (jump<=0 && mascots!=null && mascots.RequestInteract(ui,k,mouse))
        {
            trail.Cancel();
            supper.Stop();
            Turn(Page.Mascot);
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
        if(d.sqrMagnitude>0){target=null;supper.Stop();}
        if (jump>0 || rising>0)
        {
            rising-=15.9f*dt;
            jump=Max(0,jump+rising*dt);
            if (jump==0) sound.Land();
        }
        trail.Step(rig.Direction(d),gait*dt);
        if (!trail.Moving) target=null;
        dirty|=Here!=before;
        Frame(Here-before,dt);
        if(supper.Step(trail.Moving,Here-before))Turn(Page.Supper);
    }

    void Frame(Vector3 delta, float dt)
    {
        room=voyage.Riding?null:sheet.Room(Here);
        Nearby();
        rig.Frame(Here,jump,room,nearest,voyage,dt);
        voyage.Draw(walker,jump,delta,Data.night,dt);
        sprigs.Brush(Here+Vector3.up*jump,dt);
        wheel?.Step(Here,dt);
        trim.Step(Here,Here,dt);
        float walkSpeed=dt>0 && dt<1 ? new Vector2(delta.x,delta.z).magnitude/dt : 0;
        mascots?.Step(Here,walkSpeed,Data.night,false,dt);
        if (slips!=null && slips.Step(Here,out string slipToast) && !string.IsNullOrEmpty(slipToast))
        {
            Tell(slipToast);
            sound.Turn();
        }
        rig.LightWalker(walker);
        if (!voyage.Riding && walker.FootDown) sound.Step(room!=null);
    }

    void Nearby()
    {
        float best=float.PositiveInfinity;
        note=null;
        nearest=null;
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
        if (ready && !focused && page==Page.Walking) Turn(Page.Pause);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && ready) Save();
    }

    void OnApplicationQuit() => Save();

    void OnDestroy()
    {
        duo?.Dispose();
        cranePost?.Dispose();
        musicBox?.Dispose();
        slips?.Dispose();
        mascots?.Dispose();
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
