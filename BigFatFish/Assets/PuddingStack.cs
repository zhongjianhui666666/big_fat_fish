using System;

// One world unit is one logical screen point. Every layer has equal mass.
// Test each support against the centre of mass of everything above it.
public sealed class PuddingStack
{
    public enum Phase { Ready, Aiming, Falling, Settling, Toppling, Result }
    public const float Half=46,Range=119,DropTime=.38f;
    public readonly float[] Centers=new float[18];
    public Phase State {get;private set;}
    public bool Paused {get;private set;}
    public bool Hard {get;private set;}
    public int Goal=>Hard?18:12;
    public int Height {get;private set;}
    public bool Complete=>Height==Goal;
    public bool PetTurn=>Height%2==1;
    public int Perfect {get;private set;}
    public bool Centered {get;private set;}
    public int BreakAt {get;private set;}
    public float Margin {get;private set;}
    public float TimeInPhase {get;private set;}
    public float X {get;private set;}
    public float Top=>Height==0?0:Centers[Height-1];
    public bool Running=>State!=Phase.Ready&&State!=Phase.Result;
    public string Id {get;private set;}
    readonly Random rng;
    float target,origin,speed;

    public PuddingStack(int? seed=null){rng=seed.HasValue?new Random(seed.Value):new Random();}
    public void Start(bool hard)
    {
        Id=Guid.NewGuid().ToString("N");Hard=hard;Height=Perfect=0;
        Paused=false;Margin=Half;BreakAt=-1;
        Aim();
    }
    void Enter(Phase state){TimeInPhase=0;State=state;}
    void Aim()
    {
        Enter(Phase.Aiming);
        X=origin=(Height%4<2?-Range:Range);
        speed=(Hard?195:137)+Height*(Hard?8:6);
        if(!PetTurn)return;
        // Search for a counterweight, then add a small timing error. Prefer stable placements.
        float best=float.NegativeInfinity;
        for(int x=-112;x<=112;x+=2){
            float score=Support(x,out _)-Math.Abs(x-Top)*.09f;
            if(score>best){best=score;target=x;}
        }
        float guess=target+(float)(rng.NextDouble()-.5)*(Hard?26:18);
        if(Support(guess,out _)>3)target=guess;
    }
    float Support(float x,out int joint)
    {
        float sum=x,worst=float.MaxValue;
        joint=Height;
        for(int i=Height;i>=0;i--){
            float lower=i==0?0:Centers[i-1],upper=i==Height?x:Centers[i];
            float center=sum/(Height-i+1);
            float left=Math.Max(lower-(i==0?71:Half),upper-Half);
            float right=Math.Min(lower+(i==0?71:Half),upper+Half);
            float gap=Math.Min(center-left,right-center);
            if(gap<worst){worst=gap;joint=i;}
            if(i>0)sum+=lower;
        }
        return worst;
    }
    public void Pause(bool value){if(Running)Paused=value;}
    public bool Drop()
    {
        if(Paused||State!=Phase.Aiming||PetTurn)return false;
        Enter(Phase.Falling);
        return true;
    }
    public void Tick(float dt)
    {
        if(Paused||!Running||dt<=0)return;
        TimeInPhase+=dt;
        switch(State){
            case Phase.Aiming:
                float travel=Math.Max(0,TimeInPhase-(PetTurn?.48f:.12f))*speed;
                if(PetTurn&&travel>=Math.Abs(target-origin)){
                    X=target;Enter(Phase.Falling);
                }else X=Math.Sign(origin)*(Math.Abs(travel%(Range*4)-Range*2)-Range);
                break;
            case Phase.Falling:
                if(TimeInPhase<DropTime)break;
                Margin=Support(X,out int joint);
                Centered=Math.Abs(X-Top)<=8;
                Centers[Height]=X;
                if(Margin<=0){BreakAt=joint;Enter(Phase.Toppling);break;}
                if(Centered)Perfect++;
                Height++;
                Enter(Phase.Settling);
                break;
            case Phase.Settling:
                if(TimeInPhase>=.49f){
                    if(Complete)Enter(Phase.Result);else Aim();
                }
                break;
            case Phase.Toppling:
                if(TimeInPhase>=.84f)Enter(Phase.Result);
                break;
        }
    }
}
