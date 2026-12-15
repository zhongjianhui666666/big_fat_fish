using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ChatMemory
{
    public sealed class Turn
    {
        public string question,answer;
        public Texture2D photo;
    }
    [NonSerialized] public readonly List<Turn> recent=new List<Turn>();
    public List<string> notes=new List<string>();
    [NonSerialized] string path;
    public string Warning {get;private set;}
    public static ChatMemory Load(string file)
    {
        var m=new ChatMemory{path=file};
        if(file!=null&&File.Exists(file)){
            try{
                JsonUtility.FromJsonOverwrite(File.ReadAllText(file),m);
                m.notes.RemoveAll(s=>string.IsNullOrWhiteSpace(s)||s.Length>96||Secret(s));
                if(m.notes.Count>32)m.notes.RemoveRange(32,m.notes.Count-32);
            }catch(Exception){m.notes=new List<string>();m.Warning="长期记忆读取失败，原文件已保留";m.path="";}
        }
        return m;
    }
    public static bool Secret(string s)=>s.IndexOf("sk-",StringComparison.OrdinalIgnoreCase)>=0;
    public void Remove(int index=-1)
    {
        for(int i=recent.Count-1;i>=0;i--)if(index<0||i==index){
            if(recent[i].photo)UnityEngine.Object.Destroy(recent[i].photo);
            recent.RemoveAt(i);
        }
    }
    public void Add(string q,string a,Texture2D photo=null)
    {
        if(Secret(q)||Secret(a)){if(photo)UnityEngine.Object.Destroy(photo);return;}
        recent.Add(new Turn{question=q,answer=a,photo=photo});
        if(recent.Count>12)Remove(0);
    }
    public bool Edit(string note,int index=-1)
    {
        if(path=="")return false;
        var old=notes;
        notes=new List<string>(old);
        if(note!=null){
            if(note.Length>96||string.IsNullOrWhiteSpace(note)||Secret(note)){
                Warning="请用 1–96 字描述，别包含密钥";notes=old;return false;
            }
            notes.Remove(note);
            if(notes.Count>=32){Warning="长期记忆已满，请先删除一条";notes=old;return false;}
            notes.Insert(0,note);
        }else if(index<0)notes.Clear();
        else notes.RemoveAt(index);
        try{
            if(path!=null){
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(this));
                if(File.Exists(path))File.Replace(path+".tmp",path,null);
                else File.Move(path+".tmp",path);
            }
            Warning=null;return true;
        }catch(Exception){notes=old;Warning="写入失败，请检查本机空间";return false;}
    }
}
