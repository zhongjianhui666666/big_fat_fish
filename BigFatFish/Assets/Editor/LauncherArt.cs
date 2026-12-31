using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object=UnityEngine.Object;

// Render from the same private prefab as the live portrait. Keep derived assets out of Git.
public static class LauncherArt
{
    const int Size=768;
    const string Folder="Assets/Private/Launcher/";
    static Color32[] Portrait()
    {
        var model=Object.Instantiate(Resources.Load<GameObject>("Fish"));
        var camera=new GameObject("Launcher portrait").AddComponent<Camera>();
        var rt=new RenderTexture(Size,Size,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var tex=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
        var previous=RenderTexture.active;
        float night=Shader.GetGlobalFloat("_RoomNight"),rosy=Shader.GetGlobalFloat("_Rosy");
        try{
            var a=model.GetComponent<Animator>();
            a.Rebind();a.Play("Idle",0,0);a.Update(0);
            model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,180,0));
            foreach(var r in model.GetComponentsInChildren<Renderer>())r.gameObject.layer=29;
            var face=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.sharedMesh.blendShapeCount>5);
            face.SetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("blinkLeft"),100);
            face.SetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("laugh"),93);
            Shader.SetGlobalFloat("_RoomNight",0);
            Shader.SetGlobalFloat("_Rosy",.8f);
            camera.enabled=false;camera.cullingMask=1<<29;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
            camera.orthographic=true;camera.orthographicSize=.49f;camera.allowHDR=false;
            camera.transform.SetPositionAndRotation(new Vector3(0,.61f,-3),Quaternion.Euler(0,0,6));
            camera.targetTexture=rt;
            camera.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,Size,Size),0,0);
            return tex.GetPixels32();
        }finally{
            RenderTexture.active=previous;
            camera.targetTexture=null;
            Shader.SetGlobalFloat("_RoomNight",night);
            Shader.SetGlobalFloat("_Rosy",rosy);
            Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camera.gameObject);Object.DestroyImmediate(model);
        }
    }
    static Texture2D Save(string name,Color32[] pixels)
    {
        string path=Folder+name+".png";
        var tex=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
        tex.SetPixels32(pixels);tex.Apply();
        File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var settings=(TextureImporter)AssetImporter.GetAtPath(path);
        settings.mipmapEnabled=false;settings.alphaIsTransparency=true;
        settings.npotScale=TextureImporterNPOTScale.None;
        settings.textureCompression=TextureImporterCompression.Uncompressed;
        settings.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static bool Spark(float x,float y,float size)
        =>Mathf.Sqrt(Mathf.Abs(x))+.84f*Mathf.Sqrt(Mathf.Abs(y))<Mathf.Sqrt(size);

    public static void Bake()
    {
        Directory.CreateDirectory(Folder);
        var front=Portrait();
        var back=new Color32[front.Length];
        var icon=new Color32[front.Length];
        for(int i=0;i<front.Length;i++){
            float x=(i%Size+.5f)/Size-.5f,y=(i/Size+.5f)/Size-.5f;
            Color sky=Color.Lerp(new Color(1,.67f,.66f),new Color(1,.95f,.72f),.54f+y-.24f*x);
            if(Spark(x+.236f,y-.147f,.036f)||Spark(x-.24f,y-.097f,.027f)||Spark(x-.206f,y-.16f,.014f))
                front[i]=Color.white;
            back[i]=sky;
        }
        for(int i=0;i<front.Length;i++){
            float x=(i%Size+.5f)/Size-.5f,y=(i/Size+.5f)/Size-.5f;
            // Legacy launchers display the full bitmap, adaptive masks crop its center.
            int u=Mathf.RoundToInt(Size*(.5f+x*.68f)),v=Mathf.RoundToInt(Size*(.5f+y*.68f));
            int k=u+v*Size;
            icon[i]=Color.Lerp(back[k],front[k],front[k].a/255f);
            icon[i].a=255;
        }
        var flat=Save("Fish",icon);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{flat},IconKind.Any);
#if UNITY_ANDROID
        var fg=Save("Face",front);
        var bg=Save("Sunrise",back);
        // Unity 2022.3 exports layer 0 as ic_launcher_background.
        Set(UnityEditor.Android.AndroidPlatformIconKind.Adaptive,bg,fg);
        Set(UnityEditor.Android.AndroidPlatformIconKind.Round,flat);
        Set(UnityEditor.Android.AndroidPlatformIconKind.Legacy,flat);
#endif
        Debug.Log("Launcher portrait ready");
    }
#if UNITY_ANDROID
    static void Set(PlatformIconKind kind,params Texture2D[] textures)
    {
        var icons=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
        foreach(var icon in icons)icon.SetTextures(textures);
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,icons);
    }
#endif
}
