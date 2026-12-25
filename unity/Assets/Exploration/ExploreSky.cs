using UnityEngine;
using static Paper;

// Keep these archive IDs in sync with MenuZh.day.
internal enum SkyTheme { Day, Sunset, BlueHour, Night, Aurora, Dawn }

internal static class ExploreSky
{
    internal const int Count = (int)SkyTheme.Dawn + 1;
    internal static SkyTheme Next(this SkyTheme theme) => (SkyTheme)(((int)theme + 1) % Count);
    internal static bool IsNight(this SkyTheme theme) => theme is SkyTheme.BlueHour or SkyTheme.Night or SkyTheme.Aurora;
    internal static string Label(this SkyTheme theme) => MenuText.Text.day[(int)theme];

    // Older saves carry only a night flag. Keep writing it for older readers too.
    internal static SkyTheme Restore(SkyTheme theme, bool night) =>
        (int)theme > 0 && (int)theme < Count ? theme : night ? SkyTheme.Night : SkyTheme.Day;

    internal readonly struct Palette
    {
        internal readonly Color high, middle, horizon, cloud, edge, lamp;
        internal readonly float evening, strength, elevation, bearing, radius, stars;

        internal Palette(string high, string middle, string horizon, string cloud, string edge,
            string lamp, float evening, float strength, float elevation, float bearing, float radius, float stars = 0)
        {
            this.high=Dye(high);
            this.middle=Dye(middle);
            this.horizon=Dye(horizon);
            this.cloud=Dye(cloud);
            this.edge=Dye(edge);
            this.lamp=Dye(lamp);
            this.evening=evening;
            this.strength=strength;
            this.elevation=elevation;
            this.bearing=bearing;
            this.radius=radius;
            this.stars=stars;
        }
    }

    static readonly Palette[] inks = {
        new("72bfde","a3def3","ffefd5","fffaf0","ffffff","ffebc8", 0,1,24,19,.055f),
        new("594684","f87c70","ffce76","ae516c","ffd287","ff9c52", .29f,1.09f,10,18,.084f),
        new("1a245f","7164b0","ffab99","433e86","eea3bb","d6c6ff", .73f,.69f,19,-17,.053f,.65f),
        new("101933","223c69","48618c","192d52","758fbc","a4c2ed", 1,.52f,21,17,.059f,1),
        new("111232","12345d","4dabb1","153553","59afa9","83efdc", .94f,.67f,21,-20,.038f,1),
        new("619acd","e1b6d7","fff1be","edafba","fff2d5","ffcc9e", .12f,.94f,13,-18,.065f)
    };

    internal static Palette Ink(this SkyTheme theme) => inks[(int)theme];

    internal static void Swatch(ExploreJournal ui, Rect rect, int index)
    {
        var ink=inks[index];
        float w=(rect.width-8)/3;
        ui.Box(new Rect(rect.x+4,rect.yMax-7,w,4),ink.high);
        ui.Box(new Rect(rect.x+4+w,rect.yMax-7,w,4),ink.middle);
        ui.Box(new Rect(rect.x+4+2*w,rect.yMax-7,w,4),ink.horizon);
    }

    // Retain each campus's original daylight, moonlight and seasonal colours.
    internal static void Apply(SkyTheme theme, Material sky, Light sun, float north, float cloud,
        Color high, Color horizon, float exposure)
    {
        var ink=theme.Ink();
        float azimuth=north+ink.bearing;
        if (theme is not (SkyTheme.Day or SkyTheme.Night))
        {
            high=Color.Lerp(ink.high,theme.IsNight()?Dye("30445d"):Dye("9eb0c0"),cloud*.82f);
            horizon=Color.Lerp(ink.horizon,theme.IsNight()?Dye("576c88"):Dye("bed2d7"),cloud*.82f);
            sun.transform.rotation=Quaternion.Euler(ink.elevation+16,azimuth+180,0);
            sun.color=Color.Lerp(ink.lamp,Dye("c7d8f1"),cloud*.55f);
            sun.intensity=exposure*ink.strength*(1-.27f*cloud);
        }
        var mid=theme==SkyTheme.Day?Color.Lerp(horizon,high,.63f):Color.Lerp(ink.middle,Color.Lerp(horizon,high,.5f),cloud);
        var dir=Quaternion.Euler(-ink.elevation,azimuth,0)*Vector3.forward;
        sky.SetColor("_High",high);
        sky.SetColor("_Horizon",horizon);
        sky.SetColor("_Middle",mid);
        sky.SetColor("_CloudInk",Color.Lerp(ink.cloud,high,cloud*.64f));
        sky.SetColor("_CloudEdge",Color.Lerp(ink.edge,horizon,cloud*.78f));
        sky.SetVector("_Orb",new Vector4(dir.x,dir.y,dir.z,ink.radius));
        sky.SetVector("_Features",new Vector4(ink.stars,theme==SkyTheme.BlueHour?1:0,theme==SkyTheme.Aurora?1:0,cloud));
        Shader.SetGlobalFloat("_Evening",ink.evening);
    }
}
