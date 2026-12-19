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
        Text(paused?"已暂停":r.Score.ToString("N0")+" 分",30,mid-99,360,43,24,Ink,true);
        Text($"完美 {r.Perfect}    良好 {r.Good}    错过 {r.Miss}",28,mid-62,364,30,14,Ink,true);
        Text($"最高连击 {r.Best}   ·   {g.Bpm} BPM",32,mid-35,356,28,13,Muted);
        BoardButton(paused?"继续合奏":"再来一次",48,mid+8,324,true);
        BoardButton("重新设置",48,mid+58,324);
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
    void DrawHighway(RagStage g)
    {
        var round=g.Round;
        float top=Rim+48,bottom=Dock-16,line=bottom-38,span=line-top;
        float ahead=g.Level==0?2.15f:g.Level==1?1.7f:1.36f;
        float Z(float time){
            float p=Mathf.Clamp01(1-(time-g.Now)/ahead);
            return p*(.54f+.46f*p);
        }
        Text(round.Score.ToString("D7"),32,Rim+3,116,38,17,Ink,true,TextAnchor.MiddleLeft);
        bool feedback=g.Now-round.FeedbackAt<.55f;
        string title=feedback?round.Feedback+(round.Combo>1?"  ×"+round.Combo:""):"演艺人";
        Text(title,141,Rim+3,138,38,feedback?13:15,feedback?(round.Feedback=="MISS"?"AB3359":"2454BB"):Ink,true);
        Text("暂停  Ⅱ",317,Rim+3,76,38,14,Ink,true);
        Box(27,top-6,366,bottom-top+8,"22294DEB",15);
        Box(38,top-7,344,3,"9DAAC3",2);
        Box(38,top-7,344*Mathf.Clamp01(g.Now/g.Song.Duration),3,"6BF0DB",2);
        for(int i=0;i<5;i++)Rail(210+(i-2)*44,top,210+(i-2)*90,line,1.2f,"C2D6FF68");
        for(int i=Mathf.Max(0,Mathf.CeilToInt(g.Beat));i<g.Beat+ahead/(4*g.Song.Step);i++){
            float z=Z(g.Song.At(i*4)),width=LaneWidth(z);
            Box(210-2*width,top+z*span,4*width,1,"DFEDFF39");
        }
        for(int lane=0;lane<4;lane++){
            float x=LaneX(1,lane);
            if(g.Down[lane])Rail(LaneX(.68f,lane),top+.68f*span,x,line,38,"FFFFFF28");
            Box(x-41,line-2,82,35,g.Down[lane]?LaneColor[lane]:"464E75",9);
            Box(x-41,line-3,82,4,LaneColor[lane],2);
            Text(LaneKey[lane],x-40,line+1,80,32,17,g.Down[lane]?Ink:"FFFFFF",true);
        }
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
                Rail(LaneX(tail,n.lane),top+tail*span,x,y,3,"FFFFFFA0");
            }
            Box(x-width/2,y-5,width,12,color,5);
            Box(x-width*.39f,y-4,width*.78f,2,"FFFFFFCA",1);
        }
        if(g.Now<RagScore.Lead){
            Text("准备  "+Mathf.CeilToInt(RagScore.Lead-g.Now),94,top+span*.24f,232,36,19,"FFFFFF",true);

        }
    }
}
