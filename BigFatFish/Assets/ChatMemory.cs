using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public sealed class ChatMemory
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
    [Serializable] sealed class Store
    {
        public int version;
        public string persona;
        public bool share,noHistory,noActivity;
        public List<Note> entries;
    }
    public sealed class Turn
    {
        public string question,answer;
        public Texture2D photo;
        public bool local;
    }
    public readonly List<Turn> recent=new List<Turn>();
    Store data=new Store{version=2,entries=new List<Note>(),persona=DefaultPersona};
    public IReadOnlyList<Note> notes=>data.entries;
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
        if(file==null)return m;
        try{
            if(File.Exists(file+".tmp"))File.Delete(file+".tmp");
            if(!File.Exists(file))return m;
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
                m.data=d;
            }
        }catch(Exception){m.data.entries.Clear();m.Warning="记忆文件异常，已保留原件并停写";m.path="";}
        return m;
    }
    bool Save(Store next)
    {
        if(path==""){Warning="文件异常，暂时无法保存";return false;}
        try{
            if(path!=null){
                string json=JsonUtility.ToJson(next);
                File.WriteAllText(path+".tmp",json);
                if(File.ReadAllText(path+".tmp")!=json)throw new IOException();
                if(File.Exists(path))File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
            }
            data=next;Warning=null;return true;
        }catch(Exception){
            try{File.Delete(path+".tmp");}catch(IOException){}catch(UnauthorizedAccessException){}
            Warning="写入失败，尚未保存";return false;
        }
    }
    Store Copy()=>new Store{version=2,persona=Persona,share=Share,noHistory=!History,noActivity=!Activity,entries=new List<Note>(notes)};
    public bool Configure(string persona,bool share,bool history,bool activity)
    {
        if(!Valid(persona,320)){Warning="人设不能为空或包含凭据";return false;}
        var next=Copy();
        next.persona=persona.Trim();next.share=share;next.noHistory=!history;next.noActivity=!activity;
        if(!Save(next))return false;
        Remove();return true;
    }
    public void Remove(int index=-1)
    {
        for(int i=recent.Count-1;i>=0;i--)if(index<0||i==index){
            if(recent[i].photo)UnityEngine.Object.Destroy(recent[i].photo);
            recent.RemoveAt(i);
        }
        // Later answers may paraphrase the deleted turn.
        if(index>=0)for(int i=index;i<recent.Count;i++)recent[i].local=true;
    }
    public void Add(string q,string a,Texture2D photo=null,bool local=false)
    {
        if(Secret(q)||Secret(a)){if(photo)UnityEngine.Object.Destroy(photo);return;}
        recent.Add(new Turn{question=q,answer=a,photo=photo,local=local});
        if(recent.Count>12){if(recent[0].photo)UnityEngine.Object.Destroy(recent[0].photo);recent.RemoveAt(0);}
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
        if(!Save(next))return false;
        if(note==null||index>=0)Remove();
        return true;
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
