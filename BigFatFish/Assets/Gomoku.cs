using System;

// Row-major intersections. Black opens. Ownership stays +1 pet / -1 visitor across swaps.
public sealed class Gomoku
{
    public const int Size=15, Capacity=Size*Size, Center=Capacity/2;
    public const int Pet=1, Visitor=-1;
    readonly int[] cells=new int[Capacity], moves=new int[Capacity];
    readonly bool[] winning=new bool[Capacity];
    public int First {get;}
    public int Count {get;private set;}
    public int Winner {get;private set;}
    public bool Done=>Winner!=0||Count==Capacity;
    public int Next=>Done?0:Count%2==0?First:-First;
    public int Last=>Count==0?-1:moves[Count-1];
    public int this[int cell]=>cells[cell];
    public bool Highlight(int cell)=>winning[cell];
    public bool CanUndo=>!Done&&Count>(First==Pet?1:0);

    public Gomoku(bool petFirst=false){First=petFirst?Pet:Visitor;}
    internal int[] CopyCells()=>(int[])cells.Clone();

    internal static int Step(int cell,int dx,int dy)
    {
        int x=cell%Size+dx,y=cell/Size+dy;
        return (uint)x<Size&&(uint)y<Size?y*Size+x:-1;
    }
    internal static int Run(int[] board,int cell,int side,int dx,int dy,out int end)
    {
        int n=0;
        while((cell=Step(cell,dx,dy))>=0&&board[cell]==side)n++;
        end=cell;
        return n;
    }
    internal static void Direction(int axis,out int dx,out int dy)
    {
        dx=axis==1?0:1;
        dy=axis==0?0:axis==3?-1:1;
    }
    internal bool WouldWin(int cell,int side)
    {
        for(int axis=0;axis<4;axis++){
            Direction(axis,out int x,out int y);
            if(Run(cells,cell,side,x,y,out _)+Run(cells,cell,side,-x,-y,out _)>=4)return true;
        }
        return false;
    }
    internal bool HasWinningMove(int side)
    {
        if(Count<7)return false;
        for(int i=0;i<Capacity;i++)if(cells[i]==0&&WouldWin(i,side))return true;
        return false;
    }
    public bool Place(int cell,int side)
    {
        if(side==0||side!=Next||(uint)cell>=Capacity||cells[cell]!=0)return false;
        cells[cell]=side;
        moves[Count++]=cell;
        for(int axis=0;axis<4;axis++){
            Direction(axis,out int dx,out int dy);
            int a=Run(cells,cell,side,dx,dy,out _),b=Run(cells,cell,side,-dx,-dy,out _);
            if(a+b<4)continue;
            Winner=side;
            for(int i=-b;i<=a;i++)winning[cell+i*(dy*Size+dx)]=true;
        }
        return true;
    }
    // Remove the last visitor move and its reply, even while a reply is being computed.
    public bool Undo()
    {
        if(!CanUndo)return false;
        do{cells[moves[--Count]]=0;}while(Next!=Visitor);
        return true;
    }
}
