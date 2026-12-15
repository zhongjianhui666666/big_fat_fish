Shader "BigFatFish/SupperSteam"
{
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   float wisp(float2 uv,float x,float phase){
    float t=_Time.y*2.6+phase;
    float drift=.052*sin(uv.y*8-t)+.021*sin(uv.y*12-1.6*t);
    float dx=(uv.x-x-drift)/(.036+.059*uv.y);
    float spread=exp(-dx*dx);
    return spread*(.76+.24*sin(uv.y*7-t));
   }
   fixed4 frag(v2f_img i):SV_Target {
    float2 p=i.uv;
    float fade=smoothstep(.015,.15,p.y)*(1-smoothstep(.22,.93,p.y));
    float steam=wisp(p,.26,2.1)+wisp(p,.72,4.5)+.4*wisp(p,.48,0);
    return fixed4(1,.98,.925,.29*steam*fade);
   }
   ENDCG
  }
 }
}
