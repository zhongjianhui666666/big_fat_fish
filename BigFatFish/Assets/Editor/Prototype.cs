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
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="BigFatFish";
        PlayerSettings.productName="BigFatFish";
        PlayerSettings.bundleVersion="0.1.0";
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
        if(!m) {m=new Material(Shader.Find("BigFatFish/Harbor"));AssetDatabase.CreateAsset(m,path);}
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Private+name+".png");
        if(!m.mainTexture) throw new Exception("No texture: "+name);
        m.SetFloat("_Shade",.13f);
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
        var rt=new RenderTexture(540,1080,24){antiAliasing=4};
        cam.targetTexture=rt;
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        foreach(var sample in new[]{("Idle",0f),("Walk",.27f),("Jump",.46f),("Stomp",.35f)})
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
            RenderTexture.active=null;
        }
        cam.targetTexture=null;
        rt.Release();
        Object.DestroyImmediate(image);
        EditorSceneManager.OpenScene(ScenePath);
    }
    public static void Init(){Prepare();Preview();}
    [MenuItem("BigFatFish/Build Android")]
    public static void Build()
    {
        if(!Resources.Load<GameObject>("Fish")) throw new Exception("Missing private prefab");
        Directory.CreateDirectory("../build");
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"../build/BigFatFish-0.1.apk",BuildTarget.Android,BuildOptions.None);
        Debug.Log("APK result: "+report.summary.result);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed");
    }
}
