using System;
using UnityEngine;

/// <summary>Host-owned actions and positions in the current campus or stage.</summary>
[Serializable]
public sealed class TandemScene
{
    public int chapter, beat, fireSkin, waterSkin, fireGear, waterGear, fireHurt, waterHurt, fireEmote, waterEmote;
    public Vector3 fire, water, fireDir, waterDir, fireGoal, waterGoal, beast;
    public float time, beatTime, progress, danger, exit, fireWalk, waterWalk, fireAir, waterAir;
    public bool firing, pouring, rescuing, leafTaken, shield, firePress, waterPress;
    public bool fireReady, waterReady, paused, clear, waiting, far, finished;
    public int speech, line, eventId, attempt, epoch, unlocked;
    public int fireVote=-1,waterVote=-1,ending;
    public bool handed,nearA,nearB,blockedA,blockedB,movingA,movingB;
    public float yawA,yawB,drift;
    public int gates;
    public float rescue, remaining, turn, primed, retry;
}
