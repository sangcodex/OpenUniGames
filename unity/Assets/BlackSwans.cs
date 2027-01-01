using OpenCampus.Embodiment;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

public sealed partial class Campus
{
    public const float WaterLevel=.142f;
    readonly Swan[] birds=new Swan[5];

    sealed class Swan
    {
        const int Segments=32;
        readonly Transform head,left,right;
        readonly Transform[] ripples;
        readonly Mesh neck;
        readonly Vector3[] vertices,normals;
        readonly int[] rings;
        readonly Vector2[] axes;
        readonly Vector3[] spine=new Vector3[Segments+1];
        readonly Vector3[] across=new Vector3[Segments+1];
        readonly int endA,endB;
        public float smoothed;
        public readonly Transform body;
        readonly float size;
        readonly int id;

        public Swan(PaperModel art,int index)
        {
            id=index;
            size=index<2?1:.57f;
            body=art.Part($"Swan{id}");
            // A shorter spread on the adult leaves both oar blades and the
            // west reading rail clear even on the off-centre second crossing.
            if (id < 2) body.localScale *= .94f;
            left=art.Part($"Wing{id}_-1");
            right=art.Part($"Wing{id}_1");
            head=art.Part($"Head{id}");
            ripples=new[]{art.Part($"Wave{id}_0"),art.Part($"Wave{id}_1")};
            var filter=art.Part($"Neck{id}").GetComponent<MeshFilter>();
            neck=filter.mesh;
            neck.MarkDynamic();
            vertices=neck.vertices;
            normals=new Vector3[vertices.Length];
            rings=new int[vertices.Length];
            axes=new Vector2[vertices.Length];
            for(int k=0;k<vertices.Length;k++)
            {
                var v=vertices[k];
                int layer=rings[k]=Clamp(RoundToInt((v.y-.32f)/1.16f*Segments),0,Segments);
                float f=layer/(float)Segments;
                float u=v.x-.31f-.204f*Sin(PI*2*f)-.087f*f;
                axes[k]=new Vector2(u,v.z/.834f).normalized;
                if(layer==Segments&&axes[k].x>.998f)endA=k;
                if(layer==Segments&&axes[k].x<-.998f)endB=k;
            }
            if(endA==endB)throw new System.InvalidOperationException($"Bad neck cuts on bird {id}");
            Wildlife3DReplacer.TryMount(
                body,
                "Models3D/wildlife_black_swan",
                0.62f * size,
                new Vector3(0f, 0.02f, 0f),
                new Vector3(0f, -90f, 0f),
                body,
                left,
                right,
                head,
                art.Part($"Neck{id}"));
        }

        public void Dispose() => Object.Destroy(neck);
        public bool Joined() => Vector3.Distance((vertices[endA]+vertices[endB])*.5f,head.localPosition)<.001f;

        void PoseNeck(float t,float phase,float dip,float comb)
        {
            float ease=SmoothStep(0,1,smoothed);
            for(int j=0;j<=Segments;j++)
            {
                float f=j/(float)Segments;
                float kink=.76f*(Abs(f-.47f)-.47f);
                float x=.31f+Lerp(kink,.204f*Sin(2*PI*f),ease)+.087f*f;
                float y=.32f+1.16f*f;
                float z=.058f*Sin(PI*f)+.061f*f*Sin(.61f*t+id);
                float sweep=f*f*(1.2f-.2f*f);
                var drink=V(.31f+.796f*f+.102f*Sin(2*f*PI),.32f+.347f*Sin(PI*f)-.187f*f,z*.42f);
                var tidy=V(.31f+.073f*Sin(PI*f)-.683f*sweep,.32f+.671f*Sin(PI*f*.915f)+.088f*f,-.26f*f);
                spine[j]=Vector3.Lerp(Vector3.Lerp(V(x,y+.026f*sweep*Sin(phase),z),drink,dip),tidy,comb);
            }
            for(int j=0;j<=Segments;j++)
            {
                var tangent=spine[Min(j+1,Segments)]-spine[Max(j-1,0)];
                across[j]=Vector3.Cross(tangent,Vector3.forward).normalized;
            }
            for(int i=0;i<vertices.Length;i++)
            {
                int j=rings[i];
                float r=.148f-.075f*Sqrt((float)j/Segments);
                var a=axes[i];
                var width=across[j]*a.x;
                vertices[i]=spine[j]+r*(width+Vector3.forward*(.834f*a.y));
                normals[i]=(width+Vector3.forward*a.y).normalized;
            }
            neck.vertices=vertices;
            neck.normals=normals;
            neck.RecalculateBounds();
            head.localPosition=spine[Segments];
            head.localRotation=Quaternion.Euler(8*Sin(phase),12*Sin(phase*.48f)+comb*123,-26*dip-46*comb+6*Sin(phase));
        }

        // A pair of independent bays, in local lake coordinates. Young birds
        // follow the same curve with a delay, including around the tight turns.
        Vector3 Patrol(float elapsed,out float yaw)
        {
            bool east=id==1||id==4;
            float lag=id==2?1.43f:id==3?2.63f:id==4?2.712f:0;
            float u=elapsed*(east?.446f:.367f)-lag;
            float a=u+(east?.113f:.152f)*Sin(2*u);
            float x=east?-1.042f:.714f;
            float z=east?.663f:1.751f;
            yaw=Atan2(z*Sin(a),x*Cos(a))*Rad2Deg;
            return V((east?3.382f:-2.823f)+x*Sin(a),0,(east?-.96f:-.273f)+z*Cos(a));
        }

        float DipClearance(Vector3 tip)
        {
            // Allow the lowered beak to reach water between the raised west
            // reading rail, the floating deck and the mooring in the east.
            float margin=Abs(tip.x)-1.36f;
            if(tip.x<0)
                margin=Min(margin,Min(tip.x+4.28f,Min(2.33f-tip.z,tip.z+2.94f)));
            else
                margin=Min(margin,Min(.62f-tip.z,Min(5.31f-tip.x,tip.z+2.59f-Max(0,tip.x-3.83f))));
            return SmoothStep(0,1,InverseLerp(.02f,.39f,margin));
        }

        public void Move(float elapsed,float passing,bool smooth,bool landed,float t,float dt,bool near)
        {
            float before=smoothed;
            smoothed=MoveTowards(smoothed,smooth?1:0,dt>=1?1:dt*.97f);
            if(!near&&dt<1&&before==smoothed)return;
            float phase=t*1.42f+id*2.31f;
            var pos=Patrol(elapsed,out float yaw);
            float bob=.018f*Sin(phase*1.24f);
            if(landed)
            {
                if(id==0)
                {
                    pos.x-=1.009f*passing;
                    yaw-=90*passing;
                }
                if(id==1)pos.x+=.697f*passing;
                if(id==2||id==3)pos.x=Lerp(pos.x,-3.892f,passing);
                if(id==4)pos.x=Lerp(pos.x,4.177f,passing);
            }
            else
            {
                // Keep a lane clear for the second leg and the two players' oars.
                if(id==0)
                {
                    pos.x-=1.009f*passing;
                    pos.z+=.175f*(1-passing);
                    yaw=-90*passing;
                }
                if(id==1)
                {
                    pos.x=2.88f+1.199f*passing;
                    pos.z=1.317f-1.64f*passing;
                    yaw=180-49*passing;
                }
                if(id>=2)
                {
                    pos.x=id==4?4.177f:-3.892f;
                    pos.z=id==2?-.138f:-1.554f;
                    yaw=-90;
                }
                pos.x+=.015f*Sin(phase);
                pos.z+=.054f*Cos(phase);
                if(!smooth)yaw+=Sin(phase)*17;
            }
            pos.y=WaterLevel-.014f+bob*size;
            var rot=Quaternion.Euler(3*Sin(phase),yaw,0);
            body.localRotation=Quaternion.Slerp(body.localRotation,rot,dt>=1?1:1-Exp(-dt*9));
            float behavior=Sin(.34f*t+id*5.4f);
            float comb=landed?SmoothStep(0,1,InverseLerp(.818f,.953f,behavior)):0;
            float dip=landed?SmoothStep(0,1,InverseLerp(-.76f,-.969f,behavior)):0;
            if(dip>0)dip*=DipClearance(pos+body.localRotation*V(size*1.571f));
            body.localPosition=pos;
            float wave=3.5f*Sin(phase)+19*comb;
            left.localEulerAngles=V(wave,2,-comb*17);
            right.localEulerAngles=V(-wave,0,-comb*12);
            for(int k=0;k<ripples.Length;k++)
            {
                float f=Repeat(t*.541f+k*.5f+id*.268f,1);
                var ripple=ripples[k];
                // Give each wake its own sheet even when two birds turn together.
                ripple.localPosition=V(pos.x,WaterLevel+.00308f+.00072f*(2*id+k),pos.z);
                ripple.localRotation=Quaternion.Euler(0,yaw,0);
                ripple.localScale=V((.68f+.623f*f)*size,1,(.716f+.668f*f)*size);
            }
            PoseNeck(t,phase,dip,comb);
        }
    }

    public void ReleaseWater()
    {
        foreach(var bird in birds)bird?.Dispose();
        foreach(var gore in gores)if(gore)Object.Destroy(gore);
    }
    void Lake()
    {
        var lake=Artwork(2);
        Label(lake.Part("InkRock"),Names[2],0,.644f,-.351f,.476f,Blue);
        for(int i=0;i<5;i++)
        {
            birds[i]=new Swan(lake,i);
            swans[i]=birds[i].body;
        }
        BindSkiff(lake);
    }

    float lakeElapsed, clearing;
    public void Swim(Vector3 player,int stage,int part,float t,float dt,bool paddling=false,bool lily=false)
    {
        bool near=(Sites[2]-player).sqrMagnitude<23*23;
        bool landed=stage>2;
        clearing=MoveTowards(clearing,lily||stage==2&&part>=3?1:0,dt>=1?1:dt*1.43f);
        if(!landed)lakeElapsed=0;
        else if(dt>=1)lakeElapsed=t;
        else
        {
            // A family waits together instead of passing through a stationary
            // skiff. Bobbing, neck motion and the wing beats keep their rhythm.
            float pace = 1;
            if (paddling && near)
                foreach (var bird in birds)
                    pace = Min(pace, InverseLerp(2.76f, 3.94f, Vector3.Distance(bird.body.position, player)));
            lakeElapsed += dt * pace;
        }
        for(int j=0;j<5;j++)
        {
            bool smooth=j>=2||stage>2||stage==2&&part>j+1;
            birds[j].Move(lakeElapsed,SmoothStep(0,1,clearing),smooth,landed,t,dt,near);
        }
    }
}
