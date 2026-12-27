// なあ、これ✊やろうぜ：うごく場（スーパーレア以上）。絵はそのまま使い、上に動きを足す。カードを置く所は動かさない
// _Kind：1 ネオン街 2 溶岩 3 宇宙 4 金びょうぶ 5 ジャズバー 6 カジノ 7 ナイトクラブ 8 虹の銀河
Shader "Naakore/Mat"
{
 Properties { _MainTex ("Texture", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) _Kind ("Kind", Float) = 0 _T ("Time", Float) = 0 _Power ("Power", Float) = 1 }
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
   sampler2D _MainTex; fixed4 _Color; float _Kind, _T, _Power;
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
   v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.color = v.color; return o; }
   float3 ToWork (float3 c)
   {
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
   }
   float3 T2 (float2 uv) { float3 c = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return c; }
   float H1 (float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
   float N (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H1(i), H1(i + float2(1, 0)), f.x), lerp(H1(i + float2(0, 1)), H1(i + 1), f.x), f.y); }
   float N2 (float2 p) { return N(p) * .65 + N(p * 2.1 + 7.3) * .35; }
   float Box (float2 uv, float4 r) { float2 a = smoothstep(r.xy - .008, r.xy, uv), b = 1 - smoothstep(r.zw, r.zw + .008, uv); return a.x * a.y * b.x * b.y; } // r = 左下と右上
   float3 Hue (float3 c, float a) { float3 k = .57735; float s, o; sincos(a, s, o); return max(0, c * o + cross(k, c) * s + k * dot(k, c) * (1 - o)); }
   float3 Rain (float h) { return saturate(abs(frac(h + float3(0, .667, .333)) * 6 - 3) - 1); }
   // またたく星
   float Stars (float2 p, float t) { float2 q = p * 1.7, i = floor(q), f = frac(q) - .5; float h = H1(i), k = H1(i + 41.7); f -= (float2(h, k) - .5) * .7; float d = length(f), tw = pow(saturate(.5 + .5 * sin(t * (1.2 + 2.6 * k) + h * 40)), 5); float x = max(0, 1 - abs(f.x) * 30) * max(0, 1 - abs(f.y) * 5) + max(0, 1 - abs(f.y) * 30) * max(0, 1 - abs(f.x) * 5); return step(.45, h) * tw * (smoothstep(.09, 0, d) + x * .7); }
   // 流れ星（数秒に1つ）
   float Shoot (float2 p, float t, float ev, float sd)
   {
    float k = floor(t / ev + sd), u = frac(t / ev + sd) * ev; float2 a = float2(H1(float2(k, sd)) * 16 - 4, 8.2 - H1(float2(sd, k)) * 4), d = normalize(float2(-1, -.62)); float2 q = p - a - d * u * 17; float al = dot(q, -d), ac = abs(dot(q, float2(-d.y, d.x)));
    return u > 1.1 ? 0 : smoothstep(3.4, 0, al) * step(0, al) * smoothstep(.055, 0, ac) + smoothstep(.16, 0, length(q)) * 1.2;
   }
   // 回るレコードのラベル
   float Label (float2 p, float2 c, float R, float a) { float2 q = p - c; float r = length(q) / R; if (r > 1) return 0; float g = atan2(q.y, q.x) - a; return smoothstep(.93, .97, cos(g)) * step(.3, r) * step(r, .85); }
   float2 Spin (float2 p, float2 c, float a) { float s, o; sincos(a, s, o); float2 q = p - c; return c + float2(q.x * o - q.y * s, q.x * s + q.y * o); }
   #define P2UV(p) (((p) + float2(9, 6)) / float2(18, 13.5))

   fixed4 frag (v2f i) : SV_Target
   {
    float2 uv = i.uv, p = uv * float2(18, 13.5) - float2(9, 6); float t = _T, K = _Kind, W = _Power;
    float bd = saturate(Box(uv, float4(.392, .25, .605, .645)) + Box(uv, float4(.28, .42, .378, .625)) + Box(uv, float4(.612, .335, .708, .545))), m0 = 1 - bd, m = K > 4.5 && K < 7.5 ? 1 : m0; // カードを置く所（明るさだけ変える場は、全体にかける）
    float3 o = tex2D(_MainTex, uv).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
    o = LinearToGammaSpace(o);
    #endif
    float3 c = o; float mx = max(o.r, max(o.g, o.b)), mn = min(o.r, min(o.g, o.b)), sat = mx - mn;
    if (K < 1.5) // ネオン：光が管の中を走る。床の線は波のように光る
    {
     float tube = smoothstep(.45, .85, mx), run = pow(frac(p.y * .11 - t * .42 + step(0, p.x) * .5), 7), run2 = pow(frac(-p.y * .16 - t * .31), 9), fl = N(float2(t * 9, floor(p.x * .3))) > .16 ? 1 : .55;
     float ln = smoothstep(.12, .42, o.b - o.r) * (1 - tube), r = length(p * float2(1, .9)), wv = pow(saturate(.5 + .5 * sin(r * 1.1 - t * 2.4)), 6);
     c = o * (1 + tube * (run * 1.3 + run2 * .8) * W) * lerp(1, fl, tube * .6 * W) + ln * wv * float3(.15, .55, 1) * W + tube * run * .35 * W;
    }
    else if (K < 2.5) // 溶岩：とけた所だけが流れて、明るさがゆらぐ
    {
     float hot = smoothstep(.12, .55, o.r - o.b); float2 w = float2(N2(p * .9 + float2(t * .22, -t * .1)), N2(p * .9 + float2(5 - t * .15, t * .2))) - .5; float3 b = T2(uv + w * .012); float hb = smoothstep(.12, .55, b.r - b.b);
     c = lerp(o, b, hot * hb * W); float fl = N2(p * 1.6 + float2(t * .55, t * .32)); c *= 1 + hot * (fl * 1.5 - .62) * W; c += hot * pow(fl, 4) * float3(1, .55, .1) * 1.1 * W;
     c += (1 - hot) * pow(saturate(.5 + .5 * sin(t * .9 + N(p * .4) * 7)), 2) * float3(.16, .035, .005) * W; // 岩の照り返し
     float2 q = p * 1.5 + float2(sin(t * .7 + p.y) * .3, -t * 1.1), id = floor(q); float h = H1(id); c += step(.72, h) * smoothstep(.10, 0, length(frac(q) - .5 - (h - .86) * 2)) * (.5 + .5 * sin(t * 5 + h * 60)) * float3(1.4, .6, .12) * W; // 火の粉
    }
    else if (K < 3.5 || K > 7.5) // 宇宙・銀河：もやがゆっくり流れ、星がまたたき、流れ星が落ちる
    {
     bool gx = K > 7.5; float pl = gx ? smoothstep(1.35, 1.1, length(p - float2(-6.65, 4.75))) + smoothstep(1.35, 1.1, length(p - float2(6.75, 4.75))) : smoothstep(1.5, 1.25, length(p - float2(-6.75, 4.35))) + smoothstep(1.2, 1, length(p - float2(6.75, 4.95))) + smoothstep(1.1, .95, length(p - float2(-6.95, -3.1))) + smoothstep(.95, .8, length(p - float2(6.6, -2.95)));
     pl = 1 - saturate(pl); float rg = gx ? smoothstep(6.1, 6.4, length((p - float2(0, -.05)) * float2(1, 1.17))) * smoothstep(8.5, 8.2, length((p - float2(0, -.05)) * float2(1, 1.17))) : 0;
     float2 w = float2(N2(p * .28 + float2(t * .05, t * .03)), N2(p * .28 + float2(9 - t * .04, t * .05))) - .5; float2 u2 = uv + w * .05 * pl * (1 - rg) * m * W; float2 in2 = smoothstep(float2(.045, .055), float2(.02, .03), abs(u2 - float2(.4985, .4475)) - float2(.107, .198)); u2 = lerp(u2, uv, saturate(in2.x * in2.y + Box(u2, float4(.262, .40, .396, .645)) + Box(u2, float4(.60, .315, .726, .565)))); c = T2(u2);
     float n = N2(p * .35 + float2(-t * .09, t * .05)); c *= 1 + (n - .45) * .9 * pl * W;
     if (gx) { float a = atan2(p.y, p.x) / 6.2832, r = length(p * float2(1, 1.17)); float3 rb = Rain(r * .42 - t * .12 + a); c = lerp(c, c * .35 + rb * .85 * max(c.r, max(c.g, c.b)), rg * smoothstep(.15, .4, sat) * W); c += rg * pow(frac(a - t * .16), 10) * .8 * W + rg * pow(frac(a + .5 - t * .16), 10) * .8 * W; c = lerp(c, Hue(c, sin(t * .25) * .9 + n), (1 - rg) * .7 * W); }
     c += Stars(p + t * .02, t) * float3(.9, .95, 1) * W + Stars(p * 1.7 + 13 - t * .035, t * 1.3) * .6 * (gx ? Rain(H1(floor(p * 2.9)) + t * .1) * .5 + .6 : float3(.8, .85, 1)) * W;
     c += (Shoot(p, t, gx ? 2.6 : 4.3, .13) + Shoot(p, t, gx ? 3.7 : 7.1, .57)) * (gx ? Rain(p.x * .1 + t * .3) * .6 + .5 : float3(.85, .93, 1)) * W;
    }
    else if (K < 4.5) // 金びょうぶ：金の上を光がすべり、川が流れ、花びらが舞う
    {
     float gold = smoothstep(.12, .3, o.r - o.b) * smoothstep(.35, .55, o.g), s = p.x * .5 + p.y * .22, a = frac((s - t * 1.5) / 9), tile = H1(floor(p * float2(.62, .62))); c += gold * (pow(saturate(1 - abs(a - .5) * 9), 2) * .42 + pow(saturate(.5 + .5 * sin(t * 1.1 + tile * 30)), 8) * .16) * float3(1, .88, .5) * W;
     c += gold * step(.985, N(p * 9 + 3)) * pow(saturate(sin(t * 2 + tile * 50 + p.x * 3)), 4) * W;
     float riv = smoothstep(.02, .14, o.b - o.r); c += riv * pow(saturate(.5 + .5 * sin(p.y * 2.2 + sin(p.x * 2) + t * 2.6)), 5) * float3(.35, .55, .75) * W;
     for (int k = 0; k < 9; k++) { float h = H1(float2(k, 3)), h2 = H1(float2(k, 8)); float y = 8 - frac(t * (.045 + .03 * h) + h2) * 15, x = -9 + h * 20 + sin(t * (.6 + h2) + k) * 1.1 - (8 - y) * .25; float2 q = Spin(p - float2(x, y), 0, t * (.8 + h) + k); q.y *= 1.6 + sin(t * 2.2 + k) * .5; float d = length(q - float2(abs(q.y) * .25, 0)); c = lerp(c, lerp(float3(1, .86, .9), float3(1, .6, .68), h2) * (.9 + q.x), smoothstep(.24, .2, d) * W); }
    }
    else if (K < 5.5) // バー：明かりがゆらぎ、レコードが回り、ピアノが鳴り、けむりがただよう
    {
     float2 A = float2(-5, 6.05), B = float2(6.6, 1.6); float a = -t * 2.6; float lb = Label(p, A, .55, a) + Label(p, A, .55, a + 3.1416) + Label(p, B, .52, a) + Label(p, B, .52, a + 3.1416); c = lerp(c, float3(1, .93, .75), saturate(lb) * .85 * W);
     for (int k = 0; k < 2; k++) { float2 q = p - (k ? B : A); float r = length(q); float g = atan2(q.y, q.x); c += smoothstep(1.33, 1.25, r) * smoothstep(.55, .62, r) * pow(abs(cos(g + .6 + sin(t * 2.6) * .12)), 14) * .28 * W * (.7 + .3 * sin(r * 60)); }
     float f1 = .75 + .25 * N(float2(t * 3, 1)) + .12 * sin(t * 7.3), f2 = .75 + .25 * N(float2(t * 3.3, 9)); float gl = exp(-length(p - float2(-3.9, 6.6)) * .42) * f1 + exp(-length(p - float2(3.4, 6.7)) * .42) * f2; c *= lerp(1, .74 + gl * 1.3, W); c += gl * gl * float3(.30, .17, .05) * m * W;
     float key = smoothstep(.128, .12, uv.y) * smoothstep(.028, .035, uv.y), st = floor(t * 3.2), fd = 1 - frac(t * 3.2); for (int n = 0; n < 3; n++) { float kx = (floor(H1(float2(st - n, 5)) * 34) + .5) / 34 * .92 + .04; c += key * smoothstep(.016, .008, abs(uv.x - kx)) * saturate(fd - n * .33 + (n ? .33 : 0)) * float3(.75, .5, .15) * W; }
     float sm = N2(p * .45 + float2(t * .12, -t * .2)) * N2(p * .8 + float2(-t * .1, -t * .3) + 4); c += pow(sm, 1.5) * float3(.55, .47, .52) * m0 * W;
     float sp1 = smoothstep(3.4, .4, length((p - float2(sin(t * .42) * 6, cos(t * .29) * 3.4 + .8)) * float2(1, 1.25))) + smoothstep(3, .4, length((p - float2(sin(t * .35 + 2.6) * 6.4, cos(t * .47 + 1) * 3.6 + .8)) * float2(1, 1.25))); c *= 1 + sp1 * float3(.55, .40, .22) * W;
    }
    else if (K < 6.5) // カジノ：ルーレットが回り、金の輪を光が走り、チップがきらめく
    {
     float2 A = float2(-6.665, 4.385); float r = length(p - A); float a = t * 1.1; c = lerp(c, T2(P2UV(Spin(p, A, a))), smoothstep(1.66, 1.6, r) * W);
     float2 bl = A + float2(cos(t * 2.3), sin(t * 2.3)) * 1.47; float bd2 = length(p - bl); c = lerp(c, float3(1, 1, .96), smoothstep(.1, .07, bd2) * W); c += smoothstep(.3, 0, bd2) * .2 * W;
     float2 q = (p - float2(-.03, .05)) / float2(5.32, 5.1); float e = abs(length(q) - .985), g = atan2(q.y, q.x) / 6.2832, dot_ = smoothstep(.35, .1, abs(frac(g * 48) - .5)) ; float on = pow(saturate(.5 + .5 * cos((g * 6 - t * .7) * 6.2832)), 3); c += smoothstep(.030, .006, e) * dot_ * on * float3(1.1, .82, .3) * m * W + smoothstep(.09, 0, e) * on * float3(.22, .15, .03) * m * W;
     float chip = smoothstep(.25, .5, max(sat - (o.g - max(o.r, o.b)) * 2.5, mn > .6 ? 1 : 0)); c += chip * Stars(p * 1.4, t * 1.6) * float3(1, .95, .7) * 1.3 * W;
     float sp = smoothstep(2.8, 0, length(p - float2(sin(t * .5) * 6.5, cos(t * .37) * 4 + .8))) + smoothstep(2.8, 0, length(p - float2(sin(t * .43 + 3) * 6.5, cos(t * .31 + 2) * 4 + .8))); c *= lerp(1, .84 + sp * .42, m * W);
    }
    else // クラブ：床が音に合わせて色をかえ、スピーカーがふるえ、レコードが回る
    {
     float bt = t * 2.07, b = exp(-frac(bt) * 4), k = floor(bt); float2 px = float2(uv.x * 640, (1 - uv.y) * 480), id = floor((px - float2(22, 60)) / float2(42.9, 42.75)); float flr = smoothstep(.10, .22, o.b - o.g * .55) * smoothstep(.2, .35, mx);
     float eqz = Box(uv, float4(.30, .85, .705, .975)), tb = Box(uv, float4(.02, .68, .245, .93)) + Box(uv, float4(.755, .68, .985, .93)) + Box(uv, float4(.015, .05, .15, .31)) + Box(uv, float4(.85, .05, .985, .31)); flr *= saturate(1 - tb - eqz) * smoothstep(.12, .24, sat);
     float h = H1(id + k * 3.7), h0 = H1(id + (k - 1) * 3.7), hh = lerp(h0, h, smoothstep(0, .25, frac(bt))), rp = pow(saturate(.5 + .5 * cos(length(id - float2(7, 5)) * .9 - bt * 3.1416)), 3);
     float3 nc = lerp(Rain(.50 + frac(hh * .7 + id.x * .013 + sin(t * .21) * .12 + .12) * .42), float3(1, 1, 1), .10); c = lerp(o, nc * (mx * (.35 + .75 * hh + rp * .7 + b * .25)), flr * .85 * W);
     float col = floor((px.x - 198) / 9.55), ht = .15 + .85 * N(float2(col * 1.7, t * 5)) * (.65 + .5 * b), y01 = (uv.y - .853) / .115; c *= lerp(1, y01 < ht ? 1.25 : .13, eqz * smoothstep(.2, .4, mx) * W);
     float a = -t * 3.4; float2 A = float2(-6.95, 4.93), B = float2(6.22, 4.93); float lb = Label(p, A, .48, a) + Label(p, A, .48, a + 3.1416) + Label(p, B, .48, a) + Label(p, B, .48, a + 3.1416); c = lerp(c, float3(1, 1, 1), saturate(lb) * .8 * W); c += (smoothstep(.12, 0, abs(length(p - A) - 1.5)) * float3(1, .3, .85) + smoothstep(.12, 0, abs(length(p - B) - 1.5)) * float3(.2, .95, 1)) * b * .7 * W;
     for (int n = 0; n < 2; n++) { float2 S = float2(n ? 7.47 : -7.5, -4.2); float r = length(p - S); float3 z = T2(P2UV(S + (p - S) * (1 - .10 * b * smoothstep(1.05, .2, r)))); c = lerp(c, z, smoothstep(1.1, 1, r) * W); c += smoothstep(.13, 0, abs(r - 1.03)) * b * (n ? float3(.1, .8, .9) : float3(.9, .2, .7)) * .8 * W; }
     float2 bs = p - float2(0, 8.5); for (int j = 0; j < 4; j++) { float g = sin(t * (.5 + j * .13) + j * 1.7) * .8; float2 d = float2(sin(g), -cos(g)); float al = dot(bs, d), ac = abs(dot(bs, float2(-d.y, d.x))); c += smoothstep(.10 * al + .05, 0, ac) * exp(-al * .12) * Rain(j * .25 + t * .05) * .20 * m0 * W; }
    }
    c = lerp(o, saturate(c), m);
    return fixed4(ToWork(c) * ToWork(i.color.rgb) * _Color.rgb, 1);
   }
   ENDCG
  }
 }
}
