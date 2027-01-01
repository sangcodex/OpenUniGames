using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;
using static Paper;

internal sealed partial class KiteClub
{
    const float Radius = 210, OriginX = 373, OriginY = 353, Unit = Radius / KitePattern.Grid;
    static readonly Rect UndoCut = new(744, 400, 126, 46), Example = new(883, 400, 136, 46),
        Repair = new(1032, 400, 134, 46), TryIt = new(744, 486, 151, 53), Carry = new(907, 486, 259, 53),
        Stow = new(990, 558, 176, 42);
    static Rect ColorChip(int i) => new(754 + i * 86, 186, 56, 65);
    static Rect Tool(int i) => new(744 + i * 108, 309, 98, 50);
    static readonly string[] Patterns = { "010001020000101", "032301010120201", "000031003220310", "300012130013210" };
    Transform shop, sample;
    int brush = 1, template, col = 1, row = 1;
    bool changed, painting, cursorKeys;
    float snipTime;
    Vector2 lastPoint;

    void BuildWorkshop()
    {
        shop = Group(table, title: "Four folds");
        var tools = stock.Stamp(shop, "Scissors and offcuts", 104, -515, 42);
        tools.Cut("A56543", 0, 1, 12, -3, 47, 0, 84, 115);
        tools.Cut("FBD260", 2, 1, 10, 0, 46, 4, 82, 117);
        foreach (int s in new[] { -1, 1 })
        {
            tools.Oval("AD4734", 41 + s * 18, -51, 22, 26, 6, 18);
            tools.Oval("FFE9C4", 41 + s * 18, -51, 13, 17, 8, 18);
            tools.Cut(Blue, 10, 1, 41 + s * 22, -34, 41 + s * 11, -33, 41 - s * 25, 72);
            tools.Cut("CBD6CD", 11, 1, 41 + s * 14, -14, 41, 1, 41 - s * 25, 72);
        }
        tools.Oval("915638", 41, 4, 8, 8, 13, 16);
        tools.Oval(Paper.Gold, 41, 4, 5, 5, 14, 16);
        for (int i = 0; i < 7; ++i)
        {
            string color = KiteSail.Primary[i % KitePattern.Colors];
            float x = 423 + 79 * Sin(i * 7.47f), y = 210 + 98 * Cos(i * 4.61f);
            if ((i & 1) == 0) tools.Oval(color, x, y, 9, 9, 14, 9);
            else tools.Cut(color, 14, 1, x, y - 13, x - 12, y, x, y + 13, x + 12, y);
        }
        tools.Seal();
        sample = print.Mount(shop, stock.stock, 30);
        sample.localPosition = V(OriginX, -OriginY, -134);
        sample.localScale = Vector3.one * Radius;
    }

    void PoseWorkshop()
    {
        UpdateSail();
        float pop = reduced ? 0 : Max(0, snipTime - clock) * 4;
        sample.localRotation = Quaternion.Euler(-6 * pop, 8 * pop, 0);
    }

    static int HitPaper(Vector2 p, out int x, out int y)
    {
        float height = p.y < OriginY ? KiteSail.Top : KiteSail.Bottom;
        x = FloorToInt(Abs(p.x - OriginX) / Unit);
        y = FloorToInt(Abs(p.y - OriginY) / (Unit * height));
        return KitePattern.Slot(x, y);
    }

    bool Save(bool carry)
    {
        if (!craft.Save(carry)) { Tell(w.failed); return false; }
        changed = false;
        Tell(w.save);
        return true;
    }

    bool Cut(Keyboard k, bool down)
    {
        if (ui.Hit(Carry) || Press(k, Key.Enter))
            return Save(true);
        if (ui.Hit(Stow) && craft.Print.carried && notice <= 0) return Save(false);
        if (ui.Hit(TryIt))
        {
            page();
            Select(0);
            return false;
        }
        int old = craft.Version;
        int direction = Arrow(k);
        if (direction >= 0)
        {
            int x = col + (direction == 0 ? -1 : direction == 2 ? 1 : 0);
            int y = row + (direction == 1 ? 1 : direction == 3 ? -1 : 0);
            if (KitePattern.Slot(x, y) >= 0) { col = x; row = y; }
            cursorKeys = true;
        }
        if (ui.Hit(UndoCut) || Press(k, Key.Z)) craft.Undo();
        else if (ui.Hit(Example) || Press(k, Key.R))
        {
            template = (template + 1) % Patterns.Length;
            craft.Change(Patterns[template], craft.Print.color);
        }
        else if (ui.Hit(Repair)) craft.Change(new string('0', KitePattern.Slots), craft.Print.color);
        else if (Press(k, Key.C)) craft.Change(craft.Print.cuts, (craft.Print.color + 1) % KitePattern.Colors);
        else if (Press(k, Key.X)) brush = (brush + 1) % 4;
        else if (Press(k, Key.Space))
        {
            cursorKeys = true;
            craft.Cut(KitePattern.Slot(col, row), brush);
        }
        for (int i = 0; i < 4; i++) if (ui.Hit(Tool(i))) brush = (i + 1) % 4;
        for (int i = 0; i < KitePattern.Colors; i++) if (ui.Hit(ColorChip(i))) craft.Change(craft.Print.cuts, i);
        if (down)
        {
            cursorKeys = false;
            painting = HitPaper(ui.Press, out _, out _) >= 0;
            if (!painting)
            {
                var local = ui.Press - new Vector2(OriginX, OriginY);
                float edge = Abs(local.x) + Abs(local.y) / (local.y < 0 ? KiteSail.Top : KiteSail.Bottom);
                if (edge <= Radius) Tell(w.rim);
            }
            lastPoint = ui.Press;
            craft.StartStroke();
        }
        if (painting)
        {
            int steps = Clamp(CeilToInt(Vector2.Distance(lastPoint, ui.Cursor) / (Unit * .4f)), 1, 110);
            for (int i = down ? 0 : 1; i <= steps; ++i)
            {
                int spot = HitPaper(Vector2.Lerp(lastPoint, ui.Cursor, i / (float)steps), out int x, out int y);
                if (spot < 0) continue;
                craft.Cut(spot, brush, true);
                col = x;
                row = y;
            }
            lastPoint = ui.Cursor;
            painting = ui.Held;
        }
        if (craft.Version != old)
        {
            changed = true;
            if (snipTime - clock < .17f) fold();
            snipTime = clock + .24f;
            notice = 0;
        }
        PoseWorkshop();
        return false;
    }

    void DrawShop()
    {
        int spot = cursorKeys ? KitePattern.Slot(col, row) : HitPaper(ui.Cursor, out _, out _);
        for (int y = 0; y < 5; y++)
        for (int x = 0; x + y < 5; x++)
        {
            int slot = KitePattern.Slot(x, y);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                var p = new Vector2(OriginX + (x + .5f) * Unit * sx,
                    OriginY + (y + .5f) * Unit * (sy > 0 ? KiteSail.Bottom : -KiteSail.Top));
                if (spot == slot)
                {
                    ui.Dot(p, 12, Alpha(PaperWhite, .8f));
                    ui.Dot(p, 6, brush == 0 ? Seal : Navy);
                }
                else if (craft.Print.cuts[slot] == '0') ui.Dot(p, 2.2f, Alpha(PaperWhite, .68f));
            }
        }
        ui.Text(w.dye + (TouchDeck.Enabled ? "" : "   C"), new Rect(744, 135, 228, 42), 22, Navy, TextAnchor.MiddleLeft);
        for (int i = 0; i < KitePattern.Colors; ++i)
        {
            var chip = ColorChip(i);
            if (craft.Print.color == i || ui.Over(chip)) ui.Dot(chip.center, 30, Navy);
            ui.Dot(chip.center, 27, PaperWhite);
            ui.Dot(chip.center, 23, Dye(KiteSail.Primary[i]));
            if (craft.Print.color != i) continue;
            ui.Stroke(chip.center + new Vector2(-10, 0), chip.center + new Vector2(-3, 7), 4, PaperWhite);
            ui.Stroke(chip.center + new Vector2(-3, 7), chip.center + new Vector2(11, -7), 4, PaperWhite);
        }
        ui.Text(w.tools + (TouchDeck.Enabled ? "" : "   X"), new Rect(744, 261, 300, 42), 22, Navy, TextAnchor.MiddleLeft);
        for (int i = 0; i < 4; i++) Tile(Tool(i), w.punches[i], (i + 1) % 4 == brush);
        ui.Box(new Rect(744, 380, 422, 2), Fawn);
        Tile(UndoCut, w.undo + (TouchDeck.Enabled ? "" : "  Z"));
        Tile(Example, w.template + (TouchDeck.Enabled ? "" : "  R"));
        Tile(Repair, w.repair);
        Tile(TryIt, w.tryIt);
        Tile(Carry, w.show + (TouchDeck.Enabled ? "" : "  Enter"), true);
        if (craft.Print.carried && !craft.SaveFailed && notice <= 0) Tile(Stow, w.stow, false, 16);
        if (craft.SaveFailed || notice > 0 || craft.Print.carried)
            ui.Text(craft.SaveFailed ? w.failed : notice > 0 ? message : w.worn, new Rect(744, 557, 414, 43),
                17, craft.SaveFailed ? Seal : ExploreJournal.Teal, TextAnchor.MiddleLeft);
        ui.Text(TouchDeck.Enabled ? w.cutTouch : w.cutKeys, new Rect(160, 664, 960, 48), 18, PaperWhite);
    }
}
