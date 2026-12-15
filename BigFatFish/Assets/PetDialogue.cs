using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Text;

// Only a short line of plain text and one enumerated intent can leave the adapter.
public static class PetDialogue
{
    public enum Intent { Speak, Draw, Play, Jump, Smile, Sulk, Recall }
    [Serializable] class Message { public string role,content; }
    [Serializable] class Choice { public Message message; }
    [Serializable] class Envelope { public Choice[] choices; }
    [Serializable] class Answer { public string line,action; }
    [Serializable] class Format { public string type; }
    [Serializable] class Request {
        public string model="deepseek-flash";
        public Message[] messages;
        public Format response_format=new Format{type="json_object"};
        public Format thinking=new Format{type="disabled"};
        public int max_tokens=140;
    }
    public static bool TryParse(string json,out Intent intent,out string line)
    {
        intent=Intent.Speak;line="";
        if(string.IsNullOrEmpty(json)||json.Length>32000)return false;
        try{
            var e=JsonUtility.FromJson<Envelope>(json);
            if(e?.choices==null||e.choices.Length==0||e.choices[0]?.message==null)return false;
            var a=JsonUtility.FromJson<Answer>(e.choices[0].message.content);
            if(a==null||string.IsNullOrWhiteSpace(a.line))return false;
            switch(a.action){
                case "draw":intent=Intent.Draw;break;
                case "play":intent=Intent.Play;break;
                case "jump":intent=Intent.Jump;break;
                case "smile":intent=Intent.Smile;break;
                case "sulk":intent=Intent.Sulk;break;
                case "recall":intent=Intent.Recall;break;
                case "speak":break;
                default:return false;
            }
            line=a.line.Trim().Replace("\n"," ").Replace("\r"," ").Replace("<","〈").Replace(">","〉");
            if(line.Length>25)line=line.Substring(0,char.IsHighSurrogate(line[23])?23:24)+"…";
            return true;
        }catch(ArgumentException){return false;}
    }
    public static string Today(PetLife life)
    {
        var now=DateTimeOffset.FromUnixTimeSeconds(life.clock).ToLocalTime();
        string prefix=now.ToString("MM/dd ");
        var s=new StringBuilder();
        int count=0;
        foreach(var entry in life.history){
            if(entry==null||!entry.StartsWith(prefix,StringComparison.Ordinal))continue;
            if(count++>=4)break;
            s.Append(entry).Append("。");
        }
        return s.Length==0?"今天还没有活动记录。":s.ToString();
    }
    public static IEnumerator Send(string key,string text,PetLife life,Action<Intent,string> finish)
    {
        var system="你是Q版虚拟宠物大肥鱼，贪吃、傲娇但友善。用适龄、轻松的中文，最多22字。根据当前情境选择动作。只输出 JSON，例 {\"line\":\"让我画条鲸鱼！\",\"action\":\"draw\"}。action 仅限 speak,draw,play,jump,smile,sulk,recall。play 是井字棋。回顾时只用提供的记录。不索取任何个人信息。"+
          $"饱食{life.fullness:0}，精力{life.energy:0}，心情{life.Feeling}。今日近期活动"+Today(life);
        var req=new Request{messages=new[]{new Message{role="system",content=system},new Message{role="user",content=text}}};
        using(var web=new UnityWebRequest("https://api.deepseek.com/chat/completions","POST")){
            web.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(req)));
            web.downloadHandler=new DownloadHandlerBuffer();
            web.SetRequestHeader("Content-Type","application/json");
            web.SetRequestHeader("Authorization","Bearer "+key);
            web.redirectLimit=0;web.timeout=18;
            yield return web.SendWebRequest();
            if(web.result==UnityWebRequest.Result.Success&&TryParse(web.downloadHandler.text,out var intent,out var line))
                finish(intent,line);
            else finish(Intent.Speak,null);
        }
    }
}

public partial class FishRoom
{
    public EchoShell Echo {get;private set;}
    string sessionKey;
    public bool Connected=>!string.IsNullOrEmpty(sessionKey);
    public bool Waiting {get;private set;}
    public bool Configure(string value)
    {
        value=value.Trim();
        foreach(var c in value)if(c<'!'||c>'~')return false;
        sessionKey=value;return true;
    }
    public void SendChat(string prompt)
    {
        if(Checking||Waiting||!Connected||string.IsNullOrWhiteSpace(prompt))return;
        Waiting=true;
        StartCoroutine(PetDialogue.Send(sessionKey,prompt,Life,(intent,line)=>{
            Waiting=false;
            if(hud.Current!=PetHud.Panel.Chat||!Connected||InStudio)return;
            if(line==null){hud.ChatError=true;return;}
            hud.Close();
            if(Activity=="Idle"&&!Life.caught&&!dragging){
                switch(intent){
                    case PetDialogue.Intent.Draw:BeginDrawing();break;
                    case PetDialogue.Intent.Play:if(BeginRound())hud.OpenBoard();break;
                    case PetDialogue.Intent.Jump:Perform(Show.Leap);break;
                    case PetDialogue.Intent.Smile:Life.Feel("开心",60);Perform(Show.HappyDance);break;
                    case PetDialogue.Intent.Sulk:Life.Feel("不满",30);Perform(Show.Huffy);break;
                    case PetDialogue.Intent.Recall:Perform(Show.Talking);break;
                    default:Perform(Show.Talking,true);break;
                }
            }
            Say(line,4.3f);
        }));
    }
}
