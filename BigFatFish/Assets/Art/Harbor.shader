Shader "BigFatFish/Harbor"
{
 Properties {
  _MainTex ("Color", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  _Shade ("Shade", Range(0,1)) = 0.2
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local __ CABIN_COLOR
   #include "UnityCG.cginc"
   struct output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 normal:TEXCOORD1; fixed4 tint:COLOR; };
   sampler2D _MainTex;
   fixed4 _Color;
   half _Shade;
   output vert(appdata_full v) {
    output o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.tint=1;
    #ifdef CABIN_COLOR
    o.tint=v.color;
    #endif
    return o;
   }
   fixed4 frag(output i):SV_Target {
    fixed4 c=tex2D(_MainTex,i.uv)*_Color*i.tint;
    clip(c.a-0.45);
    half l=dot(normalize(i.normal),half3(-.48,.75,-.45));
    half shadow=1-smoothstep(-.65,.48,l);
    return fixed4(c.rgb*(1-_Shade*half3(1,.87,.55)*shadow),1);
   }
   ENDCG
  }
 }
}
