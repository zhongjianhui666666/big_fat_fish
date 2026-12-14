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
    const string Ink="303964",Paper="FFFDF6",Rose="F17382",Teal="31B4B4";
    public PetHud(FishRoom room)
    {
        this.room=room;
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
    void Fish(float x,float y)
    {
        Dot(x,y,35,"FFE8C4");
        Box(x+6,y-6,6,12,"EE9651",3);
        Box(x-12,y-7,21,15,"CD7239",7);
        Box(x-12,y-8,21,14,"FFBC50",7);
        Dot(x-7,y-2,3,Ink);
        for(int i=0;i<3;i++)Box(x-1+3*i,y-4,1.4f,7,"DA8636",.7f);
    }
    void Pudding(float x,float y)
    {
        Dot(x,y,35,"FFDFE2");
        Box(x-13,y+5,26,5,"FFFFFF",2.5f);
        Box(x-10,y-6,20,13,"FFA52E",4);
        Box(x-8,y-6,16,11,"FFD964",3);
        Box(x-9,y-7,18,5,"B95D40",3);
        Dot(x-1,y-8,7,"FFFFFF");Dot(x+2,y-11,6,"FA4364");
    }
    void Button(float x,bool sweet)
    {
        float y=h-60;
        Card(x,y,127,47,22);
        if(sweet)Pudding(x+24,y+24);else Fish(x+24,y+24);
        Text(sweet?"焦糖布丁":"香烤鱼饼",x+43,y+5,68,20,13,Ink,true);
        Text(sweet?"饱食 +15":"饱食 +30",x+43,y+23,67,18,11,sweet?"D85478":"BE6528",true);
    }
    public Vector2 CakeButton
    {
        get{Measure();var p=R(25,h-60,127,47).center;return new Vector2(p.x,Screen.height-p.y);}
    }
    public bool Click(Vector2 pixel)
    {
        Measure();
        var pos=new Vector2(pixel.x,Screen.height-pixel.y);
        if(room.HistoryOpen)
        {
            float y=(h-337)/2;
            if(page>0&&R(38,y+282,104,54).Contains(pos))page--;
            else if((page+1)*8<room.Life.history.Count&&R(278,y+282,104,54).Contains(pos))page++;
            else room.HistoryOpen=false;
            return true;
        }
        if(R(355,3,59,57).Contains(pos)){room.ToggleNight();return true;}
        if(R(23,h-65,132,57).Contains(pos)){room.Feed(false);return true;}
        if(R(160,h-65,134,57).Contains(pos)){room.Feed(true);return true;}
        if(R(297,h-65,100,57).Contains(pos)){page=0;room.HistoryOpen=true;return true;}
        return R(7,3,143,65).Contains(pos)||R(273,8,83,49).Contains(pos);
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
        Dot(292,30,21,"FFE392");
        Dot(288,28,2.5f,Ink);Dot(296,28,2.5f,Ink);
        Box(289,32,6,2,Ink,1);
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
        Button(25,false);Button(163,true);
        Card(301,h-60,94,47,22);
        Box(314,h-48,18,23,"6378C4",4);
        Box(317,h-45,12,16,"F1F7FF",2);
        for(int i=0;i<3;i++)Box(319,h-42+i*4,8,1.5f,"819DD6");
        Text("手账",336,h-56,48,39,14,Ink,true);
        string msg=room.SaveError?"存档写入失败，请检查可用空间":Time.time<room.MessageEnd?room.Message:null;
        if(room.Activity=="Sleep")msg="Z z z …    轻点唤醒";
        if(room.Activity=="Caught"&&msg==null)msg="……你什么都没看见！";
        if(room.PlayingTogether&&room.Stars<3)
        {
            if(msg==null)msg=$"点击电脑捉星星    {room.Stars} / 3";
            Box(138,h-110,144,6,"FFFFFF",3);
            Box(138,h-110,Mathf.Max(1,144*(1-room.Progress)),6,"FFB13E",3);
        }
        if(!string.IsNullOrEmpty(msg))
        {
            float width=Mathf.Min(385,Mathf.Max(122,30+msg.Length*13));
            float top=h-101;
            Box((w-width)/2,top,width,31,"313662EE",15);
            Text(msg,(w-width)/2,top,width,31,13,"FFFFFF");
        }
        if(room.HistoryOpen)
        {
            Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"22234585");
            float y=(h-337)/2;
            Card(33,y,354,337,23);
            Text("大肥鱼的手账",43,y+14,334,30,20,Ink,true);
            Text($"鱼饼 {life.cakes}    布丁 {life.puddings}    小憩 {life.naps}    阅读 {life.books}    游戏 {life.games}",44,y+46,332,25,12,"566BAF");
            Box(59,y+78,302,1,"DEE6FA");
            if(life.history.Count==0)Text("今天想先吃点什么呢？",50,y+146,320,38,15);
            for(int i=0;i<Mathf.Min(8,life.history.Count-page*8);i++)
                Text(life.history[page*8+i],61,y+87+i*25,306,24,13,Ink,false,TextAnchor.MiddleLeft);
            if(page>0)Text("上一页",38,y+297,104,25,13,Ink,true);
            if((page+1)*8<life.history.Count)Text("下一页",278,y+297,104,25,13,Ink,true);
            Text("轻点返回",54,y+297,312,25,12,"697AB0");
        }
    }
}
