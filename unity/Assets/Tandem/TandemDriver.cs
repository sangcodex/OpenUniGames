using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

[Serializable]
internal sealed class TandemKeys
{
    public int x, z, epoch, skin, outfit, turn, emote;
    public bool tool, hold, help, jump, meet, skip, toggle, enter;

    public void Latch(TandemKeys prior)
    {
        if (prior == null || prior.epoch != epoch) return;
        jump |= prior.jump; meet |= prior.meet; skip |= prior.skip; toggle |= prior.toggle; enter |= prior.enter;
        if (emote == 0) emote = prior.emote;
    }
    public void ReleaseEdges() => jump = meet = skip = toggle = enter = false;
    public void Read(Gamepad pad, float threshold)
    {
        int Axis(float value) => Abs(value) < threshold ? 0 : value > 0 ? 1 : -1;
        Vector2 motion = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
        x = Axis(motion.x); z = Axis(motion.y);
        turn = Axis(pad.rightStick.x.ReadValue());
        tool = pad.rightTrigger.isPressed;
        help = pad.buttonEast.isPressed;
        hold = pad.buttonWest.isPressed;
        enter = pad.buttonWest.wasPressedThisFrame;
        jump = pad.buttonSouth.wasPressedThisFrame;
        meet = pad.buttonNorth.wasPressedThisFrame;
        skip = pad.selectButton.wasPressedThisFrame;
        toggle = pad.startButton.wasPressedThisFrame;
    }
    public void ReadDesk(Keyboard k, bool fire)
    {
        x = ((fire ? k.dKey : k.rightArrowKey).isPressed ? 1 : 0) - ((fire ? k.aKey : k.leftArrowKey).isPressed ? 1 : 0);
        z = ((fire ? k.wKey : k.upArrowKey).isPressed ? 1 : 0) - ((fire ? k.sKey : k.downArrowKey).isPressed ? 1 : 0);
        turn = ((fire ? k.tKey : k.rightBracketKey).isPressed ? 1 : 0) - ((fire ? k.rKey : k.leftBracketKey).isPressed ? 1 : 0);
        tool = (fire ? k.qKey : k.slashKey).isPressed;
        help = (fire ? k.gKey : k.rightShiftKey).isPressed;
        var action = fire ? k.eKey : k.enterKey;
        hold = action.isPressed;
        enter = action.wasPressedThisFrame;
        jump = (fire ? k.spaceKey : k.rightCtrlKey).wasPressedThisFrame;
        meet = (fire ? k.fKey : k.periodKey).wasPressedThisFrame;
        skip |= k.tabKey.wasPressedThisFrame;
        toggle |= k.escapeKey.wasPressedThisFrame;
        if (fire && (k.leftAltKey.isPressed || k.rightAltKey.isPressed))
        {
            for (int i = 1; i <= 6; i++) if (k[(Key)((int)Key.Digit1 + i - 1)].wasPressedThisFrame) emote = i;
        }
        else if (!fire && k.rightAltKey.isPressed)
        {
            for (int i = 1; i <= 6; i++) if (k[(Key)((int)Key.Numpad1 + i - 1)].wasPressedThisFrame) emote = i;
        }
    }
    public void Read(Keyboard k)
    {
        if (k == null) return;
        x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        z = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        turn = (k.tKey.isPressed ? 1 : 0) - (k.rKey.isPressed ? 1 : 0);
        tool = k.qKey.isPressed;
        help = k.gKey.isPressed;
        hold = k.eKey.isPressed || k.enterKey.isPressed;
        enter = k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
        jump = k.spaceKey.wasPressedThisFrame;
        meet = k.fKey.wasPressedThisFrame;
        skip = k.tabKey.wasPressedThisFrame;
        toggle = k.escapeKey.wasPressedThisFrame;
        if (k.leftAltKey.isPressed || k.rightAltKey.isPressed)
        {
            for (int i = 1; i <= 6; i++) if (k[(Key)((int)Key.Digit1 + i - 1)].wasPressedThisFrame) emote = i;
        }
        else if (k.xKey.wasPressedThisFrame)
        {
            emote = 1;
        }
    }
}

/// <summary>One direct Postbox; the first validated ink packet opens the two-person story.</summary>
public sealed partial class TandemDriver : MonoBehaviour
{
    internal AfterClass Story { get; private set; }
    internal CampusJourney Journey { get; private set; }
    internal int View { get; private set; }
    internal bool Adventure => Story != null;
    string Invite => Adventure ? "X1/" : "T3/";
    const string InputTag = "Hand/3 ";
    const string PageTag = "Folio/3 ";
    Letter letter;
    string slot;
    Postbox link;
    TandemGame game;
    TandemKeys remote, queued;
    TandemScene page;
    float sent, received, deadline;
    bool leaving, resume, firstFrame = true;
    string warning = "";
    int changed;
    Gamepad pad;
    float missingPad;
    InputSettings.BackgroundBehavior previousBackground;
    internal bool Pad => pad != null;
    internal bool NoPad => Time.realtimeSinceStartup < missingPad;
    internal TandemBook Book { get; private set; }
    internal TandemRecord Record { get; private set; }
    internal int Look { get; private set; }
    internal int Chapter { get; private set; }
    internal bool Local { get; private set; }
    internal int SecondLook { get; private set; }
    internal bool Hosting => Local || link?.Hosting == true;
    internal bool Connected => link != null;
    internal bool Active => Local || link?.Ready == true && (Hosting ? remote != null : page != null);
    internal bool Frozen => !Local && Active && Time.realtimeSinceStartup - received > Book.freeze;
    internal bool Returning => resume;
    internal bool SaveFault => Journey?.Failed == true || game?.SaveFault == true;
    internal bool OwnReady => Hosting ? State.fireReady : State.waterReady;
    internal TandemScene State => Journey?.Scene ?? game?.Scene ?? page;
    internal string Invitation => link?.Hosting == true ? Invite + link.Invitation : "";
    internal string LocalOffer => link?.Hosting == true ? Invite + IPAddress.Loopback + link.Invitation.Substring(link.Invitation.IndexOf(':')) : "";
    internal string Warning => warning;
    internal string Address = "";
    internal bool MarkReady, SwitchPause, Skip;

    internal void Open(Letter source, string key, bool campus)
    {
        letter = source;
        slot = key;
        if (campus) Story = AfterClass.Read();
        Book = TandemBook.Read();
        Record = TandemRecord.Load(slot);
        Chapter = Record.chapter;
        Look = PaperCast.Skin(PlayerProfile.Current.model);
        if (Record.recovered) warning = MenuText.Text.repair;
        letter.enabled = false;
    }

    internal void Dress(int step)
    {
        if (Active && (!State.waiting || OwnReady)) return;
        Look = NextLook(Look, step);
    }
    internal void PadToggle()
    {
        if (Pad) { ReleasePad(); return; }
        if (Hosting || !Active) return;
        pad = Gamepad.current;
        if (!Pad) { missingPad = Time.realtimeSinceStartup + Book.speechTime; return; }
        missingPad = 0;
        // Only the guest opts in. The second window keeps the pad while the host uses the keyboard.
        previousBackground = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    }
    void ReleasePad()
    {
        if (!Pad) return;
        InputSystem.settings.backgroundBehavior = previousBackground;
        pad = null;
    }
    internal void Select(int step)
    {
        if (!Connected) Chapter = (Chapter + step + Record.chapter + 1) % (Record.chapter + 1);
    }
    internal void Copy(bool local)
    {
        string value = local ? LocalOffer : Invitation;
        Address = value;
        try
        {
            GUIUtility.systemCopyBuffer = value;
            warning = GUIUtility.systemCopyBuffer == value ? Book.copied : Book.copyFailed;
        }
        catch (UnityException) { warning = Book.copyFailed; }
    }
    internal void Paste()
    {
        try
        {
            string value = GUIUtility.systemCopyBuffer.Trim();
            if (!value.StartsWith(Invite, StringComparison.Ordinal) || value.Length > 64)
                throw new FormatException();
            Address = value;
            warning = "";
        }
        catch (Exception ex) when (ex is FormatException or UnityException) { warning = Book.invalid; }
    }
    internal int NextLook(int current, int change)
    {
        int count = Book.looks.Length;
        int next = (current + change + count) % count;
        if (Adventure && next == PaperCast.Swan) next = (next + change + count) % count;
        return next;
    }
    void Pair(int guest)
    {
        if (Adventure) Journey ??= new CampusJourney(letter.WalkWorld(this), Story, Book, Record, slot, Chapter, Look, guest);
        else game ??= new TandemGame(Book, Record, slot, Chapter, Look, guest);
    }
    void Advance(TandemKeys a, TandemKeys b)
    {
        float dt = Min(Book.frameLimit, Time.deltaTime);
        if (Adventure) Journey.Advance(a, b, dt);
        else game.Advance(a, b, dt);
    }
    internal void SitTogether()
    {
        if (Connected || Active || TouchDeck.Enabled) return;
        SecondLook = Adventure ? 5 : Look == 1 ? 0 : 1;
        Local = true;
        Pair(SecondLook);
        warning = "";
    }

    internal void Seat(bool host)
    {
        if (link != null) return;
        try
        {
            if (!host)
            {
                if (Address.Length == 0) Paste();
                if (!Address.StartsWith(Invite, StringComparison.Ordinal)) throw new FormatException();
            }
            link = host ? new Postbox() : new Postbox(Address.Substring(Invite.Length));
            warning = "";
            sent = 0;
            received = Time.realtimeSinceStartup;
            deadline = 0;
        }
        catch (Exception ex) when (LinkFault(ex)) { warning = Book.invalid; }
    }
    void Lost()
    {
        ReleasePad();
        bool host = Hosting;
        resume = host && (game != null || Journey != null);
        link?.Dispose();
        link = null;
        remote = queued = null;
        page = null;
        Address = "";
        if (host)
        {
            game?.Reinvite();
            Journey?.Reinvite();
            Seat(true);
            if (Connected) warning = resume ? Book.lost : Book.invalid;
        }
        else warning = Book.invalid;
    }
    internal void Back()
    {
        if (leaving) return;
        if (Connected && !Active && !resume)
        {
            link.Dispose();
            link = null;
            warning = "";
            Address = "";
            return;
        }
        leaving = true;
        link?.Dispose();
        link = null;
        SceneManager.LoadScene(0);
    }

    static bool LinkFault(Exception ex) => ex is SocketException or NetworkInformationException or
        ArgumentException or TimeoutException or FormatException or IOException or ObjectDisposedException;

    void Receive(string line)
    {
        if (Hosting)
        {
            if (!line.StartsWith(InputTag, StringComparison.Ordinal)) throw new FormatException();
            var k = JsonUtility.FromJson<TandemKeys>(line.Substring(InputTag.Length));
            if (k == null || k.outfit is < 0 or > 7 || k.skin < 0 || k.skin >= Book.looks.Length ||
                Adventure && k.skin == PaperCast.Swan || k.emote is < 0 or > 6 ||
                k.turn is < -1 or > 1 || k.x is < -1 or > 1 || k.z is < -1 or > 1)
                throw new FormatException();
            Pair(k.skin);
            k.Latch(remote);
            remote = k;
        }
        else
        {
            if (!line.StartsWith(PageTag, StringComparison.Ordinal)) throw new FormatException();
            var s = JsonUtility.FromJson<TandemScene>(line.Substring(PageTag.Length));
            Validate(s);
            if (page == null || !page.waiting && s.waiting) Look = s.waterSkin;
            page = s;
        }
        received = Time.realtimeSinceStartup;
        resume = false;
    }
    bool OnStage(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.z) && p.y == 0 &&
        Abs(p.x) <= Book.bounds.x && p.z >= Book.back && p.z <= Book.bounds.y;
    void Validate(TandemScene s)
    {
        if (Adventure)
        {
            if (s == null || s.chapter is < 0 or > 3 || s.beat is < 0 or > 1 ||
                !PaperCast.IsReader(s.fireSkin) || !PaperCast.IsReader(s.waterSkin) ||
                s.fireEmote is < 0 or > 6 || s.waterEmote is < 0 or > 6 ||
                s.gates is < 0 or > 2 || !float.IsFinite(s.drift) || Abs(s.drift) > 3 ||
                s.fireVote is < 0 or > 2 || s.waterVote is < 0 or > 2 || s.ending is < 0 or > 2 ||
                s.progress is < 0 or > 1 || !float.IsFinite(s.time + s.beatTime + s.yawA + s.yawB + s.fireAir + s.waterAir + s.progress + s.exit + s.primed +
                s.fire.sqrMagnitude + s.water.sqrMagnitude + s.fireGoal.sqrMagnitude + s.waterGoal.sqrMagnitude) ||
                !ExploreGround.Contains(s.fire) || !ExploreGround.Contains(s.water) || !ExploreGround.Contains(s.fireGoal) || !ExploreGround.Contains(s.waterGoal))
                throw new FormatException("Invalid campus pair state");
            return;
        }
        if (s == null || s.chapter < 0 || s.chapter >= Book.chapters.Length || s.beat < 0 ||
            (s.beat >= Book.chapters[s.chapter].beats.Length && !(s.chapter == 2 && s.clear && s.beat == 3)) ||
            s.fireVote is < -1 or > 1 || s.waterVote is < -1 or > 1 || s.ending is < 0 or > 2 ||
            s.fireGear is < 0 or > 7 || s.waterGear is < 0 or > 7 || s.fireSkin < 0 || s.fireSkin >= Book.looks.Length || s.waterSkin < 0 || s.waterSkin >= Book.looks.Length ||
            s.fireHurt is < 0 or > 3 || s.waterHurt is < 0 or > 3 || !OnStage(s.fire) || !OnStage(s.water) ||
            !OnStage(s.fireGoal) || !OnStage(s.waterGoal) || s.speech is < -1 or > 9 ||
            s.speech >= 0 && (s.line < 0 || s.line >= Book.Lines(s).Length) || !(s.progress >= 0 && s.progress <= 1) ||
            !float.IsFinite(s.time) || !float.IsFinite(s.beast.sqrMagnitude))
            throw new FormatException();
    }
    void Exchange(TandemKeys keys)
    {
        float now = Time.realtimeSinceStartup;
        if (link == null) return;
        link.Poll(Receive);
        if (!link.Ready) return;
        if (deadline == 0) deadline = now + Book.timeout;
        if (Active ? now - received > Book.timeout : now > deadline) throw new TimeoutException();
        if (Hosting)
        {
            if (remote == null) return;
            if (remote.epoch == State.epoch && !Frozen && !State.finished)
            {
                Advance(keys, remote);
                remote.ReleaseEdges();
            }
            if (now >= sent || changed != State.epoch)
            {
                changed = State.epoch;
                link.Send(PageTag + JsonUtility.ToJson(State));
                sent = now + 1 / Book.hz;
            }
        }
        else
        {
            keys.Latch(queued);
            if (now < sent && !keys.enter && !keys.toggle && !keys.jump && !keys.skip && !keys.meet)
            {
                queued = keys;
                return;
            }
            queued = null;
            link.Send(InputTag + JsonUtility.ToJson(keys));
            sent = now + 1 / Book.hz;
        }
    }
    void Input(Keyboard k)
    {
        if (Pad && !pad.added) ReleasePad();
        if (Active && !Hosting && k != null && k.pKey.wasPressedThisFrame) PadToggle();
        if (Pad)
        {
            if (State.waiting && !State.paused)
            {
                if (pad.leftShoulder.wasPressedThisFrame) Dress(-1);
                if (pad.rightShoulder.wasPressedThisFrame) Dress(1);
            }
            if ((State.paused || State.finished) && pad.buttonEast.wasPressedThisFrame) Back();
            return;
        }
        if (k == null) return;
        if (!Active || State.waiting && !State.paused)
        {
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) Dress(-1);
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) Dress(1);
        }
        if (Active)
        {
            if (State.paused && k.mKey.wasPressedThisFrame || State.finished && k.escapeKey.wasPressedThisFrame) Back();
            return;
        }
        if (k.escapeKey.wasPressedThisFrame) { Back(); return; }
        if (Hosting)
        {
            if (k.cKey.wasPressedThisFrame) Copy(false);
            if (k.lKey.wasPressedThisFrame) Copy(true);
        }
        else if (!Connected)
        {
            if (k.vKey.wasPressedThisFrame) Paste();
            if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) Select(-1);
            if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) Select(1);
            if (k.cKey.wasPressedThisFrame && string.IsNullOrEmpty(Address)) SitTogether();
            else if (k.hKey.wasPressedThisFrame) Seat(true);
            if (k.jKey.wasPressedThisFrame) Seat(false);
        }
    }
    void SharedKeys(Keyboard keyboard)
    {
        if (State.finished)
        {
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) Back();
            return;
        }
        if (State.paused && keyboard != null && keyboard.mKey.wasPressedThisFrame) { Back(); return; }
        var fire = new TandemKeys { skin = Look, outfit = PlayerProfile.Current.Look & 7, toggle = SwitchPause, skip = Skip };
        var water = new TandemKeys { skin = SecondLook, outfit = (int)Gear.Scarf };
        if (keyboard != null)
        {
            fire.ReadDesk(keyboard, true);
            water.ReadDesk(keyboard, false);
            if (State.waiting && !State.paused)
            {
                if (!State.fireReady && fire.x != 0 && (keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)) Dress(fire.x);
                if (!State.waterReady && water.x != 0 && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
                    SecondLook = NextLook(SecondLook, water.x);
                fire.skin = Look;
                water.skin = SecondLook;
            }
        }
        fire.enter |= MarkReady;
        MarkReady = SwitchPause = Skip = false;
        Advance(fire, water);
    }

    void Update()
    {
        if (firstFrame) { firstFrame = false; return; }
        var keyboard = Application.isFocused ? TouchDeck.Keys : null;
#if CAMPUS_PLAYTEST || UNITY_EDITOR
        if (proofDriving)
        {
            if (Adventure && keyboard != null && keyboard.vKey.wasPressedThisFrame) View = (View + 1) % Story.focus.Length;
            letter.ShowTandem(this); return;
        }
#endif
        if (Adventure && Active && keyboard != null && keyboard.vKey.wasPressedThisFrame) View = (View + 1) % Story.focus.Length;
        if (Local) { SharedKeys(keyboard); if (!leaving) letter.ShowTandem(this); return; }
        Input(keyboard);
        if (leaving || Local) return;
        var keys = new TandemKeys { skin = Look, outfit = PlayerProfile.Current.Look & 7, epoch = State?.epoch ?? 0 };
        if (Active && Pad) keys.Read(pad, Book.stick);
        else if (Active) keys.Read(keyboard);
        if (Active && TouchDeck.Enabled)
        {
            var motion = TouchDeck.Motion;
            keys.x = RoundToInt(motion.x); keys.z = RoundToInt(motion.y);
        }
        keys.enter |= MarkReady; keys.toggle |= SwitchPause; keys.skip |= Skip;
        MarkReady = SwitchPause = Skip = false;
#if CAMPUS_PLAYTEST || UNITY_EDITOR
        if (ProofNetwork && Active && Adventure) keys = WalkInput(Hosting, true);
#endif
        try { Exchange(keys); }
        catch (Exception ex) when (LinkFault(ex)) { Lost(); }
        letter.ShowTandem(this);
    }
    void OnGUI()
    {
        if (!leaving && letter) letter.TandemGui(this);
    }
    void OnDestroy()
    {
        ReleasePad();
        link?.Dispose();
        letter?.FinishWalk();
        letter?.DisposeTandem();
    }
}
