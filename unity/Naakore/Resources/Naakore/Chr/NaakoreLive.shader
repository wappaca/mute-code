// なあ、これ✊やろうぜ：うごくイラスト（色の絵＋すきとおり具合の絵。_Flash は白く光る量）
Shader "Naakore/Live"
{
 Properties { _MainTex ("Color", 2D) = "white" {} _Flash ("Flash", Color) = (1,1,1,0) _Tone ("Tone", Color) = (1,1,1,1) }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex; fixed4 _Flash, _Tone;
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
   v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; return o; }
   fixed4 frag(v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv); c.a *= i.c.a * _Tone.a; c.rgb = lerp(c.rgb * _Tone.rgb, _Flash.rgb, _Flash.a); return c; }
   ENDCG
  }
 }
}
