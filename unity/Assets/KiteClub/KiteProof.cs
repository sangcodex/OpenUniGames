#if CAMPUS_PLAYTEST || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

internal sealed partial class ExploreMode
{
    internal KiteClub TestKites => kites;
    internal bool TestPhoto => photoMode.IsActive;
}

public sealed partial class CampusVisit
{
    internal KiteClub TestKites => kites;
    internal Vector3 TestKiteFoot => Here;
    internal bool TestKiteWalk => page == Page.Walking && !voyage.Riding;
    internal bool TestKiteDoor => AtDoor && room == null && nearest.id == "Museum";
    internal bool TestInside => !trail.Moving && room?.id == "Museum";
    internal bool TestKitePhoto => photoMode.IsActive;
    internal bool WalkToExhibit()
    {
        var site = Array.Find(sheet.sites, s => s.id == "Museum");
        return site != null && trail.Aim(site.Door);
    }
}

internal sealed partial class KiteClub
{
    internal LoopMail Flight => mail;
    internal InkFold PressBook => book;
    internal bool Turning => crease >= 0;
    internal KitePattern Design => craft.Print;
    internal int TestTab => !opened ? -1 : paused ? -2 : tab;
    internal bool TestCamera => opened ? eye.isActiveAndEnabled && !view.enabled : view.enabled && (!eye || !eye.isActiveAndEnabled);
    internal WindWalk TestPath => swifts?.Path;
    internal bool TestSail => tether != null && tether.Visible;
}

internal sealed partial class EveningProof
{
    IEnumerator KiteVisit(int index)
    {
        string scene = CampusDoor.Scenes[index];
        var home = FindAnyObjectByType<ExploreMode>();
        var visitor = FindAnyObjectByType<CampusVisit>();
        var club = home ? home.TestKites : visitor.TestKites;
        var start = home ? home.TestFoot : visitor.TestKiteFoot;
        if (index > 0) Check(club.Design.carried && club.Design.color == 1 && club.Design.cuts[6] == '1', "art travels to " + scene);
        yield return Press(Key.Digit0);
        Check(club.TestTab == 0 && club.TestCamera, "fly in " + scene);
        yield return Press(Key.Digit2);
        Check(club.TestTab == 1, "fold in " + scene);
        yield return Press(Key.Digit3);
        Check(club.TestTab == 2, "cut in " + scene);
        if (index == 0)
        {
            yield return Press(Key.C);
            yield return Press(Key.Space);
        }
        yield return Press(Key.Enter);
        Check(club.TestTab == -1 && club.TestCamera && (home ? home.TestWalking : visitor.TestKiteWalk) &&
            (start - (home ? home.TestFoot : visitor.TestKiteFoot)).sqrMagnitude < .001f, "kite returns to " + scene);
        yield return Shot(scene+"-kite");
        if (scene == CampusDoor.Jiaogong)
        {
            Time.captureFramerate = 30;
            Check(visitor.WalkToExhibit(), "route to the paper exhibition");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift));
            yield return WaitFor(() => visitor.TestKiteDoor, "reach the exhibition door");
            yield return Press(Key.F);
            yield return WaitFor(() => visitor.TestInside, "walk into the exhibition");
            Check(!club.TestSail && club.Design.carried, "stow the kite indoors");
            yield return Press(Key.P);
            Check(visitor.TestKitePhoto && !club.TestSail, "keep the line stowed for an indoor photo");
            yield return Shot("indoor-kite");
            yield return Press(Key.Escape);
            yield return Press(Key.F);
            yield return WaitFor(() => visitor.TestKiteDoor && club.TestSail, "raise the kite again outside");
            Time.captureFramerate = 0;
        }
        yield return Press(Key.Escape);
        for (int i = 0; i < (home ? 2 : 3); i++) yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == CampusDoor.Cover, "back from " + scene);
    }

    IEnumerator Kites()
    {
        yield return Press(Key.Digit1);
        yield return SelectCampus(0);
        yield return Press(Key.Enter);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Xiasha" &&
            FindAnyObjectByType<ExploreMode>()?.TestWalking == true, "walk to kite club");
        var world = FindAnyObjectByType<ExploreMode>();
        var club = world.TestKites;
        if (run == "kite-touch") { yield return TouchKites(world); yield break; }
        if (run == "kite-fold") { yield return FoldBook(world); yield break; }
        var mail = club.Flight;
        var press = club.PressBook;
        Vector3 start = world.TestFoot;
        var mouse = InputSystem.AddDevice<Mouse>("Kite string");
        // A real mouse can also report motion between QueueStateEvent and the next Update.
        void SelectDevices()
        {
            if (mouse.added) mouse.MakeCurrent();
            if (keys.added) keys.MakeCurrent();
        }
        InputSystem.onAfterUpdate += SelectDevices;
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "-recordKite") >= 0;
        string path = Path.Combine(folder, "frames");
        if (film)
        {
            if (Application.isBatchMode) throw new InvalidOperationException("Recording needs a visible player");
            Directory.CreateDirectory(path);
            yield return Press(Key.Escape);
            yield return Press(Key.B);
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(.4f);
        }

        Time.captureFramerate = 30;
        using var audio = film && AudioSettings.speakerMode == AudioSpeakerMode.Stereo && AudioRenderer.Start()
            ? File.Create(Path.Combine(folder, $"stereo-{AudioSettings.outputSampleRate}.f32le")) : null;
        int frame = 0;
        bool lastDown = false;
        Vector2 cursor = new(15, 90);
        var trace = new StringBuilder("frame,key,x,y,held,tab,kiteX,kiteY,sent,wind,loop,chapter,steps,done,color,cuts,carried,sail,footX,footZ,ring,heading,height\n");
        IEnumerator Play(int frames, string shot = null, Key key = Key.None, Func<float, Vector2> line = null, bool down = false)
        {
            var keyboard = key == Key.None ? new KeyboardState() : new KeyboardState(key);
            for (int i = 0; i < frames; ++i)
            {
                if (!Application.isFocused) throw new InvalidOperationException("Lost focus at kite frame " + frame);
                var p = line == null ? lastDown ? cursor : new Vector2(15, 90) : line(i / (float)Math.Max(frames-1, 1));
                cursor = p;
                lastDown = down;
                var point = PaperViewport.Matrix.MultiplyPoint3x4(p);
                point.y = Screen.height - point.y;
                var state = new MouseState { position = point }.WithButton(MouseButton.Left, down);
                InputSystem.QueueStateEvent(keys, keyboard);
                InputSystem.QueueStateEvent(mouse, state);
                yield return null;
                yield return new WaitForEndOfFrame();
                if (TouchDeck.Pointer != mouse || TouchDeck.Keys != keys || mouse.leftButton.isPressed != down)
                    throw new InvalidOperationException("Lost kite control at frame " + frame);
                trace.AppendLine(FormattableString.Invariant(
                    $"{frame},{key},{p.x:F1},{p.y:F1},{down},{club.TestTab},{mail.Position.x:F1},{mail.Position.y:F1},{mail.Sent},{mail.Kind},{mail.Feedback},{press.Index},{press.Turns},{press.Done},{club.Design.color},{club.Design.cuts},{club.Design.carried},{club.TestSail},{world.TestFoot.x:F2},{world.TestFoot.z:F2},{club.TestPath?.TimeLeft ?? 0:F2},{club.TestPath?.Direction ?? 0},{world.TestHop.Height:F2}"));
                if (audio != null)
                {
                    int count = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
                    using var samples = new NativeArray<float>(count, Allocator.Temp);
                    if (!AudioRenderer.Render(samples)) throw new InvalidOperationException("Audio capture stopped");
                    var bytes = samples.Reinterpret<byte>(sizeof(float)).ToArray();
                    audio.Write(bytes, 0, bytes.Length);
                }
                if (film || !Application.isBatchMode && shot != null && i == frames - 1)
                {
                    var capture = ScreenCapture.CaptureScreenshotAsTexture();
                    if (film) File.WriteAllBytes(Path.Combine(path, $"{frame:D5}.jpg"), capture.EncodeToJPG(93));
                    if (shot != null && i == frames - 1) File.WriteAllBytes(Path.Combine(folder, shot + ".png"), capture.EncodeToPNG());
                    Destroy(capture);
                }
                frame++;
            }
        }
        IEnumerator Click(float x, float y, string shot = null)
        {
            Vector2 At(float u) => new(x,y);
            yield return Play(3, line: At, down: true);
            yield return Play(4, shot, line: At);
        }
        IEnumerator Circle(float x, float rx, float ry, string shot)
        {
            Vector2 Oval(float a) => new(x - rx * Mathf.Cos(a * Mathf.PI * 2), 362 - ry * Mathf.Sin(a * Mathf.PI * 2));
            yield return Play(8, line: t => Oval(0), down: true);
            yield return Play(56, shot + "-open", line: t => Oval(.78f * t), down: true);
            yield return Play(18, shot + "-shut", line: t => Oval(.78f + .22f * t), down: true);
            yield return Play(2);
        }

        yield return Play(28, "lawn");
        yield return Click(1142, 234, "first-flight");
        Check(club.TestTab == 0 && club.TestCamera, "map badge opens the sky");
        yield return Play(35);
        yield return Circle(660, 153, 110, "letter");
        Check(mail.Sent == 1 && mail.Waiting, "close first loop");
        yield return Play(86, "pair");
        Check(mail.Kind == 1 && !mail.Waiting, "second wind catches up");
        yield return Circle(640, 213, 129, "pair");
        Check(mail.Sent == 3 && mail.Waiting, "two letters in one loop");
        yield return Play(85, "rain");
        yield return Circle(640, 242, 127, "cloud");
        Check(mail.Feedback == LoopMail.Result.Ink && mail.Sent == 3, "ink cloud returns wet mail");
        yield return Play(19, "wet");
        yield return Circle(515, 116, 102, "dry");
        Check(mail.Sent == 4 && mail.Waiting, "circle just the letter");
        yield return Play(13, "delivered");
        yield return Play(18, "night", Key.R);
        for (int j = 0; j < 3; ++j)
        {
            var center = mail.Letter(j);
            yield return Play(18, "night-loop-" + j, line: t => center + 79 *
                new Vector2(Mathf.Cos(t * Mathf.PI * 2), Mathf.Sin(t * Mathf.PI * 2)), down: true);
            yield return Play(10);
            Check(mail.Sent == 5 + j, "night letter " + j);
        }
        yield return Play(18, "night-clear");
        yield return Play(19, "fold-desk", Key.Digit2);
        Check(club.TestTab == 1 && !world.TestHop.Active && world.TestFoot == start, "no movement behind paper");
        yield return Play(14, "hint", Key.H);
        yield return Play(7, "hinge", Key.D);
        yield return Play(58, "note");
        Check(press.Done && press.Turns == 1, "transfer reaches the dotted stamp");
        yield return Play(14, "second-page", Key.Enter);
        yield return Play(24, "second-left", Key.A);
        yield return Play(7);
        yield return Play(26, "second-up", Key.W);
        Check(press.Index == 1 && press.Done, "second sheet via keyboard");
        yield return Play(10, "undo", Key.Z);
        Check(!press.Done && press.Turns == 1, "stamp undo");
        yield return Click(385, 125);
        yield return Play(33, "again");
        Check(press.Done, "redo with the paper arrow");
        string beforeTransfer = club.Design.cuts;
        yield return Play(24, "postmark-kite", Key.F);
        Check(club.TestTab == 2 && club.Design.cuts == press.Stencil(), "transfer my stamps to the sail");
        yield return Play(10, key: Key.Z);
        Check(club.Design.cuts == beforeTransfer, "keep an earlier design");
        yield return Play(7, key: Key.Digit2);
        yield return Play(7, key: Key.RightBracket);
        yield return Play(5);
        yield return Play(7, key: Key.RightBracket);
        yield return Play(34, "double-ink");
        yield return Click(781, 35, "workbench");
        Check(club.TestTab == 2, "cutting tab");
        yield return Play(17);
        yield return Click(950, 216, "dye");
        yield return Click(1008, 337);
        var original = club.Design.cuts;
        yield return Play(28, "incision", line: t => new Vector2(393 + 137 * t, 332), down: true);
        yield return Play(12, "stars");
        Check(club.Design.color == 2 && club.Design.cuts.StartsWith("33333", StringComparison.Ordinal), "fourfold cuts");
        yield return Play(13, "stitch", Key.Z);
        Check(club.Design.cuts == original, "rewind whole stroke");
        yield return Play(24, line: t => new Vector2(357 - t * 109, 205 + 129 * t), down: true);
        yield return Play(12);
        yield return Click(894, 337);
        yield return Play(22, line: t => new Vector2(392 + 69 * t, 374), down: true);
        yield return Play(28, "pattern");
        yield return Click(816, 509, "new-sky");
        Check(club.TestTab == 0 && club.Design.cuts != original, "try the same cutout in flight");
        yield return Play(21);
        yield return Play(10, key: Key.Digit3);
        yield return Play(10);
        yield return Play(20, "carry", Key.Enter);
        var saved = new KiteCraft().Print;
        Check(world.TestWalking && club.TestCamera && world.TestFoot == start, "original camera and position");
        Check(saved.carried && club.TestSail && saved.color == 2 && saved.cuts == club.Design.cuts, "same design on disk and on foot");
        yield return Play(36, "road", Key.D);
        yield return Play(36, "turn", Key.S);
        yield return Play(36, "trail", Key.A);
        yield return Play(36, "circle", Key.W);
        yield return Play(18, "flock");
        Debug.Log($"KITE square {start} -> {world.TestFoot} trail {club.TestPath.Paper.Trail.Count}");
        Check(club.TestPath.TimeLeft > 0 && club.TestPath.Direction == 1, "feet trace a closed square");
        yield return Play(18, key: Key.D);
        yield return Play(18, "inside", Key.S);
        yield return Play(6, "rise", Key.Space);
        yield return Play(6, "leap");
        Check(club.TestPath.Direction == -1, "jump reverses paper swifts");
        yield return Play(41, "stand");
        yield return Play(21, "viewfinder", Key.P);
        yield return Play(20, "pitch", Key.S);
        yield return Play(33, key: Key.Equals);
        yield return Play(12, "portrait");
        Check(world.TestPhoto && club.TestSail, "carry into photo mode");
        if (!Application.isBatchMode)
        {
            yield return Play(30, key: Key.Space);
            Check(world.TestPhotoSavedExists(), "save the photo");
            File.Copy(world.TestLastSavedPhotoPath(), Path.Combine(folder, "photo.png"), true);
        }
        yield return Play(8, key: Key.Escape);
        yield return Play(17, "home");
        yield return Play(18, key: Key.A);
        yield return Play(96, "run", Key.W);
        yield return Play(21, "door-view", Key.P);
        yield return Play(8, key: Key.Escape);
        yield return Play(41, "past-gate", Key.W);
        if (audio != null) AudioRenderer.Stop();
        InputSystem.onAfterUpdate -= SelectDevices;
        InputSystem.RemoveDevice(mouse);
        Time.captureFramerate = 0;
        File.WriteAllText(Path.Combine(folder, "kite.csv"), trace.ToString());
        yield return Press(Key.Digit0);
        yield return Press(Key.P);
        Check(club.TestTab == -2, "pause kite club");
        yield return Shot("rest");
        yield return Press(Key.Escape);
        yield return Press(Key.Digit0);
        Check(world.TestWalking && club.TestCamera, "zero to return");
        yield return Press(Key.M);
        Check(world.TestMap, "map still opens");
        yield return Press(Key.Escape);
        yield return Press(Key.Space);
        Check(world.TestHop.Active && world.TestHop.Height > 0, "jump after leaving kite club");
    }

    IEnumerator FoldBook(ExploreMode world)
    {
        var club = world.TestKites;
        var book = club.PressBook;
        var start = world.TestFoot;
        var original = club.Design.cuts;
        bool unmerged = InputSystem.settings.disableRedundantEventsMerging;
        Time.captureFramerate = 30;
        yield return Press(Key.Digit0);
        foreach (var (key, count) in new[] { (Key.W, 10), (Key.D, 33), (Key.S, 21), (Key.A, 36), (Key.W, 11) })
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            for (int n = 0; n < count; ++n) yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            for (int n = 0; n < 10; ++n) yield return null;
        }
        Check(club.Flight.Sent == 1, "coasting on key release catches the knot");
        yield return Press(Key.Digit2);
        yield return Press(Key.D);
        yield return Press(Key.Z);
        Check(!club.Turning && book.Turns == 0 && !book.Done, "undo during the fold");
        string[] moves = { "D", "AW", "AWS", "WDA", "DAWS", "AWDAS", "ASWDS", "AWDASW" };
        for (int i = 0; i < moves.Length; i++)
        {
            if (i != 0) yield return Press(Key.Enter);
            Check(!book.Done && book.Index == i, "blank page " + i);
            yield return Press(Key.H);
            yield return Shot("crease-" + i);
            int step = 0;
            foreach (var letter in moves[i])
            {
                var key = Enum.Parse<Key>(letter.ToString());
                yield return Press(key);
                step++;
                if (i == 1 && step == 1) continue;
                yield return WaitFor(() => book.Turns == step && !club.Turning, "transfer " + i + "/" + step);
            }
            Check(book.Done && book.Turns == moves[i].Length, "solved page " + i);
            yield return Shot("letter-" + i);
            yield return Press(Key.F);
            Check(club.TestTab == 2 && club.Design.cuts == book.Stencil(), "print page " + i);
            yield return Shot("print-" + i);
            yield return Press(Key.Z);
            Check(club.Design.cuts == original, "rewind template " + i);
            yield return Press(Key.Digit2);
        }
        yield return Press(Key.Escape);
        Check(world.TestWalking && world.TestFoot == start && club.TestCamera, "close after eight pages");
        yield return Press(Key.Digit0);
        yield return Press(Key.Digit3);
        yield return Press(Key.Enter);
        yield return WaitFor(() => club.TestSail, "raise the kite");
        yield return Press(Key.C);
        yield return WaitFor(() => !club.TestSail, "first person stows the sail");
        yield return Press(Key.C);
        yield return WaitFor(() => club.TestSail, "return to third person");
        yield return Press(Key.Digit0);
        yield return Press(Key.Digit3);
        Check(club.TestTab == 2, "reopen the workshop");
        var pen = InputSystem.AddDevice<Mouse>("Paper cutter");
        void Send(Vector2 position, bool pressed)
        {
            var p = PaperViewport.Matrix.MultiplyPoint3x4(position);
            p.y = Screen.height - p.y;
            InputSystem.QueueStateEvent(pen, new MouseState { position = p }.WithButton(MouseButton.Left, pressed));
        }
        var first = new Vector2(390, 335);
        var last = new Vector2(532, 335);
        pen.MakeCurrent();
        foreach (bool moved in new[] { false, true })
        {
            if (moved) Send(first, false);
            Send(first, true);
            Send(new Vector2(454, 335), true);
            Send(last, true);
            Send(last, false);
            yield return null;
            Debug.Log($"KITE stroke {original} to {club.Design.cuts} with prior motion {moved}");
            Check(club.Design.cuts.StartsWith("11111", StringComparison.Ordinal), "a one-frame drag reaches every cell");
            yield return Press(Key.Z);
            Check(club.Design.cuts == original, "undo that quick drag in one step");
        }
        yield return Press(Key.Digit2);
        yield return Press(Key.RightBracket);
        Send(new Vector2(226, 479), false);
        Send(new Vector2(226, 479), true);
        Send(new Vector2(493, 479), false);
        yield return null;
        Check(book.Index == 0 && book.Done, "swipe the stamp in one frame");
        InputSystem.RemoveDevice(pen);
        yield return Press(Key.Escape);
        Check(world.TestWalking && InputSystem.settings.disableRedundantEventsMerging == unmerged,
            "restore mouse settings after the club");
        Time.captureFramerate = 0;
    }

    IEnumerator TouchKites(ExploreMode world)
    {
        var screen = InputSystem.AddDevice<Touchscreen>();
        var deck = new GameObject("Kite touch proof").AddComponent<TouchDeck>();
        void Finger(int id, Vector2 p, TouchPhase phase)
        {
            var point = PaperViewport.Matrix.MultiplyPoint3x4(p);
            point.y = Screen.height - point.y;
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, position = point, phase = phase });
        }
        IEnumerator Tap(int id, Vector2 p)
        {
            Finger(id, p, TouchPhase.Began);
            yield return null;
            Finger(id, p, TouchPhase.Ended);
            yield return null;
            yield return null;
        }
        var club = world.TestKites;
        Time.captureFramerate = 30;
        yield return null;
        yield return Tap(1, KiteClub.Tag.center);
        Check(club.TestTab == 0, "touch opens sky");
        for (int i = 0; i <= 90; ++i)
        {
            float a = Mathf.Max(0, i - 7) * Mathf.PI * 2 / 83;
            var p = new Vector2(660 - 154 * Mathf.Cos(a), 362 + 118 * Mathf.Sin(a));
            Finger(2, p, i == 0 ? TouchPhase.Began : i == 90 ? TouchPhase.Ended : TouchPhase.Moved);
            yield return null;
        }
        Check(club.Flight.Sent == 1, "touch loop");
        yield return Shot("touch-mail");
        yield return Tap(3, new Vector2(576, 42));
        Check(club.TestTab == 1, "touch selects stamps");
        Finger(4, new Vector2(203, 486), TouchPhase.Began);
        yield return null;
        Finger(4, new Vector2(460, 486), TouchPhase.Moved);
        yield return null;
        Finger(4, new Vector2(500, 486), TouchPhase.Ended);
        yield return null;
        Check(club.PressBook.Done, "swipe transfers ink");
        yield return WaitFor(() => club.TestTab == 1, "touch stamp book");
        yield return Shot("touch-swipe");
        yield return Tap(5, new Vector2(834, 42));
        var before = club.Design.cuts;
        yield return Tap(6, new Vector2(393, 331));
        Check(club.TestTab == 2 && club.Design.cuts != before, "one cut mirrors four ways");
        yield return Shot("touch-sail");
        yield return Tap(7, new Vector2(1043, 512));
        Check(world.TestWalking && club.Design.carried && club.TestCamera, "touch brings the kite home");
        Time.captureFramerate = 0;
        Destroy(deck.gameObject);
        InputSystem.RemoveDevice(screen);
    }
}
#endif
