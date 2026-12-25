using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;

public partial class Letter
{
    void PairRoutes()
    {
        var t=MenuText.Text;
        Dim(.49f);
        Picture("Flyleaf",98,28,1084,660);
        BookType(t.modes[1],new Rect(183,75,337,59),39,Blue,TextAnchor.MiddleLeft);
        Face(t.postmark,new Rect(661,86,425,48),21,Petrol,TextAnchor.MiddleRight);
        Face(t.lan,new Rect(187,152,760,42),17,Buckram);
        for(int i=0;i<3;i++)
        {
            var row=new Rect(184+305*i,211,294,270);
            bool active=optionFocus==i||row.Contains(Event.current.mousePosition);
            Plate(row,Print("CardStock"),active?Blue:Ghost);
            Picture(i==0?"Places/FlightGate":i==1?"Places/SunField":"Places/InkLake",row.center.x-70,row.y+1,140,140);
            Face("0"+(i+1),new Rect(row.x+19,row.y+12,60,32),17,active?Gold:Berry);
            BookType(t.dual[i],new Rect(row.x,row.y+125,row.width,48),28,active?Cream:Blue);
            Face(t.dualNotes[i],new Rect(row.x+18,row.y+177,row.width-36,63),17,active?Ghost:Petrol,TextAnchor.MiddleCenter,true);
            if(Hit(row)){SelectRoute(i);return;}
        }
        var ynu=YnuStarsStory.Text;
        var visit=WeekendVisitCopy.Text;
        var ynuButton=new Rect(184,494,444,46);
        var visitButton=new Rect(644,494,444,46);
        if(Flag(ynuButton,ynu.entryButton,false,16,Berry)){LaunchYnuStarsRoute();return;}
        if(Flag(visitButton,visit.entryButton,false,16,Petrol)){OpenWeekendVisitRoute();return;}
        Face(ynu.entryHint,new Rect(188,542,436,24),13,Buckram);
        Face(visit.entryHint,new Rect(648,542,436,24),13,Buckram);
        if(Flag(new Rect(190,577,223,46),t.backSchool,optionFocus==3,18))SelectRoute(3);
        Face(t.routeKeys,new Rect(590,577,494,46),17,Buckram,TextAnchor.MiddleRight);
    }
    void JourneyHud(TandemDriver room)
    {
        var s=room.State;var words=room.Story;var stop=words.At(s);
        if(room.Local&&pairWorld!=null&&!pairWorld.Sharing)
        {
            var frame=PaperViewport.Edges;
            Fill(638,frame.y,4,frame.height,Blue);
            Fill(639,frame.y,2,frame.height,Ghost);
        }
        if(s.finished)
        {
            Dim(.47f);
            Picture("Flyleaf",135,64,1010,602);
            BookType(words.final,new Rect(221,163,846,51),29,Blue);
            Picture("EveningPostcard",231,235,390,260);
            Face(words.sent,new Rect(663,237,371,98),23,Berry,TextAnchor.MiddleLeft,true);
            Face(words.replies[s.ending],new Rect(663,344,361,123),20,Blue,TextAnchor.MiddleLeft,true);
            if(room.SaveFault)Face(room.Book.saveFault,new Rect(636,466,419,45),17,Berry);
            if(Flag(new Rect(691,514,314,51),room.Book.withdraw,true))room.Back();
            return;
        }
        if(s.paused||room.Frozen)
        {
            Dim(.38f);
            Card(298,149,684,423);
            BookType(room.Frozen?room.Book.frozen:room.Book.pause,new Rect(320,189,641,64),32,Blue);
            Face(words.help,new Rect(338,263,609,66),18,Petrol,TextAnchor.MiddleCenter,true);
            Face(words.turn,new Rect(338,326,609,40),17,Buckram,TextAnchor.MiddleCenter);
            if(!room.Frozen&&Flag(new Rect(461,389,358,51),room.Book.resume,true))room.SwitchPause=true;
            if(Flag(new Rect(461,457,358,49),room.Book.withdraw))room.Back();
            return;
        }
        if(room.Local||room.Hosting)JourneyLens(room,true,room.Local?0:320);
        if(room.Local||!room.Hosting)JourneyLens(room,false,room.Local?640:320);
        if(s.waiting||s.clear)
        {
            Card(236,505,808,174);
            BookType(stop.title,new Rect(260,515,760,45),25,Blue);
            string prompt=s.clear?stop.reply:room.Local?words.ready:room.Book.connect;
            Face(prompt,new Rect(275,552,730,54),18,Petrol,TextAnchor.MiddleCenter,true);
            if(s.clear&&s.exit<1)Fill(326,611,628*s.exit,4,BrassInk);
            if(room.Local)
            {
                string left=s.fireReady?room.Book.agreement:s.clear?words.depart:room.Book.begin;
                string right=s.waterReady?room.Book.agreement:s.clear?words.depart:room.Book.begin;
                Write((s.clear?words.names[0]:room.Book.looks[s.fireSkin])+" · E   "+left,261,610,350,43,18,Berry);
                Write((s.clear?words.names[1]:room.Book.looks[s.waterSkin])+" · Enter   "+right,660,610,356,43,18,Petrol);
            }
            else
            {
                if(s.waiting&&!room.OwnReady)DressRow(room,281,607);
                if(s.clear)Write(words.depart,277,607,342,46,18,Blue);
                if(Flag(new Rect(673,607,316,46),room.OwnReady?words.waiting:s.clear?words.depart:room.Book.ready,true,17))room.MarkReady=true;
            }
            return;
        }
        if(s.beatTime<words.readTime*2)
        {
            bool first=s.beatTime<words.readTime;
            Picture("Band",214,529,852,54,Cream);
            Face(words.names[first?0:1],new Rect(258,531,107,49),17,first?Berry:Petrol);
            Face(first?stop.lineA:stop.lineB,new Rect(371,531,649,49),19,Blue);
        }
        if(room.SaveFault)Face(room.Book.saveFault,new Rect(344,464,592,38),18,Berry,TextAnchor.MiddleCenter);
    }
    void JourneyLens(TandemDriver room,bool fire,float x)
    {
        var state=room.State;var story=room.Story;var stop=story.At(state);
        int role=fire?0:1;
        string ink=fire?Berry:Petrol;
        var target=fire?state.fireGoal:state.waterGoal;
        var position=fire?state.fire:state.water;
        bool near=fire?state.nearA:state.nearB;
        string place=fire?stop.placeA:stop.placeB;
        string heading=story.names[role]+"    /    "+place;
        Picture("Band",x+32,26,576,59,Blue);
        Face(heading,new Rect(x+63,30,363,47),19,Cream);
        Face(story.focus[room.View]+"  V",new Rect(x+388,29,181,48),16,Ghost,TextAnchor.MiddleRight);
        for(int i=0;i<story.stops.Length;i++)Fill(x+61+65*i,77,61,4,i<=state.chapter*2+state.beat?Gold:Buckram);
        if(state.waiting||state.clear)return;
        var eye=pairWorld.Lens(fire);
        var point=eye.WorldToViewportPoint(target+Vector3.up*2.4f);
        string label=near?story.near:CeilToInt((target-position).magnitude)+" m";
        if(!near)
        {
            float u=point.z>0?point.x:point.x<.5f?1:0;
            float px=room.Local?x+Clamp(u*640,74,566):Clamp(u*1280,85,1195);
            float py=point.z>0?Clamp((1-point.y)*720,121,449):433;
            Picture("Stub",px-54,py-21,108,40,ink);
            string arrow=point.z<0?"↓":u<.06f?"←":u>.94f?"→":"◇";
            Write(arrow+"  "+label,px-54,py-21,108,40,16,Cream);
        }
        string task=fire?stop.taskA:stop.taskB;
        bool done=fire?state.firePress:state.waterPress;
        string mark=(fire?state.blockedA:state.blockedB)?story.stalled:(fire?state.movingA:state.movingB)?story.walking:near?story.near:story.reach;
        int value=fire?state.fireVote:state.waterVote;
        if(stop.kind==AfterClass.Activity.Cipher)
            mark=story.signal+"  "+story.signs[fire?stop.codeB:stop.codeA]+"      /      "+story.knot+"  "+story.signs[value]+(done?"  ✓":"");
        if(stop.kind==AfterClass.Activity.Supper)mark=story.menus[value];
        if(stop.kind==AfterClass.Activity.Flight)
        {
            if(!fire)task=state.handed?story.land:story.launch;
            else if(state.handed)
            {
                task=state.primed>=1?story.waiting:story.steer;
                mark=state.retry>0?story.miss:story.aim+"  "+state.gates+" / "+story.ringU.Length;
            }
        }
        if(stop.kind==AfterClass.Activity.Exposure)mark=state.shield?story.light:story.again;
        if(stop.kind==AfterClass.Activity.Search&&done)mark=story.received;
        bool following=fire?state.movingA:state.movingB;
        bool guiding=following&&!near;
        float y=guiding?638:590;
        string controls=room.Local?story.keys[role]:story.solo;
        if(guiding)
        {
            Picture("Band",x+84,y,472,49,Blue);
            Face(story.walking+"     /     "+place+"     "+label,new Rect(x+102,y+2,436,44),17,Cream,TextAnchor.MiddleCenter);
            return;
        }
        Card(x+35,y,570,106);
        Face(task,new Rect(x+52,y+6,536,29),18,Blue,TextAnchor.MiddleCenter);
        Face(mark,new Rect(x+55,y+33,530,29),16,ink,TextAnchor.MiddleCenter);
        Fill(x+73,y+64,494,3,"dfc5a2");
        if(state.progress>0)Fill(x+73,y+64,494*state.progress,3,ink);
        if(!TouchDeck.Enabled)Face(controls,new Rect(x+52,y+67,536,31),14,Blue,TextAnchor.MiddleCenter);
    }
}
