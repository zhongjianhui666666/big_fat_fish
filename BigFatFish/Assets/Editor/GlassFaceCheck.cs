using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run with -petCheck -executeMethod GlassFaceCheck.Run (no -quit).
public static class GlassFaceCheck
{
    const string Key="Fish.GlassFaceCheck";
    static readonly string[] moods={"悠闲","气鼓鼓","生闷气","不满","肚子饿","犯困","心虚","好奇","开心","超开心","得意","精神","满足"};
    static FishRoom room;
    static int frame=-1,index;
    static float next;
    static int failures;
    public static void Run()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-petCheck")<0)throw new Exception("Use -petCheck for isolated data");
        EditorSceneManager.OpenScene("Assets/Room.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void Bind(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Finish(int code){
        EditorApplication.update-=Tick;SessionState.SetBool(Key,false);
        EditorApplication.Exit(code);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying||Time.frameCount<6||frame==Time.frameCount)return;
        frame=Time.frameCount;
        try{
            if(!room){
                room=UnityEngine.Object.FindObjectOfType<FishRoom>();
                if(!room||room.Hud==null)return;
                if(!room.Checking)throw new Exception("Not in test mode");
                Time.captureFramerate=30;
                typeof(PetHud).GetMethod("Open",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(room.Hud,new object[]{PetHud.Panel.Games});
                room.Life.Feel(moods[0],90);
                next=Time.time+2;
                return;
            }
            if(Time.time<next)return;
            var cam=GameObject.Find("Live portrait").GetComponent<Camera>();
            cam.Render();
            var prior=RenderTexture.active;
            RenderTexture.active=cam.targetTexture;
            var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,256,256),0,0);
            RenderTexture.active=prior;
            Directory.CreateDirectory("../build/faces");
            File.WriteAllBytes("../build/faces/"+index+".png",tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            var face=Array.Find(room.GetComponentsInChildren<SkinnedMeshRenderer>(),r=>r.sharedMesh.GetBlendShapeIndex("smirk")>=0);
            float Weight(string name)=>face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex(name));
            float mouth=0;
            foreach(string name in new[]{"pout","smirk","grin","laugh","ou","aa","surprised"})mouth+=Weight(name);
            string mood=index<moods.Length?moods[index]:"Huffy";
            Debug.Log($"GLASS {mood} mouth {mouth} smirk {Weight("smirk")} pout {Weight("pout")}");
            if(mouth>101||Weight("smirk")>15&&Weight("pout")>15)failures++;
            if(index==moods.Length){
                if(room.Performance!=Show.Huffy||Weight("pout")<60)failures++;
                Debug.Log("Glass face failures "+failures);
                Finish(failures==0?0:1);return;
            }
            if(room.Life.Feeling!=mood||mouth<10)failures++;
            if(mood=="气鼓鼓"&&(Weight("angry")<40||Weight("pout")<60))failures++;
            if(++index==moods.Length)room.Perform(Show.Huffy,true);
            else room.Life.Feel(moods[index],90);
            next=Time.time+.52f;
        }catch(Exception e){Debug.LogException(e);Finish(1);}
    }
}
