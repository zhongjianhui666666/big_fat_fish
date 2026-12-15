using UnityEngine;

// Downsample the actual room, including changes in lighting and furniture.
public sealed class ChatFrost:MonoBehaviour
{
    Material blur;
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
    internal bool AtGlass=>hud!=null&&hud.Current==PetHud.Panel.Chat;
    bool chatNap;
    internal void EnterChat()
    {
        chatNap=Activity=="Sleep"||Activity=="Climb";
        Play("Idle",0);zoom=0;MessageEnd=0;
        hud.ResetRise();
        if(!frost)frost=View.gameObject.AddComponent<ChatFrost>();
        frost.enabled=true;
        nextBlink=Time.time+1.7f;
    }
    internal void LeaveChat()
    {
        CancelChat();frost.enabled=false;
        Play("Idle",0);zoom=0;MessageEnd=0;
        actor.transform.position=Home;actor.transform.localScale=Vector3.one*baseScale;
        if(Life.caught)Catch();
        else if(chatNap){actor.transform.position=Feet;Play("Sleep",12);}
    }
    void GlassPose()
    {
        hud.Rise();
        StageTick();
        var safe=Screen.safeArea;
        float edge=hud.EdgePixel;
        float span=hud.HeadPixels;
        float scale=2*View.orthographicSize*span/Screen.height/.48f;
        float time=Time.time;
        var anchor=View.ViewportToWorldPoint(new Vector3(safe.center.x/Screen.width,edge/Screen.height,2.12f));
        actor.transform.localScale=Vector3.one*scale;
        actor.transform.rotation=Quaternion.Euler(0,180,0);
        actor.transform.position=anchor-scale*(Vector3.up*.387f+actor.transform.forward*.127f);
        float k=1-Mathf.Exp(-Time.deltaTime*9);
        float tip=Waiting?7:Performance==Show.Bashful?-11:Performance==Show.Huffy?12:Performance==Show.Pat?-6:0;
        tilt=Mathf.Lerp(tilt,tip+2*Mathf.Sin(time*2),k);
        lean=Mathf.Lerp(lean,-3+(Waiting?5:0)+Mathf.Sin(time*3)*2,k);
        targetGaze=new Vector2(Waiting?.45f*Mathf.Sin(time*4):0,Waiting?-.45f:-.16f);
        lookUntil=time+.1f;
        SetShadow(2);
    }
}
