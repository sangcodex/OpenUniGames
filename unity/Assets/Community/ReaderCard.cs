using UnityEngine;
using UnityEngine.InputSystem;
using static Paper;

public partial class Letter
{
#if UNITY_EDITOR
    public static GameObject PrintStudent(bool source=false)
    {
        var parent=new GameObject("Student");
        var model=new ExploreWalker(parent.transform,null,null,outfit:new PlayerProfile{model=Figure.Doll,equipped=Gear.Scarf},sourceGeometry:source);
        model.StoryFrame(Vector3.zero,0,0,Vector3.zero,1);
        return parent;
    }
#endif
    bool firstBinding, focusId, oldChapter, earlierProgress;
    Figure selectedFigure;
    string readerId, formError;
    GUIStyle readerField;
    Edition Copy => Edition.Text;

    void WelcomeInput(Keyboard keys)
    {
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
            keys.spaceKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame) Unseal();
    }

    void Unseal()
    {
        firstBinding=!PlayerProfile.Valid(PlayerProfile.Current.id);
        OpenFlyleaf();
    }

    void WelcomePage()
    {
        Dim(.60f);
        Picture("Flyleaf",238,87,804,535);
        Picture("TapeStrip",531,87,218,43);
        Picture("Marks/Pen",603,154,74,74);
        BookType(Copy.title,new Rect(277,236,726,83),58,Blue);
        Face(Copy.invitation,new Rect(390,328,500,42),24,Ink,TextAnchor.MiddleCenter);
        Stroke(new Vector2(469,395),new Vector2(811,395),2,BrassInk);
        Face(Copy.dedication,new Rect(317,411,646,50),20,Petrol,TextAnchor.MiddleCenter);
        if (Flag(new Rect(506,496,268,56),Copy.welcome,true,21,Berry)) Unseal();
    }

    void OpenIdentity()
    {
        var card=PlayerProfile.Current;
        readerId=PlayerProfile.Valid(card.id)?card.id:MenuText.Text.guest;
        oldChapter=LegacyRecords.Retired;
        selectedFigure=card.model;
        formError=null;
        coverPage=CoverPage.Identity;
        focusId=true;
    }

    void IdentityInput(Keyboard keys)
    {
        if (!firstBinding && keys.escapeKey.wasPressedThisFrame) { BackToCover(); return; }
        if (keys.tabKey.wasPressedThisFrame)
        {
            int slot=System.Array.IndexOf(PaperCast.Readers,selectedFigure);
            int count=PaperCast.Readers.Length;
            selectedFigure=PaperCast.Readers[(slot+(keys.shiftKey.isPressed?count-1:1))%count];
            PaperAction(turnLeaf);
            focusId=true;
        }
        if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) ConfirmReader();
    }

    void ConfirmReader()
    {
        if (!PlayerProfile.Valid(readerId))
        {
            formError=string.IsNullOrWhiteSpace(readerId) ? Copy.missing : Copy.invalid;
            focusId=true;
            return;
        }
        var card=PlayerProfile.Current;
        if (!card.Save(readerId,selectedFigure,card.equipped)) { formError=Copy.writeError; return; }
        earlierProgress=LocalRecords.EarlierProgress;
        firstBinding=false;
        PaperAction(turnLeaf);
        menuFocus=0;
        BackToCover();
    }

    void IdentityPage()
    {
        Dim(.53f);
        Picture("Flyleaf",152,7,976,706);
        Picture("Marks/Bookmark",248,78,47,47);
        BookType(Copy.identity,new Rect(309,70,412,58),34,Blue,TextAnchor.MiddleLeft);
        Face(Copy.model,new Rect(737,82,282,40),20,Petrol,TextAnchor.MiddleRight);
        int firstRow=PaperCast.Readers.Length/2;
        for(int i=0;i<PaperCast.Readers.Length;i++)
        {
            var reader=PaperCast.Readers[i];
            int column=i<firstRow?i:i-firstRow;
            int count=i<firstRow?firstRow:PaperCast.Readers.Length-firstRow;
            float x=640+(column-count*.5f)*132+4;
            float y=i<firstRow?132:261;
            bool selected=selectedFigure==reader;
            var row=new Rect(x,y,124,121);
            bool hover=row.Contains(Event.current.mousePosition);
            Plate(row,Print("CardStock"),selected?Cream:Ghost);
            Picture(PaperCast.Portrait(reader),x+18,y,88,88);
            Face(Copy.models[(int)reader],new Rect(x,y+85,124,31),20,selected?Berry:Blue,TextAnchor.MiddleCenter);
            Fill(x,y+116,124,selected?5:2,selected?Red:hover?Blue:BrassInk);
            if(Hit(row)) { selectedFigure=reader; focusId=true; PaperAction(turnLeaf); }
        }
        Face(Copy.modelLines[(int)selectedFigure],new Rect(250,388,780,38),19,Petrol,TextAnchor.MiddleCenter);
        Face(Copy.name,new Rect(263,434,130,50),24,Blue);
        readerField??=new GUIStyle(GUI.skin.textField)
        {
            font=font,fontSize=26,alignment=TextAnchor.MiddleLeft,
            padding=new RectOffset(16,16,3,3),richText=false
        };
        readerField.normal.background=readerField.hover.background=readerField.focused.background=Texture2D.whiteTexture;
        readerField.normal.textColor=readerField.hover.textColor=readerField.focused.textColor=Dye(Ink);
        GUI.backgroundColor=Dye(Ghost);
        GUI.SetNextControlName("ReaderID");
        string typed=TouchEntry.Field("ReaderID",new Rect(393,434,612,50),readerId,Copy.idLimit+1,readerField);
        GUI.backgroundColor=Color.white;
        if(typed!=readerId){readerId=typed;formError=null;}
        if(focusId && !TouchScreenKeyboard.isSupported && Event.current.type==EventType.Repaint){GUI.FocusControl("ReaderID");focusId=false;}
        Fill(393,484,612,2,GUI.GetNameOfFocusedControl()=="ReaderID"?Red:BrassInk);
        Face(Copy.rules,new Rect(393,490,640,34),17,Petrol);
        Face(formError ?? (oldChapter?Copy.retired:Copy.dedication),new Rect(250,520,780,38),18,
            formError==null?Blue:Berry,TextAnchor.MiddleCenter,true);
        if(Flag(new Rect(486,565,308,55),Copy.confirm,true,21,Berry)) ConfirmReader();
    }
}
