using UnityEngine;
using System;

public sealed partial class PetLife
{
    public string routineDate;
    public int routineMask;
    public long lastArtVisit;
    public bool inviteGames;

    // A missed time slot never runs retroactively. A backwards clock cannot repeat the day.
    internal string Routine()
    {
        string date=DateKey(clock);
        if(string.CompareOrdinal(routineDate,date)>0)return null;
        if(routineDate!=date){routineDate=date;routineMask=0;}
        int hour=DateTimeOffset.FromUnixTimeSeconds(clock).ToLocalTime().Hour;
        int slot=night||hour>=22||hour<6?3:hour<11?0:hour<14?1:hour<18?2:3;
        if((routineMask&(1<<slot))!=0)return null;
        routineMask|=1<<slot;
        switch(slot){
            case 0:return "Morning";
            case 1:return fullness>=65&&clock-lastShare>=300?"Lunch":"Noon";
            case 2:return "Afternoon";
            default:return "Evening";
        }
    }
}

public partial class FishRoom
{
    float inviteEnd;
    internal ChatMemory.MatchRecord Invitation {get;private set;}
    internal bool Inviting=>Invitation!=null&&Activity=="Idle"&&Time.time<inviteEnd&&Memory.Recording&&Memory.Rematch&&Life.inviteGames;
    internal PlayKind InviteKind=>Invitation.kind;
    internal void DropInvite(){inviteEnd=0;Invitation=null;}
    internal void ToggleInvites(){
        Life.inviteGames=!Life.inviteGames;
        Save();
    }
    internal bool TryGameInvite()
    {
        if(Inviting||!Life.inviteGames||Speaking||Time.time<MessageEnd||Waiting||!Application.isFocused&&!Checking||
            InStudio||Activity!="Idle"||hud.IsOpen||Life.fullness<25||Life.energy<30||Life.caught)return false;
        var last=Memory.TakeOpening(Life.clock,null);
        if(last==null)return false;
        Show show;
        string line;
        switch(last.kind){
            case PlayKind.Noughts:case PlayKind.Gomoku:
                bool lost=last.outcome==GameOutcome.Loss;
                show=lost?Show.Think:last.outcome==GameOutcome.Win?Show.Proud:Show.Curious;
                line=lost?"上回输给你了，我想到新招了！":last.outcome==GameOutcome.Draw?"上回打平了，再切磋一下？":"上回我赢了，来试试新招？";break;
            case PlayKind.Stars:
                show=Show.Curious;
                line=last.stars==3?"那三颗星星，我还想再捉一次。":"这次试试把三颗星星接齐？";break;
            case PlayKind.Piano:
                show=Show.Hum;line=$"还记得《{last.title}》吗？再合奏一次吧。";break;
            case PlayKind.Sketch:
                show=Show.Bashful;line=last.fishDrew?$"上次我画了{last.title}，这回换你？":$"上次你画的{last.title}，我也想试试。";break;
            default:
                show=Show.Think;line=last.layers==18?"上次叠满了十八层！这回比比谁放得更准？":last.layers>0?$"上回叠了{last.layers}层，这次试试新摆法？":"第一块要放正，我记住了！";break;
        }
        Perform(show);
        Invitation=last;
        Say(line,4);
        inviteEnd=Time.time+9;
        nextMove=Time.time+16;
        return true;
    }
    internal bool TryRoutine()
    {
        if(Speaking||Time.time<MessageEnd||Waiting||Life.fullness<25||Life.energy<25)return false;
        var name=Life.Routine();
        if(name==null)return false;
        Life.lastRoutine=name;
        switch(name){
            case "Morning":Life.RememberDay("早起伸了个懒腰");Perform(Show.Stretch);Say("早呀，先把懒腰伸到窗外去！");break;
            case "Lunch":Life.lastShare=Life.clock;Perform(Show.Share);break;
            case "Noon":Life.RememberDay("在午后的光里打盹");Perform(Show.Nod);Say("午后的光，暖得像一张小毯子。");break;
            case "Afternoon":
                if(Room.Painting&&!Life.hideArt)VisitPainting();
                else if(Life.clock-Life.lastDraw>=120)BeginDrawing();
                else Visit("Read");
                break;
            case "Evening":
                if(Life.night||Life.energy<38){Perform(Show.Nod);Say("小声一点，海星也要睡了。");}
                else {Life.RememberDay("傍晚哼起歌");Perform(Show.Hum);Say("今天的最后一段，哼给你听。");}
                break;
        }
        Save();
        return true;
    }
    void VisitPainting()
    {
        Life.lastArtVisit=Life.clock;
        Walk(new Vector3(-.47f,0,.16f),"Picture");
    }
}
