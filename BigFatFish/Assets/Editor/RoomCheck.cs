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
        CheckStage();
        EditorSceneManager.OpenScene("Assets/Room.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void CheckStage()
    {
        foreach(Show id in Enum.GetValues(typeof(Show))){
            if(id==Show.None)continue;
            var stage=new ShowClock();stage.Start(id);
            float time=0;
            foreach(var cue in PetShows.For(id)){
                if(cue.seconds<=0)throw new InvalidOperationException(id.ToString());
                time+=cue.seconds;
            }
            if(stage.Tick(time+.05f)!=id||stage.Active)throw new InvalidOperationException(id.ToString());
        }
        Check(true,"All scores terminate");
        var c=new ShowClock();c.Start(Show.Draw);c.Tick(1.21f);float checkpoint=c.Time;
        c.Start(Show.Pat,true);c.Tick(1.5f);
        Check(c.Id==Show.Draw&&c.Index==1&&Mathf.Abs(c.Time-checkpoint)<.001f,"Resume the interrupted sketch");
        c.Start(Show.Cross,true);c.Start(Show.Hello);
        Check(c.Suspended==Show.None&&c.Id==Show.Hello,"Explicit replacement clears suspension");
        var life=new PetLife{clock=PetLife.Now};life.Round(-1);life.Round(-1);
        Check(life.streak==-2&&life.echoUnlocked&&life.games==2,"Pet loss streak and local unlock");
        Check(life.Feed(true)&&life.streak==0,"Reconciliation resets streak");
        life.Round(1);life.Round(1);
        Check(life.streak==2&&life.wins==2,"Pet win streak");
        var b=new Noughts();b.Place(0);b.Place(4);b.Place(2);b.Place(3);b.Place(8);
        Check(b.Choose()==5&&!b.Place(2)&&b.Place(5)&&b.Result==1&&!b.Place(1),"Board AI and terminal state");
        b=new Noughts();foreach(int i in new[]{0,1,2,4,3,5,7,6,8})b.Place(i);
        Check(b.Done&&b.Result==0,"Draw without winner");
        string Reply(string action)=>"{\"choices\":[{\"message\":{\"content\":\"{\\\"line\\\":\\\"hello\\\",\\\"action\\\":\\\""+action+"\\\"}\"}}]}";
        Check(PetDialogue.TryParse(Reply("draw"),out var id2,out _)&&id2==PetDialogue.Intent.Draw,"Restricted dialogue dispatch");
        Check(!PetDialogue.TryParse(Reply("delete"),out _,out _)&&!PetDialogue.TryParse("{}",out _,out _),"Unknown dialogue ignored");
    }
    public static void CheckPet()
    {
        long now=PetLife.Now;
        string file=Path.Combine(Application.temporaryCachePath,"pet-"+Guid.NewGuid()+".json");
        try
        {
            var away=new PetLife{clock=now,energy=0,fullness=100};
            Check(away.Save(file),"Save before going offline");
            away=PetLife.Load(file,now+7200);
            Check(away.energy==25&&away.fullness==92,"Two hours offline restores energy but costs fullness");
            away.Advance(now+7200,offline:true);
            away.Advance(now,offline:true);
            Check(away.energy==25&&away.fullness==92,"No duplicate rest or clock rollback");
            away.Advance(now+10800);
            Check(away.energy==23&&away.fullness==88,"Foreground drain resumes");
            away.Advance(now+10800+8*3600,offline:true);
            Check(away.energy==100&&away.fullness==56,"Overnight recovery capped");
            var nap=new PetLife{clock=now,energy=5,activity="Sleep"};
            nap.Advance(now+3600,offline:true);
            Check(nap.energy==29,"Bed rest retains its own rate");
            File.Delete(file);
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
                    var point=room.View.WorldToViewportPoint(room.PetPosition+Vector3.up*.88f);
                    var screen=new Vector2(point.x*Screen.width,point.y*Screen.height);
                    room.Pointer(screen,true);room.Release(screen+Vector2.right*Screen.width*.095f);break;
                case 1 when t>.45f:
                    Debug.Log($"Pat frame {room.Performance}, eyes={Weight("happyEyes"):F1}, smile={Weight("smirk"):F1}");
                    Check(Weight("happyEyes")>80&&Weight("smirk")>65,"Independent smile and happy eyes");
                    Capture("Happy");
                    Tap(0,.26f);step=19;break;
                case 20 when t>.27f:
                    Tap(0,.53f);Check(room.Performance==Show.Huffy,"Escalate second touch");break;
                case 21 when t>.27f:
                    Tap(0,.53f);Check(room.Performance==Show.Cross,"Third touch cues stomp");step=1;break;
                case 2 when t>1.37f:
                    Check(room.Performance==Show.Cross&&Weight("angry")>70,"Stomp with expression");
                    Capture("Angry");break;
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
