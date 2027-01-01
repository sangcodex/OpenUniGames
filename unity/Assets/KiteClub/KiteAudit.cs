#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;

public static class KiteAudit
{
    static void Require(bool result, string name)
    {
        if (!result) throw new InvalidOperationException("Kite check failed: " + name);
    }

    public static void Check()
    {
        if (!LocalRecords.Prefix.StartsWith("Foldbook.QA.OCCheck", StringComparison.Ordinal) ||
            System.IO.Directory.Exists(LocalRecords.Root)) throw new InvalidOperationException("Use a fresh OCCheck profile");
        var words = KiteWords.Read();
        foreach (var scene in CampusDoor.Scenes)
            Require(words.Memory(scene) != words.walk[2], "postmark " + scene);
        CheckLoops();
        CheckTraces();
        CheckWalk();
        CheckFolds();
        CheckCuts();
        Debug.Log("KITE verified loops, pairs, clouds, folds, undo, hints and pattern storage");
    }

    static void CheckLoops()
    {
        LoopMail.Result Fly(int round, Vector2 center, float width, float height, float sign, int hz, float stop = 1)
        {
            var game = new LoopMail();
            game.Start(round);
            var dt = 1f / hz;
            Vector2 Point(float u) => center + new Vector2(Cos(u * PI * 2) * width, Sin(u * PI * 2) * height * sign);
            for (int i = 0; i < hz; i++) game.Step(default, Point(0), true, dt);
            for (int i = 1; i <= 3 * hz * stop; i++)
            {
                var r = game.Step(default, Point(i * dt / 3), false, dt);
                if (r != LoopMail.Result.None) return r;
            }
            return LoopMail.Result.None;
        }
        var middle = new Vector2(640, 362);
        foreach (int hz in new[] { 30, 60, 120 })
        {
            Require(Fly(0, middle, 131, 93, 1, hz) == LoopMail.Result.Complete, "loop " + hz);
            Require(Fly(0, middle, 131, 93, -1, hz, .974f) == LoopMail.Result.Complete, "near close");
            Require(Fly(0, middle, 131, 93, 1, hz, .9f) == LoopMail.Result.None, "open line");
            Require(Fly(1, middle, 186, 115, -1, hz) == LoopMail.Result.Complete, "pair");
            Require(Fly(1, new Vector2(525, 362), 80, 86, 1, hz) == LoopMail.Result.Apart, "single");
            Require(Fly(2, middle, 260, 120, 1, hz) == LoopMail.Result.Ink, "cloud");
            Require(Fly(0, new Vector2(330, 374), 95, 87, -1, hz) == LoopMail.Result.Empty, "empty");
        }
        var game = new LoopMail();
        Require(game.Step(default, Vector2.up, false, 0) == LoopMail.Result.None, "no zero-time movement");
        foreach (var (dir, frames) in new[]{ (Vector2.up, 10), (Vector2.right, 33), (Vector2.down, 20),
            (Vector2.left, 33), (Vector2.up, 12) })
            for (int i = 0; i < frames; ++i) game.Step(dir, null, false, 1f / 30);
        Require(game.Waiting && game.Sent == 1 && game.Delivered(0), "keyboard square");
        var guided = new LoopMail();
        foreach (var (dir, frames) in new[] { (Vector2.up, 10), (Vector2.right, 36), (Vector2.down, 22),
            (Vector2.left, 39), (Vector2.up, 15) })
            for (int i = 0; i < frames; ++i) guided.Step(dir, null, false, 1f / 30);
        Require(guided.Sent == 1, "keyboard catches the covered knot");
        foreach (int hz in new[] { 30, 60, 120 })
        {
            var coast = new LoopMail();
            foreach (var (dir, frames) in new[] { (Vector2.up, 10), (Vector2.right, 33), (Vector2.down, 21),
                (Vector2.left, 36), (Vector2.up, 11) })
            {
                for (int i = 0; i < frames * hz / 30; ++i) coast.Step(dir, null, false, 1f / hz);
                for (int i = 0; i < hz / 3; ++i) coast.Step(default, null, false, 1f / hz);
            }
            Require(coast.Sent == 1, "coast to the knot " + hz);
        }
        game.Start(3);
        for (int n = 0; n < 3; ++n)
        {
            var letter = game.Letter(n);
            for (int i = 0; i <= 18; ++i)
            {
                float a = i * PI / 9;
                var point = letter + 76 * new Vector2(Cos(a), Sin(a));
                game.Step(default, point, i == 0, 1f / 30);
            }
            Require(game.Delivered(n) && game.Sent == n + 2, "night post " + n);
        }
        Require(game.Waiting, "three separate night letters");
        var track = new LoopMail();
        for (int i = 0; i < 1000; i++)
            Require(track.Step(i % 120 < 60 ? Vector2.right : Vector2.left, null, false, 1f / 60) == LoopMail.Result.None,
                "backtracking");
        Require(track.Trail.Count <= 248, "bounded tail");
    }

    static void CheckTraces()
    {
        var path = new WindTrace(.12f, .6f, 2.2f);
        Vector3 high = Vector3.forward * 2;
        var corner = new Vector3(3, 3);
        path.Reset(default);
        Require(!path.Add(Vector3.up * 11) && !path.Add(new Vector3(.35f, 11)) &&
            !path.Add(new Vector3(.35f, 0)), "a narrow return is not a loop");
        path.Reset(default);
        path.Add(Vector3.up * 3);
        path.Add(corner);
        path.Add(Vector3.right * 3 + high);
        Require(!path.Add(high), "crossing on different levels");
        path.Reset(default);
        path.Add(Vector3.up * 3);
        path.Add(corner);
        path.Add(Vector3.right * 3);
        Require(path.Add(Vector3.right * .4f) && path.Contains(new Vector2(1, 1)) &&
            !path.Contains(new Vector2(4, 3)), "close a walk and identify the inside");
        Require(path.Loop[0] == path.Loop[^1] && path.Trail.Count == 1, "one closed path");
        path.Reset(default);
        for (int i = 0; i < 1000; i++) path.Add(Vector3.right * i * .16f);
        Require(path.Trail.Count <= WindTrace.Capacity, "bounded campus trail");
    }

    static void CheckWalk()
    {
        var game = new WindWalk();
        Vector3 foot = default;
        int rings = 0;
        void Go(Vector3 to)
        {
            while ((foot - to).sqrMagnitude > .0001f)
            {
                foot = Vector3.MoveTowards(foot, to, .17f);
                if (game.Step(foot, 0, .033f) == WindWalk.Beat.Circle) rings++;
            }
        }
        game.Step(foot, 0, 0);
        Go(new Vector3(3, 0, 0));
        Go(new Vector3(3, 0, 3));
        Go(new Vector3(0, 0, 3));
        Go(default);
        Require(rings == 1 && game.Direction == 1, "a square wakes three swifts");
        Go(new Vector3(1.5f, 0, 1.5f));
        Require(game.Step(foot, .2f, .03f) == WindWalk.Beat.Turn && game.Direction == -1, "jump turns the loop");
        for (int i = 0; i < 20; i++) Require(game.Step(foot, .2f, .03f) == WindWalk.Beat.None, "one turn per jump");
        game.Step(foot, 0, .03f);
        Require(game.Step(foot, .2f, .03f) == WindWalk.Beat.Turn && game.Direction == 1, "second jump turns back");
        game.Step(foot * 10, .2f, .03f);
        Require(game.TimeLeft == 0 && game.Paper.Trail.Count == 1, "no line after relocation");
    }

    static void CheckFolds()
    {
        var fold = new InkFold();
        string[] solutions = { "D", "AW", "AWS", "WDA", "DAWS", "AWDAS", "ASWDS", "AWDASW" };
        int rejected = 0;
        for (int i = 0; i < solutions.Length; i++)
        {
            fold.Open(i);
            foreach (var key in solutions[i])
            {
                for (int d = 0; d < 4; d++)
                {
                    var before = fold.Stamps;
                    if (fold.Press(d) is InkFold.Move.Transfer or InkFold.Move.Solved) Require(fold.Undo(), "rewind");
                    else rejected++;
                    Require(fold.Stamps == before, "no partial move");
                }
                fold.Press("AWDS".IndexOf(key));
            }
            Require(fold.Done, "solution " + i);
            string cut = fold.Stencil();
            Require(cut.Length == KitePattern.Slots && cut != new string('0', KitePattern.Slots), "transfer page " + i);
            fold.Open(i);
            for (int j = 0; j < solutions[i].Length; ++j)
            {
                var d = fold.Hint();
                Require(!fold.Done && d >= 0, "shortest path " + i);
                fold.Press(d);
            }
            Require(fold.Done, "hint reaches the seal");
        }
        Require(rejected > 0, "blocked folds");
    }

    static void CheckCuts()
    {
        var craft = new KiteCraft();
        string first = craft.Print.cuts;
        Require(KitePattern.Slot(0, 0) == 0 && KitePattern.Slot(0, 4) == 14 && KitePattern.Slot(3, 2) == -1, "margin");
        craft.Cut(0, 3);
        Require(craft.Print.cuts[0] == '3' && craft.Undo() && craft.Print.cuts == first, "undo");
        craft.StartStroke();
        for (int i = 0; i < KitePattern.Slots; ++i) craft.Cut(i, 3, true);
        Require(craft.UndoCount == 1 && craft.Undo() && craft.Print.cuts == first, "one drag, one undo");
        craft.Change(new string('2', KitePattern.Slots), 3);
        Require(craft.Save(true), "attach");
        var again = new KiteCraft();
        Require(again.Print.carried && again.Print.cuts == craft.Print.cuts && again.Print.color == 3, "reload");
        LocalRecords.SetString(LocalRecords.Prefix + "Foldbook.KiteClub.1", "{}");
        LocalRecords.Save();
        var broken = new KiteCraft();
        Require(broken.SaveFailed && !broken.Save(false), "preserve invalid save");
    }
}
#endif
