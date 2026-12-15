Shader "BigFatFish/Frost" {
Properties { _MainTex ("Room", 2D) = "white" {} }
SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float2 _Axis;
 half4 frag(v2f_img i):SV_Target {
    float2 d=_MainTex_TexelSize.xy*_Axis;
    half4 c=tex2D(_MainTex,i.uv)*.227027;
    c+=(tex2D(_MainTex,i.uv+1.384615*d)+tex2D(_MainTex,i.uv-1.384615*d))*.316216;
    c+=(tex2D(_MainTex,i.uv+3.230769*d)+tex2D(_MainTex,i.uv-3.230769*d))*.070270;
    return half4(c.rgb,1);
 }
 ENDCG
 }
}
}
