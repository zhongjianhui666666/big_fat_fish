using System;
using System.Threading;

// Pure sample rendering runs off the Unity thread. No network, microphone or Unity objects.
internal static class RagAudio
{
    internal const int Rate=22050;
    const int Width=Rate*2;

    internal static float[] Strike(int variant)
    {
        double hz=variant==0?1760:variant==1?980:variant==2?1320:2349;
        var data=new float[5292];
        var random=new Random(319);
        double previous=0;
        for(int i=0;i<data.Length;i++){
            double t=i/44100.0,phase=2*Math.PI*t*hz;
            double noise=random.NextDouble()-.5;
            double click=(noise-previous)*.31*Math.Exp(-520*t);
            previous=noise;
            double body=.22*Math.Sin(phase*.48+2*(1-Math.Exp(-700*t)))*Math.Exp(-155*t);
            double ring=(Math.Sin(phase)+.36*Math.Sin(phase*1.503))*Math.Exp(-t*(variant==1?93:46));
            data[i]=(float)((click+body+.155*ring)*Math.Min(1,i/10.0)*Math.Min(1,(data.Length-i)/160.0));
        }
        return data;
    }

    internal static float[] Render(RagScore score,byte[] bank,VoiceSettings settings,CancellationToken stop)
    {
        var data=new float[(int)(Rate*score.Duration)];
        if(bank.Length!=21*Width*2)throw new ArgumentException("Piano bank");
        int shift=settings.pitch;
        foreach(var n in score.Piano){
            stop.ThrowIfCancellationRequested();
            int pitch=n.pitch+shift;
            int key=Math.Min(20,Math.Max(0,(pitch-30+1)/3));
            double speed=Math.Pow(2,(pitch-30-key*3)/12.0);
            int at=(int)(score.At(n.tick)*Rate);
            int length=(int)(n.length*score.Step*Rate);
            // A short damper for pizzicato and rapid runs keeps adjacent attacks distinct.
            double decay=score.Articulation;
            if(decay>0&&decay<.1&&n.length<=2)length=(int)(length*.72);
            int release=(int)(Rate*(decay>0?decay:n.hand==1?.24:.18));
            int count=Math.Min(data.Length-at,Math.Min(length+release,(int)((Width-1)/speed)));
            float gain=(n.hand==1?.119f:.106f)*(n.tick%4==0?1.1f:n.tick%2==0?1:.89f)/32768;
            for(int j=0;j<count;j++){
                double pos=j*speed;
                int p=(key*Width+(int)pos)*2;
                int a=(short)(bank[p]|bank[p+1]<<8),b=(short)(bank[p+2]|bank[p+3]<<8);
                float value=a+(b-a)*(float)(pos-(int)pos);
                float fade=j<length?1:1-(j-length)/(float)release;
                data[at+j]+=value*gain*fade*fade*Math.Min(1,(count-j)/120f);
            }
        }
        // Feed a tuned sequence into the same formant synthesizer as the dialogue voice.
        if(settings.enabled&&settings.volume>0){
            var singer=new FishSpeech("",settings);
            for(int i=0;i<score.Melody.Count;i++){
                stop.ThrowIfCancellationRequested();
                var n=score.Melody[i];
                int at=(int)(score.At(n.tick)*Rate);
                int length=(int)(score.SungTicks(i)*score.Step*Rate*.89);
                int midi=n.pitch;
                while(midi<58)midi+=12;
                while(midi>90)midi-=12;
                singer.notes.Clear();
                singer.notes.Add(new FishSpeech.Note{midi=midi+shift,duration=length*2,vowel=RagScore.Vowel(i)});
                float[] samples=singer.Render(0,1,0,length*2);
                for(int j=0;j<length&&at+j<data.Length;j++){
                    float v=(samples[j*2]+samples[j*2+1])*.5f;
                    data[at+j]+=v*.0041f*settings.volume;
                }
            }
        }
        // Four soft count-in clicks, then a short room reflection and a peak limiter.
        for(int k=1;k<=4;k++){
            int start=(int)((RagScore.Lead-k*score.Step*2)*Rate);
            for(int i=0;i<1000;i++)data[start+i]+=(float)(.12*Math.Sin(i*(k==4?.39:.28))*Math.Exp(-i/185.0));
        }
        float peak=.001f;
        for(int j=0;j<data.Length;j++){
            if(j>=1751)data[j]+=.086f*data[j-1751];
            peak=Math.Max(peak,Math.Abs(data[j]));
        }
        float scale=Math.Min(1.6f,.92f/peak);
        for(int i=0;i<data.Length;i++)data[i]*=scale;
        return data;
    }
}
