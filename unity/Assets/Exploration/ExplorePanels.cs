using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;

// A continuation of the existing title card plus the lighter walk overlays.
internal sealed partial class ExploreMode
{
    static int PauseCount=>Application.isMobilePlatform?3:4;
    static Rect PauseChoice(int index) => new(488, 231 + 57 * index, 304, 43);
    static readonly Rect Music = new(448, 467, 184, 38);
    static readonly Rect VoiceSettings = new(648, 467, 184, 38);
    bool HasEntry => archive.Last != null;
    string Notice => messageUntil > Time.unscaledTime ? message : null;

    void MapInput(Keyboard k)
    {
        int id = map.Clicked(ui);
        selection = map.Selected;
        if (ui.Hit(ExploreMap.Close) || k != null &&
            (k.tabKey.wasPressedThisFrame || k.mKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
        {
            Turn(Page.Walking);
            return;
        }
        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) selection = map.Cycle(selection, -1);
            if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) selection = map.Cycle(selection, 1);
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) id = selection;
        }
        if (id < 0) return;
        if (hop.Leaping) { Tell(words.landFirst); return; }
        if (voyage.Riding)
        {
            if (!voyage.Aim(trail.Bookmark(id))) { Tell(pass.meet); return; }
            revisiting=true;
            Turn(Page.Walking);
            return;
        }
        if (!trail.Visit(id)) { Tell(pass.disconnected); return; }
        revisiting = true;
        messageUntil = 0;
        Turn(Page.Walking);
    }

    void PauseInput(Keyboard k)
    {
        if (voiceBridgeGui != null && voiceBridgeGui.IsOpen) return;
        MouseLook.PauseInput(ui, k);
        int choice = -1;
        if (ui.Hit(VoiceSettings) && voiceBridgeGui != null)
        {
            voiceBridgeGui.Open();
            stage.PageSound();
            return;
        }
        if (ui.Hit(Music) || k != null && k.bKey.wasPressedThisFrame)
        {
            sound.Music = !sound.Music;
            dirty = true;
            stage.PageSound();
        }
        for (int i = 0; i < PauseCount; ++i)
            if (ui.Hit(PauseChoice(i))) choice = i;
        if (k != null)
        {
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) pauseChoice = (pauseChoice + PauseCount - 1) % PauseCount;
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) pauseChoice = (pauseChoice + 1) % PauseCount;
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) choice = pauseChoice;
            if (k.escapeKey.wasPressedThisFrame) choice = 0;
        }
        if (choice == 0) Turn(Page.Walking);
        if (choice == 1){draft=day;Unfold(Page.Adjust);stage.PageSound();}
        if (choice == 2 || choice == 3) Leave(choice == 3);
    }

    void OnGUI()
    {
        if (page == Page.Leaving || page == Page.Title || !Paper.font) return;
        if (voiceBridgeGui != null && voiceBridgeGui.IsOpen)
        {
            GUI.depth = -20;
            voiceBridgeGui.DrawModalOnGui();
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        GUI.depth = -10;
        ui.Begin();
        try
        {
            switch (page)
            {
                case Page.Prepare: case Page.Adjust: DrawSlip(); break;
                case Page.Supper: supper.Draw(ui); break;
                case Page.Outfit: wardrobe.Draw(ui); break;
                case Page.Walking: Hud(); DrawOverlayPanels(); break;
                case Page.Kite: kites.Draw(); break;
                case Page.Passage: desk.DrawPass(); break;

                case Page.Map:
                    map.Paint(ui, selection, climate, Notice == pass.disconnected || Notice == pass.meet ||
                        Notice == words.landFirst ? Notice : null);
                    break;
                case Page.Pause: Pause(); break;
                case Page.Campuses: CampusDoor.Paint(ui,Notice==words.saveIssue ? Notice : null); break;
            }
        }
        finally { ui.End(); }
    }

    void Pause()
    {
        ui.Dim();
        int extra = MouseLook.Available ? 80 : 0;
        ui.Tab(new Rect(424, 145, 432, 425 + extra), PaperWhite);
        ui.Box(new Rect(424, 580 + extra, 432, 40), Alpha(Navy, .84f));
        ui.Text(MouseLook.Available ? MenuText.Text.cameraKeys : words.cameraHelp,
            new Rect(425, 580 + extra, 430, 40), 16, PaperWhite);
        ui.Box(new Rect(424, 145, 8, 425 + extra), Seal);
        ui.Text(words.pause, new Rect(448, 159, 384, 54), 28, Navy);
        ui.Button(words.returning, PauseChoice(0), pauseChoice == 0);
        ui.Button(StoryText.Get("ExplorePanels.001"), PauseChoice(1), pauseChoice == 1);
        ui.Button(words.saving, PauseChoice(2), pauseChoice == 2);
        if(PauseCount>3) ui.Button(words.leave, PauseChoice(3), pauseChoice == 3);
        ui.Button(sound.Music ? words.musicOn : words.musicOff, Music, false, 16);
        if (voiceBridgeGui != null)
            ui.Button(voiceBridgeGui.PauseButtonLabel, VoiceSettings, voiceBridge != null && voiceBridge.Settings.enabled, 16);
        bool problem = Notice == words.saveIssue;
        MouseLook.DrawSettings(ui);
        ui.Text(problem ? words.saveIssue : words.pausedHelp, new Rect(444, 514 + extra, 392, 40), 16, problem ? Seal : Rust);
    }

    float hudUntil;
    bool HopFocus => !TouchDeck.Enabled && !voyage.Riding && frogs.Focused && Time.unscaledTime >= hudUntil
        && emoteWheelGui?.IsOpen != true && diyWorkshop?.IsOpen != true;

    void Hud()
    {
        if (photoMode != null && photoMode.IsActive)
        {
            if (clubStudio != null && clubStudio.IsInside)
            {
                clubStudioGui?.DrawChatBubblesOverlay(stage.Camera);
            }
            photoModeGui?.DrawOnGui();
            return;
        }
        if (clubStudio != null && clubStudio.IsInside)
        {
            clubStudioGui?.DrawOnGui(stage.Camera);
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
        int season = day.season;
        string location = streets.Caption(Here, zone, words);
        Color paper = Alpha(PaperWhite, .92f);
        float width = 100 + location.Length * 20;
        ui.Tab(new Rect(24, 22, width, 44), paper);
        ui.Box(new Rect(24, 22, 44, 44), Paper.Dye(Paper.Season[season]));
        ui.Text(words.seasons[season], new Rect(24, 22, 44, 44), 20, Ink);
        ui.Text(location, new Rect(68, 22, width - 44, 44), 19, Navy);
        ui.Box(new Rect(24,68,126,27),Alpha(PaperWhite,.8f));
        ui.Text(weatherTag,new Rect(24,68,126,27),15,Teal);
        if (!HopFocus)
        {
            ui.Tab(Pocket, ui.OnPocket ? Wheat : paper);
            ui.Text(words.pieces + "  " + climate.FindCount, new Rect(1064, 22, 94, 44), 18, Navy);
            ui.Box(new Rect(1158, 33, 1, 22), Fawn);
            ui.Text(words.lamp + "  " + climate.LampCount, new Rect(1162, 22, 90, 44), 18, Rust);
            pocket.Draw(ui,Here,rig.Bearing,trail.Moving && !voyage.Riding ? trail.Destination : null);
            supper.Badge(ui);
            Wardrobe.Badge(ui);
            CampusDoor.PaintTab(ui);
            rig.LookMode.Badge(ui, voyage.Riding);
            desk.DrawMode(entered);
            if (!voyage.Riding && emoteWheelGui?.IsOpen != true && diyWorkshop?.IsOpen != true) kites.Badge();
        }
        if (trail.Moving) Target();
        if (!voyage.Riding) frogs.Draw(ui);
        if (voyage.Calling && Notice == null) return;
        var hint = Notice;
        if ((hop.Aiming || hop.ToPad) && hint != pass.wait && hint != words.landFirst && hint != words.saveIssue)
            hint = frogs.Hint;
        if (voyage.Riding) hint ??= voyage.Hint;
        else if (!ui.Scenic && (!kites.ShowingFlight || hop.Active || frogs.Lily)) hint ??= frogs.Hint;
        if (hint == null && (hop.Fold > 0 || frogs.Reading)) return;
        if (hint == null && climate.Nearby >= 0) hint = words.pick + words.finds[climate.Nearby];
        if (hint == null && !string.IsNullOrEmpty(naiwaSpeech)) hint = naiwaSpeech;
        if (hint == null && emoteController != null && !string.IsNullOrEmpty(emoteController.ActiveToast)) hint = emoteController.ActiveToast;
        if (hint == null && !string.IsNullOrEmpty(companionSpeech)) hint = companionSpeech;
        if (hint == null)
        {
            if (climate.CanLight) hint = words.light;
            else if (trail.Moving && revisiting) hint = words.auto;
            else if (trail.Moving && Time.unscaledTime - entered < 9) hint = words.toward;
        }
        bool prompt = hint != null;

        var keys = TouchDeck.Keys;
        string gait = keys != null && keys.ctrlKey.isPressed ? words.stroll :
                      keys != null && keys.shiftKey.isPressed ? words.run : null;
        hint ??= gait;
        if(string.IsNullOrEmpty(hint))return;
        float lineWidth=Clamp(hint.Length*17+48,192,876);
        Rect plate=new(640-lineWidth*.5f,654,lineWidth,42);
        ui.Box(plate,Alpha(Navy,prompt?.91f:.7f));
        if (prompt) ui.Box(new Rect(plate.x, plate.y, 4, plate.height), Gold);
        ui.Text(hint, plate, prompt ? 18 : 16, PaperWhite);
    }

    void DrawOverlayPanels()
    {
        if (page != Page.Walking) return;
        if (photoMode != null && photoMode.IsActive) return;
        if (clubStudio != null && clubStudio.IsInside) return;
        if (historyHall != null && historyHall.IsInside) return;
        bool showBadges = !ui.Scenic && !HopFocus && (diyWorkshop == null || !diyWorkshop.IsOpen);
        emoteWheelGui?.DrawInScaledSpace(drawHudBadge: showBadges);
        if (diyWorkshop != null)
        {
            if (showBadges && (emoteWheelGui == null || !emoteWheelGui.IsOpen))
            {
                diyWorkshop.DrawHudBadge(DiyBadgeRect);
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

    void Target()
    {
        var p = stage.Camera.WorldToScreenPoint(trail.Destination + Vector3.up * .08f);
        if (p.z <= 0) return;
        var centre = ui.Local(p);
        float u = Repeat((Time.unscaledTime - pulse) / settings.cursorPulse, 1);
        float radius = 13 + 10 * u;
        var shade = Alpha(PaperWhite, 1 - u);
        for (int i = 0; i < 24; i++)
        {
            float a = i * PI / 12, b = (i + 1) * PI / 12;
            ui.Stroke(centre + new Vector2(Cos(a), .65f * Sin(a)) * radius,
                      centre + new Vector2(Cos(b), .65f * Sin(b)) * radius, 2.5f, shade);
        }
        ui.Dot(centre, 6, Seal);
        ui.Dot(centre, 4, Gold);
    }
}
