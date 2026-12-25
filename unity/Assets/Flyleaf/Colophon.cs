using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;

public partial class Letter
{
    int biography,turnDirection;
    float openedAt,copyUntil;
    bool copied;
    GUIStyle emailFace;
    const int Spreads=3;

    void OpenColophon()
    {
        coverPage=CoverPage.About;
        biography=0;
        optionFocus=0;
        turnDirection=1;
        copyUntil=0;
        openedAt=Time.unscaledTime;
    }

    void FlipColophon(int delta)
    {
        int next=Clamp(biography+delta,0,Spreads-1);
        if(next==biography)return;
        turnDirection=delta;
        biography=next;
        openedAt=Time.unscaledTime;
        optionFocus=biography==Spreads-1?3:2;
        PaperAction(turnLeaf);
    }

    void CopyAddress()
    {
        copied=false;
        try
        {
            GUIUtility.systemCopyBuffer=leaf.email;
            copied=GUIUtility.systemCopyBuffer==leaf.email;
        }
        catch(Exception error)
        {
            Debug.LogWarning("Clipboard unavailable: "+error.GetType().Name);
        }
        if(!copied)biography=0;
        copyUntil=Time.unscaledTime+3;
        PaperAction(slipDrop?slipDrop:turnLeaf);
    }

    void ColophonInput(Keyboard k,bool enter,bool back)
    {
        if(back){BackToCover();return;}
        if(k.cKey.wasPressedThisFrame){CopyAddress();return;}
        if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame){FlipColophon(-1);return;}
        if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame){FlipColophon(1);return;}
        int delta=k.tabKey.wasPressedThisFrame?1:Rows(k);
        if(delta!=0)
        {
            do {optionFocus=(optionFocus+delta+4)%4;}
            while((optionFocus==0&&biography!=0)||(optionFocus==1&&biography==0)||(optionFocus==2&&biography==Spreads-1));
        }
        if(!enter)return;
        if(optionFocus==0)CopyAddress();
        if(optionFocus==1)FlipColophon(-1);
        else if(optionFocus==2)FlipColophon(1);
        else if(optionFocus==3)BackToCover();
    }

    void StationHead(float x,string name,string icon)
    {
        Picture("Marks/"+icon,x,99,44,44);
        BookType(name,new Rect(x+54,92,380,56),30,Blue,TextAnchor.MiddleLeft);
    }

    void InkLines(string line,int x,int y,int height,int size=18,string colour=Ink)=>
        Face(line,new Rect(x,y,414,height),size,colour,TextAnchor.UpperLeft,true);

    void StoryCredits()
    {
        StationHead(176,leaf.title,"Cat");
        BookType(Edition.Text.title,new Rect(176,169,420,48),25,Berry,TextAnchor.MiddleLeft);
        InkLines(leaf.intro,176,223,113);
        Face(leaf.fields[0],new Rect(176,337,61,36),17,Buckram);
        Face(leaf.job,new Rect(237,337,140,36),19);
        Face(leaf.fields[1],new Rect(398,337,61,36),17,Buckram);
        Face(leaf.maker,new Rect(457,337,124,36),19);
        Face(leaf.contact,new Rect(176,394,395,34),21,Berry);
        InkLines(leaf.mail,176,436,62,17);
        Face(leaf.fields[2],new Rect(176,505,49,44),16,Buckram);
        emailFace??=new GUIStyle(GUI.skin.textField)
            {font=font,fontSize=18,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(4,4,0,0)};
        emailFace.normal.background=emailFace.hover.background=emailFace.focused.background=Texture2D.whiteTexture;
        emailFace.normal.textColor=emailFace.hover.textColor=emailFace.focused.textColor=Dye(Blue);
        GUI.backgroundColor=Dye(Ghost);
        GUI.SetNextControlName("address");
        TouchEntry.Field("Contact",new Rect(226,505,211,44),leaf.email,128,emailFace,readOnly:true);
        GUI.backgroundColor=Color.white;
        if(Flag(new Rect(450,505,135,44),leaf.copy,optionFocus==0,17,Berry))CopyAddress();
        StationHead(690,leaf.why,"Bone");
        InkLines(leaf.paper,690,183,105);
        Face(Edition.Text.sponsor,new Rect(690,292,368,36),22,Berry);
        InkLines(Edition.Text.dedication,690,343,68);
        InkLines(Edition.Text.sponsorNames,690,420,77,16,Petrol);
        InkLines(leaf.place,690,505,54,16,Petrol);
    }

    void GuideSection(FlyleafText.Section entry,int x,int y,int height)
    {
        Picture("Marks/"+entry.icon,x,y,32,32);
        Face(entry.name,new Rect(x+42,y-3,365,36),20,Berry);
        InkLines(entry.text,x,y+39,height,17);
    }

    void GuideSpread()
    {
        StationHead(176,leaf.help,"Compass");
        StationHead(690,leaf.help,"Map");
        var guide=TouchDeck.Enabled?leaf.touchControls:leaf.controls;
        GuideSection(guide[0],176,175,102);
        GuideSection(guide[1],176,321,93);
        GuideSection(guide[2],176,458,76);
        GuideSection(guide[3],690,175,158);
        GuideSection(guide[4],690,373,160);
    }

    void FriendsSpread()
    {
        StationHead(176,leaf.cast,"Duo");
        GuideSection(leaf.companions[0],176,179,83);
        GuideSection(leaf.companions[1],176,303,89);
        GuideSection(leaf.companions[2],176,430,114);
        StationHead(690,leaf.credits,"Pen");
        BookType(leaf.maker,new Rect(690,160,160,44),26,Blue,TextAnchor.MiddleLeft);
        Face(leaf.job,new Rect(831,164,182,40),19,Petrol);
        Face(leaf.community,new Rect(690,212,410,30),18,Berry);
        InkLines(leaf.contributors,690,244,56,16,Petrol);
        Face(Edition.Text.title,new Rect(690,308,410,34),21,Berry);
        InkLines(leaf.place,690,346,52,16,Petrol);
        InkLines(Edition.Text.dedication,690,404,56,17);
        for(int i=0;i<4;i++)Ticket(i,new Vector2(735+97*i,506),35,true,(i-1)*3);
    }

    void Colophon()
    {
        Dim(.62f);
        Picture("Flyleaf",96,48,554,606);
        Picture("Flyleaf",631,48,554,606);
        for(int i=0;i<5;i++)Fill(637+i,74,1,547,i<3?BrassInk:Ghost);
        Picture("TapeStrip",221,52,122,24);
        float turn=lowMotion?1:Clamp01((Time.unscaledTime-openedAt)/.28f);
        if(biography==0)StoryCredits();
        else if(biography==1)GuideSpread();
        else FriendsSpread();
        Face(string.Format(leaf.version,Application.version),new Rect(176,570,169,44),15,Petrol);
        Face((biography+1)+"   /   "+Spreads,new Rect(500,570,84,44),16,Buckram,TextAnchor.MiddleRight);
        if(biography>0&&Flag(new Rect(690,570,116,44),leaf.previous,optionFocus==1,17))FlipColophon(-1);
        if(biography<Spreads-1&&Flag(new Rect(814,570,116,44),biography==0?MenuText.Text.manual:leaf.next,optionFocus==2,17))FlipColophon(1);
        if(Flag(new Rect(941,570,164,44),leaf.back,optionFocus==3,17))BackToCover();
        if(turn<1)
        {
            float edge=Cos(PI*SmoothStep(0,1,turn))*turnDirection;
            float span=Abs(edge)*517;
            float start=640+Min(0,edge*517);
            Plate(new Rect(start,69,span,561),Texture2D.whiteTexture,"fbeecf",1-SmoothStep(0,1,turn));
            Plate(new Rect(640+edge*517,69,3,561),Texture2D.whiteTexture,BrassInk,1-turn);
        }
        bool report=copyUntil>Time.unscaledTime;
        Plate(new Rect(372,651,536,49),Print("Band"),report?Petrol:Blue);
        Write(report?(copied?leaf.copied:leaf.manual):leaf.guide,377,651,526,49,17,Cream);
    }
}
