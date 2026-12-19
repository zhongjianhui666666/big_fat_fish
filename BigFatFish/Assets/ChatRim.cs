using UnityEngine;

// Panel height and the hand-off to the live avatar are separate, reversible tracks.
public sealed partial class PetHud
{
    const float Ceiling=6;
    float lift,liftGoal,travel,grabY,grabLift,grabX;
    bool grabbing,closing;
    Panel destination;
    System.Action afterChat;
    internal float Lift=>lift;
    internal float Transfer=>Mathf.SmoothStep(0,1,travel);
    internal bool Grabbing=>grabbing;
    internal float Finger=>grabX;
    float Rest=>Mathf.Lerp(Head,Ceiling,lift);
    float avatarY;
    bool inHeader;
    internal Vector2 AvatarCenter=>new Vector2(inHeader?40:38,inHeader?Rim+18:avatarY);
    internal float Pixels=>unit;

    internal void ResetRise(){
        rise=lift=liftGoal=travel=grabX=0;
        grabbing=closing=false;inHeader=true;afterChat=null;
    }
    void Grab(Vector2 pos){
        grabbing=true;grabY=pos.y;grabLift=lift;grabX=0;
    }
    void Pull(Vector2 pos){
        grabX=Mathf.Clamp(((pos.x-ox)/unit-210)/160,-1,1);
        float next=Mathf.Clamp01(grabLift+(grabY-pos.y)/(unit*(Head-Ceiling)));
        liftGoal=next>.978f?1:next;
    }
    internal void ReleaseChat(Vector2 pixel,bool cancel){
        EndGlassGesture(pixel,cancel);
        scrolling=false;
        if(!grabbing)return;
        if(!cancel)Pull(new Vector2(pixel.x,Screen.height-pixel.y));
        grabbing=false;
        liftGoal=(cancel?grabLift:liftGoal)>=.5f?1:0;
    }
    internal void Dismiss(Panel next=Panel.Closed,System.Action then=null){
        if(closing)return;
        room.FinishVoice(false);room.CancelChat();
        question=null;
        CloseTopics();CancelGlassGesture();
        grabbing=scrolling=false;
        liftGoal=0;closing=true;destination=next;afterChat=then;
    }
    internal bool Rise(){
        Measure();
        float dt=Mathf.Min(.05f,Time.captureFramerate>0?Time.deltaTime:Time.unscaledDeltaTime);
        AdvanceGlassPage(dt);
        if(!closing&&rise<1){
            rise=Mathf.Min(1,rise+dt/1.04f);
            if(rise==1&&Current==Panel.Chat&&room.Memory.recent.Count==0&&!room.Waiting)room.Speak(FishRoom.Greeting);
        }
        if(liftGoal<1)travel=Mathf.Max(0,travel-dt/(closing?.29f:.24f));
        // Follow the finger immediately, letting the portrait emerge through the moving glass.
        if(!closing||travel==0)
            lift=Mathf.MoveTowards(lift,liftGoal,dt/(grabbing?.12f:closing?.26f:.21f));
        if(lift==1&&liftGoal==1)travel=Mathf.Min(1,travel+dt/.65f);
        if(closing&&lift==0&&travel==0){
            rise=Mathf.Max(0,rise-dt/.64f);
            if(rise==0){
                var callback=afterChat;
                afterChat=null;closing=false;
                Open(destination);callback?.Invoke();
                return false;
            }
        }
        return true;
    }
    void Portrait(float x,float y,float d,float alpha){
        if(alpha<=0||!room.FaceIcon)return;
        var prev=GUI.color;GUI.color=new Color(1,1,1,alpha);
        Dot(x,y,d+2,"FFFFFF");
        GUI.DrawTexture(R(x-d*.5f,y-d*.5f,d,d),room.FaceIcon,ScaleMode.StretchToFill,true,1,Color.white,0,d*unit*.5f);
        GUI.color=prev;
    }
    void FlyingFace(){
        if(travel<=0||travel>=1)return;
        float t=Transfer;
        var at=FlightPoint;
        Portrait(at.x,at.y,Mathf.Lerp(Head*.83f,29,t),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.17f,.62f,t)));
    }
    internal Vector2 FlightPoint{
        get{
            float t=Transfer;
            Vector2 start=new Vector2(210,Rim+Head*.28f);
            return Vector2.Lerp(start,AvatarCenter,t)+new Vector2(-19,25)*(4*t*(1-t));
        }
    }
}

public partial class FishRoom
{
    // This camera sees the same skinned mesh, including all live expression tracks.
    const int FaceLayer=30;
    Camera iconCamera;
    RenderTexture iconTexture;
    int viewMask;
    internal Texture FaceIcon=>iconTexture;
    void StartPortrait(){
        if(!iconCamera){
            foreach(var r in actor.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=FaceLayer;
            iconCamera=new GameObject("Live portrait").AddComponent<Camera>();
            iconCamera.transform.SetParent(View.transform,false);
            iconCamera.depth=View.depth-1;
            iconCamera.clearFlags=CameraClearFlags.SolidColor;
            iconCamera.backgroundColor=new Color(.82f,.91f,1);
            iconCamera.orthographic=true;
            iconCamera.nearClipPlane=.02f;iconCamera.farClipPlane=6;
            iconCamera.allowHDR=false;
            iconCamera.cullingMask=1<<FaceLayer;
        }
        viewMask=View.cullingMask;
        iconTexture=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32){antiAliasing=2};
        iconTexture.Create();iconCamera.targetTexture=iconTexture;
        iconCamera.enabled=false;
    }
    void StopPortrait(){
        View.cullingMask=viewMask;
        iconCamera.enabled=false;iconCamera.targetTexture=null;
        iconTexture.Release();Destroy(iconTexture);iconTexture=null;
    }
    void FramePortrait(){
        iconCamera.enabled=hud.Transfer>0;
        float s=actor.transform.localScale.x;
        var center=actor.transform.position+s*(Vector3.up*.387f+Vector3.back*.127f+View.transform.up*.184f);
        iconCamera.transform.position=center-View.transform.forward*2;
        iconCamera.orthographicSize=s*.255f;
        View.cullingMask=hud.Transfer>.54f?viewMask&~(1<<FaceLayer):viewMask;
    }
}
