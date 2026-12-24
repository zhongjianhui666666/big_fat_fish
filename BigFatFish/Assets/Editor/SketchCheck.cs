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
        string scene=PetDialogue.DrawingPayload("历史人物","杜甫");
        Check(scene.Contains("茅屋")&&scene.Contains("手腕")&&!scene.Contains("诗圣"),"scene direction");
        Check(prompt.Contains("\"disabled\"")&&!prompt.Contains("reasoning_effort"),"quick");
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
    static void CheckMotion(SketchPad pad)
    {
        var path=new List<SketchWord.Stroke>{
            new SketchWord.Stroke{Ink=1,Points=new[]{new Vector2(0,80),new Vector2(140,80),new Vector2(280,80)}}
        };
        float At(int seed,float dt,int count){
            pad.BeginDrawing(seed);
            for(int i=1;i<=count;i++)pad.Animate(path,dt,dt*i,false);
            return pad.Tip.x;
        }
        float a=At(42,.1f,14),b=At(42,.1f,63),c=At(42,.1f,77),d=At(42,.1f,126);
        Check(c-b>a*2&&c-b>(280-d)*2,"ease endpoints");
        Check(Mathf.Abs(b-At(42,.025f,252))<.1f,"frame independence");
        Check(Mathf.Abs(b-At(143,.1f,63))>.1f,"random pen");
        pad.BeginDrawing(10);pad.Animate(path,5,5,true);
        Check(!pad.Drawing(path),"stream head");
        for(int i=0;i<20;i++)path.Add(path[0]);
        for(int i=1;i<=180;i++)pad.Animate(path,.1f,35+.1f*i,true);
        Check(!pad.Drawing(path)&&pad.Tip==new Vector2(280,80),"late batch");
    }
    public static void Run()
    {
        var pad=new SketchPad();
        CheckStream();CheckMotion(pad);
        var names=new HashSet<string>();
        var groups=new int[5];
        foreach(var w in SketchWord.All){
            Check(names.Add(w.Name)&&w.Matches(w.Name)&&!w.Matches(""),w.Name);
            Check(w.First!=w.Second&&w.First.Length>0&&w.Second.Length>0,"hint");
            Check(w.Brief.Length>10&&w.First.Length+w.Second.Length<=34,"brief and hint length "+w.Name);
            foreach(var hint in new[]{w.First,w.Second}){
                for(int i=0;i<hint.Length;i++)for(int j=i+1;j<=hint.Length;j++)
                    Check(!w.Matches(hint.Substring(i,j-i)),"answer in hint "+w.Name);
            }
            groups[w.Group]++;
            foreach(var stroke in w.Art){
                Check(stroke.Ink>0&&stroke.Ink<SketchPad.Colors.Length&&stroke.Points.Length>=2,w.Name);
                foreach(var p in stroke.Points)Check(p.x>=0&&p.x<=320&&p.y>=0&&p.y<=180,"bounds "+w.Name);
            }
            pad.BeginDrawing(names.Count);
            for(int i=1;i<=340&&pad.Drawing(w);i++)pad.Animate(w.Art,.1f,i*.1f,false);
            Check(!pad.Drawing(w)&&pad.HasMarks,"timing "+w.Name);
            pad.Restart();
            for(int i=0;i<200&&pad.Drawing(w);i++)pad.Advance(w,40);
            Check(!pad.Drawing(w)&&pad.Signature()!=null,"art "+w.Name);
            Check(pad.Closest(w.Group,new HashSet<string>())==w.Name,"local "+w.Name);
        }
        foreach(int n in groups)Check(n>=30,"group size");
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
