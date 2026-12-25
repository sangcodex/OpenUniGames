using UnityEngine;

// A self-contained extension of the visiting controller. It observes the final
// walking pose so that a map route, touch gesture and keyboard walk work alike.
public sealed partial class CampusVisit
{
    CampusEggs eggs;
    Vector3 eggPrevious;

    void Start()
    {
        if (!ready) return;
        eggs=CampusEggs.Bind(sheet.name,gardens.transform,halls,eggsModel);
        if (eggs==null) return;
        eggPrevious=Here;
        eggs.Step(Here,Vector3.zero,jump,voyage.Riding,Data.night,0);
    }

    void LateUpdate()
    {
        if (eggs==null || !ready || page!=Page.Walking) return;
        var foot=Here;
        eggs.Step(foot,foot-eggPrevious,jump,voyage.Riding,Data.night,
            Mathf.Min(Time.deltaTime,settings.maxStep));
        eggPrevious=foot;
    }
}
