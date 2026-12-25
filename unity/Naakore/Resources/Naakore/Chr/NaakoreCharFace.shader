// 目・まつげ・まゆげ（半透明で重ねる）
Shader "Naakore/CharFace"
{
 Properties { _MainTex ("Texture", 2D) = "white" {} _Flash ("Flash", Color) = (1,1,1,0) }
 SubShader
 {
  Tags { "RenderType"="Transparent" "Queue"="Geometry+20" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _Flash;
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
   v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(vertex); o.uv = uv; return o; }
   fixed4 frag (v2f i) : SV_Target { fixed4 t = tex2D(_MainTex, i.uv); return fixed4(lerp(t.rgb, _Flash.rgb, _Flash.a), t.a); }
   ENDCG
  }
 }
}
