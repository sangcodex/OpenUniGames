using System;
using UnityEngine;

internal enum VisitingDuoKind
{
    None = 0,
    WeekendVisit = 1,
    YnuStars = 2
}

// Single-consumption scene handoff for visiting-campus duo modes.
// Launches through CampusMode.Explore so CampusServices.Parse keeps non-Xiasha Duo locks intact.
internal static class DuoLaunchBridge
{
    internal static VisitingDuoKind Pending { get; private set; }
    internal static ulong SessionSeed { get; private set; }

    internal static void Request(VisitingDuoKind kind, ulong seed = 0)
    {
        Pending = kind;
        SessionSeed = kind == VisitingDuoKind.None ? 0UL : seed;
    }

    internal static void Clear()
    {
        Pending = VisitingDuoKind.None;
        SessionSeed = 0UL;
    }

    // Consumed once in CampusVisit.Awake so ordinary single-player exploration is never affected.
    internal static VisitingDuoKind Consume(out ulong seed)
    {
        var kind = Pending;
        seed = SessionSeed;
        Pending = VisitingDuoKind.None;
        SessionSeed = 0UL;
        return kind;
    }

    internal static ulong GenerateSeed(string salt = null)
    {
        ulong value = (ulong)DateTime.UtcNow.Ticks ^ ((ulong)(uint)Environment.TickCount << 32) ^ 0x9E3779B97F4A7C15UL;
        if (!string.IsNullOrEmpty(salt))
        {
            for (int i = 0; i < salt.Length; i++)
            {
                value ^= salt[i];
                value *= 0x100000001B3UL;
            }
        }
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        value ^= value >> 31;
        return value == 0UL ? 0xD1B54A32D192ED03UL : value;
    }

    internal static bool LaunchCampus(string scene, VisitingDuoKind kind)
    {
        if (string.IsNullOrEmpty(scene) || kind == VisitingDuoKind.None) return false;
        CampusDoor.Open(CampusMode.Explore);
        int slot = -1;
        for (int i = 0; i < CampusServices.Count; i++)
        {
            if (string.Equals(CampusServices.At(i).scene, scene, StringComparison.Ordinal))
            {
                slot = i;
                break;
            }
        }
        if (slot < 0) return false;
        if (!CampusPackages.Ready(scene)) return false;
        if (!CampusServices.Select(slot) && !(slot == 0 && CampusServices.Select(0, true)))
            return false;

        ulong seed = kind == VisitingDuoKind.WeekendVisit ? GenerateSeed(scene) : 0UL;
        Request(kind, seed);
        CampusDoor.Enter(slot);
        return true;
    }
}
