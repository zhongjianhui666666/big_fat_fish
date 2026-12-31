using UnityEngine;

public sealed partial class PetHud
{
    bool deepMode;
    internal bool Deep {get=>deepMode&&!OnBoard;set=>deepMode=value;}
    internal string ChatNotice;
    string question;
    bool gameTab,longTab,confirmClear,scrolling;
    string detail;
    int detailPage;
    bool showAnswerStart;
    float chatScroll,limit,lastY;
    GUIStyle wrap,composer;
    float Head=>Mathf.Clamp(h*.255f,119,199);
    float rise;
    internal void AfterTap(){chatScroll=0;showAnswerStart=false;ChatNotice=null;}
    internal float Prepare=>Mathf.Clamp01(rise/.12f);
    internal float Flight=>Mathf.InverseLerp(.12f,.49f,rise);
    internal float Settle=>Mathf.InverseLerp(.49f,.65f,rise);
    float Slide{
        get{
            float t=Mathf.InverseLerp(.08f,1,rise);
            if(t<.45f)return .48f*Mathf.Pow(t/.45f,2);
            float v=(t-.45f)/.55f;
            return 1-.52f*Mathf.Pow(1-v,2.26f)+.018f*Mathf.Sin(v*Mathf.PI)*v;
        }
    }
    float Rim=>Mathf.LerpUnclamped(Dock+12,Rest,Slide);
    internal float HeadPixels {get{Measure();return (Head-12)*.795f*unit;}}
    internal float EdgePixel {get{Measure();return Screen.height-oy-Rim*unit;}}
    internal void BeginQuestion(string prompt){question=prompt;draft="";chatScroll=0;ChatNotice=null;}
    internal void FailQuestion(string reason){if(room.IsReading(FishRoom.Thinking))room.FinishVoice(false);draft=question??draft;question=null;ChatNotice=reason;}
    internal void EndQuestion(){showAnswerStart=true;draft="";question=null;chatScroll=0;ChatNotice=null;}
    void Submit()
    {
        if(room.Waiting){room.CancelChat();FailQuestion("已停止");return;}
        if(!room.Connected&&(Photo||!FishRoom.RecallQuery(draft.Trim())&&!draft.TrimStart().StartsWith("记住")&&!draft.TrimStart().StartsWith("请记住"))){
            returnTo=Panel.Chat;Dismiss(Panel.Key);return;
        }
        room.SendChat(draft,Photo);
    }
    void ChatClick(Vector2 pos)
    {
        scrolling=false;
        if(Slide<.95f||closing)return;
        if(!room.Waiting&&room.Memory.recent.Count>ChatPageSize&&R(113,Rim+10,149,25).Contains(pos)){
            int max=(room.Memory.recent.Count-1)/ChatPageSize;
            historyPage=Mathf.Clamp(historyPage+(pos.x<ox+187*unit?1:-1),0,max);
            chatScroll=0;showAnswerStart=false;return;
        }
        if(R(17,Rim-5,386,14).Contains(pos)||R(17,Rim,253,35).Contains(pos)){
            Grab(pos);return;
        }
        if(travel==1&&R(20,avatarY-16,36,32).Contains(pos)&&!inHeader){room.GlassTap(0);return;}
        if(R(210-Head*.61f,7,Head*1.22f,Rim-7).Contains(pos)){room.GlassTap(((pos.x-ox)/unit-210)/(Head*.61f));return;}
        if(R(272,Rim,83,36).Contains(pos)&&room.Speaking){room.FinishVoice();return;}
        if(R(272,Rim,83,36).Contains(pos)&&room.Memory.recent.Count>0){
            GUIUtility.systemCopyBuffer=room.Memory.recent[room.Memory.recent.Count-1].answer;
            ChatNotice="已复制最近一条回复";return;
        }
        if(R(358,Rim,50,37).Contains(pos)){Dismiss();return;}
        if(R(32,Dock-105,200,37).Contains(pos)&&!room.Waiting){
            Deep=pos.x>ox+130*unit;if(Deep)room.FinishVoice(false);ChatNotice=null;return;
        }
        if(R(30,Dock-67,44,40).Contains(pos)&&!room.Waiting){
            if(Photo){ForgetPhoto();ChatNotice=null;}else ChoosePhoto();
            return;
        }
        if(R(332,Dock-67,69,51).Contains(pos)){Submit();return;}
        if(R(230,Dock-105,166,37).Contains(pos)&&!room.Waiting){
            returnTo=Panel.Chat;Dismiss(Panel.Key);return;
        }
        if(R(23,Rim+35,374,Dock-140-Rim).Contains(pos)){scrolling=true;lastY=pos.y;}
    }
    internal void ScrollChat(Vector2 screen)
    {
        if(grabbing){Pull(new Vector2(screen.x,Screen.height-screen.y));return;}
        if(!scrolling)return;
        float y=Screen.height-screen.y;
        chatScroll=Mathf.Clamp(chatScroll+(y-lastY)/unit,0,limit);
        lastY=y;
    }
    void ChatPanel()
    {
        float y=Rim;
        var e=Event.current;
        bool chatInput=!drawerOpen&&drawer==0&&Current==Panel.Chat&&pageOffset==0&&!sideways&&!closing;
        if(chatInput&&!grabbing&&e.type==EventType.ScrollWheel){
            chatScroll=Mathf.Clamp(chatScroll-e.delta.y*11,0,limit);e.Use();
        }
        if(chatInput&&e.type==EventType.KeyDown&&e.keyCode==KeyCode.Return&&!e.shift&&!room.Waiting&&
            GUI.GetNameOfFocusedControl()=="composer"&&string.IsNullOrEmpty(Input.compositionString)){
            e.Use();Submit();return;
        }
        if(e.type==EventType.Repaint){
            float height=Dock-8-y;
            if(height>1){
                var rect=R(17,y,386,height);
                Box(15,y+3,390,height,"22416C46",21);
                if(room.Glass){
                    GUI.BeginGroup(rect);
                    GUI.DrawTexture(new Rect(-rect.x,-rect.y,Screen.width,Screen.height),room.Glass);
                    GUI.EndGroup();
                }
                Box(17,y,386,height,"E6F4FF99",18);
                if(height>20)Box(192,y+5,36,3,"455F9277",1.5f);
            }
            if(height>1)DrawGlassPages(y,height);
            if(inHeader&&travel==1)Portrait(40,y+18,26,1);
            FlyingFace();
            if(Current==Panel.Chat&&drawer>0)TopicsPanel(null);
        }
        if(chatInput&&Slide>.98f&&!room.Waiting){
            if(composer==null){
                composer=new GUIStyle{font=font,clipping=TextClipping.Clip,wordWrap=false,alignment=TextAnchor.MiddleLeft,richText=false};
                foreach(var state in new[]{composer.normal,composer.active,composer.focused,composer.hover}){
                    state.background=null;state.textColor=C(Ink);
                }
            }
            composer.fontSize=Mathf.RoundToInt(14*unit);
            GUI.SetNextControlName("composer");
            draft=GUI.TextField(R(75,Dock-65,244,36),draft,16000,composer);
            if(e.type==EventType.Repaint&&draft.Length==0&&GUI.GetNameOfFocusedControl()!="composer")
                Text(Photo?"想问问这张图？":Deep?"想一起研究什么？":"跟大肥鱼说点什么…",75,Dock-65,244,36,13,Muted,false,TextAnchor.MiddleLeft);
        }
        if(Current==Panel.Sketch)SketchField(e);
        if(e.type==EventType.Repaint&&!SketchPlaying&&(Current!=Panel.Rhythm||!MusicGame.Live))Navigation();
    }
    void DrawChatPage(float y,float height)
    {
        if(height>36){
            Box(35,y+35,350,.7f,"748BB644");
            Dot(39,y+18,7,room.Connected?Teal:"EEA35C");
            Text("≡ 对话",48,y+1,62,34,13,Ink,true);
            if(!room.Waiting&&room.Memory.recent.Count>ChatPageSize){
                Text("‹ 更早",112,y+3,71,32,12,"365DA6",historyPage<(room.Memory.recent.Count-1)/ChatPageSize);
                Text(historyPage>0?"更新 ›":"最新",189,y+3,74,32,12,historyPage>0?"365DA6":Muted,true);
            }else Text(room.Waiting?(Deep?"正在认真思考…":"正在想…"):ChatMemory.Short(room.Memory.Current.title,11),112,y+1,158,34,11,Muted,false,TextAnchor.MiddleLeft);
            if(room.Speaking||room.Memory.recent.Count>0)Text(room.Speaking?"显示全文":"复制回复",272,y,83,36,11,"365DA6",true);
            Text("×",358,y,44,34,20,Ink,true);
        }
        if(height>41)Transcript(y+40,Dock-147-Rest,Mathf.Min(height-40,Dock-147-Rest));
        if(y-Rest<108){
            float oldOy=oy;oy+=(y-Rest)*unit;
            Box(30,Dock-102,197,30,"D0DFF6",14);
            Box(Deep?129:32,Dock-100,96,26,"FFFFFF",13);
            Text("闲聊模式",32,Dock-101,96,28,12,Deep?Muted:"315ABB",!Deep);
            Text("认真模式",129,Dock-101,96,28,12,Deep?"315ABB":Muted,Deep);
            Text(room.UsingTrial?"共享测试额度  ·  设置 ›":room.Connected?"已填入  ·  密钥设置 ›":"配置 API Key  ›",233,Dock-102,154,30,12,"365DA6",true,TextAnchor.MiddleRight);
            Box(30,Dock-67,296,40,"FFFFFFF5",15);
            if(Photo){
                GUI.DrawTexture(R(34,Dock-64,34,34),Photo,ScaleMode.ScaleToFit);
                if(!room.Waiting){Dot(66,Dock-60,14,"BA5060");Text("×",58,Dock-69,16,17,13,"FFFFFF",true);}
            }else if(!room.Waiting){
                Box(37,Dock-57,24,20,"4B72CA",5);Box(39,Dock-55,20,16,"EAF4FF",3);
                Dot(45,Dock-51,4,"E5AB52");Dot(53,Dock-45,8,"79A6DA");Box(41,Dock-45,16,5,"79A6DA",2);
            }
            Box(332,Dock-67,59,40,room.Waiting?"BF6478":"4168C5",15);
            Text(room.Waiting?"停止":"发送",332,Dock-67,59,40,14,"FFFFFF",true);
            Text(ChatNotice??room.Memory.ArchiveWarning??(Photo?"发送将上传图片至 DeepSeek，可能计费":room.Connected?"发送至 DeepSeek · AI 整理记忆可能另计费":"本机输入「记住：…」或「查记忆 关键词」"),20,Dock-27,380,19,10,ChatNotice==null?Muted:"AD3546");
            oy=oldOy;
        }
    }
    void Transcript(float top,float height,float clip)
    {
        if(height<=0||clip<=0)return;
        visiblePages.Clear();
        if(pageUnit!=unit){EvictPages();pageUnit=unit;}
        if(wrap==null)wrap=new GUIStyle(GUI.skin.label){font=font,wordWrap=true,richText=false,padding=new RectOffset()};
        wrap.fontSize=Mathf.RoundToInt(14*unit);
        var rows=room.Memory.recent;
        float cursor=0,answerStart=0;
        void Bubble(bool user,string text,bool paint)
        {
            if(!user){
                var page=LayoutReply(text);
                float rw=Mathf.Clamp(page.width+22,48,292),rh=Mathf.Max(34,page.height+14);
                if(paint&&cursor+rh>0&&cursor<clip){
                    float start=Mathf.Max(cursor,-14);
                    Box(43,start,rw,Mathf.Min(clip+14,cursor+rh)-start,"FFFFFFF5",13);
                    foreach(var row in page.lines)row(54,cursor+7,clip);
                    if(cursor+rh>=30&&cursor<=clip-30){
                        float cy=Mathf.Max(16,cursor+16);
                        avatarY=top+cy;inHeader=false;
                        if(travel==1)Portrait(20,cy,29,1);
                        else{
                            if(travel<.3f){
                                var prev=GUI.color;
                                GUI.color=new Color(1,1,1,1-travel/.3f);
                                Dot(20,cy,29,"FFF8E9");Icon(11,20,cy,23);
                                GUI.color=prev;
                            }
                            if(travel>.8f&&cursor+rh+10<clip-30)
                                Portrait(20,cy,29,(travel-.8f)*5);
                        }
                    }
                }
                cursor+=rh+10;return;
            }
            // Split long replies to keep each Unity text mesh small.
            for(int start=0;start<text.Length;){
                int n=Mathf.Min(text.Length-start,700);
                if(char.IsHighSurrogate(text[start+n-1])&&start+n<text.Length)n--;
                wrap.fontSize=Mathf.RoundToInt(14*unit);
                var content=new GUIContent(text.Substring(start,n));
                float width=Mathf.Clamp(wrap.CalcSize(content).x/unit+24,48,277);
                float bh=Mathf.Max(34,wrap.CalcHeight(content,(width-22)*unit)/unit+16);
                float x=341-width;
                if(paint&&cursor+bh>=0&&cursor<clip){
                    Box(x,cursor,width,bh,"456DCB",13);
                    wrap.normal.textColor=C("FFFFFF");
                    GUI.Label(R(x+11,cursor+8,width-22,bh-12),content,wrap);
                    if(start==0){
                        Dot(364,cursor+16,29,"BDD6FF");
                        Text("我",350,cursor+1,28,29,12,"37599B",true);
                    }
                }
                cursor+=bh+10;start+=n;
            }
        }
        void Picture(Texture2D photo,bool paint){
            if(!photo)return;
            float w=Mathf.Min(200f,156f*photo.width/photo.height),h=w*photo.height/photo.width;
            if(paint&&cursor<clip&&cursor+h>0){
                Box(337-w,cursor,w+6,h+6,"FFFFFF",6);
                GUI.DrawTexture(R(340-w,cursor+3,w,h),photo);
            }
            cursor+=h+10;
        }
        void Rows(bool paint){
            if(rows.Count==0&&question==null&&(rise>=1||closing))Bubble(false,room.Caption(FishRoom.Greeting),paint);
            if(showAnswerStart||question!=null)historyPage=0;
            historyPage=Mathf.Clamp(historyPage,0,Mathf.Max(0,(rows.Count-1)/ChatPageSize));
            int end=rows.Count-historyPage*ChatPageSize;
            for(int i=Mathf.Max(0,end-ChatPageSize);i<end;i++){
                var turn=rows[i];
                Picture(turn.photo,paint);Bubble(true,turn.question,paint);answerStart=cursor;
                Bubble(false,turn==rows[rows.Count-1]?room.Caption(turn.answer):turn.answer,paint);
            }
            if(question!=null){Picture(Photo,paint);Bubble(true,question,paint);Bubble(false,Deep?"让我仔细想想…":room.Caption(FishRoom.Thinking),paint);}
        }
        Rows(false);
        limit=Mathf.Max(0,cursor-height);
        if(showAnswerStart){chatScroll=Mathf.Max(0,limit-answerStart);showAnswerStart=false;}
        chatScroll=Mathf.Clamp(chatScroll,0,limit);
        cursor=chatScroll-limit;
        var viewport=R(18,top,384,clip);
        GUI.BeginGroup(viewport);
        float oldX=ox,oldY=oy;ox=oy=0;
        inHeader=true;Rows(true);EvictPages();
        ox=oldX;oy=oldY;GUI.EndGroup();
        if(limit>0&&clip==height)Box(397,top+(height-22)*(1-chatScroll/limit),2,22,"7492BC",1);
    }
    float MemoryTop=>Mathf.Max(0,(Dock-402)/2);
    int memoryMode,editIndex,historyPage;
    const int ChatPageSize=24;
    string memoryDraft;
    bool optShare,optHistory,optActivity;
    GUIStyle memoryStyle;
    void BeginMemoryEdit(int index,bool settings)
    {
        var m=room.Memory;
        memoryMode=settings?2:1;editIndex=index;confirmClear=false;
        memoryDraft=settings?m.Persona:index<0?"":m.notes[index].text;
        optShare=settings?m.Share:index>=0&&m.notes[index].local;
        optHistory=settings?m.History:index>=0&&m.notes[index].pinned;
        optActivity=m.Activity;
    }
    void MemoryInput()
    {
        if(memoryMode!=1&&memoryMode!=2)return;
        if(memoryStyle==null){
            memoryStyle=new GUIStyle(GUI.skin.textArea){font=font,alignment=TextAnchor.UpperLeft,wordWrap=true,richText=false,padding=new RectOffset()};
            foreach(var state in new[]{memoryStyle.normal,memoryStyle.active,memoryStyle.hover,memoryStyle.focused}){
                state.background=null;state.textColor=C(Ink);
            }
        }
        memoryStyle.fontSize=Mathf.RoundToInt(13*unit);
        GUI.SetNextControlName("memory-input");
        memoryDraft=GUI.TextArea(R(55,MemoryTop+58,310,108),memoryDraft,memoryMode==2?320:96,memoryStyle);
    }
    void MemoryEditor(Vector2? pos,float y)
    {
        var m=room.Memory;
        bool settings=memoryMode==2;
        bool Hit(float x,float dy,float width,float height)=>pos.HasValue&&R(x,y+dy,width,height).Contains(pos.Value);
        if(pos.HasValue){
            if(Hit(42,0,72,46)){memoryMode=0;return;}
            if(settings&&Hit(272,0,105,46)){memoryDraft=ChatMemory.DefaultPersona;return;}
            if(Hit(46,198,328,36))optShare=!optShare;
            else if(Hit(46,236,328,36))optHistory=!optHistory;
            else if(settings&&Hit(46,274,328,36))optActivity=!optActivity;
            else if(Hit(46,346,328,43)){
                bool saved=settings?m.Configure(memoryDraft,optShare,optHistory,optActivity):
                    m.Edit(memoryDraft,editIndex,optShare,optHistory,"手动编辑");
                if(saved){memoryMode=0;gameTab=false;longTab=true;if(editIndex<0)page=0;}
            }
            return;
        }
        Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"18285466");
        Card(31,y,358,402,22);
        Text("‹  取消",42,y,72,46,14,Muted,true);
        Text(settings?"人设提示词":editIndex<0?"新增记忆":"编辑记忆",128,y,164,46,16,Ink,true);
        if(settings)Text("恢复默认",272,y,105,46,12,"4065B3",true);
        Box(45,y+49,330,127,"EFF5FF",14);
        if(memoryDraft.Length==0)Text(settings?"写下角色性格与说话风格":"例如  叫我小岚",57,y+60,293,23,13,Muted,false,TextAnchor.MiddleLeft);
        string hint=settings?"人设随每次联网请求发送，请勿填写隐私":"设备本地明文保存";
        if(!settings&&editIndex>=0){
            var n=m.notes[editIndex];
            hint=n.source+(n.modified==0?"":" · "+System.DateTimeOffset.FromUnixTimeSeconds(n.modified).ToLocalTime().ToString("yyyy/MM/dd HH:mm"));
        }
        Text(hint,49,y+175,257,23,11,Muted,false,TextAnchor.MiddleLeft);
        Text(memoryDraft.Length+(settings?"/320":"/96"),301,y+175,69,23,11,Muted);
        void Toggle(float dy,string label,bool enabled){
            Box(46,y+dy,328,34,enabled?"E1F5F2":"EDF1FA",12);
            Text(label,58,y+dy,240,34,13,Ink,true,TextAnchor.MiddleLeft);
            Box(316,y+dy+6,46,22,enabled?"20877D":"8795AF",11);
            Text(enabled?"开":"关",316,y+dy+6,46,22,12,"FFFFFF",true);
        }
        Toggle(198,settings?"联网引用手动笔记":"仅本机使用",optShare);
        Toggle(236,settings?"联网携带最近对话":"置顶 · 每次查询优先参考",optHistory);
        if(settings)Toggle(274,"联网回顾今天的手账",optActivity);
        else Text("仅本机优先于全局联网设置",46,y+275,328,32,12,Muted);
        Text(m.Warning??(settings||editIndex>=0?"保存后保留对话原文":"可随时修改或删除"),43,y+311,334,32,12,"AD4562");
        Box(46,y+346,328,43,"436BC6",16);
        Text("保存",46,y+346,328,43,15,"FFFFFF",true);
    }
    void BackupPanel(Vector2? pos,float y)
    {
        bool Hit(float dy)=>pos.HasValue&&R(47,y+dy,326,43).Contains(pos.Value);
        var m=room.Memory;
        var pending=pendingBackup;
        if(pos.HasValue){
            if(busyBackup)return;
            if(Hit(0)){pendingBackup=null;memoryMode=0;return;}
            if(pending!=null){
                if(Hit(155)&&pending.turns.Count>0)includeImported=!includeImported;
                if(Hit(215)){
                    transferStatus=m.Merge(pending,includeImported)?"已合并，原有内容保留":m.ArchiveWarning??m.Warning??"合并失败";
                    pendingBackup=null;page=0;
                }
            }else if(Hit(95))TransferBackup(true);
            else if(Hit(155))TransferBackup(true,true);
            else if(Hit(215))TransferBackup(false);
            return;
        }
        Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"18285466");
        Card(31,y,358,354,22);
        Text("‹  返回",45,y,75,44,14,Muted,true);
        Text(pending==null?"记忆备份":"确认合并",130,y,160,44,16,Ink,true);
        void Button(string title,float dy,bool main=false){
            Box(47,y+dy,326,43,main?"436BC6":"EAF3FC",14);
            Text(title,47,y+dy,326,43,14,main?"FFFFFF":Ink,true);
        }
        if(pending==null){
            Text("JSON 明文文件 · 仅选择可信的备份",42,y+43,336,40,12,Muted);
            Button($"导出当前对话  ·  {m.recent.Count} 轮",95);
            Button($"导出长期笔记  ·  {m.notes.Count} 条",155);
            Button("选择文件导入",215,true);
        }else{
            Text($"新增 {pending.turns.Count} 轮对话、{pending.notes.Count} 条笔记",45,y+44,330,38,14,Ink,true);
            string sample=pending.turns.Count>0?pending.turns[0].question:pending.notes[0];
            Text("首条  "+sample.Substring(0,Mathf.Min(17,sample.Length)).Replace("\n"," "),46,y+93,328,44,13,Ink);
            if(pending.turns.Count>0)Button("允许联网引用导入对话  ·  "+(includeImported?"开":"关"),155);
            else Text("新笔记默认仅本机使用",46,y+155,328,43,13,Muted);
            Button("合并并保留已有记录",215,true);
        }
        Text(transferStatus??"不含图片、密钥、人设、战绩和游戏存档",41,y+273,338,30,12,Ink);
        Text("仅支持大肥鱼备份 · 单文件 64 MB 以内",41,y+302,338,29,11,Muted);
    }
    bool profileTab,clearRecap;
    string confirmFact;
    int recapPage;
    void RecapPanel(Vector2? pos)
    {
        float y=MemoryTop;
        var m=room.Memory;
        bool Hit(float x,float top,float width,float height)=>pos.HasValue&&R(x,y+top,width,height).Contains(pos.Value);
        const int count=120;
        int facts=profileTab?m.FactCount:0;
        string value=profileTab?m.LegacyProfile:m.Current.summary;
        if(string.IsNullOrWhiteSpace(value)&&facts==0)value=profileTab?"还没有长期记忆。聊到你的喜好、习惯或长期计划时，AI 会自动判断哪些值得保留。":"当前对话还没有摘要。联网聊天后自动生成，也可以点下方的「立即整理」。";
        int pages=facts+((value??"").Length+count-1)/count;
        recapPage=Mathf.Clamp(recapPage,0,pages-1);
        bool fact=recapPage<facts;
        if(fact)value=m.FactPage(recapPage);
        int offset=fact?0:(recapPage-facts)*count;
        if(pos.HasValue){
            if(fact&&Hit(252,306,120,34)){
                if(confirmFact==value){m.ForgetFact(recapPage);confirmFact=null;}
                else confirmFact=value;
                clearRecap=false;return;
            }
            confirmFact=null;
            if(Hit(40,0,80,46)){memoryMode=0;return;}
            if(Hit(268,0,110,46))m.SetAI(!m.AutoAI);
            if(Hit(43,46,334,37)){profileTab=pos.Value.x<ox+210*unit;recapPage=0;}
            if(Hit(44,251,98,36))recapPage--;
            if(Hit(278,251,98,36))recapPage++;
            if(Hit(45,342,157,45))room.RecapNow();
            if(Hit(214,342,161,45)){
                if(!clearRecap){clearRecap=true;return;}
                m.ClearAI();
            }
            clearRecap=false;return;
        }
        Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"18285466");
        Card(31,y,358,402,22);
        Text("‹ 返回",40,y,80,46,13,Muted,true);
        Text("AI 记忆",123,y,141,46,17,Ink,true);
        Box(268,y+8,105,31,m.AutoAI?"DDF3F0":"EDF1FA",12);
        Text(m.AutoAI?"自动整理 · 开":"自动整理 · 关",268,y+8,105,31,12,Ink,true);
        Box(profileTab?43:210,y+46,167,36,"DDEBFF",13);
        Text("跨对话长期记忆",43,y+46,167,36,13,Ink,profileTab);
        Text("本对话摘要",210,y+46,167,36,13,Ink,!profileTab);
        Box(44,y+89,332,161,"EFF5FF",12);
        var block=value.Replace('\n',' ').Replace('\r',' ');
        for(int i=0;i<count&&offset+i<block.Length;i+=20){
            int at=offset+i;
            Text(block.Substring(at,Mathf.Min(20,block.Length-at)),56,y+95+i/20*24,309,24,13,Ink,false,TextAnchor.MiddleLeft);
        }
        Text("上一页",44,y+251,98,36,12,Muted);
        Text($"{recapPage+1} / {pages}",145,y+251,130,36,12,Ink);
        Text("下一页",278,y+251,98,36,12,Muted);
        Text(clearRecap?"保留原文，旧对话将停止联网引用":m.Warning??room.RecapStatus??"自动整理会向 DeepSeek 发送对话并额外计费",39,y+285,342,24,11,Muted);
        if(fact){
            Text(m.History&&m.AutoAI?"仅共享属性，原话供本机核对":"整理与引用暂停",45,y+309,206,24,11,Muted);
            Text(confirmFact==value?"确认忘记？":"忘记这一条",252,y+306,120,34,12,"AD3653",true);
        }else Text(profileTab&&m.LegacyProfile.Length>0?"旧版摘要仅本机可见":m.History?"开启时长期摘要会在其他对话中使用":"近期对话已关闭，AI 整理与引用暂停",39,y+309,342,24,11,Muted);
        Box(45,y+342,157,45,"426ACA",14);
        Text("立即整理",45,y+342,157,45,14,"FFFFFF",true);
        Box(214,y+342,161,45,"FFEAF0",14);
        Text(clearRecap?"确认清除":"清除全部摘要",214,y+342,161,45,13,"AD3653",true);
    }
    void MemoryPanel(Vector2? pos)
    {
        var memory=room.Memory;
        float y=(h-430)/2;
        bool Hit(float x,float dy,float width,float height)=>pos.HasValue&&R(x,y+dy,width,height).Contains(pos.Value);
        if(memoryMode==4){RecapPanel(pos);return;}
        if(memoryMode==3){BackupPanel(pos,y);return;}
        if(memoryMode!=0){MemoryEditor(pos,MemoryTop);return;}
        int total=gameTab?memory.Matches.Count:longTab?memory.notes.Count:memory.recent.Count;
        int max=Mathf.Max(0,(total-1)/3);
        page=Mathf.Clamp(page,0,max);
        if(detail!=null){
            int pages=(detail.Length+79)/80;
            if(pos.HasValue){
                if(Hit(40,295,90,49))detailPage=Mathf.Max(0,detailPage-1);
                else if(Hit(290,295,90,49))detailPage=Mathf.Min(pages-1,detailPage+1);
                else if(Hit(40,0,340,48))detail=null;
                return;
            }
            Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"18285466");
            Card(31,y,358,354,22);
            Text("‹  返回记忆管理",48,y+4,160,40,14,Ink,true,TextAnchor.MiddleLeft);
            var block=detail.Substring(detailPage*80,Mathf.Min(80,detail.Length-detailPage*80)).Replace("\n"," ").Replace("\r"," ");
            for(int j=0;j<block.Length;j+=16)
                Text(block.Substring(j,Mathf.Min(16,block.Length-j)),53,y+62+j/16*35,320,32,14,Ink,false,TextAnchor.MiddleLeft);
            Text("上一页",42,y+301,86,37,12,Muted);
            Text($"{detailPage+1} / {pages}",134,y+301,150,37,13,Ink);
            Text("下一页",292,y+301,86,37,12,Muted);
            return;
        }
        if(pos.HasValue){
            if(Hit(40,0,100,44)){BeginMemoryEdit(-1,true);return;}
            if(Hit(150,0,96,44)){memoryMode=3;transferStatus=null;pendingBackup=null;return;}
            if(Hit(252,0,70,44)){BeginMemoryEdit(-1,false);return;}
            if(Hit(325,0,60,45)){Back();return;}
            if(Hit(294,44,84,38)){memoryMode=4;profileTab=true;clearRecap=false;recapPage=0;return;}
            if(Hit(40,44,340,38)){float x=(pos.Value.x-ox)/unit;
                gameTab=x>=210;longTab=x>=126&&!gameTab;page=0;confirmClear=false;return;}
            if(gameTab&&Hit(43,83,334,37)){
                float choice=(pos.Value.x-ox)/unit;
                if(choice<154)memory.GameOptions(!memory.Recording,memory.Rematch);
                else if(choice<266)memory.GameOptions(memory.Recording,!memory.Rematch);
                else if(memory.Recording&&memory.Rematch)room.ToggleInvites();
                confirmClear=false;return;
            }
            if(Hit(146,307,128,39)&&total>0){
                if(!confirmClear){confirmClear=true;return;}
                if(gameTab)memory.ForgetGame();else if(longTab)memory.Edit(null);else memory.Remove();
            }
            confirmClear=false;
            if(Hit(40,307,90,39))page--;
            if(Hit(290,307,90,39))page++;
            for(int i=0;i<3;i++){
                int k=page*3+i;
                if(k<total&&Hit(43,123+60*i,275,52)){
                    if(longTab){BeginMemoryEdit(k,false);return;}
                    detailPage=0;
                    detail=gameTab?memory.Matches[k].day+" · "+memory.Matches[k].Name+"。"+memory.Matches[k].Detail+" 仅本机保存。":"我："+memory.recent[total-1-k].question+"    大肥鱼："+memory.recent[total-1-k].answer;
                    return;
                }
                if(k<total&&Hit(319,123+60*i,58,52)){
                    if(gameTab)memory.ForgetGame(k);else if(longTab)memory.Edit(null,k);else memory.Remove(total-1-k);
                    break;
                }
            }
            return;
        }
        Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"18285466");
        Card(31,y,358,gameTab?374:354,22);
        Box(43,y+7,92,31,"DDF3F0",12);
        Text("人设与选项",43,y+7,92,31,12,"16777B",true);
        Box(148,y+7,96,31,"DDEBFF",12);
        Text("导入 / 导出",148,y+7,96,31,12,Ink,true);
        Text("＋ 新增",252,y+6,70,34,13,"4065B3",true);
        Text("×",327,y+3,50,40,23,Muted,true);
        Box(gameTab?210:longTab?126:43,y+44,83,36,"DDEBFF",13);
        Text("对话 "+memory.recent.Count,43,y+44,83,36,12,Ink,!longTab&&!gameTab);
        Text("笔记 "+memory.notes.Count,126,y+44,83,36,12,Ink,longTab);
        Text("游戏 "+memory.Matches.Count,210,y+44,83,36,12,Ink,gameTab);
        Text("AI 记忆 ›",294,y+44,84,36,13,"416ACA",true);
        if(gameTab){
            void Option(float x,string title,bool on){
                Box(x,y+85,108,32,on?"DDF3F0":"EFF1F6",11);
                Text(title+(on?"  ·  开":"  ·  关"),x,y+85,108,32,12,on?"16777B":Muted,true);
            }
            Option(43,"记录游戏",memory.Recording);
            Option(156,"开场回忆",memory.Rematch);
            Option(269,"闲时邀请",memory.Recording&&memory.Rematch&&room.Life.inviteGames);
        }else{
            Text(memory.ArchiveWarning??memory.Warning??(longTab?(memory.Share?"按相关性发送 · 仅本机条目除外":"手动笔记仅本机 · AI 记忆单独管理"):"文字自动保存在本机 · 退出后可继续"),35,y+81,350,24,11,Muted);
            Text("修改或删除笔记后，旧对话只保留在本机",35,y+101,350,20,10,Muted);
        }
        if(total==0)Text("这里还没有记忆",50,y+157,320,90,15,Muted);
        for(int i=0;i<3&&page*3+i<total;i++){
            int k=page*3+i;
            var line=gameTab?memory.Matches[k].Summary:longTab?memory.notes[k].text:memory.recent[total-1-k].question;
            float row=y+123+i*60;
            Box(43,row,334,55,"EAF3FC",11);
            if(!gameTab)line=line.Replace("\n"," ").Replace("\r"," ");
            string excerpt=line.Length>40?line.Substring(0,39)+"…":line;
            if(gameTab)excerpt=line;else if(excerpt.Length>20)excerpt=excerpt.Insert(20,"\n");
            Text(excerpt,52,row,265,55,12,Ink,false,TextAnchor.MiddleLeft);
            Text("删除",320,row,56,55,12,"AF4662",true);
        }
        if(gameTab)Text(memory.Warning??(memory.Recording?memory.Rematch?"仅本机 · 最近 128 局 · 邀请每天最多一次":"开启开场回忆后，可选择闲时邀请":"已暂停记录和开场回忆，仍可查询旧局"),34,y+345,352,25,11,memory.Warning==null?Muted:"AF4662");
        Text("上一页",42,y+307,86,37,12,Muted);
        Text(confirmClear?"确认清空":$"清空此类  {page+1}/{max+1}",130,y+307,160,37,12,"AF4662",true);
        Text("下一页",292,y+307,86,37,12,Muted);
    }
}
