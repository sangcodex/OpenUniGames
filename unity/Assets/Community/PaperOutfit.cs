using UnityEngine;
using static Paper;

internal sealed partial class ExploreWalker
{
    Yeye paperCat;
    CatPaperActor customCat;
    Transform actorParent;
    Yeye storyBound;
    Vector3 satchelHomePos, satchelHomeScale;
    Quaternion satchelHomeRot;
    int roomLayer = -1;
    bool isVisible = true;
    readonly bool story;
    readonly PlayerProfile costume;
    Transform collar, rightSleeve;
    internal bool HasLantern => staff.gameObject.activeSelf;

    internal void Visible(bool value)
    {
        isVisible = value;
        root.gameObject.SetActive(value);
        if (!story && paperCat != null) paperCat.root.gameObject.SetActive(value);
        if (customCat != null) customCat.SetVisible(value);
    }

    internal void SetRoomLayer(int layer)
    {
        roomLayer = layer;
        SetNodeLayer(root, layer);
        if (paperCat != null && !story) SetNodeLayer(paperCat.root, layer);
        if (customCat != null) customCat.SetLayer(layer);
    }

    static void SetNodeLayer(Transform node, int layer)
    {
        foreach (var child in node.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    internal void RefreshFigure()
    {
        var card = costume ?? PlayerProfile.Current;
        if (card.TryGetCustomCat(out var frame))
        {
            if (!story && paperCat != null)
            {
                paperCat.Dispose();
                paperCat = null;
            }
            else if (story)
            {
                paperCat = null;
            }

            bool memorial = frame.Status == CatMascotStatus.ForeverOnPaper;
            if (customCat != null)
            {
                customCat.ApplyVisual(frame.Visual, memorial);
            }
            else
            {
                customCat = new CatPaperActor(actorParent, frame.Visual, isHero: true, goldenMemorial: memorial);
                if (roomLayer >= 0) customCat.SetLayer(roomLayer);
            }
            customCat.SetVisible(isVisible);
            SelectFigure();
            return;
        }

        if (customCat != null)
        {
            customCat.Dispose();
            customCat = null;
        }

        if (card.model != Figure.Doll)
        {
            int skin = PaperCast.Skin(card.model);
            if (paperCat == null)
            {
                paperCat = storyBound ?? new Yeye(skin);
                if (!story)
                {
                    paperCat.root.SetParent(actorParent, false);
                    if (roomLayer >= 0) SetNodeLayer(paperCat.root, roomLayer);
                }
            }
            paperCat.WearCoat(skin);
            if (!story) paperCat.root.gameObject.SetActive(isVisible);
        }
        else if (!story && paperCat != null)
        {
            paperCat.Dispose();
            paperCat = null;
        }
        else if (story)
        {
            paperCat = null;
        }

        SelectFigure();
    }

    void SelectFigure()
    {
        bool usingPaperCat = paperCat != null;
        bool usingCustomCat = customCat != null;
        bool usingCat = usingPaperCat || usingCustomCat;
        foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
            part.enabled = !usingCat || part.transform.IsChildOf(staff) || part.transform == satchel;

        if (usingPaperCat)
        {
            satchel.localPosition = V(-.245f, .038f, .186f);
            satchel.localRotation = Quaternion.Euler(0, 180, 0);
            satchel.localScale = Vector3.one * 1.25f;
        }
        else if (usingCustomCat)
        {
            satchel.localPosition = V(0f, .085f, .145f);
            satchel.localRotation = Quaternion.Euler(0, 180, 0);
            satchel.localScale = Vector3.one * 1.12f;
        }
        else
        {
            satchel.localPosition = satchelHomePos;
            satchel.localRotation = satchelHomeRot;
            satchel.localScale = satchelHomeScale;
        }
        Dress();
    }

    internal void Dress()
    {
        var card = costume ?? PlayerProfile.Current;
        bool scarf = card.Wearing(Gear.Scarf);
        paperCat?.WearScarf(scarf);
        customCat?.SetScarfOverride(scarf);
        collar.gameObject.SetActive(scarf);
        ribbon.gameObject.SetActive(scarf);
        satchel.gameObject.SetActive(card.Wearing(Gear.Backpack));
        staff.gameObject.SetActive(card.Wearing(Gear.Lantern));
    }

    internal void StoryFrame(Vector3 at,float air,float side,Vector3 travel,float dt)
    {
        Draw(at,air,side,travel,false,dt,null);
    }
}

public sealed partial class Yeye
{
    internal void WearScarf(bool on)
    {
        foreach(var panel in scarf)panel.gameObject.SetActive(on);
        knot.gameObject.SetActive(on);
    }

    internal void ShowPaper(bool visible)
    {
        body.gameObject.SetActive(visible);
        shadow.gameObject.SetActive(visible);
    }
}

public partial class Letter
{
    ExploreWalker soloModel;
    ExploreWalker partnerModel;
    Yeye storyActor, partnerActor;
    Vector3 partnerStep;
    int partnerLook=-1, receivedLook;

    void ShowPartner(Yeye actor,Vector3 at,float air,float side)
    {
        if(replay)return;
        if(partnerModel==null || partnerLook!=receivedLook || actor!=partnerActor)
        {
            partnerModel?.Dispose();
            partnerActor=actor;
            partnerLook=receivedLook;
            partnerModel=new ExploreWalker(transform,cam,floors,storyActor:actor,outfit:PlayerProfile.Costume(partnerLook));
            partnerStep=at;
        }
        bool folded=Rolling||actor.Scroll>.01f;
        actor.ShowPaper(PlayerProfile.Costume(partnerLook).model!=Figure.Doll||folded);
        partnerModel.Visible(actor.root.gameObject.activeSelf&&!folded);
        if(actor.root.gameObject.activeSelf&&!folded)
            partnerModel.StoryFrame(at,air,side,at-partnerStep,Time.deltaTime);
        partnerStep=at;
    }
    Vector3 lastStep;
    void Personalize(bool visible,float dt)
    {
        var actor=paired&&!box.Hosting?companion:cat;
        if(replay || title || rehearsal)
        {
            if (soloModel!=null)
            {
                soloModel.Dispose();
                soloModel=null;
                storyActor.WearScarf(true);
                storyActor.ShowPaper(true);
            }
            if(partnerModel!=null)
            {
                partnerModel.Dispose();
                partnerModel=null;
                partnerActor.ShowPaper(true);
                partnerActor.WearScarf(true);
            }
            actor.ShowPaper(true);
            return;
        }
        bool customAvatar = PlayerProfile.Current.model == Figure.Doll || PlayerProfile.Current.HasCustomCat;
        if(soloModel==null)
        {
            storyActor=actor;
            soloModel=new ExploreWalker(transform,cam,floors,storyActor:actor);
            lastStep=P;
        }
        bool folded=Rolling || actor.Scroll>.01f;
        actor.ShowPaper(!customAvatar || folded);
        soloModel.Visible(visible && !folded);
        if (visible && !folded) soloModel.StoryFrame(P,Air,side,P-lastStep,dt);
        lastStep=P;
    }
}
