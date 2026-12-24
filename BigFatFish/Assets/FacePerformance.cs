using UnityEngine;

// Blend the eye and mouth tracks independently. The original animator also writes
// the face every frame, so all interpolation state lives here, outside the mesh.
public partial class FishRoom
{
    int smileEyes,openSmile,grin,smirk,pout,surprise,roundMouth,otherWink;
    int angry,sad,relaxed,wink,aa;
    float[] desired,weights;
    float warmth,sayTime;
    MaterialPropertyBlock skinBlock;
    static readonly int Rosy=Shader.PropertyToID("_Rosy");
    void BindFace(Mesh mesh)
    {
        int Key(string key)=>mesh.GetBlendShapeIndex(key);
        smileEyes=Key("happyEyes");openSmile=Key("laugh");grin=Key("grin");
        smirk=Key("smirk");pout=Key("pout");surprise=Key("surprised");
        roundMouth=Key("ou");otherWink=Key("blinkRight");
        angry=Key("angry");sad=Key("sad");relaxed=Key("relaxed");
        wink=Key("blinkLeft");aa=Key("aa");
        desired=new float[mesh.blendShapeCount];weights=new float[desired.Length];
        skinBlock=new MaterialPropertyBlock();
    }
    void ClearPerformanceFace()
    {
        for(int i=0;i<weights.Length;i++){
            weights[i]=0;
            if(i>=smileEyes&&smileEyes>=0)face.SetBlendShapeWeight(i,0);
        }
        warmth=0;skinBlock.Clear();face.SetPropertyBlock(skinBlock,0);
    }
    void Expression(float joy,float close)
    {
        var cue=stage.Cue;
        var look=cue.face;
        float t=stage.Time,p=stage.Phase,dt=Time.deltaTime;
        System.Array.Clear(desired,0,desired.Length);
        void Set(int index,float value){if(index>=0)desired[index]=Mathf.Clamp01(value);}
        float smile=0,laugh=0,teeth=0,oh=0,small=0,lip=0,oo=0,flush=0,shy=0;
        float winkAmount=0,cry=0,glare=0;
        var aim=Time.time<lookUntil?targetGaze:Vector2.zero;
        bool talk=false;
        if(!AtGlass&&!InStudio&&!stage.Active&&Activity=="Idle"){
            if(Life.Feeling=="气鼓鼓"||Life.Feeling=="生闷气")lip=.86f;
            else if(Life.Feeling=="肚子饿"||Life.Feeling=="犯困")small=.45f;
            else smile=.68f;
        }
        if(AtGlass&&Waiting)look=Look.Doubt;
        else if(AtGlass&&!stage.Active){
            // Close-ups expose seams when opposite mouth shapes are added together.
            // Choose one resting mouth. The speech layer below can crossfade from it.
            look=Look.Neutral;
            float breath=Mathf.Sin(Time.time*2.6f);
            // Brief smiling eyes, with open eyes between expressions to follow the player.
            float beam=Mathf.SmoothStep(0,1,(Mathf.Sin(Time.time*1.47f)-.62f)*4);
            switch(Life.Feeling){
                case "气鼓鼓":
                    lip=.88f;glare=.72f;flush=.85f;aim=new Vector2(.26f,-.08f);break;
                case "生闷气":
                    lip=.74f;glare=.41f;flush=.58f;aim=new Vector2(-.58f,-.21f);break;
                case "不满":
                    lip=.59f;glare=.28f;flush=.42f;aim=Vector2.down*.28f;break;
                case "肚子饿":
                    oo=.48f+.06f*breath;flush=.46f;aim=Vector2.down*.52f;break;
                case "犯困":
                    close=Mathf.Max(close,.48f+.09f*breath);small=.28f+.06f*breath;flush=.36f;break;
                case "心虚":
                    lip=.36f;flush=.77f;aim=new Vector2(.52f*Mathf.Sin(Time.time*1.8f),-.32f);break;
                case "好奇":
                    oh=.58f;aim=new Vector2(.24f*breath,.11f);flush=.4f;break;
                case "开心":
                    smile=.94f;flush=.72f;break;
                case "超开心":
                    laugh=.79f+.12f*beam;flush=.92f;joy=beam;break;
                case "得意":
                    teeth=.8f;flush=.6f;aim=new Vector2(.32f,.1f);break;
                case "精神":
                    laugh=.68f;flush=.56f;aim=Vector2.up*.12f;break;
                case "满足":
                    smile=.86f;joy=beam;flush=.81f;break;
                default:
                    smile=.77f;flush=.43f;break;
            }
        }
        switch(look){
            case Look.Wonder:oh=.98f;aim=Vector2.up*.17f;break;
            case Look.Glare:glare=1;break;
            case Look.Sleepy:close=1;smile=.86f;flush=.38f;break;
            case Look.Smile:joy=1;smile=.98f;flush=.87f;break;
            case Look.Wink:winkAmount=1;teeth=.95f;flush=.61f;break;
            case Look.Hurt:cry=1;aim=Vector2.down*.33f;break;
            case Look.Shut:close=1;break;
            case Look.Talk:talk=true;break;
            case Look.Chew:
                aim=Vector2.down*.82f;
                float chew=.5f-.5f*Mathf.Cos(t*15);
                joy=Mathf.SmoothStep(0,1,t*3);
                oo=.82f*(1-chew);smile=.88f*chew;flush=.71f;
                break;
            case Look.Warm:smile=1;flush=.47f;break;
            case Look.OpenSmile:laugh=1;flush=.74f;aim=Vector2.up*.19f;break;
            case Look.Beam:
                joy=Mathf.SmoothStep(0,1,(t+.04f)*5);
                float open=1-Mathf.SmoothStep(0,1,(p-.56f)*3.6f);
                laugh=open;smile=1-open;flush=1;break;
            case Look.Focus:aim=Vector2.down*.9f;small=.28f;break;
            case Look.Doubt:
                aim=t<.38f?new Vector2(mirror*.95f,.29f):new Vector2(-.23f*mirror,.08f);
                oh=t<.36f?.75f:.12f;lip=t<.36f?0:.73f;
                break;
            case Look.Pout:lip=1;aim=new Vector2(-mirror*.88f,-.27f);flush=.7f;break;
            case Look.Mischief:
                smile=t<.35f?.9f:0;teeth=t<.35f?0:1;
                winkAmount=Mathf.SmoothStep(0,1,(t-.13f)*8);flush=.86f;break;
        }
        if(Activity=="Read")aim=Vector2.down*.75f;
        if(Activity=="Sleep"){close=1;smile=.68f;}
        if(Activity=="Jump"){laugh=joy;flush=joy*.53f;}
        if(cue.motion==Motion.Yawn){small=Mathf.Sin(p*Mathf.PI);smile=0;}
        if(cue.motion==Motion.Sniff)aim=new Vector2(Mathf.Sin(t*4+.5f),-.27f);
        if(cue.motion==Motion.Sketch)aim=new Vector2(.6f*Mathf.Sin(t*7),-.8f);
        if(cue.motion==Motion.Sneak||cue.motion==Motion.Stash)aim=new Vector2(mirror*(p<.52f?1:-1),0);
        if(cue.motion==Motion.Present){
            aim=p<.17f&&look==Look.OpenSmile?Vector2.down*.8f:Vector2.up*.18f;
            if(look==Look.Doubt)aim=Vector2.up*.43f;
        }
        // Punctuation creates rests. No speech service is needed to shape the vowels.
        bool echo=Echo!=null&&Echo.Repeating;
        if(!echo&&VocalPose(out int vowel,out float opening)){
            smile*=1-opening;teeth*=1-opening;oh*=1-opening;small*=1-opening;lip*=1-opening;laugh*=1-opening;
            if(vowel==0)small+=opening;
            else if(vowel==1)teeth+=opening;
            else if(vowel==2)oo+=opening;
            else if(vowel==3)laugh+=opening;
            else oh+=opening;
        }
        else if(echo||talk||(cue.line!=null&&Time.time<MessageEnd&&look!=Look.Chew&&cry+glare<.2f)){
            float syllable=(echo?Time.time:Time.time-sayTime)*5.3f;
            int i=Mathf.Max(0,Mathf.FloorToInt(syllable));
            bool spoken=!string.IsNullOrEmpty(Message)&&i<Message.Length&&!char.IsPunctuation(Message[i]);
            if(echo||spoken){
                float amount=.93f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Repeat(syllable,1)),.72f);
                smile*=1-amount;teeth*=1-amount;oh*=1-amount;small*=1-amount;lip*=1-amount;
                laugh*=1-amount;
                int shape=echo?i%4:Message[i]%4;
                if(shape==0)oo+=amount;
                else if(shape==1)teeth+=amount;
                else if(shape==2||look==Look.OpenSmile)laugh+=amount;
                else small+=amount;
            }
        }
        if(!InStudio&&stage.Active&&t<.19f&&cue.motion==Motion.Duck)close=Mathf.Max(close,Mathf.Sin(t/.19f*Mathf.PI));
        if(Performance==Show.Pat||Performance==Show.Purr)joy=Mathf.Max(joy,stage.Index==1?1:0);
        if(Performance==Show.Nod&&stage.Index==0)shy=Mathf.SmoothStep(0,1,p);
        close=Mathf.Max(close,shy);
        if(AtGlass&&(hud.Grabbing||hud.Lift>0&&hud.Transfer<1)){
            // Keep eye contact even if a preceding tap started a smiling-eyes cue.
            aim=targetGaze;
            joy=close=winkAmount=0;
        }
        float single=winkAmount*(1-close);
        float eyesFree=(1-joy)*(1-cry)*(1-glare);
        Set(smileEyes>=0?smileEyes:happy,joy);
        Set(wink,mirror>0?single:0);Set(otherWink,mirror<0?single:0);
        Set(angry,glare);Set(sad,cry);Set(relaxed,0);
        Set(blink,close*eyesFree);
        Set(smirk,smile);Set(openSmile,laugh);Set(grin,teeth);Set(pout,lip);
        Set(surprise>=0?surprise:mouth,oh);Set(aa,small);Set(roundMouth,oo);
        gaze=Vector2.MoveTowards(gaze,aim,dt*10);
        float strength=eyesFree*(1-close)*(1-single)*.9f;
        Set(left,gaze.x*strength);Set(right,-gaze.x*strength);
        Set(up,gaze.y*strength);Set(down,-gaze.y*strength);
        // Blink is deliberately quicker than a smile or a blush.
        float blend=1-Mathf.Exp(-dt*19);
        for(int i=0;i<weights.Length;i++){
            float w=Mathf.Lerp(weights[i],desired[i],i==blink?1:blend);
            weights[i]=w<.002f?0:w>.998f?1:w;
            face.SetBlendShapeWeight(i,100*weights[i]);
        }
        warmth=Mathf.Lerp(warmth,flush,1-Mathf.Exp(-dt*6));
        skinBlock.SetFloat(Rosy,warmth);face.SetPropertyBlock(skinBlock,0);
    }
}
