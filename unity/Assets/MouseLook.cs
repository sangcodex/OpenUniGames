using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;

// Sensitivity belongs to the local player. Angles and cursor ownership belong
// to the current walk, never to the map archive or a network peer.
internal sealed class MouseLook
{
    const float DefaultFov = 70;
    static string Key => LocalRecords.Prefix + "Foldbook.MouseSensitivity";
    static int? percent;
    internal static int Percent => percent ??= Clamp(LocalRecords.GetInt(Key, 100), 20, 300);
    internal static string Label => MenuText.Text.sensitivity + "   " + Percent + "%";
    internal static bool Available => !TouchDeck.Enabled && Mouse.current != null;
    static readonly Rect Tab = new(464, 75, 164, 33);
    static readonly Rect Less = new(474, 518, 44, 36), More = new(762, 518, 44, 36);
    static readonly Rect Reset = new(524, 518, 232, 36);

    internal bool Enabled { get; private set; }
    internal bool AtEye { get; private set; }
    bool captured;
    int capturedFrame;
    float pitch, fov = DefaultFov, previousFov, previousNear;

    static void Adjust(int step)
    {
        int next = step == 0 ? 100 : Clamp(Percent + step * 10, 20, 300);
        if (next == Percent) return;
        percent = next;
        LocalRecords.SetInt(Key, next);
        try { LocalRecords.Save(); }
        catch (PlayerPrefsException error) { Debug.LogWarning(error.Message); }
    }

    internal static bool AdjustKeys(Keyboard keys)
    {
        if (keys == null || !Available) return false;
        if (keys.leftBracketKey.wasPressedThisFrame) Adjust(-1);
        else if (keys.rightBracketKey.wasPressedThisFrame) Adjust(1);
        else return false;
        return true;
    }

    internal static void PauseInput(ExploreJournal ui, Keyboard keys)
    {
        if (!Available || AdjustKeys(keys)) return;
        if (ui.Hit(Less)) Adjust(-1);
        if (ui.Hit(More)) Adjust(1);
        if (ui.Hit(Reset)) Adjust(0);
    }

    internal static void DrawSettings(ExploreJournal ui)
    {
        if (!Available) return;
        ui.Button("-", Less);
        ui.Button(Label, Reset, false, 17);
        ui.Button("+", More);
        ui.Text(MenuText.Text.mouseHelp, new Rect(434, 558, 412, 34), 15, Rust);
    }

    internal void Badge(ExploreJournal ui, bool riding)
    {
        if (!Available) return;
        ui.Tab(Tab, Enabled ? Navy : ui.Over(Tab) ? Wheat : PaperWhite);
        ui.Text(Caption(riding), Tab, 15, Enabled ? PaperWhite : Navy);
    }

    string Caption(bool riding) => Enabled ? MenuText.Text.stopLook :
        riding ? MenuText.Text.orbit : MenuText.Text.firstPerson;

    // V first releases a mouse view. Only a subsequent press cycles the regular lens.
    internal bool Switch(bool toggle, bool next)
    {
        bool cycle = next && !Enabled;
        if (next) Enabled = false;
        else if (toggle) Enabled = !Enabled;
        return cycle;
    }

    internal bool Control(Keyboard keys, Mouse mouse, ExploreJournal ui)
    {
        bool next = keys != null && keys.vKey.wasPressedThisFrame;
        if (!Available || mouse == null)
        {
            Enabled = false;
            Release();
            return next;
        }
        if (!Application.isFocused && !Application.isBatchMode)
        {
            Release();
            return false;
        }
        bool toggle = keys != null && keys.cKey.wasPressedThisFrame ||
            !Enabled && mouse.leftButton.wasPressedThisFrame && ui.Over(Tab);
        bool cycle = Switch(toggle, next);
        if (!Enabled) Release();
        else if (!captured)
        {
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
            captured = true;
            capturedFrame = Time.frameCount;
        }
        return cycle;
    }

    internal void Release()
    {
        if (!captured) return;
        if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.None;
        captured = false;
    }

    // Mouse.delta already sums motion for the frame. Ignore the warp to the
    // centre on capture and on return from a menu.
    Vector2 Delta(Mouse mouse) => captured && Time.frameCount != capturedFrame
        ? mouse.delta.ReadValue() * (.0012f * Percent) : Vector2.zero;

    internal bool Aim(Mouse mouse, ref float heading, float home)
    {
        if (mouse.middleButton.wasPressedThisFrame)
        {
            pitch = 0;
            fov = DefaultFov;
            heading = home;
            return true;
        }
        var motion = Delta(mouse);
        pitch = Clamp(pitch - motion.y, -85, 85);
        heading = Repeat(heading + motion.x, 360);
        float scroll = mouse.scroll.ReadValue().y;
        if (Abs(scroll) >= 100) scroll /= 120;
        fov = Clamp(fov - 3 * scroll, 40, 90);
        return motion.x != 0;
    }

    internal Vector2 Orbit(Mouse mouse, float horizontal, float vertical)
    {
        if (Enabled) return Delta(mouse);
        if (!mouse.rightButton.isPressed) return Vector2.zero;
        float scale = TouchDeck.Enabled ? 1 : Percent * .01f;
        return Vector2.Scale(mouse.delta.ReadValue(), new Vector2(horizontal, vertical)) *
            (scale * 720 / Max(Screen.height, 320));
    }

    internal static void ClearHighlights()
    {
        Shader.SetGlobalVector("_Reader", Vector4.zero);
        Shader.SetGlobalVector("_Friend", Vector4.zero);
    }

    internal void Frame(Camera camera, bool onFoot, Vector3 feet, float heading)
    {
        bool first = Enabled && onFoot;
        if (first && !AtEye)
        {
            previousFov = camera.fieldOfView;
            previousNear = camera.nearClipPlane;
        }
        if (first)
        {
            camera.orthographic = false;
            camera.fieldOfView = fov;
            camera.nearClipPlane = .04f;
            camera.transform.SetPositionAndRotation(feet + Vector3.up * 1.06f, Quaternion.Euler(pitch, heading, 0));
        }
        else if (AtEye)
        {
            camera.fieldOfView = previousFov;
            camera.nearClipPlane = previousNear;
        }
        AtEye = first;
    }
}
