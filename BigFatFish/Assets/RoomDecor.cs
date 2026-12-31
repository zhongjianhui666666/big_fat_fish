using System;
using UnityEngine;

public sealed partial class PetLife
{
    // Optional version-one fields. A pinned picture is an explicit local decoration,
    // independent of the chat archive. Only one 240 x 135 indexed thumbnail is kept.
    public int wallpaper,quilt,carpet,souvenir,earned;
    public string wallArt,artDate;
    public bool hideArt;
    public const int ArtWidth=240,ArtHeight=135;
    internal static string PackArt(byte[] pixels)
    {
        if(pixels==null||pixels.Length!=SketchPad.W*SketchPad.H)return null;
        var bytes=new byte[ArtWidth*ArtHeight/2];
        for(int i=0;i<bytes.Length*2;i++){
            int p=2*(i%ArtWidth)+2*(i/ArtWidth)*SketchPad.W;
            byte ink=pixels[p];
            // Retain narrow strokes when reducing the drawing by half.
            if(ink==0)ink=pixels[p+1];
            if(ink==0)ink=pixels[p+SketchPad.W];
            if(ink==0)ink=pixels[p+SketchPad.W+1];
            if(ink>=SketchPad.Colors.Length)return null;
            bytes[i/2]|=(byte)(ink<<((i%2)*4));
        }
        return Convert.ToBase64String(bytes);
    }
    internal static Color32[] UnpackArt(string packed)
    {
        if(packed==null||packed.Length!=ArtWidth*ArtHeight/2*4/3)return null;
        byte[] bytes;
        try{bytes=Convert.FromBase64String(packed);}catch(FormatException){return null;}
        if(bytes.Length!=ArtWidth*ArtHeight/2)return null;
        var palette=new Color32[SketchPad.Colors.Length];
        for(int i=0;i<palette.Length;i++){
            ColorUtility.TryParseHtmlString("#"+SketchPad.Colors[i],out var color);
            palette[i]=color;
        }
        var data=new Color32[ArtWidth*ArtHeight];
        for(int i=0;i<data.Length;i++){
            int index=bytes[i/2]>>((i%2)*4)&15;
            if(index>=palette.Length)return null;
            data[i]=palette[index];
        }
        return data;
    }
    internal bool Owned(int item)=>item==0||(item>=1&&item<=6&&(earned&(1<<(item-1)))!=0);
}

public sealed partial class Harbor
{
    Transform wallpaper,quilt,mobile,booksOnShelf,picture,frame;
    readonly Transform[] prizes=new Transform[6];
    internal Texture2D Painting {get;private set;}
    internal static readonly string[] Swatches={"B5C7FF","FF90A8","6BCDAD","A38BDD","FFBD69"};
    static readonly int Dye=Shader.PropertyToID("_Fabric");
    void BuildDecor()
    {
        const float x=-.835f,y=1.035f;
        m.Line("A66C61",x-.21f,y+.14f,1.598f,x,y+.318f,.011f);
        m.Line("A66C61",x+.21f,y+.14f,1.598f,x,y+.318f,.011f);
        S(gold,x,y+.318f,1.587f,.047f,.047f,.031f);
        B("AC6756",x,y,1.598f,.573f,.386f,.07f,.026f);
        B("FFC782",x,y,1.558f,.556f,.368f,.044f,.021f);
        B(white,x,y,1.528f,.508f,.313f,.026f,.009f);
        m.Pendant("FF876D",x+.231f,y-.136f,1.482f,.052f,13);
        frame=m.Group(cabin,"Sugar maple frame");
        picture=m.Print(frame,"Our drawing","Wallpaper",1,1,(u,v)=>new Vector3(x+(u-.5f)*.477f,y+(.5f-v)*.268f,1.51f));
        frame.gameObject.SetActive(false);
    }
    Transform MakePrize(int slot)
    {
        const float x=.74f,z=1.46f;
        B(wood,x,1.095f,z,.309f,.044f,.157f,.013f);
        B(gold,x,1.118f,z,.267f,.019f,.138f,.009f);
        switch((PlayKind)slot){
            case PlayKind.Gomoku:
                B("FFD69D",x,1.242f,z,.227f,.227f,.047f,.014f);
                for(int i=-2;i<=2;i++){
                    B("~B7754F",x,1.242f+.042f*i,z-.026f,.17f,.004f,.002f,0);
                    B("~B7754F",x+.042f*i,1.242f,z-.026f,.004f,.17f,.002f,0);
                    S(ink,x+.042f*i,1.242f+.042f*i,z-.033f,.037f,.037f,.016f);
                    if(i<2)S(white,x+.042f*i,1.284f+.042f*i,z-.033f,.037f,.037f,.016f);
                }
                break;
            case PlayKind.Noughts:
                for(int side=-1;side<=1;side+=2)B(blue,x-.062f,1.205f,z,.157f,.049f,.056f,.02f,side*43);
                for(int i=0;i<16;i++){
                    float angle=i*Mathf.PI/8;
                    S(coral,x+.073f+.053f*Mathf.Cos(angle),1.25f+.058f*Mathf.Sin(angle),z,.041f,.042f,.039f);
                }
                break;
            case PlayKind.Stars:
                m.Pendant("!FFD454",x,1.252f,z,.128f,-10);
                m.Pendant("!FFF4BE",x+.112f,1.33f,z-.018f,.042f,18);
                for(int i=-1;i<=1;i+=2)S(ink,x+.024f*i,1.257f,z-.037f,.015f,.022f,.011f);
                break;
            case PlayKind.Piano:
                B(ink,x,1.184f,z,.269f,.113f,.105f,.018f);
                for(int i=-3;i<=3;i++){
                    B(white,x+.034f*i,1.18f,z-.055f,.031f,.081f,.013f,.005f);
                    if(i!=0&&i!=3)B(ink,x+.034f*i+.017f,1.201f,z-.063f,.017f,.05f,.012f,.004f);
                }
                S(coral,x-.012f,1.287f,z,.067f,.047f,.043f,18);
                B(coral,x+.017f,1.327f,z,.017f,.096f,.026f);
                B(coral,x+.041f,1.362f,z,.064f,.024f,.026f,.01f,-18);
                break;
            case PlayKind.Sketch:
                S(cream,x,1.227f,z,.267f,.194f,.072f,15);
                for(int i=0;i<5;i++)S(books[i],x+.092f*Mathf.Cos(i*1.25f),1.227f+.061f*Mathf.Sin(i*1.25f),z-.037f,.039f,.038f,.013f);
                B(ink,x+.068f,1.247f,z-.058f,.018f,.284f,.019f,.005f,-30);
                break;
            case PlayKind.Tower:
                for(int i=0;i<3;i++){
                    float yy=1.163f+i*.067f,w=.236f-.029f*i;
                    B(i==0?"FFD26C":i==1?coral:mint,x,yy,z,w,.071f,.134f,.023f);
                    B(i==0?"BF6D39":i==1?"CF4F67":"329D93",x,yy+.028f,z,w,.017f,.137f,.008f);
                }
                S("ED4563",x,1.36f,z,.061f,.063f,.061f);
                break;
        }
        return m.Group(cabin,"Souvenir "+slot);
    }
    internal void SetPainting(Color32[] data)
    {
        if(Painting)UnityEngine.Object.Destroy(Painting);
        Painting=null;
        if(data!=null){
            Painting=new Texture2D(PetLife.ArtWidth,PetLife.ArtHeight,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            Painting.SetPixels32(data);Painting.Apply(false,true);
        }
        picture.GetComponent<Renderer>().sharedMaterial.mainTexture=Painting;
    }
    internal void ReleaseDecor()
    {
        if(Painting)UnityEngine.Object.Destroy(Painting);
        if(picture)UnityEngine.Object.Destroy(picture.GetComponent<Renderer>().sharedMaterial);
        if(frame)UnityEngine.Object.Destroy(frame.GetComponent<MeshFilter>().sharedMesh);
        if(picture)UnityEngine.Object.Destroy(picture.GetComponent<MeshFilter>().sharedMesh);
        foreach(var prize in prizes)if(prize)UnityEngine.Object.Destroy(prize.GetComponent<MeshFilter>().sharedMesh);
    }
    internal void Decorate(int wall,int cover,int mat,int item,bool show)
    {
        void Tint(Transform t,int code,float highlight){
            var material=t.GetComponent<Renderer>().sharedMaterial;
            if(code<=0||code>=Swatches.Length){material.DisableKeyword("FISH_FABRIC");return;}
            ColorUtility.TryParseHtmlString("#"+Swatches[code],out var color);
            color.a=highlight;
            material.SetColor(Dye,color);material.EnableKeyword("FISH_FABRIC");
        }
        Tint(wallpaper,wall,.56f);
        Tint(quilt,cover,.68f);
        Tint(rug,mat,.63f);
        show=show&&Painting;
        mobile.gameObject.SetActive(!show);
        frame.gameObject.SetActive(show);
        booksOnShelf.gameObject.SetActive(item<1||item>6);
        for(int i=0;i<prizes.Length;i++){
            if(i==item-1&&!prizes[i])prizes[i]=MakePrize(i);
            if(prizes[i])prizes[i].gameObject.SetActive(i==item-1);
        }
    }
}

public partial class FishRoom
{
    void SetupDecor()
    {
        Life.wallpaper=Mathf.Clamp(Life.wallpaper,0,4);
        Life.quilt=Mathf.Clamp(Life.quilt,0,4);
        Life.carpet=Mathf.Clamp(Life.carpet,0,4);
        foreach(var match in Memory.Matches)Life.earned|=1<<(int)match.kind;
        if(!Life.Owned(Life.souvenir))Life.souvenir=0;
        Room.SetPainting(PetLife.UnpackArt(Life.wallArt));
        RestoreDecor();
    }
    internal void RestoreDecor()=>Room.Decorate(Life.wallpaper,Life.quilt,Life.carpet,Life.souvenir,!Life.hideArt);
    internal bool PinArt(SketchPad pad)
    {
        if(!pad.HasMarks)return false;
        string packed=PetLife.PackArt(pad.Pixels);
        var pixels=PetLife.UnpackArt(packed);
        if(pixels==null)return false;
        string old=Life.wallArt,day=Life.artDate;
        bool hidden=Life.hideArt;
        Life.wallArt=packed;Life.hideArt=false;Life.artDate=PetLife.DateKey(Life.clock);
        if(!Save()){Life.wallArt=old;Life.hideArt=hidden;Life.artDate=day;return false;}
        Room.SetPainting(pixels);RestoreDecor();return true;
    }
    internal bool SaveRoom(int[] choices,bool remove)
    {
        var p=Life;
        if(!p.Owned(choices[3]))return false;
        var before=new[]{p.wallpaper,p.quilt,p.carpet,p.souvenir};
        string old=p.wallArt,day=p.artDate;
        bool hidden=p.hideArt;
        p.wallpaper=choices[0];p.quilt=choices[1];p.carpet=choices[2];p.souvenir=choices[3];
        p.hideArt=choices[4]==0;
        if(remove){p.wallArt=null;p.artDate=null;}
        if(!Save()){
            p.wallpaper=before[0];p.quilt=before[1];p.carpet=before[2];p.souvenir=before[3];
            p.wallArt=old;p.artDate=day;p.hideArt=hidden;
            return false;
        }
        if(remove)Room.SetPainting(null);
        RestoreDecor();return true;
    }
}
