using System.Collections.Generic;
using UnityEngine;

// Normalised layout shared by mouse and touch, independent of the desktop render target.
public sealed partial class PetHud
{
    readonly FishRoom room;
    readonly Font font;
    GUIStyle style;
    readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
    float unit,w,h,ox,oy;
    int page;
    public enum Panel { Closed, Feed, Chat, Games, Diary, Settings, Journal, Key, Board, Echo, Memory, Voice, Gomoku, Rhythm, Sketch, Stack, Decor }
    public Panel Current {get;private set;}
    public bool IsOpen=>Current!=Panel.Closed;
    Panel returnTo;
    readonly string[] names={"喂食","聊天","小游戏","日记","设置"};
    readonly string[] art={"Feed","Chat","Games","Diary","Settings","Pudding","Key","Log","Calm","Angry","Dream","Happy","Hungry"};
    readonly Texture2D[] icons;
    float opened;
    float Dock=>h-(Current==Panel.Rhythm&&MusicGame.Live||SketchPlaying?4:79);
    float Top=>Current==Panel.Journal?(h-410)*.5f:Dock-213;
    string draft="",keyDraft="";
    public bool ChatError;
    bool invalidKey;
    GUIStyle entry;
    public void OpenBoard()=>Open(Panel.Board);
    const float Step=77;
    const string Muted="63769D";
    const string Ink="303964",Paper="FFFDF6",Teal="31B4B4";
    public PetHud(FishRoom room)
    {
        this.room=room;
        icons=new Texture2D[art.Length];
        for(int i=0;i<icons.Length;i++)icons[i]=Resources.Load<Texture2D>("Harbor/"+art[i]);
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","Noto Sans CJK SC","Noto Sans SC","Droid Sans Fallback","Arial"},28);
    }
    void Measure()
    {
        var safe=Screen.safeArea;
        unit=Mathf.Max(.25f,Mathf.Min(safe.width/420f,safe.height/475f));
        w=420;h=safe.height/unit;ox=safe.center.x-w*unit/2;oy=Screen.height-safe.yMax;
    }
    Rect R(float x,float y,float width,float height)=>new Rect(ox+x*unit,oy+y*unit,width*unit,height*unit);
    Color C(string hex)
    {
        if(!colors.TryGetValue(hex,out var c))
        {
            ColorUtility.TryParseHtmlString("#"+hex,out c);colors[hex]=c;
        }
        return c;
    }
    void Box(float x,float y,float width,float height,string c,float radius=0)
    {
        GUI.DrawTexture(R(x,y,width,height),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,C(c),0,radius*unit);
    }
    void Card(float x,float y,float width,float height,float radius=17)
    {
        Box(x,y+3,width,height,"3B377932",radius);
        Box(x,y,width,height,"FFFFFF",radius);
        Box(x+1.5f,y+1.5f,width-3,height-3,Paper,radius-1.5f);
    }
    void Text(string text,float x,float y,float width,float height,float size,string color=Ink,bool bold=false,TextAnchor anchor=TextAnchor.MiddleCenter)
    {
        if(style==null)style=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),wordWrap=false};
        style.normal.textColor=C(color);style.alignment=anchor;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        style.fontSize=Mathf.Max(8,Mathf.RoundToInt(size*unit));
        GUI.Label(R(x,y,width,height),text,style);
    }
    void Dot(float x,float y,float d,string color)=>Box(x-d/2,y-d/2,d,d,color,d/2);
    void Meter(float y,string text,float value,string color)
    {
        Text(text,19,y,32,20,12,Ink,true);
        Text(Mathf.RoundToInt(value).ToString(),110,y,27,20,12,color,true);
        Box(55,y+7,55,7,"E3E7F5",3);
        Box(55,y+7,Mathf.Max(2,value*.55f),7,color,3);
    }
    void Icon(int id,float cx,float cy,float size)
        =>GUI.DrawTexture(R(cx-size/2,cy-size/2,size,size),icons[id]);
    void Open(Panel panel)
    {
        room.DropInvite();
        if(Current==Panel.Decor&&panel!=Panel.Decor)room.RestoreDecor();
        if(OnBoard&&panel!=Current){
            if(Current==Panel.Gomoku){CancelGomokuInput();room.Five.Close();}
            if(Current==Panel.Sketch){sketch.Dispose();sketch=null;}
            if(Current==Panel.Rhythm)MusicGame.CloseGame();
            room.LeaveBoard();
        }
        if(Current==Panel.Voice){EndVoiceDrag();room.FinishVoice(false);}
        if(panel==Panel.Voice||panel==Panel.Echo)room.FinishVoice(false);
        if(OnGlass&&GlassTab(panel)){SwitchGlass(panel);return;}
        if(OnGlass){CancelGlassGesture();room.LeaveChat();question=null;}
        if(GlassTab(panel)){
            if(room.PlayingTogether){Close();return;}
            room.EnterChat(panel==Panel.Board);ResetGlassPage(panel);
            ChatNotice=null;chatScroll=0;confirmClear=false;scrolling=showAnswerStart=false;
        }
        if(panel==Panel.Memory){historyPage=0;gameTab=false;longTab=true;confirmClear=false;detail=null;memoryMode=0;}
        if(Current==Panel.Echo)room.Echo.Stop();
        keyDraft="";invalidKey=false;ChatError=false;
        if(panel!=Panel.Chat&&panel!=Panel.Key){draft="";ForgetPhoto();}
        if(panel!=Panel.Chat){visiblePages.Clear();EvictPages();}
        Current=panel;
        opened=Time.unscaledTime;
        page=0;
    }
    public void Close()=>Open(Panel.Closed);
    public void Back()
    {
        if(drawerOpen){CloseTopics();return;}
        if(Current==Panel.Stack&&tower.Running&&!tower.Paused){PauseStack();return;}
        if(Current==Panel.Rhythm&&MusicGame.Calibrating){MusicGame.Calibrating=false;return;}
        if(Current==Panel.Rhythm&&!MusicGame.LibraryOpen){MusicGame.ShowLibrary();return;}
        if(Current==Panel.Sketch&&sketch.Turn>0){SketchBack();return;}
        if(OnBoard)Open(Panel.Games);
        else if(Current==Panel.Journal||Current==Panel.Echo||Current==Panel.Memory||Current==Panel.Voice)Open(Panel.Settings);
        else if(Current==Panel.Key)Open(returnTo);
        else if(OnGlass)Dismiss();
        else Close();
    }
    public bool Click(Vector2 pixel)
    {
        Measure();
        var pos=new Vector2(pixel.x,Screen.height-pixel.y);
        bool Hit(float x,float y,float width,float height)=>R(x,y,width,height).Contains(pos);
        if(Current==Panel.Decor){DecorPanel(pos);return true;}
        for(int i=0;i<5;i++)
            if(Hit(17.5f+i*Step,Dock,Step,68))
            {
                var panel=(Panel)(i+1);
                if(OnGlass&&GlassTab(panel)){
                    if(panel==Current)Dismiss();
                    else Open(panel);
                }
                else if(Current==Panel.Chat)Dismiss(panel);
                else Open(panel==Current?Panel.Closed:panel);
                return true;
            }
        if(Current==Panel.Stack){StackClick(pos);return true;}
        if(Current==Panel.Gomoku){if(pos.y<oy+Dock*unit)GomokuInput(pixel,TouchPhase.Began,-1);return true;}
        if(Current==Panel.Rhythm){MusicPress(pos,10000);return true;}
        if(Current==Panel.Board){BoardClick(pos);return true;}
        if(OnGlass){BeginGlassGesture(pos);return true;}
        if(Current==Panel.Voice){VoiceClick(pos);return true;}
        if(Current==Panel.Memory){MemoryPanel(pos);return true;}
        if(!IsOpen)
        {
            if(room.Inviting&&Hit(94,Dock-96,232,46)){
                var invitation=room.Invitation;
                int index=(int)invitation.kind;
                room.DropInvite();
                if(index==2)room.StartStarGame();
                else{Open(Panel.Games);LaunchGame(index,invitation);}
                return true;
            }
            if(!room.PlayingTogether&&Hit(161,8,98,45)){BeginDecor();return true;}
            if(Hit(355,3,59,57)){room.ToggleNight();return true;}
            if(Hit(273,8,83,49)){room.RequestDance();return true;}
            return Hit(7,3,143,65)||Hit(10,Dock,400,68);
        }
        if(Current==Panel.Echo){
            if(Hit(320,68,50,48))Close();
            else if(Hit(50,68,50,48))Back();
            else if(Hit(133,153,154,44))room.Echo.Toggle();
            else if(!Hit(46,67,328,139))Close();
            return true;
        }
        float y=Top;
        if(Hit(334,y,52,52)){Close();return true;}
        if(Hit(34,y,52,52)){Back();return true;}
        if(!Hit(32,y,356,Current==Panel.Journal?321:199)){Close();return true;}
        switch(Current)
        {
            case Panel.Journal:
                if(page>0&&Hit(38,y+274,104,46))page--;
                else if((page+1)*8<room.Life.history.Count&&Hit(278,y+274,104,46))page++;
                break;
            case Panel.Key:
                if(Hit(50,y+132,99,54)){room.Configure("");keyDraft="";invalidKey=false;}
                if(Hit(155,y+132,214,54)){
                    if(room.HasTrial&&string.IsNullOrWhiteSpace(keyDraft)){room.UseTrial();invalidKey=false;}
                    else invalidKey=string.IsNullOrWhiteSpace(keyDraft)||!room.Configure(keyDraft);
                    if(!invalidKey){keyDraft="";if(room.KeyNotice==null)Back();}
                }
                break;
        }
        return true;
    }
    void Navigation()
    {
        float y=Dock;
        Box(12,y+4,396,68,"47427343",26);
        Box(12,y,396,68,"FFFFFF",26);
        Box(14,y+2,392,64,"F0F6FF",24);
        Box(15,y+3,390,59,Paper,23);
        for(int i=0;i<5;i++)
        {
            float x=56+i*Step;
            bool on=(i==2&&OnBoard)||Current==(Panel)(i+1)||(i==4&&(Current==Panel.Journal||Current==Panel.Key||Current==Panel.Echo));
            float lift=on?3+Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-opened)*5)*Mathf.PI)*3:0;
            if(on)Box(x-33,y+4,66,57,i==0?"FFECCF":"DDEEFF",19);
            Icon(i,x,y+24-lift,on?39:35);
            if(i==1)
            {
                Dot(x+16,y+13,17,Paper);
                Icon(6,x+16,y+13,15);
            }
            Text(names[i],x-37,y+40,74,20,13,on?"285F9D":Ink,true);
        }
    }
    // One layout for painting and hit testing, even while changing the glass height.
    void GlassMenu(bool feed,float y,float height,Vector2? pos)
    {
        bool paint=!pos.HasValue;
        float step=Mathf.Min(82,(height-52)/4),top=y+43+Mathf.Max(0,(height-52-step*4)*.4f);
        bool Tile(int row,int col,int icon,string label,string hint,string tint,bool wide=false)
        {
            float left=32+182*col,width=wide?356:174,t=top+step*row,size=step-6;
            if(!paint)return R(left,t,width,size).Contains(pos.Value);
            Box(left,t+2,width,size,"35488120",15);
            Box(left,t,width,size,"FFFFFFE8",15);
            float d=Mathf.Min(42,size-7);
            Dot(left+27,t+size/2,d,tint);
            Icon(icon,left+27,t+size/2,d*.79f);
            Text(label,left+54,t+size*.5f-20,width-57,23,14,Ink,true,TextAnchor.MiddleLeft);
            Text(hint,left+54,t+size*.5f+1,width-57,19,11,Muted,false,TextAnchor.MiddleLeft);
            if(wide)Text("›",left+310,t,42,size,22,Muted,true);
            return false;
        }
        if(feed){
            if(paint){
                Box(32,top,356,step-6,"FFFAF0EA",15);
                Text("饱食度",42,top,67,step-6,14,"905830",true);
                Box(112,top+step/2-8,198,10,"EDDFCE",5);
                Box(112,top+step/2-8,room.Life.fullness*1.98f,10,"FFA960",5);
                Text($"{room.Life.fullness:0}%",315,top,66,step-6,14,"905830",true);
            }
            if(Tile(1,0,0,"香烤鱼饼","外脆里嫩   ·   饱食 +30","FFE6C0",true))Dismiss(then:()=>room.Feed(false));
            if(Tile(2,0,5,"焦糖布丁","甜点时间   ·   饱食 +15","FFDFEB",true))Dismiss(then:()=>room.Feed(true));
            if(Tile(3,0,11,"一起吃","和大肥鱼分享一碗热饭","CDEFE8",true))Dismiss(then:room.ShareMeal);
            return;
        }
        if(Tile(0,0,7,"记忆与人设","对话记录、长期记忆与备份","D9E7FF",true))Open(Panel.Memory);
        else if(Tile(1,0,3,"手账","生活记录","FFE1EB"))Open(Panel.Journal);
        else if(Tile(1,1,11,"语音设置","音色与语速","D9F1EA"))Open(Panel.Voice);
        else if(Tile(2,0,6,"DeepSeek",room.UsingTrial?"共享测试额度":room.Connected?"已填入密钥":"设置 API Key","FFF0CB")){returnTo=Current;Open(Panel.Key);}
        else if(Tile(2,1,4,"总音效",room.Life.muted?"已关闭":"已开启","DFE7FF"))room.Life.muted=!room.Life.muted;
        else if(Tile(3,0,10,"回声贝壳",room.Life.echoUnlocked?"变调回放":"井字棋后解锁","E7E0FF")&&room.Life.echoUnlocked)Open(Panel.Echo);
        else if(Tile(3,1,2,"动画测试台","预览演出","FFEBCA")){Close();room.OpenDesk();}
    }
    void Sheet()
    {
        float y=Top;
        bool journal=Current==Panel.Journal;
        string title=journal?"大肥鱼的手账":Current==Panel.Key?"API Key":names[(int)Current-1];
        Card(32,y,356,journal?321:199,24);
        Text(title,86,y+5,248,45,18,Ink,true);
        if(journal||Current==Panel.Key)Text("‹",34,y-1,52,52,25,Muted,true);
        Dot(359,y+27,29,"E9F0FA");
        Text("×",334,y,50,52,18,Muted,true);
        switch(Current)
        {
            case Panel.Journal:
                Journal(y);
                break;
            case Panel.Key:
                Box(51,y+52,318,43,"E6EFFB",12);
                string tip=room.UsingTrial?"使用共享额度，填入个人密钥后优先使用":
                    room.Connected?"个人密钥已保存在本机，清除后不再自动读取":
                    "个人密钥加密保存在本机，下次启动自动使用";
                Text(invalidKey?"请检查密钥格式":room.KeyNotice??tip,45,y+97,330,30,12,
                    invalidKey||room.KeyNotice!=null?"BA485D":Muted);
                Box(50,y+134,99,46,"EAF4FF",15);
                Text(room.UsingTrial?"本次停用":"清除",50,y+134,99,46,14,Ink,true);
                Box(155,y+134,214,46,"486CC5",15);
                Text(room.HasTrial&&string.IsNullOrWhiteSpace(keyDraft)?"恢复共享并清除个人密钥":"保存并使用",155,y+134,214,46,14,"FFFFFF",true);
                break;
        }
    }
    void EchoView()
    {
        Card(46,67,328,139,20);
        Box(52,73,316,126,"E4F3F6",16);
        Text("‹",50,68,50,42,23,Muted,true);
        Text("回声贝壳",100,73,220,32,16,Ink,true);
        Text("×",320,68,50,43,18,Muted,true);
        Box(66,105,288,42,"314A68",11);
        Text(room.Echo.Status,72,106,276,25,14,"FFEEB8",true);
        Text("仅本机变调回放，结束后丢弃录音",70,129,280,16,10,"CCF5EE");
        Box(133,153,154,41,room.Echo.Busy?"D76667":"486CC5",15);
        Text(room.Echo.Busy?"停止":"录音  ·  3 秒",133,153,154,41,14,"FFFFFF",true);
        for(int i=0;i<5;i++){
            float height=room.Echo.Busy?14+9*Mathf.Sin(Time.time*12+i*3):5+4*(2-Mathf.Abs(i-2));
            for(int side=-1;side<=1;side+=2)Box(208+side*(94+i*9),174-height*.5f,5,height,"5EB4BF",2);
        }
    }
    void InputField()
    {
        bool secret=Current==Panel.Key;
        if(!secret)return;
        if(entry==null){
            entry=new GUIStyle(GUI.skin.textField){font=font,alignment=TextAnchor.MiddleLeft,wordWrap=false,padding=new RectOffset()};
            foreach(var state in new[]{entry.normal,entry.active,entry.hover,entry.focused}){state.background=null;state.textColor=C(Ink);}
        }
        entry.fontSize=Mathf.RoundToInt(14*unit);
        Rect box=R(61,Top+54,297,39);
        GUI.SetNextControlName(secret?"session-secret":"fish-message");
        if(secret)keyDraft=GUI.PasswordField(box,keyDraft,'*',180,entry);
        else draft=GUI.TextField(box,draft,160,entry);
        if(Event.current.type==EventType.Repaint&&(secret?keyDraft:draft).Length==0&&GUI.GetNameOfFocusedControl()!=(secret?"session-secret":"fish-message"))
            Text(secret?(room.HasTrial?"可选填自己的 DeepSeek API Key":"输入 DeepSeek API Key"):"例如，给我画一幅画吧",62,Top+54,295,39,13,Muted,false,TextAnchor.MiddleLeft);
    }
    void Journal(float y)
    {
        var life=room.Life;
        Text($"鱼饼 {life.cakes}    布丁 {life.puddings}    小憩 {life.naps}    阅读 {life.books}    游戏 {life.games}",40,y+47,340,25,12,"566BAF");
        Box(54,y+76,312,1,"DEE6FA");
        if(life.history.Count==0)Text("今天想先吃点什么呢？",50,y+146,320,38,15);
        for(int i=0;i<Mathf.Min(8,life.history.Count-page*8);i++)
            Text(life.history[page*8+i],55,y+82+i*24,310,24,13,Ink,false,TextAnchor.MiddleLeft);
        if(page>0)Text("上一页",38,y+274,104,46,13,Ink,true);
        if((page+1)*8<life.history.Count)Text("下一页",278,y+274,104,46,13,Ink,true);
        Text($"{page+1} / {Mathf.Max(1,(life.history.Count+7)/8)}",154,y+274,112,46,12,Muted);
    }
    void Emote()
    {
        var mark=room.Mark;
        if(string.IsNullOrEmpty(mark))return;
        var pt=room.View.WorldToViewportPoint(room.PetPosition+(Vector3.up*.917f+Vector3.right*.337f)*room.PetScale);
        float x=Mathf.Clamp((pt.x*Screen.width-ox)/unit+12,26,w-26);
        float y=Mathf.Clamp(((1-pt.y)*Screen.height-oy)/unit-9,92,Dock-32);
        float t=room.ShowTime;
        float r=17+3*Mathf.Sin(Mathf.Clamp01(t*3)*Mathf.PI);
        y-=3*Mathf.Sin(t*6);
        Dot(x,y+2,r*2,"40316E44");Dot(x,y,r*2,"FFFDF6");
        Dot(x-14,y+14,7,Paper);
        Text(mark,x-23,y-22,46,41,22,mark=="!"||mark=="♥"?"DC5864":"4065B3",true);
    }
    public void Draw()
    {
        Measure();
        if(OnGlass){ChatPanel();return;}
        if(Current==Panel.Decor){if(Event.current.type==EventType.Repaint)DecorPanel(null);return;}
        if(Current==Panel.Voice){if(Event.current.type==EventType.Repaint){VoicePanel();Navigation();}return;}
        if(Current==Panel.Memory){if(Event.current.type==EventType.Repaint){MemoryPanel(null);Navigation();}MemoryInput();return;}
        if(Event.current.type!=EventType.Repaint){InputField();return;}
        var life=room.Life;
        Card(12,9,132,52,16);
        Meter(14,"饱食",life.fullness,"E2752C");
        Meter(35,"精力",life.energy,Teal);
        if(!IsOpen&&!room.PlayingTogether)DecorButton();
        Card(274,10,84,40,19);
        var mood=room.Activity=="Sleep"?"熟睡":room.Activity=="Read"?"专心":room.Activity=="Game"?"上头":room.Activity=="Eat"?"享受":life.Feeling;
        int face=mood=="犯困"||mood=="熟睡"?10:mood=="生闷气"||mood=="气鼓鼓"?9:
            mood=="肚子饿"||mood=="心虚"?12:mood=="悠闲"||mood=="专心"?8:11;
        Icon(face,292,30,27);
        Text(mood,303,13,51,34,13,Ink,true);
        Card(365,9,42,42,21);
        if(life.night)
        {
            Dot(386,30,23,"655FC1");Dot(392,25,18,Paper);Dot(392,29,4,"FEC349");
        }
        else
        {
            Dot(386,30,17,"FFA82E");
            for(int i=0;i<8;i++)Dot(386+12*Mathf.Sin(i*Mathf.PI/4),30+12*Mathf.Cos(i*Mathf.PI/4),3,"FFB539");
        }
        Emote();
        if(Current==Panel.Echo)EchoView();
        else if(IsOpen)
        {
            Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"20264E60");
            Sheet();
        }
        else Message();
        Navigation();
        InputField();
    }
    void Message()
    {
        string msg=room.SaveError?"存档写入失败，请检查可用空间":Time.time<room.MessageEnd?room.Message:null;
        if(room.Inviting){
            Box(94,Dock-96,232,42,"4269C9",19);
            Text("一起玩"+ChatMemory.GameName(room.InviteKind)+"  ›",94,Dock-96,232,42,15,"FFFFFF",true);
        }
        if(room.Offering&&msg==null)msg="轻点饭碗，接过她的心意";
        if(room.Activity=="Sleep"&&msg==null)msg="Z z z …    轻点唤醒";
        if(room.PlayingTogether&&room.Stars<3)
        {
            if(msg==null)msg=$"点击电脑捉星星    {room.Stars} / 3";
            Box(138,Dock-45,144,6,"FFFFFF",3);
            Box(138,Dock-45,Mathf.Max(1,144*(1-room.Progress)),6,"FFB13E",3);
        }
        if(!string.IsNullOrEmpty(msg))
        {
            float width=Mathf.Min(385,Mathf.Max(122,30+msg.Length*13));
            float top=Dock-38;
            Box((w-width)/2,top,width,31,"313662EE",15);
            Text(room.Caption(msg),(w-width)/2,top,width,31,13,"FFFFFF");
        }
    }
}
