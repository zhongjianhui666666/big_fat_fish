Shader "BigFatFish/Harbor"
{
 Properties {
  _Ink("Ink", Float)=.0035
  _MainTex("Surface", 2D)="white" {}
  _Luminous("Self lit", Float)=0
  _Fabric("Fabric dye", Color)=(1,1,1,0)
 }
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
   #pragma multi_compile_local __ FISH_FABRIC
   half4 _Fabric;
   struct Out {float4 pos:SV_POSITION;half3 normal:TEXCOORD0;fixed4 tint:COLOR;float3 world:TEXCOORD1;float2 uv:TEXCOORD2;};
   half _RoomNight,_Luminous;
   float4 _PetShadow,_RugBounds;
   sampler2D _MainTex;
   Out vert(appdata_full v){
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.tint=v.color;
    o.uv=v.texcoord.xy;
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   float spot(float2 delta,float2 radius){
    float2 d=delta/radius;
    return exp(-dot(d,d));
   }
   half4 frag(Out i):SV_Target {
    float3 p=i.world;
    half3 n=normalize(i.normal);
    half3 base=tex2D(_MainTex,i.uv).rgb*i.tint.rgb;
    #ifdef FISH_FABRIC
    half luma=dot(base,half3(.25,.56,.19));
    base=lerp(_Fabric.rgb*(.37+.85*luma),half3(1,.98,.94),.84*smoothstep(_Fabric.a,1,luma));
    #endif
    if(_Luminous>.5 || i.tint.a<.2){
     if(_Luminous>.5&&p.z>1.5&&i.uv.y<.45){
      float gleam=sin(_Time.y*2.3+17*i.uv.x+11*i.uv.y);
      base+=.22*saturate(gleam)*smoothstep(.72,.94,base.g);
     }
     return half4(base,1);
    }
    half l=dot(n,half3(.5,.78,-.38));
    half shade=1-smoothstep(.05,.3,l);
    half3 rgb=base*(.89+.12*l-half3(.16,.145,.075)*shade);
    rgb+=half3(.073,.051,.03)*smoothstep(.69,1,l);
    float night=_RoomNight;
    float ao=0;
    float daylight=saturate(1-.26*abs(p.x+.2)-.09*abs(p.y-1));
    if(p.y<-.0005){
     // Footfall, furniture and the narrow woven rim have separate penumbras.
     float2 foot=p.xz-_PetShadow.xy;
     ao+=_PetShadow.w*(.47*spot(foot,float2(.26,.17))+.33*spot(foot,float2(.134,.098)))*(1-.65*_PetShadow.z);
     ao+=.82*spot(p.xz-float2(-.72,.91),float2(.59,.53));
     ao+=.63*spot(p.xz-float2(.76,1.05),float2(.52,.46));
     ao+=.56*spot(float2(abs(p.x)-1.34,p.z-.18),float2(.254,.217));
     ao+=.32*spot(float2(abs(p.x+.665)-.467,p.z-.63),float2(.084,.095));
     ao+=.31*spot(float2(abs(p.x-.675)-.456,p.z-.86),float2(.085,.092));
     if(p.y<-.007){
      float2 underRug=(p.xz-_RugBounds.xy)/_RugBounds.zw;
      ao+=.29*(1-smoothstep(.965,1.066,length(underRug)));
      float grain=p.z*157+2*sin(7*p.x+11*p.z)+.6*sin(18*p.x+7*p.z);
      rgb+=.011*sin(grain)+.012*sin(grain*.52)+.004*sin(342*p.z);
     } else {
      rgb+=.011*sin(p.x*341)*sin(p.z*213);
      rgb-=.09*smoothstep(.976,1,length(2*i.uv-1));
     }
     float ray=p.x-.35*p.z-.3;
     daylight+=.24*spot(float2(ray,p.z),float2(.45,1.2));
     daylight+=.09*smoothstep(.69,.72,ray)*(1-smoothstep(.83,.9,ray));
    }else{
     // Warm contact shadows against wallpaper, the desktop and the pillow.
     if(p.z>1.67){
      ao+=.38*spot(p.xy-float2(-.06,1.06),float2(.37,.41));
      ao+=.35*spot(p.xy-float2(.83,1.01),float2(.41,.084));
      ao+=.37*spot(p.xy-float2(-.92,1.02),float2(.31,.117));
      daylight+=.29*spot(p.xy-float2(-.04,1.1),float2(.75,.69));
     }
     if(p.y>.44&&p.y<.474){
      ao+=.45*spot(p.xz-float2(.57,1.24),float2(.283,.18));
      ao+=.34*spot(p.xz-float2(.551,.947),float2(.218,.108));
      ao+=.42*spot(p.xz-float2(1.04,1.12),float2(.146,.126));
     }
     if(p.y>.36 && p.y<.47 && p.x<0 && _PetShadow.w<.5)
      ao+=.48*spot(p.xz-float2(-.6,.93),float2(.38,.19));
     if(p.x<-.7&&p.y>.37&&p.y<.5)ao+=.44*spot(p.xz-float2(-.955,1.28),float2(.16,.17));
     ao+=.27*(1-smoothstep(0,.26,p.y));
     rgb+=half3(.067,.055,.1)*pow(1-saturate(dot(n,half3(0,.386,-.922))),3);
    }
    rgb*=1-half3(.64,.59,.425)*saturate(ao);
    rgb*=.84+.18*daylight;
    rgb+=half3(.092,.071,.045)*saturate(daylight-.4);
    float3 lamp=p-float3(1.04,.69,1.1);
    float beam=exp(-6*dot(lamp,lamp));
    rgb*=lerp(half3(1,1,1),half3(.395,.458,.706),night);
    rgb+=half3(.58,.343,.104)*beam*(night+.055);
    rgb+=half3(.05,.106,.126)*night*spot(p.xy-float2(-.04,1.1),float2(.65,.55));
    if(night>.5){
     if(p.z>1.51){
      float t=abs(p.x)/1.46;
      float slope=UNITY_MATRIX_V[1].z/UNITY_MATRIX_V[1].y;
      float lower=1.871-.453*sin(floor(t*10+.5)*.314159)-slope*(p.z-1.44);
      float2 bulb=float2((frac(t*10+.5)-.5)*.146,p.y-lower);
      rgb+=half3(.48,.28,.043)*spot(bulb,float2(.061,.068));
      rgb+=half3(.34,.17,.046)*spot(float2(abs(p.x)-.475,p.y+slope*(p.z-1.454)-(p.x>0?1.147:1.05)),float2(.11,.11));
     }
     if(p.y<.51) rgb+=half3(.32,.18,.05)*spot(p.xz-float2(1.04,1.122),float2(.25,.29));
    }
    return half4(rgb,1);
   }
   ENDCG
  }
 }
}
