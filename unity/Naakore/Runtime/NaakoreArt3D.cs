// なあ、これ✊やろうぜ：3D用のテクスチャとマテリアルをコードで作る
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public static class NaakoreArt3D
 {
  public const int CardW = 256, CardH = 358;
  static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
  static Material _litBase, _litCutBase, _unlitBase;

  // ---------- マテリアル ----------
  static bool Srp => GraphicsSettings.currentRenderPipeline != null;

  static Material LitBase()
  {
   if (_litBase != null) return _litBase;
   var m = Resources.Load<Material>("Naakore/NaakoreLit");
   Shader want = Srp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
   if (m != null && (want == null || m.shader == want)) _litBase = m;
   else if (want != null) _litBase = new Material(want);
   else if (m != null) _litBase = m;
   else _litBase = new Material(Shader.Find("Sprites/Default"));
   return _litBase;
  }

  static Material LitCutBase()
  {
   if (_litCutBase != null) return _litCutBase;
   var m = Resources.Load<Material>("Naakore/NaakoreLitCutout");
   _litCutBase = m != null && m.shader == LitBase().shader ? m : LitBase();
   return _litCutBase;
  }

  static Material UnlitBase()
  {
   if (_unlitBase != null) return _unlitBase;
   var m = Resources.Load<Material>("Naakore/NaakoreUnlit");
   _unlitBase = m != null ? m : new Material(Shader.Find("Sprites/Default"));
   return _unlitBase;
  }

  /// <summary>照明が当たるふつうのマテリアル</summary>
  public static Material Lit(Color c, Texture t = null, float smooth = .3f, bool cutout = false, float metal = 0)
  {
   var m = new Material(cutout ? LitCutBase() : LitBase());
   m.SetColor("_Color", c); m.SetColor("_BaseColor", c);
   if (t != null) { m.SetTexture("_MainTex", t); m.SetTexture("_BaseMap", t); }
   m.SetFloat("_Glossiness", smooth); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
   m.SetFloat("_GlossyReflections", 0); m.SetFloat("_EnvironmentReflections", 0);
   if (cutout)
   {
    m.SetFloat("_Mode", 1); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f);
    m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450;
   }
   return m;
  }

  public static void SetEmission(Material m, Color e)
  {
   if (e.maxColorComponent > 0.001f) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
   m.SetColor("_EmissionColor", e);
  }

  public static void Tint(Material m, Color c) { m.SetColor("_Color", c); m.SetColor("_BaseColor", c); }

  static Material _cutBase, _colorBase;
  /// <summary>照明なしで、透明なところを切り抜く（深度を書くので重なりが正しい）。カードの表と裏</summary>
  public static Material UnlitCutout(Texture t)
  {
   if (_cutBase == null)
   {
    _cutBase = Resources.Load<Material>("Naakore/NaakoreUnlitCutout");
    if (_cutBase == null) { var sh = Shader.Find("Unlit/Transparent Cutout"); _cutBase = sh != null ? new Material(sh) : new Material(UnlitBase()); }
   }
   var m = new Material(_cutBase);
   if (t != null) m.SetTexture("_MainTex", t);
   m.SetFloat("_Cutoff", .5f);
   return m;
  }

  /// <summary>照明なしの単色（不透明）</summary>
  public static Material UnlitColor(Color c)
  {
   if (_colorBase == null)
   {
    _colorBase = Resources.Load<Material>("Naakore/NaakoreUnlitColor");
    if (_colorBase == null) { var sh = Shader.Find("Unlit/Color"); _colorBase = sh != null ? new Material(sh) : new Material(UnlitBase()); }
   }
   var m = new Material(_colorBase); m.SetColor("_Color", c); return m;
  }

  /// <summary>暗くしたカードの表（出せない・消えたとき）</summary>
  public static Texture2D FaceDim(string id)
  {
   Texture2D t;
   if (Tex.TryGetValue("dim_" + id, out t) && t != null) return t;
   var src = Face(id).GetPixels32();
   var px = new Color32[src.Length];
   for (int i = 0; i < src.Length; i++)
   {
    var c = src[i]; float g = (c.r * .3f + c.g * .5f + c.b * .2f);
    px[i] = new Color32((byte)(g * .42f + 22), (byte)(g * .45f + 28), (byte)(g * .5f + 44), c.a);
   }
   return Make("dim_" + id, CardW, CardH, px);
  }

  /// <summary>照明なし（光る線・パーティクル・印など）</summary>
  public static Material Unlit(Color c, Texture t = null)
  {
   var m = new Material(UnlitBase());
   m.SetColor("_Color", c);
   if (t != null) m.SetTexture("_MainTex", t);
   m.renderQueue = 3000;
   return m;
  }

  // ---------- テクスチャ ----------
  static Texture2D Make(string key, int w, int h, Color32[] px, bool mip = true)
  {
   var t = new Texture2D(w, h, TextureFormat.RGBA32, mip);
   t.name = "naakore_" + key; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
   t.SetPixels32(px); t.Apply(mip, false);
   Tex[key] = t; return t;
  }

  static float RoundRectAlpha(float x, float y, float w, float h, float r)
  {
   float qx = Mathf.Abs(x - w / 2) - (w / 2 - r), qy = Mathf.Abs(y - h / 2) - (h / 2 - r);
   float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
   float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
   return d; // マイナスが内側
  }

  static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }

  /// <summary>カードの表（角丸・縁・マーク）。名前は3Dの文字で別に出す</summary>
  public static Texture2D Face(string id)
  {
   Texture2D t;
   if (Tex.TryGetValue("face_" + id, out t) && t != null) return t;
   var d = NaakoreCards.All[id];
   return Card("face_" + id, NaakoreArt.Bg(d.Color), NaakoreArt.Fg(d.Color), d.Shapes, .56f, .40f);
  }

  /// <summary>カードの裏（基本＝紺に黄の手、特殊＝黄に紺の手）</summary>
  public static Texture2D Back(bool special)
  {
   Texture2D t; string key = special ? "back_s" : "back_b";
   if (Tex.TryGetValue(key, out t) && t != null) return t;
   return Card(key, special ? NaakoreArt.Yellow : NaakoreArt.Navy, special ? NaakoreArt.Navy : NaakoreArt.Yellow, NaakoreCards.Hands, 1.7f, .5f);
  }

  /// <param name="iconCenter">マークの中心の高さ（上から何割か）</param>
  static Texture2D Card(string key, Color bg, Color fg, Shape[] shapes, float iconScale, float iconCenter)
  {
   int W = CardW, H = CardH; var px = new Color32[W * H];
   float iconPx = W * iconScale, unit = iconPx / 48f, ix0 = (W - iconPx) / 2, iTop = H * iconCenter - iconPx / 2;
   for (int y = 0; y < H; y++)
    for (int x = 0; x < W; x++)
    {
     float fx = x + .5f, fy = H - 1 - y + .5f; // 上が0
     float dEdge = RoundRectAlpha(fx, fy, W, H, 26);
     float a = Mathf.Clamp01(.5f - dEdge);
     // マーク
     float gx = (fx - ix0) / unit, gy = (fy - iTop) / unit;
     float ic = 0;
     if (gx > -2 && gx < 50 && gy > -2 && gy < 50) ic = ShapeCoverage(shapes, gx, gy, unit);
     // 内側の細い縁（少し明るく）
     float rim = Mathf.Clamp01(1 - Mathf.Abs(dEdge + 13) / 1.6f) * .18f;
     // 紙っぽいざらつきと上から下への明暗
     float grain = (Hash(x, y) - .5f) * .025f, shade = 1.03f - fy / H * .06f;
     Color c = Color.Lerp(bg, fg, ic);
     c = Color.Lerp(c, Color.white, rim * (1 - ic));
     // いちばん外側はクリーム色の縁（背景の青から浮かせる）
     float border = Mathf.Clamp01(.5f - (dEdge + 7f)); // 1=内側
     c = Color.Lerp(new Color(.96f, .94f, .89f), c, border);
     c.r = Mathf.Clamp01(c.r * shade + grain); c.g = Mathf.Clamp01(c.g * shade + grain); c.b = Mathf.Clamp01(c.b * shade + grain);
     c.a = a;
     px[y * W + x] = c;
    }
   return Make(key, W, H, px);
  }

  static float ShapeCoverage(Shape[] shapes, float gx, float gy, float unit)
  {
   float a = 0;
   for (int k = 0; k < shapes.Length; k++)
   {
    var s = shapes[k]; float d;
    if (s.IsCircle) d = Mathf.Sqrt((gx - s.X) * (gx - s.X) + (gy - s.Y) * (gy - s.Y)) - s.R;
    else
    {
     float x = gx, y = gy;
     if (s.Rot != 0)
     {
      float rad = -s.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad), dx = x - s.PX, dy = y - s.PY;
      x = s.PX + dx * cs - dy * sn; y = s.PY + dx * sn + dy * cs;
     }
     float hw = s.W / 2, hh = s.H / 2, r = Mathf.Min(s.R, Mathf.Min(hw, hh));
     float qx = Mathf.Abs(x - (s.X + hw)) - (hw - r), qy = Mathf.Abs(y - (s.Y + hh)) - (hh - r);
     float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
     d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }
    float cov = Mathf.Clamp01(.5f - d * unit);
    if (cov <= 0) continue;
    a = s.Cut ? a * (1 - cov) : a + cov * (1 - a);
   }
   return a;
  }

  /// <summary>ぼかした角丸（カードの影）</summary>
  public static Texture2D ShadowTex()
  {
   Texture2D t;
   if (Tex.TryGetValue("shadow", out t) && t != null) return t;
   int W = 128, H = 168; var px = new Color32[W * H];
   for (int y = 0; y < H; y++)
    for (int x = 0; x < W; x++)
    {
     float d = RoundRectAlpha(x + .5f - 20, y + .5f - 20, W - 40, H - 40, 10);
     float a = d < 0 ? 1 : Mathf.Exp(-d * d / 120f);
     px[y * W + x] = new Color(0, 0, 0, a);
    }
   return Make("shadow", W, H, px);
  }

  /// <summary>テーブルの面（真ん中が明るい青のグラデーション）</summary>
  public static Texture2D TableTex()
  {
   Texture2D t;
   if (Tex.TryGetValue("table", out t) && t != null) return t;
   int n = 256; var px = new Color32[n * n];
   Color c0 = NaakoreArt.Hex("2C5394"), c1 = NaakoreArt.Hex("163061");
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float dx = (x + .5f) / n - .5f, dy = (y + .5f) / n - .52f; float d = Mathf.Sqrt(dx * dx * 1.1f + dy * dy * 1.6f) * 2;
     Color c = Color.Lerp(c0, c1, Mathf.SmoothStep(0, 1, d)); c += new Color(1, 1, 1) * (Hash(x, y) - .5f) * .012f; c.a = 1;
     px[y * n + x] = c;
    }
   var tex = Make("table", n, n, px); return tex;
  }

  /// <summary>衝撃波の輪</summary>
  public static Texture2D Ring()
  {
   Texture2D t;
   if (Tex.TryGetValue("ring", out t) && t != null) return t;
   int n = 256; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float r = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
     float a = Mathf.Exp(-Mathf.Pow((r - .82f) / .07f, 2)) + Mathf.Exp(-Mathf.Pow((r - .82f) / .2f, 2)) * .35f;
     if (r > 1) a = 0;
     px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
    }
   return Make("ring", n, n, px);
  }

  /// <summary>ビーム（横に長い光。真ん中が白く、ふちはやわらかい）</summary>
  public static Texture2D Beam()
  {
   Texture2D t;
   if (Tex.TryGetValue("beam", out t) && t != null) return t;
   int w = 64, h = 64; var px = new Color32[w * h];
   for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
     float v = Mathf.Abs((y + .5f) / h * 2 - 1), u = (x + .5f) / w;
     float a = Mathf.Exp(-v * v * 14) + Mathf.Exp(-v * v * 2.5f) * .45f;
     a *= Mathf.SmoothStep(0, .12f, u) * Mathf.SmoothStep(0, .12f, 1 - u);
     float core = Mathf.Exp(-v * v * 60);
     px[y * w + x] = new Color(1, 1, 1 - core * 0, Mathf.Clamp01(a));
    }
   return Make("beam", w, h, px);
  }

  /// <summary>集中線（画面の真ん中に向かう線。真ん中は透明）</summary>
  public static Texture2D SpeedLines()
  {
   Texture2D t;
   if (Tex.TryGetValue("speed", out t) && t != null) return t;
   int n = 512; var px = new Color32[n * n];
   // 角度ごとの明るさを先に作っておく（速い）
   const int bins = 4096; var prof = new float[bins]; var rnd = new System.Random(3);
   for (int i = 0; i < 170; i++)
   {
    float c = (float)rnd.NextDouble() * bins, w = 4 + (float)rnd.NextDouble() * 14;
    for (int k = -(int)w; k <= (int)w; k++) { int j = ((int)c + k + bins) % bins; prof[j] = Mathf.Max(prof[j], 1 - Mathf.Abs(k) / w); }
   }
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy);
     int j = (int)((Mathf.Atan2(dy, dx) / (Mathf.PI * 2) + .5f) * bins) % bins;
     float a = prof[j] * Mathf.SmoothStep(.35f, .9f, r);
     px[y * n + x] = new Color(1, 1, 1, a);
    }
   return Make("speed", n, n, px, false);
  }

  /// <summary>カードの形の光る縁（選んだときの光）</summary>
  public static Texture2D Glow()
  {
   Texture2D t;
   if (Tex.TryGetValue("glow", out t) && t != null) return t;
   int W = 160, H = 216; var px = new Color32[W * H];
   for (int y = 0; y < H; y++)
    for (int x = 0; x < W; x++)
    {
     float d = RoundRectAlpha(x + .5f - 18, y + .5f - 18, W - 36, H - 36, 14);
     float a = d < 0 ? 1 : Mathf.Exp(-d / 6f);
     px[y * W + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
    }
   return Make("glow", W, H, px);
  }

  /// <summary>やわらかい丸（パーティクル用）</summary>
  public static Texture2D Soft()
  {
   Texture2D t;
   if (Tex.TryGetValue("soft", out t) && t != null) return t;
   int n = 64; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
     float a = Mathf.Clamp01(1 - d); a = a * a * (3 - 2 * a);
     px[y * n + x] = new Color(1, 1, 1, a);
    }
   return Make("soft", n, n, px);
  }

  /// <summary>場の枠（点線っぽい角丸の線）</summary>
  public static Texture2D SlotFrame()
  {
   Texture2D t;
   if (Tex.TryGetValue("slot", out t) && t != null) return t;
   int W = 128, H = 178; var px = new Color32[W * H];
   for (int y = 0; y < H; y++)
    for (int x = 0; x < W; x++)
    {
     float d = RoundRectAlpha(x + .5f, y + .5f, W, H, 14);
     float line = Mathf.Clamp01(1 - Mathf.Abs(d + 4) / 1.6f);
     float fill = d < 0 ? .10f : 0;
     px[y * W + x] = new Color(1, 1, 1, Mathf.Max(line * .9f, fill));
    }
   return Make("slot", W, H, px);
  }

  /// <summary>フェルト（細かい毛羽）</summary>
  public static Texture2D Felt()
  {
   Texture2D t;
   if (Tex.TryGetValue("felt", out t) && t != null) return t;
   int n = 256; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float v = .9f + (Hash(x, y) - .5f) * .12f + (Mathf.PerlinNoise(x * .05f, y * .05f) - .5f) * .1f;
     px[y * n + x] = new Color(v, v, v, 1);
    }
   var tex = Make("felt", n, n, px); tex.wrapMode = TextureWrapMode.Repeat; return tex;
  }

  /// <summary>木目</summary>
  public static Texture2D Wood()
  {
   Texture2D t;
   if (Tex.TryGetValue("wood", out t) && t != null) return t;
   int n = 256; var px = new Color32[n * n];
   Color a = NaakoreArt.Hex("7A4A2A"), b = NaakoreArt.Hex("A8693B");
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float w = Mathf.PerlinNoise(x * .015f, y * .2f) * 6 + x * .04f;
     float f = Mathf.Abs(Mathf.Sin(w * 3.1f)); f = Mathf.Pow(f, .6f);
     Color c = Color.Lerp(a, b, f) * (.92f + Hash(x, y) * .08f); c.a = 1;
     px[y * n + x] = c;
    }
   var tex = Make("wood", n, n, px); tex.wrapMode = TextureWrapMode.Repeat; return tex;
  }

  /// <summary>チップの上面（縁に白い模様）</summary>
  public static Texture2D ChipTop()
  {
   Texture2D t;
   if (Tex.TryGetValue("chip", out t) && t != null) return t;
   int n = 128; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float dx = x + .5f - n / 2f, dy = y + .5f - n / 2f, r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
     float ang = Mathf.Atan2(dy, dx) / (Mathf.PI * 2) * 8;
     bool stripe = r > .72f && r < .96f && (Mathf.Repeat(ang, 1) < .35f);
     bool ring = Mathf.Abs(r - .62f) < .025f;
     float v = stripe || ring ? 1 : .0f;
     px[y * n + x] = Color.Lerp(new Color(.8f, .8f, .8f, 1), Color.white, v);
     if (!(stripe || ring)) px[y * n + x] = new Color(.85f, .85f, .85f, 1);
    }
   return Make("chip", n, n, px);
  }
 }
}
