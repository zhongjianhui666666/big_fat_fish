using System;
using System.Collections.Generic;

// Each phrase maps successive melody attacks to fingers, low to high.
// The same motif returns with the same fingering. Bass accents use a free hand.
internal static class RagPatterns
{
    // One entry per 2/4 bar. Reset on the pickup so a reprise keeps its fingering.
    static readonly string[] Polka={"4","424131","323142","4132","1234","424131","323142","4142","2431"};
    static readonly string[] Scales={"4321","2124","234","432","4321","2124","1234","34","14","24","13","24"};
    static readonly string[] Trio={"2","23","34","41","32","2432","4231","3231","4"};
    static readonly string[] Finale={"3","4321","4321","1212","1234","4321","4321","1234","142","34","2431","2","3","4"};
    static readonly string[] Dance={"1342","3124","1342","423","2432","1324","4231","4231"};
    static readonly string[] Solo={"32","21","1234","321","42","31","1234","4213"};
    static readonly string[] Kick={"1","2432","34","3423","21","2432","4321","4321",
                                   "1","2432","34","3423","21","2432","1423","12"};
    static readonly string[] Minor={"12","42","123","2","123","1","432121","2",
                                    "124213","43","234","3","34213241","24132143","432124","21"};
    static readonly string[] Lento={"23","43","213","32142","32","32","212","32132",
                                    "21","432","123","32142","14","23","3212","32142"};
    static string Duple(string piece,int bar,int level)
    {
        switch(piece){
            case "Pizz":
                if(bar<3)return bar==0?"1":"3";
                if(bar>=106)return Finale[bar-106];
                if(bar>=76)bar-=64; // D.C. skips the first repeat.
                if(bar<21)return Polka[(bar-3)%9];
                if(bar<33)return Scales[bar-21];
                if(bar<42)return Polka[bar-33];
                if(bar<60)return Trio[(bar-42)%9];
                return bar%8<4?"1324":"4321";
            case "CanCan":
                if(bar<16)return Dance[bar%8];
                if(bar<32)return Solo[bar%8];
                if(bar<39)return bar<35?"4131":"1423";
                if(bar<72)return Kick[(bar-39)%16];
                if(bar<83)return Dance[(bar-72)%8];
                if(bar<93)return bar%2==0?"4321":"2134";
                if(bar<123)return Kick[(bar-93)%16];
                if(bar==143)return "41324132";
                return bar%4<2?"1423":"4321";
            case "Hungarian":
                if(bar>=92)bar-=76; // Minor reprise after the major section.
                if(bar<32)return Minor[bar%16];
                if(bar<64)return Lento[bar%16];
                if(bar<76)return bar%3==1?"4323":"1423";
                return bar%2==0?"1324":"4231";
            case "Bee":
                bool ascent=bar>=106||bar%2==1&&bar>=6;
                if(level==0)return ascent?"13":"42";
                if(level==1)return ascent?"1324":"4231";
                if(bar>=22&&bar<38||bar>=44&&bar<48)return "13241324";
                if(bar>=48&&bar<56)return "43211234";
                return ascent?"12341234":"43214321";
            default:throw new ArgumentException(piece);
        }
    }
    static readonly string[] March={
        "3212421343","4321321232124","13214323","3243421","1232432141","123243214",
        "1232432141","123243214","3212421343","4321321232124","12323214","321243",
        "1241324","42312321","1241324","4234321"
    };
    static string MarchMotif(int bar)
    {
        if(bar>=16&&bar<28)return bar%2==0?"4321234132143212":"1234212312343212";
        if(bar>=48)return bar%2==0?"13242431":"43213214";
        if(bar>=28&&bar<32)return March[bar-16];
        if(bar>=44)return bar%2==0?"132423142341":"432131241321";
        return March[bar%16];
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
            int tick=song.Melody[i].tick,bar=tick/(piece=="Turca"?16:8);
            if(bar!=phrase){phrase=bar;index=0;}
            string pattern=piece=="Turca"?MarchMotif(bar):Duple(piece,bar,level);
            int lane=pattern[index++%pattern.Length]-'1';
            bool last=tick==final;
            if(!last){
                if(final-tick<3)continue;
                if(level==0&&(tick-previous<3||tick%4!=0&&tick-previous<6))continue;
                if(level==1&&(tick-previous<2||tick%2!=0&&tick-previous<4))continue;
            }
            if(piece=="Bee"&&level<2)lane=pattern[(tick%8)/(level==0?4:2)]-'1';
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
