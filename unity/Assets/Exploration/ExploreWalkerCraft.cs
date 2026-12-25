using UnityEngine;
using static Paper;
using static CutStock;

// The student has a folded jacket, layered hair, a newsboy cap and a hinged ginkgo pin.
internal sealed partial class ExploreWalker
{
    const string Edge = "202941", Jade = "189f91", Shade = "146776", Poppy = "ed5031";
    const string Wheat = "ffcc63", Ivory = "fff4cf", Clay = "983931", LeafTip = "b6db51";
    static readonly Vector3 Hook = V(.586f, .462f, -.082f);
    static readonly Vector3 Wick = V(0, -.297f);

    readonly Transform[] pleats=new Transform[6];
    void FoldCoat()
    {
        var p = paper;
        for (int i = 0; i < 2; ++i)
        {
            p.Sleeve(Ivory, Wheat, V(), V(0,.19f), .047f, .056f);
            gaiters[i] = p.Bind(root, "Pleated gaiter "+i);
            p.Sleeve(Edge, Blue, V(0,.012f,-.026f), V(0,.084f,-.026f), .074f, .063f, 1.41f);
            p.Sleeve(Clay, Poppy, V(0,.062f,-.03f), V(0,.094f,-.03f), .074f, .057f, 1.36f);
            boots[i] = p.Bind(root, "Folded shoe "+i);
        }

        p.Sleeve(Edge, Shade, V(0,-.173f), V(0,-.129f), .213f, .212f, .82f);
        p.Sleeve(Wheat, Orange, V(0,-.148f), V(0,-.117f), .221f, .215f, .82f);
        p.Sleeve(Jade, Shade, V(0,-.125f), V(0,.135f), .224f, .128f, .85f);
        p.Fold("68c9b2", V(-.012f,-.113f,-.19f), V(-.11f,.1f,-.107f), V(.117f,.1f,-.107f));
        p.Fold("187787", V(-.04f,-.119f,-.192f), V(.113f,.104f,-.117f), V(.14f,-.11f,-.155f));
        p.Rod(Wheat, V(-.041f,-.124f,-.198f), V(.102f,.089f,-.136f), .009f);
        coat = p.Bind(root, "Jade overcoat");
        for(int i=0;i<pleats.Length;i++)
        {
            float a=(i+.5f)*UnityEngine.Mathf.PI/3;
            float side=UnityEngine.Mathf.Sin(a),back=UnityEngine.Mathf.Cos(a);
            p.Panel(i%2==0?"32b5a4":"26858b",Shade,V(0,0,-.009f),V(-.081f,0),V(.081f,0),
                V(.103f,-.174f,.054f),V(0,-.213f,.074f),V(-.103f,-.174f,.054f));
            p.Fold("87d4b1",V(0,0,.013f),V(.1f,-.174f,.06f),V(0,-.207f,.08f));
            p.Rod(Wheat,V(-.074f,-.16f,.063f),V(0,-.19f,.079f),.005f);
            pleats[i]=p.Bind(coat,"Jacket pleat "+i,V(side*.187f,.021f,back*.163f));
        }
        p.Sleeve(Shade, Jade, V(), V(-.105f,-.124f,-.056f), .058f, .08f);
        p.Sleeve(Wheat, Ivory, V(-.101f,-.122f,-.058f), V(-.121f,-.183f,-.095f), .059f, .043f);
        freeArm = p.Bind(coat, "Loose sleeve", V(-.14f,.059f));
        var grip = V(.187f,.046f,-.074f);
        p.Sleeve(Shade, Jade, V(), grip * .86f, .061f, .078f);
        p.Sleeve(Ivory, Wheat, grip + V(0,-.044f), grip + V(0,.057f), .056f, .06f);
        p.Oval(Ivory, grip.x, grip.y, -.137f, .055f, .055f);
        rightSleeve = p.Bind(coat, "Lantern sleeve", V(.137f,.056f,-.037f));
    }

    void FoldScarf()
    {
        var p = paper;
        p.Sleeve(Clay, Poppy, V(0,.081f), V(0,.18f), .202f, .187f);
        p.Sleeve(Poppy, "ff8243", V(0,.118f), V(0,.167f), .217f, .203f);
        p.Oval(Wheat, 0, .068f, -.199f, .046f, .046f, 8);
        p.Oval(Clay, 0, .068f, -.204f, .019f, .019f, 8);
        for (int side = -1; side <= 1; side += 2)
        {
            var knot = V(0,.088f,.229f);
            var crease = V(.133f*side,.085f,.209f);
            p.Fold(Poppy, knot, V(.114f*side,.135f,.205f), crease);
            p.Fold("ff813d", knot, crease, V(.118f*side,.026f,.215f));
            p.Fold(Clay, knot, V(.041f*side,.074f,.206f),
                V(.097f*side,-.072f,.204f), V(.045f*side,-.045f,.221f));
        }
        p.Oval(Wheat, 0, .086f, .232f, .034f, .033f, 8);
        collar = p.Bind(coat, "Folded scarf");

        p.Fold(Clay, V(0,0), V(-.054f,.06f), V(-.279f,.028f,.095f), V(-.211f,-.081f,.106f));
        p.Fold(Poppy, V(0,0,-.004f), V(-.054f,.066f,-.005f), V(-.33f,.078f,.105f), V(-.235f,-.007f,.1f));
        p.Fold(Wheat,V(-.23f,.071f,.056f),V(-.264f,.075f,.073f),V(-.205f,-.012f,.071f),V(-.181f,-.008f,.056f));
        ribbon = p.Bind(coat, "Book ribbon", V(-.13f,.139f,.045f));
    }

    static readonly Vector3[] crown = {
        V(-.145f,.178f,-.018f), V(.179f,.203f,-.021f),
        V(-.023f,.151f,-.059f), V(.065f,.195f,-.076f),
        V(-.112f,.087f,.01f), V(.139f,.098f,.026f)
    };

    void FoldHood()
    {
        var p = paper;
        const string skin="ffd4a5", shade="d98d6b", hair="48313a", copper="7d4941", navy="233c5d";
        p.Sleeve(skin,shade,V(0,-.245f),V(0,-.118f),.079f,.084f);
        p.Sleeve(hair,"583644",V(0,-.144f,.047f),V(0,.065f,.046f),.194f,.237f,.84f,12);
        p.Sleeve(hair,copper,V(0,.063f,.046f),V(0,.158f,.034f),.237f,.145f,.84f,12);
        p.Sleeve(skin,"ffdcb5",V(0,-.154f,-.025f),V(0,.094f,-.025f),.156f,.193f,.72f,12);
        p.Seal(skin,shade,V(0,-.017f,-.167f),.193f,.169f,.118f,18);
        for(int i=-1;i<=1;i+=2)
        {
            p.Seal(skin,shade,V(i*.199f,-.039f,-.088f),.045f,.055f,.077f,12);
            p.Oval("ec9176",i*.125f,-.069f,-.171f,.038f,.02f,12);
            p.Panel(hair,copper,V(0,0,.071f),V(.13f*i,.116f,-.174f),V(.214f*i,.104f,-.151f),
                V(.214f*i,.01f,-.14f),V(.176f*i,-.058f,-.174f));
            p.Rod(hair,V(.045f*i,.047f,-.174f),V(.103f*i,.049f,-.174f),.006f);
            p.Rod("9d5250",V(0,-.101f,-.175f),V(i*.036f,-.087f,-.175f),.006f);
        }
        for(int n=0;n<5;n++)
        {
            float x=(n-2)*.064f;
            p.Panel(n%2==0?hair:"593843",copper,V(0,0,.037f),V(x-.042f,.131f,-.181f),
                V(x+.05f,.132f,-.181f),V(x-.028f,.062f+(n%2)*.018f,-.184f));
        }
        p.Sleeve(navy,Blue,V(0,.101f),V(0,.143f),.241f,.248f,.88f,12);
        p.Sleeve("386787","284b70",V(0,.142f),V(-.024f,.218f,.018f),.257f,.239f,.9f,10);
        p.Sleeve("417998","345878",V(-.024f,.217f,.018f),V(-.035f,.274f,.01f),.24f,.05f,.9f,10);
        p.Sleeve(Wheat,Orange,V(0,.138f),V(0,.154f),.252f,.255f,.88f,12);
        p.Sleeve(navy,Blue,V(0,.091f,-.15f),V(0,.109f,-.15f),.207f,.212f,.69f,12);
        p.Seal(Wheat,Clay,V(0,.181f,-.225f),.041f,.042f,.022f,8);
        p.Oval(Cream,0,.182f,-.228f,.014f,.022f,6);
        p.Seal(Ivory,Shade,V(0,.066f,.24f),.061f,.04f,.009f,8);
        hood=p.Bind(coat,"Student cap and hair",V(0,.345f,.016f));
        for(int i=-1;i<=1;i+=2)
        {
            float x=.078f*i;
            p.Oval(Edge,x,0,-.046f,.022f,.031f,12);
            p.Oval(Cream,x-.006f,.011f,-.049f,.007f,.008f,8);
        }
        eyes=p.Bind(hood,"Ink eyes",V(0,.012f,-.134f));

        p.Rod(Clay, V(), V(.019f,.111f), .009f);
        var a = V(.012f,.077f);
        p.Fold(Wheat, a, crown[2], crown[0]);
        p.Fold(Orange, a, crown[0], crown[4]);
        p.Fold(Ivory, a, crown[3], crown[1]);
        p.Fold(Wheat, a, crown[1], crown[5]);
        sprout = p.Bind(hood, "Folded ginkgo pin", V(.148f,.191f,-.106f));
    }

    void FoldLantern()
    {
        var p = paper;
        p.Rod(Edge, V(.087f,-.049f,-.068f), Hook, .026f);
        p.Rod(Wheat, V(.23f,.077f,-.096f), Hook + V(0,0,-.021f), .011f);
        p.Oval(Poppy, Hook.x, Hook.y, -.115f, .041f, .038f, 8);
        staff = p.Bind(coat, "Bamboo handle", V(.137f,.056f,-.037f));

        var link = V(0,.082f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 loop = V(side * .105f,-.016f);
            p.Rod(Edge, link, loop, .014f);
            p.Rod(Edge, loop, V(side * .102f,-.172f), .014f);
            var rib = V(.093f * side,-.297f,-.121f);
            p.Rod(Clay, V(.071f * side,-.211f,-.098f), rib, .009f);
            p.Rod(Clay, rib, V(.071f * side,-.412f,-.098f), .009f);
        }
        p.Sleeve(Clay, Poppy, V(0,-.203f), V(0,-.149f), .154f, .085f, .9f);
        p.Sleeve(Edge, Clay, V(0,-.222f), V(0,-.193f), .153f, .151f, .9f);
        p.Sleeve(Poppy, Clay, V(0,-.451f), V(0,-.398f), .087f, .143f, .9f);
        p.Sleeve(Wheat, Orange, V(0,-.418f), V(0,-.394f), .145f, .141f, .91f);
        cage = Group(staff, title: "Hanging lantern");
        cage.localPosition = Hook;
        cage.localScale = V(1.17f, 1.04f, 1.15f);
        var ribs = p.Bind(cage, "Suspension and rims", -link);
        p.Sleeve(Wheat, Orange, V(0,-.105f), V(), .122f, .162f, .85f);
        p.Sleeve("fff5b3", Gold, V(), V(0,.094f), .162f, .121f, .85f);
        p.Oval(Cream, 0, 0, -.14f, .046f, .064f, 6);
        flame = p.Bind(ribs, "Folded amber lantern", Wick, .73f);
        p.Rod(Edge, V(), V(0,-.062f), .012f);
        p.Sleeve(Poppy, "fe7737", V(0,-.143f), V(0,-.049f), .043f, .016f);
        p.Oval(Wheat, 0, -.046f, -.022f, .029f, .026f, 8);
        tassel = p.Bind(ribs, "Silk knot", V(0,-.442f));
    }
}
