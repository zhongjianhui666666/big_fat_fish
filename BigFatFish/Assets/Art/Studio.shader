Shader "BigFatFish/Studio"
{
 Properties {
  _Foot("Floor",Vector)=(0,0,0,0)
  _Hearts("Lives",Float)=0
 }
 SubShader {
  Tags {"Queue"="Background"}
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Foot;
   float _Hearts;
   struct Out {float4 pos:SV_POSITION;float2 coord:TEXCOORD0;};
   Out vert(appdata_base v)
   {
    Out o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.coord=UnityObjectToViewPos(v.vertex).xy;
    return o;
   }
   float heart(float2 uv)
   {
    float2 cell=abs(floor(uv+.5));
    float row=floor(uv.y+.5);
    return step(cell.y,3)*step(cell.x,min(3,row+3))*step(cell.x,6-row)
      *(1-step(2.5,row)*(1-step(.5,cell.x)))*(1-step(2.5,row)*step(2.5,cell.x));
   }
   fixed4 frag(Out i):SV_Target
   {
    float2 p=i.coord;
    float2 q=p*float2(1.72,1.45);
    float light=exp(-dot(q,q));
    float3 col=lerp(float3(.813,.86,.98),float3(1,.995,1),light);
    col+=float3(.11,.065,.02)*smoothstep(.22,.69,-p.y);
    float2 d=(p-_Foot.xy)*float2(3.45,26);
    col-=float3(.14,.12,.09)*exp(-dot(d,d))*(1-.6*_Foot.z);
    d*=float2(1.84,2.6);
    col-=float3(.095,.10,.09)*exp(-dot(d,d))*(1-_Foot.z);
    if(_Hearts>0 && p.y>.47)
    {
     float slot=clamp(floor((p.x+.009)/.121+.5),-1,1);
     float2 uv=(p-float2(slot*.121-.009,.54))/.012;
     col=lerp(col,float3(.24,.27,.44),heart(uv+float2(0,.65)));
     col=lerp(col,slot<-.5 && _Hearts>1?float3(.96,.29,.41):float3(.60,.62,.78),heart(uv));
    }
    return float4(col,1);
   }
   ENDCG
  }
 }
}
