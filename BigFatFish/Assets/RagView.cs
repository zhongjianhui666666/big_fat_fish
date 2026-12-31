using UnityEngine;

public sealed partial class PetHud
{
    internal RagStage MusicGame {get;private set;}
    static readonly string[] LaneColor={"6BF0DB","FFD07E","FF97C2","AAA5FF"};
    static readonly string[] LaneKey={"D","F","J","K"};
    static readonly string[] TempoLabels={"简单","普通","困难"};
    float MusicCenter=>(Rim+40+Dock-8)/2;
    float RowGap=>Mathf.Clamp((Dock-Rim-134)/3,45,68);
    float TempoY=>(Rim+72+Dock-60)*.5f;
    void PianoArt(float x,float y,float d)
    {
        float u=d/110f;
        Box(x-55*u,y-14*u,110*u,58*u,"494882",9*u);
        for(int i=0;i<8;i++)Box(x+(i-4)*12*u,y-6*u,11*u,40*u,"FFFDF9",2*u);
        for(int i=0;i<7;i++)if(i!=2&&i!=6)Box(x+(i-3)*12*u-3.5f*u,y-7*u,7*u,24*u,"31345F",2*u);
        Text("♪",x-41*u,y-59*u,36*u,46*u,37*u,"EC7CAA",true);
        Text("♫",x+2*u,y-53*u,42*u,39*u,30*u,"7460D0",true);
    }
    bool CoverGrid=>Dock-Rim>=382;
    float TrackStep=>CoverGrid?Mathf.Clamp((Dock-Rim-56)/2.25f,150,220):72;
    Rect TrackWindow=>new Rect(23,Rim+45,374,Mathf.Max(1,Dock-Rim-55));
    float ScrollLimit=>Mathf.Max(0,TrackStep*(CoverGrid?(RagTrack.All.Length+1)/2:RagTrack.All.Length)-TrackWindow.height);
    Rect TrackCard(int slot)
    {
        float top=TrackWindow.y-Mathf.Clamp(MusicGame.Scroll,0,ScrollLimit);
        return CoverGrid?new Rect(31+184*(slot%2),top+TrackStep*(slot/2),174,TrackStep-8)
                        :new Rect(32,top+TrackStep*slot,356,TrackStep-4);
    }
    internal Vector2 TrackCenter(int slot)
    {
        var center=TrackCard(slot).center;
        return new Vector2(ox+center.x*unit,Screen.height-oy-center.y*unit);
    }
    void Cover(int index,float x,float y,float w,float h)
    {
        // The atlas is four across, numbered from the top. Inset to avoid adjacent texels.
        float u=.244f*Mathf.Min(1,w/h),v=.244f*Mathf.Min(1,h/w);
        var uv=new Rect((index%4+.5f)*.25f-u/2,1-(index/4+.5f)*.25f-v/2,u,v);
        if(MusicGame.Covers)GUI.DrawTextureWithTexCoords(R(x,y,w,h),MusicGame.Covers,uv);
        else PianoArt(x+w/2,y+h/2,Mathf.Min(w,h)*.8f);
    }
    void DrawLibrary(RagStage g)
    {
        BoardHeader("选曲  ·  "+RagTrack.All.Length+" 首");
        Rect view=TrackWindow,clip=R(view.x,view.y,view.width,view.height);
        float sx=ox,sy=oy;
        GUI.BeginGroup(clip);
        ox-=clip.x;oy-=clip.y;
        for(int index=0;index<RagTrack.All.Length;index++){
            Rect card=TrackCard(index);
            if(!view.Overlaps(card))continue;
            var track=RagTrack.All[index];
            bool current=g.TrackIndex==index;
            float x=card.x,y=card.y,w=card.width,h=card.height;
            Box(x,y+2,w,h,"26346531",11);
            Box(x,y,w,h,current?"415DC1":"FAFCFFFA",11);
            string ink=current?"FFFFFF":Ink,sub=current?"EFF4FF":Muted;
            if(w<200){
                Cover(index,x+6,y+6,w-12,h-53);
                Box(x+10,y+10,80,19,"172044D9",9);
                Text(track.Edition+"  "+track.Time(track.Tempo),x+10,y+10,80,19,11,"FFFFFF",true);
                Text(track.Title,x+4,y+h-46,w-8,24,track.Title.Length>10?13:15,ink,true);
                Text(track.Composer+"  ·  "+track.Tempo+" BPM",x+3,y+h-23,w-6,19,track.Composer.Length>13?9:11,sub);
            }else{
                float cy=y+h/2,tx=x+h+6;
                Cover(index,x+5,y+4,h-8,h-8);
                Text(track.Title,tx,cy-20,190,23,14,ink,true,TextAnchor.MiddleLeft);
                Text(track.Composer,tx,cy,190,20,11,sub,false,TextAnchor.MiddleLeft);
                Text(track.Edition+"  "+track.Time(track.Tempo),279,cy-20,101,23,12,ink,true,TextAnchor.MiddleRight);
                Text(track.Tempo+" BPM",281,cy,99,20,11,sub,false,TextAnchor.MiddleRight);
            }
        }
        float limit=ScrollLimit;
        if(limit>0){
            float thumb=view.height*view.height/(view.height+limit);
            Box(392,view.y,3,view.height,"FFFFFF60",1.5f);
            Box(392,view.y+(view.height-thumb)*Mathf.Clamp01(g.Scroll/limit),3,thumb,"5268AFBA",1.5f);
        }
        ox=sx;oy=sy;
        GUI.EndGroup();
    }
    void ScrollTracks()
    {
        var g=MusicGame;
        if(g.DragFinger!=-1)return;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        float input=(Input.GetKeyDown(KeyCode.DownArrow)?1:Input.GetKeyDown(KeyCode.UpArrow)?-1:0)*TrackStep
                    -Input.mouseScrollDelta.y*54;
        if(input!=0)g.Velocity=0;
        g.Scroll=Mathf.Clamp(g.Scroll+input+g.Velocity*dt,0,ScrollLimit);
        g.Velocity*=Mathf.Exp(-8*dt);
        if(g.Scroll==0||g.Scroll==ScrollLimit||Mathf.Abs(g.Velocity)<1)g.Velocity=0;
    }
    internal void MusicInput()
    {
        Measure();
        if(MusicGame.LibraryOpen){
            if(GlassReady&&lift<=0)ScrollTracks();
        }else if(MusicGame.State==RagStage.Mode.Setup&&!MusicGame.Calibrating){
            int direction=Input.GetKeyDown(KeyCode.LeftArrow)?-1:Input.GetKeyDown(KeyCode.RightArrow)?1:0;
            if(direction!=0)MusicGame.SelectTrack(MusicGame.TrackIndex+direction);
        }
        if(Input.GetKeyDown(KeyCode.Space)){
            if(MusicGame.Live)MusicGame.PauseSong();
            else if(MusicGame.State==RagStage.Mode.Paused)MusicGame.ResumeSong();
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        var game=MusicGame;
        if(game.Live&&game.ReadTouch(out var batch)){
            if(batch==null)return;
            for(int i=0;i<batch.Length&&game.Live;i+=5){
                float age=Mathf.Max(0,batch[i])*.001f;
                int id=batch[i+1];
                if(id<0||batch[i+2]==0)game.Finger(id,-1,false,age);
                else MusicPress(new Vector2(batch[i+3]*.00001f*Screen.width,
                                            batch[i+4]*.00001f*Screen.height),id,age);
            }
            return;
        }
#endif
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount&&Current==Panel.Rhythm;i++){
                var t=Input.GetTouch(i);
                MusicGesture(t.position,t.phase,t.fingerId);
            }
        }else if(Input.GetMouseButtonDown(0))MusicGesture(Input.mousePosition,TouchPhase.Began,10000);
        else if(Input.GetMouseButtonUp(0))MusicGesture(Input.mousePosition,TouchPhase.Ended,10000);
        else if(Input.GetMouseButton(0))MusicGesture(Input.mousePosition,TouchPhase.Moved,10000);
    }
    internal void MusicGesture(Vector2 pixel,TouchPhase phase,int finger)
    {
        var g=MusicGame;
        Vector2 pos=new Vector2(pixel.x,Screen.height-pixel.y);
        if(phase==TouchPhase.Began){MusicPress(pos,finger);return;}
        if(!g.LibraryOpen){
            if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled)g.Finger(finger,-1,false);
            return;
        }
        if(g.DragFinger!=finger)return;
        if(phase==TouchPhase.Canceled){g.StopScroll();return;}
        var point=new Vector2((pos.x-ox)/unit,(pos.y-oy)/unit);
        var delta=point-g.DragStart;
        if(delta.sqrMagnitude>36)g.Dragging=true;
        if(g.Dragging){
            float next=Mathf.Clamp(g.DragOrigin-delta.y,0,ScrollLimit);
            if(phase!=TouchPhase.Ended||next!=g.Scroll){
                float speed=(next-g.Scroll)/Mathf.Max(.001f,Time.unscaledDeltaTime);
                g.Velocity=Mathf.Lerp(g.Velocity,Mathf.Clamp(speed,-1400,1400),.4f);
            }
            g.Scroll=next;
        }
        if(phase!=TouchPhase.Ended)return;
        g.DragFinger=-1;
        if(g.Dragging||!TrackWindow.Contains(point))return;
        for(int i=0;i<RagTrack.All.Length;i++){
            var card=TrackCard(i);
            if(card.Contains(point)&&card.Contains(g.DragStart)){g.SelectTrack(i);break;}
        }
    }
    internal void MusicPress(Vector2 pos,int finger,float age=0)
    {
        if(!GlassReady||lift>0)return;
        var g=MusicGame;
        float x=(pos.x-ox)/unit,y=(pos.y-oy)/unit,mid=MusicCenter,gap=RowGap;
        if(g.Live){
            if(y>=Rim&&y<Rim+40){if(x>=316)g.PauseSong();return;}
            if(y>=Rim+40&&x>=17&&x<403){
                float z=Mathf.InverseLerp(Rim+48,Dock-64,y);
                int lane=Mathf.Clamp(Mathf.FloorToInt(2+(x-210)/LaneWidth(z)),0,3);
                g.Finger(finger,lane,true,age);
            }
            return;
        }
        if(y>=Dock){
            if(y<Dock+68&&x>=17.5f&&x<17.5f+5*Step)Click(new Vector2(pos.x,Screen.height-pos.y));
            return;
        }
        if(g.Calibrating){
            if(y<Rim+42||Mathf.Abs(y-mid-65)<21)g.Calibrating=false;
            else if(Mathf.Abs(y-mid-116)<21)g.Diagnostics=!g.Diagnostics;
            else if(Mathf.Abs(y-mid)<22)g.AdjustOffset(x<146?g.OffsetMs-10:x>274?g.OffsetMs+10:0);
            return;
        }
        if(x>=17&&x<96&&y>=Rim&&y<Rim+42){
            Back();
            return;
        }
        if(g.LibraryOpen){
            var point=new Vector2(x,y);
            if(g.DragFinger==-1&&TrackWindow.Contains(point)){
                g.StopScroll();
                g.DragFinger=finger;g.DragStart=point;g.DragOrigin=g.Scroll;
            }
            return;
        }
        if(x<34||x>386)return;
        if(g.State==RagStage.Mode.Setup){
            if(y>=Rim&&y<Rim+42&&x>=316)g.Calibrating=true;
            else if(Mathf.Abs(y-(TempoY-gap-36))<15&&x<94)g.SelectTrack(g.TrackIndex-1);
            else if(Mathf.Abs(y-(TempoY-gap-36))<15&&x>326)g.SelectTrack(g.TrackIndex+1);
            else if(Mathf.Abs(y-(TempoY-gap))<20)g.Level=Mathf.Clamp((int)((x-34)/118),0,2);
            else if(Mathf.Abs(y-(TempoY))<20){
                if(x<130||x>290)g.Bpm=Mathf.Clamp(g.Bpm+(x<130?-4:4),60,144);
            }
            else if(Mathf.Abs(y-(TempoY+gap))<20)g.Excerpt=x<210;
            else if(y>=Dock-57&&y<=Dock-15){
                if(x<=174)g.AutoPlay=!g.AutoPlay;
                else if(x>=184)g.StartSong();
            }
        }else if(g.State==RagStage.Mode.Paused||g.State==RagStage.Mode.Result){
            if(y>=mid+8&&y<=mid+50){
                if(g.State==RagStage.Mode.Paused)g.ResumeSong();else g.StartSong();
            }else if(y>=mid+58&&y<=mid+100)g.ResetSong();
        }
    }
    void DrawMusic()
    {
        var g=MusicGame;
        if(g.Live){DrawHighway(g);return;}
        if(g.LibraryOpen){DrawLibrary(g);return;}
        if(g.Calibrating){
            BoardHeader("节奏校准");
            float center=MusicCenter;
            Text("总是偏晚就加，总是偏早就减",30,center-88,360,32,16,Ink,true);
            Text("正值让谱面和判定延后  ·  点数字归零",30,center-58,360,26,12,Muted);
            BoardButton("−10",40,center-21,100);
            Text(g.OffsetMs+" ms",140,center-21,140,42,19,Ink,true);
            BoardButton("+10",280,center-21,100);
            BoardButton("完成",40,center+44,340,true);
            BoardButton(g.Diagnostics?"触摸诊断 · 开":"触摸诊断 · 关",40,center+95,340,g.Diagnostics);
            return;
        }
        BoardHeader(g.Track.Title);
        if(g.State==RagStage.Mode.Setup){
            Box(323,Rim+6,64,29,"415DC1",14);
            Text("校准 ›",323,Rim+6,64,29,14,"FFFFFF",true);
        }
        float mid=MusicCenter,gap=RowGap;
        if(g.State==RagStage.Mode.Loading){
            Text("正在准备钢琴和哼唱…",30,mid-22,360,44,16,Ink,true);
            return;
        }
        if(g.State==RagStage.Mode.Setup){
            float cy=TempoY-gap-36;
            Text("‹",34,cy-15,58,30,22,Ink,true);
            Text("›",328,cy-15,58,30,22,Ink,true);
            Text(g.Error??g.Track.Composer+"   ·   "+(g.TrackIndex+1)+" / "+RagTrack.All.Length,92,cy-15,236,30,g.Track.Composer.Length>13?11:13,Ink,true);
            if(cy-Rim>95){
                float d=Mathf.Min(120,cy-Rim-66);
                Box(207-d/2,cy-21-d,d+6,d+6,"FFFFFFDF",6);
                Cover(g.TrackIndex,210-d/2,cy-18-d,d,d);
            }else Cover(g.TrackIndex,92,cy-12,24,24);
            for(int i=0;i<3;i++)BoardButton(TempoLabels[i],34+i*119,TempoY-gap-21,114,g.Level==i);
            float y=TempoY-21;
            BoardButton("−",34,y,94);
            Text(g.Bpm+"  BPM",128,y,164,42,19,Ink,true);
            BoardButton("＋",292,y,94);
            BoardButton("练习段  "+g.Track.Time(g.Bpm,true),34,TempoY+gap-21,172,g.Excerpt);
            BoardButton(g.Track.Edition+"  "+g.Track.Time(g.Bpm),214,TempoY+gap-21,172,!g.Excerpt);
            if(Dock-TempoY-gap>113)
                Text(g.AutoPlay?"大肥鱼自动演奏   ·   不记录成绩":"金色宽音按任一处   ·   长音按住   ·   最多双押",34,(TempoY+gap+Dock-36)/2-14,352,28,13,Ink,true);
            float bottom=Dock-57;
            Box(34,bottom,140,42,"FFFFFFDD",16);
            Text("自动演奏",39,bottom,78,42,14,Ink,true);
            Box(120,bottom+10,42,22,g.AutoPlay?"415DC1":"9AA9C5",11);
            Box(g.AutoPlay?142:122,bottom+12,18,18,"FFFFFF",9);
            BoardButton(g.AutoPlay?"观看演奏":Application.isMobilePlatform?"开始合奏":"开始合奏  ·  D F J K",184,bottom,202,true);
            return;
        }
        bool paused=g.State==RagStage.Mode.Paused;
        var r=g.Round;
        string rank=r.Score==1000000?"全完美":r.Miss==0?"全连击":"演奏结束";
        if(g.NewBest)rank=rank=="演奏结束"?"新纪录":rank+" · 新纪录";
        Text(g.AutoPlay?(paused?"自动演奏已暂停":"自动演奏结束  ·  不计成绩"):paused?"已暂停":rank+"   "+r.Score.ToString("N0"),25,mid-102,370,34,21,Ink,true);
        ResultStat(48,"PERFECT",r.Perfect,"FFF2CE","885311",mid);
        ResultStat(158,"GOOD",r.Good,"D8FCF7","0E6967",mid);
        ResultStat(268,"MISS",r.Miss,"FFE3EF","A53057",mid);
        Text($"最高连击 {r.Best}   ·   {TempoLabels[g.Level]}   ·   {g.Bpm} BPM",32,mid-25,356,27,13,Ink,true);
        BoardButton(paused?"继续合奏":"再来一次",48,mid+8,324,true);
        BoardButton("重新设置",48,mid+58,324);
    }

    void ResultStat(float x,string grade,int count,string bg,string ink,float mid)
    {
        Box(x,mid-65,104,40,bg,11);
        Text(grade,x,mid-64,104,16,10,ink,true);
        Text(count.ToString(),x,mid-50,104,24,16,ink,true);
    }

    // Project the four lanes from a narrow horizon to the stationary hit line.
    static float LaneWidth(float z)=>47+43*z;
    static float LaneX(float z,float lane)=>210+(lane-1.5f)*LaneWidth(z);
    void Rail(float x,float y,float endX,float endY,float thickness,string color)
    {
        var old=GUI.matrix;
        var delta=new Vector2(endX-x,endY-y);
        GUIUtility.RotateAroundPivot(Mathf.Atan2(-delta.x,delta.y)*Mathf.Rad2Deg,R(x,y,0,0).position);
        Box(x-thickness/2,y,thickness,delta.magnitude,color,thickness/2);
        GUI.matrix=old;
    }
    void Shine(RagStage g,float x,float y,float width,float height,string tint,float strength)
    {
        var old=GUI.color;
        Color c=C(tint);
        c.a*=strength;
        GUI.color=old*c;
        GUI.DrawTexture(R(x-width/2,y-height/2,width,height),g.Glow);
        GUI.color=old;
    }
    void DrawPerformance(RagStage g)
    {
        var r=g.Round;
        float age=g.Now-r.ScoreAt,pop=Mathf.Clamp01(1-age/.18f);
        Text(g.AutoPlay?"自动演奏":r.Score.ToString("N0"),33,Rim+2,112,38,19+pop*1.5f,Ink,true,TextAnchor.MiddleLeft);
        if(!g.AutoPlay&&age<.55f){
            var old=GUI.color;
            GUI.color=old*new Color(1,1,1,Mathf.Clamp01((.55f-age)*8));
            Text("+"+r.Gain.ToString("N0"),132,Rim+5-age*11,65,33,12,"086B68",true);
            GUI.color=old;
        }
        Text(g.Track.Title,198,Rim+1,118,24,g.Track.Title.Length>8?10:12,Ink,true);
        Text(TempoLabels[g.Level]+"  ·  "+g.Bpm+" BPM",198,Rim+21,118,17,10,Muted,true);
        Text("暂停  Ⅱ",317,Rim+3,76,38,14,Ink,true);
    }

    void DrawCombo(RagStage g,float top,float span)
    {
        var r=g.Round;
        float age=g.Now-r.ComboAt;
        if(r.Combo==0&&(age>.32f||r.Best==0))return;
        bool broken=r.Combo==0;
        float t=Mathf.Clamp01(age/.26f);
        float spring=Mathf.Exp(-5*t)*Mathf.Cos(10*t);
        float cy=top+span*.32f-6*spring;
        float size=Mathf.Min(Mathf.Clamp(span*.145f,32,43),r.Combo>=1000?24:r.Combo>=100?31:43)*(1+.19f*spring);
        float burst=Mathf.Clamp01((g.Now-r.MilestoneAt)/.48f);
        string tint=broken?"FF95AF":r.Combo>=20?"FFE292":"9CF7FF";
        string number=r.Combo.ToString();
        Shine(g,210,cy,180,104,tint,.17f+.18f*(1-t));
        Text(number,130,cy-32,160,69,size,"0B112F",true);
        Text(number,130,cy-35,160,69,size,broken?"FF95AF":r.Combo>=20?"FFF0B0":"FFFFFF",true);
        Text("C O M B O",145,cy+size*.46f,130,18,9,tint,true);
        for(int side=-1;side<=1;side+=2){
            float x=210+side*(24+4*spring);
            if(r.Combo<100)Dot(x+side*7,cy,4,tint);
            if(burst<1&&!broken){
                for(int k=-2;k<=2;k++){
                    float offset=side*(18+burst*30);
                    Dot(x+offset,cy+k*(6+14*burst),5*(1-burst),"FFEAB0");
                }
            }
        }
    }

    static string Accent(RagGrade grade)
    {
        return grade==RagGrade.Perfect?"FFE180":grade==RagGrade.Good?"71F1F3":grade==RagGrade.Miss?"FF90AC":"C2B5FF";
    }

    void DrawKey(RagStage g,int lane,float top,float line)
    {
        var hit=g.Round.Hits[lane];
        float age=g.Now-hit.at,x=LaneX(1,lane);
        bool held=g.Round.Holding(lane),down=g.Down[lane];
        bool active=hit.grade!=RagGrade.None&&(age<.45f||held);
        string tint=active?Accent(hit.grade):LaneColor[lane];
        float press=down?2:active?Mathf.Clamp01(1-age/.13f)*3:0;
        float beat=1-Mathf.Repeat(g.Beat,1);
        Shine(g,x,line-7,88,88,LaneColor[lane],.12f+.15f*beat*beat);
        if(down||held){
            Shine(g,x,line-26,94,148,tint,.58f);
            Rail(LaneX(.65f,lane),Mathf.Lerp(top,line,.65f),x,line,48,"D2DEFF18");
            Rail(LaneX(.85f,lane),Mathf.Lerp(top,line,.85f),x,line,66,"D2DEFF16");
        }
        Box(x-42,line+3+press,84,39,active?tint:down?LaneColor[lane]:"354370",9);
        Box(x-41,line-4,82,7,"FFFFFF25",3);
        Box(x-41,line-2,82,3,tint,2);
        if(!active){
            Text(LaneKey[lane],x-40,line+4+press,80,36,17,down?Ink:"FFFFFF",true);
            return;
        }
        string title=held?"HOLD":hit.grade==RagGrade.Perfect?"PERFECT":hit.grade==RagGrade.Good?"GOOD":"MISS";
        string sub=held?"按住":hit.grade==RagGrade.Good?(hit.early?"早 ":"晚 ")+hit.offset+" ms":hit.grade==RagGrade.Miss?(hit.tail?"松早了":"漏键"):hit.tail?"收尾":"精准";
        Text(title,x-42,line+5+press,84,20,13+Mathf.Clamp01(1-age/.15f)*1.6f,"162247",true);
        Text(sub,x-41,line+23+press,82,16,10,"374261",true);
    }

    void DrawBurst(RagStage g,int lane,float line)
    {
        var hit=g.Round.Hits[lane];
        if(hit.grade==RagGrade.None)return;
        float x=LaneX(1,lane),age=g.Now-hit.at;
        bool held=g.Round.Holding(lane);
        bool perfect=hit.grade==RagGrade.Perfect,miss=hit.grade==RagGrade.Miss;
        float t=age/(perfect?.34f:.24f);
        if(t>=1&&!held)return;
        var old=GUI.color;
        string tint=Accent(hit.grade);
        if(held){
            for(int i=0;i<5;i++){
                float f=Mathf.Repeat(age*2+i*.2f,1);
                Dot(x+(i%2==0?1:-1)*(14+6*f),line-42*f,4*(1-f),tint);
            }
        }
        if(t<1){
            float fade=1-t,travel=1-fade*fade;
            GUI.color=old*new Color(1,1,1,fade);
            if(!miss){
                Box(x-39,line-6,78,12,"FFFFFF55",6);
                Box(x-36,line-2,72,4,"FFFFFF",2);
                Shine(g,x,line-8,116,126,tint,.98f);
                Shine(g,x,line,104,25,"FFFFFF",1);
                Dot(x,line,20*fade,"FFFFFF9A");
            }
            int count=perfect?9:5;
            for(int i=0;i<count;i++){
                float dx=(i/(float)(count-1)-.5f)*74;
                float height=(perfect?53:32)*(i%2==0?1:.62f);
                float px=x+dx*(.38f+.62f*travel);
                float py=line-4-(miss?10*fade:height*travel*(1-.00035f*dx*dx)-10*t*t);
                float d=1+fade*3;
                if(perfect&&i%2==0){
                    Box(px-d*1.4f,py-.8f,d*2.8f,1.6f,tint,1);
                    Box(px-.8f,py-d*2,1.6f,d*4,tint,1);
                }
                if(miss)Box(px-3,py,6,2,tint,1);
                else Dot(px,py,d,i%2==0?"FFFFFF":tint);
            }
        }
        GUI.color=old;
    }

    void DrawHighway(RagStage g)
    {
        var round=g.Round;
        float top=Rim+48,bottom=Dock-16,line=bottom-48,span=line-top;
        float ahead=g.Level==0?2.15f:g.Level==1?1.7f:1.36f;
        float Z(float time){
            float p=Mathf.Max(0,1-(time-g.Now)/ahead);
            return p>1?1+Mathf.Min(.07f,20/span)*(g.Now-time)/round.Window:p;
        }
        DrawPerformance(g);
        Box(25,top-6,370,bottom-top+11,"323D71",16);
        Box(27,top-5,366,bottom-top+7,"171D40",15);
        Shine(g,210,top+45,360,180,"6867DD",.35f);
        Shine(g,210,line-60,360,210,"5854A1",.25f);
        float progress=Mathf.Clamp01(g.Now/g.Song.Duration);
        Box(39,top-6,342,3,"56618B",2);
        Box(39,top-6,342*progress,3,"6BF0DB",2);
        Dot(39+342*progress,top-4.5f,5,"E0FFFC");
        for(int i=-2;i<=2;i++){
            float from=210+i*LaneWidth(0),to=210+i*LaneWidth(1);
            bool edge=Mathf.Abs(i)==2;
            if(edge)Rail(from,top,to,line,6,"9097FF1A");
            Rail(from,top,to,line,1,edge?"A8B5FF99":"ABC1FF4A");
        }
        for(int i=Mathf.Max(0,Mathf.CeilToInt(g.Beat));i<g.Beat+ahead/(4*g.Song.Step);i++){
            float z=Z(g.Song.At(i*4)),width=LaneWidth(z);
            Box(210-2*width,top+z*span,4*width,1,"DFEDFF39");
        }
        for(int side=-1;side<=1;side+=2){
            for(int k=0;k<5;k++){
                float z=Mathf.Repeat(g.Beat*.18f+k*.2f,1);
                float x=210+side*(2*LaneWidth(z)+6*(1-z));
                float y=top+z*span;
                Shine(g,x,y,18,40,side<0?"73EEEA":"BF98FF",.65f);
                Dot(x,y,2+2*z,"E0E5FF");
            }
        }
        DrawCombo(g,top,span);
        for(int lane=0;lane<4;lane++)DrawKey(g,lane,top,line);
        int last=round.First;
        while(last<round.Notes.Count&&round.Notes[last].time<=g.Now+ahead)last++;
        for(int i=last-1;i>=round.First;i--){
            var n=round.Notes[i];
            if(n.state==RagNote.State.Hit||n.state==RagNote.State.Miss)continue;
            float z=n.state==RagNote.State.Holding?1:Z(n.time),x=LaneX(Mathf.Min(1,z),n.Center),y=top+z*span,width=LaneWidth(Mathf.Min(1,z))*(n.width-.19f);
            string color=n.width>1?"FFD276":LaneColor[n.lane];
            if(n.end>n.time){
                float tail=Z(n.end);
                Rail(LaneX(tail,n.Center),top+tail*span,x,y,width*.32f,color);
                if(n.state==RagNote.State.Holding){
                    float light=Mathf.Repeat(g.Now*4,1);
                    Shine(g,LaneX(Mathf.Lerp(tail,z,light),n.Center),top+span*Mathf.Lerp(tail,z,light),47,74,"FFFFFF",.86f);
                }
                Rail(LaneX(tail,n.Center),top+tail*span,x,y,3,"FFFFFFA0");
            }
            Shine(g,x,y,width*1.35f,36,color,.43f);
            Box(x-width/2,y-3,width,12,"090E29AA",6);
            if(n.width>1){
                // One uninterrupted gold cap and a single central gem denote one press.
                Box(x-width/2,y-7,width,15,"FFBD4F",7);
                Box(x-width/2+2,y-6,width-4,10,"FFE19B",5);
                Box(x-width/2+5,y-5,width-10,2,"FFF9DF",1);
                Dot(x,y,13,"C77B2E");
                Dot(x,y,9,"FFFBE4");
                for(int sign=-1;sign<=1;sign+=2){
                    Rail(x+sign*17,y-3,x+sign*12,y,2,"BC7028");
                    Rail(x+sign*17,y+3,x+sign*12,y,2,"BC7028");
                }
            }else{
                var old=GUI.color;
                GUI.color=old*C(color);
                GUI.DrawTexture(R(x-width/2,y-7,width,15),g.NoteSkin);
                GUI.color=old;
                Box(x-width*.42f,y-5,width*.84f,2,"FFFFFFA8",1);
                if(n.mask!=n.Lanes)Dot(x,y,5,"FFFFFF");
            }
            float glint=Mathf.Repeat(g.Now*1.8f+n.lane*.21f,1);
            Box(x+width*(glint*.72f-.36f)-3,y-5,6,2,"FFFFFF",1);
            if(n.end>n.time)Box(x-7,y-1,14,3,"38326B9D",2);
        }
        for(int lane=0;lane<4;lane++)DrawBurst(g,lane,line);
        if(g.Diagnostics){
            var q=g.InputQueue;
            Box(36,top+5,348,22,"111933E6",9);
            Text($"{1/Mathf.Max(.001f,Time.smoothDeltaTime):0} FPS   ·   按下 {q.Presses}   ·   取消 {q.Cancels}   ·   触摸等待 {q.LastDelay} ms",36,top+5,348,22,12,"FFFFFF",true);
            for(int i=0;i<4;i++)if(q.Counts[i]>0){
                float x=LaneX(1,i);
                Dot(x,line-24,10,"7BFAE9");
                Text(q.Counts[i].ToString(),x-12,line-36,24,24,13,Ink,true);
            }
        }
        if(g.Now<RagScore.Lead){
            int clicks=Mathf.CeilToInt((RagScore.Lead-g.Now)/(2*g.Song.Step));
            Text(clicks>4?"准备":clicks.ToString(),94,top+span*.24f,232,36,22,"FFFFFF",true);
        }
    }
}
