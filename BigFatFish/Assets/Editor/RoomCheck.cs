using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Command line Play Mode check. Run without -quit so the player loop can advance.
public static class RoomCheck
{
    const string Key="BigFatFish.Check";
    static int step;
    static float start;
    static RenderTexture target;
    static FishRoom room;
    static SkinnedMeshRenderer face;
    static int lastFrame=-1, captureIndex;
    static bool record;
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Room.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void OnReload()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
    }
    static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
        Debug.Log("PASS "+message);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.frameCount<5 || Time.frameCount==lastFrame)return;
        lastFrame=Time.frameCount;
        try
        {
            if(!room)
            {
                room=Object.FindObjectOfType<FishRoom>();
                if(!room || !room.View)return;
                target=new RenderTexture(540,1080,24){antiAliasing=4};
                room.View.targetTexture=target;
                record=Array.IndexOf(Environment.GetCommandLineArgs(),"-recordRoom")>=0;
                if(record)
                {
                    Time.captureFramerate=24;
                    Directory.CreateDirectory("../build/capture");
                }
                face=Array.Find(room.GetComponentsInChildren<SkinnedMeshRenderer>(),r=>r.sharedMesh.blendShapeCount>5);
                start=Time.time;
            }
            float t=Time.time-start;
            void Tap(float x,float y)=>room.Tap(room.View.WorldToScreenPoint(Vector3.zero)+new Vector3(x,y,0)*target.height/(2*room.View.orthographicSize));
            float Weight(string key)=>face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex(key));
            void Capture(string name)
            {
                var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                File.WriteAllBytes("../build/"+name+".png",image.EncodeToPNG());
                RenderTexture.active=null;
                Object.Destroy(image);
            }
            if(record && t>=0 && (step>0 || t>.09f))Capture("capture/"+(captureIndex++).ToString("D4"));
            switch(step)
            {
                case 0 when t>.5f:
                    Check(room.Activity=="Idle","Idle");
                    Capture("Room");
                    Tap(0,.6f);break;
                case 1 when t>.45f:
                    Check(Weight("happy")>80,"Head pat");
                    Capture("Happy");
                    Tap(0,.26f);break;
                case 2 when t>1.74f:
                    Check(room.Activity=="Stomp" && Weight("angry")>90,"Stomp with expression");
                    Capture("Angry");
                    Tap(0,1.14f);
                    Check(room.Activity=="Stomp","Ignore overlapping tap");break;
                case 3 when t>3.65f:
                    Check(room.Activity=="Idle" && Weight("angry")<1,"Recover");
                    Tap(0,1.14f);break;
                case 4 when t>.93f:
                    Check(room.Activity=="Jump" && face.bounds.center.y>.75f,"Jump height");
                    Capture("Air");break;
                case 5 when t>1.4f:
                    Check(room.Activity=="Idle","Jump recover");
                    Tap(-.37f,-.08f);break;
                case 6 when t>.26f:
                    Check(room.Activity=="Walk","Walk");
                    Capture("Step");break;
                case 7 when t>.65f:
                    Check(room.Activity=="Idle" && room.GetComponentInChildren<Animator>().transform.position.x<-.05f,"Walk arrival");
                    Finish(0);return;
                default:return;
            }
            start=Time.time;
            step++;
        }
        catch(Exception ex){Debug.LogException(ex);Finish(1);}
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        EditorApplication.Exit(code);
    }
}
