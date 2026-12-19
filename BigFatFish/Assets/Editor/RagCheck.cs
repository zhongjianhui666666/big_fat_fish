using System;
using UnityEngine;

public static class RagCheck
{
    static void Check(bool pass,string label)
    {
        if(!pass)throw new InvalidOperationException(label);
    }
    public static void Run()
    {
        string score=Resources.Load<TextAsset>("Harbor/Entertainer").text;
        int masks=0;
        foreach(int bpm in new[]{60,72,144})
        foreach(bool excerpt in new[]{false,true})
        for(int level=0;level<3;level++){
            var song=new RagScore(score,bpm,excerpt);
            var round=new RagRound(song,level);
            var last=new float[4];
            int holds=0;
            foreach(var n in round.Notes){
                Check(n.time>last[n.lane]+.19f&&n.end<song.Duration,"overlap");
                last[n.lane]=n.end;
                round.Tick(n.time);
                Check(round.Press(n.lane,n.time),"press");
                if(n.time<n.end)holds++;
                if(level==2&&!excerpt)masks|=1<<n.mask;
            }
            round.Tick(song.Duration);
            Check(holds>0&&round.Perfect==round.Notes.Count&&round.Score==1000000&&round.Best==round.Perfect,"autoplay");
            Check(level==0||round.Reaction==15,"final jump");
            var idle=new RagRound(song,level);
            idle.Tick(song.Duration);
            Check(idle.Miss==idle.Notes.Count&&idle.Score==0,"idle");
            var early=new RagRound(song,level);
            var hold=early.Notes.Find(n=>n.end>n.time);
            early.Press(hold.lane,hold.time);early.Release(hold.lane,hold.time+.01f);
            Check(hold.state==RagNote.State.Miss&&!early.Holding(hold.lane),"early");
            Debug.Log($"Rag {bpm} excerpt {excerpt} level {level}: {round.Perfect} notes {holds} holds");
        }
        Check(masks==65534,"missing chords "+masks);
        Debug.Log("Rag checks passed");
    }
}
