// なあ、これ✊やろうぜ：カード・テーブル・こぶし用。照明を置かなくても立体に見える（Blender で焼いた絵＋光のつや）
// Built-in でも URP でも動く（ふつうの1パスだけ）
Shader "Naakore/Solid"
{
 Properties
 {
  _MainTex ("Texture", 2D) = "white" {}
  _NrmTex ("Object Normal", 2D) = "white" {}
  _Color ("Color", Color) = (1,1,1,1)
  _UseN ("Use Normal", Float) = 0
  _NSign ("Normal Sign", Float) = 1
  _Round ("Round Shading", Float) = 0
  _Lit ("Tilt Light", Float) = 0
  _Spec ("Specular", Float) = 0
  _Gloss ("Gloss", Float) = 40
  _Rim ("Rim", Float) = 0
  _Dim ("Dim", Range(0,1)) = 0
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _NrmTex; float4 _MainTex_ST; fixed4 _Color;
   float _UseN, _NSign, _Round, _Lit, _Spec, _Gloss, _Rim, _Dim;
   struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; float3 wp : TEXCOORD2; fixed4 color : COLOR; };
   v2f vert (appdata v)
   {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    o.wn = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.color = v.color; return o;
   }
   float3 ToWork (float3 c) // 頂点の色は sRGB で入っている
   {
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
   }
   fixed4 frag (v2f i) : SV_Target
   {
    float3 n = normalize(i.wn);
    if (_UseN > .5)
    {
     float3 r = tex2D(_NrmTex, i.uv).rgb;
     #ifndef UNITY_COLORSPACE_GAMMA
     r = LinearToGammaSpace(r); // sRGB あつかいで読まれるので元に戻す
     #endif
     r = r * 2 - 1;
     n = normalize(mul((float3x3)unity_ObjectToWorld, float3(r.x * _NSign, r.z * _NSign, r.y)));
    }
    float3 c = tex2D(_MainTex, i.uv).rgb * ToWork(i.color.rgb) * _Color.rgb;
    float3 V = normalize(_WorldSpaceCameraPos - i.wp);
    float3 L = normalize(float3(-.42, .8, -.42));
    float d = dot(n, L);
    // 平たい物（カード）：かたむいたときだけ明るさが変わる
    float flatLight = lerp(1, clamp(.45 + .69 * d, .5, 1.18), _Lit);
    // 丸い物（こぶし）：やわらかい影
    float3 shade = lerp(float3(.50, .47, .68), float3(1.1, 1.08, 1.04), smoothstep(.12, .98, d * .5 + .5));
    c *= lerp(flatLight.xxx, shade, _Round);
    float3 H = normalize(L + V);
    c += pow(saturate(dot(n, H)), _Gloss) * _Spec * float3(1, .97, .9);
    c += pow(1 - saturate(dot(n, V)), 3) * _Rim * float3(.55, .72, 1);
    float g = dot(c, float3(.3, .5, .2));
    c = lerp(c, g * float3(.30, .33, .42) + ToWork(float3(.09, .11, .18)), _Dim);
    return fixed4(c, 1);
   }
   ENDCG
  }
 }
}
