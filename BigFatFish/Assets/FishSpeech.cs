using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// C# port of hakihakii/bibibobo (7ad9caf), fish preset.
// Copyright (c) 2026 hakihakii (Lumoswitch). MIT, see StreamingAssets/bibibobo-LICENSE.txt.
[Serializable]
public sealed class VoiceSettings
{
    public bool enabled=true;
    public int volume=55,pitch=0,speed=100,formant=125,chirp=15,gap=220;
    public void Clamp(){
        volume=Mathf.Clamp(volume,0,100);pitch=Mathf.Clamp(pitch,-12,7);
        speed=Mathf.Clamp(speed,60,180);formant=Mathf.Clamp(formant,75,165);
        chirp=Mathf.Clamp(chirp,0,40);gap=Mathf.Clamp(gap,100,500);
    }
}

internal sealed class FishSpeech
{
    internal const int Rate=44100;
    static readonly int[] scale={76,79,81,83,84};
    static readonly int[,] vowels={{800,1200},{400,2200},{350,800},{600,1700},{300,2600}};
    static readonly Regex token=new Regex(@"[A-Za-z0-9_]+(?:[./][A-Za-z0-9_]+)*|[\u3400-\u9fff]");
    static readonly Regex stop=new Regex(@"[？?！!。.…，,、；;\n]+");
    // Keep source offsets intact. Fenced blocks, images, URLs and math appear atomically.
    static readonly Regex skip=new Regex(@"```[\s\S]*?(?:```|\z)|<svg\b[\s\S]*?(?:</svg\s*>|\z)|`[^`\n]+`|\$\$[\s\S]*?\$\$|\$[^$\n]+\$|\\\[[\s\S]*?\\\]|\\\(.+?\\\)|https?://[^\s)]+");
    internal struct Note {
        public int sample,end,duration,vowel,midi,glide;
    }
    internal readonly List<Note> notes=new List<Note>();
    internal readonly string source;
    readonly VoiceSettings config;
    internal int length;
    internal FishSpeech(string text,VoiceSettings settings){
        source=text;config=settings;
        string plain=skip.Replace(text,m=>new string(' ',m.Length));
        double step=13.0/config.speed,at=.02;
        var tokens=token.Matches(plain);
        for(int i=0;i<tokens.Count;){
            int first=i;
            var punctuation=stop.Match(plain,tokens[first].Index+tokens[first].Length);
            int boundary=punctuation.Success?punctuation.Index:plain.Length;
            while(i<tokens.Count&&tokens[i].Index<boundary)i++;
            string tail=punctuation.Value;
            bool ask=tail.EndsWith("？")||tail.EndsWith("?");
            bool shout=tail.Contains("!")||tail.Contains("！");
            bool sad=tail.EndsWith("…")||tail.EndsWith("...");
            for(int j=first;j<i;j++){
                var word=tokens[j];
                int hash=7;
                foreach(char c in word.Value)hash=(hash*31+c)%9973;
                bool last=j==i-1;
                int end=word.Index+word.Length;
                // Attach adjacent punctuation to the syllable that precedes it.
                if(last&&punctuation.Success&&end==boundary)end+=punctuation.Length;
                notes.Add(new Note{
                    sample=(int)(at*Rate),end=end,vowel=hash%5,
                    midi=scale[hash%5]+config.pitch+(shout?3:0)-(sad?3:0),
                    duration=(int)((Math.Min(.13,step*.8)+(last&&(ask||shout||sad)?.1:0))*Rate),
                    glide=last?(ask?5:sad?-4:0):0
                });
                at+=step;
            }
            at+=config.gap/1000.0;
        }
        if(notes.Count>0){var n=notes[notes.Count-1];length=n.sample+n.duration+1;}
    }
    struct Band {
        double lp,bp,frequency,damping;
        public Band(double hz,double q){
            lp=bp=0;frequency=2*Math.Sin(Math.PI*Math.Min(hz,Rate/6.0)/Rate);damping=1/q;
        }
        public double Filter(double s){
            bp+=frequency*(s-lp-bp*damping);lp+=frequency*bp;return bp;
        }
    }
    float[] Tone(Note n){
        var a=new Band(vowels[n.vowel,0]*config.formant*.01,4);
        var b=new Band(vowels[n.vowel,1]*config.formant*.01,5);
        double phase=0,duration=(double)n.duration/Rate;
        var samples=new float[n.duration];
        for(int i=0;i<samples.Length;i++){
            double t=(double)i/Rate;
            double midi=n.midi+n.glide*t/duration+.1*config.chirp*Math.Exp(-30*t);
            double dt=440*Math.Pow(2,(midi-69)/12)*(1+.012*Math.Sin(12*Math.PI*t))/Rate;
            phase+=dt;if(phase>=1)phase-=1;
            double s=2*phase-1;
            if(phase<dt){double v=phase/dt;s-=(2-v)*v-1;}
            else if(phase>1-dt){double v=(phase-1)/dt;s-=v*v+2*v+1;}
            double env=Math.Min(1,t*200)*Math.Min(1,(duration-t)*40);
            samples[i]=(float)Math.Tanh((a.Filter(s)+.7*b.Filter(s))*env*.16*2.4);
        }
        return samples;
    }
    // Render bounded runs so a long reply never allocates minutes of uncompressed audio.
    readonly Dictionary<(int,int,int,int),float[]> tones=new Dictionary<(int,int,int,int),float[]>();
    internal float[] Render(int first,int until,int start,int finish){
        var data=new float[finish-start];
        for(int i=first;i<until;i++){
            Note n=notes[i];
            var id=(n.midi,n.vowel,n.duration,n.glide);
            if(!tones.TryGetValue(id,out var voice))tones[id]=voice=Tone(n);
            Array.Copy(voice,0,data,n.sample-start,Math.Min(voice.Length,finish-n.sample));
        }
        return data;
    }
}
