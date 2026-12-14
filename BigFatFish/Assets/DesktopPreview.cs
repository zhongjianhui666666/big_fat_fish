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
        void Button(float x,float bottom,PetHud.Panel expected)
        {
            var safe=Screen.safeArea;
            float u=Mathf.Min(safe.width/420,safe.height/475);
            room.Pointer(new Vector2(safe.center.x+(x-210)*u,safe.yMin+bottom*u),true);
            if(room.Hud.Current!=expected){Debug.LogError($"Menu {room.Hud.Current} expected {expected}");errors++;}
        }
        Button(56,45,PetHud.Panel.Feed);
        yield return Snap("Feed","Idle",.26f);
        Button(133,45,PetHud.Panel.Chat);
        yield return Snap("Chat","Idle",.25f);
        Button(210,135,PetHud.Panel.Key);
        room.Hud.Back();
        if(room.Hud.Current!=PetHud.Panel.Chat)errors++;
        Button(287,45,PetHud.Panel.Diary);
        yield return Snap("Diary","Idle",.25f);
        Button(210,45,PetHud.Panel.Games);
        yield return Snap("Games","Idle",.25f);
        Button(364,45,PetHud.Panel.Settings);
        yield return Snap("Settings","Idle",.25f);
        Button(210,140,PetHud.Panel.Key);
        yield return Snap("Key","Idle",.25f);
        Button(210,345,PetHud.Panel.Closed);
        if(room.Life.cakes!=0||room.Life.puddings!=0)errors++;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-uiCheck")>=0)
        {
            room.ToggleNight();
            yield return Snap("Dusk","Idle",.3f);
            Debug.Log("UI checks failed: "+errors);
            Application.Quit(errors==0?0:1);
            yield break;
        }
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
        Button(56,45,PetHud.Panel.Feed);
        Button(83,125,PetHud.Panel.Closed);
        yield return Snap("Snack","Eat",.66f);
        if(room.Life.cakes!=1||room.Life.wins!=1)errors++;
        yield return new WaitForSeconds(2.2f);
        room.Life.caught=true;
        yield return Snap("Caught","Caught",.55f);
        Tap(room.PetPosition+Vector3.up*.55f);
        yield return Snap("Explanation","Idle",.35f);
        Button(364,45,PetHud.Panel.Settings);
        Button(180,206,PetHud.Panel.Journal);
        yield return Snap("History","Idle",.3f);
        room.Hud.Back();
        if(room.Hud.Current!=PetHud.Panel.Settings)errors++;
        Button(210,45,PetHud.Panel.Games);
        Button(210,206,PetHud.Panel.Closed);
        yield return Snap("GameFromDock","Game",1.7f);
        if(!room.PlayingTogether)errors++;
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
