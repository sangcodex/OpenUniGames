using System;
using System.Collections.Generic;
using OpenCampus.Embodiment;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;

internal sealed class Wardrobe
{
    static readonly Rect Tab = new(445, 22, 145, 44);
    const int VisibleRows = 5;
    int focus;
    int pageOffset;
    bool failed;

    internal Action OnRequestDiyWorkshop;

    static Rect Row(int i) => new(768, 198 + i * 52, 404, 43);
    static Rect DiyRow => new(768, 470, 404, 42);
    static Rect CloseRow => new(768, 520, 404, 44);
    static Rect PrevPageBtn => new(1096, 146, 34, 34);
    static Rect NextPageBtn => new(1138, 146, 34, 34);

    internal static bool Requested(ExploreJournal ui, Keyboard keyboard, Mouse mouse) =>
        keyboard != null && keyboard.uKey.wasPressedThisFrame ||
        mouse != null && mouse.leftButton.wasPressedThisFrame && ui.Over(Tab);

    internal static void Badge(ExploreJournal ui)
    {
        ui.Supplies(Tab);
    }

    internal bool Input(ExploreJournal ui, Keyboard k, ExploreWalker walker)
    {
        IReadOnlyList<AccessoryDefinition> items = EmbodimentBridge.Catalog.Accessories;
        int totalOptions = items.Count + 2;
        focus = Mathf.Clamp(focus, 0, Mathf.Max(0, totalOptions - 1));

        int choice = -1;
        if (k != null)
        {
            if (k.escapeKey.wasPressedThisFrame || k.uKey.wasPressedThisFrame) return true;
            if (k.kKey.wasPressedThisFrame && OnRequestDiyWorkshop != null)
            {
                OnRequestDiyWorkshop();
                return true;
            }
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)
            {
                focus = (focus + 1) % totalOptions;
                EnsureFocusVisible(items.Count);
            }
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)
            {
                focus = (focus + totalOptions - 1) % totalOptions;
                EnsureFocusVisible(items.Count);
            }
            if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
            {
                choice = focus;
            }
            for (int i = 0; i < Mathf.Min(7, items.Count); i++)
            {
                if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) choice = i;
            }
        }

        if (items.Count > VisibleRows)
        {
            if (ui.Hit(PrevPageBtn)) pageOffset = Mathf.Max(0, pageOffset - VisibleRows);
            if (ui.Hit(NextPageBtn)) pageOffset = Mathf.Min(Mathf.Max(0, items.Count - VisibleRows), pageOffset + VisibleRows);
        }

        int visibleCount = Mathf.Min(VisibleRows, Mathf.Max(0, items.Count - pageOffset));
        for (int i = 0; i < visibleCount; i++)
        {
            if (ui.Hit(Row(i))) choice = pageOffset + i;
        }
        if (ui.Hit(DiyRow)) choice = items.Count;
        if (ui.Hit(CloseRow)) choice = items.Count + 1;

        if (choice == items.Count + 1) return true;
        if (choice == items.Count)
        {
            OnRequestDiyWorkshop?.Invoke();
            return true;
        }
        if (choice < 0 || choice >= items.Count) return false;

        focus = choice;
        EnsureFocusVisible(items.Count);
        var card = PlayerProfile.Current;
        failed = !card.ToggleAccessory(items[choice].id);
        if (!failed) walker.Dress();
        return false;
    }

    void EnsureFocusVisible(int itemCount)
    {
        if (focus >= itemCount) return;
        if (focus < pageOffset) pageOffset = focus;
        else if (focus >= pageOffset + VisibleRows) pageOffset = focus - VisibleRows + 1;
    }

    internal void Draw(ExploreJournal ui)
    {
        var text = Edition.Text;
        var card = PlayerProfile.Current;
        IReadOnlyList<AccessoryDefinition> items = EmbodimentBridge.Catalog.Accessories;
        pageOffset = Mathf.Clamp(pageOffset, 0, Mathf.Max(0, items.Count - VisibleRows));

        ui.Box(new Rect(740, 105, 476, 496), Shadow);
        ui.Tab(new Rect(732, 96, 476, 496), PaperWhite);
        ui.Box(new Rect(732, 96, 9, 496), Paper.Dye(Paper.Red));
        ui.Text(text.outfit, new Rect(768, 114, 310, 38), 26, Navy, TextAnchor.MiddleLeft);
        ui.Text(card.id + "   /   " + card.AvatarDisplayName, new Rect(768, 152, 320, 30), 17, Teal, TextAnchor.MiddleLeft);

        if (items.Count > VisibleRows)
        {
            ui.Button("<", PrevPageBtn, false, 16);
            ui.Button(">", NextPageBtn, false, 16);
        }

        int visibleCount = Mathf.Min(VisibleRows, Mathf.Max(0, items.Count - pageOffset));
        for (int i = 0; i < visibleCount; i++)
        {
            int idx = pageOffset + i;
            AccessoryDefinition acc = items[idx];
            bool worn = card.HasAccessory(acc.id);
            bool locked = acc.legacyGearBit > 0 && ((int)card.owned & acc.legacyGearBit) == 0;
            string state = locked ? text.locked : worn ? text.on : text.off;
            ui.Button(acc.displayName + "    /    " + state, Row(i), focus == idx, 17);
        }

        string diyLabel = EmbodimentBridge.Config.ui.wardrobeOpenButton;
        ui.Button(diyLabel, DiyRow, focus == items.Count, 16);
        ui.Button(text.close, CloseRow, focus == items.Count + 1, 18);
        if (failed)
        {
            ui.Text(text.writeError, new Rect(768, 566, 404, 24), 14, Seal);
        }
    }
}
