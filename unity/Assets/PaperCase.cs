using System;
using UnityEngine;

/// <summary>Shared references for original bound pieces that travel between scenes.
/// The prefab assets stay editable alongside the rest of the campus.</summary>
[CreateAssetMenu(menuName="Foldbook/Paper case")]
public sealed class PaperCase : ScriptableObject
{
    public PaperModel cats;
    public PaperModel evening;
    public PaperModel student;
    public PaperModel tools;
    public PaperModel city;
    public PaperModel catAtelier;

    static PaperCase library;
    public static PaperCase Read
    {
        get
        {
            if(!library)library=Resources.Load<PaperCase>("PaperCase");
            if(!library)throw new InvalidOperationException("The portable paper case is missing.");
            return library;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Release()=>library=null;
}
