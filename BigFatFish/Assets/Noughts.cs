using UnityEngine;

// +1 is the pet, -1 the visitor. No presentation state lives on the board.
public sealed class Noughts
{
    internal readonly string Id=System.Guid.NewGuid().ToString("N");
    public readonly int[] cells=new int[9];
    static readonly int[,] lines={{0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6}};
    public int Result {get;private set;}
    public int WinningLine {get;private set;}=-1;
    public bool Done=>Result!=0||moves==9;
    public bool Thinking=>moves%2==1&&!Done;
    int moves;
    public bool Highlight(int cell)=>WinningLine>=0&&(lines[WinningLine,0]==cell||lines[WinningLine,1]==cell||lines[WinningLine,2]==cell);
    public bool Place(int cell)
    {
        if(Done||cell<0||cell>8||cells[cell]!=0)return false;
        int side=Thinking?1:-1;
        cells[cell]=side;moves++;
        for(int i=0;i<8;i++)if(Sum(i)==3*side){Result=side;WinningLine=i;break;}
        return true;
    }
    int Sum(int i)=>cells[lines[i,0]]+cells[lines[i,1]]+cells[lines[i,2]];
    public int Threat(int side)
    {
        for(int i=0;i<8;i++)if(Sum(i)==2*side)
            for(int j=0;j<3;j++)if(cells[lines[i,j]]==0)return lines[i,j];
        return -1;
    }
    public int Choose()
    {
        if(!Thinking)return -1;
        int win=Threat(1),block=Threat(-1);
        if(win>=0)return win;
        if(block>=0&&Random.value<.82f)return block;
        if(cells[4]==0&&Random.value<.75f)return 4;
        int result=-1,n=0;
        for(int i=0;i<9;i++)if(cells[i]==0&&Random.Range(0,++n)==0)result=i;
        return result;
    }
}

public partial class FishRoom
{
    public Noughts Board {get;private set;}
    float readyAt;
    public bool BeginRound()
    {
        if(Activity=="Sleep"||Activity=="Climb"||Activity=="Wake"||Life.caught||InStudio){
            Say("先等等我呀。");return false;
        }
        if(!AtGlass){
            Play("Idle",0);
            actor.transform.position=Home;
        }else EndGameLine();
        Life.lastTouch=Life.clock;
        Board=new Noughts();
        bool protest=Life.streak<=-2&&Life.clock-Life.lastGrumble>75;
        if(protest)Life.lastGrumble=Life.clock;
        Perform(protest?Show.Refuse:Show.Hello);
        var last=Memory.TakeOpening(PetLife.Now,PlayKind.Noughts);
        if(last!=null)Say(last.outcome==GameOutcome.Loss?"上次你赢了，我这回要抢中间！":last.outcome==GameOutcome.Win?"上次我赢了，你先来！":"上回平手，今天再试一次。");
        return true;
    }
    public void PlaceMark(int cell)
    {
        if(Board==null||!Board.Place(cell))return;
        if(Board.Done){
            Life.Round(Board.Result);RecordPlay(ChatMemory.MatchRecord.Three(Board));
            Perform(Board.Result==0?Show.Even:Board.Result>0?
                (Life.streak>1?Show.Laugh:Pick(Show.Proud,Show.HappyDance)):
                (Life.streak<-1?Show.Sulk:Show.Shock));
            return;
        }
        if(Board.Thinking){
            readyAt=Time.time+Random.Range(.66f,1.15f);
            Perform(Board.Threat(-1)>=0?Show.Gasp:Show.Think);
        }
        else Perform(Board.Threat(1)>=0?Show.Cheers:Show.Hello);
    }
    void BoardTick()
    {
        if(hud.Current==PetHud.Panel.Board&&Board!=null&&Board.Thinking&&Time.time>=readyAt)PlaceMark(Board.Choose());
    }
}
