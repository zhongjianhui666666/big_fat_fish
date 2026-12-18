using System;
using System.Collections.Generic;
using UnityEngine;
using Random=System.Random;

// Run with -batchmode -quit -executeMethod GomokuCheck.Run. No scene or save needed.
public static class GomokuCheck
{
    sealed class Observer : IPetEventSink<GomokuSnapshot>
    {
        public readonly List<PetEvent<GomokuSnapshot>> events=new List<PetEvent<GomokuSnapshot>>();
        public bool fail;
        public void Report(in PetEvent<GomokuSnapshot> fact)
        {
            if(fail)throw new InvalidOperationException();
            events.Add(fact);
        }
    }
    static void Check(bool ok,string label)
    {
        if(!ok)throw new InvalidOperationException("Gomoku: "+label);
    }
    static Gomoku Board(params int[] moves)
    {
        var b=new Gomoku();
        foreach(int m in moves)Check(b.Place(m,b.Next),"fixture "+m);
        return b;
    }
    static int Choose(Gomoku b,GomokuLevel level)
    {
        var ai=new GomokuAI(b,level,new Random(13));
        for(int i=0;i<100&&!ai.Ready;i++)ai.Advance(0);
        Check(ai.Ready,"bounded search");
        return ai.Choice;
    }
    static void Lines()
    {
        foreach(int delta in new[]{1,15,16,14}){
            int a=delta==14?14:0;
            var b=Board(a,201,a+delta,203,a+delta*2,205,a+delta*3,207,a+delta*4);
            Check(b.Done&&b.Winner==-1&&b.Highlight(a)&&b.Highlight(b.Last),"line "+delta);
            Check(!b.Place(110,1)&&!b.Undo()&&Choose(b,GomokuLevel.Normal)==-1,"terminal");
        }
        var wrap=Board(13,101,14,103,15,105,16,107,17);
        Check(!wrap.Done,"row wrap");
        var longLine=Board(0,101,1,103,2,105,4,107,5,109,3);
        Check(longLine.Winner==-1&&longLine.Highlight(5),"overline");
        var draw=new Gomoku();
        var black=new Queue<int>();
        var white=new Queue<int>();
        for(int i=0;i<Gomoku.Capacity;i++)((i%15+2*(i/15))%4<2?black:white).Enqueue(i);
        for(int i=0;i<Gomoku.Capacity;i++)
            Check(draw.Place((i%2==0?black:white).Dequeue(),draw.Next),"draw move "+i);
        Check(draw.Done&&draw.Winner==0,"full board draw");
    }
    static void Strategy()
    {
        var win=Board(0,30,1,31,2,32,3,33,80);
        var block=Board(0,30,1,51,3,75,4);
        foreach(GomokuLevel level in Enum.GetValues(typeof(GomokuLevel))){
            Check(Choose(win,level)==34,"win before block "+level);
            if(level!=GomokuLevel.Easy)Check(Choose(block,level)==2,"broken four "+level);
            var b=new Gomoku(true);
            Check(Choose(b,level)==112,"opening");
            var random=new Random(71);
            while(!b.Done){
                int cell;
                if(b.Next==1)cell=Choose(b,level);
                else do{cell=random.Next(225);}while(b[cell]!=0);
                Check(b.Place(cell,b.Next),"legal "+level);
            }
        }
    }
    static void Reply(GomokuSession s)
    {
        for(int i=0;i<100&&s.Active&&s.Board.Next==1;i++)s.Tick(.5f);
        Check(!s.Active||s.Board.Next==-1,"completed reply");
    }
    static void Sessions()
    {
        var sink=new Observer();
        var s=new GomokuSession(false,GomokuLevel.Hard,sink,42);
        Check(!s.Play(-1)&&!s.Play(225)&&!s.Board.Place(0,1),"bounds and actor");
        Check(s.Play(112)&&!s.Play(113),"double click");
        s.Tick(.1f);
        Check(s.Current.seconds>0&&s.Latest.data.seconds==0,"live clock vs event snapshot");
        s.Pause(true);
        s.Tick(99);
        Check(s.Board.Count==1&&!s.Undo()&&!s.Play(5),"pause");
        s.Pause(false);
        Check(s.Undo()&&s.Board.Count==0,"cancel search");
        s.Tick(99);
        Check(s.Board.Count==0&&s.Play(2),"no stale reply");
        Reply(s);
        Check(!s.Play(2)&&s.Undo()&&s.Board.Count==0,"pair undo");
        s.Abort();
        int last=s.Version;
        s.Abort();
        Check(s.Outcome==GameOutcome.Aborted&&last==s.Version&&!s.Play(0),"abort once");
        var pet=new GomokuSession(true,GomokuLevel.Normal,sink,1);
        Reply(pet);
        Check(!pet.Undo()&&pet.Board[112]==1,"keep first move");
        Check(pet.Latest.sessionId!=s.Latest.sessionId,"unique sessions");
        while(pet.Active){
            int i=0;
            while(pet.Board[i]!=0)i++;
            Check(pet.Play(i),"visitor turn");
            Reply(pet);
        }
        var end=pet.Latest;
        Check(end.data.action==GomokuAction.End&&end.data.moves==pet.Board.Count,"summary");
        pet.Abort();pet.Tick(3);
        Check(!pet.Play(2)&&!pet.Undo()&&pet.Version==end.sequence,"single terminal event");
        int seq=0,ends=0;
        foreach(var e in sink.events)if(e.sessionId==end.sessionId){
            Check(e.sequence==++seq,"sequence");
            if(e.data.outcome!=GameOutcome.None){
                Check(e.data.action==GomokuAction.End&&e.data.cell==pet.Board.Last,"result includes last move");
                ends++;
            }
        }
        Check(ends==1,"one end");
        var life=new PetLife{clock=PetLife.Now,streak=-2};
        life.FinishGomoku(s.Latest.data);
        Check(life.games==0,"aborted stats");
        life.FinishGomoku(end.data);
        Check(life.games==1&&life.streak==-2&&life.history[0].Contains("五子棋"),"separate history");
        sink.fail=true;
        var isolated=new GomokuSession(false,GomokuLevel.Easy,sink);
        Check(isolated.ReportError!=null&&isolated.Play(12),"observer failure");
        Reply(isolated);
    }
    public static void Run()
    {
        try{
            Lines();Strategy();Sessions();
            Debug.Log("Gomoku checks failed: 0");
        }catch(Exception error){
            Debug.LogError("Gomoku checks failed: 1");
            Debug.LogException(error);
            UnityEditor.EditorApplication.Exit(1);
        }
    }
}
