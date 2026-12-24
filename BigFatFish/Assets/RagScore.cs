using System;
using System.Collections.Generic;

// All authored times are sixteenths. The audio, chart and performers share this grid.
public sealed class RagScore
{
    public struct Key
    {
        public int tick,hand,pitch,length;
    }
    public readonly List<Key> Piano=new List<Key>(),Melody=new List<Key>();
    public readonly int Ticks,Bpm;
    public readonly float Step;
    public const float Lead=2.4f;
    public float Duration=>At(Ticks)+1.35f;
    public float At(int tick)=>Lead+tick*Step;

    readonly string piece;
    internal double Articulation=>piece=="Pizz"?.055:piece=="Bee"?.075:piece=="CanCan"?.12:piece=="Turca"?.14:0;
    public RagScore(string text,int bpm,int ticks,string id="Entertainer")
    {
        Bpm=Math.Min(144,Math.Max(60,bpm));
        piece=id;
        Step=15f/Bpm;
        Ticks=ticks;
        foreach(string line in text.Split('\n')){
            if(string.IsNullOrWhiteSpace(line))continue;
            string[] a=line.Split(' ');
            var k=new Key{tick=int.Parse(a[0]),hand=int.Parse(a[1]),pitch=int.Parse(a[2]),length=int.Parse(a[3])};
            if(k.tick>=Ticks)break;
            k.length=Math.Min(k.length,Ticks-k.tick);
            Piano.Add(k);
            if(k.hand!=0)continue;
            int last=Melody.Count-1;
            if(last>=0&&Melody[last].tick==k.tick)Melody[last]=k;
            else Melody.Add(k);
        }
        if(Melody.Count==0)throw new ArgumentException("Empty score");
    }
    public int SungTicks(int i)
    {
        int next=i+1<Melody.Count?Melody[i+1].tick:Ticks;
        return Math.Min(Melody[i].length,next-Melody[i].tick);
    }
    // Keep complete runs in one register, including the low G and high G# in the new scores.
    internal int VocalPitch(int i)
    {
        int midi=Melody[i].pitch;
        if(piece=="Entertainer"||piece=="Turca"){
            while(midi<58)midi+=12;
            while(midi>90)midi-=12;
        }
        return midi;
    }
    public static int Vowel(int i)=>i%7==0?4:i%3==0?0:2;

    // Reserve lanes through the end of a hold, and leave a release gap before reusing them.
    public List<RagNote> Chart(int level)
    {
        var notes=piece=="Entertainer"?Entertainer(level):RagPatterns.Arrange(this,piece,level);
        // Authored chords are sorted by time then lane. Keep their original mask for acting.
        int write=0;
        for(int i=0;i<notes.Count;){
            var n=notes[i++];
            // Only 3- and 4-key chords change. An adjacent pair remains two notes.
            if(n.mask==7||n.mask==11||n.mask==13||n.mask==14||n.mask==15){
                while(i<notes.Count&&notes[i].time==n.time&&notes[i].lane==n.lane+n.width){
                    n.width++;
                    n.end=Math.Max(n.end,notes[i++].end);
                }
            }
            notes[write++]=n;
        }
        notes.RemoveRange(write,notes.Count-write);

        // Reserve a thumb for a hold. Release before another hold, a pair, or a
        // retrigger anywhere inside its footprint. Keep releases on the beat grid.
        for(int i=0;i<notes.Count;i++){
            var n=notes[i];
            if(n.end<=n.time)continue;
            for(int j=i+1;j<notes.Count&&notes[j].time<n.end+2*Step;j++){
                var next=notes[j];
                if(next.time==n.time)continue;
                bool pair=j+1<notes.Count&&notes[j+1].time==next.time;
                bool sharesLane=(n.Lanes&next.Lanes)!=0;
                if(sharesLane||next.time<=n.end&&(pair||next.end>next.time)){
                    n.end=Math.Min(n.end,next.time-2*Step);
                    if(n.end-n.time<3*Step-.001f)n.end=n.time;
                    break;
                }
            }
        }
        return notes;
    }
    List<RagNote> Entertainer(int level)
    {
        var chart=new List<RagNote>();
        int[] free=new int[4];
        int[] pairs={3,12,5,10,9,6},triples={7,14,11,13};
        int last=-20,accent=0,triple=0,previous=-1;
        for(int i=0;i<Melody.Count;i++){
            var k=Melody[i];
            int tick=k.tick;
            bool final=i==Melody.Count-1;
            if(!final&&tick-last<(level==0?3:level==1?2:1))continue;
            if(!final&&Melody[Melody.Count-1].tick-tick<3)continue;
            int lane=Math.Max(0,Math.Min(3,(k.pitch-62)/6));
            if(lane==previous)lane=(lane+(i%2==0?1:3))%4;
            int mask=1<<lane;
            if(level>0&&(k.length>=3||tick%16==0)){
                accent++;
                if(final||accent%16==0)mask=15;
                else if(accent%(level==1?7:4)==0)mask=triples[triple++%4];
                else if(level==2||accent%2==0)mask=pairs[(accent/(level==1?2:1)-1)%6];
            }
            if(final&&level>0)mask=15;
            int available=0;
            for(int j=0;j<4;j++)if(free[j]<=tick)available|=1<<j;
            mask&=available;
            if(mask==0)mask=available&-available;
            if(mask==0)continue;
            int tail=Math.Min(tick+k.length,Melody[Melody.Count-1].tick-2);
            bool hold=!final&&mask!=15&&tail-tick>=3;
            for(int j=0;j<4;j++){
                if((mask&(1<<j))==0)continue;
                float at=At(tick);
                chart.Add(new RagNote{time=at,end=hold?At(tail):at,lane=j,mask=mask});
                free[j]=(hold?tail:tick)+2;
                previous=j;
                hold=false;
            }
            last=tick;
        }
        return chart;
    }
}

public sealed class RagNote
{
    public float time,end;
    public int lane,mask,width=1;
    public int Lanes=>((1<<width)-1)<<lane;
    public float Center=>lane+(width-1)*.5f;
    public bool Contains(int key)=>key>=lane&&key<lane+width;
    internal int contact=-1;
    public enum State { Waiting,Holding,Hit,Miss }
    public State state;
    internal bool perfect,early;
    internal int offset;
}

public enum RagGrade { None,Hold,Perfect,Good,Miss }

public struct RagHit
{
    public RagGrade grade;
    public float at;
    public int lane,keys,offset;
    public bool early,tail;
}

public sealed class RagRound
{
    public readonly List<RagNote> Notes;
    readonly RagNote[] held=new RagNote[4];
    public int First {get;private set;}
    public int Combo,Best,Perfect,Good,Miss,Reaction;
    public float ReactionAt=-5,ScoreAt=-5,ComboAt=-5;
    public int Gain {get;private set;}
    public float MilestoneAt {get;private set;}=-5;
    public readonly RagHit[] Hits=new RagHit[4];
    public event Action<RagHit> Judged;
    void Signal(RagNote n,RagGrade grade,float now,bool tail=false)
    {
        var hit=new RagHit{grade=grade,lane=n.contact<0?n.lane:n.contact,at=now,early=n.early,tail=tail,offset=n.offset};
        hit.keys=n.mask==n.Lanes?1:2;
        Hits[hit.lane]=hit;
        Judged?.Invoke(hit);
    }
    public int Score=>(int)Math.Round((Perfect+Good*.65)*1000000/Notes.Count);
    public int Resolved=>Perfect+Good+Miss;
    public readonly float Window,PerfectWindow;
    float group=-1,scoreGroup=-1;
    int chord;
    public RagRound(RagScore score,int level)
    {
        Window=level==0?.145f:level==1?.125f:.105f;
        PerfectWindow=level==0?.065f:level==1?.054f:.046f;
        Notes=score.Chart(level);
    }
    public bool Holding(int lane)=>held[lane]!=null;
    void Finish(RagNote n,bool ok,float now)
    {
        bool tail=n.state==RagNote.State.Holding;
        n.state=ok?RagNote.State.Hit:RagNote.State.Miss;
        ComboAt=now;
        if(!ok){Miss++;Combo=0;}
        else{
            int before=Score;
            Best=Math.Max(Best,++Combo);
            if(Combo%10==0)MilestoneAt=now;
            if(n.perfect)Perfect++;else Good++;
            float beat=tail?n.end:n.time;
            Gain=(beat==scoreGroup?Gain:0)+Score-before;
            scoreGroup=beat;
            ScoreAt=now;
        }
        Signal(n,!ok?RagGrade.Miss:n.perfect?RagGrade.Perfect:RagGrade.Good,now,tail);
    }
    int nextAuto;
    // Consume onsets in score order before expiry, even when a frame spans several notes.
    public void AutoPlay(float now)
    {
        while(nextAuto<Notes.Count&&Notes[nextAuto].time<=now){
            var note=Notes[nextAuto++];
            Press(note.lane,note.time);
        }
        Tick(now);
    }
    public void Tick(float now)
    {
        for(int i=0;i<4;i++)if(held[i]!=null&&now>=held[i].end)Release(i,now);
        for(int i=First;i<Notes.Count&&Notes[i].time<now-Window;i++)
            if(Notes[i].state==RagNote.State.Waiting)Finish(Notes[i],false,now);
        while(First<Notes.Count&&(Notes[First].state==RagNote.State.Hit||Notes[First].state==RagNote.State.Miss))First++;
    }
    public bool Press(int lane,float now)
    {
        if((uint)lane>=4)return false;
        Tick(now);
        if(held[lane]!=null)return false;
        int best=-1;
        float distance=float.PositiveInfinity;
        for(int i=First;i<Notes.Count&&Notes[i].time<=now+Window;i++){
            var n=Notes[i];
            if(!n.Contains(lane)||n.state!=RagNote.State.Waiting)continue;
            float error=Math.Abs(n.time-now);
            if(error<distance){distance=error;best=i;}
        }
        if(best<0)return false;
        for(int i=First;i<best;i++){
            var older=Notes[i];
            if(older.Contains(lane)&&older.state==RagNote.State.Waiting)Finish(older,false,now);
        }
        {
            var n=Notes[best];
            n.early=now<n.time;
            n.offset=(int)Math.Round(1000*distance);
            n.perfect=distance<=PerfectWindow;
            if(group!=n.time){group=n.time;chord=0;}
            n.contact=lane;
            chord|=n.Lanes;
            Reaction=chord;ReactionAt=now;
            if(n.end>n.time){
                held[lane]=n;n.state=RagNote.State.Holding;
                Signal(n,RagGrade.Hold,now);
            }else Finish(n,true,now);
            return true;
        }
    }
    public void Release(int lane,float now)
    {
        if((uint)lane>=4||held[lane]==null)return;
        var n=held[lane];held[lane]=null;
        // A very short hold must never score from a tap in the late window.
        float grace=Math.Min(.095f,(n.end-n.time)*.25f);
        Finish(n,now>=n.end-grace,now);
    }
}
