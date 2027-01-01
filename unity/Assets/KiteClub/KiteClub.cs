using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static UnityEngine.Mathf;
using static ExploreJournal;
using static Paper;

internal sealed partial class KiteClub : IDisposable
{
    internal static readonly Rect Tag = new(1060, 215, 196, 43);
    static readonly Rect Close = new(1118, 18, 135, 45), Rest = new(979, 18, 123, 45);
    static Rect Tab(int i) => new(283 + i * 210, 15, 202, 52);

    readonly ExploreJournal ui;
    readonly Camera view;
    readonly Transform owner;
    readonly Action page, fold, post;
    readonly bool reduced;
    readonly KiteWords w = KiteWords.Read();
    readonly KiteCraft craft = new();
    readonly LoopMail mail = new();
    readonly InkFold book = new();
    readonly Texture2D card = Resources.Load<Texture2D>("Stationery/CardStock");
    readonly Texture2D tape = Resources.Load<Texture2D>("Stationery/TapeStrip");
    readonly Texture2D stamp = KiteSail.Badge();
    PopupStock stock;
    Mouse downDevice;
    bool unmerged;
    Vector2 downPoint;
    Camera eye;
    Transform stage, table;
    KiteSail print;
    KiteTether tether;
    PaperSwifts swifts;
    float whisper;
    int lyric;
    internal bool Wearing => craft.Print.carried;
    internal bool ShowingFlight => Wearing && (whisper > 0 || swifts?.Path.TimeLeft > 0);
    int version = -1, tab;
    bool opened, paused, wasEnabled, outdoors;
    float clock, notice;
    string message;

    internal KiteClub(Transform owner, Camera view, ExploreJournal ui, Action page, Action fold, Action post, bool reduced)
    {
        this.owner = owner;
        this.view = view;
        this.ui = ui;
        this.page = page;
        this.fold = fold;
        this.post = post;
        this.reduced = reduced;
    }

    static bool Shortcut(Keyboard k) => k != null && (k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame)
        && !k.altKey.isPressed && !k.ctrlKey.isPressed && !k.shiftKey.isPressed;

    internal bool Request(Keyboard k, Mouse m) => Shortcut(k) ||
        m != null && m.leftButton.wasPressedThisFrame && ui.Over(Tag);

    void UpdateSail()
    {
        if (version == craft.Version) return;
        print ??= new KiteSail();
        print.Print(craft.Print);
        version = craft.Version;
    }

    internal void Open()
    {
        if (opened) return;
        UpdateSail();
        if (stock == null)
        {
            stock = new PopupStock();
            eye = stock.Camera();
            stage = Group(stock.root, -640, 360, 0, "Kite club");
            BuildSky();
            BuildDesk();
            BuildBoard();
            BuildWorkshop();
        }
        // Keep a press at the start of a frame separate from the first held motion.
        unmerged = InputSystem.settings.disableRedundantEventsMerging;
        InputSystem.settings.disableRedundantEventsMerging = true;
        InputSystem.onEvent += CapturePress;
        stock.root.gameObject.SetActive(true);
        wasEnabled = view.enabled;
        view.enabled = false;
        opened = true;
        paused = false;
        Resize();
        Select(tab);
    }

    void Resize()
    {
        float scale = PaperViewport.Scale;
        var offset = (new Vector2(Screen.width, Screen.height) * .5f - PaperViewport.Offset) / scale;
        eye.orthographicSize = Screen.height / (2 * scale);
        eye.transform.localPosition = V(offset.x - 640, 360 - offset.y, -1900);
    }

    void Select(int next)
    {
        if (changed && tab == 2 && next != tab) Save(craft.Print.carried);
        tab = next;
        notice = 0;
        drawing = false;
        painting = swiping = false;
        queued = -1;
        sky.gameObject.SetActive(tab == 0);
        table.gameObject.SetActive(tab != 0);
        board.gameObject.SetActive(tab == 1);
        shop.gameObject.SetActive(tab == 2);
        if (tab == 0) PoseSky();
        if (tab == 1) PoseBoard();
        if (tab == 2) PoseWorkshop();
    }

    internal void CloseBook()
    {
        if (!opened) return;
        InputSystem.onEvent -= CapturePress;
        InputSystem.settings.disableRedundantEventsMerging = unmerged;
        downDevice = null;
        if (changed) Save(craft.Print.carried);
        if (stock.root) stock.root.gameObject.SetActive(false);
        if (view) view.enabled = wasEnabled;
        opened = false;
    }

    internal void Pause()
    {
        if (!opened) return;
        paused = true;
        drawing = painting = swiping = false;
    }

    internal void Walk(Vector3 foot, ExploreWalker walker, Vector3 delta, float height, float dt, bool free)
    {
        outdoors = free && Wearing;
        if (opened || !outdoors)
        {
            tether?.Hide();
            swifts?.Hide();
            whisper = 0;
            return;
        }
        UpdateSail();
        if (tether == null)
        {
            tether = new KiteTether(owner, print);
            swifts = new PaperSwifts(owner, Resources.Load<Material>("Stocks/Card"));
            whisper = 6;
        }
        tether.Fly(view, walker.KiteHand, delta, dt, reduced);
        whisper -= dt;
        var beat = swifts.Step(foot, height, craft.Print.color, dt, reduced);
        if (beat == WindWalk.Beat.None) return;
        lyric = beat == WindWalk.Beat.Circle ? 1 : 2;
        whisper = beat == WindWalk.Beat.Circle ? 4.8f : 4.4f;
        if (beat == WindWalk.Beat.Circle) post();
        else fold();
    }

    internal void Photo(ExploreWalker walker)
    {
        if (!outdoors || !Wearing || tether == null) return;
        tether.Fly(view, walker.KiteHand, Vector3.zero, Min(Time.unscaledDeltaTime, .06f), reduced);
        tether.FramePhoto(view);
    }

    static bool Press(Keyboard k, Key key) => k != null && k[key].wasPressedThisFrame;
    static bool Held(Keyboard k, Key key) => k != null && k[key].isPressed;
    static int Arrow(Keyboard k)
    {
        if (Press(k, Key.LeftArrow) || Press(k, Key.A)) return 0;
        if (Press(k, Key.UpArrow) || Press(k, Key.W)) return 1;
        if (Press(k, Key.RightArrow) || Press(k, Key.D)) return 2;
        if (Press(k, Key.DownArrow) || Press(k, Key.S)) return 3;
        return -1;
    }

    static readonly Rect Continue = new(416, 370, 212, 54), Leave = new(652, 370, 212, 54);

    // A press, motion and release may all arrive before one Update.
    void CapturePress(InputEventPtr input, InputDevice device)
    {
        if (device is not Mouse m || m == downDevice || m.leftButton.isPressed ||
            !(input.IsA<StateEvent>() || input.IsA<DeltaStateEvent>()) ||
            !m.leftButton.ReadValueFromEvent(input, out var value) || value < .5f) return;
        downDevice = m;
        downPoint = m.position.ReadValueFromEvent(input, out var point) ? point : m.position.ReadValue();
    }

    internal bool Input(Keyboard k, Mouse mouse)
    {
        Resize();
        bool captured = mouse != null && mouse == downDevice;
        bool down = captured || mouse != null && mouse.leftButton.wasPressedThisFrame;
        if (captured) ui.AnchorPress(downPoint);
        downDevice = null;
        bool escape = Press(k, Key.Escape);
        if (paused)
        {
            if (ui.Hit(Leave) || Shortcut(k)) return true;
            if (escape || Press(k, Key.Enter) || ui.Hit(Continue)) paused = false;
            return false;
        }
        if (escape || ui.Hit(Close) || Shortcut(k)) return true;
        if (ui.Hit(Rest) || Press(k, Key.P)) { Pause(); return false; }
        for (int i = 0; i < 3; i++)
        {
            if (!ui.Hit(Tab(i)) && !Press(k, (Key)((int)Key.Digit1 + i)) &&
                !(Press(k, Key.Tab) && i == (tab + 1) % 3)) continue;
            page();
            Select(i);
            return false;
        }
        // Unscaled time keeps the paper moving while the campus is paused.
        float dt = Min(Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime, .06f);
        if (dt <= 0) return false;
        clock += dt;
        notice -= dt;
        switch (tab)
        {
            case 0: Fly(k, down, dt); break;
            case 1: Fold(k, down, dt); break;
            case 2: return Cut(k, down);
        }
        return false;
    }

    void Tell(string text, float seconds = 1.65f)
    {
        message = text;
        notice = seconds;
    }

    void Tile(Rect r, string text, bool on = false, int size = 18)
    {
        bool hot = ui.Over(r);
        ui.Box(new Rect(r.x + 2, r.y + 4, r.width, r.height), Shadow, card);
        ui.Box(r, on || hot ? Navy : PaperWhite, card);
        if (on) ui.Box(new Rect(r.x, r.y + 5, 5, r.height - 10), ExploreJournal.Gold);
        ui.Text(text, r, size, hot || on ? PaperWhite : Navy);
    }

    internal void Badge()
    {
        ui.Tool(Tag, stamp, w.title, "0");
        if (whisper <= 0 || !Wearing || ui.Scenic) return;
        var text = lyric == 2 ? w.Memory(owner.gameObject.scene.name) : w.walk[lyric];
        float width = text.Length * 16 + 39;
        var ticket = new Rect(Tag.xMax - width, Tag.yMax + 7, width, 42);
        ui.Box(ticket, Navy, card);
        ui.Text(text, ticket, 16, PaperWhite);
    }

    internal void Draw()
    {
        ui.Box(new Rect(-1200, -200, 3800, 283), Alpha(Navy, .14f));
        ui.Box(new Rect(-1200, -200, 3800, 279), PaperWhite, card);
        ui.Box(new Rect(24, 14, 53, 51), Color.white, stamp);
        ui.Text(w.title, new Rect(88, 12, 118, 54), 28, Navy, TextAnchor.MiddleLeft);
        for (int i = 0; i < 3; i++)
            Tile(Tab(i), (TouchDeck.Enabled ? "" : (i+1) + "   ") + w.tabs[i], tab == i, 20);
        Tile(Rest, w.hold);
        Tile(Close, w.close + (TouchDeck.Enabled ? "" : "  Esc"));
        switch (tab)
        {
            case 0: DrawSky(); break;
            case 1: DrawBoard(); break;
            case 2: DrawShop(); break;
        }
        if (!paused) return;
        ui.Dim();
        ui.Tab(new Rect(368, 255, 544, 212), PaperWhite);
        ui.Box(new Rect(564, 238, 152, 30), Color.white, tape);
        ui.Text(w.paused, new Rect(370, 276, 540, 74), 25, Navy);
        Tile(Continue, w.resume, true);
        Tile(Leave, w.back);
    }

    public void Dispose()
    {
        CloseBook();
        stock?.Dispose();
        UnityEngine.Object.Destroy(stamp);
        swifts?.Dispose();
        print?.Dispose();
    }
}
