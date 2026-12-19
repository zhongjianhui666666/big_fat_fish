using UnityEngine;

public partial class FishRoom
{
    Transform elbowL,elbowR,earL,earR,tuft,tail,fringeL,fringeR;
    float gather,cheek,clap,beckon,headTurn,finFollow,finVelocity,previousTilt;
    float bowlReach,bowlHeight;
    // Constant animation tracks may be stripped. Restore local rotations before
    // Animator sampling so a procedural offset never becomes next frame's input.
    readonly Transform[] accents=new Transform[16];
    readonly Quaternion[] beforeAccent=new Quaternion[16];
    int accentCount;
    void RestoreAccents()
    {
        while(extendedCount>0){
            int i=--extendedCount;
            if(extended[i])extended[i].localPosition=originalLengths[i];
        }
        while(accentCount>0){
            int i=--accentCount;
            if(accents[i])accents[i].localRotation=beforeAccent[i];
        }
    }
    void BindGestures()
    {
        foreach(Transform b in actor.GetComponentsInChildren<Transform>()){
            switch(b.name){
                case "upper_leg.L":thighL=b;break;
                case "upper_leg.R":thighR=b;break;
                case "lower_leg.L":kneeL=b;break;
                case "lower_leg.R":kneeR=b;break;
                case "Q_QunZi.L":hemL=b;break;
                case "Q_QunZi.R":hemR=b;break;
                case "Z_QunZi":apron=b;break;
                case "lower_arm.L":elbowL=b;break;
                case "lower_arm.R":elbowR=b;break;
                case "ErDuo.L":earL=b;break;
                case "ErDuo.R":earR=b;break;
                case "DaiMao":tuft=b;break;
                case "WeiBa":tail=b;break;
                case "LiuHai.L":fringeL=b;break;
                case "LiuHai.R":fringeR=b;break;
            }
        }
    }
    // Two-link wrist solve. Elbows stay on their own side of the body and the
    // wrist target is clamped to the lengths sampled from the animated skeleton.
    static void Guide(Transform arm,Transform elbow,Transform hand,Vector3 target,Vector3 pole,float weight)
    {
        if(!arm||!elbow||!hand||weight<.003f)return;
        Vector3 a=arm.position,b=elbow.position,c=hand.position;
        float u=(b-a).magnitude,v=(c-b).magnitude;
        if(u<.001f||v<.001f)return;
        Vector3 dir=(target-a).normalized;
        float d=Mathf.Clamp((target-a).magnitude,Mathf.Abs(u-v)+.001f,u+v-.0004f);
        float along=(d*d+u*u-v*v)/(2*d);
        float outwards=Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
        Vector3 bend=Vector3.ProjectOnPlane(pole,dir).normalized;
        var oldArm=arm.localRotation;var oldElbow=elbow.localRotation;
        arm.rotation=Quaternion.FromToRotation(b-a,dir*along+bend*outwards)*arm.rotation;
        elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,a+dir*d-elbow.position)*elbow.rotation;
        arm.localRotation=Quaternion.Slerp(oldArm,arm.localRotation,weight);
        elbow.localRotation=Quaternion.Slerp(oldElbow,elbow.localRotation,weight);
    }
    void Gestures()
    {
        float t=stage.Time,p=stage.Phase,dt=Time.deltaTime;
        var b=stage.Cue;
        var m=b.motion;
        float k=1-Mathf.Exp(-dt*17);
        bool free=b.prop==Item.Empty&&Activity=="Idle"&&!InStudio;
        bool folded=m==Motion.Gather||m==Motion.Shield||Performance==Show.Pat||Performance==Show.Purr;
        gather=Mathf.Lerp(gather,free&&folded?1:0,k);
        cheek=Mathf.Lerp(cheek,free&&m==Motion.Cheek?1:0,k);
        clap=Mathf.Lerp(clap,free&&m==Motion.Clap?1:0,k);
        beckon=Mathf.Lerp(beckon,free&&m==Motion.Beckon?1:0,k);
        float watching=m==Motion.Cheek?mirror*11:m==Motion.Fold?-mirror*12:m==Motion.Sniff?Mathf.Sin(t*4)*13:0;
        if(free&&m==Motion.Rest)watching=-gaze.x*9;
        headTurn=Mathf.Lerp(headTurn,watching,1-Mathf.Exp(-dt*7));
        if(head)head.rotation=Quaternion.AngleAxis(headTurn,Vector3.up)*head.rotation;

        void PoseHand(Transform arm,Transform elbow,Transform hand,float side)
        {
            Vector3 pole=-actor.transform.right*side-Vector3.up*.69f;
            void Move(float x,float y,float z,float amount)
            {
                var point=actor.transform.TransformPoint(-side*x,y,z);
                Guide(arm,elbow,hand,point,pole,amount);
            }
            if(AtGlass){
                if(hud.Current==PetHud.Panel.Rhythm){
                    hud.MusicGame.Hand(side,out float x,out float y,out float z);
                    Move(x,y,z,1);return;
                }
                float stretch=Mathf.Sin(hud.Flight*Mathf.PI);
                float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,.91f,hud.Lift));
                Move(.153f+.071f*stretch,.415f+.074f*stretch+.135f*reach,.151f,Mathf.SmoothStep(0,1,hud.Flight*2)*(1-hud.Transfer));
                return;
            }
            float pulse=.5f+.5f*Mathf.Cos(t*15.8f);
            if(free){
                if(m==Motion.Rub)Move(.052f+.022f*Mathf.Sin(8*t),.29f+side*.018f*Mathf.Cos(8*t),.119f,1);
                if(m==Motion.Fins||m==Motion.Swivel){
                    if(m==Motion.Fins){
                        Extend(elbow,.44f*dab);
                        Extend(hand,.44f*dab);
                    }
                    var goal=DanceHand(side);
                    Move(goal.x,goal.y,goal.z,danceWeight);
                    return;
                }
                Move(.048f,.37f+.008f*Mathf.Sin(6*t),.102f,gather);
                Move(.046f+.074f*pulse,.368f+.012f*pulse,.112f,clap);
                Move(.167f+.028f*Mathf.Sin(t*9+side*.6f),.418f+.03f*Mathf.Sin(t*9+side),.093f,beckon);
                if(mirror==side)Move(.133f,.484f+.004f*Mathf.Sin(t*6),.112f,cheek);
                else Move(.143f,.295f,.079f,cheek*.82f);
            }
            if(b.prop==Item.Rice){
                var contact=Room.bowl.TransformPoint(side*.174f,.009f,.021f);
                Guide(arm,elbow,hand,contact,pole,Mathf.Clamp01(bowlHeight*2));
            }
        }
        PoseHand(armL,elbowL,handL,1);PoseHand(armR,elbowR,handR,-1);

        // Let the ears and fringe trail the head, then settle independently.
        float follow=tilt-previousTilt;previousTilt=tilt;
        finFollow=Mathf.SmoothDamp(finFollow,tilt,ref finVelocity,.16f,250,dt);
        float lag=Mathf.Clamp(finFollow-tilt-follow,-17,17);
        float perk=b.face==Look.OpenSmile||b.face==Look.Beam||b.face==Look.Wonder?11:
                   b.face==Look.Pout||b.face==Look.Hurt?-12:0;
        float beat=Mathf.Sin(Mathf.PI*p);
        float flick=perk*beat+2.7f*Mathf.Sin(Time.time*3.1f);
        if(InStudio)return;
        void Turn(Transform part,Vector3 axis,float angle){
            if(!part)return;
            accents[accentCount]=part;
            beforeAccent[accentCount++]=part.localRotation;
            part.rotation=Quaternion.AngleAxis(angle,axis)*part.rotation;
        }
        var forward=-actor.transform.forward;
        if(m==Motion.Fins||m==Motion.Swivel){
            var across=actor.transform.right;
            Extend(kneeL,1.06f*seat);Extend(kneeR,1.06f*seat);
            Turn(thighL,across,-seat*81-stepL);
            Turn(thighR,across,-seat*81-stepR);
            Turn(hemL,across,-seat*35);Turn(hemR,across,-seat*35);
            Turn(apron,across,-seat*32);
            Turn(tail,across,seat*20+(m==Motion.Fins?back*24:0));
        }
        Turn(earL,forward,flick+.44f*lag);Turn(earR,forward,-flick+.44f*lag);
        Turn(tuft,forward,lag*.88f+beat*perk*.56f);
        float swing=Mathf.Clamp(.15f*lag,-2f,2f);
        Turn(fringeL,forward,swing);Turn(fringeR,forward,swing);
        float wag=b.face==Look.Beam||b.face==Look.OpenSmile?14:4;
        Turn(tail,Vector3.up,(m==Motion.Fins||m==Motion.Swivel?tailBeat:Mathf.Sin(Time.time*5.8f)*wag)+.34f*lag);
    }
    void PresentBowl(float scale)
    {
        bool rice=stage.Cue.prop==Item.Rice;
        Room.bowl.gameObject.SetActive(rice);
        if(!rice){bowlReach=0;bowlHeight=0;return;}
        bool give=stage.Cue.motion==Motion.Present;
        bowlReach=Mathf.Lerp(bowlReach,give?1:0,1-Mathf.Exp(-Time.deltaTime*8));
        bowlHeight=Mathf.MoveTowards(bowlHeight,1,Time.deltaTime*2.8f);
        float y=.301f+.027f*bowlReach+.004f*Mathf.Sin(stage.Time*5);
        if(stage.Cue.face==Look.Chew)y+=.075f*Mathf.Sin(stage.Phase*Mathf.PI);
        Room.bowl.position=PetPosition+scale*new Vector3(0,y-.128f*(1-bowlHeight),-.118f-.042f*bowlReach);
        Room.bowl.rotation=Quaternion.Euler(1+3*bowlReach,0,1.3f*Mathf.Sin(stage.Time*3));
        Room.bowl.localScale=Vector3.one*(scale*(.78f+.075f*bowlReach)*Mathf.SmoothStep(0,1,bowlHeight));
    }
}
