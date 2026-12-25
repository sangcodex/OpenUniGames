using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;

internal sealed class Wardrobe
{
    static readonly Rect Tab = new(445,22,145,44);
    const int RowCount = 5;
    int focus;
    bool failed;
    static Rect Row(int i) => new(790,224+i*64,360,48);

    internal static bool Requested(ExploreJournal ui,Keyboard keyboard,Mouse mouse) =>
        keyboard!=null && keyboard.uKey.wasPressedThisFrame ||
        mouse!=null && mouse.leftButton.wasPressedThisFrame && ui.Over(Tab);

    internal static void Badge(ExploreJournal ui)
    {
        ui.Supplies(Tab);
    }

    internal bool Input(ExploreJournal ui,Keyboard k,ExploreWalker walker)
    {
        int choice=-1;
        int figureDelta=0;
        if (k!=null)
        {
            if(k.escapeKey.wasPressedThisFrame || k.uKey.wasPressedThisFrame) return true;
            if(k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) focus=(focus+1)%RowCount;
            if(k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) focus=(focus+RowCount-1)%RowCount;
            if(focus==3 && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) figureDelta=-1;
            if(focus==3 && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) figureDelta=1;
            if(k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) choice=focus;
            for(int i=0;i<4;i++) if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) choice=i;
        }
        for(int i=0;i<RowCount;i++) if(ui.Hit(Row(i))) choice=i;
        if(choice==4) return true;
        if(figureDelta!=0)
        {
            CycleCompanion(figureDelta,walker);
            return false;
        }
        if(choice<0) return false;
        focus=choice;
        if(choice==3)
        {
            CycleCompanion(1,walker);
            return false;
        }
        var card=PlayerProfile.Current;
        var item=(Gear)(1<<focus);
        if((card.owned&item)==0) return false;
        failed=!card.Save(card.id,card.model,card.equipped^item,card.customCatFrame);
        if(!failed) walker.Dress();
        return false;
    }

    void CycleCompanion(int delta,ExploreWalker walker)
    {
        var card=PlayerProfile.Current;
        var customEntries=CatRoster.Current.Entries;
        int stockCount=PaperCast.Readers.Length;
        int total=stockCount+customEntries.Length;
        if(total<=0) return;

        int currentSlot=Array.IndexOf(PaperCast.Readers,card.model);
        if(currentSlot<0) currentSlot=0;
        if(card.HasCustomCat)
        {
            int found=-1;
            for(int i=0;i<customEntries.Length;i++)
            {
                if(string.Equals(customEntries[i].frame,card.customCatFrame,StringComparison.Ordinal))
                {
                    found=i;
                    break;
                }
            }
            currentSlot=found>=0 ? stockCount+found : stockCount-1;
        }

        int nextSlot=(currentSlot+delta+total)%total;
        if(nextSlot<stockCount)
            failed=!card.Save(card.id,PaperCast.Readers[nextSlot],card.equipped);
        else
            failed=!card.Save(card.id,card.model,card.equipped,customEntries[nextSlot-stockCount].frame);

        if(!failed) walker.RefreshFigure();
    }

    internal void Draw(ExploreJournal ui)
    {
        var text=Edition.Text;
        var catText=CatAtelierText.TryLoad();
        var card=PlayerProfile.Current;
        ui.Box(new Rect(750,121,456,536),Shadow);
        ui.Tab(new Rect(742,112,456,536),PaperWhite);
        ui.Box(new Rect(742,112,9,536),Paper.Dye(Paper.Red));
        ui.Text(text.outfit,new Rect(790,134,360,42),28,Navy,TextAnchor.MiddleLeft);
        ui.Text(card.id+"    /    "+card.FigureLabel,new Rect(790,178,365,32),18,Teal,TextAnchor.MiddleLeft);
        for(int i=0;i<3;i++)
        {
            var gear=(Gear)(1<<i);
            string state=(card.owned&gear)==0 ? text.locked : card.Wearing(gear)?text.on:text.off;
            ui.Button(text.gear[i]+"     /     "+state,Row(i),focus==i,19);
        }
        string castGroup=card.HasCustomCat
            ? (catText!=null ? catText.customCatsLabel : text.profile)
            : (catText!=null ? catText.stockCastLabel : text.profile);
        ui.Button(castGroup+"  /  "+card.FigureLabel,Row(3),focus==3,18);
        ui.Button(text.close,Row(4),focus==4);
        ui.Text(failed?text.writeError:"",new Rect(759,586,423,44),failed?14:16,failed?Seal:Rust);
    }
}
