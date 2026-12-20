using UnityEngine;

// Durations and rehearsal cuts use the score's sixteenth-note timebase.
public sealed class RagTrack
{
    public readonly string Id,Title,Composer;
    public readonly int Tempo,Ticks,Cut;
    public readonly string Edition;
    public string Time(int bpm,bool practice=false)
    {
        int length=Mathf.RoundToInt((practice?Cut:Ticks)*15f/bpm);
        return $"{length/60}:{length%60:00}";
    }
    RagTrack(string id,string title,string composer,int tempo,int ticks,int cut,string edition="全曲")
    {
        Id=id;Title=title;Composer=composer;Tempo=tempo;Ticks=ticks;Cut=cut;Edition=edition;
    }
    public RagScore Load(int bpm,bool practice)
    {
        var asset=Resources.Load<TextAsset>("Harbor/"+Id);
        if(!asset)throw new System.InvalidOperationException("Missing score: "+Id);
        return new RagScore(asset.text,bpm,practice?Cut:Ticks,Id);
    }
    public static readonly RagTrack[] All={
        new RagTrack("Entertainer","演艺人","乔普林",72,1214,158),
        new RagTrack("Pizz","拨弦波尔卡","施特劳斯兄弟",84,960,168,"编曲"),
        new RagTrack("CanCan","加洛普舞曲（康康舞曲）","奥芬巴赫",132,1160,128,"编曲"),
        new RagTrack("Turca","土耳其进行曲","莫扎特",112,1020,132),
        new RagTrack("Bee","野蜂飞舞","里姆斯基·科萨科夫",136,920,176,"编曲"),
        new RagTrack("Hungarian","匈牙利舞曲 · 第五号","勃拉姆斯",108,1008,128,"编曲")
    };
}
