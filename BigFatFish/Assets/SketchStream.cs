using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.Networking;

public static partial class PetDialogue
{
    [Serializable] class DrawingRequest : Request { public bool stream=true; }
    public static string DrawingPayload(string topic,string word)
    {
        const string rules="你是大肥鱼，正和玩家玩你画我猜。直接输出一幅原创、可爱、有辨识度的简笔画 SVG。只输出 <svg viewBox=\"0 0 320 180\"> 到 </svg>，不用代码围栏或说明。"+
            "白纸，主体居中，留 10 像素边距。先勾大轮廓，再画特征细节，最后点缀。用 8 至 22 笔，每笔一个自闭合元素，按真实落笔顺序，每笔单独一行。"+
            "只用 path、line、circle、ellipse、rect、polyline、polygon。路径用 M L Q C Z 绝对坐标。每笔直接指定 stroke 为六位十六进制色，fill=\"none\"。"+
            "主线用 #30395B，搭配 #EE5778 #F49A31 #28AA81 #4168DE 等。禁止文字、数字标签、答案、背景、分组、变换、脚本、样式、引用和外链。成语画故事，人物画标志性物品或事件。";
        return JsonUtility.ToJson(new DrawingRequest{max_tokens=2100,messages=new[]{
            new Message{role="system",content=rules},new Message{role="user",content=topic+"，请画："+word}
        }});
    }
}

// SSE packets may split a UTF-8 character, a JSON event or an SVG element.
public sealed class SketchStream
{
    [Serializable] class Chunk { public Part[] choices=null; }
    [Serializable] class Part { public Delta delta=null; }
    [Serializable] class Delta { public string content=null; }
    readonly Decoder decoder=Encoding.UTF8.GetDecoder();
    readonly char[] chars=new char[4096];
    readonly StringBuilder line=new StringBuilder(),tag=new StringBuilder();
    readonly Queue<string> ready=new Queue<string>();
    int bytes,characters,tags;
    public readonly List<SketchWord.Stroke> Strokes=new List<SketchWord.Stroke>();
    public bool Waiting=>ready.Count!=0;
    public float Length {get;private set;}
    public bool Receive(byte[] data,int count)
    {
        if((bytes+=count)>1024*1024)return false;
        for(int start=0;start<count;){
            int size=Math.Min(chars.Length-1,count-start);
            int n=decoder.GetChars(data,start,size,chars,0,false);
            start+=size;
            for(int i=0;i<n;i++){
                if(chars[i]!='\n'){
                    if(line.Length>=32768)return false;
                    line.Append(chars[i]);continue;
                }
                string evt=line.ToString().Trim();line.Clear();
                if(!evt.StartsWith("data:",StringComparison.Ordinal))continue;
                string json=evt.Substring(5).Trim();
                if(json=="[DONE]"||json=="")continue;
                Chunk chunk;
                try{chunk=JsonUtility.FromJson<Chunk>(json);}catch(ArgumentException){return false;}
                if(chunk?.choices==null||chunk.choices.Length==0)continue;
                string text=chunk.choices[0]?.delta?.content;
                if(string.IsNullOrEmpty(text))continue;
                if((characters+=text.Length)>18000)return false;
                foreach(char c in text){
                    if(c=='<')tag.Clear();
                    if(tag.Length==0&&c!='<')continue;
                    if(tag.Length>1536)return false;
                    tag.Append(c);
                    if(c!='>')continue;
                    if(++tags>96)return false;
                    if(tag.Length>2&&tag[tag.Length-2]=='/')ready.Enqueue(tag.ToString());
                    tag.Clear();
                }
            }
        }
        return true;
    }

    // Parse at most one completed element per frame. Never pass the response document
    // to a renderer. Only independent geometry with bounded numeric attributes is imported.
    public void Pump()
    {
        if(!Waiting)return;
        string xml=ready.Dequeue();
        if(Strokes.Count>=64||Length>=6400||xml.Contains("<!")||xml.Contains("<?")||xml.Contains("&"))return;
        try{
            var doc=new XmlDocument{XmlResolver=null};
            doc.LoadXml(xml);
            var el=doc.DocumentElement;
            if(!" path line circle ellipse rect polygon polyline ".Contains(" "+el.Name+" "))return;
            foreach(XmlAttribute a in el.Attributes){
                if(a.Name=="stroke"||a.Name=="fill"){
                    if(!Regex.IsMatch(a.Value,@"^(none|#[0-9A-Fa-f]{3,8}|[A-Za-z]+)$"))return;
                    continue;
                }
                if(a.Name=="stroke-linecap"||a.Name=="stroke-linejoin"){
                    if(!Regex.IsMatch(a.Value,"^(round|square|butt|miter|bevel)$"))return;
                    continue;
                }
                if(!" x y width height x1 y1 x2 y2 cx cy rx ry r points d stroke-width ".Contains(" "+a.Name+" "))return;
                if(!Regex.IsMatch(a.Value,a.Name=="d"?@"^[MLHVQCSTZmlhvqcstz0-9., +\s-]+$":@"^[0-9., +\s-]+$"))return;
                if(Regex.IsMatch(a.Value,@"\d{5}"))return;
            }
            byte ink=Nearest(el.GetAttribute("stroke"));
            el.SetAttribute("fill","none");el.SetAttribute("stroke","#30395B");
            string svg="<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"320\" height=\"180\">"+el.OuterXml+"</svg>";
            var scene=SVGParser.ImportSVG(new StringReader(svg),96f).Scene;
            foreach(var node in VectorUtils.SceneNodes(scene.Root)){
                if(node.Shapes==null)continue;
                foreach(var shape in node.Shapes)foreach(var contour in shape.Contours)Append(contour,ink);
            }
        }catch(Exception){ /* A malformed stroke does not invalidate the others. */ }
    }
    static byte Nearest(string hex)
    {
        if(!ColorUtility.TryParseHtmlString(hex,out var c))return 1;
        float best=float.MaxValue;byte ink=1;
        for(byte i=1;i<SketchPad.Colors.Length;i++){
            ColorUtility.TryParseHtmlString("#"+SketchPad.Colors[i],out var b);
            float d=(new Vector3(c.r-b.r,c.g-b.g,c.b-b.b)).sqrMagnitude;
            if(d<best){best=d;ink=i;}
        }
        return ink;
    }
    void Append(BezierContour contour,byte ink)
    {
        var s=contour.Segments;
        if(s.Length<2||s.Length>128||Strokes.Count>=64)return;
        var points=new List<Vector2>{s[0].P0};
        float length=0;
        int count=contour.Closed?s.Length:s.Length-1;
        for(int i=0;i<count;i++){
            var curve=new BezierSegment{P0=s[i].P0,P1=s[i].P1,P2=s[i].P2,P3=s[(i+1)%s.Length].P0};
            for(int j=1;j<=16;j++){
                var point=VectorUtils.Eval(curve,j/16f);
                if(!(point.x>=0&&point.x<=320&&point.y>=0&&point.y<=180))return;
                float d=Vector2.Distance(points[points.Count-1],point);
                if(d<.4f&&j<16)continue;
                length+=d;points.Add(point);
            }
        }
        if(!(length>=1&&Length+length<=6400))return;
        Strokes.Add(new SketchWord.Stroke{Ink=ink,Points=points.ToArray()});Length+=length;
    }
}

internal sealed class SketchDownload : DownloadHandlerScript
{
    readonly SketchStream stream;
    internal SketchDownload(SketchStream stream):base(new byte[8192]){this.stream=stream;}
    protected override bool ReceiveData(byte[] data,int count)=>data!=null&&stream.Receive(data,count);
}
