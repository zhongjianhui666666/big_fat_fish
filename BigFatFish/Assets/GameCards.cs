using UnityEngine;

public sealed partial class PetHud
{
    internal bool OnBoard=>IsGame(Current);
    static bool IsGame(Panel tab)=>tab==Panel.Board||tab==Panel.Gomoku||tab==Panel.Rhythm||tab==Panel.Sketch||tab==Panel.Stack;
    internal bool OnGlass=>GlassTab(Current);
    static bool GlassTab(Panel panel)=>panel==Panel.Feed||panel==Panel.Chat||panel==Panel.Games||panel==Panel.Diary||panel==Panel.Settings||IsGame(panel);
    float pageOffset,pageVelocity,drawer;
    bool drawerOpen;
    int topicPage;
    string removingTopic;
    readonly System.Collections.Generic.Dictionary<string,string> drafts=new System.Collections.Generic.Dictionary<string,string>();
    internal bool TopicsOpen=>drawerOpen;
    void CloseTopics(){drawerOpen=false;drawer=0;removingTopic=null;}
    void ChangeTopic(string id,bool remove)
    {
        var m=room.Memory;
        string old=m.Current.id;
        if(room.Waiting){room.CancelChat();FailQuestion("已停止");}
        drafts[old]=draft;
        if(!(remove?m.DeleteTopic(id):m.OpenTopic(id))){ChatNotice=m.Warning;CloseTopics();return;}
        if(remove)drafts.Remove(id);
        if(m.Current.id!=old){
            room.FinishVoice(false);ForgetPhoto();question=null;
            draft=drafts.TryGetValue(m.Current.id,out var kept)?kept:"";
            chatScroll=0;historyPage=0;showAnswerStart=false;ChatNotice=null;
            visiblePages.Clear();EvictPages();
        }
        removingTopic=null;topicPage=0;drawerOpen=remove;
    }
    void TopicsPanel(Vector2? point)
    {
        float y=Rim+3,height=Dock-y-9,x=20-314*(1-drawer);
        if(height<145)return;
        var m=room.Memory;
        int size=Mathf.Max(1,(int)((height-135)/49)),max=(m.Topics.Count-1)/size;
        topicPage=Mathf.Clamp(topicPage,0,max);
        bool Hit(float left,float top,float width,float high)=>point.HasValue&&R(x+left,y+top,width,high).Contains(point.Value);
        if(point.HasValue){
            if(!Hit(0,0,310,height)||Hit(252,0,58,43)){drawerOpen=false;removingTopic=null;return;}
            if(Hit(12,44,286,40)){ChangeTopic(null,false);return;}
            if(Hit(12,height-44,90,44))topicPage=Mathf.Max(0,topicPage-1);
            else if(Hit(205,height-44,90,44))topicPage=Mathf.Min(max,topicPage+1);
            else for(int i=0;i<size&&i+size*topicPage<m.Topics.Count;i++){
                var t=m.Topics[i+size*topicPage];
                if(!Hit(12,89+49*i,286,47))continue;
                if(Hit(239,89+49*i,59,47)){
                    if(removingTopic==t.id)ChangeTopic(t.id,true);else removingTopic=t.id;
                }else ChangeTopic(t.id,false);
                return;
            }
            removingTopic=null;return;
        }
        var clip=R(17,y,386,height);
        GUI.BeginGroup(clip);
        float sx=ox,sy=oy;ox-=clip.x;oy-=clip.y;
        Box(17,y,386,height,"18285455",16);
        Box(x,y,310,height,"F7FAFF",17);
        Text("我的对话",x+20,y+2,170,40,16,Ink,true,TextAnchor.MiddleLeft);
        Text("×",x+251,y,53,42,22,Muted);
        Box(x+12,y+44,286,40,"426ACA",14);
        Text("＋  新对话",x+12,y+44,286,40,14,"FFFFFF",true);
        for(int i=0;i<size&&i+size*topicPage<m.Topics.Count;i++){
            var t=m.Topics[i+size*topicPage];float top=y+89+i*49;
            bool selected=t==m.Current,confirm=removingTopic==t.id;
            Box(x+12,top,286,45,confirm?"FFE9EF":selected?"DDEAFF":"ECF1FC",12);
            Text(confirm?"删除对话及其记忆？":ChatMemory.Short(t.title,14),x+23,top,215,45,13,Ink,selected,TextAnchor.MiddleLeft);
            Text(confirm?"确认":"删除",x+239,top,58,45,12,confirm?"AD3653":Muted,true);
        }
        Text("上一页",x+12,y+height-44,90,43,12,Muted);
        Text($"{topicPage+1} / {max+1}",x+102,y+height-44,103,43,12,Ink,true);
        Text("下一页",x+205,y+height-44,90,43,12,Muted);
        ox=sx;oy=sy;GUI.EndGroup();
    }
    bool trackingGlass,sideways,vertical;
    Vector2 pressPoint;
    int selectedCard=-1;
    internal bool GlassReady=>!closing&&rise==1&&pageOffset==PageGoal;
    static int Slot(Panel tab)=>IsGame(tab)?1:(int)tab-(int)Panel.Chat;
    float PageGoal=>Slot(Current);
    bool drawerGesture,bookGesture;
    void EnterPage(Panel tab){
        if(tab==Panel.Diary)OpenDiary();
        if(tab==Panel.Chat)historyPage=0;
    }
    void ResetGlassPage(Panel tab)
    {
        CloseTopics();CancelGlassGesture();
        pageOffset=Slot(tab);EnterPage(tab);
        pageVelocity=0;
    }
    void SwitchGlass(Panel tab)
    {
        if(closing||!GlassTab(tab))return;
        CancelGlassGesture();
        CloseTopics();if(Current==tab)return;
        if(IsGame(tab)){
            liftGoal=0;
            pageOffset=1;
            pageVelocity=0;
        }
        if(tab!=Panel.Chat){
            // A chat request belongs to its composer. Keep unsent content for a retry.
            if(room.Waiting){room.CancelChat();FailQuestion("已停止，问题已保留");}
            room.FinishVoice(false);
            GUIUtility.keyboardControl=0;
        }
        EnterPage(tab);
        Current=tab;
        opened=Time.unscaledTime;
    }
    void AdvanceGlassPage(float dt)
    {
        if(!sideways)drawer=Mathf.MoveTowards(drawer,drawerOpen?1:0,dt*6);
        if(sideways||pageOffset==PageGoal)return;
        pageOffset=Mathf.SmoothDamp(pageOffset,PageGoal,ref pageVelocity,.105f,20,dt);
        if(Mathf.Abs(pageOffset-PageGoal)<.002f){pageOffset=PageGoal;pageVelocity=0;}
    }
    void DrawGlassPages(float y,float height)
    {
        var clip=R(17,y,386,height);
        float oldX=ox,oldY=oy;
        GUI.BeginGroup(clip);
        oy-=clip.y;
        ox-=clip.x;
        if(OnBoard){inHeader=true;if(Current==Panel.Stack)DrawStack();else if(Current==Panel.Sketch)DrawSketch();else if(Current==Panel.Rhythm)DrawMusic();else DrawBoardPage();}
        else{
            inHeader=true;
            for(int i=-1;i<=3;i++){
                if(Mathf.Abs(pageOffset-i)>=1)continue;
                ox=oldX-clip.x+(i-pageOffset)*386*unit;
                if(i==0){
                    DrawChatPage(y,height);
                    if(pageOffset!=0&&!room.Waiting&&y-Rest<108)
                        Text(draft.Length==0?"跟大肥鱼说点什么…":draft,75,Dock-65+y-Rest,244,36,13,Muted,false,TextAnchor.MiddleLeft);
                    continue;
                }
                Box(35,y+35,350,.7f,"748BB644");
                if(travel<1)Icon(i+1,40,y+19,23);
                Text(names[i+1],57,y+2,74,34,15,Ink,true,TextAnchor.MiddleLeft);
                string tip=i<0?"小鱼今天想吃什么？":i==1?"挑一个，和我一起玩吧！":i==2?"纸上翻页 · 边缘切换":"把小窝调成喜欢的样子";
                Text(tip,120,y+2,230,34,12,"455F92",false,TextAnchor.MiddleLeft);
                Text("×",358,y,44,34,20,Ink,true);
                if(i==1)GameCards(y,selectedCard);
                else if(i==2)DrawDiary(y,height);
                else GlassMenu(i<0,y,height,null);
            }
            if(Current!=Panel.Chat)inHeader=true;
        }
        ox=oldX;oy=oldY;
        GUI.EndGroup();
    }

    void CancelGlassGesture()
    {
        selectedCard=-1;
        trackingGlass=sideways=vertical=scrolling=drawerGesture=bookGesture=false;
    }
    void BeginGlassGesture(Vector2 pos)
    {
        CancelGlassGesture();
        if(closing||Slide<.95f||pageOffset!=PageGoal)return;
        if(Current==Panel.Chat){
            if(drawerOpen){TopicsPanel(pos);return;}
            if(R(49,Rim+10,62,25).Contains(pos)){drawerOpen=true;topicPage=0;GUIUtility.keyboardControl=0;return;}
            drawerGesture=pos.x<ox+64*unit;
            ChatClick(pos);
            if(!scrolling)return;
        }else{
            if(R(358,Rim,50,37).Contains(pos)){Dismiss();return;}
            if(R(17,Rim-5,341,40).Contains(pos)){Grab(pos);return;}
            if(!R(17,Rim+35,386,Dock-43-Rim).Contains(pos))return;
            if(Current==Panel.Games)selectedCard=GameAt(pos);
            bookGesture=Current==Panel.Diary&&R(57,Rim+43,306,Dock-Rim-100).Contains(pos);
        }
        trackingGlass=true;
        pressPoint=pos;
    }
    internal void MoveGlass(Vector2 screen)
    {
        if(grabbing){ScrollChat(screen);return;}
        if(!trackingGlass)return;
        var delta=(new Vector2(screen.x,Screen.height-screen.y)-pressPoint)/unit;
        if(!vertical&&!sideways&&delta.sqrMagnitude>64){
            sideways=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)*1.2f;
            vertical=!sideways;
            selectedCard=-1;
            if(sideways){scrolling=false;pageVelocity=0;}
        }
        if(sideways){
            if(bookGesture)return;
            if(drawerGesture&&delta.x>0){drawer=Mathf.Clamp01(delta.x/314);pageOffset=0;}
            else{drawer=0;pageOffset=Mathf.Clamp(PageGoal-delta.x/386,-1,3);}
        }
        else if(vertical&&Current==Panel.Chat)ScrollChat(screen);
    }
    void EndGlassGesture(Vector2 screen,bool cancel)
    {
        if(!trackingGlass)return;
        if(!cancel)MoveGlass(screen);
        if(Current==Panel.Chat&&sideways){
            drawerOpen=!cancel&&drawer>.16f;
            if(drawerOpen){topicPage=0;GUIUtility.keyboardControl=0;}
        }
        if(bookGesture&&sideways){
            float dx=(screen.x-pressPoint.x)/unit;
            if(!cancel&&Mathf.Abs(dx)>36)TurnLeaf(dx>0?-1:1);
            CancelGlassGesture();return;
        }
        bool tap=!cancel&&!vertical&&!sideways;
        int card=selectedCard;
        bool change=!cancel&&sideways&&Mathf.Abs(pageOffset-PageGoal)>.15f;
        CancelGlassGesture();
        if(change)SwitchGlass((Panel)((int)Current+(pageOffset>PageGoal?1:-1)));
        else if(tap&&(Current==Panel.Settings||Current==Panel.Feed))GlassMenu(Current==Panel.Feed,Rim,Dock-Rim-8,pressPoint);
        else if(tap&&Current==Panel.Diary)DiaryTap(pressPoint);
        else if(!cancel&&card>=0&&GameAt(new Vector2(screen.x,Screen.height-screen.y))==card)
        {
            if(card==2)Dismiss(then:room.StartStarGame);
            else LaunchGame(card);
        }
    }

    // Logical coordinates relative to the resting glass. Drawing and hit testing share geometry.
    Rect GameCard(int index)
    {
        float space=Dock-8-Rest-36;
        float gap=Mathf.Clamp(space*.025f,6,14);
        float row=(space-4*gap)/3;
        float y=Rest+36+gap;
        return new Rect(29+(index%2)*186,y+(index/2)*(row+gap),176,row);
    }
    internal Vector2 GameCardCenter(int index)
    {
        var center=GameCard(index).center;
        return new Vector2(ox+center.x*unit,Screen.height-oy-center.y*unit);
    }
    int GameAt(Vector2 pos)
    {
        var local=new Vector2((pos.x-ox)/unit,(pos.y-oy)/unit);
        for(int i=0;i<6;i++)if(GameCard(i).Contains(local))return i;
        return -1;
    }
    void LaunchGame(int index,ChatMemory.MatchRecord invitation=null)
    {
        if(index==5){
            tower=new PuddingStack();Open(Panel.Stack);
            var last=room.Memory.TakeOpening(PetLife.Now,PlayKind.Tower);
            if(last!=null)room.Say(last.layers>0?$"上回我们一起叠了{last.layers}层！":"这次慢一点，对准盘子。");
            return;
        }
        if(index==4){sketch=new SketchMatch(room);sketch.Setup();Open(Panel.Sketch);return;}
        if(index==3){
            if(!MusicGame)MusicGame=room.gameObject.AddComponent<RagStage>();
            MusicGame.Open(room);
            if(invitation!=null){
                int track=System.Array.FindIndex(RagTrack.All,t=>t.Title==invitation.title);
                if(track>=0){
                    MusicGame.SelectTrack(track);
                    MusicGame.Level=invitation.difficulty;MusicGame.Bpm=invitation.bpm;
                    MusicGame.Excerpt=invitation.practice;MusicGame.AutoPlay=false;
                }
            }
            Open(Panel.Rhythm);
        }
        else if(index==0&&room.OpenGomoku()){
            if(invitation!=null){room.Five.Level=invitation.level;room.Five.PetFirst=!invitation.petFirst;}
            Open(Panel.Gomoku);
        }
        else if(index==1&&room.BeginRound())Open(Panel.Board);
    }
    void DrawGameIcon(int i,float cx,float cy,float d)
    {
        if(i==0)FiveArt(cx,cy,d);
        else if(i==1)ThreeArt(cx,cy,d);
        else if(i==2)StarArt(cx,cy,d);
        else if(i==3)PianoArt(cx,cy,d);
        else if(i==4)SketchArt(cx,cy,d);
        else StackArt(cx,cy,d);
    }
    void GameCards(float y,int pressed)
    {
        float old=oy;
        oy+=(y-Rest)*unit;
        for(int i=0;i<6;i++){
            Rect card=GameCard(i);
            float x=card.x,t=card.y+(pressed==i?2:0),width=card.width,height=card.height;
            float cx=card.center.x;
            Box(x,t+3,width,height,"37589530",17);
            Box(x,t,width,height,pressed==i?"E9F2FF":"FFFFFFF5",17);
            bool tall=height>=133;
            float art=height-(tall?55:33);
            Box(x+5,t+5,width-10,art,GameTints[i],13);
            float d=Mathf.Min(105,art*.82f),cy=t+5+art/2;
            DrawGameIcon(i,cx,cy,d);
            Text(GameTitles[i],x+12,t+art+5,121,27,16,Ink,true,TextAnchor.MiddleLeft);
            if(tall)Text(GameTips[i],x+12,t+art+29,137,21,11,Muted,false,TextAnchor.MiddleLeft);
            CardArrow(x+width-22,t+art+(tall?26:18));
        }
        oy=old;
    }
    void CardArrow(float x,float y)
    {
        Dot(x,y,26,"E7EEFF");
        Text("›",x-13,y-15,26,27,20,"4264C4",true);
    }
    void FiveArt(float cx,float cy,float d)
    {
        float x=cx-d/2,y=cy-d/2,u=d/8;
        Box(x,y+2,d,d,"CB8356",8);
        Box(x,y,d,d,"F7C77C",8);
        for(int i=1;i<8;i++){
            Box(x+u*i-.45f,y+u,.9f,6*u,"BA8050");
            Box(x+u,y+u*i-.45f,6*u,.9f,"BA8050");
        }
        void Stone(int a,int b,bool black){
            Dot(x+a*u,y+b*u+1,u,"975D38");
            Dot(x+a*u,y+b*u,u,black?"303964":"FFFFFF");
        }
        Stone(2,6,true);Stone(3,5,true);Stone(4,4,true);Stone(5,3,true);
        Stone(2,4,false);Stone(3,4,false);Stone(4,3,false);Stone(5,5,false);
        Dot(x+5*u,y+3*u,u*.36f,"FF826E");
    }
    void ThreeArt(float x,float y,float d)
    {
        float u=d/3;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            float a=x+u*i,b=y+u*j;
            Box(a-u*.46f,b-u*.46f+2,u*.92f,u*.92f,"99ADE5",6);
            Box(a-u*.46f,b-u*.46f,u*.92f,u*.92f,"FFFFFF",6);
            if(i==j)Text("×",a-u*.5f,b-u*.56f,u,u,u*.83f,"EC758A",true);
            else if(i==-j||i==0&&j==-1){
                Dot(a,b,u*.62f,"4878DB");Dot(a,b,u*.33f,"FFFFFF");
            }
        }
    }
    void StarArt(float x,float y,float d)
    {
        void Star(float a,float b,float size){
            Text("★",a-size,b-size+2,size*2,size*2,size,"E78D3B",true);
            Text("★",a-size,b-size,size*2,size*2,size,"FFCC47",true);
        }
        Star(x-d*.47f,y-d*.13f,d*.38f);
        Star(x+d*.48f,y-d*.24f,d*.35f);
        Star(x,y-d*.16f,d*.63f);
        Box(x-d*.37f,y+d*.17f,d*.74f,d*.22f,"3E83BC",8);
        Box(x-d*.43f,y+d*.1f,d*.86f,d*.14f,"43BFC4",7);
        Dot(x-d*.18f,y+d*.29f,d*.06f,"FFFFFF");
        Dot(x+d*.18f,y+d*.29f,d*.06f,"FFFFFF");
    }
}
