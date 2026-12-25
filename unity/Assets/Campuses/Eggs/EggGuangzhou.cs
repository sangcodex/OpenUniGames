using System;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class CampusEggs
{
    static Action<Cue> Kapok(Cut c)
    {
        var flakes=c.Parts("Petals",19);
        var flowers=c.Parts("Bloom",6);
        float lift=0,angle=0;
        return q=>
        {
            bool lane=q.walking && Abs(q.p.x)<4.66f && Abs(q.p.z)<10;
            float gust=lane ? InverseLerp(.08f,4.2f,q.speed) : 0;
            lift=MoveTowards(lift,gust,q.dt*(gust>lift ? 1.9f : .39f));
            angle=Repeat(angle+q.dt*lift*1.65f,Tau);
            for (int i=0;i<flakes.Length+flowers.Length;i++)
            {
                bool bloom=i>=flakes.Length;
                Transform part=bloom ? flowers[i-flakes.Length] : flakes[i];
                float seed=i*2.39996f, a=angle+seed;
                float u=Repeat(i*.618f+.028f*q.t,1);
                float home=(i%2==0 ? 1 : -1)*(2.04f+.96f*Abs(Sin(seed)));
                float air=lift*(.37f+.63f*Abs(Cos(seed+.87f*q.t)));
                float z=-6.7f+13.4f*Repeat(.394f*i+.13f,1);
                part.localPosition=new Vector3(Lerp(home,2.73f*Cos(a),lift),
                    (bloom?.085f:.204f)+3.36f*air, z+1.84f*lift*Sin(a));
                part.localRotation=Quaternion.Euler(air*(55+249*u),seed*124+angle*83,air*97*Sin(a));
                float size=.72f+.24f*Sin(seed)+.28f*lift;
                Size(part,(bloom?1:Ease(0,.27f,lift))*size);
            }
        };
    }

    static Action<Cue> Skater(Cut c)
    {
        Transform board=c.Part("Trucks"), rider=c.Part("HarGow");
        var flash=c.Parts("Trick",5);
        float flight=2, dodge=0;
        return q=>
        {
            if (q.leap && Abs(q.p.x)<8.5f && Abs(q.p.z)<6) flight=0;
            flight=Min(2,flight+q.dt);
            float u=Clamp01((flight-.1f)/.89f), arc=4*u*(1-u);
            float angle=q.t*1.09f;
            float x=2.78f*Sin(angle);
            // A roller on the flat patch; the raised ends of the park start at |x|=3.665.
            float track=1.3f+.37f*Cos(angle);
            // A gentle sidestep along the skate lane keeps the board out of the visitor's feet.
            float away=q.Near(2.27f,x,track) ? (q.p.z<track ? 1.56f : -1.56f) : 0;
            if (away*dodge<0 && Abs(q.p.z-track)<.62f) away=-away;
            dodge=MoveTowards(dodge,away,5.87f*q.dt);
            board.localPosition=new Vector3(x,.067f+1.75f*arc,track+dodge);
            board.localRotation=Quaternion.Euler(0,12*Sin(angle)+27*Sin(Tau*u),
                3*Cos(angle)+arc*33*Cos(PI*u));
            rider.localRotation=Quaternion.Euler(5*Cos(angle),0,-7*Sin(angle)+8*arc);
            rider.localPosition=Vector3.up*(.46f+.025f*Sin(q.t*9)-.079f*Sin(PI*Clamp01(flight/.13f)));
            for (int i=0;i<flash.Length;i++)
            {
                float a=(i+.2f)*PI/4.4f;
                flash[i].localPosition=new Vector3(x+1.41f*Cos(a),board.localPosition.y+.91f+1.146f*Sin(a),track+dodge-.14f);
                flash[i].localRotation=Quaternion.Euler(0,0,q.t*96+i*34);
                Size(flash[i],arc*(.86f+.24f*Sin(q.t*17+i)));
            }
        };
    }

    static Action<Cue> Fortune(Cut c)
    {
        var coins=c.Parts("Cash",13);
        var tails=c.Parts("Foam",13);
        float active=0,run=0;
        return q=>
        {
            bool visit=q.walking && q.p.z<.36f && q.p.z>-6.3f && Abs(q.p.x)<6.6f;
            active=MoveTowards(active,visit && q.still>.94f ? 1 : 0,q.dt*1.74f);
            if (active<=0 && run<0) return;
            run=active<=0 ? -1 : Repeat(run+q.dt*.39f,1);
            for (int i=0;i<coins.Length;i++)
            {
                float u=Repeat(run+i*.38197f,1),a=i*3.8f+u*Tau;
                // Follow the three receding steps of the source cascade.
                float y=.31f+4.22f*u;
                float depth=-.58f+1.19f*(Ease(1.52f,2.24f,y)+Ease(2.77f,3.44f,y));
                var pos=new Vector3((i-6)*.705f-.29f+.12f*Sin(a),y,depth);
                float s=active*Ease(0,.14f,u)*Ease(1,.83f,u)*(.91f+.216f*Cos(i));
                coins[i].localPosition=pos;
                coins[i].localRotation=Quaternion.Euler(9*Cos(a),a*57.3f+18*Sin(a*2),35*Sin(a));
                tails[i].localPosition=pos-Vector3.up*.247f;
                Size(coins[i],s); Size(tails[i],s);
            }
        };
    }

    static Action<Cue> Clock(Cut c)
    {
        var pendulum=c.Part("Pendulum"); var bird=c.Part("Cuckoo");
        Transform left=c.Part("Wing-1"), right=c.Part("Wing1");
        float arrive=0;
        return q=>
        {
            pendulum.localRotation=Quaternion.Euler(0,0,24*Sin(q.t*PI));
            bool north=q.Near(10,0,-4) && q.p.z< -2.01f;
            arrive=north ? Repeat(arrive+q.dt,5.8f) : Max(0,Min(.86f,arrive)-q.dt*2);
            float open=Ease(.17f,.95f,arrive)*Ease(4.9f,4.14f,arrive);
            float bow=Pow(Max(0,Sin((arrive-1)*PI*1.76f)),3);
            float wing=open*(19+30*Sin(arrive*11));
            bird.localPosition=new(0,4.394f,-2.32f-.59f*open);
            bird.localRotation=Quaternion.Euler(-19*bow,Clamp(-q.p.x*4,-24,24),4*Sin(4*q.t));
            Size(bird,open);
            left.localRotation=Quaternion.Euler(0,0,-wing);
            right.localRotation=Quaternion.Euler(0,0,wing);
        };
    }

    static Action<Cue> Caps(Cut c)
    {
        var caps=c.Parts("Cap",9); var curls=c.Parts("Curls",14);
        float age=6; bool ready=true;
        return q=>
        {
            if (!q.Near(4.35f)) ready=true;
            if (ready && q.Near(2.08f) && q.dt>0) { age=0; ready=false; }
            age=Min(6,age+q.dt);
            for (int i=0;i<caps.Length;i++)
            {
                float u=Clamp01((age-.085f*(i*5%9))/2.45f),a=i*Tau/9+.32f*u;
                float arc=4*u*(1-u), r=2.4f+1.83f*u;
                caps[i].localPosition=new(r*Cos(a),.51f+arc*(3.19f+1.31f*Sin(i*5)),r*Sin(a));
                caps[i].localRotation=Quaternion.Euler(32*Sin(a)+u*360,45+i*84+260*u,arc*26*Cos(a));
                Size(caps[i],Ease(0,.12f,u)*Ease(1,.81f,u));
            }
            for (int i=0;i<curls.Length;i++)
            {
                float u=Clamp01((age-.062f*i)/3.74f),a=i*2.4f+u;
                float r=1.81f+u*2.18f;
                curls[i].localPosition=new(r*Cos(a),1.6f+3.78f*Sin(PI*Pow(u,.63f)),r*Sin(a));
                curls[i].localRotation=Quaternion.Euler(310*u,190*u+i*57,970*u);
                Size(curls[i],Ease(0,.14f,u)*Ease(1,.76f,u));
            }
        };
    }
}
