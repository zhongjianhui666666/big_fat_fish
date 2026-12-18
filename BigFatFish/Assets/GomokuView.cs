using UnityEngine;

// The dedicated panel shares PetHud's safe-area transform, font and drawing primitives.
public sealed partial class PetHud
{
    static readonly string[] FiveLevels={"简单","普通","困难"};
    int fivePreview=-1,fiveFinger;
    bool fivePressed,fiveRestart;
    const float FiveSize=372;
    float FiveTop=>h-FiveSize-69;
    const float FiveStep=FiveSize/16;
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
        float y=FiveTop,step=FiveStep;
        int x=Mathf.RoundToInt((p.x-210)/step)+7,row=Mathf.RoundToInt((p.y-y)/step)-1;
        int cell=(uint)x<15&&(uint)row<15?row*15+x:-1;
        var game=room.Five;
        var session=game.Session;
        bool Hit(float left,float top,float width,float height)=>new Rect(left,top,width,height).Contains(p);
        if(phase==TouchPhase.Began){
            if(fivePressed)return;
            if(Hit(10,y-56,72,54)){Back();return;}
            if(session==null){
                for(int i=0;i<3;i++)if(Hit(57+i*104,y+FiveSize*.5f-47,98,44))game.Level=(GomokuLevel)i;
                if(Hit(57,y+FiveSize*.5f+6,306,46))game.PetFirst=p.x>210;
                if(Hit(30,h-61,360,54))game.Start();
                return;
            }
            if(session.Paused){
                if(Hit(62,y+FiveSize*.5f-16,296,48))session.Pause(false);
                else if(Hit(62,y+FiveSize*.5f+38,296,48)){
                    if(fiveRestart)game.Start();
                    else game.Close();
                }
                return;
            }
            if(session.Board.Done){
                if(Hit(24,h-61,175,54))game.Close();
                else if(Hit(210,h-61,186,54)){game.PetFirst=!game.PetFirst;game.Start();}
                return;
            }
            if(Hit(329,y-56,80,54)){PauseGomoku();return;}
            if(Hit(24,h-61,110,54)){session.Undo();return;}
            if(Hit(292,h-61,104,54)){PauseGomoku();fiveRestart=true;return;}
            if(cell<0||session.Board.Next!=Gomoku.Visitor)return;
            fivePressed=true;
            fiveFinger=finger;
        }
        if(!fivePressed||finger!=fiveFinger)return;
        fivePreview=cell>=0&&session.Board[cell]==0?cell:-1;
        if(phase==TouchPhase.Ended&&fivePreview>=0)session.Play(fivePreview);
        if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled)CancelGomokuInput();
    }

    void FiveButton(string label,float x,float y,float width,bool selected=false)
    {
        Box(x,y,width,42,selected?"4264C4":"E7EFFB",14);
        Text(label,x,y,width,42,15,selected?"FFFFFF":Ink,true);
    }
    void DrawGomoku()
    {
        var game=room.Five;
        var s=game.Session;
        float size=FiveSize,y=FiveTop,step=FiveStep,left=210-size/2,mid=y+size/2;
        Card(10,y-55,400,size+114,23);
        Text("‹ 返回",16,y-52,64,48,15,Ink,true);
        Text(s==null?"五子棋":s.Paused?"已暂停":s.Board.Done?
            s.Outcome==GameOutcome.Win?"大肥鱼赢啦":s.Outcome==GameOutcome.Loss?"你赢啦！":"平局":
            s.Board.Next==1?"大肥鱼在想…":"轮到你了",80,y-52,260,48,19,Ink,true);
        if(s!=null&&!s.Paused&&!s.Board.Done)Text("暂停",330,y-52,72,48,15,Muted,true);
        Box(left,y,size,size,"F7D99F",16);
        for(int i=1;i<=15;i++){
            Box(left+i*step-.5f,y+step,1,14*step,"A47747");
            Box(left+step,y+i*step-.5f,14*step,1,"A47747");
        }
        for(int i=0;i<5;i++){
            int x=i==4?8:i%2==0?4:12,r=i==4?8:i<2?4:12;
            Dot(left+x*step,y+r*step,5,"875831");
        }
        if(s==null||s.Paused){
            Box(left,y,size,size,"583D2260",16);
            Card(43,mid-109,334,218,18);
            if(s==null){
                Text("横、竖或斜线先连五颗就赢",48,mid-103,324,48,16,Ink,true);
                for(int i=0;i<3;i++)FiveButton(FiveLevels[i],57+i*104,mid-46,98,(int)game.Level==i);
                FiveButton("我先下",57,mid+8,149,!game.PetFirst);
                FiveButton("大肥鱼先下",214,mid+8,149,game.PetFirst);
                Text("黑棋先行 · 按住预览，松手落子",46,mid+54,328,47,14,Muted);
                FiveButton("开始对局",30,h-56,360,true);
            }else{
                Text(fiveRestart?"重新开始这局？":"休息一下",48,mid-95,324,42,19,Ink,true);
                Text("放弃本局不计胜负",44,mid-62,332,38,13,Muted);
                FiveButton("继续对局",62,mid-14,296,true);
                FiveButton(fiveRestart?"确认重开":"重新设置",62,mid+40,296);
            }
            return;
        }
        var b=s.Board;
        for(int i=0;i<Gomoku.Capacity;i++){
            if(b[i]==0&&i!=fivePreview)continue;
            float x=left+(i%15+1)*step,r=y+(i/15+1)*step,d=step*.86f;
            bool black=b[i]==b.First;
            if(i==fivePreview){Dot(x,r,d,b.First==1?"FFFFFFAB":"20284399");continue;}
            Dot(x,r+1.6f,d,"754A3177");
            Dot(x,r,d,black?"202842":"FFFDF6");
            Dot(x-d*.16f,r-d*.18f,d*.32f,black?"FFFFFF33":"FFFFFF");
            if(b.Highlight(i))Dot(x,r,d*.55f,"FF7953");
            else if(i==b.Last)Dot(x,r,d*.28f,"F05C52");
        }
        if(b.Done){
            FiveButton("重新设置",24,h-56,175);
            FiveButton("换先手再来",210,h-56,186,true);
        }else{
            if(b.CanUndo)FiveButton("悔棋",24,h-56,110);
            else Text("悔棋",24,h-56,110,42,15,"A9B5C7");
            Text((b.First==1?"你执白":"你执黑")+" · "+b.Count+" 手",134,h-56,158,42,15,Ink,true);
            FiveButton("重开",292,h-56,104);
        }
        string line=room.SaveError?"存档写入失败，请检查可用空间":game.Comment;
        if(line==null&&b.Done&&Time.time<room.MessageEnd&&room.Message!=null)line=room.Caption(room.Message);
        if(line!=null){
            float top=Mathf.Max(0,y-96);
            Box(55,top,310,33,"303964ED",16);
            Text(line,55,top,310,33,14,"FFFFFF");
        }
    }
}
