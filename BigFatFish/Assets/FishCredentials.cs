using System;
using UnityEngine;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.Runtime.InteropServices;
#endif

// This store is separate from PlayerPrefs, save files, memory exports and trial scenes.
public static class FishCredentials
{
    const string Target="BigFatFish/DeepSeek/v1";
    internal static string Read()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
        using var store=new AndroidJavaClass("com.bigfatfish.pet.FishKeyStore");
        return store.CallStatic<string>("read",activity);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        return ReadWindows(Target);
#else
        return "";
#endif
    }

    internal static void Write(string value)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
        using var store=new AndroidJavaClass("com.bigfatfish.pet.FishKeyStore");
        store.CallStatic("write",activity,value);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        WriteWindows(Target,value);
#else
        throw new PlatformNotSupportedException();
#endif
    }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    const int Generic=1,LocalMachine=2,NotFound=1168;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Credential
    {
        public int flags,type;
        public string target,comment;
        public long written;
        public int size;
        public IntPtr blob;
        public int persist,count;
        public IntPtr attributes,alias;
        public string user;
    }
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern bool CredReadW(string name,int type,int flags,out IntPtr data);
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern bool CredWriteW(ref Credential data,int flags);
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern bool CredDeleteW(string name,int type,int flags);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern void CredFree(IntPtr data);

    static string ReadWindows(string name)
    {
        if(!CredReadW(name,Generic,0,out var ptr)){
            if(Marshal.GetLastWin32Error()==NotFound)return "";
            throw new InvalidOperationException();
        }
        try{
            var data=Marshal.PtrToStructure<Credential>(ptr);
            if(data.size<=0||data.size>360||data.size%2!=0)throw new InvalidOperationException();
            return Marshal.PtrToStringUni(data.blob,data.size/2);
        }finally{CredFree(ptr);}
    }
    static void WriteWindows(string name,string value)
    {
        if(value.Length==0){
            if(!CredDeleteW(name,Generic,0)&&Marshal.GetLastWin32Error()!=NotFound)
                throw new InvalidOperationException();
            return;
        }
        var data=new Credential{target=name,type=Generic,user="DeepSeek",persist=LocalMachine,
            blob=Marshal.StringToCoTaskMemUni(value),size=value.Length*2};
        try{
            if(!CredWriteW(ref data,0))throw new InvalidOperationException();
        }finally{Marshal.ZeroFreeCoTaskMemUnicode(data.blob);}
    }
#if UNITY_EDITOR_WIN
    public static void CheckTemporaryStore()
    {
        string name="BigFatFish/Check/"+Guid.NewGuid().ToString("N");
        try{
            if(ReadWindows(name)!="")throw new InvalidOperationException("Expected empty store");
            foreach(var value in new[]{"check-one","check-two","",""}){
                WriteWindows(name,value);
                if(ReadWindows(name)!=value)throw new InvalidOperationException("Credential roundtrip");
            }
            Debug.Log("Isolated credential checks passed");
        }finally{WriteWindows(name,"");}
    }
#endif
#endif
}
