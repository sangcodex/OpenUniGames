using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using OpenCampus.Embodiment;
using UnityEngine;

[Flags]
internal enum Gear { None = 0, Scarf = 1, Lantern = 2, Backpack = 4 }

// Append only. These values are stored on the reader card and in the high bits of Look.
internal enum Figure
{
    Cat = 0, Doll = 1, Jade = 2, Snow = 3, Inkwell = 4,
    Lion = 5, Deer = 6, Lotus = 7, Fox = 8, Panda = 9, Pilot = 10,
    Naiwa = 11, Ajian3D = 12
}

internal static class PaperCast
{
    // The stage follows the reader card order with a guest swan inserted at slot 4.
    internal const int Swan = 4;

    internal static readonly Figure[] Readers =
    {
        Figure.Cat, Figure.Jade, Figure.Snow, Figure.Inkwell, Figure.Doll,
        Figure.Lion, Figure.Deer, Figure.Lotus, Figure.Fox, Figure.Panda, Figure.Pilot,
        Figure.Naiwa, Figure.Ajian3D
    };

    // Supper correspondents index into the four campus cats.
    internal static readonly string[] Cats = { "Orange", "Teal", "Snow", "Inkwell" };

    internal static bool IsCat(Figure figure) =>
        figure is Figure.Cat or Figure.Jade or Figure.Snow or Figure.Inkwell;

    internal static bool IsClassmate(Figure figure) =>
        figure is Figure.Lion or Figure.Deer or Figure.Lotus or Figure.Fox or Figure.Panda or Figure.Pilot;

    // Club visits carry a string ID. Keep the paper-only visitors out of the GLB catalog.
    internal static string VisitorId(Figure figure) => figure switch
    {
        Figure.Doll => "student.ajian",
        Figure.Lion => "student.lion",
        Figure.Deer => "student.deer",
        Figure.Lotus => "student.lotus",
        Figure.Fox => "student.fox",
        Figure.Panda => "student.panda",
        Figure.Pilot => "student.pilot",
        _ => string.Empty
    };

    internal static bool TryPaperVisitor(string actorId, out Figure reader)
    {
        if (!string.IsNullOrEmpty(actorId))
            foreach (var candidate in Readers)
                if (VisitorId(candidate) == actorId)
                {
                    reader = candidate;
                    return true;
                }
        reader = default;
        return false;
    }

    internal static string Portrait(Figure figure) =>
        IsCat(figure) ? "Places/" + Cats[Skin(figure)] :
        figure == Figure.Doll ? "Places/Student" :
        figure == Figure.Naiwa ? "Places/Naiwa" :
        "Readers/" + figure;

    internal static int Skin(Figure figure)
    {
        int slot = Array.IndexOf(Readers, figure);
        return slot < 0 ? 0 : (slot < Swan ? slot : slot + 1);
    }

    internal static bool IsReader(int skin) => skin >= 0 && skin != Swan && skin <= Readers.Length;

    internal static Figure Reader(int skin)
    {
        if (!IsReader(skin)) throw new ArgumentOutOfRangeException(nameof(skin));
        return Readers[skin < Swan ? skin : skin - 1];
    }

    internal static PaperModel Master(int skin) => skin < 2 ? PaperCase.Read.cats : PaperCase.Read.evening;
}

[Serializable]
internal sealed class PlayerProfile
{
    static readonly string[] NetworkBonusAccessories =
    {
        "naiwa.mortarboard",
        "naiwa.parted_hair",
        "naiwa.sunglasses",
        "naiwa.hoodie_mask",
        "naiwa.check_sign",
        "naiwa.blush"
    };

    public int version = 2;
    public string id = "";
    public Figure model = Figure.Cat;
    public string avatarId = "";
    public Gear owned = Gear.Scarf | Gear.Lantern | Gear.Backpack;
    public Gear equipped = Gear.Lantern;
    public string[] accessories = Array.Empty<string>();

    static string FileName => Path.Combine(LocalRecords.Root, "User", "player.json");
    static string activeFile;
    static PlayerProfile current;

    internal static PlayerProfile Current
    {
        get
        {
            string target = FileName;
            if (current == null || !string.Equals(activeFile, target, StringComparison.Ordinal))
            {
                activeFile = target;
                current = Load();
            }
            return current;
        }
    }

    internal static string FigureToActorId(Figure figure) => figure switch
    {
        Figure.Cat => "cat.orange",
        Figure.Doll => PaperCast.VisitorId(figure),
        Figure.Ajian3D => "student.ajian3d",
        Figure.Jade => "cat.teal",
        Figure.Snow => "cat.snow",
        Figure.Inkwell => "cat.inkwell",
        Figure.Naiwa => "naiwa.classic",
        _ => string.Empty
    };

    static Figure ActorToFigure(ActorDefinition actor, Figure fallback)
    {
        if (actor == null) return fallback;
        if (string.Equals(actor.id, "naiwa.classic", StringComparison.Ordinal)) return Figure.Naiwa;
        return actor.legacyFigure switch
        {
            0 => Figure.Cat,
            1 => Figure.Doll,
            2 => Figure.Jade,
            3 => Figure.Snow,
            4 => Figure.Inkwell,
            5 => Figure.Naiwa,
            11 => Figure.Naiwa,
            12 => Figure.Ajian3D,
            _ => actor.id.StartsWith("naiwa.", StringComparison.Ordinal) ? Figure.Naiwa :
                 actor.id.StartsWith("cat.", StringComparison.Ordinal) ? Figure.Cat :
                 fallback
        };
    }

    internal string ResolvedAvatarId
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(avatarId) && EmbodimentBridge.Catalog.TryGetActor(avatarId, out _))
            {
                return avatarId.Trim();
            }
            return FigureToActorId(model);
        }
    }

    internal ActorDefinition ResolveAvatarDefinition()
    {
        string resolvedId = ResolvedAvatarId;
        if (!string.IsNullOrEmpty(resolvedId) &&
            EmbodimentBridge.Catalog.TryGetActor(resolvedId, out ActorDefinition actor))
        {
            return actor;
        }
        return null;
    }

    internal ActorDefinition ResolvedActor => ResolveAvatarDefinition() ?? EmbodimentBridge.Catalog.DefaultActor;

    internal string ClubActorId
    {
        get
        {
            var id = ResolvedAvatarId;
            return string.IsNullOrEmpty(id) ? PaperCast.VisitorId(model) : id;
        }
    }

    internal string AvatarDisplayName
    {
        get
        {
            ActorDefinition actor = ResolveAvatarDefinition();
            if (actor != null)
            {
                return actor.displayName;
            }
            int idx = (int)model;
            var names = Edition.Text.models;
            return idx >= 0 && idx < names.Length ? names[idx] : ResolvedActor.displayName;
        }
    }

    internal string PortraitResource
    {
        get
        {
            ActorDefinition actor = ResolveAvatarDefinition();
            if (actor != null && !string.IsNullOrWhiteSpace(actor.portraitResource) &&
                Resources.Load<Texture2D>("Stationery/" + actor.portraitResource) != null)
            {
                return actor.portraitResource;
            }
            return PaperCast.Portrait(model);
        }
    }

    // Only the visible costume crosses the connection. It is never serialized into a map.
    // Bits 0..2: legacy Gear; bits 3..6: Figure (0..12); bits 7..12: built-in Naiwa accessories.
    internal int Look
    {
        get
        {
            int packed = (((int)model & 0xF) << 3) | ((int)(equipped & owned) & 7);
            if (accessories != null && accessories.Length > 0)
            {
                for (int i = 0; i < NetworkBonusAccessories.Length; i++)
                {
                    if (HasAccessory(NetworkBonusAccessories[i]))
                    {
                        packed |= 1 << (7 + i);
                    }
                }
            }
            return packed;
        }
    }

    internal static bool ValidLook(int look) =>
        look >= 0 &&
        (look >> (7 + NetworkBonusAccessories.Length)) == 0 &&
        ((look >> 3) & 0xF) < PaperCast.Readers.Length;

    internal static PlayerProfile Costume(int look)
    {
        if (!ValidLook(look))
        {
            return new PlayerProfile();
        }
        int figureBits = (look >> 3) & 0xF;
        Figure fig = (Figure)figureBits;
        Gear gear = (Gear)(look & 7);
        var extra = new List<string>(3 + NetworkBonusAccessories.Length);
        if ((gear & Gear.Scarf) != 0) extra.Add("gear.scarf");
        if ((gear & Gear.Lantern) != 0) extra.Add("gear.lantern");
        if ((gear & Gear.Backpack) != 0) extra.Add("gear.backpack");
        for (int i = 0; i < NetworkBonusAccessories.Length; i++)
        {
            if ((look & (1 << (7 + i))) != 0)
            {
                extra.Add(NetworkBonusAccessories[i]);
            }
        }
        return new PlayerProfile
        {
            version = 2,
            model = fig,
            avatarId = FigureToActorId(fig),
            equipped = gear,
            accessories = extra.ToArray()
        };
    }

    internal string Label => id + "   /   " + AvatarDisplayName;
    internal bool Wearing(Gear item) => (owned & equipped & item) != 0;

    internal bool HasAccessory(string accessoryId)
    {
        if (string.IsNullOrWhiteSpace(accessoryId))
        {
            return false;
        }
        string trimmed = accessoryId.Trim();
        int bit = EmbodimentBridge.Catalog.AccessoryIdToLegacyGearBit(trimmed);
        if (bit > 0)
        {
            return Wearing((Gear)bit);
        }
        if (accessories == null)
        {
            return false;
        }
        for (int i = 0; i < accessories.Length; i++)
        {
            if (string.Equals(accessories[i], trimmed, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    internal List<AccessoryDefinition> ResolveEquippedAccessoryDefinitions()
    {
        return EmbodimentBridge.Catalog.ResolveEquippedAccessories((int)(equipped & owned), accessories);
    }

    internal static bool Valid(string value) =>
        !string.IsNullOrEmpty(value) &&
        value.Length <= Edition.Text.idLimit &&
        Regex.IsMatch(value, @"\A[A-Za-z0-9_\-\u3400-\u4DBF\u4E00-\u9FFF]+\z");

    static PlayerProfile Load()
    {
        string target = FileName;
        foreach (var file in new[] { target, target + ".previous" })
        {
            if (!File.Exists(file)) continue;
            try
            {
                string rawText = File.ReadAllText(file);
                var data = JsonUtility.FromJson<PlayerProfile>(rawText);
                if (data != null && (data.version == 1 || data.version == 2) && Valid(data.id) && Enum.IsDefined(typeof(Figure), data.model))
                {
                    data.equipped &= data.owned;
                    if (data.version == 1)
                    {
                        BackupV1Once(target, rawText);
                        data.version = 2;
                    }
                    data.NormalizeCatalogBindings();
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

    static void BackupV1Once(string path, string rawV1Json)
    {
        try
        {
            string bak = path + ".v1.bak";
            if (!File.Exists(bak))
            {
                LocalRecords.Write(bak, rawV1Json);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Could not write v1 backup: " + e.Message);
        }
    }

    void NormalizeCatalogBindings()
    {
        var cat = EmbodimentBridge.Catalog;
        if (string.IsNullOrWhiteSpace(avatarId))
        {
            avatarId = FigureToActorId(model);
        }
        else if (cat.TryGetActor(avatarId, out ActorDefinition actor))
        {
            model = ActorToFigure(actor, model);
        }

        accessories = MergeAccessoriesWithGear(equipped & owned, accessories);
    }

    static string[] MergeAccessoriesWithGear(Gear activeGear, IEnumerable<string> currentIds)
    {
        var cat = EmbodimentBridge.Catalog;
        var merged = new List<string>(8);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        int[] bits = { (int)Gear.Scarf, (int)Gear.Lantern, (int)Gear.Backpack };
        for (int i = 0; i < bits.Length; i++)
        {
            if (((int)activeGear & bits[i]) != 0)
            {
                string mapped = cat.LegacyGearBitToAccessoryId(bits[i]);
                if (!string.IsNullOrEmpty(mapped) && seen.Add(mapped))
                {
                    merged.Add(mapped);
                }
            }
        }

        if (currentIds != null)
        {
            foreach (string id in currentIds)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                string trimmed = id.Trim();
                int legacyBit = cat.AccessoryIdToLegacyGearBit(trimmed);
                if (legacyBit > 0 && ((int)activeGear & legacyBit) == 0)
                {
                    continue;
                }
                if (seen.Add(trimmed))
                {
                    merged.Add(trimmed);
                }
            }
        }

        return merged.ToArray();
    }

    internal bool Save(string name, Figure figure, Gear outfit)
    {
        if (!Valid(name) || !Enum.IsDefined(typeof(Figure), figure) || (outfit & ~owned) != 0) return false;
        string mappedAvatarId = FigureToActorId(figure);
        return SaveInternal(name, figure, mappedAvatarId, outfit, accessories);
    }

    internal bool SaveAvatar(string name, string nextAvatarId)
    {
        if (!Valid(name) || string.IsNullOrWhiteSpace(nextAvatarId)) return false;
        string trimmed = nextAvatarId.Trim();
        if (!EmbodimentBridge.Catalog.TryGetActor(trimmed, out ActorDefinition actor)) return false;
        Figure mappedFigure = ActorToFigure(actor, model);
        return SaveInternal(name, mappedFigure, trimmed, equipped & owned, accessories);
    }

    internal bool ToggleAccessory(string accessoryId)
    {
        if (!Valid(id) || string.IsNullOrWhiteSpace(accessoryId)) return false;
        string trimmed = accessoryId.Trim();
        var cat = EmbodimentBridge.Catalog;
        if (!cat.TryGetAccessory(trimmed, out AccessoryDefinition def)) return false;

        if (def.legacyGearBit > 0)
        {
            Gear bit = (Gear)def.legacyGearBit;
            if ((owned & bit) == 0) return false;
            return SaveInternal(id, model, ResolvedAvatarId, (equipped ^ bit) & owned, accessories);
        }

        var updated = new List<string>(accessories ?? Array.Empty<string>());
        bool removed = false;
        for (int i = updated.Count - 1; i >= 0; i--)
        {
            if (string.Equals(updated[i], trimmed, StringComparison.Ordinal))
            {
                updated.RemoveAt(i);
                removed = true;
            }
        }
        if (!removed)
        {
            updated.Add(trimmed);
        }
        return SaveInternal(id, model, ResolvedAvatarId, equipped & owned, updated);
    }

    bool SaveInternal(string name, Figure figure, string nextAvatarId, Gear outfit, IEnumerable<string> customAccessories)
    {
        var next = new PlayerProfile
        {
            version = 2,
            id = name,
            model = figure,
            avatarId = nextAvatarId,
            equipped = outfit & owned,
            owned = owned,
            accessories = MergeAccessoriesWithGear(outfit & owned, customAccessories)
        };
        try
        {
            string target = FileName;
            if (Valid(id) && File.Exists(target))
            {
                LocalRecords.Write(target + ".previous", JsonUtility.ToJson(this, true));
            }
            LocalRecords.Write(target, JsonUtility.ToJson(next, true));
            activeFile = target;
            current = next;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot write user card: " + e.Message);
            return false;
        }
    }
}
