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
        CheckPet();
        EditorSceneManager.OpenScene("Assets/Room.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    public static void CheckPet()
    {
        long now=PetLife.Now;
        string file=Path.Combine(Application.temporaryCachePath,"pet-"+Guid.NewGuid()+".json");
        try
        {
            var life=PetLife.Load(file,now);
            life.Advance(now+3600);
            Check(life.fullness==54&&life.energy==72,"Hunger per hour");
            life.Advance(now-3600);
            Check(life.fullness==54&&life.clock==now+3600,"Reversed clock");
            Check(life.Feed(false)&&life.fullness==84,"Cake");
            life.Feel("生闷气",60);
            Check(life.Feed(true)&&life.fullness==99&&life.Feeling=="超开心","Pudding reconciliation");
            Check(life.Feed(false)&&life.fullness==100&&!life.Feed(false),"Fullness ceiling");
            life.Finish("Game",true);
            life.Finish("Read");
            life.Finish("Sleep");
            Check(life.naps==1&&life.energy==88&&life.wins==1&&life.books==1,"Activity settlement");
            life.Advance(now+864000);
            Check(life.caught&&life.raids==1&&life.fullness==20,"One raid after long absence");
            Check(life.Save(file),"Write new save");
            var restart=PetLife.Load(file,life.clock);
            Check(restart.caught&&restart.raids==1&&restart.cakes==2&&restart.puddings==1,"Resume unique event");
            restart.caught=false;
            restart.Advance(life.clock+21600);
            Check(!restart.caught&&restart.raids==1,"Raid cooldown");
            Check(restart.Save(file),"Atomic update");
            var reloaded=PetLife.Load(file,restart.clock);
            Check(!reloaded.caught&&reloaded.fullness==0,"Resume completed event");
            File.WriteAllText(file,"broken");
            Check(PetLife.Load(file,life.clock).games==1,"Recover from backup");
        }
        finally
        {
            foreach(string ext in new[]{"",".bak",".tmp"})File.Delete(file+ext);
        }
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
            void Tap(float x,float y)=>room.Tap(room.View.WorldToScreenPoint(room.PetPosition)+new Vector3(x,y,0)*target.height/(2*room.View.orthographicSize));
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
                    room.Tap(room.View.WorldToScreenPoint(Harbor.Window));break;
                case 4 when t>.93f:
                    Check(room.Activity=="Jump" && face.bounds.center.y>.75f,"Jump height");
                    Capture("Air");break;
                case 5 when t>1.4f:
                    Check(room.Activity=="Idle","Jump recover");
                    Tap(-.27f,-.08f);break;
                case 6 when t>.26f:
                    Check(room.Activity=="Walk","Walk");
                    Capture("Step");break;
                case 7 when t>.92f:
                    Check(room.Activity=="Idle" && room.PetPosition.x<-.05f,"Walk arrival");
                    room.Tap(room.View.WorldToScreenPoint(Harbor.Bed));break;
                case 8 when t>4.7f:
                    Check(room.Activity=="Sleep"&&Weight("blink")>90,"Sleep on bed");
                    Capture("Bed");
                    room.Tap(room.View.WorldToScreenPoint(Harbor.Bed));break;
                case 9 when t>4:
                    Check(room.Activity=="Idle","Wake and come back");
                    room.Tap(room.View.WorldToScreenPoint(Harbor.Desk));break;
                case 10 when t>4:
                    Check(room.Activity=="Read"&&room.Room.book.gameObject.activeSelf,"Read at desk");
                    Capture("Study");break;
                case 11 when t>7:
                    Check(room.Life.books==1,"Read completed");
                    room.Feed(true);break;
                case 12 when t>.7f:
                    Check(room.Activity=="Eat"&&room.Life.puddings==1,"Pudding animation");
                    Capture("Pudding");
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
