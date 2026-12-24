using System;
using UnityEngine;

public static class RagCheck
{
    static void Check(bool pass,string label)
    {
        if(!pass)throw new InvalidOperationException(label);
    }
    static void CheckTouches(RagScore score)
    {
        var game=new RagRound(score,2);
        game.Notes.Clear();
        game.Notes.Add(new RagNote{time=1,end=1,lane=0,mask=1});
        for(int i=0;i<4;i++)
            game.Notes.Add(new RagNote{time=1.21f,end=i==0?1.8f:1.21f,lane=i,mask=15});
        var q=new RagInput();
        var down=new bool[4];
        q.Add(9,0,.4f);
        for(int i=0;i<4;i++)q.Add(i+1,i,.19f);
        q.Add(9,-1,.17f);
        q.Advance(game,1.4f,down);
        Check(game.Perfect==4&&game.Holding(0)&&game.Reaction==15,"delayed overlap and chord");
        for(int i=0;i<4;i++)Check(down[i]&&q.Counts[i]==1,"independent contact");
        q.Add(1,-1);q.Advance(game,1.81f,down);
        Check(game.Perfect==5&&!down[0]&&down[1],"hold after overlapping lift");
        q.Add(-1,-1);q.Advance(game,2,down);
        Check(q.Cancels==1&&System.Array.IndexOf(down,true)<0,"system cancel");
        q.Add(3,1);q.Reset();q.Advance(game,3,down);
        Check(q.Presses==0&&!down[1],"pause clears pending");
    }
    public static void Run()
    {
        var library=RagTrack.All;
        Check(library.Length==6,"catalog");
        CheckTouches(library[0].Load(144,true));
        var covers=Resources.Load<Texture2D>("Harbor/RagSketchbook");
        Check(covers&&covers.width==1024&&covers.height==1024,"SVG cover import");
        var atlas=new System.Xml.XmlDocument{XmlResolver=null};
        atlas.Load("Assets/Resources/Harbor/RagSketchbook.svg");
        int tile=0;
        foreach(System.Xml.XmlNode group in atlas.DocumentElement.ChildNodes){
            if(group.Name!="g")continue;
            Check(tile<library.Length&&group.Attributes["id"].Value==library[tile].Id,"cover order");
            tile++;
        }
        Check(tile==library.Length,"missing cover");
        foreach(var track in library){
            Check(track.Ticks>track.Tempo*4&&track.Cut>0&&track.Cut<track.Ticks,"length "+track.Id);
            foreach(int tempo in new[]{60,track.Tempo,144})
            foreach(bool practice in new[]{true,false}){
                var song=track.Load(tempo,practice);
                Check(song.Piano.Count>song.Melody.Count&&song.Melody.Count>=16,"parts "+track.Id);
                int end=0;
                foreach(var k in song.Piano){
                    Check(k.tick>=0&&k.length>0&&k.pitch>=21&&k.pitch<=108,"note "+track.Id);
                    end=Math.Max(end,k.tick+k.length);
                }
                Check(end<=song.Ticks&&(practice||end==song.Ticks),"duration "+track.Id);
                Check(song.Ticks-song.Melody[song.Melody.Count-1].tick<=16,"silent ending "+track.Id);
                for(int level=0;level<3;level++){
                    var game=new RagRound(song,level);
                    float last=RagScore.Lead;
                    var free=new float[4];
                    foreach(var n in game.Notes){
                        Check(n.time-last<=song.Step*24+.001f,"chart gap "+track.Id);
                        last=n.time;
                        Check(n.time-free[n.lane]>.19f,"retrigger "+track.Id);
                        free[n.lane]=n.end;
                        game.Tick(n.time);
                        Check(game.Press(n.lane,n.time),"play "+track.Id);
                    }
                    game.Tick(song.Duration);
                    Check(game.Score==1000000,"complete "+track.Id);
                    var demo=new RagRound(song,level);
                    for(float now=0;now<song.Duration;now+=.37f)demo.AutoPlay(now);
                    demo.AutoPlay(song.Duration);
                    Check(demo.Perfect==demo.Notes.Count&&demo.Score==1000000,"auto "+track.Id);
                }
            }
            Debug.Log("Rag library pass "+track.Id);
        }
        var overlap=new RagRound(library[0].Load(144,true),1);
        overlap.Notes.Clear();
        overlap.Notes.Add(new RagNote{time=1,end=1,lane=1,mask=2});
        overlap.Notes.Add(new RagNote{time=1.21f,end=1.21f,lane=1,mask=2});
        overlap.Press(1,1.12f);
        Check(overlap.Notes[0].state==RagNote.State.Miss&&overlap.Notes[1].state==RagNote.State.Hit,"nearest overlapping note");
        int masks=0;
        foreach(int bpm in new[]{60,72,144})
        foreach(bool excerpt in new[]{false,true})
        for(int level=0;level<3;level++){
            var song=library[0].Load(bpm,excerpt);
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
            var sample=new RagRound(song,level);
            int signals=0;
            sample.Judged+=hit=>signals++;
            var first=sample.Notes[0];
            sample.Press(first.lane,first.time-.75f*sample.Window);
            var result=sample.Hits[first.lane];
            Check(result.grade==RagGrade.Good&&result.early&&result.offset>0&&sample.Gain==sample.Score&&signals==1,"early feedback");
            var late=new RagRound(song,level);
            late.Press(first.lane,first.time+.75f*late.Window);
            Check(late.Hits[first.lane].grade==RagGrade.Good&&!late.Hits[first.lane].early,"late feedback");
            if(level>0){
                int total=round.Notes.Count;
                int prior=(int)Math.Round((total-4)*1000000.0/total);
                Check(round.Gain==1000000-prior,"four-key gain");
                foreach(var h in round.Hits)Check(h.grade==RagGrade.Perfect,"simultaneous feedback");
            }
            var idle=new RagRound(song,level);
            idle.Tick(song.Duration);
            Check(idle.Miss==idle.Notes.Count&&idle.Score==0,"idle");
            var early=new RagRound(song,level);
            var hold=early.Notes.Find(n=>n.end>n.time);
            early.Press(hold.lane,hold.time);early.Release(hold.lane,hold.time+.01f);
            Check(early.Hits[hold.lane].tail&&early.Hits[hold.lane].grade==RagGrade.Miss,"hold feedback");
            Check(hold.state==RagNote.State.Miss&&!early.Holding(hold.lane),"early");
            Debug.Log($"Rag {bpm} excerpt {excerpt} level {level}: {round.Perfect} notes {holds} holds");
        }
        Check(masks==65534,"missing chords "+masks);
        Debug.Log("Rag checks passed");
    }
}
