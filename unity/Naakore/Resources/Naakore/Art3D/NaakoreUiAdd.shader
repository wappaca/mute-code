// UI用：光を足して描く（粒・光の筋）
Shader "Naakore/UiAdd"
{
 Properties { [PerRendererData] _MainTex ("Tex", 2D) = "white" {} }
 SubShader
 {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
  Cull Off ZWrite Off Lighting Off ZTest [unity_GUIZTestMode] Blend SrcAlpha One
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct a { float4 v : POSITION; float4 c : COLOR; float2 u : TEXCOORD0; };
   struct f { float4 v : SV_POSITION; fixed4 c : COLOR; float2 u : TEXCOORD0; };
   f vert (a i) { f o; o.v = UnityObjectToClipPos(i.v); o.c = i.c; o.u = i.u; return o; }
   fixed4 frag (f i) : SV_Target { return tex2D(_MainTex, i.u) * i.c; }
   ENDCG
  }
 }
}
