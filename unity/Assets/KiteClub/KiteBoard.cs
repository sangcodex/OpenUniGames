using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;
using static Paper;

internal sealed partial class KiteClub
{
    const int Cell = 70;
    static readonly Vector2 Middle = new(390, 380);
    static readonly Rect BoardPaper = new(180, 170, 420, 420);
    static readonly Rect Previous = new(742, 507, 190, 50), Next = new(955, 507, 207, 50);
    static readonly Rect UndoStamp = new(742, 433, 132, 49), Restart = new(886, 433, 132, 49),
        ShowHint = new(1030, 433, 132, 49);
    static readonly Rect[] Edges = { new(54, 350, 102, 58), new(339, 99, 102, 52),
        new(624, 350, 102, 58), new(339, 610, 102, 52) };
    static readonly string[] Arrows = { "←", "↑", "→", "↓" };
    static readonly string[] Buttons = { "A", "W", "D", "S" };
    static readonly string[] Dyes = { "158E80", "DB4435", "B77613" };
    readonly Transform[] cells = new Transform[36], holes = new Transform[36];
    readonly Transform[] goals = new Transform[3], seals = new Transform[3], checks = new Transform[3];
    Transform board, sheet;
    int crease = -1, hint = -1, queued = -1;
    Vector3Int before;
    float turn;
    bool swiping;
    Vector2 swipe;

    void BuildDesk()
    {
        table = Group(stage, title: "Cutting mat");
        var mat = stock.Stamp(table, "Book cloth", 640, -360, -28);
        mat.Rect("236A68", -2400, -1400, 4800, 2800, 0);
        for (int i = -33; i <= 33; i++)
        {
            mat.Line("357D74", i * 42, -970, i * 42, 970, 1, 2);
            mat.Line("357D74", -1520, i * 42, 1520, i * 42, 1, 2);
        }
        mat.Rect("174B4E", -580, -318, 1166, 568, 5);
        mat.Rect("DBAF75", -587, -309, 1166, 568, 7, 6);
        mat.Rect("FFF1CB", -587, -303, 1166, 564, 9);
        mat.Rect("FFF9E6", -587, -297, 1166, 562, 11);
        for (int i = 0; i < 30; i++)
            mat.Rect("F3D8AF", -565, -270 + i * 18, 1125, .9f, 12, .1f);
        mat.Rect("C79065", 47, -296, 3, 558, 12);
        mat.Rect("F1D29C", 50, -296, 9, 558, 12);
        for (int i = 0; i < 14; ++i)
        {
            float y = -262 + 37 * i;
            mat.Oval("925A41", 30, y, 6, 6, 15, 12);
            mat.Oval("925A41", 72, y, 6, 6, 15, 12);
            mat.Rect("BF7C36", 27, y - 3, 47, 7, 16);
            mat.Rect("FFDB79", 27, y + 1, 47, 3, 17);
        }
        mat.Cut("E8BA75", 15, 1, 527, -296, 579, -242, 527, -242);
        mat.Seal();
    }

    static Vector3 Spot(int index) => V((index % 6 - 2.5f) * Cell, (2.5f - index / 6) * Cell);
    static Vector2 Pixel(int index)
    {
        var p = Spot(index);
        return Middle + new Vector2(p.x, -p.y);
    }

    void BuildBoard()
    {
        board = Group(table, title: "Stamp press");
        sheet = Group(board, Middle.x, -Middle.y, -42, "Creased page");
        var under = stock.Stamp(sheet, "Backing", 3, -6, -6);
        under.Rect("B99468", -216, -216, 432, 432, 0);
        under.Rect("E2BC84", -220, -213, 434, 435, 1);
        under.Seal();
        for (int i = 0; i < cells.Length; i++)
        {
            var tile = stock.Stamp(sheet, "Paper", 0, 0, 0);
            tile.Rect((i / 6 + i) % 2 == 0 ? "FFE9B4" : "FFF0CD", -34.5f, -34.5f, 69, 69, 0, .8f);
            tile.Oval("DDB97E", 0, 0, 2, 2, 1, 8);
            cells[i] = tile.Seal();
            var hole = stock.Stamp(cells[i], "Puncture", 0, 0, 3);
            hole.Oval("C09773", 0, 0, 25, 25, 0, 8);
            hole.Oval("244356", 1, -1, 22, 22, 2, 8);
            hole.Line("A9BEAC", -8, 8, 8, -8, 3, 4);
            hole.Line("A9BEAC", 8, 8, -8, -8, 3, 4);
            holes[i] = hole.Seal();
        }
        for (int i = 0; i < 3; ++i)
        {
            var target = stock.Stamp(sheet, "Address", 0, 0, 3);
            target.Oval(Cream, 0, 0, 30, 30, 0);
            for (int k = 0; k < 12; k++)
            {
                float t = k * PI / 6;
                target.Line(Dyes[i], 29 * Cos(t), 29 * Sin(t), 29 * Cos(t + .31f), 29 * Sin(t + .31f), 3.6f, 2);
            }
            Symbol(target, i, Dyes[i], .69f);
            goals[i] = target.Seal();
            var seal = stock.Stamp(sheet, "Wet ink", 0, 0, 12);
            seal.Oval("916748", 2, -4, 24, 24, 0);
            seal.Oval(Dyes[i], 0, 0, 24, 24, 2);
            Symbol(seal, i, Cream, 1);
            seals[i] = seal.Seal();
            var tick = stock.Stamp(seals[i], "Dry ink", 17, -16, 9);
            tick.Oval(Blue, 0, 0, 11, 11, 0, 12);
            tick.Line(Cream, -6, 0, -1, -4, 3, 2);
            tick.Line(Cream, -1, -4, 6, 5, 3, 2);
            checks[i] = tick.Seal();
        }
    }

    static void Symbol(PopupStock.Cutouts p, int id, string tint, float s)
    {
        if (id == 0)
        {
            p.Cut(tint, 6, 1, -17*s, 12*s, -3*s, 6*s, 0, -10*s);
            p.Cut(tint, 6, 1, 17*s, 12*s, 3*s, 6*s, 0, -10*s);
            p.Cut(tint, 7, 1, -7*s, -14*s, 0, 10*s, 7*s, -14*s, 0, -8*s);
        }
        if (id == 1)
        {
            p.Oval(tint, -7*s, 5*s, 8*s, 8*s, 6, 14);
            p.Oval(tint, 7*s, 5*s, 8*s, 8*s, 6, 14);
            p.Cut(tint, 6, 1, -14*s, 1*s, 0, 7*s, 14*s, 1*s, 0, -14*s);
        }
        if (id == 2)
        {
            var rim = new float[20];
            for (int k = 0; k < 10; k++)
            {
                float a = k * PI / 5, r = (k % 2 == 0 ? 17 : 8) * s;
                rim[k*2] = r * Sin(a);
                rim[k*2+1] = r * Cos(a);
            }
            p.Cut(tint, 6, 1, rim);
        }
    }

    void Fold(Keyboard k, bool down, float dt)
    {
        bool undo = ui.Hit(UndoStamp) || Press(k, Key.Z);
        int chapter = 0;
        if (ui.Hit(Next) || Press(k, Key.RightBracket) || (book.Done && crease < 0 && Press(k, Key.Enter))) chapter = 1;
        if (ui.Hit(Previous) || Press(k, Key.LeftBracket)) chapter = -1;
        if (chapter != 0 || ui.Hit(Restart) || Press(k, Key.R) || undo)
        {
            if (undo) book.Undo();
            else book.Open(book.Index + chapter);
            hint = crease = queued = -1;
            turn = notice = 0;
            swiping = false;
            page();
            PoseBoard();
            return;
        }
        int d = Arrow(k);
        for (int i = 0; i < 4; ++i) if (ui.Hit(Edges[i])) d = i;
        if (down && BoardPaper.Contains(ui.Press))
        {
            swiping = true;
            swipe = ui.Press;
        }
        if (swiping && !ui.Held)
        {
            var delta = ui.Cursor - swipe;
            if (delta.sqrMagnitude > 25 * 25)
                d = Abs(delta.x) > Abs(delta.y) ? delta.x < 0 ? 0 : 2 : delta.y < 0 ? 1 : 3;
            swiping = false;
        }
        if (crease >= 0)
        {
            if (d >= 0 && !book.Done) queued = d;
            turn += dt / (reduced ? .18f : .6f);
            if (turn < 1) { PoseBoard(); return; }
            turn = 0;
            crease = -1;
            if (book.Done) post();
            PoseBoard();
            d = queued;
            queued = -1;
        }
        if (book.Done)
        {
            if (ui.Hit(ShowHint) || Press(k, Key.F))
            {
                string cut = book.Stencil();
                if (cut != craft.Print.cuts)
                {
                    craft.Change(cut, craft.Print.color);
                    changed = true;
                }
                Select(2);
                Tell(w.copy, 2.6f);
                fold();
            }
            return;
        }
        if (ui.Hit(ShowHint) || Press(k, Key.H))
        {
            hint = book.Hint();
            Tell(hint < 0 ? w.stranded : w.hintMark);
            return;
        }
        if (d < 0) return;
        hint = -1;
        before = book.Stamps;
        var move = book.Press(d);
        if (move is InkFold.Move.Transfer or InkFold.Move.Solved)
        {
            fold();
            crease = d;
            turn = 0;
            notice = 0;
        }
        else Tell(move == InkFold.Move.Blocked ? w.blocked : w.blank);
    }

    void PoseBoard()
    {
        var layout = book.Page;
        int d = crease;
        float wave = turn < .5f ? turn * 2 : 2 - turn * 2;
        bool horizontal = d % 2 == 0;
        float axis = d < 0 ? 0 : (layout.Axis(d) - 3) * Cell;
        var line = horizontal ? V(axis) : V(0, -axis);
        float degrees = (d < 2 ? 1 : -1) * SmoothStep(0, 179.7f, wave);
        var rotation = Quaternion.AngleAxis(degrees, horizontal ? Vector3.up : Vector3.right);
        for (int i = 0; i < cells.Length; ++i)
        {
            bool moved = d >= 0 && layout.Moves(i, d);
            cells[i].localRotation = moved ? rotation : Quaternion.identity;
            cells[i].localPosition = moved ? line + rotation * (Spot(i) - line) + V(0, 0, -16 * wave) : Spot(i);
            bool hole = Array.IndexOf(layout.Holes, i) >= 0;
            if (hole != holes[i].gameObject.activeSelf) holes[i].gameObject.SetActive(hole);
        }
        for (int i = 0; i < 3; ++i)
        {
            bool active = layout.Goals[i] >= 0;
            goals[i].gameObject.SetActive(active);
            seals[i].gameObject.SetActive(active);
            if (!active) continue;
            goals[i].SetParent(cells[layout.Goals[i]], false);
            int id = d >= 0 && turn < .5f ? before[i] : book.Stamps[i];
            seals[i].SetParent(cells[id], false);
            checks[i].gameObject.SetActive(id == layout.Goals[i]);
        }
    }

    void DrawBoard()
    {
        int selected = hint;
        for (int i = 0; i < Edges.Length; i++)
        {
            if (ui.Over(Edges[i])) selected = i;
            var text = TouchDeck.Enabled ? Arrows[i] : Buttons[i] + "  " + Arrows[i];
            Tile(Edges[i], text, i == hint || i == crease, 22);
        }
        if (crease < 0 && !book.Done)
        {
            if (selected >= 0)
            {
                var flap = BoardPaper;
                float foldAt = book.Page.Axis(selected) * Cell;
                if (selected == 0) flap.xMin = BoardPaper.x + foldAt;
                if (selected == 1) flap.yMin = BoardPaper.y + foldAt;
                if (selected == 2) flap.xMax = BoardPaper.x + foldAt;
                if (selected == 3) flap.yMax = BoardPaper.y + foldAt;
                ui.Box(flap, Alpha(ExploreJournal.Teal, .1f));
            }
            for (int i = 0; i < 4; i++)
            {
                int axis = book.Page.Axis(i);
                if (i != selected && book.Page.Axis((i + 2) % 4) == axis && (i >= 2 || selected == i + 2))
                    continue;
                bool x = i % 2 == 0;
                float at = axis * Cell;
                for (int j = 0; j < 24; j++)
                {
                    var p = new Vector2(BoardPaper.x + (x ? at : j * 17.5f), BoardPaper.y + (x ? j * 17.5f : at));
                    ui.Stroke(p, p + (x ? Vector2.up : Vector2.right) * 10, i == selected ? 3 : 1.4f,
                        i == selected ? Seal : Alpha(Rust, .38f));
                }
            }
            if (selected >= 0 && book.Page.Try(book.Stamps, selected, out var next) is InkFold.Move.Transfer or InkFold.Move.Solved)
            {
                for (int i = 0; i < 3; ++i)
                {
                    if (next[i] == book.Stamps[i]) continue;
                    var goal = Pixel(next[i]);
                    ui.Dot(goal, 16, Alpha(Dye(Dyes[i]), .32f));
                    ui.Dot(goal, 6, Dye(Dyes[i]));
                }
            }
        }

        string index = (book.Index + 1).ToString("00") + "   /   " + InkFold.Book.Length.ToString("00");
        ui.Box(new Rect(745, 135, 135, 28), Color.white, tape);
        ui.Text(index, new Rect(744, 169, 175, 37), 17, Rust, TextAnchor.MiddleLeft);
        ui.Text(string.Format(w.turns, book.Turns), new Rect(955, 169, 208, 37), 17, ExploreJournal.Teal, TextAnchor.MiddleRight);
        ui.Text(w.titles[book.Index], new Rect(742, 207, 425, 53), 31, Navy, TextAnchor.MiddleLeft);
        ui.Box(new Rect(742, 273, 419, 2), Fawn);
        bool done = book.Done && crease < 0;
        ui.Text(done ? w.printed : w.ink, new Rect(745, 282, 419, 38), 19, done ? Seal : ExploreJournal.Teal, TextAnchor.MiddleLeft);
        string copy = notice > 0 ? message : done ? w.notes[book.Index] : w.rules[book.Index];
        ui.Text(copy, new Rect(746, 318, 421, 82), 19, notice > 0 ? Seal : Navy, TextAnchor.MiddleLeft);
        Tile(UndoStamp, w.undo + (TouchDeck.Enabled ? "" : "  Z"));
        Tile(Restart, w.again + (TouchDeck.Enabled ? "" : "  R"));
        if (done) Tile(ShowHint, w.print + (TouchDeck.Enabled ? "" : "  F"), true);
        else Tile(ShowHint, w.hint + (TouchDeck.Enabled ? "" : "  H"), hint >= 0);
        Tile(Previous, w.previous);
        Tile(Next, w.next + (done && !TouchDeck.Enabled ? "  Enter" : ""), done);
        ui.Text(TouchDeck.Enabled ? w.foldTouch : w.foldKeys, new Rect(676, 579, 544, 42), 16, Rust);
    }
}
