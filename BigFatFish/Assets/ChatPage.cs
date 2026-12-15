using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public sealed partial class PetHud
{
    sealed class Page
    {
        public float width,height;
        public List<Action<float,float,float>> lines=new List<Action<float,float,float>>();
        public List<Texture2D> pictures=new List<Texture2D>();
        public void Dispose(){foreach(var t in pictures)if(t)UnityEngine.Object.Destroy(t);}
    }
    readonly Dictionary<string,Page> pages=new Dictionary<string,Page>();
    readonly HashSet<string> visiblePages=new HashSet<string>();
    float pageUnit;
    GUIStyle type;
    void EvictPages()
    {
        var stale=new List<string>();
        foreach(var item in pages)if(!visiblePages.Contains(item.Key)){
            item.Value.Dispose();stale.Add(item.Key);
        }
        foreach(string key in stale)pages.Remove(key);
    }
    float Width(string s,float size,FontStyle face=FontStyle.Normal)
    {
        if(type==null)type=new GUIStyle(GUI.skin.label){font=font,wordWrap=false,richText=false,padding=new RectOffset(),alignment=TextAnchor.MiddleLeft};
        type.fontStyle=face;type.fontSize=Mathf.RoundToInt(size*unit);
        return type.CalcSize(new GUIContent(s)).x/unit;
    }
    void Label(string s,float x,float y,float w,float h,float size,string color,FontStyle face=FontStyle.Normal)
    {
        type.fontStyle=face;type.fontSize=Mathf.Max(6,Mathf.RoundToInt(size*unit));
        type.normal.textColor=C(color);GUI.Label(R(x,y,w+2,h),s,type);
    }
    static readonly Regex blocks=new Regex(@"~~~[^\n]*\n[\s\S]*?~~~|<svg\b[\s\S]*?</svg\s*>|\\\[[\s\S]*?\\\]|\$\$[\s\S]*?\$\$");
    static readonly Regex spans=new Regex(@"\\\(.+?\\\)|\$[^$\n]+\$|\*\*.+?\*\*|__.+?__|~~.+?~~|[*][^*]+[*]|`[^`]+`|!?\[[^\]]+\]\([^)]+\)");
    Page LayoutReply(string message)
    {
        visiblePages.Add(message);
        if(pages.TryGetValue(message,out var cached))return cached;
        var p=new Page();
        pages.Add(message,p);
        const float max=270;
        float y=0;
        void Row(float w,float h,Action<float,float> draw){
            float start=y;
            p.lines.Add((x,top,clip)=>{float t=top+start;if(t+h>0&&t<clip)draw(x,t);});
            p.width=Mathf.Max(p.width,w);y+=h;
        }
        void Paragraph(string s,float size=14,bool bold=false,string color=Ink,bool quote=false,bool code=false)
        {
            float indent=quote||code?9:0;
            float x=indent,above=size*.73f,below=above;
            var line=new List<Action<float,float>>();
            void Flush(){
                var runs=line;float axis=above;
                float h=above+below;
                Row(quote||code?max:x,h,(left,t)=>{
                    if(quote||code)Box(left,t,max,h+.3f,code?"E9F0FA":"F0F6FC");
                    if(quote)Box(left,t,2.5f,h+.3f,"76A2E4");
                    foreach(var run in runs)run(left,t+axis);
                });
                x=indent;above=below=size*.73f;line=new List<Action<float,float>>();
            }
            void Literal(string value,FontStyle face,string ink,bool strike=false,bool chip=false){
                int i=0;
                while(i<value.Length){
                    int n=Math.Min(value.Length-i,64);
                    int lo=0,hi=n;
                    while(lo<hi){
                        int m=(lo+hi+1)/2;
                        if(Width(value.Substring(i,m),size,face)<=max-indent-x)lo=m;else hi=m-1;
                    }
                    if(lo==0&&x>indent){Flush();continue;}
                    n=Math.Max(1,lo);
                    if(i+n<value.Length&&char.IsHighSurrogate(value[i+n-1]))n++;
                    string run=value.Substring(i,n);
                    float w=Width(run,size,face),offset=x;
                    line.Add((left,cy)=>{
                        if(chip)Box(left+offset,cy-size*.65f,w,size*1.3f,"E0EBFA",3);
                        Label(run,left+offset,cy-size*.8f,w,size*1.6f,size,ink,face);
                        if(strike)Box(left+offset,cy,w,1,ink);
                    });
                    x+=w;i+=n;
                    if(i<value.Length)Flush();
                }
            }
            void Formula(string formula,bool display){
                if(formula.Length>700){Literal(formula,FontStyle.Normal,color);return;}
                ChatMath.Box b;
                try{b=new ChatMath(formula,(v,z)=>Width(v,z)).Layout(display?17:14);}
                catch(FormatException){Literal(formula,FontStyle.Normal,color);return;}
                if(b.width<=0)return;
                if(x>indent&&x+b.width>max-indent)Flush();
                float scale=Mathf.Min(1,(max-indent*2)/b.width);
                if(scale<.58f){
                    int split=formula.LastIndexOf('=',formula.Length/2);
                    if(split<1)split=formula.IndexOf('=',1);
                    if(split>0&&split<formula.Length-1&&!formula.Contains("{")){
                        Formula(formula.Substring(0,split),display);Flush();Formula(formula.Substring(split),display);return;
                    }
                    Literal(formula,FontStyle.Normal,color);return;
                }
                float offset=display?(max-b.width*scale)/2:x;
                above=Mathf.Max(above,b.above*scale+2);below=Mathf.Max(below,b.below*scale+2);
                line.Add((left,cy)=>{
                    foreach(var g in b.glyphs){
                        float a=left+offset+g.x*scale,t=cy+g.y*scale,z=g.size*scale;
                        if(g.text==null)Box(a,t,g.w*scale,1,"294D91");
                        else Label(g.text,a,t-z*.8f,g.w*scale,z*1.6f,z,"294D91");
                    }
                });
                x=display?max:x+b.width*scale;
            }
            var basis=bold?FontStyle.Bold:FontStyle.Normal;
            if(code)Literal(s,basis,color);
            else if(s.StartsWith("\\[")&&s.EndsWith("\\]"))Formula(s.Substring(2,s.Length-4).Trim(),true);
            else{
                int last=0;
                foreach(Match m in spans.Matches(s)){
                    Literal(s.Substring(last,m.Index-last),basis,color);
                    var t=m.Value;
                    if(t.StartsWith("\\("))Formula(t.Substring(2,t.Length-4),false);
                    else if(t[0]=='$')Formula(t.Substring(1,t.Length-2),false);
                    else if(t[0]=='['||t[0]=='!')Literal(t.Substring(t.IndexOf('[')+1,t.IndexOf(']')-t.IndexOf('[')-1),basis,"356DCA");
                    else if(t[0]=='`')Literal(t.Substring(1,t.Length-2),basis,"265193",false,true);
                    else if(t.StartsWith("~~"))Literal(t.Substring(2,t.Length-4),basis,Muted,true);
                    else if(t.StartsWith("**")||t.StartsWith("__"))Literal(t.Substring(2,t.Length-4),FontStyle.Bold,color);
                    else Literal(t.Substring(1,t.Length-2),FontStyle.Italic,color);
                    last=m.Index+m.Length;
                }
                Literal(s.Substring(last),basis,color);
            }
            Flush();
        }
        void Body(string body){
            string[] lines=body.Trim('\n').Split('\n');
            for(int i=0;i<lines.Length;i++){
                string t=lines[i].Trim();
                if(t.Length==0){y+=5;continue;}
                if(i+1<lines.Length&&t.Contains("|")&&Regex.IsMatch(lines[i+1],@"^\s*\|?[\s|:-]*-{2,}[\s|:-]*$")){
                    bool first=true;
                    while(i<lines.Length&&lines[i].Contains("|")){
                        var cells=lines[i].Trim().Trim('|').Split('|');
                        bool title=first;float col=max/cells.Length;
                        float height=24;
                        if(wrap==null)wrap=new GUIStyle(GUI.skin.label){font=font,wordWrap=true,richText=false,padding=new RectOffset()};
                        wrap.fontSize=Mathf.RoundToInt(12*unit);
                        for(int j=0;j<cells.Length;j++){
                            cells[j]=cells[j].Trim().Replace("**","");
                            height=Mathf.Max(height,wrap.CalcHeight(new GUIContent(cells[j]),Mathf.Max(1,col-8)*unit)/unit+8);
                        }
                        Row(max,height,(left,t0)=>{
                            Box(left,t0,max,height,title?"DCEAFF":"F2F7FC");
                            for(int j=0;j<cells.Length;j++){
                                wrap.fontSize=Mathf.RoundToInt(12*unit);wrap.normal.textColor=C(Ink);
                                GUI.Label(R(left+col*j+4,t0+4,col-8,height),cells[j],wrap);
                                Box(left+col*j,t0,1,height,"FFFFFF");
                            }
                        });
                        i+=first?2:1;first=false;y++;
                    }
                    i--;continue;
                }
                if(Regex.IsMatch(t,@"^(-{3,}|\*{3,}|_{3,})$")){
                    Row(max,10,(left,t0)=>Box(left,t0+5,max,1,"C9D9EE"));continue;
                }
                int level=t.Length-t.TrimStart('#').Length;
                if(level>0&&level<=6)Paragraph(t.Substring(level).Trim(),Mathf.Max(15,20-level),true,"2755A4");
                else if(t.StartsWith(">"))Paragraph(t.TrimStart('>',' '),13,false,"536B92",true);
                else Paragraph(Regex.Replace(t,@"^[-*+]\s+","•  "));
                y+=2;
            }
        }
        string raw=message.Replace("\r","").Replace("```","~~~");
        int end=0;
        foreach(Match m in blocks.Matches(raw)){
            if(m.Index>end)Body(raw.Substring(end,m.Index-end));
            string part=m.Value;
            if(part.StartsWith("~~~")){
                int next=part.IndexOf('\n');
                part=part.Substring(next+1,part.Length-next-4).TrimEnd();
            }
            if(part.TrimStart().StartsWith("<svg")){
                var tex=p.pictures.Count<3?ChatSketch.Render(part.Trim()):null;
                if(tex){
                    p.pictures.Add(tex);
                    float w=Mathf.Min(max,260f*tex.width/tex.height),h=w*tex.height/tex.width;
                    Row(max,h+10,(left,t)=>GUI.DrawTexture(R(left+(max-w)/2,t+5,w,h),tex));
                }else Paragraph("图形无法显示，可复制回复查看源码。",12,false,Muted);
            }else if(m.Value.StartsWith("~~~")){
                foreach(string code in part.Split('\n'))Paragraph(code,12,false,"265193",false,true);
            }else Paragraph("\\["+part.Substring(2,part.Length-4)+"\\]");
            y+=4;end=m.Index+m.Length;
        }
        if(end<raw.Length)Body(raw.Substring(end));
        p.height=y;
        return p;
    }
}
