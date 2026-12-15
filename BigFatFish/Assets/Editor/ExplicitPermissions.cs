#if UNITY_ANDROID
using UnityEditor.Android;
using System.IO;
using System.Xml;

public class ExplicitPermissions : IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>100;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var file=Path.Combine(path,"src","main","AndroidManifest.xml");
        var doc=new XmlDocument();doc.Load(file);
        var app=doc.SelectSingleNode("/manifest/application");
        const string android="http://schemas.android.com/apk/res/android";
        const string key="unityplayer.SkipPermissionsDialog";
        foreach(XmlElement tag in app.SelectNodes("meta-data"))
            if(tag.GetAttribute("name",android)==key){tag.SetAttribute("value",android,"true");doc.Save(file);return;}
        var el=doc.CreateElement("meta-data");
        el.SetAttribute("name",android,key);
        el.SetAttribute("value",android,"true");
        app.AppendChild(el);doc.Save(file);
    }
}
#endif
