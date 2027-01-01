using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class InkFold
{
    const int N = 6;
    internal const int Side = N;
    internal enum Move { Transfer, Blank, Blocked, Solved }

    internal sealed class Sheet
    {
        internal readonly int[] Widths;
        internal readonly Vector3Int Start, Goals;
        internal readonly int[] Holes;

        internal Sheet(int[] widths, Vector3Int start, Vector3Int goals, params int[] holes)
        {
            Widths = widths;
            Start = start;
            Goals = goals;
            Holes = holes;
        }

        internal int Axis(int direction) => direction < 2 ? N - Widths[direction] : Widths[direction];

        internal bool Moves(int cell, int direction) =>
            (Coordinate(cell, direction) >= Axis(direction)) == (direction < 2);

        static int Coordinate(int cell, int d) => d % 2 == 0 ? cell % N : cell / N;

        internal Move Try(Vector3Int from, int direction, out Vector3Int next)
        {
            next = from;
            for (int i = 0; i < 3; ++i)
            {
                int p = from[i];
                if (p == Goals[i] || !Moves(p, direction)) continue;
                int delta = 2 * (Axis(direction) - Coordinate(p, direction)) - 1;
                next[i] = p + delta * (direction % 2 == 0 ? 1 : N);
                if (Array.IndexOf(Holes, next[i]) >= 0) return Move.Blocked;
            }
            if (next == from) return Move.Blank;
            if (next.x == next.y || next.z >= 0 && (next.x == next.z || next.y == next.z)) return Move.Blocked;
            return next == Goals ? Move.Solved : Move.Transfer;
        }
    }

    internal static readonly Sheet[] Book =
    {
        new(new[]{3,3,3,3}, new(25,-1,-1), new(28,-1,-1)),
        new(new[]{3,2,2,3}, new(35,-1,-1), new(12,-1,-1)),
        new(new[]{3,2,2,3}, new(35,-1,-1), new(18,-1,-1), 9,19),
        new(new[]{2,2,3,3}, new(24,0,-1), new(23,2,-1)),
        new(new[]{2,2,3,3}, new(29,30,-1), new(26,20,-1), 3,22),
        new(new[]{2,3,3,2}, new(7,35,-1), new(9,21,-1), 6,25,29),
        new(new[]{3,2,2,3}, new(24,10,4), new(21,7,20), 2,29),
        new(new[]{2,2,3,3}, new(35,1,18), new(21,15,20), 16,28,31)
    };

    readonly Stack<Vector3Int> history = new();
    internal int Index { get; private set; }
    internal Sheet Page => Book[Index];
    internal Vector3Int Stamps { get; private set; } = Book[0].Start;
    internal bool Done => Stamps == Page.Goals;
    internal int Turns => history.Count;

    internal void Open(int index)
    {
        Index = (index + Book.Length) % Book.Length;
        Stamps = Page.Start;
        history.Clear();
    }

    internal Move Press(int direction)
    {
        if (Done) return Move.Blank;
        var result = Page.Try(Stamps, direction, out var next);
        if (result is Move.Transfer or Move.Solved)
        {
            history.Push(Stamps);
            Stamps = next;
        }
        return result;
    }

    internal bool Undo()
    {
        if (history.Count == 0) return false;
        Stamps = history.Pop();
        return true;
    }

    internal string Stencil()
    {
        var panel = new string('0', KitePattern.Slots).ToCharArray();
        void Mark(Vector3Int stamps)
        {
            for (int i = 0; i < 3 && stamps[i] >= 0; ++i)
            {
                int x = stamps[i] % N, y = stamps[i] / N;
                if (x + y >= N) (x, y) = (N - 1 - y, N - 1 - x);
                if (x + y == N - 1) { if (x > y) x--; else y--; }
                panel[KitePattern.Slot(x, y)] = (char)('1' + i);
            }
        }
        Mark(Stamps);
        foreach (var stamps in history) Mark(stamps);
        return new string(panel);
    }

    internal int Hint()
    {
        var visited = new HashSet<Vector3Int> { Stamps };
        var queue = new Queue<(Vector3Int position, int first)>();
        queue.Enqueue((Stamps, -1));
        while (queue.Count > 0)
        {
            var (p, first) = queue.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                var step = Page.Try(p, d, out var next);
                var choice = first < 0 ? d : first;
                if (step == Move.Solved) return choice;
                if (step == Move.Transfer && visited.Add(next)) queue.Enqueue((next, choice));
            }
        }
        return -1;
    }
}
