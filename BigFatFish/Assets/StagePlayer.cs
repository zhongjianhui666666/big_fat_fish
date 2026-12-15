using UnityEngine;
using System.Collections.Generic;

// Procedural layer over authored animation. Root and bone offsets are never baked into saves.
public partial class FishRoom
{
    readonly ShowClock stage=new ShowClock();
    public Show Performance=>stage.Id;
    public string Mark=>stage.Cue.mark;
    public float ShowTime=>stage.Time;
    Vector3 anchor,offset;
    float zoom,tilt,arms,lean,turn,lift,mirror=1,idleLook;
    int angry,sad,relaxed,wink,aa;
    bool reconcile;
    AudioSource speaker;
    readonly Dictionary<Chime,AudioClip> sounds=new Dictionary<Chime,AudioClip>();
    void BindStage(Mesh mesh)
    {
        angry=mesh.GetBlendShapeIndex("angry");sad=mesh.GetBlendShapeIndex("sad");
        relaxed=mesh.GetBlendShapeIndex("relaxed");wink=mesh.GetBlendShapeIndex("blinkLeft");aa=mesh.GetBlendShapeIndex("aa");
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        stage.Enter+=Cue;
        actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    }
#if UNITY_STANDALONE_WIN
    internal event System.Action<AudioClip> PreviewTone;
#endif
    void Sound(Chime id)
    {
        if(id==Chime.Quiet||Life.muted)return;
        if(!sounds.TryGetValue(id,out var clip)){
            float[] notes=id==Chime.Bright?new[]{523f,659,784,1047}:id==Chime.Low?new[]{315f,212}:
                id==Chime.Chirp?new[]{784f,988}:id==Chime.Bell?new[]{659f,880,988}:id==Chime.Splash?new[]{190f,430,690}:
                id==Chime.Brush?new[]{330f,390,265,310}:id==Chime.Crunch?new[]{217f,160,241}:new[]{525f};
            const int rate=22050,len=2450;
            float[] data=new float[notes.Length*len];
            for(int i=0;i<data.Length;i++){
                float t=(i%len)/(float)len,f=notes[i/len];
                float phase=2*Mathf.PI*len/rate*f*t*(1+(id==Chime.Pop?.38f:.015f)*t);
                float tone=id==Chime.Brush||id==Chime.Crunch?Mathf.Sin(i*193.3f+Mathf.Sin(i*43.17f)*102):Mathf.Sin(phase)+.17f*Mathf.Sin(phase*2);
                data[i]=tone*Mathf.Min(1,t*20)*(1-t)*(1-t)*.15f;
            }
            clip=AudioClip.Create(id.ToString(),data.Length,1,rate,false);clip.SetData(data,0);sounds.Add(id,clip);
        }
        speaker.PlayOneShot(clip);
#if UNITY_STANDALONE_WIN
        PreviewTone?.Invoke(clip);
#endif
    }
    void Cue(Beat b)
    {
        Sound(b.sound);
        if(b.line!=null)Say(b.line,Mathf.Max(1.7f,b.seconds));
        if(b.motion==Motion.Stamp||b.motion==Motion.Spring||b.motion==Motion.Run)
            actor.CrossFadeInFixedTime(b.motion==Motion.Stamp?"Stomp":b.motion==Motion.Spring?"Jump":"Walk",.12f,0,b.motion==Motion.Stamp?1.16f:0);
        else if(Activity=="Idle"||Activity=="Caught")
            actor.CrossFadeInFixedTime("Idle",.14f,0,0);
    }
    public void Perform(Show id,bool interrupt=false)
    {
        if(id==Show.None||InStudio)return;
        if(Activity=="Idle")MessageEnd=0;
        mirror=Random.value>.5f?1:-1;
        stage.Start(id,interrupt);
        nextMove=Time.time+Random.Range(10f,17f);
    }
    void ResetStage()
    {
        if(stage.Active)stage.Stop();
        RemoveOffset();
        Room.pad.gameObject.SetActive(false);
        Room.pencil.gameObject.SetActive(false);
        tilt=lean=arms=lift=turn=zoom=0;
    }
    void RemoveOffset()
    {
        if(offset.sqrMagnitude>0)actor.transform.position-=offset;
        offset=Vector3.zero;
    }
    void StageTick()
    {
        if(!stage.Active)return;
        var done=stage.Tick(Time.deltaTime);
        if(done==Show.None)return;
        if(done==Show.Draw){Life.drawings++;Life.Note("画了一只蓝鲸");Save();}
        if(done==Show.Retort||done==Show.Boo||done==Show.Hide)Life.Feel("得意",45);
        if(!stage.Active&&Activity=="Idle")actor.CrossFadeInFixedTime("Idle",.17f);
        if(stage.Active)nextMove=Time.time+9;
    }
    // Relative poses use the actor's rig axes, so they also work at portrait scale.
    void PoseStage(ref float heading,ref float roll,ref float scale,ref float air)
    {
        Beat b=stage.Cue;
        Motion m=b.motion;
        float dt=Time.deltaTime,t=stage.Time,p=stage.Phase;
        float side=mirror,w=Mathf.Sin(t*9),arc=4*p*(1-p);
        float headZ=0,pitch=0,raise=0,yaw=0,bank=0;
        Vector3 pos=PetPosition;
        anchor=pos;
        float bob=0;
        bool hidden=false;
        switch(m){
            case Motion.Tilt:headZ=17*side;bank=4*side;pitch=-4;break;
            case Motion.Fold:yaw=side*37;headZ=-side*13;pitch=-13;raise=-18;break;
            case Motion.Shield:raise=69;pitch=9;bank=w*6;break;
            case Motion.Shrug:raise=43;pitch=-14;bob=.075f*arc;break;
            case Motion.Wave:raise=66+19*w;headZ=side*10;bank=3*w;break;
            case Motion.Wobble:bank=w*9;headZ=-w*13;raise=29+w*20;yaw=w*23;break;
            case Motion.Reach:raise=46;pitch=-7;bank=side*6;break;
            case Motion.Duck:pitch=19;headZ=side*8;bank=side*5;break;
            case Motion.Yawn:pitch=-18;raise=85*arc;bank=6*w;break;
            case Motion.Bounce:bob=.17f*Mathf.Abs(Mathf.Sin(2*Mathf.PI*p));raise=76;bank=w*8;break;
            case Motion.Clap:raise=46+18*w;bob=.025f*Mathf.Abs(w);break;
            case Motion.Shimmy:bank=8*w;headZ=-5*w;yaw=18*w;raise=25;break;
            case Motion.Sniff:headZ=w*10;pitch=11+6*w;yaw=32*Mathf.Sin(t*4);break;
            case Motion.Sneak:pos.x+=side*.21f*Mathf.Sin(p*Mathf.PI);bank=4*w;pitch=10;yaw=12*w;break;
            case Motion.Bite:pitch=6+5*w;break;
            case Motion.Stash:yaw=side*31;pitch=-7;raise=-22;headZ=side*9;break;
            case Motion.Sketch:headZ=6*w;pitch=14;break;
            case Motion.Display:headZ=-9;bank=4;break;
            case Motion.Run:
                pos=Vector3.Lerp(anchor,BedFront,Mathf.SmoothStep(0,1,p));
                scale=Mathf.Lerp(scale,.81f,p);heading=326;
                pos.y-=.86f*Mathf.SmoothStep(0,1,(p-.69f)/.31f);break;
            case Motion.Vanish:pos.y=-2;hidden=true;break;
            case Motion.Peek:
                pos=new Vector3(-.51f+.072f*Mathf.Sin(t*3),Mathf.Lerp(-.48f,.066f,Mathf.SmoothStep(0,1,t*4))+.025f*w,1.536f);
                scale=.75f;headZ=15*side;hidden=true;break;
            case Motion.Pounce:
                pos=Vector3.Lerp(new Vector3(-.51f,.066f,1.536f),anchor,p);
                bob=.59f*arc;scale=Mathf.Lerp(.75f,scale,p);raise=83*arc;bank=side*12*arc;break;
            case Motion.Lift:
                pos=dragPoint;bank=dragRoll;headZ=-bank*.55f;raise=55+w*18;air=1;break;
            case Motion.Drop:pos.y=dropHeight*(1-p*p);air=1-p;raise=46*arc;break;
            case Motion.Spring:air=Mathf.Clamp01(1-Mathf.Pow((t*24-22)/8,2));break;
        }
        if(!stage.Active&&Activity=="Idle"&&!InStudio){
            pitch=1.8f*Mathf.Sin(Time.time*2.1f);
            bank=1.45f*Mathf.Sin(Time.time*1.6f);
            if(Time.time>idleLook&&Time.time>lookUntil){
                targetGaze=new Vector2(Random.Range(-.7f,.7f),Random.Range(-.26f,.43f));
                lookUntil=Time.time+Random.Range(.7f,1.55f);idleLook=Time.time+Random.Range(2.3f,4.5f);
            }
        }
        float k=1-Mathf.Exp(-dt*14);
        tilt=Mathf.Lerp(tilt,headZ,k);lean=Mathf.Lerp(lean,pitch,k);arms=Mathf.Lerp(arms,raise,k);
        turn=Mathf.Lerp(turn,yaw,k);lift=Mathf.Lerp(lift,bank,k);
        zoom=Mathf.Lerp(zoom,b.zoom,1-Mathf.Exp(-dt*7));
        if(!InStudio)View.orthographicSize*=1-zoom;
        heading+=turn;roll+=lift;
        pos.y+=bob;
        offset=pos-anchor;
        actor.transform.position=pos;
        if(hidden)air=2;else air=Mathf.Max(air,Mathf.Clamp01(bob*4));
        var pad=Room.pad;
        bool drawing=b.prop==Item.Pad;
        pad.gameObject.SetActive(drawing);
        Room.pencil.gameObject.SetActive(m==Motion.Sketch);
        if(drawing){
            pad.position=pos+new Vector3(0,m==Motion.Display?.325f:.276f,-.196f)*scale;
            pad.localScale=Vector3.one*scale*.9f;
            pad.rotation=Quaternion.Euler(m==Motion.Display?16:32,0,4+2*w);
            for(int i=0;i<Room.art.Length;i++)Room.art[i].gameObject.SetActive(stage.Index>1||(m==Motion.Sketch&&p*5.3f>i));
            Room.pencil.position=pad.TransformPoint(.082f+.057f*Mathf.Sin(t*7),-.042f+.05f*w,-.086f);
            Room.pencil.localScale=Vector3.one*scale;
            Room.pencil.rotation=pad.rotation*Quaternion.Euler(26,0,36+12*w);
        }
        bool raid=b.prop==Item.Crumbs;
        Room.band.gameObject.SetActive(raid||b.prop==Item.Ribbon);
        if(raid||b.prop==Item.Ribbon){
            Room.band.position=pos+new Vector3(.01f,.825f,-.143f)*scale;
            Room.band.localScale=Vector3.one*scale;
        }
        if(Activity=="Caught")Room.cake.gameObject.SetActive(raid);
        if(raid||b.prop==Item.Food)Bite();
    }
    void AddPose()
    {
        if(head)head.rotation=Quaternion.Euler(0,0,tilt)*Quaternion.AngleAxis(lean,actor.transform.right)*head.rotation;
        void Arm(Transform bone,float side)
        {
            if(!bone)return;
            if(stage.Cue.motion==Motion.Wave&&side<0)return;
            bone.rotation=Quaternion.AngleAxis(arms*side,Vector3.forward)*bone.rotation;
        }
        Arm(armL,1);Arm(armR,-1);
    }
    void Expression(ref float joy,ref float close,ref float chew)
    {
        Beat b=stage.Cue;
        float f=Mathf.SmoothStep(0,1,stage.Time*7);
        float wave=Mathf.Abs(Mathf.Sin(stage.Time*10));
        float Weight(Look type)=>b.face==type?f:0;
        joy=Mathf.Max(joy,Weight(Look.Smile));
        close=Mathf.Max(close,Weight(Look.Shut));
        float speech=Weight(Look.Talk)*wave;
        chew=Mathf.Max(chew,Weight(Look.Wonder)*83);
        if(Echo!=null&&Echo.Repeating)chew=76*Mathf.Abs(Mathf.Sin(Time.time*17));
        if(b.face==Look.Chew)chew=wave*85;
        void Morph(int i,float w){if(i>=0)face.SetBlendShapeWeight(i,100*w);}
        Morph(angry,Weight(Look.Glare));Morph(sad,Weight(Look.Hurt));
        Morph(wink,Weight(Look.Wink)*(1-close));Morph(relaxed,Weight(Look.Sleepy));
        Morph(aa,Mathf.Max(speech*.69f,b.motion==Motion.Yawn?.78f*f:0));
    }
}
