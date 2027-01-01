using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;

internal sealed class HopMarks
{
    readonly Transform target, bloom, lily;
    readonly Transform[] dashes = new Transform[8];
    readonly Transform[] leaves = new Transform[10];
    readonly bool reduced;
    float age = 1;

    internal HopMarks(ExploreWalkerPaper paper, Transform root, bool reduced)
    {
        this.reduced = reduced;
        target = Group(root, title: "Paper landing");
        for (int i = 0; i < 8; i++)
        {
            var q = Quaternion.Euler(0, i * 45, 0);
            Vector3 left = q * V(-.166f, .025f, .31f), right = q * V(.166f, .025f, .31f);
            Vector3 tip = q * V(0, .093f, .48f), inner = q * V(0, 0, .17f);
            paper.Fold("126763", inner, left, tip, right);
            paper.Fold(Cream, inner + V(0, .01f), left, tip);
            paper.Fold(Gold, right, inner + V(0, .01f), tip);
        }
        paper.Bind(target, "Marigold", glow: .32f);
        paper.Fold("16665D", V(-.088f), V(0, .065f), V(0, 0, .21f), V(0, -.065f));
        paper.Fold("FFDA52", V(.088f), V(0, .065f), V(0, 0, .21f), V(0, -.065f));
        paper.Fold(Cream, V(-.088f), V(0, .065f), V(.088f), V(0, -.065f));
        dashes[0] = paper.Bind(target, "Stitch", glow: .36f);
        for (int i = 1; i < dashes.Length; ++i)
            dashes[i] = Object.Instantiate(dashes[0], target);

        for (int i = 0; i < 14; i++)
        {
            float a = (i - 7) * 24;
            var axis = Quaternion.Euler(0, a + 12, 0);
            var tip = axis * V(0, .085f, .91f);
            var left = Quaternion.Euler(0, a, 0) * V(0, 0, .84f);
            var right = Quaternion.Euler(0, a + 24, 0) * V(0, 0, .84f);
            paper.Fold("379E7C", V(), left, tip);
            paper.Fold("85CE72", V(), tip, right);
            paper.Fold("F4E88F", V(0, .01f), axis * V(-.02f, .079f, .71f), axis * V(.02f, .079f, .71f));
            var bud = axis * V(0, .29f, .8f);
            var basePoint = axis * V(0, .035f, .45f);
            paper.Fold(i % 2 == 0 ? "FFD3B5" : "FF8585", basePoint, axis * V(-.13f, .13f, .66f), bud);
            paper.Fold("FFF2DF", basePoint, bud, axis * V(.13f, .13f, .66f));
        }
        lily = paper.Bind(root, "Lake letter", glow: .18f);
        bloom = Group(root, title: "Spring folds");
        for (int i = 0; i < leaves.Length; ++i)
        {
            var tip = V(0, 0, .6f);
            var ridge = V(0, .108f, .39f);
            paper.Fold(i % 2 == 0 ? "FDC54E" : "239B82", V(), V(-.174f, 0, .21f), tip, ridge);
            paper.Fold(i % 2 == 0 ? Cream : "97E5B8", V(), ridge, tip, V(.174f, 0, .21f));
            leaves[i] = paper.Bind(bloom, "Petal", glow: .16f);
        }
        Hide();
    }

    internal void Hide()
    {
        target.gameObject.SetActive(false);
        bloom.gameObject.SetActive(false);
        lily.gameObject.SetActive(false);
        age = 1;
    }

    internal void Burst(Vector3 foot)
    {
        if (reduced) return;
        bloom.position = foot + V(0, .06f);
        bloom.gameObject.SetActive(true);
        age = 0;
    }

    internal void Step(Letter.PaperHop hop, Vector3 from, HopAim? aim, float clock, float dt)
    {
        if (age < 1)
        {
            age = Min(1, age + dt * 1.5f);
            for (int i = 0; i < leaves.Length; ++i)
            {
                var q = Quaternion.Euler(0, i * 36 + 15 * age, 0);
                var leaf = leaves[i];
                leaf.localPosition = q * V(0, .25f * Sin(PI * age), .2f + age * (.95f + .18f * (i % 2)));
                leaf.localRotation = q * Quaternion.Euler(-58 * (1 - age) + age * 23, 0, 108 * age);
                leaf.localScale = Vector3.one * (1 - SmoothStep(0, 1, age));
            }
            if (age == 1) bloom.gameObject.SetActive(false);
        }

        var skip = aim?.Skip ?? hop.Crossing;
        if (skip.HasValue != lily.gameObject.activeSelf) lily.gameObject.SetActive(skip.HasValue);
        if (skip is LakeSkip lake)
        {
            lily.position = lake.Pad;
            float press = hop.Crossing.HasValue ? 1 - Clamp01(hop.Height * 2) : 0;
            lily.localScale = V(1 + press * .1f, 1 - press * .55f, 1 + press * .1f);
        }
        if (aim.HasValue != target.gameObject.activeSelf) target.gameObject.SetActive(aim.HasValue);
        if (!aim.HasValue) return;
        var end = aim.Value.Landing;
        target.SetPositionAndRotation(end + V(0, .055f), Quaternion.Euler(0, reduced ? 0 : clock * 28, 0));
        float gap = Vector3.Distance(from, end);
        for (int i = 0; i < dashes.Length; ++i)
        {
            float u = (i + 1f) / (dashes.Length + 1);
            var point = Vector3.Lerp(from, end, u);
            if (skip.HasValue) u = Repeat(u * 2, 1);
            point.y += .2f + hop.Peak * 4 * u * (1 - u);
            dashes[i].SetPositionAndRotation(point, Quaternion.LookRotation(hop.Direction));
            float pulse = reduced ? 1 : 1 + .33f * Cos(clock * 10 - i * 1.2f);
            dashes[i].localScale = Vector3.one * (pulse * Clamp01(gap / 2));
        }
    }
}
