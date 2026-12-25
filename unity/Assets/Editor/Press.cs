using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Explicit Blender import. Run unity run . -- -executeMethod Press.Import -cuts Lantern.</summary>
public static class Press
{
    public const string Studio="Assets/Studio";
    const string Prefabs=Studio+"/Prefabs";
    const string Library=Studio+"/Meshes";
    const string Source="Atelier/Exports";

    [StructLayout(LayoutKind.Sequential)]
    struct PulpVertex
    {
        public Vector3 point,normal;
        public Vector2 uv;
        public Color32 color;
    }

    public static string Argument(string flag)
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,flag);
        return i>=0&&i+1<args.Length?args[i+1]:null;
    }

    static string Name(BinaryReader r)
    {
        int size=r.ReadInt32();
        if(size is <0 or >256)throw new InvalidDataException("Invalid label");
        return Encoding.UTF8.GetString(r.ReadBytes(size));
    }
    static Vector3 Point(BinaryReader r) => new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

    static void ReadMesh(BinaryReader r, GameObject go, string folder)
    {
        int count=r.ReadInt32(),slots=r.ReadInt32();
        if(count is <=0 or >10000000 || slots is <=0 or >64)throw new InvalidDataException(go.name);
        var path=$"{folder}/{go.name}.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool fresh=!mesh;
        if(fresh)mesh=new Mesh{name=go.name};
        else mesh.Clear(false);
        mesh.indexFormat=count>ushort.MaxValue?IndexFormat.UInt32:IndexFormat.UInt16;
        var vertices=MemoryMarshal.Cast<byte,PulpVertex>(r.ReadBytes(count*36).AsSpan()).ToArray();
        if(vertices.Length!=count)throw new EndOfStreamException();
        // Unity stores COLOR before TEXCOORD in a stream. Use the typed channel API to
        // retain the canonical on-disk order through all supported Editor versions.
        var position=new Vector3[count];
        var normals=new Vector3[count];
        var color=new Color32[count];
        var uv=new Vector2[count];
        for(var n=0;n<count;n++)
        {
            position[n]=vertices[n].point;
            normals[n]=vertices[n].normal;
            color[n]=vertices[n].color;
            uv[n]=vertices[n].uv;
        }
        mesh.vertices=position;
        mesh.normals=normals;
        mesh.colors32=color;
        mesh.uv=uv;
        mesh.subMeshCount=slots;
        var inks=new Material[slots];
        for(int s=0;s<slots;s++)
        {
            string stock=Name(r);
            inks[s]=Stocks.Get(stock);
            int num=r.ReadInt32();
            if(num%3!=0||num<3||num>count*4)throw new InvalidDataException($"Invalid {stock} triangles in {go.name}");
            var data=r.ReadBytes(num*4);
            if(data.Length!=num*4)throw new EndOfStreamException();
            var tri=new int[num];
            Buffer.BlockCopy(data,0,tri,0,data.Length);
            mesh.SetTriangles(tri,s,false);
        }
        mesh.RecalculateBounds();
        if(fresh)AssetDatabase.CreateAsset(mesh,path);
        else EditorUtility.SetDirty(mesh);
        Attach(go,mesh,inks);
    }

    static void Attach(GameObject go,Mesh mesh,Material[] inks)
    {
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=inks;
        renderer.shadowCastingMode=inks.All(m=>m.renderQueue>=3000)?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.receiveShadows=true;
    }

    [Serializable]
    sealed class Binding
    {
        public string prefab;
        public string master;
    }

    [Serializable]
    sealed class ActiveCuts
    {
        public Binding[] cuts;
    }

    static void Process(string title,string file,bool replace)
    {
        Directory.CreateDirectory($"{Library}/{title}");
        // Keep the readers out of the scene masters. Only the selected one is loaded.
        string destination=title.StartsWith("Classmate",StringComparison.Ordinal) ? Studio+"/Resources/Readers" :
            title.EndsWith("Inlays",StringComparison.Ordinal) ? Studio+"/Resources/Inlays" : Prefabs;
        Directory.CreateDirectory(destination);
        AssetDatabase.Refresh();
        var root=new GameObject(title);
        try
        {
            var model=root.AddComponent<PaperModel>();
            model.document=title;
            using var stream=File.OpenRead(file);
            using var compressed=new GZipStream(stream,CompressionMode.Decompress);
            using var r=new BinaryReader(compressed);
            if(Encoding.ASCII.GetString(r.ReadBytes(8))!="FOLIO04\n")throw new InvalidDataException(file);
            int total=r.ReadInt32();
            var nodes=new Transform[total];
            for(int i=0;i<total;i++)
            {
                string key=Name(r);
                if(key.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new InvalidDataException(key);
                var item=new GameObject(key);
                var t=nodes[i]=item.transform;
                int parent=r.ReadInt32();
                t.SetParent(parent<0?root.transform:nodes[parent],false);
                t.localPosition=Point(r);
                t.localRotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                t.localScale=Point(r);
                string role=Name(r);
                var dimensions=Point(r);
                float rise=r.ReadSingle();
                if(role.Length>0)
                {
                    var collider=item.AddComponent<BoxCollider>();
                    collider.center=new Vector3(0,dimensions.y*.5f,0);
                    collider.size=dimensions;
                    var volume=item.AddComponent<PaperVolume>();
                    volume.purpose=Enum.Parse<PaperVolume.Use>(role);
                    volume.rise=rise;
                    collider.isTrigger=volume.IsFloor||volume.purpose==PaperVolume.Use.Water;
                }
                int link=r.ReadInt32();
                if(link<0)continue;
                if(link==i)ReadMesh(r,item,$"{Library}/{title}");
                else Attach(item,nodes[link].GetComponent<MeshFilter>().sharedMesh,nodes[link].GetComponent<MeshRenderer>().sharedMaterials);
            }
            if(title=="Grounds")Orchard.Bind(nodes);
            model.Record(nodes);
            string path=$"{destination}/{title}.prefab";
            if(replace || !File.Exists(path))
            {
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool success);
                if(!success)throw new IOException(path);
            }
            Debug.Log($"PRESS {title} {total} named parts");
        }
        finally {Object.DestroyImmediate(root);}
    }

    public static void Import()
    {
        Stocks.Ensure(false);
        var filter=Argument("-cuts")?.Split(',');
        bool replace=Environment.GetCommandLineArgs().Contains("-replaceCuts");
        if(replace && filter==null)throw new ArgumentException("Select the Blender masters to rebind explicitly.");
        // Changing the master document leaves prefab IDs, scene links and older masters intact.
        var manifest=JsonUtility.FromJson<ActiveCuts>(File.ReadAllText("Atelier/ActiveCuts.json"));
        var aliases=manifest.cuts.ToDictionary(c=>c.prefab,c=>c.master);
        var chosen=filter??Directory.GetFiles(Source,"*.folio")
            .Select(Path.GetFileNameWithoutExtension).Except(aliases.Values).ToArray();
        foreach(string name in chosen.Distinct().OrderBy(x=>x=="Grounds").ThenBy(x=>x))
        {
            string master=aliases.TryGetValue(name,out string alias)?alias:name;
            if(aliases.ContainsValue(name))
                throw new ArgumentException("Select the public prefab name for "+master);
            if(name!=Path.GetFileName(name)||master!=Path.GetFileName(master))
                throw new ArgumentException("Use a document name, without a folder");
            string path=$"{Source}/{master}.folio";
            if(!File.Exists(path))throw new FileNotFoundException(path);
            Process(name,path,replace);
        }
        RegisterCase();
        AssetDatabase.SaveAssets();
        if (!Environment.GetCommandLineArgs().Contains("-meshesOnly")) Place();
    }

    static void RegisterCase()
    {
        const string path="Assets/Resources/PaperCase.asset";
        var caseFile=AssetDatabase.LoadAssetAtPath<PaperCase>(path);
        bool fresh=!caseFile;
        if(fresh)caseFile=ScriptableObject.CreateInstance<PaperCase>();
        bool changed=false;
        void Assign(ref PaperModel slot,string key)
        {
            if(slot)return;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{key}.prefab");
            if(!model)return;
            slot=model.GetComponent<PaperModel>();
            changed=true;
        }
        Assign(ref caseFile.cats,"PaperCats");
        Assign(ref caseFile.evening,"EveningCats");
        Assign(ref caseFile.student,"Student");
        Assign(ref caseFile.tools,"CatTools");
        Assign(ref caseFile.city,"LetterCity");
        if(fresh)
        {
            if(changed)AssetDatabase.CreateAsset(caseFile,path);
            else Object.DestroyImmediate(caseFile);
        }
        else if(changed)EditorUtility.SetDirty(caseFile);
    }

    static bool PlaceOnce(Scene scene,string name,string source,Vector3 pos)
    {
        if(scene.GetRootGameObjects().Any(t=>t.name==name))return false;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{source}.prefab");
        if(!prefab)return false;
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        instance.name=name;
        instance.transform.position=pos;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return true;
    }

    // Opt-in, after making a restorable backup. Never called by a player build.
    static bool MoveKnownRoots(Scene scene,CampusAtlas next)
    {
        if(next.edition is not (3 or 4))throw new InvalidOperationException("Unrecognised authoring plan");
        var old=CampusAtlas.Second;
        if(Environment.GetCommandLineArgs().Contains("-refineKnownRoots"))
        {
            old=JsonUtility.FromJson<CampusAtlas>(File.ReadAllText("Atelier/LocationChanges.json"));
            old.site??=Array.Empty<CampusAtlas.Site>();
        }
        var roots=scene.GetRootGameObjects();
        var changes=old.site.Concat(old.support)
            .Join(next.site.Concat(next.support),a=>a.id,b=>b.id,(a,b)=>(a,b))
            .Select(q=>(root:roots.SingleOrDefault(r=>r.name==q.a.id),from:q.a.origin,to:q.b.origin))
            .Where(q=>q.root&&(q.root.transform.position-q.to).sqrMagnitude>.000001f)
            .ToArray();
        foreach(var c in changes)
        {
            if((c.root.transform.position-c.from).sqrMagnitude>.000001f)
                throw new InvalidOperationException("Keep hand-placed root "+c.root.name+". Match the atlas before migrating.");
        }
        foreach(var c in changes)
        {
            c.root.transform.position=c.to;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c.root.transform);
            Debug.Log("MOVED "+c.root.name+" "+c.from+" to "+c.to);
        }
        if(changes.Length==0)return false;
        EditorSceneManager.MarkSceneDirty(scene);
        return true;
    }

    [MenuItem("Foldbook/Art/Place missing campus instances")]
    public static void Place()
    {
        var scene=SceneManager.GetSceneByPath(Bind.CampusPath);
        bool extra=!scene.isLoaded;
        if(extra)scene=EditorSceneManager.OpenScene(Bind.CampusPath,OpenSceneMode.Additive);
        if(scene.isDirty)throw new InvalidOperationException("Save the active campus first.");
        bool changed=false;
        try
        {
            var atlas=CampusAtlas.Current;
            if(Environment.GetCommandLineArgs().Contains("-moveFromEditionTwo")||Environment.GetCommandLineArgs().Contains("-refineKnownRoots"))
                changed|=MoveKnownRoots(scene,atlas);
            changed|=PlaceOnce(scene,"First post • 1911","Lantern",new Vector3(-3.82f,0,-2.94f));
            changed|=PlaceOnce(scene,"Gutters and paths","Grounds",Vector3.zero);
            foreach(var site in atlas.site.Concat(atlas.support))
                changed|=PlaceOnce(scene,site.id,site.id,site.origin);
            if(!scene.GetRootGameObjects().Any(t=>t.name=="West window"))
            {
                var lamp=new GameObject("West window");
                SceneManager.MoveGameObjectToScene(lamp,scene);
                var sun=lamp.AddComponent<Light>();
                sun.type=LightType.Directional;
                sun.transform.rotation=Quaternion.Euler(47,51,0);
                sun.transform.position=new Vector3(-8,12,7);
                sun.color=Paper.Dye("fff0d0");
                sun.intensity=1.16f;
                sun.shadows=LightShadows.Soft;
                sun.shadowStrength=.86f;
                sun.shadowBias=.026f;
                sun.shadowNormalBias=.18f;
                changed=true;
            }
            if(Environment.GetCommandLineArgs().Contains("-gradeLight"))
            {
                var sun=scene.GetRootGameObjects().First(t=>t.name=="West window").GetComponent<Light>();
                sun.transform.rotation=Quaternion.Euler(47,51,0);
                sun.shadowStrength=.72f;
                sun.color=Paper.Dye("fff0de");
                sun.intensity=1.07f;
                sun.shadowBias=.022f;
                sun.shadowNormalBias=.141f;
                EditorSceneManager.MarkSceneDirty(scene);
                changed=true;
            }
            if(changed && !EditorSceneManager.SaveScene(scene))throw new IOException(Bind.CampusPath);
        }
        finally { if(extra) EditorSceneManager.CloseScene(scene,true); }
    }
}
