using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;

// The Blender pivots define both the path and the actual water level.
// The two circles are inside separate arcs of the lake, clear of the bridges.
internal sealed class KemingFlock
{
    sealed class Bird
    {
        readonly Transform orbit, neck, head, wake;
        readonly Vector3 neckPivot;
        readonly float pace, phase;
        internal readonly Transform Body;
        float heading, yaw, watch, time;
        bool retreat;

        internal Bird(PaperModel model, int id)
        {
            orbit=model.Part("PoolOrbit"+id);
            Body=model.Part("Goose"+id);
            neck=model.Part("GooseNeck"+id);
            head=model.Part("GooseHead"+id);
            wake=model.Part("GooseWake"+id);
            neckPivot=neck.localPosition;
            phase=id*.804f;
            pace=(.484f+.044f*id)*Rad2Deg/Body.localPosition.z;
            Wildlife3DReplacer.TryMount(
                Body,
                "Models3D/wildlife_white_goose",
                0.65f,
                Vector3.zero,
                new Vector3(0f, -90f, 0f),
                Body,
                neck,
                head);
        }

        Vector3 At(float degrees) => orbit.position+
            Quaternion.Euler(0,degrees,0)*Body.localPosition;

        static float Distance(Vector3 a, Vector3 b)
        {
            var delta=a-b;
            delta.y=0;
            return delta.sqrMagnitude;
        }

        // Choose the starting phase before the first frame so a saved boat
        // keeps its exact position when this scene is loaded again.
        internal void StartClear(Vector3 point)
        {
            if (Distance(Body.position,point)>9) return;
            heading=180;
            orbit.localRotation=Quaternion.Euler(0,heading,0);
        }

        internal void Step(Vector3 player, bool afloat, bool crossing, float dt)
        {
            time+=dt;
            float gap=Distance(Body.position,player);
            if (!crossing)
            {
                float hurry=afloat ? SmoothStep(0,1,InverseLerp(6,3,Sqrt(gap))) : 0;
                float delta=pace*(1+1.38f*hurry)*dt;
                float ahead=heading+(retreat?-delta:delta);
                // A bird turns away from an approaching bow. In close
                // quarters it first sculls backwards to keep its beak clear.
                if (afloat && gap<24 && Distance(At(ahead),player)<gap)
                {
                    retreat=!retreat;
                    ahead=heading+(retreat?-delta:delta);
                }
                float bearing=retreat?180:0;
                bool room=!afloat || gap>5.76f;
                if (room)
                {
                    yaw=MoveTowards(yaw,bearing,dt*183);
                    Body.localRotation=Quaternion.Euler(0,yaw,0);
                }
                if (!room || Abs(DeltaAngle(yaw,bearing))<16)
                {
                    heading=Repeat(ahead,360);
                    orbit.localRotation=Quaternion.Euler(0,heading,0);
                }
            }

            float beat=phase+time*(1.95f+phase*.31f);
            float bob=Sin(beat)*.013f;
            var off=Body.InverseTransformPoint(player);
            float interest=SmoothStep(0,1,InverseLerp(10,3,Sqrt(gap)));
            float angle=Atan2(-off.z,Max(.319f,Abs(off.x)))*Rad2Deg;
            watch=MoveTowards(watch,Clamp(angle,-43,43)*interest,dt*81);
            float peck=Pow(Max(0,Sin(.67f*beat)),7)*(1-interest);
            neck.localPosition=neckPivot+Vector3.up*bob;
            neck.localRotation=Quaternion.Euler(0,watch*.38f,-7-23*peck+2*Sin(beat));
            head.localRotation=Quaternion.Euler(0,watch*.62f,6-5*peck+3*Cos(beat));
            wake.localScale=Vector3.one*(1+.067f*Sin(beat*1.571f));
        }
    }

    readonly Bird[] birds;

    internal static KemingFlock Bind(PaperModel gardens, ExploreVoyage.Entry saved) =>
        gardens.Find("PoolOrbit0",out _) ? new KemingFlock(gardens,saved) : null;

    KemingFlock(PaperModel gardens, ExploreVoyage.Entry saved)
    {
        birds=new[]{new Bird(gardens,0), new Bird(gardens,1)};
        if (saved?.ride==(int)ExploreRide.Skiff)
            foreach (var bird in birds) bird.StartClear(saved.position);
    }

    internal void Step(Vector3 player, ExploreVoyage ride, float dt)
    {
        bool boat=ride.Mode==ExploreRide.Skiff;
        foreach (var bird in birds) bird.Step(player,boat,boat && ride.Busy,dt);
    }

    internal float Pace(Vector3 at, Vector3 course)
    {
        float factor=1;
        foreach (var bird in birds)
        {
            var d=bird.Body.position-at;
            d.y=0;
            if (Vector3.Dot(d,course) <= 0) continue;
            float side=Abs(d.x*course.z-d.z*course.x);
            float close=InverseLerp(4.81f,2.33f,d.magnitude)*InverseLerp(1.97f,.72f,side);
            factor=Min(factor,1-.83f*close);
        }
        return factor;
    }

    internal bool Clear(Vector3 p, float beam)
    {
        foreach (var bird in birds)
        {
            var d=bird.Body.position-p;
            if (d.x*d.x+d.z*d.z>9) continue;
            var q=bird.Body.InverseTransformPoint(p);
            float dx=q.x-Clamp(q.x,-.403f,.511f);
            float width=.424f+beam/bird.Body.lossyScale.x;
            if (dx*dx+q.z*q.z<width*width) return false;
        }
        return true;
    }
}
