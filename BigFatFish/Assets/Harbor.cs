using UnityEngine;

// World units are metres. The furniture also supplies the interaction bounds.
public sealed class Harbor
{
    public Transform cabin,shadow,screen,book,cake,pudding,band,fish,moon,sun,light,rug,prize;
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
        S("~6298BD",0,0,0,.64f,.003f,.41f);
        S("~578BB5",0,.001f,0,.405f,.003f,.23f);
        shadow=m.Group(parent,"Foot shadow");
    }

    void Shell()
    {
        B("~FDE9D7",0,1.55f,1.72f,8,4,.04f,0);
        for(int i=-17;i<=17;i++)
        {
            float x=i*.19f;
            B("~FADECF",x,1.7f,1.697f,.018f,2.7f,.003f,0);
            B(i%2==0?"~A8D6EF":"~B4DFF4",x,.245f,1.64f,.187f,.51f,.087f,.01f);
            B(i%2==0?"~FAD6B5":"~FFE3C3",0,-.035f,i*.227f,8,.046f,.224f,0);
            for(int j=-1;j<=1;j++)
                B("~E2B192",j*1.36f+(i%3)*.455f,-.0116f,i*.227f,.004f,.0006f,.222f,0);
        }
        B("~D39F85",0,-.08f,0,8,.09f,8,0);
        B("~779CD7",0,.484f,1.576f,8,.069f,.087f);
        B(white,0,.53f,1.57f,8,.054f,.115f);
        B(white,0,.025f,1.569f,8,.09f,.09f);
        m.Group(cabin,"Painted wall");
        // Elliptical woven rug with double piping and little compass marks.
        S("~D1A18F",0,-.012f,-.54f,2.22f,.008f,1.66f);
        S("~5166AC",0,-.009f,-.54f,2.19f,.009f,1.63f);
        S("~FFFCDE",0,-.007f,-.54f,2.12f,.009f,1.56f);
        S("~6DB2E3",0,-.005f,-.54f,2.05f,.009f,1.5f);
        S("~C3F7F8",0,-.003f,-.54f,1.83f,.009f,1.33f);
        S("~94DAF0",0,-.001f,-.54f,1.78f,.009f,1.28f);
        for(int i=0;i<36;i++){
            float a=i*Mathf.PI/18;
            S("~FFF5CD",.971f*Mathf.Sin(a),.001f,-.54f+.708f*Mathf.Cos(a),.032f,.004f,.03f);
        }
        rug=m.Group(cabin,"Rug");
        // Two scalloped strings of warm fairy lights.
        for(int side=-1;side<=1;side+=2)
        {
            float Y(float t)=>1.873f-.423f*Mathf.Sin(t*Mathf.PI);
            for(int i=0;i<20;i++)
            {
                float x=i*.073f*side,y=Y(i*.05f);
                m.Line("~936887",x,y,1.45f,x+.073f*side,Y((i+1)*.05f),.009f);
                if(i%2==0)S("!FFE58B",x,y-.021f,1.44f,.052f,.064f,.052f);
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*.475f,y=side==1?1.147f:1.05f;
            String(wood,x,1.512f,y,1.49f);
            S(coral,x,y+.09f,1.47f,.035f,.035f,.035f);
            m.Star("!FFD165",x,y,1.462f,.067f,12);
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
        // Ocean bands follow the circular rim.
        for(int i=0;i<51;i++){
            float dx=(i-25)*.01245f;
            float low=y-Mathf.Sqrt(.317f*.317f-dx*dx),high=y-.05f+.012f*Mathf.Cos(dx*30);
            if(high>low)B("~409ED9",x+dx,(low+high)/2,1.547f,.0126f,high-low,.008f,0);
            high=y-.142f+.015f*Mathf.Sin(dx*32);
            if(high>low)B("~59C8E0",x+dx,(low+high)/2,1.532f,.0126f,high-low,.008f,0);
        }
        for(int i=0;i<2;i++){
            float cx=x+(i==0?-.166f:.126f),cy=y+(i==0?.105f:.028f);
            S(white,cx,cy,1.535f,.208f,.042f,.023f);
            S(white,cx-.02f,cy+.025f,1.53f,.095f,.07f,.022f);
            S(white,cx+.026f,cy+.019f,1.53f,.078f,.057f,.022f);
        }
        B("~D3FFFF",x-.112f,y-.132f,1.52f,.091f,.007f,.005f);
        B("~D3FFFF",x+.127f,y-.195f,1.52f,.103f,.007f,.005f);
        // Cloud-shaped trim above the bed.
        for(int i=0;i<4;i++){
            S(white,-1.055f+.114f*i,1.053f+(i==1?.055f:0),1.592f,.218f,i==1?.245f:.16f,.065f);
        }
        for(int i=0;i<3;i++){
            float xx=-1.036f+i*.15f,bot=.85f-(i%2)*.082f;
            String("DFAE77",xx,1.04f,bot,1.549f);
            m.Star(i==1?coral:gold,xx,bot,1.53f,.058f,9);
        }
        m.Group(cabin,"Porthole and mobile");
        S("!FFDA68",.08f,1.245f,1.534f,.148f,.148f,.02f);
        sun=m.Group(cabin,"Sun");
        S("!FFFFD5",.08f,1.245f,1.535f,.15f,.15f,.02f);
        S("79D8F8",.115f,1.266f,1.516f,.127f,.127f,.017f);
        moon=m.Group(cabin,"Moon");
    }
    void Whale(float x,float y,float z,float s)
    {
        S(blue,x,y,z,.274f*s,.186f*s,.182f*s);
        S("E3F7FF",x,y-.038f*s,z-.038f*s,.255f*s,.111f*s,.13f*s);
        S(blue,x+.137f*s,y+.028f*s,z,.131f*s,.058f*s,.06f*s,35);
        S(blue,x+.153f*s,y+.059f*s,z,.083f*s,.049f*s,.086f*s,-33);
        S(ink,x-.06f*s,y+.004f*s,z-.086f*s,.019f*s,.023f*s,.019f*s);
        S(coral,x-.04f*s,y-.014f*s,z-.089f*s,.035f*s,.013f*s,.01f*s);
        S("74BDEF",x+.02f*s,y-.021f*s,z-.096f*s,.075f*s,.044f*s,.028f*s,-24);
    }
    void Bedstead()
    {
        S("~E6B49E",-.69f,-.011f,.99f,1.33f,.006f,1.21f);
        foreach(float x in new[]{-1.131f,-.198f})
        foreach(float z in new[]{.632f,1.397f})B(wood,x,.074f,z,.089f,.164f,.087f,.02f);
        B("CE825F",-.674f,.144f,1.01f,1.135f,.112f,.994f,.041f);
        B("FFD59F",-.674f,.188f,1.01f,1.167f,.085f,1.011f,.031f);
        B("FDBF91",-1.192f,.367f,1.01f,.09f,.571f,1.012f,.042f);
        B("FFE5C3",-1.135f,.404f,1.01f,.061f,.425f,.899f,.03f);
        B(white,-.632f,.269f,1.01f,1.054f,.159f,.956f,.072f);
        B("B2B2F2",-.482f,.324f,.998f,.738f,.159f,1.01f,.072f);
        B("777CCD",-.482f,.278f,.505f,.73f,.16f,.066f,.032f);
        B("DDD7FF",-.8f,.401f,.998f,.157f,.071f,1.018f,.035f);
        B("DDD7FF",-.8f,.301f,.488f,.157f,.241f,.053f,.021f);
        for(int i=0;i<4;i++)m.Star("FFEFBA",-.656f+i*.147f,.272f,.461f,.037f,12);
        for(int i=0;i<4;i++)for(int j=0;j<3;j++)
            B("~F0E6FF",-.66f+.144f*i,.404f,.662f+.294f*j,.043f,.004f,.045f,0,0,0,45);
        B("FFF4ED",-1.002f,.393f,1,.25f,.132f,.714f,.062f,-9);
        B("FFD1CB",-1.007f,.422f,1.27f,.264f,.155f,.324f,.076f,-8);
        Whale(-.924f,.533f,1.303f,1.04f);
        m.Group(cabin,"Bed · blue whale");
    }
    void Study()
    {
        S("~E6B49E",.693f,-.011f,1.06f,1.27f,.005f,.853f);
        foreach(float x in new[]{.22f,1.13f})
        foreach(float z in new[]{.863f,1.373f})B(wood,x,.196f,z,.067f,.398f,.065f,.016f);
        B("FFE3BA",1.031f,.219f,1.102f,.294f,.357f,.554f,.023f);
        for(int i=0;i<3;i++){
            B("FFFAEE",1.03f,.114f+.107f*i,.803f,.263f,.097f,.051f,.015f);
            S(gold,1.03f,.114f+.107f*i,.762f,.043f,.043f,.046f);
        }
        B(wood,.679f,.378f,1.108f,1.072f,.071f,.662f,.023f);
        B(cream,.679f,.419f,1.108f,1.105f,.065f,.692f,.022f);
        B("A2D6F6",.596f,.46f,1.01f,.63f,.012f,.343f,.005f);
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
        B(gold,1.041f,.483f,1.124f,.18f,.052f,.173f,.025f);
        B(wood,1.041f,.613f,1.124f,.024f,.241f,.022f);
        S("FFD471",1.04f,.745f,1.122f,.239f,.199f,.224f);
        S(gold,1.04f,.847f,1.122f,.042f,.04f,.038f);
        B("FFF2D9",.869f,1.04f,1.481f,.789f,.061f,.226f,.016f);
        for(int i=0;i<5;i++){
            float h=.164f+(i%3)*.044f;
            float x=.581f+i*.073f;
            B(books[i],x,1.07f+h*.5f,1.477f,.07f,h,.145f,.009f);
            B(cream,x,1.126f,1.402f,.06f,.012f,.005f);
        }
        S("FFAFA3",1.046f,1.138f,1.46f,.159f,.157f,.149f);
        for(int i=-2;i<=2;i++)
            S(i%2==0?"57BEAF":"99DC9E",1.046f+.035f*i,1.29f-.026f*Mathf.Abs(i),1.46f-.006f*i,.059f,.195f,.069f,-27*i);
        // Notebooks stacked beside the keyboard.
        for(int i=0;i<2;i++){
            B(books[i],.223f,.475f+i*.049f,.977f,.13f,.045f,.219f,.009f);
            B(white,.223f,.475f+i*.049f,.864f,.11f,.024f,.006f);
        }
        m.Group(cabin,"Study · coral keyboard");
        S("!FFF2AE",1.04f,.711f,1.122f,.212f,.151f,.207f);
        light=m.Group(cabin,"Reading lamp");
        B("!64CBED",.615f,.732f,1.203f,.536f,.284f,.009f);
        B("!5483D7",.615f,.619f,1.196f,.533f,.058f,.009f);
        for(int i=0;i<4;i++)S("!FAFFFA",.432f+i*.097f,.751f+Mathf.Sin(4*i)*.079f,1.194f,.019f,.019f,.009f);
        screen=m.Group(cabin,"Reef display");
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
            S("~BC9284",x,-.011f,.188f,.431f,.004f,.418f);
            S("FC9D83",x,.16f,.188f,.382f,.391f,.38f);
            S(cream,x,.28f,.188f,.407f,.097f,.409f);
            for(int i=-2;i<=2;i++)S(i%2==0?"65BDAC":"A5DB81",x+i*.07f,.512f-.069f*Mathf.Abs(i),.187f-.022f*i,.126f,.473f,.142f,-24*i);
        }
        m.Group(cabin,"Plants");
    }
    void Snacks(Transform parent)
    {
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
