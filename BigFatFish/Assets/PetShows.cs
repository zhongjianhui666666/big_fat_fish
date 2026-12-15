using System.Collections.Generic;
using UnityEngine;
using static Motion;
using static Look;
using static Show;

// Immutable scores. A beat's channels start together and fade into the next pose.
public enum Show { None, Curious, Squint, Huffy, Pat, Purr, Tickled, Spin, Cross, Hide, Boo, Retort,
    Search, Raid, Alibi, Draw, Stretch, Nod, Hum, Hello, Proud, Laugh, Shock, Sulk, Refuse, Even, Think,
    Cheers, Gasp, Reconcile, Snack, Held, Land, Talking, Leap, HappyDance, Share, Gift, Bashful,
    FinDance, SpinDance, Crumb, Snooze, Bluff, Detective, Belly, Pep }
public enum Motion { Rest, Tilt, Fold, Wave, Shield, Shrug, Reach, Wobble, Bounce, Duck, Run, Vanish,
    Peek, Pounce, Sniff, Sneak, Bite, Stash, Sketch, Display, Yawn, Shimmy, Lift, Drop, Clap, Stamp, Spring, Gather, Cheek, Present, Nest, Beckon,
    Fins, Swivel, Rub }
public enum Look { Neutral, Wonder, Glare, Sleepy, Smile, Wink, Hurt, Shut, Chew, Talk, Warm, OpenSmile, Beam, Doubt, Pout, Focus, Mischief }
public enum Item { Empty, Crumbs, Ribbon, Pad, Food, Rice }
public enum Chime { Quiet, Pop, Chirp, Low, Bright, Splash, Crunch, Brush, Bell }

public readonly struct Beat
{
    public readonly float seconds,zoom;
    public readonly Motion motion;
    public readonly Look face;
    public readonly string line,mark;
    public readonly Chime sound;
    public readonly Item prop;
    public Beat(float seconds,Motion motion,Look face=Neutral,string mark=null,Chime sound=Chime.Quiet,
                string line=null,float zoom=0,Item prop=Item.Empty)
    {
        this.seconds=seconds;this.motion=motion;this.face=face;this.line=line;
        this.mark=mark;this.zoom=zoom;this.prop=prop;this.sound=sound;
    }
}
public static class PetShows
{
    public const float SpringBeat=60f/130;
    static Beat B(float s,Motion m,Look f=Neutral,string mark=null,Chime sound=Chime.Quiet,string line=null,float z=0,Item item=Item.Empty)
        =>new Beat(s,m,f,mark,sound,line,z,item);
    public const int FinRounds=3;
    public const float FinCycle=6.56f;
    static Beat[] FinRoutine()
    {
        var beats=new List<Beat>{B(.42f,Gather,Mischief,"♪")};
        for(int i=0;i<FinRounds;i++){
            beats.Add(B(FinCycle/2,Fins,Warm,z:.11f));
            beats.Add(B(FinCycle/4,Fins,Shut,z:.11f));
            beats.Add(B(FinCycle/4,Fins,Wink,z:.11f));
        }
        beats.Add(B(.72f,Fold,Mischief,"★"));
        return beats.ToArray();
    }
    static readonly Dictionary<Show,Beat[]> scores=new Dictionary<Show,Beat[]>{
        {FinDance,FinRoutine()},
        {SpinDance,new[]{B(2*SpringBeat,Duck,Focus,"♪"),
            B(6*SpringBeat,Swivel,Warm,z:.12f),B(6*SpringBeat,Swivel,Beam,z:.12f),
            B(6*SpringBeat,Swivel,OpenSmile,z:.12f),B(6*SpringBeat,Swivel,Smile,z:.12f),
            B(6*SpringBeat,Swivel,Warm,z:.12f),B(6*SpringBeat,Swivel,Beam,z:.12f),
            B(6*SpringBeat,Swivel,OpenSmile,z:.12f),B(6*SpringBeat,Swivel,Smile,z:.12f),
            B(SpringBeat,Wobble,Wonder,"?"),B(SpringBeat,Cheek,Wink)}},
        {Crumb,new[]{B(.91f,Sniff,Focus),B(.6f,Reach,Wonder,"!",Chime.Pop),B(.57f,Gather,Chew),
            B(.85f,Tilt,Doubt,"?"),B(.84f,Rub,Pout,"…",Chime.Low)}},
        {Snooze,new[]{B(.84f,Yawn,Sleepy),B(1.26f,Cheek,Shut,"Z"),B(.52f,Duck,Shut),
            B(.47f,Shrug,Wonder,"!",Chime.Pop),B(.96f,Fold,Mischief)}},
        {Bluff,new[]{B(1.14f,Fold,Pout,"…"),B(.64f,Cheek,Doubt),B(.35f,Tilt,Warm),
            B(.8f,Fold,Glare,"!",Chime.Low)}},
        {Detective,new[]{B(.74f,Tilt,Focus),B(.67f,Sniff,Doubt),B(.48f,Reach,Wonder,"?",Chime.Pop),
            B(.82f,Shield,Shut),B(.67f,Cheek,Wink,"♪")}},
        {Belly,new[]{B(1.72f,Rub,Shut),B(.54f,Shrug,Wonder,"!",Chime.Pop),B(1.06f,Cheek,Warm,"♥")}},
        {Pep,new[]{B(.62f,Shield,Focus),B(.8f,Shimmy,Mischief),B(.76f,Bounce,Beam,"★",Chime.Chirp),B(.85f,Wave,Wink)}},
        {Share,new[]{B(.48f,Cheek,Doubt,null,Chime.Pop),B(.65f,Nest,Focus,item:Item.Rice),
            B(.76f,Nest,Beam,null,Chime.Bell,z:.18f,item:Item.Rice),
            B(1.27f,Present,OpenSmile,null,Chime.Chirp,"给你留了最大的一口！",.36f,Item.Rice),
            B(1.8f,Present,Warm,z:.36f,item:Item.Rice),B(2.1f,Present,Doubt,"?",z:.36f,item:Item.Rice),
            B(1.36f,Nest,Pout,null,Chime.Low,"那我可要自己吃掉咯。",.15f,Item.Rice),
            B(.78f,Nest,Chew,null,Chime.Crunch,item:Item.Rice),B(.9f,Gather,Smile)}},
        {Gift,new[]{B(.44f,Present,Beam,null,Chime.Bell,z:.38f,item:Item.Rice),
            B(.34f,Gather,Warm,z:.31f),B(1.35f,Clap,Beam,"♥",Chime.Bright,"好吃吧！",.22f),
            B(1.05f,Cheek,Mischief,z:.13f)}},
        {Bashful,new[]{B(.36f,Duck,Focus),B(.89f,Cheek,Warm,z:.09f),B(1.04f,Gather,Smile,"♥",Chime.Bell,z:.15f)}},
        {Curious,new[]{B(.24f,Shrug,Wonder,null,Chime.Pop),B(.46f,Tilt,Doubt,"?",z:.09f),B(.83f,Cheek,Doubt,z:.12f)}},
        {Squint,new[]{B(.34f,Duck,Shut,null,Chime.Pop),B(.85f,Tilt,Wink,"?")}},
        {Huffy,new[]{B(.25f,Wobble,Wonder,"!",Chime.Low),B(.4f,Cheek,Pout,z:.09f),B(.92f,Fold,Pout,"…",z:.12f)}},
        {Pat,new[]{B(.18f,Gather,Warm,z:.08f),B(.92f,Tilt,Smile,"♥",Chime.Chirp,z:.15f),B(.3f,Gather,Warm,z:.09f)}},
        {Purr,new[]{B(.58f,Cheek,Mischief,null,Chime.Bell,z:.09f),B(1.25f,Gather,Beam,"♥",z:.18f)}},
        {Tickled,new[]{B(.35f,Duck,Wonder,"!",Chime.Pop),B(1.1f,Shield,Beam,"♪",Chime.Chirp,z:.12f)}},
        {Spin,new[]{B(.33f,Shrug,Wonder,"?",Chime.Pop),B(.83f,Wobble,Hurt,"…")}},
        {Cross,new[]{B(.35f,Fold,Glare,"!",Chime.Low),B(1.45f,Stamp,Glare,"!",Chime.Splash,"哼，头发都乱了！",.065f)}},
        {Hide,new[]{B(.84f,Run,Glare,null,Chime.Low),B(.64f,Vanish),B(3.6f,Peek,Wonder,"…",Chime.Pop),B(.96f,Pounce,Wink,"!",Chime.Bright)}},
        {Boo,new[]{B(2.15f,Vanish),B(.74f,Peek,Wink),B(.92f,Pounce,Wonder,"!",Chime.Splash,"哇！吓到你了吧？",.062f),B(.9f,Shimmy,Smile,"♪")}},
        {Retort,new[]{B(.26f,Peek,Glare,"!"),B(.94f,Pounce,Wink,"!",Chime.Splash,"换我戳你啦！",.115f),B(.73f,Reach,Beam,"★",Chime.Pop,z:.13f)}},
        {Search,new[]{B(1.3f,Sniff,Hurt,"…",Chime.Low),B(1.45f,Sneak,Wonder,"?",line:"我闻到鱼饼了。"),B(1.2f,Reach,Hurt,"…")}},
        {Raid,new[]{B(1.05f,Sneak,Wonder,null,Chime.Brush,item:Item.Crumbs),B(1.42f,Bite,Chew,null,Chime.Crunch,item:Item.Crumbs),
            B(.62f,Shrug,Wonder,"!",Chime.Pop,z:.095f,item:Item.Crumbs),B(1.22f,Wobble,Hurt,"!",Chime.Low,"咦？你怎么回来了……",.07f,Item.Crumbs),
            B(3.69f,Stash,Wink,"…",item:Item.Ribbon)}},
        {Alibi,new[]{B(.56f,Shield,Wonder,"!",Chime.Pop,z:.07f,item:Item.Ribbon),B(1.64f,Stash,Talk,"…",Chime.Low,"我在检查食品安全！",.05f,Item.Ribbon),B(.72f,Tilt,Wink)}},
        {Draw,new[]{B(.65f,Reach,Wonder,"♪",Chime.Pop,item:Item.Pad),B(3.32f,Sketch,Focus,null,Chime.Brush,item:Item.Pad),
            B(.48f,Tilt,Wonder,"?",item:Item.Pad),B(.85f,Motion.Display,OpenSmile,null,Chime.Bright,"猜猜我画的是谁？",.17f,Item.Pad),B(1.4f,Motion.Display,Mischief,"★",z:.19f,item:Item.Pad)}},
        {Stretch,new[]{B(1.45f,Yawn,Shut,null,Chime.Low),B(1.25f,Wave,Sleepy,"♪")}},
        {Nod,new[]{B(1.2f,Duck,Sleepy,"Z"),B(.95f,Tilt,Shut,"Z"),B(.4f,Shrug,Wonder,"!",Chime.Pop)}},
        {Hum,new[]{B(1.25f,Shimmy,Sleepy,"♪",Chime.Bell),B(1.23f,Wave,Smile,"♪",Chime.Chirp)}},
        {Hello,new[]{B(.43f,Tilt,Wonder),B(.68f,Beckon,OpenSmile,null,Chime.Chirp,z:.18f),B(.73f,Clap,Beam,null,Chime.Bell,z:.19f),B(.85f,Gather,Smile,z:.14f)}},
        {Proud,new[]{B(.44f,Shrug,Wonder,"!"),B(1.16f,Bounce,OpenSmile,"★",Chime.Bright,z:.07f),B(1.3f,Fold,Wink,"♪",line:"这局，勉强算我厉害吧！")}},
        {Laugh,new[]{B(1.27f,Shield,Beam,"♪",Chime.Chirp,"要不要我让你一步？"),B(1.3f,Shimmy,Wink,"★",Chime.Bright)}},
        {Shock,new[]{B(.75f,Shrug,Wonder,"!",Chime.Pop,z:.1f),B(1.63f,Stamp,Glare,"!",Chime.Low,"刚才是手滑！"),B(.84f,Fold,Hurt)}},
        {Sulk,new[]{B(.53f,Shield,Hurt,"!",Chime.Low),B(1.65f,Stamp,Glare,"!",Chime.Splash,"这盘不算！"),B(1.6f,Fold,Hurt,"…",line:"一份布丁就原谅你。")}},
        {Refuse,new[]{B(1.47f,Fold,Glare,"…",Chime.Low,"哼……再来一盘也行。")}},
        {Even,new[]{B(1.9f,Shrug,Wink,"?",Chime.Chirp,"居然打平了。")}},
        {Think,new[]{B(.28f,Tilt,Focus),B(.61f,Cheek,Doubt,"…")}},
        {Cheers,new[]{B(.63f,Clap,OpenSmile,"★",Chime.Chirp)}},
        {Gasp,new[]{B(.64f,Shrug,Wonder,"!",Chime.Pop)}},
        {Reconcile,new[]{B(.9f,Clap,Beam,"♥",Chime.Bright,"布丁！那就和好啦。"),B(1.08f,Wave,Wink,"♥")}},
        {Snack,new[]{B(.39f,Reach,Focus,null,Chime.Pop,item:Item.Food),B(.39f,Reach,OpenSmile,z:.13f,item:Item.Food),B(1.23f,Bite,Chew,null,Chime.Crunch,z:.16f,item:Item.Food),B(.44f,Gather,Smile,"♥",z:.12f)}},
        {Held,new[]{B(60,Lift,Wonder,"!",Chime.Pop)}},
        {Land,new[]{B(.36f,Drop,Shut,null,Chime.Splash),B(.84f,Tilt,Hurt,"?",line:"我又不是气球！")}},
        {Talking,new[]{B(1.96f,Tilt,Talk)}},
        {Leap,new[]{B(2,Spring,Smile,"★",Chime.Bright)}},
        {HappyDance,new[]{B(.68f,Clap,Wink,"♪",Chime.Bell),B(1.2f,Bounce,Smile,"★",Chime.Bright)}}};
    public static Beat[] For(Show id)=>scores[id];
}

// A short reaction can suspend a routine. New destinations discard both tracks.
public sealed class ShowClock
{
    public Show Id {get;private set;}
    public int Index {get;private set;}
    public float Time {get;private set;}
    public bool Active=>Id!=None;
    public Beat Cue=>Active?PetShows.For(Id)[Index]:default;
    public float Phase=>Active?Mathf.Clamp01(Time/Cue.seconds):0;
    public Show Suspended {get;private set;}
    int resumeIndex;
    float resumeTime;
    public event System.Action<Beat> Enter;
    public void Stop(){Id=Suspended=None;Time=0;Index=0;}
    public void Start(Show id,bool interrupt=false)
    {
        if(!interrupt)Stop();
        else if(Id==Draw||Id==Hum||Id==Stretch||Id==Search)
        {Suspended=Id;resumeTime=Time;resumeIndex=Index;}
        Id=id;Index=0;Time=0;
        Enter?.Invoke(Cue);
    }
    public Show Tick(float dt)
    {
        if(!Active)return None;
        Time+=dt;
        while(Time>=Cue.seconds){
            Time-=Cue.seconds;
            if(++Index<PetShows.For(Id).Length){Enter?.Invoke(Cue);continue;}
            var done=Id;
            if(Suspended==None)Stop();
            else {Id=Suspended;Index=resumeIndex;Time=resumeTime;Suspended=None;}
            return done;
        }
        return None;
    }
}
