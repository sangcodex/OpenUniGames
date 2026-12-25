using System;
using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

internal sealed partial class ExploreWalker
{
    readonly Figure figure;
    readonly Vector3 gazeOrigin;
    Transform flair;
    float rotor;

    // The prefab contains only a selected reader's moving pieces. Scarf, lamp and pack
    // share the original walker's hinges, foot placement and equipment switches.
    void BindClassmate()
    {
        string path = "Readers/Classmate" + figure;
        var source = Resources.Load<GameObject>(path);
        if (!source) throw new InvalidOperationException("Missing classmate " + path);
        var model = Object.Instantiate(source, root, false).GetComponent<PaperModel>();
        var stock = new MaterialPropertyBlock();
        stock.SetFloat("_Mask", 0);
        stock.SetFloat("_Grain", .075f);
        foreach (var part in model.Parts)
            part.GetComponent<MeshRenderer>().SetPropertyBlock(stock);
        coat = model.Part("Coat");
        hood = model.Part("Hood");
        eyes = model.Part("Eyes");
        sprout = model.Part("Crest");
        flair = model.Part("Flair");
        freeArm = model.Part("Loose");
        rightSleeve = model.Part("Grip");
        boots[0] = model.Part("BootL");
        boots[1] = model.Part("BootR");
        gaiters[0] = model.Part("ShinL");
        gaiters[1] = model.Part("ShinR");
    }

    void FitPack()
    {
        // Carry the optional envelope on the opposite hip from the brush or film.
        float side = figure == Figure.Fox ? -1 : 1;
        satchel.localScale = Vector3.one * .72f;
        if (figure is Figure.Deer or Figure.Pilot or Figure.Lion)
        {
            // Mount on the moving cape or wing so the envelope cannot sink into it.
            satchel.SetParent(flair, false);
            satchel.localRotation = figure == Figure.Deer ? Quaternion.Euler(-24, 0, 0) : Quaternion.identity;
            satchel.localPosition = figure switch
            {
                Figure.Deer => V(.117f, -.288f, .007f),
                Figure.Pilot => V(.158f, -.025f, .001f),
                _ => V(.107f, -.164f, -.011f)
            };
            return;
        }
        satchel.localRotation = Quaternion.Euler(0, side * 15, 0);
        satchel.localPosition = V(side * .135f, -.105f, .051f);
    }

    void AnimateClassmate(float stride, float pedal, float breath, float lift, float lean, float sidle, float dt)
    {
        // Keep each portrait's pupils on its own face plane, inside the glasses or eye patches.
        eyes.localPosition = gazeOrigin + V(-glance * .00015f, .003f * breath);
        var nod = V(stride * 3, 0, 2 * breath - lean * 5 + 3 * pedal);
        var sway = V(-2 * breath - 5 * motion - 4 * lift, 3 * stride, 3 * pedal);
        switch (figure)
        {
            case Figure.Lion:
                nod.z *= 1.65f;
                sway.x *= 1.5f;
                break;
            case Figure.Deer:
                nod *= .5f;
                sway.x -= 10 * motion + 8 * lift;
                break;
            case Figure.Lotus:
                nod.z += 3 * Sin(time * 3.6f);
                sway *= .55f;
                break;
            case Figure.Fox:
                nod *= .48f;
                sway = V(0, -7 + 10 * Sin(time * 3.8f) + 9 * stride, 5 * breath + 6 * pedal);
                break;
            case Figure.Panda:
                nod *= .4f;
                sway = V(2 * breath, 4 * pedal, -5 * breath + 7 * stride);
                break;
            case Figure.Pilot:
                rotor = Repeat(rotor + Min(.06f, dt) * (75 + 360 * motion + 255 * lift), 360);
                nod = V(0, rotor);
                sway = V(-3 * breath - 8 * lift, 0, -8 * lean + 2 * stride);
                break;
        }
        sprout.localRotation = Quaternion.Euler(nod);
        flair.localRotation = Quaternion.Euler(sway * (1 - sidle));
        // The wide hats and long blades turn edge-on at the folding screen.
        hood.localScale = V(1, 1, 1 - .28f * sidle);
        flair.localScale = V(1, 1, 1 - .51f * sidle);
    }
}
