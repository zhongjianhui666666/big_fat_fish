using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Owned by the room. PetHud drives input and time once per frame, never from OnGUI.
public sealed class RagStage : MonoBehaviour
{
    public enum Mode { Setup,Loading,Playing,Paused,Result }
    public Mode State {get;private set;}
    public int Level=1,Bpm=72;
    public bool Excerpt;
    internal bool Calibrating;
    internal int OffsetMs {get;private set;}
    const string OffsetKey="BigFatFish.Rhythm.Offset";
    double clock;
    float position;
    internal readonly RagInput InputQueue=new RagInput();
    internal bool Diagnostics;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject touch;
    void BeginTouch()
    {
        if(AutoPlay)return;
        try{
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            touch=new AndroidJavaObject("com.bigfatfish.pet.RagTouch",activity);
        }catch(Exception e){Debug.LogWarning(e.Message);}
    }
    void EndTouch()
    {
        if(touch==null)return;
        try{touch.Call("close");}
        catch(Exception e){Debug.LogWarning(e.Message);}
        touch.Dispose();touch=null;
    }
    internal bool ReadTouch(out int[] batch)
    {
        batch=null;
        if(touch==null)return false;
        try{
            batch=touch.Call<int[]>("drain");
            if(batch==null||batch.Length!=0)return true;
        }catch(Exception e){Debug.LogWarning(e.Message);}
        EndTouch();
        InputQueue.Add(-1,-1);
        return false;
    }
#endif
    internal void AdjustOffset(int value)
    {
        OffsetMs=Mathf.Clamp(value,-200,200);
        if(!room.Checking)PlayerPrefs.SetInt(OffsetKey,OffsetMs);
    }
    internal string PlayId;
    internal bool NewBest {get;private set;}
    internal bool AutoPlay;
    internal bool LibraryOpen {get;private set;}
    internal float Scroll,Velocity;
    internal int DragFinger=-1;
    internal Vector2 DragStart;
    internal float DragOrigin;
    internal bool Dragging;
    internal void StopScroll()
    {
        DragFinger=-1;
        Dragging=false;
        Velocity=0;
    }
    internal Texture2D Covers {get;private set;}
    internal void ShowLibrary()
    {
        ResetSong();
        LibraryOpen=true;
    }
    public int TrackIndex {get;private set;}
    public RagTrack Track=>RagTrack.All[TrackIndex];
    public void SelectTrack(int index)
    {
        if(State!=Mode.Setup)return;
        LibraryOpen=false;StopScroll();
        TrackIndex=(index+RagTrack.All.Length)%RagTrack.All.Length;
        Bpm=Track.Tempo;
        Error=null;
    }
    public RagRound Round {get;private set;}
    public RagScore Song {get;private set;}
    public float Now {get;private set;}
    public string Error {get;private set;}
    public readonly bool[] Down=new bool[4];
    static readonly KeyCode[] keys={KeyCode.D,KeyCode.F,KeyCode.J,KeyCode.K};
    AudioSource player,percussion;
    readonly AudioClip[] taps=new AudioClip[4];
    internal Texture2D NoteSkin {get;private set;}
    internal Texture2D Glow {get;private set;}
    void BuildGlow()
    {
        Glow=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<64;i++)for(int j=0;j<64;j++){
            float d=new Vector2(i-31.5f,j-31.5f).magnitude/31.5f;
            float a=Mathf.Clamp01(1-d);
            Glow.SetPixel(i,j,new Color(1,1,1,a*a));
        }
        Glow.Apply(false,true);
        // Reusable beveled keycap, tinted per lane. One upload when the piano opens.
        NoteSkin=new Texture2D(128,24,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int x=0;x<128;x++)for(int y=0;y<24;y++){
            float edge=new Vector2(Mathf.Max(0,Mathf.Abs(x-63.5f)-54),Mathf.Max(0,Mathf.Abs(y-11.5f)-2)).magnitude;
            float sheen=.86f+.12f*y/24f+.09f*Mathf.Sin((x-y)*.07f);
            float v=y<4?.62f:edge>8?.73f:y>14?1:sheen;
            NoteSkin.SetPixel(x,y,new Color(v,v,v,Mathf.Clamp01(10-edge)));
        }
        NoteSkin.Apply(false,true);
    }
    void BuildPercussion()
    {
        percussion=gameObject.AddComponent<AudioSource>();
        percussion.playOnAwake=false;
        percussion.spatialBlend=0;
        // A short wooden attack and two damped glass partials. Reuse all four clips.
        for(int i=0;i<taps.Length;i++){
            var data=RagAudio.Strike(i);
            taps[i]=AudioClip.Create("Key strike "+i,data.Length,1,44100,false);
            taps[i].SetData(data,0);
        }
    }
    void OnHit(RagHit hit)
    {
        if(!Live||room.Life.muted||hit.grade==RagGrade.Miss)return;
        int sound=hit.tail?3:hit.grade==RagGrade.Good?1:hit.grade==RagGrade.Hold?2:0;
        percussion.PlayOneShot(taps[sound],.68f/Mathf.Sqrt(hit.keys));
    }
    FishRoom room;
    CancellationTokenSource cancel;
    Task<float[]> rendering;
    bool vocal;
    int melody,piano;
    float resumeUntil;
    readonly float[] struck=new float[2],target=new float[2];
    Transform keyboard;
    Transform[] lights;
    public bool Visible=>keyboard&&keyboard.gameObject.activeSelf;
    public bool Live=>State==Mode.Playing;
    public float Beat=>Song==null?0:(Now-RagScore.Lead)/(4*Song.Step);
    public void Open(FishRoom owner)
    {
        room=owner;
        if(!player){
            player=gameObject.AddComponent<AudioSource>();
            player.playOnAwake=false;player.spatialBlend=0;player.volume=.85f;
            if(!room.Checking)OffsetMs=Mathf.Clamp(PlayerPrefs.GetInt(OffsetKey,0),-200,200);
            BuildPiano(room.surface);
            BuildPercussion();
            BuildGlow();
            Covers=Resources.Load<Texture2D>("Harbor/RagSketchbook");
        }
        keyboard.gameObject.SetActive(true);
        ShowLibrary();
    }
    void ReleaseAudio()
    {
        if(cancel!=null){cancel.Cancel();cancel.Dispose();cancel=null;}
        rendering=null;
        if(Round!=null)Round.Judged-=OnHit;
        if(percussion)percussion.Stop();
        if(player&&player.clip){
            player.Stop();
            var clip=player.clip;player.clip=null;Destroy(clip);
        }
    }
    public void ResetSong()
    {
        ReleaseAudio();ClearKeys();
        NewBest=false;Calibrating=false;LibraryOpen=false;StopScroll();State=Mode.Setup;Now=0;Round=null;Song=null;Error=null;
        melody=-1;piano=0;resumeUntil=-1;
        for(int i=0;i<2;i++){target[i]=.135f;struck[i]=-10;}
    }
    public void CloseGame()
    {
        ResetSong();
        if(keyboard)keyboard.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        ClearKeys();ReleaseAudio();
        if(Glow)Destroy(Glow);
        if(NoteSkin)Destroy(NoteSkin);
        foreach(var clip in taps)if(clip)Destroy(clip);
        if(!keyboard)return;
        foreach(var f in keyboard.GetComponentsInChildren<MeshFilter>(true))Destroy(f.sharedMesh);
        Destroy(keyboard.GetComponent<MeshRenderer>().sharedMaterial);
        Destroy(keyboard.gameObject);
    }
    void OnApplicationFocus(bool focus){if(!focus){StopScroll();PauseSong();}}
    public void StartSong()
    {
        if(LibraryOpen)return;
        ResetSong();
        try{
            var song=Track.Load(Bpm,Excerpt);
            var bank=Resources.Load<TextAsset>("Harbor/RagPiano").bytes;
            var v=room.Voice;
            var voice=new VoiceSettings{volume=v.volume,enabled=v.enabled,pitch=v.pitch,formant=v.formant,chirp=v.chirp};
            vocal=voice.enabled&&voice.volume>0;
            PlayId=Guid.NewGuid().ToString("N");
            Song=song;Round=new RagRound(song,Level);
            Round.Judged+=OnHit;
            cancel=new CancellationTokenSource();
            var token=cancel.Token;
            State=Mode.Loading;
            rendering=Task.Run(()=>RagAudio.Render(song,bank,voice,token),token);
        }catch(Exception e){Failed(e);}
    }
    void Failed(Exception e)
    {
        Debug.LogException(e);
        ResetSong();Error="乐曲载入失败，请重试";
    }
    void ClearKeys()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        EndTouch();
#endif
        InputQueue.Reset();
        Array.Clear(Down,0,4);
    }
    public void PauseSong()
    {
        if(!Live)return;
        State=Mode.Paused;
        player.Pause();percussion.Stop();ClearKeys();
    }
    public void ResumeSong()
    {
        if(State!=Mode.Paused)return;
        State=Mode.Playing;
        resumeUntil=Now+.24f;
        clock=Time.realtimeSinceStartupAsDouble;
        player.UnPause();
#if UNITY_ANDROID && !UNITY_EDITOR
        BeginTouch();
#endif
    }
    public void Finger(int id,int lane,bool pressed,float age=0)
    {
        if(!Live||AutoPlay||(pressed&&(uint)lane>=4))return;
        InputQueue.Add(id,pressed?lane:-1,age);
    }
    public void Tick()
    {
        if(State==Mode.Loading&&rendering.IsCompleted){
            try{
                var data=rendering.GetAwaiter().GetResult();
                rendering=null;
                player.clip=AudioClip.Create(Track.Id,data.Length,1,RagAudio.Rate,false);
                player.clip.SetData(data,0);player.mute=room.Life.muted;
                clock=Time.realtimeSinceStartupAsDouble;position=0;
                player.Play();
#if UNITY_ANDROID && !UNITY_EDITOR
                BeginTouch();
#endif
                State=Mode.Playing;
            }catch(Exception e){Failed(e);return;}
        }
        if(!Live)return;
        percussion.mute=player.mute=room.Life.muted;
        if(!player.isPlaying){
            if(Now<Song.Duration-.5f){Failed(new InvalidOperationException("Audio stopped"));return;}
            if(AutoPlay)Round.AutoPlay(Song.Duration);else Round.Tick(Song.Duration);
            State=Mode.Result;
            ReleaseAudio();ClearKeys();
            var play=ChatMemory.MatchRecord.Music(this);
            NewBest=room.Memory.NewMusicBest(play);
            room.RecordPlay(play);
            if(NewBest)room.Say("这一版破纪录啦，比上次还厉害！");
            room.Perform(Round.Miss==0?Show.Cheers:Show.Hello);
            return;
        }
        // Interpolate block-sized audio cursor updates without accumulating frame drift.
        double stamp=Time.realtimeSinceStartupAsDouble;
        float sample=player.timeSamples/(float)RagAudio.Rate;
        float predicted=position+(float)(stamp-clock);
        clock=stamp;
        position=Mathf.Max(position,Mathf.Clamp(predicted,sample-.012f,sample+.012f));
        Now=position-OffsetMs*.001f;
        while(melody+1<Song.Melody.Count&&Song.At(Song.Melody[melody+1].tick)<=Now)melody++;
        while(piano<Song.Piano.Count&&Song.At(Song.Piano[piano].tick)<=Now){
            var n=Song.Piano[piano++];
            int h=n.hand;
            target[h]=Mathf.Clamp(.13f+(h==0?n.pitch-74:49-n.pitch)*.007f,.048f,.234f);
            struck[h]=Song.At(n.tick);
        }
        if(AutoPlay){
            Round.AutoPlay(Now);
            for(int i=0;i<4;i++)
                Down[i]=Round.Holding(i)||Round.Hits[i].grade!=RagGrade.None&&Now-Round.Hits[i].at<.085f;
            return;
        }
        for(int i=0;i<4;i++){
            if(Input.GetKeyDown(keys[i]))Finger(20000+i,i,true);
            if(Input.GetKeyUp(keys[i]))Finger(20000+i,i,false);
        }
        InputQueue.Advance(Round,Now,Down,resumeUntil);
    }
    public bool Mouth(out int vowel,out float amount)
    {
        vowel=0;amount=0;
        if(!Live||!vocal||melody<0||room.Life.muted)return false;
        var n=Song.Melody[melody];
        float phase=(Now-Song.At(n.tick))/(Song.Step*Song.SungTicks(melody)*.89f);
        if(phase<0||phase>=1)return false;
        vowel=RagScore.Vowel(melody);
        amount=.76f*Mathf.Sin(Mathf.PI*Mathf.Pow(phase,.74f));
        return true;
    }

    // Indexed by the four-bit chord. Outer pairs spread, inner pairs tuck, triples sweep.
    static readonly float[] rolls={0,16,7,20,-7,11,0,15,-16,0,-11,8,-20,-8,-15,0};
    static readonly float[] bows={0,-3,9,4,9,-8,16,-11,-3,-14,-8,13,4,13,-11,-8};
    static readonly float[] widths={0,0,0,.035f,0,.04f,-.065f,.05f,0,.083f,.04f,-.035f,.035f,-.035f,.05f,.08f};
    int Mask=>Live?Round.Reaction:0;
    float Pulse=>Live?Mathf.Sin(Mathf.PI*Mathf.Clamp01((Now-Round.ReactionAt)/(Mask==15?.43f:.28f))):0;
    public void Hand(float side,out float x,out float y,out float z)
    {
        int hand=side>0?0:1;
        float press=Live?Mathf.Clamp01(1-(Now-struck[hand])/.18f):0;
        float hit=(Mask&(side>0?12:3))!=0?Pulse:0;
        x=Mathf.Clamp(target[hand]+hit*widths[Mask],.04f,.25f);
        y=.438f-.048f*press+hit*(Mask==15?.17f:.041f);
        z=.21f+.02f*press-.035f*hit;
    }
    public void Pose(Transform actor)
    {
        float scale=actor.localScale.x;
        keyboard.position=actor.position+scale*(Vector3.up*.35f+Vector3.back*.246f);
        keyboard.localScale=Vector3.one*scale;
        int mask=Mask;
        float pulse=Pulse;
        float jump=mask==15?Mathf.Clamp01((Now-Round.ReactionAt)/.43f):0;
        float sway=Live?Mathf.Sin(Beat*Mathf.PI):0;
        actor.position+=scale*(Vector3.up*(.49f*jump*(1-jump)+.009f*sway)-Vector3.right*(rolls[mask]*.002f*pulse));
        actor.rotation*=Quaternion.Euler(bows[mask]*pulse,rolls[mask]*pulse*.5f,rolls[mask]*pulse+2*sway);
        for(int i=0;i<4;i++)lights[i].gameObject.SetActive(Down[i]||(Live&&Round.Hits[i].grade!=RagGrade.None&&Round.Hits[i].grade!=RagGrade.Miss&&Now-Round.Hits[i].at<.14f));
    }
    void BuildPiano(Shader shader)
    {
        var m=new CabinMesh(shader);
        m.Box("384579",0,-.014f,0,.69f,.085f,.169f,.017f);
        m.Box("798BE0",0,-.03f,-.082f,.655f,.018f,.012f,.004f);
        for(int i=0;i<21;i++){
            float x=(i-10)*.029f;
            m.Box("FFF9E9",x,.036f,0,.027f,.019f,.132f,.003f);
            if(i%7!=2&&i%7!=6)m.Box("26305A",x+.0145f,.052f,.022f,.016f,.021f,.082f,.003f);
        }
        keyboard=m.Group(room.transform,"Ragtime piano");
        lights=new Transform[4];
        for(int i=0;i<4;i++){
            m.Box(i==0||i==3?"!6FF6DA":"!FFC096",(i-1.5f)*.15f,.047f,-.045f,.142f,.004f,.04f,.001f);
            lights[i]=m.Group(keyboard,"Key light");
        }
    }
}
