#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Compiled in the editor assembly alongside game internals so automated slice checks
// exercise the exact runtime codecs, CV pipeline, paper meshes, and save boundaries.
public static class CampusLifeAudit
{
    static readonly string[] RequiredAtelierParts =
    {
        "Cat_Body_LOD0", "Cat_Head_LOD0",
        "Cat_EarL_Intact", "Cat_EarL_FlatTNR", "Cat_EarL_Folded",
        "Cat_EarR_Intact", "Cat_EarR_NotchTNR", "Cat_EarR_Folded",
        "Cat_ArmL_Base", "Cat_ArmR_Base", "Cat_LegL_Base", "Cat_LegR_Base",
        "Cat_Tail_Long", "Cat_Tail_HalfBob", "Cat_Tail_Kink0", "Cat_Tail_Kink1", "Cat_Tail_Kink2",
        "Cat_Tail_Bunny", "Cat_Tail_Curl",
        "Cat_Coat_Bangs", "Cat_Coat_Tuxedo", "Cat_Coat_Calico", "Cat_Coat_Tortie",
        "Cat_Coat_Tabby", "Cat_Coat_Pointed", "Cat_Coat_Saddle",
        "Cat_Bib_Triangle", "Cat_Bib_Ascot",
        "Cat_EyeL", "Cat_EyeR", "Cat_IrisL", "Cat_IrisR", "Cat_Nose",
        "Cat_Keepsake_Card", "Cat_Keepsake_Leaf", "Cat_Keepsake_Flower",
        "Cat_Keepsake_Spoon", "Cat_Keepsake_Scarf",
        "Cat_NpcMerged_LOD1"
    };

    static readonly string[] TypicalLod0Parts =
    {
        "Cat_Body_LOD0", "Cat_Head_LOD0",
        "Cat_EarL_FlatTNR", "Cat_EarR_NotchTNR",
        "Cat_ArmL_Base", "Cat_ArmR_Base", "Cat_LegL_Base", "Cat_LegR_Base",
        "Cat_Tail_Kink0", "Cat_Tail_Kink1", "Cat_Tail_Kink2",
        "Cat_Coat_Calico", "Cat_Bib_Triangle",
        "Cat_EyeL", "Cat_EyeR", "Cat_IrisL", "Cat_IrisR", "Cat_Nose",
        "Cat_Keepsake_Leaf"
    };

    // Unicode-escaped forbidden safety terms (unsafe cat foods, sensitive or private data).
    static readonly string[] ForbiddenSafetyTerms =
    {
        "\u725B\u5976",             // milk
        "\u9AA8\u5934",             // bone
        "\u9E21\u9AA8",             // chicken bone
        "\u5DE7\u514B\u529B",       // chocolate
        "\u6D0B\u8471",             // onion
        "\u8461\u8404",             // grape
        "\u5496\u5561",             // coffee
        "\u6D89\u5BC6",             // classified
        "\u4FDD\u5BC6",             // confidential
        "\u519B\u5DE5",             // defense industry
        "\u624B\u673A\u53F7",       // phone number
        "\u5FAE\u4FE1",             // WeChat
        "\u5B66\u53F7"              // student ID
    };

    [MenuItem("Foldbook/Verify/Campus life ecosystem")]
    public static void CheckCatsSlice()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run CampusLifeAudit.CheckCatsSlice outside Play mode.");

        VerifyAtelierParts();
        VerifyCodecAndReedSolomon();
        VerifyNicknames();
        VerifyPhotoExtractor();
        int totalMascots = VerifyAllCampusLifeSheets();
        VerifySaveIsolationAndProfileCompat();

        Debug.Log($"CAMPUS_CATS_SLICE passed (campuses=10, mascots={totalMascots}, roundtrip=1000, rs_recovery=passed, cv=passed, isolation=passed)");
    }

    static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException("CampusLifeAudit failed: " + reason);
    }

    static void VerifyAtelierParts()
    {
        var model = PaperCase.Read.catAtelier;
        Require(model != null, "PaperCase.Read.catAtelier is missing");
        Require(RequiredAtelierParts.Length == 39, "Expected 39 required atelier parts");

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string partName in RequiredAtelierParts)
        {
            Require(model.Find(partName, out var node), "Missing CatAtelierParts node: " + partName);
            Require(node.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null,
                "Missing MeshFilter or sharedMesh on " + partName);
            int verts = filter.sharedMesh.vertexCount;
            Require(verts > 0, "Zero vertices on " + partName);
            counts[partName] = verts;
        }

        int lod1Verts = counts["Cat_NpcMerged_LOD1"];
        Require(lod1Verts <= 3240, $"Cat_NpcMerged_LOD1 vertex count {lod1Verts} exceeds 3240");

        int typicalLod0Verts = 0;
        foreach (string partName in TypicalLod0Parts)
            typicalLod0Verts += counts[partName];
        Require(typicalLod0Verts <= 8800, $"Typical LOD0 assembly vertex count {typicalLod0Verts} exceeds 8800");

        // Smoke-test actor assembly and Schmitt hysteresis LOD0 <-> LOD1 switching.
        var host = new GameObject("CatActorAuditHost");
        try
        {
            using var actor = new CatPaperActor(host.transform, CatVisualCore.DefaultGinger(), isHero: false, goldenMemorial: true);
            actor.SetPose(Vector3.zero, Quaternion.identity, 0f, 1f, new Vector3(0f, 1.5f, -4f));
            Require(!actor.IsLod1, "Actor should use LOD0 at close range");
            actor.SetPose(Vector3.zero, Quaternion.identity, 0f, .02f, new Vector3(0f, 1.5f, -24f));
            Require(actor.IsLod1, "Actor should switch to LOD1 beyond 17.5 m");
            actor.SetPose(Vector3.zero, Quaternion.identity, 0f, .02f, new Vector3(0f, 1.5f, -16.5f));
            Require(actor.IsLod1, "Actor should stay in LOD1 inside hysteresis band [15.5, 17.5] m");
            actor.SetPose(Vector3.zero, Quaternion.identity, 0f, .02f, new Vector3(0f, 1.5f, -12f));
            Require(!actor.IsLod1, "Actor should return to LOD0 below 15.5 m");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
        Debug.Log($"CATS_AUDIT atelier parts=39 lod1Verts={lod1Verts} typicalLod0Verts={typicalLod0Verts}");
    }

    static void VerifyCodecAndReedSolomon()
    {
        var rng = new System.Random(20261225);
        int oneByteChecks = 0, twoByteChecks = 0, threeByteChecks = 0;

        for (int i = 0; i < 1000; i++)
        {
            ushort campusId = i % 3 == 0 ? (ushort)(1 + rng.Next(10)) : (ushort)(1024 + rng.Next(15360));
            byte palette = (byte)rng.Next(8);
            byte motif = (byte)rng.Next(8);
            byte baseStock = (byte)rng.Next(16);
            var pattern = (CatCoatPattern)rng.Next(12);
            byte secondary = pattern == CatCoatPattern.Solid ? (byte)0 : (byte)rng.Next(8);
            byte pawMask = (byte)rng.Next(16);
            byte bib = (byte)rng.Next(4);
            byte pad = (byte)rng.Next(2);
            byte eyeL = (byte)rng.Next(4);
            byte eyeR = (byte)rng.Next(4);
            byte eyeShape = (byte)rng.Next(4);
            byte nose = (byte)rng.Next(2);
            byte mark = (byte)rng.Next(4);
            var ear = (CatEarSwitch)rng.Next(5);
            var tail = (CatTailStyle)rng.Next(6);
            byte keepsake = (byte)rng.Next(CatAtelierText.KnownKeepsakeCount);

            var visual = new CatVisualCore(
                baseStock, pattern, secondary, pawMask, bib, pad,
                eyeL, eyeR, eyeShape, nose, mark, ear, tail, keepsake);
            var temp = (CatTemperament)rng.Next(4);
            var status = (CatMascotStatus)rng.Next(3);
            byte hDay = (byte)rng.Next(256);
            byte hDusk = (byte)rng.Next(256);
            byte hNight = (byte)rng.Next(256);
            byte hRain = (byte)rng.Next(256);

            byte pre = (byte)rng.Next(128);
            byte stm = (byte)rng.Next(128);
            while (!CatNicknameTable.IsAllowed(pre, stm))
            {
                stm = (byte)((stm + 1) & 0x7F);
                if (stm == 0) pre = (byte)((pre + 1) & 0x7F);
            }

            CatFrame original = CatFrame.Create(
                campusId, palette, motif, visual, temp, status,
                hDay, hDusk, hNight, hRain, pre, stm);

            string encoded = CatCodec.Encode(in original);
            var level = CatCodec.TryDecode(encoded, out CatFrame decoded, out int corrected);
            Require(level <= FrameDegradeLevel.L2_UnknownCampusStamp, $"Unexpected degrade level {level} at frame {i}");
            Require(corrected == 0, $"Clean frame {i} reported correctedBytes={corrected}");
            AssertFramesEqual(in original, in decoded, $"roundtrip {i}");

            if (i % 5 != 0) continue;

            // 1-byte corruption recovery
            byte[] b1 = (byte[])original.RawBytes20.Clone();
            int p0 = rng.Next(20);
            b1[p0] ^= (byte)(1 + rng.Next(255));
            string c1 = CatCodec.Prefix + CrockfordBase32.Encode20(b1);
            var lv1 = CatCodec.TryDecode(c1, out CatFrame d1, out int cor1);
            Require(lv1 <= FrameDegradeLevel.L2_UnknownCampusStamp && cor1 == 1,
                $"1-byte RS recovery failed at {i}: level={lv1} corrected={cor1}");
            AssertFramesEqual(in original, in d1, $"rs1 {i}");
            oneByteChecks++;

            // 2-byte corruption recovery
            byte[] b2 = (byte[])original.RawBytes20.Clone();
            int p1 = rng.Next(20);
            int p2 = (p1 + 1 + rng.Next(19)) % 20;
            b2[p1] ^= (byte)(1 + rng.Next(255));
            b2[p2] ^= (byte)(1 + rng.Next(255));
            string c2 = CatCodec.Prefix + CrockfordBase32.Encode20(b2);
            var lv2 = CatCodec.TryDecode(c2, out CatFrame d2, out int cor2);
            Require(lv2 <= FrameDegradeLevel.L2_UnknownCampusStamp && cor2 == 2,
                $"2-byte RS recovery failed at {i}: level={lv2} corrected={cor2}");
            AssertFramesEqual(in original, in d2, $"rs2 {i}");
            twoByteChecks++;

            // 3-byte corruption must be rejected
            byte[] b3 = (byte[])original.RawBytes20.Clone();
            int q0 = rng.Next(20);
            int q1 = (q0 + 1 + rng.Next(6)) % 20;
            int q2 = (q1 + 1 + rng.Next(6)) % 20;
            b3[q0] ^= (byte)(1 + rng.Next(255));
            b3[q1] ^= (byte)(1 + rng.Next(255));
            b3[q2] ^= (byte)(1 + rng.Next(255));
            string c3 = CatCodec.Prefix + CrockfordBase32.Encode20(b3);
            var lv3 = CatCodec.TryDecode(c3, out _, out _);
            Require(lv3 == FrameDegradeLevel.L5_InvalidRejected,
                $"3-byte corruption at {i} was not rejected (level={lv3})");
            threeByteChecks++;
        }

        // Illegal reserved values with syntactically valid CRC-16 + RS(20,16) must all be rejected.
        var baseFrame = CatFrame.Create(1, 0, 0, CatVisualCore.DefaultGinger(),
            CatTemperament.Greeter, CatMascotStatus.Active, 0, 0, 0, 0, 0, 0);

        CheckRejectedMutation(baseFrame.RawBytes20, 0, 4, 0UL, "version=0");
        CheckRejectedMutation(baseFrame.RawBytes20, 4, 14, 0UL, "campusId=0");
        CheckRejectedMutation(baseFrame.RawBytes20, 28, 4, 13UL, "pattern=13");
        CheckRejectedMutation(baseFrame.RawBytes20, 51, 3, 6UL, "ear=6");
        CheckRejectedMutation(baseFrame.RawBytes20, 54, 3, 7UL, "tail=7");
        CheckRejectedMutation(baseFrame.RawBytes20, 64, 2, 3UL, "status=3");
        CheckRejectedMutation(baseFrame.RawBytes20, 98, 14, (127UL) | (127UL << 7), "blocked nickname (127,127)");

        Debug.Log($"CATS_AUDIT codec roundtrip=1000 rs1={oneByteChecks} rs2={twoByteChecks} rs3Rejected={threeByteChecks}");
    }

    static void AssertFramesEqual(in CatFrame expected, in CatFrame actual, string label)
    {
        Require(expected.Version == actual.Version
            && expected.CampusId == actual.CampusId
            && expected.InkPalette == actual.InkPalette
            && expected.ScenicMotif == actual.ScenicMotif
            && expected.Visual == actual.Visual
            && expected.Temperament == actual.Temperament
            && expected.Status == actual.Status
            && expected.HauntDay == actual.HauntDay
            && expected.HauntDusk == actual.HauntDusk
            && expected.HauntNight == actual.HauntNight
            && expected.HauntRain == actual.HauntRain
            && expected.NickPrefixId == actual.NickPrefixId
            && expected.NickStemId == actual.NickStemId,
            "Frame mismatch on " + label);
    }

    static void CheckRejectedMutation(byte[] validFrame20, int bitOffset, int bitCount, ulong value, string label)
    {
        byte[] data16 = new byte[16];
        Array.Copy(validFrame20, 0, data16, 0, 14);
        for (int i = 0; i < bitCount; i++)
        {
            int pos = bitOffset + i;
            if (((value >> i) & 1UL) != 0UL) data16[pos >> 3] |= (byte)(1 << (pos & 7));
            else data16[pos >> 3] &= (byte)~(1 << (pos & 7));
        }
        ushort crc = Crc16Ccitt.Compute(data16.AsSpan(0, 14));
        data16[14] = (byte)(crc >> 8);
        data16[15] = (byte)(crc & 0xFF);

        byte[] frame20 = new byte[20];
        ReedSolomonCodec.Encode20(data16, frame20);
        string code = CatCodec.Prefix + CrockfordBase32.Encode20(frame20);
        var level = CatCodec.TryDecode(code, out _, out _);
        Require(level == FrameDegradeLevel.L5_InvalidRejected, $"Reserved/illegal field {label} was not rejected (level={level})");
    }

    static void VerifyNicknames()
    {
        var sw = Stopwatch.StartNew();
        int allowed = CatNicknameTable.AuditAllCombinations();
        sw.Stop();
        Require(sw.ElapsedMilliseconds < 100, $"Nickname 16384 audit took {sw.ElapsedMilliseconds} ms (>= 100 ms)");
        Require(allowed > 0 && allowed < 16384, $"Unexpected allowed nickname count: {allowed}");
        Require(!CatNicknameTable.IsAllowed(127, 127), "Sentinel blocked pair (127,127) must be denied");

        int checkedBlocked = 0;
        for (int p = 0; p < 128 && checkedBlocked < 12; p++)
        {
            for (int s = 0; s < 128 && checkedBlocked < 12; s++)
            {
                if (CatNicknameTable.IsAllowed((byte)p, (byte)s)) continue;
                var frame = CatFrame.Create(1, 0, 0, CatVisualCore.DefaultGinger(),
                    CatTemperament.Greeter, CatMascotStatus.Active, 0, 0, 0, 0, (byte)p, (byte)s);
                string code = CatCodec.Encode(in frame);
                var level = CatCodec.TryDecode(code, out _, out _);
                Require(level == FrameDegradeLevel.L5_InvalidRejected, $"Blocked nickname ({p},{s}) decoded with level {level}");
                checkedBlocked++;
            }
        }
        Require(checkedBlocked > 0, "Expected at least one blocked nickname pair");
        Debug.Log($"CATS_AUDIT nicknames allowed={allowed}/16384 elapsedMs={sw.ElapsedMilliseconds} blockedVerified={checkedBlocked}");
    }

    static void VerifyPhotoExtractor()
    {
        const int size = 256;

        // 1. Ginger-and-white cat on cool stone background.
        Color32[] gingerWhite = BuildSyntheticCat(size, new Color32(96, 108, 122, 255), (u, v) =>
            v >= 0.46f ? new Color32(242, 156, 56, 255) : new Color32(255, 246, 227, 255));
        Require(CatPhotoExtractor.TryExtractFromPixels(gingerWhite, size, size, out var estGinger),
            "Ginger-white CV extraction failed");
        Require(estGinger.Core.BaseStock != CatStockPalette.TealMossIndex, "Ginger-white emitted TealMoss");
        Require(estGinger.Core.BaseStock is 1 or 2 or 7 or 8 or 9 or 13,
            $"Ginger-white baseStock mismatch: {estGinger.Core.BaseStock}");
        Require(estGinger.Core.Pattern == CatCoatPattern.GingerWhiteBangs,
            $"Ginger-white pattern mismatch: {estGinger.Core.Pattern}");

        // 2. Black-and-white tuxedo/cow cat on warm tan background.
        Color32[] cow = BuildSyntheticCat(size, new Color32(194, 168, 132, 255), (u, v) =>
            (v < 0.45f && Mathf.Abs(u - 0.5f) < 0.28f) || v < 0.20f
                ? new Color32(255, 246, 227, 255)
                : new Color32(36, 42, 56, 255));
        Require(CatPhotoExtractor.TryExtractFromPixels(cow, size, size, out var estCow),
            "Cow/tuxedo CV extraction failed");
        Require(estCow.Core.BaseStock != CatStockPalette.TealMossIndex, "Cow/tuxedo emitted TealMoss");
        Require(estCow.Core.BaseStock is 4 or 5 or 12 or 14 or 0 or 15,
            $"Cow/tuxedo baseStock mismatch: {estCow.Core.BaseStock}");
        Require(estCow.Core.Pattern is CatCoatPattern.TuxedoSheriff or CatCoatPattern.BlackWhiteBangs
            or CatCoatPattern.CloudOverSnow or CatCoatPattern.SaddleHeart,
            $"Cow/tuxedo pattern mismatch: {estCow.Core.Pattern}");

        // 3. Calico cat (distinct ginger, ink-black, and cream blocks) on neutral grey background.
        Color32[] calico = BuildSyntheticCat(size, new Color32(138, 140, 144, 255), (u, v) =>
        {
            if (v < 0.38f) return new Color32(255, 246, 227, 255);
            return u < 0.50f ? new Color32(242, 156, 56, 255) : new Color32(38, 44, 58, 255);
        });
        Require(CatPhotoExtractor.TryExtractFromPixels(calico, size, size, out var estCalico),
            "Calico CV extraction failed");
        Require(estCalico.Core.BaseStock != CatStockPalette.TealMossIndex, "Calico emitted TealMoss");
        Require(estCalico.Core.Pattern == CatCoatPattern.CalicoPatchwork,
            $"Calico pattern mismatch: {estCalico.Core.Pattern}");

        // 4. Aggressive green-lawn / TealMoss interference image must never output TealMoss (3).
        Color32[] greenStress = BuildSyntheticCat(size, new Color32(55, 162, 92, 255), (u, v) =>
            new Color32(57, 142, 145, 255));
        Require(CatPhotoExtractor.TryExtractFromPixels(greenStress, size, size, out var estGreen),
            "Green interference CV extraction failed");
        Require(estGreen.Core.BaseStock != CatStockPalette.TealMossIndex,
            "CV extractor emitted forbidden TealMoss (3) under green-lawn interference");

        Debug.Log($"CATS_AUDIT cv ginger={estGinger.Core.BaseStock}/{estGinger.Core.Pattern} cow={estCow.Core.BaseStock}/{estCow.Core.Pattern} calico={estCalico.Core.BaseStock}/{estCalico.Core.Pattern} greenSafe={estGreen.Core.BaseStock}");
    }

    static Color32[] BuildSyntheticCat(int size, Color32 bg, Func<float, float, Color32> fgColor)
    {
        var pixels = new Color32[size * size];
        float cx = size * 0.5f, cy = size * 0.48f;
        float rx = size * 0.30f, ry = size * 0.34f;
        int minX = Mathf.RoundToInt(cx - rx), maxX = Mathf.RoundToInt(cx + rx);
        int minY = Mathf.RoundToInt(cy - ry), maxY = Mathf.RoundToInt(cy + ry);

        for (int y = 0; y < size; y++)
        {
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                {
                    float u = Mathf.Clamp01((x - minX) / (float)Mathf.Max(1, maxX - minX));
                    float v = Mathf.Clamp01((y - minY) / (float)Mathf.Max(1, maxY - minY));
                    pixels[row + x] = fgColor(u, v);
                }
                else
                {
                    pixels[row + x] = bg;
                }
            }
        }
        return pixels;
    }

    static int VerifyAllCampusLifeSheets()
    {
        // Identity fallback for a campus without a Life.json sidecar.
        var fallback = CampusLifeSheet.ReadOrDefault("NonExistentCampusSidecarTest");
        Require(fallback != null && fallback.schema == 1 && fallback.mascots != null && fallback.mascots.Length == 0,
            "Missing Life.json must fall back to non-null empty identity sheet");

        var scenes = CampusDoor.Scenes;
        Require(scenes.Count == 10, $"Expected 10 committed campuses, found {scenes.Count}");

        var globalIds = new HashSet<string>(StringComparer.Ordinal);
        int totalMascots = 0;

        for (int i = 0; i < scenes.Count; i++)
        {
            string scene = scenes[i];
            var asset = Resources.Load<TextAsset>(scene + "Life");
            Require(asset != null && !string.IsNullOrWhiteSpace(asset.text), $"Missing Resources/{scene}Life.json");

            var life = CampusLifeSheet.ReadOrDefault(scene);
            Require(life.schema == 1 && life.campus == scene && !string.IsNullOrWhiteSpace(life.schoolId),
                $"Invalid header in {scene}Life.json");
            Require(life.mascots != null && life.mascots.Length is >= 1 and <= CampusMascots.MaxOfficial,
                $"Mascot count out of [1..{CampusMascots.MaxOfficial}] in {scene}Life.json");

            CampusSheet sheet = scene == "Xiasha" ? null : CampusSheet.Read(scene);
            foreach (var mascot in life.mascots)
            {
                Require(mascot != null && !string.IsNullOrWhiteSpace(mascot.id), $"Blank mascot id in {scene}");
                Require(mascot.id.StartsWith(life.schoolId + "-", StringComparison.Ordinal),
                    $"Mascot id {mascot.id} must start with {life.schoolId}-");
                Require(globalIds.Add(mascot.id), $"Duplicate global mascot id {mascot.id}");
                Require(!string.IsNullOrWhiteSpace(mascot.name) && mascot.name.Length <= 12,
                    $"Invalid mascot name on {mascot.id}");
                Require(!string.IsNullOrWhiteSpace(mascot.bio) && !string.IsNullOrWhiteSpace(mascot.creditedTo),
                    $"Missing bio or credit on {mascot.id}");

                CheckSafetyText(mascot.id, mascot.name);
                CheckSafetyText(mascot.id, mascot.bio);
                CheckSafetyText(mascot.id, mascot.creditedTo);

                Require(CampusLifeSheet.TryResolveSite(mascot.hauntDay, sheet, out _, out _),
                    $"{scene}/{mascot.id} invalid hauntDay={mascot.hauntDay}");
                Require(CampusLifeSheet.TryResolveSite(mascot.hauntDusk, sheet, out _, out _),
                    $"{scene}/{mascot.id} invalid hauntDusk={mascot.hauntDusk}");
                Require(CampusLifeSheet.TryResolveSite(mascot.hauntNight, sheet, out _, out _),
                    $"{scene}/{mascot.id} invalid hauntNight={mascot.hauntNight}");
                Require(CampusLifeSheet.TryResolveSite(mascot.hauntRain, sheet, out _, out _),
                    $"{scene}/{mascot.id} invalid hauntRain={mascot.hauntRain}");

                var visual = life.BuildVisual(mascot);
                Require(visual.BaseStock != CatStockPalette.TealMossIndex,
                    $"{scene}/{mascot.id} must not use TealMoss baseStock");

                string code = life.BuildCanonicalCode(mascot, sheet);
                var decodeLevel = CatCodec.TryDecode(code, out var decoded, out int corrected);
                Require(decodeLevel <= FrameDegradeLevel.L2_UnknownCampusStamp && corrected == 0,
                    $"{scene}/{mascot.id} canonical code decode failed: level={decodeLevel}");
                Require(decoded.Visual == visual, $"{scene}/{mascot.id} visual roundtrip mismatch");

                totalMascots++;
            }
        }
        Debug.Log($"CATS_AUDIT sheets verified campuses={scenes.Count} mascots={totalMascots}");
        return totalMascots;
    }

    static void CheckSafetyText(string mascotId, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        foreach (string term in ForbiddenSafetyTerms)
        {
            Require(text.IndexOf(term, StringComparison.Ordinal) < 0,
                $"Safety lexical audit rejected {mascotId}: forbidden term detected");
        }
    }

    static void VerifySaveIsolationAndProfileCompat()
    {
        string prefix = LocalRecords.Prefix;
        string root = LocalRecords.Root;
        Require(prefix.StartsWith("Foldbook.QA.", StringComparison.Ordinal),
            "Run CampusLifeAudit.CheckCatsSlice with an isolated -foldprofile argument");

        // Clean only mascot bond test files inside this QA sandbox so repeated QA runs stay deterministic.
        string xiashaMascotFile = Path.Combine(root, "Maps", "Explore", "zjs", "xiasha", "Foldbook.Mascots.Xiasha.1.json");
        string dongluMascotFile = Path.Combine(root, "Maps", "Explore", "ynu", "ynu-donglu", "Foldbook.Mascots.YnuDonglu.1.json");
        if (File.Exists(xiashaMascotFile)) File.Delete(xiashaMascotFile);
        if (File.Exists(dongluMascotFile)) File.Delete(dongluMascotFile);

        CampusServices.Refresh();
        int dongluSlot = -1;
        for (int i = 0; i < CampusServices.Count; i++)
        {
            if (CampusServices.At(i).scene == CampusDoor.YnuDonglu)
            {
                dongluSlot = i;
                break;
            }
        }
        Require(dongluSlot > 0, "YnuDonglu service slot not found in catalog");

        // 1. Enter Xiasha and complete 3-mark Guardian bonding.
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        var xiashaLife = CampusLifeSheet.ReadOrDefault("Xiasha");
        var xsMascot = xiashaLife.mascots[0];
        string xsCode = xiashaLife.BuildCanonicalCode(xsMascot, null);

        Require(CampusMascots.RecordBondHeadless("Xiasha", xsMascot.id, xsMascot.name, xsCode, false, false, false, out bool g1) && !g1,
            "Xiasha greet 1 should light mark 1 without issuing guardian card");
        Require(CampusMascots.RecordBondHeadless("Xiasha", xsMascot.id, xsMascot.name, xsCode, true, false, false, out bool g2) && !g2,
            "Xiasha greet 2 should light mark 2 without issuing guardian card");
        Require(CampusMascots.RecordBondHeadless("Xiasha", xsMascot.id, xsMascot.name, xsCode, false, true, false, out bool g3) && g3,
            "Xiasha greet 3 should issue guardian card and register to CatRoster");

        Require(File.Exists(xiashaMascotFile), "Xiasha mascot bond file not written to Maps/Explore/zjs/xiasha/");
        string rosterFile = Path.Combine(root, "User", "cat_roster.json");
        Require(File.Exists(rosterFile), "User/cat_roster.json was not written");
        CatRoster.Reload();
        Require(CatRoster.Current.TryFind(xsCode, out _), "Guardian mascot missing from User/cat_roster.json after reload");

        // 2. Switch to YnuDonglu and verify zero cross-campus leakage + uninstall/reload resilience.
        CampusServices.Schedule(dongluSlot);
        CampusServices.Arrive(CampusDoor.YnuDonglu);
        var dongluBookBefore = CampusMascots.ReadSavedBook(CampusDoor.YnuDonglu);
        Require(dongluBookBefore.bonds.Count == 0, "Xiasha mascot bonds leaked into YnuDonglu");

        var dongluLife = CampusLifeSheet.ReadOrDefault(CampusDoor.YnuDonglu);
        var dlMascot = dongluLife.mascots[0];
        string dlCode = dongluLife.BuildCanonicalCode(dlMascot, CampusSheet.Read(CampusDoor.YnuDonglu));
        Require(CampusMascots.RecordBondHeadless(CampusDoor.YnuDonglu, dlMascot.id, dlMascot.name, dlCode, false, false, false, out bool dlG) && !dlG,
            "YnuDonglu greet 1 failed");
        Require(File.Exists(dongluMascotFile), "YnuDonglu mascot bond file not written to Maps/Explore/ynu/ynu-donglu/");

        // Simulate removing the Xiasha Explore map directory and confirm User/cat_roster.json stays intact.
        string xiashaDir = Path.Combine(root, "Maps", "Explore", "zjs", "xiasha");
        string heldDir = xiashaDir + "-held";
        if (Directory.Exists(heldDir)) Directory.Delete(heldDir, true);
        Directory.Move(xiashaDir, heldDir);
        try
        {
            CatRoster.Reload();
            Require(CatRoster.Current.TryFind(xsCode, out _), "User/cat_roster.json lost Xiasha cat after map removal");
        }
        finally
        {
            Directory.Move(heldDir, xiashaDir);
        }

        // Return to Xiasha and verify its 3-mark Guardian record stayed completely separate from YnuDonglu.
        CampusServices.Schedule(0);
        CampusServices.Arrive("Xiasha");
        var xiashaBookAfter = CampusMascots.ReadSavedBook("Xiasha");
        Require(xiashaBookAfter.bonds.Count == 1 && xiashaBookAfter.bonds[0].mascotId == xsMascot.id && xiashaBookAfter.bonds[0].guardian,
            "Xiasha mascot bond book corrupted after campus switch");

        // 3. PlayerProfile 3-arg and 4-arg bidirectional save compatibility.
        string playerFile = Path.Combine(root, "User", "player.json");
        Require(PlayerProfile.Current.Save("CatAudit01", Figure.Cat, Gear.Scarf | Gear.Lantern),
            "Legacy 3-arg PlayerProfile.Save failed");
        Require(File.Exists(playerFile), "User/player.json missing after 3-arg Save");
        var snap1 = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(playerFile));
        Require(snap1 != null && snap1.version == 1 && snap1.id == "CatAudit01" && snap1.model == Figure.Cat
            && string.IsNullOrEmpty(snap1.customCatFrame), "Unexpected player.json after 3-arg Save");

        Require(PlayerProfile.Current.Save("CatAudit01", Figure.Cat, Gear.Scarf | Gear.Lantern, xsCode),
            "4-arg PlayerProfile.Save with customCatFrame failed");
        Require(PlayerProfile.Current.HasCustomCat && PlayerProfile.Current.customCatFrame == xsCode,
            "PlayerProfile did not retain customCatFrame");
        var snap2 = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(playerFile));
        Require(snap2 != null && snap2.version == 1 && snap2.id == "CatAudit01" && snap2.customCatFrame == xsCode,
            "Unexpected player.json after 4-arg Save");

        Require(PlayerProfile.Current.Save("CatAudit01", Figure.Snow, Gear.Lantern),
            "Legacy 3-arg PlayerProfile.Save after 4-arg Save failed");
        var snap3 = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(playerFile));
        Require(snap3 != null && snap3.version == 1 && snap3.id == "CatAudit01" && snap3.model == Figure.Snow
            && string.IsNullOrEmpty(snap3.customCatFrame), "Unexpected player.json after returning to 3-arg Save");

        Debug.Log("CATS_AUDIT save isolation and PlayerProfile bidirectional compatibility passed");
    }

    [MenuItem("Foldbook/Verify/Full gameplay and story suite")]
    public static void CheckFullPlaySuite()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run CampusLifeAudit.CheckFullPlaySuite outside Play mode.");

        VerifyThreeSlipsAndTickets();
        VerifyCraneCodecAndInbox();
        VerifyPaperMusicBox();
        VerifyYnuStarsAndEpistolaryState();
        VerifyWeekendVisitAndPostcardExport();

        Debug.Log("FULL_PLAY_SUITE passed (slips=10, tickets=passed, crane=1000, musicbox=10+6, ynustars=8stops, weekendvisit=9campuses, postcard=1600x1000)");
    }

    static void VerifyThreeSlipsAndTickets()
    {
        string prefix = LocalRecords.Prefix;
        Require(prefix.StartsWith("Foldbook.QA.OCCheck", StringComparison.Ordinal),
            "Run CheckFullPlaySuite with a fresh -foldprofile OCCheck*");

        CampusServices.Refresh();
        int verified = 0;
        for (int i = 0; i < CampusDoor.Scenes.Count; i++)
        {
            string scene = CampusDoor.Scenes[i];
            CampusSheet sheet = i == 0 ? null : CampusSheet.Read(scene);
            var life = CampusLifeSheet.ReadOrDefault(scene);
            Require(life.HasThreeSlips, "Missing threeSlips in " + scene);
            Require(life.HasHeritage, "Missing heritage echo in " + scene);

            CampusServices.Schedule(i);
            CampusServices.Arrive(scene);
            Require(CampusSlips.VerifyCampusSlipsRoundtrip(scene, sheet),
                "CampusSlips roundtrip failed for " + scene);
            verified++;
        }

        // Cross-campus tickets were minted on arrivals across schools and within schools.
        CampusTickets.Reload();
        var tickets = CampusTickets.Current.All;
        Require(tickets != null && tickets.Length >= 9, "Expected >= 9 minted tickets across 10 campuses");
        bool hasSameSchool = false, hasCrossCity = false;
        foreach (var t in tickets)
        {
            if (t.sameSchool) hasSameSchool = true;
            else hasCrossCity = true;
        }
        Require(hasSameSchool && hasCrossCity, "Expected both same-school shuttle and cross-city rail tickets");
        Require(File.Exists(Path.Combine(LocalRecords.Root, "User", "tickets.json")), "User/tickets.json missing");
        Debug.Log($"PLAY_AUDIT three-slips verified={verified} tickets={tickets.Length}");
    }

    static void VerifyCraneCodecAndInbox()
    {
        var rng = new System.Random(20261226);
        int roundtrips = 0;
        string sampleCode = null;
        for (int i = 0; i < 1000; i++)
        {
            ushort cid = i % 3 == 0 ? (ushort)(1 + rng.Next(10)) : (ushort)(1024 + rng.Next(15360));
            var frame = new CraneFrame
            {
                Version = 1,
                CampusId = cid,
                InkPalette = (byte)rng.Next(8),
                ScenicMotif = (byte)rng.Next(8),
                Night = rng.Next(2) == 1,
                Season = (byte)rng.Next(4),
                Weather = (byte)rng.Next(5),
                TemplateId = (byte)rng.Next(4),
                SiteSlot = (byte)rng.Next(24),
                MoodSlot = (byte)rng.Next(24),
                DishSlot = (byte)rng.Next(24),
                InviteSlot = (byte)rng.Next(24),
                Stamp0 = (byte)rng.Next(13),
                Stamp1 = (byte)rng.Next(13),
                Stamp2 = (byte)rng.Next(13),
                LookSnapshot = (ushort)rng.Next(16384),
                DayEpoch = (ushort)rng.Next(16384)
            };
            string encoded = CraneCodec.Encode(frame);
            Require(encoded.StartsWith(CraneCodec.Prefix, StringComparison.Ordinal), "Missing OC-POST- prefix");
            string payload = encoded.Substring(CraneCodec.Prefix.Length).Replace("-", "");
            Require(payload.Length == 24, "OC-POST payload must be exactly 24 Crockford Base32 chars");

            var level = CraneCodec.TryDecode(encoded, out var decoded);
            Require(level != FrameDegradeLevel.L5_InvalidRejected, "Valid OC-POST frame rejected");
            Require(decoded.CampusId == frame.CampusId && decoded.SiteSlot == frame.SiteSlot &&
                    decoded.MoodSlot == frame.MoodSlot && decoded.DishSlot == frame.DishSlot &&
                    decoded.InviteSlot == frame.InviteSlot && decoded.DayEpoch == frame.DayEpoch,
                "OC-POST roundtrip field mismatch");
            string sentence = CraneCodec.RenderSentence(decoded, level);
            Require(!string.IsNullOrWhiteSpace(sentence), "Empty rendered crane sentence");
            if (sampleCode == null && cid <= 10) sampleCode = encoded;
            roundtrips++;
        }

        // Single-char tamper must fail CRC-16 cleanly.
        char[] tampered = sampleCode.ToCharArray();
        int pos = tampered.Length - 1;
        tampered[pos] = tampered[pos] == 'A' ? 'B' : 'A';
        Require(CraneCodec.TryDecode(new string(tampered), out _) == FrameDegradeLevel.L5_InvalidRejected,
            "Tampered OC-POST frame was not rejected");

        // Unknown campus (>1023) degrades gracefully to L2 without crashing.
        var farFrame = new CraneFrame { Version = 1, CampusId = 8888, TemplateId = 0, SiteSlot = 2, MoodSlot = 3, DishSlot = 4, InviteSlot = 5 };
        string farCode = CraneCodec.Encode(farFrame);
        Require(CraneCodec.TryDecode(farCode, out var farDecoded) == FrameDegradeLevel.L2_UnknownCampusStamp,
            "Unknown campus crane should degrade to L2");
        Require(!string.IsNullOrWhiteSpace(CraneCodec.RenderSentence(farDecoded, FrameDegradeLevel.L2_UnknownCampusStamp)),
            "L2 crane fallback sentence empty");

        // Inbox idempotent SHA-256 deduplication and persistence.
        CraneInbox.Reload();
        Require(CraneInbox.Current.TryReceive(sampleCode, out _, out _), "Inbox failed to accept valid crane");
        int countAfterFirst = CraneInbox.Current.Count;
        Require(CraneInbox.Current.TryReceive(sampleCode, out _, out string dupMsg) && !string.IsNullOrEmpty(dupMsg),
            "Inbox duplicate crane check failed");
        Require(CraneInbox.Current.Count == countAfterFirst, "Inbox count changed on duplicate");
        Require(CraneInbox.Current.TryReceive(farCode, out _, out _), "Inbox failed to accept L2 crane");
        Require(File.Exists(Path.Combine(LocalRecords.Root, "User", "crane_inbox.json")), "User/crane_inbox.json missing");
        Debug.Log($"PLAY_AUDIT crane roundtrips={roundtrips} inboxCount={CraneInbox.Current.Count}");
    }

    static void VerifyPaperMusicBox()
    {
        foreach (string scene in CampusDoor.Scenes)
        {
            var pcm = PaperMusicBox.SynthesizeMelody(scene, out float seam);
            Require(pcm != null && pcm.Length == PaperMusicBox.SampleRate * 12, "Unexpected melody PCM length for " + scene);
            float peak = 0f;
            for (int i = 0; i < pcm.Length; i++)
            {
                float a = Mathf.Abs(pcm[i]);
                if (a > peak) peak = a;
            }
            Require(peak > 0.05f && peak <= 0.725f, $"Melody peak out of bounds ({peak}) for {scene}");
            Require(seam < 0.01f, $"Melody loop discontinuity too large ({seam}) for {scene}");
        }

        for (int a = 0; a < 6; a++)
        {
            var pcm = PaperMusicBox.SynthesizeAmbient(a, out float seam);
            Require(pcm != null && pcm.Length > PaperMusicBox.SampleRate * 8, "Unexpected ambient length for " + a);
            Require(seam < 0.02f, $"Ambient {a} loop seam too large ({seam})");
        }

        var host = new GameObject("MusicBoxAuditHost");
        try
        {
            using var box = new PaperMusicBox(host, "Xiasha");
            box.SetAmbient(0, 0);
            box.SetAmbient(1, 2);
            box.SetMelody(CampusDoor.YnuChenggong);
            box.SetMelody(CampusDoor.ScutGzic);
            Require(box.CurrentPcmBytes > 0 && box.CurrentPcmBytes <= PaperMusicBox.MaxPoolPcmBytes,
                $"MusicBox pool PCM {box.CurrentPcmBytes} exceeds limit {PaperMusicBox.MaxPoolPcmBytes}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
        Debug.Log("PLAY_AUDIT musicbox 10 melodies + 6 ambients + 3-slot LRU budget passed");
    }

    static void VerifyYnuStarsAndEpistolaryState()
    {
        var story = YnuStarsStory.Read();
        var ynuSheet = CampusSheet.Read(CampusDoor.YnuChenggong);
        YnuStarsStory.ValidateStopsAgainst(ynuSheet, story);

        // Soft-inheritance opening echoes for all 4 Xiasha states (0..3) and out-of-range fallback.
        for (int meal = 0; meal <= 3; meal++)
            Require(!string.IsNullOrWhiteSpace(EpistolaryState.ProjectYnuOpening(meal, story)),
                "Empty YNU opening echo for meal " + meal);
        Require(EpistolaryState.ProjectYnuOpening(-1, story) == EpistolaryState.ProjectYnuOpening(0, story),
            "Out-of-range meal did not fall back to default echo");

        // Verify read-only Xiasha check does not create zjs/xiasha Duo directory, and YnuStars saves cleanly in its own scope.
        string xiashaDuoDir = Path.Combine(LocalRecords.Root, "Maps", "Duo", "zjs", "xiasha");
        bool existedBefore = Directory.Exists(xiashaDuoDir);
        int readMeal = EpistolaryState.ReadXiashaMeal();
        Require(readMeal == 0 && Directory.Exists(xiashaDuoDir) == existedBefore,
            "ReadXiashaMeal mutated zjs/xiasha Duo directory");

        var rec = new TandemRecord { chapter = 3, bookmark = 1, complete = true, supper = 2 };
        Require(EpistolaryState.SaveYnuStars(rec), "SaveYnuStars failed");
        var loaded = EpistolaryState.LoadYnuStars();
        Require(loaded.complete && loaded.supper == 2 && EpistolaryState.HasCompletedYnuStars(),
            "YnuStars reload mismatch");
        Require(File.Exists(Path.Combine(LocalRecords.Root, "Maps", "Duo", "ynu", "ynu-chenggong", "Foldbook.Tandem.YnuStars.1.json")),
            "YnuStars save file not in ynu/ynu-chenggong scope");
        Debug.Log("PLAY_AUDIT ynustars 8 stops + soft-inheritance semilattice + isolated save passed");
    }

    static void VerifyWeekendVisitAndPostcardExport()
    {
        int campusesTested = 0;
        for (int i = 1; i < CampusDoor.Scenes.Count; i++)
        {
            string scene = CampusDoor.Scenes[i];
            var sheet = CampusSheet.Read(scene);
            for (ulong seed = 101; seed <= 103; seed++)
            {
                var wishes = VisitingDuoRuntime.SynthesizeWishes(sheet, seed);
                Require(wishes != null && wishes.Length == 3, "Expected 3 wishes for " + scene);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var w in wishes)
                {
                    Require(!string.IsNullOrEmpty(w.siteId) && ids.Add(w.siteId),
                        $"Duplicate or empty wish siteId in {scene}");
                    Require(Array.Exists(sheet.sites, s => s.id == w.siteId),
                        $"Wish siteId {w.siteId} missing from {scene} sheet");
                }
            }
            campusesTested++;
        }

        // Verify C1 split-to-merged camera viewport bounds (partition of unity: left + right == 1).
        VisitingDuoRuntime.ComputeMergedRects(0f, out Rect l0, out Rect r0, out float c0);
        VisitingDuoRuntime.ComputeMergedRects(0.75f, out Rect lm, out Rect rm, out _);
        VisitingDuoRuntime.ComputeMergedRects(1f, out Rect l1, out Rect r1, out float c1);
        Require(Mathf.Abs(l0.width - 0.5f) < 0.001f && Mathf.Abs(r0.x - 0.5f) < 0.001f && Mathf.Abs(r0.width - 0.5f) < 0.001f && c0 > 0.99f,
            "Invalid split rects at alpha=0");
        Require(Mathf.Abs(lm.width + rm.width - 1f) < 0.001f && Mathf.Abs(rm.x - lm.width) < 0.001f,
            "Non-partitioned rects at alpha=0.75");
        Require(Mathf.Abs(l1.width - 1f) < 0.001f && Mathf.Abs(r1.width) < 0.001f && Mathf.Abs(r1.x - 1f) < 0.001f && c1 < 0.001f,
            "Invalid merged rects at alpha=1");

        // Export a real 1600x1000 commemorative postcard PNG and verify dimensions on disk.
        string pngPath = VisitingDuoRuntime.ExportPostcardPng(
            "Yunnan University Chenggong", "Framing the Stars", "Rice Noodles & Flower Cake",
            "2026-12-25", new Color32(175, 51, 38, 255), null);
        Require(!string.IsNullOrEmpty(pngPath) && File.Exists(pngPath), "ExportPostcardPng did not create PNG");
        byte[] bytes = File.ReadAllBytes(pngPath);
        Require(bytes.Length > 4096, "Exported postcard PNG unexpectedly small");
        var checkTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Require(ImageConversion.LoadImage(checkTex, bytes), "Exported postcard PNG failed decode");
            Require(checkTex.width == 1600 && checkTex.height == 1000,
                $"Postcard dimensions {checkTex.width}x{checkTex.height} != 1600x1000");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(checkTex);
        }
        Debug.Log($"PLAY_AUDIT weekendvisit campuses={campusesTested} postcard={Path.GetFileName(pngPath)} ({bytes.Length} B, 1600x1000)");
    }
}
#endif
