using System;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class CampusEggs
{
    static Action<Cue> Lion(Cut c)
    {
        Transform head=c.Part("Lion"), jaw=c.Part("Mandible"), greens=c.Part("Lettuce");
        var brocade=c.Part("Brocade");
        Transform left=c.Part("Gaze-1"), right=c.Part("Gaze1");
        float awake=0, beat=0;
        return q=>
        {
            bool bridge=q.walking && Abs(q.p.x)<7.8f && Abs(q.p.z)<3;
            awake=MoveTowards(awake,bridge ? 1 : 0,q.dt*1.43f);
            beat=awake>0 ? Repeat(beat+q.dt,5.2f) : 0;
            float crouch=Ease(.92f,1.71f,beat)*Ease(2.48f,1.94f,beat);
            float bobs=Pow(Sin(beat*5.47f),2)*Ease(4.7f,3.1f,beat);
            float bite=Ease(1.56f,1.91f,beat)*Ease(4.33f,3.46f,beat);
            float blink=1-.94f*Max(Ease(.12f,0,Abs(beat-.82f)),Ease(.17f,0,Abs(beat-3.21f)));
            left.localScale=right.localScale=new Vector3(1,Lerp(.06f,blink,awake),1);
            head.localPosition=new(0,1.984f+awake*(.424f+.183f*bobs-.316f*crouch),3.702f);
            brocade.localScale=new(1,head.localPosition.y-1.266f,1);
            head.localRotation=Quaternion.Euler(Lerp(-17,7-28*crouch+7*bobs,awake),
                -Clamp(q.p.x*5,-27,27)*awake,awake*10*Sin(beat*3.23f));
            jaw.localRotation=Quaternion.Euler(-awake*(6+28*crouch+9*bobs)*(1-.73f*bite),0,0);
            greens.localPosition=new(0,-.557f+.173f*bite,-1.06f+.22f*bite);
            Size(greens,awake*(1-.89f*bite));
        };
    }

    static Action<Cue> ButterflyGarden(Cut c)
    {
        var bodies=c.Parts("Flutter",24);
        var left=c.Parts("Left",24); var right=c.Parts("Right",24);
        // Place the paper wings by distance around the outline, including its two cusps.
        var shape=new Vector3[bodies.Length];
        var length=new float[257];
        Vector3 Heart(int j)
        {
            float a=j*Tau/256;
            return new Vector3(3.37f*Pow(Sin(a),3),
                3.04f+.147f*(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a)),3.83f);
        }
        for(int i=1;i<length.Length;i++) length[i]=length[i-1]+Vector3.Distance(Heart(i-1),Heart(i));
        for(int i=0,j=0;i<bodies.Length;i++)
        {
            while(j<256 && length[j]<length[256]*i/bodies.Length) j++;
            shape[i]=Heart(j);
        }
        float together=0;
        return q=>
        {
            bool close=q.Near(5.58f);
            together=MoveTowards(together,close && q.still>.78f ? 1 : 0,q.dt*.81f);
            for (int i=0;i<bodies.Length;i++)
            {
                float a=i*2.39996f;
                float align=Ease(.027f*(i%5),.88f+.029f*(i%5),together);
                var free=new Vector3(5.96f*Sin(a)+.73f*Sin(a+q.t),
                    .86f+.33f*Sin(q.t*2.6f+a),4.377f+.846f*Cos(a+q.t*.83f));
                bodies[i].localPosition=Vector3.Lerp(free,shape[i],align)+
                    new Vector3(.04f*Cos(1.4f*q.t+a),.066f*Sin(3*q.t+a),.082f*Sin(2*a));
                bodies[i].localRotation=Quaternion.Euler(-14,37*Sin(q.t+a)*(1-align),19*Sin(a+.6f*q.t));
                float flap=28+27*Sin(10.7f*q.t+i*5);
                left[i].localRotation=Quaternion.Euler(0,-flap,0);
                right[i].localRotation=Quaternion.Euler(0,flap,0);
                Size(bodies[i],Lerp(.53f,.95f,align));
            }
        };
    }

    static Action<Cue> Lotus(Cut c)
    {
        var petals=new[]{c.Parts("Corolla0_",8),c.Parts("Corolla1_",8),c.Parts("Corolla2_",8)};
        var motes=c.Parts("Mote",17); float open=0;
        return q=>
        {
            open=MoveTowards(open,q.night ? 1 : 0,q.dt*.44f);
            for (int j=0;j<3;j++)
            {
                float stage=Ease(j*.14f,.72f+j*.14f,open);
                for (int i=0;i<8;i++)
                    petals[j][i].localRotation=Quaternion.Euler(Lerp(13-j*3,82-j*24,stage)+2*Sin(q.t*1.63f+i),45*i+22*j,0);
            }
            for (int i=0;i<motes.Length;i++)
            {
                float a=i*2.4f+q.t*(.6f+(i%3)*.25f);
                float rise=Repeat(q.t*.18f+i*.618f,1), release=Ease(.42f,.94f,open);
                float r=release*(.53f+1.76f*rise);
                motes[i].localPosition=new(r*Cos(a),1.092f+rise*2.86f*release,r*Sin(a));
                Size(motes[i],release*Sin(PI*rise)*(.91f+.42f*Sin(5*q.t+a)));
            }
        };
    }

    static Action<Cue> Courier(Cut c)
    {
        Transform post=c.Part("Snail"), letter=c.Part("WingMail");
        float stretch=0;
        return q=>
        {
            stretch=MoveTowards(stretch,q.Near(4.88f,2,-3.7f) ? 1 : 0,q.dt*.51f);
            float creep=Sin(q.t*4.14f)*stretch;
            post.localPosition=new(2.47f+stretch*.216f+.037f*creep,1.468f,-3.06f);
            post.localScale=new(1+.048f*creep,1-.047f*creep,1);
            post.localRotation=Quaternion.Euler(0,7*stretch,1.3f*creep);
            letter.localPosition=new(2.38f+.63f*Sin(2.13f*q.t),2.691f+.093f*Cos(4.26f*q.t),-3.12f);
            letter.localRotation=Quaternion.Euler(0,0,23*Sin(q.t*2.13f));
            Size(letter,Ease(.14f,1,stretch));
        };
    }

    static Action<Cue> Shower(Cut c)
    {
        Transform cloud=c.Part("RainCloud"),sun=c.Part("Peep"),prism=c.Part("Prism");
        var drops=c.Parts("Rain",17); var ripples=c.Parts("Shimmer",8);
        float cycle=0;
        return q=>
        {
            bool shore=q.Near(13,0,-12) && !q.night;
            cycle=shore ? Repeat(cycle+q.dt,10.1f) : 0;
            float clear=Ease(2.84f,4.92f,cycle)*Ease(9.77f,8.32f,cycle);
            float rain=Ease(0,.73f,cycle)*(1-clear);
            cloud.localPosition=new(.41f*Sin(q.t)-3.48f*clear,4.68f+.17f*Sin(1.62f*q.t),0);
            cloud.localScale=Vector3.one*(1-.51f*clear);
            sun.localPosition=new(2.96f*clear,4.71f+.47f*clear,.31f);
            sun.localRotation=Quaternion.Euler(0,0,10*Sin(q.t*2));
            Size(sun,clear);
            Size(prism,clear);
            for (int i=0;i<drops.Length;i++)
            {
                float u=Repeat(i*.61803f+1.491f*q.t,1), x=1.938f*Sin(i*4.13f);
                drops[i].localPosition=new(x-u*.41f-3.48f*clear,4.167f-3.66f*u,.596f*Sin(i));
                Size(drops[i],rain*Ease(0,.093f,u)*Ease(1,.911f,u));
            }
            for (int i=0;i<ripples.Length;i++)
            {
                float u=Repeat(i*.381f+1.11f*q.t,1);
                ripples[i].localPosition=new(2.5f*Sin(i*3.83f),.032f,1.19f*Cos(i));
                Size(ripples[i],rain*u*Ease(1,.74f,u));
            }
        };
    }
}
