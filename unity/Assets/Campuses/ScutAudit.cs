#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

// Exercise the saved meshes and the normal walking code outside Play mode.
// The archive check is deliberately limited to a new, explicit QA profile.
public static class ScutAudit
{
    public static void Check()
    {
        if (!LocalRecords.Prefix.StartsWith("Foldbook.QA.OCCheck",StringComparison.Ordinal) || Directory.Exists(LocalRecords.Root))
            throw new InvalidOperationException("Supply an unused -foldprofile OCCheck followed by letters or digits.");
        int count=0;
        foreach (string id in CampusDoor.Scenes.Skip(1))
        {
            var sheet=CampusSheet.Read(id);
            if (sheet.guide==null) continue;
            var scene=EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{id}.unity");
            try
            {
                var visit=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CampusVisit>()).Single();
                CampusServices.Arrive(id);
                Verify(visit,sheet);
                count++;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        if (count==0) throw new InvalidDataException("No multi-storey campus found.");
        Debug.Log($"STOREYS complete campuses={count}");
    }

    static void Verify(CampusVisit visit,CampusSheet sheet)
    {
        var spec=CampusWalk.Read();
        var guide=sheet.guide;
        var volumes=new[]{visit.halls,visit.gardens}.SelectMany(m=>m.GetComponentsInChildren<PaperVolume>());
        var trail=new CampusTrail(sheet,spec,new Footprints(spec.RouteRadius,volumes),sheet.Start);
        int routes=0,levels=0,flights=0,returns=0,failures=0;
        void Require(bool ok,string why)
        {
            if(!ok) throw new InvalidDataException($"{sheet.name} / {why} at {trail.Position:F3}");
        }
        void Go(Vector3 goal,string why)
        {
            Require(trail.Aim(goal),why+" no route to "+goal);
            for(int i=0;trail.Moving && i<18000;i++)
            {
                var before=trail.Position;
                trail.Step(Vector3.zero,.173f);
                var d=trail.Position-before;
                Require(d.x*d.x+d.z*d.z<.175f*.175f && Mathf.Abs(d.y)<spec.rise*2+.002f,why+" discontinuity");
            }
            Require(!trail.Moving && Vector3.Distance(trail.Position,goal)<.045f,why+" stopped short of "+goal);
            routes++;
        }
        foreach (var mark in guide.prints) Require(visit.halls.Find(mark.part,out _),mark.part);
        foreach (var mark in guide.street) Require(visit.gardens.Find(mark.part,out _),mark.part);
        foreach (var h in guide.houses)
        {
            try
            {
                Require(trail.Top(h.site.Door,out var door),h.id+" blocked door");
                trail.Land(door);
                for (int i=0;i<h.Count;i++)
                {
                    string label=h.id+"/"+(i+1);
                    var aim=h.Aim(i);
                    Go(aim,label);
                    Require(sheet.Room(trail.Position)==h.site && h.Floor(trail.Position)==i,label+" level");
                    levels++;
                    for (int k=0;k<16;k++)
                    {
                        var d=h.site.rotation*Quaternion.Euler(0,k*22.5f,0)*Vector3.forward;
                        for(int j=0;j<32;j++)
                        {
                            var before=trail.Position;
                            trail.Step(d,spec.stride);
                            if (before==trail.Position || !h.site.Inside(trail.Position)) break;
                        }
                        try { Go(aim,label+" aisle "+k); returns++; }
                        catch (InvalidDataException e)
                        {
                            Debug.Log("AISLE "+e.Message+" local="+h.site.Local(trail.Position).ToString("F3"));
                            failures++;
                            trail.Land(aim);
                        }
                    }
                }
                Go(door,h.id+" leave");
                Go(h.Aim(h.Count-1),h.id+" full climb");
                for(int i=h.Count-2;i>=0;i--) Go(h.Aim(i),h.id+" return "+i);
                for(int i=0;i+1<h.Count;i++)
                {
                    float a=h.heights[i],b=h.heights[i+1],m=(a+b)*.5f,x=h.half*.5f,z=h.run+h.landing*.5f;
                    Vector3 At(float u,float y,float v)=>h.OnFlight(u,y,v);
                    void Walk(Vector3 to)
                    {
                        var delta=to-trail.Position;
                        delta.y=0;
                        trail.Step(delta,delta.magnitude);
                        Require(Vector3.Distance(trail.Position,to)<.12f,h.id+" manual flight "+i+" to "+to);
                    }
                    Go(At(-x,a,-.82f),h.id+" stair foot");
                    Walk(At(-x,m,z));
                    Walk(At(x,m,z));
                    Walk(At(x,b,-.82f));
                    flights++;
                }
                var half=h.OnFlight(-h.half*.5f,(h.heights[0]+h.heights[1])*.5f,h.run+h.landing*.5f);
                Go(half,h.id+" half landing");
                Go(h.Aim(0),h.id+" change direction");
                Debug.Log($"VISITED {h.id} levels={h.Count}");
            }
            catch (InvalidDataException e) { Debug.Log("MISSED "+e.Message); failures++; }
        }
        Require(trail.Top(sheet.Start,out var start),"arrival");
        trail.Land(start);
        foreach (var stop in guide.stops)
        {
            Require(visit.gardens.Find(stop.part,out _) && visit.halls.Find(stop.ticket,out _),stop.key+" placards");
            Require(trail.Top(stop.Approach(),out var approach,true) || trail.Top(stop.Approach(true),out approach,true),stop.key);
            Go(approach,stop.key+" poster");
            Go(stop.Goal,stop.key+" ticket");
            Require(stop.AtGoal(trail.Position) && !stop.AtGoal(trail.Position+Vector3.up*3),stop.key+" level");
        }
        var first=guide.houses[0];
        Go(first.Aim(first.Count-1),"return from activity");
        var stamp=sheet.sites.First(s=>s.Collectible).id;
        var archive=new CampusArchive(sheet,spec);
        archive.Data.stamps.Add(stamp);
        archive.Data.accepted=archive.Data.completed=archive.Data.floors=null;
        Require(archive.Store(start,null),"write legacy page");
        archive=new CampusArchive(sheet,spec);
        Require(archive.Has(stamp) && archive.Data.accepted.Count+archive.Data.completed.Count+archive.Data.floors.Count==0,"upgrade");
        archive.Data.completed.Add(guide.stops[0].key);
        archive.Data.accepted.Add(guide.stops[^1].key);
        archive.Data.floors.Add(first.id+"/"+first.Count);
        Require(archive.Store(trail.Position,null),"write upper level");
        var restored=new CampusArchive(sheet,spec);
        var resumed=new CampusTrail(sheet,spec,new Footprints(spec.RouteRadius,volumes),restored.Data.position);
        Require(!restored.Recovered && restored.Has(stamp) && restored.Data.completed.Contains(guide.stops[0].key) &&
                restored.Data.accepted.Contains(guide.stops[^1].key) && restored.Data.floors.Contains(first.id+"/"+first.Count) &&
                Vector3.Distance(resumed.Position,trail.Position)<.01f,"restore floor and activity");
        Debug.Log($"STOREYS {sheet.name} levels={levels} routes={routes} aisles={returns} stairs={flights} activities={guide.stops.Length} failures={failures}");
        Require(failures==0,"walking regressions");
    }
}
#endif
