using System;
using UnityEngine;

[Serializable]
internal sealed class FlyleafText
{
    [Serializable] internal sealed class Section { public string name, icon, text; }
    [Serializable] internal sealed class Timing
    {
        public float rest,open,wings,hall,lake,name,press,cards,interval,finish,hold,turn,shortFold,shortHold;
        internal float Duration(bool shortForm) => shortForm ? shortFold+shortHold : finish+hold+turn;
        internal bool Valid => rest>0 && open>0 && wings>rest && hall>wings && lake>hall && name>lake &&
            press>name && cards>press && interval>0 && finish>cards+interval*3 && hold>0 && turn>0 && shortFold>0 && shortHold>0;
    }
    public Timing opening;
    public string place,motion,replay;
    public string title,hello,intro,job,maker,email,why,paper,contact,mail;
    public string copy,copied,manual,help,credits,community,contributors,cast,art,notice,version,previous,next,back,guide;
    public string[] fields;
    public Section[] controls,touchControls,companions;

    internal static FlyleafText Read()
    {
        var source=Resources.Load<TextAsset>("FlyleafZh");
        var data=source?JsonUtility.FromJson<FlyleafText>(source.text):null;
        if(data?.opening?.Valid!=true || data.controls?.Length!=5 || data.touchControls?.Length!=5 || data.companions?.Length!=3 ||
           data.fields?.Length!=3 || string.IsNullOrWhiteSpace(data.email) || !data.email.Contains("@") ||
           string.IsNullOrWhiteSpace(data.place) || string.IsNullOrWhiteSpace(data.community) ||
           string.IsNullOrWhiteSpace(data.contributors))
            throw new InvalidOperationException("Incomplete flyleaf text or invalid opening cues");
        return data;
    }
}
