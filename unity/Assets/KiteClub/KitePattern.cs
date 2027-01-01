using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
internal sealed class KitePattern
{
    internal const int Grid = 6, Slots = 15, Colors = 5;
    public int color;
    public string cuts;
    public bool carried;

    internal static int Slot(int x, int y)
    {
        if (x < 0 || y < 0 || x + y >= Grid - 1) return -1;
        return y * (Grid - 1) - y * (y - 1) / 2 + x;
    }

    internal static KitePattern Parse(string json)
    {
        var p = JsonUtility.FromJson<KitePattern>(json);
        if (p == null || p.color is < 0 or >= Colors || p.cuts?.Length != Slots)
            throw new InvalidDataException("Invalid kite stock");
        foreach (char c in p.cuts)
            if (c is < '0' or > '3') throw new InvalidDataException("Unknown paper cut");
        return p;
    }
}

internal sealed class KiteCraft
{
    static string Key => LocalRecords.Prefix + "Foldbook.KiteClub.1";
    readonly Stack<(string cuts, int dye)> undo = new();
    readonly bool damaged;
    int stroke;
    internal KitePattern Print { get; } = new() { cuts = "010001020000101" };
    internal int Version { get; private set; }
    internal int UndoCount => undo.Count;
    internal bool SaveFailed { get; private set; }

    internal KiteCraft()
    {
        try
        {
            var raw = LocalRecords.GetString(Key, null);
            if (raw != null) Print = KitePattern.Parse(raw);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            damaged = SaveFailed = true;
            Debug.LogWarning("Kite pattern unavailable: " + e.Message);
        }
    }

    internal void StartStroke() => stroke = Version;

    internal void Cut(int index, int tool, bool drag = false)
    {
        char shape = (char)('0' + tool);
        if (Print.cuts[index] == shape) return;
        var cells = Print.cuts.ToCharArray();
        cells[index] = shape;
        Change(new string(cells), Print.color, !drag || Version == stroke);
    }

    internal void Change(string cuts, int color, bool remember = true)
    {
        if (Print.cuts == cuts && Print.color == color) return;
        if (remember) undo.Push((Print.cuts, Print.color));
        Print.cuts = cuts;
        Print.color = color;
        Version++;
    }

    internal bool Undo()
    {
        if (undo.Count == 0) return false;
        (Print.cuts, Print.color) = undo.Pop();
        Version++;
        return true;
    }

    internal bool Save(bool carry)
    {
        if (damaged) return false;
        bool previous = Print.carried;
        Print.carried = carry;
        try
        {
            LocalRecords.SetString(Key, JsonUtility.ToJson(Print));
            LocalRecords.Save();
            SaveFailed = false;
            return true;
        }
        catch (PlayerPrefsException)
        {
            Print.carried = previous;
            SaveFailed = true;
            return false;
        }
    }
}
