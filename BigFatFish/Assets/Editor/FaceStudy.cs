using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
public static class FaceStudy
{
    public static void Chart()
    {
        // Rebuild the derived controls and compare independently posed expressions.
        AssetDatabase.ImportAsset(FishImport.Source,ImportAssetOptions.ForceUpdate);
        var model=Object.Instantiate(Resources.Load<GameObject>("Fish"));
        var animator=model.GetComponent<Animator>();
        animator.Rebind();animator.Play("Idle",0,0);animator.Update(0);
        model.transform.rotation=Quaternion.Euler(0,180,0);
        var face=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(x=>x.sharedMesh.blendShapeCount>5);
        var mesh=face.sharedMesh;
        var cam=new GameObject().AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.83f,.89f,1);
        cam.orthographic=true;cam.orthographicSize=.244f;
        cam.transform.position=new Vector3(0,.585f,-3);
        cam.targetTexture=new RenderTexture(360,300,24){antiAliasing=4};
        var chart=new Texture2D(1440,1200,TextureFormat.RGB24,false);
        string[] names=new[]{"","laugh","grin","smirk","happy","happyEyes+laugh","happyEyes+grin","happyEyes+smirk","happyEyes","blinkLeft+grin","relaxed","pout","aa","oh","sad","surprised"};
        var holder=new GameObject("Baked");
        holder.transform.SetParent(face.transform,false);
        holder.transform.localScale=Vector3.one/face.transform.lossyScale.x;
        var filtered=holder.AddComponent<MeshFilter>();
        holder.AddComponent<MeshRenderer>().sharedMaterials=face.sharedMaterials;
        var baked=new Mesh();face.enabled=false;
        Debug.Log("MORPH active "+string.Join(", ",names));
        for(int n=0;n<16;n++){
            for(int i=0;i<mesh.blendShapeCount;i++)face.SetBlendShapeWeight(i,0);
            foreach(var key in names[n].Split('+'))if(key.Length>0)face.SetBlendShapeWeight(mesh.GetBlendShapeIndex(key),100);
            face.BakeMesh(baked);filtered.sharedMesh=baked;
            cam.Render();
            RenderTexture.active=cam.targetTexture;
            chart.ReadPixels(new Rect(0,0,360,300),(n%4)*360,(3-n/4)*300);
            RenderTexture.active=null;
        }
        Directory.CreateDirectory("../build");
        File.WriteAllBytes("../build/FaceChart.png",chart.EncodeToPNG());
        cam.targetTexture.Release();
        Object.DestroyImmediate(cam.targetTexture);
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(model);Object.DestroyImmediate(baked);Object.DestroyImmediate(chart);
    }
}
