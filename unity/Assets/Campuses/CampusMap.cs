using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;
using Site = CampusSheet.Site;

// The base plate is printed from the same plan as the facades. Names, visits,
// doors, the walker and the breadcrumb trail all use this one projection.
internal sealed partial class CampusMap
{
    const int Lines=8;
    static readonly Rect View=new(66,164,795,389), Close=new(1095,55,106,42);
    static readonly Rect Earlier=new(913,474,70,35), Later=new(1122,474,70,35);
    static readonly Rect Depart=new(911,530,281,44);
    static Rect Zone(int i) => new(57+i*206,106,197,39);
    static Rect Row(int n) => new(905,113+44*n,295,40);
    readonly CampusSheet sheet;
    readonly CampusArchive archive;
    readonly Texture2D paper;
    internal readonly CampusStampBook Book;
    readonly List<Site> list=new();
    readonly Dictionary<Site,Rect> tags=new();
    readonly CampusWords w=CampusWords.Text;
    Rect print, uv;
    Bounds bounds;
    float scale;
    Vector3 location;
    int region, index;
    internal Site Selected => list[index];
    int Page => index/Lines;
    int Pages => (list.Count+Lines-1)/Lines;

    internal CampusMap(CampusSheet sheet, CampusArchive archive)
    {
        this.sheet=sheet;
        this.archive=archive;
        Book=new CampusStampBook(sheet,archive);
        paper=sheet.Ink;
        if (!paper) throw new System.InvalidOperationException("Missing illustrated campus plate");
    }

    Vector2 Project(Vector3 p) => print.center+
        new Vector2(p.x-bounds.center.x,bounds.center.z-p.z)*scale;

    internal void Open(Vector3 here)
    {
        Book.Close();
        location=here;
        Focus(0,null);
    }

    void Focus(int page,Site select)
    {
        list.Clear();
        region=page;
        var full=sheet.border.Bounds;
        bounds=full;
        index=0;
        float best=float.PositiveInfinity;
        foreach (var site in sheet.sites)
        {
            if (region>0 && site.zone!=region-1) continue;
            if (region>0)
            {
                if (list.Count==0) bounds=new Bounds(site.Door,Vector3.zero);
                bounds.Encapsulate(site.Centre);
                bounds.Encapsulate(site.Door);
            }
            float d=site==select?-1:(site.Door-location).sqrMagnitude;
            if (d<best) { index=list.Count; best=d; }
            list.Add(site);
        }
        if (region>0)
        {
            bounds.Expand(new Vector3(29,0,23));
            bounds.SetMinMax(Vector3.Max(bounds.min,full.min),Vector3.Min(bounds.max,full.max));
        }
        scale=Min(View.width/bounds.size.x,View.height/bounds.size.z);
        var size=new Vector2(bounds.size.x,bounds.size.z)*scale;
        print=new Rect(View.center-size*.5f,size);
        uv=new Rect((bounds.min.x-full.min.x)/full.size.x,(bounds.min.z-full.min.z)/full.size.z,
                    bounds.size.x/full.size.x,bounds.size.z/full.size.z);
        Labels();
    }

    void Labels(bool retain=false)
    {
        bool pinned=tags.TryGetValue(Selected,out var mark) && retain;
        tags.Clear();
        if (region==0 && sheet.Old) IndexMargins();
        if (pinned && !tags.ContainsKey(Selected) && !TouchesLabel(mark)) tags[Selected]=mark;
        else Label(Selected);
        if (region==0 && sheet.Old) return;
        foreach (var site in list)
            if (site.form is "field" or "gate" or "dock" || site.id=="Culture") Label(site);
        foreach (var site in list)
            if (site.Collectible || site.Open || site.form=="road") Label(site);
        if (region==0) return;
        for(int i=Page*Lines;i<Min(list.Count,(Page+1)*Lines);i++) Label(list[i]);
        foreach(var site in list) Label(site);
    }

    static string Title(Site site)
    {
        if (site.id is "NorthStacks" or "SouthStacks" or "Annex" or "Pavilion")
            return site.title.Substring(site.title.IndexOf('·')+1).Trim();
        if (site.id is "EastStaffOne" or "EastStaffTwo") return site.title;
        return (site.form=="gate"?site.title:site.Label).Split('·')[0].Trim();
    }

    // A long narrow campus leaves clear margins above and below the plan.
    // Keep the principal gates, museum and the central crossing in longitude order.
    void IndexMargins()
    {
        PutRow(View.y+19,"Chulan","WestLibrary","Museum","WestGate","Enterprise","Courtyard","EastGate");
        PutRow(View.yMax-35,"WestGym","WestField","WestCanteen","Crossing","Green","EastField","International");
        void PutRow(float y,params string[] places)
        {
            float cell=(View.width-37)/places.Length;
            for(int i=0;i<places.Length;i++)
            {
                var site=list.Find(p=>p.id==places[i]);
                if (site==null) continue;
                float width=Title(site).Length*15+16;
                tags[site]=new Rect(View.x+32+(i+.5f)*cell-width*.5f,y,width,25);
            }
        }
    }

    bool TouchesLabel(Rect r)
    {
        var padded=new Rect(r.x-3,r.y-3,r.width+6,r.height+6);
        foreach (var mark in tags.Values)
            if (padded.Overlaps(mark)) return true;
        return false;
    }

    bool HasRoom(Rect r)
    {
        if (TouchesLabel(r) || r.Overlaps(new Rect(69,164,31,56))) return false;
        var padded=new Rect(r.x-6,r.y-6,r.width+12,r.height+12);
        if (padded.Contains(Project(location))) return false;
        foreach (var other in list)
            if (padded.Contains(Project(other.Door))) return false;
        return true;
    }

    // Reserve every door. In a dense courtyard the active caption can move
    // into the paper margin while its leader still ends at the correct pin.
    void Label(Site site)
    {
        if (tags.ContainsKey(site)) return;
        var p=Project(site.Door);
        float width=13;
        foreach(char c in Title(site)) width+=c>127 ? 15 : c==' ' ? 5 : 9;
        for(int n=0;n<(region==0?10:18);n++)
        {
            float x=n<2 ? -width/2 : (n&1)==0 ? 11 : -width-11;
            float y=n==0?-36:n==1?11:-12+(n/2%2==1?-1:1)*(n/4)*31;
            if (n>=14) x=(n&1)==0 ? 36 : -width-36;
            var r=new Rect(Clamp(p.x+x,View.x,View.xMax-width),Clamp(p.y+y,View.y,View.yMax-25),width,25);
            if (!HasRoom(r)) continue;
            tags[site]=r;
            return;
        }
        if (site!=Selected) return;
        // A tight cluster may leave none of the immediate slots free.
        float best=float.PositiveInfinity;
        Rect mark=default;
        for(float y=View.y;y<=View.yMax-25;y+=8)
        for(float x=View.x;x<=View.xMax-width;x+=12)
        {
            var r=new Rect(x,y,width,25);
            float cost=(r.center-p).sqrMagnitude;
            if (cost>=best || !HasRoom(r)) continue;
            best=cost;
            mark=r;
        }
        if (!float.IsInfinity(best)) tags[site]=mark;
    }

    int Pick(Vector2 cursor)
    {
        foreach(var pair in tags)
            if (pair.Value.Contains(cursor)) return list.IndexOf(pair.Key);
        int nearest=-1;
        float best=12*12;
        for(int i=0;i<list.Count;i++)
        {
            float d=(Project(list[i].Door)-cursor).sqrMagnitude;
            if (d<best) { best=d; nearest=i; }
        }
        return nearest;
    }

    // Return a door only after explicit selection. Zone and page changes do not
    // move a character or award a visit.
    internal Site Input(ExploreJournal ui, Keyboard k, out bool close)
    {
        close=k!=null && (k.tabKey.wasPressedThisFrame || k.mKey.wasPressedThisFrame);
        if (close) return null;
        if (Book.Open)
        {
            var site=Book.Input(ui,k);
            if (site!=null) Focus(site.zone+1,site);
            return null;
        }
        close=ui.Hit(Close) || k!=null && k.escapeKey.wasPressedThisFrame;
        if (close) return null;
        if (ui.Hit(CampusStampBook.TabRect) || k!=null && k.pKey.wasPressedThisFrame)
        {
            Book.Show(Selected);
            return null;
        }
        for(int i=0;i<4;i++)
            if (ui.Hit(Zone(i))) { Focus(i,Selected); return null; }
        if (k!=null)
        {
            bool left=k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame;
            if (left || k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)
            {
                Focus((region+(left?3:1))%4,Selected);
                return null;
            }
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)
                Select((index+list.Count-1)%list.Count);
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)
                Select((index+1)%list.Count);
        }
        float wheel=TouchDeck.Pointer?.scroll.ReadValue().y ?? 0;
        if (ui.Hit(Earlier) || wheel>0) { Select(((Page+Pages-1)%Pages)*Lines); return null; }
        if (ui.Hit(Later) || wheel<0) { Select(((Page+1)%Pages)*Lines); return null; }

        // A mouse release and Return can reach Update together. Confirm the
        // door under that click, even if it changes the index page.
        int choice=-1;
        for (int n=0;n<Lines && Page*Lines+n<list.Count;n++)
            if (ui.Hit(Row(n))) choice=Page*Lines+n;
        if (ui.Hit(View)) choice=Pick(ui.Cursor);
        if (choice==index) return Selected;
        if (choice>=0) Select(choice);
        bool confirm=k!=null && (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame);
        return confirm || ui.Hit(Depart) ? Selected : null;
    }

    void Select(int i)
    {
        index=i;
        Labels(true);
    }

    internal void Paint(ExploreJournal ui,bool flying,string notice)
    {
        if (Book.Open) { Book.Paint(ui); return; }
        ui.Dim();
        ui.Tab(new Rect(27,29,1226,662),PaperWhite);
        ui.Box(new Rect(27,29,10,662),Seal);
        ui.Text(sheet.title+"   /   "+w.map,new Rect(59,46,620,50),26,Navy,TextAnchor.MiddleLeft);
        Book.PaintTab(ui);
        ui.Button(w.returning,Close);
        for (int i=0;i<4;i++) ui.Button(i==0?w.overview:sheet.regions[i-1],Zone(i),region==i,17);
        ui.Box(new Rect(57,155,815,408),Paper.Dye("f6e9ce"));
        ui.Crop(print,paper,uv);
        int hover=ui.Over(View) ? Pick(ui.Cursor) : -1;
        for(int i=0;i<Lines && Page*Lines+i<list.Count;i++)
            if (ui.Over(Row(i))) hover=Page*Lines+i;
        DrawInk(ui,hover);
        ui.Text(w.legend,new Rect(56,565,815,37),15,Teal);
        ui.Box(new Rect(885,63,2,535),Rule);
        ui.Text(w.marking,new Rect(905,54,186,39),14,Rust);
        for(int n=0;n<Lines && Page*Lines+n<list.Count;n++)
        {
            int i=Page*Lines+n;
            var site=list[i];
            var rect=Row(n);
            bool active=i==index;
            if (active) ui.Box(rect,Navy);
            else if (i==hover) ui.Box(rect,Wheat);
            else ui.Box(new Rect(rect.x+7,rect.yMax,rect.width-14,1),Rule);
            var tint=site.Collectible ? Seal : site.Open ? Navy : Teal;
            var dot=new Vector2(rect.x+16,rect.center.y);
            ui.Dot(dot,5,active?Gold:tint);
            if (!archive.Visited(site.id)) ui.Dot(dot,3,active?Navy:i==hover?Wheat:PaperWhite);
            ui.Text(site.title,new Rect(rect.x+31,rect.y,261,rect.height),site.title.Length>14?15:17,
                active?PaperWhite:Ink,TextAnchor.MiddleLeft);
        }
        ui.Button("‹",Earlier,false,22);
        ui.Button("›",Later,false,22);
        ui.Text(string.Format(w.mapSheet,Page+1,Pages),new Rect(984,474,138,35),18,Navy);
        ui.Button(flying?w.fly:w.nav,Depart,true);
        string info=(archive.Visited(Selected.id)?w.visited:w.notYet)+(Selected.Open?"    ·    "+w.enter:"")+
            (archive.Has(Selected.id)?"    ·    "+w.found:"");
        ui.Text(info,new Rect(905,575,295,31),15,Teal);
        ui.Box(new Rect(57,611,1143,1),Rule);
        ui.Text(notice ?? w.keys,new Rect(57,618,1143,50),18,notice==null?Rust:Seal);
    }

    void DrawInk(ExploreJournal ui,int hover)
    {
        var prev=Vector2.negativeInfinity;
        foreach(var place in archive.Data.trail)
        {
            var p=Project(place);
            if (View.Contains(prev) && View.Contains(p) && (p-prev).sqrMagnitude<scale*scale*16)
                ui.Stroke(prev,p,2,Alpha(Seal,.76f));
            prev=p;
        }
        foreach (var pair in tags)
        {
            var r=pair.Value;
            var p=Project(pair.Key.Door);
            var q=new Vector2(Clamp(p.x,r.xMin,r.xMax),Clamp(p.y,r.yMin,r.yMax));
            var color=pair.Key==Selected?Navy:Alpha(Ink,.64f);
            if (region==0 && sheet.Old && (p-q).sqrMagnitude>2500)
            {
                float y=q.y<p.y?print.y-6:print.yMax+5;
                var knee=new Vector2(p.x,y);
                ui.Stroke(p,knee,pair.Key==Selected?2:1,color);
                ui.Stroke(knee,q,pair.Key==Selected?2:1,color);
            }
            else ui.Stroke(p,q,pair.Key==Selected?2:1,color);
        }
        for(int i=0;i<list.Count;i++)
        {
            var site=list[i];
            var p=Project(site.Door);
            if (site==Selected || i==hover) ui.Dot(p,10,site==Selected?Gold:Fawn);
            ui.Dot(p,site==Selected ? 7 : 5,PaperWhite);
            ui.Dot(p,site==Selected ? 5 : 3.7f,site.Collectible?Seal:site.Open?Navy:Teal);
        }
        foreach (var pair in tags)
        {
            var rect=pair.Value;
            bool active=pair.Key==Selected;
            bool hot=hover>=0 && pair.Key==list[hover];
            ui.Box(rect,active?Navy:hot?Wheat:Alpha(PaperWhite,.94f));
            ui.Text(Title(pair.Key),rect,15,active?PaperWhite:Ink);
        }
        var here=Project(location);
        if (View.Contains(here))
        {
            ui.Dot(here,9,Ink);
            ui.Dot(here,7,Gold);
            ui.Dot(here,2,Ink);
        }
        if (print.xMin>105 || print.yMin>212 || !sheet.Old)
        {
            ui.Text(w.north,new Rect(71,165,27,23),15,Navy);
            ui.Stroke(new Vector2(84,187),new Vector2(84,216),2,Navy);
            ui.Stroke(new Vector2(84,187),new Vector2(78,203),3,Navy);
            ui.Stroke(new Vector2(84,187),new Vector2(90,203),3,Seal);
        }
    }
}
