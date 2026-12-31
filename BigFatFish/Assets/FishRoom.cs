using UnityEngine;
using System.IO;

public partial class FishRoom : MonoBehaviour
{
    public Shader surface,studioShader;
    public Camera View {get;private set;}
    public string Activity {get;private set;}="Idle";
    public PetLife Life {get;private set;}
    public Harbor Room {get;private set;}
    public bool InStudio=>studio.activeSelf;
    public string Message {get;private set;}
    public float MessageEnd {get;private set;}
    public PetHud Hud=>hud;
    public bool SaveError {get;private set;}
    public bool Checking {get;private set;}
    public float Progress=>Mathf.Clamp01(elapsed/Mathf.Max(.01f,duration));
    public bool Offering=>Performance==Show.Share&&stage.Index>=3&&stage.Index<=5;
    public float PetScale=>actor.transform.localScale.x;
    public Vector3 PetPosition=>actor.transform.position;
    GameObject studio;
    Material backdrop;
    Animator actor;
    Transform head,armL,armR,handL,handR;
    SkinnedMeshRenderer face;
    int blink,happy,left,right,up,down,mouth;
    bool reference,dessert,paused;
    PetHud hud;
    float nextBlink,lastTap=-10,petTime,nextMove,lookUntil,nextSave;
    int stars;
    float portrait,starReady;
    Vector3 Home=>Harbor.Home-Vector3.forward*(.08f+.59f*portrait);
    bool solo;
    public bool PlayingTogether=>Activity=="Game"&&!solo;
    public int Stars=>stars;
    Vector2 gaze,targetGaze;
    Vector3 from,to;
    float elapsed,duration,baseScale;
    string arrival,path;
    static readonly Vector3 StudySpot=new Vector3(.49f,0,.175f);
    static readonly Vector3 BedFront=new Vector3(-.48f,0,.12f);
    static readonly Vector3 Feet=new Vector3(-.265f,.49f,.929f);
    void Start()
    {
        ApplyFrameRate();
        QualitySettings.antiAliasing=Application.isMobilePlatform?2:4;
        Setup();
        if(!enabled)return;
        RestoreCredentials();
        Echo=new EchoShell(gameObject);
        hud=new PetHud(this);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        gameObject.AddComponent<DesktopPreview>().Connect(View);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-captureStudio")>=0)HoldPose();
#endif
        FitScreen();
        if(standaloneDesk){OpenDesk();return;}
        if(!InStudio && Life.caught)Catch();
        else if(!InStudio && Life.activity=="Sleep" && Life.energy<100)
        {
            actor.transform.position=Feet;
            Play("Sleep",12);
        }
        else if(!InStudio&&!Checking&&Life.lastTouch>0&&Life.clock-Life.lastTouch>900&&Life.clock-Life.lastBoo>14400&&Random.value<.32f)
        {Life.lastBoo=Life.clock;Perform(Show.Boo);Save();}
        else if(!InStudio&&!Checking&&Life.lastTouch==0)Say("摸摸我，或者点点房间里的东西！",4);
    }
    void FitScreen()
    {
        float aspect=View.aspect;
        portrait=Mathf.InverseLerp(.8f,.46f,aspect);
        baseScale=InStudio?1:Mathf.Lerp(1.11f,1.46f,portrait);
        View.orthographicSize=InStudio?Mathf.Max(.673f,.54f/aspect):Mathf.Max(1.5f,(1.328f-.177f*portrait)/aspect);
        if(!InStudio)
        {
            View.transform.rotation=Quaternion.Euler(20+11*portrait,0,0);
            View.transform.position=Vector3.up*(.58f-.15f*portrait)-View.transform.forward*4;
            // Pull the framing toward her chest as the lens moves in. Apply it
            // before input, so a touch is projected through the displayed shot.
            if(zoom>0){
                float follow=Mathf.SmoothStep(0,1,zoom/.36f);
                Vector3 focus=PetPosition+Vector3.up*(PetScale*.45f);
                Vector3 shift=focus-Vector3.up*(.58f-.15f*portrait);
                View.transform.position+=Vector3.ProjectOnPlane(shift,View.transform.forward)*follow;
                View.orthographicSize*=1-zoom;
            }
            Room.rug.localScale=new Vector3(1,1,1+.29f*portrait);
            Room.rug.localPosition=new Vector3(0,0,-.09f-.46f*portrait);
            Shader.SetGlobalVector("_RugBounds",new Vector4(0,Room.rug.TransformPoint(0,0,-.54f).z,1.09f,.81f*Room.rug.localScale.z));
        }
    }
    public void ShowStudio(bool show)
    {
        studio.SetActive(show);
        Room.cabin.gameObject.SetActive(!show);
        hud?.Close();
        HideProps();
        Play("Idle",0);
        View.transform.rotation=Quaternion.Euler(show?2.805f:26,0,0);
        View.transform.position=(show?new Vector3(.017f,.576f,0):Vector3.up*.565f)-View.transform.forward*4;
        actor.transform.position=show?Vector3.zero:Home;
        actor.transform.rotation=Quaternion.Euler(0,show?195.47f:188,0);
        FitScreen();
        actor.transform.localScale=Vector3.one*baseScale;
        SetShadow(0);
        Lighting();
    }
    void Lighting()
    {
        Room.sun.gameObject.SetActive(!Life.night);
        Room.light.gameObject.SetActive(Life.night);
        Room.moon.gameObject.SetActive(Life.night);
        Shader.SetGlobalFloat("_RoomNight",Life.night&&!InStudio?1:0);
    }
    public void Setup()
    {
        var args=System.Environment.GetCommandLineArgs();
        standaloneDesk=System.Array.IndexOf(args,"-animationConsole")>=0;
        Checking=standaloneDesk||System.Array.IndexOf(args,"-petCheck")>=0||System.Array.IndexOf(args,"RoomCheck.Run")>=0
            ||System.Array.IndexOf(args,"-captureStudio")>=0;
        path=Path.Combine(Application.persistentDataPath,Application.isEditor?"pet-editor.json":"pet-v1.json");
        Life=Checking?new PetLife{clock=PetLife.Now}:PetLife.Load(path,PetLife.Now);
        Memory=ChatMemory.Load(Checking?null:Path.Combine(Application.persistentDataPath,Application.isEditor?"notes-editor.json":"notes-v1.json"));
        Room=new Harbor(transform,surface);
        SetupDecor();
        View=new GameObject("View").AddComponent<Camera>();
        View.transform.SetParent(transform,false);
        View.tag="MainCamera";
        View.gameObject.AddComponent<AudioListener>();
        View.orthographic=true;
        View.farClipPlane=12;
        View.allowHDR=false;
        View.allowMSAA=true;
        View.clearFlags=CameraClearFlags.SolidColor;
        View.backgroundColor=new Color(.73f,.84f,.95f);
        studio=GameObject.CreatePrimitive(PrimitiveType.Quad);
        studio.name="Studio gradient";
        studio.transform.SetParent(View.transform,false);
        studio.transform.localPosition=Vector3.forward*7;
        studio.transform.localScale=Vector3.one*40;
        studio.GetComponent<Renderer>().sharedMaterial=backdrop=new Material(studioShader);
        studio.SetActive(false);
        FitScreen();
        Lighting();
        var prefab=Resources.Load<GameObject>("Fish");
        if(!prefab){Debug.LogError("Run private asset setup in README.md");enabled=false;return;}
        actor=Instantiate(prefab,transform).GetComponent<Animator>();
        actor.transform.position=Home;
        actor.transform.rotation=Quaternion.Euler(0,188,0);
        actor.transform.localScale=Vector3.one*baseScale;
        foreach(var t in actor.GetComponentsInChildren<Transform>())
        {
            if(t.name=="head")head=t;
            if(t.name=="upper_arm.L")armL=t;
            if(t.name=="upper_arm.R")armR=t;
            if(t.name=="hand.L")handL=t;
            if(t.name=="hand.R")handR=t;
        }
        face=System.Array.Find(actor.GetComponentsInChildren<SkinnedMeshRenderer>(),r=>r.sharedMesh.blendShapeCount>5);
        var mesh=face.sharedMesh;
        blink=mesh.GetBlendShapeIndex("blink");happy=mesh.GetBlendShapeIndex("happy");
        left=mesh.GetBlendShapeIndex("lookleft");right=mesh.GetBlendShapeIndex("lookRight");
        up=mesh.GetBlendShapeIndex("lookup");down=mesh.GetBlendShapeIndex("lookDown");
        mouth=mesh.GetBlendShapeIndex("oh");
        BindStage(mesh);
        nextBlink=Time.time+1.7f;nextMove=Time.time+13;nextSave=Time.time+30;
        SetShadow(0);
    }
#if UNITY_EDITOR
    public void Pose(string state,float time)
    {
        actor.Play(state=="Reference"?"Stomp":state,0,time);
        actor.Update(0);
        backdrop.SetFloat("_Hearts",state=="Reference"?2:0);
        if(state=="Stomp" && face.GetBlendShapeWeight(face.sharedMesh.GetBlendShapeIndex("angry"))<75)
            throw new System.Exception("Expression curve missing");
        SetShadow(state=="Jump"?1:0);
    }
#endif
    bool Save()
    {
        if(Life==null||DeskOpen)return false;
        if(Checking)return true; // Setup supplies an isolated in-memory store.
        Life.Advance(PetLife.Now,offline:paused);
        Life.activity=Activity;
        SaveError=!Life.Save(path);
        nextSave=Time.time+30;
        return !SaveError;
    }
    static void ApplyFrameRate()
    {
        int hz=Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
#if UNITY_ANDROID && !UNITY_EDITOR
        try{
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            using var display=new AndroidJavaClass("com.bigfatfish.pet.FishDisplay");
            hz=display.CallStatic<int>("request",activity);
        }catch(System.Exception e){Debug.LogWarning("Display rate: "+e.Message);}
#endif
        Application.targetFrameRate=Mathf.Max(60,hz);
    }
    void OnApplicationPause(bool value)
    {
        if(!value)ApplyFrameRate();
        if(paused==value)return;
        VoicePause(value||DeskPaused);
        if(danceBox&&danceBox.clip&&!DeskPaused){
            if(value)danceBox.Pause();else danceBox.UnPause();
        }
        if(value){hud?.MusicGame?.PauseSong();hud?.PauseGomoku();hud?.PauseSketch();hud?.PauseStack();Echo?.Stop();Release(Vector2.zero,true);Save();}
        else if(Life!=null){Life.Advance(PetLife.Now,offline:true);if(Life.caught&&!InStudio&&!AtGlass)Catch();}
        // Save on entry settles foreground time. Later saves while paused count as rest.
        paused=value;
    }
    void OnApplicationFocus(bool focused){if(!focused)hud?.PauseStack();}
    void OnApplicationQuit()=>Save();
    internal void EndGameLine()
    {
        if(Message!=null&&IsReading(Message))FinishVoice(false);
        MessageEnd=0;
    }
    internal void Say(string s,float seconds=2.6f){
        if(AtGlass&&hud.Current==PetHud.Panel.Chat)return;
        sayTime=Time.time;Message=s;
        MessageEnd=Time.time+Mathf.Max(seconds,Speak(s)+.95f);
    }
    void HideProps()
    {
        Room.book.gameObject.SetActive(false); Room.band.gameObject.SetActive(false);
        Room.cake.gameObject.SetActive(false);Room.pudding.gameObject.SetActive(false);
    }
    void Play(string state,float seconds)
    {
        DropInvite();ResetStage();
        returnAfterShow=false;
        HideProps();
        reference=false;
        actor.speed=1; Activity=state;elapsed=0;duration=seconds;
        string clip=(state=="Jump"||state=="Walk"||state=="Stomp")?state:"Idle";
        actor.CrossFadeInFixedTime(clip,.14f,0,0);
        nextMove=Time.time+seconds+Random.Range(11f,18f);
        petTime=0;
        Room.screen.gameObject.SetActive(state=="Game");
        Room.fish.gameObject.SetActive(state=="Game");
        Room.prize.gameObject.SetActive(state=="Game"&&!solo);
        Room.book.gameObject.SetActive(state=="Read");
        Room.band.gameObject.SetActive(state=="Caught");
        if(state=="Caught")Perform(Show.Raid);
        if(state=="Eat")Perform(Show.Snack);
        if(state=="Eat"||state=="Caught")(dessert?Room.pudding:Room.cake).gameObject.SetActive(true);
    }
    void Walk(Vector3 dest,string then="Idle")
    {
        from=PetPosition;to=dest;arrival=then;
        float distance=Vector3.Distance(from,to);
        if(distance<.015f){Arrive();return;}
        Play("Walk",Mathf.Max(.45f,distance/.58f));
        actor.speed=1.42f;
    }
    void Arrive()
    {
        actor.transform.position=to;
        switch(arrival)
        {
            case "Bed":
                from=BedFront;to=Feet;Play("Climb",.7f);break;
            case "Read":
                Play("Read",7);Say("这一页写的，居然是鲸鱼！");break;
            case "Game":
                stars=0;starReady=0;joinedStars=false;starId=System.Guid.NewGuid().ToString("N");
                Play("Game",solo?6:9);
                Say(solo?"看好了，这次一定能过关！":"星星亮起时点电脑，帮我收集三颗！",4);break;
            case "Picture":
                Play("Picture",4);Say("从这里看，床头那幅画更可爱了。");break;
            case "Home":Play("Idle",0);break;
            default:Play("Idle",0);break;
        }
    }
    void Wake()
    {
        from=PetPosition;to=BedFront;Play("Wake",.65f);
        Say("再睡五分钟嘛……",2);
    }
    void Catch()
    {
        dessert=false;
        actor.transform.position=Home;
        Play("Caught",8);
        MessageEnd=0;
    }
    void Explain()
    {
        Life.caught=false;
        Life.Feel("心虚",45);
        Play("Idle",0);Perform(Show.Alibi);Save();
    }
    public void Feed(bool sweet)
    {
        if(InStudio)return;
        if(Activity=="Caught")Explain();
        if(Activity=="Eat")return;
        if(Activity=="Sleep"||Activity=="Climb"||Activity=="Wake"){Say("睡醒了再吃吧。");return;}
        Life.Advance(PetLife.Now);
        bool grumpy=Life.Feeling=="生闷气"||Life.Feeling=="气鼓鼓";
        reconcile=sweet&&(grumpy||Life.streak<0);
        if(!Life.Feed(sweet)){Say("肚子圆滚滚，真的吃不下啦！");return;}
        dessert=sweet;
        Play("Eat",2.45f);
        Say(sweet?(grumpy?"布丁！刚才的事就算了。":"焦糖那层要留到最后吃！"):"唔，鱼饼要趁热吃！",2.4f);
        Save();
    }
    public void ToggleNight()
    {
        Life.night=!Life.night;
        Lighting();
        Say(Life.night?"开盏小灯，看星星吧。":"早安，小鱼！",2);
        Save();
    }
    public GomokuMatch Five {get;private set;}
    internal void LeaveBoard()
    {
        EndGameLine();
        ResetStage();
    }
    internal bool OpenGomoku()
    {
        if(Activity=="Sleep"||Activity=="Climb"||Activity=="Wake"||Life.caught||InStudio||PlayingTogether){
            Say("先等等我呀。");return false;
        }
        Life.lastTouch=Life.clock;
        Five=new GomokuMatch(this,Save);
        return true;
    }
    public void StartStarGame()
    {
        if(Activity=="Caught")Explain();
        if(Activity=="Sleep"||Activity=="Climb"||Activity=="Wake"){Say("睡醒再玩吧。");return;}
        if(Activity=="Game")
        {
            if(solo){solo=false;joinedStars=true;duration=elapsed+9;}
            Say("星星亮起时点电脑，帮我收集三颗！");
        }
        else Visit("Game");
    }
    void Visit(string kind,bool autonomous=false)
    {
        solo=autonomous;
        if(kind=="Bed"){Say("枕头在叫我了……",2);Walk(BedFront,"Bed");}
        else Walk(StudySpot,kind);
    }
    Vector2 Offset(Vector2 pixel)
    {
        Vector3 origin=View.WorldToScreenPoint(PetPosition);
        return (pixel-new Vector2(origin.x,origin.y))*(2*View.orthographicSize/View.pixelHeight);
    }
    void AimGaze(Vector2 pixel)
    {
        var offset=Offset(pixel);
        targetGaze=Vector2.ClampMagnitude((offset-Vector2.up*.6f)*2,1);
        lookUntil=Time.time+.85f;
    }
    bool Hit(Vector2 p,Vector3 at,float w,float h)
    {
        Vector2 d=(p-(Vector2)View.WorldToScreenPoint(at))*(2*View.orthographicSize/View.pixelHeight);
        return Mathf.Abs(d.x)<w*.5f&&Mathf.Abs(d.y)<h*.5f;
    }
    public void Tap(Vector2 pixel)
    {
        if(reference)Play("Idle",0);
        if(Time.time-lastTap<.16f)return;
        lastTap=Time.time;nextMove=Time.time+14;
        Life.lastTouch=Life.clock;
        if(!InStudio)
        {
            if(Activity=="Caught"){Explain();return;}
            if(Performance==Show.Share&&stage.Index>=1&&stage.Index<=6&&Hit(pixel,Room.bowl.position,.44f*PetScale,.32f*PetScale)){
                Life.Note("把热饭分给了你");Life.Feel("超开心",90);
                Perform(Show.Gift);Save();return;
            }
            if(Hiding){Reveal();return;}
            if(Activity=="Idle"&&OnPet(pixel)){Poke(Offset(pixel)/actor.transform.localScale.x);return;}
            if(Activity=="Idle"&&Room.Painting&&!Life.hideArt&&Hit(pixel,new Vector3(-.835f,1.035f,1.51f),.56f,.4f)){
                VisitPainting();return;
            }
            if(Hit(pixel,Harbor.Lamp,.26f,.34f)){ToggleNight();return;}
            if(Activity=="Sleep"){Wake();return;}
            if(Activity=="Climb"||Activity=="Wake")return;
            if(Hit(pixel,Harbor.PC,.64f,.42f))
            {
                if(Activity!="Game"){Visit("Game");return;}
                if(solo){solo=false;joinedStars=true;duration=elapsed+9;Say("星星亮起时点电脑，帮我收集三颗！");return;}
                if(elapsed>=starReady&&stars<3)
                {
                    stars++;starReady=elapsed+.73f;
                    Perform(stars==3?Show.Cheers:Show.Gasp);
                    Say(stars==3?"三颗全拿到啦！":$"接到了！  {stars} / 3",1.2f);
                    if(stars==3)duration=elapsed+.6f;
                }
                return;
            }
            if(Hit(pixel,new Vector3(.228f,.531f,.943f),.156f,.146f)){BeginDrawing();return;}
            if(Hit(pixel,Harbor.Desk,.99f,.41f)){Visit("Read");return;}
            if(Hit(pixel,Harbor.Bed,1.15f,.65f)){Visit("Bed");return;}
            if(Hit(pixel,Harbor.Window,.72f,.67f)){Play("Jump",2);return;}
        }
        if(Activity=="Jump"||Activity=="Stomp"||Activity=="Eat")return;
        AimGaze(pixel);
        var delta=Offset(pixel);
        float scale=actor.transform.localScale.x;
        if(InStudio && delta.y>.985f){Play("Jump",2);return;}
        if(Mathf.Abs(delta.x)>.354f*scale||delta.y<-.02f||delta.y>scale)
        {
            if(!InStudio && delta.y>.99f*scale)return;
            float limit=InStudio?.12f:.6f;
            Walk(new Vector3(Mathf.Clamp(PetPosition.x+delta.x,-limit,limit),0,InStudio?0:Home.z));
            return;
        }
        if(!InStudio){Play("Idle",0);Poke(delta/scale);return;}
        if(delta.y<.43f*scale){Play("Stomp",5);Life.Feel("气鼓鼓",35);Save();return;}
        if(Activity!="Idle") Play("Idle",0);
        petTime=1.25f;
    }
    void HoldPose()
    {
        ShowStudio(true);Play("Stomp",5);actor.speed=0;actor.Play("Stomp",0,0);
        reference=true;backdrop.SetFloat("_Hearts",2);SetShadow(0);
    }
    void Update()
    {
        if(paused)return;
        VoiceTick();
        if(DeskOpen){DeskUpdate();return;}
        RestoreAccents();
        if(Input.GetKeyDown(KeyCode.F2)){
            if(hud.OnBoard)hud.Back();
            OpenDesk();return;
        }
        RemoveOffset();
        FitScreen();
        Life.Advance(PetLife.Now);
        if(Time.time>=nextSave)Save();
        if(!AtGlass&&!InStudio&&Life.caught&&Activity!="Caught")Catch();
        if(!hud.IsOpen&&Input.GetKeyDown(KeyCode.B))ShowStudio(!InStudio);
        if(!hud.IsOpen&&Input.GetKeyDown(KeyCode.R))HoldPose();
        if(!hud.IsOpen&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.J)))
        {
            if(!InStudio)actor.transform.position=Home;
            Play(Input.GetKeyDown(KeyCode.J)?"Jump":"Stomp",Input.GetKeyDown(KeyCode.J)?2:5);
        }
        if(Input.GetKeyDown(KeyCode.Escape)){if(hud.IsOpen)hud.Back();else Application.Quit();}
        if(hud.Current==PetHud.Panel.Gomoku&&Activity!="Idle")hud.Back();
        if(hud.Current==PetHud.Panel.Sketch)hud.SketchInput();
        else if(hud.Current==PetHud.Panel.Rhythm)hud.MusicInput();
        else if(Input.touchCount>0)
        {
            var t=Input.GetTouch(0);
            if(hud.Current==PetHud.Panel.Gomoku)hud.GomokuInput(t.position,t.phase,t.fingerId);
            else if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)Release(t.position,t.phase==TouchPhase.Canceled);
            else Pointer(t.position,t.phase==TouchPhase.Began);
        }
        else if(hud.Current==PetHud.Panel.Gomoku){
            if(Input.GetMouseButtonUp(0))hud.GomokuInput(Input.mousePosition,TouchPhase.Ended,-1);
            else if(Input.GetMouseButton(0))hud.GomokuInput(Input.mousePosition,Input.GetMouseButtonDown(0)?TouchPhase.Began:TouchPhase.Moved,-1);
        }
        else if(Input.GetMouseButtonUp(0))Release(Input.mousePosition);
        else if(Input.GetMouseButton(0))Pointer(Input.mousePosition,Input.GetMouseButtonDown(0));
        if(DeskOpen)return;
        if(AtGlass){
            if(hud.Current==PetHud.Panel.Rhythm)hud.MusicGame.Tick();
            else if(hud.Current==PetHud.Panel.Gomoku)Five.Tick(Time.deltaTime);
            else if(hud.Current==PetHud.Panel.Board)BoardTick();
            else if(hud.Current==PetHud.Panel.Stack)hud.StackTick();
            GlassPose();return;
        }
        // Let one-shot animations finish, but never lose a timed round while browsing.
        Echo.Tick();
        if(reference||(PlayingTogether&&hud.IsOpen))return;
        StageTick();
        elapsed+=Time.deltaTime;
        float p=Progress;
        backdrop.SetFloat("_Hearts",Activity=="Stomp"?(elapsed<.5f?2:1):0);
        float heading=InStudio?195.47f:188;
        float roll=0,air=0,scale=baseScale;
        if(!InStudio)scale=Mathf.Lerp(baseScale,.93f,Mathf.InverseLerp(Home.z,.15f,PetPosition.z));
        switch(Activity)
        {
            case "Walk":
                actor.transform.position=Vector3.Lerp(from,to,p);
                var d=to-from;
                heading=d.z>.4f?Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg:d.x>0?133:227;
                if(p>=1)Arrive();
                break;
            case "Climb":case "Wake":
                bool sleep=Activity=="Climb";
                float u=Mathf.SmoothStep(0,1,p);
                float angle=sleep?u:1-u;
                air=Mathf.Sin(p*Mathf.PI);
                actor.transform.position=Vector3.Lerp(from,to,u)+Vector3.up*.235f*air;
                roll=77*angle;
                scale=Mathf.Lerp(.93f,.83f,angle);
                if(p>=1)
                {
                    if(sleep){Play("Sleep",12);Save();}
                    else Walk(Home,"Home");
                }
                break;
            case "Sleep":
                roll=77+1.4f*Mathf.Sin(elapsed*1.95f);scale=.83f;
                if(p>=1){Life.Finish("Sleep");Wake();Save();}
                break;
            case "Picture":
                heading=345;roll=4*Mathf.Sin(elapsed*2);
                targetGaze=new Vector2(-.1f,.65f);lookUntil=Time.time+.2f;
                if(p>=1){Life.RememberDay("走到床头欣赏挂画");Walk(Home);Save();}
                break;
            case "Read":
                heading=197;
                Room.book.localPosition=PetPosition+new Vector3(-.055f,.327f+.009f*Mathf.Sin(3*elapsed),-.171f);
                Room.book.localRotation=Quaternion.Euler(-29,18,4*Mathf.Sin(3*elapsed));
                if(p>=1){Life.Finish("Read");Say("结局居然是个梦！");Walk(Home);Save();}
                break;
            case "Game":
                heading=25;
                Room.fish.localPosition=new Vector3(.605f+.134f*Mathf.Sin(elapsed*3),.734f+.04f*Mathf.Cos(elapsed*7),1.13f);
                Room.prize.gameObject.SetActive(!solo&&elapsed>=starReady&&stars<3);
                Room.prize.localPosition=new Vector3(.615f+.161f*Mathf.Cos(stars*2.5f),.809f+.027f*Mathf.Sin(elapsed*5),1.048f);
                if(p>=1)
                {
                    bool won=solo?Random.value<.5f:stars==3;
                    if(solo)Life.RememberDay("自己玩了一会儿电脑");
                    Life.Finish("Game",won);
                    if(!solo&&won)Life.Unlock();
                    Say(won?"赢了！这才是我的实力！":"再来一局！刚才手滑了。",2);
                    Play("Idle",0);
                    Perform(won?Show.Proud:Show.Shock);
                    returnAfterShow=true;
                    if(solo)Save();else RecordPlay(ChatMemory.MatchRecord.Catch(starId,stars,joinedStars));
                }
                break;
            case "Caught":case "Eat":
                if(p>=1)
                {
                    if(Activity=="Caught")Explain();
                    else {Play("Idle",0);petTime=1;if(reconcile)Perform(Show.Reconcile);}
                }
                break;
            case "Idle":
                if(returnAfterShow&&!stage.Active){returnAfterShow=false;Walk(Home);}
                else if(!stage.Active&&!pending&&Time.time>=nextMove&&!InStudio&&!hud.IsOpen)ChooseActivity();
                break;
            default:
                if(Activity=="Jump")air=Mathf.Clamp01(1-Mathf.Pow((elapsed*24-22)/8,2));
                if(p>=1)
                {
                    if(!InStudio&&PetPosition.z>-.1f)Walk(Home);
                    else Play("Idle",0);
                }
                break;
        }
        PoseStage(ref heading,ref roll,ref scale,ref air);
        actor.transform.localScale=Vector3.one*scale;
        if(stage.Cue.motion==Motion.Swivel)
            actor.transform.localScale=new Vector3(1-.42f*stretch,1+stretch,1-.42f*stretch)*scale;
        var desired=Quaternion.Euler(0,0,roll)*Quaternion.Euler(0,heading,0);
        actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,desired,Time.deltaTime*370);
        SetShadow(air);
    }
    void Bite()
    {
        float t=Activity=="Caught"?Mathf.Clamp(elapsed-.7f,0,1.5f):elapsed;
        float lift=Mathf.SmoothStep(0,1,t*1.8f);
        var snack=dessert?Room.pudding:Room.cake;
        float scale=actor.transform.localScale.x;
        snack.localPosition=PetPosition+scale*new Vector3(-.031f,.245f+.184f*lift+.018f*Mathf.Sin(t*13),-.232f);
        snack.localScale=Vector3.one*scale*(1-Mathf.SmoothStep(0,1,(t-.85f)/1.53f));
        Room.band.localPosition=PetPosition+new Vector3(.01f,.825f,-.143f)*scale;
        Room.band.localScale=Vector3.one*scale;
    }
    void OnGUI(){
        if(DeskOpen){if(Event.current.type==EventType.Repaint)hud.DeskPanel(null);}
        else if(hud!=null&&!InStudio)hud.Draw();
    }
    void SetShadow(float air)
    {
        if(InStudio)
        {
            var foot=View.transform.InverseTransformPoint(PetPosition);
            backdrop.SetVector("_Foot",new Vector4(foot.x+.015f,foot.y+.003f,air,0));
        }
        Shader.SetGlobalVector("_PetShadow",new Vector4(PetPosition.x,PetPosition.z,air,
            !InStudio&&PetPosition.y<.3f&&air<2?1:0));
    }
    void LateUpdate()
    {
        if(paused||DeskPaused)return;
        if((Activity=="Stomp"||stage.Cue.motion==Motion.Stamp)&&!Speaking){
            ClearPerformanceFace();
            if(Activity!="Stomp"&&angry>=0)face.SetBlendShapeWeight(angry,100);
            return;
        }
        AddPose();
        Gestures();
        petTime=Mathf.Max(0,petTime-Time.deltaTime);
        float joy=Mathf.Clamp01(Mathf.Min(petTime,1.25f-petTime)*5);
        if(Activity=="Jump")joy=Mathf.Clamp01(Mathf.Sin(elapsed*Mathf.PI*.5f));
        float since=Time.time-nextBlink;
        float close=Mathf.SmoothStep(0,1,1-Mathf.Abs(since)/(since<0?.066f:.112f));
        if(Time.time>nextBlink+.11f)nextBlink=Time.time+Random.Range(2.4f,5.1f);
        if(Activity=="Sleep")close=1;
        if(!InStudio&&head&&(Activity=="Idle"||Activity=="Eat"||Activity=="Caught"))
            head.rotation=Quaternion.AngleAxis(-6-6*portrait,actor.transform.right)*head.rotation;
        if(Activity=="Read"||Activity=="Game"||Activity=="Eat"||stage.Cue.prop==Item.Crumbs||stage.Cue.prop==Item.Pad)
        {
            bool game=Activity=="Game";
            float wave=Mathf.Sin(elapsed*(game?17:6));
            if(armL&&armR&&handL&&handR)
            {
                bool reading=Activity=="Read";
                Vector3 focus=game?new Vector3(.55f,.515f,.89f):reading?Room.book.position:(dessert?Room.pudding:Room.cake).position;
                void Reach(Transform arm,Transform hand)
                {
                    float sign=Mathf.Sign(Vector3.Dot(hand.position-PetPosition,actor.transform.right));
                    Vector3 grip=focus+actor.transform.right*(sign*(reading?.146f:.092f)*actor.transform.localScale.x);
                    if(stage.Cue.prop==Item.Pad)
                        grip=stage.Cue.motion==Motion.Sketch&&sign<0?Room.pencil.position:Room.pad.TransformPoint(-sign*.24f,0,-.062f);
                    grip+=Vector3.up*(game?wave*sign*.05f:-.027f);
                    var turn=Quaternion.FromToRotation(hand.position-arm.position,grip-arm.position);
                    arm.rotation=Quaternion.Slerp(Quaternion.identity,turn,Mathf.Clamp01(elapsed*4))*arm.rotation;
                    if(stage.Cue.motion==Motion.Sketch&&sign<0){
                        // Anchor one end to the hand and keep the crayon tip on the page.
                        var tip=Room.pad.TransformPoint(.01f+.073f*Mathf.Sin(stage.Time*7),.012f+.044f*Mathf.Sin(stage.Time*9),-.051f);
                        var hold=hand.position-Vector3.forward*(.042f*PetScale);
                        var axis=tip-hold;
                        Room.pencil.position=hold+axis*.36f;
                        Room.pencil.up=axis.normalized;
                        Room.pencil.localScale=new Vector3(PetScale,axis.magnitude*.64f/.128f,PetScale);
                    }
                }
                Reach(armL,handL);Reach(armR,handR);
            }
            if(head)head.rotation=Quaternion.AngleAxis((game?-7:Activity=="Read"?10:3)+2*wave,actor.transform.right)*head.rotation;
        }
        Expression(joy,close);
    }
}
