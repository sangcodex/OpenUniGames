using System;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class CampusEggs
{
    static Action<Cue> Gears(Cut c)
    {
        var wheels=c.Parts("Gear",5); var dial=c.Part("DialHand");
        float[] ratio={1,-2,-1.5f,-1.5f,-2};
        float[] offset={0,15,11.25f,11.25f,15};
        float last=0, drive=0; bool engaged=false;
        return q=>
        {
            // No autonomous spin. Walking the other way reverses the train.
            float angle=Atan2(q.p.x,q.p.z)*Rad2Deg;
            bool onRing=q.Near(11.27f) && !q.Near(1.62f);
            if (onRing && engaged && q.speed>.01f && q.dt>0)
            {
                float turn=DeltaAngle(last,angle);
                if (Abs(turn)<42) drive=Repeat(drive+turn,720);
            }
            last=angle; engaged=onRing;
            for (int i=0;i<wheels.Length;i++)
                wheels[i].localRotation=Quaternion.Euler(0,offset[i]+ratio[i]*drive,0);
            dial.localRotation=Quaternion.Euler(0,drive,0);
        };
    }

    static Action<Cue> Keys(Cut c)
    {
        var strikes=c.Parts("Strike",14); var notes=c.Parts("Quaver",14);
        var age=new float[notes.Length]; Array.Fill(age,2);
        int previous=-1;
        return q=>
        {
            int key=q.walking && Abs(q.p.z)<1.09f && Abs(q.p.x)<4.55f ? FloorToInt(q.p.x/.65f+7) : -1;
            if ((uint)key<notes.Length && key!=previous) age[key]=0;
            previous=key;
            for (int i=0;i<notes.Length;i++)
            {
                age[i]=Min(2,age[i]+q.dt);
                float u=age[i]/1.67f;
                Show(strikes[i],key==i || u<.36f);
                if (u>=1) { Show(notes[i],false); continue; }
                notes[i].localPosition=new((i-6.5f)*.65f+.129f*Sin(7*u+i),.24f+2.25f*u,.4f+.56f*u);
                notes[i].localRotation=Quaternion.Euler(0,26*Sin(i+u*5),15*Sin(6*u+i));
                Size(notes[i],Ease(0,.13f,u)*Ease(1,.68f,u));
            }
        };
    }

    static Action<Cue> Windsocks(Cut c)
    {
        var rods=c.Parts("Kite",2);var carp=c.Parts("Koi",2);var tails=c.Parts("Tail",2);
        float breeze=0;
        return q=>
        {
            bool under=q.Near(4.23f);
            breeze=MoveTowards(breeze,under ? .69f+.31f*Clamp01(q.speed/4) : 0,q.dt*1.24f);
            for (int i=0;i<2;i++)
            {
                int sign=i==0 ? 1 : -1;
                float t=3.74f*q.t+1.49f*i;
                rods[i].localRotation=Quaternion.Euler(9*Sin(.57f*t),0,sign*(2+5*breeze)*Cos(.66f*t));
                carp[i].localRotation=Quaternion.Euler(5*Sin(t),180*i+sign*(15+12*Sin(.37f*t)),
                    Lerp(-65,-5,breeze)+6*Sin(t));
                tails[i].localRotation=Quaternion.Euler(6*Sin(t),26*Cos(1.49f*t),14*Sin(t-.8f));
            }
        };
    }

    static Action<Cue> Ducks(Cut c)
    {
        var ducks=c.Parts("Duck",5); var wake=c.Parts("Wake",5);
        float leader=0, yaw=0;
        return q=>
        {
            bool bank=q.walking && q.p.x>3.71f && q.p.x<12.48f && Abs(q.p.z)<10;
            float target=bank ? Clamp(q.p.z,-4.42f,4.42f) : 3.74f*Sin(q.t*.74f);
            float before=leader;
            leader=MoveTowards(leader,target,2.78f*q.dt);
            float turn=Abs(target-leader)<.06f ? (bank ? -90 : yaw) : leader>before ? -180 : 0;
            yaw=MoveTowardsAngle(yaw,turn,267*q.dt);
            for (int i=0;i<ducks.Length;i++)
            {
                // Each swimmer has an independent lane. The little ones trail behind on a turn.
                float lag=i*.456f, u=2.6f*q.t-i*1.17f;
                float z=leader+lag*Cos(yaw*Deg2Rad)+.126f*Sin(u);
                float x=3.053f-i*1.493f+.126f*Cos(u);
                ducks[i].localPosition=new(x,.109f+.032f*Cos(u),z);
                ducks[i].localRotation=Quaternion.Euler(5*Sin(u),yaw+7*Cos(u),6*Sin(u*.84f));
                float size=i==0 ? 1.21f : .828f-i*.046f;
                ducks[i].localScale=Vector3.one*size;
                wake[i].localPosition=new(x,.011f,z);
                wake[i].localRotation=Quaternion.Euler(0,yaw,0);
                wake[i].localScale=Vector3.one*size*(1+.104f*Sin(u*2));
            }
        };
    }

    static Action<Cue> ShadowTheatre(Cut c)
    {
        Transform scene=c.Part("ShadowPlay"), bird=c.Part("Heron"), crab=c.Part("Crab");
        Transform left=c.Part("Claw-1"), right=c.Part("Claw1");
        float open=0;
        return q=>
        {
            open=MoveTowards(open,q.night && q.p.z<.4f && q.Near(12.4f) ? 1 : 0,1.1f*q.dt);
            float height=Ease(0,1,open);
            Show(scene,height>.002f);
            if (height<=.002f) return;
            scene.localScale=new(1,height,1);
            scene.localPosition=new(0,2.844f-1.037f*height,-.04f);
            float a=q.t*2.67f;
            float peck=Pow(.5f+.5f*Sin(a),3);
            bird.localRotation=Quaternion.Euler(0,0,6-61*peck);
            crab.localPosition=new(.653f+.24f*Sin(a-.77f),-.46f+.034f*Cos(4*a),-.091f);
            left.localRotation=Quaternion.Euler(0,0,-11+31*Cos(a*2));
            right.localRotation=Quaternion.Euler(0,0,13-29*Sin(a*2));
        };
    }
}
