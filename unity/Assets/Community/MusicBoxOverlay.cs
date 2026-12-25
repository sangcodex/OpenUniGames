using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;

// Stationery-styled IMGUI drawer for the 30-note punched paper strip music box.
// Toggleable via O key or the right-rail HUD tab with high-contrast stationery ink colors.
internal sealed class MusicBoxOverlay
{
    internal static readonly Rect HudTab = new(1060f, 214f, 196f, 44f);

    static readonly Rect PanelRect = new(106f, 52f, 1068f, 616f);
    static readonly Rect CloseRect = new(1028f, 74f, 120f, 40f);
    static readonly Rect StripCanvasRect = new(136f, 134f, 1008f, 92f);

    static readonly Rect PlayToggleRect = new(136f, 240f, 154f, 42f);
    static readonly Rect TempoSlowRect = new(308f, 240f, 84f, 42f);
    static readonly Rect TempoNormRect = new(398f, 240f, 84f, 42f);
    static readonly Rect TempoFastRect = new(488f, 240f, 84f, 42f);
    static readonly Rect VolDownRect = new(618f, 240f, 44f, 42f);
    static readonly Rect VolLabelRect = new(668f, 238f, 196f, 22f);
    static readonly Rect VolBarRect = new(668f, 264f, 196f, 16f);
    static readonly Rect VolHitRect = new(668f, 240f, 196f, 42f);
    static readonly Rect VolUpRect = new(870f, 240f, 44f, 42f);
    static readonly Rect PoolMeterRect = new(932f, 240f, 212f, 42f);

    static readonly Rect CampusArea = new(136f, 304f, 540f, 314f);
    static readonly Rect AmbientArea = new(698f, 304f, 446f, 314f);

    Texture2D bellIcon;
    string cachedHoleScene;
    int[] cachedSteps;
    int[] cachedTines;

    internal bool RequestOpen(ExploreJournal ui, Keyboard k, Mouse m)
    {
        if (k != null && k.oKey.wasPressedThisFrame) return true;
        return m != null && m.leftButton.wasPressedThisFrame && ui != null && !ui.Scenic && ui.Over(HudTab);
    }

    internal bool Input(ExploreJournal ui, Keyboard k, PaperMusicBox box)
    {
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame || k.oKey.wasPressedThisFrame) return true;
            if (box != null)
            {
                if (k.spaceKey.wasPressedThisFrame) box.SetPlaying(!box.Playing);
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)
                    StepMelody(box, -1);
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)
                    StepMelody(box, 1);
                if (k.minusKey.wasPressedThisFrame)
                    box.SetMasterVolume(box.Volume - 0.1f);
                if (k.equalsKey.wasPressedThisFrame)
                    box.SetMasterVolume(box.Volume + 0.1f);
            }
        }

        if (ui == null) return false;
        if (ui.Hit(CloseRect)) return true;
        if (box == null) return false;

        if (ui.Hit(PlayToggleRect)) box.SetPlaying(!box.Playing);
        if (ui.Hit(TempoSlowRect)) box.SetTempo(0.80f);
        if (ui.Hit(TempoNormRect)) box.SetTempo(1.00f);
        if (ui.Hit(TempoFastRect)) box.SetTempo(1.20f);
        if (ui.Hit(VolDownRect)) box.SetMasterVolume(box.Volume - 0.10f);
        if (ui.Hit(VolUpRect)) box.SetMasterVolume(box.Volume + 0.10f);

        if (ui.Hit(VolHitRect))
        {
            float ratio = Clamp01((ui.Cursor.x - VolBarRect.x) / VolBarRect.width);
            box.SetMasterVolume(ratio);
        }

        // 10-campus melody strip grid (2 columns x 5 rows)
        for (int i = 0; i < PaperMusicBox.SupportedScenes.Length; i++)
        {
            if (ui.Hit(CampusCell(i)))
            {
                box.SetMelody(PaperMusicBox.SupportedScenes[i]);
                if (!box.Playing) box.SetPlaying(true);
                break;
            }
        }

        // Ambient slot A & slot B (off + 6 procedural strips)
        if (ui.Hit(AmbientOffRect(0))) box.SetAmbient(0, -1);
        if (ui.Hit(AmbientOffRect(1))) box.SetAmbient(1, -1);
        for (int a = 0; a < PaperMusicBox.AmbientCount; a++)
        {
            if (ui.Hit(AmbientCell(0, a)))
            {
                int next = box.AmbientA == a ? -1 : a;
                box.SetAmbient(0, next);
                if (next >= 0 && !box.Playing) box.SetPlaying(true);
            }
            if (ui.Hit(AmbientCell(1, a)))
            {
                int next = box.AmbientB == a ? -1 : a;
                box.SetAmbient(1, next);
                if (next >= 0 && !box.Playing) box.SetPlaying(true);
            }
        }

        return false;
    }

    internal void DrawHud(ExploreJournal ui, PaperMusicBox box)
    {
        if (ui == null || ui.Scenic) return;
        if (!bellIcon) bellIcon = Resources.Load<Texture2D>("Stationery/Marks/Bell");
        var text = CraneMusicText.TryLoad();
        string label = text != null && !string.IsNullOrEmpty(text.musicBoxHud) ? text.musicBoxHud : "Music Box";
        ui.Tool(HudTab, bellIcon, label, "O");

        if (box != null && box.Playing)
        {
            float pulse = 0.55f + 0.45f * Sin(Time.unscaledTime * 5f);
            ui.Box(new Rect(HudTab.x, HudTab.y, 5f, HudTab.height), Alpha(Seal, pulse));
        }
    }

    internal void DrawOverlay(ExploreJournal ui, PaperMusicBox box)
    {
        if (ui == null) return;
        var text = CraneMusicText.TryLoad();
        if (!bellIcon) bellIcon = Resources.Load<Texture2D>("Stationery/Marks/Bell");

        ui.Dim();
        ui.Tab(PanelRect, PaperWhite);
        ui.Box(new Rect(PanelRect.x, PanelRect.y, PanelRect.width, 8f), Seal);

        if (bellIcon) ui.Box(new Rect(136f, 70f, 44f, 44f), Color.white, bellIcon);
        string title = text != null ? text.musicBoxTitle : "Paper Strip Music Box";
        string subtitle = text != null ? text.musicBoxSubtitle : "30-note steel comb and procedural campus ambience";
        ui.Text(title, new Rect(190f, 66f, 420f, 36f), 26, Navy, TextAnchor.MiddleLeft);
        ui.Text(subtitle, new Rect(190f, 100f, 620f, 22f), 14, Teal, TextAnchor.MiddleLeft);
        ui.Button(text != null ? text.btnCloseDrawer : "Close", CloseRect, false, 16);
        ui.Box(new Rect(136f, 124f, 1008f, 2f), Rule);

        DrawPunchedStrip(ui, box, text);
        DrawTransportBar(ui, box, text);
        DrawCampusList(ui, box, text);
        DrawAmbientColumn(ui, box, text);

        string hint = text != null ? text.stripHint : "Press O to toggle, Space to play or pause";
        ui.Text(hint, new Rect(136f, 628f, 1008f, 28f), 14, Rust, TextAnchor.MiddleCenter);
    }

    void DrawPunchedStrip(ExploreJournal ui, PaperMusicBox box, CraneMusicText text)
    {
        // Parchment band canvas
        ui.Box(StripCanvasRect, Wheat);
        ui.Box(new Rect(StripCanvasRect.x, StripCanvasRect.y, StripCanvasRect.width, 2f), Fawn);
        ui.Box(new Rect(StripCanvasRect.x, StripCanvasRect.yMax - 2f, StripCanvasRect.width, 2f), Fawn);

        // Horizontal stave lines below the title banner
        for (int line = 0; line < 4; line++)
        {
            float ly = StripCanvasRect.y + 34f + line * 14f;
            ui.Box(new Rect(StripCanvasRect.x + 8f, ly, StripCanvasRect.width - 16f, 1f), Alpha(Rust, 0.25f));
        }

        // Bottom sprocket guide holes
        float phase = box != null ? box.StripPhase : 0f;
        float stripW = StripCanvasRect.width - 24f;
        float sprocketSpacing = 28f;
        float sprocketOffset = (phase * stripW) % sprocketSpacing;
        for (float sx = StripCanvasRect.x + 16f + (sprocketSpacing - sprocketOffset); sx < StripCanvasRect.xMax - 12f; sx += sprocketSpacing)
            ui.Dot(new Vector2(sx, StripCanvasRect.yMax - 7f), 2.4f, Alpha(Navy, 0.35f));

        // Vertical steel comb playhead line
        float headX = StripCanvasRect.x + StripCanvasRect.width * 0.22f;
        ui.Box(new Rect(headX - 2f, StripCanvasRect.y + 28f, 4f, StripCanvasRect.height - 32f), Alpha(Seal, 0.80f));

        string activeScene = box != null ? box.CurrentMelodyScene : PaperMusicBox.SupportedScenes[0];
        EnsureHolesCached(activeScene);
        if (cachedSteps != null)
        {
            for (int i = 0; i < cachedSteps.Length; i++)
            {
                float normStep = cachedSteps[i] / (float)PaperMusicBox.StepCount;
                float rel = Repeat(normStep - phase + 0.22f, 1f);
                float hx = StripCanvasRect.x + 12f + rel * stripW;
                float hy = StripCanvasRect.yMax - 15f - (cachedTines[i] / (float)(PaperMusicBox.CombTineCount - 1)) * (StripCanvasRect.height - 48f);
                bool hitting = box != null && box.Playing && Abs(hx - headX) < 10f;
                ui.Dot(new Vector2(hx, hy), hitting ? 4.8f : 3.2f, hitting ? Seal : Navy);
            }
        }

        var stripMeta = text?.FindCampus(activeScene);
        string activeNote = stripMeta != null
            ? stripMeta.campusLabel + "  /  " + stripMeta.tuneTitle + "  -  " + stripMeta.tuneNote
            : activeScene;
        ui.Box(new Rect(StripCanvasRect.x + 10f, StripCanvasRect.y + 4f, StripCanvasRect.width - 20f, 22f), Alpha(PaperWhite, 0.84f));
        ui.Text(activeNote, new Rect(StripCanvasRect.x + 18f, StripCanvasRect.y + 4f, StripCanvasRect.width - 36f, 22f), 14, Ink, TextAnchor.MiddleLeft);
    }

    void DrawTransportBar(ExploreJournal ui, PaperMusicBox box, CraneMusicText text)
    {
        bool playing = box != null && box.Playing;
        float tempo = box != null ? box.Tempo : 1f;
        float vol = box != null ? box.Volume : 0.8f;

        string playLabel = playing
            ? (text != null ? text.btnPause : "Pause")
            : (text != null ? text.btnPlay : "Play");
        ui.Button(playLabel, PlayToggleRect, playing, 17);

        ui.Button((text != null ? text.tempoSlow : "Slow") + " 0.8x", TempoSlowRect, Abs(tempo - 0.80f) < 0.06f, 14);
        ui.Button((text != null ? text.tempoNormal : "1.0x"), TempoNormRect, Abs(tempo - 1.00f) < 0.06f, 14);
        ui.Button((text != null ? text.tempoFast : "Fast") + " 1.2x", TempoFastRect, Abs(tempo - 1.20f) < 0.06f, 14);

        ui.Button("-", VolDownRect, false, 18);
        string volText = (text != null ? text.labelVolume : "Vol") + " " + RoundToInt(vol * 100f) + "%";
        ui.Text(volText, VolLabelRect, 13, Navy, TextAnchor.MiddleCenter);
        ui.Box(VolBarRect, Rule);
        ui.Box(new Rect(VolBarRect.x, VolBarRect.y, VolBarRect.width * Clamp01(vol), VolBarRect.height), Teal);
        ui.Button("+", VolUpRect, false, 18);

        long bytes = box != null ? box.CurrentPcmBytes : 0L;
        float mb = bytes / (1024f * 1024f);
        float maxMb = PaperMusicBox.MaxPoolPcmBytes / (1024f * 1024f);
        ui.Box(PoolMeterRect, Wheat);
        string memTitle = (text != null ? text.labelPoolMemory : "PCM Pool") + " " + mb.ToString("0.00") + " / " + maxMb.ToString("0.00") + " MB";
        ui.Text(memTitle, PoolMeterRect, 13, Ink, TextAnchor.MiddleCenter);
    }

    void DrawCampusList(ExploreJournal ui, PaperMusicBox box, CraneMusicText text)
    {
        ui.Text(text != null ? text.labelMelodyList : "Campus Melody Strips", new Rect(CampusArea.x, CampusArea.y - 4f, CampusArea.width, 26f), 17, Navy, TextAnchor.MiddleLeft);
        string activeScene = box != null ? box.CurrentMelodyScene : PaperMusicBox.SupportedScenes[0];

        for (int i = 0; i < PaperMusicBox.SupportedScenes.Length; i++)
        {
            string scene = PaperMusicBox.SupportedScenes[i];
            bool selected = string.Equals(activeScene, scene, System.StringComparison.OrdinalIgnoreCase);
            Rect cell = CampusCell(i);
            var info = text?.FindCampus(scene);
            string label = info != null ? info.tuneTitle : scene;
            ui.Button(label, cell, selected, 14);
        }
    }

    void DrawAmbientColumn(ExploreJournal ui, PaperMusicBox box, CraneMusicText text)
    {
        int ambA = box != null ? box.AmbientA : -1;
        int ambB = box != null ? box.AmbientB : -1;

        DrawAmbientSlotGroup(ui, 0, ambA, text != null ? text.labelAmbientA : "Ambient A", text);
        DrawAmbientSlotGroup(ui, 1, ambB, text != null ? text.labelAmbientB : "Ambient B", text);
    }

    void DrawAmbientSlotGroup(ExploreJournal ui, int slot, int activeIndex, string heading, CraneMusicText text)
    {
        float topY = AmbientArea.y + slot * 162f;
        ui.Text(heading, new Rect(AmbientArea.x, topY - 4f, 240f, 26f), 17, Teal, TextAnchor.MiddleLeft);
        ui.Button(text != null ? text.labelAmbientOff : "Off", AmbientOffRect(slot), activeIndex < 0, 13);

        for (int a = 0; a < PaperMusicBox.AmbientCount; a++)
        {
            Rect cell = AmbientCell(slot, a);
            string label = text != null && text.ambients != null && a < text.ambients.Length
                ? text.ambients[a].title
                : "Ambient " + (a + 1);
            ui.Button(label, cell, activeIndex == a, 14);
        }
    }

    static Rect CampusCell(int index)
    {
        int col = index % 2;
        int row = index / 2;
        return new Rect(CampusArea.x + col * 274f, CampusArea.y + 28f + row * 56f, 266f, 48f);
    }

    static Rect AmbientOffRect(int slot)
    {
        float topY = AmbientArea.y + slot * 162f;
        return new Rect(AmbientArea.x + 318f, topY - 6f, 128f, 28f);
    }

    static Rect AmbientCell(int slot, int ambientIndex)
    {
        float topY = AmbientArea.y + slot * 162f + 28f;
        int col = ambientIndex % 2;
        int row = ambientIndex / 2;
        return new Rect(AmbientArea.x + col * 226f, topY + row * 40f, 220f, 34f);
    }

    void EnsureHolesCached(string scene)
    {
        if (string.Equals(cachedHoleScene, scene, System.StringComparison.Ordinal) && cachedSteps != null)
            return;
        cachedHoleScene = scene;
        PaperMusicBox.GetStripHoles(scene, out cachedSteps, out cachedTines);
    }

    static void StepMelody(PaperMusicBox box, int delta)
    {
        int count = PaperMusicBox.SupportedScenes.Length;
        int next = (PaperMusicBox.SceneIndex(box.CurrentMelodyScene) + delta + count) % count;
        box.SetMelody(PaperMusicBox.SupportedScenes[next]);
    }
}
