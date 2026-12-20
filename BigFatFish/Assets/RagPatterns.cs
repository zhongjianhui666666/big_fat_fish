using System;
using System.Collections.Generic;

// Each four-beat phrase maps successive melody attacks to fingers, low to high.
// The same motif returns with the same fingering. Bass accents use a free hand.
internal static class RagPatterns
{
    static readonly string[] Bee={
        "4321432143214321","4321432143214321","4321432112341234","1234123443214321",
        "4321243243211234","4321243243211234","4321432123432132","4321432143211234",
        "4321432143214312","1234123432143212","4321123412341234","4321432143214321",
        "4321243243211234","4321243243211234","4321432123432132","4321432143211234",
        "4321432112341234","432143211"
    };
    static readonly string[] Pizz={
        "13214","42413123242","31312424","42413123242","41412312",
        "43213124","234321","43213124","123423","42413123242","31312424",
        "42413123242","41412312","1343214321","12341"
    };
    static readonly string[] CanCan={
        "1243","424312","132432","14214321","132432","424312","132432","14231",
        "132431","243142","12344321","43211","1243","424312","132432","14214321",
        "132432","424312","132432","14231","12341234421"
    };
    static readonly string[] Hungarian={
        "1342","1232","2341","4321241","12342","2343","2342134213214321","43212413",
        "2432","3214324","1321","3214324","1342","1232","2341","4321241","123442","1"
    };
    static readonly string[] March={
        "3212421343","4321321232124","13214323","3243421","1232432141","123243214",
        "1232432141","123243214","3212421343","4321321232124","12323214","321243",
        "1241324","42312321","1241324","4234321"
    };
    static string Motif(string piece,int bar)
    {
        switch(piece){
            case "Bee":return Bee[bar];
            case "Pizz":return Pizz[bar];
            case "CanCan":return CanCan[bar];
            case "Hungarian":return Hungarian[bar];
            case "Turca":
                if(bar>=16&&bar<28)return bar%2==0?"4321234132143212":"1234212312343212";
                if(bar>=48)return bar%2==0?"13242431":"43213214";
                if(bar>=28&&bar<32)return March[bar-16];
                if(bar>=44)return bar%2==0?"132423142341":"432131241321";
                return March[bar%16];
            default:throw new ArgumentException(piece);
        }
    }

    internal static List<RagNote> Arrange(RagScore song,string piece,int level)
    {
        var notes=new List<RagNote>();
        var free=new int[4];
        var bass=new bool[song.Ticks];
        foreach(var key in song.Piano)if(key.hand==1)bass[key.tick]=true;
        int previous=-10,priorLane=-1,phrase=-1,index=0;
        int final=song.Melody[song.Melody.Count-1].tick;
        for(int i=0;i<song.Melody.Count;i++){
            int tick=song.Melody[i].tick,bar=tick/16;
            if(bar!=phrase){phrase=bar;index=0;}
            string pattern=Motif(piece,bar);
            int lane=pattern[index++%pattern.Length]-'1';
            bool last=tick==final;
            if(!last){
                if(final-tick<3)continue;
                if(level==0&&(tick-previous<3||tick%4!=0&&tick-previous<6))continue;
                if(level==1&&(tick-previous<2||tick%2!=0&&tick-previous<4))continue;
            }
            // Half-speed reductions of chromatic runs become alternating hands.
            if(piece=="Bee"&&level<2)lane=(level==0?"1423":"13243142")[(tick/(level==0?4:2))%(level==0?4:8)]-'1';
            if(free[lane]>tick||lane==priorLane&&tick-previous<=4){
                int opposite=(lane+2)%4;
                for(int j=0;j<4;j++){
                    int candidate=(opposite+j)%4;
                    if(free[candidate]<=tick&&candidate!=priorLane){lane=candidate;break;}
                }
            }
            if(free[lane]>tick)continue;
            int mask=1<<lane;
            bool rest=i+1==song.Melody.Count||song.Melody[i+1].tick-tick>=3;
            if(last&&level>0)mask=15;
            else if(level>0&&bass[tick]&&tick%8==0&&piece!="Bee"&&
                    (level==2||rest&&tick%16==0)){
                int partner=lane<2?3:0;
                if(free[partner]<=tick)mask|=1<<partner;
                int extra=lane<2?2:1;
                if(level==2&&rest&&tick%32==0&&free[extra]<=tick)mask|=1<<extra;
            }
            int length=Math.Min(song.SungTicks(i),final-tick-2);
            for(int j=0;j<4;j++){
                if((mask&(1<<j))==0)continue;
                int end=tick+(j==lane&&length>=4?length:0);
                notes.Add(new RagNote{time=song.At(tick),end=song.At(end),lane=j,mask=mask});
                free[j]=end+2;
            }
            priorLane=lane;
            previous=tick;
        }
        return notes;
    }
}
