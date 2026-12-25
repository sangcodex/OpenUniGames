using UnityEngine;
using static Paper;

internal sealed partial class ExploreWalker
{
    readonly Yeye paperCat;
    readonly bool story;
    readonly PlayerProfile costume;
    Transform collar, rightSleeve;
    internal bool HasLantern => staff.gameObject.activeSelf;
    internal bool IsVisible => root.gameObject.activeSelf;
    internal void Visible(bool value)
    {
        if (IsVisible == value) return;
        root.gameObject.SetActive(value);
        if (!story && paperCat!=null) paperCat.root.gameObject.SetActive(value);
    }

    internal void SetRoomLayer(int layer)
    {
        void Set(Transform node)
        {
            foreach (var child in node.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer=layer;
        }
        Set(root);
        if (paperCat!=null && !story) Set(paperCat.root);
    }

    void SelectFigure()
    {
        if (paperCat!=null)
        {
            foreach(var part in root.GetComponentsInChildren<MeshRenderer>(true))
                if (!part.transform.IsChildOf(staff) && part.transform!=satchel)
                    part.enabled=false;
            satchel.localPosition=V(-.245f,.038f,.186f);
            satchel.localRotation=Quaternion.Euler(0,180,0);
            satchel.localScale=Vector3.one*1.25f;
        }
        Dress();
    }

    internal void Dress()
    {
        var card=costume??PlayerProfile.Current;
        bool scarf=card.Wearing(Gear.Scarf);
        paperCat?.WearScarf(scarf);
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
        bool doll=PlayerProfile.Current.model==Figure.Doll;
        if(soloModel==null)
        {
            storyActor=actor;
            soloModel=new ExploreWalker(transform,cam,floors,storyActor:actor);
            lastStep=P;
        }
        bool folded=Rolling || actor.Scroll>.01f;
        actor.ShowPaper(!doll || folded);
        soloModel.Visible(visible && !folded);
        if (visible && !folded) soloModel.StoryFrame(P,Air,side,P-lastStep,dt);
        lastStep=P;
    }
}
