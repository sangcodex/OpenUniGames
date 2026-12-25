using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ExploreJournal;

[Serializable]
internal sealed class CampusWords
{
    public string heading, cover, tab, footer, returning, here, choice, trip, button, map, overview, underpass, huanshi, dxcUnderpass,
        north, mark, enter, inside, outside, stamp, reread, found, read, controls, help, pause, resume,
        change, home, error, blocked, toward, marking, nav, fly, unknown, visited, notYet, legend,
        keys, cancel, mapSheet, unfold, collect, silence, morning, night, recovered, pauseTab,
        sealTab, sealBook, filled, backMap, sealNumber, seek, seekInside, locate, sealKeys, goIn, goOut;
    [Serializable] internal sealed class Caption { public string name, text; }
    [Serializable] internal sealed class DirectoryCopy
    {
        public string stairwell, topFloor, groundFloor, goFloor, readPosterHint,
            floorsTab, activitiesTab, submitRecord, readPoster, viewProgress,
            activityGoalHint, stairTurnHint, stairUp, stairDown, stairBoth,
            back, currentFloor, visited, unvisited, done, active, findPoster,
            floorsFooter, activitiesFooter, closeNote, continueGo, joinAndGo,
            walkToPoster, findBoardLine, clubActivity, backList, later,
            scutHunt, readTicket, ticketHint, wrongTicket, returnScene,
            currentPos, stairLegend, atriumLegend, arrivalLegend, exploredFloors,
            scutFloorsFooterTouch, scutFloorsFooter;
    }
    public DirectoryCopy directory;
    public Caption[] signs;
    public string[] names, lines, volume;
    static CampusWords cached;
    internal static CampusWords Text => cached ??= Read();

    static CampusWords Read()
    {
        var data = JsonUtility.FromJson<CampusWords>(Resources.Load<TextAsset>("CampusZh").text);
        if (data == null ||
            data.volume?.Length != 2 || data.signs == null)
            throw new FormatException("Check the campus labels");
        return data;
    }
}

// A scene switch is committed after both the content and the launch options are known.
public static class CampusDoor
{
    internal const string Jiaogong="Jiaogong", Tonglu="Tonglu", GdutDxc="GdutDxc", YnuChenggong="YnuChenggong",
        ScutGzic="ScutGzic", ScutDxc="ScutDxc", GdutLongdong="GdutLongdong", GdutJieyang="GdutJieyang",
        GdutDongfeng="GdutDongfeng", YnuDonglu="YnuDonglu", GdufeGz="GdufeGz", GdufeFs="GdufeFs",
        XisuChangan="XisuChangan", XisuYanta="XisuYanta";
    public const string Cover="Cover";
    public static System.Collections.ObjectModel.ReadOnlyCollection<string> Scenes => CampusCatalog.Scenes;
    internal static bool Entering => entering;
    internal static string Home => Application.CanStreamedLevelBeLoaded(Cover) ? Cover : "Xiasha";
    internal const int Cancel=-2, Wait=-1;
    internal static CampusMode Mode {get;private set;}
    internal static ExploreDay Day {get;private set;}
    internal static int Lens {get;private set;}
    internal static bool Sound {get;private set;}
    static readonly Rect TabRect=new(594,22,145,44);
    static bool entering;
    static ServicePicker picker;

    internal static void Open(CampusMode mode)
    {
        CampusPackages.Cancel();
        CampusServices.Refresh();
        Mode=mode;
        picker=new ServicePicker(mode);
    }

    internal static void Enter(int slot)
    {
        entering=slot>=0;
        if(entering)
        {
            Day=picker.Day;
            Lens=picker.Lens;
            Sound=picker.Sound;
        }
        CampusServices.Schedule(slot);
        Time.timeScale=1;
        var scene=slot<0?Home:CampusServices.At(slot).scene;
        if(slot>=0)Debug.Log("CAMPUS entering "+CampusServices.At(slot).Name);
        SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
    }

    internal static void ReadLetter() => Mode=CampusMode.Story;
    internal static void RestartStory()
    {
        Mode=CampusMode.Story;
        entering=true;
        CampusServices.Reopen();
        SceneManager.LoadScene("Xiasha");
    }

    internal static bool Take()
    {
        bool result=entering;
        entering=false;
        return result;
    }

    internal static bool Requested(ExploreJournal ui,Keyboard k,Mouse mouse) =>
        k!=null && k.gKey.wasPressedThisFrame ||
        mouse!=null && mouse.leftButton.wasPressedThisFrame && ui.Over(TabRect);

    internal static void PaintTab(ExploreJournal ui)
    {
        ui.Schools(TabRect);
    }

    internal static int Selection(ExploreJournal ui,Keyboard k) => picker.Input(ui,k);
    internal static void Paint(ExploreJournal ui,string notice) => picker.Draw(ui,notice);
}
