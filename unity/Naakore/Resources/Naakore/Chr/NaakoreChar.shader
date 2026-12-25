// なあ、これ✊やろうぜ：立体キャラ用のアニメ塗り（ふち線＋2段の影）。照明は置かなくてよい
Shader "Naakore/Char"
{
 Properties { _MainTex ("Texture", 2D) = "white" {} _Outline ("Outline", Float) = .0022 _Flash ("Flash", Color) = (1,1,1,0) }
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Outline; float4 _Flash;
 struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
 float3 Work (float3 c)
 {
  #ifdef UNITY_COLORSPACE_GAMMA
  return c;
  #else
  return GammaToLinearSpace(c);
  #endif
 }
 ENDCG
 SubShader
 {
  Tags { "RenderType"="TransparentCutout" "Queue"="Geometry+10" }
  Pass
  {
   Cull Front
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
   v2f vert (appdata v)
   {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv;
    float3 n = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal)); float2 d = n.xy / max(length(n.xy), 1e-3);
    d.x *= _ScreenParams.y / _ScreenParams.x; o.pos.xy += d * _Outline * v.color.g * o.pos.w;
    // ふち線を少し奥へ：髪の束どうしの間など、内側には線を出さない
    float3 w = mul(unity_ObjectToWorld, v.vertex).xyz + normalize(UNITY_MATRIX_V[2].xyz) * -.16; float4 q = mul(UNITY_MATRIX_VP, float4(w, 1)); o.pos.z = q.z / q.w * o.pos.w; return o;
   }
   fixed4 frag (v2f i) : SV_Target
   {
    fixed4 t = tex2D(_MainTex, i.uv); clip(t.a - .5);
    return fixed4(lerp(t.rgb * t.rgb * Work(float3(.62, .5, .66)), _Flash.rgb, _Flash.a), 1);
   }
   ENDCG
  }
  Pass
  {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float soft : TEXCOORD2; };
   v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal); o.soft = v.color.r; return o; }
   fixed4 frag (v2f i, float face : VFACE) : SV_Target
   {
    fixed4 t = tex2D(_MainTex, i.uv); clip(t.a - .5);
    float3 n = normalize(i.n) * (face < 0 ? -1 : 1);
    float d = dot(n, normalize(float3(-.4, .75, -.6)));
    float k = smoothstep(.02, .2, d); k = lerp(k, 1, i.soft * .8);
    float3 c = t.rgb * lerp(Work(float3(.66, .58, .78)), float3(1, 1, 1), k);
    float rim = pow(saturate(1 - abs(n.z)), 4) * saturate(n.x * .7 + n.y * .5 + .1); // 右上のふちの光
    c += rim * Work(float3(.38, .42, .55)) * (1 - i.soft);
    return fixed4(lerp(c, _Flash.rgb, _Flash.a), 1);
   }
   ENDCG
  }
 }
}
