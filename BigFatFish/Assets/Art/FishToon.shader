Shader "BigFatFish/FishToon"
{
 Properties {
  _MainTex("Paint",2D)="white"{}
  _Mask("Outline mask",2D)="white"{}
  _Lit("Lit",Vector)=(1,1,1,1)
  _Shade("Shade",Vector)=(1,1,1,1)
  _Ink("Ink",Vector)=(.025,.035,.09,1)
  _Width("Outline width",Float)=.002
  _Rosy("Blush",Range(0,1))=0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Ink"
   Cull Front
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Width;
   float4 _Ink;
   sampler2D _Mask;
   float4 vert(appdata_base v):SV_POSITION
   {
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float mask=tex2Dlod(_Mask,float4(v.texcoord.xy,0,0)).r;
    p+=UnityObjectToWorldNormal(v.normal)*(_Width*mask);
    return UnityWorldToClipPos(p);
   }
   fixed4 frag():SV_Target {clip(_Width-.00001);return _Ink;}
   ENDCG
  }
  Pass {
   Name "Paint"
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Varying {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 normal:TEXCOORD1; float3 world:TEXCOORD2;float2 skin:TEXCOORD3;};
   sampler2D _MainTex;
   half4 _Shade,_Lit;
   half _RoomNight,_Rosy;
   Varying vert(appdata_full v)
   {
    Varying o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.uv=v.texcoord.xy;
    o.skin=v.texcoord1.xy;
    o.normal=UnityObjectToWorldNormal(v.normal);
    return o;
   }
   fixed4 frag(Varying i):SV_Target
   {
    half4 paint=tex2D(_MainTex,i.uv);
    clip(paint.a-.45);
    // Blender's point light transformed into the camera-facing Unity stage.
    float3 light=normalize(float3(4.197,5.904,-.118)-i.world);
    half ndl=dot(normalize(i.normal),light);
    half t=saturate((ndl-.10h)*5);
    half3 tint=lerp(_Shade.rgb,_Lit.rgb,t);
    half3 rgb=GammaToLinearSpace(paint.rgb)*tint;
    half3 fill=lerp(half3(1,1,1),half3(.83,.85,1),_RoomNight);
    half3 colour=LinearToGammaSpace(rgb);
    if(_Rosy>.001h){
     float2 cheek=(float2(abs(i.skin.x),i.skin.y)-float2(.122,.504))/float2(.043,.024);
     half blush=1-smoothstep(.18,1.38,dot(cheek,cheek));
     half hatch=smoothstep(.75,.97,cos(cheek.x*17-cheek.y*3))*(1-smoothstep(.14,.44,dot(cheek,cheek)));
     colour=lerp(colour,half3(1,.386,.459),_Rosy*(.39*blush+.27*hatch)*smoothstep(.52,.88,colour.r));
    }
    return half4(colour*fill,1);
   }
   ENDCG
  }
 }
}
