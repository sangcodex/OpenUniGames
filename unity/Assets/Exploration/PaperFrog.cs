using UnityEngine;
using static Paper;
using static UnityEngine.Mathf;

internal sealed class PaperFrog
{
    const float Pleat = .52f, Floor = .014f;
    readonly Transform lower, upper, back, arms, eyes, pupils;
    readonly Transform[] legs = new Transform[2];
    readonly float blinkOffset;

    internal Transform Root { get; }
    internal float BackHeight { get; private set; }

    internal PaperFrog(ExploreWalkerPaper paper, Transform parent, bool companion)
    {
        string dark = companion ? "B33232" : "08605C";
        string mid = companion ? "EE503E" : "119C7D";
        string light = companion ? "FF8661" : "3ECE99";
        string lining = companion ? "FFD4A0" : "B9F1C8";
        blinkOffset = companion ? 1.18f : 0;
        Root = Group(parent, title: companion ? "Coral frog" : "Jade frog");

        paper.Fold(dark, V(-.32f), V(-.26f, 0, Pleat), V(.26f, 0, Pleat), V(.32f));
        lower = paper.Bind(Root, "Lower pleat", V(0, Floor, -.43f));
        paper.Fold(lining, V(-.26f), V(-.32f, 0, -Pleat), V(.32f, 0, -Pleat), V(.26f));
        upper = paper.Bind(lower, "Return pleat", V(0, 0, Pleat));

        for (int s = -1; s <= 1; s += 2)
        {
            var hip = V(s * .32f, 0, -.43f);
            var shoulder = V(s * .44f, -.04f, .14f);
            var cheek = V(s * .53f, .01f, .42f);
            var lip = V(s * .41f, .005f, .69f);
            var brow = V(0, .086f, .5f);
            var nose = V(0, 0, .78f);
            var chin = V(0, -.114f, .68f);
            paper.Fold(s < 0 ? light : mid, V(0, 0, -.43f), hip, V(0, 0, .23f));
            paper.Fold(dark, hip, shoulder, V(0, 0, .23f));
            paper.Fold(mid, shoulder, cheek, brow);
            paper.Fold(light, shoulder, brow, V(0, 0, .23f));
            paper.Fold(s < 0 ? light : mid, brow, cheek, lip);
            paper.Fold(light, lip, brow, nose);
            paper.Fold(dark, cheek, lip, chin);
            paper.Fold(mid, cheek, chin, shoulder);
            paper.Fold(lining, chin, shoulder, V(0, -.065f, .115f));
            paper.Fold(Cream, lip, chin, nose);
            paper.Fold("193949", V(0, .023f, .736f), V(s * .124f, .026f, .686f),
                V(s * .131f, .04f, .64f), V(0, .032f, .706f));
            paper.Fold(lining, hip, V(0, .008f, -.22f), V(0, .008f, -.43f));
            paper.Fold(mid, hip, V(0, .008f, -.43f), V(0, -.048f, -.55f));
        }
        paper.Fold(Gold, V(0, .015f, -.235f), V(.078f, .015f, -.32f),
            V(0, .015f, -.405f), V(-.078f, .015f, -.32f));
        back = paper.Bind(Root, "Folded letter");

        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * .337f;
            var peak = V(x, .19f);
            var hinge = V(x, .046f, -.16f);
            paper.Fold(mid, V(x - .18f, -.06f), V(x - .13f, .135f), peak,
                V(x + .13f, .135f), V(x + .18f, -.06f), V(x, -.165f));
            for (int side = -1; side <= 1; side += 2)
            {
                var corner = V(x + side * .13f, .135f);
                paper.Fold(light, peak, corner, hinge);
                paper.Fold(mid, corner, V(x + side * .18f, -.06f), hinge);
                paper.Fold(dark, V(x + side * .18f, -.06f), V(x, -.165f), hinge);
            }
            paper.Oval(Cream, x, 0, .005f, .121f, .122f);
            paper.Oval(companion ? Gold : "FF9175", x + s * .088f, -.094f, .007f, .043f, .024f, 8);
        }
        eyes = paper.Bind(back, "Eye tabs");
        eyes.localRotation = Quaternion.Euler(-64, 0, 0);
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * .326f;
            paper.Oval("142937", x, .008f, .011f, .073f, .084f);
            paper.Oval(Cream, x + .022f, .041f, .017f, .023f, .023f, 8);
        }
        pupils = paper.Bind(eyes, "Ink eyes");

        for (int s = -1; s <= 1; s += 2)
        {
            var elbow = V(s * .73f, .04f, .08f);
            var wrist = V(s * .52f, .07f, .32f);
            paper.Fold(dark, V(s * .23f), elbow, wrist);
            paper.Fold(light, V(s * .23f), wrist, V(s * .49f, .038f, .24f));
            paper.Fold(lining, wrist, V(s * .78f, 0, .49f), elbow);
        }
        arms = paper.Bind(Root, "Front feet");
        for (int i = 0; i < legs.Length; ++i)
        {
            int s = i * 2 - 1;
            var knee = V(s * .48f, .09f, -.21f);
            var heel = V(s * .13f, 0, -.56f);
            var toe = V(s * .52f, 0, -.56f);
            var tuck = V(s * .216f, .038f, -.38f);
            paper.Fold(mid, V(), knee, heel);
            paper.Fold(light, knee, heel, tuck);
            paper.Fold(dark, knee, tuck, toe);
            paper.Fold(lining, heel, tuck, toe);
            legs[i] = paper.Bind(Root, i == 0 ? "Left kick" : "Right kick");
        }
        Pose(1, 0, 0, 0);
    }

    internal void Pose(float fold, float press, float stretch, float clock)
    {
        float angle = Lerp(1, 15 - 10 * press + 4 * stretch, fold);
        lower.localRotation = Quaternion.Euler(-angle, 0, 0);
        upper.localRotation = Quaternion.Euler(2 * angle, 0, 0);
        BackHeight = Floor + 2 * Pleat * Sin(angle * Deg2Rad);
        back.localPosition = V(0, BackHeight);
        back.localScale = V(1, Lerp(.08f, 1 - .48f * press, fold), 1);
        eyes.localPosition = V(0, Lerp(-.1f, .109f, fold), .525f);
        arms.localPosition = V(0, BackHeight, .11f);
        var thickness = V(1, Lerp(.08f, 1, fold), 1);
        arms.localScale = thickness;
        arms.localRotation = Quaternion.Euler(Asin((BackHeight - Floor) / .49f) * Rad2Deg, 0, 0);
        float pitch = -Asin((BackHeight - Floor) / .56f) * Rad2Deg;
        float kick = Lerp(18, 3 - 10 * press + 29 * stretch, fold);
        for (int i = 0; i < legs.Length; ++i)
        {
            int s = i * 2 - 1;
            legs[i].localPosition = V(s * .245f, BackHeight, -.075f);
            legs[i].localScale = thickness;
            legs[i].localRotation = Quaternion.Euler(pitch, s * kick, 0);
        }
        float blink = Abs(Repeat(clock + blinkOffset, 3.33f) - 1.665f);
        pupils.localScale = V(1, SmoothStep(.08f, 1, blink / .083f), 1);
    }
}
