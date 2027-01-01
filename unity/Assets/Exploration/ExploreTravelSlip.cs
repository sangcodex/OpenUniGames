using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;

internal sealed partial class ExploreMode
{
    TravelDesk desk;

    void ChooseRide(int id)
    {
        if (hop.Active || voyage.Busy) { Tell(pass.wait); return; }
        supper.Stop();
        messageUntil = 0;
        if (voyage.Choose((ExploreRide)id, rig.Bearing))
        {
            dirty = true;
            revisiting = false;
            frogs.Stow();
            stage.PageSound();
        }
    }

    bool RequestPass(Keyboard keys)
    {
        if (!desk.Request(keys, out var request)) return false;
        if (voyage.Busy || hop.Active) { Tell(pass.wait); return true; }
        if (request == TravelDesk.List) Turn(Page.Passage);
        else ChooseRide(request);
        return true;
    }

    void PassInput(Keyboard keys)
    {
        int request = desk.Input(keys);
        if (request == TravelDesk.None) return;
        if (request == TravelDesk.List) { Turn(Page.Passage); return; }
        Turn(Page.Walking);
        if (request >= 0) ChooseRide(request);
    }
}

internal sealed class TravelDesk
{
    internal const int None = -1, List = -2, Close = -4;
    readonly ExploreJournal ui;
    readonly ExplorePass pass;
    readonly ExploreVoyage voyage;
    readonly Texture2D flyleaf = Resources.Load<Texture2D>("Stationery/Flyleaf");
    readonly Texture2D tape = Resources.Load<Texture2D>("Stationery/TapeStrip");
    internal TravelDesk(ExploreJournal ui, ExplorePass pass, ExploreVoyage voyage)
    {
        this.ui = ui;
        this.pass = pass;
        this.voyage = voyage;
    }

    static readonly Rect RideMark = new(743, 22, 145, 44), ClosePass = new(848, 561, 96, 44);
    static Rect RideRow(int id) => new(338, 165 + 62 * id, 604, 48);
    int passFocus;

    static int DirectRide(Keyboard keys)
    {
        if (keys == null) return -1;
        if (keys.jKey.wasPressedThisFrame) return (int)ExploreRide.Sword;
        if (keys.pKey.wasPressedThisFrame) return (int)ExploreRide.Canopy;
        if (keys.rKey.wasPressedThisFrame) return (int)ExploreRide.Walk;
        for (int i = 0; i <= (int)ExploreRide.Skiff; i++)
            if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) return i;
        return -1;
    }

    internal bool Request(Keyboard keys, out int key)
    {
        bool click = TouchDeck.Pointer != null && TouchDeck.Pointer.leftButton.wasPressedThisFrame;
        if (keys != null && keys.tKey.wasPressedThisFrame || click && ui.Over(RideMark))
        {
            passFocus = (int)voyage.Mode;
            key = List;
        }
        else key = DirectRide(keys);
        return key != None;
    }

    internal int Input(Keyboard keys)
    {
        if (keys != null && keys.escapeKey.wasPressedThisFrame) return Close;
        bool ticket = keys != null && keys.tKey.wasPressedThisFrame;
        if (ticket || ui.Hit(ClosePass)) return Close;
        int id = DirectRide(keys);
        if (keys != null)
        {
            if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) passFocus = (passFocus + pass.places.Length - 1) % pass.places.Length;
            if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) passFocus = (passFocus + 1) % pass.places.Length;
            if (keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame) id = passFocus;
        }
        for (int i = 0; i <= (int)ExploreRide.Skiff; ++i) if (ui.Hit(RideRow(i))) id = i;
        return id;
    }

    internal void DrawPass()
    {
        ui.Dim();
        ui.Box(new Rect(273, 48, 734, 629), Color.white, flyleaf);
        ui.Box(new Rect(359, 64, 123, 28), Color.white, tape);
        ui.Text(pass.heading, new Rect(340, 101, 225, 52), 30, Navy, TextAnchor.MiddleLeft);
        ui.Text(pass.quick, new Rect(583, 101, 357, 52), 18, Teal, TextAnchor.MiddleRight);
        for (int i = 0; i <= (int)ExploreRide.Skiff; ++i)
        {
            Rect rect = RideRow(i);
            bool hover = ui.Over(rect), focus = i == passFocus;
            bool pressed = ui.Held && hover && rect.Contains(ui.Press);
            if (pressed) rect.y += 2;
            bool hot = pressed || focus;
            Color ground = pressed ? Seal : focus ? Navy : hover ? Wheat : Alpha(Wheat, .37f);
            Color ink = hot ? PaperWhite : Navy;
            ui.Box(rect, ground);
            ui.Box(new Rect(rect.x, rect.y, 5, rect.height), hot ? Gold : Fawn);
            ui.Text((i + 1).ToString(), new Rect(rect.x + 4, rect.y, 42, rect.height), 16, hot ? Gold : Rust);
            ui.Text(pass.places[i], new Rect(rect.x + 50, rect.y, 104, rect.height), 20, ink, TextAnchor.MiddleLeft);
            string text = pass.prompts[i];
            ui.Text(text, new Rect(rect.x + 174, rect.y, 347, rect.height), 16, ink, TextAnchor.MiddleLeft);
            string mark = i == (int)voyage.Mode ? pass.current : "";
            ui.Text(mark, new Rect(rect.xMax - 75, rect.y, 56, rect.height), 16, hot ? Gold : Seal);
        }
        ui.Button(pass.back, ClosePass);
    }

    internal void DrawMode(float entered)
    {
        ui.Travel(RideMark,pass.places[(int)voyage.Mode]);
        if (!voyage.Riding) return;
        if (voyage.Airborne)
        {
            var box = new Rect(895, 70, 152, 30);
            ui.Box(box, Alpha(Navy, .82f));
            ui.Text(string.Format(pass.height, Mathf.RoundToInt(voyage.AboveGround)), box, 15, PaperWhite);
        }
        if (voyage.Calling)
        {
            var label = new Rect(564, 154, 152, 64);
            ui.Tab(label, PaperWhite);
            ui.Box(new Rect(label.x, label.y, 7, label.height), Seal);
            ui.Box(new Rect(label.xMax - 7, label.y, 7, label.height), Gold);
            ui.Text(pass.call, label, 34, Navy);
        }

    }
}
