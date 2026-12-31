using UnityEngine;

public sealed partial class PetHud
{
    static readonly string[] DecorTabs={"墙纸","床品","地毯","展架","画框"};
    static readonly string[] FabricNames={"原色","樱桃汽水","薄荷糖","香芋奶","蜂蜜柚子"};
    static readonly string[] PrizeNames={"书本","五子","井字","星星","钢琴","画板","布丁"};
    readonly int[] preview=new int[5];
    int decorTab;
    bool confirmRemove,removeArt,fullRoom;
    float drawerProgress;
    string decorHint;
    internal void BeginDecor(int tab=0)
    {
        var p=room.Life;
        preview[0]=p.wallpaper;preview[1]=p.quilt;preview[2]=p.carpet;
        preview[3]=p.souvenir;preview[4]=room.Room.Painting&&!p.hideArt?1:0;
        drawerProgress=1;fullRoom=false;confirmRemove=removeArt=false;decorHint=null;decorTab=tab;
        Open(Panel.Decor);
    }
    void DecorPanel(Vector2? pos)
    {
        if(!pos.HasValue)drawerProgress=Mathf.MoveTowards(drawerProgress,fullRoom?0:1,Time.unscaledDeltaTime*5.8f);
        float y=h-199+211*(1-Mathf.SmoothStep(0,1,drawerProgress));
        if(fullRoom){
            if(pos.HasValue){fullRoom=false;return;}
            if(drawerProgress<=0){
                Box(143,h-49,134,37,"313C6EDC",18);
                Text("返回布置  ↑",143,h-49,134,37,14,"FFFFFF",true);
                return;
            }
        }
        bool Hit(float x,float dy,float width,float height)=>pos.HasValue&&R(x,y+dy,width,height).Contains(pos.Value);
        bool art=room.Room.Painting;
        if(pos.HasValue){
            if(Hit(128,2,164,41)){fullRoom=true;return;}
            if(Hit(22,3,77,39)){Close();return;}
            if(Hit(316,3,83,39)){
                if(room.SaveRoom(preview,removeArt)){
                    Close();
                    if(room.Activity=="Idle"){room.Perform(Show.Proud);room.Say("收拾好啦，这儿是我们的小窝！");}
                }else decorHint="没能保存，请检查存储空间";
                return;
            }
            if(Hit(30,46,360,40)){
                decorTab=Mathf.Clamp((int)(((pos.Value.x-ox)/unit-30)/72),0,4);
                confirmRemove=false;decorHint=null;return;
            }
            if(!Hit(28,91,364,56))return;
            float u=((pos.Value.x-ox)/unit-28)/364;
            int pick=(int)(u*(decorTab==4?3:decorTab==3?7:5));
            decorHint=null;
            if(decorTab==4){
                if(!art)return;
                if(pick==2&&!confirmRemove){confirmRemove=true;return;}
                confirmRemove=false;removeArt=pick==2;
                preview[4]=pick==1?1:0;
            }else{
                if(decorTab==3&&!room.Life.Owned(pick)){
                    decorHint="完成一局"+ChatMemory.GameName((PlayKind)(pick-1))+"，领取纪念摆件";return;
                }
                preview[decorTab]=pick;
            }
            room.Room.Decorate(preview[0],preview[1],preview[2],preview[3],preview[4]==1);
            return;
        }
        Card(16,y,388,185,23);
        Text("取消",22,y+4,77,39,14,Muted,true);
        Box(141,y+7,138,33,"F1F4FD",15);
        Text("预览全景",162,y+4,117,39,15,Ink,true);
        for(int i=0;i<4;i++){
            bool left=i%2==0,up=i<2;
            float x=left?155:168,t=y+(up?16:29);
            Box(x-(left?0:4),t,6,2,"5173B8",1);
            Box(x,t-(up?0:4),2,6,"5173B8",1);
        }
        Box(320,y+8,70,31,"4269C9",14);
        Text("保存",320,y+8,70,31,14,"FFFFFF",true);
        Box(30,y+47,360,36,"E6EDFA",15);
        for(int i=0;i<5;i++){
            if(i==decorTab)Box(32+i*72,y+49,68,32,"FFFFFF",14);
            Text(DecorTabs[i],30+i*72,y+47,72,36,14,i==decorTab?"345FC5":Muted,true);
        }
        string hint=decorTab==2?"点上方预览全景，看看脚下的新地毯":"试试不同的颜色，保存后生效";
        if(decorTab<3){
            for(int i=0;i<5;i++){
                float x=64.4f+i*72.8f;
                if(preview[decorTab]==i)Dot(x,y+110,37,"466ACA");
                Dot(x,y+110,32,"FFFFFF");Dot(x,y+110,27,Harbor.Swatches[i]);
                Dot(x-4,y+105,6,"FFFFFFAF");
                Text(FabricNames[i],x-36,y+128,72,19,12,Ink,true);
            }
        }else if(decorTab==3){
            hint="玩过的小游戏，会留下专属纪念品";
            for(int i=0;i<7;i++){
                float x=28+i*52;
                bool owned=room.Life.Owned(i);
                Box(x+2,y+92,48,55,i==preview[3]?"CEE6FF":owned?"FFEDCB":"EDF0F4",12);
                if(!owned||i==0)Text(owned?"★":"？",x,y+94,52,25,18,owned?"C88525":Muted,true);
                else DrawGameIcon(i-1,x+26,y+107,21);
                Text(PrizeNames[i],x,y+119,52,26,13,owned?Ink:Muted,true);
            }
        }else if(!art){
            Text("还没有挂画",30,y+95,360,42,16,Ink,true);
            hint="玩「你画鱼猜」，在结算时选择挂到床头";
        }else{
            for(int i=0;i<3;i++){
                float x=31+i*121;
                Box(x,y+94,115,49,preview[4]==i&&!removeArt?"D6E9FF":i==2?"FFE6EF":"F2F3F8",14);
                if(i==1)GUI.DrawTexture(R(x+21,y+98,73,41),room.Room.Painting);
                else Text(i==0?"云朵挂件":confirmRemove?"确认移除":"移除画作",x,y+94,115,49,14,i==2?"AE455F":Ink,true);
            }
            hint=removeArt?"保存后移除画作，可点缩略图撤销":"切换云朵会收起画作，原画仍留在本机";
        }
        Text(decorHint??hint,27,y+150,366,27,12,Muted);
    }
    void DecorButton()
    {
        Card(161,10,98,40,19);
        Box(174,29,18,13,"8BAEEA",3);
        Rail(172,30,183,19,4,"547BCE");Rail(183,19,194,30,4,"547BCE");
        Box(181,34,5,8,"FFFAED",2);
        Text("布置",197,10,52,40,14,Ink,true);
    }
}
