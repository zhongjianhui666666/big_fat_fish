using System;
using System.Collections.Generic;
using UnityEngine;

public static class SketchCheck
{
    static void Check(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
    static void CheckStream()
    {
        string prompt=PetDialogue.DrawingPayload("常见事物","西瓜");
        Check(prompt.Contains("\"stream\":true")&&prompt.Contains("西瓜")&&prompt.Contains("deepseek-flash"),"request");
        var stream=new SketchStream();
        void Send(string text){
            var evt="data: {\"choices\":[{\"delta\":{\"content\":\""+text+"\"}}]}\r\n\r\n";
            byte[] data=System.Text.Encoding.UTF8.GetBytes(evt);
            foreach(byte b in data)Check(stream.Receive(new[]{b},1),"chunk");
            while(stream.Waiting)stream.Pump();
        }
        Send("好的<svg viewBox='0 0 320 180'><path stroke='#EE5778' d='M20 90 Q100");
        Check(stream.Strokes.Count==0,"incomplete");
        Send(" 10 180 90' />");
        Check(stream.Strokes.Count==1&&stream.Strokes[0].Ink==2,"first curve");
        var pad=new SketchPad();pad.Restart();pad.Advance(stream.Strokes,1000);
        Check(pad.HasMarks&&!pad.Drawing(stream.Strokes),"progress");
        Send("<circle cx='210' cy='90' r='24' stroke='#4168DE'/><line x1='35' y1='65' x2='44' y2='80'/>");
        Check(stream.Strokes.Count==3&&pad.Drawing(stream.Strokes),"next strokes");
        var circle=stream.Strokes[1].Points;
        Check(Vector2.Distance(circle[0],circle[circle.Length-1])<.01f,"closed contour");
        Send("<script/><image href='https://example.invalid'/><path d='M1 1 L2 2' onclick='foo'/><path d='M1 1 L99999 9'/></svg>");
        Check(stream.Strokes.Count==3,"unsafe");
        pad.Advance(stream.Strokes,float.MaxValue);
        Check(!pad.Drawing(stream.Strokes)&&pad.Tip==new Vector2(44,80),"last point");
        Debug.Log("Sketch streaming pass");
    }
    public static void Run()
    {
        var pad=new SketchPad();
        CheckStream();
        var names=new HashSet<string>();
        var groups=new int[5];
        foreach(var w in SketchWord.All){
            Check(names.Add(w.Name)&&w.Matches(w.Name)&&!w.Matches(""),w.Name);
            Check(w.First!=w.Second&&w.First.Length>0&&w.Second.Length>0,"hint");
            groups[w.Group]++;
            pad.Restart();
            for(int i=0;i<200&&pad.Drawing(w);i++)pad.Advance(w,40);
            Check(!pad.Drawing(w)&&pad.Signature()!=null,"art "+w.Name);
            Check(pad.Closest(w.Group,new HashSet<string>())==w.Name,"local "+w.Name);
        }
        foreach(int n in groups)Check(n>=6,"group size");
        for(int i=0;i<16;i++){
            pad.Restart();pad.Save();
            pad.Stamp(i,new Vector2(24,32),new Vector2(299,153),2,4);
            Check(pad.Signature()!=null,"stamp "+i);
            pad.Undo();Check(pad.Signature()==null,"undo");
        }
        pad.Stamp(13,new Vector2(60,40),new Vector2(250,140),1,2);
        pad.Fill(new Vector2(100,100),5);
        Check(pad.Pixels[0]==0&&pad.Pixels[135*480+240]==5,"bounded fill");
        var tex=new Texture2D(480,270,TextureFormat.RGBA32,false);
        pad.Upload(tex);
        string json=PetDialogue.SketchPayload(tex,"数学概念","只显示提示一","旧答案");
        Check(json.Contains("deepseek-flash")&&json.Contains("image_url")&&json.Contains("image/png;base64,")&&json.Contains("只显示提示一")&&!json.Contains("勾股定理"),"vision");
        Check(PetDialogue.AnswerText("{\"choices\":[{\"message\":{\"content\":\"西瓜\"}}]}",false,out _,out string answer)&&answer=="西瓜","parse");
        UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("Sketch pass "+names.Count+" drawings, 16 stamps, fill, undo and vision payload");
    }
}
