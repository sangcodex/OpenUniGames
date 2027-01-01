using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;

internal sealed class KiteTether
{
    readonly Transform root, sail;
    readonly LineRenderer line, ribbon;
    readonly Transform[] bows = new Transform[3];
    Vector3 wind, last;
    float time, raised;

    internal KiteTether(Transform owner, KiteSail print)
    {
        root = Group(owner, title: "Walking with a kite");
        var card = Resources.Load<Material>("Stocks/Card");
        sail = print.Mount(root, card, 0);
        line = String(card, .021f, "703D40");
        ribbon = String(card, .034f, Red);
        for (int i = 0; i < bows.Length; ++i)
        {
            var bow = bows[i] = Group(root, title: "Folded bow");
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Box(bow, s * .05f, 0, 0, .102f, .055f, .014f, i == 1 ? Gold : Red);
                wing.localRotation = Quaternion.Euler(0, 0, s * 24);
            }
        }
    }

    LineRenderer String(Material card, float width, string ink)
    {
        var l = Group(root, title: "Kite string").gameObject.AddComponent<LineRenderer>();
        l.sharedMaterial = card;
        // Do not cut the cord with the architecture in front of the hand.
        var props = new MaterialPropertyBlock();
        props.SetFloat("_Mask", 0);
        l.SetPropertyBlock(props);
        l.startColor = l.endColor = Dye(ink);
        l.generateLightingData = true;
        l.widthMultiplier = width;
        l.positionCount = 13;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }

#if CAMPUS_PLAYTEST || UNITY_EDITOR
    internal bool Visible => root.gameObject.activeInHierarchy && sail.localScale.x > .1f;
#endif

    internal void Hide()
    {
        if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        raised = 0;
    }

    internal void FramePhoto(Camera eye)
    {
        if (!root.gameObject.activeSelf) return;
        // The host has just framed the walker. Include the sail in that same cutout.
        var actor = Shader.GetGlobalVector("_Reader");
        var tip = eye.WorldToScreenPoint(sail.position);
        if (actor.w <= 0 || tip.z <= 0) return;
        if (SystemInfo.graphicsUVStartsAtTop && !eye.targetTexture && !eye.forceIntoRenderTexture)
            tip.y = eye.pixelHeight - tip.y;
        var delta = new Vector2(tip.x - actor.x, tip.y - actor.y);
        float unit = eye.pixelHeight / (2 * Max(1, tip.z) * Tan(eye.fieldOfView * Deg2Rad * .5f));
        float reach = Max(actor.w, unit * .9f * raised);
        actor.x += delta.x * .5f;
        actor.y += delta.y * .5f;
        actor.w = reach + delta.magnitude * .63f;
        Shader.SetGlobalVector("_Reader", actor);
    }

    internal void Fly(Camera eye, Vector3 hand, Vector3 travel, float dt, bool reduced)
    {
        var right = eye.transform.right;
        var forward = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
        float speed = Clamp01(travel.magnitude / Max(.01f, dt * 5.4f));
        time += Min(dt, .06f);
        raised = MoveTowards(raised, 1, dt * 2.7f);
        float flutter = reduced ? 0 : Sin(time * 2.3f);
        var offset = right * (1.21f + flutter * .16f) + Vector3.up * (1.07f + speed * .86f)
                     + forward * .54f - Vector3.ClampMagnitude(travel / Max(.01f, dt), 5) * .19f;
        if (Physics.Linecast(hand, hand + offset, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.TryGetComponent<PaperVolume>(out var paper) && !paper.IsFloor)
        {
            offset = Vector3.ClampMagnitude(offset, Max(0, hit.distance - .45f));
            if (offset.magnitude < .72f) { Hide(); return; }
        }
        if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        wind = Vector3.Lerp(wind, offset, raised < .15f || dt >= 1 ? 1 : 1 - Exp(-dt * 6));
        var tip = hand + wind * raised;
        var target = eye.WorldToViewportPoint(tip);
        if (target.x > .86f || target.y > .82f)
            tip = eye.ViewportToWorldPoint(new Vector3(Min(target.x, .86f), Min(target.y, .82f), target.z));
        var turn = eye.transform.rotation * Quaternion.Euler(13 + 5 * flutter, 8, -13 + 7 * flutter);
        sail.SetPositionAndRotation(tip, turn);
        sail.localScale = Vector3.one * (.43f * raised);
        var tail = tip + turn * Vector3.down * (.43f * KiteSail.Bottom * raised);
        var drag = Vector3.ClampMagnitude((tip - last) / Max(.01f, dt), 4);
        last = tip;
        for (int i = 0; i <= 12; ++i)
        {
            float u = i / 12f;
            line.SetPosition(i, Vector3.Lerp(hand, tip, u) + Vector3.down * (.13f * Sin(u * PI) * raised));
            var bow = tail + (Vector3.down * .72f - drag * .083f +
                right * (.18f + .18f * Sin(4 * time - 6 * u))) * (u * raised);
            ribbon.SetPosition(i, bow);
            if (i % 4 != 3) continue;
            var knot = bows[i / 4];
            knot.SetPositionAndRotation(bow, turn * Quaternion.Euler(0, 0, 17 * flutter));
            knot.localScale = Vector3.one * raised;
        }
    }
}
