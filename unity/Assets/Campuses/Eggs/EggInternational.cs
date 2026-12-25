using System;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class CampusEggs
{
    static Action<Cue> Windows(Cut c)
    {
        var whites=c.Parts("Shutter",2); var lids=c.Parts("Brow",2); var pupils=c.Parts("Pupil",2);
        float age=0, reveal=0;
        return q=>
        {
            bool lawn=q.walking && Abs(q.p.x)<10.6f && q.p.z> -6.8f && q.p.z<4.3f;
            age=lawn ? Repeat(age+q.dt,7.4f) : 0;
            reveal=MoveTowards(reveal,lawn && age<5.26f ? 1 : 0,q.dt*2.3f);
            float open=Ease(0,1,reveal);
            for (int i=0;i<2;i++)
            {
                float blink=Min(Ease(0,.19f,Abs(age-1.36f)),Ease(0,.19f,Abs(age-3.14f-.6f*i)));
                Show(whites[i],open>.001f);
                whites[i].localScale=new Vector3(1,Max(.005f,open*(.081f+.919f*blink)),1);
                pupils[i].localPosition=new(Clamp((q.p.x+(i==0 ? 3 : -3))*.053f,-.41f,.41f),-.167f+.06f*Sin(q.t*2.6f),-.089f);
                Size(lids[i],open);
                lids[i].localRotation=Quaternion.Euler(0,0,7*Sin(age*3.56f+i));
            }
        };
    }

    static Action<Cue> Planets(Cut c)
    {
        var bays=c.Parts("SkyBay",10); var planets=c.Parts("Planet",10);
        var light=new float[10];
        return q=>
        {
            bool crossed=q.night && q.walking && Abs(q.p.x)<2.86f && Abs(q.p.z)<17.14f;
            for (int i=0;i<bays.Length;i++)
            {
                float dz=Abs(q.p.z-bays[i].localPosition.z);
                bool close=crossed && dz<4.82f;
                light[i]=MoveTowards(light[i],close?1:0,q.dt*(close?1.81f:.196f));
                float s=Ease(0,1,light[i]);
                Show(bays[i],s>.001f);
                bays[i].localScale=new(1,Max(.001f,s),1);
                planets[i].localRotation=Quaternion.Euler(16*Sin(q.t+i),q.t*41+35*i,9*Cos(1.21f*q.t+i));
            }
        };
    }

    static Action<Cue> Maker(Cut c)
    {
        var head=c.Part("TinkerGaze"); var key=c.Part("Windup"); var arm=c.Part("Arm");
        float awake=0, rotate=0;
        return q=>
        {
            bool seen=q.p.z<0 && q.Near(7.5f);
            awake=MoveTowards(awake,seen ? 1 : 0,q.dt*1.73f);
            rotate=Repeat(rotate+260*awake*q.dt,360);
            head.localRotation=Quaternion.Euler(-21*(1-awake)-awake*6*Sin(q.t*3.3f),
                awake*Clamp(-Atan2(q.p.x,Max(.48f,-q.p.z))*Rad2Deg,-63,63),7*Cos(q.t*2.61f));
            key.localRotation=Quaternion.Euler(rotate,0,0);
            arm.localRotation=Quaternion.Euler(0,0,Lerp(-73,3+27*Sin(q.t*7.3f),awake));
        };
    }

    static Action<Cue> Shuttle(Cut c)
    {
        var van=c.Part("Shuttle");var flag=c.Part("Flag");
        Transform front=c.Part("Tyre1"),back=c.Part("Tyre-1");
        float cycle=0;
        return q=>
        {
            bool stop=q.Near(5.21f,0,-1.17f) && q.p.z<.38f;
            cycle=stop ? Repeat(cycle+q.dt,6.54f) : 0;
            float s=Ease(.94f,1.13f,cycle)*Ease(6.27f,5.96f,cycle);
            float travel=Ease(1.14f,3.93f,cycle)-Ease(5.01f,5.99f,cycle);
            float x=Lerp(-1.31f,1.31f,travel);
            van.localPosition=new(x,.603f+.011f*Abs(Sin(13*x)),0);
            Size(van,s);
            front.localRotation=back.localRotation=Quaternion.Euler(0,0,-x*Rad2Deg/.143f);
            flag.localRotation=Quaternion.Euler(0,0,16*Sin(q.t*9));
        };
    }

    static Action<Cue> Whale(Cut c)
    {
        var whale=c.Part("SkyWhale");var tail=c.Part("Flukes");var beam=c.Part("Beam");
        var flippers=new[]{c.Part("Flipper-1"),c.Part("Flipper1")};
        var bubbles=c.Parts("Bubble",11);
        float elapsed=0;
        return q=>
        {
            bool outside=q.walking && q.p.z> -7 && q.p.z<4.28f && Abs(q.p.x)<11;
            elapsed=outside ? Repeat(elapsed+q.dt,12.3f) : 0;
            float u=Clamp01(elapsed/10), a=Tau*u;
            float appear=Ease(0,.124f,u)*Ease(1,.836f,u);
            Size(whale,appear*.82f);
            if (appear<=0) return;
            whale.localPosition=new(8.69f-17.38f*u,5.69f+.536f*Sin(1.71f*a),1.77f+.53f*Cos(a));
            whale.localRotation=Quaternion.Euler(4*Sin(1.74f*a),13*Cos(a),-6*Cos(1.71f*a));
            tail.localRotation=Quaternion.Euler(0,0,24*Sin(2.57f*a));
            beam.localRotation=Quaternion.Euler(0,69*q.t,0);
            for(int i=0;i<2;i++) flippers[i].localRotation=Quaternion.Euler((i==1?1:-1)*23*Cos(2.39f*a),0,0);
            for(int i=0;i<bubbles.Length;i++)
            {
                float v=Repeat(elapsed*.391f+i*.618f,1);
                bubbles[i].localPosition=new(-1.73f+v*1.21f+.34f*Sin(i+4*v),1.03f+2.66f*v,.48f*Sin(2*i+v));
                Size(bubbles[i],(.81f+.46f*Cos(i))*Sin(PI*v));
            }
        };
    }
}
