using UnityEngine;
using static UnityEngine.Mathf;

// Independent Blender inserts. All moving parts are over water or on existing furniture.
internal sealed class CampusInlays
{
    readonly Transform surprise, page;
    readonly Vector3 pivot;
    readonly Quaternion rest, folded;
    float reveal, open;

    internal static CampusInlays Bind(string campus, Transform garden)
    {
        var model = Resources.Load<PaperModel>("Inlays/" + campus + "Inlays");
        return model ? new CampusInlays(Object.Instantiate(model, garden, false)) : null;
    }

    CampusInlays(PaperModel paper)
    {
        surprise = paper.Part("ShoreSecret");
        pivot = surprise.position;
        rest = surprise.localRotation;
        page = paper.Part("PopUp");
        folded = page.localRotation;
    }

    internal void Approach(Vector3 here, float dt)
    {
        // Ease into the two small discoveries without interrupting the stamp or boat controls.
        float target = 1 - InverseLerp(3.7f, 7f, Vector3.Distance(pivot, here));
        if (target > 0 || reveal > 0)
        {
            reveal = MoveTowards(reveal, target, dt * 1.45f);
            float t = SmoothStep(0, 1, reveal);
            float bob = Sin(Time.time * 3.1f);
            surprise.position = pivot + Vector3.up * (t * (.29f + .045f * bob));
            surprise.localRotation = rest * Quaternion.Euler(0, 16*t*bob, 0);
        }
        float lift = 1 - InverseLerp(2.5f, 4.5f, Vector3.Distance(page.position, here));
        if (lift > 0 || open > 0)
        {
            open = MoveTowards(open, lift, dt * 1.8f);
            page.localRotation = folded * Quaternion.Euler(88 * (1 - SmoothStep(0, 1, open)), 0, 0);
        }
    }
}
