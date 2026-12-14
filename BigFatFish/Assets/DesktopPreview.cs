#if UNITY_STANDALONE_WIN
using UnityEngine;
using System.Collections;

// Resolve a 2x portrait render in a separate camera so thin ink lines
// remain stable during motion. Keep the mobile camera on the direct path.
[RequireComponent(typeof(Camera))]
public class DesktopPreview : MonoBehaviour
{
    Camera scene;
    RenderTexture high;
    int width,height;

    public void Connect(Camera source)
    {
        scene=source;
        var output=GetComponent<Camera>();
        output.clearFlags=CameraClearFlags.Nothing;
        output.cullingMask=0;
        output.depth=source.depth+1;
        output.allowHDR=false;
        output.allowMSAA=false;
        Resize();
        if(GetComponent<FishRoom>().Checking)StartCoroutine(CabinTour());
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-captureStudio")>=0)
            StartCoroutine(Capture());
    }
    void Resize()
    {
        width=Screen.width;
        height=Screen.height;
        DisposeBuffer();
        if(width<1 || height<1)return;
        int factor=width*height<=1250000?2:1;
        high=new RenderTexture(width*factor,height*factor,24,RenderTextureFormat.ARGB32)
        {
            filterMode=FilterMode.Bilinear,
            antiAliasing=2,
            name="Desktop preview"
        };
        high.Create();
        scene.targetTexture=high;
    }
    void Update()
    {
        if(Screen.width!=width || Screen.height!=height) Resize();
    }
    void OnRenderImage(RenderTexture source,RenderTexture destination)
        => Graphics.Blit(high?high:source,destination);
    void DisposeBuffer()
    {
        if(scene)scene.targetTexture=null;
        if(high)
        {
            high.Release();
            Destroy(high);
        }
    }
    void OnDestroy()=>DisposeBuffer();
    IEnumerator CabinTour()
    {
        var room=GetComponent<FishRoom>();
        int errors=0;
        void Tap(Vector3 p)
        {
            var q=scene.WorldToViewportPoint(p);
            room.Pointer(new Vector2(q.x*Screen.width,q.y*Screen.height),true);
        }
        IEnumerator Snap(string label,string state,float delay)
        {
            yield return new WaitForSeconds(delay);
            float limit=Time.time+3;
            while(room.Activity!=state&&Time.time<limit)yield return null;
            yield return new WaitForSeconds(.1f);
            yield return new WaitForEndOfFrame();
            if(room.Activity!=state)errors++;
            Debug.Log($"TEST {label} expect {state} actual {room.Activity}");
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            var dir=System.IO.Path.GetDirectoryName(Application.dataPath);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,label+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
        yield return Snap("Home","Idle",.6f);
        Tap(Harbor.Bed);
        yield return Snap("Nap","Sleep",3.1f);
        Tap(Harbor.Bed);
        yield return Snap("Awake","Idle",2.8f);
        Tap(Harbor.Desk);
        yield return Snap("Book","Read",2.6f);
        Tap(Harbor.PC);
        yield return Snap("Game","Game",1.1f);
        Tap(Harbor.Lamp);
        yield return Snap("Night","Game",.55f);
        if(!room.Life.night)errors++;
        Tap(Harbor.Lamp);
        for(int i=0;i<3;i++){yield return new WaitForSeconds(1);Tap(Harbor.PC);}
        yield return new WaitForSeconds(6.6f);
        room.Pointer(room.CakeButton,true);
        yield return Snap("Snack","Eat",.66f);
        if(room.Life.cakes!=1||room.Life.wins!=1)errors++;
        yield return new WaitForSeconds(2.2f);
        room.Life.caught=true;
        yield return Snap("Caught","Caught",.55f);
        Tap(room.PetPosition+Vector3.up*.55f);
        yield return Snap("Explanation","Idle",.35f);
        room.HistoryOpen=true;
        yield return Snap("History","Idle",.3f);
        Debug.Log("Pet checks failed: "+errors);
        Application.Quit(errors==0?0:1);
    }
    IEnumerator Capture()
    {
        for(int i=0;i<5;i++)yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();
        var dir=System.IO.Path.GetDirectoryName(Application.dataPath);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,"Studio.png"),image.EncodeToPNG());
        Destroy(image);
        Application.Quit();
    }
}
#endif
