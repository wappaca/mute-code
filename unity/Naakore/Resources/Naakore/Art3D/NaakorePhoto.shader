// なあ、これ✊やろうぜ：カードの1マスに、写真と枠を重ねる（NaakorePhoto.cs）
Shader "Hidden/Naakore/Photo"
{
 Properties { _MainTex ("Photo", 2D) = "white" {} _Over ("Over", 2D) = "black" {} _Cell ("Cell (center, half)", Vector) = (0,0,1,1) _Fit ("Fit", Vector) = (1,1,0,0) }
 SubShader { Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha, Zero One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Over; float4 _Cell, _Fit;
   fixed4 frag(v2f_img i) : SV_Target
   {
    float2 q = (i.uv - _Cell.xy) / _Cell.zw; float2 px = abs(i.uv - _Cell.xy) * 2048 - (_Cell.zw * 2048 - 26); float d = length(max(px, 0)) + min(max(px.x, px.y), 0) - 26; // 角の丸い四角
    float3 c = tex2Dlod(_MainTex, float4(q * .5 * _Fit.xy + .5, 0, 0)).rgb; fixed4 o = tex2Dlod(_Over, float4(i.uv, 0, 0)); c = lerp(c, o.rgb, o.a); c *= 1 - .22 * smoothstep(-5, 0, d);
    return fixed4(c, saturate(.5 - d));
   }
   ENDCG
  }
 }
}
