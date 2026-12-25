using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static ExploreJournal;

/// <summary>The tear-off slip is a draft. Esc drops it without touching either archive.</summary>
internal struct ExploreDay
{
    internal enum Sky { Clear, Cloudy, Rain, Snow, Mist }
    internal int season;
    internal SkyTheme theme;
    internal bool night => theme.IsNight();
    internal bool shuffled;
    internal Sky weather;

    internal static ExploreDay From(ExploreArchive.Entry entry)
    {
        if(entry==null)return default;
        if(entry.version<2)
            return new ExploreDay { season=ExploreSeasons.District(ExploreRelocation.Project(entry.position,entry.edition)) };
        return new ExploreDay {season=entry.season,theme=ExploreSky.Restore(entry.theme,entry.night),weather=(Sky)entry.weather,shuffled=entry.shuffled};
    }

    internal void Surprise(System.Random dice)
    {
        var previous=this;
        do
        {
            season=dice.Next(4);
            theme=(SkyTheme)dice.Next(ExploreSky.Count);
            int n=dice.Next(100);
            weather=n<32?Sky.Clear:n<53?Sky.Cloudy:n<68?Sky.Mist:
                n<(season==3?75:96)?Sky.Rain:Sky.Snow;
        }while(theme==previous.theme&&season==previous.season&&weather==previous.weather);
        shuffled=true;
    }
}

internal sealed partial class ExploreMode
{
    static readonly System.Lazy<string[][]> cachedChoices = new(() => new string[][] {
        MenuText.Text.day, new[]{StoryText.Get("ExploreWeatherSlip.003"),StoryText.Get("ExploreWeatherSlip.004"),StoryText.Get("ExploreWeatherSlip.005"),StoryText.Get("ExploreWeatherSlip.006")}, new[]{StoryText.Get("ExploreWeatherSlip.007"),StoryText.Get("ExploreWeatherSlip.008"),StoryText.Get("ExploreWeatherSlip.009"),StoryText.Get("ExploreWeatherSlip.010"),StoryText.Get("ExploreWeatherSlip.011")}
    });
    static string[][] Choices => cachedChoices.Value;
    static readonly System.Lazy<string[]> cachedHeaders = new(() => new string[] {MenuText.Text.time,StoryText.Get("ExploreWeatherSlip.013"),StoryText.Get("ExploreWeatherSlip.014")});
    static string[] Headers => cachedHeaders.Value;
    static readonly System.Lazy<string[]> cachedPoem = new(() => new string[] {StoryText.Get("ExploreWeatherSlip.015"),StoryText.Get("ExploreWeatherSlip.016"),StoryText.Get("ExploreWeatherSlip.017"),StoryText.Get("ExploreWeatherSlip.018")});
    static string[] Poem => cachedPoem.Value;
    static readonly System.Lazy<string[]> cachedConditions = new(() => new string[] {StoryText.Get("ExploreWeatherSlip.007"),StoryText.Get("ExploreWeatherSlip.008"),StoryText.Get("ExploreWeatherSlip.009"),StoryText.Get("ExploreWeatherSlip.010"),StoryText.Get("ExploreWeatherSlip.011")});
    static string[] Conditions => cachedConditions.Value;
    static readonly string[] Stamps={"StampSpring","StampSummer","StampAutumn","StampWinter"};
    static readonly Rect Dice=new(546,501,151,54), Begin=new(723,501,302,54), Back=new(205,597,151,34);
    readonly System.Random dice=new();
    readonly System.Collections.Generic.Dictionary<string,Texture2D> stationery=new();
    int focus, openingFrame;
    bool continuing;
    ExploreDay draft, day;
    string weatherTag;
    bool Editing=>page==Page.Adjust;
    Texture2D Stock(string key)
    {
        if(!stationery.TryGetValue(key,out var ink))
            stationery.Add(key,ink=Resources.Load<Texture2D>("Stationery/"+key));
        return ink;
    }

    internal bool Offer(bool resume)
    {
        if(page!=Page.Title || !book.ExploreReady || resume && !HasEntry)return false;
        continuing=resume;
        draft=ExploreDay.From(resume?archive.Last:null);
        book.enabled=false;
        Unfold(Page.Prepare);
        return true;
    }

    void Unfold(Page mode)
    {
        focus=0;
        page=mode;
        openingFrame=Time.frameCount;
        ui.Read(TouchDeck.Pointer);
    }

    void CloseDraft()
    {
        if(Editing){page=Page.Pause;stage.PageSound();return;}
        page=Page.Title;
        book.CloseWanderSlip();
    }

    int Mark(int row)=>row==0?(int)draft.theme:row==1?draft.season:(int)draft.weather;

    void Choose(int row,int id)
    {
        if(row==0) draft.theme=(SkyTheme)id;
        if(row==1) draft.season=id;
        if(row==2) draft.weather=(ExploreDay.Sky)id;
        draft.shuffled=false;
    }

    static Rect Option(int row,int id)
    {
        float step=397f/Choices[row].Length;
        return new Rect(636+id*step,230+row*85,step-9,50);
    }

    void WeatherInput(Keyboard k)
    {
        if(Time.frameCount==openingFrame)return;
        if(ui.Hit(Back)||k!=null&&k.escapeKey.wasPressedThisFrame){CloseDraft();return;}
        bool draw=ui.Hit(Dice);
        bool accept=ui.Hit(Begin);
        if(k!=null)
        {
            bool up=k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame;
            bool down=k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame;
            if(up||down)focus=(focus+(up?4:1))%5;
            int dx=(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0)-
                   (k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?1:0);
            if(dx!=0 && focus<3)
            {
                int n=Choices[focus].Length;
                Choose(focus,(Mark(focus)+n+dx)%n);
            }
            else if(dx!=0)focus=7-focus;
            bool go=k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame||k.eKey.wasPressedThisFrame;
            if(k.spaceKey.wasPressedThisFrame && focus<3)Choose(focus,(Mark(focus)+1)%Choices[focus].Length);
            draw|=k.rKey.wasPressedThisFrame || focus==3&&(go||k.spaceKey.wasPressedThisFrame);
            accept|=focus!=3&&go || focus==4&&k.spaceKey.wasPressedThisFrame;
        }
        for(int row=0;row<3;row++)
        for(int i=0;i<Choices[row].Length;i++)
            if(ui.Hit(Option(row,i))){focus=row;Choose(row,i);}
        if(draw){draft.Surprise(dice);focus=4;return;}
        if(!accept)return;
        day=draft;
        if(!Editing){Enter(continuing?archive.Last:null);return;}
        ApplyDay();
        Turn(Page.Walking);
        Frame(Vector3.zero,false,Min(.033f,Time.unscaledDeltaTime));
        dirty=true;
        Save();
    }

    void ApplyDay()
    {
        night=day.night;
        weatherTag=day.theme.Label()+"  ·  "+Conditions[(int)day.weather];
        climate.Apply(day);
        sound.Weather(day);
    }

    void Emblem(int id,Vector2 p,Color ink,Color ground)
    {
        if(id is 0 or 3)
        {
            if(id==0)ui.Dot(p,5.9f,ink);
            for(int j=0;j<(id==0?8:6);j++)
            {
                float angle=PI*j/(id==0?4:3);
                var v=new Vector2(Cos(angle),Sin(angle));
                ui.Stroke(p+v*(id==0?8:0),p+v*12,1.75f,ink);
                if(id!=3)continue;
                var side=new Vector2(v.y,-v.x);
                for(int sign=-1;sign<=1;sign+=2)
                    ui.Stroke(p+v*6,p+v*8+side*sign*3.7f,1.4f,ink);
            }
        }
        else if(id==4)
        {
            for(int j=-1;j<=1;j++)
                ui.Stroke(p+new Vector2(j*3-10,j*6),p+new Vector2(j*3+10,j*6),2.4f,ink);
        }
        else
        {
            p.y-=id==2?3:0;
            ui.Dot(p+new Vector2(-7,1),5,ink);
            ui.Dot(p+new Vector2(0,-2),7,ink);
            ui.Dot(p+new Vector2(7,2),5,ink);
            ui.Box(new Rect(p.x-7,p.y+2,14,4),ink);
            if(id==2)for(int i=-1;i<=1;i++)
                ui.Stroke(p+new Vector2(i*6,8),p+new Vector2(i*6-2,12),1.5f,ink);
        }
    }

    void DrawSlip()
    {
        ui.Dim();
        ui.Box(new Rect(155,64,970,592),Color.white,Stock("Flyleaf"));
        ui.Text(StoryText.Get("ExploreWeatherSlip.019"),new Rect(224,106,235,52),32,Navy,TextAnchor.MiddleLeft);
        ui.Text(Editing?StoryText.Get("ExploreWeatherSlip.020"):continuing?StoryText.Get("ExploreWeatherSlip.021"):StoryText.Get("ExploreWeatherSlip.022"),
            new Rect(639,110,386,44),18,Teal,TextAnchor.MiddleRight);
        ui.Box(new Rect(501,208,2,337),Rule);
        ui.Box(new Rect(504,208,1,337),Alpha(Rust,.22f));
        var matrix=GUI.matrix;
        var pivot=new Vector3(347,323,0);
        GUI.matrix=matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,-5))*Matrix4x4.Translate(-pivot);
        ui.Box(new Rect(237,215,220,220),Color.white,Stock(Stamps[draft.season]));
        ui.Box(new Rect(298,201,103,22),Color.white,Stock("TapeStrip"));
        GUI.matrix=matrix;
        string subtitle=draft.weather==ExploreDay.Sky.Snow&&draft.season!=3?
            (draft.shuffled?StoryText.Get("ExploreWeatherSlip.023"):StoryText.Get("ExploreWeatherSlip.024")):Poem[draft.season];
        ui.Text((draft.shuffled?StoryText.Get("ExploreWeatherSlip.025"):"")+words.seasons[draft.season]+"  /  "+Choices[0][Mark(0)]+"  /  "+Conditions[Mark(2)],
            new Rect(202,458,290,45),21,Seal);
        ui.Text(subtitle,new Rect(190,502,314,36),16,Navy);
        for(int row=0;row<3;row++)
        {
            Rect rr=Option(row,0);
            bool active=focus==row;
            if(active)ui.Box(new Rect(535,rr.y+10,4,30),Seal);
            ui.Text(Headers[row],new Rect(550,rr.y,67,rr.height),20,active?Seal:Navy);
            for(int i=0;i<Choices[row].Length;i++)
            {
                var r=Option(row,i);
                bool chosen=i==Mark(row);
                Color fill=chosen?Seal:ui.Over(r)?Wheat:Paper.Dye("f5ebd5");
                Color ink=chosen?PaperWhite:Navy;
                ui.Box(new Rect(r.x+1,r.y+3,r.width,r.height),Alpha(Rust,.25f));
                ui.Box(r,fill);
                if(row==2)
                {
                    Emblem(i,new Vector2(r.x+20,r.center.y),ink,fill);
                    r.xMin+=25;
                }
                if(row==1)
                {
                    ui.Dot(new Vector2(r.x+23,r.center.y),6.5f,Paper.Dye(Paper.Season[i]));
                    r.xMin+=17;
                }
                if(row==0)ExploreSky.Swatch(ui,r,i);
                ui.Text(Choices[row][i],r,row==0?18:20,ink);
            }
        }
        ui.Button(StoryText.Get("ExploreWeatherSlip.026"),Dice,focus==3,19);
        ui.Button(Editing?StoryText.Get("ExploreWeatherSlip.027"):continuing?StoryText.Get("ExploreWeatherSlip.028"):StoryText.Get("ExploreWeatherSlip.029"),Begin,focus==4,20);
        ui.Text(StoryText.Get("ExploreWeatherSlip.030"),Back,16,ui.Over(Back)?Seal:Rust);
        ui.Text(StoryText.Get("ExploreWeatherSlip.031"),new Rect(463,591,528,38),16,Rust,TextAnchor.MiddleRight);
    }
}
