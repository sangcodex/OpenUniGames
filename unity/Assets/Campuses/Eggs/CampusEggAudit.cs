#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using Choice = CampusEggs.Choice;

// Exercise the actual cut sheets even on branches where a campus is not installed yet.
// Only preview scenes are opened. No edits, profile or scene switches in the editor.
public static class CampusEggAudit
{
    static void Need(bool ok,string why)
    {
        if (!ok) throw new InvalidDataException("Campus eggs / "+why);
    }

    [MenuItem("Foldbook/Verify/Campus eggs")]
    public static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run outside Play mode");
        var items=CampusEggs.Read()?.items;
        Need(items?.Length==20 && items.All(x=>x!=null && !string.IsNullOrWhiteSpace(x.title)
            && !string.IsNullOrWhiteSpace(x.hint) && !string.IsNullOrWhiteSpace(x.site)),"manifest");
        Need(items.Select(x=>x.id).Distinct().Count()==20,"duplicate id");
        Need(CampusEggs.Bind("Xiasha",null,null)==null,"unrelated campus");
        int routes=0;
        foreach (var campus in new[]{"GdufeGz","GdufeFs","ScutDxc","ScutGzic"})
        {
            var group=items.Where(x=>x.campus==campus).ToArray();
            Need(group.Length==5 && group.Select(x=>x.site).Distinct().Count()==5,campus+" / sites");
            var prefab=AssetDatabase.LoadAssetAtPath<PaperModel>("Assets/Studio/Prefabs/"+campus+"EggInlays.prefab");
            Need(prefab && prefab.document==campus+"EggInlays",campus+" / model");
            Need(File.Exists("Atelier/Models/"+prefab.document+".blend") &&
                 File.Exists("Atelier/Exports/"+prefab.document+".folio"),campus+" / editable source");
            CheckMesh(prefab,group);
            bool installed=CampusDoor.Scenes.Contains(campus);
            var scene=installed ? EditorSceneManager.OpenPreviewScene("Assets/Scenes/"+campus+".unity")
                                : EditorSceneManager.NewPreviewScene();
            try
            {
                CampusVisit visit=null;
                CampusSheet sheet=null;
                CampusTrail trail=null;
                if (installed)
                {
                    visit=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CampusVisit>()).Single();
                    sheet=CampusSheet.Read(campus);
                    var walk=CampusWalk.Read();
                    var floors=new[]{visit.gardens,visit.halls}.SelectMany(m=>m.GetComponentsInChildren<PaperVolume>());
                    trail=new CampusTrail(sheet,walk,new Footprints(walk.RouteRadius,floors),sheet.Start);
                    Need(visit.eggsModel==prefab,campus+" / scene binding");
                    var bound=CampusEggs.Bind(campus,visit.gardens.transform,visit.halls,visit.eggsModel);
                    Need((bound!=null)==group.Any(x=>x.enabled),campus+" / switches");
                    bound?.Step(sheet.Start,Vector3.zero,0,false,false,0);
                }
                foreach (var item in group)
                {
                    var foot=Mark(item.id);
                    if (installed)
                    {
                        Walk(trail,sheet.sites.Single(s=>s.id==item.site).Door,item.id+" / landmark");
                        foot=Walk(trail,foot,item.id+" / trigger");
                        if (item.id=="U2")
                        {
                            // A post or bicycle rack should never make a white key unreachable.
                            var origin=prefab.Part("U2").position;
                            for (int key=0;key<14;key++)
                                Walk(trail,origin+Vector3.right*((key-6.5f)*.65f),"U2 / key "+key);
                        }
                        routes++;
                    }
                    // Exercise every mechanism independently, including disabled choices.
                    var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject,scene);
                    var model=root.GetComponent<PaperModel>();
                    if (installed) CampusEggs.Fit(model,campus,visit.gardens,visit.halls);
                    foreach (var x in group) x.enabled=x==item;
                    var eggs=new CampusEggs(model,campus,group);
                    eggs.Step(foot,Vector3.zero,0,false,false,0);
                    Need(group.All(x=>model.Part(x.id).gameObject.activeSelf==x.enabled),item.id+" / isolation");
                    Exercise(eggs,model,item.id,foot);
                    eggs.Step(foot+Vector3.right*200,Vector3.zero,0,false,false,.02f);
                    for(int tick=0;tick<130;tick++) eggs.Step(foot,Vector3.zero,0,true,true,1f/60);
                    string hidden=item.id switch {
                        "G2"=>"Trick0", "G3"=>"Cash0", "G4"=>"Cuckoo", "G5"=>"Cap0",
                        "F1"=>"Lettuce", "F4"=>"WingMail", "F5"=>"Prism", "U2"=>"Quaver7",
                        "U5"=>"ShadowPlay", "I1"=>"Shutter0", "I2"=>"SkyBay1", "I4"=>"Shuttle",
                        "I5"=>"SkyWhale", _=>null
                    };
                    if (hidden!=null) Need(!model.Part(hidden).gameObject.activeInHierarchy,item.id+" / riding");
                    UnityEngine.Object.DestroyImmediate(root);
                    Debug.Log($"CAMPUS EGG {item.id} motion OK, "+(installed?"walked to "+foot:"campus not installed"));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log($"CAMPUS EGGS verified {items.Length} mechanisms, {routes} routes on installed campuses");
    }

    static void CheckMesh(PaperModel model,Choice[] group)
    {
        Need(model.GetComponentsInChildren<Collider>(true).Length==0 &&
            model.GetComponentsInChildren<PaperVolume>(true).Length==0,model.document+" / collision");
        Need(model.transform.childCount==5 && model.Parts.All(t=>t && model.Part(t.name)==t),model.document+" / hinges");
        foreach (var item in group)
        {
            var meshes=model.Part(item.id).GetComponentsInChildren<MeshFilter>(true);
            Need(meshes.Length>0,item.id+" / empty");
            foreach (var mesh in meshes)
            {
                var geo=mesh.sharedMesh;
                var mats=mesh.GetComponent<MeshRenderer>().sharedMaterials;
                Need(geo && geo.vertexCount>0 && mats.Length==geo.subMeshCount && mats.All(m=>m && m.shader),
                    item.id+" / materials "+mesh.name);
            }
        }
    }

    static Vector3 Walk(CampusTrail trail,Vector3 destination,string id)
    {
        Need(trail.Top(destination,out var point),id+" blocked at "+destination);
        Need(trail.Aim(point),id+" unreachable from "+trail.Position);
        for (int i=0;i<10000 && trail.Moving;i++) trail.Step(Vector3.zero,.17f);
        Need(!trail.Moving && Vector3.Distance(trail.Position,point)<.04f,id+" stopped at "+trail.Position);
        return trail.Position;
    }

    static Vector3 Mark(string id)
    {
        (float x,float z)=id switch
        {
            "G1"=>(18,-134), "G2"=>(-3,-20), "G3"=>(62,17), "G4"=>(20,12), "G5"=>(0,131),
            "F1"=>(100.3f,0), "F2"=>(-55,0), "F3"=>(-33.85f,63), "F4"=>(-111.5f,-57.1f), "F5"=>(81,40),
            "U1"=>(25.8f,-44), "U2"=>(-26.45f,-55.65f), "U3"=>(25,80), "U4"=>(-25,34), "U5"=>(85,79.9f),
            "I1"=>(-54,-20.5f), "I2"=>(-35,-12.33f), "I3"=>(9,38.5f), "I4"=>(-28,70), "I5"=>(-107,-106),
            _=>throw new InvalidDataException(id)
        };
        return new Vector3(x,.029f,z);
    }

    static void Exercise(CampusEggs eggs,PaperModel model,string id,Vector3 foot)
    {
        Transform Part(string key) => model.Part(key);
        bool Shown(string key) => Part(key).gameObject.activeInHierarchy;
        void Test(bool ok) => Need(ok,id+" / motion");
        void Run(int frames,bool night=false,float dx=0,float dz=0,float jump=0)
        {
            var step=new Vector3(dx,0,dz)/frames;
            for(int t=0;t<frames;t++)
            {
                foot+=step;
                eggs.Step(foot,step,jump,false,night,1f/60);
            }
        }
        switch (id)
        {
            case "G1": Test(!Shown("Petals0")); Run(40,dz:3); Test(Shown("Petals0")); Run(180); Test(!Shown("Petals0")); break;
            case "G2": Run(26); Test(!Shown("Trick0")); Run(30,jump:.35f); Test(Shown("Trick0") && Part("Trucks").localPosition.y>1); Run(50); Test(!Shown("Trick0")); break;
            case "G3": Run(34); Test(!Shown("Cash0")); Run(79); Test(Shown("Cash0")); Run(48,dx:1); Test(!Shown("Cash0")); break;
            case "G4": Run(80); Test(Shown("Cuckoo")); Run(234); Test(!Shown("Cuckoo")); break;
            case "G5": Run(46); Test(Shown("Cap0")); Run(223); Test(!Shown("Cap0")); Run(80,dx:5); Run(80,dx:-5); Test(Shown("Cap0")); break;
            case "F1": Run(56); Test(Shown("Lettuce")); Run(61); Test(Part("Lettuce").localScale.x<.2f); break;
            case "F2": Run(135); Test(Part("Flutter0").localPosition.y>3); Run(93,dx:3); Test(Part("Flutter0").localPosition.y<1.3f); break;
            case "F3": Run(40); Test(!Shown("Mote0")); Run(180,true); Test(Shown("Mote0")); Run(180); Test(!Shown("Mote0")); break;
            case "F4": Run(135); Test(Shown("WingMail") && Part("Snail").localPosition.x>2.6f); break;
            case "F5": Run(75); Test(Shown("Rain0") && !Shown("Prism")); Run(246); Test(Shown("Prism") && !Shown("Rain0")); Run(1,true); Test(!Shown("Prism")); break;
            case "U1": Run(60,dz:3); Test(Quaternion.Angle(Quaternion.identity,Part("Gear0").localRotation)>20); Run(60,dz:-3); Test(Quaternion.Angle(Quaternion.identity,Part("Gear0").localRotation)<.1f); break;
            case "U2": Run(22); Test(Shown("Quaver7")); Run(14,dx:1); Test(Shown("Quaver8")); Run(110); Test(!Shown("Quaver8")); break;
            case "U3": var tail=Part("Koi0").localRotation; Run(60); Test(Quaternion.Angle(tail,Part("Koi0").localRotation)>30); break;
            case "U4": Run(120,dz:3); Test(Part("Duck0").localPosition.z>2.7f); Run(180,dz:-6); Test(Part("Duck0").localPosition.z< -2.7f); break;
            case "U5": Run(60); Test(!Shown("ShadowPlay")); Run(90,true); Test(Shown("ShadowPlay")); Run(60); Test(!Shown("ShadowPlay")); break;
            case "I1": Run(60); Test(Shown("Shutter0")); var before=Part("Pupil0").localPosition.x; Run(60,dx:3); Test(Abs(Part("Pupil0").localPosition.x-before)>.1f); break;
            case "I2": Run(40); Test(!Shown("SkyBay1")); Run(52,true); Test(Shown("SkyBay1") && !Shown("SkyBay8")); Run(340); Test(!Shown("SkyBay1")); break;
            case "I3": var arm=Part("Arm").localRotation; Run(50); Test(Quaternion.Angle(arm,Part("Arm").localRotation)>30); break;
            case "I4": Run(37); Test(!Shown("Shuttle")); Run(62); Test(Shown("Shuttle") && Part("Shuttle").localPosition.x<0); Run(156); Test(Part("Shuttle").localPosition.x>1); break;
            case "I5": Run(120); Test(Shown("SkyWhale") && Part("SkyWhale").localPosition.x>0); Run(306); Test(Part("SkyWhale").localPosition.x<0); break;
            default: throw new InvalidDataException(id);
        }
        foreach(var t in Part(id).GetComponentsInChildren<Transform>(true))
            Test(float.IsFinite(t.position.sqrMagnitude) && float.IsFinite(t.lossyScale.sqrMagnitude));
        eggs.Step(foot+Vector3.right*150,Vector3.zero,0,false,false,.02f);
        Test(!Shown(id));
        eggs.Step(foot,Vector3.zero,0,false,false,.02f);
        Test(Shown(id));
    }
}
#endif
