#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Match=ChatMemory.MatchRecord;

// Run inside the player assembly to exercise the same internal adapters as a real session.
public static class KeepsakeChecks
{
    static void Check(bool value,string label)
    {
        if(!value)throw new InvalidOperationException("Keepsake: "+label);
    }
    static Match Finish(bool hard,int seed,int rate)
    {
        var game=new PuddingStack(seed);
        game.Start(hard);
        Check(Match.Tower(game)==null,"no aborted round");
        int pet=0;
        for(int i=0;i<rate*90&&game.Running;i++){
            if(game.State==PuddingStack.Phase.Aiming){
                if(game.PetTurn)Check(!game.Drop(),"pet owns its turn");
                else if(Math.Abs(game.X)<=5)Check(game.Drop()&&!game.Drop(),"one drop per turn");
            }
            int h=game.Height;
            bool fish=game.PetTurn;
            game.Tick(1f/rate);
            if(fish&&game.Height>h)pet++;
        }
        var result=Match.Tower(game);
        Check(game.Complete&&pet==game.Goal/2&&result!=null&&result.Valid(),"stable placement and fish AI");
        return result;
    }
    public static void Run()
    {
        var game=new PuddingStack(1);
        game.Start(false);
        game.Pause(true);game.Tick(50);
        Check(!game.Drop()&&game.TimeInPhase==0,"pause");
        game.Pause(false);game.Drop();game.Tick(1);
        Check(game.State==PuddingStack.Phase.Toppling&&game.BreakAt==0,"unstable plate");
        game.Tick(1);
        Check(Match.Tower(game).outcome==GameOutcome.Loss,"failed tower");
        foreach(int rate in new[]{30,60,120})
            for(int i=0;i<24;i++)Finish(i%2==0,i,rate);
        var tower=Finish(true,1,60);
        var board=new Noughts();
        foreach(int cell in new[]{0,3,1,4,2})board.Place(cell);
        Check(Match.Three(board).outcome==GameOutcome.Loss,"visitor is not the pet");
        string path=Path.Combine(Application.temporaryCachePath,"fish-"+Guid.NewGuid().ToString("N"));
        long now=PetLife.Now;
        try{
            File.WriteAllText(path,"{\"version\":1,\"history\":[],\"clock\":"+now+",\"games\":46,\"energy\":80,\"fullness\":67}");
            var life=PetLife.Load(path,now);
            Check(life.games==46&&!life.inviteGames&&!life.Owned(6),"pet v1 defaults");
            life.earned=32;life.souvenir=6;life.wallpaper=1;
            var pixels=new byte[SketchPad.W*SketchPad.H];
            pixels[SketchPad.W+1]=1;
            life.wallArt=PetLife.PackArt(pixels);
            Check(life.Save(path),"save with art");
            life=PetLife.Load(path,now);
            var art=PetLife.UnpackArt(life.wallArt);
            Check(art!=null&&!art[0].Equals(art[1])&&life.Owned(6)&&!life.Owned(1)&&life.wallpaper==1,"decor and fine stroke");
            Check(PetLife.UnpackArt("bad")==null,"ignore malformed image");
            Check(life.Routine()!=null&&life.Routine()==null&&life.Save(path)&&PetLife.Load(path,now).Routine()==null,"routine survives restart");
            life.clock-=86400;
            Check(life.Routine()==null,"clock rollback");
            life.clock=now;
            string old="{\"version\":2,\"entries\":[],\"persona\":\"大肥鱼\",\"matches\":[{\"id\":\""+Guid.NewGuid().ToString("N")+"\",\"sequence\":9,\"utc\":"+now+",\"day\":\""+PetLife.DateKey(now)+"\",\"moves\":9,\"outcome\":"+(int)GameOutcome.Win+"}]}";
            File.WriteAllText(path,old);
            var memory=ChatMemory.Load(path);
            Check(memory.Matches.Count==1&&memory.Matches[0].kind==PlayKind.Gomoku,"old v2");
            Check(memory.RecordPlay(tower)&&!memory.RecordPlay(tower)&&memory.RecordPlay(Match.Three(board)),"dedup");
            Check(memory.RecordPlay(Match.Catch(Guid.NewGuid().ToString("N"),3,true)),"joined stars");
            Check(!memory.RecordPlay(Match.Catch(Guid.NewGuid().ToString("N"),4,true)),"reject invalid payload");
            memory=ChatMemory.Load(path);
            Check(memory.Matches.Count==4&&memory.Matches[0].joined,"round trip");
            Check(memory.GameAnswer("上次布丁叠了几层",DateTime.Today).Contains("18 层"),"specific game");
            Check(memory.GameAnswer("今天玩了什么",DateTime.Today).Contains("4 局"),"day filter");
            var page=memory.Pages(life)[0];
            Check(page.plays==4&&page.games.Contains("井字棋")&&!page.Material(true).Contains("井字棋"),"local diary");
            Check(memory.TakeOpening(now+1,null)?.kind==PlayKind.Stars&&memory.TakeOpening(now+2,null)==null,"invitation cooldown");
            Check(memory.GameOptions(false,false)&&!memory.RecordPlay(Match.Tower(game)),"recording off");
            memory.Add("我喜欢茶冻","记住啦");
            var conversation=memory.recent[0];
            int rev=memory.Revision;
            Check(memory.Eligible(conversation),"eligible before deletion");
            Check(memory.ForgetGame(2)&&!memory.Pages(life)[0].games.Contains("布丁")&&memory.Matches.Count==3,"delete one");
            Check(memory.Revision==rev&&memory.Eligible(conversation),"game deletion retains dialogue");
            Check(memory.ForgetGame()&&ChatMemory.Load(path).Matches.Count==0,"delete all");
        }finally{
            foreach(string suffix in new[]{"",".bak",".tmp",".chat.jsonl"})File.Delete(path+suffix);
        }
        var fresh=new SketchPad();
        fresh.Advance(SketchWord.All[0],10000);
        Check(fresh.HasMarks,"fresh sketch adapter");
        var songs=ChatMemory.Load(null);
        Match Song(int track,int level,int score,bool practice=false)=>new Match{
            id=Guid.NewGuid().ToString("N"),day=PetLife.DateKey(now),sequence=1,utc=now,
            kind=PlayKind.Piano,bpm=108,difficulty=level,title=RagTrack.All[track].Title,score=score,practice=practice};
        Check(songs.RecordPlay(Song(0,1,760000))&&songs.RecordPlay(Song(0,2,680000))&&
            songs.RecordPlay(Song(0,1,980000,true))&&songs.RecordPlay(Song(4,1,995000)),"piano payloads");
        Check(songs.NewMusicBest(Song(0,1,770000))&&!songs.NewMusicBest(Song(0,2,680000))&&
            !songs.NewMusicBest(Song(0,1,770000,true)),"same song, difficulty, speed and length only");
        string query="演艺人普通全曲最高分";
        Check(ChatMemory.IsGameQuery(query)&&songs.GameAnswer(query,DateTime.Today).Contains("760000")&&
            songs.GameAnswer("上次谁赢了",DateTime.Today).Contains("还没有"),"song and versus filters");
        Check(!ChatMemory.IsGameQuery("最近钢琴好贵")&&!ChatMemory.IsGameQuery("今天吃布丁了吗"),"ignore unrelated chat");
        var ring=ChatMemory.Load(null);
        for(int i=0;i<160;i++)Check(ring.RecordPlay(Match.Catch(Guid.NewGuid().ToString("N"),i%4,false)),"bounded store");
        Check(ring.Matches.Count==128,"bounded memory");
        Check(MemoryChecks.Run()==0,"existing memory suite");
        Debug.Log("Keepsake checks passed");
    }
}
#endif
