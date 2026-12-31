using System.Collections.Generic;
using UnityEngine;

public partial class FishRoom
{
    internal void Bookmark(string day)
    {
        int existing=Life.bookmarks.IndexOf(day);
        if(existing<0)Life.bookmarks.Add(day);else Life.bookmarks.RemoveAt(existing);
        if(Save())return;
        if(existing<0)Life.bookmarks.Remove(day);else Life.bookmarks.Insert(existing,day);
    }
}

public sealed partial class PetHud
{
    bool indexOpen,starredOnly;
    int indexPage;
    ChatMemory.Leaf inkLeaf;
    string leafInk,cachedWritten;
    readonly List<int> indexDays=new List<int>();
    int IndexRows=>Mathf.Max(1,(int)((Dock-Rim-153)/52));
    void ShowIndex()
    {
        indexOpen=true;indexPage=0;indexDays.Clear();
        for(int i=leaves.Count-1;i>=0;i--)
            if(!starredOnly||room.Life.bookmarks.Contains(leaves[i].day))indexDays.Add(i);
    }
    void MoveIndex(int step)=>indexPage=Mathf.Clamp(indexPage+step,0,Mathf.Max(0,(indexDays.Count-1)/IndexRows));
    void DiaryIndex(float y,float height,Vector2? pos)
    {
        float top=y+43,foot=y+height-46;
        int rows=IndexRows;
        MoveIndex(0);
        bool Hit(float x,float t,float width,float size)=>pos.HasValue&&R(x,t,width,size).Contains(pos.Value);
        if(pos.HasValue){
            if(Hit(37,top,171,43)||Hit(211,top,171,43)){
                starredOnly=Hit(211,top,171,43);ShowIndex();return;
            }
            if(Hit(38,foot,105,42))MoveIndex(-1);
            else if(Hit(277,foot,105,42))MoveIndex(1);
            else if(Hit(145,foot,130,42))indexOpen=false;
        }else{
            Box(31,top,358,height-91,"FFFBF0",17);
            Box(starredOnly?211:37,top+5,171,34,"FCE2BB",12);
            Text("全部日记",37,top,171,43,14,Ink,true);
            Text("★  我的收藏",211,top,171,43,14,"AC633B",true);
            if(indexDays.Count==0)Text("点日记右上角的星星，把那天收藏起来",32,top+47,356,47,13,Muted);
            Text("‹ 上一页",38,foot,105,42,14,indexPage==0?Muted:Ink,true);
            Text("回到日记",145,foot,130,42,14,Ink,true);
            Text("下一页 ›",277,foot,105,42,14,(indexPage+1)*rows<indexDays.Count?Muted:Ink,true);
        }
        for(int i=0;i<rows&&indexPage*rows+i<indexDays.Count;i++){
            int ix=indexDays[indexPage*rows+i];
            float row=top+44+52*i;
            if(pos.HasValue){
                if(Hit(37,row,345,51)){leafIndex=ix;part=0;indexOpen=false;return;}
                continue;
            }
            var d=leaves[ix];
            Box(49,row+49,320,1,"EEE4D0");
            Text(d.day,46,row,104,49,13,Muted,true);
            Text(d.Headline,161,row+3,181,23,14,Ink,true,TextAnchor.MiddleLeft);
            Text($"聊天 {d.chats}   ·   游戏 {d.plays}   ·   日常 {d.lines.Count}",161,row+25,184,20,11,Muted,false,TextAnchor.MiddleLeft);
            Text(room.Life.bookmarks.Contains(d.day)?"★":"›",341,row,37,47,18,"D58A49",true);
        }
    }
    void DaySticker(ChatMemory.Leaf leaf,float y)
    {
        bool drawing=room.Life.artDate==leaf.day&&room.Room.Painting;
        var game=leaf.feature;
        int code=game==null?-1:(int)game.kind;
        Box(88,y+3,260,59,"D4AC8052",9);
        Box(86,y,260,59,code<0?"FCE7CD":GameTints[code],9);
        Box(90,y+4,69,51,"FFFDF7",6);
        if(drawing)GUI.DrawTexture(R(93,y+11,63,36),room.Room.Painting);
        else switch(code){
            case 0:FiveArt(124,y+30,42);break;
            case 1:ThreeArt(124,y+30,40);break;
            case 2:StarArt(124,y+30,42);break;
            case 3:PianoArt(124,y+30,42);break;
            case 4:SketchArt(124,y+30,43);break;
            case 5:StackArt(124,y+30,43);break;
            default:Icon(leaf.chats>0?1:5,124,y+30,42);break;
        }
        Box(104,y-4,41,9,"F6CE78CC",2);
        Text(drawing?"今天的床头画":leaf.Headline,170,y+6,172,25,14,Ink,true,TextAnchor.MiddleLeft);
        Text($"聊天 {leaf.chats}  ·  游戏 {leaf.plays}  ·  日常 {leaf.lines.Count}",170,y+30,174,21,11,"695E70",false,TextAnchor.MiddleLeft);
    }
}
