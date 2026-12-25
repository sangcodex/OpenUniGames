using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using static Paper;
using static Campus;

public partial class Letter
{
    enum CoverPage { Start, Welcome, Identity, Preferences, Files, About, Campuses, Duo, Plot, CatAtelier }
    enum CoverKey { Files, Options }
    CoverPage coverPage;
    int menuFocus,optionFocus;
    int fileAction;
    float fileDeadline;
    bool fileBackup;
    Mail savedLetter;
    string ArchiveKey=>Slot+".archive";
    const string CaptionKey="Foldbook.Caption";
    const string MotionKey="Foldbook.SlowPaper";
    bool showControls=true,lowMotion;
    VisitingDuoKind duoPickerKind;
    bool inSettings=>coverPage==CoverPage.Preferences;

    void FrontAction(CoverKey action)
    {
        if(changingPage)return;
        PaperAction(turnLeaf);
        optionFocus=0;
        if(action==CoverKey.Files)
        {
            fileAction=0;
            fileBackup=TryReadTravel(ArchiveKey,out savedLetter);
            coverPage=CoverPage.Files;
        }
        else coverPage=CoverPage.Preferences;
    }

    void SelectMode(int index)
    {
        menuFocus=index;
        PaperAction(turnLeaf);
        var profile=PlayerProfile.Current;
        if(index<2 && !PlayerProfile.Valid(profile.id) && !profile.Save(MenuText.Text.guest,profile.model,profile.equipped))
        {OpenIdentity();formError=Copy.writeError;return;}
        if(index==0)
        {
            duoPickerKind=VisitingDuoKind.None;
            DuoLaunchBridge.Clear();
            OpenServices(CampusMode.Explore);
        }
        else if(index==1)
        {
            duoPickerKind=VisitingDuoKind.None;
            DuoLaunchBridge.Clear();
            CampusDoor.Open(CampusMode.Duo);
            if(!CampusServices.Select(0) && !CampusServices.Select(0,true)){OpenServices(CampusMode.Duo);return;}
            changingPage=true;
            CampusDoor.Enter(0);
        }
        else if(index==2)OpenIdentity();
        else if(index==3)FrontAction(CoverKey.Options);
        else OpenColophon();
    }

    void SelectRoute(int index)
    {
        duoPickerKind=VisitingDuoKind.None;
        DuoLaunchBridge.Clear();
        bool dual=coverPage==CoverPage.Duo;
        if(index==(dual?3:2)){UnityEngine.SceneManagement.SceneManager.LoadScene(CampusDoor.Home);return;}
        PaperAction(turnLeaf);
        if(dual)
        {
            if(index==2)panel=true;
            else OpenTandem(index==0);
        }
        else if(index==0)StartTrip();
        else FrontAction(CoverKey.Files);
    }

    void LaunchYnuStarsRoute()
    {
        if(changingPage)return;
        PaperAction(turnLeaf);
        if(DuoLaunchBridge.LaunchCampus(CampusDoor.YnuChenggong,VisitingDuoKind.YnuStars))
        {
            duoPickerKind=VisitingDuoKind.None;
            changingPage=true;
            return;
        }
        duoPickerKind=VisitingDuoKind.YnuStars;
        DuoLaunchBridge.Request(VisitingDuoKind.YnuStars);
        OpenServices(CampusMode.Explore);
    }

    void OpenWeekendVisitRoute()
    {
        if(changingPage)return;
        PaperAction(turnLeaf);
        duoPickerKind=VisitingDuoKind.WeekendVisit;
        DuoLaunchBridge.Request(VisitingDuoKind.WeekendVisit,DuoLaunchBridge.GenerateSeed());
        OpenServices(CampusMode.Explore);
    }

    void BackToCover()
    {
        CloseCatAtelier();
        fileAction=0;
        if(duoPickerKind!=VisitingDuoKind.None)
        {
            duoPickerKind=VisitingDuoKind.None;
            DuoLaunchBridge.Clear();
            coverPage=CoverPage.Duo;
            optionFocus=0;
            PaperAction(turnLeaf);
            return;
        }
        coverPage=CoverPage.Start;
        optionFocus=0;
        PaperAction(turnLeaf);
    }

    static int Rows(Keyboard key)=>(key.sKey.wasPressedThisFrame||key.downArrowKey.wasPressedThisFrame?1:0)-
        (key.wKey.wasPressedThisFrame||key.upArrowKey.wasPressedThisFrame?1:0);

    void TitleInput(Keyboard key,bool enter,bool back)
    {
        if(coverPage==CoverPage.Welcome){WelcomeInput(key);return;}
        if(coverPage==CoverPage.Identity){IdentityInput(key);return;}
        if(coverPage==CoverPage.CatAtelier){CatAtelierInput(key);return;}
        if(coverPage==CoverPage.About){ColophonInput(key,enter,back);return;}
        if(coverPage==CoverPage.Campuses){ServiceInput(key);return;}
        int delta=Rows(key);
        if(key.rightArrowKey.wasPressedThisFrame||key.dKey.wasPressedThisFrame||key.tabKey.wasPressedThisFrame)delta=1;
        if(key.leftArrowKey.wasPressedThisFrame||key.aKey.wasPressedThisFrame)delta=-1;
        if(coverPage is CoverPage.Duo or CoverPage.Plot)
        {
            int routes=coverPage==CoverPage.Duo?4:3;
            if(back){SelectRoute(routes-1);return;}
            optionFocus=(optionFocus+routes+delta)%routes;
            if(enter)SelectRoute(optionFocus);
            return;
        }
        if(coverPage!=CoverPage.Start)
        {
            if(back){BackToCover();return;}
            int count=inSettings?8:fileBackup?3:2;
            optionFocus=(optionFocus+count+Rows(key))%count;
            if(enter)
            {
                if(inSettings)ToggleSetting(optionFocus);
                else if(optionFocus==count-1)BackToCover();
                else HandleFile(optionFocus+1);
            }
            return;
        }
        if(key.uKey.wasPressedThisFrame){OpenIdentity();return;}
        if(key.iKey.wasPressedThisFrame){OpenColophon();return;}
        for(int i=0;i<2;i++)
            if(key[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){SelectMode(i);return;}
        menuFocus=(menuFocus+5+delta)%5;
        if(back)menuFocus=0;
        if(enter)SelectMode(menuFocus);
    }

    void TitleScreen()
    {
        if(changingPage){LoadingPage();return;}
        if(campusBook!=null){FlyleafInk();return;}
        if(coverPage==CoverPage.Start && coverOnly){OpenBookMenu();return;}
        if(coverPage==CoverPage.Identity){IdentityPage();return;}
        if(coverPage==CoverPage.CatAtelier){CatAtelierScreen();return;}
        if(coverPage==CoverPage.Welcome){WelcomePage();return;}
        if(coverPage==CoverPage.About){Colophon();return;}
        if(coverPage==CoverPage.Campuses){CampusMenu();return;}
        if(coverPage==CoverPage.Files){FileGui();return;}
        if(inSettings){Preferences();return;}
        var t=MenuText.Text;
        var card=PlayerProfile.Current;
        bool modes=coverPage==CoverPage.Start;
        bool dual=coverPage==CoverPage.Duo;
        if(dual){PairRoutes();return;}
        string heading=modes?t.modeHeading:t.Mode(dual?CampusMode.Duo:CampusMode.Story);
        Dim(.45f);
        Picture("Flyleaf",83,45,1114,627);
        Picture("TapeStrip",513,48,241,42);
        BookType(heading,new Rect(190,112,497,62),36,Blue,TextAnchor.MiddleLeft);
        Face(card.Label,new Rect(693,120,390,51),20,Petrol,TextAnchor.MiddleRight);
        Fill(190,184,897,2,BrassInk);
        Face(modes?Copy.title:CampusServices.Active?.Name,new Rect(190,192,897,40),19,Buckram);
        int count=2;
        for(int i=0;i<count;i++)
        {
            string label=modes?t.modes[i]:dual?t.dual[i]:t.plot[i];
            string note=modes?t.modeLines[i]:dual?t.dualNotes[i]:t.storyNotes[i];
            string mark=modes?(i==0?"Map":i==1?"Duo":"Pen"):dual?(i==0?"Water":"Duo"):(i==0?"Reread":"Archive");
            float step=916f/count;
            var row=new Rect(190+i*step,244,step-18,207);
            bool hover=row.Contains(Event.current.mousePosition);
            bool focus=(modes?menuFocus:optionFocus)==i;
            Plate(row,Print("CardStock"),focus||hover?Cream:Ghost);
            Fill(row.x,row.yMax-4,row.width,4,focus||hover?Red:BrassInk);
            Picture("Marks/"+mark,row.center.x-29,row.y+18,58,58);
            BookType(label,new Rect(row.x,row.y+78,row.width,44),27,focus||hover?Berry:Blue);
            if(modes&&i==1)Face(t.lan,new Rect(row.x,row.y+122,row.width,29),17,Berry,TextAnchor.MiddleCenter);
            Face(note,new Rect(row.x+8,row.y+149,row.width-16,39),16,Petrol,TextAnchor.MiddleCenter,true);
            if(Hit(row)){if(modes)SelectMode(i);else SelectRoute(i);return;}
        }
        string line=modes?(earlierProgress?t.old:Copy.dedication):dataRepaired?t.repair:Copy.dedication;
        Face(line,new Rect(190,470,897,40),18,Buckram,TextAnchor.MiddleCenter);
        if(modes)
        {
            for(int i=0;i<3;i++)
                if(Flag(new Rect(213+296*i,526,259,48),i==0?t.profile:i==1?t.settings:t.about,menuFocus==2+i,18))
                {SelectMode(2+i);return;}
        }
        else if(Flag(new Rect(475,526,330,48),t.backSchool,optionFocus==2,18))SelectRoute(2);
    }

    void Desk(string heading,string mark)
    {
        Dim();
        Picture("Flyleaf",355,71,568,560);
        Picture("Marks/"+mark,393,105,46,46);
        Face(heading,new Rect(457,101,435,56),26);
        var prior=AtAngle(new Vector2(776,84),4.4f);
        Picture("TapeStrip",720,71,119,25);
        GUI.matrix=prior;
    }

    void HandleFile(int action)
    {
        if(replay)return;
        if(action==1&&!HasProgress){BackToCover();StartTrip();return;}
        if(fileAction!=action||fileDeadline<Time.unscaledTime)
        {
            fileAction=action;
            fileDeadline=Time.unscaledTime+5;
            return;
        }
        if(action==1)
        {
            KeepAndRestart(false);
            return;
        }
        if(!TryReadTravel(ArchiveKey,out var candidate))return;
        var current=Relocate(LoadTravel(false));
        LocalRecords.SetString(ArchiveKey,JsonUtility.ToJson(current));
        LocalRecords.SetString(Slot,JsonUtility.ToJson(Relocate(candidate)));
        LocalRecords.Save();
        CampusDoor.RestartStory();
    }

    void FileGui()
    {
        Desk(StoryText.Get("FrontCover.001"),"Archive");
        if(fileDeadline<Time.unscaledTime)fileAction=0;
        string now=HasProgress?string.Format(StoryText.Get("FrontCover.002"), S, Names[Min(11,S)]):StoryText.Get("FrontCover.003");
        string past=fileBackup?string.Format(StoryText.Get("FrontCover.002"), savedLetter.stage, Names[Clamp(savedLetter.stage,0,11)]):StoryText.Get("FrontCover.004");
        Face(StoryText.Get("FrontCover.005")+now,new Rect(412,189,465,45),19);
        Face(StoryText.Get("FrontCover.006")+past,new Rect(412,233,465,45),19,Petrol);
        Face(fileAction==1?StoryText.Get("FrontCover.007"):
            fileAction==2?StoryText.Get("FrontCover.008"):
            StoryText.Get("FrontCover.009"),
            new Rect(415,295,454,68),17,fileAction==0?Buckram:Berry,TextAnchor.UpperLeft,true);
        if(Flag(new Rect(469,382,337,47),fileAction==1?StoryText.Get("FrontCover.010"):StoryText.Get("FrontCover.011"),optionFocus==0,19))HandleFile(1);
        if(fileBackup&&Flag(new Rect(469,444,337,47),fileAction==2?StoryText.Get("FrontCover.012"):StoryText.Get("FrontCover.013"),optionFocus==1,19))HandleFile(2);
        if(Flag(new Rect(469,507,337,47),StoryText.Get("FrontCover.014"),optionFocus==(fileBackup?2:1),19))BackToCover();
    }
}
