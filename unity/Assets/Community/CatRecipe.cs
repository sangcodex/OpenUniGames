using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

internal enum CatCoatPattern : byte
{
    Solid = 0,
    GingerWhiteBangs = 1,
    BlackWhiteBangs = 2,
    TuxedoSheriff = 3,
    CalicoPatchwork = 4,
    TortoiseshellGold = 5,
    MackerelTabby = 6,
    ClassicTabby = 7,
    SiameseToasted = 8,
    SaddleHeart = 9,
    CloudOverSnow = 10,
    ShadedEdge = 11
}

internal enum CatEarSwitch : byte
{
    IntactPointed = 0,
    LeftEarTippedTNR = 1,
    RightEarNotchedTNR = 2,
    FoldedTips = 3,
    AgedNotch = 4
}

internal enum CatTailStyle : byte
{
    LongStraight = 0,
    HalfBobbed = 1,
    BobbedKinkRight = 2,
    BobbedKinkLeft = 3,
    BunnyBob = 4,
    QuestionCurl = 5
}

internal enum CatTemperament : byte
{
    Greeter = 0,
    Listener = 1,
    CanteenRegular = 2,
    SunSleeper = 3
}

internal enum CatMascotStatus : byte
{
    Active = 0,
    Adopted = 1,
    ForeverOnPaper = 2
}

internal readonly struct CatVisualCore : IEquatable<CatVisualCore>
{
    internal const ulong ValidMask38 = (1UL << 38) - 1UL;
    internal const byte MaxPattern = (byte)CatCoatPattern.ShadedEdge;
    internal const byte MaxEar = (byte)CatEarSwitch.AgedNotch;
    internal const byte MaxTail = (byte)CatTailStyle.QuestionCurl;

    internal readonly ulong Packed38;

    internal byte BaseStock => (byte)(Packed38 & 0xFUL);
    internal CatCoatPattern Pattern => (CatCoatPattern)((Packed38 >> 4) & 0xFUL);
    internal byte SecondaryStock => (byte)((Packed38 >> 8) & 0x7UL);
    internal byte PawMask => (byte)((Packed38 >> 11) & 0xFUL);
    internal byte BibStyle => (byte)((Packed38 >> 15) & 0x3UL);
    internal byte PawPadInk => (byte)((Packed38 >> 17) & 0x1UL);
    internal byte EyeLeft => (byte)((Packed38 >> 18) & 0x3UL);
    internal byte EyeRight => (byte)((Packed38 >> 20) & 0x3UL);
    internal byte EyeShape => (byte)((Packed38 >> 22) & 0x3UL);
    internal byte NoseInk => (byte)((Packed38 >> 24) & 0x1UL);
    internal byte BeautyMark => (byte)((Packed38 >> 25) & 0x3UL);
    internal CatEarSwitch Ear => (CatEarSwitch)((Packed38 >> 27) & 0x7UL);
    internal CatTailStyle Tail => (CatTailStyle)((Packed38 >> 30) & 0x7UL);
    internal byte Keepsake => (byte)((Packed38 >> 33) & 0x1FUL);

    internal CatVisualCore(
        byte baseStock,
        CatCoatPattern pattern,
        byte secondaryStock,
        byte pawMask,
        byte bibStyle,
        byte pawPadInk,
        byte eyeLeft,
        byte eyeRight,
        byte eyeShape,
        byte noseInk,
        byte beautyMark,
        CatEarSwitch ear,
        CatTailStyle tail,
        byte keepsake)
    {
        byte bs = ClampByte(baseStock, 15);
        byte pat = ClampByte((byte)pattern, MaxPattern);
        byte sec = pat == (byte)CatCoatPattern.Solid ? (byte)0 : ClampByte(secondaryStock, 7);
        byte pm = (byte)(pawMask & 0x0F);
        byte bib = ClampByte(bibStyle, 3);
        byte pad = ClampByte(pawPadInk, 1);
        byte el = ClampByte(eyeLeft, 3);
        byte er = ClampByte(eyeRight, 3);
        byte es = ClampByte(eyeShape, 3);
        byte nose = ClampByte(noseInk, 1);
        byte mark = ClampByte(beautyMark, 3);
        byte earVal = ClampByte((byte)ear, MaxEar);
        byte tailVal = ClampByte((byte)tail, MaxTail);
        byte keep = ClampByte(keepsake, 31);

        Packed38 =
            ((ulong)bs)
            | ((ulong)pat << 4)
            | ((ulong)sec << 8)
            | ((ulong)pm << 11)
            | ((ulong)bib << 15)
            | ((ulong)pad << 17)
            | ((ulong)el << 18)
            | ((ulong)er << 20)
            | ((ulong)es << 22)
            | ((ulong)nose << 24)
            | ((ulong)mark << 25)
            | ((ulong)earVal << 27)
            | ((ulong)tailVal << 30)
            | ((ulong)keep << 33);
    }

    CatVisualCore(ulong canonical38)
    {
        Packed38 = canonical38 & ValidMask38;
    }

    internal static bool TryUnpack(ulong raw38, out CatVisualCore core)
    {
        if ((raw38 & ~ValidMask38) != 0UL)
        {
            core = default;
            return false;
        }

        byte pat = (byte)((raw38 >> 4) & 0xFUL);
        byte ear = (byte)((raw38 >> 27) & 0x7UL);
        byte tail = (byte)((raw38 >> 30) & 0x7UL);
        if (pat > MaxPattern || ear > MaxEar || tail > MaxTail)
        {
            core = default;
            return false;
        }

        ulong canonical = raw38;
        if (pat == (byte)CatCoatPattern.Solid)
            canonical &= ~(0x7UL << 8);

        core = new CatVisualCore(canonical);
        return true;
    }

    internal static CatVisualCore DefaultGinger() => new CatVisualCore(
        baseStock: 1,
        pattern: CatCoatPattern.GingerWhiteBangs,
        secondaryStock: 0,
        pawMask: 0x0F,
        bibStyle: 1,
        pawPadInk: 0,
        eyeLeft: 0,
        eyeRight: 0,
        eyeShape: 0,
        noseInk: 0,
        beautyMark: 0,
        ear: CatEarSwitch.IntactPointed,
        tail: CatTailStyle.LongStraight,
        keepsake: 0);

    internal Vector4 PackForInstancing()
    {
        uint low20 = (uint)(Packed38 & 0xFFFFFUL);
        uint high18 = (uint)((Packed38 >> 20) & 0x3FFFFUL);
        return new Vector4(
            low20,
            high18,
            BaseStock / 15f,
            (byte)Pattern / (float)MaxPattern);
    }

    public bool Equals(CatVisualCore other) => Packed38 == other.Packed38;
    public override bool Equals(object obj) => obj is CatVisualCore other && Packed38 == other.Packed38;
    public override int GetHashCode() => Packed38.GetHashCode();
    public static bool operator ==(CatVisualCore left, CatVisualCore right) => left.Packed38 == right.Packed38;
    public static bool operator !=(CatVisualCore left, CatVisualCore right) => left.Packed38 != right.Packed38;

    static byte ClampByte(byte value, byte max) => value > max ? max : value;
}

internal static class CatStockPalette
{
    internal const int Count = 16;
    internal const byte TealMossIndex = 3;

    static readonly Color32[] StockColors =
    {
        new Color32(255, 246, 227, 255), // 0  CreamWhite  #FFF6E3
        new Color32(242, 156,  56, 255), // 1  WarmGinger  #F29C38
        new Color32(245, 195, 120, 255), // 2  PaleGinger  #F5C378
        new Color32( 57, 142, 145, 255), // 3  TealMoss    #398E91 (excluded from CV)
        new Color32( 42,  49,  66, 255), // 4  InkBlack    #2A3142
        new Color32( 90, 107, 130, 255), // 5  SlateBlue   #5A6B82
        new Color32(184, 190, 198, 255), // 6  SilverGrey  #B8BEC6
        new Color32(184, 116,  71, 255), // 7  KraftBrown  #B87447
        new Color32(198, 123,  66, 255), // 8  Caramel     #C67B42
        new Color32(150,  82,  54, 255), // 9  Cinnamon    #965236
        new Color32(242, 216, 167, 255), // 10 Parchment   #F2D8A7
        new Color32(227, 210, 185, 255), // 11 Oatmeal     #E3D2B9
        new Color32( 68,  73,  84, 255), // 12 Charcoal    #444954
        new Color32(246, 179, 127, 255), // 13 Apricot     #F6B37F
        new Color32(107,  68,  46, 255), // 14 Walnut      #6B442E
        new Color32(255, 251, 237, 255)  // 15 SnowIvory   #FFFBED
    };

    static readonly byte[] SecondaryMap =
    {
        0,  // 0 CreamWhite
        4,  // 1 InkBlack
        1,  // 2 WarmGinger
        8,  // 3 Caramel
        6,  // 4 SilverGrey
        7,  // 5 KraftBrown
        15, // 6 SnowIvory
        12  // 7 Charcoal
    };

    static readonly Color32[] EyeColors =
    {
        new Color32(226, 164,  44, 255), // 0 AmberGold
        new Color32( 79, 168, 111, 255), // 1 EmeraldGreen
        new Color32(126, 184, 218, 255), // 2 IceBlue
        new Color32(155,  83,  38, 255)  // 3 DeepCopper
    };

    static readonly Color32[] PawPadColors =
    {
        new Color32(232, 166, 168, 255), // 0 SoftPink
        new Color32( 67,  53,  58, 255)  // 1 DarkBean
    };

    static readonly double[] StockLabL = new double[Count];
    static readonly double[] StockLabA = new double[Count];
    static readonly double[] StockLabB = new double[Count];

    static CatStockPalette()
    {
        for (int i = 0; i < Count; i++)
            SrgbToLab(StockColors[i], out StockLabL[i], out StockLabA[i], out StockLabB[i]);
    }

    internal static Color32 ColorOf(byte stockIndex) =>
        StockColors[stockIndex < Count ? stockIndex : 0];

    internal static Color32 SecondaryColorOf(byte secondaryIndex) =>
        StockColors[SecondaryMap[secondaryIndex & 0x07]];

    internal static byte SecondaryStockIndex(byte secondaryIndex) =>
        SecondaryMap[secondaryIndex & 0x07];

    internal static Color32 EyeColorOf(byte eyeIndex) =>
        EyeColors[eyeIndex & 0x03];

    internal static Color32 PawPadColorOf(byte padInk) =>
        PawPadColors[padInk & 0x01];

    internal static byte FindNearestNaturalStock(Color32 srgb, out float minDeltaE)
    {
        SrgbToLab(srgb, out double l, out double a, out double b);
        return FindNearestNaturalStockLab(l, a, b, out minDeltaE);
    }

    internal static byte FindNearestNaturalStockLab(double l, double a, double b, out float minDeltaE)
    {
        byte bestIndex = 0;
        double bestDe = double.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            if (i == TealMossIndex) continue;
            double de = DeltaE2000(l, a, b, StockLabL[i], StockLabA[i], StockLabB[i]);
            if (de < bestDe)
            {
                bestDe = de;
                bestIndex = (byte)i;
            }
        }
        minDeltaE = (float)bestDe;
        return bestIndex;
    }

    internal static byte FindNearestSecondaryIndexLab(double l, double a, double b, out float minDeltaE)
    {
        byte bestSec = 0;
        double bestDe = double.MaxValue;
        for (int i = 0; i < SecondaryMap.Length; i++)
        {
            int stockIdx = SecondaryMap[i];
            double de = DeltaE2000(l, a, b, StockLabL[stockIdx], StockLabA[stockIdx], StockLabB[stockIdx]);
            if (de < bestDe)
            {
                bestDe = de;
                bestSec = (byte)i;
            }
        }
        minDeltaE = (float)bestDe;
        return bestSec;
    }

    internal static void SrgbToLab(Color32 srgb, out double l, out double a, out double b)
    {
        double r = SrgbChannelToLinear(srgb.r / 255.0);
        double g = SrgbChannelToLinear(srgb.g / 255.0);
        double bl = SrgbChannelToLinear(srgb.b / 255.0);

        // sRGB linear -> CIE XYZ (D65, 2-degree observer)
        double x = 0.4124564 * r + 0.3575761 * g + 0.1804375 * bl;
        double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * bl;
        double z = 0.0193339 * r + 0.1191920 * g + 0.9503041 * bl;

        // D65 reference white
        const double xn = 0.95047;
        const double yn = 1.00000;
        const double zn = 1.08883;

        double fx = LabPivot(x / xn);
        double fy = LabPivot(y / yn);
        double fz = LabPivot(z / zn);

        l = 116.0 * fy - 16.0;
        a = 500.0 * (fx - fy);
        b = 200.0 * (fy - fz);
    }

    internal static double DeltaE2000(double l1, double a1, double b1, double l2, double a2, double b2)
    {
        const double degToRad = Math.PI / 180.0;
        const double radToDeg = 180.0 / Math.PI;
        const double pow25To7 = 6103515625.0; // 25^7

        double c1 = Math.Sqrt(a1 * a1 + b1 * b1);
        double c2 = Math.Sqrt(a2 * a2 + b2 * b2);
        double cBar = 0.5 * (c1 + c2);
        double cBar7 = Pow7(cBar);
        double g = 0.5 * (1.0 - Math.Sqrt(cBar7 / (cBar7 + pow25To7)));

        double a1p = (1.0 + g) * a1;
        double a2p = (1.0 + g) * a2;
        double c1p = Math.Sqrt(a1p * a1p + b1 * b1);
        double c2p = Math.Sqrt(a2p * a2p + b2 * b2);

        double h1p = HueAngleDeg(b1, a1p, radToDeg);
        double h2p = HueAngleDeg(b2, a2p, radToDeg);

        double deltaLp = l2 - l1;
        double deltaCp = c2p - c1p;

        double deltaHpAngle;
        double c1pC2p = c1p * c2p;
        if (c1pC2p == 0.0)
        {
            deltaHpAngle = 0.0;
        }
        else
        {
            double diff = h2p - h1p;
            if (Math.Abs(diff) <= 180.0) deltaHpAngle = diff;
            else if (diff > 180.0) deltaHpAngle = diff - 360.0;
            else deltaHpAngle = diff + 360.0;
        }

        double deltaHp = 2.0 * Math.Sqrt(c1pC2p) * Math.Sin(0.5 * deltaHpAngle * degToRad);

        double lBarp = 0.5 * (l1 + l2);
        double cBarp = 0.5 * (c1p + c2p);

        double hBarp;
        if (c1pC2p == 0.0)
        {
            hBarp = h1p + h2p;
        }
        else if (Math.Abs(h1p - h2p) <= 180.0)
        {
            hBarp = 0.5 * (h1p + h2p);
        }
        else if (h1p + h2p < 360.0)
        {
            hBarp = 0.5 * (h1p + h2p + 360.0);
        }
        else
        {
            hBarp = 0.5 * (h1p + h2p - 360.0);
        }

        double t = 1.0
            - 0.17 * Math.Cos((hBarp - 30.0) * degToRad)
            + 0.24 * Math.Cos((2.0 * hBarp) * degToRad)
            + 0.32 * Math.Cos((3.0 * hBarp + 6.0) * degToRad)
            - 0.20 * Math.Cos((4.0 * hBarp - 63.0) * degToRad);

        double thetaTerm = (hBarp - 275.0) / 25.0;
        double deltaTheta = 30.0 * Math.Exp(-(thetaTerm * thetaTerm));
        double cBarp7 = Pow7(cBarp);
        double rc = 2.0 * Math.Sqrt(cBarp7 / (cBarp7 + pow25To7));

        double lMinus50Sq = (lBarp - 50.0) * (lBarp - 50.0);
        double sl = 1.0 + (0.015 * lMinus50Sq) / Math.Sqrt(20.0 + lMinus50Sq);
        double sc = 1.0 + 0.045 * cBarp;
        double sh = 1.0 + 0.015 * cBarp * t;
        double rt = -Math.Sin(2.0 * deltaTheta * degToRad) * rc;

        double dlTerm = deltaLp / sl;
        double dcTerm = deltaCp / sc;
        double dhTerm = deltaHp / sh;
        double sum = dlTerm * dlTerm + dcTerm * dcTerm + dhTerm * dhTerm + rt * dcTerm * dhTerm;
        return sum > 0.0 ? Math.Sqrt(sum) : 0.0;
    }

    internal static byte ParseStockName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num < Count) return num;
        if (TryMatchCatalogLabel(name, t => t.stocks, out byte labelIdx)) return labelIdx;
        switch (key)
        {
            case "creamwhite": case "cream": case "white": return 0;
            case "warmginger": case "ginger": case "orange": return 1;
            case "paleginger": case "lightginger": case "buff": return 2;
            case "tealmoss": case "teal": case "moss": return 3;
            case "inkblack": case "black": case "ink": return 4;
            case "slateblue": case "slate": case "bluegrey": case "blue": return 5;
            case "silvergrey": case "silvergray": case "silver": case "grey": case "gray": return 6;
            case "kraftbrown": case "kraft": case "brown": return 7;
            case "caramel": case "amber": return 8;
            case "cinnamon": case "rust": case "auburn": return 9;
            case "parchment": case "beige": return 10;
            case "oatmeal": case "oat": case "taupe": return 11;
            case "charcoal": case "darkgrey": case "darkgray": return 12;
            case "apricot": case "peach": return 13;
            case "walnut": case "darkbrown": case "chocolate": return 14;
            case "snowivory": case "snow": case "ivory": return 15;
            default: return 0;
        }
    }

    internal static CatCoatPattern ParsePatternName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CatCoatPattern.Solid;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= CatVisualCore.MaxPattern)
            return (CatCoatPattern)num;
        if (TryMatchCatalogLabel(name, t => t.patterns, out byte labelIdx) && labelIdx <= CatVisualCore.MaxPattern)
            return (CatCoatPattern)labelIdx;
        switch (key)
        {
            case "solid": case "plain": return CatCoatPattern.Solid;
            case "gingerwhitebangs": case "gingerwhite": case "orangewhite": return CatCoatPattern.GingerWhiteBangs;
            case "blackwhitebangs": case "blackwhite": case "cow": case "bicolor": return CatCoatPattern.BlackWhiteBangs;
            case "tuxedosheriff": case "tuxedo": case "sheriff": return CatCoatPattern.TuxedoSheriff;
            case "calicopatchwork": case "calico": case "patchwork": return CatCoatPattern.CalicoPatchwork;
            case "tortoiseshellgold": case "tortoiseshell": case "tortie": return CatCoatPattern.TortoiseshellGold;
            case "mackereltabby": case "mackerel": case "tabby": return CatCoatPattern.MackerelTabby;
            case "classictabby": case "classic": case "blotched": return CatCoatPattern.ClassicTabby;
            case "siamesetoasted": case "siamese": case "colorpoint": case "pointed": return CatCoatPattern.SiameseToasted;
            case "saddleheart": case "saddle": case "heart": return CatCoatPattern.SaddleHeart;
            case "cloudoversnow": case "cloud": case "capandsaddle": return CatCoatPattern.CloudOverSnow;
            case "shadededge": case "shaded": case "tipped": case "smoke": return CatCoatPattern.ShadedEdge;
            default: return CatCoatPattern.Solid;
        }
    }

    internal static CatEarSwitch ParseEarName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CatEarSwitch.IntactPointed;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= CatVisualCore.MaxEar)
            return (CatEarSwitch)num;
        if (TryMatchCatalogLabel(name, t => t.ears, out byte labelIdx) && labelIdx <= CatVisualCore.MaxEar)
            return (CatEarSwitch)labelIdx;
        switch (key)
        {
            case "intactpointed": case "intact": case "pointed": case "normal": return CatEarSwitch.IntactPointed;
            case "lefteartippedtnr": case "lefttipped": case "lefttnr": case "lefttip": return CatEarSwitch.LeftEarTippedTNR;
            case "rightearnotchedtnr": case "rightnotched": case "righttnr": case "rightnotch": return CatEarSwitch.RightEarNotchedTNR;
            case "foldedtips": case "folded": case "fold": return CatEarSwitch.FoldedTips;
            case "agednotch": case "aged": case "notch": return CatEarSwitch.AgedNotch;
            default: return CatEarSwitch.IntactPointed;
        }
    }

    internal static CatTailStyle ParseTailName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CatTailStyle.LongStraight;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= CatVisualCore.MaxTail)
            return (CatTailStyle)num;
        if (TryMatchCatalogLabel(name, t => t.tails, out byte labelIdx) && labelIdx <= CatVisualCore.MaxTail)
            return (CatTailStyle)labelIdx;
        switch (key)
        {
            case "longstraight": case "long": case "straight": return CatTailStyle.LongStraight;
            case "halfbobbed": case "halfbob": case "half": return CatTailStyle.HalfBobbed;
            case "bobbedkinkright": case "kinkright": case "kirinright": return CatTailStyle.BobbedKinkRight;
            case "bobbedkinkleft": case "kinkleft": case "kirinleft": return CatTailStyle.BobbedKinkLeft;
            case "bunnybob": case "bunny": case "bob": case "pompom": return CatTailStyle.BunnyBob;
            case "questioncurl": case "curl": case "question": return CatTailStyle.QuestionCurl;
            default: return CatTailStyle.LongStraight;
        }
    }

    internal static CatTemperament ParseTemperamentName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CatTemperament.Greeter;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= 3)
            return (CatTemperament)num;
        if (TryMatchCatalogLabel(name, t => t.temperaments, out byte labelIdx) && labelIdx <= 3)
            return (CatTemperament)labelIdx;
        switch (key)
        {
            case "greeter": case "gate": case "welcome": return CatTemperament.Greeter;
            case "listener": case "study": case "library": case "quiet": return CatTemperament.Listener;
            case "canteenregular": case "canteen": case "foodie": return CatTemperament.CanteenRegular;
            case "sunsleeper": case "sleeper": case "sun": case "napper": return CatTemperament.SunSleeper;
            default: return CatTemperament.Greeter;
        }
    }

    internal static CatMascotStatus ParseStatusName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CatMascotStatus.Active;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= 2)
            return (CatMascotStatus)num;
        if (TryMatchCatalogLabel(name, t => t.statuses, out byte labelIdx) && labelIdx <= 2)
            return (CatMascotStatus)labelIdx;
        switch (key)
        {
            case "active": case "campus": case "resident": return CatMascotStatus.Active;
            case "adopted": case "graduated": case "homed": return CatMascotStatus.Adopted;
            case "foreveronpaper": case "forever": case "memorial": return CatMascotStatus.ForeverOnPaper;
            default: return CatMascotStatus.Active;
        }
    }

    internal static byte ParseKeepsakeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        string key = NormalizeToken(name);
        if (byte.TryParse(key, out byte num) && num <= 31) return num;
        if (TryMatchCatalogLabel(name, t => t.keepsakes, out byte labelIdx)) return labelIdx;
        switch (key)
        {
            case "none": case "empty": return 0;
            case "paperbell": case "bell": case "collarbell": return 1;
            case "librarybookmark": case "bookmark": case "bookslip": case "card": return 2;
            case "ginkgoleaf": case "ginkgo": case "leaf": return 3;
            case "camelliaflower": case "camellia": case "flower": return 4;
            case "ribbonscarf": case "ribbon": case "redribbon": case "bowtie": case "scarf": return 5;
            default: return 0;
        }
    }

    static bool TryMatchCatalogLabel(string raw, Func<CatAtelierText, string[]> selector, out byte index)
    {
        index = 0;
        var text = CatAtelierText.TryLoad();
        if (text == null) return false;
        var arr = selector(text);
        if (arr == null) return false;
        string trimmed = raw.Trim();
        for (int i = 0; i < arr.Length; i++)
        {
            if (string.Equals(arr[i], trimmed, StringComparison.Ordinal))
            {
                index = (byte)i;
                return true;
            }
        }
        return false;
    }

    static double SrgbChannelToLinear(double c) =>
        c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    static double LabPivot(double t)
    {
        const double epsilon = 216.0 / 24389.0; // (6/29)^3
        const double kappa = 24389.0 / 27.0;
        return t > epsilon ? Math.Pow(t, 1.0 / 3.0) : (kappa * t + 16.0) / 116.0;
    }

    static double Pow7(double v)
    {
        double v2 = v * v;
        return v2 * v2 * v2 * v;
    }

    static double HueAngleDeg(double b, double ap, double radToDeg)
    {
        if (b == 0.0 && ap == 0.0) return 0.0;
        double h = Math.Atan2(b, ap) * radToDeg;
        return h >= 0.0 ? h : h + 360.0;
    }

    static string NormalizeToken(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char ch = raw[i];
            if (char.IsLetterOrDigit(ch))
                sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }
}

internal static class CatNicknameTable
{
    internal const int PrefixCount = 128;
    internal const int StemCount = 128;
    internal const int BitmapBytes = (PrefixCount * StemCount) / 8; // 2048 B

    static byte[] blockedBitmap;

    static byte[] Bitmap => blockedBitmap ??= BuildBlockedBitmap();

    internal static bool IsAllowed(byte prefix, byte stem)
    {
        if (prefix >= PrefixCount || stem >= StemCount) return false;
        int bit = (prefix << 7) | stem;
        return (Bitmap[bit >> 3] & (1 << (bit & 7))) == 0;
    }

    internal static string Format(byte prefix, byte stem)
    {
        var text = CatAtelierText.Text;
        if (prefix >= PrefixCount || stem >= StemCount)
            return string.Empty;
        return text.prefixes[prefix] + text.stems[stem];
    }

    internal static int AuditAllCombinations()
    {
        var text = CatAtelierText.Text;
        if (text.prefixes == null || text.prefixes.Length != PrefixCount)
            throw new InvalidDataException("Cat nickname prefixes must contain exactly 128 entries.");
        if (text.stems == null || text.stems.Length != StemCount)
            throw new InvalidDataException("Cat nickname stems must contain exactly 128 entries.");

        var prefixSet = new HashSet<string>(StringComparer.Ordinal);
        for (int p = 0; p < PrefixCount; p++)
        {
            string entry = text.prefixes[p];
            if (!IsCleanToken(entry))
                throw new InvalidDataException("Invalid prefix token at index " + p);
            if (!prefixSet.Add(entry))
                throw new InvalidDataException("Duplicate prefix token at index " + p);
        }

        var stemSet = new HashSet<string>(StringComparer.Ordinal);
        for (int s = 0; s < StemCount; s++)
        {
            string entry = text.stems[s];
            if (!IsCleanToken(entry))
                throw new InvalidDataException("Invalid stem token at index " + s);
            if (!stemSet.Add(entry))
                throw new InvalidDataException("Duplicate stem token at index " + s);
        }

        var map = Bitmap;
        if (map.Length != BitmapBytes)
            throw new InvalidDataException("Blocked nickname bitmap must be exactly 2048 bytes.");

        int allowed = 0;
        int blocked = 0;
        for (int p = 0; p < PrefixCount; p++)
        {
            for (int s = 0; s < StemCount; s++)
            {
                int bit = (p << 7) | s;
                bool bitMarked = (map[bit >> 3] & (1 << (bit & 7))) != 0;
                bool ok = IsAllowed((byte)p, (byte)s);
                if (bitMarked == ok)
                    throw new InvalidDataException("Blocked bitmap disagrees with IsAllowed at (" + p + "," + s + ")");
                if (ok)
                {
                    string combined = Format((byte)p, (byte)s);
                    if (string.IsNullOrWhiteSpace(combined) || combined.Length > 10)
                        throw new InvalidDataException("Invalid formatted nickname at (" + p + "," + s + ")");
                    allowed++;
                }
                else
                {
                    blocked++;
                }
            }
        }

        if (blocked == 0)
            throw new InvalidDataException("Blocked nickname bitmap must intercept reserved or redundant pairs.");
        return allowed;
    }

    static byte[] BuildBlockedBitmap()
    {
        var map = new byte[BitmapBytes];

        // Reserve sentinel pair (127, 127) as explicitly blocked for diagnostics and invariant verification.
        MarkBlocked(map, 127, 127);

        var text = CatAtelierText.TryLoad();
        if (text != null && text.prefixes?.Length == PrefixCount && text.stems?.Length == StemCount)
        {
            for (int p = 0; p < PrefixCount; p++)
            {
                string pre = text.prefixes[p];
                if (string.IsNullOrEmpty(pre)) continue;
                for (int s = 0; s < StemCount; s++)
                {
                    string stm = text.stems[s];
                    if (string.IsNullOrEmpty(stm)) continue;
                    // Intercept character-echo stutter pairs where the prefix character already appears in the stem.
                    if (stm.IndexOf(pre, StringComparison.Ordinal) >= 0)
                        MarkBlocked(map, (byte)p, (byte)s);
                }
            }
        }

        return map;
    }

    static void MarkBlocked(byte[] map, byte prefix, byte stem)
    {
        int bit = (prefix << 7) | stem;
        map[bit >> 3] |= (byte)(1 << (bit & 7));
    }

    static bool IsCleanToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 6) return false;
        for (int i = 0; i < token.Length; i++)
        {
            char c = token[i];
            if (char.IsControl(c) || char.IsWhiteSpace(c) || c == '<' || c == '>')
                return false;
        }
        return true;
    }
}

[Serializable]
internal sealed class CatAtelierText
{
    internal const int KnownKeepsakeCount = 6;

    public string title, subtitle;
    public string privacyTitle, privacyBody, privacyAccept;
    public string tabPhoto, tabCraft, tabImport;
    public string btnImportPhoto, btnCopyCode, btnImportCode, btnSave, btnEquip, btnClose, btnBack, btnRandom;
    public string codeCopied, codeInvalid, codeFixed;
    public string photoError, saveError, savedOk;
    public string guardianTitle, guardianAction, guardianReady, guardianAlready, guardianHint;
    public string rosterTab, stockCastLabel, customCatsLabel;
    public string[] stocks, patterns, ears, tails, keepsakes, temperaments, statuses, eyeColors, prefixes, stems;

    static CatAtelierText cached;

    internal static CatAtelierText Text => cached ??= Read();

    internal static CatAtelierText TryLoad()
    {
        if (cached != null) return cached;
        try
        {
            cached = Read();
            return cached;
        }
        catch (Exception)
        {
            return null;
        }
    }

    static CatAtelierText Read()
    {
        var asset = Resources.Load<TextAsset>("CatAtelierZh");
        if (!asset || string.IsNullOrWhiteSpace(asset.text))
            throw new FormatException("Missing CatAtelierZh resource.");
        var data = JsonUtility.FromJson<CatAtelierText>(asset.text);
        if (data == null
            || string.IsNullOrWhiteSpace(data.title)
            || string.IsNullOrWhiteSpace(data.privacyBody)
            || string.IsNullOrWhiteSpace(data.codeInvalid)
            || data.stocks?.Length != CatStockPalette.Count
            || data.patterns?.Length != 12
            || data.ears?.Length != 5
            || data.tails?.Length != 6
            || data.keepsakes?.Length != KnownKeepsakeCount
            || data.temperaments?.Length != 4
            || data.statuses?.Length != 3
            || data.eyeColors?.Length != 4
            || data.prefixes?.Length != CatNicknameTable.PrefixCount
            || data.stems?.Length != CatNicknameTable.StemCount)
            throw new FormatException("Invalid CatAtelierZh localization catalog.");
        return data;
    }
}
