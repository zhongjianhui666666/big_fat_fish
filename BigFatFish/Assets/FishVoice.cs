using System;
using UnityEngine;

public partial class FishRoom
{
    const string Pref="BigFatFish.Voice.v1";
    internal VoiceSettings Voice {get;private set;}
    AudioSource chatter;
    FishSpeech speech;
    int runStart,runEnd,until,beat,position;
    float runTime;
    string shown;
    int visible;
    bool voicePaused;
    internal bool Speaking=>speech!=null;
    internal string PreviewLine {get;private set;}
    internal Action WhenSpoken;
    internal const string Greeting="来啦！今天想跟我聊什么？";
    internal const string Thinking="嗯…";
    internal bool IsReading(string line)=>Speaking&&ReferenceEquals(speech.source,line);
    internal string Caption(string line)=>IsReading(line)?shown:line;
    internal void BindVoice(){
        chatter=gameObject.AddComponent<AudioSource>();
        chatter.playOnAwake=false;chatter.spatialBlend=0;chatter.priority=60;
        Voice=new VoiceSettings();
        if(!Checking&&PlayerPrefs.HasKey(Pref)){
            try{JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Pref),Voice);}
            catch(ArgumentException){Voice=new VoiceSettings();}
        }
        Voice.Clamp();
    }
    internal void SaveVoice(){
        if(Checking)return;
        PlayerPrefs.SetString(Pref,JsonUtility.ToJson(Voice));PlayerPrefs.Save();
    }
    internal void Defaults(){FinishVoice();Voice=new VoiceSettings();SaveVoice();}
    internal void PreviewVoice(){
        PreviewLine="真的？布丁是给我的！就一口……";
        Speak(PreviewLine);
    }
    void ReleaseClip(){
        if(!chatter||!chatter.clip)return;
        var old=chatter.clip;chatter.Stop();chatter.clip=null;Destroy(old);
    }
    internal void FinishVoice(bool complete=true){
        ReleaseClip();speech=null;shown=null;visible=0;
        var follow=WhenSpoken;WhenSpoken=null;
        if(complete)follow?.Invoke();
    }
    internal float Speak(string line){
        FinishVoice(false);
        if((hud!=null&&hud.Current==PetHud.Panel.Echo)||!chatter||!Voice.enabled||Voice.volume==0||Life.muted||string.IsNullOrWhiteSpace(line)||(AtGlass&&hud.Deep))return 0;
        var plan=new FishSpeech(line,Voice);
        if(plan.length==0)return 0;
        speech=plan;beat=-1;position=0;until=0;shown="…";
        PlayRun();
        return (float)plan.length/FishSpeech.Rate;
    }
    void PlayRun(){
        ReleaseClip();
        int first=until;
        runStart=first==0?0:speech.notes[first].sample;
        until=Math.Min(first+64,speech.notes.Count);
        runEnd=until==speech.notes.Count?speech.length:speech.notes[until].sample;
        var data=speech.Render(first,until,runStart,runEnd);
        var clip=AudioClip.Create("Fish chatter",data.Length,1,FishSpeech.Rate,false);
        clip.SetData(data,0);chatter.clip=clip;chatter.volume=Voice.volume*.01f;
        runTime=Time.time;chatter.Play();
#if UNITY_STANDALONE_WIN
        PreviewTone?.Invoke(clip);
#endif
    }
    void VoicePause(bool value){
        if(!chatter)return;
        voicePaused=value;
        if(value)chatter.Pause();else chatter.UnPause();
    }
    void VoiceTick(){
        if(!Speaking||voicePaused)return;
        if(Life.muted||!Voice.enabled||Voice.volume==0||(AtGlass&&hud.Deep)){FinishVoice();return;}
        chatter.volume=Voice.volume*.01f;
        float elapsed=Time.time-runTime;
        // Offline film capture runs on a fixed frame clock, independent of device playback.
        if(Time.captureFramerate>0)position=runStart+(int)(elapsed*FishSpeech.Rate);
        else if(chatter.isPlaying)position=runStart+chatter.timeSamples;
        else if(elapsed>.08f)position=runEnd;
        if(position>=runEnd){
            if(until==speech.notes.Count){FinishVoice();return;}
            PlayRun();position=runStart;
        }
        while(beat+1<until&&speech.notes[beat+1].sample<=position)beat++;
        if(beat<0)return;
        int end=speech.notes[beat].end;
        if(end!=visible){visible=end;shown=speech.source.Substring(0,end);}
    }
    bool VocalPose(out int shape,out float amount){
        shape=0;amount=0;
        if(hud!=null&&hud.Current==PetHud.Panel.Rhythm)return hud.MusicGame.Mouth(out shape,out amount);
        if(!Speaking)return false;
        if(beat>=0){
            var n=speech.notes[beat];shape=n.vowel;
            float phase=Mathf.Clamp01((position-n.sample)/(float)n.duration);
            amount=.95f*Mathf.Sin(phase*Mathf.PI);
        }
        return true;
    }
}
