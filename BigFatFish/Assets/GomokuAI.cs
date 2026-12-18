using System;
using System.Diagnostics;

public enum GomokuLevel { Easy, Normal, Hard }

// Search only a private snapshot. One slice may overrun by at most one candidate scan.
public sealed class GomokuAI
{
    const int Win=1000000;
    struct Move
    {
        public int cell,attack,defense,rank;
    }
    readonly int[] cells;
    readonly Move[] roots=new Move[10], replies=new Move[8], counters=new Move[1];
    readonly GomokuLevel level;
    int rootCount,index,best=int.MinValue;
    int replyIndex,replyCount,worst;
    double spent;
    public int Choice {get;private set;}=-1;
    public bool Ready {get;private set;}

    public GomokuAI(Gomoku board,GomokuLevel level,Random random)
    {
        this.level=level;
        if(board.Next!=Gomoku.Pet){Ready=true;return;}
        if(board.Count==0){Choice=Gomoku.Center;Ready=true;return;}
        cells=board.CopyCells();
        rootCount=Rank(cells,1,roots);
        Move top=roots[0];
        Choice=top.cell;
        if(top.attack>=Win){Ready=true;return;}
        if(level==GomokuLevel.Easy){
            if(top.defense<Win||random.Next(5)==0)Choice=roots[random.Next(Math.Min(5,rootCount))].cell;
            Ready=true;
        }
        else if(top.defense>=Win||top.attack>=80000)Ready=true;
    }

    // Two plies on normal. Hard looks one move further and prunes refuted roots.
    public void Advance(double milliseconds=1.5)
    {
        if(Ready)return;
        long start=Stopwatch.GetTimestamp();
        double elapsed;
        do{
            Move root=roots[index];
            int value=root.attack+root.defense/2;
            if(replyCount==0){
                cells[root.cell]=1;
                replyCount=Rank(cells,-1,replies);
                replyIndex=0;
                worst=int.MaxValue;
                if(level==GomokuLevel.Normal&&replyCount>0){
                    value-=replies[0].attack*2;
                    replyCount=0;
                }
            }else{
                Move reply=replies[replyIndex++];
                cells[reply.cell]=-1;
                int follow=Rank(cells,1,counters)>0?counters[0].attack:0;
                cells[reply.cell]=0;
                int score=reply.attack>=Win?-Win:follow>=Win?Win:
                    value+follow-2*reply.attack-reply.defense/2;
                worst=Math.Min(worst,score);
                if(worst<=best||replyIndex>=replyCount){value=worst;replyCount=0;}
            }
            if(replyCount==0){
                cells[root.cell]=0;
                if(value>best){best=value;Choice=root.cell;}
                index++;
            }
            elapsed=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
        }while(index<rootCount&&elapsed<milliseconds&&spent+elapsed<45);
        spent+=elapsed;
        Ready=index==rootCount||spent>=45;
    }

    static int Rank(int[] board,int side,Move[] top)
    {
        int count=0;
        for(int cell=0;cell<board.Length;cell++){
            if(board[cell]!=0||!Nearby(board,cell))continue;
            int a=Score(board,cell,side),d=Score(board,cell,-side);
            int rank=a>=Win?4*Win:d>=Win?3*Win:a>=80000?2*Win+a:
                2*a+d+14-Math.Abs(cell%15-7)-Math.Abs(cell/15-7);
            int j=count;
            while(j>0&&top[j-1].rank<rank){
                if(j<top.Length)top[j]=top[j-1];
                j--;
            }
            if(j==top.Length)continue;
            top[j]=new Move{cell=cell,attack=a,defense=d,rank=rank};
            if(count<top.Length)count++;
        }
        return count;
    }
    static bool Nearby(int[] board,int cell)
    {
        for(int axis=0;axis<4;axis++){
            Gomoku.Direction(axis,out int dx,out int dy);
            for(int sign=-1;sign<=1;sign+=2){
                int p=Gomoku.Step(cell,dx*sign,dy*sign);
                if(p>=0&&board[p]!=0)return true;
            }
        }
        return false;
    }
    // Evaluate a hypothetical stone without mutating the board. Count open ends and forks.
    internal static int Score(int[] board,int cell,int side)
    {
        int score=0,threes=0,fours=0;
        for(int axis=0;axis<4;axis++){
            Gomoku.Direction(axis,out int dx,out int dy);
            int n=1+Gomoku.Run(board,cell,side,dx,dy,out int left)
                   +Gomoku.Run(board,cell,side,-dx,-dy,out int right);
            if(n>=5)return Win;
            int open=(left>=0&&board[left]==0?1:0)+(right>=0&&board[right]==0?1:0);
            if(open==0)continue;
            if(n==4){score+=open==2?80000:9000;fours++;}
            else if(n==3){score+=open==2?1800:220;if(open==2)threes++;}
            else if(n==2)score+=open==2?90:12;
            else score+=open;
        }
        if(fours>=2)score+=80000;
        else if(threes+fours>=2)score+=6000;
        return score;
    }
}
