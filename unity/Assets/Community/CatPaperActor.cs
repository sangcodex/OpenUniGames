using System;
using System.Collections.Generic;
using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

internal sealed class CatPaperActor : IDisposable
{
    const float Lod1EnterDistance = 17.5f;
    const float Lod0ReturnDistance = 15.5f;
    const float Lod1EnterSqr = Lod1EnterDistance * Lod1EnterDistance;
    const float Lod0ReturnSqr = Lod0ReturnDistance * Lod0ReturnDistance;
    static readonly Vector3 HeadPivotOffset = new(0f, .685f, 0f);

    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int BrassId = Shader.PropertyToID("_Brass");
    static readonly int MaskId = Shader.PropertyToID("_Mask");
    static readonly int PackedId = Shader.PropertyToID("_CatRecipePacked");

    static readonly string[] CoatPartNames =
    {
        "Cat_Coat_Bangs",
        "Cat_Coat_Tuxedo",
        "Cat_Coat_Calico",
        "Cat_Coat_Tortie",
        "Cat_Coat_Tabby",
        "Cat_Coat_Pointed",
        "Cat_Coat_Saddle"
    };

    static readonly string[] KeepsakePartNames =
    {
        "Cat_Keepsake_Spoon",
        "Cat_Keepsake_Card",
        "Cat_Keepsake_Leaf",
        "Cat_Keepsake_Flower",
        "Cat_Keepsake_Scarf"
    };

    internal readonly Transform root;
    internal bool IsLod1 { get; private set; }

    readonly bool hero;
    readonly Transform bodyGroup;
    readonly Transform lod0Group;
    readonly Transform headPivot;
    readonly Transform earLPivot;
    readonly Transform earRPivot;
    readonly Transform armLPivot;
    readonly Transform armRPivot;
    readonly Transform legLPivot;
    readonly Transform legRPivot;
    readonly Transform tailSinglePivot;
    readonly Transform tailKink0Pivot;
    readonly Transform tailKink1Pivot;
    readonly Transform tailKink2Pivot;
    readonly Transform shadowNode;

    readonly List<MeshRenderer> baseRenderers = new(16);
    readonly List<MeshRenderer> secondaryRenderers = new(8);
    readonly List<MeshRenderer> bibRenderers = new(2);
    readonly List<MeshRenderer> eyeRenderers = new(2);
    readonly List<MeshRenderer> irisLeftRenderers = new(1);
    readonly List<MeshRenderer> irisRightRenderers = new(1);
    readonly List<MeshRenderer> noseRenderers = new(1);
    readonly List<MeshRenderer> keepsakeRenderers = new(5);
    readonly List<MeshRenderer> lod1Renderers = new(1);
    readonly List<MeshRenderer> armLRenderers = new(1);
    readonly List<MeshRenderer> armRRenderers = new(1);
    readonly List<MeshRenderer> legLRenderers = new(1);
    readonly List<MeshRenderer> legRRenderers = new(1);
    readonly List<MeshRenderer> pawPadRenderers = new(2);

    readonly Transform earLIntact, earLFlatTnr, earLFolded;
    readonly Transform earRIntact, earRNotchTnr, earRFolded;
    readonly Transform tailLong, tailHalfBob, tailKink0Mesh, tailKink1Mesh, tailKink2Mesh, tailBunny, tailCurl;
    readonly Transform[] coatNodes = new Transform[7];
    readonly Transform bibTriangle, bibAscot;
    readonly Transform eyeLNode, eyeRNode, irisLNode, irisRNode, noseNode;
    readonly Transform[] keepsakeNodes = new Transform[5];
    readonly Transform lod1Node;

    readonly Vector3 eyeLBaseScale = Vector3.one;
    readonly Vector3 eyeRBaseScale = Vector3.one;
    readonly Vector3 irisLBaseScale = Vector3.one;
    readonly Vector3 irisRBaseScale = Vector3.one;
    readonly Vector3 tailKink0BasePos;
    readonly Vector3 tailKink1BasePos;
    readonly Vector3 tailKink2BasePos;

    readonly MaterialPropertyBlock baseBlock = new();
    readonly MaterialPropertyBlock secondaryBlock = new();
    readonly MaterialPropertyBlock pawWhiteBlock = new();
    readonly MaterialPropertyBlock pawPadBlock = new();
    readonly MaterialPropertyBlock bibBlock = new();
    readonly MaterialPropertyBlock eyeBaseBlock = new();
    readonly MaterialPropertyBlock irisLeftBlock = new();
    readonly MaterialPropertyBlock irisRightBlock = new();
    readonly MaterialPropertyBlock noseBlock = new();
    readonly MaterialPropertyBlock keepsakeBlock = new();
    readonly MaterialPropertyBlock lod1Block = new();

    CatVisualCore currentVisual;
    bool currentGolden;
    bool scarfOverride;
    bool hasPose;
    Vector3 lastPosition;
    float lastGaitPhase;
    float animTime;
    float moveBlend;
    float sitBlend;
    float startleBlend;
    float baseEyeOpen = 1f;
    float kinkSign = 1f;
    bool kinkActive;

    internal CatPaperActor(Transform parent, CatVisualCore visual, bool isHero = false, bool goldenMemorial = false)
    {
        hero = isHero;
        root = Group(parent, 0f, 0f, 0f, isHero ? "HeroPaperCat" : "CampusPaperCat");
        shadowNode = Oval(root, .04f, .022f, .02f, .36f, .18f, Brown, true);
        if (shadowNode.TryGetComponent<MeshRenderer>(out var shadowRenderer))
        {
            shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadowRenderer.receiveShadows = false;
        }

        bodyGroup = Group(root, 0f, 0f, 0f, "BodyGroup");
        lod0Group = Group(bodyGroup, 0f, 0f, 0f, "LOD0");
        headPivot = Group(lod0Group, HeadPivotOffset.x, HeadPivotOffset.y, HeadPivotOffset.z, "HeadPivot");

        PaperModel atlas = TryReadAtelierModel();
        if (atlas != null)
        {
            MountPart(atlas, "Cat_Body_LOD0", lod0Group, Vector3.zero, baseRenderers);
            MountPart(atlas, "Cat_Head_LOD0", headPivot, HeadPivotOffset, baseRenderers);

            Vector3 earLOrigin = PartOrigin(atlas, "Cat_EarL_Intact", new Vector3(.36f, 1.28f, 0f));
            Vector3 earROrigin = PartOrigin(atlas, "Cat_EarR_Intact", new Vector3(-.36f, 1.28f, 0f));
            earLPivot = Group(headPivot, earLOrigin.x - HeadPivotOffset.x, earLOrigin.y - HeadPivotOffset.y, earLOrigin.z - HeadPivotOffset.z, "EarLPivot");
            earRPivot = Group(headPivot, earROrigin.x - HeadPivotOffset.x, earROrigin.y - HeadPivotOffset.y, earROrigin.z - HeadPivotOffset.z, "EarRPivot");

            earLIntact = MountPart(atlas, "Cat_EarL_Intact", earLPivot, earLOrigin, baseRenderers);
            earLFlatTnr = MountPart(atlas, "Cat_EarL_FlatTNR", earLPivot, earLOrigin, baseRenderers);
            earLFolded = MountPart(atlas, "Cat_EarL_Folded", earLPivot, earLOrigin, baseRenderers);
            earRIntact = MountPart(atlas, "Cat_EarR_Intact", earRPivot, earROrigin, baseRenderers);
            earRNotchTnr = MountPart(atlas, "Cat_EarR_NotchTNR", earRPivot, earROrigin, baseRenderers);
            earRFolded = MountPart(atlas, "Cat_EarR_Folded", earRPivot, earROrigin, baseRenderers);

            Vector3 armLOrigin = PartOrigin(atlas, "Cat_ArmL_Base", new Vector3(.298f, .563f, -.033f));
            Vector3 armROrigin = PartOrigin(atlas, "Cat_ArmR_Base", new Vector3(-.298f, .563f, -.033f));
            Vector3 legLOrigin = PartOrigin(atlas, "Cat_LegL_Base", new Vector3(.204f, .265f, 0f));
            Vector3 legROrigin = PartOrigin(atlas, "Cat_LegR_Base", new Vector3(-.204f, .265f, 0f));
            armLPivot = Group(lod0Group, armLOrigin.x, armLOrigin.y, armLOrigin.z, "ArmLPivot");
            armRPivot = Group(lod0Group, armROrigin.x, armROrigin.y, armROrigin.z, "ArmRPivot");
            legLPivot = Group(lod0Group, legLOrigin.x, legLOrigin.y, legLOrigin.z, "LegLPivot");
            legRPivot = Group(lod0Group, legROrigin.x, legROrigin.y, legROrigin.z, "LegRPivot");

            MountPart(atlas, "Cat_ArmL_Base", armLPivot, armLOrigin, armLRenderers);
            MountPart(atlas, "Cat_ArmR_Base", armRPivot, armROrigin, armRRenderers);
            MountPart(atlas, "Cat_LegL_Base", legLPivot, legLOrigin, legLRenderers);
            MountPart(atlas, "Cat_LegR_Base", legRPivot, legROrigin, legRRenderers);

            Vector3 tailOrigin = PartOrigin(atlas, "Cat_Tail_Long", new Vector3(-.25f, .33f, .032f));
            tailSinglePivot = Group(lod0Group, tailOrigin.x, tailOrigin.y, tailOrigin.z, "TailSinglePivot");
            tailLong = MountPart(atlas, "Cat_Tail_Long", tailSinglePivot, tailOrigin, baseRenderers);
            tailHalfBob = MountPart(atlas, "Cat_Tail_HalfBob", tailSinglePivot, tailOrigin, baseRenderers);
            tailBunny = MountPart(atlas, "Cat_Tail_Bunny", tailSinglePivot, tailOrigin, baseRenderers);
            tailCurl = MountPart(atlas, "Cat_Tail_Curl", tailSinglePivot, tailOrigin, baseRenderers);

            Vector3 kink0Origin = PartOrigin(atlas, "Cat_Tail_Kink0", tailOrigin);
            Vector3 kink1Origin = PartOrigin(atlas, "Cat_Tail_Kink1", kink0Origin + new Vector3(-.16f, .06f, -.008f));
            Vector3 kink2Origin = PartOrigin(atlas, "Cat_Tail_Kink2", kink1Origin + new Vector3(-.14f, .08f, .008f));
            tailKink0BasePos = kink0Origin;
            tailKink1BasePos = kink1Origin - kink0Origin;
            tailKink2BasePos = kink2Origin - kink1Origin;
            tailKink0Pivot = Group(lod0Group, tailKink0BasePos.x, tailKink0BasePos.y, tailKink0BasePos.z, "TailKink0Pivot");
            tailKink1Pivot = Group(tailKink0Pivot, tailKink1BasePos.x, tailKink1BasePos.y, tailKink1BasePos.z, "TailKink1Pivot");
            tailKink2Pivot = Group(tailKink1Pivot, tailKink2BasePos.x, tailKink2BasePos.y, tailKink2BasePos.z, "TailKink2Pivot");
            tailKink0Mesh = MountPart(atlas, "Cat_Tail_Kink0", tailKink0Pivot, kink0Origin, baseRenderers);
            tailKink1Mesh = MountPart(atlas, "Cat_Tail_Kink1", tailKink1Pivot, kink1Origin, baseRenderers);
            tailKink2Mesh = MountPart(atlas, "Cat_Tail_Kink2", tailKink2Pivot, kink2Origin, baseRenderers);

            for (int i = 0; i < CoatPartNames.Length; i++)
            {
                bool onHead = IsHeadRegion(atlas, CoatPartNames[i]);
                coatNodes[i] = MountPart(atlas, CoatPartNames[i], onHead ? headPivot : lod0Group, onHead ? HeadPivotOffset : Vector3.zero, secondaryRenderers);
            }

            bibTriangle = MountPart(atlas, "Cat_Bib_Triangle", lod0Group, Vector3.zero, bibRenderers);
            bibAscot = MountPart(atlas, "Cat_Bib_Ascot", lod0Group, Vector3.zero, bibRenderers);

            eyeLNode = MountPart(atlas, "Cat_EyeL", headPivot, HeadPivotOffset, eyeRenderers);
            eyeRNode = MountPart(atlas, "Cat_EyeR", headPivot, HeadPivotOffset, eyeRenderers);
            irisLNode = MountPart(atlas, "Cat_IrisL", headPivot, HeadPivotOffset, irisLeftRenderers);
            irisRNode = MountPart(atlas, "Cat_IrisR", headPivot, HeadPivotOffset, irisRightRenderers);
            noseNode = MountPart(atlas, "Cat_Nose", headPivot, HeadPivotOffset, noseRenderers);

            if (eyeLNode) eyeLBaseScale = eyeLNode.localScale;
            if (eyeRNode) eyeRBaseScale = eyeRNode.localScale;
            if (irisLNode) irisLBaseScale = irisLNode.localScale;
            if (irisRNode) irisRBaseScale = irisRNode.localScale;

            for (int i = 0; i < KeepsakePartNames.Length; i++)
            {
                bool onHead = i is 2 or 3 || IsHeadRegion(atlas, KeepsakePartNames[i]);
                keepsakeNodes[i] = MountPart(atlas, KeepsakePartNames[i], onHead ? headPivot : lod0Group, onHead ? HeadPivotOffset : Vector3.zero, keepsakeRenderers);
            }

            lod1Node = MountPart(atlas, "Cat_NpcMerged_LOD1", bodyGroup, Vector3.zero, lod1Renderers);
        }
        else
        {
            BuildFallbackBoxRig(
                out earLPivot, out earRPivot,
                out earLIntact, out earLFlatTnr, out earLFolded,
                out earRIntact, out earRNotchTnr, out earRFolded,
                out armLPivot, out armRPivot, out legLPivot, out legRPivot,
                out tailSinglePivot, out tailLong, out tailHalfBob, out tailBunny, out tailCurl,
                out tailKink0Pivot, out tailKink1Pivot, out tailKink2Pivot,
                out tailKink0BasePos, out tailKink1BasePos, out tailKink2BasePos,
                out tailKink0Mesh, out tailKink1Mesh, out tailKink2Mesh,
                out bibTriangle, out bibAscot,
                out eyeLNode, out eyeRNode, out irisLNode, out irisRNode, out noseNode,
                out lod1Node);

            if (eyeLNode) eyeLBaseScale = eyeLNode.localScale;
            if (eyeRNode) eyeRBaseScale = eyeRNode.localScale;
            if (irisLNode) irisLBaseScale = irisLNode.localScale;
            if (irisRNode) irisRBaseScale = irisRNode.localScale;
        }

        SetLod(false);
        ApplyVisual(visual, goldenMemorial);
    }

    static PaperModel TryReadAtelierModel()
    {
        try
        {
            var lib = PaperCase.Read;
            return lib != null ? lib.catAtelier : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    static Vector3 PartOrigin(PaperModel model, string partName, Vector3 fallback)
    {
        if (!model.Find(partName, out var src)) return fallback;
        return model.transform.InverseTransformPoint(src.position);
    }

    static bool IsHeadRegion(PaperModel model, string partName)
    {
        if (!model.Find(partName, out var src)) return false;
        Vector3 origin = model.transform.InverseTransformPoint(src.position);
        if (src.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            return origin.y + filter.sharedMesh.bounds.min.y >= .66f;
        return origin.y >= .72f;
    }

    static Transform MountPart(PaperModel model, string partName, Transform parent, Vector3 parentOriginInCat, List<MeshRenderer> bucket)
    {
        if (!model.Find(partName, out var src)) return null;
        if (!src.TryGetComponent<MeshFilter>(out var srcFilter) || !srcFilter.sharedMesh) return null;
        var srcRenderer = src.GetComponent<MeshRenderer>();

        var go = new GameObject(partName);
        var node = go.transform;
        node.SetParent(parent, false);
        Vector3 catPos = model.transform.InverseTransformPoint(src.position);
        Quaternion catRot = Quaternion.Inverse(model.transform.rotation) * src.rotation;
        node.localPosition = catPos - parentOriginInCat;
        node.localRotation = catRot;
        node.localScale = src.localScale;

        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = srcFilter.sharedMesh;
        var renderer = go.AddComponent<MeshRenderer>();
        if (srcRenderer != null && srcRenderer.sharedMaterials != null && srcRenderer.sharedMaterials.Length > 0)
        {
            renderer.sharedMaterials = srcRenderer.sharedMaterials;
            renderer.shadowCastingMode = srcRenderer.shadowCastingMode;
            renderer.receiveShadows = srcRenderer.receiveShadows;
        }
        else
        {
            renderer.sharedMaterial = Mat(Cream);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            renderer.receiveShadows = true;
        }
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        bucket?.Add(renderer);
        return node;
    }

    Transform AddFallbackBox(Transform parent, string title, Vector3 pos, Vector3 size, List<MeshRenderer> bucket)
    {
        var box = Box(parent, pos.x, pos.y, pos.z, size.x, size.y, size.z, Cream);
        box.name = title;
        if (box.TryGetComponent<MeshRenderer>(out var r))
        {
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            bucket?.Add(r);
        }
        return box;
    }

    void BuildFallbackBoxRig(
        out Transform outEarLPivot, out Transform outEarRPivot,
        out Transform outEarLIntact, out Transform outEarLFlat, out Transform outEarLFolded,
        out Transform outEarRIntact, out Transform outEarRNotch, out Transform outEarRFolded,
        out Transform outArmLPivot, out Transform outArmRPivot, out Transform outLegLPivot, out Transform outLegRPivot,
        out Transform outTailSinglePivot, out Transform outTailLong, out Transform outTailHalf, out Transform outTailBunny, out Transform outTailCurl,
        out Transform outKink0Pivot, out Transform outKink1Pivot, out Transform outKink2Pivot,
        out Vector3 outKink0Pos, out Vector3 outKink1Pos, out Vector3 outKink2Pos,
        out Transform outKink0Mesh, out Transform outKink1Mesh, out Transform outKink2Mesh,
        out Transform outBibTri, out Transform outBibAscot,
        out Transform outEyeL, out Transform outEyeR, out Transform outIrisL, out Transform outIrisR, out Transform outNose,
        out Transform outLod1)
    {
        AddFallbackBox(lod0Group, "Cat_Body_LOD0", new Vector3(0f, .51f, 0f), new Vector3(.62f, .52f, .095f), baseRenderers);
        AddFallbackBox(headPivot, "Cat_Head_LOD0", new Vector3(0f, .345f, 0f), new Vector3(.96f, .68f, .095f), baseRenderers);

        outEarLPivot = Group(headPivot, .34f, .66f, 0f, "EarLPivot");
        outEarRPivot = Group(headPivot, -.34f, .66f, 0f, "EarRPivot");
        outEarLIntact = AddFallbackBox(outEarLPivot, "Cat_EarL_Intact", new Vector3(0f, .14f, 0f), new Vector3(.22f, .28f, .06f), baseRenderers);
        outEarLFlat = AddFallbackBox(outEarLPivot, "Cat_EarL_FlatTNR", new Vector3(0f, .10f, 0f), new Vector3(.22f, .20f, .06f), baseRenderers);
        outEarLFolded = AddFallbackBox(outEarLPivot, "Cat_EarL_Folded", new Vector3(.04f, .08f, -.02f), new Vector3(.24f, .15f, .07f), baseRenderers);
        outEarRIntact = AddFallbackBox(outEarRPivot, "Cat_EarR_Intact", new Vector3(0f, .14f, 0f), new Vector3(.22f, .28f, .06f), baseRenderers);
        outEarRNotch = AddFallbackBox(outEarRPivot, "Cat_EarR_NotchTNR", new Vector3(0f, .11f, 0f), new Vector3(.19f, .22f, .06f), baseRenderers);
        outEarRFolded = AddFallbackBox(outEarRPivot, "Cat_EarR_Folded", new Vector3(-.04f, .08f, -.02f), new Vector3(.24f, .15f, .07f), baseRenderers);

        outArmLPivot = Group(lod0Group, .30f, .56f, -.03f, "ArmLPivot");
        outArmRPivot = Group(lod0Group, -.30f, .56f, -.03f, "ArmRPivot");
        outLegLPivot = Group(lod0Group, .20f, .26f, 0f, "LegLPivot");
        outLegRPivot = Group(lod0Group, -.20f, .26f, 0f, "LegRPivot");
        AddFallbackBox(outArmLPivot, "Cat_ArmL_Base", new Vector3(.05f, -.11f, 0f), new Vector3(.14f, .26f, .062f), armLRenderers);
        AddFallbackBox(outArmRPivot, "Cat_ArmR_Base", new Vector3(-.05f, -.11f, 0f), new Vector3(.14f, .26f, .062f), armRRenderers);
        AddFallbackBox(outLegLPivot, "Cat_LegL_Base", new Vector3(0f, -.13f, 0f), new Vector3(.18f, .26f, .065f), legLRenderers);
        AddFallbackBox(outLegRPivot, "Cat_LegR_Base", new Vector3(0f, -.13f, 0f), new Vector3(.18f, .26f, .065f), legRRenderers);
        AddFallbackBox(outArmLPivot, "Cat_PawPadL", new Vector3(.06f, -.18f, .036f), new Vector3(.05f, .04f, .01f), pawPadRenderers);
        AddFallbackBox(outArmRPivot, "Cat_PawPadR", new Vector3(-.06f, -.18f, .036f), new Vector3(.05f, .04f, .01f), pawPadRenderers);

        Vector3 tailBase = new(-.25f, .33f, .042f);
        outTailSinglePivot = Group(lod0Group, tailBase.x, tailBase.y, tailBase.z, "TailSinglePivot");
        outTailLong = AddFallbackBox(outTailSinglePivot, "Cat_Tail_Long", new Vector3(-.24f, .16f, 0f), new Vector3(.50f, .11f, .044f), baseRenderers);
        outTailHalf = AddFallbackBox(outTailSinglePivot, "Cat_Tail_HalfBob", new Vector3(-.14f, .08f, 0f), new Vector3(.28f, .11f, .044f), baseRenderers);
        outTailBunny = AddFallbackBox(outTailSinglePivot, "Cat_Tail_Bunny", new Vector3(-.07f, .02f, 0f), new Vector3(.15f, .15f, .06f), baseRenderers);
        outTailCurl = AddFallbackBox(outTailSinglePivot, "Cat_Tail_Curl", new Vector3(-.18f, .20f, 0f), new Vector3(.34f, .22f, .044f), baseRenderers);

        outKink0Pos = tailBase;
        outKink1Pos = new Vector3(-.16f, .04f, -.008f);
        outKink2Pos = new Vector3(-.14f, .05f, .008f);
        outKink0Pivot = Group(lod0Group, outKink0Pos.x, outKink0Pos.y, outKink0Pos.z, "TailKink0Pivot");
        outKink1Pivot = Group(outKink0Pivot, outKink1Pos.x, outKink1Pos.y, outKink1Pos.z, "TailKink1Pivot");
        outKink2Pivot = Group(outKink1Pivot, outKink2Pos.x, outKink2Pos.y, outKink2Pos.z, "TailKink2Pivot");
        outKink0Mesh = AddFallbackBox(outKink0Pivot, "Cat_Tail_Kink0", new Vector3(-.08f, .02f, 0f), new Vector3(.18f, .095f, .044f), baseRenderers);
        outKink1Mesh = AddFallbackBox(outKink1Pivot, "Cat_Tail_Kink1", new Vector3(-.07f, .02f, 0f), new Vector3(.16f, .090f, .042f), baseRenderers);
        outKink2Mesh = AddFallbackBox(outKink2Pivot, "Cat_Tail_Kink2", new Vector3(-.06f, .02f, 0f), new Vector3(.14f, .085f, .040f), baseRenderers);

        coatNodes[0] = AddFallbackBox(headPivot, "Cat_Coat_Bangs", new Vector3(0f, .52f, -.052f), new Vector3(.76f, .24f, .016f), secondaryRenderers);
        coatNodes[1] = AddFallbackBox(lod0Group, "Cat_Coat_Tuxedo", new Vector3(0f, .56f, -.052f), new Vector3(.56f, .34f, .016f), secondaryRenderers);
        coatNodes[2] = AddFallbackBox(lod0Group, "Cat_Coat_Calico", new Vector3(.14f, .58f, -.052f), new Vector3(.30f, .32f, .016f), secondaryRenderers);
        coatNodes[3] = AddFallbackBox(lod0Group, "Cat_Coat_Tortie", new Vector3(-.12f, .54f, -.052f), new Vector3(.36f, .36f, .016f), secondaryRenderers);
        coatNodes[4] = AddFallbackBox(lod0Group, "Cat_Coat_Tabby", new Vector3(0f, .60f, -.052f), new Vector3(.52f, .18f, .016f), secondaryRenderers);
        coatNodes[5] = AddFallbackBox(headPivot, "Cat_Coat_Pointed", new Vector3(0f, .24f, -.052f), new Vector3(.48f, .26f, .016f), secondaryRenderers);
        coatNodes[6] = AddFallbackBox(lod0Group, "Cat_Coat_Saddle", new Vector3(0f, .52f, .052f), new Vector3(.54f, .34f, .016f), secondaryRenderers);

        outBibTri = AddFallbackBox(lod0Group, "Cat_Bib_Triangle", new Vector3(0f, .56f, -.055f), new Vector3(.34f, .28f, .016f), bibRenderers);
        outBibAscot = AddFallbackBox(lod0Group, "Cat_Bib_Ascot", new Vector3(0f, .52f, -.056f), new Vector3(.40f, .36f, .018f), bibRenderers);

        outEyeL = AddFallbackBox(headPivot, "Cat_EyeL", new Vector3(.23f, .365f, -.054f), new Vector3(.095f, .125f, .014f), eyeRenderers);
        outEyeR = AddFallbackBox(headPivot, "Cat_EyeR", new Vector3(-.23f, .365f, -.054f), new Vector3(.095f, .125f, .014f), eyeRenderers);
        outIrisL = AddFallbackBox(headPivot, "Cat_IrisL", new Vector3(.23f, .360f, -.061f), new Vector3(.062f, .078f, .012f), irisLeftRenderers);
        outIrisR = AddFallbackBox(headPivot, "Cat_IrisR", new Vector3(-.23f, .360f, -.061f), new Vector3(.062f, .078f, .012f), irisRightRenderers);
        outNose = AddFallbackBox(headPivot, "Cat_Nose", new Vector3(0f, .255f, -.060f), new Vector3(.090f, .055f, .014f), noseRenderers);

        keepsakeNodes[0] = AddFallbackBox(lod0Group, "Cat_Keepsake_Spoon", new Vector3(.18f, .48f, -.064f), new Vector3(.09f, .22f, .016f), keepsakeRenderers);
        keepsakeNodes[1] = AddFallbackBox(lod0Group, "Cat_Keepsake_Card", new Vector3(0f, .44f, -.064f), new Vector3(.18f, .14f, .016f), keepsakeRenderers);
        keepsakeNodes[2] = AddFallbackBox(headPivot, "Cat_Keepsake_Leaf", new Vector3(-.30f, .62f, -.062f), new Vector3(.16f, .16f, .016f), keepsakeRenderers);
        keepsakeNodes[3] = AddFallbackBox(headPivot, "Cat_Keepsake_Flower", new Vector3(-.30f, .62f, -.062f), new Vector3(.17f, .17f, .018f), keepsakeRenderers);
        keepsakeNodes[4] = AddFallbackBox(lod0Group, "Cat_Keepsake_Scarf", new Vector3(0f, .68f, -.064f), new Vector3(.56f, .11f, .048f), keepsakeRenderers);

        outLod1 = AddFallbackBox(bodyGroup, "Cat_NpcMerged_LOD1", new Vector3(0f, .72f, 0f), new Vector3(.76f, 1.44f, .11f), lod1Renderers);
    }

    internal void SetScarfOverride(bool enabled)
    {
        if (scarfOverride == enabled) return;
        scarfOverride = enabled;
        ApplyKeepsakeVisibility();
    }

    internal void ApplyVisual(CatVisualCore visual, bool goldenMemorial = false)
    {
        currentVisual = visual;
        currentGolden = goldenMemorial;

        float brass = goldenMemorial ? .48f : 0f;
        Vector4 packed = visual.PackForInstancing();
        Color baseColor = CatStockPalette.ColorOf(visual.BaseStock);
        Color secondaryColor = CatStockPalette.SecondaryColorOf(visual.SecondaryStock);
        Color whiteSock = Dye(Cream);
        Color bibColor = Dye(Cream);
        Color irisLeft = CatStockPalette.EyeColorOf(visual.EyeLeft);
        Color irisRight = CatStockPalette.EyeColorOf(visual.EyeRight);
        Color pawPad = CatStockPalette.PawPadColorOf(visual.PawPadInk);
        Color noseColor = visual.NoseInk == 0 ? Color.white : Dye("594452");

        if (goldenMemorial)
        {
            Color warmGold = Dye(Gold);
            baseColor = Color.Lerp(baseColor, warmGold, .14f);
            secondaryColor = Color.Lerp(secondaryColor, warmGold, .10f);
        }

        int patternId = (int)visual.Pattern;
        if (patternId == 11)
            secondaryColor = Color.Lerp(baseColor, secondaryColor, .55f);

        SetBlock(baseBlock, baseColor, brass, packed);
        SetBlock(secondaryBlock, secondaryColor, brass, packed);
        SetBlock(pawWhiteBlock, whiteSock, brass, packed);
        SetBlock(pawPadBlock, pawPad, brass * .3f, packed);
        SetBlock(bibBlock, bibColor, brass, packed);
        SetBlock(eyeBaseBlock, Color.white, brass * .25f, packed);
        SetBlock(irisLeftBlock, irisLeft, brass * .45f, packed);
        SetBlock(irisRightBlock, irisRight, brass * .45f, packed);
        SetBlock(noseBlock, noseColor, brass * .3f, packed);
        SetBlock(lod1Block, baseColor, brass, packed);

        Color keepsakeTint = KeepsakeAccent(visual.Keepsake, goldenMemorial);
        SetBlock(keepsakeBlock, keepsakeTint, Max(brass, visual.Keepsake > 0 || scarfOverride ? .10f : 0f), packed);

        ApplyBlock(baseRenderers, baseBlock);
        ApplyBlock(secondaryRenderers, secondaryBlock);
        ApplyBlock(bibRenderers, bibBlock);
        ApplyBlock(eyeRenderers, eyeBaseBlock);
        ApplyBlock(irisLeftRenderers, irisLeftBlock);
        ApplyBlock(irisRightRenderers, irisRightBlock);
        ApplyBlock(noseRenderers, noseBlock);
        ApplyBlock(keepsakeRenderers, keepsakeBlock);
        ApplyBlock(pawPadRenderers, pawPadBlock);
        ApplyBlock(lod1Renderers, lod1Block);

        // PawMask bits: [0]=FL (ArmL), [1]=FR (ArmR), [2]=HL (LegL), [3]=HR (LegR).
        ApplyBlock(armLRenderers, (visual.PawMask & 1) != 0 ? pawWhiteBlock : baseBlock);
        ApplyBlock(armRRenderers, (visual.PawMask & 2) != 0 ? pawWhiteBlock : baseBlock);
        ApplyBlock(legLRenderers, (visual.PawMask & 4) != 0 ? pawWhiteBlock : baseBlock);
        ApplyBlock(legRRenderers, (visual.PawMask & 8) != 0 ? pawWhiteBlock : baseBlock);

        int earId = (int)visual.Ear;
        SetActive(earLIntact, earId is 0 or 2 or 4);
        SetActive(earLFlatTnr, earId == 1);
        SetActive(earLFolded, earId == 3);
        SetActive(earRIntact, earId is 0 or 1);
        SetActive(earRNotchTnr, earId is 2 or 4);
        SetActive(earRFolded, earId == 3);

        int tailId = (int)visual.Tail;
        kinkActive = tailId is 2 or 3;
        kinkSign = tailId == 3 ? -1f : 1f;
        SetActive(tailLong, tailId == 0);
        SetActive(tailHalfBob, tailId == 1);
        SetActive(tailBunny, tailId == 4);
        SetActive(tailCurl, tailId == 5);
        SetActive(tailSinglePivot, !kinkActive);
        SetActive(tailKink0Pivot, kinkActive);
        SetActive(tailKink0Mesh, kinkActive);
        SetActive(tailKink1Mesh, kinkActive);
        SetActive(tailKink2Mesh, kinkActive);

        if (kinkActive && tailKink0Pivot && tailKink1Pivot && tailKink2Pivot)
        {
            tailKink0Pivot.localPosition = new Vector3(tailKink0BasePos.x * kinkSign, tailKink0BasePos.y, tailKink0BasePos.z);
            tailKink1Pivot.localPosition = tailKink1BasePos;
            tailKink2Pivot.localPosition = tailKink2BasePos;
            tailKink0Pivot.localScale = new Vector3(kinkSign, 1f, 1f);
        }

        for (int i = 0; i < coatNodes.Length; i++)
            SetActive(coatNodes[i], CoatActive(patternId, i));

        SetActive(bibTriangle, visual.BibStyle is 1 or 3);
        SetActive(bibAscot, visual.BibStyle is 2 or 3);

        baseEyeOpen = visual.EyeShape switch
        {
            1 => .48f,
            2 => .78f,
            3 => .62f,
            _ => 1f
        };

        ApplyKeepsakeVisibility();
    }

    void ApplyKeepsakeVisibility()
    {
        int keepsake = currentVisual.Keepsake;
        int activeSlot = keepsake > 0 ? (keepsake - 1) % keepsakeNodes.Length : -1;
        for (int i = 0; i < keepsakeNodes.Length; i++)
        {
            bool show = i == activeSlot || (i == 4 && scarfOverride);
            SetActive(keepsakeNodes[i], show);
        }
    }

    static bool CoatActive(int pattern, int slot) => pattern switch
    {
        1 or 2 => slot == 0,
        3 => slot == 1,
        4 => slot == 2,
        5 => slot == 3,
        6 => slot == 4,
        7 => slot is 4 or 0,
        8 or 11 => slot == 5,
        9 => slot == 6,
        10 => slot is 6 or 0,
        _ => false
    };

    static Color KeepsakeAccent(byte keepsake, bool goldenMemorial)
    {
        if (goldenMemorial) return Color.Lerp(Color.white, Dye(Gold), .25f);
        if (keepsake == 0) return Color.white;
        return ((keepsake - 1) / 5) switch
        {
            0 => Color.white,
            1 => Color.Lerp(Color.white, Dye(Gold), .28f),
            2 => Color.Lerp(Color.white, Dye(Rose), .28f),
            3 => Color.Lerp(Color.white, Dye(Teal), .28f),
            _ => Color.Lerp(Color.white, Dye(Leaf), .28f)
        };
    }

    static void SetBlock(MaterialPropertyBlock block, Color color, float brass, Vector4 packed)
    {
        block.Clear();
        block.SetColor(ColorId, color);
        block.SetFloat(BrassId, brass);
        block.SetFloat(MaskId, 0f);
        block.SetVector(PackedId, packed);
    }

    static void ApplyBlock(List<MeshRenderer> renderers, MaterialPropertyBlock block)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            var r = renderers[i];
            if (r) r.SetPropertyBlock(block);
        }
    }

    static void SetActive(Transform node, bool active)
    {
        if (node && node.gameObject.activeSelf != active)
            node.gameObject.SetActive(active);
    }

    void SetLod(bool useLod1)
    {
        IsLod1 = !hero && useLod1 && lod1Node != null;
        SetActive(lod0Group, !IsLod1);
        SetActive(lod1Node, IsLod1);
    }

    internal void SetPose(Vector3 position, Quaternion rotation, float gaitPhase, float dt, Vector3 cameraPos, bool sitting = false, bool startled = false)
    {
        if (!root) return;
        root.SetPositionAndRotation(position, rotation);

        float step = Clamp(dt, 0f, .1f);
        bool snap = !hasPose || dt >= .95f;
        float speed = !snap && step > 1e-4f ? Vector3.Distance(position, lastPosition) / step : 0f;
        float phaseDelta = !snap && step > 1e-4f ? Abs(DeltaAngle(lastGaitPhase * Rad2Deg, gaitPhase * Rad2Deg)) / (step * 180f) : 0f;
        hasPose = true;
        lastPosition = position;
        lastGaitPhase = gaitPhase;
        animTime += step;

        float ease = snap ? 1f : 1f - Exp(-step * 11f);
        float targetMove = sitting ? 0f : Max(Clamp01(speed / 2.2f), Clamp01(phaseDelta));
        moveBlend = Lerp(moveBlend, targetMove, ease);
        sitBlend = Lerp(sitBlend, sitting ? 1f : 0f, ease);
        startleBlend = Lerp(startleBlend, startled ? 1f : 0f, ease);

        if (!hero && lod1Node != null)
        {
            float sqrDist = (cameraPos - position).sqrMagnitude;
            if (!IsLod1 && sqrDist > Lod1EnterSqr) SetLod(true);
            else if (IsLod1 && sqrDist < Lod0ReturnSqr) SetLod(false);
        }

        float breath = Sin(animTime * 2.75f);
        float bob = Abs(Sin(gaitPhase)) * .035f * moveBlend + breath * .0065f;
        float sitDrop = sitBlend * .14f;
        float hop = startleBlend * (.11f + .035f * Abs(Sin(animTime * 15f)));
        bodyGroup.localPosition = new Vector3(0f, bob - sitDrop + hop, 0f);
        bodyGroup.localRotation = Quaternion.Euler(sitBlend * 7f - startleBlend * 9f, 0f, Sin(gaitPhase) * 3.1f * moveBlend);

        if (IsLod1) return;

        float headPitch = breath * 2.1f + sitBlend * 4f - startleBlend * 11f;
        float headYaw = Sin(animTime * .82f) * 4.5f * (1f - moveBlend * .6f);
        float headRoll = Sin(animTime * 1.35f) * 2.3f + startleBlend * 5.5f;
        headPivot.localRotation = Quaternion.Euler(headPitch, headYaw, headRoll);

        float earFlick = Max(0f, Sin(animTime * 1.9f)) * 4.5f;
        if (earLPivot) earLPivot.localRotation = Quaternion.Euler(startleBlend * 13f, 0f, earFlick + startleBlend * 11f);
        if (earRPivot) earRPivot.localRotation = Quaternion.Euler(startleBlend * 13f, 0f, -earFlick * .7f - startleBlend * 11f);

        float blink = Clamp01(Abs(Repeat(animTime + .65f, 4.15f) - 2.075f) * 14f);
        float eyeY = baseEyeOpen * Max(.09f, blink) * (1f + startleBlend * .15f);
        ScaleEye(eyeLNode, eyeLBaseScale, eyeY);
        ScaleEye(eyeRNode, eyeRBaseScale, eyeY);
        ScaleEye(irisLNode, irisLBaseScale, eyeY);
        ScaleEye(irisRNode, irisRBaseScale, eyeY);

        float swing = Sin(gaitPhase) * moveBlend;
        if (armLPivot) armLPivot.localRotation = Quaternion.Euler(swing * 22f + sitBlend * 24f - startleBlend * 18f, 0f, -swing * 14f + startleBlend * 28f);
        if (armRPivot) armRPivot.localRotation = Quaternion.Euler(-swing * 22f + sitBlend * 24f - startleBlend * 18f, 0f, -swing * 14f - startleBlend * 28f);
        if (legLPivot) legLPivot.localRotation = Quaternion.Euler(-swing * 38f + sitBlend * 56f, 0f, sitBlend * 6f);
        if (legRPivot) legRPivot.localRotation = Quaternion.Euler(swing * 38f + sitBlend * 56f, 0f, -sitBlend * 6f);

        float tailPhase = animTime * (2.6f + moveBlend * 1.8f + startleBlend * 3.4f);
        float tailAmp = 9f + moveBlend * 7f + startleBlend * 14f;
        if (kinkActive)
        {
            // Coupled 3-segment Qilin tail Z-fold (+22 / -64 / +72 deg with travelling wave).
            if (tailKink0Pivot)
                tailKink0Pivot.localRotation = Quaternion.Euler(0f, sitBlend * 14f, 22f + Sin(tailPhase) * tailAmp);
            if (tailKink1Pivot)
                tailKink1Pivot.localRotation = Quaternion.Euler(0f, 0f, -64f + Sin(tailPhase - .65f) * (tailAmp * .85f));
            if (tailKink2Pivot)
                tailKink2Pivot.localRotation = Quaternion.Euler(0f, 0f, 72f + Sin(tailPhase - 1.3f) * (tailAmp * .7f));
        }
        else if (tailSinglePivot)
        {
            tailSinglePivot.localRotation = Quaternion.Euler(0f, sitBlend * 18f, Sin(tailPhase) * tailAmp - sitBlend * 12f);
        }
    }

    static void ScaleEye(Transform node, Vector3 baseScale, float openFactor)
    {
        if (!node) return;
        node.localScale = new Vector3(baseScale.x, baseScale.y * openFactor, baseScale.z);
    }

    internal void SetLayer(int layer)
    {
        if (!root) return;
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    internal void SetVisible(bool visible)
    {
        if (root && root.gameObject.activeSelf != visible)
            root.gameObject.SetActive(visible);
    }

    public void Dispose()
    {
        if (root)
        {
            root.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(root.gameObject);
            else Object.DestroyImmediate(root.gameObject);
        }
        baseRenderers.Clear();
        secondaryRenderers.Clear();
        bibRenderers.Clear();
        eyeRenderers.Clear();
        irisLeftRenderers.Clear();
        irisRightRenderers.Clear();
        noseRenderers.Clear();
        keepsakeRenderers.Clear();
        lod1Renderers.Clear();
        armLRenderers.Clear();
        armRRenderers.Clear();
        legLRenderers.Clear();
        legRRenderers.Clear();
        pawPadRenderers.Clear();
    }
}
