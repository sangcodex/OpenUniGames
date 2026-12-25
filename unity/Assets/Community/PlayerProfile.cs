using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

[Flags]
internal enum Gear { None = 0, Scarf = 1, Lantern = 2, Backpack = 4 }
internal enum Figure { Cat=0, Doll=1, Jade=2, Snow=3, Inkwell=4 }

internal static class PaperCast
{
    // Identity numbers are save keys. The swan remains a guest only on the two-person stage.
    internal static readonly Figure[] Readers={Figure.Cat,Figure.Jade,Figure.Snow,Figure.Inkwell,Figure.Doll};
    internal static readonly string[] Cats={"Orange","Teal","Snow","Inkwell"};
    internal static int Skin(Figure figure)=>figure==Figure.Doll?5:Array.IndexOf(Readers,figure);
    internal static Figure Reader(int skin)=>skin==5?Figure.Doll:Readers[skin];
    internal static PaperModel Master(int skin)=>skin<2?PaperCase.Read.cats:PaperCase.Read.evening;
}

[Serializable]
internal sealed class PlayerProfile
{
    public int version = 1;
    public string id = "";
    public Figure model = Figure.Cat;
    public Gear owned = Gear.Scarf | Gear.Lantern | Gear.Backpack;
    public Gear equipped = Gear.Lantern;
    public string customCatFrame = "";

    [NonSerialized] string cachedSource;
    [NonSerialized] bool cachedValid;
    [NonSerialized] CatFrame cachedFrame;
    [NonSerialized] string cachedCatName;

    static string FileName => Path.Combine(LocalRecords.Root,"User","player.json");
    static PlayerProfile current;
    internal static PlayerProfile Current => current ??= Load();
    // Only the visible costume crosses the connection. It is never serialized into a map.
    internal int Look => ((int)model<<3) | (int)(equipped&owned);
    internal static PlayerProfile Costume(int look) =>
        new() {model=look is >=0 and <40?(Figure)(look>>3):Figure.Cat,equipped=(Gear)(look&7)};
    internal bool HasCustomCat
    {
        get
        {
            SyncCustomCache();
            return cachedValid;
        }
    }
    internal bool TryGetCustomCat(out CatFrame frame)
    {
        SyncCustomCache();
        frame = cachedFrame;
        return cachedValid;
    }
    internal string CustomCatName
    {
        get
        {
            SyncCustomCache();
            return cachedValid ? cachedCatName : "";
        }
    }
    internal string FigureLabel => HasCustomCat ? CustomCatName : Edition.Text.models[(int)model];
    internal string Label => id+"   /   "+FigureLabel;
    internal bool Wearing(Gear item) => (owned & equipped & item) != 0;
    internal static bool Valid(string value) => !string.IsNullOrEmpty(value) && value.Length <= Edition.Text.idLimit &&
        Regex.IsMatch(value,@"\A[A-Za-z0-9_\-\u3400-\u4DBF\u4E00-\u9FFF]+\z");

    internal void RefreshCustomLabel()
    {
        cachedSource = null;
        SyncCustomCache();
    }

    void SyncCustomCache()
    {
        string raw = customCatFrame ?? "";
        if (cachedSource != null && string.Equals(cachedSource, raw, StringComparison.Ordinal)) return;
        cachedSource = raw;
        cachedValid = false;
        cachedFrame = default;
        cachedCatName = "";
        if (string.IsNullOrWhiteSpace(raw)) return;
        var level = CatCodec.TryDecode(raw, out var decoded, out _);
        if (level == FrameDegradeLevel.L5_InvalidRejected) return;
        cachedValid = true;
        cachedFrame = decoded;
        if (CatRoster.Current.TryFind(raw, out var entry))
        {
            string remarkName = CatRoster.Current.DisplayName(entry);
            if (!string.IsNullOrEmpty(remarkName))
            {
                cachedCatName = remarkName;
                return;
            }
        }
        cachedCatName = CatNicknameTable.Format(decoded.NickPrefixId, decoded.NickStemId);
        if (string.IsNullOrEmpty(cachedCatName)) cachedCatName = Edition.Text.models[(int)model];
    }

    static PlayerProfile Load()
    {
        foreach (var file in new[]{FileName,FileName+".previous"})
        {
            if (!File.Exists(file)) continue;
            try
            {
                var data = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(file));
                if (data != null && data.version == 1 && Valid(data.id) && Enum.IsDefined(typeof(Figure),data.model))
                {
                    data.equipped &= data.owned;
                    data.customCatFrame ??= "";
                    if (!string.IsNullOrWhiteSpace(data.customCatFrame) &&
                        CatCodec.TryDecode(data.customCatFrame, out _, out _) == FrameDegradeLevel.L5_InvalidRejected)
                        data.customCatFrame = "";
                    return data;
                }
                Debug.LogWarning("Invalid user card. Checking backup.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("Cannot read player card: " + e.Message);
            }
        }
        return new PlayerProfile();
    }

    internal bool Save(string name,Figure figure,Gear outfit) => Save(name,figure,outfit,"");

    internal bool Save(string name,Figure figure,Gear outfit,string catFrame)
    {
        if (!Valid(name) || !Enum.IsDefined(typeof(Figure),figure) || (outfit & ~owned) != 0) return false;
        string normalizedFrame = "";
        if (!string.IsNullOrWhiteSpace(catFrame))
        {
            var level = CatCodec.TryDecode(catFrame, out var decoded, out _);
            if (level == FrameDegradeLevel.L5_InvalidRejected) return false;
            normalizedFrame = level < FrameDegradeLevel.L4_FutureMajorEnvelope ? CatCodec.Encode(in decoded) : catFrame.Trim();
        }
        var next = new PlayerProfile { id=name, model=figure, equipped=outfit, owned=owned, customCatFrame=normalizedFrame };
        try
        {
            if (Valid(id)) LocalRecords.Write(FileName+".previous",JsonUtility.ToJson(this,true));
            LocalRecords.Write(FileName,JsonUtility.ToJson(next,true));
            current=next;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot write user card: " + e.Message);
            return false;
        }
    }
}
