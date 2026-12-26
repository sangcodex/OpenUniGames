using OpenCampus.ClubStudio;
using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

internal sealed partial class ExploreWalker
{
    readonly ExploreTreads treads;
    readonly System.Func<Vector3, float, float, float> actorSupport;
    ActorPoseFrame actorFrame;
    float posing;
    Vector3? actorSeat;
    float seatYaw;
    ClubStudioController seatStudio;
    float climb;

    float ActorSupport(Vector3 point, float ceiling, float radius)
    {
        // A real tread can be below the smooth navigation ramp. Folded
        // bridges can also run below the base page at +.029.
        if (treads != null)
        {
            float low = ceiling - .532f;
            float surface = treads.Height(point, radius, low, ceiling);
            if (surface > low) return surface;
        }
        return floors.Support(point, campus?.Elevation(point) ?? .029f, ceiling, radius);
    }

    internal bool CanPose => embodied != null && embodied.IsLoaded && IsVisible && !Aboard && actorFrame.air <= .005f;
    internal Vector3 PhotoFocus(Vector3 fallback) => CanPose ? embodied.Root.position : fallback;

    internal void ToggleSeat(ClubStudioController studio)
    {
        if (!CanPose) return;
        seatStudio = studio != null && studio.IsInside ? studio : null;
        if (actorSeat.HasValue) actorSeat = null;
        else FindSeat(actorFrame.position);
        actorFrame.seat = actorSeat;
        actorFrame.seatYaw = seatYaw;
        posing = 1.5f;
    }

    void FindSeat(Vector3 at)
    {
        actorSeat = null;
        if (seatStudio != null)
        {
            if (seatStudio.IsInside && seatStudio.TrySeat(out var point, out seatYaw)) actorSeat = point;
            else seatStudio = null;
        }
        else if (!indoors && floors != null && floors.TryBench(at, out var point, out seatYaw))
            actorSeat = point;
    }

    internal void StepPhotoPose(int pose, float yaw, float dt)
    {
        // The normal walk is paused in the viewfinder. Keep the original
        // position, seat and emote, and advance only the selected 3D pose.
        if (!CanPose) return;
        float stepDt = Min(dt, .05f);
        if (stepDt <= 0f) return;
        if (actorFrame.photoPose != pose)
        {
            posing = 1.5f;
            actorFrame.cameraYaw = yaw;
        }
        if (posing <= 0f) return;
        posing -= stepDt;
        actorFrame.travel = Vector3.zero;
        actorFrame.photoPose = pose;
        embodied.ApplyFrame(in actorFrame, stepDt);
        FollowHand();
    }

    void FollowHand()
    {
        var handSocket = embodied.RightHandSocket;
        if (handSocket == null) return;
        Vector3 outward = embodied.Root != null ? -embodied.Root.right * .14f : Vector3.zero;
        coat.position = handSocket.position + outward - coat.TransformVector(elbow);
    }

    float Support(Vector3 point, float limit, float radius=.016f)
    {
        float surface = floors.Support(point, campus?.Elevation(point) ?? .029f, limit, radius);
        return treads?.Height(point, radius, surface, limit) ?? surface;
    }

    // Bring the hem up over the next riser, then let it settle as the foot
    // reaches the landing. The navigation plane remains continuous throughout.
    void GatherHem(Vector3 at, float dt)
    {
        if (treads == null || Aboard) { climb = 0; return; }
        var hem = coat.TransformPoint(V(0,-.173f));
        float ledge = treads.Height(hem, .231f, at.y, at.y+.51f);
        float raise = ledge + .042f - hem.y;
        if (satchel.gameObject.activeSelf)
        {
            // When walking down, the back corners can still overhang the previous tread.
            for (int i=-1; i<=1; ++i)
            {
                var edge = satchel.TransformPoint(V(i*.11f,-.072f,.245f));
                float step = treads.Height(edge,.036f,at.y,at.y+.54f);
                raise = Max(raise, step+.016f-edge.y);
            }
        }
        for (int i=0; i<boots.Length; ++i)
            raise = Max(raise, boots[i].position.y + .183f - coat.position.y);
        climb = Max(raise, Max(0,climb - 2.7f*dt));
        coat.position += Vector3.up*climb;
    }

    void FitGaiters()
    {
        for (int i = 0; i < boots.Length; ++i)
        {
            var foot = boots[i];
            var shin = gaiters[i];
            var ankle = foot.TransformPoint(V(0,.06f));
            var knee = foot.TransformPoint(V(0,.25f));
            if (climb > 0)
            {
                var underCoat = coat.TransformPoint(V(i == 0 ? -FootSpacing : FootSpacing,-.097f));
                knee = Vector3.Lerp(knee, underCoat, Clamp01(climb/.08f));
            }
            var axis = root.InverseTransformVector(knee - ankle);
            shin.position = ankle;
            shin.localRotation = Quaternion.FromToRotation(foot.localRotation * Vector3.up, axis) * foot.localRotation;
            shin.localScale = V(1, axis.magnitude / .19f, 1);
        }
    }

    // Fit the ten-sided sole to the slope of the sheet. At a discontinuity,
    // keep the toe upright and lift the ankle onto the lip instead of trying
    // to align it with a vertical riser. This never shifts the walker's root.
    void Plant(Transform foot, Vector3 at, float swing)
    {
        var mid=foot.TransformPoint(V(0,.012f,-.026f));
        float ceiling=at.y+(treads != null ? .54f : .25f);
        const float edge=.083f;
        float dx=Support(mid+Vector3.right*edge,ceiling)-Support(mid-Vector3.right*edge,ceiling);
        float dz=Support(mid+Vector3.forward*edge,ceiling)-Support(mid-Vector3.forward*edge,ceiling);
        bool slope=dx*dx+dz*dz is > .000001f and < .0052f;
        if (slope)
            foot.rotation=Quaternion.FromToRotation(Vector3.up,V(-dx,2*edge,-dz))*foot.rotation;

        var basis=foot.localToWorldMatrix;
        float need=-.044f;
        for (int i=0;i<10;i++)
        {
            float a=(i+.5f)*PI/5;
            var sole=basis.MultiplyPoint3x4(V(.074f*Sin(a),.012f,-.026f-.10434f*Cos(a)));
            need=Max(need,Support(sole,ceiling)-sole.y+(slope?.019f:.012f));
            if (treads != null)
            {
                var rim=basis.MultiplyPoint3x4(V(.074f*Sin(a),.062f,-.03f-.10064f*Cos(a)));
                need=Max(need,treads.Height(rim,.017f,at.y,ceiling)-rim.y+.006f);
            }
        }
        if (need<0 && (swing>0 || foot.position.y>at.y)) return;
        foot.position+=Vector3.up*need;
    }
}
