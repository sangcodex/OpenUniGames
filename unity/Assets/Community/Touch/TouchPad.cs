using UnityEngine;
using UnityEngine.InputSystem;
using static ExploreJournal;

internal sealed class TouchPad
{
    internal struct Control
    {
        internal Rect rect;
        internal string label;
        internal Key key;
        internal bool round,primary;
    }
    readonly Control[] entries=new Control[16];
    readonly TouchText words;
    int count;
    internal Vector2 Rest {get;private set;}
    internal TouchPad(TouchText words)=>this.words=words;

    void Tile(Key key,string label,float x,float y,float w=100,bool primary=false) =>
        entries[count++]=new Control{rect=new Rect(x,y,w,57),key=key,label=label,primary=primary};

    void Coin(Key key,string label,float x,float y,float size=88,bool primary=false) =>
        entries[count++]=new Control{rect=new Rect(x-size/2,y-size/2,size,size),key=key,label=label,round=true,primary=primary};

    internal static Rect PuzzleBack(Rect bounds)
    {
        // The bridge title and linked-fold legend occupy the upper left of the page.
        var back=new Rect(bounds.x+22,bounds.y+19,99,57);
        if(back.Overlaps(new Rect(20,21,330,227)))back.y=258;
        return back;
    }

    internal void Arrange(TouchFrame frame,bool running)
    {
        count=0;
        var t=words;
        var bounds=PaperViewport.Edges;
        float right=bounds.xMax-86,bottom=bounds.yMax-99;
        Rest=new Vector2(bounds.x+147,bottom-51);
        switch(frame.Page)
        {
            case TouchPage.Menu:return;
            case TouchPage.Book:
                Rest=new Vector2(bounds.x+208,bounds.yMax-221);
                return;
            case TouchPage.Read:
                Tile(Key.Escape,t.back,bounds.x+25,bottom,119);
                Tile(Key.E,t.continueText,right-83,bottom,136,true);
                return;
            case TouchPage.Wheel:
            case TouchPage.Choice:
            case TouchPage.Puzzle:
                float x=bounds.x+149, y=bottom-44;
                if(frame.Page==TouchPage.Puzzle)
                {
                    Coin(Key.W,t.forward,x,y-81,74);
                    Coin(Key.S,t.reverse,x,y+81,74);
                    Coin(Key.H,t.hint,right,bottom-179,77);
                    Coin(Key.Z,t.undo,right-118,bottom-12,86);
                }
                if(frame.Page!=TouchPage.Choice)
                {
                    var back=PuzzleBack(bounds);
                    Tile(Key.Escape,t.back,back.x,back.y,back.width);
                }
                Coin(Key.A,t.left,x-85,y,74);
                Coin(Key.D,t.right,x+85,y,74);
                Coin(Key.E,t.submit,right,bottom-50,102,true);
                return;
            case TouchPage.Tandem:
                Coin(Key.Space,t.jump,right-124,bottom+4);
                Coin(Key.E,t.use,right,bottom-48,105,true);
                Coin(Key.Q,t.tool,right-39,bottom-161);
                Coin(Key.G,t.assist,right-148,bottom-112);
                Tile(Key.Escape,t.pause,25,133);
                Tile(Key.F,t.meet,134,133);
                if(frame.Transfer)Tile(Key.V,t.lens,243,133);
                else Tile(Key.Tab,t.skip,243,133);
                return;
        }
        if(frame.Page==TouchPage.Walk)
        {
            Tile(Key.Escape,t.pause,755,113,92);
            Tile(Key.V,t.lens,855,113,92);
            Tile(Key.N,t.night,955,113,92);
        }
        else if(frame.Exploring)
        {
            Tile(Key.Escape,t.pause,24,113);
            Tile(Key.V,t.lens,133,113);
            Tile(Key.N,t.night,242,113);
        }
        else
        {
            float top=frame.Transfer?230:111;
            Tile(Key.Escape,t.pause,24,top);
            Tile(Key.V,t.lens,133,top);
        }
        if(frame.Page==TouchPage.Ride)
        {
            if(frame.InTransit)
            {
                if(frame.CanSkip)Coin(Key.Enter,t.skip,right,bottom-54,104,true);
                return;
            }
            if(frame.Airborne)
            {
                Coin(Key.LeftCtrl,t.down,right-125,bottom+3);
                Coin(Key.Space,frame.Gliding?t.glide:t.up,right,bottom-54,104,true);
                Coin(Key.R,t.land,right-45,bottom-168);
                Coin(Key.LeftShift,t.boost,right-149,bottom-109);
            }
            else
            {
                Coin(Key.R,t.shore,right-126,bottom+3);
                Coin(Key.LeftShift,t.boost,right,bottom-54,104,true);
            }
            return;
        }
        Coin(Key.Space,t.jump,right-126,bottom+3);
        Coin(Key.E,t.use,right,bottom-52,105,true);
        if(frame.Exploring)
            Coin(Key.LeftShift,running?t.walk:t.run,right-48,bottom-165);
        else
            Coin(Key.Q,t.side,right-48,bottom-165);
        if(frame.Library)
        {
            Coin(Key.L,t.library,right-152,bottom-109);
            Coin(Key.Y,t.movie,right-252,bottom-51,81);
        }
        else if(frame.Door)Coin(Key.F,t.door,right-152,bottom-109);
        else if(frame.Card)Coin(Key.R,t.read,right-152,bottom-109);
        else if(frame.Transfer)
        {
            Coin(Key.G,t.hand,right-152,bottom-109);
            Coin(Key.F,t.meet,right-252,bottom-51,81);
        }
    }

    internal Key Pick(Vector2 point)
    {
        for(int i=0;i<count;i++)
        {
            var control=entries[i];
            var hit=control.rect;
            if(control.round)
            {
                float radius=hit.width*.5f+5;
                if((point-hit.center).sqrMagnitude<=radius*radius)return control.key;
            }
            else if(hit.Contains(point))return control.key;
        }
        return Key.None;
    }

    internal void Draw(ExploreJournal ui,TouchFrame state,Keyboard keys,Vector2 at,Vector2 axis,bool engaged)
    {
        if(state.Moving && !state.InTransit)
        {
            float r=words.radius;
            ui.Dot(at,r+10,Alpha(Navy,engaged?.64f:.36f));
            ui.Dot(at,r+6,Alpha(PaperWhite,.86f));
            ui.Dot(at,r+2,Alpha(Navy,.66f));
            for(int i=0;i<4;i++)
            {
                Vector2 d=i==0?Vector2.left:i==1?Vector2.up:i==2?Vector2.right:Vector2.down;
                Vector2 p=at+d*(r-13);
                var side=new Vector2(-d.y,d.x)*7;
                ui.Stroke(p-side,p+d*6,3,PaperWhite);
                ui.Stroke(p+side,p+d*6,3,PaperWhite);
            }
            var stick=at+axis*(r*.84f);
            ui.Dot(stick+new Vector2(1,4),34,Shadow);
            ui.Dot(stick,34,Gold);
            ui.Dot(stick,29,PaperWhite);
            ui.Dot(stick,14,engaged?Seal:Teal);
        }
        for(int i=0;i<count;i++)
        {
            var control=entries[i];
            bool held=keys[control.key].isPressed;
            var sheet=held?Gold:control.primary?Paper.Dye(Paper.Red):Alpha(Navy,.84f);
            var r=control.rect;
            if(control.round)
            {
                float radius=r.width*.5f;
                ui.Dot(r.center+new Vector2(1,4),radius,Shadow);
                ui.Dot(r.center,radius,PaperWhite);
                ui.Dot(r.center,radius-4,sheet);
            }
            else
            {
                ui.Tab(r,sheet);
                ui.Box(new Rect(r.x,r.y,5,r.height),Gold);
            }
            ui.Text(control.label,r,control.primary?25:21,held?Navy:PaperWhite);
        }
    }
}
