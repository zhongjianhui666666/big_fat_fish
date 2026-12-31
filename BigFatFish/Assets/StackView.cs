using UnityEngine;
using StepState=PuddingStack.Phase;

public partial class FishRoom
{
    internal void StackBeat(bool centered)=>Sound(centered?Chime.Chirp:Chime.Pop);
    internal void FinishTower(PuddingStack game)
    {
        Life.Feel(game.Complete?"超开心":game.Height>4?"得意":"好奇",70);
        RecordPlay(ChatMemory.MatchRecord.Tower(game));
        Perform(game.Complete?Show.Cheers:Show.Gasp,true);
        Say(game.Complete?"顶上那颗樱桃归你！":game.PetTurn?"哎呀，我放歪了！":"还好，盘子接住啦！");
    }
}

public sealed partial class PetHud
{
    static readonly string[] GameTitles={"五子棋","井字棋","捉星星","节奏钢琴","你画鱼猜","布丁叠叠乐"};
    static readonly string[] GameTips={"三档难度 · 连五获胜","轮流落子 · 连成三格","一起接住三颗星","四轨合奏 · 6 首","轮流作画 · 60 秒","双人合作 · 轮流叠高"};
    static readonly string[] GameTints={"FFEDD1","E3EDFF","D8F5F3","EAE2FF","FFE1EA","FFF1CB"};
    static readonly string[] Custard={"FFDB82","FFAEB7","9EE3CE","C9BCFF"};
    static readonly string[] Glaze={"C76B39","D85370","369C93","8167C4"};
    internal PuddingStack tower;
    void Pudding(float x,float y,float w,float h,int i,float squash=0)
    {
        int flavor=i%4;
        w*=1+.09f*squash;h*=1-.16f*squash;
        float r=h*.39f,mid=y-h*.44f;
        Box(x-w/2,y-h+2,w,h,"6236493D",r);
        Box(x-w/2,y-h,w,h,Glaze[flavor],r);
        Box(x-w/2+1,y-h+1,w-2,h-3,Custard[flavor],r);
        Box(x-w*.47f,y-h,w*.94f,h*.28f,Glaze[flavor],h*.14f);
        Box(x-w*.29f,y-h*.87f,w*.07f,h*.29f,Glaze[flavor],h*.12f);
        Box(x-w*.34f,y-h*.94f,w*.29f,h*.08f,"FFF8DDAC",2);
        Box(x-w*.42f,y-h*.6f,w*.045f,h*.27f,"FFFFFFB8",3);
        for(int k=-1;k<=1;k+=2){
            Dot(x+k*w*.11f,mid,h*.135f,"562F48");
            Box(x+k*w*.18f-h*.09f,mid+.08f*h,h*.18f,h*.1f,"F5818299",h*.05f);
        }
        Box(x-.064f*h,mid+.05f*h,.128f*h,.075f*h,"89465A",2);
    }
    void StackArt(float x,float y,float d)
    {
        float wobble=Mathf.Sin(Time.unscaledTime*2)*.05f*d;
        Box(x-.6f*d,y+d*.36f,d*1.2f,d*.13f,"B6BADF",8);
        Box(x-.61f*d,y+d*.35f,d*1.22f,d*.07f,"FFFFFF",7);
        Pudding(x,y+d*.36f,d,.27f*d,0);
        Pudding(x+.05f*d,y+d*.11f,d*.92f,.27f*d,1);
        Pudding(x+wobble,y-d*.14f,d*.84f,.27f*d,2);
        Dot(x+wobble,y-d*.45f,d*.17f,"EE5365");
        Dot(x+wobble-.02f*d,y-d*.47f,d*.05f,"FFF1DC");
    }
    internal void PauseStack()
    {
        if(Current!=Panel.Stack||!tower.Running)return;
        tower.Pause(true);room.EndGameLine();
    }
    void StackClick(Vector2 pos)
    {
        if(!GlassReady)return;
        float x=(pos.x-ox)/unit,y=(pos.y-oy)/unit;
        if(y<Rim||x<20||x>400)return;
        if(y<Rim+41){
            if(x<96)Back();
            else if(x>316)PauseStack();
            return;
        }
        if(tower.Paused||!tower.Running){
            if(y<Dock-61||y>Dock-14)return;
            if(tower.Paused){
                if(x<210)Back();else tower.Pause(false);
            }else{
                tower.Start(x>=210);
                room.Perform(Show.Hello,true);
                room.Say("你放第一块，我来接！");
            }
        }else if(y<Dock-9)tower.Drop();
    }
    internal void StackTick()
    {
        if(!GlassReady||tower.Paused)return;
        if(Input.GetKeyDown(KeyCode.Space))tower.Drop();
        var before=tower.State;
        tower.Tick(Mathf.Min(.08f,Time.unscaledDeltaTime));
        if(tower.State==before)return;
        switch(tower.State){
            case StepState.Settling:
                room.StackBeat(tower.Centered);
                if(tower.Margin<10){room.Perform(Show.Gasp,true);room.Say("晃起来了，往里放！");}
                else if(tower.Height%4==0)room.Perform(Show.Proud,true);
                break;
            case StepState.Aiming:
                if(tower.PetTurn)room.Perform(Show.Think,true);
                break;
            case StepState.Toppling:room.Perform(Show.Shock,true);break;
            case StepState.Result:room.FinishTower(tower);break;
        }
    }
    void DrawStack()
    {
        var g=tower;
        bool ready=g.State==StepState.Ready,finished=g.State==StepState.Result;
        BoardHeader(g.Running?$"{g.Height}  /  {g.Goal}  层":"布丁叠叠乐");
        if(g.Running&&!g.Paused)Text("暂停",322,Rim+3,66,36,14,Ink,true);
        float top=Rim+49,h=Dock-top-72;
        Box(31,top+3,358,h,"68446728",20);
        Box(31,top,358,h,"FFF3D8",20);
        Box(32,top+1,356,h*.59f,"FFE1CD",19);
        Box(32,top+h*.45f,356,h*.15f,"FFE1CD");
        for(int i=0;i<4;i++){
            float cx=(i%2==0?82:329)+Mathf.Sin(Time.unscaledTime*.52f+i*1.6f)*8;
            float cy=top+h*(.14f+i*.13f);
            Box(cx-26,cy,52,11,"FFF7E9",6);Dot(cx-7,cy,22,"FFF7E9");Dot(cx+7,cy+1,15,"FFF7E9");
        }
        if(ready||finished||g.Paused){
            float mid=top+h*.5f;
            string title=g.Paused?"等你回来":ready?"一起盖座布丁塔":g.Complete?"布丁塔封顶！":$"一起叠了 {g.Height} 层";
            Text(title,39,top+5,342,38,20,"753F51",true);
            StackArt(210,mid,Mathf.Clamp(h-97,45,167));
            string detail=ready?"轮流放布丁，点一下松手，对准中心更稳":$"共同叠高 {g.Height} 层   ·   正中 {g.Perfect} 次";
            Text(detail,33,top+h-43,354,33,14,"784759",true);
            BoardButton(g.Paused?"结束本局":"轻松  ·  12 层",31,Dock-59,174);
            BoardButton(g.Paused?"继续":"挑战  ·  18 层",215,Dock-59,174,true);
            return;
        }
        // Track the top of the tower; draw the playable area clipped to the card.
        var clip=R(32,top+1,356,h-2);
        GUI.BeginGroup(clip);
        float sx=ox,sy=oy;ox-=clip.x;oy-=clip.y;
        float step=Mathf.Clamp(h/8,18,34),age=g.TimeInPhase;
        float lift=g.State==StepState.Settling?1-Mathf.SmoothStep(0,1,age/.38f):0;
        float foot=top+h-21+Mathf.Max(0,(g.Height-lift)*step+step*3.3f-h+21);
        float line=foot-g.Height*step;
        Box(136,foot+4,148,11,"9E7FAD",5);
        Box(129,foot-1,162,9,"FFFFFF",5);
        bool fall=g.State==StepState.Toppling;
        float dir=fall?Mathf.Sign(g.X-(g.BreakAt==0?0:g.Centers[g.BreakAt-1])):0;
        for(int i=0;i<g.Height+(fall?1:0);i++){
            float y=foot-step*i;
            if(y-step>top+h)continue;
            float x=210+g.Centers[i];
            if(fall&&i>=g.BreakAt){
                float f=Mathf.Max(0,age-.038f*(g.Height-i));
                x+=dir*(120+18*(i-g.BreakAt))*f;
                y+=690*f*f;
            }
            Pudding(x,y,92,step+1,i,i==g.Height-1?Mathf.Sin(age*24)*Mathf.Exp(-age*7):0);
        }
        if(g.State==StepState.Aiming||g.State==StepState.Falling){
            float t=g.State==StepState.Aiming?0:Mathf.Clamp01(age/PuddingStack.DropTime);
            float y=Mathf.Lerp(top+step+19,line,t*t);
            float x=210+g.X;
            Box(210+g.Top-12,line-3,24,4,"63B9A7",2);
            for(float dot=y+10;dot<line-7;dot+=12)Dot(x,dot,3,"94535466");
            Pudding(x,y,92,step+1,g.Height);
        }else if(!fall){
            float p=Mathf.Clamp01(age/.48f);
            for(int i=-1;i<=1;i+=2)for(int k=0;k<4;k++)
                Dot(210+g.Top+i*(32+9*k+20*p),line+step*.6f-p*(21+8*k),6*(1-p),k%2==0?"FC8A61":"FFFFFF");
            Text(g.Centered?"正中！":g.Margin<10?"好险…":"稳住了",86,line-42-p*17,248,32,18,"A25739",true);
        }
        ox=sx;oy=sy;GUI.EndGroup();
        bool yours=g.State==StepState.Aiming&&!g.PetTurn;
        Box(31,Dock-59,358,42,yours?"4269C9":"FFFFFFCC",16);
        Text(fall?"哎呀！":g.State==StepState.Settling?"接住啦":g.PetTurn?"大肥鱼正在瞄准…":yours?"轮到你啦  ·  点一下放布丁":"正在落下…",32,Dock-59,356,42,15,yours?"FFFFFF":Ink,true);
    }
}
