using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

public sealed partial class Campus
{
    readonly Transform[] coversOfName=new Transform[5];
    readonly Transform[,] jointPaper=new Transform[2,6];
    readonly Transform[] bars=new Transform[2], lids=new Transform[2];
    float flight;
    readonly System.Collections.Generic.Dictionary<Material,Material> flyleaves=new();

    void Passage(Transform fold)
    {
        if(!fold.TryGetComponent<MeshRenderer>(out var part))return;
        var packs=part.sharedMaterials;
        var shader=Resources.Load<Shader>("Passage");
        for(int i=0;i<packs.Length;i++)
        {
            var source=packs[i];
            if(source.shader.name!="Foldbook/Fibres")continue;
            if(!flyleaves.TryGetValue(source,out var panel))
            {
                panel=new Material(shader){name=source.name+" lintel"};
                panel.CopyPropertiesFromMaterial(source);
                panel.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest+18;
                flyleaves.Add(source,panel);
            }
            packs[i]=panel;
        }
        part.sharedMaterials=packs;
    }

    public void ReleaseGate()
    {
        foreach(var material in flyleaves.Values)Object.Destroy(material);
        flyleaves.Clear();
    }

    void Gate()
    {
        var entry=Artwork(0);
        gate=entry.transform;
        shutters=entry.Part("RightPass");
        Passage(shutters);
        for(int i=0;i<6;i++)
        {
            inscription[i]=entry.Part($"Hand{i}");
            if(i>0)coversOfName[i-1]=entry.Part($"Reveal{i}");
        }
        for(int i=0;i<2;i++)
        {
            string key=i==0?"West":"East";
            wings[i]=entry.Part(key+"Wing");
            Passage(wings[i]);
            bars[i]=entry.Part("Barrier"+key);
            lids[i]=entry.Part(key+"Hood");
            for(int j=0;j<6;j++)jointPaper[i,j]=entry.Part($"{key}Gusset{j}");
        }
    }

    public void RaiseGate(bool open,Vector3 player,float dt,float spring=0)
    {
        flight=MoveTowards(flight,open?1:0,dt>=1?1:.491f*dt);
        for(int i=0;i<2;i++)
        {
            int direction=i*2-1;
            float u=InverseLerp(.052f*i,.793f+.069f*i,flight);
            float angle=30.75f*(1-SmoothStep(0,1,u))-1.31f*Sin(PI*3*u)*u*(1-u)*2+spring;
            wings[i].localEulerAngles=V(0,0,-direction*angle);
            for(int j=0;j<6;j++)
            {
                var score=jointPaper[i,j];
                score.localEulerAngles=V(0,0,-direction*(angle*j/6-.61f));
            }
            float lift=SmoothStep(0,1,InverseLerp(.434f,.94f,flight));
            bars[i].localEulerAngles=V(0,0,-direction*lift*85);
            Vector3 q=player-lids[i].parent.position;
            float cut=InverseLerp(2.43f,.753f,Max(Abs(q.x),Abs(q.z)));
            var flip=Quaternion.Euler(106*cut,0,0);
            lids[i].localRotation=Quaternion.Slerp(lids[i].localRotation,flip,1-Exp(-dt*9));
        }
        for(int i=0;i<5;i++)
        {
            float f=SmoothStep(0,1,InverseLerp(.147f+i*.105f,.542f+i*.105f,flight));
            coversOfName[i].localEulerAngles=V(178.52f*f);
        }
    }
}
