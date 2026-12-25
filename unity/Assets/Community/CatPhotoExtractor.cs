using System;
using UnityEngine;

internal readonly struct CatPhotoEstimate
{
    internal readonly CatVisualCore Core;
    internal readonly float ColorConfidence;
    internal readonly float PatternConfidence;
    internal readonly float EarConfidence;
    internal readonly float TailConfidence;
    internal readonly bool FrontalPose;

    internal CatPhotoEstimate(
        CatVisualCore core,
        float colorConfidence,
        float patternConfidence,
        float earConfidence,
        float tailConfidence,
        bool frontalPose)
    {
        Core = core;
        ColorConfidence = Mathf.Clamp01(colorConfidence);
        PatternConfidence = Mathf.Clamp01(patternConfidence);
        EarConfidence = Mathf.Clamp01(earConfidence);
        TailConfidence = Mathf.Clamp01(tailConfidence);
        FrontalPose = frontalPose;
    }
}

internal static class CatPhotoExtractor
{
    internal const int MaxImageBytes = 16 * 1024 * 1024;
    internal const int WorkingSize = 256;
    const int MinDimension = 8;

    enum ColorFamily : byte
    {
        Light = 0,
        Warm = 1,
        Dark = 2,
        Mid = 3
    }

    struct ClusterStats
    {
        public double MeanL, MeanA, MeanB;
        public double VarL, VarA, VarB;
        public int Count;
    }

    struct ZoneSummary
    {
        public int PixelCount;
        public int LightCount;
        public int WarmCount;
        public int DarkCount;
        public int MidCount;
        public double SumL, SumA, SumB;
        public double SumL2;
    }

    internal static bool TryExtractFromEncodedImage(ReadOnlySpan<byte> imageBytes, out CatPhotoEstimate estimate)
    {
        estimate = default;
        if (imageBytes.IsEmpty || imageBytes.Length > MaxImageBytes)
            return false;

        byte[] encodedBuffer = null;
        Texture2D tex = null;
        Color32[] sourcePixels = null;
        Color32[] downsampled = null;
        try
        {
            encodedBuffer = new byte[imageBytes.Length];
            imageBytes.CopyTo(encodedBuffer);

            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, encodedBuffer, false))
                return false;

            int w = tex.width;
            int h = tex.height;
            if (w < MinDimension || h < MinDimension)
                return false;

            sourcePixels = tex.GetPixels32();
            if (sourcePixels == null || sourcePixels.Length < w * h)
                return false;

            downsampled = new Color32[WorkingSize * WorkingSize];
            BoxDownsample(sourcePixels, w, h, downsampled, WorkingSize, WorkingSize);

            return TryExtractFromWorkingGrid(downsampled, out estimate);
        }
        catch (Exception)
        {
            estimate = default;
            return false;
        }
        finally
        {
            if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            if (encodedBuffer != null) Array.Clear(encodedBuffer, 0, encodedBuffer.Length);
            if (sourcePixels != null) Array.Clear(sourcePixels, 0, sourcePixels.Length);
            if (downsampled != null) Array.Clear(downsampled, 0, downsampled.Length);
        }
    }

    internal static bool TryExtractFromPixels(Color32[] pixels, int width, int height, out CatPhotoEstimate estimate)
    {
        estimate = default;
        if (pixels == null || width < MinDimension || height < MinDimension || pixels.Length < width * height)
            return false;

        Color32[] working = null;
        try
        {
            working = new Color32[WorkingSize * WorkingSize];
            if (width == WorkingSize && height == WorkingSize)
                Array.Copy(pixels, 0, working, 0, working.Length);
            else
                BoxDownsample(pixels, width, height, working, WorkingSize, WorkingSize);

            return TryExtractFromWorkingGrid(working, out estimate);
        }
        finally
        {
            if (working != null) Array.Clear(working, 0, working.Length);
        }
    }

    // Unity Texture2D.GetPixels32 layout: y=0 is bottom (paws), y=WorkingSize-1 is top (ears).
    static bool TryExtractFromWorkingGrid(Color32[] work, out CatPhotoEstimate estimate)
    {
        estimate = default;
        const int n = WorkingSize * WorkingSize;

        float[] labL = null;
        float[] labA = null;
        float[] labB = null;
        bool[] fgMask = null;
        bool[] tempMask = null;
        byte[] stockMap = null;
        byte[] familyMap = null;
        int[] topContour = null;
        int[] globalHist = null;
        int[] weightedHist = null;
        int[] pawSliceTotal = null;
        int[] pawSliceLight = null;

        try
        {
            labL = new float[n];
            labA = new float[n];
            labB = new float[n];
            fgMask = new bool[n];
            tempMask = new bool[n];
            stockMap = new byte[n];
            familyMap = new byte[n];
            topContour = new int[WorkingSize];
            globalHist = new int[CatStockPalette.Count];
            weightedHist = new int[CatStockPalette.Count];
            pawSliceTotal = new int[4];
            pawSliceLight = new int[4];

            for (int i = 0; i < n; i++)
            {
                CatStockPalette.SrgbToLab(work[i], out double l, out double a, out double b);
                labL[i] = (float)l;
                labA[i] = (float)a;
                labB[i] = (float)b;
            }

            // 1. Border 4-cluster background sampling (top, bottom, left, right 8% strips)
            const int border = WorkingSize / 12; // ~21 px
            ClusterStats bgTop = ComputeRegionCluster(labL, labA, labB, 0, WorkingSize, WorkingSize - border, WorkingSize);
            ClusterStats bgBottom = ComputeRegionCluster(labL, labA, labB, 0, WorkingSize, 0, border);
            ClusterStats bgLeft = ComputeRegionCluster(labL, labA, labB, 0, border, border, WorkingSize - border);
            ClusterStats bgRight = ComputeRegionCluster(labL, labA, labB, WorkingSize - border, WorkingSize, border, WorkingSize - border);

            // 2. Mahalanobis + Euclidean saliency foreground mask
            int fgCount = 0;
            for (int y = 0; y < WorkingSize; y++)
            {
                float ny = (y + 0.5f) / WorkingSize - 0.5f;
                int row = y * WorkingSize;
                for (int x = 0; x < WorkingSize; x++)
                {
                    int idx = row + x;
                    float l = labL[idx];
                    float a = labA[idx];
                    float b = labB[idx];

                    float dMah = MinMahalanobis(l, a, b, bgTop, bgBottom, bgLeft, bgRight);
                    float dEuc = MinEuclidean(l, a, b, bgTop, bgBottom, bgLeft, bgRight);

                    float nx = (x + 0.5f) / WorkingSize - 0.5f;
                    float r2 = nx * nx + ny * ny;
                    float centerBonus = r2 < 0.16f ? 1.15f : (r2 < 0.28f ? 1.0f : 0.80f);

                    bool isFg = (dEuc * centerBonus > 15.0f && dMah * centerBonus > 2.15f)
                        || (dEuc * centerBonus > 24.0f);
                    fgMask[idx] = isFg;
                    if (isFg) fgCount++;
                }
            }

            // Morphological noise cleanup (remove isolated spikes, fill 1px holes)
            fgCount = CleanMask(fgMask, tempMask);

            bool usedFallbackMask = false;
            if (fgCount < (int)(n * 0.03f) || fgCount > (int)(n * 0.96f))
            {
                usedFallbackMask = true;
                fgCount = FillCentralEllipseMask(fgMask);
            }

            // Compute foreground bounding box and horizontal center of mass
            int minX = WorkingSize, maxX = -1, minY = WorkingSize, maxY = -1;
            double sumFgX = 0.0;
            for (int y = 0; y < WorkingSize; y++)
            {
                int row = y * WorkingSize;
                for (int x = 0; x < WorkingSize; x++)
                {
                    if (!fgMask[row + x]) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    sumFgX += x;
                }
            }
            if (maxX <= minX || maxY <= minY || fgCount == 0)
                return false;

            int bw = maxX - minX + 1;
            int bh = maxY - minY + 1;

            // 3. Constrained gray-world white balance estimated from near-neutral pixels
            ComputeConstrainedWhiteBalance(work, labL, labA, labB, out float gainR, out float gainG, out float gainB);

            // 4. Quantize foreground pixels into 15 natural stocks (TealMoss = 3 strictly excluded)
            double totalDeltaE = 0.0;
            for (int y = minY; y <= maxY; y++)
            {
                int row = y * WorkingSize;
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = row + x;
                    if (!fgMask[idx]) continue;

                    Color32 raw = work[idx];
                    Color32 balanced = new Color32(
                        ClampChannel(raw.r * gainR),
                        ClampChannel(raw.g * gainG),
                        ClampChannel(raw.b * gainB),
                        255);

                    CatStockPalette.SrgbToLab(balanced, out double bl, out double ba, out double bb);
                    labL[idx] = (float)bl;
                    labA[idx] = (float)ba;
                    labB[idx] = (float)bb;

                    byte stock = CatStockPalette.FindNearestNaturalStockLab(bl, ba, bb, out float de);
                    stockMap[idx] = stock;
                    familyMap[idx] = (byte)ClassifyFamily(stock);
                    globalHist[stock]++;
                    totalDeltaE += de;
                }
            }

            // 5. 7 anatomical zone sampling within foreground bbox
            // Zones: 0=LeftEar, 1=RightEar, 2=Forehead, 3=Muzzle, 4=Chest, 5=BackFlanks, 6=BottomPaws
            var zLeftEar = new ZoneSummary();
            var zRightEar = new ZoneSummary();
            var zForehead = new ZoneSummary();
            var zMuzzle = new ZoneSummary();
            var zChest = new ZoneSummary();
            var zBack = new ZoneSummary();
            var zPaws = new ZoneSummary();

            int totalLight = 0, totalWarm = 0, totalDark = 0;

            for (int y = minY; y <= maxY; y++)
            {
                float v = (y - minY) / (float)Math.Max(1, bh - 1);
                int row = y * WorkingSize;
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = row + x;
                    if (!fgMask[idx]) continue;
                    float u = (x - minX) / (float)Math.Max(1, bw - 1);

                    byte stock = stockMap[idx];
                    ColorFamily fam = (ColorFamily)familyMap[idx];
                    if (fam == ColorFamily.Light) totalLight++;
                    else if (fam == ColorFamily.Warm) totalWarm++;
                    else if (fam == ColorFamily.Dark) totalDark++;

                    float l = labL[idx];
                    float a = labA[idx];
                    float b = labB[idx];

                    bool inZone = false;
                    if (v >= 0.78f && u >= 0.10f && u <= 0.45f)
                    {
                        AccumulateZone(ref zLeftEar, fam, l, a, b);
                        weightedHist[stock] += 1;
                        inZone = true;
                    }
                    else if (v >= 0.78f && u >= 0.55f && u <= 0.90f)
                    {
                        AccumulateZone(ref zRightEar, fam, l, a, b);
                        weightedHist[stock] += 1;
                        inZone = true;
                    }
                    else if (v >= 0.62f && v <= 0.85f && u >= 0.25f && u <= 0.75f)
                    {
                        AccumulateZone(ref zForehead, fam, l, a, b);
                        weightedHist[stock] += 3;
                        inZone = true;
                    }
                    else if (v >= 0.46f && v < 0.62f && u >= 0.28f && u <= 0.72f)
                    {
                        AccumulateZone(ref zMuzzle, fam, l, a, b);
                        weightedHist[stock] += 2;
                        inZone = true;
                    }
                    else if (v >= 0.22f && v < 0.46f && u >= 0.28f && u <= 0.72f)
                    {
                        AccumulateZone(ref zChest, fam, l, a, b);
                        weightedHist[stock] += 1;
                        inZone = true;
                    }
                    else if (v < 0.22f && u >= 0.10f && u <= 0.90f)
                    {
                        AccumulateZone(ref zPaws, fam, l, a, b);
                        weightedHist[stock] += 1;
                        int slice = Math.Min(3, Math.Max(0, (int)((u - 0.10f) / 0.20f)));
                        pawSliceTotal[slice]++;
                        if (fam == ColorFamily.Light) pawSliceLight[slice]++;
                        inZone = true;
                    }

                    if (!inZone || (v >= 0.25f && v <= 0.75f && (u < 0.28f || u > 0.72f)))
                    {
                        AccumulateZone(ref zBack, fam, l, a, b);
                        weightedHist[stock] += 3;
                    }
                }
            }

            // 6. Heterochromatic spatial correlation length (distinguishes calico blocks vs tortoiseshell mottling)
            int adjTotal = 0;
            int adjDiff = 0;
            double gradH = 0.0, gradV = 0.0;
            int gradSamples = 0;
            for (int y = minY; y < maxY; y++)
            {
                int row = y * WorkingSize;
                int rowUp = (y + 1) * WorkingSize;
                for (int x = minX; x < maxX; x++)
                {
                    int idx = row + x;
                    if (!fgMask[idx]) continue;
                    byte f0 = familyMap[idx];
                    float l0 = labL[idx];
                    if (fgMask[idx + 1])
                    {
                        adjTotal++;
                        if (familyMap[idx + 1] != f0) adjDiff++;
                        gradH += Math.Abs(labL[idx + 1] - l0);
                        gradSamples++;
                    }
                    if (fgMask[rowUp + x])
                    {
                        adjTotal++;
                        if (familyMap[rowUp + x] != f0) adjDiff++;
                        gradV += Math.Abs(labL[rowUp + x] - l0);
                    }
                }
            }

            float fgCharLength = Mathf.Sqrt(Math.Max(64, fgCount));
            float corrLength = adjTotal / (float)Math.Max(1, adjDiff);
            float normCorrLength = corrLength / fgCharLength;
            float meanGradH = gradSamples > 0 ? (float)(gradH / gradSamples) : 0f;
            float meanGradV = gradSamples > 0 ? (float)(gradV / gradSamples) : 0f;

            // 7. Determine coat stocks and pattern
            float lightRatio = totalLight / (float)fgCount;
            float warmRatio = totalWarm / (float)fgCount;
            float darkRatio = totalDark / (float)fgCount;

            byte dominantWarm = BestStockInFamily(weightedHist, globalHist, ColorFamily.Warm, 1);
            byte dominantDark = BestStockInFamily(weightedHist, globalHist, ColorFamily.Dark, 4);
            byte dominantLight = BestStockInFamily(weightedHist, globalHist, ColorFamily.Light, 0);
            byte dominantOverall = BestOverallNaturalStock(weightedHist, globalHist);

            float chestWhite = ZoneRatio(zChest.LightCount, zChest.PixelCount);
            float muzzleWhite = ZoneRatio(zMuzzle.LightCount, zMuzzle.PixelCount);
            float foreheadWhite = ZoneRatio(zForehead.LightCount, zForehead.PixelCount);
            float pawsWhite = ZoneRatio(zPaws.LightCount, zPaws.PixelCount);

            byte baseStock = dominantOverall;
            byte secondaryStock = 0;
            CatCoatPattern pattern;
            float patternConfidence;

            if (warmRatio >= 0.12f && darkRatio >= 0.12f)
            {
                if (lightRatio >= 0.14f && normCorrLength >= 0.12f)
                {
                    pattern = CatCoatPattern.CalicoPatchwork;
                    baseStock = dominantWarm;
                    secondaryStock = 1; // InkBlack contrast patch
                    patternConfidence = Mathf.Clamp01(0.65f + 0.35f * Mathf.Clamp01((normCorrLength - 0.10f) / 0.20f));
                }
                else
                {
                    pattern = CatCoatPattern.TortoiseshellGold;
                    baseStock = dominantDark;
                    secondaryStock = 2; // WarmGinger flecks
                    patternConfidence = Mathf.Clamp01(0.65f + 0.35f * Mathf.Clamp01((0.18f - normCorrLength) / 0.14f));
                }
            }
            else if (darkRatio >= 0.20f && lightRatio >= 0.16f)
            {
                if (lightRatio >= 0.55f && zForehead.DarkCount > zForehead.LightCount)
                {
                    pattern = CatCoatPattern.CloudOverSnow;
                    baseStock = dominantLight;
                    secondaryStock = 1; // InkBlack
                    patternConfidence = 0.78f;
                }
                else if (chestWhite >= 0.35f && pawsWhite >= 0.30f && foreheadWhite < 0.25f)
                {
                    pattern = CatCoatPattern.TuxedoSheriff;
                    baseStock = dominantDark;
                    secondaryStock = 0; // CreamWhite
                    patternConfidence = 0.82f;
                }
                else if (muzzleWhite >= 0.30f && foreheadWhite >= 0.15f && foreheadWhite <= 0.75f)
                {
                    pattern = CatCoatPattern.BlackWhiteBangs;
                    baseStock = dominantDark;
                    secondaryStock = 0; // CreamWhite
                    patternConfidence = 0.80f;
                }
                else if (lightRatio >= 0.45f)
                {
                    pattern = CatCoatPattern.SaddleHeart;
                    baseStock = dominantLight;
                    secondaryStock = 1; // InkBlack
                    patternConfidence = 0.72f;
                }
                else
                {
                    pattern = CatCoatPattern.TuxedoSheriff;
                    baseStock = dominantDark;
                    secondaryStock = 0;
                    patternConfidence = 0.70f;
                }
            }
            else if (warmRatio >= 0.20f && lightRatio >= 0.18f)
            {
                pattern = CatCoatPattern.GingerWhiteBangs;
                baseStock = dominantWarm;
                secondaryStock = 0; // CreamWhite
                patternConfidence = 0.80f;
            }
            else if (IsSiamesePointed(zForehead, zMuzzle, zLeftEar, zRightEar, zChest, zBack))
            {
                pattern = CatCoatPattern.SiameseToasted;
                baseStock = 10; // Parchment
                secondaryStock = 7; // Charcoal
                patternConfidence = 0.74f;
            }
            else
            {
                float zoneStdL = ZoneStdDevL(zBack.PixelCount > 24 ? zBack : zForehead);
                if (zoneStdL >= 9.5f && (meanGradH >= 3.2f || meanGradV >= 3.2f))
                {
                    bool mackerel = meanGradH >= meanGradV * 1.15f;
                    pattern = mackerel ? CatCoatPattern.MackerelTabby : CatCoatPattern.ClassicTabby;
                    baseStock = dominantOverall;
                    secondaryStock = ChooseTabbySecondary(baseStock);
                    patternConfidence = Mathf.Clamp01(0.55f + (zoneStdL - 9.5f) / 25f);
                }
                else if (zoneStdL >= 6.5f && zBack.PixelCount > 20 && zChest.PixelCount > 20
                    && (zChest.SumL / zChest.PixelCount) - (zBack.SumL / zBack.PixelCount) >= 9.0)
                {
                    pattern = CatCoatPattern.ShadedEdge;
                    baseStock = dominantOverall;
                    secondaryStock = 4; // SilverGrey shading
                    patternConfidence = 0.62f;
                }
                else
                {
                    pattern = CatCoatPattern.Solid;
                    baseStock = dominantOverall;
                    secondaryStock = 0;
                    patternConfidence = Mathf.Clamp01(0.75f + 0.20f * (1f - Mathf.Clamp01(zoneStdL / 15f)));
                }
            }

            // Guarantee TealMoss is never emitted
            if (baseStock == CatStockPalette.TealMossIndex)
                baseStock = 6; // SilverGrey safe natural fallback

            // 8. Bib style and paw white socks
            byte bibStyle = 0;
            if (ClassifyFamily(baseStock) != ColorFamily.Light)
            {
                if (chestWhite >= 0.68f) bibStyle = 3;
                else if (chestWhite >= 0.42f) bibStyle = 2;
                else if (chestWhite >= 0.18f) bibStyle = 1;
            }

            byte pawMask = 0;
            if (ClassifyFamily(baseStock) != ColorFamily.Light)
            {
                for (int s = 0; s < 4; s++)
                {
                    if (pawSliceTotal[s] > 4 && (pawSliceLight[s] / (float)pawSliceTotal[s]) >= 0.38f)
                        pawMask |= (byte)(1 << s);
                }
            }

            // 9. Eye color, nose ink, paw pad ink
            byte eyeLeft = DetectEyeColor(work, fgMask, minX, minY, bw, bh, 0.28f, 0.46f, 0.56f, 0.70f);
            byte eyeRight = DetectEyeColor(work, fgMask, minX, minY, bw, bh, 0.54f, 0.72f, 0.56f, 0.70f);
            byte noseInk = (byte)(ClassifyFamily(baseStock) == ColorFamily.Dark && muzzleWhite < 0.35f ? 1 : 0);
            byte pawPadInk = (byte)(ClassifyFamily(baseStock) == ColorFamily.Dark && pawMask == 0 ? 1 : 0);

            // 10. Pose symmetry & TNR ear-tipping analysis (conservative fallback to IntactPointed)
            float comU = (float)((sumFgX / fgCount - minX) / Math.Max(1, bw));
            float aspect = bw / (float)Math.Max(1, bh);
            bool hasEarMass = zLeftEar.PixelCount >= 24 && zRightEar.PixelCount >= 24;
            bool frontalPose = !usedFallbackMask && hasEarMass && Math.Abs(comU - 0.5f) <= 0.16f && aspect >= 0.42f && aspect <= 1.65f;

            CatEarSwitch earSwitch = AnalyzeEars(fgMask, topContour, minX, maxX, minY, maxY, frontalPose, out float earConfidence);

            // 11. Tail silhouette estimation
            CatTailStyle tailStyle = AnalyzeTail(fgMask, minX, maxX, minY, maxY, frontalPose, out float tailConfidence);

            float meanDeltaE = (float)(totalDeltaE / fgCount);
            float fgRatio = fgCount / (float)n;
            float colorConfidence = Mathf.Clamp01(1f - meanDeltaE / 42f) * Mathf.Clamp01(fgRatio / 0.10f);
            if (usedFallbackMask)
            {
                colorConfidence *= 0.80f;
                patternConfidence *= 0.75f;
            }

            var core = new CatVisualCore(
                baseStock: baseStock,
                pattern: pattern,
                secondaryStock: secondaryStock,
                pawMask: pawMask,
                bibStyle: bibStyle,
                pawPadInk: pawPadInk,
                eyeLeft: eyeLeft,
                eyeRight: eyeRight,
                eyeShape: 0,
                noseInk: noseInk,
                beautyMark: 0,
                ear: earSwitch,
                tail: tailStyle,
                keepsake: 0);

            estimate = new CatPhotoEstimate(
                core,
                colorConfidence,
                patternConfidence,
                earConfidence,
                tailConfidence,
                frontalPose);
            return true;
        }
        finally
        {
            if (labL != null) Array.Clear(labL, 0, labL.Length);
            if (labA != null) Array.Clear(labA, 0, labA.Length);
            if (labB != null) Array.Clear(labB, 0, labB.Length);
            if (fgMask != null) Array.Clear(fgMask, 0, fgMask.Length);
            if (tempMask != null) Array.Clear(tempMask, 0, tempMask.Length);
            if (stockMap != null) Array.Clear(stockMap, 0, stockMap.Length);
            if (familyMap != null) Array.Clear(familyMap, 0, familyMap.Length);
            if (topContour != null) Array.Clear(topContour, 0, topContour.Length);
            if (globalHist != null) Array.Clear(globalHist, 0, globalHist.Length);
            if (weightedHist != null) Array.Clear(weightedHist, 0, weightedHist.Length);
            if (pawSliceTotal != null) Array.Clear(pawSliceTotal, 0, pawSliceTotal.Length);
            if (pawSliceLight != null) Array.Clear(pawSliceLight, 0, pawSliceLight.Length);
        }
    }

    static void BoxDownsample(Color32[] src, int sw, int sh, Color32[] dst, int dw, int dh)
    {
        float scaleX = sw / (float)dw;
        float scaleY = sh / (float)dh;

        for (int dy = 0; dy < dh; dy++)
        {
            int sy0 = Math.Min(sh - 1, (int)(dy * scaleY));
            int sy1 = Math.Min(sh, Math.Max(sy0 + 1, (int)((dy + 1) * scaleY)));
            int dstRow = dy * dw;

            for (int dx = 0; dx < dw; dx++)
            {
                int sx0 = Math.Min(sw - 1, (int)(dx * scaleX));
                int sx1 = Math.Min(sw, Math.Max(sx0 + 1, (int)((dx + 1) * scaleX)));

                int sumR = 0, sumG = 0, sumB = 0, count = 0;
                for (int sy = sy0; sy < sy1; sy++)
                {
                    int srcRow = sy * sw;
                    for (int sx = sx0; sx < sx1; sx++)
                    {
                        Color32 c = src[srcRow + sx];
                        sumR += c.r;
                        sumG += c.g;
                        sumB += c.b;
                        count++;
                    }
                }
                int inv = Math.Max(1, count);
                dst[dstRow + dx] = new Color32((byte)(sumR / inv), (byte)(sumG / inv), (byte)(sumB / inv), 255);
            }
        }
    }

    static ClusterStats ComputeRegionCluster(float[] labL, float[] labA, float[] labB, int x0, int x1, int y0, int y1)
    {
        double sumL = 0, sumA = 0, sumB = 0;
        int count = 0;
        for (int y = y0; y < y1; y++)
        {
            int row = y * WorkingSize;
            for (int x = x0; x < x1; x++)
            {
                int idx = row + x;
                sumL += labL[idx];
                sumA += labA[idx];
                sumB += labB[idx];
                count++;
            }
        }
        if (count == 0)
            return new ClusterStats { VarL = 36.0, VarA = 36.0, VarB = 36.0 };

        double meanL = sumL / count;
        double meanA = sumA / count;
        double meanB = sumB / count;
        double varL = 0, varA = 0, varB = 0;
        for (int y = y0; y < y1; y++)
        {
            int row = y * WorkingSize;
            for (int x = x0; x < x1; x++)
            {
                int idx = row + x;
                double dl = labL[idx] - meanL;
                double da = labA[idx] - meanA;
                double db = labB[idx] - meanB;
                varL += dl * dl;
                varA += da * da;
                varB += db * db;
            }
        }

        const double minVar = 25.0;
        return new ClusterStats
        {
            MeanL = meanL,
            MeanA = meanA,
            MeanB = meanB,
            VarL = Math.Max(minVar, varL / count),
            VarA = Math.Max(minVar, varA / count),
            VarB = Math.Max(minVar, varB / count),
            Count = count
        };
    }

    static float MinMahalanobis(float l, float a, float b, in ClusterStats c0, in ClusterStats c1, in ClusterStats c2, in ClusterStats c3)
    {
        float d0 = Mahalanobis(l, a, b, in c0);
        float d1 = Mahalanobis(l, a, b, in c1);
        float d2 = Mahalanobis(l, a, b, in c2);
        float d3 = Mahalanobis(l, a, b, in c3);
        return Math.Min(Math.Min(d0, d1), Math.Min(d2, d3));
    }

    static float Mahalanobis(float l, float a, float b, in ClusterStats c)
    {
        double dl = l - c.MeanL;
        double da = a - c.MeanA;
        double db = b - c.MeanB;
        return (float)Math.Sqrt((dl * dl) / c.VarL + (da * da) / c.VarA + (db * db) / c.VarB);
    }

    static float MinEuclidean(float l, float a, float b, in ClusterStats c0, in ClusterStats c1, in ClusterStats c2, in ClusterStats c3)
    {
        float d0 = Euclidean(l, a, b, in c0);
        float d1 = Euclidean(l, a, b, in c1);
        float d2 = Euclidean(l, a, b, in c2);
        float d3 = Euclidean(l, a, b, in c3);
        return Math.Min(Math.Min(d0, d1), Math.Min(d2, d3));
    }

    static float Euclidean(float l, float a, float b, in ClusterStats c)
    {
        double dl = l - c.MeanL;
        double da = a - c.MeanA;
        double db = b - c.MeanB;
        return (float)Math.Sqrt(dl * dl + da * da + db * db);
    }

    static int CleanMask(bool[] mask, bool[] scratch)
    {
        int count = 0;
        for (int y = 0; y < WorkingSize; y++)
        {
            int row = y * WorkingSize;
            for (int x = 0; x < WorkingSize; x++)
            {
                if (x == 0 || y == 0 || x == WorkingSize - 1 || y == WorkingSize - 1)
                {
                    scratch[row + x] = false;
                    continue;
                }
                int neighbors = 0;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nRow = (y + dy) * WorkingSize;
                    for (int dx = -1; dx <= 1; dx++)
                        if (mask[nRow + x + dx]) neighbors++;
                }
                bool kept = neighbors >= 5;
                scratch[row + x] = kept;
                if (kept) count++;
            }
        }
        Array.Copy(scratch, mask, mask.Length);
        return count;
    }

    static int FillCentralEllipseMask(bool[] mask)
    {
        int count = 0;
        const float cx = WorkingSize * 0.5f;
        const float cy = WorkingSize * 0.5f;
        const float rx = WorkingSize * 0.38f;
        const float ry = WorkingSize * 0.40f;
        for (int y = 0; y < WorkingSize; y++)
        {
            float dy = (y - cy) / ry;
            int row = y * WorkingSize;
            for (int x = 0; x < WorkingSize; x++)
            {
                float dx = (x - cx) / rx;
                bool inside = dx * dx + dy * dy <= 1.0f;
                mask[row + x] = inside;
                if (inside) count++;
            }
        }
        return count;
    }

    static void ComputeConstrainedWhiteBalance(Color32[] work, float[] labL, float[] labA, float[] labB, out float gainR, out float gainG, out float gainB)
    {
        double sumR = 0, sumG = 0, sumB = 0;
        int neutralCount = 0;

        for (int i = 0; i < work.Length; i++)
        {
            float l = labL[i];
            if (l < 35f || l > 95f) continue;
            float chromaSq = labA[i] * labA[i] + labB[i] * labB[i];
            if (chromaSq > 196f) continue; // chroma <= 14 -> near-neutral illuminant probe

            Color32 c = work[i];
            sumR += c.r;
            sumG += c.g;
            sumB += c.b;
            neutralCount++;
        }

        if (neutralCount < 64)
        {
            gainR = gainG = gainB = 1.0f;
            return;
        }

        double meanR = Math.Max(1.0, sumR / neutralCount);
        double meanG = Math.Max(1.0, sumG / neutralCount);
        double meanB = Math.Max(1.0, sumB / neutralCount);
        double gray = (meanR + meanG + meanB) / 3.0;

        gainR = Mathf.Clamp((float)(gray / meanR), 0.88f, 1.12f);
        gainG = Mathf.Clamp((float)(gray / meanG), 0.88f, 1.12f);
        gainB = Mathf.Clamp((float)(gray / meanB), 0.88f, 1.12f);
    }

    static ColorFamily ClassifyFamily(byte stock)
    {
        switch (stock)
        {
            case 0:  // CreamWhite
            case 10: // Parchment
            case 11: // Oatmeal
            case 15: // SnowIvory
                return ColorFamily.Light;
            case 1:  // WarmGinger
            case 2:  // PaleGinger
            case 7:  // KraftBrown
            case 8:  // Caramel
            case 9:  // Cinnamon
            case 13: // Apricot
                return ColorFamily.Warm;
            case 4:  // InkBlack
            case 5:  // SlateBlue
            case 12: // Charcoal
            case 14: // Walnut
                return ColorFamily.Dark;
            default: // SilverGrey
                return ColorFamily.Mid;
        }
    }

    static void AccumulateZone(ref ZoneSummary zone, ColorFamily family, float l, float a, float b)
    {
        zone.PixelCount++;
        zone.SumL += l;
        zone.SumA += a;
        zone.SumB += b;
        zone.SumL2 += l * l;
        if (family == ColorFamily.Light) zone.LightCount++;
        else if (family == ColorFamily.Warm) zone.WarmCount++;
        else if (family == ColorFamily.Dark) zone.DarkCount++;
        else zone.MidCount++;
    }

    static float ZoneRatio(int part, int total) =>
        total > 0 ? part / (float)total : 0f;

    static float ZoneStdDevL(in ZoneSummary zone)
    {
        if (zone.PixelCount < 4) return 0f;
        double mean = zone.SumL / zone.PixelCount;
        double var = Math.Max(0.0, (zone.SumL2 / zone.PixelCount) - mean * mean);
        return (float)Math.Sqrt(var);
    }

    static byte BestOverallNaturalStock(int[] weightedHist, int[] globalHist)
    {
        byte best = 0;
        int bestScore = -1;
        for (int i = 0; i < CatStockPalette.Count; i++)
        {
            if (i == CatStockPalette.TealMossIndex) continue;
            int score = weightedHist[i] > 0 ? weightedHist[i] : globalHist[i];
            if (score > bestScore)
            {
                bestScore = score;
                best = (byte)i;
            }
        }
        return best;
    }

    static byte BestStockInFamily(int[] weightedHist, int[] globalHist, ColorFamily family, byte fallback)
    {
        byte best = fallback;
        int bestScore = -1;
        for (int i = 0; i < CatStockPalette.Count; i++)
        {
            if (i == CatStockPalette.TealMossIndex) continue;
            if (ClassifyFamily((byte)i) != family) continue;
            int score = weightedHist[i] > 0 ? weightedHist[i] : globalHist[i];
            if (score > bestScore)
            {
                bestScore = score;
                best = (byte)i;
            }
        }
        return best;
    }

    static bool IsSiamesePointed(
        in ZoneSummary forehead,
        in ZoneSummary muzzle,
        in ZoneSummary leftEar,
        in ZoneSummary rightEar,
        in ZoneSummary chest,
        in ZoneSummary back)
    {
        int pointCount = muzzle.PixelCount + leftEar.PixelCount + rightEar.PixelCount;
        int bodyCount = chest.PixelCount + back.PixelCount;
        if (pointCount < 32 || bodyCount < 64) return false;

        double pointMeanL = (muzzle.SumL + leftEar.SumL + rightEar.SumL) / pointCount;
        double bodyMeanL = (chest.SumL + back.SumL) / bodyCount;
        return bodyMeanL >= 68.0 && pointMeanL <= 46.0 && (bodyMeanL - pointMeanL) >= 20.0;
    }

    static byte ChooseTabbySecondary(byte baseStock)
    {
        switch (ClassifyFamily(baseStock))
        {
            case ColorFamily.Warm: return 5; // KraftBrown stripes
            case ColorFamily.Light: return 4; // SilverGrey stripes
            case ColorFamily.Dark: return 4; // SilverGrey contrast
            default: return 7; // Charcoal stripes
        }
    }

    static byte DetectEyeColor(Color32[] work, bool[] fgMask, int minX, int minY, int bw, int bh,
        float u0, float u1, float v0, float v1)
    {
        int x0 = Math.Max(0, minX + (int)(u0 * bw));
        int x1 = Math.Min(WorkingSize - 1, minX + (int)(u1 * bw));
        int y0 = Math.Max(0, minY + (int)(v0 * bh));
        int y1 = Math.Min(WorkingSize - 1, minY + (int)(v1 * bh));

        int greenVotes = 0, blueVotes = 0, amberVotes = 0, copperVotes = 0;
        for (int y = y0; y <= y1; y++)
        {
            int row = y * WorkingSize;
            for (int x = x0; x <= x1; x++)
            {
                int idx = row + x;
                if (!fgMask[idx]) continue;
                Color32 c = work[idx];
                Color.RGBToHSV((Color)c, out float h, out float s, out float v);
                if (s < 0.32f || v < 0.22f || v > 0.92f) continue;

                float deg = h * 360f;
                if (deg >= 85f && deg <= 165f) greenVotes++;
                else if (deg >= 180f && deg <= 245f) blueVotes++;
                else if (deg >= 32f && deg <= 62f) amberVotes++;
                else if (deg >= 12f && deg < 32f && v < 0.65f) copperVotes++;
            }
        }

        int bestVotes = 6;
        byte best = 0; // AmberGold default
        if (greenVotes > bestVotes) { bestVotes = greenVotes; best = 1; }
        if (blueVotes > bestVotes) { bestVotes = blueVotes; best = 2; }
        if (copperVotes > bestVotes) { bestVotes = copperVotes; best = 3; }
        if (amberVotes > bestVotes) { best = 0; }
        return best;
    }

    static CatEarSwitch AnalyzeEars(
        bool[] fgMask,
        int[] topContour,
        int minX,
        int maxX,
        int minY,
        int maxY,
        bool frontalPose,
        out float confidence)
    {
        confidence = 0.25f;
        if (!frontalPose)
            return CatEarSwitch.IntactPointed;

        int bw = maxX - minX + 1;
        int bh = maxY - minY + 1;
        if (bw < 32 || bh < 32)
            return CatEarSwitch.IntactPointed;

        int earBaseY = minY + (int)(0.70f * bh);
        for (int x = minX; x <= maxX; x++)
        {
            int top = -1;
            for (int y = maxY; y >= earBaseY; y--)
            {
                if (fgMask[y * WorkingSize + x])
                {
                    top = y;
                    break;
                }
            }
            topContour[x] = top;
        }

        int leftX0 = minX + (int)(0.10f * bw);
        int leftX1 = minX + (int)(0.45f * bw);
        int rightX0 = minX + (int)(0.55f * bw);
        int rightX1 = minX + (int)(0.90f * bw);

        MeasureEarTip(topContour, leftX0, leftX1, out int leftPeakY, out int leftWidth, out float leftFlat, out float leftNotch);
        MeasureEarTip(topContour, rightX0, rightX1, out int rightPeakY, out int rightWidth, out float rightFlat, out float rightNotch);

        if (leftWidth < 8 || rightWidth < 8 || leftPeakY < earBaseY + 4 || rightPeakY < earBaseY + 4)
            return CatEarSwitch.IntactPointed;

        // Require a genuine twin-ear silhouette with a lower crown valley between the ears.
        int crownX0 = minX + (int)(0.45f * bw);
        int crownX1 = minX + (int)(0.55f * bw);
        int crownMinY = maxY;
        int crownSamples = 0;
        for (int x = crownX0; x <= crownX1; x++)
        {
            int y = topContour[x];
            if (y >= 0)
            {
                if (y < crownMinY) crownMinY = y;
                crownSamples++;
            }
        }
        int tallerEar = Math.Max(leftPeakY, rightPeakY);
        if (crownSamples < 3 || (tallerEar - crownMinY) < Math.Max(4, (int)(0.03f * bh)))
            return CatEarSwitch.IntactPointed;

        float heightDelta = (rightPeakY - leftPeakY) / (float)bh; // positive => left ear shorter
        float leftTipScore = 0f;
        if (leftFlat >= 0.36f && heightDelta >= 0.03f && rightFlat <= 0.30f)
            leftTipScore = Mathf.Clamp01(0.55f + (leftFlat - 0.32f) * 0.9f + heightDelta * 2.5f);

        float rightNotchScore = 0f;
        if (rightNotch >= 0.035f && leftNotch < 0.02f)
            rightNotchScore = Mathf.Clamp01(0.55f + rightNotch * 5.0f);
        else if (rightFlat >= 0.36f && -heightDelta >= 0.03f && leftFlat <= 0.30f)
            rightNotchScore = Mathf.Clamp01(0.50f + (rightFlat - 0.32f) * 0.8f + (-heightDelta) * 2.0f);

        // Conservative threshold: low confidence always falls back to IntactPointed
        const float tnrThreshold = 0.65f;
        if (leftTipScore >= tnrThreshold && leftTipScore >= rightNotchScore)
        {
            confidence = leftTipScore;
            return CatEarSwitch.LeftEarTippedTNR;
        }
        if (rightNotchScore >= tnrThreshold && rightNotchScore > leftTipScore)
        {
            confidence = rightNotchScore;
            return CatEarSwitch.RightEarNotchedTNR;
        }

        confidence = Mathf.Clamp01(0.70f - Math.Max(leftFlat, rightFlat) * 0.4f);
        return CatEarSwitch.IntactPointed;
    }

    static void MeasureEarTip(
        int[] topContour,
        int x0,
        int x1,
        out int peakY,
        out int activeWidth,
        out float flatRatio,
        out float notchDepthRatio)
    {
        peakY = -1;
        activeWidth = 0;
        flatRatio = 0f;
        notchDepthRatio = 0f;

        for (int x = x0; x <= x1; x++)
        {
            int y = topContour[x];
            if (y >= 0)
            {
                activeWidth++;
                if (y > peakY) peakY = y;
            }
        }
        if (activeWidth < 6 || peakY < 0) return;

        int flatCols = 0;
        for (int x = x0; x <= x1; x++)
        {
            int y = topContour[x];
            if (y >= 0 && peakY - y <= 2) flatCols++;
        }
        flatRatio = flatCols / (float)activeWidth;

        // Detect sharp local V-concavity between two elevated shoulders
        int bestDepth = 0;
        for (int x = x0 + 2; x <= x1 - 2; x++)
        {
            int mid = topContour[x];
            if (mid < 0) continue;
            int leftMax = -1, rightMax = -1;
            for (int lx = Math.Max(x0, x - 6); lx < x; lx++)
                if (topContour[lx] > leftMax) leftMax = topContour[lx];
            for (int rx = x + 1; rx <= Math.Min(x1, x + 6); rx++)
                if (topContour[rx] > rightMax) rightMax = topContour[rx];
            int shoulder = Math.Min(leftMax, rightMax);
            if (shoulder > mid + 3)
            {
                int depth = shoulder - mid;
                if (depth > bestDepth) bestDepth = depth;
            }
        }
        notchDepthRatio = bestDepth / (float)Math.Max(1, activeWidth);
    }

    static CatTailStyle AnalyzeTail(bool[] fgMask, int minX, int maxX, int minY, int maxY, bool frontalPose, out float confidence)
    {
        if (frontalPose)
        {
            confidence = 0.25f;
            return CatTailStyle.LongStraight;
        }

        int bw = maxX - minX + 1;
        int bh = maxY - minY + 1;
        int leftTailPx = 0, rightTailPx = 0;
        int y0 = minY + (int)(0.15f * bh);
        int y1 = minY + (int)(0.70f * bh);
        int leftLimit = minX + (int)(0.14f * bw);
        int rightStart = maxX - (int)(0.14f * bw);

        for (int y = y0; y <= y1; y++)
        {
            int row = y * WorkingSize;
            for (int x = minX; x <= leftLimit; x++)
                if (fgMask[row + x]) leftTailPx++;
            for (int x = rightStart; x <= maxX; x++)
                if (fgMask[row + x]) rightTailPx++;
        }

        int spanArea = Math.Max(1, (y1 - y0 + 1) * Math.Max(1, leftLimit - minX + 1));
        float tailFill = Math.Max(leftTailPx, rightTailPx) / (float)spanArea;
        if (tailFill >= 0.35f)
        {
            confidence = 0.55f;
            return CatTailStyle.QuestionCurl;
        }
        if (tailFill >= 0.12f)
        {
            confidence = 0.50f;
            return CatTailStyle.LongStraight;
        }

        confidence = 0.35f;
        return CatTailStyle.HalfBobbed;
    }

    static byte ClampChannel(float value)
    {
        if (value <= 0f) return 0;
        if (value >= 255f) return 255;
        return (byte)(value + 0.5f);
    }
}
