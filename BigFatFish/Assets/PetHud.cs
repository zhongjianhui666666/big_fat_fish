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
    public enum Panel { Closed, Feed, Chat, Games, Diary, Settings, Journal, Key, Board, Echo, Memory, Voice, Gomoku }
    public Panel Current {get;private set;}
    public bool IsOpen=>Current!=Panel.Closed;
    Panel returnTo;
    readonly string[] names={"喂食","聊天","小游戏","日记","设置"};
    readonly string[] art={"Feed","Chat","Games","Diary","Settings","Pudding","Key","Log","Calm","Angry","Dream","Happy","Hungry"};
    readonly Texture2D[] icons;
    float opened;
    float Dock=>h-79;
    float Top=>Current==Panel.Journal?(h-410)*.5f:Current==Panel.Settings?Dock-269:Current==Panel.Games?Dock-280:Dock-213;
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
        unit=Mathf.Max(.25f,Mathf.Min(safe.width/420f,safe.height/(Current==Panel.Gomoku?710f:475f)));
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
        if(Current==Panel.Gomoku&&panel!=Current){CancelGomokuInput();room.Five.Close();}
        if(Current==Panel.Voice){EndVoiceDrag();room.FinishVoice(false);}
        if(panel==Panel.Voice||panel==Panel.Echo)room.FinishVoice(false);
        if(Current==Panel.Chat&&panel!=Panel.Chat){room.LeaveChat();question=null;}
        if(panel==Panel.Chat&&Current!=panel){
            if(room.PlayingTogether){Close();return;}
            room.EnterChat();ChatNotice=null;chatScroll=0;confirmClear=false;scrolling=showAnswerStart=false;
        }
        if(panel==Panel.Memory){longTab=true;confirmClear=false;detail=null;}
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
        if(Current==Panel.Board||Current==Panel.Gomoku)Open(Panel.Games);
        else if(Current==Panel.Journal||Current==Panel.Echo||Current==Panel.Memory||Current==Panel.Voice)Open(Panel.Settings);
        else if(Current==Panel.Key)Open(returnTo);
        else if(Current==Panel.Chat)Dismiss();
        else Close();
    }
    public bool Click(Vector2 pixel)
    {
        Measure();
        if(Current==Panel.Gomoku){GomokuInput(pixel,TouchPhase.Began,-1);return true;}
        var pos=new Vector2(pixel.x,Screen.height-pixel.y);
        bool Hit(float x,float y,float width,float height)=>R(x,y,width,height).Contains(pos);
        for(int i=0;i<5;i++)
            if(Hit(17.5f+i*Step,Dock,Step,68))
            {
                var panel=(Panel)(i+1);
                if(Current==Panel.Chat)Dismiss(panel==Current?Panel.Closed:panel);
                else Open(panel==Current?Panel.Closed:panel);
                return true;
            }
        if(Current==Panel.Chat){ChatClick(pos);return true;}
        if(Current==Panel.Voice){VoiceClick(pos);return true;}
        if(Current==Panel.Memory){MemoryPanel(pos);return true;}
        if(!IsOpen)
        {
            if(Hit(355,3,59,57)){room.ToggleNight();return true;}
            if(Hit(273,8,83,49)){room.RequestDance();return true;}
            return Hit(7,3,143,65)||Hit(10,Dock,400,68);
        }
        if(Current==Panel.Feed)
        {
            bool cake=Hit(16,Dock-77,133,62), sweet=Hit(149,Dock-77,133,62);
            Close();
            if(cake||sweet)room.Feed(sweet);
            else if(Hit(282,Dock-77,122,62))room.ShareMeal();
            return true;
        }
        if(Current==Panel.Echo){
            if(Hit(320,68,50,48))Close();
            else if(Hit(50,68,50,48))Back();
            else if(Hit(133,153,154,44))room.Echo.Toggle();
            else if(!Hit(46,67,328,139))Close();
            return true;
        }
        if(Current==Panel.Board){
            var board=room.Board;
            if(Hit(297,68,65,48)){Close();return true;}
            if(board.Done&&Hit(223,161,116,47)){room.BeginRound();return true;}
            if(!board.Done&&!board.Thinking&&Hit(81,76,138,138)){
                int x=(int)(((pos.x-ox)/unit-81)/46),row=(int)(((pos.y-oy)/unit-76)/46);
                room.PlaceMark(3*row+x);
            }
            return true;
        }
        float y=Top;
        if(Current==Panel.Settings&&Hit(242,y+3,91,46)){Open(Panel.Memory);return true;}
        if(Current==Panel.Settings&&Hit(42,y+3,104,46)){Close();room.OpenDesk();return true;}
        if(Hit(334,y,52,52)){Close();return true;}
        if(Hit(34,y,52,52)){Back();return true;}
        if(!Hit(32,y,356,Current==Panel.Journal?321:Current==Panel.Settings?255:Current==Panel.Games?266:199)){Close();return true;}
        switch(Current)
        {
            case Panel.Settings:
                if(Hit(48,y+51,156,59))Open(Panel.Journal);
                else if(Hit(212,y+51,160,59))Open(Panel.Voice);
                else if(Hit(48,y+115,324,59)){returnTo=Current;Open(Panel.Key);}
                else if(Hit(48,y+182,130,54))room.Life.muted=!room.Life.muted;
                else if(Hit(186,y+182,186,54)&&room.Life.echoUnlocked)Open(Panel.Echo);
                break;
            case Panel.Journal:
                if(page>0&&Hit(38,y+274,104,46))page--;
                else if((page+1)*8<room.Life.history.Count&&Hit(278,y+274,104,46))page++;
                break;
            case Panel.Diary:
                if(Hit(108,y+132,204,55)){
                    if(!room.Connected){returnTo=Current;Open(Panel.Key);}
                    else if(!room.Waiting){
                        ChatError=false;
                        Open(Panel.Chat);if(Current!=Panel.Chat)return true;
                        draft="今天发生了什么？请用日记的语气回顾。";
                        room.SendChat(draft);
                    }
                }
                break;
            case Panel.Key:
                if(Hit(50,y+132,99,54)){room.Configure("");keyDraft="";invalidKey=false;}
                if(Hit(155,y+132,214,54)){
                    if(room.HasTrial&&string.IsNullOrWhiteSpace(keyDraft)){room.UseTrial();invalidKey=false;}
                    else invalidKey=string.IsNullOrWhiteSpace(keyDraft)||!room.Configure(keyDraft);
                    if(!invalidKey)Back();
                }
                break;
            case Panel.Games:
                if(Hit(48,y+56,324,59)){if(room.OpenGomoku())Open(Panel.Gomoku);else Close();}
                else if(Hit(48,y+123,324,59)){Close();room.StartStarGame();}
                else if(Hit(48,y+190,324,59)){if(room.BeginRound())Open(Panel.Board);else Close();}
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
            bool on=(i==2&&Current==Panel.Board)||Current==(Panel)(i+1)||(i==4&&(Current==Panel.Journal||Current==Panel.Key||Current==Panel.Echo));
            float lift=on?3+Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-opened)*5)*Mathf.PI)*3:0;
            if(on)Box(x-33,y+4,66,57,i==0?"FFECCF":"DDEEFF",19);
            Icon(i,x,y+24-lift,on?39:35);
            if(i==1||i==3)
            {
                Dot(x+16,y+13,17,Paper);
                Icon(6,x+16,y+13,15);
            }
            Text(names[i],x-37,y+40,74,20,13,on?"285F9D":Ink,true);
        }
    }
    void Food()
    {
        float y=Dock-77;
        Dot(56,y+59,16,"FFFFFF");
        Card(16,y,388,61,20);
        Box(280,y+13,1,35,"E8DCD3");
        Dot(306,y+30,42,"DBF3FB");
        Dot(306,y+26,25,"FFFDF2");Dot(300,y+28,18,"FFF9DD");Dot(312,y+28,17,"FFFCED");
        Box(293,y+27,26,14,"5C8DC5",7);
        Box(291,y+26,30,4,"3E579B",2);
        Box(301,y+40,10,3,"3E579B",1);
        Dot(306,y+35,5,"FFE9AB");
        Text("一起吃",328,y+10,68,22,14,Ink,true);
        Text("分享热饭",328,y+31,68,19,12,"417CA6",true);
        Box(148,y+13,1,35,"E8DCD3");
        for(int i=0;i<2;i++)
        {
            float x=23+132*i;
            Dot(x+23,y+30,43,i==0?"FFE9C9":"FFE3E4");
            Icon(i==0?0:5,x+23,y+30,37);
            Text(i==0?"香烤鱼饼":"焦糖布丁",x+46,y+10,71,22,14,Ink,true);
            Text(i==0?"饱食 +30":"饱食 +15",x+46,y+31,71,19,12,i==0?"B85C28":"CC4263",true);
        }
    }
    void Row(float y,int id,string label,string detail,bool enabled=true)
    {
        Box(48,y,324,59,enabled?"EAF4FF":"F3F0ED",16);
        Icon(id,78,y+29,34);
        Text(label,108,y,103,59,15,enabled?Ink:Muted,true,TextAnchor.MiddleLeft);
        Text(detail,210,y,enabled?122:144,59,12,Muted,false,TextAnchor.MiddleRight);
        if(enabled)Text("›",336,y-2,28,59,23,Muted,true);
    }
    void Sheet()
    {
        float y=Top;
        bool journal=Current==Panel.Journal;
        string title=journal?"大肥鱼的手账":Current==Panel.Key?"API Key":names[(int)Current-1];
        Card(32,y,356,journal?321:Current==Panel.Settings?255:Current==Panel.Games?266:199,24);
        Text(title,86,y+5,248,45,18,Ink,true);
        if(journal||Current==Panel.Key)Text("‹",34,y-1,52,52,25,Muted,true);
        Dot(359,y+27,29,"E9F0FA");
        Text("×",334,y,50,52,18,Muted,true);
        switch(Current)
        {
            case Panel.Settings:
                Box(46,y+10,96,32,"DBF3F2",12);
                Text("动画测试台",46,y+10,96,32,13,"16777B",true);
                Box(247,y+10,84,32,"E4EAFF",12);
                Text("记忆管理",247,y+10,84,32,13,Ink,true);
                Box(48,y+51,156,59,"EAF4FF",16);
                Icon(7,77,y+80,33);
                Text("手账  ›",101,y+51,95,59,15,Ink,true);
                Box(212,y+51,160,59,"DDF3F0",16);
                for(int i=0;i<5;i++){float half=12-Mathf.Abs(i-2)*4;Box(228+i*6,y+80-half,3,2*half,"258F94",1.5f);}
                Text("语音设置  ›",259,y+51,106,59,14,"176A78",true);
                Row(y+115,6,"DeepSeek",room.UsingTrial?"共享测试额度":room.Connected?"已填入 · 仅本次":"API Key");
                Box(48,y+182,130,54,"EAF4FF",14);
                Text(room.Life.muted?"音效 · 关":"音效 · 开",48,y+182,130,54,14,Ink,true);
                Box(186,y+182,186,54,room.Life.echoUnlocked?"FFEAC7":"F4F0EE",14);
                Text(room.Life.echoUnlocked?"回声贝壳  ›":"？  完成一局井字棋",186,y+182,186,54,13,room.Life.echoUnlocked?Ink:Muted,true);
                break;
            case Panel.Journal:
                Journal(y);
                break;
            case Panel.Games:
                Row(y+56,2,"五子棋","连成五子就赢");
                Row(y+123,2,"捉星星","和大肥鱼一起玩");
                Row(y+190,2,"井字棋","和我比一局");
                break;
            case Panel.Diary:
                if(!room.Connected){
                    Icon(6,153,y+72,26);
                    Text("需要 API Key",167,y+53,117,38,15,"A05B25",true);
                    Text("基础动作和互动随时都能玩。",45,y+94,330,28,14,Muted);
                    ActionButton("查看 API Key 设置",y);
                }else{
                    Text("让大肥鱼讲讲今天的小事吧。",46,y+56,328,41,14,Ink);
                    Text(ChatError?"没有收到回复，请检查网络或密钥":"发送内容、记忆及近况至 DeepSeek，可能计费",39,y+97,342,29,12,ChatError?"B14545":Muted);
                    ActionButton(room.Waiting?"想一想…":Current==Panel.Diary?"回顾今天":"发送",y);
                }
                break;
            case Panel.Key:
                Box(51,y+52,318,43,"E6EFFB",12);
                Text(invalidKey?"请检查密钥格式":room.HasTrial?"重启默认使用共享额度，个人密钥仅本次有效。":"密钥只在本次运行使用，不写入存档。",45,y+97,330,30,12,Muted);
                Box(50,y+134,99,46,"EAF4FF",15);
                Text(room.HasTrial?"本次停用":"清除",50,y+134,99,46,14,Ink,true);
                Box(155,y+134,214,46,"486CC5",15);
                Text(room.HasTrial&&string.IsNullOrWhiteSpace(keyDraft)?"使用共享测试额度":"使用 DeepSeek",155,y+134,214,46,14,"FFFFFF",true);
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
    void ActionButton(string title,float y)
    {
        Box(108,y+134,204,46,"486CC5",19);
        Text(title,108,y+134,204,46,14,"FFFFFF",true);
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
    void BoardView()
    {
        var board=room.Board;
        Card(72,67,276,156,19);
        for(int i=0;i<9;i++){
            float x=83+46*(i%3),y=78+46*(i/3);
            Box(x,y,42,42,board.Highlight(i)?"FFE499":"E5EEFB",11);
            if(board.cells[i]==1)Icon(0,x+21,y+21,35);
            else if(board.cells[i]==-1){Dot(x+21,y+21,25,"5685D8");Dot(x+21,y+21,15,board.Highlight(i)?"FFE499":"E5EEFB");}
        }
        Text("×",304,68,43,39,20,Muted,true);
        Text("井字棋",225,71,81,35,15,Ink,true);
        Text(board.Done?(board.Result==0?"平局":board.Result>0?"大肥鱼赢了":"你赢啦"):board.Thinking?"她在想…":"轮到你了",220,115,122,31,14,Ink,true);
        if(board.Done){
            Box(231,163,99,42,"496CC3",15);
            Text("再来一局",231,163,99,42,13,"FFFFFF",true);
        }else Text("你执蓝圈",221,154,120,41,13,Muted);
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
        if(Current==Panel.Gomoku){if(Event.current.type==EventType.Repaint)DrawGomoku();return;}
        if(Current==Panel.Chat){ChatPanel();return;}
        if(Current==Panel.Voice){if(Event.current.type==EventType.Repaint){VoicePanel();Navigation();}return;}
        if(Current==Panel.Memory){if(Event.current.type==EventType.Repaint){MemoryPanel(null);Navigation();}return;}
        if(Event.current.type!=EventType.Repaint){InputField();return;}
        var life=room.Life;
        Card(12,9,132,52,16);
        Meter(14,"饱食",life.fullness,"E2752C");
        Meter(35,"精力",life.energy,Teal);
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
        else if(Current==Panel.Board){BoardView();Message();}
        else if(IsOpen)
        {
            if(Current==Panel.Feed)Food();
            else
            {
                Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"20264E60");
                Sheet();
            }
        }
        else Message();
        Navigation();
        InputField();
    }
    void Message()
    {
        string msg=room.SaveError?"存档写入失败，请检查可用空间":Time.time<room.MessageEnd?room.Message:null;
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
