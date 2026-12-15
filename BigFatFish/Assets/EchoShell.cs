using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// No listener runs at launch. One deliberate press records at most three seconds into RAM.
public sealed class EchoShell
{
    readonly AudioSource player;
    AudioClip clip;
    bool recording;
    float started;
    public string Status {get;private set;}="轻点录音，听我学你说话";
    public bool Busy=>recording||player.isPlaying;
    public bool Repeating=>player.isPlaying;
    public EchoShell(GameObject host){
        player=host.AddComponent<AudioSource>();
        player.playOnAwake=false;player.pitch=1.38f;
    }
    public void Toggle()
    {
        if(Busy){Stop();return;}
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!Permission.HasUserAuthorizedPermission(Permission.Microphone)){
            Status="允许使用麦克风后，请再点一次录音";
            Permission.RequestUserPermission(Permission.Microphone);
            return;
        }
#endif
        try{
            if(Microphone.devices.Length==0){Status="没有可用的麦克风";return;}
            clip=Microphone.Start(null,false,3,22050);
            if(!clip){Status="麦克风不可用";return;}
            started=Time.realtimeSinceStartup;
            recording=true;Status="正在听，最多 3 秒…";
        }catch(System.Exception){Stop();Status="无法使用麦克风";}
    }
    public void Tick()
    {
        if(!clip)return;
        if(recording&&Time.realtimeSinceStartup-started>=3.1f){
            recording=false;Microphone.End(null);
            player.clip=clip;player.Play();Status="轮到我说啦！";
        }else if(!recording&&!player.isPlaying)Stop();
    }
    public void Stop()
    {
        if(recording)Microphone.End(null);
        recording=false;player.Stop();player.clip=null;
        if(clip)Object.Destroy(clip);
        clip=null;Status="轻点录音，听我学你说话";
    }
}
