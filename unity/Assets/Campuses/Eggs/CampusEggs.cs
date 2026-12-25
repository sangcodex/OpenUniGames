using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// These inserts do not register volumes, consume input or write to the visit archive.
// All positions used by the animation are local to a single, removable Blender root.
internal sealed partial class CampusEggs
{
    [Serializable] internal sealed class ListFile { public Choice[] items; }
    [Serializable] internal sealed class Choice { public string id, campus, site, title, hint; public bool enabled; }
    internal static ListFile Read()
    {
        var file=Resources.Load<TextAsset>("CampusEggs");
        return file ? JsonUtility.FromJson<ListFile>(file.text) : null;
    }

    internal static CampusEggs Bind(string campus, Transform garden, PaperModel halls, PaperModel prefab = null)
    {
        if (campus is not ("GdufeGz" or "GdufeFs" or "ScutDxc" or "ScutGzic")) return null;
        var choices=Read()?.items;
        if (choices==null || !Array.Exists(choices,x=>x!=null && x.campus==campus && x.enabled)) return null;
        if (!prefab) return null;
        var model=UnityEngine.Object.Instantiate(prefab,garden,false);
        Fit(model,campus,garden.GetComponent<PaperModel>(),halls);
        return new CampusEggs(model,campus,choices);
    }

    internal static void Fit(PaperModel model,string campus,PaperModel site,PaperModel halls)
    {
        // Keep the original walking pivot at the centre of Wenya Square. On the
        // fountain edition inset the medallion in the pavement by the southeast entry.
        if (campus=="ScutDxc")
        {
            if (site && site.Find("WenyaFountain",out _))
            {
                var plate=model.Part("DialPlate");
                plate.localPosition=new Vector3(6.84f,.057f,-3.95f);
                plate.localScale=Vector3.one*.53f;
            }
            // Clear the Renhou south facade pilasters (z = 82.189) so the shadow screen never clips.
            if (model.Find("U5",out var theatre) && theatre.localPosition.z>82.15f)
                theatre.localPosition=new Vector3(theatre.localPosition.x,theatre.localPosition.y,82.08f);
        }
        if (campus!="ScutGzic" || !halls) return;
        // The stairwell, the original arcade and the dev facade have different
        // openings. Match the diameter, setback and centre of the two shutters.
        void FitWindows(float x,float y,float z,float radius)
        {
            for (int i=0;i<2;i++)
            {
                var frame=model.Part("Oculus"+i);
                frame.localPosition=new Vector3(i==0 ? -x : x,y,z);
                frame.localScale=Vector3.one*(radius/1.439f);
            }
        }
        if (halls.Find("Plateau_D3_4",out var landing))
            FitWindows(9.96f,landing.position.y+1.76f,9.714f,2.02f);
        else if (halls.Find("Upper_D3",out var upper) && upper.TryGetComponent<MeshFilter>(out var wall)
            && wall.sharedMesh && wall.sharedMesh.bounds.min.y>3)
            FitWindows(9.66f,10.158f,9.69f,2.53f);
    }

    // Only walking frames advance time. Initialisation uses dt=0.
    internal void Step(Vector3 foot, Vector3 delta, float jump, bool riding, bool night, float dt)
    {
        float elapsed=Clamp(dt,0,.1f);
        delta.y=0;
        float speed=elapsed<=0 ? 0 : delta.magnitude/elapsed;
        foreach (var cut in active)
            cut.Update(foot,speed,jump,riding,night,elapsed);
    }

    readonly List<Cut> active=new(5);
    internal CampusEggs(PaperModel model,string campus,Choice[] choices)
    {
        foreach (Transform root in model.transform) root.gameObject.SetActive(false);
        foreach (var item in choices)
        {
            if (item==null || item.campus!=campus || !item.enabled) continue;
            var cut=new Cut(model,item.id);
            cut.animate=item.id switch
            {
                "G1"=>Kapok(cut), "G2"=>Skater(cut), "G3"=>Fortune(cut), "G4"=>Clock(cut), "G5"=>Caps(cut),
                "F1"=>Lion(cut), "F2"=>ButterflyGarden(cut), "F3"=>Lotus(cut), "F4"=>Courier(cut), "F5"=>Shower(cut),
                "U1"=>Gears(cut), "U2"=>Keys(cut), "U3"=>Windsocks(cut), "U4"=>Ducks(cut), "U5"=>ShadowTheatre(cut),
                "I1"=>Windows(cut), "I2"=>Planets(cut), "I3"=>Maker(cut), "I4"=>Shuttle(cut), "I5"=>Whale(cut),
                _=>throw new FormatException("Unknown campus egg "+item.id)
            };
            active.Add(cut);
        }
    }

    sealed class Cut
    {
        readonly PaperModel model;
        readonly Transform root;
        internal Action<Cue> animate;
        float time, rest;
        bool jumped;
        internal Transform Part(string name) => model.Part(name);
        internal Transform[] Parts(string prefix,int count)
        {
            var result=new Transform[count];
            for (int i=0;i<count;i++) result[i]=model.Part(prefix+i);
            return result;
        }
        internal Cut(PaperModel model,string id)
        {
            this.model=model;
            root=model.Part(id);
        }
        internal void Update(Vector3 foot,float speed,float jump,bool riding,bool night,float dt)
        {
            var p=root.InverseTransformPoint(foot);
            // Sleep whole assemblies, including renderers and linked petals, at a distance.
            bool wasVisible=root.gameObject.activeSelf;
            bool visible=p.sqrMagnitude<(wasVisible ? 46*46 : 42*42);
            if (visible!=wasVisible) root.gameObject.SetActive(visible);
            if (!visible)
            {
                // A fast travel can skip the usual walk out of the trigger. Finish
                // any transients once, offscreen, so the next visit can start fresh.
                if (wasVisible) animate(new Cue(p,time,6,0,0,false,false,false));
                rest=0;
                jumped=false;
                return;
            }
            time+=dt;
            bool ground=!riding && p.y<2 && p.y>-.5f;
            rest=ground && speed<.09f && jump<=0 ? rest+dt : 0;
            animate(new Cue(p,time,dt,speed,rest,ground,ground && jump>0 && !jumped,night));
            jumped=jump>0;
        }
    }

    readonly struct Cue
    {
        internal readonly Vector3 p;
        internal readonly float t,dt,speed,still;
        internal readonly bool walking,leap,night;
        internal Cue(Vector3 p,float t,float dt,float speed,float still,bool walking,bool leap,bool night)
        {
            this.p=p; this.t=t; this.dt=dt; this.speed=speed; this.still=still;
            this.walking=walking; this.leap=leap; this.night=night;
        }
        internal bool Near(float radius,float x=0,float z=0) => walking &&
            (p.x-x)*(p.x-x)+(p.z-z)*(p.z-z)<radius*radius;
    }

    const float Tau=2*PI;
    static float Ease(float from,float to,float value) => SmoothStep(0,1,InverseLerp(from,to,value));
    static void Show(Transform part,bool show)
    {
        if (part.gameObject.activeSelf!=show) part.gameObject.SetActive(show);
    }
    static void Size(Transform part,float size)
    {
        Show(part,size>.001f);
        if (size>.001f) part.localScale=Vector3.one*size;
    }
}
