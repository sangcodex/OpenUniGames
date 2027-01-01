using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;
using static ExploreJournal;

internal sealed partial class KiteClub
{
    static readonly Rect Clear = new(30, 643, 135, 48), Wind = new(177, 643, 145, 48), ToShop = new(1068, 643, 182, 48);
    readonly Transform[] skies = new Transform[4], envelopes = new Transform[3], clouds = new Transform[6];
    readonly Transform[,] wings = new Transform[3, 2];
    readonly Transform[] streamers = new Transform[5], scraps = new Transform[16];
    Transform sky, glider, inkCloud, guide, knot;
    LineRenderer thread, border, closed;
    bool drawing;
    int wind = -1;

    LineRenderer Line(string name, float width, string color, float z)
    {
        var item = Group(sky, 0, 0, -z, name);
        item.gameObject.layer = 30;
        var line = item.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = stock.stock;
        line.startColor = line.endColor = Dye(color);
        line.widthMultiplier = width;
        line.useWorldSpace = false;
        line.generateLightingData = true;
        line.numCornerVertices = 3;
        line.numCapVertices = 3;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return line;
    }

    void BuildSky()
    {
        sky = Group(stage, title: "Wind over the school");
        for (int i = 0; i < skies.Length; i++) skies[i] = Backdrop(i);
        CampusCuts();
        for (int i = 0; i < clouds.Length; i++)
        {
            var cloud = stock.Stamp(sky, "Paper vapour", 0, 0, 7 + i * .1f);
            Cloud(cloud, "93B5BF", 0);
            Cloud(cloud, i % 2 == 0 ? Cream : "FFECC9", 3);
            clouds[i] = cloud.Seal();
            clouds[i].localScale = Vector3.one * (.48f + i % 3 * .31f);
        }
        var obstacle = stock.Stamp(sky, "Ink stain", 0, 0, 93);
        Cloud(obstacle, "52314B", 0);
        Cloud(obstacle, "344263", 4);
        for (int i = -1; i <= 1; i++)
        {
            float x = i * 31;
            obstacle.Cut("315980", 9, 1, x, -19, x - 7, -32, x, -40, x + 7, -32);
            obstacle.Line("A0DBEC", x - 3, -32, x - 1, -35, 2, 11);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            obstacle.Oval(Cream, s * 16, 5, 5, 7, 10, 12);
            obstacle.Line("FF907C", s * 9, 11, s * 26, 17, 5, 11);
        }
        obstacle.Line(Cream, -6, -6, 6, -6, 2.2f, 12);
        inkCloud = obstacle.Seal();

        for (int i = 0; i < envelopes.Length; i++)
        {
            var letter = stock.Stamp(sky, "Letter in flight", 0, 0, 106);
            string hue = i == 1 ? "138C82" : i == 2 ? "67559E" : "D94031";
            letter.Rect("A4683F", -39, -29, 82, 54, 1);
            letter.Rect(Blue, -41, -26, 82, 54, 3);
            letter.Rect(Cream, -38, -23, 76, 48, 5);
            letter.Cut("F2C88F", 6, 1, -38, -23, 0, 6, 38, -23);
            letter.Cut("FFEED0", 7, 1, -38, 25, 38, 25, 0, -6);
            letter.Line(hue, -38, 24, 0, -6, 2, 8);
            letter.Line(hue, 38, 24, 0, -6, 2, 8);
            letter.Oval(hue, 0, -5, 11, 11, 10, 14);
            letter.Cut(Cream, 12, 1, -5, -3, -3, 0, 0, -2, 3, 0, 5, -3, 0, -10);
            envelopes[i] = letter.Seal();
            for (int j = 0; j < 2; j++)
            {
                int s = j * 2 - 1;
                var wing = stock.Stamp(envelopes[i], "Envelope wing", s * 38, 2, 0);
                wing.Cut(hue, 1, 2, 0, -12, s * 25, 0, s * 43, 36, 0, 17);
                wing.Cut("FFF8D8", 3, 1, 0, 1, s * 43, 36, 0, 18);
                wing.Cut("FFB341", 5, 1, s * 3, -7, s * 23, 1, s * 32, 18);
                wings[i, j] = wing.Seal();
            }
        }
        var ring = stock.Stamp(sky, "First lasso", 0, 0, 78);
        for (int i = 0; i < 34; i++)
        {
            float a = i * PI / 17;
            ring.Line("FFFCDA", 151 * Cos(a), 109 * Sin(a), 151 * Cos(a + .09f), 109 * Sin(a + .09f), 3, 1);
        }
        ring.Cut("FFFCDA", 2, 1, 10, 96, 29, 108, 8, 119);
        guide = ring.Seal();
        var pin = stock.Stamp(sky, "Beginning of the line", 0, 0, 157);
        pin.Oval(Blue, 0, 0, 10, 10, 0, 16);
        pin.Oval(Cream, 0, 0, 8, 8, 1, 16);
        pin.Oval(Red, 0, 0, 5, 5, 2, 12);
        knot = pin.Seal();
        border = Line("Cord edging", 8.1f, "9C3022", 152);
        thread = Line("Braided cord", 4.3f, "FFDC71", 154);
        closed = Line("Sealed circle", 5, Cream, 82);
        for (int i = 0; i < streamers.Length; i++)
        {
            var bow = stock.Stamp(sky, "Bow knot", 0, 0, 177);
            for (int s = -1; s <= 1; s += 2)
                bow.Cut(i % 2 == 0 ? Red : Paper.Gold, 2, 1, 0, 0, s * 14, 8, s * 12, -8);
            bow.Oval(Cream, 0, 0, 3, 3, 4, 8);
            streamers[i] = bow.Seal();
        }
        for (int i = 0; i < scraps.Length; ++i)
        {
            var chip = stock.Stamp(sky, "Seal confetti", 0, 0, 128);
            chip.ReverseInk = true;
            chip.Cut(i % 2 == 0 ? Paper.Gold : Cream, 0, .7f, 0, -8, -5, 0, 0, 8, 5, 0);
            scraps[i] = chip.Seal();
        }
        glider = print.Mount(sky, stock.stock, 30);
        glider.localScale = Vector3.one * 48;
    }

    static void Cloud(PopupStock.Cutouts cut, string color, float d)
    {
        float y = d * 1.5f;
        cut.Oval(color, -36, y + 3, 28, 18, d, 18);
        cut.Oval(color, -8, y + 14, 31, 29, d, 20);
        cut.Oval(color, 24, y + 9, 24, 23, d, 16);
        cut.Oval(color, 47, y - 1, 17, 14, d, 16);
        cut.Rect(color, -36, y - 15, 85, 20, d);
    }

    Transform Backdrop(int index)
    {
        string[] skyTop = { "55AAC4", "E99682", "6493AC", "203957" };
        string[] horizon = { "B7E1D7", "FFE0A6", "C6D7CE", "5E8299" };
        var bg = stock.Stamp(sky, "Season sky", 640, -360, -12);
        bg.Rect(horizon[index], -2250, -1400, 4500, 2800, 0);
        for (int i = 0; i < 17; i++)
        {
            Color color = Color.Lerp(Dye(skyTop[index]), Dye(horizon[index]), i / 16f);
            bg.Rect(ColorUtility.ToHtmlStringRGB(color), -2250, 280 - i * 30, 4500, i == 0 ? 1200 : 31, i * .2f + 1, .08f);
        }
        bg.Oval(index == 3 ? "FFF2C7" : "FFC35C", 388, 150, 77, 77, 7, 56);
        bg.Oval(index == 3 ? "FDF8D8" : "FFE181", 376, 157, 63, 63, 9, 48);
        if (index == 3) bg.Oval("2B4968", 351, 179, 55, 55, 11, 42);
        for (int i = 0; i < 34; i++)
        {
            float x = Repeat(i * 377, 1410) - 705, y = Repeat(i * 151, 375) - 115;
            float r = i % 3 + 2;
            bg.Cut(index == 3 ? "FFE4A4" : "FFF6D1", 10, .6f, x - r, y, x, y + r * 1.7f, x + r, y, x, y - r * 1.7f);
        }
        return bg.Seal();
    }

    void CampusCuts()
    {
        var town = stock.Stamp(sky, "Campus horizon", 640, -633, 22);
        for (int j = 0; j < 2; j++)
        for (int i = -7; i <= 7; i++)
        {
            float x = i * 235;
            float h = 165 - j * 51 + 35 * Sin(i * 15 + j);
            town.Cut(j == 0 ? "86BBAF" : "6DA18F", j * 3, 1, x - 272, 0, x - 132, h * .57f,
                x, h, x + 169, h * .52f, x + 267, -7);
        }
        for (int i = -13; i <= 13; i++)
        {
            float x = i * 107 + 12;
            float h = 28 + 64 * Abs(Sin(i * 7.54f));
            town.Rect("427E7B", x - 5, -60, 105, h + 63, 6);
            town.Rect(i % 2 == 0 ? "FFD9A0" : "F0B47A", x, -55, 95, h + 55, 7);
            town.Rect("A44833", x - 3, h, 102, 6, 9);
            for (int w = 0; w < 6; w++)
            for (int v = 0; v < 3 && 19 + v * 17 < h; v++)
                town.Rect((i + w + v) % 3 == 0 ? "FFE88E" : "406A7D", x + 6 + 15 * w, h - 17 - v * 17, 9, 10, 10);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * 462;
            town.Rect("994E3D", x - 48, 0, 96, 148, 12);
            town.Rect("FFEDBE", x - 43, 0, 86, 148, 13);
            town.Rect(Blue, x - 30, 0, 60, 91, 14);
            town.Cut("B54133", 16, 1, x - 65, 142, x, 196, x + 65, 142);
            town.Cut("EC7746", 17, 1, x - 65, 142, x, 196, x - 10, 142);
            town.Oval("9F5538", x, 116, 24, 24, 18);
            town.Oval(Cream, x, 116, 20, 20, 19);
            town.Line(Blue, x, 116, x - 9, 123, 3, 20);
            town.Line(Blue, x, 116, x + 6, 132, 2, 20);
            for (int i = 0; i < 8; i++)
                town.Rect("DEA963", x - 29 + 8 * i, 0, 2, 90, 21);
            for (int i = 0; i < 6; i++)
            {
                float tx = s * (239 + 83 * i);
                float h = 57 + 37 * Sin(i * 23);
                town.Rect("704533", tx - 4, -10, 8, h + 15, 23);
                town.Oval(i % 2 == 0 ? "236A60" : "4D9675", tx, h, 30, 41, 24, 12);
                town.Line("A7BF65", tx, h - 34, tx, h + 26, 2, 25);
            }
            town.Cut("CC603A", 27, 1, s * 24, 18, s * 201, 92, s * 36, 79);
            town.Cut(Cream, 29, 1, s * 25, 26, s * 199, 99, s * 36, 89);
            town.Line(Paper.Gold, s * 41, 61, s * 199, 96, 4, 30);
        }
        town.Rect("F9DDA4", -38, -12, 76, 96, 30);
        town.Cut("B93826", 31, 1, -18, 48, 0, 67, 18, 48, 0, 29);
        town.Rect("226C67", -2200, -1250, 4400, 1258, 32);
        town.Line("E6CA85", -2200, 7, 2200, 7, 5, 33);
        town.Seal();
    }

    void Fly(Keyboard k, bool down, float dt)
    {
        if (ui.Hit(ToShop)) { page(); Select(2); return; }
        if (ui.Hit(Wind) || Press(k, Key.R))
        {
            mail.Start(mail.Round + 1);
            drawing = false;
            page();
            PoseSky();
            return;
        }
        if (ui.Hit(Clear)) mail.ClearLine();
        var stick = new Vector2((Held(k, Key.RightArrow) || Held(k, Key.D) ? 1 : 0) -
                                (Held(k, Key.LeftArrow) || Held(k, Key.A) ? 1 : 0),
                                (Held(k, Key.DownArrow) || Held(k, Key.S) ? 1 : 0) -
                                (Held(k, Key.UpArrow) || Held(k, Key.W) ? 1 : 0));
        bool start = down && ui.Press.y is > 145 and < 625;
        if (mail.Waiting && (start || Arrow(k) >= 0)) mail.Start(mail.Round + 1);
        if (start)
        {
            drawing = true;
            mail.Begin(ui.Press);
        }
        var result = mail.Step(stick, drawing && (ui.Held || ui.Released) ? ui.Cursor : null, Held(k, Key.Space), dt);
        if (!ui.Held || mail.Waiting) drawing = false;
        if (result is LoopMail.Result.Posted or LoopMail.Result.Complete) post();
        else if (result != LoopMail.Result.None) fold();
        PoseSky();
    }

    readonly Vector3[] cord = new Vector3[WindTrace.Capacity + 8];

    void Trace(LineRenderer line, System.Collections.Generic.IReadOnlyList<Vector3> points)
    {
        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++) cord[i] = V(points[i].x, -points[i].y);
        line.SetPositions(cord);
    }

    void PoseSky()
    {
        if (wind != mail.Kind)
        {
            wind = mail.Kind;
            for (int i = 0; i < skies.Length; i++) skies[i].gameObject.SetActive(wind == i);
        }
        float t = reduced ? 0 : clock;
        for (int i = 0; i < clouds.Length; ++i)
        {
            float x = Repeat(175 + 283 * i + t * (7 + i), 1730) - 200;
            clouds[i].localPosition = V(x, -183 - i * 46 - 32 * Cos(i * 4), -8);
        }
        for (int i = 0; i < envelopes.Length; i++)
        {
            bool arriving = mail.Delivered(i);
            bool active = mail.Present(i) || arriving;
            var item = envelopes[i];
            if (item.gameObject.activeSelf != active) item.gameObject.SetActive(active);
            if (!active) continue;
            var p = mail.Letter(i);
            float u = arriving ? Clamp01((1.15f - mail.Flash) * 1.42f - i * .11f) : 0;
            if (arriving && !reduced)
            {
                p = Vector2.Lerp(p, new Vector2(132, 120), u * u);
                p.y -= (124 - 21 * i) * Sin(u * PI);
            }
            item.localScale = Vector3.one * SmoothStep(1, 0, u);
            item.localPosition = V(p.x, -p.y, -106);
            item.localRotation = Quaternion.Euler(0, 0, 7 * Sin(t * 2.4f + i) + u * 19);
            for (int j = 0; j < 2; j++)
                wings[i, j].localRotation = Quaternion.Euler(0, 0, (2 * j - 1) * 21 * Sin(t * 5 + i));
        }
        inkCloud.gameObject.SetActive(mail.Kind >= 2 && !mail.Waiting);
        inkCloud.localPosition = V(mail.Ink.x, -mail.Ink.y, -92);
        guide.gameObject.SetActive(mail.Kind == 0 && !mail.Waiting);
        guide.localPosition = V(mail.Letter(0).x, -mail.Letter(0).y, -78);
        guide.localScale = Vector3.one * (1 + .036f * Sin(t * 2));
        bool mark = mail.Trail.Count > 10;
        if (knot.gameObject.activeSelf != mark) knot.gameObject.SetActive(mark);
        if (mark)
        {
            var a = mail.Trail[0];
            knot.localPosition = V(a.x, -a.y, -157);
            knot.localScale = Vector3.one * (1 + .11f * Sin(t * 5));
        }
        Trace(border, mail.Trail);
        thread.positionCount = border.positionCount;
        thread.SetPositions(cord);
        closed.gameObject.SetActive(mail.Flash > 0);
        if (mail.Flash > 0)
        {
            bool good = mail.Feedback is LoopMail.Result.Posted or LoopMail.Result.Complete;
            closed.startColor = closed.endColor = Dye(good ? "FFF3A5" : "B73F45");
            closed.widthMultiplier = 7 * mail.Flash;
            Trace(closed, mail.Loop);
        }
        bool burst = !reduced && mail.Flash > .32f && mail.Feedback is LoopMail.Result.Posted or LoopMail.Result.Complete;
        for (int i = 0; i < scraps.Length; ++i)
        {
            var chip = scraps[i];
            if (burst != chip.gameObject.activeSelf) chip.gameObject.SetActive(burst);
            if (!burst) continue;
            var p = mail.Loop[i * (mail.Loop.Count - 1) / scraps.Length];
            float u = (1.15f - mail.Flash) / .83f;
            chip.localPosition = V(p.x + u * 35 * Cos(i * 8), -p.y + u * (143 + 48 * Sin(i * 3) - u * 158), -128);
            chip.localScale = Vector3.one * Sin(PI * u);
            chip.localRotation = Quaternion.Euler(412 * u, i * 80, i * 53 + 291 * u);
        }
        glider.localPosition = V(mail.Position.x, -mail.Position.y, -198);
        glider.localRotation = Quaternion.Euler(8 * Cos(t * 2), 7 * Sin(t * 2.6f), mail.Bank + Sin(t * 2) * 4);
        for (int i = 0; i < streamers.Length; i++)
        {
            var point = glider.localPosition + V(Sin(3 * t - i * .7f) * (i + 2) * 2 + mail.Bank * (i + 1) * .24f,
                -63 - 13 * i, 8);
            streamers[i].localPosition = point;
            streamers[i].localScale = Vector3.one * (.87f - .07f * i);
            streamers[i].localRotation = Quaternion.Euler(0, 0, 20 * Cos(4 * t - i));
        }
    }

    void DrawSky()
    {
        ui.Tab(new Rect(32, 100, 149, 46), PaperWhite);
        ui.Text(w.winds[mail.Kind], new Rect(32, 100, 65, 46), 17, ExploreJournal.Teal);
        ui.Text(w.post + " " + mail.Sent, new Rect(93, 100, 87, 46), 16, Rust);
        string text = mail.Waiting ? w.letters[mail.Kind] : mail.Flash > 0 ?
            w.reactions[(int)mail.Feedback - 1] : w.missions[mail.Kind];
        float width = Max(355, text.Length * 19 + 52);
        var label = new Rect(640 - width * .5f, 98, width, 49);
        ui.Box(label, mail.Waiting ? PaperWhite : Navy, card);
        ui.Text(text, label, 18, mail.Waiting ? Seal : PaperWhite);
        Tile(Clear, w.snip);
        Tile(Wind, w.newWind + (TouchDeck.Enabled ? "" : "  R"));
        Tile(ToShop, w.sketch);
        ui.Text(TouchDeck.Enabled ? w.flyTouch : w.flyKeys, new Rect(323, 641, 718, 52), 18, PaperWhite);
    }
}
