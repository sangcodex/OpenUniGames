using UnityEngine;
using static UnityEngine.Mathf;

// All access to the existing controller stays here. The original letter stays on its title
// screen, including its save guard. Only ordinary title sessions can hand the stage over.
public partial class Letter
{
    EntranceDetails entranceDetails;
    internal bool ExploreReady => title && enabled && !panel && !paired && box == null && !replay && !studying;
    internal string ExploreProfile => saveSpace;

    internal sealed class ExploreStage
    {
        readonly Letter book;
        readonly Mail scenery;

        internal Camera Camera => book.cam;
        internal Campus World => book.campus;
        internal Footprints Floors { get; private set; }
        internal Transform[] Flakes => book.flakes;
        internal AudioSource PaperSounds => book.gestures;
        internal AudioClip Leaf => book.turnLeaf;

        internal ExploreStage(Letter book)
        {
            this.book = book;
            // The authored animation API takes a page. It never sees a player's archive here.
            scenery = new Mail
            {
                stage = Campus.Names.Length,
                bridges = World.bridges.Length,
                clock = 3, hour = 8, repairs = 3
            };
            System.Array.Clear(scenery.sun, 0, scenery.sun.Length);
        }

        internal void Open(Vector3 start)
        {
            book.enabled = false;
            book.windowLight.transform.rotation = book.windowAxis;
            book.windowLight.color = book.stockLight;
            book.windowLight.intensity = book.exposure;
            Shader.SetGlobalFloat("_Morning", 1);
            Shader.SetGlobalVector("_Friend", Vector4.zero);
            foreach (var bridge in World.bridges)
            {
                bridge.drag = 0;
                for (int i = 0; i < bridge.fold.Length; ++i)
                    bridge.fold[i] = bridge.pattern[i] - (i == 0 ? 0 : bridge.pattern[i - 1]);
                bridge.bound = true;
                bridge.Pose(1, true);
            }

            foreach (var disc in World.bits) disc.gameObject.SetActive(false);
            World.WashiBench(scenery, 1);
            foreach (var note in book.notes) note.gameObject.SetActive(false);
            World.marker.gameObject.SetActive(false);
            World.stamp.gameObject.SetActive(false);
            book.cat.root.gameObject.SetActive(false);
            foreach(var hall in World.interiors)hall.Set(start,start,1,false);
            var details=new EntranceDetails(JsonUtility.FromJson<ExploreSettings>(Resources.Load<TextAsset>("ExploreTuning").text).trimRange);
            book.entranceDetails=details;
            foreach(var block in World.ExploreScenery)
            {
                if(!block.Find("Sign",out var sign))continue;
                var place=System.Array.Find(CampusAtlas.Current.places,p=>p.id==block.document);
                if(place!=null)details.Add(sign,place.signWidth,.6f,-.052f);
            }
            // Index the pontoon after its marked leaves are fully open.
            MovePaper(start, 1);
            Floors = new Footprints();
            PageSound();
        }

        internal void MovePaper(Vector3 at, float dt, bool riding = false, float skiff = -1, bool rowing = false, Vector3? partner=null, PaperFrogs frogs=null)
        {
            scenery.pos = at;
            float time = Time.time;
            // A shadow on a roof is not a visitor crossing its doorway.
            var door = riding ? Campus.Sites[(int)CampusAtlas.Landmark.InkLake] : at;
            var other=partner??door;
            book.entranceDetails?.Step(at,other,dt);
            foreach(var hall in World.interiors)hall.Set(door,other,dt,false);
            World.RaiseGate(true, at, dt, frogs?.Wing ?? 0);
            World.UpdateSkylight(scenery, 0, at, time, dt);
            bool sailing = skiff >= 0;
            World.Swim(at, scenery.stage, 0, time, dt, sailing, frogs?.Lily == true);
            if (World.boat.gameObject.activeSelf != sailing) World.boat.gameObject.SetActive(sailing);
            float bow = Max(skiff, 0);
            World.Sail(Vector3.zero, bow, bow, rowing ? BothOars : 0, rowing, true, dt);
            World.FollowRoads(at, time, false);
            World.AnimateBotanics(scenery, dt);
            World.Seminar(scenery, door, other, dt);
            World.Pigeons(scenery, at, partner??at, time, dt);
            World.OpenRoof(true, dt);
            World.GamesHall(door, other, dt);
            World.Flutter(at, partner??at, time, dt, 5, 1);
            World.ShowLabs(door, other, 4, time, dt, 0);
            World.ArrangeWords(4, 0, dt);
            World.ReadingRoom(door, true, dt);
        }

        internal void HopSound(PaperHop.Beat beat)
        {
            switch (beat)
            {
                case PaperHop.Beat.Jump: JumpSound(); break;
                case PaperHop.Beat.Fold: book.PaperAction(book.crease); break;
                case PaperHop.Beat.Bounce: book.PaperAction(book.crease); book.Play(1.53f); break;
                case PaperHop.Beat.Launch:
                    JumpSound();
                    book.Play(1.35f, true, .33f);
                    break;
                case PaperHop.Beat.Land: book.Play(1.21f, true); break;
                case PaperHop.Beat.Settle: book.PaperAction(book.turnLeaf); break;
            }
        }

        internal void FrameLight(ExploreWalker walker, float fold) => FrameLight(Camera, walker, fold);

        internal static void FrameLight(Camera camera, ExploreWalker walker, float fold = 0)
        {
            var q = camera.WorldToScreenPoint(walker.BodyPosition);
            var lamp = camera.WorldToScreenPoint(walker.LampPosition);
            // Both cameras render into a texture. The projection already accounts
            // for its orientation, so keep the screen Y of both cutouts.
            float halfHeight = camera.orthographic ? camera.orthographicSize :
                Max(1, q.z) * Tan(camera.fieldOfView * Deg2Rad * .5f);
            float size = walker.Scale * camera.pixelHeight / (2 * halfHeight);
            // A deep window cut used by a wide shot can reach the sill behind
            // the hood at arm's length. Keep the foreground bias in front of the
            // figure when inspecting the paper up close.
            float wide = SmoothStep(0,1,InverseLerp(2.48f,5.09f,q.z));
            float bias = Lerp(.29f,.82f,wide) + fold * .44f;
            Shader.SetGlobalVector("_Reader", new Vector4(q.x,q.y,q.z+bias,size*(Lerp(.58f,.83f,wide) + fold * .68f)));
            Shader.SetGlobalVector("_Friend", new Vector4(lamp.x,lamp.y,lamp.z+bias,size*Lerp(.34f,.45f,wide)));
        }

        internal void FoldSound() => book.PaperAction(book.crease);
        internal void PostSound() => book.PaperAction(book.StampChime);
        internal void PageSound() => book.PaperAction(book.turnLeaf);
        internal void JumpSound() => book.PaperAction(book.lift);
        internal void Reflect() => book.LakePrint();
    }
}
