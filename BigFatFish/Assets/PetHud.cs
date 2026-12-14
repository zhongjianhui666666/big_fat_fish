using System.Collections.Generic;
using UnityEngine;

// Normalised layout shared by mouse and touch, independent of the desktop render target.
public sealed class PetHud
{
    readonly FishRoom room;
    readonly Font font;
    GUIStyle style;
    readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
    float unit,w,h,ox,oy;
    int page;
    public enum Panel { Closed, Feed, Chat, Games, Diary, Settings, Journal, Key }
    public Panel Current {get;private set;}
    public bool IsOpen=>Current!=Panel.Closed;
    Panel returnTo;
    readonly string[] names={"喂食","聊天","小游戏","日记","设置"};
    readonly string[] art={"Feed","Chat","Games","Diary","Settings","Pudding","Key","Log","Calm","Angry","Dream","Happy","Hungry"};
    readonly Texture2D[] icons;
    float opened;
    float Dock=>h-79;
    float Top=>Current==Panel.Journal?(h-410)*.5f:Dock-213;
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
        Current=panel;
        opened=Time.unscaledTime;
        page=0;
    }
    public void Close()=>Open(Panel.Closed);
    public void Back()
    {
        if(Current==Panel.Journal)Open(Panel.Settings);
        else if(Current==Panel.Key)Open(returnTo);
        else Close();
    }
    public bool Click(Vector2 pixel)
    {
        Measure();
        var pos=new Vector2(pixel.x,Screen.height-pixel.y);
        bool Hit(float x,float y,float width,float height)=>R(x,y,width,height).Contains(pos);
        for(int i=0;i<5;i++)
            if(Hit(17.5f+i*Step,Dock,Step,68))
            {
                var panel=(Panel)(i+1);
                Open(panel==Current?Panel.Closed:panel);
                return true;
            }
        if(!IsOpen)
        {
            if(Hit(355,3,59,57)){room.ToggleNight();return true;}
            return Hit(7,3,143,65)||Hit(273,8,83,49)||Hit(10,Dock,400,68);
        }
        if(Current==Panel.Feed)
        {
            bool cake=Hit(16,Dock-77,133,62), sweet=Hit(149,Dock-77,133,62);
            Close();
            if(cake||sweet)room.Feed(sweet);
            return true;
        }
        float y=Top;
        if(Hit(334,y,52,52)){Close();return true;}
        if(Hit(34,y,52,52)){Back();return true;}
        if(!Hit(32,y,356,Current==Panel.Journal?321:199)){Close();return true;}
        switch(Current)
        {
            case Panel.Settings:
                if(Hit(48,y+56,324,59))Open(Panel.Journal);
                else if(Hit(48,y+123,324,59)){returnTo=Current;Open(Panel.Key);}
                break;
            case Panel.Journal:
                if(page>0&&Hit(38,y+274,104,46))page--;
                else if((page+1)*8<room.Life.history.Count&&Hit(278,y+274,104,46))page++;
                break;
            case Panel.Chat:
            case Panel.Diary:
                if(Hit(108,y+132,204,55)){returnTo=Current;Open(Panel.Key);}
                break;
            case Panel.Games:
                if(Hit(48,y+56,324,59)){Close();room.StartStarGame();}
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
            bool on=Current==(Panel)(i+1)||(i==4&&(Current==Panel.Journal||Current==Panel.Key));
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
        Card(16,y,266,61,20);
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
        Card(32,y,356,journal?321:199,24);
        Text(title,86,y+5,248,45,18,Ink,true);
        if(journal||Current==Panel.Key)Text("‹",34,y-1,52,52,25,Muted,true);
        Dot(359,y+27,29,"E9F0FA");
        Text("×",334,y,50,52,18,Muted,true);
        switch(Current)
        {
            case Panel.Settings:
                Row(y+56,7,"手账","本地互动记录");
                Row(y+123,6,"API Key","暂未开放");
                break;
            case Panel.Journal:
                Journal(y);
                break;
            case Panel.Games:
                Row(y+56,2,"捉星星","和大肥鱼一起玩");
                Row(y+123,2,"井字棋","敬请期待",false);
                break;
            case Panel.Chat:
            case Panel.Diary:
                Icon(6,153,y+72,26);
                Text("需要 API Key",167,y+53,117,38,15,"A05B25",true);
                Text(Current==Panel.Chat?"配置后就能和大肥鱼聊天啦。":"配置后大肥鱼就能写日记啦。",45,y+94,330,28,14,Muted);
                Box(108,y+134,204,46,"486CC5",19);
                Text("查看 API Key 设置",108,y+134,204,46,14,"FFFFFF",true);
                break;
            case Panel.Key:
                Icon(6,210,y+80,42);
                Text("暂未开放配置",44,y+104,332,33,15,Ink,true);
                Text("喂食、小游戏和手账均可离线使用",44,y+140,332,31,13,Muted);
                break;
        }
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
    public void Draw()
    {
        if(Event.current.type!=EventType.Repaint)return;
        Measure();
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
        if(IsOpen)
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
    }
    void Message()
    {
        string msg=room.SaveError?"存档写入失败，请检查可用空间":Time.time<room.MessageEnd?room.Message:null;
        if(room.Activity=="Sleep")msg="Z z z …    轻点唤醒";
        if(room.Activity=="Caught"&&msg==null)msg="……你什么都没看见！";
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
            Text(msg,(w-width)/2,top,width,31,13,"FFFFFF");
        }
    }
}
