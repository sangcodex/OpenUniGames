using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;

// Animate the three paper animals in the frame of each branch. Measure from
// the tip even after retreating, so a hop cannot trigger its own return.
internal sealed class DongluSquirrels
{
    sealed class Perch
    {
        internal readonly Transform body, head, tail;
        internal readonly Vector3 tip, foot;
        internal float hop, wait;

        internal Perch(PaperModel garden, int index)
        {
            body=garden.Part("Squirrel"+index);
            head=garden.Part("Whiskers"+index);
            tail=garden.Part("Plume"+index);
            tip=body.localPosition;
            foot=body.position-Vector3.up*tip.y;
            Wildlife3DReplacer.TryMount(
                body,
                "Models3D/wildlife_squirrel",
                0.32f,
                Vector3.zero,
                new Vector3(0f, 180f, 0f),
                body,
                head,
                tail);
        }
    }

    readonly Perch[] branches;
    float clock;

    internal DongluSquirrels(PaperModel garden)
    {
        branches=new Perch[3];
        for (int i=0;i<branches.Length;i++) branches[i]=new Perch(garden,i);
    }

    internal void Step(Vector3 visitor, float dt)
    {
        clock=Repeat(clock+dt,20*PI);
        for (int i=0;i<branches.Length;i++)
        {
            var p=branches[i];
            float d=(visitor-p.foot).sqrMagnitude;
            if (d<3.6f*3.6f) p.wait=1.35f;
            else p.wait=Max(0,p.wait-dt);
            if (d>24*24 && p.wait==0 && p.hop==0) continue;
            p.hop=MoveTowards(p.hop,p.wait>0 ? 1 : 0,dt*(p.wait>0 ? 2.4f : 1.6f));
            float t=SmoothStep(0,1,p.hop);
            float lift=4*t*(1-t);
            float turn=i==1 ? -1 : 1;
            float beat=clock+i*2.17f;
            p.body.localPosition=p.tip+new Vector3(0,.275f*lift-.059f*t,1.02f*t);
            p.body.localRotation=Quaternion.Euler(0,turn*(115*t+47*lift),0);
            p.head.localRotation=Quaternion.Euler(6*Sin(4.6f*beat),16*Sin(2*beat)-turn*46*t,0);
            p.tail.localRotation=Quaternion.Euler(8*Sin(3*beat)+21*lift,0,6*Sin(4*beat));
        }
    }
}
