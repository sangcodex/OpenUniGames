using UnityEngine;
using UnityEngine.SceneManagement;
using static Paper;
using static UnityEngine.Mathf;

// The cover owns only the moving paper spread. No Xiasha prefabs, archive, cameras or music are needed here.
public partial class Letter
{
    bool coverOnly, playingIntro;
    XiashaPopup displayBook;
    float coverTime;
    bool BootCover()
    {
        if (gameObject.scene.name != CampusDoor.Cover) return false;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foldtest") >= 0)
        {
            enabled = false;
            SceneManager.LoadSceneAsync("Xiasha");
            return true;
        }
        coverOnly = true;
        CampusServices.Arrive("Xiasha");
        saveSpace = LocalRecords.Prefix;
        Time.timeScale = 1;
        Application.targetFrameRate = 60;
        font = CampusFont(42);
        PrepareType();
        GetPreferences();
        ambience = LocalRecords.GetInt(saveSpace + AirKey, 1) != 0;
        effects = LocalRecords.GetInt(saveSpace + ActionKey, 1) != 0;
        BindFlyleaf();
        if (PlayerProfile.Valid(PlayerProfile.Current.id) || signedIn)
        {
            displayBook = new XiashaPopup(leaf.opening, lowMotion);
            displayBook.Frame(leaf.opening.finish + leaf.opening.hold);
        }
        else ReplayCover();
        signedIn = true;
        Debug.Log("COVER ready at " + Time.realtimeSinceStartup + "s, pipeline=" +
            (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline ? "custom" : "built-in"));
        return true;
    }
    void CloseCover()
    {
        displayBook?.Dispose();
        displayBook = null;
        campusBook?.Dispose();
        campusBook = null;
    }
    void ReplayCover()
    {
        CloseCover();
        coverPage = CoverPage.Start;
        menuFocus = 0;
        playingIntro = true;
        coverTime = 0;
        displayBook = new XiashaPopup(leaf.opening, lowMotion);
    }
    void UpdateCover()
    {
        if (changingPage) return;
        var keys = TouchDeck.Keys;
        var m = TouchDeck.Pointer;
        if (playingIntro)
        {
            if (!UnityEngine.Rendering.SplashScreen.isFinished) return;
            bool skip = keys != null && keys.anyKey.wasPressedThisFrame || m != null && m.leftButton.wasPressedThisFrame;
            coverTime += Min(Time.unscaledDeltaTime, .1f);
            var cue = leaf.opening;
            playingIntro = !skip && coverTime < (lowMotion ? cue.shortFold : cue.finish);
            displayBook.Frame(playingIntro ? coverTime : cue.finish + cue.hold);
            if (!skip || keys == null || (!keys.digit1Key.wasPressedThisFrame && !keys.digit2Key.wasPressedThisFrame && !keys.uKey.wasPressedThisFrame)) return;
        }
        if (!Application.isFocused) return;
        if (keys != null) TitleInput(keys, keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame ||
            coverPage != CoverPage.Identity && keys.eKey.wasPressedThisFrame, keys.escapeKey.wasPressedThisFrame);
        else if (coverPage == CoverPage.Campuses) ServiceInput(null);
    }
    void OpenBookMenu()
    {
        var t = MenuText.Text;
        if (playingIntro)
        {
            Face(t.skip, new Rect(423, 664, 434, 42), 17, Blue, TextAnchor.MiddleCenter);
            if (coverTime < leaf.opening.open) return;
        }
        var card = PlayerProfile.Current;
        BookType(t.bookName, new Rect(161, 95, 404, 88), 56, Blue, TextAnchor.MiddleLeft);
        Face(t.edition, new Rect(166, 176, 409, 34), 20, Berry);
        Picture("Places/FlightGate", 468, 82, 112, 112);
        if (playingIntro) return;
        Fill(166, 228, 399, 2, BrassInk);
        for (int i = 0; i < 2; i++)
        {
            var row = new Rect(157, 253 + i * 111, 420, 98);
            bool hover = row.Contains(Event.current.mousePosition), focus = menuFocus == i || hover;
            Plate(new Rect(row.x + 3, row.y + 5, row.width, row.height), Print("CardStock"), Brown, .19f);
            Plate(row, Print("CardStock"), focus ? Blue : Ghost);
            if (i == 0) Picture("Places/Library", 163, row.y + 7, 82, 82);
            else
            {
                Picture("Places/Teal", 188, row.y + 9, 57, 57);
                Picture("Places/Orange", 161, row.y + 24, 59, 59);
            }
            Face(t.modes[i], new Rect(249, row.y + 8, 250, 43), 26, focus ? Cream : Blue);
            Face(t.modeLines[i], new Rect(250, row.y + 49, 310, 36), 16, focus ? Ghost : Petrol);
            Face("0" + (i + 1), new Rect(505, row.y + 11, 47, 34), 17, focus ? Gold : Buckram, TextAnchor.MiddleRight);
            if (Hit(row)) { SelectMode(i); return; }
        }
        for (int i = 0; i < 3; i++)
            if (Flag(new Rect(160 + i * 142, 490, 130, 43), i == 0 ? t.profile : i == 1 ? t.settings : t.about, menuFocus == 2 + i, 18, Petrol))
            { SelectMode(i + 2); return; }
        Picture(card.PortraitResource, 155, 544, 54, 54);
        Face((PlayerProfile.Valid(card.id) ? card.id : t.guest) + "   /   " + card.AvatarDisplayName, new Rect(212, 553, 360, 36), 17, Petrol);
        Face(TouchDeck.Enabled ? Copy.invitation : t.keyboard, new Rect(165, 596, 415, 32), 15, Buckram);
        BookType(t.postmark, new Rect(683, 566, 442, 51), 21, Blue);
    }
    void LoadingPage()
    {
        Dim(.37f);
        Picture("Band", 390, 307, 500, 100, Blue);
        Face(MenuText.Text.loading, new Rect(393, 315, 494, 83), 24, Cream, TextAnchor.MiddleCenter);
    }
}
