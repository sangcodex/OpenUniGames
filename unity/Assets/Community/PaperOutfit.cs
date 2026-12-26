using OpenCampus.Embodiment;
using UnityEngine;
using static Paper;

internal sealed partial class ExploreWalker
{
    readonly Transform parentTransform;
    readonly Yeye paperCat;
    readonly bool story;
    readonly PlayerProfile costume;
    EmbodiedActor embodied;
    int activeLayer;
    bool indoors;
    Transform collar, rightSleeve;
    internal bool UsesCat => paperCat != null;
    internal bool HasLantern => staff.gameObject.activeSelf;
    internal bool IsVisible => root.gameObject.activeSelf;

    internal void SetIndoors(bool value)
    {
        if (indoors == value) return;
        indoors = value;
        actorSeat = null;
        seatStudio = null;
        actorFrame.seat = null;
    }

    internal void Visible(bool value)
    {
        if (!value)
        {
            actorSeat = null;
            seatStudio = null;
            actorFrame.seat = null;
        }
        if (IsVisible != value)
        {
            root.gameObject.SetActive(value);
            if (!story && paperCat != null) paperCat.root.gameObject.SetActive(value);
        }
        if (embodied != null && embodied.Root != null && embodied.Root.gameObject.activeSelf != value)
        {
            embodied.Root.gameObject.SetActive(value);
        }
    }

    internal void SetRoomLayer(int layer)
    {
        activeLayer = layer;
        void Set(Transform node)
        {
            foreach (var child in node.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
        }
        Set(root);
        embodied?.SetLayer(layer);
        if (paperCat != null && !story) Set(paperCat.root);
    }

    void SelectFigure()
    {
        if (embodied != null)
        {
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                part.enabled = part.transform.IsChildOf(staff);
        }
        else if (paperCat != null)
        {
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                if (!part.transform.IsChildOf(staff) && part.transform != satchel)
                    part.enabled = false;
            satchel.localPosition = V(-.245f, .038f, .186f);
            satchel.localRotation = Quaternion.Euler(0, 180, 0);
            satchel.localScale = Vector3.one * 1.25f;
        }
        else
        {
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                part.enabled = true;
        }
        Dress();
    }

    internal void SwitchAvatar(ActorDefinition nextActor)
    {
        if (nextActor == null || story) return;
        embodied?.Dispose();
        embodied = null;
        if (!nextActor.isLegacyPaperDoll)
        {
            embodied = new EmbodiedActor(parentTransform, nextActor, EmbodimentBridge.GlbLoader);
            embodied.SetLayer(activeLayer);
            if (embodied.Root != null) embodied.Root.gameObject.SetActive(IsVisible);
        }
        SelectFigure();
    }

    internal void Dress()
    {
        var card = costume ?? PlayerProfile.Current;
        bool scarf = card.Wearing(Gear.Scarf);
        paperCat?.WearScarf(scarf);
        collar.gameObject.SetActive(embodied == null && scarf);
        ribbon.gameObject.SetActive(embodied == null && scarf);
        satchel.gameObject.SetActive(embodied == null && card.Wearing(Gear.Backpack));
        staff.gameObject.SetActive(embodied == null && card.Wearing(Gear.Lantern));
        embodied?.SyncAccessories(card.ResolveEquippedAccessoryDefinitions());
    }

    internal void StoryFrame(Vector3 at, float air, float side, Vector3 travel, float dt)
    {
        Draw(at, air, side, travel, false, dt, null);
    }
}

public sealed partial class Yeye
{
    internal void WearScarf(bool on)
    {
        foreach (var panel in scarf) panel.gameObject.SetActive(on);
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
    int partnerLook = -1, receivedLook;

    void ShowPartner(Yeye actor, Vector3 at, float air, float side)
    {
        if (replay) return;
        if (partnerModel == null || partnerLook != receivedLook || actor != partnerActor)
        {
            partnerModel?.Dispose();
            partnerActor = actor;
            partnerLook = receivedLook;
            partnerModel = new ExploreWalker(transform, cam, floors, storyActor: actor, outfit: PlayerProfile.Costume(partnerLook));
            partnerStep = at;
        }
        bool folded = Rolling || actor.Scroll > .01f;
        actor.ShowPaper(partnerModel.UsesCat || folded);
        partnerModel.Visible(actor.root.gameObject.activeSelf && !folded);
        if (actor.root.gameObject.activeSelf && !folded)
            partnerModel.StoryFrame(at, air, side, at - partnerStep, Time.deltaTime);
        partnerStep = at;
    }

    Vector3 lastStep;
    void Personalize(bool visible, float dt)
    {
        var actor = paired && !box.Hosting ? companion : cat;
        if (replay || title || rehearsal)
        {
            if (soloModel != null)
            {
                soloModel.Dispose();
                soloModel = null;
                storyActor.WearScarf(true);
                storyActor.ShowPaper(true);
            }
            if (partnerModel != null)
            {
                partnerModel.Dispose();
                partnerModel = null;
                partnerActor.ShowPaper(true);
                partnerActor.WearScarf(true);
            }
            actor.ShowPaper(true);
            return;
        }
        if (soloModel == null)
        {
            storyActor = actor;
            soloModel = new ExploreWalker(transform, cam, floors, storyActor: actor);
            lastStep = P;
        }
        bool folded = Rolling || actor.Scroll > .01f;
        actor.ShowPaper(soloModel.UsesCat || folded);
        soloModel.Visible(visible && !folded);
        if (visible && !folded) soloModel.StoryFrame(P, Air, side, P - lastStep, dt);
        lastStep = P;
    }
}
