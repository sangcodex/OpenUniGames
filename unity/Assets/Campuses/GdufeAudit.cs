#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;

// Exercise the imported volumes and the player's real stepper in preview
// scenes. No PlayerPrefs, saved positions or open scenes are modified.
public static class GdufeAudit
{
    [MenuItem("Foldbook/Verify/GDUFE floors and activities")]
    public static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave play mode first");
        var faults=new List<string>();
        var campuses=CampusCatalog.Stock.services.Where(s=>s.schoolId=="gdufe").Select(s=>s.scene).ToArray();
        if (campuses.Length==0) throw new InvalidDataException("No GDUFE service in the catalog");
        foreach (var campus in campuses)
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/"+campus+".unity");
            try
            {
                var visit=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CampusVisit>()).Single();
                Verify(visit,CampusSheet.Read(campus),faults);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        if (faults.Count!=0) throw new InvalidDataException("GDUFE issues "+faults.Count+" / "+faults[0]);
        Debug.Log("GDUFE floors and activities verified");
    }

    static void Verify(CampusVisit visit,CampusSheet sheet,List<string> faults)
    {
        int prior=faults.Count,levels=0,links=0,turns=0,goals=0;
        void Fail(string detail)
        {
            faults.Add(sheet.name+" "+detail);
            Debug.LogWarning("GDUFE FAIL "+sheet.name+" "+detail);
        }
        var spec=CampusWalk.Read();
        var directory=sheet.directory;
        var inlays=Resources.Load<PaperModel>("Inlays/"+sheet.name+"Inlays");
        if (!inlays || !inlays.Find("ShoreSecret",out _) || !inlays.Find("PopUp",out _)) { Fail("inlays"); return; }
        if (directory==null) { Fail("missing floor directory"); return; }
        UnityEngine.Object.Instantiate(inlays,visit.gardens.transform,false);
        var models=new[]{visit.halls,visit.gardens};
        var volumes=models.SelectMany(m=>m.GetComponentsInChildren<PaperVolume>());
        var sample=new Footprints(spec.RouteRadius,volumes);
        var trail=new CampusTrail(sheet,spec,sample,sheet.Start);
        for (int i=0;i<sheet.roads.Length;i++)
        {
            var road=sheet.roads[i];
            var line=road.line;
            bool blocked=false;
            for (int j=2;j<line.Length;j+=2)
            {
                var start=new Vector3(line[j-2],0,line[j-1]);
                var end=new Vector3(line[j],0,line[j+1]);
                int n=CeilToInt(Vector3.Distance(start,end)/.09f);
                float last=0;
                for (int k=0;k<=n;k++)
                {
                    var p=Vector3.Lerp(start,end,(float)k/n);
                    var foot=p;
                    bool clear=road.kind=="street" ? trail.Sample(p,out foot.y) : trail.Top(p,out foot,true);
                    bool hit=!clear || k>0 && Abs(foot.y-last)>spec.rise;
                    if (hit && !blocked) Fail($"road {i} at {p} / {sample.Obstacle(p)}");
                    blocked=hit;
                    last=foot.y;
                }
            }
        }
        foreach (var l in directory.streets.labels)
            if (!visit.gardens.Find(l.site,out _)) Fail("street sign "+l.site);
        bool Check(Vector3 p,string label)
        {
            if (trail.Sample(p,out float y) && Abs(y-p.y)<.028f) return true;
            Fail(label+" no support at "+p+" h="+y+" / "+sample.Obstacle(p));
            return false;
        }
        bool Walk(bool planned,Vector3 goal,string label)
        {
            if (!planned) { Fail(label+" no path "+trail.Position+" -> "+goal);return false; }
            for (int n=0;trail.Moving && n<16000;n++)
            {
                var start=trail.Position;
                float stride=n%2==0?.159f:.239f;
                trail.Step(Vector3.zero,stride);
                var delta=trail.Position-start;
                if (Abs(delta.y)>.5f) { Fail(label+" discontinuous rise "+delta.y);return false; }
                delta.y=0;
                if (delta.magnitude>stride+.001f) { Fail(label+" discontinuous movement");return false; }
            }
            if (!trail.Moving && (goal-trail.Position).sqrMagnitude<.04f*.04f) return true;
            Fail(label+" stopped at "+trail.Position+" -> "+goal+" / "+sample.Obstacle(trail.Position));
            return false;
        }
        bool Direct(Vector3 goal,string label)
        {
            var delta=goal-trail.Position;
            delta.y=0;
            trail.Step(delta.normalized,delta.magnitude);
            if ((goal-trail.Position).sqrMagnitude<.045f*.045f) return true;
            Fail(label+" manual stopped at "+trail.Position+" -> "+goal);
            return false;
        }
        foreach (var b in directory.buildings)
        {
            string id=b.site;
            var s=b.owner;
            if (!visit.halls.Find(id,out _)) Fail(id+" missing root");
            if (!trail.Top(s.Door,out var door)) { Fail(id+" outside door");continue; }
            trail.Land(door);
            for (int i=0;i<b.Count;i++)
            {
                string key=id+" "+(i+1)+"F";
                if (!visit.halls.Find(i==0?"Interior_"+id:"Level_"+id+"_"+(i+1),out _)) Fail(key+" mesh");
                var hall=b.Hall(i);
                if (!Check(hall,key+" hall")) continue;
                if (!Walk(trail.AimFloor(b,i),hall,key+" up")) trail.Land(hall);
                if (sheet.Room(trail.Position)!=s) Fail(key+" room");
                if (b.site=="Tongxin" && i>0)
                {
                    foreach (float x in new[]{-10.56f,10.56f})
                    {
                        var wing=b.At(i,x,-6.63f);
                        Walk(trail.AimFloor(b,i,wing,false),wing,key+" wing "+x);
                    }
                    trail.Land(hall);
                }
                if (b.site=="Books" && i>1)
                {
                    var window=b.At(i,b.HalfWidth(i)-.9f,0);
                    Walk(trail.AimFloor(b,i,window,false),window,key+" window");
                    trail.Land(hall);
                }
                levels++;
                if (i+1>=b.Count) continue;
                var left=b.Mouth(i,true);
                var right=b.Mouth(i+1,false);
                var first=b.Landing(i,true);
                var second=b.Landing(i,false);
                if (!Check(left,key+" left") || !Check(first,key+" landing") || !Check(second,key+" turn") ||
                    !Check(right,key+" right")) continue;
                trail.Land(left);
                bool climbed=Direct(first,key)&&Direct(second,key)&&Direct(right,key);
                if (climbed && Direct(second,key)&&Direct(first,key)&&Direct(left,key)) links++;
                // Stop on the run and on the landing. Reverse without jumping
                // between the two slabs that occupy the same map coordinate.
                foreach (var pivot in new[]{Vector3.Lerp(left,first,.42f),Vector3.Lerp(first,second,.53f),Vector3.Lerp(second,right,.56f)})
                {
                    var point=pivot;
                    if (!trail.Sample(pivot,out point.y) || !Check(point,key+" stair")) { Fail(key+" stair sample");continue; }
                    foreach (int level in new[]{i,i+1})
                    {
                        trail.Land(point);
                        if (Walk(trail.AimFloor(b,level),b.Hall(level),key+" reverse "+level)) turns++;
                    }
                }
                trail.Land(hall);
            }
            if (Check(b.Hall(b.Count-1),id+" top"))
            {
                trail.Land(b.Hall(b.Count-1));
                Walk(trail.Aim(s.Door),door,id+" exit from top");
            }
        }
        foreach (var a in directory.streets.events)
        {
            if (!visit.gardens.Find(a.poster,out var p) || (p.position-a.Board).sqrMagnitude>.04f) Fail(a.id+" poster");
            if (!trail.Top(a.Approach(),out var board,true) && !trail.Top(a.Approach(true),out board,true))
            { Fail(a.id+" approach");continue; }
            if (!Walk(trail.Aim(board),board,a.id+" poster")) trail.Land(board);
            if (!Check(a.Goal,a.id+" exhibit")) continue;
            if (!Walk(trail.AimFloor(a.building,a.floor-1,a.Goal,false),a.Goal,a.id+" destination")) continue;
            if (!a.AtGoal(trail.Position) || a.AtGoal(trail.Position+Vector3.up*3.04f)) Fail(a.id+" activity trigger");
            goals++;
        }
        Debug.Log($"GDUFE {sheet.name} doors={directory.buildings.Length} floors={levels} manualPairs={links} reroutes={turns} activities={goals} issues={faults.Count-prior}");
    }
}
#endif
