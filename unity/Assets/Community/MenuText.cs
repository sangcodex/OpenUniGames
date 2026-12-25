using System;
using UnityEngine;

[Serializable]
internal sealed class MenuText
{
    public string[] modes,modeLines,regions,begin,beginNotes,day,seasons,skies,lenses,sound,dual,dualNotes,plot,storyNotes;
    public string firstPerson, orbit, stopLook, sensitivity, mouseHelp, cameraKeys;
    public string more,lan,modeHeading,settings,about,profile,school,campus,available,unavailable,unsupported,
        fallback,confirm,back,start,time,season,weather,lens,audio,manual,backMode,backSchool,current,old,repair,changes,loading;
    public string routeKeys,guest,skip,edition,bookName,postmark,keyboard,letter,availableHere,download,install,installing,
        deliveryFailed,deliveryMissing,remove,removeAgain,installed,offline,unpacked,unavailablePack,readLetter,guide;
    static MenuText cached;
    internal static MenuText Text => cached ??= JsonUtility.FromJson<MenuText>(Resources.Load<TextAsset>("MenuZh").text);
    internal string Mode(CampusMode mode) => modes[(int)mode]+(mode==CampusMode.Duo?"  ·  "+lan:"");
}
