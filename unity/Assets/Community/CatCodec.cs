using System;
using System.Text;

internal enum FrameDegradeLevel : byte
{
    L0_FullNative = 0,
    L1_CatalogKnownPackMissing = 1,
    L2_UnknownCampusStamp = 2,
    L3_PartialLexiconFallback = 3,
    L4_FutureMajorEnvelope = 4,
    L5_InvalidRejected = 5
}

internal struct CatFrame
{
    public byte Version;
    public ushort CampusId;
    public byte InkPalette;
    public byte ScenicMotif;
    public CatVisualCore Visual;
    public CatTemperament Temperament;
    public CatMascotStatus Status;
    public byte HauntDay;
    public byte HauntDusk;
    public byte HauntNight;
    public byte HauntRain;
    public byte NickPrefixId;
    public byte NickStemId;
    public byte[] RawBytes20;

    internal static CatFrame Create(
        ushort campusId,
        byte inkPalette,
        byte scenicMotif,
        CatVisualCore visual,
        CatTemperament temperament,
        CatMascotStatus status,
        byte hauntDay,
        byte hauntDusk,
        byte hauntNight,
        byte hauntRain,
        byte nickPrefixId,
        byte nickStemId)
    {
        var frame = new CatFrame
        {
            Version = CatCodec.CurrentVersion,
            CampusId = (ushort)(campusId & 0x3FFF),
            InkPalette = (byte)(inkPalette & 0x07),
            ScenicMotif = (byte)(scenicMotif & 0x07),
            Visual = visual,
            Temperament = (CatTemperament)((byte)temperament & 0x03),
            Status = (CatMascotStatus)((byte)status & 0x03),
            HauntDay = hauntDay,
            HauntDusk = hauntDusk,
            HauntNight = hauntNight,
            HauntRain = hauntRain,
            NickPrefixId = (byte)(nickPrefixId & 0x7F),
            NickStemId = (byte)(nickStemId & 0x7F)
        };
        frame.RawBytes20 = CatCodec.PackBytes(in frame);
        return frame;
    }
}

internal static class Crc16Ccitt
{
    internal const ushort Polynomial = 0x1021;
    internal const ushort InitialValue = 0xFFFF;

    static readonly ushort[] Table = BuildTable();

    static ushort[] BuildTable()
    {
        var table = new ushort[256];
        for (int i = 0; i < 256; i++)
        {
            ushort crc = (ushort)(i << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ Polynomial) : (ushort)(crc << 1);
            table[i] = crc;
        }
        return table;
    }

    internal static ushort Compute(ReadOnlySpan<byte> data)
    {
        ushort crc = InitialValue;
        for (int i = 0; i < data.Length; i++)
            crc = (ushort)((crc << 8) ^ Table[((crc >> 8) ^ data[i]) & 0xFF]);
        return crc;
    }
}

internal static class ReedSolomonCodec
{
    internal const int DataLength = 16;
    internal const int ParityLength = 4;
    internal const int CodewordLength = 20;
    const int PrimitivePoly = 0x11D;

    static readonly byte[] Exp = new byte[512];
    static readonly byte[] Log = new byte[256];
    // Generator g(x) = prod_{i=0..3}(x - alpha^i) = x^4 + g3*x^3 + g2*x^2 + g1*x + g0
    static readonly byte G3, G2, G1, G0;

    static ReedSolomonCodec()
    {
        int x = 1;
        for (int i = 0; i < 255; i++)
        {
            Exp[i] = (byte)x;
            Log[x] = (byte)i;
            x <<= 1;
            if ((x & 0x100) != 0) x ^= PrimitivePoly;
        }
        for (int i = 255; i < 512; i++)
            Exp[i] = Exp[i - 255];

        // Build g(x) = (x + 1)(x + alpha)(x + alpha^2)(x + alpha^3)
        byte[] poly = { 1, 0, 0, 0, 0 };
        int degree = 0;
        for (int root = 0; root < ParityLength; root++)
        {
            byte r = Exp[root];
            for (int k = degree + 1; k >= 1; k--)
                poly[k] = (byte)(poly[k] ^ Mul(poly[k - 1], r));
            degree++;
        }
        // poly = [1, g3, g2, g1, g0]
        G3 = poly[1];
        G2 = poly[2];
        G1 = poly[3];
        G0 = poly[4];
    }

    internal static void Encode20(ReadOnlySpan<byte> data16, Span<byte> out20)
    {
        if (data16.Length != DataLength)
            throw new ArgumentException("RS(20,16) requires exactly 16 data bytes.", nameof(data16));
        if (out20.Length < CodewordLength)
            throw new ArgumentException("RS(20,16) output buffer requires at least 20 bytes.", nameof(out20));

        byte r3 = 0, r2 = 0, r1 = 0, r0 = 0;
        for (int i = 0; i < DataLength; i++)
        {
            byte d = data16[i];
            out20[i] = d;
            byte fb = (byte)(d ^ r3);
            r3 = (byte)(r2 ^ Mul(fb, G3));
            r2 = (byte)(r1 ^ Mul(fb, G2));
            r1 = (byte)(r0 ^ Mul(fb, G1));
            r0 = Mul(fb, G0);
        }
        out20[16] = r3;
        out20[17] = r2;
        out20[18] = r1;
        out20[19] = r0;
    }

    internal static bool TryDecode20(Span<byte> frame20, out int correctedBytes)
    {
        correctedBytes = 0;
        if (frame20.Length < CodewordLength) return false;

        Span<byte> work = stackalloc byte[CodewordLength];
        frame20.Slice(0, CodewordLength).CopyTo(work);

        byte s0 = EvalPoly(work, Exp[0]);
        byte s1 = EvalPoly(work, Exp[1]);
        byte s2 = EvalPoly(work, Exp[2]);
        byte s3 = EvalPoly(work, Exp[3]);

        if ((s0 | s1 | s2 | s3) == 0)
            return true;

        // Determinant of 2x2 syndrome Hankel matrix: D = S0*S2 + S1^2
        byte det = (byte)(Mul(s0, s2) ^ Mul(s1, s1));
        if (det == 0)
        {
            // Single-byte error case: S1 = S0*X, S2 = S1*X, S3 = S2*X
            if (s0 == 0 || s1 == 0) return false;
            byte x1 = Div(s1, s0);
            if (Mul(s1, x1) != s2 || Mul(s2, x1) != s3) return false;
            int power = Log[x1];
            if (power >= CodewordLength) return false;

            int bytePos = (CodewordLength - 1) - power;
            work[bytePos] ^= s0;
            if (!VerifyZeroSyndromes(work)) return false;

            work.CopyTo(frame20.Slice(0, CodewordLength));
            correctedBytes = 1;
            return true;
        }

        // Two-byte error case: Lambda(x) = 1 + L1*x + L2*x^2
        byte l1 = Div((byte)(Mul(s0, s3) ^ Mul(s1, s2)), det);
        byte l2 = Div((byte)(Mul(s1, s3) ^ Mul(s2, s2)), det);
        if (l2 == 0) return false;

        // Chien search over valid codeword exponents p in [0..19] for X^2 + L1*X + L2 = 0
        int p1 = -1, p2 = -1;
        int found = 0;
        for (int p = 0; p < CodewordLength; p++)
        {
            byte x = Exp[p];
            byte val = (byte)(Mul(x, x) ^ Mul(l1, x) ^ l2);
            if (val == 0)
            {
                if (found == 0) p1 = p;
                else if (found == 1) p2 = p;
                found++;
                if (found > 2) return false;
            }
        }
        if (found != 2) return false;

        byte root1 = Exp[p1];
        byte root2 = Exp[p2];
        byte denom = (byte)(root1 ^ root2);
        if (denom == 0) return false;

        // Forney magnitudes (equivalent to direct 2x2 solution of S0 = Y1+Y2, S1 = Y1*X1+Y2*X2)
        byte y1 = Div((byte)(s1 ^ Mul(s0, root2)), denom);
        byte y2 = (byte)(s0 ^ y1);
        if (y1 == 0 || y2 == 0) return false;

        work[(CodewordLength - 1) - p1] ^= y1;
        work[(CodewordLength - 1) - p2] ^= y2;
        if (!VerifyZeroSyndromes(work)) return false;

        work.CopyTo(frame20.Slice(0, CodewordLength));
        correctedBytes = 2;
        return true;
    }

    static bool VerifyZeroSyndromes(ReadOnlySpan<byte> codeword) =>
        EvalPoly(codeword, Exp[0]) == 0
        && EvalPoly(codeword, Exp[1]) == 0
        && EvalPoly(codeword, Exp[2]) == 0
        && EvalPoly(codeword, Exp[3]) == 0;

    static byte EvalPoly(ReadOnlySpan<byte> codeword, byte x)
    {
        byte acc = 0;
        for (int i = 0; i < CodewordLength; i++)
            acc = (byte)(Mul(acc, x) ^ codeword[i]);
        return acc;
    }

    static byte Mul(byte a, byte b) =>
        (a == 0 || b == 0) ? (byte)0 : Exp[Log[a] + Log[b]];

    static byte Div(byte a, byte b) =>
        a == 0 ? (byte)0 : Exp[Log[a] + 255 - Log[b]];
}

internal static class CrockfordBase32
{
    internal const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    internal const int Frame20CharCount = 32;

    static readonly sbyte[] DecodeTable = BuildDecodeTable();

    static sbyte[] BuildDecodeTable()
    {
        var table = new sbyte[128];
        for (int i = 0; i < table.Length; i++) table[i] = -1;
        for (int i = 0; i < Alphabet.Length; i++)
        {
            char upper = Alphabet[i];
            table[upper] = (sbyte)i;
            char lower = char.ToLowerInvariant(upper);
            table[lower] = (sbyte)i;
        }
        // Crockford normalization: I/i/L/l -> 1, O/o -> 0; U/u stays rejected (-1).
        table['I'] = table['i'] = 1;
        table['L'] = table['l'] = 1;
        table['O'] = table['o'] = 0;
        return table;
    }

    internal static string Encode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0 || (bytes.Length % 5) != 0)
            throw new ArgumentException("CrockfordBase32.Encode requires a non-empty multiple of 5 bytes.", nameof(bytes));

        int blocks = bytes.Length / 5;
        var chars = new char[blocks * 8];
        for (int block = 0; block < blocks; block++)
        {
            int b = block * 5;
            int c = block * 8;
            byte b0 = bytes[b];
            byte b1 = bytes[b + 1];
            byte b2 = bytes[b + 2];
            byte b3 = bytes[b + 3];
            byte b4 = bytes[b + 4];

            chars[c]     = Alphabet[(b0 >> 3) & 0x1F];
            chars[c + 1] = Alphabet[((b0 & 0x07) << 2) | (b1 >> 6)];
            chars[c + 2] = Alphabet[(b1 >> 1) & 0x1F];
            chars[c + 3] = Alphabet[((b1 & 0x01) << 4) | (b2 >> 4)];
            chars[c + 4] = Alphabet[((b2 & 0x0F) << 1) | (b3 >> 7)];
            chars[c + 5] = Alphabet[(b3 >> 2) & 0x1F];
            chars[c + 6] = Alphabet[((b3 & 0x03) << 3) | (b4 >> 5)];
            chars[c + 7] = Alphabet[b4 & 0x1F];
        }
        return new string(chars);
    }

    internal static string Encode20(ReadOnlySpan<byte> frame20)
    {
        if (frame20.Length != ReedSolomonCodec.CodewordLength)
            throw new ArgumentException("CrockfordBase32.Encode20 requires exactly 20 bytes.", nameof(frame20));
        return Encode(frame20);
    }

    internal static bool TryDecode(string text, Span<byte> output, out int bytesWritten)
    {
        bytesWritten = 0;
        if (string.IsNullOrEmpty(text)) return false;

        int maxSymbols = (output.Length / 5) * 8;
        if (maxSymbols == 0) return false;

        var vals = new byte[maxSymbols];
        int count = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '-' || char.IsWhiteSpace(ch)) continue;
            if (ch >= 128) return false;
            sbyte v = DecodeTable[ch];
            if (v < 0 || count >= maxSymbols) return false;
            vals[count++] = (byte)v;
        }

        if (count == 0 || (count % 8) != 0) return false;

        int blocks = count / 8;
        for (int block = 0; block < blocks; block++)
        {
            int c = block * 8;
            int b = block * 5;
            byte v0 = vals[c];
            byte v1 = vals[c + 1];
            byte v2 = vals[c + 2];
            byte v3 = vals[c + 3];
            byte v4 = vals[c + 4];
            byte v5 = vals[c + 5];
            byte v6 = vals[c + 6];
            byte v7 = vals[c + 7];

            output[b]     = (byte)((v0 << 3) | (v1 >> 2));
            output[b + 1] = (byte)(((v1 & 0x03) << 6) | (v2 << 1) | (v3 >> 4));
            output[b + 2] = (byte)(((v3 & 0x0F) << 4) | (v4 >> 1));
            output[b + 3] = (byte)(((v4 & 0x01) << 7) | (v5 << 2) | (v6 >> 3));
            output[b + 4] = (byte)(((v6 & 0x07) << 5) | v7);
        }
        bytesWritten = blocks * 5;
        return true;
    }

    internal static bool TryDecode20(string text, Span<byte> out20)
    {
        if (out20.Length < ReedSolomonCodec.CodewordLength) return false;
        return TryDecode(text, out20.Slice(0, ReedSolomonCodec.CodewordLength), out int written)
            && written == ReedSolomonCodec.CodewordLength;
    }
}

internal static class CatCodec
{
    internal const string Prefix = "OC-CAT-";
    internal const byte CurrentVersion = 1;

    static readonly string[] OfficialScenes =
    {
        null,            // 0 reserved/invalid
        "Xiasha",        // 1
        "Jiaogong",      // 2
        "Tonglu",        // 3
        "GdutDxc",       // 4
        "YnuChenggong",  // 5
        "ScutGzic",      // 6
        "GdutLongdong",  // 7
        "GdutJieyang",   // 8
        "GdutDongfeng",  // 9
        "YnuDonglu",     // 10
        "XisuChangan",   // 11
        "XisuYanta"      // 12
    };

    internal static string Encode(in CatFrame frame)
    {
        Span<byte> bytes20 = stackalloc byte[ReedSolomonCodec.CodewordLength];
        PackInto(in frame, bytes20);
        string raw32 = CrockfordBase32.Encode20(bytes20);
        var sb = new StringBuilder(Prefix.Length + 35);
        sb.Append(Prefix);
        sb.Append(raw32, 0, 8);
        sb.Append('-');
        sb.Append(raw32, 8, 8);
        sb.Append('-');
        sb.Append(raw32, 16, 8);
        sb.Append('-');
        sb.Append(raw32, 24, 8);
        return sb.ToString();
    }

    internal static FrameDegradeLevel TryDecode(string text, out CatFrame frame, out int correctedBytes)
    {
        frame = default;
        correctedBytes = 0;
        if (string.IsNullOrWhiteSpace(text)) return FrameDegradeLevel.L5_InvalidRejected;

        string payload = StripPrefix(text.Trim());
        Span<byte> bytes20 = stackalloc byte[ReedSolomonCodec.CodewordLength];
        if (!CrockfordBase32.TryDecode20(payload, bytes20))
            return FrameDegradeLevel.L5_InvalidRejected;

        return DecodeBytesInternal(bytes20, out frame, out correctedBytes);
    }

    internal static bool TryDecodeBytes(ReadOnlySpan<byte> frame20, out CatFrame frame, out int correctedBytes)
    {
        var level = DecodeBytesInternal(frame20, out frame, out correctedBytes);
        return level <= FrameDegradeLevel.L3_PartialLexiconFallback;
    }

    internal static ushort CampusIdForScene(string scene)
    {
        if (string.IsNullOrWhiteSpace(scene)) return 0;
        string trimmed = scene.Trim();
        for (int i = 1; i < OfficialScenes.Length; i++)
        {
            if (string.Equals(OfficialScenes[i], trimmed, StringComparison.OrdinalIgnoreCase))
                return (ushort)i;
        }

        // Deterministic FNV-1a 32-bit hash into community range [1024..16383]
        uint hash = 2166136261u;
        byte[] utf8 = Encoding.UTF8.GetBytes(trimmed);
        for (int i = 0; i < utf8.Length; i++)
        {
            hash ^= utf8[i];
            hash *= 16777619u;
        }
        return (ushort)(1024u + (hash % 15360u));
    }

    internal static string SceneForCampusId(ushort campusId) =>
        campusId >= 1 && campusId < OfficialScenes.Length ? OfficialScenes[campusId] : null;

    internal static byte[] PackBytes(in CatFrame frame)
    {
        var result = new byte[ReedSolomonCodec.CodewordLength];
        PackInto(in frame, result);
        return result;
    }

    static void PackInto(in CatFrame frame, Span<byte> out20)
    {
        Span<byte> data16 = stackalloc byte[ReedSolomonCodec.DataLength];
        data16.Clear();

        byte version = frame.Version == 0 ? CurrentVersion : (byte)(frame.Version & 0x0F);
        WriteBits(data16, 0, 4, version);
        WriteBits(data16, 4, 14, (ulong)(frame.CampusId & 0x3FFF));
        WriteBits(data16, 18, 3, (ulong)(frame.InkPalette & 0x07));
        WriteBits(data16, 21, 3, (ulong)(frame.ScenicMotif & 0x07));
        WriteBits(data16, 24, 38, frame.Visual.Packed38 & CatVisualCore.ValidMask38);
        WriteBits(data16, 62, 2, (ulong)((byte)frame.Temperament & 0x03));
        WriteBits(data16, 64, 2, (ulong)((byte)frame.Status & 0x03));
        WriteBits(data16, 66, 8, frame.HauntDay);
        WriteBits(data16, 74, 8, frame.HauntDusk);
        WriteBits(data16, 82, 8, frame.HauntNight);
        WriteBits(data16, 90, 8, frame.HauntRain);
        WriteBits(data16, 98, 7, (ulong)(frame.NickPrefixId & 0x7F));
        WriteBits(data16, 105, 7, (ulong)(frame.NickStemId & 0x7F));

        ushort crc = Crc16Ccitt.Compute(data16.Slice(0, 14));
        data16[14] = (byte)(crc >> 8);
        data16[15] = (byte)(crc & 0xFF);

        ReedSolomonCodec.Encode20(data16, out20);
    }

    static FrameDegradeLevel DecodeBytesInternal(ReadOnlySpan<byte> frame20, out CatFrame frame, out int correctedBytes)
    {
        frame = default;
        correctedBytes = 0;
        if (frame20.Length != ReedSolomonCodec.CodewordLength)
            return FrameDegradeLevel.L5_InvalidRejected;

        Span<byte> repaired = stackalloc byte[ReedSolomonCodec.CodewordLength];
        frame20.CopyTo(repaired);

        if (!ReedSolomonCodec.TryDecode20(repaired, out correctedBytes))
            return FrameDegradeLevel.L5_InvalidRejected;

        ushort expectedCrc = (ushort)((repaired[14] << 8) | repaired[15]);
        ushort actualCrc = Crc16Ccitt.Compute(repaired.Slice(0, 14));
        if (expectedCrc != actualCrc)
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        byte version = (byte)ReadBits(repaired, 0, 4);
        if (version == 0)
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        ushort campusId = (ushort)ReadBits(repaired, 4, 14);
        if (version > CurrentVersion)
        {
            frame = new CatFrame
            {
                Version = version,
                CampusId = campusId,
                RawBytes20 = repaired.ToArray()
            };
            return FrameDegradeLevel.L4_FutureMajorEnvelope;
        }

        if (campusId == 0)
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        byte inkPalette = (byte)ReadBits(repaired, 18, 3);
        byte scenicMotif = (byte)ReadBits(repaired, 21, 3);
        ulong visualRaw = ReadBits(repaired, 24, 38);
        if (!CatVisualCore.TryUnpack(visualRaw, out CatVisualCore visual))
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        byte temperamentRaw = (byte)ReadBits(repaired, 62, 2);
        byte statusRaw = (byte)ReadBits(repaired, 64, 2);
        if (statusRaw > (byte)CatMascotStatus.ForeverOnPaper)
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        byte hauntDay = (byte)ReadBits(repaired, 66, 8);
        byte hauntDusk = (byte)ReadBits(repaired, 74, 8);
        byte hauntNight = (byte)ReadBits(repaired, 82, 8);
        byte hauntRain = (byte)ReadBits(repaired, 90, 8);
        byte nickPrefixId = (byte)ReadBits(repaired, 98, 7);
        byte nickStemId = (byte)ReadBits(repaired, 105, 7);

        if (!CatNicknameTable.IsAllowed(nickPrefixId, nickStemId))
        {
            correctedBytes = 0;
            return FrameDegradeLevel.L5_InvalidRejected;
        }

        frame = new CatFrame
        {
            Version = version,
            CampusId = campusId,
            InkPalette = inkPalette,
            ScenicMotif = scenicMotif,
            Visual = visual,
            Temperament = (CatTemperament)temperamentRaw,
            Status = (CatMascotStatus)statusRaw,
            HauntDay = hauntDay,
            HauntDusk = hauntDusk,
            HauntNight = hauntNight,
            HauntRain = hauntRain,
            NickPrefixId = nickPrefixId,
            NickStemId = nickStemId,
            RawBytes20 = repaired.ToArray()
        };

        if (visual.Keepsake >= CatAtelierText.KnownKeepsakeCount)
            return FrameDegradeLevel.L3_PartialLexiconFallback;

        string scene = SceneForCampusId(campusId);
        if (scene == null)
            return FrameDegradeLevel.L2_UnknownCampusStamp;

        var pack = CampusPackages.Package(scene);
        if (pack != null && !CampusPackages.Installed(pack) && !CampusPackages.Ready(scene))
            return FrameDegradeLevel.L1_CatalogKnownPackMissing;

        return FrameDegradeLevel.L0_FullNative;
    }

    static string StripPrefix(string trimmed)
    {
        if (trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return trimmed.Substring(Prefix.Length);
        if (trimmed.Length > 6 && trimmed.StartsWith("OC-CAT", StringComparison.OrdinalIgnoreCase)
            && char.IsWhiteSpace(trimmed[6]))
            return trimmed.Substring(6);
        return trimmed;
    }

    static void WriteBits(Span<byte> buffer, int bitOffset, int bitCount, ulong value)
    {
        for (int i = 0; i < bitCount; i++)
        {
            if (((value >> i) & 1UL) != 0UL)
            {
                int pos = bitOffset + i;
                buffer[pos >> 3] |= (byte)(1 << (pos & 7));
            }
        }
    }

    static ulong ReadBits(ReadOnlySpan<byte> buffer, int bitOffset, int bitCount)
    {
        ulong result = 0UL;
        for (int i = 0; i < bitCount; i++)
        {
            int pos = bitOffset + i;
            if (((buffer[pos >> 3] >> (pos & 7)) & 1) != 0)
                result |= 1UL << i;
        }
        return result;
    }
}
