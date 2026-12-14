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
