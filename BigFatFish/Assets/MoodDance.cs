using UnityEngine;

public partial class FishRoom
{
    Transform thighL,thighR,hemL,hemR,apron,kneeL,kneeR;
    readonly Transform[] extended=new Transform[4];
    readonly Vector3[] originalLengths=new Vector3[4];
    int extendedCount;
    // A little cartoon reach keeps the near sleeve in front of the oversized hair.
    void Extend(Transform joint,float reach)
    {
        if(!joint||reach<=0)return;
        extended[extendedCount]=joint;
        originalLengths[extendedCount++]=joint.localPosition;
        joint.localPosition*=1+reach;
    }
    float danceWeight,seat,stepL,stepR,tailBeat,sway,dab,back;
    float punch,musicTime;
    AudioSource music;
    AudioClip finScore,spinScore;
    internal bool Scored=>music&&music.clip;
    void BindDanceMusic()
    {
        music=gameObject.AddComponent<AudioSource>();
        music.playOnAwake=false;
        music.volume=.72f;
        finScore=Resources.Load<AudioClip>("FinBox");
        spinScore=Resources.Load<AudioClip>("BubbleWaltz");
    }
    void ScoreDance(Show id)
    {
        if(!music)return;
        if(music.clip)music.Stop();
        music.clip=id==Show.FinDance?finScore:id==Show.SpinDance?spinScore:null;
        musicTime=0;
        if(!music.clip)return;
        music.mute=Life.muted;
        music.Play();
#if UNITY_STANDALONE_WIN
        if(!Life.muted)PreviewTone?.Invoke(music.clip);
#endif
    }
    float MusicDelta()
    {
        float dt=Time.deltaTime;
        if(Scored){
            music.mute=Life.muted;
            // Rendered captures mix on a fixed clock. Live performances follow the audio.
            if(Time.captureFramerate==0&&music.isPlaying){
                float error=music.timeSamples/(float)music.clip.frequency-musicTime-dt;
                dt=Mathf.Max(0,dt+error*(Mathf.Abs(error)>.08f?1:.2f));
            }
        }
        musicTime+=dt;
        return dt;
    }
    float stretch;
    Show lastDance;
    float moodReady,danceReady;

    // The mood badge is a rehearsal shortcut. It never changes the pet's stats.
    public void RequestDance()
    {
        if(Activity!="Idle"||InStudio||Life.caught||pending||
            (stage.Active&&Performance!=Show.FinDance&&Performance!=Show.SpinDance))return;
        StartDance(lastDance==Show.FinDance?Show.SpinDance:lastDance==Show.SpinDance?
            Show.FinDance:Life.Feeling=="超开心"?Show.SpinDance:Show.FinDance);
    }
    void StartDance(Show dance)
    {
        lastDance=dance;
        Perform(dance);
        danceReady=Time.time+55;
        moodReady=Time.time+24;
        nextMove=Time.time+Random.Range(21f,27f);
    }
    internal bool TryMoodIdle()
    {
        string mood=Life.energy<30?"犯困":Life.fullness<25?"肚子饿":Life.Feeling;
        Show id;
        switch(mood){
            case "得意":id=Show.FinDance;break;
            case "超开心":id=Show.SpinDance;break;
            case "开心":id=Show.Bashful;break;
            case "满足":id=Show.Belly;break;
            case "犯困":id=Show.Snooze;break;
            case "不满":case "生闷气":case "气鼓鼓":id=Show.Bluff;break;
            case "肚子饿":id=Show.Crumb;break;
            case "精神":id=Show.Pep;break;
            case "心虚":case "好奇":id=Show.Detective;break;
            default:return false;
        }
        if(id==Show.FinDance||id==Show.SpinDance){
            if(Time.time<danceReady&&id==lastDance)return false;
            StartDance(id);
        }else{
            if(Time.time<moodReady||Life.lastRoutine==id.ToString())return false;
            Perform(id);
            moodReady=Time.time+32;
        }
        Life.lastRoutine=id.ToString();
        Save();
        return true;
    }

    static float Ramp(float t,float from,float to)=>Mathf.SmoothStep(0,1,(t-from)/(to-from));
    // Keep the dance phase continuous across the expression changes in PetShows.
    void DanceStep(ref Vector3 pos,ref float heading,ref float headZ,ref float pitch,
                   ref float bank,ref float bob,float scale)
    {
        bool spin=stage.Cue.motion==Motion.Swivel;
        float unit=spin?PetShows.SpinBeat:PetShows.FinBeat;
        float t=Mathf.Max(0,musicTime-unit);
        float remaining=(spin?24:32)*unit-t;
        danceWeight=Ramp(t,0,.22f)*Ramp(remaining,0,.24f);
        float beat=t/unit;
        float wave=Mathf.Sin(beat*Mathf.PI);
        float hop=wave*wave;
        stepL=stepR=seat=0;
        if(spin){
            float rev=beat/8;
            heading=180-360*rev;
            seat=danceWeight;
            stretch=seat*(hop-.5f)*.3f;
            bob=scale*seat*(-.087f+.052f*hop);
            bank=wave*4;
            pitch=(7-18*hop)*seat;
            headZ=-wave*6;
            stepL=stepR=seat*(hop*8-3);
            tailBeat=18*wave;
            sway=hop;
            return;
        }
        // Eight rocking steps, four back-facing tail flicks, four diagonal hits.
        float q=beat%16;
        float pivot=Ramp(q,7.65f,8.16f),cross=Ramp(q,11.53f,12.22f),finish=Ramp(q,15.64f,16);
        back=pivot-cross;
        dab=cross-finish;
        float front=1-back-dab;
        // Hold each accent briefly before transferring weight to the opposite foot.
        sway=Mathf.SmoothStep(-1,1,.5f+.65f*Mathf.Sin((q-.29f)*Mathf.PI))*danceWeight;
        float snap=Mathf.SmoothStep(0,1,.5f+.72f*Mathf.Cos((q-.16f)*Mathf.PI));
        punch=snap*dab;
        heading=180+153*pivot+140*cross+67*finish+front*9*sway-10*punch;
        bank=front*16*sway+back*(6-6*sway)-dab*9-8*punch;
        headZ=front*2*sway+dab*6;
        pitch=back*11-dab*6+front*6;
        pos.x+=scale*(front*.03f*sway+.032f*dab+.022f*back*sway);
        bob=scale*(.015f*(1-sway*sway)*front+.034f*back*snap+.022f*punch);
        stepL=front*40*Mathf.Max(0,sway);stepR=front*40*Mathf.Max(0,-sway);
        tailBeat=front*36*sway+back*(-52+45*snap)-dab*29;
    }
    Vector3 DanceHand(float side)
    {
        if(stage.Cue.motion==Motion.Swivel)return new Vector3(.158f,.235f+.076f*sway,.045f);
        var fin=new Vector3(.263f,.405f+.027f*side*sway,.044f);
        var hit=side>0?new Vector3(.159f,.298f,-.048f):
            new Vector3(.097f,.315f+.378f*punch,.224f);
        return Vector3.Lerp(Vector3.Lerp(fin,new Vector3(.16f,.29f,.07f),back),hit,dab);
    }
}
