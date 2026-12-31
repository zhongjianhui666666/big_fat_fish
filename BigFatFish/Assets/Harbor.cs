using UnityEngine;

// World units are metres. The furniture also supplies the interaction bounds.
public sealed partial class Harbor
{
    public Transform cabin,screen,book,cake,pudding,band,fish,moon,sun,light,rug,prize;
    public static readonly Vector3 Home=new Vector3(0,0,-.62f);
    public static readonly Vector3 Bed=new Vector3(-.65f,.34f,1.03f);
    public static readonly Vector3 Desk=new Vector3(.64f,.415f,1.02f);
    public static readonly Vector3 PC=new Vector3(.615f,.718f,1.29f);
    public static readonly Vector3 Window=new Vector3(-.04f,1.105f,1.55f);
    public static readonly Vector3 Lamp=new Vector3(1.04f,.755f,1.13f);
    const string white="FFF9F0",blue="6087D6",ink="314677",cream="FFE4BC",wood="D88D65",gold="FFBE55",coral="FF8593",mint="65D3C9";
    readonly CabinMesh m;
    readonly string[] books={coral,blue,"A599EC",gold,mint};
    void B(string c,float x,float y,float z,float w,float h,float d,float r=.01f,float tilt=0,float pitch=0,float yaw=0)
        =>m.Box(c,x,y,z,w,h,d,r,tilt,pitch,yaw);
    void S(string c,float x,float y,float z,float w,float h,float d,float tilt=0,float pitch=0)
        =>m.Ball(c,x,y,z,w,h,d,tilt,pitch);
    void String(string c,float x,float top,float bot,float z)=>B(c,x,(top+bot)/2,z,.005f,top-bot,.005f,0);

    public Harbor(Transform parent,Shader shader)
    {
        m=new CabinMesh(shader);
        cabin=new GameObject("Cabin").transform;
        cabin.SetParent(parent,false);
        Shell();
        Porthole();
        Bedstead();
        Study();
        Accessories();
        Snacks(parent);
        BuildDecor();

    }

    void Shell()
    {
        B("~FDE9D7",0,1.55f,1.72f,8,4,.04f,0);
        m.Group(cabin,"Plaster");
        wallpaper=m.Print(cabin,"Seashell wallpaper","Wallpaper",1,1,(u,v)=>new Vector3(3.3f*(u-.5f),3.3f*(1-v),1.695f));
        for(int i=-17;i<=17;i++)
        {
            float x=i*.19f;

            B(i%2==0?"~A8D6EF":"~B4DFF4",x,.245f,1.64f,.187f,.51f,.087f,.01f);
            B(i%2==0?"~F9D7B8":"~FFE1BF",0,-.035f,i*.227f,8,.046f,.224f,0);
            for(int j=-1;j<=1;j++)
                B("~E2B999",j*1.36f+(i%3)*.455f,-.0116f,i*.227f,.004f,.0006f,.222f,0);
        }
        B("~D39F85",0,-.08f,0,8,.09f,8,0);
        B("~779CD7",0,.484f,1.576f,8,.069f,.087f);
        B(white,0,.53f,1.57f,8,.054f,.115f);
        B(white,0,.025f,1.569f,8,.09f,.09f);
        m.Group(cabin,"Painted wall");
        rug=m.Disk(cabin,"Woven compass","Tide",new Vector3(0,-.002f,-.54f),1.09f,.81f,false);
        // Two scalloped strings of warm fairy lights.
        for(int side=-1;side<=1;side+=2)
        {
            float Y(float t)=>1.913f-.453f*Mathf.Sin(t*Mathf.PI);
            for(int i=0;i<20;i++)
            {
                float x=i*.073f*side,y=Y(i*.05f);
                m.Line("~936887",x,y,1.45f,x+.073f*side,Y((i+1)*.05f),.009f);
                if(i%2==0)
                {
                    B("9A6874",x,y-.012f,1.445f,.028f,.028f,.025f);
                    S("!FFDF89",x,y-.042f,1.44f,.046f,.059f,.047f);
                    S("!FFFBE4",x-.004f,y-.038f,1.422f,.029f,.039f,.022f);
                }
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*.475f,y=side==1?1.147f:1.05f;
            String(wood,x,1.512f,y,1.49f);
            S(coral,x,y+.09f,1.47f,.035f,.035f,.035f);
            m.Pendant("DB8755",x,y-.009f,1.46f,.08f,12);
            m.Pendant("!FFD165",x,y,1.454f,.078f,12);
            S("!FFF8CC",x-.008f,y+.012f,1.431f,.021f,.013f,.008f,30);
        }
        m.Group(cabin,"Sunwashed boards and rug");
    }
    void Porthole()
    {
        float x=Window.x,y=Window.y;
        S("~D7A794",x,y-.016f,1.674f,.812f,.812f,.048f);
        S(ink,x,y,1.644f,.793f,.793f,.065f);
        S("88C6EE",x,y,1.62f,.763f,.763f,.063f);
        S(white,x,y,1.60f,.684f,.684f,.056f);
        S("79D8F8",x,y,1.583f,.645f,.645f,.044f);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;
            S("FFD475",x+.361f*Mathf.Cos(a),y+.361f*Mathf.Sin(a),1.574f,.029f,.029f,.025f);
        }
        m.Group(cabin,"Polished brass rim");
        sun=m.Disk(cabin,"Morning coast","Coast",new Vector3(x,y,1.545f),.319f,.319f,true);
        moon=m.Disk(cabin,"Moonlit coast","Moonlight",new Vector3(x,y,1.545f),.319f,.319f,true);
        // Cloud-shaped trim above the bed.
        for(int i=0;i<4;i++){
            S(white,-1.055f+.114f*i,1.053f+(i==1?.055f:0),1.592f,.218f,i==1?.245f:.16f,.065f);
        }
        // The sleeping cloud mobile.
        for(int side=-1;side<=1;side+=2)
        {
            float cx=-.886f+side*.067f;
            m.Line("~604F71",cx-.024f,1.076f,1.549f,cx,1.065f,.008f);
            m.Line("~604F71",cx,1.065f,1.549f,cx+.024f,1.076f,.008f);
            S("~FFA09D",cx+side*.022f,1.047f,1.548f,.053f,.022f,.008f);
        }
        S("~C07B7E",-.886f,1.051f,1.546f,.027f,.019f,.008f);
        for(int i=0;i<3;i++){
            float xx=-1.036f+i*.15f,bot=.85f-(i%2)*.082f;
            String("DFAE77",xx,1.04f,bot,1.549f);
            S("FFD08F",xx,bot+.071f,1.53f,.025f,.025f,.025f);
            m.Pendant(i==1?"DB7183":"C48855",xx,bot-.007f,1.531f,.061f,9);
            m.Pendant(i==1?coral:gold,xx,bot,1.523f,.061f,9);
        }
        mobile=m.Group(cabin,"Porthole and mobile");
    }
    void Whale(float x,float y,float z,float s)
    {
        S(blue,x,y,z,.274f*s,.186f*s,.182f*s);
        S("E3F7FF",x,y-.038f*s,z-.038f*s,.255f*s,.111f*s,.13f*s);
        S(blue,x+.137f*s,y+.028f*s,z,.131f*s,.058f*s,.06f*s,35);
        S(blue,x+.153f*s,y+.059f*s,z,.083f*s,.049f*s,.086f*s,-33);
        S("262F59",x-.064f*s,y+.025f*s,z-.086f*s,.029f*s,.032f*s,.019f*s);
        S("!FFFFFF",x-.069f*s,y+.033f*s,z-.094f*s,.009f*s,.01f*s,.009f*s);
        S("96C4FF",x-.038f*s,y+.068f*s,z-.055f*s,.048f*s,.015f*s,.016f*s,15);
        S(coral,x-.044f*s,y+.002f*s,z-.089f*s,.035f*s,.013f*s,.01f*s);
        S("74BDEF",x+.022f*s,y-.002f*s,z-.096f*s,.075f*s,.044f*s,.028f*s,-24);
    }
    void Bedstead()
    {

        foreach(float x in new[]{-1.131f,-.198f})
        foreach(float z in new[]{.632f,1.397f})B(wood,x,.074f,z,.089f,.164f,.087f,.02f);
        B("CE825F",-.674f,.144f,1.01f,1.135f,.112f,.994f,.041f);
        B("FFD59F",-.674f,.188f,1.01f,1.167f,.085f,1.011f,.031f);
        B("FDBF91",-1.192f,.367f,1.01f,.09f,.571f,1.012f,.042f);
        B("FFE5C3",-1.135f,.404f,1.01f,.061f,.425f,.899f,.03f);
        B(white,-.632f,.269f,1.01f,1.054f,.159f,.956f,.072f);
        B("8A85CF",-.482f,.322f,.998f,.74f,.155f,.973f,.072f);
        B("FFE1A1",-.68f,.145f,.503f,1.093f,.019f,.038f,.009f);
        B("CB825D",-1.192f,.399f,.51f,.107f,.598f,.106f,.034f);
        S("FFCA83",-1.192f,.71f,.51f,.132f,.107f,.132f);
        m.Group(cabin,"Bed · maple frame");
        quilt=m.Print(cabin,"Quilt · folded hem","Duvet",56,72,(u,v)=>{
            // The top rolls over the edge of the mattress and hangs in loose folds.
            float t=Mathf.Clamp01((v-.71f)*10)*Mathf.PI*.5f;
            float side=Mathf.Max(v-.81f,0);
            float fold=.011f*Mathf.Cos(u*29+v*4)+.006f*Mathf.Sin(u*51-v*3);
            float edge=.032f*Mathf.Exp(-Mathf.Pow((u-.072f)*15,2))-.016f*Mathf.Exp(-Mathf.Pow((u-.175f)*33,2));
            float puff=fold+edge-.063f*Mathf.Exp(-Mathf.Pow((u-1)*16,2));
            float x=-.88f+.79f*u+.009f*Mathf.Sin(v*9);
            float z=1.498f-Mathf.Min(v,.71f)*1.326f-(.109f+puff)*Mathf.Sin(t)-.12f*side;
            float y=.316f+(.109f+puff)*Mathf.Cos(t)-side*(.85f+fold*4);
            return new Vector3(x,y,z);
        });
        B("FFF4ED",-1.002f,.393f,1,.25f,.132f,.714f,.062f,-9);
        B("FFD1CB",-1.007f,.422f,1.27f,.264f,.155f,.324f,.076f,-8);
        B("FFC4C2",-1.012f,.449f,.78f,.255f,.076f,.322f,.038f,-9);
        B("FFF6EA",-1.012f,.465f,.78f,.24f,.109f,.26f,.05f,-9);
        for(int i=0;i<3;i++)B("~FFCCD0",-1.007f,.522f,.71f+i*.072f,.174f,.005f,.031f,.002f,-9);
        Whale(-.942f,.572f,1.248f,1.12f);
        m.Group(cabin,"Bed · blue whale");
    }
    void Study()
    {

        foreach(float x in new[]{.22f,1.13f})
        foreach(float z in new[]{.863f,1.373f})B(wood,x,.196f,z,.067f,.398f,.065f,.016f);
        B("FFE3BA",1.031f,.219f,1.102f,.294f,.357f,.554f,.023f);
        for(int i=0;i<3;i++){
            B("FFFAEE",1.03f,.114f+.107f*i,.803f,.263f,.097f,.051f,.015f);
            S(gold,1.03f,.114f+.107f*i,.762f,.043f,.043f,.046f);
        }
        B(wood,.679f,.378f,1.108f,1.072f,.071f,.662f,.023f);
        B(cream,.679f,.419f,1.108f,1.105f,.065f,.692f,.022f);
        B("C98C70",.56f,.311f,.979f,.638f,.09f,.348f,.012f);
        B("FFE6C6",.56f,.313f,.8f,.606f,.076f,.043f,.013f);
        B("D9885C",.56f,.315f,.769f,.11f,.022f,.029f,.01f);
        B("FFF4B8",.56f,.316f,.765f,.095f,.013f,.033f,.006f);
        B("FFF1CE",.679f,.392f,.763f,1.049f,.014f,.012f,.005f);
        B("77AACD",.622f,.457f,1.01f,.592f,.012f,.385f,.005f);
        B("A2D6F6",.622f,.464f,1.01f,.577f,.007f,.368f,.003f);
        B("B6BFF0",.615f,.474f,1.299f,.273f,.044f,.158f,.02f);
        B("9B9ED7",.615f,.538f,1.323f,.087f,.157f,.073f);
        B(ink,.615f,.718f,1.295f,.628f,.402f,.088f,.037f);
        B("E9ECFF",.615f,.718f,1.263f,.605f,.376f,.077f,.029f);
        B("25457D",.615f,.732f,1.221f,.554f,.3f,.025f);
        S(mint,.614f,.556f,1.213f,.018f,.018f,.012f);
        B(white,.55f,.486f,.954f,.41f,.04f,.166f);
        for(int i=0;i<10;i++)for(int j=0;j<4;j++)
            B(i==0||i==9?"FF9FBD":"A7B8E6",.378f+i*.038f,.513f,.903f+j*.034f,.033f,.016f,.029f,.004f);
        S(white,.834f,.49f,.961f,.066f,.049f,.099f);
        B("FD9D99",.834f,.513f,.974f,.009f,.007f,.031f);
        S("B27558",1.041f,.473f,1.124f,.191f,.042f,.173f);
        S("FFCA79",1.041f,.49f,1.124f,.16f,.04f,.145f);
        B(wood,1.041f,.613f,1.124f,.024f,.241f,.022f);
        m.Shade(1.04f,.68f,1.122f);
        String("AD614B",1.127f,.686f,.573f,1.065f);
        S(gold,1.127f,.563f,1.065f,.023f,.033f,.023f);
        // A tiny cup of sharpened pencils.
        B("F3858D",.233f,.528f,1.265f,.108f,.151f,.106f,.028f);
        B("FFE3B2",.233f,.583f,1.265f,.114f,.029f,.107f,.014f);
        m.Pendant("FFF5CB",.233f,.524f,1.204f,.033f);
        for(int i=-1;i<=1;i++){
            float px=.233f+i*.031f,py=.623f+.013f*i;
            B(books[i+2],px,py,1.26f,.018f,.145f,.018f,.004f,-12*i);
            S("FFE1AE",px+.015f*i,py+.071f,1.26f,.017f,.031f,.016f,-12*i);
        }
        B("CF865F",.869f,1.014f,1.481f,.783f,.05f,.211f,.015f);
        for(int i=0;i<2;i++){
            float x=.566f+.579f*i;
            B("DE9972",x,.946f,1.593f,.046f,.137f,.065f);
            B("FFC98D",x,.942f,1.526f,.04f,.155f,.038f,.009f,0,-51);
        }
        B("FFF2D9",.869f,1.04f,1.481f,.789f,.061f,.226f,.016f);
        m.Group(cabin,"Study · keyboard and shelf");
        for(int i=0;i<5;i++){
            float h=.164f+(i%3)*.044f;
            float x=.581f+i*.073f;
            B(books[i],x,1.07f+h*.5f,1.477f,.07f,h,.145f,.009f);
            B(cream,x,1.103f,1.402f,.06f,.009f,.005f);
            B(cream,x,1.116f,1.402f,.06f,.005f,.004f);
            B(white,x,1.044f+h,1.402f,.055f,.011f,.005f);
            if(i%2==0)m.Pendant("FFF1B9",x,1.074f+h*.52f,1.395f,.023f);
            else B("FFF9EB",x,1.077f+h*.5f,1.397f,.033f,.047f,.005f);
        }
        booksOnShelf=m.Group(cabin,"Five little books");
        S("FFAFA3",1.046f,1.138f,1.46f,.159f,.157f,.149f);
        S("FFE6BA",1.046f,1.186f,1.46f,.174f,.047f,.157f);
        S("FA798E",1.046f,1.147f,1.384f,.045f,.044f,.018f);
        for(int i=-2;i<=2;i++)
            S(i%2==0?"57BEAF":"99DC9E",1.046f+.035f*i,1.29f-.026f*Mathf.Abs(i),1.46f-.006f*i,.059f,.195f,.069f,-27*i);
        // Notebooks stacked beside the keyboard.
        for(int i=0;i<2;i++){
            B(books[i],.223f,.475f+i*.049f,.977f,.13f,.045f,.219f,.009f);
            B(white,.223f,.475f+i*.049f,.864f,.11f,.024f,.006f);
        }
        B("FFE4A6",.222f,.549f,.96f,.076f,.007f,.089f,.002f,0,0,12);
        B("FC798B",.257f,.551f,.927f,.013f,.008f,.154f,.003f,0,0,-9);
        B("FFF2A7",.346f,.577f,1.202f,.066f,.077f,.009f,.004f,-9);
        B("FF989B",.341f,.613f,1.193f,.03f,.018f,.008f,.002f,-9);
        for(int i=0;i<2;i++)B("~D99779",.347f,.569f+.013f*i,1.192f,.041f,.004f,.002f,0,-9);
        m.Group(cabin,"Study · pot and stationery");
        S("!FFF2AE",1.04f,.711f,1.122f,.212f,.151f,.207f);
        light=m.Group(cabin,"Reading lamp");
        screen=m.Print(cabin,"Reef display","Display",1,1,(u,v)=>new Vector3(.347f+u*.536f,.874f-v*.284f,1.201f),true);
        Whale(0,0,0,.76f);
        fish=m.Group(cabin,"Whale sprite");
        fish.localPosition=new Vector3(.615f,.73f,1.13f);
        m.Star("!FFE16A",0,0,0,.06f);
        prize=m.Group(cabin,"Catch a star");
        prize.gameObject.SetActive(false);
    }
    void Accessories()
    {
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*1.34f;

            S("FC9D83",x,.16f,.188f,.382f,.391f,.38f);
            S(cream,x,.28f,.188f,.407f,.097f,.409f);
            S("EEBB83",x,.027f,.188f,.347f,.071f,.352f);
            S("FFF2D8",x,.193f,.188f,.391f,.044f,.391f);
            for(int i=-2;i<=2;i++){
                float a=.508f*i;
                S("FFE9B0",x+.19f*Mathf.Sin(a),.135f,.188f-.189f*Mathf.Cos(a),.027f,.027f,.027f);
            }
            for(int i=-2;i<=2;i++)S(i%2==0?"65BDAC":"A5DB81",x+i*.07f,.512f-.069f*Mathf.Abs(i),.187f-.022f*i,.126f,.473f,.142f,-24*i);
        }
        m.Group(cabin,"Plants");
    }
    public Transform pad,pencil,bowl;
    public Transform[] art;
    void Sketchbook(Transform parent)
    {
        B("365589",0,0,0,.415f,.302f,.025f,.012f);
        B("FFE4A1",0,0,-.012f,.397f,.283f,.014f,.006f);
        B("FFFAEE",0,0,-.022f,.374f,.254f,.009f,.004f);
        for(int i=-3;i<=3;i++)B("DA775E",i*.049f,.136f,-.019f,.014f,.046f,.031f,.006f);
        pad=m.Group(parent,"Watercolour pad");
        art=new Transform[5];
        S("6296EA",-.02f,0,-.032f,.203f,.138f,.011f);
        art[0]=m.Group(pad,"Blue wash");
        S("9DDEFF",-.03f,-.032f,-.04f,.166f,.061f,.009f);
        S("5684DB",.086f,.024f,-.04f,.082f,.03f,.009f,37);
        S("5684DB",.119f,.049f,-.04f,.055f,.034f,.009f,-31);
        art[1]=m.Group(pad,"Fins");
        S(ink,-.071f,.012f,-.049f,.024f,.027f,.009f);
        S(coral,-.06f,-.011f,-.048f,.037f,.013f,.006f);
        S("4274BA",.018f,-.017f,-.048f,.054f,.024f,.007f,-28);
        art[2]=m.Group(pad,"A little whale");
        m.Pendant(gold,-.139f,.067f,-.039f,.027f,14);
        m.Pendant(gold,.131f,-.045f,-.039f,.025f);
        art[3]=m.Group(pad,"Sparkles");
        for(int i=0;i<9;i++)m.Line(blue,-.155f+i*.034f,-.093f+.008f*(i%2),-.04f,-.121f+i*.034f,-.093f+.008f*((i+1)%2),.009f);
        art[4]=m.Group(pad,"Tide");
        B("FFAC3D",0,0,0,.023f,.197f,.024f,.005f);
        B("F25F7F",0,-.093f,0,.024f,.033f,.025f,.005f);
        S("FFDCAC",0,.103f,0,.022f,.05f,.022f);
        S(ink,0,.128f,0,.014f,.021f,.014f);
        pencil=m.Group(parent,"Wax crayon");
        pad.gameObject.SetActive(false);pencil.gameObject.SetActive(false);
    }
    void Snacks(Transform parent)
    {
        Sketchbook(parent);
        m.RiceBowl();
        bowl=m.Group(parent,"Star porcelain · supper");
        var steam=new GameObject("Steam");
        steam.transform.SetParent(bowl,false);
        steam.transform.localPosition=new Vector3(0,.159f,-.04f);
        var patch=new Mesh{name="Steam plane"};
        patch.vertices=new[]{new Vector3(-.154f,-.104f,0),new Vector3(.154f,-.104f,0),new Vector3(-.154f,.104f,0),new Vector3(.154f,.104f,0)};
        patch.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
        patch.triangles=new[]{0,2,1,1,2,3};
        steam.AddComponent<MeshFilter>().sharedMesh=patch;
        steam.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Harbor/Steam"));
        bowl.gameObject.SetActive(false);
        B("5E7ED7",0,0,0,.334f,.189f,.024f,.01f);
        for(int i=-1;i<=1;i+=2)
        {
            B(white,i*.078f,.013f,.018f,.15f,.179f,.027f,.008f,0,0,-12*i);
            B("6F92DE",i*.078f,0,-.016f,.15f,.184f,.018f,.008f,0,0,12*i);
        }
        m.Star("FFF2B1",.074f,0,-.043f,.046f);
        book=m.Group(parent,"Ocean stories");
        S("FFBC56",0,0,0,.22f,.139f,.1f);
        S("EC8840",.109f,0,0,.08f,.118f,.079f);
        S("6B433B",-.054f,.014f,-.046f,.022f,.022f,.017f);
        for(int i=0;i<3;i++)B("DA7935",i*.032f,-.001f,-.049f,.009f,.068f,.009f,0,-18);
        cake=m.Group(parent,"Fish cake");
        S(white,0,-.072f,0,.265f,.029f,.217f);
        B("FFD96A",0,-.009f,0,.187f,.116f,.171f,.047f);
        S("C9653A",0,.045f,0,.167f,.038f,.151f);
        S("FFF7ED",0,.072f,0,.081f,.061f,.083f);
        S("F85276",.018f,.1f,0,.05f,.052f,.05f);
        pudding=m.Group(parent,"Pudding");
        B(ink,0,0,0,.423f,.032f,.105f,.014f);
        S(coral,.135f,.032f,0,.118f,.062f,.078f,34);
        S(coral,.233f,.018f,0,.117f,.062f,.078f,-26);
        band=m.Group(parent,"Snack disguise");
        foreach(var t in new[]{book,cake,pudding,band})t.gameObject.SetActive(false);
    }
}
