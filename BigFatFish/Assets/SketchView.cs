using UnityEngine;

public sealed partial class PetHud
{
    internal SketchMatch sketch {get;private set;}
    bool SketchPlaying=>Current==Panel.Sketch&&sketch!=null&&sketch.Turn>0;
    static readonly string[] SketchTools={"画笔","填充","图形","橡皮","撤销","清空"};
    static readonly string[] SketchExamples={"水果 · 动物","四字故事","古今中外","芯片 · 网络","图形 · 定理","五类题库"};
    static readonly int[] SketchSizes={2,4,7,11};
    static readonly string[] SketchTints={"FDE4E9","FFF0CE","D8F3F0","E8E2FF","DDEBFF","E3EAF6"};
    float SketchBottom=>Dock-12;
    float SketchGap=>Mathf.Min(70,(Dock-Rim-176)/3);
    float SketchTop=>Rim+42+Mathf.Max(0,(Dock-Rim-176-SketchGap*3)*.5f);
    Rect SketchPaper{
        get{
            float height=Mathf.Min(202,Dock-Rim-217);
            float top=Rim+89+Mathf.Max(0,(Dock-Rim-217-height)*.43f);
            return new Rect(210-height*8/9,top,height*16/9,height);
        }
    }
    float SketchBar=>Mathf.Min(SketchBottom-76,SketchPaper.yMax+65);
    void SketchArt(float cx,float cy,float d)
    {
        Box(cx-.6f*d,cy-.38f*d,1.2f*d,.84f*d,"DB96AE",9);
        Box(cx-.6f*d,cy-.43f*d,1.2f*d,.84f*d,"FFF9E8",9);
        Dot(cx,cy,d*.75f,"FFDBB0");
        for(int i=0;i<5;i++){
            float angle=i*1.2566f+Time.unscaledTime*.3f;
            Dot(cx+Mathf.Cos(angle)*d*.24f,cy+Mathf.Sin(angle)*d*.24f,d*.16f,SketchPad.Colors[i+2]);
        }
        Dot(cx,cy,d*.14f,"FFF9E8");
        Rail(cx+.25f*d,cy+.41f*d,cx+.63f*d,cy-.21f*d,d*.12f,"385B9C");
        Rail(cx+.25f*d,cy+.37f*d,cx+.63f*d,cy-.25f*d,d*.09f,"78ADFF");
    }
    internal void PauseSketch(){if(SketchPlaying)sketch.Pause();}
    void SketchBack()
    {
        GUIUtility.keyboardControl=0;
        if(sketch.Popup!=0)sketch.Popup=0;
        else if(sketch.Active&&!sketch.Paused&&!sketch.Failed)sketch.Pause();
        else sketch.Setup();
    }
    void SketchField(Event e)
    {
        var g=sketch;
        if(!g.Active||g.Paused||g.Preparing||g.Failed||g.PlayerDraws||g.Choices)return;
        if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Return&&string.IsNullOrEmpty(Input.compositionString)){
            e.Use();g.Guess(g.InputText);return;
        }
        if(composer==null){
            composer=new GUIStyle{font=font,clipping=TextClipping.Clip,wordWrap=false,alignment=TextAnchor.MiddleLeft,richText=false};
            foreach(var state in new[]{composer.normal,composer.active,composer.focused,composer.hover})state.textColor=C(Ink);
        }
        composer.fontSize=Mathf.RoundToInt(15*unit);
        GUI.SetNextControlName("sketch-answer");
        g.InputText=GUI.TextField(R(44,SketchBar+2,222,38),g.InputText,28,composer);
        if(e.type==EventType.Repaint&&g.InputText.Length==0&&GUI.GetNameOfFocusedControl()!="sketch-answer")
            Text("我猜是…",44,SketchBar+2,222,38,14,Muted,false,TextAnchor.MiddleLeft);
    }
    internal void SketchInput()
    {
        Measure();
        if(!GlassReady||lift>0)return;
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount&&Current==Panel.Sketch;i++){
                var t=Input.GetTouch(i);
                SketchPointer(t.position,t.phase,t.fingerId);
            }
        }else if(Input.GetMouseButtonUp(0))SketchPointer(Input.mousePosition,TouchPhase.Ended,-2);
        else if(Input.GetMouseButton(0))SketchPointer(Input.mousePosition,Input.GetMouseButtonDown(0)?TouchPhase.Began:TouchPhase.Moved,-2);
        if(Current==Panel.Sketch)sketch.Tick(Time.unscaledDeltaTime);
    }
    internal void SketchPointer(Vector2 pixel,TouchPhase phase,int id)
    {
        var g=sketch;
        var p=new Vector2((pixel.x-ox)/unit,(Screen.height-pixel.y-oy)/unit);
        float x=p.x,y=p.y;
        bool Hit(float a,float b,float w,float h)=>new Rect(a,b,w,h).Contains(p);
        if(g.Finger!=-1&&g.Finger!=id)return;
        if(phase==TouchPhase.Began){
            if(!SketchPlaying&&y>=Dock){Click(pixel);return;}
            if(Hit(18,Rim,80,40)){Back();return;}
            if(!SketchPlaying){
                for(int i=0;i<6;i++)if(Hit(32+181*(i%2),SketchTop+SketchGap*(i/2),175,SketchGap-4)){
                    if(i==5)g.Groups=g.Groups==31?0:31;
                    else g.Groups^=1<<i;
                    g.Changed=Time.unscaledTime;return;
                }
                if(Hit(30,SketchBottom-100,360,49)&&room.Connected&&!room.Checking)g.Online=!g.Online;
                else if(Hit(33,SketchBottom-43,354,42)&&g.Groups!=0){
                    g.FishFirst=x>=210;g.Next();
                }
                return;
            }
            if(g.Done||g.Paused){
                if(Hit(32,SketchBar,356,42)){
                    if(g.Done)g.Next();else g.Paused=false;
                }else if(g.Done&&g.Pad.HasMarks&&Hit(210,SketchBar+44,178,34)){
                    if(g.Pin==2)return;
                    if(g.Pin==0&&room.Room.Painting)g.Pin=1;
                    else g.Pin=room.PinArt(g.Pad)?2:3;
                }else if(Hit(32,SketchBar+44,178,34)||g.Paused&&Hit(210,SketchBar+44,178,34))g.Setup();
                return;
            }
            if(g.Failed){
                if(Hit(32,SketchBar,356,42))g.DrawOnline();
                else if(Hit(32,SketchBar+44,356,34))g.Next();
                return;
            }
            if(Hit(320,Rim,78,38)){g.Pause();return;}
            if(g.Preparing)return;
            if(!g.PlayerDraws){
                if(g.Choices){
                    for(int i=0;i<g.Options.Count;i++)
                        if(Hit(32+i%2*181,SketchBar+i/2*39,175,36)){g.Guess(g.Options[i]);return;}
                }else if(Hit(276,SketchBar,112,42))g.Guess(g.InputText);
                else if(Hit(32,SketchBar+44,356,34)){g.Choices=true;GUIUtility.keyboardControl=0;}
                return;
            }
            if(g.Popup!=0){
                var grid=SketchGrid;
                if(grid.Contains(p)){
                    int col=(int)((x-grid.x)*4/grid.width),row=(int)((y-grid.y)*4/grid.height);
                    g.Shape=row*4+col;g.Tool=2;
                }
                g.Popup=0;return;
            }
            if(Hit(30,SketchBar,360,35)){
                int tool=(int)((x-30)/60);
                if(tool==4)g.Pad.Undo();
                else if(tool==5)g.Pad.Clear();
                else if(tool==2)g.Popup=1;
                else g.Tool=tool;
                return;
            }
            if(Hit(30,SketchBar+38,275,40)){
                g.Ink=(byte)(1+(int)((x-30)/25));
                if(g.Tool==3)g.Tool=0;
                return;
            }
            if(Hit(307,SketchBar+38,83,40)){
                g.Width=SketchSizes[(System.Array.IndexOf(SketchSizes,g.Width)+1)%4];return;
            }
            if(Time.unscaledTime-g.TurnStart<.28f||!SketchPaper.Contains(p))return;
            g.Finger=id;g.Pad.Save();
        }
        if(g.Finger!=id)return;
        if(phase==TouchPhase.Canceled){g.Pad.Undo();g.Finger=-1;return;}
        if(phase==TouchPhase.Stationary)return;
        var r=SketchPaper;
        var point=new Vector2(Mathf.Clamp01((x-r.x)/r.width)*320,Mathf.Clamp01((y-r.y)/r.height)*180);
        if(phase==TouchPhase.Began)g.Previous=g.Start=point;
        if(g.Tool==1){
            if(phase==TouchPhase.Began)g.Pad.Fill(point,g.Ink);
        }else if(g.Tool==2){
            g.Pad.Undo(true);g.Pad.Stamp(g.Shape,g.Start,point,g.Ink,g.Width);
        }else g.Pad.Line(g.Previous,point,g.Tool==3?(byte)0:g.Ink,g.Tool==3?g.Width+6:g.Width);
        g.Previous=point;
        if(phase==TouchPhase.Ended)g.Finger=-1;
    }
    Rect SketchGrid{
        get{
            float height=Mathf.Min(172,SketchPaper.height-4);
            return new Rect(65,SketchPaper.center.y-height/2,290,height);
        }
    }
    void SketchSetup(SketchMatch g)
    {
        int selected=0;
        foreach(var word in SketchWord.All)if((g.Groups&(1<<word.Group))!=0)selected++;
        BoardHeader("选题库  ·  "+selected+" / "+SketchWord.All.Length);
        float bounce=Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-g.Changed)*5)*Mathf.PI);
        for(int i=0;i<6;i++){
            bool on=i==5?g.Groups==31:(g.Groups&(1<<i))!=0;
            float x=32+181*(i%2),y=SketchTop+SketchGap*(i/2),h=SketchGap-4;
            Box(x,y+2,175,h,"3045771B",12);
            Box(x,y,175,h,on?SketchTints[i]:"FFFFFFCB",12);
            float cy=y+h/2;
            Dot(x+21,cy,21,on?"4666C6":"DBE4F7");
            if(on)Text("✓",x+8,cy-13,26,26,14+bounce*2,"FFFFFF",true);
            Text(i==5?"全选":SketchWord.Groups[i],x+40,cy-(h>46?21:13),132,26,15,Ink,true,TextAnchor.MiddleLeft);
            if(h>46)Text(SketchExamples[i],x+40,cy+3,133,19,11,Muted,false,TextAnchor.MiddleLeft);
        }
        float foot=SketchBottom;
        Text("轮流画与猜  ·  每轮 60 秒  ·  剩 40 / 20 秒给提示",23,foot-119,374,19,12,Ink,true);
        Box(33,foot-96,354,46,"FFFFFFCC",12);
        Text(g.Online?"DeepSeek 看图猜题 · 即兴作画":"本地轮廓匹配",45,foot-94,260,23,13,Ink,true,TextAnchor.MiddleLeft);
        Text(g.Online?"猜图最多传 3 次画布及线索，作画发送题目，可能计费":room.Connected?"离线使用内置图稿，识别能力有限":"可在设置中配置 DeepSeek 启用看图猜题",45,foot-72,304,18,10,Muted,false,TextAnchor.MiddleLeft);
        Box(337,foot-85,40,22,g.Online?"4269C9":"A9B6D1",11);
        Dot(g.Online?366:348,foot-74,17,"FFFFFF");
        if(g.Groups==0)BoardButton("请先勾选题库",33,foot-43,354);
        else{
            BoardButton("我先画",33,foot-43,172);
            BoardButton("鱼先画",215,foot-43,172,true);
        }
    }
    void DrawSketch()
    {
        var g=sketch;
        if(!SketchPlaying){SketchSetup(g);return;}
        float top=Rim,bar=SketchBar;
        float age=Time.unscaledTime-g.Changed;
        float pop=Mathf.Sin(Mathf.Clamp01(age*3.5f)*Mathf.PI);
        bool overlay=g.Done||g.Paused||g.Failed;
        Text("‹ 返回",20,top,75,36,14,Ink,true);
        Text("第 "+g.Turn+" 轮   "+(g.PlayerDraws?"你画鱼猜":"鱼画你猜"),92,top,180,36,16,Ink,true);
        string timer=g.Elapsed>=50?"CF4367":"3861C6";
        Text(Mathf.CeilToInt(60-g.Elapsed)+"s",266,top,56,36,17,timer,true);
        if(!overlay)Text("暂停",321,top,76,36,14,Ink,true);
        Box(32,top+35,356,4,"FFFFFFB0",2);
        Box(32,top+35,356*Mathf.Clamp01(1-g.Elapsed/60),4,timer,2);
        for(int i=1;i<3;i++)Dot(32+356*i/3f,top+37,7,"FFFFFF");
        string prompt=SketchWord.Groups[g.Word.Group]+"  ·  "+(g.PlayerDraws||g.Done?g.Word.Name:"猜猜我在画什么");
        Text(prompt,28,top+40,364,23,15,Ink,true);
        string clues=g.HintCount==0?"提示将在剩余 40 秒和 20 秒时揭晓":g.Clues;
        Text(clues,24,top+61-pop*2,372,18,clues.Length>30?10:12,g.HintCount==0?Muted:"30589F",true);
        Rect paper=SketchPaper;
        float x=paper.x,y=paper.y,w=paper.width,h=paper.height;
        float intro=Mathf.Clamp01((Time.unscaledTime-g.TurnStart)/.28f);
        if(intro<1&&!overlay){
            float slide=(1-intro)*(1-intro)*(1-intro);
            x+=(g.PlayerDraws?-1:1)*slide*38;
        }
        Box(x-4,y-2,w+8,h+9,"25386927",10);
        Box(x-4,y-4,w+8,h+8,"FFFFFF",10);
        g.Pad.Upload(g.Image);
        GUI.DrawTexture(R(x,y,w,h),g.Image);
        if(!g.PlayerDraws&&g.Pad.Drawing(g.Art)&&!overlay){
            float tx=x+g.Pad.Tip.x*w/320,ty=y+g.Pad.Tip.y*h/180;
            Dot(tx,ty,g.Pad.Lifted?18:14,"4E62BC38");
            Dot(tx,ty,7,g.Pad.Lifted?"F7AE4388":"F7AE43");Dot(tx,ty,3,"FFFFFF");
        }
        if(g.Preparing&&!g.Paused){
            float cy=paper.center.y;
            for(int i=0;i<3;i++)Dot(189+21*i,cy-18-5*Mathf.Sin(Time.unscaledTime*5-i),11,SketchPad.Colors[4+i]);
            Text("大肥鱼正在构思…",30,cy,360,30,16,Ink,true);
            Text("落下第一笔后开始计时",30,bar,360,36,14,Ink,true);
            return;
        }
        if(g.Failed){
            Box(x,y,w,h,"FFFFFFEC",8);
            Text("这次没能完成画作",32,paper.center.y-22,356,44,16,Ink,true);
            BoardButton("重新作画  ·  可能计费",32,bar,356,true);
            Text("跳过本轮",32,bar+44,356,34,14,Ink,true);
            return;
        }
        if(overlay){
            Box(x,y,w,h,"23396588",7);
            float cy=paper.center.y;
            Box(91,cy-43-pop*3,238,86,"FFFFFFF5",18);
            Text(g.Paused?"休息一下":g.Won?"猜对啦！":"时间到啦",92,cy-40,236,30,19+pop*2,g.Won?"14836F":Ink,true);
            Text(g.Paused?"倒计时已暂停":"答案  ·  "+g.Word.Name,92,cy-10,236,22,14,Ink,true);
            Text("猜中次数    你 "+g.Player+"   ·   大肥鱼 "+g.Fish,92,cy+13,236,24,12,Muted);
            BoardButton(g.Paused?"继续游戏":g.PlayerDraws?"交换  ·  大肥鱼画":"交换  ·  轮到我画",32,bar,356,true);
            Text("重新选题库",32,bar+44,g.Paused?356:178,34,14,Ink,true);
            if(g.Done&&g.Pad.HasMarks){
                Box(210,bar+45,178,32,"FFF0CB",13);
                Text(g.Pin==2?"已挂到床头":g.Pin==1?"确认替换原画？":g.Pin==3?"保存失败 · 重试":"挂到床头",210,bar+44,178,34,14,"905333",true);
            }
            return;
        }
        float line=(bar+paper.yMax)/2;
        string status=g.Busy&&g.PlayerDraws?"让我仔细看看…":g.Line;
        if(!g.PlayerDraws&&g.Online)status="即兴作画  ·  "+status;
        if(g.PlayerDraws)status=(g.Local||!g.Online?"本地":"DeepSeek")+"  ·  "+status;
        Box(39,line-13,342,26,"FFFFFFBD",13);
        Text(status,42,line-13,336,26,status.Length>25?11:13,Ink,true);
        if(!g.PlayerDraws){
            if(g.Choices){
                for(int i=0;i<g.Options.Count;i++){
                    float left=32+i%2*181,row=bar+i/2*39;
                    Box(left,row,175,36,"FFFFFFED",12);
                    Text(g.Options[i],left,row,175,36,14,Ink,true);
                }
            }else{
                Box(32,bar,236,42,"FFFFFF",14);
                BoardButton("我猜",276,bar,112,true);
                Text("没思路？看看四个选项 ›",32,bar+44,356,34,13,Ink,true);
            }
            return;
        }
        for(int i=0;i<6;i++){
            bool on=g.Tool==i;
            float left=30+i*60;
            Box(left,bar,56,35,on?"4567C7":"FFFFFFDB",11);
            Text(SketchTools[i],left,bar,56,35,13,on?"FFFFFF":Ink,true);
        }
        Box(30,bar+39,357,37,"FFFFFFDB",14);
        for(int i=1;i<SketchPad.Colors.Length;i++){
            float cx=42.5f+(i-1)*25,cy=bar+57;
            if(g.Ink==i){Dot(cx,cy,24,Ink);Dot(cx,cy,21,"FFFFFF");}
            Dot(cx,cy,17,SketchPad.Colors[i]);
        }
        Dot(327,bar+57,g.Width*1.5f+2,SketchPad.Colors[g.Ink]);
        Text("粗细",339,bar+40,45,34,12,Ink,true);
        if(g.Popup!=0){
            if(!g.Icons)g.Icons=g.Pad.ShapeIcons();
            var r=SketchGrid;
            Box(r.x-5,r.y-5,r.width+10,r.height+10,"28376444",14);
            Box(r.x-3,r.y-3,r.width+6,r.height+6,"F9FBFF",14);
            for(int i=0;i<16;i++){
                float left=r.x+i%4*r.width/4,row=r.y+i/4*r.height/4;
                Box(left+2,row+2,r.width/4-4,r.height/4-4,i==g.Shape?"D5E4FF":"EBF1FF",9);
                GUI.DrawTextureWithTexCoords(R(left,row,r.width/4,r.height/4),g.Icons,
                    new Rect(i%4*.25f,(3-i/4)*.25f,.25f,.25f));
            }
        }
    }
}
