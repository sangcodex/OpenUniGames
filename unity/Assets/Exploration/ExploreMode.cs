using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Attach after Letter.Awake without serializing anything into Xiasha. The other
// modes never share an input frame, a route, or a save with this component.
[DisallowMultipleComponent, DefaultExecutionOrder(100)]
internal sealed partial class ExploreMode : MonoBehaviour
{
    readonly Wardrobe wardrobe=new();
    CampusSupper supper;
    CampusMascots mascots;
    CampusSlips slips;
    PaperMusicBox musicBox;
    MusicBoxOverlay musicUi;
    CranePostPage cranePost;
    ExploreLifeOverlay lifeOverlay;
    enum Page { Title, Supper, Outfit, Prepare, Walking, Map, Pause, Adjust, Passage, Campuses, Leaving, Mascot, Slips, MusicBox, CranePost }

    sealed class ExploreLifeOverlay : MonoBehaviour
    {
        ExploreMode owner;
        internal void Bind(ExploreMode host) => owner=host;
        void OnGUI()
        {
            if (!owner || !owner.enabled || Event.current.type!=EventType.Repaint) return;
            owner.DrawLifeOverlay();
        }
    }
    const string BookScene = "Xiasha";

    Letter book;
    Letter.ExploreStage stage;
    ExploreCamera rig;
    ExploreWalker walker;
    Letter.ExploreAudio sound;
    ExploreTrail trail;
    ExplorePopups popups;
    ExploreClimate climate;
    ExploreStreets streets;
    ExploreSettings settings;
    ExploreWords words;
    ExploreArchive archive;
    ExploreJournal ui;
    PocketMap pocket;
    ExploreMap map;
    ExploreVoyage voyage;
    ExplorePass pass;
    string companionSpeech;
    partial void OnCompanionEnter();
    partial void OnCompanionFrame(Vector3 position, float dt);
    partial void OnCompanionExit();
    Vector3 Here => voyage.Riding ? voyage.Position : trail.Position;
    Page page;
    bool night, revisiting, dirty;
    int lens, pauseChoice, selection, zone;
    string message;
    float messageUntil, nextWrite, pulse, timeScale, entered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.TryGetComponent<Letter>(out var owner) || scene.name != BookScene || !owner.ExploreReady ||
                root.TryGetComponent<ExploreMode>(out _)) continue;
            root.AddComponent<ExploreMode>();
        }
    }

    void Awake()
    {
        book = GetComponent<Letter>();
        archive = new ExploreArchive(book.ExploreProfile);
        settings = JsonUtility.FromJson<ExploreSettings>(Resources.Load<TextAsset>("ExploreTuning").text);
        words = JsonUtility.FromJson<ExploreWords>(Resources.Load<TextAsset>("ExploreZh").text);
        settings.Check();
        words.Check();
        if(CampusServices.Landmarks!=null) words.sites=CampusServices.Landmarks;
        ui = new ExploreJournal();
        map = new ExploreMap(words);
    }

    void Enter(ExploreArchive.Entry saved)
    {
        if (page != Page.Prepare) return;
        var gate = CampusAtlas.Current.site[(int)CampusAtlas.Landmark.FlightGate];
        Vector3 start = saved == null ? gate.origin + gate.entry : ExploreRelocation.Project(saved.position, saved.edition);
        lens = saved?.lens ?? 0;
        timeScale = Time.timeScale;
        stage = new Letter.ExploreStage(book);
        stage.Open(start);
        pocket=new PocketMap();
        var record=ExploreRelocation.Transfer(saved,stage.World,stage.Floors,ref start);
        trail = new ExploreTrail(stage.World, stage.Floors, start, record);
        rig = new ExploreCamera(settings, stage.Camera, stage.World);
        walker = new ExploreWalker(transform, stage.Camera, stage.Floors, settings.footfall, settings.walk);
        sound = new Letter.ExploreAudio(book, walker);
        if (saved?.hasMusic == true) sound.Music = saved.music;
        popups = new ExplorePopups(stage.World, stage.PaperSounds, stage.Leaf);
        climate = new ExploreClimate(transform, stage.Camera, stage.Flakes, popups.Lamps,
            saved?.finds, saved?.lamps, trail, stage.World, walker);
        streets = new ExploreStreets(transform, climate, popups, stage.World, trail);
        pass = ExplorePass.Read();
        var flight = ExploreFlightPlan.Read();
        voyage = new ExploreVoyage(transform, stage, trail, flight, pass, Tell);
        desk=new TravelDesk(ui,pass,voyage);
        supper=new CampusSupper(transform,stage.Camera,trail);
        var life=CampusLifeSheet.ReadOrDefault(BookScene);
        mascots=new CampusMascots(transform,stage.Camera,trail,null,()=>supper!=null && supper.Meal>=0,()=>{walker?.RefreshFigure();climate?.RefreshLantern();});
        mascots.BindOverlay(ui,()=>enabled && page==Page.Walking && !voyage.Riding && stage.Air<=0,()=>enabled && page==Page.Mascot);
        slips=new CampusSlips(transform,null,life,supper);
        musicBox=new PaperMusicBox(gameObject,BookScene);
        musicUi=new MusicBoxOverlay();
        cranePost=new CranePostPage();
        lifeOverlay=gameObject.AddComponent<ExploreLifeOverlay>();
        lifeOverlay.Bind(this);
        voyage.Resume(saved);
        OnCompanionEnter();
        ApplyDay();
        entered = Time.unscaledTime;
        page = Page.Walking;
        Frame(Vector3.zero, false, 1);
        if (saved != null && archive.Recovered) Tell(words.restored);
        else if (archive.Damaged) Tell(MenuText.Text.repair);
        dirty = true;
        Save();
    }

    void Update()
    {
        if (page is Page.Leaving or Page.Title) return;
        var keys = TouchDeck.Keys;
        var mouse = TouchDeck.Pointer;

        ui.Read(mouse, page==Page.Walking && keys!=null && keys.hKey.isPressed);
        musicBox?.Step(Time.unscaledDeltaTime);
        switch (page)
        {
            case Page.Prepare: case Page.Adjust: WeatherInput(keys); return;
            case Page.Map: MapInput(keys); break;
            case Page.Passage: PassInput(keys); break;
            case Page.Pause: PauseInput(keys); break;
            case Page.Campuses: SwitchCampus(keys); break;
            case Page.Supper: if(supper.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Mascot: if(mascots!=null && mascots.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Slips: if(slips!=null && slips.Input(ui,keys))Turn(Page.Walking); break;
            case Page.MusicBox: if(musicUi!=null && musicUi.Input(ui,keys,musicBox))Turn(Page.Walking); break;
            case Page.CranePost: if(cranePost!=null && cranePost.Input(ui,keys))Turn(Page.Walking); break;
            case Page.Outfit:
                if(wardrobe.Input(ui,keys,walker)) Turn(Page.Walking);
                climate.RefreshLantern();
                break;
            case Page.Walking: Walk(keys, mouse); break;
        }
        if (page == Page.Leaving) return;
        sound.Mix(Here, night, page != Page.Walking, Time.unscaledDeltaTime);
        if (dirty && Time.unscaledTime >= nextWrite) Save();
    }

    void Walk(Keyboard k, Mouse mouse)
    {
        if(supper.Request(ui,k,mouse))
        {
            supper.Show(voyage.Riding||voyage.Busy||stage.Air>0);
            Turn(Page.Supper);
            return;
        }
        if(Wardrobe.Requested(ui,k,mouse)) { Turn(Page.Outfit); return; }
        if(slips!=null && slips.RequestOpen(ui,k,mouse)) { Turn(Page.Slips); return; }
        if(musicUi!=null && musicUi.RequestOpen(ui,k,mouse)) { Turn(Page.MusicBox); return; }
        if(cranePost!=null && cranePost.RequestOpen(ui,k,mouse)) { cranePost.Open(BookScene,night); Turn(Page.CranePost); return; }
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame) { Turn(Page.Pause); return; }
            if (k.tabKey.wasPressedThisFrame || k.mKey.wasPressedThisFrame) { Turn(Page.Map); return; }
            if (k.nKey.wasPressedThisFrame)
            {
                day.night = !night;
                day.shuffled = false;
                ApplyDay();
                dirty = true;
                Tell(night ? words.night : words.day);
                stage.PageSound();
            }
            if (k.vKey.wasPressedThisFrame)
            {
                lens = (lens + 1) % settings.views.Length;
                dirty = true;
                Tell(words.views[lens]);
                stage.PageSound();
            }
        }

        if (mouse != null && mouse.leftButton.wasPressedThisFrame && ui.OnPocket)
        {
            Turn(Page.Map);
            return;
        }
        if (CampusDoor.Requested(ui,k,mouse))
        {
            if (voyage.Busy || stage.Air > 0) { Tell(pass.wait); return; }
            Turn(Page.Campuses);
            return;
        }
        if (RequestPass(k)) return;
        rig.Look(mouse, lens, voyage.Riding);
        float dt = Min(settings.maxStep, Time.deltaTime);
        if (dt <= 0) return;
        if (voyage.Riding)
        {
            Vector3 before = Here;
            voyage.Step(k, dt);
            dirty = true;
            Frame(Here - before, false, dt);
            return;
        }
        if (stage.Air <= 0 && mascots != null && mascots.RequestInteract(ui, k, mouse))
        {
            trail.Cancel();
            supper.Stop();
            Turn(Page.Mascot);
            return;
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            supper.Stop();
            revisiting = false;
            if (trail.Click(stage.Camera.ScreenPointToRay(mouse.position.ReadValue())))
            {
                pulse = Time.unscaledTime;
                messageUntil = 0;
                if (trail.Adjusted) Tell(words.adjusted);
            }
            else Tell(words.blocked);
        }

        Vector3 direction = Vector3.zero;
        bool jump = false, use = false;
        float speed = settings.walk;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) direction.z++;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) direction.z--;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) direction.x++;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) direction.x--;
            if (k.ctrlKey.isPressed) speed = settings.stroll;
            else if (k.shiftKey.isPressed) speed = settings.run;
            jump = k.spaceKey.wasPressedThisFrame;
            use = k.eKey.wasPressedThisFrame;
        }

        if(TouchDeck.Enabled)
        {
            var stick=TouchDeck.Motion;
            direction=new Vector3(stick.x,0,stick.y);
            if(stick.sqrMagnitude>0)speed*=Mathf.Lerp(.37f,1,stick.magnitude);
        }
        if(direction.sqrMagnitude>0)supper.Stop();
        Vector3 old = trail.Position;
        stage.JumpFrame(jump, dt);
        trail.Step(rig.Direction(direction), speed * dt, stage.Air);
        var delta = trail.Position - old;
        dirty |= delta.sqrMagnitude > 0;
        Frame(delta, use, dt);
        if(supper.Step(trail.Moving,delta))Turn(Page.Supper);
    }

    void Frame(Vector3 travel, bool use, float dt)
    {
        Vector3 p = Here;
        zone = streets.Current(p);
        stage.MovePaper(p, dt, voyage.Riding, voyage.Mode == ExploreRide.Skiff ? voyage.Open : -1, voyage.Rowing);
        rig.Frame(p, walker.LampPosition, travel, lens, dt, voyage);
        popups.Tick(p, dt);
        streets.Tick(p, stage.Camera);
        OnCompanionFrame(p,dt);
        float walkSpeed = dt > 0 && dt < 1 ? new Vector2(travel.x, travel.z).magnitude / dt : 0;
        bool wet = day.weather is ExploreDay.Sky.Rain or ExploreDay.Sky.Snow;
        mascots?.Step(p, walkSpeed, night, wet, dt);
        if (slips != null && slips.Step(p, out string slipToast) && !string.IsNullOrEmpty(slipToast))
        {
            Tell(slipToast);
            stage.PageSound();
        }
        voyage.Draw(walker, stage.Air, travel, night, dt);
        climate.Tick(p, night, use, dt);
        rig.Atmosphere(voyage);
        stage.FrameLight(walker);
        sound.Tick(p, climate.Found, climate.LitNow, dt);
        if (climate.Found >= 0)
        {
            Tell(words.picked + "  " + words.finds[climate.Found]);
        }
        if (climate.LitNow && climate.Found < 0 && (use || climate.LampCount == 1))
            Tell(words.glimmer);
        if (climate.LitNow || climate.Found >= 0) dirty = true;
    }

    void LateUpdate()
    {
        if (page == Page.Walking) stage.Reflect();
    }

    void Turn(Page next)
    {
        if(next is Page.Map or Page.Campuses or Page.Passage or Page.Mascot or Page.Slips or Page.MusicBox or Page.CranePost)supper.Stop();
        if(next==Page.Campuses) CampusDoor.Open(CampusMode.Explore);
        if (next == Page.Map)
        {
            map.Open(trail, climate, Here, book.StreetBook, voyage.Airborne);
            selection = map.Nearest;
        }
        if (next == Page.Pause) pauseChoice = 0;
        if (page == Page.Walking) Save();
        page = next;
        Time.timeScale = page == Page.Walking ? timeScale : 0;
        stage.PageSound();
    }

    void Tell(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + settings.notice;
    }

    bool Save()
    {
        if (!dirty) return true;
        nextWrite = Time.unscaledTime + settings.saveDelay;
        if (!archive.Store(trail, climate, lens, day, sound.Music, voyage.Snapshot()))
        {
            Tell(words.saveIssue);
            return false;
        }
        dirty = false;
        return true;
    }

    void Leave(bool quit)
    {
        if (!Save()) return;
        Time.timeScale = timeScale;
        page = Page.Leaving;
        if (quit) Application.Quit();
        else SceneManager.LoadScene(CampusDoor.Home);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && page == Page.Walking) Turn(Page.Pause);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && page == Page.Walking) Turn(Page.Pause);
    }

    void OnApplicationQuit() => Save();

    void DrawLifeOverlay()
    {
        if (ui==null) return;
        GUI.depth=-12;
        ui.Begin();
        try
        {
            if (page==Page.Walking)
            {
                slips?.DrawHud(ui);
                musicUi?.DrawHud(ui,musicBox);
                cranePost?.DrawHud(ui);
            }
            else if (page==Page.Slips) slips?.DrawJournal(ui);
            else if (page==Page.MusicBox) musicUi?.DrawOverlay(ui,musicBox);
            else if (page==Page.CranePost) cranePost?.Draw(ui);
        }
        finally { ui.End(); }
    }

    void OnDestroy()
    {
        if (lifeOverlay) Destroy(lifeOverlay);
        cranePost?.Dispose();
        musicBox?.Dispose();
        slips?.Dispose();
        mascots?.Dispose();
        supper?.Dispose();
        pocket?.Dispose();
        if (stage != null) Time.timeScale = timeScale;
        if (voyage != null) OnCompanionExit();
        voyage?.Dispose();
        climate?.Dispose();
        sound?.Dispose();
        walker?.Dispose();
        popups?.Dispose();
        streets?.Dispose();
        map?.Dispose();
        ui?.Dispose();
    }
}
