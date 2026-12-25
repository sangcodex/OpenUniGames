using System;
using UnityEngine;

// Values on disk and digit shortcuts both follow this order.
internal enum ExploreRide { Walk, Sword, Canopy, Crane, Plane, Skiff }

[Serializable]
internal sealed class ExplorePass
{
    public string heading, caption, call, back, guide, quick, rise, jump, nearWater, sheltered, indoors, meet,
        stowed, lastSteps, rim, bounce, detour, recover, skip, air, glide, water, ground, feet, landing,
        height, wait, track, disconnected, current,
        outside, oldPool, lake, tuanjie, zehu, gzic, qin, dongping, ducks, jieyang, dongfeng, flyover, donglu,
        mingde, yantaLake, swans, paddle, geese;
    public string[] places, prompts, boarding;

    internal static ExplorePass Read(CampusSheet sheet = null)
    {
        var t = JsonUtility.FromJson<ExplorePass>(Resources.Load<TextAsset>("PassageZh").text);
        if (t.places?.Length != 6 || t.prompts?.Length != 6 || t.boarding?.Length != 6 ||
            string.IsNullOrWhiteSpace(t.call) || string.IsNullOrWhiteSpace(t.indoors))
            throw new FormatException("Incomplete travel text.");
        if (sheet != null)
        {
            t.prompts[(int)ExploreRide.Sword] = t.outside;
            t.nearWater = t.prompts[(int)ExploreRide.Skiff] = sheet.name switch
            {
                CampusDoor.Jiaogong => t.oldPool,
                CampusDoor.GdutDxc => t.tuanjie,
                CampusDoor.YnuChenggong => t.zehu,
                CampusDoor.ScutGzic => t.gzic,
                CampusDoor.ScutDxc => t.qin,
                CampusDoor.GdutLongdong => t.dongping,
                CampusDoor.GdutJieyang => t.jieyang,
                CampusDoor.GdutDongfeng => t.dongfeng,
                CampusDoor.YnuDonglu => t.donglu,
                CampusDoor.XisuChangan => t.mingde,
                CampusDoor.XisuYanta => t.yantaLake,
                _ => string.IsNullOrEmpty(sheet.boatHint) ? t.lake : sheet.boatHint
            };
            if (sheet.name==CampusDoor.GdutDongfeng) t.prompts[(int)ExploreRide.Crane]=t.flyover;
            if (sheet.name==CampusDoor.YnuChenggong) t.geese=t.swans;
            if (sheet.name==CampusDoor.GdutLongdong) t.geese=t.ducks;
        }
        return t;
    }
}

[Serializable]
internal sealed class ExploreFlightPlan
{
    public float folded, height, ceiling, riser, fall, bank, shore, waterline, platform, approach, stow,
        chart, sweep, nearHeight, boost, cruise, aperture, far;
    public float[] speed, turn, radius, entrance, takeoff, zoom;

    internal static ExploreFlightPlan Read()
    {
        var t = JsonUtility.FromJson<ExploreFlightPlan>(Resources.Load<TextAsset>("PassageTuning").text);
        bool Valid(float[] row) => row?.Length == 6 && Array.TrueForAll(row, f => float.IsFinite(f) && f >= 0);
        if (!Valid(t.speed) || !Valid(t.turn) || !Valid(t.radius) || !Valid(t.entrance) ||
            !Valid(t.takeoff) || !Valid(t.zoom) || t.folded is < .33f or > .4f ||
            !(t.chart >= .15f && t.chart <= .7f && t.sweep > 0 && t.sweep <= t.chart &&
              t.stow > 0 && t.approach > 0 && t.bank > t.shore && t.shore > 0 && t.nearHeight > t.waterline &&
              t.waterline > 0 && t.riser > t.fall && t.fall > 0 && t.platform <= t.height &&
              t.cruise < t.height && t.height < t.ceiling && t.ceiling < t.far && t.boost >= 1 &&
              t.speed[3] < t.speed[1] && t.speed[1] < t.speed[4]))
            throw new FormatException("Invalid flight settings.");
        for (int i = 1; i < t.speed.Length; ++i)
            if (t.entrance[i] <= 0 || t.radius[i] < t.sweep || t.turn[i] <= 0 || t.zoom[i] <= 0 ||
                t.speed[i] <= 0 || t.takeoff[i] > t.ceiling)
                throw new FormatException("Invalid travel row " + i);
        return t;
    }
}
