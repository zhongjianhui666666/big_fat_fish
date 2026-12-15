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
    AudioSource danceBox;
    AudioClip spinMusic,finMusic;
    float scoreTime;
    internal bool PlayingFin=>MusicPlaying&&danceBox.clip==finMusic;
    internal bool MusicPlaying=>danceBox&&danceBox.isPlaying;
    void BindDanceBox()
    {
        danceBox=gameObject.AddComponent<AudioSource>();
        danceBox.playOnAwake=false;
        danceBox.volume=.52f;
        spinMusic=Resources.Load<AudioClip>("SpringBox");
        finMusic=Resources.Load<AudioClip>("GreenFins");
    }
    void SetDanceBox(Show id)
    {
        if(!danceBox)return;
        if(danceBox.clip)danceBox.Stop();
        danceBox.clip=id==Show.FinDance?finMusic:id==Show.SpinDance?spinMusic:null;
        if(!danceBox.clip)return;
        scoreTime=0;
        danceBox.mute=Life.muted;
        danceBox.Play();
#if UNITY_STANDALONE_WIN
        if(!Life.muted)PreviewTone?.Invoke(danceBox.clip);
#endif
    }
    float DanceDelta()
    {
        float dt=Time.deltaTime;
        danceBox.mute=Life.muted;
        // During offline capture audio is mixed against rendered frames instead.
        if(Time.captureFramerate==0&&MusicPlaying){
            float error=danceBox.timeSamples/(float)danceBox.clip.frequency-scoreTime-dt;
            dt=Mathf.Max(0,dt+error*(Mathf.Abs(error)>.09f?1:.22f));
        }
        scoreTime+=dt;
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
        nextMove=Time.time+Random.Range(17f,23f)+(dance==Show.SpinDance?15:(PetShows.FinRounds-1)*PetShows.FinCycle);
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
        int section=(stage.Index-1)%3;
        float t=stage.Time+(spin?(stage.Index-1)*6*PetShows.SpringBeat:section==0?0:section==1?PetShows.FinCycle/2:PetShows.FinCycle*.75f);
        float remaining=(spin?48*PetShows.SpringBeat:PetShows.FinCycle)-t;
        danceWeight=Ramp(t,0,.22f)*Ramp(remaining,0,.24f);
        float beat=t/(spin?PetShows.SpringBeat:.41f);
        float wave=Mathf.Sin(beat*Mathf.PI);
        float hop=wave*wave;
        stepL=stepR=seat=0;
        if(spin){
            // The reference sits low just before the beat, then springs upright.
            float phase=Mathf.Repeat(beat,1);
            hop=Ramp(phase,.02f,.29f)-Ramp(phase,.52f,.86f);
            heading=180-60*beat;
            seat=danceWeight;
            stretch=seat*(hop-.5f)*.32f;
            bob=scale*seat*(-.087f+.052f*hop);
            bank=wave*4;
            pitch=(10-20*hop)*seat;
            headZ=-wave*6;
            stepL=stepR=seat*(hop*8-3);
            tailBeat=18*wave;
            sway=hop;
            return;
        }
        // Eight rocking steps, four back-facing tail flicks, four diagonal hits.
        sway=wave*danceWeight;
        back=Ramp(beat,7.45f,8.8f)-Ramp(beat,11.3f,12.55f);
        dab=Ramp(beat,11.6f,12.45f)*danceWeight;
        heading=180+184*back+360*Ramp(beat,11.3f,12.55f)-42*dab+9*sway;
        bank=16*sway-dab*10;
        headZ=-sway*4+dab*6;
        pitch=back*10-dab*9;
        pos.x-=scale*(.064f*sway-.035f*dab);
        bob=scale*(.011f*hop+.043f*back*hop);
        stepL=22*Mathf.Max(0,sway);stepR=22*Mathf.Max(0,-sway);
        tailBeat=28*sway;
    }
    Vector3 DanceHand(float side)
    {
        if(stage.Cue.motion==Motion.Swivel)return new Vector3(.158f,.235f+.076f*sway,.045f);
        var fin=new Vector3(.265f,.408f+.014f*side*sway,.018f);
        var hit=side>0?new Vector3(.205f,.492f+.097f*sway,.188f):
            new Vector3(.076f,.499f+.097f*sway,.236f);
        return Vector3.Lerp(fin,hit,dab);
    }
}
