using UnityEngine;

// Both boards use the same glass header, play area and footer in PetHud coordinates.
public sealed partial class PetHud
{
    static readonly string[] FiveLevels={"简单","普通","困难"};
    int fivePreview=-1,fiveFinger;
    bool fivePressed,fiveRestart;
    float BoardFooter=>Dock-60;
    float BoardSpan=>Mathf.Min(358,BoardFooter-Rest-48);
    float BoardMid=>Rim+(BoardFooter-Rest+42)*.5f;
    float BoardTop=>BoardMid-BoardSpan*.5f;
    float FiveStep=>BoardSpan/16;
    float ThreeStep=>Mathf.Min(101,BoardSpan/3);
    void CancelGomokuInput(){fivePressed=false;fivePreview=-1;}
    internal void PauseGomoku()
    {
        if(Current!=Panel.Gomoku)return;
        CancelGomokuInput();
        fiveRestart=false;
        room.Five.Session?.Pause(true);
    }
    internal void GomokuInput(Vector2 screen,TouchPhase phase,int finger)
    {
        if(Current!=Panel.Gomoku)return;
        Measure();
        var p=new Vector2((screen.x-ox)/unit,(Screen.height-screen.y-oy)/unit);
        float step=FiveStep;
        int x=Mathf.RoundToInt((p.x-210)/step)+7,row=Mathf.RoundToInt((p.y-BoardMid)/step)+7;
        int cell=(uint)x<15&&(uint)row<15?row*15+x:-1;
        var game=room.Five;
        var session=game.Session;
        bool Hit(float left,float top,float width,float height)=>new Rect(left,top,width,height).Contains(p);
        if(phase==TouchPhase.Began){
            if(fivePressed||!GlassReady||lift>0)return;
            if(p.y>=Dock){Click(screen);return;}
            if(Hit(17,Rim,82,42)){Back();return;}
            if(session==null){
                for(int i=0;i<3;i++)if(Hit(42+i*114,BoardMid-42,108,42))game.Level=(GomokuLevel)i;
                if(Hit(42,BoardMid+10,336,42))game.PetFirst=p.x>210;
                if(Hit(31,BoardFooter,358,44))game.Start();
                return;
            }
            if(session.Paused){
                if(Hit(62,BoardMid-13,296,42))session.Pause(false);
                else if(Hit(62,BoardMid+39,296,42)){
                    if(fiveRestart)game.Start();
                    else game.Close();
                }
                return;
            }
            if(session.Board.Done){
                if(Hit(31,BoardFooter,171,44))game.Close();
                else if(Hit(212,BoardFooter,177,44)){game.PetFirst=!game.PetFirst;game.Start();}
                return;
            }
            if(Hit(320,Rim,83,42)){PauseGomoku();return;}
            if(Hit(31,BoardFooter,89,44)){session.Undo();return;}
            if(Hit(300,BoardFooter,89,44)){PauseGomoku();fiveRestart=true;return;}
            if(cell<0||session.Board.Next!=Gomoku.Visitor)return;
            fivePressed=true;
            fiveFinger=finger;
        }
        if(!fivePressed||finger!=fiveFinger)return;
        fivePreview=cell>=0&&session.Board[cell]==0?cell:-1;
        if(phase==TouchPhase.Ended&&fivePreview>=0)session.Play(fivePreview);
        if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled)CancelGomokuInput();
    }
    void BoardClick(Vector2 pos)
    {
        if(!GlassReady||lift>0)return;
        if(R(17,Rim,82,42).Contains(pos)){Back();return;}
        var board=room.Board;
        if(board.Done){
            if(R(31,BoardFooter,358,44).Contains(pos))room.BeginRound();
            return;
        }
        if(board.Thinking)return;
        int x=Mathf.RoundToInt(((pos.x-ox)/unit-210)/ThreeStep)+1;
        int y=Mathf.RoundToInt(((pos.y-oy)/unit-BoardMid)/ThreeStep)+1;
        if((uint)x<3&&(uint)y<3)room.PlaceMark(3*y+x);
    }
    void BoardButton(string label,float x,float y,float width,bool selected=false)
    {
        Box(x,y+2,width,42,"30457724",15);
        Box(x,y,width,42,selected?"4269C9":"FFFFFFEA",15);
        Text(label,x,y,width,42,15,selected?"FFFFFF":Ink,true);
    }
    void BoardHeader(string title)
    {
        Text("‹ 返回",21,Rim+2,72,39,14,"33589F",true);
        string line=room.SaveError?"存档写入失败，请检查可用空间":
            Time.time<room.MessageEnd&&room.Message!=null?room.Caption(room.Message):null;
        if(string.IsNullOrEmpty(line))Text(title,93,Rim+2,234,39,17,Ink,true);
        else{
            Text(title,93,Rim+6,234,17,13,Ink,true);
            Text(line,89,Rim+22,242,17,12,"365DA6");
        }
        Box(33,Rim+40,354,.7f,"63769D45");
    }
    void DrawBoardPage()
    {
        float footer=BoardFooter+Rim-Rest;
        if(Current==Panel.Board)DrawThree(footer);
        else DrawGomoku(footer);
    }
    void DrawThree(float footer)
    {
        var b=room.Board;
        BoardHeader(b.Done?(b.Result==0?"平局":b.Result>0?"大肥鱼赢啦":"你赢啦！"):b.Thinking?"大肥鱼在想…":"轮到你了");
        float step=ThreeStep,d=step-6;
        for(int i=0;i<9;i++){
            float x=210+(i%3-1)*step,y=BoardMid+(i/3-1)*step;
            Box(x-d/2,y-d/2+3,d,d,"39578342",15);
            Box(x-d/2,y-d/2,d,d,b.Highlight(i)?"FFE5A1":"FFFFFFED",15);
            if(b.cells[i]==1)Text("×",x-d/2,y-d*.56f,d,d,d*.84f,"EB7089",true);
            else if(b.cells[i]==-1){
                Dot(x,y,d*.62f,"456DCC");
                Dot(x,y,d*.37f,b.Highlight(i)?"FFE5A1":"FAFCFF");
            }
        }
        if(b.Done)BoardButton("再来一局",31,footer,358,true);
        else{
            Box(31,footer,358,42,"FFFFFFB0",15);
            Text("○  你",44,footer,118,42,15,"365FBF",true);
            Text("井字棋",153,footer,114,42,14,Muted,true);
            Text("×  大肥鱼",259,footer,127,42,15,"C94966",true);
        }
    }
    void DrawGomoku(float footer)
    {
        var game=room.Five;
        var s=game.Session;
        float size=BoardSpan,y=BoardTop,step=FiveStep,left=210-size/2,mid=BoardMid;
        BoardHeader(s==null?"五子棋":s.Paused?"已暂停":s.Board.Done?
            s.Outcome==GameOutcome.Win?"大肥鱼赢啦":s.Outcome==GameOutcome.Loss?"你赢啦！":"平局":
            s.Board.Next==1?"大肥鱼在想…":"轮到你了");
        if(s==null){
            float art=Mathf.Min(86,mid-Rim-141);
            if(art>35)FiveArt(210,mid-96-art/2,art);
            Text("横、竖或斜线先连五颗就赢",35,mid-88,350,39,16,Ink,true);
            for(int i=0;i<3;i++)BoardButton(FiveLevels[i],42+i*114,mid-42,108,(int)game.Level==i);
            BoardButton("我先下",42,mid+10,164,!game.PetFirst);
            BoardButton("大肥鱼先下",214,mid+10,164,game.PetFirst);
            Text("黑棋先行 · 按住预览，松手落子",36,mid+58,348,31,14,"455F92");
            BoardButton("开始对局",31,footer,358,true);
            return;
        }
        if(s.Paused){
            Text(fiveRestart?"重新开始这局？":"休息一下",48,mid-85,324,38,19,Ink,true);
            Text("放弃本局不计胜负",44,mid-51,332,31,13,"455F92");
            BoardButton("继续对局",62,mid-13,296,true);
            BoardButton(fiveRestart?"确认重开":"重新设置",62,mid+39,296);
            return;
        }
        if(!s.Board.Done)Text("暂停",320,Rim+2,78,39,14,"33589F",true);
        Box(left,y,size,size,"F5FAFFD0",15);
        for(int i=1;i<=15;i++){
            Box(left+i*step-.5f,y+step,1,14*step,"7994BC");
            Box(left+step,y+i*step-.5f,14*step,1,"7994BC");
        }
        for(int i=0;i<5;i++){
            int x=i==4?8:i%2==0?4:12,r=i==4?8:i<2?4:12;
            Dot(left+x*step,y+r*step,step*.24f,"4E678F");
        }
        var b=s.Board;
        for(int i=0;i<Gomoku.Capacity;i++){
            if(b[i]==0&&i!=fivePreview)continue;
            float x=left+(i%15+1)*step,r=y+(i/15+1)*step,d=step*.87f;
            bool black=b[i]==b.First;
            if(i==fivePreview){Dot(x,r,d+2,"4F7BE4");Dot(x,r,d,b.First==1?"FFFFFF":"303964");continue;}
            Dot(x,r+1,d+1,"40578788");
            Dot(x,r,d,black?"232F50":"8394B9");
            if(!black)Dot(x,r,d*.88f,"FFFFFF");
            Dot(x-d*.16f,r-d*.18f,d*.32f,black?"FFFFFF33":"FFFFFF");
            if(b.Highlight(i))Dot(x,r,d*.55f,"FF7953");
            else if(i==b.Last)Dot(x,r,d*.32f,"F05C52");
        }
        if(b.Done){
            BoardButton("重新设置",31,footer,171);
            BoardButton("换先手再来",212,footer,177,true);
        }else{
            if(b.CanUndo)BoardButton("悔棋",31,footer,89);
            else Text("悔棋",31,footer,89,42,15,Muted);
            Text((b.First==1?"你执白":"你执黑")+" · "+b.Count+" 手",120,footer,180,42,15,Ink,true);
            BoardButton("重开",300,footer,89);
        }
    }
}
