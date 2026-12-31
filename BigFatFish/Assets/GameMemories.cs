using System;

// Zero is the only game written by the original v2 store. Keep numeric values stable.
public enum PlayKind { Gomoku, Noughts, Stars, Piano, Sketch, Tower }

public sealed partial class ChatMemory
{
    public sealed partial class MatchRecord
    {
        public PlayKind kind;
        public int stars,score,combo,bpm,difficulty,layers,goal,perfect;
        public bool practice,fishDrew,joined;
        public string title;
        public string Name=>GameName(kind);
        public string Result=>outcome==GameOutcome.Win?"我赢啦":outcome==GameOutcome.Loss?"你赢啦":"打平了";
        public string Difficulty=>level==GomokuLevel.Easy?"简单":level==GomokuLevel.Hard?"困难":"普通";
        public string PianoLevel=>difficulty==0?"简单":difficulty==2?"困难":"普通";
        public string Summary=>$"{day} · {Name}\n{Brief}";
        public string Brief{
            get{
                switch(kind){
                    case PlayKind.Gomoku:return $"{Difficulty} · {moves} 手 · {Result}";
                    case PlayKind.Noughts:return $"{moves} 手 · {Result}";
                    case PlayKind.Stars:return $"接住 {stars} / 3 颗星星";
                    case PlayKind.Piano:return $"{title} · {score} 分";
                    case PlayKind.Sketch:return $"{(fishDrew?"我画你猜":"你画我猜")} · {title}";
                    default:return $"{layers} / {goal} 层 · 正中 {perfect} 次";
                }
            }
        }
        public string Story{
            get{
                switch(kind){
                    case PlayKind.Gomoku:return $"五子棋下了 {moves} 手，{Result}！"+(blocks>0?$"我挡住了 {blocks} 次。":"");
                    case PlayKind.Noughts:return $"井字棋走了 {moves} 步，{Result}！";
                    case PlayKind.Stars:return stars==3?"捉星星时三颗全接住啦！":$"那局捉星星，接住了 {stars} 颗。";
                    case PlayKind.Piano:return $"我们合奏了《{title}》{(practice?"练习段":"")}，你拿到 {score} 分，最高 {combo} 连击。";
                    case PlayKind.Sketch:return $"{(fishDrew?"我":"你")}画了「{title}」，{(fishDrew?"你":"我")}{(outcome==GameOutcome.Win?"猜对啦！":"没猜出来。")}";
                    default:return $"我们把布丁叠到了 {layers} 层，正中 {perfect} 次。"+(layers==goal?"顶上的樱桃都没掉！":"");
                }
            }
        }
        public string Detail{
            get{
                string info="";
                if(kind==PlayKind.Gomoku)info=$"{Difficulty}，{(petFirst?"我":"你")}先下。"+(blocks==0?"我没有成功防守。":"");
                if(kind==PlayKind.Piano)info=$"{PianoLevel}难度，{bpm} BPM。";
                if(kind==PlayKind.Stars&&joined)info="这局是中途加入的。";
                if(kind==PlayKind.Tower)info=$"目标是 {goal} 层。";
                return Story+info;
            }
        }
        bool ResultValid=>outcome==GameOutcome.Win||outcome==GameOutcome.Loss||outcome==GameOutcome.Draw;
        internal bool Valid()
        {
            if(!Guid.TryParseExact(id,"N",out var key)||key==Guid.Empty||sequence<1||utc<1||utc>253402300799L||
                !DateTime.TryParseExact(day,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _))return false;
            switch(kind){
                case PlayKind.Gomoku:return ResultValid&&moves>=9&&moves<=Gomoku.Capacity&&blocks>=0&&blocks<=moves/2&&Enum.IsDefined(typeof(GomokuLevel),level);
                case PlayKind.Noughts:return ResultValid&&moves>=5&&moves<=9&&(outcome!=GameOutcome.Draw||moves==9);
                case PlayKind.Stars:return stars>=0&&stars<=3&&outcome==(stars==3?GameOutcome.Win:GameOutcome.Loss);
                case PlayKind.Piano:return outcome==GameOutcome.None&&score>=0&&score<=1000000&&combo>=0&&combo<=100000&&bpm>=60&&bpm<=144&&difficulty>=0&&difficulty<=2&&ChatMemory.Valid(title,32);
                case PlayKind.Sketch:return (outcome==GameOutcome.Loss||outcome==GameOutcome.Win)&&ChatMemory.Valid(title,32);
                case PlayKind.Tower:return (goal==12||goal==18)&&layers>=0&&layers<=goal&&perfect>=0&&perfect<=layers&&outcome==(layers==goal?GameOutcome.Win:GameOutcome.Loss);
                default:return false;
            }
        }
        static MatchRecord New(PlayKind kind,string id)
        {
            long now=PetLife.Now;
            return new MatchRecord{kind=kind,id=id,utc=now,day=PetLife.DateKey(now),sequence=1};
        }
        public static MatchRecord Tower(PuddingStack g)
        {
            if(g.State!=PuddingStack.Phase.Result)return null;
            var m=New(PlayKind.Tower,g.Id);
            m.layers=g.Height;m.goal=g.Goal;m.perfect=g.Perfect;
            m.outcome=g.Complete?GameOutcome.Win:GameOutcome.Loss;
            return m;
        }
        internal static MatchRecord Three(Noughts board)
        {
            if(!board.Done)return null;
            var m=New(PlayKind.Noughts,board.Id);
            foreach(int cell in board.cells)if(cell!=0)m.moves++;
            m.outcome=board.Result==0?GameOutcome.Draw:board.Result>0?GameOutcome.Win:GameOutcome.Loss;
            return m;
        }
        internal static MatchRecord Catch(string session,int caught,bool joined)
        {
            var m=New(PlayKind.Stars,session);m.stars=caught;m.joined=joined;
            m.outcome=caught==3?GameOutcome.Win:GameOutcome.Loss;
            return m;
        }
        internal static MatchRecord Music(RagStage stage)
        {
            if(stage.AutoPlay||stage.State!=RagStage.Mode.Result)return null;
            var m=New(PlayKind.Piano,stage.PlayId);
            m.title=stage.Track.Title;m.practice=stage.Excerpt;m.bpm=stage.Bpm;m.difficulty=stage.Level;
            m.score=stage.Round.Score;m.combo=stage.Round.Best;
            return m;
        }
        internal static MatchRecord Drawing(SketchMatch g)
        {
            if(!g.Done||g.Failed)return null;
            var m=New(PlayKind.Sketch,g.PlayId);
            m.fishDrew=!g.PlayerDraws;m.title=g.Word.Name;
            m.outcome=g.Won?GameOutcome.Win:GameOutcome.Loss;
            return m;
        }
    }
    static readonly string[] GameNames={"五子棋","井字棋","捉星星","节奏钢琴","你画鱼猜","布丁叠叠乐"};
    public static string GameName(PlayKind kind)=>GameNames[(int)kind];
    internal bool RecordPlay(MatchRecord item)
    {
        if(!Recording||item==null||!item.Valid()||data.matches.Exists(x=>x.id==item.id))return false;
        var next=Copy();
        next.matches.Insert(0,item);
        if(next.matches.Count>MatchLimit)next.matches.RemoveAt(MatchLimit);
        return Save(next);
    }
    internal bool NewMusicBest(MatchRecord play)
    {
        if(!Recording||play==null||play.kind!=PlayKind.Piano)return false;
        int best=-1;
        foreach(var old in Matches)
            if(old.kind==play.kind&&old.title==play.title&&old.difficulty==play.difficulty&&old.bpm==play.bpm&&
                old.practice==play.practice&&old.id!=play.id)best=Math.Max(best,old.score);
        return best>=0&&play.score>best;
    }
    static string SongIn(string s)
    {
        foreach(var track in RagTrack.All){
            if(s.Contains(track.Title)||
                track.Id=="CanCan"&&(s.Contains("康康舞曲")||s.Contains("加洛普舞曲"))||
                track.Id=="Hungarian"&&s.Contains("匈牙利舞曲"))return track.Title;
        }
        return null;
    }
    static PlayKind? AskedKind(string s)
    {
        for(int i=0;i<GameNames.Length;i++)if(s.Contains(GameNames[i]))return (PlayKind)i;
        if(s.Contains("叠叠乐")||s.Contains("叠布丁")||s.Contains("布丁塔")||s.Contains("叠了几层")||s.Contains("叠到几层")||s.Contains("布丁")&&s.Contains("层"))return PlayKind.Tower;
        if(s.Contains("音游")||s.Contains("钢琴")||s.Contains("连击")||s.Contains("合奏")||s.Contains("弹了哪首")||s.Contains("弹了什么")||SongIn(s)!=null)return PlayKind.Piano;
        if(s.Contains("画鱼猜")||s.Contains("画我猜")||s.Contains("画了什么")||s.Contains("猜画")||s.Contains("猜对几"))return PlayKind.Sketch;
        if(s.Contains("接星星")||s.Contains("几颗星"))return PlayKind.Stars;
        return null;
    }
    static bool AskingWho(string s)=>s.Contains("谁赢")||s.Contains("谁输")||s.Contains("赢了")||s.Contains("输了");
    static bool AskingGames(string s)=>s.Contains("玩了什么")||s.Contains("玩了啥")||s.Contains("玩了哪")||s.Contains("玩过什么")||s.Contains("玩过哪");
    internal static bool IsGameQuery(string text)
    {
        if(text.StartsWith("记住")||text.StartsWith("请记住")||text.Contains("象棋")||text.Contains("围棋"))return false;
        bool previous=text.Contains("上次")||text.Contains("上局")||text.Contains("上一局")||text.Contains("上回")||text.Contains("最近")||text.Contains("刚才");
        bool day=text.Contains("昨天")||text.Contains("今天")||text.Contains("前天");
        bool result=AskingWho(text)||text.Contains("几手")||text.Contains("战绩")||text.Contains("结果");
        if(AskedKind(text)!=null){
            if(text.StartsWith("查记忆")||text.Contains("战绩")||text.Contains("纪录")||text.Contains("最高分")||
               text.Contains("最高连击")||text.Contains("几层")||text.Contains("多少分")||text.Contains("几局")||
               text.Contains("玩了几")||text.Contains("猜对几")||text.Contains("谁赢")||text.Contains("谁输"))return true;
            return (previous||day)&&(result||text.Contains("多少")||text.Contains("什么")||text.Contains("哪首")||
                text.Contains("几颗")||text.Contains("几分")||text.Contains("先手")||text.Contains("先下")||
                text.Contains("记得")||text.Contains("怎么样")||text.Contains("连击")||text.Contains("最高"));
        }
        return (previous||day)&&(AskingWho(text)||AskingGames(text)||text.Contains("几手"))||
               text.Contains("游戏战绩")||text.Contains("游戏")&&(AskingGames(text)||text.Contains("玩了几局"));
    }
    internal string GameAnswer(string text,DateTime today)
    {
        var kind=AskedKind(text);
        string day=null;
        if(text.Contains("昨天")||text.Contains("今天")||text.Contains("前天"))
            day=today.AddDays(text.Contains("前天")?-2:text.Contains("昨天")?-1:0).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        string song=kind==PlayKind.Piano?SongIn(text):null;
        string level=text.Contains("困难")?"困难":text.Contains("普通")?"普通":text.Contains("简单")?"简单":null;
        bool versus=!kind.HasValue&&(AskingWho(text)||text.Contains("几手"));
        bool Filter(MatchRecord m){
            if(kind.HasValue&&m.kind!=kind||day!=null&&m.day!=day)return false;
            if(versus&&m.kind!=PlayKind.Gomoku&&m.kind!=PlayKind.Noughts)return false;
            if(kind==PlayKind.Gomoku&&level!=null&&level!=m.Difficulty)return false;
            if(kind==PlayKind.Piano){
                if(song!=null&&song!=m.title||level!=null&&level!=m.PianoLevel)return false;
                if(text.Contains("练习段")&&!m.practice||text.Contains("全曲")&&m.practice)return false;
            }
            if(kind==PlayKind.Tower&&(text.Contains("挑战")&&m.goal!=18||text.Contains("轻松")&&m.goal!=12))return false;
            return true;
        }
        var found=data.matches.FindAll(Filter);
        if(found.Count==0)return "小本本里还没有这段"+(song!=null?"《"+song+"》":kind.HasValue?GameName(kind.Value):versus?"对弈":"游戏")+"记录。";
        bool stats=text.Contains("战绩")||text.Contains("几局")||text.Contains("几次")||text.Contains("几回")||AskingGames(text);
        if(!kind.HasValue&&stats){
            var names=new System.Collections.Generic.List<string>();
            foreach(var game in found)if(!names.Contains(game.Name))names.Add(game.Name);
            return $"小本本记着 {found.Count} 局，玩过"+string.Join("、",names)+"。";
        }
        if(kind==PlayKind.Sketch&&(stats||text.Contains("猜对几"))){
            int correct=found.FindAll(m=>m.outcome==GameOutcome.Win).Count;
            return $"你画鱼猜一共记下 {found.Count} 轮，猜对了 {correct} 轮。最近那轮，"+found[0].Story;
        }
        if(kind==PlayKind.Gomoku||kind==PlayKind.Noughts){
            if(stats){
                int won=found.FindAll(m=>m.outcome==GameOutcome.Win).Count;
                int lost=found.FindAll(m=>m.outcome==GameOutcome.Loss).Count;
                return $"{found[0].Name}记下了 {found.Count} 局，我赢 {won} 局，你赢 {lost} 局，打平 {found.Count-won-lost} 局。";
            }
        }
        var chosen=found[0];
        bool record=text.Contains("最高")||text.Contains("纪录");
        if(record||stats){
            int Metric(MatchRecord m)=>m.kind==PlayKind.Piano?(text.Contains("连击")?m.combo:m.score):m.kind==PlayKind.Stars?m.stars:m.layers;
            foreach(var other in found)if(Metric(other)>Metric(chosen))chosen=other;
        }
        string head=stats?$"一共记下 {found.Count} 局。":"";
        if(kind==PlayKind.Tower&&stats)head+=$"一起封顶了 {found.FindAll(m=>m.layers==m.goal).Count} 次。";
        if((record||stats)&&(kind==PlayKind.Piano||kind==PlayKind.Tower))head+="最好的一次是 ";
        return head+chosen.day+" · "+chosen.Name+"。"+chosen.Detail;
    }
}

public partial class FishRoom
{
    string starId;
    bool joinedStars;
    internal void RecordPlay(ChatMemory.MatchRecord item)
    {
        if(item==null)return;
        Life.earned|=1<<(int)item.kind;
        if(item.kind==PlayKind.Tower||item.kind==PlayKind.Piano||item.kind==PlayKind.Sketch)Life.games++;
        if(!Save()||!Memory.Recording)return;
        Memory.RecordPlay(item);
    }
}
