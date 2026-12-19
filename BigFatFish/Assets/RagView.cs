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
    internal void MusicInput()
    {
        Measure();
        if(Input.GetKeyDown(KeyCode.Space)){
            if(MusicGame.Live)MusicGame.PauseSong();
            else if(MusicGame.State==RagStage.Mode.Paused)MusicGame.ResumeSong();
        }
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount&&Current==Panel.Rhythm;i++){
                var t=Input.GetTouch(i);
                if(t.phase==TouchPhase.Began)MusicPress(new Vector2(t.position.x,Screen.height-t.position.y),t.fingerId);
                else if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)MusicGame.Finger(t.fingerId,-1,false);
            }
        }else if(Input.GetMouseButtonDown(0))MusicPress(new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y),10000);
        else if(Input.GetMouseButtonUp(0))MusicGame.Finger(10000,-1,false);
    }
    internal void MusicPress(Vector2 pos,int finger)
    {
        if(!GlassReady||lift>0)return;
        var g=MusicGame;
        float x=(pos.x-ox)/unit,y=(pos.y-oy)/unit,mid=MusicCenter,gap=RowGap;
        if(g.Live){
            if(y>=Rim&&y<Rim+40){if(x>=316)g.PauseSong();return;}
            if(y>=Rim+40&&x>=17&&x<403)g.Finger(finger,Mathf.Clamp((int)((x-30)/90),0,3),true);
            return;
        }
        if(y>=Dock){
            if(y<Dock+68&&x>=17.5f&&x<17.5f+5*Step)Click(new Vector2(pos.x,Screen.height-pos.y));
            return;
        }
        if(x>=17&&x<96&&y>=Rim&&y<Rim+42){Back();return;}
        if(x<34||x>386)return;
        if(g.State==RagStage.Mode.Setup){
            if(Mathf.Abs(y-(TempoY-gap))<20)g.Level=Mathf.Clamp((int)((x-34)/118),0,2);
            else if(Mathf.Abs(y-(TempoY))<20){
                if(x<130||x>290)g.Bpm=Mathf.Clamp(g.Bpm+(x<130?-4:4),60,144);
            }
            else if(Mathf.Abs(y-(TempoY+gap))<20)g.Excerpt=x<210;
            else if(y>=Dock-57&&y<=Dock-14)g.StartSong();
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
        BoardHeader("演艺人");
        float mid=MusicCenter,gap=RowGap;
        if(g.State==RagStage.Mode.Loading){
            Text("正在准备钢琴和哼唱…",30,mid-22,360,44,16,Ink,true);
            return;
        }
        if(g.State==RagStage.Mode.Setup){
            Text(g.Error??"D   F   J   K   ·   点按短音符，按住长音符",30,TempoY-gap-36-16,360,32,13,Ink,true);
            for(int i=0;i<3;i++)BoardButton(TempoLabels[i],34+i*119,TempoY-gap-21,114,g.Level==i);
            float y=TempoY-21;
            BoardButton("−",34,y,94);
            Text(g.Bpm+"  BPM",128,y,164,42,19,Ink,true);
            BoardButton("＋",292,y,94);
            BoardButton("练习段",34,TempoY+gap-21,172,g.Excerpt);
            int seconds=Mathf.RoundToInt(303.5f*60/g.Bpm);
            BoardButton($"全曲  {seconds/60}:{seconds%60:00}",214,TempoY+gap-21,172,!g.Excerpt);
            BoardButton("开始合奏",34,Dock-57,352,true);
            return;
        }
        bool paused=g.State==RagStage.Mode.Paused;
        var r=g.Round;
        string rank=r.Score==1000000?"全完美":r.Miss==0?"全连击":"演奏结束";
        Text(paused?"已暂停":rank+"   "+r.Score.ToString("N0"),25,mid-102,370,34,21,Ink,true);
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
    static float LaneWidth(float z)=>44+46*z;
    static float LaneX(float z,int lane)=>210+(lane-1.5f)*LaneWidth(z);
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
        Text(r.Score.ToString("N0"),33,Rim+2,112,38,19+pop*1.5f,Ink,true,TextAnchor.MiddleLeft);
        if(age<.55f){
            var old=GUI.color;
            GUI.color=old*new Color(1,1,1,Mathf.Clamp01((.55f-age)*8));
            Text("+"+r.Gain.ToString("N0"),132,Rim+5-age*11,65,33,12,"086B68",true);
            GUI.color=old;
        }
        bool broken=r.Combo==0&&g.Now-r.ComboAt<.36f;
        bool streak=r.Combo>=20;
        float pulse=Mathf.Clamp01(1-(g.Now-r.ComboAt)/.2f);
        Box(202,Rim+7,105,28,broken?"AC345A":streak?"6743B2":"364B87",14);
        float streakTime=(g.Now-r.MilestoneAt)/.55f;
        if(streakTime<1&&r.Combo>0){
            Shine(g,205+100*streakTime,Rim+21,72,29,"FFE593",.76f);
            for(int k=0;k<6;k++){
                float f=k%2==0?1:-1;
                Dot(214+k*16,Rim+21+f*(10+10*streakTime),5*(1-streakTime),"FFDC7D");
            }
        }
        Text("连击",209,Rim+7,37,28,12,streak?"FFE198":"DAE6FF",true);
        Text(r.Combo.ToString(),245,Rim+6,57,29,17+3*pulse,streak?"FFF0B3":"FFFFFF",true);
        Text("暂停  Ⅱ",317,Rim+3,76,38,14,Ink,true);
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
        string sub=held?"按住":hit.grade==RagGrade.Good?(hit.early?"偏早":"偏晚"):hit.grade==RagGrade.Miss?(hit.tail?"松早了":"漏键"):hit.tail?"收尾":"精准";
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
            float p=Mathf.Clamp01(1-(time-g.Now)/ahead);
            return p*(.54f+.46f*p);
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
        for(int i=0;i<5;i++){
            float from=210+(i-2)*44,to=210+(i-2)*90;
            if(i==0||i==4)Rail(from,top,to,line,6,"9097FF1A");
            Rail(from,top,to,line,1,i==0||i==4?"A8B5FF99":"ABC1FF4A");
        }
        for(int i=Mathf.Max(0,Mathf.CeilToInt(g.Beat));i<g.Beat+ahead/(4*g.Song.Step);i++){
            float z=Z(g.Song.At(i*4)),width=LaneWidth(z);
            Box(210-2*width,top+z*span,4*width,1,"DFEDFF39");
        }
        for(int lane=0;lane<4;lane++)DrawKey(g,lane,top,line);
        int last=round.First;
        while(last<round.Notes.Count&&round.Notes[last].time<=g.Now+ahead)last++;
        for(int i=last-1;i>=round.First;i--){
            var n=round.Notes[i];
            if(n.state==RagNote.State.Hit||n.state==RagNote.State.Miss)continue;
            float z=Z(n.time),x=LaneX(z,n.lane),y=top+z*span,width=LaneWidth(z)*.81f;
            string color=LaneColor[n.lane];
            if(n.end>n.time){
                float tail=Z(n.end);
                Rail(LaneX(tail,n.lane),top+tail*span,x,y,width*.32f,color);
                if(n.state==RagNote.State.Holding){
                    float light=Mathf.Repeat(g.Now*4,1);
                    Shine(g,LaneX(Mathf.Lerp(tail,z,light),n.lane),top+span*Mathf.Lerp(tail,z,light),47,74,"FFFFFF",.86f);
                }
                Rail(LaneX(tail,n.lane),top+tail*span,x,y,3,"FFFFFFA0");
            }
            Shine(g,x,y,width*1.35f,36,color,.43f);
            Box(x-width/2,y-3,width,12,"090E29AA",6);
            Box(x-width/2,y-6,width,12,color,5);
            Box(x-width*.45f,y-5,width*.9f,3,"FFFFFF94",2);
            if((n.mask&(n.mask-1))!=0)Dot(x,y,5,"FFFFFF");
            if(n.end>n.time)Box(x-7,y-1,14,3,"38326B9D",2);
        }
        for(int lane=0;lane<4;lane++)DrawBurst(g,lane,line);
        if(g.Now<RagScore.Lead){
            int clicks=Mathf.CeilToInt((RagScore.Lead-g.Now)/(2*g.Song.Step));
            Text(clicks>4?"准备":clicks.ToString(),94,top+span*.24f,232,36,22,"FFFFFF",true);
        }
    }
}
