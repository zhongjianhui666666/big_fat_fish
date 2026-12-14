Shader "BigFatFish/Harbor"
{
 Properties { _Ink("Ink", Float)=.003 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Front
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Ink;
   struct V {float4 pos:SV_POSITION;fixed4 color:COLOR;};
   V vert(appdata_full v) {
    V o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    p+=UnityObjectToWorldNormal(v.normal)*_Ink*step(.95,v.color.a);
    p.z+=.002;
    o.pos=UnityWorldToClipPos(p);
    o.color=fixed4(v.color.rgb*half3(.4,.42,.51)+half3(.04,.045,.12),v.color.a);
    return o;
   }
   fixed4 frag(V i):SV_Target {clip(i.color.a-.95);return i.color;}
   ENDCG
  }
  Pass {
   Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Out {float4 pos:SV_POSITION;half3 normal:TEXCOORD0;fixed4 tint:COLOR;float3 world:TEXCOORD1;};
   half _RoomNight;
   Out vert(appdata_full v){
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.tint=v.color;
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   half4 frag(Out i):SV_Target {
    half l=dot(normalize(i.normal),half3(.48,.79,-.37));
    half shade=1-smoothstep(.03,.31,l);
    half light=1-step(.3,i.tint.a);
    half3 rgb=i.tint.rgb*(1-half3(.19,.155,.085)*shade);
    float3 p=i.world;
    half night=_RoomNight;
    float2 d=(p.xy-float2(-.1,1.15))*float2(1.1,1.5);
    rgb*=.93+.075*exp(-dot(d,d));
    rgb+=half3(.038,.026,.014)*saturate(l);
    rgb*=lerp(half3(1,1,1),half3(.43,.49,.72),night);
    float3 lamp=p-float3(1.04,.85,1.1);
    rgb+=half3(.45,.24,.075)*exp(-4*dot(lamp,lamp))*night;
    rgb=lerp(rgb,i.tint.rgb,light);
    return half4(rgb,1);
   }
   ENDCG
  }
 }
}
