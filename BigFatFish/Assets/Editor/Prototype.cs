using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class Prototype
{
    const string Version="0.6.4";
    const int BuildNumber=10;
    const string ScenePath="Assets/Room.unity";
    const string Private="Assets/Private/";
    public static void Prepare()
    {
        FishImport.Split();
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(FishImport.Source);
        if(!model) throw new Exception("Export Fish.fbx with Tools/export_fish.py first");
        var clips=AssetDatabase.LoadAllAssetsAtPath(FishImport.Source).OfType<AnimationClip>()
            .Where(c=>!c.name.StartsWith("__preview__")).ToArray();
        foreach(var c in clips)
        {
            var curves=AnimationUtility.GetCurveBindings(c);
            Debug.Log($"CHECK {c.name} {c.length} {c.frameRate} fps curves={curves.Length} face={curves.Count(b=>b.propertyName.StartsWith("blendShape"))}");
        }
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var instance=Object.Instantiate(model);
        instance.name="Fish";
        foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh=r.sharedMesh;
            Debug.Log($"CHECK {r.name} {r.bounds} {string.Join(",",r.sharedMaterials.Select(m=>m.name))} keys {string.Join(",",Enumerable.Range(0,mesh.blendShapeCount).Select(mesh.GetBlendShapeName))}");
            r.updateWhenOffscreen=true;
            r.sharedMaterials=r.sharedMaterials.Select(m=>FishMaterial(m.name)).ToArray();
        }
        var controlPath=Private+"Fish.controller";
        var control=AssetDatabase.LoadAssetAtPath<AnimatorController>(controlPath);
        if(!control) control=AnimatorController.CreateAnimatorControllerAtPath(controlPath);
        if(control.layers.Length==0)control.AddLayer("Base Layer");
        var machine=control.layers[0].stateMachine;
        foreach(var name in new[]{"Idle","Walk","Jump","Stomp"})
        {
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name)??machine.AddState(name);
            state.motion=clips.Single(c=>c.name==name);
            if(name=="Idle")machine.defaultState=state;
        }
        var anim=instance.GetComponent<Animator>();
        if(!anim)anim=instance.AddComponent<Animator>();
        anim.applyRootMotion=false;
        anim.runtimeAnimatorController=control;
        anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        if(!AssetDatabase.IsValidFolder("Assets/Private/Resources")) AssetDatabase.CreateFolder("Assets/Private","Resources");
        PrefabUtility.SaveAsPrefabAsset(instance,Private+"Resources/Fish.prefab");
        Object.DestroyImmediate(instance);
        var app=new GameObject("Harbor Room").AddComponent<FishRoom>();
        app.surface=Shader.Find("BigFatFish/Harbor");
        app.studioShader=Shader.Find("BigFatFish/Studio");
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="BigFatFish";
        PlayerSettings.productName="BigFatFish";
        PlayerSettings.bundleVersion=Version;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.bigfatfish.pet");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle=false;
        AssetDatabase.SaveAssets();
    }
    static Material FishMaterial(string name)
    {
        var path=Private+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("BigFatFish/FishToon");
        if(!m) {m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Private+name+".png");
        if(!m.mainTexture) throw new Exception("No texture: "+name);
        var shade=Vector4.one;
        var ink=new Vector4(.04f,.038f,.075f,1);
        float width=.00235f;
        switch(name)
        {
            case "hair":shade=new Vector4(.0674f,.1162f,.3406f,1);ink=new Vector4(.013f,.029f,.17f,1);break;
            case "clothing":shade=new Vector4(.0769f,.0828f,.1753f,1);break;
            case "body":shade=new Vector4(.2969f,.332f,.5508f,1);break;
            case "head":
                shade=new Vector4(.9844f,.7537f,.7537f,1);
                m.SetTexture("_Mask",AssetDatabase.LoadAssetAtPath<Texture2D>(Private+"headWidth.png"));
                break;
            case "expression":width=0;break;
        }
        m.SetVector("_Lit",Vector4.one*(name=="head" ? .9844f : 1));
        m.SetVector("_Shade",shade);
        m.SetVector("_Ink",ink);
        m.SetFloat("_Width",width);
        EditorUtility.SetDirty(m);
        return m;
    }
    [MenuItem("BigFatFish/Preview")]
    public static void Preview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var room=Object.FindObjectOfType<FishRoom>();
        room.Setup();
        var cam=room.View;
        var rt=new RenderTexture(600,696,24){antiAliasing=4};
        cam.targetTexture=rt;
        room.ShowStudio(true);
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        foreach(var sample in new[]{("Reference",0f),("Idle",0f),("Walk",.27f),("Jump",.46f),("Stomp",.35f)})
        {
            room.Pose(sample.Item1,sample.Item2);
            // Batch cameras can render before the next skinning update. Bake the
            // sampled pose for this editor-only snapshot, then restore the rig.
            var temp=new System.Collections.Generic.List<GameObject>();
            foreach(var skin in Object.FindObjectsOfType<SkinnedMeshRenderer>())
            {
                var copy=new GameObject("Snapshot");
                copy.transform.SetParent(skin.transform,false);
                copy.transform.localScale=Vector3.one/skin.transform.lossyScale.x;
                var mesh=new Mesh();
                skin.BakeMesh(mesh);
                copy.AddComponent<MeshFilter>().sharedMesh=mesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                if(skin.name=="head.001")Debug.Log("CHECK bake "+mesh.bounds+" "+copy.transform.lossyScale+" "+copy.GetComponent<MeshRenderer>().bounds);
                skin.enabled=false;
                temp.Add(copy);
            }
            cam.Render();
            foreach(var copy in temp)
            {
                copy.transform.parent.GetComponent<SkinnedMeshRenderer>().enabled=true;
                Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(copy);
            }
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            image.Apply();
            File.WriteAllBytes("../build/"+sample.Item1+".png",image.EncodeToPNG());
            if(sample.Item1=="Reference")
            {
                var icon=new Texture2D(256,256,TextureFormat.RGB24,false);
                icon.ReadPixels(new Rect(172,696-425,256,256),0,0);
                icon.Apply();
                File.WriteAllBytes("../build/PreviewIcon.png",icon.EncodeToPNG());
                Object.DestroyImmediate(icon);
            }
            RenderTexture.active=null;
        }
        cam.targetTexture=null;
        rt.Release();
        Object.DestroyImmediate(image);
        EditorSceneManager.OpenScene(ScenePath);
    }
    public static void Init(){Prepare();Preview();}
    [MenuItem("BigFatFish/Build Windows preview")]
    public static void Windows()=>WindowsPlayer(ScenePath,"../build/Windows-"+Version);
    static void WindowsPlayer(string scene,string folder)
    {
        if(!Resources.Load<GameObject>("Fish")) throw new Exception("Missing private prefab");
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=720;
        PlayerSettings.defaultScreenHeight=828;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.bundleVersion=Version;
        LauncherArt.Bake();
        Directory.CreateDirectory(folder);
        var report=BuildPipeline.BuildPlayer(new[]{scene},folder+"/BigFatFish.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows preview failed");
        Debug.Log("Windows preview built");
    }
    [MenuItem("BigFatFish/Build Android")]
    public static void Build()=>AndroidPlayer(ScenePath,"../build/BigFatFish-"+Version+".apk");
    static void AndroidPlayer(string scene,string output)
    {
        if(!Resources.Load<GameObject>("Fish")) throw new Exception("Missing private prefab");
        Directory.CreateDirectory("../build");
        LauncherArt.Bake();
        PlayerSettings.Android.bundleVersionCode=BuildNumber;
        PlayerSettings.bundleVersion=scene==ScenePath?Version:Version+"-friends";
        var report=BuildPipeline.BuildPlayer(new[]{scene},output,BuildTarget.Android,BuildOptions.None);
        Debug.Log("APK result: "+report.summary.result);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed");
    }
    public static void Friends()
    {
        if(!Application.isBatchMode)throw new Exception("Private build requires batch mode");
        var key=Environment.GetEnvironmentVariable("BIGFATFISH_TRIAL");
        Environment.SetEnvironmentVariable("BIGFATFISH_TRIAL",null);
        if(string.IsNullOrEmpty(key)||!key.StartsWith("sk-")||key.Length<20||key.Any(char.IsWhiteSpace))
            throw new Exception("Missing or invalid test credential");
        // A unique scene prevents incremental builds from reusing a keyed scene in a normal player.
        string copy=Private+"Trial-"+Guid.NewGuid().ToString("N")+".unity";
        if(!AssetDatabase.CopyAsset(ScenePath,copy))throw new Exception("Could not copy the room");
        try{
            TrialScene.Path=copy;TrialScene.Key=key;
            if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android)
                AndroidPlayer(copy,"../build/BigFatFish-Friends-0.6.apk");
            else WindowsPlayer(copy,"../build/Windows-Friends");
            if(!TrialScene.Injected)throw new Exception("Trial scene was not processed");
        }finally{
            TrialScene.Key=TrialScene.Path=null;TrialScene.Injected=false;
            AssetDatabase.DeleteAsset(copy);
        }
    }
}

public sealed class TrialScene : UnityEditor.Build.IProcessSceneWithReport
{
    internal static string Path,Key;
    internal static bool Injected;
    public int callbackOrder=>0;
    public void OnProcessScene(Scene scene,BuildReport report)
    {
        if(report==null||Key==null||scene.path!=Path)return;
        var room=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<FishRoom>(true)).Single();
        var serialized=new SerializedObject(room);
        serialized.FindProperty("friendsKey").stringValue=Key;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Injected=true;
    }
}
