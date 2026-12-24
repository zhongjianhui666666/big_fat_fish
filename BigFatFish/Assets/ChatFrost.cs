using UnityEngine;

// Downsample the actual room, including changes in lighting and furniture.
public sealed class ChatFrost:MonoBehaviour
{
    Material blur;
    double nextBlur;
    void Awake(){blur=new Material(Resources.Load<Shader>("Harbor/Frost"));}
    void OnDestroy(){if(blur)Destroy(blur);}
    public RenderTexture Glass {get;private set;}
    void OnRenderImage(RenderTexture src,RenderTexture dst)
    {
        int w=112,h=Mathf.Max(16,Mathf.RoundToInt(w*src.height/(float)src.width));
        if(!Glass||Glass.height!=h){
            OnDisable();
            Glass=new RenderTexture(w,h,0){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            Glass.Create();
        }
        // Only the low-resolution backdrop is reused. The scene and UI render every frame.
        else if(Application.isMobilePlatform&&Glass.IsCreated()&&Time.unscaledTimeAsDouble<nextBlur){
            Graphics.Blit(src,dst);
            return;
        }
        nextBlur=Time.unscaledTimeAsDouble+1.0/30-.001;
        var half=RenderTexture.GetTemporary(w,h);
        half.filterMode=FilterMode.Bilinear;
        Graphics.Blit(src,half);
        var temp=RenderTexture.GetTemporary(w,h);
        temp.filterMode=FilterMode.Bilinear;
        blur.SetVector("_Axis",new Vector4(1.6f,0,0,0));
        Graphics.Blit(half,temp,blur);
        blur.SetVector("_Axis",new Vector4(0,1.6f,0,0));
        Graphics.Blit(temp,Glass,blur);
        RenderTexture.ReleaseTemporary(temp);
        RenderTexture.ReleaseTemporary(half);
        Graphics.Blit(src,dst);
    }
    void OnDisable(){if(Glass){Glass.Release();Destroy(Glass);Glass=null;}}
}

public partial class FishRoom
{
    ChatFrost frost;
    internal Texture Glass=>frost?frost.Glass:null;
    internal bool AtGlass=>hud!=null&&hud.OnGlass;
    bool chatNap;
    Vector3 launch,launchScale;
    Quaternion launchRotation;
    int taps;float lastGlassTap=-20;
    internal void GlassTap(float side)
    {
        if(Time.unscaledTime-lastGlassTap<.32f)return;
        taps=Time.unscaledTime-lastGlassTap<3?taps+1:1;
        lastGlassTap=Time.unscaledTime;
        string line;Show show;
        if(Waiting){line="等一下嘛，正在动脑筋呢！";show=Show.Huffy;}
        else if(taps%5==0){line="抓到你的手指啦！这下轮到我戳你了。";show=Show.Hello;}
        else if(taps%5==4){line="再戳我就……就收一块布丁当过路费！";show=Show.Huffy;}
        else if(taps%5==3){line="两只手都在忙，没法挠回去……";show=Show.Gasp;}
        else if(taps%5==2){line="轻一点呀，我差点滑下去！";show=Show.Bashful;}
        else if(Life.fullness<30){line="咕噜……还以为你递了块小饼干呢。";show=Show.Pat;}
        else if(Mathf.Abs(side)>.48f){line="嘘，耳朵边上有点痒！";show=Show.Bashful;}
        else {line=Random.value<.5f?"摸头可以，别压扁我的呆毛！":"嗯？在这儿呢，没掉下去。";show=Show.Hello;}
        Perform(show);
        Life.RememberDay("趴在聊天框上被你戳了戳");
        Memory.Add("（轻轻戳了戳大肥鱼）",line,local:true);
        hud.AfterTap();Speak(line);
    }
    internal void EnterChat(bool keepBoard=false)
    {
        if(!keepBoard)FinishVoice(false);
        launch=actor.transform.position;launchScale=actor.transform.localScale;launchRotation=actor.transform.rotation;
        chatNap=Activity=="Sleep"||Activity=="Climb";
        if(!keepBoard){Play("Idle",0);MessageEnd=0;}
        zoom=0;
        hud.ResetRise();StartPortrait();
        if(!frost)frost=View.gameObject.AddComponent<ChatFrost>();
        frost.enabled=true;
        nextBlink=Time.time+1.7f;
    }
    internal void LeaveChat()
    {
        FinishVoice(false);CancelChat();frost.enabled=false;StopPortrait();
        Play("Idle",0);zoom=0;MessageEnd=0;
        actor.transform.position=Home;actor.transform.localScale=Vector3.one*baseScale;
        if(Life.caught)Catch();
        else if(chatNap){actor.transform.position=Feet;Play("Sleep",12);}
    }
    void GlassPose()
    {
        if(!hud.Rise())return;
        StageTick();
        var safe=Screen.safeArea;
        float edge=hud.EdgePixel;
        float pull=hud.Lift,fly=hud.Transfer;
        float dip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.83f,1,pull));
        float span=hud.HeadPixels;
        // Keep the eye line in the shrinking gap, then slip behind the frosted panel.
        float gap=safe.yMax-edge;
        float peek=Mathf.Max(0,span*.41f+18*hud.Pixels-gap);
        edge-=Mathf.Lerp(peek,span*.64f,dip);
        float scale=2*View.orthographicSize*span/Screen.height/.48f;
        float time=Time.time;
        var anchor=View.ViewportToWorldPoint(new Vector3(safe.center.x/Screen.width,edge/Screen.height,2.12f));
        float t=hud.Flight,step=Mathf.SmoothStep(0,1,t);
        float crouch=Mathf.Sin(hud.Prepare*Mathf.PI);
        float arc=4*t*(1-t);
        if(hud.Current==PetHud.Panel.Rhythm){anchor+=View.transform.up*scale*.085f;scale*=.72f;}
        var end=anchor-scale*(Vector3.up*.387f+Vector3.back*.127f);
        if(fly>0){
            var point=hud.FlightPoint;
            var center=View.ViewportToWorldPoint(new Vector3((safe.center.x+(point.x-210)*hud.Pixels)/Screen.width,(safe.yMax-point.y*hud.Pixels)/Screen.height,2.12f));
            scale*=Mathf.Lerp(1,29f*hud.Pixels/(span*1.27f),fly);
            var moving=center-scale*(Vector3.up*.387f+Vector3.back*.127f+View.transform.up*.184f);
            end=Vector3.Lerp(end,moving,Mathf.SmoothStep(0,1,fly*5));
        }
        float bounce=Mathf.Sin(Mathf.PI*hud.Settle);
        float pat=Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.unscaledTime-lastGlassTap)/.4f));
        var size=Vector3.Lerp(launchScale,Vector3.one*scale,step);
        size.y*=1-.085f*crouch+.04f*arc-.033f*bounce;
        actor.transform.localScale=size;
        actor.transform.rotation=Quaternion.Slerp(launchRotation,Quaternion.Euler(0,180,0),step)*Quaternion.Euler(8*crouch-7*arc,0,8*arc);
        actor.transform.position=Vector3.Lerp(launch,end,step)+View.transform.up*(arc*.54f-.03f*bounce-.025f*pat)+Vector3.right*(arc*.09f);

        if(hud.Current==PetHud.Panel.Rhythm)hud.MusicGame.Pose(actor.transform);
        FramePortrait();
        float k=1-Mathf.Exp(-Time.deltaTime*9);
        float tip=Waiting?7:Performance==Show.Bashful?-11:Performance==Show.Huffy?12:Performance==Show.Pat?-6:0;
        tilt=Mathf.Lerp(tilt,tip+2*Mathf.Sin(time*2),k);
        lean=Mathf.Lerp(lean,-3-7*pull*(1-fly)+(Waiting?5:0)+Mathf.Sin(time*3)*2,k);
        targetGaze=new Vector2(Waiting?.45f*Mathf.Sin(time*4):0,Waiting?-.45f:-.16f);
        if(hud.Grabbing||pull>0)targetGaze=Vector2.Lerp(new Vector2(hud.Grabbing?hud.Finger*.55f:0,-.12f-.4f*pull),new Vector2(.14f,0),fly);
        lookUntil=time+.1f;
        SetShadow(2);
    }
}
