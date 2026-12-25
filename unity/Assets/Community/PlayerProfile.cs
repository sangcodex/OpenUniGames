using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

[Flags]
internal enum Gear { None = 0, Scarf = 1, Lantern = 2, Backpack = 4 }
// Append only. These values are stored on the reader card and in the high bits of Look.
internal enum Figure
{
    Cat=0, Doll=1, Jade=2, Snow=3, Inkwell=4,
    Lion=5, Deer=6, Lotus=7, Fox=8, Panda=9, Pilot=10
}

internal static class PaperCast
{
    // The stage follows the reader card order with a guest swan inserted at slot 4.
    internal const int Swan=4;
    internal static readonly Figure[] Readers={
        Figure.Cat,Figure.Jade,Figure.Snow,Figure.Inkwell,Figure.Doll,
        Figure.Lion,Figure.Deer,Figure.Lotus,Figure.Fox,Figure.Panda,Figure.Pilot
    };
    internal static readonly string[] Cats={"Orange","Teal","Snow","Inkwell"};
    internal static bool IsCat(Figure figure)=>figure is Figure.Cat or Figure.Jade or Figure.Snow or Figure.Inkwell;
    internal static string Portrait(Figure figure)=>IsCat(figure)?"Places/"+Cats[Skin(figure)]:
        figure==Figure.Doll?"Places/Student":"Readers/"+figure;
    internal static int Skin(Figure figure)
    {
        int slot=Array.IndexOf(Readers,figure);
        return slot<Swan?slot:slot+1;
    }
    internal static bool IsReader(int skin)=>skin>=0 && skin!=Swan && skin<=Readers.Length;
    internal static Figure Reader(int skin)
    {
        if(!IsReader(skin))throw new ArgumentOutOfRangeException(nameof(skin));
        return Readers[skin<Swan?skin:skin-1];
    }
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

    static string FileName => Path.Combine(LocalRecords.Root,"User","player.json");
    static PlayerProfile current;
    internal static PlayerProfile Current => current ??= Load();
    // Only the visible costume crosses the connection. It is never serialized into a map.
    internal int Look => ((int)model<<3) | ((int)(equipped&owned)&7);
    internal static bool ValidLook(int look) => look>=0 && (look>>3)<PaperCast.Readers.Length;
    internal static PlayerProfile Costume(int look) =>
        new() {model=ValidLook(look)?(Figure)(look>>3):Figure.Cat,equipped=(Gear)(look&7)};
    internal string Label => id+"   /   "+Edition.Text.models[(int)model];
    internal bool Wearing(Gear item) => (owned & equipped & item) != 0;
    internal static bool Valid(string value) => !string.IsNullOrEmpty(value) && value.Length <= Edition.Text.idLimit &&
        Regex.IsMatch(value,@"\A[A-Za-z0-9_\-\u3400-\u4DBF\u4E00-\u9FFF]+\z");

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

    internal bool Save(string name,Figure figure,Gear outfit)
    {
        if (!Valid(name) || !Enum.IsDefined(typeof(Figure),figure) || (outfit & ~owned) != 0) return false;
        var next = new PlayerProfile { id=name, model=figure, equipped=outfit, owned=owned };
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
