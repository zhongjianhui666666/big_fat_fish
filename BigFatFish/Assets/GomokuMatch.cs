using System;

// Room adapter. The rules own the result, only this adapter settles a completed round.
public sealed class GomokuMatch
{
    readonly FishRoom room;
    readonly Func<bool> save;
    int seen;
    public GomokuSession Session {get;private set;}
    public GomokuLevel Level {get;set;}=GomokuLevel.Normal;
    public bool PetFirst {get;set;}
    public IPetEventSink<GomokuSnapshot> Observer {get;set;}

    internal GomokuMatch(FishRoom room,Func<bool> save)
    {
        this.room=room;
        this.save=save;
    }
    internal void Start()
    {
        Close();
        Session=new GomokuSession(PetFirst,Level,Observer);
        seen=Session.Version;
        var last=room.Memory.TakeOpening(PetLife.Now);
        if(last==null)React(Show.Hello,PetFirst?"我先占个好位置！":"你先下，我可不会放水哦。");
        else if(last.outcome==GameOutcome.Loss)
            React(Show.Huffy,last.blocks>0?$"我挡了{last.blocks}次还输啦！这次看我的。":"上回你赢啦，这回我要扳回来！");
        else if(last.outcome==GameOutcome.Win)
            React(Show.Proud,last.moves<=20?"上回我赢得可快了。接招！":"上回我赢啦，今天也不放水！");
        else React(Show.Think,"上回打平了，这回能分出胜负吗？");
    }
    internal void Close()
    {
        if(Session!=null&&Session.Board.Done)Tick(0);
        Session?.Abort();
        Session=null;
        room.EndGameLine();
    }
    void React(Show show,string line)
    {
        if(line==null&&Session.Board.Done)room.EndGameLine();
        room.Perform(show);
        if(line!=null)room.Say(line,1.7f);
    }
    internal void Tick(float dt)
    {
        if(Session==null||Session.Paused)return;
        Session.Tick(dt);
        if(seen==Session.Version)return;
        seen=Session.Version;
        var e=Session.Latest;
        var state=e.data;
        if(state.action==GomokuAction.End){
            if(state.outcome==GameOutcome.Aborted)return;
            room.Life.FinishGomoku(state);
            room.Life.earned|=1<<(int)PlayKind.Gomoku;
            if(save())room.Memory.Record(e);
            React(state.outcome==GameOutcome.Win?Show.Proud:state.outcome==GameOutcome.Loss?Show.Shock:Show.Even,null);
        }else if(state.action==GomokuAction.Undo)React(Show.Think,"好啦，再想一次。");
        else if(state.action==GomokuAction.Place||state.action==GomokuAction.Threat||state.action==GomokuAction.Block){
            if(e.actor==GameActor.Visitor){
                if(state.immediateThreat)React(Show.Gasp,"等等，你快连成五颗了！");
                else React(Show.Think,state.action==GomokuAction.Block?"你看穿我的计划啦？":null);
            }else if(state.immediateThreat)React(Show.Cheers,"嘿嘿，看看这条线！");
            else if(state.action==GomokuAction.Block)React(Show.Cheers,"呼，赶上了！");
        }
    }
}
