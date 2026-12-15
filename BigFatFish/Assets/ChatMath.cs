using System;
using System.Collections.Generic;
using UnityEngine;

// A small TeX layout engine. Coordinates are relative to the math axis.
internal sealed class ChatMath
{
    internal struct Glyph { public string text; public float x,y,w,size; }
    internal sealed class Box
    {
        public readonly List<Glyph> glyphs=new List<Glyph>();
        public float width,above,below;
        public void Put(Box b,float x,float y)
        {
            foreach(var g in b.glyphs)Add(g.text,g.x+x,g.y+y,g.w,g.size);
        }
        public void Add(string text,float x,float y,float w,float size)
        {
            glyphs.Add(new Glyph{text=text,x=x,y=y,w=w,size=size});
            width=Mathf.Max(width,x+w);
            above=Mathf.Max(above,size*.62f-y);
            below=Mathf.Max(below,size*.62f+y);
        }
    }
    static readonly Dictionary<string,string> symbols=new Dictionary<string,string>{
        {"times","×"},{"div","÷"},{"cdot","·"},{"pm","±"},{"le","≤"},{"ge","≥"},{"leq","≤"},{"geq","≥"},
        {"ne","≠"},{"neq","≠"},{"approx","≈"},{"infty","∞"},{"sum","∑"},{"prod","∏"},{"int","∫"},
        {"alpha","α"},{"beta","β"},{"gamma","γ"},{"delta","δ"},{"Delta","Δ"},{"epsilon","ε"},{"theta","θ"},
        {"lambda","λ"},{"mu","μ"},{"sigma","σ"},{"omega","ω"},{"phi","φ"},{"pi","π"},{"rho","ρ"},
        {"to","→"},{"rightarrow","→"},{"Rightarrow","⇒"},{"in","∈"},{"forall","∀"},{"exists","∃"},
        {"partial","∂"},{"nabla","∇"},{"circ","°"},{"ldots","…"},{"cdots","⋯"},{"angle","∠"},
        {"because","∵"},{"therefore","∴"},{"perp","⊥"},{"triangle","△"},{"equiv","≡"},
        {"left",""},{"right",""},{"quad","  "},{"qquad","    "},{","," "},{"!",""},{";"," "}
    };
    readonly Func<string,float,float> measure;
    readonly string source;
    int at;
    public ChatMath(string s,Func<string,float,float> measure){source=s;this.measure=measure;}
    public Box Layout(float size)=>Parse(size,0,false);
    Box Parse(float size,int depth,bool single)
    {
        if(depth>16)throw new FormatException();
        var result=new Box();
        size=Mathf.Max(8,size);
        Box Arg(float s){
            while(at<source.Length&&char.IsWhiteSpace(source[at]))at++;
            return Parse(s,depth+1,true);
        }
        do{
            if(at>=source.Length)break;
            char c=source[at++];
            if(c=='}')break;
            float x=result.width;
            if(c=='{')result.Put(Parse(size,depth+1,false),x,0);
            else if(c=='^'||c=='_'){
                result.Put(Arg(size*.7f),x,c=='^'?-.43f*size:.37f*size);
            }else{
                string t=c.ToString();
                if(c=='\\'&&at<source.Length){
                    int start=at++;
                    if(char.IsLetter(source[start]))while(at<source.Length&&char.IsLetter(source[at]))at++;
                    string cmd=source.Substring(start,at-start);
                    if(cmd=="frac"||cmd=="dfrac"||cmd=="tfrac"){
                        var a=Arg(size*.87f);var b=Arg(size*.87f);
                        float w=Mathf.Max(a.width,b.width)+6;
                        result.Put(a,x+(w-a.width)/2,-a.below-2);
                        result.Add(null,x,0,w,1);
                        result.Put(b,x+(w-b.width)/2,b.above+2);
                        continue;
                    }
                    if(cmd=="sqrt"){
                        var b=Arg(size);
                        float s=Mathf.Max(size,b.above+b.below);
                        float w=measure("√",s);
                        result.Add("√",x,(b.below-b.above)*.5f,w,s);
                        result.Add(null,x+w-1,-b.above+1,b.width+3,1);
                        result.Put(b,x+w+1,0);
                        continue;
                    }
                    if(cmd=="text"||cmd=="mathrm"||cmd=="mathbf"||cmd=="mathit"||cmd=="operatorname"||cmd=="mathbb"){
                        result.Put(Arg(size),x,0);continue;
                    }
                    if(!symbols.TryGetValue(cmd,out t))t=cmd;
                }
                if(t.Length==0)continue;
                if(t=="-")t="−";
                if(t=="\n")t=" ";
                float gap="=+−×÷≈≤≥".Contains(t)?size*.12f:0;
                result.Add(t,x+gap,0,measure(t,size)+gap,size);
            }
        }while(!single);
        return result;
    }
}
