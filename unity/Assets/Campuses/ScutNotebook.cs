using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;
using static UnityEngine.Mathf;
using Activity=ScutGuide.Stop;

public sealed partial class CampusVisit
{
    bool incorrect;
    static Rect TicketChoice(int i) => new(342+i*307,368,288,60);
    static Rect StoreyRow(int i) => new(198,172+i*51,452,44);
    static Rect ScutBack => new(956,90,117,41);
    static readonly Color Courtyard=Paper.Dye("a6c8c6"), Timber=Paper.Dye("daac80");

    bool CheckTicket(Keyboard k, Activity activity)
    {
        for(int i=0;i<2;++i)
        {
            if (!ui.Hit(TicketChoice(i)) && !(k!=null && (i==0?k.digit1Key:k.digit2Key).wasPressedThisFrame))continue;
            if (i==activity.answer) { incorrect=false;return true; }
            incorrect=true;
            sound.Turn();
        }
        return false;
    }

    void TicketPage(Activity a)
    {
        var d=W.directory;
        var index=Array.IndexOf(sheet.guide.stops,a)+1;
        ui.Dim();
        ui.Tab(new Rect(293,128,694,464),PaperWhite);
        ui.Box(new Rect(293,128,9,464),Teal);
        ui.Text(d.scutHunt+"    /    "+index.ToString("00")+"    \u00b7    "+a.heading,new Rect(342,160,492,40),18,Teal,TextAnchor.MiddleLeft);
        ui.Text(a.floor+"F",new Rect(837,160,94,40),24,Seal,TextAnchor.MiddleRight);
        ui.Text(a.title,new Rect(342,211,604,53),28,Navy,TextAnchor.MiddleLeft);
        ui.Box(new Rect(342,279,591,2),Rule);
        ui.Text(a.action,new Rect(342,296,601,52),21,Ink,TextAnchor.MiddleLeft);
        for(int i=0;i<2;++i)
        {
            var row=TicketChoice(i);
            ui.Button((TouchDeck.Enabled?"":(i+1)+"    ")+a.options[i],row,ui.Over(row),18);
        }
        if(incorrect)ui.Text(d.wrongTicket,new Rect(341,433,602,39),17,Seal);
        ui.Button(d.returnScene,ActivityBack);
        ui.Text(a.building.names[a.floor-1],new Rect(612,481,288,49),17,Teal);
    }

    // The plan uses the same actual furniture rectangles and voids as the
    // paper model. Its top edge is the rear wall, independent of building yaw.
    void ScutFloorPage()
    {
        var d=W.directory;
        var h=room.house;
        int now=h.Floor(Here), selected=choice;
        for(int i=0;i<h.Count;i++) if(ui.Over(StoreyRow(i)))selected=i;
        ui.Dim();
        ui.Tab(new Rect(164,60,950,594),PaperWhite);
        ui.Box(new Rect(164,60,10,594),Teal);
        ui.Text(room.title,new Rect(198,79,490,54),26,Navy,TextAnchor.MiddleLeft);
        ui.Text(d.floorsTab,new Rect(693,80,244,52),19,Teal,TextAnchor.MiddleLeft);
        ui.Button(d.back,ScutBack,false,17);
        ui.Box(new Rect(198,148,877,2),Rule);
        ui.Box(new Rect(671,172,2,401),Rule);
        int count=0;
        for(int i=0;i<h.Count;i++)
        {
            Rect row=StoreyRow(i);
            bool current=now==i && !h.OnStair(Here), known=Data.floors.Contains(ScutFloorId(room.house,i));
            bool focus=i==selected;
            if(known)count++;
            ui.Box(row,focus?Navy:Alpha(Wheat,.37f));
            ui.Box(new Rect(row.x,row.y,5,row.height),current?Seal:focus?Gold:Fawn);
            ui.Text((i+1)+"F",new Rect(row.x+10,row.y,55,row.height),18,focus?Gold:Rust);
            ui.Text(h.names[i],new Rect(row.x+78,row.y,265,row.height),18,focus?PaperWhite:Navy,TextAnchor.MiddleLeft);
            string state=current?d.currentFloor:known?d.visited:d.unvisited;
            ui.Text(state,new Rect(row.xMax-104,row.y,99,row.height),15,focus?Gold:Teal);
        }
        ui.Text((selected+1)+"F    "+h.names[selected],new Rect(696,167,378,43),19,Navy,TextAnchor.MiddleLeft);
        var pad=new Rect(694,219,379,260);
        ui.Box(pad,Alpha(Wheat,.33f));
        float scale=Min(334/room.w,207/room.d);
        var centre=pad.center-new Vector2(0,3);
        Vector2 At(float x,float z) => centre+scale*new Vector2(x,-z);
        void PlanBox(float x,float z,float w,float dVal,Color color)
        {
            var area=new Vector2(Max(1.5f,scale*w),Max(1.5f,scale*dVal));
            ui.Box(new Rect(At(x,z)-area*.5f,area),color);
        }
        PlanBox(0,0,room.w,room.d,Navy);
        PlanBox(0,0,room.w-.32f,room.d-.32f,PaperWhite);
        if (h.layout!=null && selected<h.layout.Length)
        {
            var plan=h.layout[selected].rects;
            for(int j=0;j+4<plan.Length;j+=5)
                PlanBox(plan[j],plan[j+1],plan[j+2],plan[j+3],plan[j+4]==1?Courtyard:Timber);
        }
        bool rotated=Abs(h.angle-90)<.5f;
        float length=h.run+h.landing;
        PlanBox(h.x+(rotated?length/2:0),h.z+(rotated?0:length/2),rotated?length:h.half*2,rotated?h.half*2:length,Teal);
        for(int j=1;j<9;j++)
        {
            float v=h.run*j/9;
            PlanBox(h.x+(rotated?v:0),h.z+(rotated?0:v),rotated?.06f:h.half*1.7f,rotated?h.half*1.7f:.06f,PaperWhite);
        }
        if (selected==0)PlanBox(0,-room.d/2,2.27f,.43f,Gold);
        var pos=At(h.aims[selected*2],h.aims[selected*2+1]);
        ui.Dot(pos,6.2f,Gold);ui.Dot(pos,3.35f,PaperWhite);
        if(now==selected)
        {
            var local=room.Local(Here);var loc=At(local.x,local.z);
            ui.Dot(loc,7.4f,PaperWhite);ui.Dot(loc,5.6f,Seal);
        }
        foreach(var e in ScutEvents)
            if(e.destination==room.id && e.floor-1==selected && Data.accepted.Contains(e.key))
            {
                var goal=At(e.goalX,e.goalZ);
                ui.Dot(goal,8,Teal);ui.Dot(goal,4.1f,Gold);
            }
        void Legend(int i,string text,Color ink)
        {
            float x=706+i*95;
            ui.Dot(new Vector2(x,509),5.5f,ink);
            ui.Text(text,new Rect(x+12,491,80,36),15,Navy,TextAnchor.MiddleLeft);
        }
        Legend(0,d.currentPos,Seal);Legend(1,d.stairLegend,Teal);Legend(2,d.atriumLegend,Courtyard);Legend(3,d.arrivalLegend,Gold);
        ui.Text(string.Format(d.exploredFloors,count,h.Count),new Rect(694,539,377,34),17,Teal);
        ui.Box(new Rect(198,588,877,2),Rule);
        ui.Text(TouchDeck.Enabled?d.scutFloorsFooterTouch:d.scutFloorsFooter,new Rect(198,598,877,39),16,Rust);
    }
}
