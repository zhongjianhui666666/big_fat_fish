using UnityEngine;
using static Show;

public sealed partial class PetHud
{
    internal void DeskPanel(Vector2? screen)
    {
        var safe=Screen.safeArea;
        unit=room.DeskUnit;ox=safe.center.x-210*unit;oy=Screen.height-safe.yMax;
        h=safe.height/unit;w=420;
        bool draw=!screen.HasValue;
        Vector2 p=screen.GetValueOrDefault();p.y=Screen.height-p.y;
        bool Key(string title,float x,float y,float width,float height,bool active=false,string tint="EBF1FE")
        {
            if(!draw)return R(x,y,width,height).Contains(p);
            Box(x,y,width,height,active?"4168C5":tint,10);
            Text(title,x,y,width,height,13,active?"FFFFFF":Ink,true);
            return false;
        }
        float top=h-193;
        var sample=room.Selection;
        if(draw){
            Emote();
            Card(9,8,402,48,16);
            Icon(11,33,32,28);
            Text("动画测试台",53,11,113,22,15,Ink,true,TextAnchor.MiddleLeft);
            Text("独立预览  ·  不写入存档",53,31,160,18,10,Muted,false,TextAnchor.MiddleLeft);
            Card(9,top,402,185,18);
            Text(sample.title,24,top+4,84,24,15,Ink,true,TextAnchor.MiddleLeft);
            Text(room.DeskEnded?"播放完毕":room.DeskDetail,108,top+5,168,23,11,Muted,false,TextAnchor.MiddleLeft);
            Text($"{room.DeskTime:0.0} / {sample.length:0.0} s",278,top+4,116,24,12,Muted,true,TextAnchor.MiddleRight);
            Box(23,top+29,374,4,"DEE7F9",2);
            Box(23,top+29,374*room.DeskTime/sample.length,4,Teal,2);
            if(Time.time<room.MessageEnd) {
                Box(47,top-32,326,26,"293861DD",13);
                Text(room.Caption(room.Message),47,top-32,326,26,12,"FFFFFF");
            }
        }
        if(Key(room.Life.muted?"静音":"有声",236,16,69,32,!room.Life.muted)){
            room.Life.muted=!room.Life.muted;room.DeskMute();return;
        }
        if(Key("退出",314,16,82,32,false,"FCE6DE")){room.DeskExit();return;}
        float row=top+40;
        if(Key("重播",22,row,76,32)){room.DeskReplay();return;}
        if(Key(room.DeskEnded?"播放":room.DeskPaused?"继续":"暂停",104,row,81,32,true)){room.DeskToggle();return;}
        if(Key(room.DeskLoop?"循环":"单次",191,row,79,32,room.DeskLoop)){
            room.DeskLoop=!room.DeskLoop;
            if(room.DeskLoop&&room.DeskEnded)room.DeskReplay();
            return;
        }
        for(int i=0;i<3;i++){
            float speed=i==0?.5f:i;
            if(Key(speed+"×",276+41*i,row,39,32,room.Rate==speed)){room.DeskRate(speed);return;}
        }
        for(int i=0;i<FishRoom.Categories.Length;i++){
            float x=21+54*i;
            if(Key(FishRoom.Categories[i],x,top+78,52,28,room.DeskGroup==i,"F7F4EA")){
                room.DeskGroup=i;return;
            }
        }
        var list=FishRoom.Samples[room.DeskGroup];
        for(int i=0;i<list.Length;i++){
            if(Key(list[i].title,22+95*(i%4),top+111+35*(i/4),90,31,room.Selected(i),"E1F3F3")){
                room.DeskPlay(i);return;
            }
        }
    }
}

public partial class FishRoom
{
    internal readonly struct Sample
    {
        internal readonly string title,activity;
        internal readonly Show show;
        internal readonly float length;
        internal Sample(string title,Show show,string activity="Idle",float seconds=0)
        {
            this.title=title;this.show=show;this.activity=activity;
            if(seconds==0)foreach(var beat in PetShows.For(show))seconds+=beat.seconds;
            length=seconds;
        }
    }
    static Sample Clip(string title,string activity,float seconds)=>new Sample(title,None,activity,seconds);
    internal static readonly string[] Categories={"舞台","触摸","日常","美食","对局","彩蛋","基础"};
    internal static readonly Sample[][] Samples={
        new[]{new Sample("摆尾舞",FinDance),new Sample("弹弹舞",SpinDance),new Sample("开心跳",HappyDance),new Sample("哼小曲",Hum),
            new Sample("打招呼",Hello),new Sample("热身",Pep),new Sample("雀跃",Leap),new Sample("害羞",Bashful)},
        new[]{new Sample("好奇",Curious),new Sample("眨眼",Squint),new Sample("不满",Huffy),new Sample("摸摸头",Pat),
            new Sample("撒娇",Purr),new Sample("怕痒",Tickled),new Sample("晕乎乎",Spin),new Sample("气鼓鼓",Cross)},
        new[]{new Sample("画鲸鱼",Draw),new Sample("伸懒腰",Stretch),new Sample("打瞌睡",Nod),new Sample("惊醒",Snooze),
            new Sample("装冷淡",Bluff),new Sample("小侦探",Detective),new Sample("说话",Talking),Clip("读书","Read",5)},
        new[]{new Sample("一起吃",Share),new Sample("接过饭",Gift),new Sample("吃鱼饼",Snack,"Eat"),new Sample("偷吃",Raid,"Caught"),
            new Sample("狡辩",Alibi),new Sample("找零食",Search),new Sample("空气点心",Crumb),new Sample("揉肚子",Belly)},
        new[]{new Sample("思考",Think),new Sample("得意",Proud),new Sample("偷笑",Laugh),new Sample("震惊",Shock),
            new Sample("输急了",Sulk),new Sample("耍赖",Refuse),new Sample("平局",Even),new Sample("和好",Reconcile)},
        new[]{new Sample("躲起来",Hide),new Sample("突然出现",Boo),new Sample("反击",Retort),new Sample("被拎起",Held,"Idle",3),
            new Sample("落地",Land),new Sample("惊叹",Gasp),new Sample("提前庆祝",Cheers),new Sample("吃布丁",Snack,"Eat")},
        new[]{Clip("待机","Idle",5),Clip("走路","Walk",2),Clip("跳跃","Jump",2),Clip("跺脚","Stomp",5),
            Clip("睡觉","Sleep",5),Clip("玩电脑","Game",5)}
    };
    PetLife realLife;
    bool standaloneDesk,resumeNap,deskEnded;
    float savedScale,deskSeconds,rate=1;
    int deskSlot,activeGroup;
    internal int DeskGroup;
    internal bool DeskOpen=>realLife!=null;
    internal bool DeskPaused {get;private set;}
    internal bool DeskLoop;
    internal Sample Selection=>Samples[activeGroup][deskSlot];
    internal bool Selected(int i)=>activeGroup==DeskGroup&&deskSlot==i;
    internal float DeskTime=>Mathf.Min(deskSeconds,Selection.length);
    internal float Rate=>rate;
    internal bool DeskEnded=>deskEnded;
    internal string DeskDetail=>stage.Active?$"{stage.Cue.motion}  /  {stage.Cue.face}":Activity;
    internal void OpenDesk()
    {
        if(DeskOpen)return;
        if(PlayingTogether||Waiting||hud.Current==PetHud.Panel.Board){
            Say("先结束当前对局或等待回复哦。");return;
        }
        if(InStudio)ShowStudio(false);
        hud.Close();Echo.Stop();Release(Vector2.zero,true);
        resumeNap=Activity=="Sleep"||Activity=="Climb";
        savedScale=Time.timeScale;
        realLife=Life;
        Life=new PetLife{clock=PetLife.Now,muted=realLife.muted,night=realLife.night};
        actor.keepAnimatorStateOnDisable=true;
        DeskGroup=activeGroup;
        DeskPlay(deskSlot);
    }
    internal void DeskPlay(int slot)
    {
        DeskPause(false);
        RestoreAccents();RemoveOffset();
        activeGroup=DeskGroup;deskSlot=slot;
        var sample=Selection;
        deskSeconds=0;deskEnded=false;
        FinishVoice(false);speaker.Stop();MessageEnd=0;zoom=0;reconcile=false;
        dessert=sample.title=="吃布丁";
        dragPoint=Home+Vector3.up*.31f;dropHeight=.34f;dragRoll=0;
        actor.transform.position=Home;
        actor.transform.rotation=Quaternion.Euler(0,188,0);
        actor.Play("Idle",0,0);
        Play(sample.activity,sample.length);
        if(sample.show!=None&&!stage.Active)Perform(sample.show);
        if(sample.show==Talking)Say("今天也要给我留一点布丁哦！",sample.length);
        if(sample.activity=="Game")Room.prize.gameObject.SetActive(false);
        DeskRate(rate);
    }
    internal void DeskReplay(int offset=0)
    {
        DeskGroup=activeGroup;
        int n=Samples[DeskGroup].Length;
        DeskPlay((deskSlot+n+offset)%n);
    }
    internal void DeskRate(float value)
    {
        rate=value;
        chatter.pitch=speaker.pitch=danceBox.pitch=value;
        if(!DeskPaused)Time.timeScale=rate;
    }
    internal void DeskMute(){speaker.mute=danceBox.mute=Life.muted;}
    internal void DeskPause(bool pause)
    {
        if(pause==DeskPaused)return;
        VoicePause(pause);DeskPaused=pause;actor.enabled=!pause;
        Time.timeScale=pause?0:rate;
        if(pause){speaker.Pause();danceBox.Pause();}
        else{RestoreAccents();speaker.UnPause();danceBox.UnPause();}
    }
    internal void DeskExit()
    {
        if(standaloneDesk){Application.Quit();return;}
        DeskPause(false);DeskRate(1);Time.timeScale=savedScale;
        RestoreAccents();RemoveOffset();FinishVoice(false);speaker.Stop();
        Life=realLife;realLife=null;speaker.mute=false;
        MessageEnd=0;zoom=0;dessert=false;menuPress=false;
        actor.transform.position=resumeNap?Feet:Home;
        Play(resumeNap?"Sleep":"Idle",resumeNap?12:0);
        if(Life.caught)Catch();
        Lighting();FitScreen();
    }
    void OnDestroy(){Room?.ReleaseDecor();ReleaseClip();if(DeskOpen)Time.timeScale=savedScale;}
    void DeskUpdate()
    {
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F2)){DeskExit();return;}
        if(Input.GetKeyDown(KeyCode.Space))DeskToggle();
        if(Input.GetKeyDown(KeyCode.R))DeskReplay();
        if(Input.GetKeyDown(KeyCode.LeftArrow))DeskReplay(-1);
        if(Input.GetKeyDown(KeyCode.RightArrow))DeskReplay(1);
        if(Input.touchCount>0){
            var touch=Input.GetTouch(0);
            if(touch.phase==TouchPhase.Began)hud.DeskPanel(touch.position);
        }else if(Input.GetMouseButtonDown(0))hud.DeskPanel(Input.mousePosition);
        if(!DeskOpen||DeskPaused)return;
        RestoreAccents();RemoveOffset();FitScreen();
        var sample=Selection;
        float dt=danceBox.clip?DanceDelta():Time.deltaTime;
        deskSeconds+=dt;elapsed+=dt;
        if(stage.Active)stage.Tick(dt);
        if(!deskEnded&&deskSeconds>=sample.length){
            if(DeskLoop)DeskReplay();
            else{deskEnded=true;FinishVoice(false);Play("Idle",0);actor.transform.position=Home;MessageEnd=0;}
        }
        float heading=188,roll=0,scale=baseScale,air=0;
        if(Activity=="Walk"){heading=128;actor.transform.position=Home+Vector3.right*(Progress-.5f)*.86f;}
        if(Activity=="Sleep"){actor.transform.position=Home+Vector3.up*.19f;roll=76;}
        if(Activity=="Jump")air=Mathf.Clamp01(1-Mathf.Pow((elapsed*24-22)/8,2));
        if(Activity=="Read")Room.book.position=PetPosition+scale*new Vector3(0,.32f,-.15f);
        if(Activity=="Game"){
            heading=25;actor.transform.position=StudySpot;
            Room.fish.localPosition=new Vector3(.605f+.134f*Mathf.Sin(elapsed*3),.734f+.04f*Mathf.Cos(elapsed*7),1.13f);
        }
        PoseStage(ref heading,ref roll,ref scale,ref air);
        actor.transform.localScale=stage.Cue.motion==Motion.Swivel?
            new Vector3(1-.42f*stretch,1+stretch,1-.42f*stretch)*scale:Vector3.one*scale;
        actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,
            Quaternion.Euler(0,0,roll)*Quaternion.Euler(0,heading,0),Time.deltaTime*370);
        SetShadow(air);
        // Frame the reference pose, keeping movement relative to the floor visible.
        var safe=Screen.safeArea;
        float space=Mathf.Max(1,safe.height-249*DeskUnit);
        View.orthographicSize=Mathf.Max(View.orthographicSize,baseScale*.577f*Screen.height/space);
        float center=safe.center.y+68.5f*DeskUnit;
        var focus=Home+Vector3.up*(baseScale*.464f);
        if(Activity=="Game")focus=StudySpot+Vector3.up*.49f;
        var axis=View.transform.up;
        float height=(center/Screen.height-.5f)*2*View.orthographicSize;
        View.transform.position+=axis*(Vector3.Dot(focus-View.transform.position,axis)-height);
    }
    internal float DeskUnit=>Mathf.Min(Screen.safeArea.width/420f,Screen.safeArea.height/525f);
    internal void DeskToggle(){if(deskEnded)DeskReplay();else DeskPause(!DeskPaused);}
}
