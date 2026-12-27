// なあ、これ✊やろうぜ：色の絵と、すきとおり具合の絵を1枚にまとめる
Shader "Hidden/Naakore/LiveMerge"
{
 Properties { _MainTex ("Color", 2D) = "white" {} _Alpha ("Alpha", 2D) = "white" {} }
 SubShader { Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Alpha;
   fixed4 frag(v2f_img i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb, tex2D(_Alpha, i.uv).r); }
   ENDCG
  }
 }
}
