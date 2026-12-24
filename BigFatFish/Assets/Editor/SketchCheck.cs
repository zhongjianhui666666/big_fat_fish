using System;
using System.Collections.Generic;
using UnityEngine;

public static class SketchCheck
{
    static void Check(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
    public static void Run()
    {
        var pad=new SketchPad();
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
