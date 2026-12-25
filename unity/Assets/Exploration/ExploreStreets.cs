using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using Site = ExploreLayout.Point;

// All extra geometry belongs to this visit. It is never parented to an imported model.
internal sealed partial class ExploreStreets : IDisposable
{
    readonly Transform root;
    readonly ExploreClimate weather;
    readonly ExplorePopups popups;
    readonly List<Mesh> sheets = new();
    readonly List<(Transform item, bool cut)> type = new();
    readonly ExploreSection section;
    readonly Site[] lots = ExploreLayout.Points;
    readonly CampusAtlas atlas = CampusAtlas.Current;
    internal readonly Material[] PlainStock, LitStock;

    internal ExploreStreets(Transform parent, ExploreClimate climate, ExplorePopups popups, Campus world, ExploreTrail trail)
    {
        root = Group(parent, title: "Xiasha · Annex");
        this.popups = popups;
        weather = climate;
        var card = Resources.Load<Material>("Stocks/Card");
        PlainStock = new[] { card };
        LitStock = new[] { card, Resources.Load<Material>("Stocks/Window") };
        section = new ExploreSection(card, LitStock[1], world);
        // Only mobile lantern posts are additional props. All roads, courtyards and signs
        // already belong to the loaded Xiasha scene.
        var posts = Page("Lantern posts");
        var heads = ExploreLanternPosts.Make(posts,trail);
        posts.Finish();
        weather.Posts(heads);
    }

    ExplorePress Page(string name, Vector3 origin = default) =>
        new(this, Group(root, origin.x, origin.y, origin.z, name));

    internal void Hinge(Transform item) => popups.AddProp(item);
    internal void Print(Transform item, bool cut) => type.Add((item, cut));

    internal void Track(Mesh mesh, Renderer renderer, int tint)
    {
        sheets.Add(mesh);
        if (tint >= 0) weather.Street(renderer, tint == 1);
    }

    internal static string Name(int id, ExploreWords words)
    {
        int printed = Campus.Names.Length;
        return id < printed ? words.sites[id] : ExploreLayout.Points[id - printed].name;
    }

    internal string Caption(Vector3 at, int location, ExploreWords words)
    {
        if (Abs(at.z-110)<3) return words.avenue;
        var centre = location < Campus.Names.Length ? atlas.centres[location] :
                     lots[location - Campus.Names.Length].centre;
        if (Distance(at, centre) > 12)
        {
            if(at.z>=116)return at.x< -192?StoryText.Get("ExploreStreets.001"):at.x< -130?StoryText.Get("ExploreStreets.002"):StoryText.Get("ExploreStreets.003");
            if (at.x >= 45) return words.east;
            if (at.x <= -64) return words.west;
            if (at.z >= 57) return words.water;
        }
        return Name(location, words);
    }

    internal int Current(Vector3 at)
    {
        int location = atlas.Nearest(at);
        float delta = Distance(at, atlas.centres[location]);
        foreach (var p in lots)
        {
            float d = Min(Distance(at, p.entrance), Distance(at, p.centre) + .3f);
            if (d > delta) continue;
            location = p.id;
            delta = d;
        }
        return location;
    }

    static float Distance(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x, z = a.z - b.z;
        return Sqrt(x * x + z * z);
    }

    // The original type shader has no foreground cut-out. A nearby plaque between
    // the camera and the lantern must not leave floating letters across the face.
    internal void Tick(Vector3 at, Camera eye, bool cutActive = true)
    {
        if (cutActive) section.Aim(at, eye);
        else section.Clear();
        foreach (var (item, cut) in type)
        {
            var pos = item.position;
            float d = Distance(at, pos);
            bool on = d <= 25 && (!cut || !section.Removed(pos, item.parent.position));
            if (!cut && on && pos.z < at.z && d < 11)
            {
                var point = eye.WorldToViewportPoint(pos);
                var person = eye.WorldToViewportPoint(at + Vector3.up * .52f);
                on = point.z >= person.z || Abs(point.y - person.y) > .098f || Abs(point.x - person.x) > .076f;
            }
            if (on != item.gameObject.activeSelf) item.gameObject.SetActive(on);
        }
    }

    public void Dispose()
    {
        section.Dispose();
        foreach (var sheet in sheets) if (sheet) UnityEngine.Object.Destroy(sheet);
        if (root) UnityEngine.Object.Destroy(root.gameObject);
    }
}
