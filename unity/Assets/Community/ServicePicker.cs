using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static CampusDoor;

internal sealed class ServicePicker
{
    enum Page { Catalog, Begin, Setup }
    readonly CampusMode mode;
    readonly List<int> schools=new(), campuses=new(), regionSlots=new();
    readonly MenuText t=MenuText.Text;
    readonly Edition edition=Edition.Text;
    readonly System.Random random=new();
    readonly Texture2D stock=Resources.Load<Texture2D>("Stationery/CardStock");
    readonly Texture2D sheet=Resources.Load<Texture2D>("Stationery/Flyleaf");
    readonly Texture2D[] signs=Array.ConvertAll(new[]{"Paw","StampAutumn","Marks/Compass"},
        key=>Resources.Load<Texture2D>("Stationery/"+key));
    Texture2D campusMark;
    bool installed;
    static readonly Rect Back=new(177,564,161,49), Confirm=new(835,564,267,49), Default=new(388,564,393,49);
    static Rect Region(int i)=>new(178+177*i,172,169,46);
    static Rect School(int i)=>new(178,271+62*i,224,51);
    static Rect Campus(int i)=>new(423,271+62*i,178,51);
    const int PageSize=4;
    static Rect MoreSchools => new(315,228,87,37);
    static Rect MoreCampuses => new(518,228,83,37);
    int SchoolStart => schools.FindIndex(i=>CampusServices.At(i).schoolId==Selected.schoolId)/PageSize*PageSize;
    int CampusStart => campuses.IndexOf(index)/PageSize*PageSize;
    static Rect Begin(int i)=>new(178+313*i,263,298,176);
    static readonly Rect LetterRoute=new(804,561,298,50),RemovePack=new(649,444,217,40);
    bool preparing,confirmRemoval;
    CampusDelivery.FileEntry Package=>CampusPackages.Package(Selected.scene);
    bool CanRemove=>installed && CampusServices.Active?.scene!=Selected.scene;
    bool CanRead=>Lake && Selected.Allows(CampusMode.Story);
    static Rect Choice(int row,int i,int count)=>new(392+687f/count*i,229+100*row,687f/count-10,54);
    Page page;
    int index, region, current, row;
    bool blocked;
    bool MultiRegion
    {
        get
        {
            for(int i=0;i<CampusServices.Count;i++)
                if(CampusServices.At(i).region!=region)return true;
            return false;
        }
    }
    CampusServices.Service Selected=>CampusServices.At(index);
    bool Lake=>Selected.scene=="Xiasha";
    internal ExploreDay Day;
    internal int Lens;
    internal bool Sound=true;

    internal ServicePicker(CampusMode mode)
    {
        this.mode=mode;
        int first=CampusServices.InitialSelection;
        if(CampusServices.Active!=null && mode==CampusMode.Explore)
            for(int i=0;i<CampusServices.Count;i++)
                if(CampusServices.At(i).Scope==CampusServices.Scope) first=i;
        Focus(first,false);
    }

    void Focus(int target,bool clear=true)
    {
        index=target;
        region=Selected.region;
        installed=CampusPackages.Installed(Package);
        string art=Lake?"InkLake":string.IsNullOrEmpty(Selected.art)?"FlightGate":Selected.scene;
        campusMark=Resources.Load<Texture2D>("Stationery/Places/"+art);
        if(clear) {CampusServices.ClearNotice();CampusPackages.Cancel();}
        confirmRemoval=false;
        blocked=false;
        regionSlots.Clear();schools.Clear();campuses.Clear();
        var seen=new HashSet<string>();
        for(int i=0;i<CampusServices.Count;i++)
        {
            var service=CampusServices.At(i);
            if(service.region!=region)continue;
            if(seen.Add(service.schoolId))schools.Add(i);
            if(service.schoolId==Selected.schoolId)campuses.Add(i);
        }
        // Group sequential navigation by university so Up/Down follows the visible campus list.
        foreach(int schoolSlot in schools)
        {
            string schoolId=CampusServices.At(schoolSlot).schoolId;
            for(int i=0;i<CampusServices.Count;i++)
            {
                var service=CampusServices.At(i);
                if(service.region==region && service.schoolId==schoolId)regionSlots.Add(i);
            }
        }
    }

    void SetRegion(int id)
    {
        if(region==id)return;
        for(int i=0;i<CampusServices.Count;i++)
            if(CampusServices.At(i).region==id){Focus(i);return;}
    }

    int OpenSelected(bool builtIn=false)
    {
        if(!Selected.Allows(mode)){blocked=true;return Wait;}
        if(!CampusPackages.Ready(Selected.scene))
        {
            if(Package==null){blocked=true;return Wait;}
            preparing=true;
            confirmRemoval=false;
            _=CampusPackages.Prepare(Package);
            return Wait;
        }
        if(!CampusServices.Select(index,builtIn))return Wait;
        if(mode!=CampusMode.Explore)return index;
        page=Page.Begin;
        current=0;
        Day=default;
        Lens=0;
        Sound=true;
        LocalRecords.RestoreOptions(Selected,ref Day,ref Lens,ref Sound);
        return Wait;
    }

    string[] Values(int i) => i==0?t.day:Lake?(i==1?t.seasons:t.skies):(i==1?t.lenses:t.sound);
    int Value(int i)=>i==0?(int)Day.theme:Lake?(i==1?Day.season:(int)Day.weather):(i==1?Lens:Sound?1:0);
    void Set(int i,int value)
    {
        Day.shuffled=false;
        if(i==0)Day.theme=(SkyTheme)value;
        else if(Lake){if(i==1)Day.season=value;else Day.weather=(ExploreDay.Sky)value;}
        else if(i==1)Lens=value;
        else Sound=value!=0;
    }

    internal int Input(ExploreJournal ui,Keyboard k)
    {
        bool accept=k!=null && (k.enterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
        bool back=ui.Hit(Back)||k!=null&&(k.escapeKey.wasPressedThisFrame||k.gKey.wasPressedThisFrame);
        if(preparing)
        {
            if(back){CampusPackages.Cancel();preparing=false;installed=CampusPackages.Installed(Package);return Wait;}
            if(CampusPackages.Busy)return Wait;
            preparing=false;
            installed=CampusPackages.Installed(Package);
            return CampusPackages.Ready(Selected.scene)?OpenSelected():Wait;
        }
        if(CampusPackages.Busy)return Wait;
        if(back)
        {
            if(page==Page.Catalog){CampusPackages.Cancel();return Cancel;}
            page=page==Page.Begin?Page.Catalog:Page.Begin;
            return Wait;
        }
        int dx=k==null?0:(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?-1:
            k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0);
        int dy=k==null?0:(k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame?-1:
            k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame?1:0);
        if(page==Page.Catalog)
        {
            if(CanRemove && (ui.Hit(RemovePack)||k!=null&&k.deleteKey.wasPressedThisFrame))
            {
                if(confirmRemoval){CampusPackages.Remove(Package);installed=CampusPackages.Installed(Package);}
                confirmRemoval=!confirmRemoval;
                return Wait;
            }
            if(MultiRegion)
                for(int i=0;i<2;i++)if(ui.Hit(Region(i)))SetRegion(i);
            if(dx!=0)
            {
                if(schools.Count>1)
                {
                    int s=schools.FindIndex(i=>CampusServices.At(i).schoolId==Selected.schoolId);
                    Focus(schools[(s+dx+schools.Count)%schools.Count]);
                    return Wait;
                }
                if(MultiRegion)SetRegion(1-region);
                else dy=dx;
            }
            if(dy!=0)Focus(regionSlots[(regionSlots.IndexOf(index)+dy+regionSlots.Count)%regionSlots.Count]);
            int a=SchoolStart,b=CampusStart;
            if(schools.Count>PageSize && ui.Hit(MoreSchools))
            {Focus(schools[a+PageSize<schools.Count?a+PageSize:0]);return Wait;}
            if(campuses.Count>PageSize && ui.Hit(MoreCampuses))
            {Focus(campuses[b+PageSize<campuses.Count?b+PageSize:0]);return Wait;}
            for(int i=a;i<Math.Min(a+PageSize,schools.Count);i++)
                if(ui.Hit(School(i-a))){Focus(schools[i]);return Wait;}
            for(int i=b;i<Math.Min(b+PageSize,campuses.Count);i++)
                if(ui.Hit(Campus(i-b))){Focus(campuses[i]);return Wait;}
            if((blocked || catalogError!=null || CampusServices.Notice!=null || CampusPackages.Error!=null || !Selected.Allows(mode)) && ui.Hit(Default))
            { Focus(0);return OpenSelected(true); }
            if(k!=null)for(int i=0;i<Math.Min(10,CampusServices.Count);i++)
                if(k[i<9?(Key)((int)Key.Digit1+i):Key.Digit0].wasPressedThisFrame){Focus(i);return OpenSelected();}
            return accept||ui.Hit(Confirm)?OpenSelected():Wait;
        }
        if(page==Page.Begin)
        {
            if(CanRead && (ui.Hit(LetterRoute) || k!=null&&k.lKey.wasPressedThisFrame))
            {CampusDoor.ReadLetter();return index;}
            current=(current+dx+dy+3)%3;
            for(int i=0;i<3;i++)
                if(ui.Hit(Begin(i)) || k!=null&&k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)
                {current=i;accept=true;}
            if(!accept)return Wait;
            if(current==0)return index;
            if(current==1){row=0;page=Page.Setup;return Wait;}
            Day.Surprise(random);
            Lens=random.Next(3);
            return index;
        }
        row=(row+dy+3)%3;
        if(dx!=0)Set(row,(Value(row)+Values(row).Length+dx)%Values(row).Length);
        for(int r=0;r<3;r++)
        for(int i=0;i<Values(r).Length;i++)
            if(ui.Hit(Choice(r,i,Values(r).Length))){row=r;Set(r,i);}
        return accept||ui.Hit(Confirm)?index:Wait;
    }

    static void Label(ExploreJournal ui,string text,float x,float y,float w,int size,Color color) =>
        ui.Text(text,new Rect(x,y,w,40),size,color,TextAnchor.MiddleLeft);

    internal void Draw(ExploreJournal ui,string error)
    {
        ui.Dim();
        ui.Box(new Rect(73,45,1134,639),Color.white,sheet);
        Label(ui,page==Page.Catalog?edition.service:Selected.Name,178,98,596,30,Navy);
        ui.Text(t.Mode(mode),new Rect(692,95,410,42),21,Teal,TextAnchor.MiddleRight);
        ui.Box(new Rect(178,153,924,2),Fawn);
        ui.Button(page==Page.Catalog && CampusServices.Active==null?t.backMode:t.back,Back);
        if(page==Page.Catalog){Catalog(ui,error);return;}
        Label(ui,t.regions[region]+"    /    "+(page==Page.Begin?t.changes:t.begin[0]),178,163,750,18,Teal);
        if(page==Page.Begin)
        {
            for(int i=0;i<3;i++)
            {
                var area=Begin(i);
                bool hot=i==current || ui.Over(area);
                ui.Box(new Rect(area.x+3,area.y+5,area.width,area.height),Alpha(Shadow,.24f),stock);
                ui.Box(area,hot?Navy:Wheat,stock);
                ui.Box(new Rect(area.center.x-25,area.y+14,50,50),Color.white,signs[i]);
                ui.Text(t.begin[i],new Rect(area.x,area.y+62,area.width,53),28,hot?PaperWhite:Ink);
                ui.Text(t.beginNotes[i],new Rect(area.x,area.y+114,area.width,37),17,hot?Wheat:Navy);
            }
            if(CanRead)
            {
                ui.Box(LetterRoute,Teal,stock);
                ui.Text(t.readLetter,LetterRoute,19,PaperWhite);
            }
            Label(ui,Selected.description??Selected.campus,181,466,898,19,Teal);
            return;
        }
        for(int r=0;r<3;r++)
        {
            string title=r==0?t.time:Lake?(r==1?t.season:t.weather):(r==1?t.lens:t.audio);
            ui.Box(new Rect(178,214+100*r,924,84),Alpha(Wheat,.29f));
            if(r==row)ui.Box(new Rect(178,214+100*r,6,84),Seal);
            Label(ui,title,205,236+100*r,170,23,Navy);
            var values=Values(r);
            for(int i=0;i<values.Length;i++)
            {
                var area=Choice(r,i,values.Length);
                ui.Button(values[i],area,Value(r)==i,20);
                if(r==0)ExploreSky.Swatch(ui,area,i);
            }
        }
        ui.Button(t.start,Confirm,true,21);
    }

    void Status(ExploreJournal ui,bool open)
    {
        var package=Package;
        bool ready=CampusPackages.Ready(Selected.scene);
        string status=catalogError ?? CampusServices.Notice ?? CampusPackages.Error ??
            (!ready&&package==null?t.unavailablePack:!open?t.unsupported:null);
        if(CampusPackages.Busy)
        {
            float progress=CampusPackages.Progress;
            ui.Box(new Rect(179,516,917,7),Fawn);
            ui.Box(new Rect(179,516,917*progress,7),Teal);
            ui.Text(t.installing+"   "+Mathf.FloorToInt(progress*100)+"%",Confirm,21,Navy);
            return;
        }
        ui.Text(status ?? t.guide,new Rect(175,500,928,45),18,status==null?Rust:Seal);
        if(status!=null)ui.Button(t.fallback,Default,false,20);
        string label=ready||installed?t.confirm:CampusPackages.Local?t.install:t.download;
        if(open)ui.Button(label,Confirm,false,21);
        else ui.Text(t.unavailable,Confirm,20,Rust);
    }

    string catalogError;
    void Catalog(ExploreJournal ui,string error)
    {
        catalogError=error;
        var s=Selected;
        bool open=s.Allows(mode);
        for(int i=0;i<2;i++)
        {
            for(int j=0;j<CampusServices.Count;j++)if(CampusServices.At(j).region==i)
            {
                var tab=Region(i);
                ui.Text(t.regions[i],tab,19,region==i?Seal:Teal);
                if(region==i)ui.Box(new Rect(tab.x+23,tab.yMax-3,tab.width-46,3),Seal);
                break;
            }
        }
        var user=PlayerProfile.Current;
        ui.Text(user.id+"   /   "+edition.models[(int)user.model],new Rect(572,173,528,42),18,Teal,TextAnchor.MiddleRight);
        Label(ui,t.school,178,228,132,17,Rust);
        Label(ui,t.campus,423,228,90,17,Rust);
        int a=SchoolStart,b=CampusStart;
        if(schools.Count>PageSize)ui.Button(t.more,MoreSchools,false,15);
        if(campuses.Count>PageSize)ui.Button(t.more,MoreCampuses,false,15);
        for(int i=a;i<Math.Min(schools.Count,a+PageSize);i++)
        {
            var item=CampusServices.At(schools[i]);
            var box=School(i-a);
            bool selected=item.schoolId==s.schoolId;
            ui.Box(box,ui.Over(box)?Wheat:Alpha(Fawn,.34f),stock);
            if(selected)ui.Box(new Rect(box.x,box.y+5,5,box.height-10),Seal);
            ui.Text(item.school,box,item.school.Length>10?14:18,selected?Seal:Navy);
        }
        for(int i=b;i<Math.Min(campuses.Count,b+PageSize);i++)
        {
            var item=CampusServices.At(campuses[i]);
            var box=Campus(i-b);
            bool selected=campuses[i]==index;
            ui.Box(box,selected?Navy:ui.Over(box)?Wheat:Alpha(Fawn,.47f),stock);
            ui.Text(item.campus,box,item.campus.Length>8?15:18,selected?PaperWhite:Ink);
        }
        ui.Box(new Rect(625,238,2,254),Rule);
        if(campusMark)ui.Box(new Rect(942,206,161,161),Color.white,campusMark);
        string highlights=s.highlights??s.school;
        string summary=s.description??s.maintenance;
        Label(ui,s.campus,649,240,285,28,Navy);
        Label(ui,highlights,649,294,298,highlights.Length>26?14:16,Teal);
        Label(ui,summary,649,346,469,summary.Length>28?14:16,Ink);
        var package=Package;
        string state=package==null?t.availableHere:(installed?t.installed:
            CampusPackages.Local?t.offline:t.unpacked)+"   /   "+(package.length/1048576f).ToString("0.0")+" MiB";
        Label(ui,state,649,393,458,17,Rust);
        if(CanRemove&&!CampusPackages.Busy)ui.Button(confirmRemoval?t.removeAgain:t.remove,RemovePack,false,16);
        Status(ui,open);
    }
}
