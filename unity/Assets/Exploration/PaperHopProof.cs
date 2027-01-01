#if CAMPUS_PLAYTEST || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using Unity.Collections;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

internal sealed partial class PaperFrogs
{
    internal float TestSpacing => Vector3.ProjectOnPlane(coral.Root.position - jade.Root.position, Vector3.up).magnitude;
}

internal sealed partial class ExploreMode
{
    internal float TestSpacing => frogs.TestSpacing;
    internal Letter.PaperHop TestHop => hop;
    internal Vector3 TestFoot => Here;
    internal Vector3 TestDryFoot => trail.Position;
    internal Vector3 SavedFoot => archive.Last.position;
    internal bool TestAim(Vector3 goal) => trail.Aim(goal);
    internal bool TestMoving => trail.Moving;
    internal bool TestTogether => frogs.Together;
    internal bool TestInTandem => frogs.InTandem;
    internal bool TestReading => frogs.Reading && frogs.Together;
    internal Vector3 TestView => stage.Camera.WorldToViewportPoint(walker.BodyPosition);
    internal bool TestWalking => page == Page.Walking && !voyage.Riding;
    internal bool TestMap => page == Page.Map;
    internal bool TestPaused => page == Page.Pause;
    internal Vector3 TestLanding => aim?.Landing ?? throw new InvalidOperationException("No visible hop target");
    internal bool TestWait => Notice == pass.wait;
    internal bool TestLandFirst => Notice == words.landFirst;
    internal Vector3 TestTargetView => stage.Camera.WorldToViewportPoint(TestLanding);
}

internal sealed partial class EveningProof
{
    IEnumerator PaperHops()
    {
        yield return Press(Key.Digit1);
        yield return SelectCampus(0);
        yield return Press(Key.Enter);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "Xiasha" &&
            FindAnyObjectByType<ExploreMode>()?.TestWalking == true, "start on foot in Xiasha");
        var world = FindAnyObjectByType<ExploreMode>();
        var hop = world.TestHop;
        if (run == "hop-touch")
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space));
            yield return WaitFor(() => hop.Aiming, "fold in place");
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return WaitFor(() => hop.Leaping, "launch in place");
            Check(world.TestSpacing > .8f, "separate silhouettes on a stationary jump");
            yield return Shot("vertical");
            yield return WaitFor(() => !hop.Active, "land in place");
            yield return TouchHop(world);
            yield break;
        }
        bool lake = run == "hop-lake";
        if (lake)
        {
            var centre = CampusAtlas.Current.site[(int)CampusAtlas.Landmark.InkLake].origin;
            foreach (var point in new[] { new Vector3(2.3f, 0, 6), new Vector3(1.2f, 0, 30),
                centre + new Vector3(0, 0, -5.2f), centre + new Vector3(-2.4f, 0, -4.25f) })
            {
                Check(world.TestAim(point), "route to " + point);
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift));
                yield return WaitFor(() => !world.TestMoving, "walk to " + point);
            }
            yield return Press(Key.N);
        }
        var start = world.TestFoot;
        var mouse = InputSystem.AddDevice<Mouse>("Hop pointer");
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "-recordHops") >= 0;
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
        int index = 0;
        float highest = 0;
        var trace = new StringBuilder("frame,keys,x,y,z,height,aiming,leap,together,water,dryX,dryZ\n");
        Time.captureFramerate = 30;
        using var audio = film && AudioSettings.speakerMode == AudioSpeakerMode.Stereo && AudioRenderer.Start()
            ? File.Create(Path.Combine(folder, $"stereo-{AudioSettings.outputSampleRate}.f32le")) : null;

        IEnumerator Hold(int frames, string shot, params Key[] controls)
        {
            var input = new KeyboardState(controls);
            var label = string.Join("+", controls);
            for (int i = 0; i < frames; i++)
            {
                if (!Application.isFocused)
                    throw new InvalidOperationException("Player lost focus at hop frame " + index);
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, input);
                yield return null;
                yield return new WaitForEndOfFrame();
                var p = world.TestFoot;
                if (hop.Leaping) highest = Mathf.Max(highest, world.TestView.y);
                trace.AppendLine(FormattableString.Invariant(
                    $"{index},{label},{p.x:F3},{p.y:F3},{p.z:F3},{hop.Height:F3},{hop.Aiming},{hop.Leaping},{world.TestTogether},{hop.Crossing.HasValue},{world.TestDryFoot.x:F3},{world.TestDryFoot.z:F3}"));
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
                    if (film) File.WriteAllBytes(Path.Combine(path, $"{index:D5}.jpg"), capture.EncodeToJPG(93));
                    if (shot != null && i == frames - 1)
                        File.WriteAllBytes(Path.Combine(folder, shot + ".png"), capture.EncodeToPNG());
                    Destroy(capture);
                }
                index++;
            }
        }

        if (lake)
        {
            yield return Hold(44, "shore");
            yield return Hold(32, null, Key.Space);
            yield return Hold(31, "pad", Key.Space, Key.W);
            Check(hop.Aiming && hop.Direction.z > .99f, "lake aim engaged");
            var bank = world.TestLanding;
            Debug.Log($"HOP from {start:F3} towards {bank:F3}");
            Check(bank.z - start.z > 6, "forecast across ink lake");
            yield return Hold(13, "over-water");
            Check(hop.ToPad && world.TestDryFoot == start, "takeoff retains the dry footprint");
            yield return Hold(13, "rebound", Key.S);
            yield return Hold(30, "back");
            Check(!hop.Active && (world.TestFoot - start).magnitude < .01f, "reverse input returns to shore");
            yield return Hold(91, "return-note");
            Check(world.TestReading, "read after turning back");
            yield return Hold(31, null, Key.Space);
            yield return Hold(18, "again", Key.Space, Key.W);
            yield return Hold(26, "lily");
            Check(hop.Crossing.HasValue && !hop.ToPad, "second launch on the pad");
            yield return Hold(13, "crossing");
            yield return Hold(28, "far-bank");
            Check(!hop.Active && (world.TestFoot - bank).magnitude < .01f, "safe landing on the far bank");
            yield return Hold(88, "lake-reply");
            Check(world.TestReading, "a fresh reply across the lake");
            yield return Hold(54, null);
            yield return Hold(32, null, Key.Space);
            yield return Hold(18, "south", Key.Space, Key.S);
            Debug.Log($"HOP return target {world.TestTargetView:F3}");
            Check(world.TestTargetView.y > .12f && world.TestTargetView.y < .96f, "return mark visible");
            InputSystem.QueueStateEvent(mouse, new MouseState { scroll = new Vector2(0, 5) });
            yield return Hold(1, null, Key.Space, Key.S, Key.V);
            yield return Hold(21, "overhead-aim", Key.Space, Key.S);
            var target = world.TestTargetView;
            Debug.Log($"HOP overhead target {target:F3}");
            Check(target.z > 0 && target.x > .03f && target.x < .97f && target.y > .12f && target.y < .96f,
                "zoomed overhead return mark visible");
            yield return Hold(12, null);
            yield return Hold(1, null, Key.M);
            yield return Hold(5, "midair-map");
            Check(world.TestMap && hop.ToPad && world.SavedFoot == bank, "map saves the departure bank");
            yield return Hold(1, "midair-route", Key.Enter);
            Check(world.TestMap && world.TestLandFirst && !world.TestMoving, "map cannot start a route over water");
            yield return Hold(1, null, Key.M);
            yield return Hold(48, "home");
            Check(!hop.Active && world.TestFoot.z < start.z + 1, "cross back after reading the map");
        }
        else
        {
            yield return Hold(52, "invitation");
            yield return Hold(3, null, Key.Space);
            yield return Hold(9, "tap");
            Check(!hop.Aiming && !hop.Leaping && hop.Height > 1.15f, "tap jumps immediately");
            yield return Hold(18, null);
            Check(!hop.Active && world.TestFoot == start, "tap lands in place");
            yield return Hold(29, "press", Key.Space);
            yield return Hold(21, "aim", Key.Space, Key.D);
            Check(hop.Aiming && world.TestFoot == start, "hold and aim without drift");
            Vector3 predicted = world.TestLanding;
            yield return Hold(13, "flight", Key.D);
            Check(hop.Leaping && hop.Height > 1.7f, "spring launch");
            yield return Hold(5, null);
            yield return Hold(13, "catch", Key.Space);
            Check(hop.Aiming && (world.TestFoot - start).magnitude > 4, "catch the next landing");
            Debug.Log($"HOP expected {predicted:F3}, actual {world.TestFoot:F3}");
            Check((world.TestFoot - predicted).magnitude < .025f, "touch down on the forecast");
            yield return Hold(17, "turn", Key.Space, Key.A);
            yield return Hold(12, "return", Key.A);
            yield return Hold(24, "wait");
            Check(!hop.Active && !world.TestTogether, "second frog trails the reader");
            yield return Hold(43, "front");
            yield return Hold(54, "reply");
            Check(world.TestTogether, "the two halves meet");
            yield return Hold(51, null);
            yield return Hold(39, "together", Key.Space, Key.W);
            yield return Hold(13, "shared");
            Check(world.TestInTandem, "the waiting frog joins a running launch");
            yield return Hold(30, null);
            yield return Hold(1, null, Key.V);
            yield return Hold(40, "overhead", Key.Space);
            yield return Hold(1, null, Key.M);
            yield return Hold(8, "map");
            Check(world.TestMap, "map during a fold");
            yield return Hold(1, null, Key.M);
            yield return Hold(12, null);
            Check(world.TestWalking && !hop.Active, "return without accidental launch");
            yield return Hold(1, null, Key.V);
            yield return Hold(25, null);
            yield return Hold(45, "close", Key.Space);
            yield return Hold(13, "close-flight");
            yield return Hold(42, "close-rest");
            yield return Hold(1, null, Key.N);
            yield return Hold(84, "evening");
            yield return Hold(38, null, Key.Space);
            var at = PaperViewport.Matrix.MultiplyPoint3x4(new Vector2(810, 45));
            var tab = new MouseState { position = new Vector2(at.x, Screen.height - at.y) };
            InputSystem.QueueStateEvent(mouse, tab.WithButton(MouseButton.Left));
            yield return Hold(1, "blocked-ride", Key.Space);
            Check(world.TestWait && hop.Aiming && !world.TestMoving, "travel click consumed while aiming");
            InputSystem.QueueStateEvent(mouse, tab.WithButton(MouseButton.Left, false));
            yield return Hold(4, null);
            var ground = new MouseState { position = new Vector2(Screen.width * .35f, Screen.height * .4f) };
            InputSystem.QueueStateEvent(mouse, ground.WithButton(MouseButton.Left));
            yield return Hold(1, "midair-click");
            InputSystem.QueueStateEvent(mouse, ground.WithButton(MouseButton.Left, false));
            Check(hop.Leaping && world.TestLandFirst && !world.TestMoving, "click does not set a discarded route");
            yield return Hold(30, null);
        }
        File.WriteAllText(Path.Combine(folder, "motion.csv"), trace.ToString());
        Debug.Log($"HOP highest rider centre {highest:F3}");
        Check(highest > .1f && highest < .86f, "rider stays in frame");
        if (audio != null) AudioRenderer.Stop();
        Time.captureFramerate = 0;
        InputSystem.RemoveDevice(mouse);
        yield return Press(Key.T);
        yield return Shot("travel");
        yield return Press(Key.Escape);
        Check(world.TestWalking, "travel desk returns to walking");
    }

    IEnumerator TouchHop(ExploreMode world)
    {
        var screen = InputSystem.AddDevice<Touchscreen>();
        var deck = new GameObject("Touch proof").AddComponent<TouchDeck>();
        void Finger(int id, Vector2 p, TouchPhase phase)
        {
            var point = PaperViewport.Matrix.MultiplyPoint3x4(p);
            point.y = Screen.height - point.y;
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, position = point, phase = phase });
        }
        var start = world.TestFoot;
        var jump = PaperViewport.Edges.max - new Vector2(212, 96);
        var stick = new Vector2(150, 520);
        yield return null;
        Finger(1, jump, TouchPhase.Began);
        yield return WaitFor(() => world.TestHop.Aiming, "touch button folds");
        Finger(2, stick, TouchPhase.Began);
        yield return null;
        var east = stick + Vector2.right * 90;
        Finger(2, east, TouchPhase.Moved);
        yield return WaitFor(() => world.TestHop.Direction.x > .98f && world.TestHop.Charge == 1, "aim while holding");
        yield return Shot("touch-aim");
        Finger(1, jump, TouchPhase.Ended);
        yield return WaitFor(() => world.TestHop.Leaping, "touch release launches");
        Finger(2, east, TouchPhase.Ended);
        yield return WaitFor(() => world.TestReading, "meet after touch jump");
        Check(world.TestFoot.x - start.x > 4.9f, "touch flight range");
        yield return new WaitForSecondsRealtime(.55f);
        yield return Shot("touch-letter");
        var pause = new Vector2(800, 139);
        Finger(3, pause, TouchPhase.Began);
        yield return null;
        Finger(3, pause, TouchPhase.Ended);
        yield return WaitFor(() => world.TestPaused, "touch pause remains accessible");
        Destroy(deck.gameObject);
        InputSystem.RemoveDevice(screen);
    }
}
#endif
