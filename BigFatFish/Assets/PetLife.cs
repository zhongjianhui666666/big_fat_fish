using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed partial class PetLife
{
    public int version=1;
    public float fullness=58,energy=74;
    public long clock,lastTouch,lastSnack,moodEnd;
    public int cakes,puddings,books,games,wins,naps,raids;
    // Optional fields keep version-one saves readable. Only completed rounds settle.
    public int streak,drawings,strokes;
    public long lastHide,lastSearch,lastDraw,lastBoo,lastStroke,lastGrumble,lastNap,lastShare;
    public bool echoUnlocked,muted;
    public string lastRoutine;
    public void Round(int result)
    {
        games++;energy=Mathf.Max(0,energy-4);
        streak=result==0?0:result>0?Math.Max(streak,0)+1:Math.Min(streak,0)-1;
        if(result>0)wins++;
        LogPlay(result>0?"井字棋赢了":result<0?"井字棋输了":"井字棋打了个平手");
        Feel(result>0?"得意":result<0?"生闷气":"好奇",70);
        Unlock();
    }
    public void FinishGomoku(GomokuSnapshot summary)
    {
        var result=summary.outcome;
        if(result==GameOutcome.None||result==GameOutcome.Aborted)return;
        games++;
        energy=Mathf.Max(0,energy-4);
        if(result==GameOutcome.Win)wins++;
        string line=result==GameOutcome.Win?"赢了":result==GameOutcome.Loss?"输了":"打平了";
        LogPlay($"五子棋下了{summary.moves}手，{line}"+(summary.petBlocks>0?$"，成功防守{summary.petBlocks}次":""));
        Feel(result==GameOutcome.Win?"得意":result==GameOutcome.Loss?"生闷气":"好奇",70);
    }
    public void Unlock()
    {
        if(echoUnlocked)return;
        echoUnlocked=true;
        Note("解锁了设置里的回声贝壳");
    }
    public string mood="悠闲",activity="Idle";
    public bool caught,night;
    public List<string> history=new List<string>();
    public static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public string Feeling=>caught?"心虚":clock<moodEnd?mood:fullness<25?"肚子饿":energy<30?"犯困":"悠闲";

    public void Note(string text)
    {
        RememberDay(text);
        LogPlay(text);
    }
    void LogPlay(string text)
    {
        history.Insert(0,DateTimeOffset.FromUnixTimeSeconds(clock).ToLocalTime().ToString("MM/dd HH:mm")+"   "+text);
        if(history.Count>60)history.RemoveRange(60,history.Count-60);
    }
    public void Feel(string value,int seconds)
    {
        mood=value;
        moodEnd=clock+seconds;
    }
    public void Advance(long now,bool offline=false)
    {
        if(clock==0)clock=now;
        if(now<=clock)return;
        float hours=Math.Min(48,(now-clock)/3600f);
        clock=now;
        fullness=Mathf.Max(0,fullness-4*hours);
        // Eight hours away restores a full bar. Keep the faster in-bed recovery.
        float hourlyEnergy=activity=="Sleep"?24f:offline?12.5f:-2f;
        energy=Mathf.Clamp(energy+hourlyEnergy*hours,0,100);
        if(fullness<=0 && !caught && now-lastSnack>=43200)
        {
            lastSnack=now;
            fullness=20;
            raids++;
            caught=true;
            Note("偷偷吃了一块鱼饼");
        }
    }
    public bool Feed(bool dessert)
    {
        lastTouch=clock;
        if(fullness>=99.95f)return false;
        fullness=Mathf.Min(100,fullness+(dessert?15:30));
        if(dessert){puddings++;if(streak<0)streak=0;}else cakes++;
        Feel(dessert?"超开心":"满足",120);
        Note(dessert?"吃了焦糖布丁":"吃了香烤鱼饼");
        return true;
    }
    public void Finish(string kind,bool won=false)
    {
        if(kind=="Sleep"){lastNap=clock;energy=Mathf.Min(100,energy+24);naps++;Note("抱着枕头睡了一觉");Feel("精神",90);}
        if(kind=="Read"){energy=Mathf.Max(0,energy-3);books++;Note("读了一篇海底故事");Feel("好奇",70);}
        if(kind=="Game"){energy=Mathf.Max(0,energy-5);games++;if(won)wins++;LogPlay(won?"电脑游戏赢啦":"电脑游戏输了");Feel(won?"得意":"生闷气",65);}
    }
    public static PetLife Load(string path,long now)
    {
        foreach(string file in new[]{path,path+".bak"})
        {
            if(!File.Exists(file))continue;
            try{
                var p=JsonUtility.FromJson<PetLife>(File.ReadAllText(file));
                if(p==null||p.version!=1||p.history==null||p.clock<1||p.clock>253402300799L||
                    !(p.fullness>=0&&p.fullness<=100&&p.energy>=0&&p.energy<=100))continue;
                p.Advance(now,offline:true);
                return p;
            }catch(Exception e){Debug.LogWarning(e.Message);}
        }
        return new PetLife{clock=now};
    }
    public bool Save(string path)
    {
        try{
            string tmp=path+".tmp";
            File.WriteAllText(tmp,JsonUtility.ToJson(this));
            if(File.Exists(path))
            {
                try{File.Replace(tmp,path,path+".bak");}
                catch(PlatformNotSupportedException)
                {
                    File.Copy(path,path+".bak",true);
                    File.Delete(path);
                    File.Move(tmp,path);
                }
            }
            else File.Move(tmp,path);
            return true;
        }catch(Exception e){Debug.LogWarning("Pet save: "+e.Message);return false;}
    }
}
