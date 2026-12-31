using System;
using System.Collections.Generic;
using UnityEngine;

// Coordinates use a 320 x 180 sheet, origin at top left. Raster storage is bottom up.
public sealed class SketchPad
{
    public const int W=480,H=270;
    public static readonly string[] Colors={"FFFFFF","30395B","EE5778","F49A31","29B9D6","28AA81","4168DE","9362DC","FFC941","A36951","F18BB9","72BF47"};
    public Texture2D ShapeIcons()
    {
        var atlas=new Texture2D(W,H,TextureFormat.RGBA32,false);
        var pad=new SketchPad();
        for(int i=0;i<16;i++){
            var c=new Vector2(40+80*(i%4),22.5f+45*(i/4));
            var radius=new Vector2(i==13?24:16,i==13?11:15);
            pad.Stamp(i,c-radius,c+radius,1,2);
        }
        pad.palette[0]=new Color32(0,0,0,0);
        pad.Upload(atlas);
        atlas.Apply(false,true);
        return atlas;
    }
    public readonly byte[] Pixels=new byte[W*H];
    readonly int[] queue=new int[W*H];
    readonly List<byte[]> history=new List<byte[]>();
    readonly Color32[] rgba=new Color32[W*H],palette=new Color32[Colors.Length];
    public bool Dirty=true;
    bool scanned,marked;
    public bool HasMarks{
        get{
            if(!scanned){marked=Array.FindIndex(Pixels,p=>p!=0)>=0;scanned=true;}
            return marked;
        }
    }
    public SketchPad()
    {
        for(int i=0;i<Colors.Length;i++){
            ColorUtility.TryParseHtmlString("#"+Colors[i],out var c);
            palette[i]=c;
        }
    }
    public void Upload(Texture2D image)
    {
        if(!Dirty)return;
        for(int i=0;i<Pixels.Length;i++)rgba[i]=palette[Pixels[i]];
        image.SetPixels32(rgba);image.Apply(false);Dirty=false;
    }
    public void Save()
    {
        if(history.Count==12)history.RemoveAt(0);
        history.Add((byte[])Pixels.Clone());
    }
    public void Undo(bool preview=false)
    {
        int last=history.Count-1;
        if(last<0)return;
        Array.Copy(history[last],Pixels,Pixels.Length);Dirty=true;scanned=false;
        if(!preview)history.RemoveAt(last);
    }
    public void Clear(bool reset=false)
    {
        if(reset)history.Clear();else Save();
        Array.Clear(Pixels,0,Pixels.Length);Dirty=true;scanned=true;marked=false;
    }
    static int X(float x)=>Mathf.Clamp(Mathf.RoundToInt(x*1.5f),0,W-1);
    static int Y(float y)=>H-1-Mathf.Clamp(Mathf.RoundToInt(y*1.5f),0,H-1);
    public void Fill(Vector2 point,byte ink)
    {
        int start=Y(point.y)*W+X(point.x);
        byte target=Pixels[start];
        if(ink==target)return;
        int count=0;
        void Visit(int i){
            if(Pixels[i]!=target)return;
            Pixels[i]=ink;queue[count++]=i;
        }
        Visit(start);
        for(int n=0;n<count;n++){
            int i=queue[n];
            if(i%W>0)Visit(i-1);
            if(i%W<W-1)Visit(i+1);
            if(i>=W)Visit(i-W);
            if(i<Pixels.Length-W)Visit(i+W);
        }
        Dirty=true;scanned=false;
    }
    public void Line(Vector2 a,Vector2 b,byte ink,int radius)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude*1.5f));
        for(int i=0;i<=steps;i++){
            var p=Vector2.Lerp(a,b,i/(float)steps);
            int x=X(p.x),y=Y(p.y);
            for(int j=-radius;j<=radius;j++)for(int k=-radius;k<=radius;k++){
                if((uint)(x+j)<W&&(uint)(y+k)<H&&j*j+k*k<=radius*radius)Pixels[(y+k)*W+x+j]=ink;
            }
        }
        Dirty=true;scanned=false;
    }
    public static Vector2[] Oval(Vector2 center,Vector2 r,int sides=48,float inset=1)
    {
        var path=new Vector2[sides+1];
        for(int i=0;i<=sides;i++){
            float a=2*Mathf.PI*i/sides;
            path[i]=center+Vector2.Scale(r,new Vector2(Mathf.Sin(a),-Mathf.Cos(a)))*(i%2==0?1:inset);
        }
        return path;
    }
    public void Stamp(int shape,Vector2 a,Vector2 b,byte ink,int radius)
    {
        if((a-b).sqrMagnitude<16){b=a+new Vector2(22,19);a-=new Vector2(22,19);}
        var c=(a+b)/2;
        var r=new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y))/2;
        if(shape==0){Line(a,b,ink,radius);return;}
        Vector2[] path;
        if(shape==2||shape==13){
            if(shape==2)r.x=r.y=Mathf.Min(r.x,r.y);
            var d=new Vector2(r.x,-r.y);
            path=new[]{c-r,c+d,c+r,c-d,c-r};
        }else if(shape>=6&&shape<=9){
            Vector2 dir=shape==6?Vector2.right:shape==7?Vector2.left:shape==8?Vector2.down:Vector2.up;
            Vector2 tip=c+Vector2.Scale(dir,r),wing=Vector2.Scale(new Vector2(dir.y,dir.x),r);
            path=new[]{2*c-tip,tip,c+(tip-c)*.27f+wing,tip,c+(tip-c)*.27f-wing};
        }else if(shape==10||shape==12){
            path=new Vector2[49];
            for(int i=0;i<=48;i++){
                float t=i*Mathf.PI/24;
                var point=shape==10?new Vector2(Mathf.Pow(Mathf.Sin(t),3),(-13*Mathf.Cos(t)+5*Mathf.Cos(2*t)+2*Mathf.Cos(3*t)+Mathf.Cos(4*t))/17)
                                   :new Vector2(i/24f-1,Mathf.Sin(t));
                path[i]=c+Vector2.Scale(r,point);
            }
        }else if(shape==15){
            path=Oval(c,r);
            for(int i=-1;i<=1;i++){var p=c+Vector2.right*i*r.x*.45f;Line(p,p,ink,radius+1);}
            Line(c+new Vector2(-r.x*.5f,r.y*.85f),c+new Vector2(-r.x*.65f,r.y*1.3f),ink,radius);
        }else path=Oval(c,r,shape==3?3:shape==4?4:shape==5?10:shape==11?6:shape==14?8:48,shape==5||shape==14?.42f:1);
        for(int i=1;i<path.Length;i++)Line(path[i-1],path[i],ink,radius);
    }

    // Arc length, independent of how densely an SVG curve was sampled.
    readonly struct Timing
    {
        public readonly float length,duration,pause,skew;
        public Timing(float length,float duration,float pause,float skew)
        {
            this.length=length;this.duration=duration;this.pause=pause;this.skew=skew;
        }
    }
    readonly List<Timing> timings=new List<Timing>();
    System.Random pen;
    float seconds,progress,totalTime,rate;
    Vector2 liftFrom;
    public bool Lifted=>stroke<timings.Count&&seconds<timings[stroke].pause;
    public void BeginDrawing(int seed)
    {
        Restart();
        pen=new System.Random(seed);
    }
    void Plan(List<SketchWord.Stroke> strokes,bool live)
    {
        // Draw randomness once on arrival. Frame rate and later packets cannot change a stroke.
        for(int index=timings.Count;index<strokes.Count;index++){
            var path=strokes[index].Points;
            float length=0;
            for(int i=1;i<path.Length;i++)length+=Mathf.Max(.01f,Vector2.Distance(path[i-1],path[i]));
            float factor=.82f+.36f*(float)pen.NextDouble();
            float duration=(.105f+length/115f+Mathf.Sqrt(length)*.016f)*factor;
            float gap=index==0?0:Vector2.Distance(path[0],strokes[index-1].Points[strokes[index-1].Points.Length-1]);
            float pause=index==0?0:.055f+.095f*(float)pen.NextDouble()+Mathf.Min(.16f,gap*.001f);
            timings.Add(new Timing(length,duration,pause,(float)pen.NextDouble()*.52f-.26f));
            totalTime+=duration+pause;
        }
        rate=live?Mathf.Max(1,totalTime/32):totalTime/Mathf.Clamp(totalTime*1.35f,14,32);
    }
    public void Animate(List<SketchWord.Stroke> strokes,float dt,float elapsed,bool live)
    {
        if(timings.Count<strokes.Count)Plan(strokes,live);
        if(!Drawing(strokes))return;
        // Aim to finish a late batch by second 52, leaving time for a final guess.
        float remaining=totalTime-progress;
        float pace=Mathf.Max(rate,remaining/Mathf.Max(.1f,52-elapsed+dt));
        float budget=dt*pace;
        while(budget>0&&Drawing(strokes)){
            var part=timings[stroke];
            float end=part.pause+part.duration;
            float step=Mathf.Min(end-seconds,budget);
            float previous=seconds;
            seconds+=step;budget-=step;progress+=step;
            if(seconds<part.pause){
                float u=seconds/part.pause;
                Tip=Vector2.Lerp(liftFrom,strokes[stroke].Points[0],Mathf.SmoothStep(0,1,u));
                Tip+=Vector2.down*(5*Mathf.Sin(Mathf.PI*u));
                break;
            }
            float Ease(float time){
                float t=Mathf.Clamp01((time-part.pause)/part.duration);
                t+=part.skew*t*(1-t);
                return t*t*(3-2*t);
            }
            bool finish=seconds>=end;
            float distance=finish?float.MaxValue:(Ease(seconds)-Ease(previous))*part.length;
            int current=stroke;
            AdvanceTo(strokes,distance,current+1);
            if(current==stroke)break;
            liftFrom=Tip;seconds=0;
        }
    }
    int stroke,segment=1;
    float fraction;
    public Vector2 Tip {get;private set;}
    public bool Drawing(SketchWord word)=>Drawing(word.Art);
    public bool Drawing(List<SketchWord.Stroke> strokes)=>stroke<strokes.Count;
    public void Restart(){
        Clear(true);stroke=0;segment=1;fraction=0;
        timings.Clear();seconds=progress=totalTime=0;Tip=Vector2.zero;
    }
    public void Advance(SketchWord word,float distance)=>Advance(word.Art,distance);
    public void Advance(List<SketchWord.Stroke> strokes,float distance)=>AdvanceTo(strokes,distance,strokes.Count);
    void AdvanceTo(List<SketchWord.Stroke> strokes,float distance,int limit)
    {
        while(distance>0&&stroke<limit){
            var part=strokes[stroke];
            var a=part.Points[segment-1];var b=part.Points[segment];
            float length=Mathf.Max(.01f,Vector2.Distance(a,b));
            float next=Mathf.Min(1,fraction+distance/length);
            Tip=Vector2.Lerp(a,b,next);
            Line(Vector2.Lerp(a,b,fraction),Tip,part.Ink,3);
            distance-=(next-fraction)*length;fraction=next;
            if(next<1)break;
            fraction=0;
            if(++segment==part.Points.Length){segment=1;stroke++;}
        }
    }
    // Local fallback compares occupancy in a translation/scale-normalized grid.
    public bool[] Signature()
    {
        int left=W,right=-1,low=H,high=-1;
        for(int i=0;i<Pixels.Length;i++)if(Pixels[i]!=0){
            int x=i%W,y=i/W;
            left=Math.Min(x,left);right=Math.Max(x,right);low=Math.Min(low,y);high=Math.Max(high,y);
        }
        if(right-left<8||high-low<8)return null;
        var mask=new bool[16*12];
        for(int y=low;y<=high;y++)for(int x=left;x<=right;x++)
            if(Pixels[y*W+x]!=0)mask[(y-low)*12/(high-low+1)*16+(x-left)*16/(right-left+1)]=true;
        return mask;
    }
    static readonly Dictionary<SketchWord,bool[]> references=new Dictionary<SketchWord,bool[]>();
    internal static bool Cached(SketchWord word)=>references.ContainsKey(word);
    internal bool[] Cache(SketchWord word)
    {
        Restart();Advance(word,float.MaxValue);
        return references[word]=Signature();
    }
    public string Closest(int group,HashSet<string> skipped)
    {
        var sample=Signature();
        if(sample==null)return null;
        float best=.24f;
        string guess=null;
        SketchPad temp=null;
        foreach(var word in SketchWord.All){
            if(word.Group!=group||skipped.Contains(word.Name))continue;
            if(!references.TryGetValue(word,out var mask)){
                if(temp==null)temp=new SketchPad();
                mask=temp.Cache(word);
            }
            int both=0,total=0;
            for(int i=0;i<sample.Length;i++){
                if(sample[i]||mask[i])total++;
                if(sample[i]&&mask[i])both++;
            }
            float score=both/(float)total;
            if(score>best){best=score;guess=word.Name;}
        }
        return guess;
    }
}
