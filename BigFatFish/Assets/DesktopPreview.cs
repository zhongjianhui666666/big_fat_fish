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
        if(GetComponent<FishRoom>().Checking&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-animationConsole")<0)StartCoroutine(CabinTour());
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
    // Optional deterministic capture of rendered frames and synthesized cue sounds only.
    // Never touches microphone samples, system audio or a real save.
    System.IO.FileStream recording;
    float[] mix;
    int captured;
    void Mix(AudioClip clip)
    {
        int at=captured*22050/24;
        float[] data=new float[clip.samples];
        clip.GetData(data,0);
        float gain=clip.name=="Fish chatter"?GetComponent<FishRoom>().Voice.volume*.01f:1;
        for(int i=0;at+i<mix.Length;i++){
            int sample=(int)((long)i*clip.frequency/22050);
            if(sample>=data.Length)break;
            mix[at+i]+=data[sample]*gain;
        }
    }
    IEnumerator Record()
    {
        Time.captureFramerate=24;
        mix=new float[22050*60];
        recording=System.IO.File.Create("Show.rgb");
        GetComponent<FishRoom>().PreviewTone+=Mix;
        var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var eof=new WaitForEndOfFrame();
        while(recording!=null){
            yield return eof;
            if(recording==null)break;
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            var data=frame.GetRawTextureData();
            recording.Write(data,0,data.Length);captured++;
        }
        Destroy(frame);
    }
    void EndRecording()
    {
        if(recording==null)return;
        recording.Dispose();recording=null;
        GetComponent<FishRoom>().PreviewTone-=Mix;
        var bytes=new byte[Mathf.Min(mix.Length,captured*22050/24)*4];
        System.Buffer.BlockCopy(mix,0,bytes,0,bytes.Length);
        System.IO.File.WriteAllBytes("Show.pcm",bytes);
        Debug.Log($"Recorded {captured} frames at {Screen.width}x{Screen.height}");
    }
    IEnumerator CabinTour()
    {
        Application.runInBackground=true;
        var room=GetComponent<FishRoom>();
        int errors=0;
        void Tap(Vector3 p)
        {
            var q=scene.WorldToViewportPoint(p);
            var pixel=new Vector2(q.x*Screen.width,q.y*Screen.height);
            room.Pointer(pixel,true);room.Release(pixel);
        }
        void GlassTile(int row,int col){
            var safe=Screen.safeArea;
            float scale=room.Hud.Pixels;
            float height=(room.Hud.EdgePixel-safe.yMin)/scale-87;
            float step=Mathf.Min(82,(height-52)/4);
            float dy=43+Mathf.Max(0,(height-52-step*4)*.4f)+step*(row+.5f);
            var point=new Vector2(safe.center.x+(col==0?-90:90)*scale,room.Hud.EdgePixel-dy*scale);
            room.Pointer(point,true);room.Release(point);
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
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-voiceCheck")>=0){
            Application.runInBackground=true;
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-recordStage")>=0;
            var bounds=Screen.safeArea;
            float u=Mathf.Min(bounds.width/420,bounds.height/475);
            float h=bounds.height/u;
            void Press(float x,float bottom){
                var pos=new Vector2(bounds.center.x+(x-210)*u,bounds.yMin+bottom*u);
                room.Pointer(pos,true);room.Release(pos);
            }
            void Expect(bool good,string label){if(!good){Debug.LogError("Voice test: "+label);errors++;}}
            var plan=new FishSpeech("没饭了？没饭了！没饭了……",room.Voice);
            Expect(plan.notes.Count==9&&plan.notes[2].glide==5&&plan.notes[8].glide==-4,"intonation");
            var data=plan.Render(0,9,0,plan.length);
            using(var writer=new System.IO.BinaryWriter(System.IO.File.Create("fish-test.pcm")))
                foreach(var a in data)writer.Write(a);
            Expect(new FishSpeech("鲸鱼 ABC 123 <svg><path/></svg>",room.Voice).notes.Count==4,"syllables");
            room.FinishVoice();
            if(film)StartCoroutine(Record());
            room.ToggleNight();
            yield return Snap("VoiceRoom","Idle",.47f);
            Expect(room.Speaking&&room.Caption(room.Message).Length<room.Message.Length,"room reveal");
            yield return new WaitForSeconds(1.55f);
            Press(133,45);
            yield return Snap("VoiceHello","Idle",1.5f);
            Expect(room.Speaking,"greeting");
            yield return new WaitForSeconds(1.9f);
            string line="真的？布丁是给我的！就一口……";
            room.AcceptChat("给你留了蓝莓布丁。",PetDialogue.Intent.Shy,line);
            yield return Snap("VoiceChat","Idle",.68f);
            Expect(room.Speaking&&room.Caption(line).Length<line.Length,"chat reveal");
            yield return new WaitForSeconds(1.95f);
            Expect(!room.Speaking&&room.Caption(line)==line,"complete");
            Press(210,h-65);
            yield return Snap("VoicePoke","Idle",.47f);
            Expect(room.Speaking,"tap");
            yield return new WaitForSeconds(2.25f);
            Press(170,166);
            room.AcceptChat("认真模式呢？",PetDialogue.Intent.Speak,"认真模式下，我会安静地把步骤写给你。");
            Expect(room.Hud.Deep&&!room.Speaking,"quiet");
            yield return Snap("VoiceDeep","Idle",.85f);
            Press(364,45);
            yield return Snap("VoiceSettings","Idle",.82f);
            GlassTile(1,1);
            float top=h-(h-459)*.5f;
            yield return Snap("VoicePanel","Idle",.4f);
            Expect(room.Hud.Current==PetHud.Panel.Voice,"settings");
            Press(162,top-142);
            Expect(room.Voice.pitch<0,"slider");
            Press(256,top-344);
            yield return Snap("VoiceDemo","Idle",.56f);
            Expect(room.Speaking,"preview");
            yield return new WaitForSeconds(2.15f);
            if(film)EndRecording();
            Press(98,top-344);
            Expect(room.Voice.pitch==0,"reset");
            Press(275,top-24);
            room.PreviewVoice();
            Expect(!room.Voice.enabled&&!room.Speaking,"disable");
            Press(275,top-24);room.Life.muted=true;room.PreviewVoice();
            Expect(room.Voice.enabled&&!room.Speaking,"master mute");
            room.Life.muted=false;room.Hud.Close();
            var longText=new string('鱼',85);
            room.Voice.speed=180;
            room.Speak(longText);
            yield return new WaitForSeconds(5.1f);
            Expect(room.Speaking&&room.Caption(longText).Length>64,"long reply continues");
            room.FinishVoice();
            Expect(room.Caption(longText)==longText,"skip");
            room.Perform(Show.Even);
            Expect(room.Speaking,"board dialogue");
            room.Speak("新的台词！");
            Expect(!room.IsReading(longText)&&room.Speaking,"interrupt");
            room.FinishVoice();
            Debug.Log("Voice checks failed: "+errors);Application.Quit(errors);yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-deskCheck")>=0){
            var life=room.Life;
            Application.runInBackground=true;
            void Trap(string msg,string stack,LogType type){
                if(type==LogType.Exception||type==LogType.Error)errors++;
            }
            Application.logMessageReceived+=Trap;
            var bounds=Screen.safeArea;
            float hudUnit=Mathf.Min(bounds.width/420,bounds.height/475);
            room.Hud.Click(new Vector2(bounds.center.x+133*hudUnit,bounds.yMin+45*hudUnit));
            if(room.Hud.Current!=PetHud.Panel.Settings)errors++;
            yield return new WaitForSeconds(1.2f);GlassTile(3,1);
            if(!room.DeskOpen){Debug.LogError("Failed to open animation desk");Application.Quit(1);yield break;}
            var seen=new System.Collections.Generic.HashSet<Show>();
            for(int group=0;group<FishRoom.Samples.Length;group++){
                room.DeskGroup=group;
                for(int i=0;i<FishRoom.Samples[group].Length;i++){
                    room.DeskPlay(i);
                    var sample=room.Selection;
                    seen.Add(sample.show);
                    yield return null;
                    if(room.Performance!=sample.show||room.Activity!=sample.activity||sample.length<=0){
                        Debug.LogError("Bad sample "+sample.title);errors++;
                    }
                }
            }
            foreach(Show id in System.Enum.GetValues(typeof(Show)))if(!seen.Contains(id)){Debug.LogError("Missing "+id);errors++;}
            room.DeskGroup=0;room.DeskPlay(0);
            yield return Snap("DeskDance","Idle",1.28f);
            room.DeskPause(true);float time=room.DeskTime;
            yield return new WaitForSecondsRealtime(.28f);
            if(room.DeskTime!=time||room.MusicPlaying)errors++;
            room.DeskPause(false);room.DeskRate(.5f);
            yield return new WaitForSecondsRealtime(.5f);
            if(!room.MusicPlaying||room.DeskTime-time>.45f||room.DeskTime-time<.12f)errors++;
            void Press(float x,float bottom)=>room.Hud.DeskPanel(new Vector2(bounds.center.x+(x-210)*room.DeskUnit,bounds.yMin+bottom*room.DeskUnit));
            Press(378,137);Press(207,101);Press(62,66);
            if(room.Rate!=2||room.Performance!=Show.Share)errors++;
            yield return Snap("DeskMeal","Idle",3.9f);
            room.DeskGroup=1;room.DeskLoop=true;room.DeskPlay(1);
            yield return new WaitForSeconds(1.65f);
            if(room.DeskTime>=1||room.Performance!=Show.Squint||room.MusicPlaying)errors++;
            room.DeskPause(true);room.DeskExit();
            if(room.Life!=life||Time.timeScale!=1||room.DeskOpen||room.Performance!=Show.None)errors++;
            yield return Snap("DeskReturn","Idle",.3f);
            Application.logMessageReceived-=Trap;
            Debug.Log($"Console checks failed: {errors}, show IDs: {seen.Count}");
            Application.Quit(errors==0?0:1);yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-chatCheck")>=0){
            void ChatFailure([System.Runtime.CompilerServices.CallerLineNumber] int line=0){
                errors++;Debug.LogError($"Chat check line {line}, panel {room.Hud.Current}, {Screen.width}x{Screen.height}");
            }
            Application.runInBackground=true;
            var bounds=Screen.safeArea;
            float u=Mathf.Min(bounds.width/420,bounds.height/475);
            void Click(float x,float bottom)=>room.Hud.Click(new Vector2(bounds.center.x+(x-210)*u,bounds.yMin+bottom*u));
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-recordStage")>=0;
            if(film){StartCoroutine(Record());yield return new WaitForSeconds(.65f);}
            room.Memory.Add("准备好了吗？","随时可以！今天要研究什么？");
            Click(133,45);
            yield return Snap("JumpGlass","Idle",.19f);
            yield return Snap("Rising","Idle",.16f);
            yield return Snap("Glass","Idle",.85f);
            var temp=System.IO.Path.Combine(Application.temporaryCachePath,"memory-"+System.Guid.NewGuid()+".json");
            var saved=ChatMemory.Load(temp);
            if(!saved.Edit("蓝莓")||!saved.Edit("鲸鱼")||ChatMemory.Load(temp).notes.Count!=2)ChatFailure();
            if(!saved.Edit(null,0)||ChatMemory.Load(temp).notes.Count!=1)ChatFailure();
            if(!saved.Edit(null)||ChatMemory.Load(temp).notes.Count!=0)ChatFailure();
            System.IO.File.Delete(temp);
            System.IO.File.WriteAllText(temp,"{\"notes\":[\"喜欢蓝莓布丁\"]}");
            saved=ChatMemory.Load(temp);
            bool Includes(string value)=>PetDialogue.Payload("我喜欢什么",room.Life,saved,false).Contains(value);
            if(saved.notes.Count!=1||Includes("蓝莓布丁"))ChatFailure();
            string id=saved.notes[0].id;
            if(!saved.Configure("用短句回答",true,true,false))ChatFailure();
            saved=ChatMemory.Load(temp);
            if(!Includes("蓝莓布丁")||!Includes("用短句回答")||saved.notes[0].id!=id)ChatFailure();
            saved.Add("记住蓝莓布丁","蓝莓布丁");
            if(!saved.Edit("喜欢草莓",0,true)||Includes("蓝莓布丁")||Includes("草莓")||saved.recent.Count!=1)ChatFailure();
            if(!saved.Edit(null,0)||ChatMemory.Load(temp).notes.Count!=0)ChatFailure();
            for(int i=0;i<50;i++)saved.Add(i==0?"深海花园":$"问题{i}",new string('鲸',200));
            saved=ChatMemory.Load(temp);
            if(saved.recent.Count!=51||Includes("蓝莓布丁")||!Includes("问题49")||
                !PetDialogue.Payload("深海花园",room.Life,saved,false).Contains("问：深海花园"))ChatFailure();
            string exported=saved.Export(false);
            var restored=ChatMemory.Load(null);
            if(!restored.Merge(restored.Preview(exported),true)||restored.recent.Count!=51||
                restored.Preview(exported).turns.Count!=0||!restored.Eligible(restored.recent[50])||restored.Eligible(restored.recent[0]))ChatFailure();
            saved.Remove(1);
            if(ChatMemory.Load(temp).recent.Count!=50)ChatFailure();
            saved.Remove();
            if(ChatMemory.Load(temp).recent.Count!=0)ChatFailure();
            saved.Edit("喜欢提琴");
            if(!restored.Merge(restored.Preview(saved.Export(true)),false)||!restored.notes[0].local)ChatFailure();
            saved.Add("我的宠物叫豆花","记住啦");
            saved.Add("（轻轻戳了戳大肥鱼）","不许戳！",null,true);
            var batch=saved.Pending(saved.Current.id,false);
            string recapInput=PetDialogue.RecapRequest(saved,batch);
            const string mockRecap="{\"choices\": [{\"message\": {\"content\": \"{\\\"title\\\": \\\"养宠日常\\\", \\\"summary\\\": \\\"准备买猫玩具\\\", \\\"changes\\\": [{\\\"scope\\\": \\\"shared\\\", \\\"key\\\": \\\"宠物\\\", \\\"value\\\": \\\"宠物叫豆花\\\", \\\"row\\\": 1, \\\"op\\\": \\\"set\\\"}]}\"}}]}";
            if(!recapInput.Contains("豆花")||recapInput.Contains("不许戳")||
                !PetDialogue.ReadRecap(mockRecap,saved,batch))ChatFailure();
            if(!saved.OpenTopic(null)||saved.recent.Count!=0||!Includes("宠物叫豆花")||Includes("准备买猫玩具"))ChatFailure();
            string second=saved.Current.id;
            saved.Add("独立话题","收到");
            saved=ChatMemory.Load(temp);
            if(saved.Current.id!=second||!Includes("独立话题")||saved.Topics.Count!=2)ChatFailure();
            if(!saved.OpenTopic("main")||!Includes("准备买猫玩具")||Includes("独立话题")||saved.recent.Count!=2)ChatFailure();
            if(!saved.SetAI(false)||Includes("准备买猫玩具")||saved.Pending(saved.Current.id,true)!=null)ChatFailure();
            if(!saved.SetAI(true)||!saved.DeleteTopic(second)||!Includes("豆花")||!saved.ForgetFact(0))ChatFailure();
            saved=ChatMemory.Load(temp);
            if(Includes("豆花")||saved.FactCount!=0||!saved.ClearAI()||
               PetDialogue.ReadRecap(mockRecap,saved,batch)||Includes("豆花"))ChatFailure();
            saved.Remove();
            System.IO.File.Delete(temp+".chat.jsonl");
            var match=new GomokuSnapshot{action=GomokuAction.End,outcome=GameOutcome.Loss,moves=31,petBlocks=2};
            var fact=new PetEvent<GomokuSnapshot>(System.Guid.NewGuid(),32,GameActor.Visitor,GameActor.Pet,match);
            if(!saved.Record(fact)||saved.Record(fact))ChatFailure();
            var days=new PetLife{clock=PetLife.Now};
            days.RememberDay("吃了焦糖布丁");
            saved.Add("一起画水母","好呀");
            saved.Add("不应进入日记","仅本机",null,true);
            if(!saved.Configure(saved.Persona,saved.Share,true,true))ChatFailure();
            var leaf=saved.Pages(days)[0];
            if(!leaf.games.Contains("你赢")||!leaf.Material(true).Contains("水母")||
                leaf.Material(true).Contains("不应进入")||leaf.Material(true).Contains("五子棋")||
                leaf.Material(false).Contains("布丁")||!leaf.Local().Contains("布丁"))ChatFailure();
            if(saved.WriteLeaf(leaf,"编造",saved.Revision)||saved.WriteLeaf(leaf,"{\"quote\":\"水母\",\"events\":[99]}",saved.Revision)||
               !saved.WriteLeaf(leaf,"{\"quote\":\"水母\",\"events\":[1]}",saved.Revision)||ChatMemory.Load(temp).Written(leaf)?.Contains("布丁")!=true)ChatFailure();
            errors+=MemoryChecks.Run();
            int oldRevision=saved.Revision;
            saved.Remove();
            if(saved.Written(leaf)!=null||saved.WriteLeaf(leaf,"旧日记",oldRevision))ChatFailure();
            System.IO.File.Delete(temp+".chat.jsonl");
            saved=ChatMemory.Load(temp);
            if(ChatMemory.IsGameQuery("上次输入的内容是什么")||ChatMemory.IsGameQuery("上次玩了几次")||
                !ChatMemory.IsGameQuery("上次谁赢了？")||!ChatMemory.IsGameQuery("昨天五子棋谁赢了？"))ChatFailure();
            string answer=saved.GameAnswer("上局谁赢了",System.DateTime.Today);
            if(!answer.Contains("你赢")||!answer.Contains("2 次")||saved.TakeOpening(PetLife.Now)==null||
                ChatMemory.Load(temp).TakeOpening(PetLife.Now)!=null)ChatFailure();
            if(!saved.ForgetGame(0)||ChatMemory.Load(temp).Matches.Count!=0)ChatFailure();
            System.IO.File.Delete(temp);
            room.SendChat("记住：叫我小岚");
            room.SendChat("你应该叫我什么？");
            if(room.Memory.recent.Count<2||!room.Memory.recent[room.Memory.recent.Count-1].answer.Contains("小岚")||
                PetDialogue.Payload("你好",room.Life,room.Memory,false).Contains("小岚"))ChatFailure();
            room.Memory.Edit(null);
            room.Memory.Remove();
            room.Memory.Configure(ChatMemory.DefaultPersona,true,true,true);
            room.Memory.Add("准备好了吗？","随时可以！");
            room.SendChat("记住：我喜欢蓝莓布丁");
            if(room.Memory.notes.Count!=1||room.Memory.recent.Count!=2)ChatFailure();
            if(film)yield return new WaitForSeconds(1.86f);
            room.AcceptChat("你还记得我喜欢什么吗？",PetDialogue.Intent.Shy,"当然是蓝莓布丁！这次我保证不偷吃。");
            yield return Snap("Chatting","Idle",1.25f);
            Click(173,166);
            if(!room.Hud.Deep)ChatFailure();
            room.AcceptChat("勾股定理怎么用？",PetDialogue.Intent.Speak,@"### 勾股定理
两边消去 \(2ab\)，得到
\[a^2+b^2=c^2\]
**常见例子**
- \((3,4,5)\)：\(3^2+4^2=9+16=5^2\)
- \((5,12,13)\)：\(5^2+12^2=13^2\)
求斜边：\(c=\sqrt{a^2+b^2}\)
\[\frac{a+b}{2}\times\pi\]");
            yield return Snap("Formula","Idle",film?2:.28f);
            room.AcceptChat("画一只小鲸鱼",PetDialogue.Intent.Smile,"给你画了个正在晒太阳的我！\n\u0060\u0060\u0060svg\n<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 300 160'><rect width='300' height='160' rx='18' fill='#e3f4ff'/><circle cx='48' cy='37' r='19' fill='#ffd271'/><path fill='#8ed7f4' d='M0 110 Q45 94 90 110 T180 110 T270 110 L300 100 V160 H0 Z'/><path fill='#5088db' d='M60 93 C66 24 159 16 190 81 Q210 108 230 67 Q220 32 200 37 Q231 23 239 49 Q255 22 275 34 Q267 68 242 68 Q215 141 117 133 Q48 128 60 93Z'/><path fill='#ffffff' d='M60 97 Q118 143 218 103 Q180 144 99 132 Q58 125 60 97Z'/><circle cx='94' cy='81' r='6' fill='#26365e'/><circle cx='96' cy='79' r='2' fill='white'/><ellipse cx='108' cy='93' rx='10' ry='5' fill='#ffb2ac'/><path stroke='#448aea' stroke-width='5' stroke-linecap='round' fill='none' d='M123 44 Q113 12 94 18 M123 44 Q128 14 148 17'/></svg>\n\u0060\u0060\u0060");
            yield return Snap("Sketch","Idle",film?2:.35f);
            var sample=new Texture2D(72,72,TextureFormat.RGB24,false);
            for(int x=0;x<72;x++)for(int y=0;y<72;y++)sample.SetPixel(x,y,(x-36)*(x-36)+(y-36)*(y-36)<500?Color.red:Color.white);
            sample.Apply();
            var png=sample.EncodeToPNG();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"circle.png"),png);
            room.Hud.Attach(png);
            Destroy(sample);
            if(!room.Hud.Photo)ChatFailure();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-pickerCheck")>=0){
                Click(51,125);
                if(room.Hud.Photo)ChatFailure();
                Click(51,125);
                if(!room.Hud.Photo||room.Hud.Photo.width!=72)ChatFailure();
            }
            string vision=PetDialogue.Payload("只回答图片中图案的形状和颜色。",room.Life,ChatMemory.Load(null),false,room.Hud.Photo);
            if(!vision.Contains("image_url"))ChatFailure();
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"vision.json"),vision);
            bool replay=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-chatReplay")>=0;
            if(replay){
                Click(69,166);
                string Reply(string name)=>System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),name+"-reply.json"));
                yield return Snap("Photo","Idle",film?.8f:.15f);
                if(PetDialogue.AnswerText(Reply("vision"),false,out var face,out var result))
                    room.AcceptChat("图案是什么形状和颜色？",face,result,room.Hud.Photo);
                else ChatFailure();
                yield return Snap("PhotoSent","Idle",film?1.5f:.2f);
                if(PetDialogue.AnswerText(Reply("whale"),false,out face,out result))
                    room.AcceptChat("用 SVG 画一条微笑的小蓝鲸",face,result);
                else ChatFailure();
                yield return Snap("Whale","Idle",film?1.7f:.4f);
                Click(173,166);
            }else if(!film){
                yield return Snap("Photo","Idle",.15f);
                room.AcceptChat("这是什么形状？",PetDialogue.Intent.Smile,"红色的圆！",room.Hud.Photo);
                yield return Snap("PhotoSent","Idle",.15f);
            }else room.Hud.ForgetPhoto();
            if(ChatSketch.Render("<svg><script/></svg>")!=null)ChatFailure();
            int before=room.Memory.recent.Count;
            Click(210,bounds.height/u-64);
            if(room.Memory.recent.Count!=before+1)ChatFailure();
            yield return Snap("Poke","Idle",.45f);
            if(film)yield return new WaitForSeconds(.6f);
            float headY=Mathf.Clamp(bounds.height/u*.255f,119,199);
            Vector2 RimPoint(float v)=>new Vector2(bounds.center.x,bounds.yMax-(Mathf.Lerp(headY,6,v)+10)*u);
            IEnumerator DragRim(bool up){
                room.Pointer(RimPoint(up?0:1),true);
                for(int i=1;i<=18;i++){
                    float t=i/18f;
                    room.Pointer(RimPoint(up?t:1-t),false);
                    if(i==12&&up)yield return Snap("Peeking","Idle",.04f);
                    yield return new WaitForSeconds(.025f);
                }
                room.Release(RimPoint(up?1:0));
            }
            yield return DragRim(true);
            yield return Snap("AvatarFlight","Idle",.09f);
            yield return Snap("Avatar","Idle",.68f);
            if(room.Hud.Transfer<1||!room.FaceIcon)ChatFailure();
            if(film)yield return new WaitForSeconds(.75f);
            yield return DragRim(false);
            yield return Snap("Restored","Idle",.36f);
            if(room.Hud.Lift>0||room.Hud.Transfer>0)ChatFailure();
            if(film){
                Click(379,bounds.height/u-headY-19);
                yield return Snap("Returning","Idle",.23f);
                yield return Snap("Returned","Idle",.65f);
                if(room.AtGlass||room.FaceIcon)ChatFailure();
                EndRecording();Click(133,45);yield return new WaitForSeconds(1.25f);
            }
            var path=System.IO.Path.GetDirectoryName(Application.dataPath);
            foreach(bool deep in new[]{false,true}){
                var request=PetDialogue.Payload(deep?"13 × 17 等于多少？再说出我喜欢的甜品。":"我喜欢的甜品是什么？",room.Life,room.Memory,deep);
                if(!request.Contains("蓝莓布丁")||!request.Contains(deep?"enabled":"disabled"))ChatFailure();
                System.IO.File.WriteAllText(System.IO.Path.Combine(path,deep?"deep.json":"light.json"),request);
            }
            if(!PetDialogue.AnswerText("{\"choices\":[{\"message\":{\"content\":\"[shy] 好吃！\"}}]}",false,out var action,out var value)||value!="好吃！"||action!=PetDialogue.Intent.Shy)ChatFailure();
            room.AcceptChat("做个表格",PetDialogue.Intent.Speak,"## 今日观察\n| 项目 | 数量 |\n|---|---|\n| 蓝莓 | 3 颗 |\n> 偷吃一颗。\n```cs\nint left = 3 - 1;\n```" );
            yield return Snap("Table","Idle",.1f);
            room.AcceptChat("怎么解这道题？",PetDialogue.Intent.Speak,new string('鱼',1250));
            yield return Snap("LongReply","Idle",.38f);
            Click(160,235);room.Hud.ScrollChat(new Vector2(bounds.center.x,bounds.yMin+350*u));
            yield return Snap("Scroll","Idle",.1f);
            yield return DragRim(true);
            yield return Snap("Pinned","Idle",.7f);
            Click(364,45);yield return new WaitForSeconds(1.5f);GlassTile(0,1);
            if(room.Hud.Current!=PetHud.Panel.Memory)ChatFailure();
            yield return Snap("Notes","Idle",.4f);
            float listTop=bounds.height/u*.5f+215;
            float editorTop=bounds.height/u-Mathf.Max(0,(bounds.height/u-481)/2);
            Click(83,listTop-22);
            yield return Snap("Persona","Idle",.25f);
            Click(68,editorTop-22);
            Click(135,listTop-145);
            yield return Snap("NoteEdit","Idle",.25f);
            Click(140,editorTop-215);
            Click(210,editorTop-365);
            if(room.Memory.notes.Count!=1||!room.Memory.notes[0].local)ChatFailure();
            Click(200,listTop-22);
            yield return Snap("Backup","Idle",.25f);
            Click(78,listTop-20);
            room.Memory.Record(fact);
            Click(321,listTop-60);
            yield return Snap("AiMemory","Idle",.25f);
            Click(69,editorTop-20);
            Click(242,listTop-60);
            yield return Snap("Matches","Idle",.25f);
            room.Hud.Close();
            int oldCount=room.Memory.recent.Count;
            for(int i=0;i<15;i++)room.Memory.Add("a","b");
            if(room.Memory.recent.Count!=oldCount+15)ChatFailure();
            room.Memory.Edit(null);
            if(room.Memory.notes.Count!=0||room.AtGlass)ChatFailure();
            Debug.Log("Chat checks failed: "+errors);Application.Quit(errors);yield break;
        }
        bool acting=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-acting")>=0;
        bool dances=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-dances")>=0;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-recordStage")>=0&&(acting||dances||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-stageCheck")>=0))
            StartCoroutine(Record());
        yield return Snap("Home","Idle",.6f);
        if(dances&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-spring")>=0){
            room.Life.Feel("超开心",60);
            room.RequestDance();
            yield return Snap("SpringStart","Idle",1.12f);
            if(room.Performance!=Show.SpinDance||!room.MusicPlaying)errors++;
            yield return Snap("SpringTurn","Idle",1.18f);
            yield return new WaitForSeconds(22.1f);
            if(room.Performance!=Show.None||room.MusicPlaying)errors++;
            EndRecording();
            room.RequestDance();
            yield return new WaitForSeconds(.2f);
            if(room.Performance!=Show.FinDance||!room.PlayingFin)errors++;
            room.RequestDance();
            yield return new WaitForSeconds(.25f);
            if(!room.MusicPlaying)errors++;
            room.Perform(Show.Curious,true);
            if(room.MusicPlaying)errors++;
            Debug.Log("Spring checks failed: "+errors);
            Application.Quit(errors==0?0:1);
            yield break;
        }
        if(dances){
            Application.runInBackground=true;
            room.Life.Feel("得意",60);
            if(!room.TryMoodIdle()||room.Performance!=Show.FinDance)errors++;
            yield return Snap("Fin","Idle",1.31f);
            if(!room.PlayingFin)errors++;
            yield return Snap("Tail","Idle",2.86f);
            yield return Snap("Hit","Idle",1.49f);
            for(int round=2;round<=PetShows.FinRounds;round++){
                yield return new WaitForSeconds(PetShows.FinCycle);
                if(!room.PlayingFin||room.Performance!=Show.FinDance)errors++;
                Debug.Log($"Fin round {round}: {room.Performance}, music={room.PlayingFin}");
            }
            float deadline=Time.time+3.2f;
            while(room.Performance==Show.FinDance&&Time.time<deadline)yield return null;
            Debug.Log($"Fin ending: {room.Performance}, music={room.MusicPlaying}");
            if(room.Performance!=Show.None||room.MusicPlaying||room.TryMoodIdle())errors++;
            yield return new WaitForSeconds(.4f);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fin")>=0){
                EndRecording();
                room.RequestDance();
                yield return new WaitForSeconds(.3f);
                if(!room.MusicPlaying||room.PlayingFin){Debug.LogError("Spin switch failed");errors++;}
                room.RequestDance();
                yield return new WaitForSeconds(.3f);
                if(!room.PlayingFin){Debug.LogError("Fin switch failed");errors++;}
                room.Perform(Show.Curious,true);
                if(room.MusicPlaying)errors++;
                Debug.Log("Fin checks failed: "+errors);
                Application.Quit(errors==0?0:1);
                yield break;
            }
            room.Life.Feel("超开心",60);
            var area=Screen.safeArea;
            float unit=Mathf.Min(area.width/420,area.height/475);
            Vector2 badge=new Vector2(area.center.x+104*unit,area.yMax-30*unit);
            room.Pointer(badge,true);room.Release(badge);
            if(room.Performance!=Show.SpinDance)errors++;
            yield return Snap("Swivel","Idle",.97f);
            yield return Snap("Carousel","Idle",1.91f);
            yield return new WaitForSeconds(21.4f);
            if(room.Performance!=Show.None)errors++;
            foreach(var pair in new[]{("满足",Show.Belly),("生闷气",Show.Bluff),("犯困",Show.Snooze)}){
                room.Life.Feel(pair.Item1,60);
                room.Perform(pair.Item2);
                yield return new WaitForSeconds(4.3f);
                if(room.Performance!=Show.None)errors++;
            }
            EndRecording();
            room.RequestDance();
            if(room.Performance!=Show.FinDance)errors++;
            yield return new WaitForSeconds(1);
            room.RequestDance();
            if(room.Performance!=Show.SpinDance)errors++;
            yield return new WaitForSeconds(1);
            room.Perform(Show.Curious,true);
            yield return new WaitForSeconds(2.6f);
            if(room.Performance!=Show.None)errors++;
            Debug.Log("Dance checks failed: "+errors);
            Application.Quit(errors>0?1:0);
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fringeCheck")>=0){
            var bones=room.GetComponentsInChildren<Transform>();
            var left=System.Array.Find(bones,x=>x.name=="LiuHai.L");
            var right=System.Array.Find(bones,x=>x.name=="LiuHai.R");
            if(!left||!right){Debug.LogError("Missing fringe");Application.Quit(1);yield break;}
            var l=left.localRotation;var r=right.localRotation;
            float peak=0;
            float Drift()=>Mathf.Max(Quaternion.Angle(l,left.localRotation),Quaternion.Angle(r,right.localRotation));
            Time.captureFramerate=60;
            for(int i=0;i<6;i++){
                room.Perform(Show.Squint);
                for(int j=0;j<60;j++){
                    yield return new WaitForEndOfFrame();
                    peak=Mathf.Max(peak,Drift());
                    if(j==43&&i==5)ScreenCapture.CaptureScreenshot("Wink.png");
                }
            }
            yield return Snap("AfterWink","Idle",1.4f);
            Debug.Log($"Fringe peak {peak:F3} settled {Drift():F3}");
            Application.Quit(peak>2.1f||Drift()>.25f||errors>0?1:0);
            yield break;
        }
        void Button(float x,float bottom,PetHud.Panel expected)
        {
            var safe=Screen.safeArea;
            float u=Mathf.Min(safe.width/420,safe.height/475);
            room.Pointer(new Vector2(safe.center.x+(x-210)*u,safe.yMin+bottom*u),true);
            if(room.Hud.Current!=expected){Debug.LogError($"Menu {room.Hud.Current} expected {expected}");errors++;}
        }
        IEnumerator PickGame(int index,PetHud.Panel expected)
        {
            float deadline=Time.unscaledTime+6;
            while(!room.Hud.GlassReady&&Time.unscaledTime<deadline)yield return null;
            var point=room.Hud.GameCardCenter(index);
            room.Pointer(point,true);
            room.Release(point);
            while(room.Hud.Current==PetHud.Panel.Games&&Time.unscaledTime<deadline)yield return null;
            if(room.Hud.Current!=expected){Debug.LogError($"Game card {index} opened {room.Hud.Current}");errors++;}
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-homeCheck")>=0){
            Application.runInBackground=true;
            yield return null;
            void VerifyHome(bool ok,string label){
                if(!ok){Debug.LogError("HOME "+label);errors++;}
            }
            void HitHome(float x,float distance,bool fromGlass=false){
                float u=room.Hud.Pixels;
                var point=new Vector2(Screen.safeArea.center.x+(x-210)*u,fromGlass?room.Hud.EdgePixel-distance*u:Screen.safeArea.yMin+distance*u);
                room.Pointer(point,true);room.Release(point);
            }
            Button(210,45,PetHud.Panel.Games);
            yield return Snap("SixCards","Idle",1.4f);
            yield return PickGame(5,PetHud.Panel.Stack);
            yield return Snap("StackReady","Idle",.35f);
            var stack=room.Hud.tower;
            if(stack==null){Application.Quit(1);yield break;}
            HitHome(120,117);
            VerifyHome(stack.Running&&!stack.Hard,"start");
            HitHome(355,22,true);
            VerifyHome(stack.Paused,"pause");
            HitHome(300,117);
            VerifyHome(!stack.Paused,"resume");
            float deadline=Time.unscaledTime+65;
            bool middle=false;
            while(stack.Running&&Time.unscaledTime<deadline){
                if(!stack.PetTurn&&stack.State==PuddingStack.Phase.Aiming&&Mathf.Abs(stack.X)<=9)
                    HitHome(235,160);
                if(!middle&&stack.Height>=7){
                    middle=true;
                    yield return Snap("Stacking","Idle",.34f);
                }
                yield return null;
            }
            yield return Snap("PuddingResult","Idle",.25f);
            VerifyHome(stack.Complete&&room.Life.Owned(6)&&room.Memory.Matches.Count==1,"complete and record once");
            room.Hud.Back();
            yield return PickGame(4,PetHud.Panel.Sketch);
            var pad=room.Hud.sketch;
            if(pad==null){Application.Quit(1);yield break;}
            pad.Groups=1;pad.Next();
            pad.Pad.Advance(pad.Word,10000);
            pad.Finish(true);
            VerifyHome(room.PinArt(pad.Pad)&&room.Room.Painting&&room.Life.Owned(5),"pin finished drawing");
            room.Hud.Close();
            yield return new WaitForSeconds(.35f);
            float screenHeight=Screen.safeArea.height/room.Hud.Pixels;
            HitHome(209,screenHeight-31);
            VerifyHome(room.Hud.Current==PetHud.Panel.Decor,"open decor");
            HitHome(137,89);
            yield return Snap("Decor","Idle",.3f);
            HitHome(60,177);
            VerifyHome(room.Life.wallpaper==0&&!room.Hud.IsOpen,"cancel preview");
            HitHome(209,screenHeight-31);
            HitHome(283,89);HitHome(138,135);HitHome(137,89);HitHome(210,135);HitHome(210,89);
            HitHome(282,135);HitHome(365,89);
            yield return Snap("Trophy","Idle",.25f);
            HitHome(207,177);
            yield return Snap("WideView","Idle",.3f);
            HitHome(211,31);
            yield return new WaitForSeconds(.32f);
            HitHome(354,177);
            VerifyHome(room.Life.wallpaper==3&&room.Life.quilt==1&&room.Life.carpet==2&&room.Life.souvenir==6,"save room");
            yield return Snap("Nest","Idle",.7f);
            room.Life.RememberDay("吃了焦糖布丁");
            room.Life.days.Add(new PetLife.Day{date=PetLife.DateKey(room.Life.clock-86400),events=new System.Collections.Generic.List<string>{"被摸了摸头"}});
            Button(287,45,PetHud.Panel.Diary);
            yield return new WaitForSeconds(1.4f);
            HitHome(335,65,true);
            VerifyHome(room.Life.bookmarks.Contains(PetLife.DateKey(room.Life.clock)),"bookmark");
            yield return Snap("MyBook","Idle",.35f);
            HitHome(154,110);
            yield return Snap("MyIndex","Idle",.35f);
            HitHome(270,65,true);
            yield return Snap("Favorites","Idle",.2f);
            room.Hud.Close();
            room.Life.clock=PetLife.Now;
            VerifyHome(!room.TryGameInvite(),"invitations off by default");
            room.Life.inviteGames=true;
            VerifyHome(room.TryGameInvite()&&room.Inviting&&room.InviteKind==PlayKind.Sketch,"idle invitation");
            yield return Snap("Invitation","Idle",.55f);
            HitHome(210,150);
            VerifyHome(room.Hud.Current==PetHud.Panel.Sketch,"join on tap");
            room.Hud.Close();
            VerifyHome(!room.TryGameInvite(),"no repeat");
            room.Hud.BeginDecor(4);
            HitHome(334,89);HitHome(334,89);HitHome(353,177);
            VerifyHome(!room.Room.Painting&&string.IsNullOrEmpty(room.Life.wallArt),"forget drawing");
            Debug.Log("Home checks failed: "+errors);
            Application.Quit(errors>0?1:0);
            yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rhythmCheck")>=0){
            Application.runInBackground=true;
            Button(210,45,PetHud.Panel.Games);
            yield return PickGame(3,PetHud.Panel.Rhythm);
            var g=room.Hud.MusicGame;
            if(!g||!g.Visible||!g.Covers||!g.LibraryOpen){Application.Quit(1);yield break;}
            void TrackTap(int index)
            {
                var center=room.Hud.TrackCenter(index);
                room.Hud.MusicGesture(center,TouchPhase.Began,77);
                if(!g.LibraryOpen)errors++;
                room.Hud.MusicGesture(center,TouchPhase.Ended,77);
            }
            void SwipeTracks(int index,float direction)
            {
                var from=room.Hud.TrackCenter(index);
                var to=from+Vector2.up*Screen.height*direction;
                room.Hud.MusicGesture(from,TouchPhase.Began,77);
                room.Hud.MusicGesture(to,TouchPhase.Moved,77);
                room.Hud.MusicGesture(to,TouchPhase.Ended,77);
                if(!g.LibraryOpen)errors++;
            }
            int lastTrack=RagTrack.All.Length-1;
            SwipeTracks(1,1);
            float bottomScroll=g.Scroll;
            TrackTap(lastTrack);
            if(g.LibraryOpen||g.TrackIndex!=lastTrack){Application.Quit(1);yield break;}
            room.Hud.Back();
            if(!g.LibraryOpen||g.Scroll!=bottomScroll)errors++;
            SwipeTracks(lastTrack,-1);
            if(g.Scroll!=0)errors++;
            TrackTap(1);
            if(g.LibraryOpen||g.TrackIndex!=1)errors++;
            g.AdjustOffset(250);
            if(g.OffsetMs!=200)errors++;
            g.AdjustOffset(0);
            g.StartSong();
            room.Hud.Back();
            if(!g.Visible||!g.LibraryOpen||g.Song!=null)errors++;
            room.Hud.Back();
            if(g.Visible||g.Song!=null)errors++;
            yield return PickGame(3,PetHud.Panel.Rhythm);
            TrackTap(0);
            if(g.TrackIndex!=0||g.LibraryOpen){Application.Quit(1);yield break;}
            g.Bpm=144;g.Level=2;g.Excerpt=true;
            var safe=Screen.safeArea;
            float scale=Mathf.Min(safe.width/420,safe.height/475);
            var toggle=new Vector2(safe.center.x-80*scale,safe.yMin+115*scale);
            room.Hud.Click(toggle);
            if(!g.AutoPlay)errors++;
            g.StartSong();
            float timeout=Time.unscaledTime+40;
            bool autoPaused=false;
            while(Time.unscaledTime<timeout&&(g.Live||g.State==RagStage.Mode.Loading)){
                yield return null;
                if(!g.Live)continue;
                if(!autoPaused&&g.Now>3){
                    g.PauseSong();yield return null;g.ResumeSong();autoPaused=true;
                }
                g.Finger(33,0,true);
            }
            if(!autoPaused||g.State!=RagStage.Mode.Result||g.Round.Score!=1000000||room.Memory.Matches.Count!=0)errors++;
            Debug.Log("Rhythm automatic score "+g.Round?.Score);
            g.ResetSong();
            room.Hud.Click(toggle);
            if(g.AutoPlay)errors++;
            g.StartSong();
            float deadline=Time.unscaledTime+40;
            bool paused=false,jumped=false;
            while(Time.unscaledTime<deadline&&(g.Live||g.State==RagStage.Mode.Loading)){
                yield return null;
                if(!g.Live)continue;
                if(!paused&&g.Now>1){
                    g.PauseSong();
                    float before=g.Now;
                    yield return new WaitForSecondsRealtime(.3f);
                    if(g.Now!=before||g.Live)errors++;
                    g.ResumeSong();paused=true;
                }
                jumped|=g.Round.Reaction==15;
                for(int lane=0;lane<4;lane++){
                    bool press=g.Round.Holding(lane);
                    foreach(var n in g.Round.Notes){
                        if(n.time>g.Now+.035f)break;
                        if(n.lane==lane&&n.state==RagNote.State.Waiting)press=true;
                    }
                    g.Finger(lane,lane,press);
                }
            }
            if(!paused||!jumped||g.State!=RagStage.Mode.Result||g.Round.Resolved!=g.Round.Notes.Count||g.Round.Score<800000)errors++;
            if(room.Memory.Matches.Count!=1||room.Memory.Matches[0].kind!=PlayKind.Piano||
                room.Memory.Matches[0].score!=g.Round.Score||room.Memory.Matches[0].bpm!=g.Bpm||!room.Life.Owned(4))errors++;
            Debug.Log($"Rhythm {g.State} paused {paused} jump {jumped} score {g.Round?.Score}");
            room.Hud.Back();
            if(!g.LibraryOpen)errors++;
            room.Hud.Back();
            if(g.Visible||room.Hud.Current!=PetHud.Panel.Games)errors++;
            Debug.Log("Rhythm checks failed: "+errors);
            Application.Quit(errors==0?0:1);yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gameCheck")>=0){
            Application.runInBackground=true;
            void VerifyGame(bool pass,string step){
                if(!pass){errors++;Debug.LogError("Game check failed: "+step+" ("+room.Hud.Current+")");}
                else Debug.Log("Game pass: "+step);
            }
            Button(210,45,PetHud.Panel.Games);
            yield return new WaitForSeconds(1.4f);
            // A hidden batch player may skip camera rendering entirely.
            if(!room.Glass&&room.View.targetTexture)room.View.Render();
            var glass=room.Glass;
            var portrait=room.FaceIcon;
            int turns=room.Memory.recent.Count;
            void Swipe(bool left,bool cancel=false){
                var from=room.Hud.GameCardCenter(left?1:0);
                var to=room.Hud.GameCardCenter(left?0:1);
                room.Pointer(from,true);room.Pointer(to,false);room.Release(to,cancel);
            }
            bool SamePanel(PetHud.Panel tab)=>room.Hud.Current==tab&&room.AtGlass&&room.Glass==glass&&
                room.FaceIcon==portrait&&room.Memory.recent.Count==turns;
            VerifyGame(glass,"frost created");
            VerifyGame(portrait&&SamePanel(PetHud.Panel.Games),"portrait created");
            yield return PickGame(4,PetHud.Panel.Sketch);
            var drawing=room.Hud.sketch;
            if(drawing==null){Application.Quit(1);yield break;}
            drawing.Groups=16;drawing.Next();
            VerifyGame(drawing.PlayerDraws&&drawing.Word.Group==4&&!drawing.Online,"sketch selection");
            var firstWord=drawing.Word;
            drawing.Tick(20);
            VerifyGame(drawing.HintCount==1&&drawing.Clues==firstWord.First,"first clue");
            drawing.Pause();drawing.Tick(30);
            VerifyGame(drawing.Elapsed==20,"sketch pause");
            drawing.Paused=false;drawing.Tick(20);
            VerifyGame(drawing.HintCount==2&&drawing.Clues.Contains(firstWord.Second),"second clue");
            drawing.Pad.Advance(firstWord,10000);drawing.Tick(9);
            VerifyGame(drawing.Done&&drawing.Fish==1,"offline picture guess");
            drawing.Next();drawing.Tick(15);
            VerifyGame(!drawing.PlayerDraws&&drawing.Word!=firstWord&&drawing.Pad.Signature()!=null,"fish drawing");
            drawing.Guess(drawing.Word.Name);
            VerifyGame(drawing.Won&&drawing.Player==1,"player guess");
            drawing.Next();drawing.Tick(60);
            VerifyGame(drawing.Done&&!drawing.Won&&drawing.Fish==1,"sketch timeout");
            room.Hud.Back();room.Hud.Back();
            VerifyGame(SamePanel(PetHud.Panel.Games)&&room.Hud.sketch==null,"leave sketch");

            Swipe(false,true);
            yield return new WaitForSeconds(.65f);
            VerifyGame(SamePanel(PetHud.Panel.Games),"cancel swipe");
            Swipe(false);
            yield return new WaitForSeconds(.65f);
            VerifyGame(SamePanel(PetHud.Panel.Chat),"swipe right to chat");
            void EdgeSwipe(){
                var start=room.Hud.GameCardCenter(0);
                start.x=Screen.safeArea.center.x-173*room.Hud.Pixels;
                var end=start+Vector2.right*151*room.Hud.Pixels;
                room.Pointer(start,true);room.Pointer(end,false);room.Release(end);
            }
            Swipe(false);
            yield return Snap("GlassMeals","Idle",.65f);
            VerifyGame(SamePanel(PetHud.Panel.Feed),"swipe to kitchen");
            Swipe(true);
            yield return new WaitForSeconds(.65f);
            EdgeSwipe();
            yield return new WaitForSeconds(.3f);
            VerifyGame(room.Hud.TopicsOpen,"right swipe opens conversations");
            string original=room.Memory.Current.id;
            void DrawerTap(float dy){
                var safe=Screen.safeArea;
                float scale=Mathf.Min(safe.width/420,safe.height/475);
                var point=new Vector2(safe.center.x-70*scale,room.Hud.EdgePixel-(dy+3)*scale);
                room.Pointer(point,true);room.Release(point);
            }
            DrawerTap(64);
            VerifyGame(room.Memory.Current.id!=original&&room.Memory.recent.Count==0,"open fresh topic");
            room.Memory.Add("想学 Blender，先从什么开始？","可以从一个小杯子开始。");
            yield return new WaitForSeconds(.35f);
            EdgeSwipe();
            yield return Snap("Topics","Idle",.35f);
            DrawerTap(159);
            VerifyGame(room.Memory.Current.id==original&&room.Memory.recent.Count==turns,"restore original topic");
            yield return new WaitForSeconds(.35f);
            Swipe(true);
            yield return new WaitForSeconds(.65f);
            VerifyGame(SamePanel(PetHud.Panel.Games),"swipe left to cards");
            room.Life.days.Add(new PetLife.Day{date=PetLife.DateKey(room.Life.clock-86400),events=new System.Collections.Generic.List<string>{"被摸了摸头"}});
            room.Life.RememberDay("吃了焦糖布丁");room.Life.RememberDay("井字棋输了");
            Swipe(true);
            yield return Snap("GlassDiary","Idle",.65f);
            VerifyGame(SamePanel(PetHud.Panel.Diary),"swipe to diary");
            Swipe(false);
            yield return Snap("EarlierLeaf","Idle",.56f);
            VerifyGame(SamePanel(PetHud.Panel.Diary),"turn page");
            var side=room.Hud.GameCardCenter(1);side.x=Screen.safeArea.center.x+172*room.Hud.Pixels;
            room.Pointer(side,true);room.Release(side-Vector2.right*159*room.Hud.Pixels);
            yield return Snap("GlassSettings","Idle",.65f);
            VerifyGame(SamePanel(PetHud.Panel.Settings),"edge swipe to settings");
            Button(133,45,PetHud.Panel.Chat);
            yield return new WaitForSeconds(.85f);
            Button(210,45,PetHud.Panel.Games);
            yield return new WaitForSeconds(.65f);
            VerifyGame(SamePanel(PetHud.Panel.Games),"dock keeps glass");
            yield return PickGame(0,PetHud.Panel.Gomoku);
            if(room.Five!=null&&room.Hud.Current==PetHud.Panel.Gomoku){
                var safe=Screen.safeArea;
                VerifyGame(SamePanel(PetHud.Panel.Gomoku),"board keeps glass");
                float scale=Mathf.Min(safe.width/420,safe.height/475);
                float head=Mathf.Clamp(safe.height/scale*.255f,119,199);
                var start=new Vector2(safe.center.x,safe.yMin+118*scale);
                var center=safe.center+Vector2.up*((97-head)*.5f*scale);
                room.Hud.GomokuInput(start,TouchPhase.Began,-1);
                VerifyGame(room.IsReading(room.Message)&&room.Caption(room.Message)!=room.Message,"speech and captions");
                room.Hud.GomokuInput(center,TouchPhase.Began,-1);
                room.Hud.GomokuInput(center,TouchPhase.Canceled,-1);
                VerifyGame(room.Five.Session.Board.Count==0,"cancel preview");
                room.Hud.GomokuInput(center,TouchPhase.Began,-1);
                room.Hud.GomokuInput(center,TouchPhase.Ended,-1);
                VerifyGame(room.Five.Session.Board[112]==-1,"gomoku center");
                yield return new WaitForSeconds(1.4f);
                VerifyGame(room.Five.Session.Board.Count==2,"gomoku reply");
                room.Five.Close();
                VerifyGame(!room.Speaking,"stop on close");
                VerifyGame(System.Linq.Enumerable.Count(room.Memory.Matches,t=>t.kind==PlayKind.Sketch)==3,"three drawings saved");
                VerifyGame(!System.Linq.Enumerable.Any(room.Memory.Matches,t=>t.kind==PlayKind.Gomoku),"abort is not a result");
                room.Five.Level=GomokuLevel.Easy;
                room.Five.Start();
                var session=room.Five.Session;
                for(int i=0;i<3000&&!session.Board.Done;i++){
                    if(session.Board.Next==Gomoku.Visitor){
                        for(int cell=0;cell<Gomoku.Capacity;cell++)if(session.Play(cell))break;
                    }
                    room.Five.Tick(2f);
                }
                room.Five.Close();
                VerifyGame(session.Board.Done&&System.Linq.Enumerable.Count(room.Memory.Matches,t=>t.kind==PlayKind.Gomoku)==1&&room.Memory.Matches[0].moves==session.Board.Count,"terminal memory once");
                room.Life.muted=true;
                room.Hud.GomokuInput(start,TouchPhase.Began,-1);
                VerifyGame(!room.Speaking&&!string.IsNullOrEmpty(room.Message)&&room.Caption(room.Message)==room.Message,"mute keeps caption");
                room.Life.muted=false;
                room.Hud.Back();
                VerifyGame(SamePanel(PetHud.Panel.Games),"return to cards");
                yield return PickGame(1,PetHud.Panel.Board);
                VerifyGame(SamePanel(PetHud.Panel.Board),"noughts keeps glass");
                room.Pointer(center,true);room.Release(center);
                yield return new WaitForSeconds(1.4f);
                VerifyGame(room.Board!=null&&room.Board.cells[4]==-1&&System.Array.IndexOf(room.Board.cells,1)>=0,"noughts reply");
            }else errors++;
            Debug.Log("Game checks failed: "+errors);
            Application.Quit(errors==0?0:1);yield break;
        }
        if(acting){
            var face=System.Array.Find(room.GetComponentsInChildren<SkinnedMeshRenderer>(),r=>r.sharedMesh.blendShapeCount>5);
            float Weight(string key)=>face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex(key));
            void Check(bool valid,string label){if(!valid)errors++;Debug.Log($"ACT {label} {valid} {room.Performance}");}
            room.Perform(Show.Hello);
            yield return Snap("Wave","Idle",.74f);
            Check(Weight("laugh")>75&&Weight("happyEyes")<15,"open smile");
            yield return Snap("Laugh","Idle",.54f);
            Check(Weight("happyEyes")>75,"beaming");
            yield return Snap("Together","Idle",.69f);
            yield return new WaitForSeconds(.83f);
            room.Perform(Show.Curious);
            yield return Snap("Question","Idle",1.05f);
            yield return new WaitForSeconds(.65f);
            var pt=scene.WorldToViewportPoint(room.PetPosition+Vector3.up*.87f);
            var start=new Vector2(pt.x*Screen.width,pt.y*Screen.height);
            room.Pointer(start,true);room.Release(start+Vector2.right*Screen.width*.092f);
            yield return Snap("Pat","Idle",.51f);
            Check(room.Performance==Show.Pat,"stroke");
            yield return new WaitForSeconds(.92f);
            Button(56,45,PetHud.Panel.Feed);
            yield return Snap("Meals","Idle",1.2f);
            GlassTile(3,1);yield return new WaitForSeconds(.75f);
            yield return Snap("Nest","Idle",1.33f);
            yield return Snap("Offer","Idle",.76f);
            Check(room.Offering&&room.Room.bowl.gameObject.activeSelf,"offer");
            yield return Snap("Rice","Idle",1.43f);
            yield return Snap("Waiting","Idle",1.76f);
            Tap(room.Room.bowl.position);
            yield return Snap("Gift","Idle",.21f);
            Check(room.Performance==Show.Gift,"accepted");
            yield return Snap("Applause","Idle",.84f);
            Check(!room.Room.bowl.gameObject.activeSelf,"prop removed");
            yield return Snap("Wink","Idle",1.3f);
            yield return new WaitForSeconds(1.01f);
            room.Perform(Show.Huffy);
            yield return Snap("Pout","Idle",.86f);
            yield return new WaitForSeconds(.81f);
            room.Feed(true);
            yield return Snap("Pudding","Eat",.49f);
            yield return Snap("Yum","Eat",.87f);
            yield return new WaitForSeconds(1.48f);
            room.Perform(Show.Bashful);
            yield return Snap("Shy","Idle",.77f);
            yield return Snap("Thanks","Idle",.98f);
            yield return new WaitForSeconds(.73f);
            EndRecording();
            room.ShareMeal();
            yield return Snap("Timeout","Idle",7.48f);
            Check(room.Performance==Show.Share&&room.Room.bowl.gameObject.activeSelf,"kept bowl");
            yield return new WaitForSeconds(3.1f);
            Check(!room.Room.bowl.gameObject.activeSelf,"timeout cleanup");
            Debug.Log("Acting checks failed: "+errors);
            Application.Quit(errors==0?0:1);yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-stageCheck")>=0)
        {
            Vector2 Pet(float y=.87f){
                var q=scene.WorldToViewportPoint(room.PetPosition+Vector3.up*y);
                return new Vector2(q.x*Screen.width,q.y*Screen.height);
            }
            void Check(bool ok,string msg){Debug.Log("STAGE "+msg+" "+ok+" "+room.Performance);if(!ok)errors++;}
            void Poke(){var p=Pet();room.Pointer(p,true);room.Release(p);}
            Poke();yield return Snap("Curious","Idle",.35f);
            Poke();yield return Snap("Annoyed","Idle",.36f);
            Check(room.Performance==Show.Huffy,"complaint");
            Poke();yield return Snap("Fury","Idle",.76f);
            Check(room.Performance==Show.Cross,"angry");
            Poke();yield return Snap("Peek","Idle",2.08f);
            Check(room.Performance==Show.Hide,"hiding");
            Poke();yield return Snap("Boo","Idle",.63f);
            Check(room.Performance==Show.Retort,"surprise");
            yield return new WaitForSeconds(1.4f);
            room.BeginDrawing();
            yield return Snap("Sketch","Idle",2.7f);
            var a=Pet();room.Pointer(a,true);room.Release(a+Vector2.right*Screen.width*.09f);
            yield return Snap("Stroke","Idle",.5f);
            Check(room.Performance==Show.Pat,"stroke");
            yield return Snap("Picture","Idle",3.48f);
            Check(room.Performance==Show.Draw,"resumed");
            yield return new WaitForSeconds(2);
            a=Pet(.32f);room.Pointer(a,true);room.Pointer(a+new Vector2(62,100),false);
            yield return Snap("Lift","Idle",.35f);
            Check(room.Performance==Show.Held,"drag");
            room.Release(a+new Vector2(62,100));
            yield return Snap("Drop","Idle",.56f);
            Check(room.Performance==Show.Land,"drop");
            room.Life.caught=true;
            yield return Snap("Raid","Caught",1.7f);
            yield return Snap("Surprise","Caught",.84f);
            Poke();yield return Snap("Alibi","Idle",.8f);
            Check(!room.Life.caught&&room.Performance==Show.Alibi,"explain");
            Button(210,45,PetHud.Panel.Games);
            yield return PickGame(1,PetHud.Panel.Board);
            foreach(int i in new[]{0,4,1,6,2})room.PlaceMark(i);
            yield return Snap("Defeat","Idle",1.47f);
            Check(room.Board.Result==-1&&room.Life.streak==-1,"loss");
            room.BeginRound();
            foreach(int i in new[]{0,4,1,6,2})room.PlaceMark(i);
            yield return Snap("Sulk","Idle",2.57f);
            Check(room.Performance==Show.Sulk&&room.Life.echoUnlocked,"streak");
            Button(56,45,PetHud.Panel.Feed);yield return new WaitForSeconds(.85f);GlassTile(2,0);yield return new WaitForSeconds(.75f);
            yield return Snap("Friends","Idle",3.01f);
            Check(room.Life.streak==0&&room.Performance==Show.Reconcile,"pudding");
            yield return new WaitForSeconds(1.1f);
            EndRecording();
            Button(364,45,PetHud.Panel.Settings);
            yield return new WaitForSeconds(1.2f);GlassTile(3,0);
            yield return Snap("Echo","Idle",.25f);
            Button(210,45,PetHud.Panel.Games);
            yield return PickGame(1,PetHud.Panel.Board);
            room.PlaceMark(0);
            yield return Snap("Thinking","Idle",1.28f);
            Check(!room.Board.Thinking,"autonomous move");
            Debug.Log("Stage checks failed: "+errors);
            Application.Quit(errors==0?0:1);yield break;
        }
        Button(56,45,PetHud.Panel.Feed);
        yield return Snap("Feed","Idle",1.2f);
        Button(133,45,PetHud.Panel.Chat);
        yield return Snap("Chat","Idle",1f);
        Button(362,126,PetHud.Panel.Chat);
            yield return new WaitForSeconds(.85f);
            if(room.Hud.Current!=PetHud.Panel.Key)errors++;
        room.Hud.Back();
        if(room.Hud.Current!=PetHud.Panel.Chat)errors++;
        Button(287,45,PetHud.Panel.Diary);
        yield return Snap("Diary","Idle",.25f);
        Button(210,45,PetHud.Panel.Games);
        yield return Snap("Games","Idle",.25f);
        Button(364,45,PetHud.Panel.Settings);
        yield return Snap("Settings","Idle",.85f);
        GlassTile(2,0);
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
        yield return new WaitForSeconds(1.2f);GlassTile(1,0);yield return new WaitForSeconds(.7f);
        yield return Snap("Snack","Eat",.66f);
        if(room.Life.cakes!=1||room.Life.wins!=1)errors++;
        yield return new WaitForSeconds(2.2f);
        room.Life.caught=true;
        yield return Snap("Caught","Caught",.55f);
        Tap(room.PetPosition+Vector3.up*.55f);
        yield return Snap("Explanation","Idle",.35f);
        Button(364,45,PetHud.Panel.Settings);
        yield return new WaitForSeconds(1.2f);GlassTile(1,0);
        yield return Snap("History","Idle",.3f);
        room.Hud.Back();
        if(room.Hud.Current!=PetHud.Panel.Settings)errors++;
        Button(210,45,PetHud.Panel.Games);
        yield return PickGame(2,PetHud.Panel.Closed);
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
