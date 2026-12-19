using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ChatMemory
{
    public const string DefaultPersona="你是Q版虚拟宠物大肥鱼，蓝发鲸鱼娘，贪吃、傲娇、爱吐槽，善良体贴。";
    public const int Capacity=128;
    [Serializable] public sealed class Note
    {
        public string id,text,source;
        public long modified;
        public bool local,pinned;
    }
    [Serializable] sealed class Legacy { public List<string> notes; }
    [Serializable] public sealed class Topic
    {
        public string id,title,summary,through;
        public long updated;
        internal Topic Copy()=>(Topic)MemberwiseClone();
    }
    [Serializable] sealed class Store
    {
        public int version;
        public string persona;
        public bool share,noHistory,noActivity;
        public List<Note> entries;
        public List<MatchRecord> matches;
        public bool stopRecording,muteRematch;
        public long lastRematch;
        public string epoch,active,profile;
        public bool noAI;
        public List<Fact> facts=new List<Fact>();
        public List<string> withheld=new List<string>();
        public List<Topic> topics;
        public List<DiaryEntry> diary;
    }
    [Serializable] public sealed class Turn
    {
        public string question,answer;
        public string id,epoch;
        public long utc;
        [NonSerialized] public Texture2D photo;
        public bool local;
    }
    public readonly List<Turn> recent=new List<Turn>();
    Store data=new Store{version=2,active="main",topics=new List<Topic>{new Topic{id="main",title="新对话"}},matches=new List<MatchRecord>(),entries=new List<Note>(),persona=DefaultPersona};
    public IReadOnlyList<Note> notes=>data.entries;
    public IReadOnlyList<Topic> Topics=>data.topics;
    public Topic Current=>data.topics.Find(t=>t.id==data.active);
    public string Profile=>string.Join("；",data.facts.ConvertAll(x=>x.key+"："+x.value));
    readonly HashSet<string> withheld=new HashSet<string>();
    public bool AutoAI=>!data.noAI;
    public bool CanSummarize=>AutoAI&&History&&path!=""&&!archiveBlocked;
    public int Revision {get;private set;}
    public string Persona=>data.persona;
    public bool Share=>data.share;
    public bool History=>!data.noHistory;
    public bool Activity=>!data.noActivity;
    string path;
    public string Warning {get;private set;}
    public static bool Secret(string s)=>s.IndexOf("sk-",StringComparison.OrdinalIgnoreCase)>=0||
        s.IndexOf("Bearer ",StringComparison.OrdinalIgnoreCase)>=0||s.Contains("密码是")||s.Contains("验证码是");
    static bool Valid(string s,int max)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=max&&!Secret(s);
    static Note Create(string text,string source)=>new Note{id=Guid.NewGuid().ToString("N"),text=text,source=source,
        modified=source=="旧版笔记"?0:DateTimeOffset.UtcNow.ToUnixTimeSeconds()};
    public static ChatMemory Load(string file)
    {
        var m=new ChatMemory{path=file};
        m.LoadStore(file);
        m.ReadArchive();
        m.NameTopic();
        return m;
    }
    void LoadStore(string file)
    {
        var m=this;
        if(file==null)return;
        try{
            if(File.Exists(file+".tmp"))File.Delete(file+".tmp");
            if(!File.Exists(file))return;
            if(new FileInfo(file).Length>1048576)throw new InvalidDataException();
            string json=File.ReadAllText(file);
            if(!json.Contains("\"version\"")){
                var old=JsonUtility.FromJson<Legacy>(json);
                if(old?.notes==null||old.notes.Count>32)throw new InvalidDataException();
                foreach(var text in old.notes){
                    if(!Valid(text,96))throw new InvalidDataException();
                    m.data.entries.Add(Create(text,"旧版笔记"));
                }
                // Replace in place so a later deletion cannot reveal a second legacy copy.
                if(!m.Save(m.data))throw new IOException();
            }else{
                var d=JsonUtility.FromJson<Store>(json);
                if(d==null||d.version!=2||!Valid(d.persona,320)||d.entries==null||d.entries.Count>Capacity)
                    throw new InvalidDataException();
                var ids=new HashSet<string>();
                foreach(var n in d.entries)
                    if(n==null||!Guid.TryParseExact(n.id,"N",out _)||!ids.Add(n.id)||!Valid(n.text,96)||
                       !Valid(n.source,16)||n.modified<0||n.modified>253402300799L)throw new InvalidDataException();
                if(d.matches==null)d.matches=new List<MatchRecord>(); // early v2
                if(d.matches.Count>MatchLimit)throw new InvalidDataException();
                foreach(var game in d.matches)
                    if(game==null||!game.Valid()||!ids.Add(game.id))throw new InvalidDataException();
                if(d.topics==null||d.topics.Count==0){d.topics=m.data.topics;d.active="main";}
                var keys=new HashSet<string>();
                foreach(var t in d.topics){
                    if(t==null||t.id!="main"&&!Guid.TryParseExact(t.id,"N",out _)||!keys.Add(t.id)||
                       !Valid(t.title,48)||(t.summary??"").Length>1000)throw new InvalidDataException();
                }
                if(!keys.Contains(d.active)||(d.profile??"").Length>1200)throw new InvalidDataException();
                d.facts??=new List<Fact>();
                d.withheld??=new List<string>();
                var labels=new HashSet<string>();
                foreach(var x in d.facts)
                    if(x==null||!keys.Contains(x.topic)||!Guid.TryParseExact(x.turn,"N",out _)||
                       !Valid(x.key,24)||!labels.Add(x.key)||!Valid(x.value,96)||!Valid(x.quote,240)||!x.quote.Contains(x.value))
                        throw new InvalidDataException();
                foreach(var id in d.withheld)if(!Guid.TryParseExact(id,"N",out _))throw new InvalidDataException();
                withheld.UnionWith(d.withheld);
                m.data=d;
            }
        }catch(Exception){m.data.entries.Clear();m.Warning="记忆文件异常，已保留原件并停写";m.path="";}
        return;
    }
    bool Save(Store next)
    {
        if(path==""){Warning="文件异常，暂时无法保存";return false;}
        if(next.epoch!=data.epoch)ResetAI(next);
        try{
            if(path!=null){
                string json=JsonUtility.ToJson(next);
                if(System.Text.Encoding.UTF8.GetByteCount(json)>1048576){Warning="记忆空间不足";return false;}
                File.WriteAllText(path+".tmp",json);
                if(File.ReadAllText(path+".tmp")!=json)throw new IOException();
                if(File.Exists(path))File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
            }
            if(next.epoch!=data.epoch)Revision++;
            withheld.Clear();withheld.UnionWith(next.withheld);
            data=next;Warning=null;return true;
        }catch(Exception){
            try{File.Delete(path+".tmp");}catch(IOException){}catch(UnauthorizedAccessException){}
            Warning="写入失败，尚未保存";return false;
        }
    }
    Store Copy()=>new Store{version=2,persona=Persona,share=Share,noHistory=!History,noActivity=!Activity,entries=new List<Note>(notes),
        facts=new List<Fact>(data.facts),withheld=new List<string>(data.withheld),
        diary=data.diary==null?new List<DiaryEntry>():new List<DiaryEntry>(data.diary),active=data.active,profile=data.profile,noAI=data.noAI,topics=data.topics.ConvertAll(t=>t.Copy()),
        epoch=data.epoch,matches=new List<MatchRecord>(data.matches),stopRecording=data.stopRecording,muteRematch=data.muteRematch,lastRematch=data.lastRematch};
    public bool Configure(string persona,bool share,bool history,bool activity)
    {
        if(!Valid(persona,320)){Warning="人设不能为空或包含凭据";return false;}
        var next=Copy();
        Revision++;
        if(history!=History||activity!=Activity)next.diary.Clear();
        next.persona=persona.Trim();next.share=share;next.noHistory=!history;next.noActivity=!activity;
        return Save(next);
    }
    // Results come only from settled games. They never enter the editable profile.
    public const int MatchLimit=128;
    [Serializable] public sealed class MatchRecord
    {
        public string id,day;
        public long utc;
        public int sequence,moves,blocks;
        public bool petFirst;
        public GomokuLevel level;
        public GameOutcome outcome;
        public string Result=>outcome==GameOutcome.Win?"我赢啦":outcome==GameOutcome.Loss?"你赢啦":"打平了";
        public string Difficulty=>level==GomokuLevel.Easy?"简单":level==GomokuLevel.Hard?"困难":"普通";
        public string Summary=>$"{day} · {Difficulty} · {Result}\n{moves} 手 · {(petFirst?"我":"你")}先下 · 我防守 {blocks} 次";
        internal bool Valid()=>Guid.TryParseExact(id,"N",out _)&&sequence>0&&utc>0&&utc<=253402300799L&&
            DateTime.TryParseExact(day,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _)&&
            moves>=9&&moves<=Gomoku.Capacity&&blocks>=0&&blocks<=moves/2&&
            Enum.IsDefined(typeof(GomokuLevel),level)&&(outcome==GameOutcome.Win||outcome==GameOutcome.Loss||outcome==GameOutcome.Draw);
    }
    public IReadOnlyList<MatchRecord> Matches=>data.matches;
    public bool Recording=>!data.stopRecording;
    public bool Rematch=>!data.muteRematch;
    public bool GameOptions(bool record,bool recall)
    {
        var next=Copy();next.stopRecording=!record;next.muteRematch=!recall;
        return Save(next);
    }
    internal bool Record(in PetEvent<GomokuSnapshot> e)
    {
        var g=e.data;
        if(!Recording||g.action!=GomokuAction.End||e.sessionId==Guid.Empty||e.utcSeconds<=0||e.utcSeconds>253402300799L)return false;
        string id=e.sessionId.ToString("N");
        if(data.matches.Exists(x=>x.id==id))return false;
        var item=new MatchRecord{id=id,sequence=e.sequence,utc=e.utcSeconds,
            day=DateTimeOffset.FromUnixTimeSeconds(e.utcSeconds).ToLocalTime().ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),
            moves=g.moves,blocks=g.petBlocks,level=g.level,outcome=g.outcome,petFirst=g.petFirst};
        if(!item.Valid())return false;
        var next=Copy();
        next.matches.Insert(0,item);
        if(next.matches.Count>MatchLimit)next.matches.RemoveAt(MatchLimit);
        return Save(next);
    }
    public bool ForgetGame(int index=-1)
    {
        if(index>=Matches.Count)return false;
        var next=Copy();
        if(index<0)next.matches.Clear();else next.matches.RemoveAt(index);
        if(index<=0&&next.matches.Count>0)next.lastRematch=Math.Max(next.lastRematch,next.matches[0].utc);
        next.epoch=Guid.NewGuid().ToString("N");
        return Save(next);
    }
    internal MatchRecord TakeOpening(long now)
    {
        if(!Recording||!Rematch||Matches.Count==0||now-data.lastRematch<86400)return null;
        var last=Matches[0];
        if(last.utc<=data.lastRematch||last.utc>now||now-last.utc>30*86400)return null;
        var next=Copy();next.lastRematch=now;
        return Save(next)?last:null;
    }
    internal static bool IsGameQuery(string text)
    {
        if(text.StartsWith("记住")||text.StartsWith("请记住")||text.Contains("井字")||text.Contains("星星")||text.Contains("象棋")||text.Contains("围棋"))return false;
        bool specific=text.Contains("五子棋");
        bool previous=text.Contains("上次")||text.Contains("上局")||text.Contains("上一局")||text.Contains("上回")||text.Contains("最近");
        bool result=text.Contains("谁赢")||text.Contains("谁输")||text.Contains("赢了")||text.Contains("输了")||
            text.Contains("几手")||text.Contains("防守")||text.Contains("先下")||text.Contains("先手")||text.Contains("战绩");
        if(specific)result|=text.Contains("结果")||text.Contains("难度")||text.Contains("赢")||text.Contains("输");
        return specific&&(previous||text.StartsWith("查记忆")||text.Contains("战绩")||
            result&&(text.Contains("昨天")||text.Contains("今天")||text.Contains("前天")||text.Contains("刚才")))||previous&&result;
    }
    internal string GameAnswer(string text,DateTime today)
    {
        string day=null;
        if(text.Contains("昨天")||text.Contains("今天")||text.Contains("前天"))
            day=today.AddDays(text.Contains("前天")?-2:text.Contains("昨天")?-1:0).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        var game=data.matches.Find(x=>day==null||x.day==day);
        if(game==null)return "小本本里没找到对应的五子棋终局。";
        string block=game.blocks>0?$"我还挡了 {game.blocks} 次！":"我没有成功防守。";
        return $"记下的最近一局五子棋（{game.day}，{game.Difficulty}），{(game.petFirst?"我":"你")}先下，{game.moves} 手，{game.Result}！"+block;
    }
    // Append complete turns, independent of the small settings snapshot.
    string Archive=>ArchiveFor(data.active);
    string ArchiveFor(string id)=>path+(id=="main"?"":"."+id)+".chat.jsonl";
    void NameTopic()
    {
        if(recent.Count==0)return;
        var t=Current;
        t.updated=recent[recent.Count-1].utc;
        if(string.IsNullOrEmpty(t.title)||t.title=="新对话")t.title=Short(recent[0].question,16);
    }
    public static string Short(string s,int max)
    {
        s=(s??"").Replace('\n',' ').Replace('\r',' ').Trim();
        return s.Length<=max?s:s.Substring(0,char.IsHighSurrogate(s[max-1])?max-1:max)+"…";
    }
    readonly Dictionary<string,List<Turn>> volatileTopics=new Dictionary<string,List<Turn>>();
    void Unload()
    {
        foreach(var t in recent)if(t.photo)UnityEngine.Object.Destroy(t.photo);
        recent.Clear();archiveBlocked=false;ArchiveWarning=null;
    }
    public bool OpenTopic(string id)
    {
        if(id==data.active)return true;
        var next=Copy();
        var topic=next.topics.Find(t=>t.id==id);
        if(id==null)topic=new Topic{id=Guid.NewGuid().ToString("N"),title="新对话"};
        if(topic==null)return false;
        next.topics.Remove(topic);next.topics.Insert(0,topic);next.active=topic.id;
        if(path==null)volatileTopics[data.active]=new List<Turn>(recent);
        if(!Save(next))return false;
        Unload();ReadArchive();NameTopic();return true;
    }
    public bool DeleteTopic(string id)
    {
        if(!data.topics.Exists(t=>t.id==id)||path=="")return false;
        bool selected=id==data.active;
        var next=Copy();
        next.topics.RemoveAll(t=>t.id==id);
        if(next.topics.Count==0)next.topics.Add(new Topic{id=Guid.NewGuid().ToString("N"),title="新对话"});
        if(selected)next.active=next.topics[0].id;
        if(!Retract(next,id,null)||!Save(next))return false;
        if(path!=null){
            try{File.Delete(ArchiveFor(id)+".tmp");File.Delete(ArchiveFor(id));}
            catch(Exception){Warning="对话已移除，但文件清理失败";}
        }
        Revision++;
        volatileTopics.Remove(id);
        if(selected){Unload();ReadArchive();NameTopic();}
        return true;
    }
    static void ResetAI(Store next)
    {
        next.profile="";next.facts.Clear();next.withheld.Clear();next.diary.Clear();
        foreach(var t in next.topics){t.summary="";t.through="";}
    }
    public bool SetAI(bool enabled)
    {
        var next=Copy();next.noAI=!enabled;
        if(!Save(next))return false;
        Revision++;return true;
    }
    public bool ClearAI()
    {
        var next=Copy();next.epoch=Guid.NewGuid().ToString("N");
        return Save(next);
    }
    bool archiveBlocked;
    public string ArchiveWarning {get;private set;}
    public bool Eligible(Turn t)=>path!=""&&!archiveBlocked&&History&&!withheld.Contains(t.id)&&!t.local&&(t.epoch??"")== (data.epoch??"");
    static bool ValidTurn(Turn t)=>t!=null&&Guid.TryParseExact(t.id,"N",out _)&&
        Valid(t.question,1048576)&&Valid(t.answer,1048576)&&t.utc>0&&t.utc<=253402300799L;
    void ReadArchive()
    {
        if(path==null){
            if(volatileTopics.TryGetValue(data.active,out var turns))recent.AddRange(turns);
            return;
        }
        try{
            if(File.Exists(Archive+".tmp"))File.Delete(Archive+".tmp");
            if(!File.Exists(Archive))return;
            var ids=new HashSet<string>();
            foreach(var line in File.ReadLines(Archive)){
                if(string.IsNullOrWhiteSpace(line))continue;
                var row=JsonUtility.FromJson<Turn>(line);
                if(!ValidTurn(row)||!ids.Add(row.id))throw new InvalidDataException();
                recent.Add(row);
            }
        }catch(Exception){archiveBlocked=true;ArchiveWarning="记录异常，已暂停写入并保留原件";}
    }
    bool ReplaceArchive(List<Turn> rows)
    {
        if(archiveBlocked||path==""){ArchiveWarning="存档异常，操作未完成";return false;}
        try{
            if(path!=null){
                using(var output=new StreamWriter(Archive+".tmp",false)){
                    foreach(var turn in rows)output.WriteLine(JsonUtility.ToJson(turn));
                }
                if(File.Exists(Archive))File.Replace(Archive+".tmp",Archive,null);
                else File.Move(Archive+".tmp",Archive);
            }
            recent.Clear();recent.AddRange(rows);NameTopic();ArchiveWarning=null;return true;
        }catch(Exception){ArchiveWarning="无法更新聊天记录";return false;}
    }
    public void Remove(int index=-1)
    {
        if(index>=recent.Count)return;
        var rows=new List<Turn>();
        var photos=new List<Texture2D>();
        for(int i=0;i<recent.Count;i++){
            var t=recent[i];
            if(index<0||index==i){if(t.photo)photos.Add(t.photo);continue;}
            // Later replies can quote the removed turn. Keep readable copies offline.
            rows.Add(i<index?t:new Turn{id=t.id,utc=t.utc,question=t.question,answer=t.answer,photo=t.photo,local=true});
        }
        var next=Copy();
        var current=next.topics.Find(t=>t.id==next.active);
        current.title=rows.Count==0?"新对话":Short(rows[0].question,16);
        current.summary=current.through="";
        var kept=new HashSet<string>();
        foreach(var row in rows)if(!row.local)kept.Add(row.id);
        if(!Retract(next,data.active,kept)||!Save(next))return;
        Revision++;
        if(ReplaceArchive(rows))foreach(var photo in photos)UnityEngine.Object.Destroy(photo);
    }
    public void Add(string q,string a,Texture2D photo=null,bool local=false)
    {
        var t=new Turn{id=Guid.NewGuid().ToString("N"),utc=PetLife.Now,epoch=data.epoch,question=q,answer=a,photo=photo,local=local};
        if(!ValidTurn(t)){if(photo)UnityEngine.Object.Destroy(photo);return;}
        recent.Add(t);
        NameTopic();
        if(recent.Count>12){
            var old=recent[recent.Count-13];
            if(old.photo)UnityEngine.Object.Destroy(old.photo);
            old.photo=null;
        }
        if(path==null)return;
        try{
            if(archiveBlocked||path=="")throw new IOException();
            File.AppendAllText(Archive,JsonUtility.ToJson(t)+"\n");
        }catch(Exception){archiveBlocked=true;ArchiveWarning="聊天记录未保存，请检查本机空间";}
    }

    [Serializable] public sealed class Backup
    {
        public string format;
        public List<Turn> turns;
        public List<string> notes;
    }
    public string Export(bool notebook)
    {
        var backup=new Backup{format="BigFatFish-1",turns=new List<Turn>(),notes=new List<string>()};
        if(notebook){foreach(var n in notes)backup.notes.Add(n.text);}
        else foreach(var t in recent)backup.turns.Add(new Turn{id=t.id,utc=t.utc,question=t.question,answer=t.answer,local=!Eligible(t)});
        return JsonUtility.ToJson(backup,true);
    }
    public Backup Preview(string json)
    {
        var b=JsonUtility.FromJson<Backup>(json);
        if(b==null||b.format!="BigFatFish-1"||b.notes==null||b.turns==null||b.notes.Count>0&&b.turns.Count>0)
            throw new InvalidDataException();
        var ids=new HashSet<string>();
        foreach(var t in recent)ids.Add(t.id);
        foreach(var t in b.turns)if(!ValidTurn(t))throw new InvalidDataException();
        b.turns.RemoveAll(t=>!ids.Add(t.id));
        var texts=new HashSet<string>();
        foreach(var n in notes)texts.Add(n.text);
        foreach(var n in b.notes)if(!Valid(n,96))throw new InvalidDataException();
        b.notes.RemoveAll(n=>!texts.Add(n));
        return b;
    }
    public bool Merge(Backup b,bool allowContext)
    {
        if(b.notes.Count>0){
            if(notes.Count+b.notes.Count>Capacity){Warning="笔记空间不足";return false;}
            var next=Copy();
            foreach(var text in b.notes){
                var item=Create(text,"导入笔记");item.local=true;next.entries.Add(item);
            }
            return Save(next);
        }
        var rows=new List<Turn>(recent);
        foreach(var t in b.turns){t.local|=!allowContext;t.epoch=data.epoch;rows.Add(t);}
        // Stable merge for turns with the same second.
        return ReplaceArchive(new List<Turn>(System.Linq.Enumerable.OrderBy(rows,t=>t.utc)));
    }
    public string Digest(int end,string query,int budget)
    {
        if(end<0||!History)return "";
        var best=new List<(int score,int index)>();
        var pairs=new HashSet<string>();
        for(int j=0;j+1<query.Length&&j<63;j++)pairs.Add(query.Substring(j,2));
        for(int i=end;i>=0;i--){
            var t=recent[i];
            if(!Eligible(t))continue;
            int score=0;
            foreach(string pair in pairs)if(t.question.IndexOf(pair,StringComparison.OrdinalIgnoreCase)>=0)score++;
            int at=best.FindIndex(x=>x.score<score);
            if(at<0)at=best.Count;
            if(at>=8)continue;
            best.Insert(at,(score,i));if(best.Count>8)best.RemoveAt(8);
        }
        string Clip(string value,int max)=>value.Length<=max?value:value.Substring(0,char.IsHighSurrogate(value[max-1])?max-1:max)+"…";
        best.Sort((a,b)=>a.index.CompareTo(b.index));
        var result=new System.Text.StringBuilder();
        foreach(var hit in best){
            var t=recent[hit.index];
            string row="问："+Clip(t.question,64)+" 答："+Clip(t.answer,96)+"\n";
            if(result.Length+row.Length<=budget)result.Append(row);
        }
        return result.ToString();
    }
    public bool Edit(string note,int index=-1,bool local=false,bool pinned=false,string source="聊天保存")
    {
        var next=Copy();
        if(index>=notes.Count)return false;
        if(note==null){
            if(index<0)next.entries.Clear();else next.entries.RemoveAt(index);
        }else{
            note=note.Trim();
            if(!Valid(note,96)){Warning="请用 1–96 字描述，别包含凭据";return false;}
            int same=next.entries.FindIndex(n=>n.text==note);
            if(same>=0&&same!=index){
                if(index<0&&source=="聊天保存")return true;
                Warning="已有相同内容";return false;
            }
            var item=Create(note,source);
            item.local=local;item.pinned=pinned;
            if(index>=0){item.id=notes[index].id;next.entries[index]=item;}
            else if(notes.Count>=Capacity){Warning="长期记忆已满";return false;}
            else next.entries.Insert(0,item);
        }
        if(note==null||index>=0)next.epoch=Guid.NewGuid().ToString("N");
        return Save(next);
    }
    static int Score(string query,string text)
    {
        int score=0;
        for(int i=0;i+1<text.Length;i++){
            string pair=text.Substring(i,2);
            if(pair=="我喜"||pair=="喜欢"||pair=="我的"||pair=="我是")continue;
            if(query.IndexOf(pair,StringComparison.OrdinalIgnoreCase)>=0)score++;
        }
        if((query.Contains("爱好")||query.Contains("喜欢什么")||query.Contains("喜好"))&&text.Contains("喜欢"))score++;
        if((query.Contains("称呼")||query.Contains("叫我")||query.Contains("名字"))&&text.StartsWith("叫我"))score+=5;
        return score;
    }
    public string Select(string query,bool deep,bool remote)
    {
        if(remote&&!Share)return "";
        if(!remote&&query.StartsWith("查记忆"))query=query.Substring(3).Trim(' ','：',':');
        var ranked=new List<(int score,int index)>();
        for(int i=0;i<notes.Count;i++){
            var n=notes[i];
            if(remote&&n.local)continue;
            int score=Score(query,n.text);
            if(score>0||remote&&n.pinned||query.Contains("记得什么")||query.Length==0||!remote&&n.text.Contains(query))ranked.Add((score+(n.pinned?2:0),i));
        }
        ranked.Sort((a,b)=>a.score==b.score?a.index.CompareTo(b.index):b.score.CompareTo(a.score));
        int count=0;string result="";
        foreach(var hit in ranked){
            string row="• "+notes[hit.index].text.Replace('\n',' ').Replace('\r',' ').Replace('[','【').Replace(']','】')+"\n";
            if(result.Length+row.Length>(deep?800:320))continue;
            result+=row;
            if(++count>=(deep?6:3))break;
        }
        return result.TrimEnd();
    }
}
