// なあ、これ✊やろうぜ：3D用のテクスチャとマテリアルをコードで作る
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public static class NaakoreArt3D
 {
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
 }
}
