#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Compiled with the editor's copy of the game assembly so these checks use
// the exact same internal movement and airspace code as a visitor.
public static class CampusAudit
{
    [MenuItem("Foldbook/Verify/Visiting campuses")]
    public static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the check outside Play mode.");
        var expected = CampusDoor.Scenes;
        var active = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path);
        if (!active.SequenceEqual(new[]{"Assets/Scenes/Cover.unity"}.Concat(expected.Select(id => $"Assets/Scenes/{id}.unity"))))
            throw new InvalidDataException("Check the saved scene order and disabled entries.");
        var labels = new HashSet<string>();
        foreach (string campus in expected.Skip(1))
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{campus}.unity");
            try
            {
                var visit = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<CampusVisit>()).Single();
                Verify(visit, CampusSheet.Read(campus), labels);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        foreach (var caption in CampusWords.Text.signs)
            if (string.IsNullOrWhiteSpace(caption.text) || !labels.Remove(caption.name))
                throw new InvalidDataException($"Missing or duplicate inscription {caption.name}");
        if (labels.Count>0) throw new InvalidDataException("Unprinted boards " + string.Join(", ",labels));
        Debug.Log("CAMPUS saved sheets verified");
    }

    static void Verify(CampusVisit visit, CampusSheet sheet, HashSet<string> labels)
    {
        void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidDataException(sheet.name + " / " + reason);
        }

        Require(visit.sun && visit.eye && visit.gardens && visit.halls, "scene references");
        Require(visit.gardens.document==sheet.name+"Gardens" && visit.halls.document==sheet.name+"Halls",
            "unexpected paper model");
        sheet.BindPrints(visit.ink,visit.seals);
        CampusMap.VerifyEntries(sheet);
        var seals = sheet.Seals;
        Require(seals && seals.width*((sheet.total+4)/5)==seals.height*5, "stamp sheet");
        var models = new[] { visit.halls, visit.gardens };
        const string prefix = "Inscription_";
        foreach (var model in models)
        {
            Require(File.Exists("Atelier/Models/"+model.document+".blend"),model.document+" master");
            Require(File.Exists("Atelier/Exports/"+model.document+".folio"),model.document+" export");
            foreach (var part in model.Parts)
            {
                Require(part, "missing pivot in "+model.document);
                if (part.name.StartsWith(prefix,StringComparison.Ordinal))
                    Require(labels.Add(part.name.Substring(prefix.Length)),"duplicate "+part.name);
                if (part.TryGetComponent<MeshFilter>(out var filter))
                    Require(filter.sharedMesh && filter.sharedMesh.vertexCount>0,"empty mesh "+part.name);
            }
        }
        var spec = CampusWalk.Read();
        var volumes = models.SelectMany(m => m.GetComponentsInChildren<PaperVolume>());
        var trail = new CampusTrail(sheet,spec,new Footprints(spec.RouteRadius,volumes),sheet.Start);
        var plan = ExploreFlightPlan.Read();
        var flock = KemingFlock.Bind(visit.gardens,null);
        var sky = new ExploreAirspace(sheet,trail,plan,models,flock);
        if (sheet.name is CampusDoor.Tonglu or CampusDoor.YnuChenggong or CampusDoor.GdutLongdong or
            CampusDoor.XisuChangan or CampusDoor.XisuYanta)
            Require(flock!=null,"missing lake birds");
        if (flock!=null)
        {
            for (int i=0;i<2;i++)
            {
                var orbit=visit.gardens.Part("PoolOrbit"+i);
                var bird=visit.gardens.Part("Goose"+i);
                Require(bird.localPosition.z>0 && !flock.Clear(bird.position,.3f),"waterbird "+i);
                for (int angle=0;angle<360;angle+=5)
                {
                    var at=orbit.position+Quaternion.Euler(0,angle,0)*bird.localPosition;
                    Require(sheet.Wet(at,1,true),"waterbird orbit crosses a bank at "+at);
                }
            }
        }
        float Follow(Vector3 target, string id)
        {
            float peak=trail.Position.y;
            for (int i=0; trail.Moving && i<16000; ++i)
            {
                var start = trail.Position;
                trail.Step(Vector3.zero,.239f);
                peak=Mathf.Max(peak,trail.Position.y);
                var step = trail.Position-start;
                step.y=0;
                Require(step.sqrMagnitude <= .242f*.242f,id+" non-continuous step");
            }
            Require(!trail.Moving && (trail.Position-target).sqrMagnitude<.04f*.04f,id+" stopped short");
            return peak;
        }

        float Walk(Vector3 end, string id)
        {
            Require(trail.Top(end,out var target),id+" obstructed");
            Require(trail.Aim(end),id+" unreachable from "+trail.Position);
            return Follow(target,id);
        }

        // Streets can pass under an elevated footbridge. Paths use the top
        // walkable surface, in the same order as the on-foot route planner.
        int samples=0;
        for (int i=0; i<sheet.roads.Length; i++)
        {
            var way=sheet.roads[i];
            var coords=way.line;
            Require(coords!=null && coords.Length>=4 && coords.Length%2==0 &&
                Array.TrueForAll(coords,float.IsFinite) && way.width>0,"malformed road "+i);
            var from=new Vector3(coords[0],0,coords[1]);
            for (int j=2; j<coords.Length; j+=2)
            {
                var end=new Vector3(coords[j],0,coords[j+1]);
                int steps=Mathf.CeilToInt((end-from).magnitude/.09f);
                Require(steps>0,"empty segment of road "+i);
                float previous=0;
                for (int k=0; k<=steps; k++)
                {
                    var point=Vector3.Lerp(from,end,(float)k/steps);
                    var foot=point;
                    bool clear=way.kind=="street"
                        ? trail.Sample(point,out foot.y)
                        : trail.Top(point,out foot,true);
                    if (!clear || k>0 && Mathf.Abs(foot.y-previous)>spec.rise)
                        throw new InvalidDataException($"{sheet.name} road {i} blocked near {point}");
                    previous=foot.y;
                    ++samples;
                }
                from=end;
            }
        }

        if (sheet.name==CampusDoor.YnuChenggong)
        {
            // Go up and down both sides of the motto wall. Check the connecting
            // landing as well as the level approaches to rooms on the summit.
            Walk(new Vector3(0,0,73),"Longmen foot");
            foreach (float x in new[]{-10.5f,10.5f})
            {
                Walk(new Vector3(x,0,56.4f),"Longmen landing");
                Require(Mathf.Abs(trail.Position.y-2.669f)<.02f,"first terrace");
                Walk(new Vector3(x,0,45),"Mingyuan steps");
                Require(Mathf.Abs(trail.Position.y-4.829f)<.02f,"second terrace");
                Walk(new Vector3(0,0,73),"Longmen return");
            }
        }
        if (sheet.name=="GdufeGz")
        {
            // Keep the north field, new indoor arena and southern sports park distinct.
            CampusSheet.Site Site(string id) => sheet.sites.Single(s=>s.id==id);
            var arena=Site("Gymnasium");
            var bell=Site("Bell");
            var stairs=Site("Steps");
            var bridge=Site("Qiaoxin");
            Require(arena.Open && arena.z<Site("Track").z && arena.x<Site("Books").x &&
                arena.z>Mathf.Max(Site("Lingyun").z,Site("Lanyue").z),"north arena");
            Require(bell.x>stairs.x && Mathf.Abs(bell.z-stairs.z)<stairs.d &&
                bell.z>Site("SecondMeal").z && stairs.z>Site("Club").z &&
                Site("Club").z>Site("Gongxue").z,"clock plaza and sports park");
            Require(bell.z<bridge.z && bridge.z<Site("Lexue").z &&
                Site("IndustryB").x<Site("Square").x && Site("Square").x<Site("Industry").x,
                "Qiaoxin bridge and north square");
            Walk(stairs.Door,"grand stair");
            Walk(bell.Door,"clock plaza");
            var end=bridge.rotation*Vector3.right*(bridge.w*.5f+1);
            Walk(bridge.Centre-end,"Qiaoxin south");
            trail.Step(end.normalized,2*end.magnitude);
            var drift=trail.Position-bridge.Centre-end;
            drift.y=0;
            Require(drift.sqrMagnitude<.001f,"Qiaoxin centreline");
            Walk(Site("Lexue").Door,"Lexue approach");
        }
        if (sheet.name==CampusDoor.ScutGzic)
        {
            // Check both banks as well as the covered section. A rail across an
            // approach can leave the map pin reachable by a detour.
            var bridge=sheet.sites.Single(s=>s.id=="CoreBridge");
            var end=bridge.rotation*Vector3.right*(bridge.w*.5f+1);
            Walk(bridge.Centre+end,"south approach");
            foreach (var offset in new[]{Vector3.zero,-end})
            {
                trail.Step(-end.normalized,end.magnitude);
                var drift=trail.Position-bridge.Centre-offset;
                drift.y=0;
                Require(drift.sqrMagnitude<.001f,"obstruction on the gallery centreline");
                if (offset==Vector3.zero)
                    Require(!sky.OpenSky(trail.Position,.25f),"missing gallery roof");
            }
        }
        if (sheet.name==CampusDoor.GdutLongdong)
        {
            Walk(new Vector3(50,0,-37),"round plaza");
            Walk(new Vector3(39,0,-37),"teaching steps");
            Require(Mathf.Abs(trail.Position.y-2.429f)<.02f,"teaching terrace");
            Walk(new Vector3(22,0,-37),"teaching arch");
            Walk(new Vector3(-9,0,-32),"hilltop");
            Require(Mathf.Abs(trail.Position.y-4.529f)<.02f,"hilltop park");
            Walk(new Vector3(-20,0,-67),"Dongping boardwalk");
            Require(sheet.Wet(trail.Position,0,true) && trail.Position.y>.123f,"boardwalk above lake");
            Walk(new Vector3(6,0,-67),"lakeside restaurant approach");
        }
        if (sheet.name==CampusDoor.GdutJieyang)
        {
            // Both gate passages lead to the brook. The road to the library
            // climbs a paper fold with a separate, stepped deck in the middle.
            foreach (float x in new[]{-10f,10f})
            {
                Walk(new Vector3(x,0,82),"north gate passage");
                Walk(new Vector3(x,0,50),"lawn");
                Walk(sheet.Start,"north gate return");
            }
            Walk(new Vector3(-4,0,-49),"library bank");
            var library=Array.Find(sheet.sites,s=>s.id=="RoundLibrary");
            Require(library?.Open==true && library.Door.z>library.Centre.z,"library faces the water");
            Walk(library.Door,"library landing");
            Require(Mathf.Abs(trail.Position.y-2.189f)<.02f,"reading terrace");
            Walk(library.Foyer,"reading room");
            Walk(library.Door,"library exit");
            Walk(new Vector3(-4,0,-49),"library descent");
            Require(Mathf.Abs(trail.Position.y-.029f)<.02f,"back at the bank");
        }
        if (sheet.name==CampusDoor.GdutDongfeng)
        {
            var entry=Array.Find(CampusCatalog.Stock.services,item=>item.scene==sheet.name);
            Require(!string.IsNullOrEmpty(entry?.art) && visit.halls.Find(entry.art,out _),"selection card model");
            Require(sheet.waters.Length==0 && !sky.Board(sheet.Start,out _),"no skiff on an urban sheet");
            var wheel=DesignWheel.Bind(visit.halls);
            Require(wheel!=null,"design wheel");
            var rotor=visit.halls.Part("DesignWheel");
            var rest=rotor.localRotation;
            var gallery=sheet.sites.Single(site=>site.id=="Exhibit");
            Walk(gallery.Foyer,"gallery entrance");
            Walk(rotor.position+gallery.rotation*Vector3.back*1.85f,"wheel stand");
            Require(sheet.Room(trail.Position)==gallery,"wheel inside gallery");
            for (int i=0;i<60;i++) wheel.Step(trail.Position,1f/60);
            Require(((rest*Vector3.up)-(rotor.localRotation*Vector3.up)).sqrMagnitude>.01f,"wheel turning");
            var turning=rotor.localRotation*Vector3.up;
            wheel.Step(sheet.Start,.1f);
            Require((turning-rotor.localRotation*Vector3.up).sqrMagnitude>.001f,"wheel coasting");
            for (int i=0;i<240;i++) wheel.Step(sheet.Start,1f/60);
            var stopped=rotor.localRotation*Vector3.up;
            wheel.Step(sheet.Start,.1f);
            Require((stopped-rotor.localRotation*Vector3.up).sqrMagnitude<.0001f,"wheel at rest");
            rotor.localRotation=rest;

            // Both stairheads turn onto the deck. A direct walk across the
            // median below would bypass the bridge and its collectible.
            var south=sheet.sites.Single(site=>site.id=="SouthSteps").Door;
            var north=sheet.sites.Single(site=>site.id=="NorthSteps").Door;
            foreach (float x in new[]{south.x,2*sheet.bridge.x-south.x})
            {
                south.x=north.x=x;
                Walk(south,"south stairs");
                Require(Mathf.Abs(Walk(north,"cross Huanshi")-sheet.DeckTop)<.04f,"use the bridge");
                Walk(south,"return to south");
                Walk(sheet.bridge.Door,"up from south");
                Require(Mathf.Abs(trail.Position.y-sheet.DeckTop)<.04f,"south landing");
                Walk(north,"down to north");
                Walk(sheet.bridge.Door,"up from north");
                Require(Mathf.Abs(trail.Position.y-sheet.DeckTop)<.04f,"north landing");
                Walk(south,"back to south");
            }
            Require(!trail.Sample(sheet.bridge.Centre,out _),"street median");
            // Project clicks above and below the deck at the same map pin.
            // Leaving the lower level requires finding an exposed grid cell.
            var road=sheet.bridge.Door;
            road.y=sheet.Elevation(road);
            Walk(road+Vector3.right*sheet.bridge.d,"street approach");
            Require(trail.Click(new Ray(road+Vector3.up*2,Vector3.down)),"click street");
            Follow(road,"street under bridge");
            Require(sheet.UnderDeck(trail.Position),"under the flower railing");
            var deck=road;
            deck.y=sheet.DeckTop;
            Require(trail.Click(new Ray(deck+Vector3.up*6,Vector3.down)),"click deck");
            Follow(deck,"street to deck");
        }
        if (sheet.name==CampusDoor.YnuDonglu)
        {
            var stairs=visit.gardens.Part("Stone_Longmen");
            Require(volumes.Count(v=>v.transform.parent==stairs && v.purpose==PaperVolume.Use.Deck)==95,
                "missing step on the south axis");
            var centre=new Vector3(0,0,-64);
            Require(sheet.Wet(centre,0) && !sky.Afloat(centre) && !trail.Top(centre,out _),
                "the landing fountain must be closed to feet and boats");
            foreach (float x in new[]{-5.2f,5.2f})
            {
                Walk(new Vector3(x,0,-89),"foot of the steps");
                foreach (var (z,height) in new[]{(-79f,2f),(-64f,4f),(-46f,6.8f),(-32f,9.5f)})
                {
                    Walk(new Vector3(x,0,z),"south steps");
                    Require(Mathf.Abs(trail.Position.y-height-.029f)<.02f,"landing at "+z);
                }
                Walk(new Vector3(x,0,-89),"return past the fountain");
            }
            var squirrels=new DongluSquirrels(visit.gardens);
            for (int i=0;i<3;i++)
            {
                var body=visit.gardens.Part("Squirrel"+i);
                var initial=body.position;
                var ground=initial-Vector3.up*body.localPosition.y;
                for (int j=0;j<60;j++) squirrels.Step(ground,1f/60);
                Require((body.position-initial).magnitude>.9f,"squirrel retreat "+i);
                for (int j=0;j<150;j++) squirrels.Step(sheet.Start,1f/60);
                Require((body.position-initial).magnitude<.01f,"squirrel return "+i);
            }
        }
        int rooms=0;
        foreach (var site in sheet.sites)
        {
            Walk(site.Door,site.id);
            if (site.form=="pool") Require(!sky.Afloat(site.Centre),site.id+" is not a boating lake");
            if (site.form=="dock")
            {
                var bank=trail.Position;
                Require(sky.Board(bank,out var seat,out float yaw),site.id+" cannot board");
                Require(sky.OpenSky(bank,.25f),site.id+" no room to unfold the boat");
                Require(sky.Water(seat,yaw),site.id+" hull blocked");
                Require(sky.Disembark(seat,bank,out var exit),site.id+" cannot return to shore");
                trail.Land(exit);
                Walk(site.Door,site.id+" after rowing");
            }
            if (site==sheet.bridge)
            {
                Require(Mathf.Abs(trail.Position.y-sheet.DeckTop)<.04f,"overpass deck");
                Require(trail.Sample(site.Door,out float road) && road<.25f,"street under the overpass");
            }
            if (!site.Open) continue;
            Require(visit.halls.Find("Interior_"+site.id,out _),site.id+" missing room");
            Walk(site.Foyer,site.id+" entrance");
            Require(sheet.Room(trail.Position)==site,site.id+" wrong interior");
            if (sheet.terraces is { Length: >0 })
                Require(Mathf.Abs(trail.Position.y-site.plinth-.116f)<.05f,site.id+" raised floor");
            Require(!sky.OpenSky(trail.Position,1.13f),site.id+" open roof");
            // A manually reachable point between two chairs can be off the
            // route lattice. The visitor must still be able to ask for the exit.
            for (int spoke=0;spoke<16;spoke++)
            {
                var delta=site.rotation * Quaternion.Euler(0,spoke*22.5f,0) * Vector3.forward;
                for (int n=0;n<32;n++)
                {
                    var before=trail.Position;
                    trail.Step(delta,spec.stride);
                    if ((before-trail.Position).sqrMagnitude<.00001f || !site.Inside(trail.Position)) break;
                }
                Walk(site.Foyer,site.id+" aisle "+spoke);
            }
            Walk(site.Door,site.id+" exit");
            Require(sheet.Room(trail.Position)==null,site.id+" inside after leaving");
            ++rooms;
        }
        Walk(sheet.Start,"arrival");

        // A covered door needs a clear approach and a continuous final walk.
        // Inspect these on the preview trail only, without opening a save or
        // changing the demo ticket. The parachute has no map recall.
        int arrivals=0;
        var path=new List<Vector3>();
        foreach (var craft in new[]{ ExploreRide.Sword, ExploreRide.Crane, ExploreRide.Plane })
        {
            float radius=plan.radius[(int)craft]+plan.folded*plan.radius[0];
            Require(sky.Nearest(sheet.Start,out var origin,radius),craft+" initial landing");
            foreach (var site in sheet.sites)
            {
                var id=site.id+" / "+craft;
                Require(sky.Nearest(site.Door,out var landing,radius),id+" no safe landing");
                Require(sky.Route(origin,landing,radius,path,out float high) && high<=plan.ceiling,
                    id+" blocked flight");
                trail.Land(landing);
                Walk(site.Door,id+" final walk");
                origin=landing;
                ++arrivals;
            }
        }

        int water=0, bridges=0;
        foreach (var pond in sheet.waters)
        {
            var bounds=pond.shore.Bounds;
            for (float x=bounds.min.x; x<bounds.max.x; x+=.475f)
            for (float z=bounds.min.z; z<bounds.max.z; z+=.475f)
            {
                var point = new Vector3(x,0,z);
                if (!pond.shore.Contains(point,.1f) || !sheet.border.Contains(point,spec.radius)) continue;
                if (trail.Top(point,out var foot))
                {
                    Require(foot.y>.123f,"walkable water in "+pond.id+" at "+point);
                    ++bridges;
                }
                else ++water;
            }
        }
        if (sheet.name!=CampusDoor.GdutDongfeng) Require(water>0,"no water samples");
        if (sheet.name==CampusDoor.YnuDonglu) Require(bridges==0,"walkable landing fountain");
        Debug.Log($"CAMPUS {sheet.name} sites={sheet.sites.Length} rooms={rooms} stamps={sheet.total} roadSamples={samples} arrivals={arrivals} water={water} crossings={bridges}");
    }
}

// Use the same projection and hit-testing as the Player without loading a save.
internal sealed partial class CampusMap
{
    internal static void VerifyEntries(CampusSheet sheet)
    {
        var map=new CampusMap(sheet,null);
        int pins=0, names=0;
        void CheckPoint(Vector2 p, CampusSheet.Site site)
        {
            int pick=map.Pick(p);
            if (!View.Contains(p) || pick<0 || map.list[pick]!=site)
                throw new InvalidDataException($"{sheet.name} map {map.region} at {p} does not select {site.id}, active {map.Selected.id}");
        }

        // Changing the selection can move labels on crowded sheets.
        foreach (var entry in sheet.sites)
        {
            map.location=entry.Door;
            foreach (int region in new[]{0,entry.zone+1})
            {
                map.Focus(region,entry);
                if (map.Selected!=entry || !map.tags.ContainsKey(entry))
                    throw new InvalidDataException($"{entry.id} not found in region {region}");
                foreach (var site in map.list)
                {
                    CheckPoint(map.Project(site.Door),site);
                    ++pins;
                }
                foreach (var tag in map.tags)
                {
                    CheckPoint(tag.Value.center,tag.Key);
                    ++names;
                }
            }
        }
        Debug.Log($"CAMPUS {sheet.name} hit tests pins={pins} names={names}");
    }
}
#endif
