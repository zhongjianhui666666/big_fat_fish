using UnityEngine;

public sealed partial class PetHud
{
    static readonly string[] voiceLabels={"音量","语速","音高","音色亮度","起音滑音","句间停顿"};
    static readonly int[] voiceMin={0,60,-12,75,0,100},voiceMax={100,180,7,165,40,500};
    int slider=-1;
    float VoiceY=>(Dock-380)*.5f;
    internal void EndVoiceDrag(){
        if(slider>=0)room.SaveVoice();
        slider=-1;
    }
    internal void DragVoice(Vector2 screen){
        if(slider<0)return;
        float ratio=Mathf.InverseLerp(137,289,(screen.x-ox)/unit);
        int n=Mathf.RoundToInt(Mathf.Lerp(voiceMin[slider],voiceMax[slider],ratio));
        var v=room.Voice;
        switch(slider){
            case 0:v.volume=n;break;
            case 1:v.speed=n;break;
            case 2:v.pitch=n;break;
            case 3:v.formant=n;break;
            case 4:v.chirp=n;break;
            case 5:v.gap=n;break;
        }
    }
    void VoiceClick(Vector2 pos){
        EndVoiceDrag();
        float y=VoiceY;
        var v=room.Voice;
        if(R(34,y,54,50).Contains(pos)){Back();return;}
        if(R(330,y,55,50).Contains(pos)||!R(32,y,356,380).Contains(pos)){Close();return;}
        if(R(236,y+7,94,38).Contains(pos)){
            v.enabled=!v.enabled;room.FinishVoice();room.SaveVoice();return;
        }
        if(R(46,y+321,124,46).Contains(pos)){room.Defaults();return;}
        if(R(179,y+321,194,46).Contains(pos)){
            if(room.IsReading(room.PreviewLine))room.FinishVoice();
            else if(!room.Life.muted&&v.enabled)room.PreviewVoice();
            return;
        }
        for(int i=0;i<6;i++)if(R(119,y+49+i*37,191,37).Contains(pos)){
            slider=i;DragVoice(new Vector2(pos.x,0));return;
        }
    }
    void VoicePanel(){
        var v=room.Voice;
        float y=VoiceY;
        Box(-ox/unit,-oy/unit,Screen.width/unit,Screen.height/unit,"20264E60");
        Card(32,y,356,380,23);
        Text("‹",34,y,54,50,26,Muted,true);
        Text("大肥鱼的声音",81,y+1,135,50,17,Ink,true);
        Box(238,y+11,87,30,v.enabled?"D5F2ED":"E4EAF3",14);
        Text(v.enabled?"语音 · 开":"语音 · 关",238,y+11,87,30,13,v.enabled?"14766F":Muted,true);
        Text("×",331,y,49,50,19,Ink,true);
        int[] values={v.volume,v.speed,v.pitch,v.formant,v.chirp,v.gap};
        for(int i=0;i<6;i++){
            float t=y+68+i*37;
            float x=137+152*Mathf.InverseLerp(voiceMin[i],voiceMax[i],values[i]);
            Text(voiceLabels[i],52,t-17,77,34,13,Ink,true,TextAnchor.MiddleLeft);
            Box(137,t-3,152,6,"DCE8F6",3);
            Box(137,t-3,Mathf.Max(.2f,x-137),6,"6996E1",3);
            Dot(x,t,slider==i?21:17,"426BC1");Dot(x,t,10,"FFFFFF");
            string label=i==2?v.pitch.ToString("+0;-0;0")+" 半音":i==4?(v.chirp*.1f).ToString("0.0")+" 半音":i==5?v.gap+" ms":values[i]+"%";
            Text(label,300,t-17,68,34,12,"46639A",true,TextAnchor.MiddleRight);
        }
        bool active=v.enabled&&!room.Life.muted&&v.volume>0;
        Box(48,y+278,324,36,"EAF4FF",12);
        Text(room.Life.muted?"总音效已关闭，请在设置中开启":!active?"语音已静音，字幕直接显示":room.IsReading(room.PreviewLine)?room.Caption(room.PreviewLine):"闲聊与房间互动配音，认真模式静音",49,y+278,322,36,12,Ink);
        Box(48,y+324,120,41,"E5EDFC",15);
        Text("恢复默认",48,y+324,120,41,14,Ink,true);
        Box(179,y+324,193,41,active?"4168C5":"AAB9CF",15);
        Text(room.IsReading(room.PreviewLine)?"停止试听":"试听一下",179,y+324,193,41,14,"FFFFFF",true);
    }
}
