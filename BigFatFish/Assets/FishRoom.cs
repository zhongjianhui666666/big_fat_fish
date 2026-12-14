using UnityEngine;

public class FishRoom : MonoBehaviour
{
    public Shader surface;
    public Shader studioShader;
    GameObject studio, cabin;
    Material backdrop;
    bool reference;
    float introEnd;
    public Camera View {get;private set;}
    Animator actor;
    SkinnedMeshRenderer face;
    Transform shadow;
    int blink, happy, left, right, up, down;
    float nextBlink, lastTap=-10, petTime, nextMove, lookUntil;
    int pats;
    Vector2 gaze, targetGaze;
    Vector3 from, to;
    float elapsed, duration;
    public string Activity {get;private set;}="Idle";
    void Start()
    {
        Application.targetFrameRate=Application.isMobilePlatform?30:60;
        QualitySettings.antiAliasing=4;
        Setup();
        if(!enabled)return;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        ShowStudio(true);
        HoldPose();
        introEnd=Time.time+1.6f;
        gameObject.AddComponent<DesktopPreview>().Connect(View);
#endif
        FitScreen();
    }
    void FitScreen()
    {
        View.orthographicSize=studio.activeSelf ? Mathf.Max(.673f,.54f/View.aspect) : Mathf.Max(1.06f,.515f/View.aspect);
    }
    public void ShowStudio(bool show)
    {
        studio.SetActive(show);
        cabin.SetActive(!show);
        shadow.gameObject.SetActive(!show);
        View.transform.rotation=Quaternion.Euler(show?2.805f:12,0,0);
        View.transform.position=(show?new Vector3(.017f,.576f,0):Vector3.up*.51f)-View.transform.forward*4;
        actor.transform.rotation=Quaternion.Euler(0,show?195.47f:165,0);
        FitScreen();
        SetShadow(0);
    }
    public void Setup()
    {
        shadow=Harbor.Build(transform,surface);
        cabin=transform.Find("Cabin").gameObject;
        View=new GameObject("View").AddComponent<Camera>();
        View.transform.SetParent(transform,false);
        View.tag="MainCamera";
        View.gameObject.AddComponent<AudioListener>();
        View.orthographic=true;
        View.farClipPlane=12;
        View.allowHDR=false;
        View.allowMSAA=true;
        View.orthographicSize=1.06f;
        View.transform.rotation=Quaternion.Euler(12,0,0);
        View.transform.position=Vector3.up*.51f-View.transform.forward*4;
        View.clearFlags=CameraClearFlags.SolidColor;
        View.backgroundColor=new Color(.73f,.84f,.95f);
        studio=GameObject.CreatePrimitive(PrimitiveType.Quad);
        studio.name="Studio gradient";
        studio.transform.SetParent(View.transform,false);
        studio.transform.localPosition=Vector3.forward*7;
        studio.transform.localScale=Vector3.one*40;
        studio.GetComponent<Renderer>().sharedMaterial=backdrop=new Material(studioShader);
        studio.SetActive(false);
        var prefab=Resources.Load<GameObject>("Fish");
        if(!prefab)
        {
            Debug.LogError("Missing local character. Run the private asset setup in README.md.");
            enabled=false;
            return;
        }
        actor=Instantiate(prefab,transform).GetComponent<Animator>();
        actor.transform.rotation=Quaternion.Euler(0,165,0);
        face=System.Array.Find(actor.GetComponentsInChildren<SkinnedMeshRenderer>(),r=>r.sharedMesh.blendShapeCount>5);
        var mesh=face.sharedMesh;
        blink=mesh.GetBlendShapeIndex("blink");
        happy=mesh.GetBlendShapeIndex("happy");
        left=mesh.GetBlendShapeIndex("lookleft");
        right=mesh.GetBlendShapeIndex("lookRight");
        up=mesh.GetBlendShapeIndex("lookup");
        down=mesh.GetBlendShapeIndex("lookDown");
        nextBlink=Time.time+1.7f;
        nextMove=Time.time+9;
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
    void Play(string state,float seconds)
    {
        reference=false;
        introEnd=0;
        actor.speed=1;
        Activity=state;
        elapsed=0;
        duration=seconds;
        actor.CrossFadeInFixedTime(state,.14f,0,0);
        nextMove=Time.time+seconds+Random.Range(8f,15f);
        petTime=0;
    }
    void Walk(float x)
    {
        float limit=Mathf.Min(.29f,View.orthographicSize*View.aspect-.412f);
        from=actor.transform.position;
        to=new Vector3(Mathf.Clamp(x,-limit,limit),0,0);
        if(Mathf.Abs(from.x-to.x)<.035f) return;
        Play("Walk",Mathf.Max(.52f,Mathf.Abs(to.x-from.x)/.26f));
    }
    Vector2 Offset(Vector2 pixel)
    {
        Vector3 origin=View.WorldToScreenPoint(actor.transform.position);
        return (pixel-new Vector2(origin.x,origin.y))*(2*View.orthographicSize/View.pixelHeight);
    }
    void Look(Vector2 pixel)
    {
        var offset=Offset(pixel);
        targetGaze=Vector2.ClampMagnitude((offset-Vector2.up*.6f)*2,1);
        lookUntil=Time.time+.85f;
    }
    public void Tap(Vector2 pixel)
    {
        if(reference)Play("Idle",0);
        if(Time.time-lastTap<.16f || Activity=="Jump" || Activity=="Stomp")return;
        Look(pixel);
        var offset=Offset(pixel);
        var gap=Time.time-lastTap;
        lastTap=Time.time;
        nextMove=Time.time+10;
        if(offset.y>.985f) {Play("Jump",2);return;}
        if(Mathf.Abs(offset.x)>.36f || offset.y<-.02f)
        {
            Walk(actor.transform.position.x+offset.x);
            return;
        }
        if(offset.y<.43f){Play("Stomp",5);return;}
        if(Activity=="Walk")Play("Idle",0);
        pats=gap<1.3f?pats+1:1;
        if(pats>=3){Play("Stomp",5);pats=0;}
        else petTime=1.25f;
    }
    void HoldPose()
    {
        actor.transform.position=Vector3.zero;
        Play("Stomp",5);
        actor.speed=0;
        actor.Play("Stomp",0,0);
        reference=true;
        backdrop.SetFloat("_Hearts",2);
        SetShadow(0);
    }
    void Update()
    {
        FitScreen();
        if(introEnd>0 && Time.time>=introEnd)Play("Idle",0);
        if(Input.GetKeyDown(KeyCode.B))
        {
            if(reference)Play("Idle",0);
            ShowStudio(!studio.activeSelf);
        }
        if(Input.GetKeyDown(KeyCode.R))
        {
            ShowStudio(true);
            HoldPose();
        }
        if(Input.GetKeyDown(KeyCode.Space))Play("Stomp",5);
        if(Input.GetKeyDown(KeyCode.J))Play("Jump",2);
        if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
        if(Input.touchCount>0)
        {
            var touch=Input.GetTouch(0);
            if(touch.phase==TouchPhase.Began)Tap(touch.position);
            else Look(touch.position);
        }
        else if(Input.GetMouseButtonDown(0))Tap(MousePixel());
        else if(Input.GetMouseButton(0))Look(MousePixel());
        if(reference)return;
        elapsed+=Time.deltaTime;
        backdrop.SetFloat("_Hearts",Activity=="Stomp"?(elapsed<.5f?2:1):0);
        float heading=studio.activeSelf?195.47f:165;
        if(Activity=="Walk")
        {
            float t=Mathf.Clamp01(elapsed/duration);
            actor.transform.position=Vector3.Lerp(from,to,t);
            heading=to.x>from.x?144:216;
        }
        if(Activity!="Idle" && elapsed>=duration)Play("Idle",0);
        if(Activity=="Idle" && Time.time>=nextMove)
            Walk(actor.transform.position.x>0?-.1f:.1f);
        actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,Quaternion.Euler(0,heading,0),Time.deltaTime*305);
        float air=Activity=="Jump"?Mathf.Clamp01(1-Mathf.Pow((elapsed*24-22)/8,2)):0;
        SetShadow(air);
    }
    Vector2 MousePixel()
    {
        return new Vector2(Input.mousePosition.x*View.pixelWidth/Screen.width,
                           Input.mousePosition.y*View.pixelHeight/Screen.height);
    }
    void SetShadow(float air)
    {
        if(studio.activeSelf)
        {
            var foot=View.transform.InverseTransformPoint(actor.transform.position);
            backdrop.SetVector("_Foot",new Vector4(foot.x+.015f,foot.y+.003f,air,0));
        }
        shadow.position=actor.transform.position;
        shadow.localScale=new Vector3(.51f-.17f*air,.002f,.34f-.11f*air);
    }
    void LateUpdate()
    {
        // The stomp clip owns all facial channels during its performance.
        if(Activity=="Stomp")return;
        petTime=Mathf.Max(0,petTime-Time.deltaTime);
        float joy=Mathf.Clamp01(Mathf.Min(petTime,1.25f-petTime)*5);
        if(Activity=="Jump")joy=Mathf.Clamp01(Mathf.Sin(elapsed*Mathf.PI*.5f));
        float close=Mathf.Clamp01(1-Mathf.Abs(Time.time-nextBlink)/.11f);
        if(Time.time>nextBlink+.11f)nextBlink=Time.time+Random.Range(2.4f,5.1f);
        gaze=Vector2.MoveTowards(gaze,Time.time<lookUntil?targetGaze:Vector2.zero,Time.deltaTime*5);
        face.SetBlendShapeWeight(happy,joy*95);
        face.SetBlendShapeWeight(blink,close*100*(1-joy));
        float strength=(1-joy)*(1-close)*55;
        face.SetBlendShapeWeight(left,Mathf.Max(0,gaze.x)*strength);
        face.SetBlendShapeWeight(right,Mathf.Max(0,-gaze.x)*strength);
        face.SetBlendShapeWeight(up,Mathf.Max(0,gaze.y)*strength);
        face.SetBlendShapeWeight(down,Mathf.Max(0,-gaze.y)*strength);
    }
}
