using System;

public enum GameOutcome { None, Win, Loss, Draw, Aborted }
public enum GomokuAction { Start, Place, Threat, Block, Undo, Pause, Resume, End }
public enum GameActor { System, Visitor, Pet }

// One small envelope shared by producers. Payload types stay with their own rules.
public interface IPetEventSink<T>
{
    void Report(in PetEvent<T> fact);
}

public readonly struct PetEvent<T>
{
    public readonly Guid sessionId;
    public readonly long utcSeconds;
    public readonly int sequence;
    public readonly GameActor actor,target;
    public readonly T data;

    public PetEvent(Guid id,int version,GameActor actor,GameActor target,T data)
    {
        sessionId=id;
        sequence=version;
        utcSeconds=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        this.actor=actor;
        this.target=target;
        this.data=data;
    }
}

public struct GomokuSnapshot
{
    public GomokuAction action;
    public GomokuLevel level;
    public GameOutcome outcome;
    public int cell,moves,next,petBlocks;
    public bool petFirst,paused,immediateThreat;
    public float seconds;
}

public sealed class GomokuSession
{
    readonly Guid id=Guid.NewGuid();
    readonly Random random;
    readonly int[] blocks=new int[Gomoku.Capacity+1];
    readonly bool[] threats=new bool[Gomoku.Capacity+1];
    readonly IPetEventSink<GomokuSnapshot> sink;
    GomokuAI search;
    float delay,elapsed;
    public Gomoku Board {get;}
    public GomokuLevel Level {get;}
    public GameOutcome Outcome {get;private set;}
    public bool Paused {get;private set;}
    public int Version {get;private set;}
    public bool Active=>Outcome==GameOutcome.None&&!Paused;
    public PetEvent<GomokuSnapshot> Latest {get;private set;}
    public GomokuSnapshot Current
    {
        get{var state=Latest.data;state.seconds=elapsed;return state;}
    }
    public Exception ReportError {get;private set;}

    public GomokuSession(bool petFirst,GomokuLevel level,IPetEventSink<GomokuSnapshot> sink=null,int? seed=null)
    {
        this.sink=sink;
        random=seed.HasValue?new Random(seed.Value):new Random();
        Board=new Gomoku(petFirst);
        Level=level;
        delay=.8f;
        Emit(GomokuAction.Start,GameActor.Visitor);
    }

    void Emit(GomokuAction action,GameActor actor,int cell=-1)
    {
        var state=new GomokuSnapshot{
            action=action,level=Level,outcome=Outcome,cell=cell,moves=Board.Count,
            next=Board.Next,petFirst=Board.First==1,paused=Paused,seconds=elapsed,
            petBlocks=blocks[Board.Count],immediateThreat=threats[Board.Count]
        };
        var target=actor==GameActor.Pet?GameActor.Visitor:actor==GameActor.Visitor?GameActor.Pet:GameActor.System;
        Latest=new PetEvent<GomokuSnapshot>(id,++Version,actor,target,state);
        if(sink==null||ReportError!=null)return;
        try{sink.Report(Latest);}
        catch(Exception error){ReportError=error;} // A faulty observer cannot stall a match.
    }

    public bool Play(int cell)=>Active&&Board.Next==Gomoku.Visitor&&Move(cell);
    bool Move(int cell)
    {
        int side=Board.Next;
        if(!Board.Place(cell,side))return false;
        int n=Board.Count;
        var actor=side==1?GameActor.Pet:GameActor.Visitor;
        bool blocked=threats[n-1]&&Board.WouldWin(cell,-side)&&!Board.Done&&!Board.HasWinningMove(-side);
        blocks[n]=blocks[n-1]+(blocked&&side==1?1:0);
        threats[n]=!Board.Done&&Board.HasWinningMove(side);
        if(Board.Done)Outcome=Board.Winner==1?GameOutcome.Win:Board.Winner==-1?GameOutcome.Loss:GameOutcome.Draw;
        delay=threats[n]?1.1f:.65f+(float)random.NextDouble()*.28f;
        // The terminal event includes the final move. Never publish two results for one move.
        Emit(Board.Done?GomokuAction.End:blocked?GomokuAction.Block:threats[n]?GomokuAction.Threat:GomokuAction.Place,actor,cell);
        return true;
    }

    public void Tick(float dt)
    {
        if(!Active||dt<=0)return;
        elapsed+=dt;
        if(Board.Next!=Gomoku.Pet)return;
        delay-=dt;
        if(search==null)search=new GomokuAI(Board,Level,random);
        else search.Advance();
        if(!search.Ready||delay>0)return;
        int cell=search.Choice;
        search=null;
        Move(cell);
    }
    public bool Undo()
    {
        if(!Active||!Board.Undo())return false;
        search=null;
        Emit(GomokuAction.Undo,GameActor.Visitor);
        return true;
    }
    public void Pause(bool pause)
    {
        if(Outcome!=GameOutcome.None||Paused==pause)return;
        Paused=pause;
        Emit(pause?GomokuAction.Pause:GomokuAction.Resume,GameActor.Visitor);
    }
    public void Abort()
    {
        if(Outcome!=GameOutcome.None)return;
        search=null;
        Paused=false;
        Outcome=GameOutcome.Aborted;
        Emit(GomokuAction.End,GameActor.Visitor);
    }
}
