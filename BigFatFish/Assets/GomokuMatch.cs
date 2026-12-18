using System;

// Room adapter. The rules own the result, only this adapter settles a completed round.
public sealed class GomokuMatch
{
    readonly FishRoom room;
    readonly Action save;
    int seen;
    float commentTime;
    public string Comment {get;private set;}
    public GomokuSession Session {get;private set;}
    public GomokuLevel Level {get;set;}=GomokuLevel.Normal;
    public bool PetFirst {get;set;}
    public IPetEventSink<GomokuSnapshot> Observer {get;set;}

    internal GomokuMatch(FishRoom room,Action save)
    {
        this.room=room;
        this.save=save;
    }
    internal void Start()
    {
        Close();
        Session=new GomokuSession(PetFirst,Level,Observer);
        seen=Session.Version;
        React(Show.Hello,PetFirst?"我先占个好位置！":"你先下，我可不会放水哦。");
    }
    internal void Close()
    {
        if(Session!=null&&Session.Board.Done)Tick(0);
        Session?.Abort();
        Session=null;
        Comment=null;
    }
    void React(Show show,string line)
    {
        Comment=line;
        commentTime=1.7f;
        room.Perform(show);
    }
    internal void Tick(float dt)
    {
        if(Session==null||Session.Paused)return;
        if((commentTime-=dt)<=0)Comment=null;
        Session.Tick(dt);
        if(seen==Session.Version)return;
        seen=Session.Version;
        var e=Session.Latest;
        var state=e.data;
        if(state.action==GomokuAction.End){
            if(state.outcome==GameOutcome.Aborted)return;
            room.Life.FinishGomoku(state);
            save();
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
