using System.Collections.Generic;
using UnityEngine;
using static Motion;
using static Look;
using static Show;

// Immutable scores. A beat's channels start together and fade into the next pose.
public enum Show { None, Curious, Squint, Huffy, Pat, Purr, Tickled, Spin, Cross, Hide, Boo, Retort,
    Search, Raid, Alibi, Draw, Stretch, Nod, Hum, Hello, Proud, Laugh, Shock, Sulk, Refuse, Even, Think,
    Cheers, Gasp, Reconcile, Snack, Held, Land, Talking, Leap, HappyDance }
public enum Motion { Rest, Tilt, Fold, Wave, Shield, Shrug, Reach, Wobble, Bounce, Duck, Run, Vanish,
    Peek, Pounce, Sniff, Sneak, Bite, Stash, Sketch, Display, Yawn, Shimmy, Lift, Drop, Clap, Stamp, Spring }
public enum Look { Neutral, Wonder, Glare, Sleepy, Smile, Wink, Hurt, Shut, Chew, Talk }
public enum Item { Empty, Crumbs, Ribbon, Pad, Food }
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
    static Beat B(float s,Motion m,Look f=Neutral,string mark=null,Chime sound=Chime.Quiet,string line=null,float z=0,Item item=Item.Empty)
        =>new Beat(s,m,f,mark,sound,line,z,item);
    static readonly Dictionary<Show,Beat[]> scores=new Dictionary<Show,Beat[]>{
        {Curious,new[]{B(.26f,Shrug,Wonder,"?",Chime.Pop),B(1,Tilt,Wonder,"?",z:.044f)}},
        {Squint,new[]{B(.34f,Duck,Shut,null,Chime.Pop),B(.85f,Tilt,Wink,"?")}},
        {Huffy,new[]{B(.3f,Wobble,Hurt,"!",Chime.Low),B(1.1f,Fold,Glare,"…")}},
        {Pat,new[]{B(1.4f,Tilt,Smile,"♥",Chime.Chirp,z:.035f)}},
        {Purr,new[]{B(.83f,Shimmy,Sleepy,"♥",Chime.Bell),B(.85f,Reach,Smile,"♥")}},
        {Tickled,new[]{B(.35f,Duck,Wonder,"!",Chime.Pop),B(1.1f,Shield,Smile,"♪",Chime.Chirp)}},
        {Spin,new[]{B(.33f,Shrug,Wonder,"?",Chime.Pop),B(.83f,Wobble,Hurt,"…")}},
        {Cross,new[]{B(.35f,Fold,Glare,"!",Chime.Low),B(1.45f,Stamp,Glare,"!",Chime.Splash,"哼，头发都乱了！",.065f)}},
        {Hide,new[]{B(.84f,Run,Glare,null,Chime.Low),B(.64f,Vanish),B(3.6f,Peek,Wonder,"…",Chime.Pop),B(.96f,Pounce,Wink,"!",Chime.Bright)}},
        {Boo,new[]{B(2.15f,Vanish),B(.74f,Peek,Wink),B(.92f,Pounce,Wonder,"!",Chime.Splash,"哇！吓到你了吧？",.062f),B(.9f,Shimmy,Smile,"♪")}},
        {Retort,new[]{B(.26f,Peek,Glare,"!"),B(.94f,Pounce,Wink,"!",Chime.Splash,"换我戳你啦！",.115f),B(.73f,Reach,Smile,"★",Chime.Pop)}},
        {Search,new[]{B(1.3f,Sniff,Hurt,"…",Chime.Low),B(1.45f,Sneak,Wonder,"?",line:"我闻到鱼饼了。"),B(1.2f,Reach,Hurt,"…")}},
        {Raid,new[]{B(1.05f,Sneak,Wonder,null,Chime.Brush,item:Item.Crumbs),B(1.42f,Bite,Chew,null,Chime.Crunch,item:Item.Crumbs),
            B(.62f,Shrug,Wonder,"!",Chime.Pop,z:.095f,item:Item.Crumbs),B(1.22f,Wobble,Hurt,"!",Chime.Low,"咦？你怎么回来了……",.07f,Item.Crumbs),
            B(3.69f,Stash,Wink,"…",item:Item.Ribbon)}},
        {Alibi,new[]{B(.56f,Shield,Wonder,"!",Chime.Pop,z:.07f,item:Item.Ribbon),B(1.64f,Stash,Talk,"…",Chime.Low,"我在检查食品安全！",.05f,Item.Ribbon),B(.72f,Tilt,Wink)}},
        {Draw,new[]{B(.65f,Reach,Wonder,"♪",Chime.Pop,item:Item.Pad),B(3.32f,Sketch,Neutral,null,Chime.Brush,item:Item.Pad),
            B(.48f,Tilt,Wonder,"?",item:Item.Pad),B(2.25f,Motion.Display,Wink,"★",Chime.Bright,"猜猜我画的是谁？",.075f,Item.Pad)}},
        {Stretch,new[]{B(1.45f,Yawn,Shut,null,Chime.Low),B(1.25f,Wave,Sleepy,"♪")}},
        {Nod,new[]{B(1.2f,Duck,Sleepy,"Z"),B(.95f,Tilt,Shut,"Z"),B(.4f,Shrug,Wonder,"!",Chime.Pop)}},
        {Hum,new[]{B(1.25f,Shimmy,Sleepy,"♪",Chime.Bell),B(1.23f,Wave,Smile,"♪",Chime.Chirp)}},
        {Hello,new[]{B(1.52f,Wave,Wink,"♪",Chime.Bell)}},
        {Proud,new[]{B(.44f,Shrug,Wonder,"!"),B(1.16f,Bounce,Smile,"★",Chime.Bright,z:.07f),B(1.3f,Fold,Wink,"♪",line:"这局，勉强算我厉害吧！")}},
        {Laugh,new[]{B(1.27f,Shield,Smile,"♪",Chime.Chirp,"要不要我让你一步？"),B(1.3f,Shimmy,Wink,"★",Chime.Bright)}},
        {Shock,new[]{B(.75f,Shrug,Wonder,"!",Chime.Pop,z:.1f),B(1.63f,Stamp,Glare,"!",Chime.Low,"刚才是手滑！"),B(.84f,Fold,Hurt)}},
        {Sulk,new[]{B(.53f,Shield,Hurt,"!",Chime.Low),B(1.65f,Stamp,Glare,"!",Chime.Splash,"这盘不算！"),B(1.6f,Fold,Hurt,"…",line:"一份布丁就原谅你。")}},
        {Refuse,new[]{B(1.47f,Fold,Glare,"…",Chime.Low,"哼……再来一盘也行。")}},
        {Even,new[]{B(1.9f,Shrug,Wink,"?",Chime.Chirp,"居然打平了。")}},
        {Think,new[]{B(.89f,Tilt,Wonder,"…")}},
        {Cheers,new[]{B(.63f,Clap,Smile,"★",Chime.Chirp)}},
        {Gasp,new[]{B(.64f,Shrug,Wonder,"!",Chime.Pop)}},
        {Reconcile,new[]{B(.9f,Clap,Smile,"♥",Chime.Bright,"布丁！那就和好啦。"),B(1.08f,Wave,Wink,"♥")}},
        {Snack,new[]{B(.75f,Reach,Wonder,null,Chime.Pop,item:Item.Food),B(1.45f,Bite,Chew,null,Chime.Crunch,item:Item.Food),B(.25f,Rest,Smile,"♥")}},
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
