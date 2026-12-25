using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using static CutStock;
using Object = UnityEngine.Object;

// The preview and both peers use the same shapes. The tool belongs to the role,
// never to the skin, so a second copy of the same character is still readable.
internal sealed class StoryFigure : IDisposable
{
    internal readonly int skin, outfit;
    readonly ExploreWalker wardrobe;
    Vector3 prior;
    bool positioned;
    readonly bool water;
    readonly ExploreWalkerPaper paper = new();
    readonly Transform root, puppet, tool, wick, blight, cinders, swan, leftWing, rightWing;
    readonly Transform[] drops = new Transform[5], feet = new Transform[2];
    readonly Yeye cat;
    readonly MeshRenderer[] layers;
    readonly Color[] baseInk;
    float previousWet, previousBurn;

    internal Vector3 Tip => root.parent.InverseTransformPoint(wick.position);

    public StoryFigure(Transform parent, Campus campus, int skin, bool water, int outfit)
    {
        this.skin = skin;
        this.outfit=outfit;
        this.water = water;
        root = Group(parent, title: water ? "Ink keeper" : "Flame keeper");
        puppet = Group(root, title: "Character");
        if (skin >= PaperCast.Swan) paper.Shade(root, .55f, .24f);
        switch (skin)
        {
            case 0:
            case 1:
            case 2:
            case 3:
                cat = new Yeye(skin);
                cat.root.SetParent(root, false);
                break;
            case PaperCast.Swan:
                swan = Object.Instantiate(campus.swans[0], puppet, false);
                swan.name = "Ink Lake • shore walk";
                swan.gameObject.SetActive(true);
                leftWing = swan.Find("Wing0_-1");
                rightWing = swan.Find("Wing0_1");
                for (int i = 0; i < feet.Length; i++)
                {
                    paper.Rod(Umber, V(0, .043f), V(0, .307f), .03f);
                    paper.Panel(Ember, Umber, V(0, -.024f), V(-.068f, .045f, -.09f), V(.157f, .043f, -.132f),
                        V(.22f, .042f, -.02f), V(.195f, .044f, .162f), V(-.073f, .046f, .064f));
                    feet[i] = paper.Print(puppet, "Folded webbed foot");
                }
                break;
            default:
                if (!PaperCast.IsReader(skin)) throw new ArgumentOutOfRangeException(nameof(skin));
                break;
        }
        if(skin!=PaperCast.Swan)
            wardrobe=new ExploreWalker(root,null,null,storyActor:cat,outfit:PlayerProfile.Costume(outfit|((int)PaperCast.Reader(skin)<<3)));
        layers = root.GetComponentsInChildren<MeshRenderer>(true);
        baseInk = new Color[layers.Length];
        for (int i = 0; i < layers.Length; i++) baseInk[i] = layers[i].sharedMaterial.color;
        tool = Group(root, title: water ? "Ink bowl" : "Cinnabar taper");
        if (water)
        {
            paper.Sleeve(Marine, Blue, V(), V(0, .184f), .125f, .237f, .82f, 12);
            paper.Sleeve(Teal, Pool, V(0, .174f), V(0, .219f), .24f, .239f, .82f, 12);
            paper.Sleeve(Foam, Pool, V(0, .213f), V(0, .23f), .204f, .2f, .8f, 12);
            paper.Oval(Foam, 0, .122f, -.194f, .048f, .048f, 12);
            paper.Print(tool, "Folded vessel");
            Drop(paper, .137f);
            wick = paper.Print(tool, "Ink drop", V(0, .344f));
        }
        else
        {
            paper.Sleeve("a83733", Red, V(0, -.093f), V(0, .292f), .081f, .128f, .82f, 8);
            paper.Sleeve(Gold, Ochre, V(0, .221f), V(0, .273f), .136f, .144f, .82f, 8);
            paper.Sleeve(Orange, Gold, V(), V(0, .051f), .101f, .108f, .82f, 8);
            paper.Rod(Ink, V(0, .262f), V(0, .36f), .023f);
            paper.Print(tool, "Crimped taper");
            Flame(paper, .39f);
            wick = paper.Print(tool, "Cut flame", V(0, .291f), glow: .75f);
        }
        for (int j = 0; j < 5; ++j)
        {
            Vector3 a = V(.486f, .39f + j * .118f, -.243f);
            Vector3 crest = a + V(.143f + .053f * Sin(j * 4), .109f, -.072f);
            Vector3 curl = a + V(.17f, .25f, -.161f);
            paper.Panel(Ochre, Umber, V(0, 0, .031f), a, crest, a + V(-.012f, .184f));
            paper.Fold("6e362a", a + V(-.012f, .184f), crest, curl);
            paper.Fold(Ember, curl, crest, crest + V(.037f, .031f));
        }
        blight = paper.Print(root, "Curled toast edge");
        for (int j = 0; j < drops.Length; j++)
        {
            Drop(paper, .076f);
            drops[j] = paper.Print(root, "Dripping hem");
        }
        for (int j = 0; j < 3; j++)
        {
            Flame(paper, .224f + .067f * Sin(j * 1.61f), V(.583f, .493f + j * .251f, -.309f));
        }
        cinders = paper.Print(root, "Singed tabs", glow: .53f);
    }

    internal static void Drop(ExploreWalkerPaper p, float r)
    {
        p.Blade(V(0, -.78f * r), V(0, 1.44f * r), V(.68f * r), V(0, 0, -.57f * r), Pool, "298cce");
        p.Blade(V(0, -.78f * r), V(0, 1.44f * r), V(.68f * r), V(0, 0, .48f * r), Foam, Marine);
        p.Fold(Cream, V(0, -.6f * r, -.18f * r), V(.36f * r, .22f * r, -.411f * r), V(.125f * r, .13f * r, -.531f * r));
    }

    internal static void Flame(ExploreWalkerPaper p, float h, Vector3 at = default)
    {
        p.Blade(at, at + V(.137f, 1, .087f) * h, V(.341f * h), V(0, 0, -.286f * h), Ember, Red);
        p.Blade(at, at + V(.137f, 1, .087f) * h, V(.341f * h), V(0, 0, .277f * h), Gold, Ember);
        p.Blade(at, at + V(-.113f, .677f, -.251f) * h, V(.151f * h), V(0, 0, -.298f * h), Lemon, Gold);
    }

    public void Pose(Vector3 local, Vector3 facing, float stride, float jump, float action,
        float charred, float soaked, bool pulling)
    {
        float t = Time.time;
        root.localPosition = local;
        float yaw = -facing.x * 26;
        puppet.localPosition = V(0, jump);
        puppet.localScale = V(1 + .073f * soaked, 1 - .145f * soaked, 1);
        if (cat != null)
        {
            cat.Act(pulling ? Yeye.Pose.Hand : action > 0 ? Yeye.Pose.Push :
                soaked + charred > 0 ? Yeye.Pose.Tilt : Yeye.Pose.Stroll);
            cat.Draw(root.position, root.rotation * Quaternion.Euler(30, yaw, 0), jump,
                0, stride, false, false);
        }
        if(wardrobe!=null)
        {
            wardrobe.StoryFrame(root.position,jump*root.lossyScale.y,0,positioned?root.position-prior:Vector3.zero,
                positioned ? Max(Time.deltaTime,.001f) : 1);
            prior=root.position;
            positioned=true;
        }
        if (swan)
        {
            float gait = Sin(stride), wave = Sin(t * 7) * (action * 34 + jump * 24 + 3);
            puppet.localRotation = Quaternion.Euler(0, 31 + 22 * yaw / 26, 0);
            swan.localRotation = Quaternion.Euler(gait * 8, 0, 2.4f * Sin(t * 2));
            swan.localPosition = V(0, .162f + .033f * Abs(gait));
            leftWing.localEulerAngles = V(wave, 2, 0);
            rightWing.localEulerAngles = V(-wave);
            for (int i = 0; i < feet.Length; i++)
            {
                float step = gait * (i * 2 - 1);
                feet[i].localPosition = V(.171f * step, .093f * Max(0, step), i == 0 ? -.193f : .193f);
            }
        }
        float sign = water ? 1 : -1;
        tool.localPosition = V(.652f * sign, jump + .441f + .255f * action + .031f * Cos(t * 3), -.253f);
        tool.localRotation = Quaternion.Euler(12 * action, 0, sign * (8 + action * (water ? -46 : -22)));
        wick.localScale = V(1 + .53f * action, 1 + .131f * Sin(t * 13) + .7f * action, 1);
        Show(wick, water || soaked < .31f);
        wick.localEulerAngles = V(0, 11 * Sin(t * 5), 11 * Cos(t * 11));
        Show(blight, charred > 0);
        Show(cinders, charred > 0);
        blight.localPosition = V(0, jump);
        blight.localEulerAngles = V(0, 16 * Sin(t * 9));
        cinders.localPosition = V(0, jump + .038f * Sin(t * 15));
        for (int j = 0; j < drops.Length; j++)
        {
            Show(drops[j], soaked > 0);
            if (soaked <= 0) continue;
            float u = Repeat(t * 1.69f + j * .224f, 1);
            drops[j].localPosition = V((j - 2) * .26f, jump + .07f + .701f * (1 - u * u), -.42f);
        }
        if (soaked != previousWet || charred != previousBurn || cat != null && soaked + charred > 0)
        {
            Color stain = Color.Lerp(Color.white, Dye("ac7755"), charred);
            Color wet = Dye("78a2b2");
            stain = Color.Lerp(stain, wet, soaked);
            for (int i = 0; i < layers.Length; i++) Tint(layers[i], baseInk[i] * stain);
            previousBurn = charred;
            previousWet = soaked;
        }
    }

    public void Dispose()
    {
        wardrobe?.Dispose();
        cat?.Dispose();
        paper.Dispose();
        if (root) Object.Destroy(root.gameObject);
    }
}
