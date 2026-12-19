using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class ChatMemory
{
    [Serializable] sealed class Fact
    {
        public string key,value,quote,topic,turn;
        public long utc;
    }
    [Serializable] internal sealed class Change
    {
        public string op,key,value,scope;
        public int row;
    }
    internal sealed class Batch
    {
        public string topic,previous,through,summary;
        public int revision;
        public bool replay,allowUnmatched,unmatched;
        public readonly List<Turn> rows=new List<Turn>();
        public readonly List<Turn> evidence=new List<Turn>();
    }
    IEnumerable<Turn> Rows(string id)
    {
        if(id==data.active)return recent;
        if(path==null)return volatileTopics.TryGetValue(id,out var rows)?rows:new List<Turn>();
        var file=ArchiveFor(id);
        return File.Exists(file)?ReadRows(file):Array.Empty<Turn>();
    }
    static IEnumerable<Turn> ReadRows(string file)
    {
        foreach(string line in File.ReadLines(file)){
            if(string.IsNullOrWhiteSpace(line))continue;
            var row=JsonUtility.FromJson<Turn>(line);
            if(!ValidTurn(row))throw new InvalidDataException();
            yield return row;
        }
    }
    internal Batch Pending(string id,bool force)
    {
        var topic=data.topics.Find(t=>t.id==id);
        if(!CanSummarize||topic==null)return null;
        var b=new Batch{topic=id,previous=topic.through,revision=Revision,summary=topic.summary};
        try{
            var source=Rows(id);
            var rows=source as List<Turn>??new List<Turn>(source);
            int start=rows.FindLastIndex(t=>t.id==topic.through)+1;
            for(int i=start;i<rows.Count;i++){
                var t=rows[i];
                if(!Eligible(t))continue;
                b.rows.Add(t);b.through=t.id;
                if(b.rows.Count==6)break;
            }
            if(force&&b.rows.Count==0){
                b.replay=true;
                for(int i=rows.Count-1;i>=0&&b.rows.Count<6;i--)
                    if(Eligible(rows[i]))b.rows.Insert(0,rows[i]);
                b.through=b.previous;
            }
            if(!b.replay&&b.rows.Exists(t=>Withdrawal(t.question))){
                for(int i=start-1;i>=0&&b.evidence.Count<40;i--)
                    if(Eligible(rows[i])&&!rows[i].question.StartsWith("[图片]"))b.evidence.Add(rows[i]);
            }
            return b.rows.Count==0?null:b;
        }catch(Exception){ArchiveWarning="无法读取待整理对话";return null;}
    }
    internal int FactCount=>data.facts.Count;
    internal string LegacyProfile=>data.profile??"";
    internal string FactPage(int index)
    {
        var f=data.facts[index];
        var source=data.topics.Find(t=>t.id==f.topic);
        string head=f.key+"："+Short(f.value,48)+"  ·  "+Short(source.title,12)+"  ·  原话「";
        int start=Math.Max(0,f.quote.IndexOf(f.value,StringComparison.Ordinal)-6);
        if(start>0&&char.IsLowSurrogate(f.quote[start]))start--;
        return head+Short(f.quote.Substring(start),Math.Max(8,117-head.Length))+"」";
    }
    internal bool ForgetFact(int index)
    {
        if(index<0||index>=FactCount)return false;
        var next=Copy();
        if(!Withhold(next,new List<Fact>{next.facts[index]})||!Save(next))return false;
        Revision++;return true;
    }
    bool Retract(Store next,string id,HashSet<string> kept)
    {
        var facts=next.facts.FindAll(x=>x.topic==id&&(kept==null||!kept.Contains(x.turn)));
        next.profile="";
        if(next.diary.Count>0){
            try{
                var dates=new HashSet<string>();
                foreach(var row in Rows(id))
                    if(kept==null||!kept.Contains(row.id))dates.Add(PetLife.DateKey(row.utc));
                next.diary.RemoveAll(e=>e==null||dates.Contains(e.day));
            }catch(Exception){next.diary.Clear();}
        }
        return facts.Count==0||Withhold(next,facts);
    }
    // Persist IDs rather than the forgotten text. Also cover answers echoing a shorter literal.
    bool Withhold(Store next,List<Fact> removed)
    {
        var ids=new HashSet<string>(next.withheld);
        var tokens=new HashSet<string>();
        foreach(var old in removed){
            ids.Add(old.turn);
            tokens.Add(old.value);
            int split=old.value.LastIndexOf('是');
            if(split>=1&&split<=old.value.Length-3)tokens.Add(old.value.Substring(split+1));
        }
        bool Mentions(string s){
            if(string.IsNullOrEmpty(s))return false;
            foreach(var token in tokens)if(s.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0)return true;
            return false;
        }
        try{
            foreach(var topic in next.topics){
                if(removed.Exists(x=>x.topic==topic.id)||Mentions(topic.summary))topic.summary="";
                foreach(var t in Rows(topic.id))
                    if(Mentions(t.question)||Mentions(t.answer)){
                        ids.Add(t.id);
                        if(next.diary.Count>0){
                            string date=PetLife.DateKey(t.utc);
                            next.diary.RemoveAll(e=>e==null||e.day==date);
                        }
                    }
            }
        }catch(Exception){Warning="部分记录无法读取，撤回未保存";return false;}
        next.withheld=new List<string>(ids);
        next.diary.RemoveAll(e=>e==null||Mentions(e.text));next.profile="";
        next.facts.RemoveAll(x=>removed.Contains(x));
        return true;
    }
    static bool Withdrawal(string q)=>q.Contains("请忘")||q.Contains("忘记我")||q.Contains("忘掉")||q.Contains("删除记忆")||q.Contains("别再记");
    static bool LocalOnly(string q)
    {
        foreach(string word in new[]{"假设","反事实","举例","虚构","临时","仅限本","只在这","只在本","角色扮演","我朋友","不要记","别记","如果我","假如"})
            if(q.Contains(word))return true;
        return false;
    }
    internal bool ApplyAI(Batch b,string title,string summary,Change[] changes)
    {
        if(b==null||!CanSummarize||b.revision!=Revision||!Valid(summary,1000)||changes==null||changes.Length>24)return false;
        var next=Copy();
        var topic=next.topics.Find(t=>t.id==b.topic);
        if(topic==null||topic.through!=b.previous)return false;
        topic.through=b.through;topic.summary=summary;
        if(Valid(title,48)){
            string clean=Short(title.Replace("<","").Replace(">",""),16);
            if(clean.Length>0)topic.title=clean;
        }
        bool revoked=false;
        if(!b.replay)foreach(var c in changes){
            if(c==null||c.scope!="shared"||c.row<1||c.row>b.rows.Count||!Valid(c.key,24))continue;
            var t=b.rows[c.row-1];
            string q=t.question;
            var old=next.facts.Find(x=>x.key==c.key);
            if(!Eligible(t)||LocalOnly(q)||old!=null&&old.utc>t.utc)continue;
            bool forget=c.op=="forget";
            if(forget){
                if(!(q.Contains("忘")||q.Contains("删除")||q.Contains("别再")||q.Contains("不再记")))continue;
                if(old==null&&Valid(c.value,96)){
                    old=next.facts.Find(x=>x.value==c.value);
                    var source=b.evidence.Find(x=>x.question.Contains(c.value));
                    if(old==null&&source!=null)old=new Fact{turn=source.id,value=c.value,topic=b.topic};
                }
                if(old==null)continue;
            }else{
                if(c.op!="set"||!Valid(c.value,96)||!q.Contains(c.value)||q.EndsWith("？")||q.EndsWith("?"))continue;
                if(old!=null&&old.value==c.value)continue;
            }
            if(old!=null){
                if(!Withhold(next,new List<Fact>{old}))return false;
                revoked=true;
            }
            if(!forget&&next.facts.Count>=Capacity){Warning="AI 记忆已满，请先清理";return false;}
            if(!forget){
                int at=Math.Max(0,q.IndexOf(c.value,StringComparison.Ordinal)-60);
                if(at>0&&char.IsLowSurrogate(q[at]))at--;
                next.facts.Add(new Fact{key=c.key,value=c.value,topic=b.topic,turn=t.id,utc=t.utc,quote=Short(q.Substring(at),239)});
            }
        }
        if(!b.replay&&!revoked&&b.rows.Exists(t=>t.question.StartsWith("请忘记")&&!LocalOnly(t.question))){
            b.unmatched=true;
            Debug.LogWarning("[Memory] unresolved withdrawal");
            if(!b.allowUnmatched)return false;
        }
        if(!Save(next))return false;
        if(revoked)Revision++;
        return true;
    }
}
