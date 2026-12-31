using UnityEngine;

public partial class FishRoom
{
    bool pending,menuPress,dragging,returnAfterShow;
    Vector2 origin,previous;
    Vector3 dragPoint,dragStart;
    float dragRoll,dropHeight,travel,startTime,pokeTime=-20;
    int pokes;
    Show recent;
    bool Hiding=>Performance==Show.Hide||Performance==Show.Boo;
    Vector2 Pixel(Vector2 screen)=>new Vector2(screen.x*View.pixelWidth/Screen.width,screen.y*View.pixelHeight/Screen.height);
    bool OnPet(Vector2 pixel)
    {
        var d=Offset(pixel)/actor.transform.localScale.x;
        return Mathf.Abs(d.x)<.366f&&d.y>=-.012f&&d.y<.965f;
    }
    public void Pointer(Vector2 screen,bool pressed)
    {
        if(hud.Current==PetHud.Panel.Voice&&!pressed){hud.DragVoice(screen);return;}
        if(AtGlass&&!pressed){hud.MoveGlass(screen);return;}
        if(pressed)menuPress=!InStudio&&hud.Click(screen);
        if(menuPress||hud.IsOpen)return;
        var pixel=Pixel(screen);
        if(pressed){
            pending=!InStudio&&!Hiding&&Activity=="Idle"&&OnPet(pixel);
            if(!pending){Tap(pixel);return;}
            origin=previous=pixel;startTime=Time.time;travel=0;
            dragStart=PetPosition;dragRoll=0;
        }
        if(!pending){if(!pressed)AimGaze(pixel);return;}
        if(Activity!="Idle"){pending=false;dragging=false;return;}
        AimGaze(pixel);
        float unit=2*View.orthographicSize/View.pixelHeight/actor.transform.localScale.x;
        travel+=Vector2.Distance(previous,pixel)*unit;
        Vector2 delta=(pixel-origin)*unit;
        if(!dragging&&(Mathf.Abs(delta.y)>.112f||delta.magnitude>.41f||
            (Offset(origin).y<actor.transform.localScale.x*.43f&&delta.magnitude>.08f))){
            dragging=true;pokes=0;Perform(Show.Held);
        }
        if(dragging){
            dragPoint=dragStart;
            dragPoint.x=Mathf.Clamp(dragStart.x+delta.x*baseScale,-.67f,.67f);
            dragPoint.y=Mathf.Clamp(.09f+delta.y*baseScale,0,.65f);
            dragRoll=Mathf.Lerp(dragRoll,Mathf.Clamp((previous.x-pixel.x)*unit*225,-23,23),.35f);
        }
        previous=pixel;
    }
    public void Release(Vector2 screen,bool cancel=false)
    {
        if(hud!=null&&hud.Current==PetHud.Panel.Voice)hud.EndVoiceDrag();
        if(AtGlass)hud.ReleaseChat(screen,cancel);
        if(!pending)return;
        if(!cancel)Pointer(screen,false);
        pending=false;
        if(dragging){
            dragging=false;
            RemoveOffset();
            if(Performance!=Show.Held)return;
            if(cancel){Play("Idle",0);return;}
            dropHeight=dragPoint.y;dragPoint.y=0;
            actor.transform.position=dragPoint;
            Life.lastTouch=Life.clock;
            Perform(Show.Land);
        }
        else if(!cancel&&!hud.IsOpen&&Activity=="Idle"){
            if(travel>.092f||Time.time-startTime>.42f)Stroke();
            else Tap(origin);
        }
    }
    Show Pick(Show a,Show b)
    {
        recent=recent==a?b:recent==b?a:Random.value<.5f?a:b;
        return recent;
    }
    void Stroke()
    {
        pokes=0;
        Life.lastTouch=Life.clock;
        bool repeat=Life.clock-Life.lastStroke<6;
        Life.RememberDay("被摸了摸头");Life.strokes++;Life.lastStroke=Life.clock;
        Perform(repeat?Pick(Show.Purr,Show.Bashful):Show.Pat,true);
        Life.Feel("开心",55);Save();
    }
    void Reveal()
    {
        pokes=0;Perform(Show.Retort);
        Life.Note("捉迷藏被发现了");Life.Feel("得意",30);Save();
    }
    void Poke(Vector2 delta)
    {
        Life.RememberDay("被戳了一下");
        AimGaze(PixelFromDelta(delta));
        pokes=Time.time-pokeTime<1.75f?pokes+1:1;
        pokeTime=Time.time;
        if(pokes>=4){
            pokes=0;
            if(Life.clock-Life.lastHide>=75){
                Life.lastHide=Life.clock;Perform(Show.Hide);
            }else Perform(Show.Spin,true);
        }else if(pokes==3){
            Life.Feel("气鼓鼓",40);Perform(Show.Cross,true);
        }else if(pokes==2){
            Perform(Show.Huffy,true);Life.Feel("不满",20);
        }else{
            bool grumpy=Life.Feeling=="气鼓鼓"||Life.Feeling=="生闷气";
            Show id=grumpy?Pick(Show.Huffy,Show.Spin):Life.fullness<25?Pick(Show.Search,Show.Curious):
                delta.y<.43f?Pick(Show.Tickled,Show.Spin):Mathf.Abs(delta.x)>.21f?Pick(Show.Squint,Show.Tickled):Pick(Show.Curious,Show.Squint);
            if(id==Show.Search&&Life.clock-Life.lastSearch<70)id=Show.Curious;
            if(id==Show.Search)Life.lastSearch=Life.clock;
            Perform(id,true);
        }
        Save();
    }
    Vector2 PixelFromDelta(Vector2 d)=>(Vector2)View.WorldToScreenPoint(PetPosition)+d*(actor.transform.localScale.x*View.pixelHeight/(2*View.orthographicSize));
    public void ShareMeal()
    {
        if(Activity=="Sleep"||Activity=="Wake"||Activity=="Climb"||Life.caught||InStudio){
            Say("等我一小会儿哦。");return;
        }
        Play("Idle",0);Life.lastShare=Life.clock;Life.lastTouch=Life.clock;
        Perform(Show.Share);Save();
    }
    public void BeginDrawing()
    {
        if(Activity=="Sleep"||Activity=="Wake"||Activity=="Climb"||Life.caught)return;
        Play("Idle",0);Life.lastDraw=Life.clock;Perform(Show.Draw);Save();
    }
    void ChooseActivity()
    {
        long now=Life.clock;
        if(Life.caught){Catch();return;}
        int hour=System.DateTimeOffset.FromUnixTimeSeconds(now).ToLocalTime().Hour;
        bool sleepy=Life.night||hour>=22||hour<7;
        if(Life.energy<22&&now-Life.lastNap>90){Visit("Bed");return;}
        if(!sleepy&&TryGameInvite())return;
        if(TryRoutine()||TryMoodIdle())return;
        if(Life.fullness<25&&now-Life.lastSearch>=75){
            Life.lastSearch=now;Perform(Show.Search);Save();return;
        }
        // Weighted reservoir sampling avoids allocation and immediate repeats.
        float sum=0;string pick=null;
        void Offer(string name,float weight){
            if(weight<=0||name==Life.lastRoutine)return;
            sum+=weight;if(Random.value*sum<weight)pick=name;
        }
        if(Room.Painting&&!Life.hideArt&&!sleepy&&now-Life.lastArtVisit>300)Offer("Picture",4);
        Offer("Stretch",2);Offer("Nod",sleepy?5:1);Offer("Hum",2);
        Offer("Hello",now-Life.lastStroke<120?3:1);
        Offer("Jump",sleepy?.3f:1);Offer("Read",2);Offer("Walk",2);
        if(now-Life.lastNap>=150)Offer("Bed",sleepy?4:1);
        if(now-Life.lastHide>=180)Offer("Hide",1.5f);
        if(Life.fullness>=70&&now-Life.lastShare>=300)Offer("Share",2.4f);
        if(now-Life.lastDraw>=120)Offer("Draw",3);
        if(Life.energy>30)Offer("Game",1.4f);
        Life.lastRoutine=pick;
        switch(pick){
            case "Picture":VisitPainting();break;
            case "Bed":case "Read":Visit(pick);break;
            case "Game":Visit("Game",true);break;
            case "Walk":Walk(Home+Vector3.right*(PetPosition.x>0?-.36f:.36f));break;
            case "Share":Life.lastShare=now;Perform(Show.Share);break;
            case "Draw":BeginDrawing();break;
            case "Hide":Life.lastHide=now;Perform(Show.Hide);break;
            case "Jump":Perform(Show.Leap);break;
            case "Hello":Perform(Show.Hello);break;
            case "Nod":Perform(Show.Nod);break;
            case "Hum":Perform(Show.Hum);break;
            default:Perform(Show.Stretch);break;
        }
        Save();
    }
}
