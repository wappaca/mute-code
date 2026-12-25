// なあ、これ✊やろうぜ：バリアのドーム（ふちが光る半透明の球）
Shader "Naakore/Dome"
{
 Properties { _Color ("Color", Color) = (.4,.75,1,1) }
 SubShader
 {
  Tags { "RenderType"="Transparent" "Queue"="Transparent+20" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   fixed4 _Color;
   struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; float h : TEXCOORD2; };
   v2f vert (appdata_base v)
   { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wn = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.h = v.vertex.y; return o; }
   fixed4 frag (v2f i) : SV_Target
   {
    float3 n = normalize(i.wn), V = normalize(_WorldSpaceCameraPos - i.wp);
    float f = pow(1 - saturate(dot(n, V)), 2.2);
    float s = pow(saturate(dot(n, normalize(normalize(float3(-.42, .8, -.42)) + V))), 60);
    float band = smoothstep(.10, 0, i.h) * .6;
    float a = saturate(.16 + f * .85 + band + s) * _Color.a;
    return fixed4(lerp(_Color.rgb, float3(1, 1, 1), saturate(f * .45 + s + band * .5)), a);
   }
   ENDCG
  }
 }
}
