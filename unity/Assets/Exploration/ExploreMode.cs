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
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Attach after Letter.Awake without serializing anything into Xiasha. The other
// modes never share an input frame, a route, or a save with this component.
[DisallowMultipleComponent, DefaultExecutionOrder(100)]
internal sealed partial class ExploreMode : MonoBehaviour
{
    readonly Wardrobe wardrobe=new();
    CampusSupper supper;
    KiteClub kites;
    enum Page { Title, Supper, Kite, Outfit, Prepare, Walking, Map, Pause, Adjust, Passage, Campuses, Leaving }
    const string BookScene = "Xiasha";

    Letter book;
    Letter.ExploreStage stage;
    ExploreCamera rig;
    ExploreWalker walker;
    Letter.ExploreAudio sound;
    ExploreTrail trail;
    readonly Letter.PaperHop hop = new();
    PaperFrogs frogs;
    HopAim? aim;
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
    // Row 3 HUD strip below weatherTag (y=68..95) and MouseLook.Tab (x=464..628, y=75..108).
    static readonly Rect EmoteBadgeRect = new(24f, 116f, 145f, 36f);
    static readonly Rect DiyBadgeRect = new(177f, 116f, 145f, 36f);
    static readonly Rect PhotoBadgeRect = new(330f, 116f, 128f, 36f);
    static readonly Rect ClubBadgeRect = new(466f, 116f, 136f, 36f);
    static readonly Rect HistoryHallBadgeRect = HistoryHallGui.DefaultHudBadgeRect;
    string companionSpeech;
    string naiwaSpeech;
    partial void OnCompanionEnter();
    partial void OnCompanionFrame(Vector3 position, float dt);
    partial void OnCompanionExit();
    Vector3 Here => voyage.Riding ? voyage.Position : hop.WaterFoot ?? trail.Position;
    Page page;
    bool night, revisiting, dirty, resumeFirstPerson;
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
        frogs = new PaperFrogs(transform, stage, trail, hop, words, book.ReducedPaper);
        kites = new KiteClub(transform, stage.Camera, ui, stage.PageSound, stage.FoldSound, stage.PostSound, book.ReducedPaper);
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
        voyage.Resume(saved);
        OnCompanionEnter();
        InitNaiwaAndDiy();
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
        StepVoiceBridge();
        if (voiceBridgeGui != null && voiceBridgeGui.ProcessEscape(keys)) return;

        bool walking = page == Page.Walking;
        bool overlayActive = walking &&
            ((photoMode != null && photoMode.IsActive) ||
             (clubStudio != null && clubStudio.IsInside) ||
             (historyHall != null && historyHall.IsInside) ||
             (diyWorkshop != null && diyWorkshop.IsOpen));
        ui.Read(walking && !overlayActive && rig.LookMode.Enabled ? null : mouse,
            walking && !overlayActive && keys != null && keys.hKey.isPressed);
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
            photoMode.StepInputAndCamera(stage.Camera, focus, keys, mouse, Time.unscaledDeltaTime, overPhotoUi);
            walker.StepPhotoPose(photoMode.ActorPose, photoMode.OrbitYawDegrees, Mathf.Min(settings.maxStep, Time.unscaledDeltaTime));
            if (!insideStudio && !insideHistory)
            {
                stage.FrameLight(walker, hop.Fold);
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
            case Page.Prepare: case Page.Adjust: WeatherInput(keys); return;
            case Page.Map: MapInput(keys); break;
            case Page.Passage: PassInput(keys); break;
            case Page.Pause: PauseInput(keys); break;
            case Page.Campuses: SwitchCampus(keys); break;
            case Page.Kite:
                if (kites.Input(keys, mouse))
                {
                    kites.CloseBook();
                    Turn(Page.Walking);
                }
                break;
            case Page.Supper: if(supper.Input(ui,keys))Turn(Page.Walking); break;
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

    void ReleaseLookModeForOverlay()
    {
        hop.Interrupt();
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
            Frame(Vector3.zero, false, 1);
        }
        walker?.Visible(true);
    }

    void Walk(Keyboard k, Mouse mouse)
    {
        Mouse hudMouse = rig.LookMode.Enabled ? null : mouse;
        if (hudMouse != null && ui.Cursor.y is >= 0 and <= 262 &&
            (hudMouse.delta.ReadValue().sqrMagnitude > 0 || hudMouse.leftButton.isPressed))
            hudUntil = Time.unscaledTime + 1.6f;
        if (clubStudio != null && !voyage.Riding &&
            ((k != null && k.jKey.wasPressedThisFrame) || (clubStudioGui != null && clubStudioGui.CheckBadgeClicked(hudMouse, ClubBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            if (diyPropPlacer != null)
            {
                clubStudio.SyncDiyProps(diyPropPlacer.AvailableProps);
            }
            clubStudio.EnterStudio(Here, stage.Camera);
            walker.SetIndoors(true);
            walker.Draw(clubStudio.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
            return;
        }
        if (historyHall != null && !voyage.Riding &&
            ((k != null && k.iKey.wasPressedThisFrame) || (historyHallGui != null && historyHallGui.CheckBadgeClicked(hudMouse, HistoryHallBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            historyHall.EnterHall(Here, stage.Camera, "zjsu");
            walker.SetIndoors(true);
            walker.Draw(historyHall.PlayerWorldPos, 0f, 0f, Vector3.zero, false, 1f, null);
            return;
        }
        if (photoMode != null && !voyage.Riding &&
            ((k != null && k.pKey.wasPressedThisFrame) || (photoModeGui != null && photoModeGui.CheckBadgeClicked(hudMouse, PhotoBadgeRect))))
        {
            emoteWheelGui?.Close();
            ReleaseLookModeForOverlay();
            photoMode.Enter(stage.Camera, walker.PhotoFocus(Here));
            return;
        }
        if (diyWorkshop != null && (diyWorkshop.ProcessInput(k, hudMouse, allowShortcutToggle: true) || diyWorkshop.CheckHudBadgeClicked(hudMouse, DiyBadgeRect)))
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
            if (voyage.Busy || hop.Active) { Tell(pass.wait); return; }
            Turn(Page.Kite);
            kites.Open();
            return;
        }
        if(supper.Request(ui,k,mouse))
        {
            supper.Show(voyage.Riding||voyage.Busy||hop.Active);
            Turn(Page.Supper);
            return;
        }
        bool cycleLens = rig.LookMode.Control(k, mouse, ui);
        if (MouseLook.AdjustKeys(k)) Tell(MouseLook.Label);
        if(Wardrobe.Requested(ui,k,mouse)) { Turn(Page.Outfit); return; }
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame) { Turn(Page.Pause); return; }
            if (k.tabKey.wasPressedThisFrame || k.mKey.wasPressedThisFrame) { Turn(Page.Map); return; }
            if (k.nKey.wasPressedThisFrame)
            {
                day.theme = day.theme.Next();
                day.shuffled = false;
                ApplyDay();
                dirty = true;
                Tell(day.theme.Label());
                stage.PageSound();
            }
            if (cycleLens)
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
            if (voyage.Busy || hop.Active) { Tell(pass.wait); return; }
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
        if (!rig.LookMode.Enabled && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            if (hop.Leaping) { Tell(words.landFirst); return; }
            supper.Stop();
            revisiting = false;
            hop.Interrupt();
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
        if (direction.sqrMagnitude == 0f && Time.unscaledTime < voiceMoveUntil)
        {
            direction = voiceMoveDir;
            if (voiceSprint) speed = settings.run;
        }
        if(direction.sqrMagnitude>0)supper.Stop();
        Vector3 old = Here;
        var crossing = hop.Crossing;
        var beat = hop.Step(jump, k != null && k.spaceKey.isPressed, rig.Direction(direction), speed * dt, dt, aim?.Skip);
        if (beat is Letter.PaperHop.Beat.Fold or Letter.PaperHop.Beat.Launch) trail.Cancel();
        stage.HopSound(beat);
        if (!hop.Crossing.HasValue)
        {
            if (crossing is LakeSkip trip) trail.Land(trip.Bank);
            else trail.Step(hop.Direction, hop.Distance, hop.Height);
        }
        if (!hop.Aiming || hop.Direction == Vector3.zero) aim = null;
        else if (aim?.Span != hop.Direction * hop.Range) aim = new HopAim(trail, hop);
        frogs.Step(beat, old, Here, aim, rig.Bearing, dt);
        var delta = Here - old;
        dirty |= delta.sqrMagnitude > 0;
        Frame(delta, use, dt);
        if(supper.Step(trail.Moving,delta))Turn(Page.Supper);
    }

    void Frame(Vector3 travel, bool use, float dt)
    {
        Vector3 p = Here;
        zone = streets.Current(p);
        stage.MovePaper(p, dt, voyage.Riding, voyage.Mode == ExploreRide.Skiff ? voyage.Open : -1, voyage.Rowing,
            frogs: frogs);
        float air = frogs.Air;
        rig.Frame(p, walker.LampPosition, travel, lens, dt, voyage, air, hop.Fold, aim?.Landing);
        walker.Visible(!rig.LookMode.AtEye);
        popups.Tick(p, dt);
        streets.Tick(p, stage.Camera, !rig.LookMode.AtEye);
        OnCompanionFrame(p,dt);
        bool movingNow = travel.sqrMagnitude > 0.00001f;
        if (emoteController != null)
        {
            walker.SetEmote(emoteController.Step(movingNow, voyage.Riding, dt));
        }
        if (naiwaSpots != null)
        {
            var spotSpeech = naiwaSpots.Step(p, dt, emoteController != null ? emoteController.ActiveEmoteId : 0, night);
            naiwaSpeech = spotSpeech.HasSpeech ? spotSpeech.ActiveBanner : null;
        }
        pigeonFlock?.Step(p, dt);
        voyage.Draw(walker, air, travel, night, dt, hop.WaterFoot);
        kites.Walk(p, walker, travel, air, dt,
            kites.Wearing && !voyage.Riding && !rig.LookMode.AtEye && stage.World.RoomAt(p) == null);
        climate.Tick(p, night, use, dt);
        rig.Atmosphere(voyage);
        if (rig.LookMode.AtEye) MouseLook.ClearHighlights();
        else stage.FrameLight(walker, hop.Fold);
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
        if (page == Page.Walking) hop.Interrupt();
        if(next is Page.Map or Page.Campuses or Page.Passage)supper.Stop();
        if (next == Page.Outfit && rig.LookMode.AtEye)
        {
            resumeFirstPerson = true;
            rig.LookMode.Switch(false, true);
            rig.LookMode.Release();
            Frame(Vector3.zero, false, 1);
        }
        else if (next != Page.Walking)
        {
            if (next != Page.Outfit) resumeFirstPerson = false;
            rig.LookMode.Release();
        }
        if (page == Page.Outfit && next == Page.Walking && resumeFirstPerson)
        {
            resumeFirstPerson = false;
            if (diyWorkshop == null || !diyWorkshop.IsOpen)
            {
                rig.LookMode.Switch(true, false);
            }
        }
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
        if (!focused && page == Page.Kite) kites.Pause();
        if (!focused && page == Page.Walking) Turn(Page.Pause);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && page == Page.Kite) kites.Pause();
        if (paused && page == Page.Walking) Turn(Page.Pause);
    }

    void OnApplicationQuit() => Save();

    void OnDisable()
    {
        hop.Interrupt();
        rig?.LookMode.Release();
    }

    void InitNaiwaAndDiy()
    {
        EmbodimentBridge.EnsureInitialized();
        emoteController = new MemeEmoteController();
        emoteWheelGui = new MemeEmoteWheelGui(emoteController, EmoteBadgeRect);

        var atlas = CampusAtlas.Current;
        var campusSites = new List<(string siteId, Vector3 doorPos)>(atlas.site.Length + atlas.places.Length);
        for (int i = 0; i < atlas.site.Length; i++)
            campusSites.Add((atlas.site[i].id, atlas.site[i].Entrance));
        for (int i = 0; i < atlas.places.Length; i++)
            campusSites.Add((atlas.places[i].id, atlas.places[i].Front));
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
                    climate.RefreshLantern();
                }
            },
            onToggleAccessory: acc =>
            {
                if (PlayerProfile.Current.ToggleAccessory(acc.id))
                {
                    walker.Dress();
                    climate.RefreshLantern();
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
            CampusAtlas.Current.site[(int)CampusAtlas.Landmark.FlightGate].Entrance + new Vector3(3.4f, 0f, 2.2f),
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
                photoMode.Enter(stage.Camera, walker.PhotoFocus(historyHall.PlayerWorldPos));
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
        voiceBridge.ReportGameState(BookScene, page.ToString(), overlay, day.theme.ToString());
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
        switch (action)
        {
            case "cycle_sky":
                day.theme = day.theme.Next();
                day.shuffled = false;
                ApplyDay();
                dirty = true;
                stage.PageSound();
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
                    photoMode.Enter(stage.Camera, walker.PhotoFocus(focus));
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
                    Frame(Vector3.zero, false, 1f);
                }
                else if (page == Page.Walking)
                {
                    emoteWheelGui?.Close();
                    ReleaseLookModeForOverlay();
                    if (diyPropPlacer != null) clubStudio.SyncDiyProps(diyPropPlacer.AvailableProps);
                    clubStudio.EnterStudio(Here, stage.Camera);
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
                    Frame(Vector3.zero, false, 1f);
                }
                else if (page == Page.Walking)
                {
                    emoteWheelGui?.Close();
                    ReleaseLookModeForOverlay();
                    historyHall.EnterHall(Here, stage.Camera, "zjsu");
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
                if (page == Page.Walking && !voyage.Busy && !hop.Active) Turn(Page.Campuses);
                return;
            case "follow_cat_or_music":
                sound.Music = !sound.Music;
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
            photoMode.Enter(stage.Camera, walker.PhotoFocus(clubStudio.PlayerWorldPos));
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
            Frame(Vector3.zero, false, 1f);
            return;
        }
        float dt = Mathf.Min(settings.maxStep, Time.unscaledDeltaTime);
        if (dt <= 0f) dt = 0.016f;
        bool overUi = consumedUi || (clubStudioGui != null && clubStudioGui.IsPointerOverActiveUi(mouse));
        clubStudio.StepWalkAndCamera(stage.Camera, keys, mouse, settings.walk, dt, out Vector3 studioDelta, overUi);
        if (!clubStudio.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, false, 1f);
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
            photoMode.Enter(stage.Camera, walker.PhotoFocus(historyHall.PlayerWorldPos));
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
            Frame(Vector3.zero, false, 1f);
            return;
        }
        if (photoMode != null && photoMode.IsActive)
        {
            return;
        }
        float dt = Mathf.Min(settings.maxStep, Time.unscaledDeltaTime);
        if (dt <= 0f) dt = 0.016f;
        bool overUi = consumedUi || (historyHallGui != null && historyHallGui.IsPointerOverActiveUi(mouse));
        historyHall.StepWalkAndCamera(stage.Camera, keys, mouse, settings.walk, dt, out Vector3 hallDelta, overUi);
        if (!historyHall.IsInside)
        {
            walker.SetIndoors(false);
            Frame(Vector3.zero, false, 1f);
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
        diyWorkshop?.Dispose();
        voiceBridge?.Dispose();
        historyHall?.Dispose();
        clubStudio?.Dispose();
        pigeonFlock?.Dispose();
        photoMode?.Dispose();
        naiwaSpots?.Dispose();
        diyPropPlacer?.Dispose();
        supper?.Dispose();
        pocket?.Dispose();
        if (stage != null) Time.timeScale = timeScale;
        if (voyage != null) OnCompanionExit();
        frogs?.Dispose();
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
