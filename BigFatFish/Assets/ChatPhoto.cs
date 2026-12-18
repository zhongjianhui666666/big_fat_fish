using UnityEngine;
using System;
using System.IO;
using System.Runtime.InteropServices;

public sealed partial class PetHud
{
    internal Texture2D Photo {get;private set;}
    internal void ForgetPhoto(bool destroy=true){
        if(destroy&&Photo)UnityEngine.Object.Destroy(Photo);
        Photo=null;
    }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Dialog
    {
        public int size;
        public IntPtr owner,instance;
        public string filter;
        public IntPtr custom;
        public int maxCustom,index;
        public IntPtr file;
        public int maxFile;
        public IntPtr titleFile;
        public int maxTitle;
        public string dir,title;
        public int flags;
        public short offset,ext;
        public IntPtr def,extra,hook,template,reserved;
        public int padding,extended;
    }
    [DllImport("comdlg32.dll",CharSet=CharSet.Unicode)]
    static extern bool GetOpenFileNameW(ref Dialog d);
    [DllImport("user32.dll")]static extern IntPtr GetActiveWindow();
    [DllImport("comdlg32.dll",CharSet=CharSet.Unicode)]
    static extern bool GetSaveFileNameW(ref Dialog d);
    static string PickBackup(bool save)
    {
        var d=new Dialog{size=Marshal.SizeOf(typeof(Dialog)),owner=GetActiveWindow(),title=save?"导出记忆":"导入记忆",
            filter="大肥鱼备份 (*.json)\0*.json\0\0",file=Marshal.AllocHGlobal(65536),maxFile=32768,
            def=Marshal.StringToHGlobalUni("json"),flags=save?0x8080e:0x8180c};
        try{
            Marshal.WriteInt16(d.file,0);
            if(!(save?GetSaveFileNameW(ref d):GetOpenFileNameW(ref d)))return null;
            string path=Path.GetFullPath(Marshal.PtrToStringUni(d.file));
            if(!path.EndsWith(".json",StringComparison.OrdinalIgnoreCase)||
                path.StartsWith(Path.GetFullPath(Application.persistentDataPath)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new IOException();
            return path;
        }finally{Marshal.FreeHGlobal(d.file);Marshal.FreeHGlobal(d.def);}
    }
    static byte[] PickFile()
    {
        var d=new Dialog{size=Marshal.SizeOf(typeof(Dialog)),owner=GetActiveWindow(),title="选择聊天图片",
            filter="图片 (PNG, JPEG)\0*.png;*.jpg;*.jpeg\0\0",file=Marshal.AllocHGlobal(65536),maxFile=32768,flags=0x8180c};
        try{
            Marshal.WriteInt16(d.file,0);
            if(!GetOpenFileNameW(ref d))return null;
            var path=Marshal.PtrToStringUni(d.file);
            if(new FileInfo(path).Length>16*1024*1024)throw new IOException();
            return File.ReadAllBytes(path);
        }finally{Marshal.FreeHGlobal(d.file);}
    }
#endif
    string transferStatus;
    ChatMemory.Backup pendingBackup;
    bool includeImported,busyBackup;
    const int BackupLimit=64*1024*1024;
    void ReadBackup(string json)
    {
        pendingBackup=room.Memory.Preview(json);includeImported=false;
        if(pendingBackup.turns.Count+pendingBackup.notes.Count==0){pendingBackup=null;transferStatus="全部已存在或备份为空";}
    }
    void TransferBackup(bool save,bool notebook=false)
    {
        if(busyBackup)return;
        transferStatus=null;
        try{
            string json=save?room.Memory.Export(notebook):null;
            if(save&&System.Text.Encoding.UTF8.GetByteCount(json)>BackupLimit){transferStatus="备份超过 64 MB，无法导出";return;}
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            string path=PickBackup(save);
            if(path==null)return;
            if(save){
                File.WriteAllText(path,json);
                transferStatus="导出成功，请妥善保存明文文件";
            }else{
                if(new FileInfo(path).Length>BackupLimit)throw new IOException();
                ReadBackup(File.ReadAllText(path));
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            room.StartCoroutine(MobileBackup(json));
#else
            transferStatus="当前平台不支持文件选择";
#endif
        }catch(Exception){transferStatus="操作失败，请检查文件格式、大小和路径";}
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    System.Collections.IEnumerator MobileBackup(string json)
    {
        busyBackup=true;
        try{
            using(var picker=new AndroidJavaClass("com.bigfatfish.pet.PhotoPicker"))
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var main=player.GetStatic<AndroidJavaObject>("currentActivity")){
                if(json==null)picker.CallStatic("document",main);
                else picker.CallStatic("exportJson",main,json);
                while(picker.CallStatic<int>("status")==1)yield return new WaitForSecondsRealtime(.2f);
                int status=picker.CallStatic<int>("status");
                if(status==0)yield break;
                if(status!=2){transferStatus="文件读写失败";yield break;}
                var bytes=picker.CallStatic<sbyte[]>("take");
                if(json!=null){transferStatus="导出成功，请妥善保存明文文件";yield break;}
                try{
                    byte[] data=new byte[bytes.Length];Buffer.BlockCopy(bytes,0,data,0,bytes.Length);
                    if(Current==Panel.Memory&&memoryMode==3)ReadBackup(System.Text.Encoding.UTF8.GetString(data));
                }catch(Exception){transferStatus="无法读取备份";}
            }
        }finally{busyBackup=false;}
    }
#endif
    void ChoosePhoto(){
        try{
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var data=PickFile();if(data!=null)Attach(data);
#elif UNITY_ANDROID && !UNITY_EDITOR
            room.StartCoroutine(ChooseMobile());
#else
            ChatNotice="此平台暂不支持选图";
#endif
        }catch(Exception){ChatNotice="无法打开图片，请选择 16 MB 内的 JPG 或 PNG";}
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    System.Collections.IEnumerator ChooseMobile(){
        using(var picker=new AndroidJavaClass("com.bigfatfish.pet.PhotoPicker"))
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var main=player.GetStatic<AndroidJavaObject>("currentActivity")){
            picker.CallStatic("open",main);
            while(picker.CallStatic<int>("status")==1)yield return new WaitForSecondsRealtime(.2f);
            int status=picker.CallStatic<int>("status");
            if(status==0)yield break;
            if(status!=2){ChatNotice="图片读取失败";yield break;}
            var data=picker.CallStatic<sbyte[]>("take");
            if(Current==Panel.Chat){
                var bytes=new byte[data.Length];
                Buffer.BlockCopy(data,0,bytes,0,bytes.Length);
                Attach(bytes);
            }
        }
    }
#endif
    static bool Fits(byte[] b)
    {
        int Word(int i)=>b[i]*256+b[i+1];
        bool Ok(long w,long h)=>w>0&&h>0&&w<=8192&&h<=8192&&w*h<=24000000;
        if(b.Length<24||b.Length>16*1024*1024)return false;
        if(Word(0)==0x8950&&Word(2)==0x4e47)return Ok(Word(16)*65536L+Word(18),Word(20)*65536L+Word(22));
        if(Word(0)!=0xffd8)return false;
        for(int i=2;i+9<b.Length&&b[i]==255;){
            int marker=b[i+1];
            if(marker==255){i++;continue;}
            if(marker>=192&&marker<=195)return Ok(Word(i+7),Word(i+5));
            int length=Word(i+2);if(length<2)return false;i+=2+length;
        }
        return false;
    }
    internal static Texture2D Thumbnail(Texture2D src){
        if(!src)return null;
        float scale=520f/Mathf.Max(src.width,src.height);
        if(scale>=1){src.Apply(false,true);return src;}
        int w=Mathf.Max(1,Mathf.RoundToInt(src.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(src.height*scale));
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,0);
        try{
            Graphics.Blit(src,rt);RenderTexture.active=rt;
            var small=new Texture2D(w,h,TextureFormat.RGB24,false);
            small.ReadPixels(new Rect(0,0,w,h),0,0);small.Apply(false,true);
            UnityEngine.Object.Destroy(src);
            return small;
        }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
    }
    internal void Attach(byte[] bytes)
    {
        if(!Fits(bytes)){ChatNotice="请选 16 MB、2400 万像素内的 JPG 或 PNG";return;}
        var src=new Texture2D(2,2,TextureFormat.RGBA32,false);
        RenderTexture rt=null,old=RenderTexture.active;
        try{
            if(!src.LoadImage(bytes,true))throw new IOException();
            float scale=Mathf.Min(1,1440f/Mathf.Max(src.width,src.height));
            int w=Mathf.Max(1,Mathf.RoundToInt(src.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(src.height*scale));
            rt=RenderTexture.GetTemporary(w,h,0);
            Graphics.Blit(src,rt);
            RenderTexture.active=rt;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            ForgetPhoto();Photo=tex;ChatNotice=null;
        }catch(Exception){ChatNotice="图片读取失败";}
        finally{
            RenderTexture.active=old;
            if(rt)RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(src);
        }
    }
}
