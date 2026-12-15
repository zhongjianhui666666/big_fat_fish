using System;
using System.IO;
using System.Xml;
using System.Text.RegularExpressions;
using System.Globalization;
using UnityEngine;
using Unity.VectorGraphics;

// Import only bounded, static shapes. No external resources, references, styles or active content.
internal static class ChatSketch
{
    const string Shapes=" g circle ellipse path rect polygon polyline line ";
    const string Attributes=" viewBox width height x y x1 y1 x2 y2 cx cy r rx ry d points transform fill stroke stroke-width stroke-linecap stroke-linejoin fill-rule opacity fill-opacity stroke-opacity ";
    internal static Texture2D Render(string xml)
    {
        if(xml.Length>18000||xml.Contains("<!")||xml.Contains("<?"))return null;
        Sprite sprite=null;
        Material mat=null;
        var old=RenderTexture.active;
        try{
            var doc=new XmlDocument{XmlResolver=null};
            doc.LoadXml(xml);
            var root=doc.DocumentElement;
            if(root.Name!="svg")return null;
            int count=0,numbers=0;
            foreach(XmlNode n in doc.SelectNodes("//*")){
                if(++count>160||n!=root&&!Shapes.Contains(" "+n.Name+" "))return null;
                foreach(XmlAttribute a in n.Attributes){
                    if(a.Name=="xmlns"&&a.Value=="http://www.w3.org/2000/svg")continue;
                    if(!Attributes.Contains(" "+a.Name+" ")||!Regex.IsMatch(a.Value,@"^[a-zA-Z0-9#.,()+\s%-]+$")||
                        Regex.IsMatch(a.Value,@"url|NaN|infinity",RegexOptions.IgnoreCase))return null;
                    if(a.Name=="stroke"||a.Name=="fill")continue;
                    foreach(Match m in Regex.Matches(a.Value,@"[0-9]*\.?[0-9]+(?:[eE][+-]?[0-9]+)?")){
                        if(++numbers>2400||float.Parse(m.Value,CultureInfo.InvariantCulture)>8192)return null;
                    }
                }
            }
            float w=320,h=200;
            if(root.HasAttribute("viewBox")){
                var b=Regex.Split(root.GetAttribute("viewBox").Trim(),@"[,\s]+");
                if(b.Length!=4)return null;
                w=float.Parse(b[2],CultureInfo.InvariantCulture);
                h=float.Parse(b[3],CultureInfo.InvariantCulture);
            }else{
                if(root.HasAttribute("width"))w=float.Parse(root.GetAttribute("width"),CultureInfo.InvariantCulture);
                if(root.HasAttribute("height"))h=float.Parse(root.GetAttribute("height"),CultureInfo.InvariantCulture);
            }
            if(w<1||h<1||w/h>10||h/w>6)return null;
            root.SetAttribute("width",w.ToString(CultureInfo.InvariantCulture));
            root.SetAttribute("height",h.ToString(CultureInfo.InvariantCulture));
            var info=SVGParser.ImportSVG(new StringReader(root.OuterXml),96f);
            var opt=new VectorUtils.TessellationOptions{
                StepDistance=10000,MaxCordDeviation=Mathf.Max(w,h)/1600,MaxTanAngleDeviation=.15f,SamplingStepSize=.01f
            };
            var shapes=VectorUtils.TessellateScene(info.Scene,opt,info.NodeOpacity);
            if(shapes.Count==0)return null;
            sprite=VectorUtils.BuildSprite(shapes,new Rect(0,0,w,h),1,VectorUtils.Alignment.Center,Vector2.zero,64,true);
            mat=new Material(Shader.Find("Unlit/Vector"));
            float scale=Mathf.Min(760/w,800/h);
            return VectorUtils.RenderSpriteToTexture2D(sprite,Mathf.RoundToInt(w*scale),Mathf.RoundToInt(h*scale),mat,4);
        }catch(Exception){return null;}
        finally{
            RenderTexture.active=old;
            if(sprite)UnityEngine.Object.Destroy(sprite);
            if(mat)UnityEngine.Object.Destroy(mat);
        }
    }
}
