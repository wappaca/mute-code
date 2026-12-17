// かぶリバース：絵（カードのマーク・サイコロの目・角丸・丸・テーブル）をコードで作る。画像ファイルは使わない。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RCJ.Games.Kaburi
{
 public static class KaburiArt
 {
  public static readonly Color Navy = Hex("23305E"), Yellow = Hex("F5A623"), Red = Hex("E0412F"), Blue = Hex("2B6CD4"),
   Green = Hex("1F9A5A"), Cream = Hex("F6F1E6"), Plane = Hex("657087"), PlaneEdge = Hex("556077"), Dark = Hex("1B223F"),
   YellowShadow = Hex("B9781A"), Purple = Hex("7E5BC6"), Me = Hex("3D7FD9"), Op = Hex("D8679A"), Gold = Hex("E8B530");

  public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

  /// <summary>効果の段階の色（0=そのまま 青、1=逆 赤、2=2倍 金）</summary>
  public static Color LevelColor(int lv) { return lv == 1 ? Red : lv == 2 ? Gold : Blue; }

  // ---------- 特殊カードの色 ----------
  public static Color SpBg(SpType t)
  {
   switch (t)
   {
    case SpType.Small: return Navy;
    case SpType.Even2: return Blue;
    case SpType.EvenX: return Blue;
    case SpType.OddX: return Red;
    case SpType.Diff: return Green;
    case SpType.Flip: return Purple;
    default: return Yellow;
   }
  }
  /// <summary>マークの色（紺のカードは黄、黄のカードは紺、それ以外はクリーム）</summary>
  public static Color SpFg(SpType t) { var b = SpBg(t); return b == Navy ? Yellow : b == Yellow ? Navy : Cream; }

  public static Color NumBg(int v) { return v % 2 == 0 ? Blue : Red; }

  static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

  // ---------- 図形（48マスの座標・上が0） ----------
  struct Sh
  {
   public int Kind; // 0=角丸四角 1=丸 2=三角
   public float X, Y, W, H, R, Rot; public bool Cut;
   public float X2, Y2, X3, Y3;
  }
  static Sh Rect(float x, float y, float w, float h, float r, float rot = 0, bool cut = false) { return new Sh { Kind = 0, X = x, Y = y, W = w, H = h, R = r, Rot = rot, Cut = cut }; }
  static Sh Circ(float cx, float cy, float r, bool cut = false) { return new Sh { Kind = 1, X = cx, Y = cy, R = r, Cut = cut }; }
  static Sh Tri(float x1, float y1, float x2, float y2, float x3, float y3, float round = 0) { return new Sh { Kind = 2, X = x1, Y = y1, X2 = x2, Y2 = y2, X3 = x3, Y3 = y3, R = round }; }

  /// <summary>特殊カードのマーク（白で描くので Image.color で色を付ける）</summary>
  public static Sprite Icon(SpType t)
  {
   switch (t)
   {
    case SpType.Small: // 大きい丸から小さい丸へ、下向きの三角
     return Shapes("sp_small", new[] { Circ(12, 14, 9), Circ(30, 16, 5), Circ(40, 17, 3), Tri(10, 26, 38, 26, 24, 44, 2) }, 192);
    case SpType.Even2: // ＋と、2つの点（偶数）
     return Shapes("sp_even2", new[] { Rect(20, 6, 8, 36, 4), Rect(6, 20, 36, 8, 4) }, 192);
    case SpType.EvenX: // ×
     return Shapes("sp_evenx", new[] { Rect(20, 4, 8, 40, 4, 45), Rect(20, 4, 8, 40, 4, -45) }, 192);
    case SpType.OddX: // ×（赤いカード）
     return Shapes("sp_oddx", new[] { Rect(20, 4, 8, 40, 4, 45), Rect(20, 4, 8, 40, 4, -45) }, 192);
    case SpType.Diff: // ×（大×小）：大きい丸と小さい丸
     return Shapes("sp_diff", new[] { Circ(16, 18, 12), Circ(36, 34, 7), Rect(20, 14, 6, 24, 3, 45) }, 192);
    case SpType.Flip: // 上下の矢印（ひっくり返し）
     return Shapes("sp_flip", new[] { Tri(6, 20, 26, 20, 16, 4, 1.5f), Rect(13, 18, 6, 22, 3), Tri(22, 28, 42, 28, 32, 44, 1.5f), Rect(29, 8, 6, 22, 3) }, 192);
    default: // 禁止マーク（4以上を除外）
     return Shapes("sp_cut4", new[] { Circ(24, 24, 20), Circ(24, 24, 13, true), Rect(20, 2, 8, 44, 4, 45) }, 192);
   }
  }

  /// <summary>サイコロの目（1〜6）</summary>
  public static Sprite Pips(int v)
  {
   var p = new List<Sh>();
   float a = 11, m = 24, b = 37, r = 5.2f;
   if (v == 1) p.Add(Circ(m, m, 8));
   if (v == 2 || v == 3) { p.Add(Circ(a, b, r)); p.Add(Circ(b, a, r)); }
   if (v == 3 || v == 5) p.Add(Circ(m, m, r));
   if (v >= 4) { p.Add(Circ(a, a, r)); p.Add(Circ(b, a, r)); p.Add(Circ(a, b, r)); p.Add(Circ(b, b, r)); }
   if (v == 6) { p.Add(Circ(a, m, r)); p.Add(Circ(b, m, r)); }
   return Shapes("pip" + v, p.ToArray(), 160);
  }

  /// <summary>カードの裏の模様（ななめのしま＋まんなかのひし形）</summary>
  public static Sprite BackPattern()
  {
   Sprite s;
   if (Cache.TryGetValue("__back", out s) && s != null) return s;
   int w = 168, h = 236; var px = new Color32[w * h];
   for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
     float u = x + y; float stripe = Mathf.Abs(Mathf.Repeat(u, 22) - 11) - 4;
     float aS = Mathf.Clamp01(.5f - stripe) * .16f;
     float dx = Mathf.Abs(x + .5f - w / 2f), dy = Mathf.Abs(y + .5f - h / 2f);
     float dia = (dx + dy * .75f) - 46; float ring = Mathf.Abs(dia) - 5;
     float aD = Mathf.Max(Mathf.Clamp01(.5f - ring), Mathf.Clamp01(.5f - (dx + dy * .75f - 22)));
     float a = Mathf.Max(aS, aD * .9f);
     px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
    }
   s = MakeSprite("__back", px, w, h, Vector4.zero);
   Cache["__back"] = s; return s;
  }

  /// <summary>✕（かぶって消えた数字にのせる）</summary>
  public static Sprite Cross() { return Shapes("__cross", new[] { Rect(20, 0, 8, 48, 4, 45), Rect(20, 0, 8, 48, 4, -45) }, 192); }

  static Sprite Shapes(string key, Sh[] shapes, int size)
  {
   Sprite s;
   if (Cache.TryGetValue(key, out s) && s != null) return s;
   var px = new Color32[size * size];
   float unit = size / 48f;
   for (int y = 0; y < size; y++)
    for (int x = 0; x < size; x++)
    {
     float gx = (x + .5f) / unit, gy = (size - 1 - y + .5f) / unit;
     float a = 0;
     for (int k = 0; k < shapes.Length; k++)
     {
      float cov = Coverage(shapes[k], gx, gy, unit);
      if (cov <= 0) continue;
      a = shapes[k].Cut ? a * (1 - cov) : a + cov * (1 - a);
     }
     px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
    }
   s = MakeSprite(key, px, size, size, Vector4.zero);
   Cache[key] = s; return s;
  }

  static float Coverage(Sh s, float x, float y, float unit)
  {
   float d;
   if (s.Kind == 1) d = Mathf.Sqrt((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y)) - s.R;
   else if (s.Kind == 2) d = TriDist(x, y, s) - s.R;
   else
   {
    float cx = s.X + s.W / 2, cy = s.Y + s.H / 2;
    if (s.Rot != 0)
    {
     float rad = -s.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
     float dx = x - cx, dy = y - cy;
     x = cx + dx * cs - dy * sn; y = cy + dx * sn + dy * cs;
    }
    float hw = s.W / 2, hh = s.H / 2, r = Mathf.Min(s.R, Mathf.Min(hw, hh));
    float qx = Mathf.Abs(x - cx) - (hw - r), qy = Mathf.Abs(y - cy) - (hh - r);
    float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
    d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
   }
   return Mathf.Clamp01(.5f - d * unit);
  }

  // 三角形までの距離（内側はマイナス）
  static float TriDist(float px, float py, Sh s)
  {
   var p = new Vector2(px, py); var a = new Vector2(s.X, s.Y); var b = new Vector2(s.X2, s.Y2); var c = new Vector2(s.X3, s.Y3);
   float d = Mathf.Min(SegDist(p, a, b), Mathf.Min(SegDist(p, b, c), SegDist(p, c, a)));
   float c1 = Cross2(b - a, p - a), c2 = Cross2(c - b, p - b), c3 = Cross2(a - c, p - c);
   bool inside = (c1 >= 0 && c2 >= 0 && c3 >= 0) || (c1 <= 0 && c2 <= 0 && c3 <= 0);
   return inside ? -d : d;
  }
  static float Cross2(Vector2 u, Vector2 v) { return u.x * v.y - u.y * v.x; }
  static float SegDist(Vector2 p, Vector2 a, Vector2 b)
  {
   var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
   return (p - (a + ab * t)).magnitude;
  }

  /// <summary>角丸の四角（9スライス）。Image.type = Sliced で使う</summary>
  public static Sprite Round()
  {
   Sprite s;
   if (Cache.TryGetValue("__round", out s) && s != null) return s;
   int n = 64; float r = 24; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float qx = Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r), qy = Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r);
     float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
     float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
     px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - d) * 255));
    }
   s = MakeSprite("__round", px, n, n, new Vector4(26, 26, 26, 26));
   Cache["__round"] = s; return s;
  }

  /// <summary>角丸の枠線だけ（場所の枠）。Image.type = Sliced で使う</summary>
  public static Sprite RoundFrame()
  {
   Sprite s;
   if (Cache.TryGetValue("__frame", out s) && s != null) return s;
   int n = 64; float r = 24; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float qx = Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r), qy = Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r);
     float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
     float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
     float a = Mathf.Clamp01(.5f - d) * Mathf.Clamp01(.5f + d + 2.5f);
     px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
    }
   s = MakeSprite("__frame", px, n, n, new Vector4(26, 26, 26, 26));
   Cache["__frame"] = s; return s;
  }

  public static Sprite Circle()
  {
   Sprite s;
   if (Cache.TryGetValue("__circle", out s) && s != null) return s;
   int n = 128; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float d = Mathf.Sqrt((x + .5f - 64) * (x + .5f - 64) + (y + .5f - 64) * (y + .5f - 64)) - 63;
     px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - d) * 255));
    }
   s = MakeSprite("__circle", px, n, n, Vector4.zero);
   Cache["__circle"] = s; return s;
  }

  /// <summary>テーブル（まんなかが明るい、灰色がかった青のグラデーション）</summary>
  public static Texture2D TableTex()
  {
   const int w = 192, h = 108; var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
   var px = new Color32[w * h];
   for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
     float dx = ((x + .5f) / w - .55f) * 1.0f, dy = ((y + .5f) / h - .5f) * .62f;
     float d = Mathf.Sqrt(dx * dx + dy * dy) / .62f;
     float k = Mathf.Clamp01((d - .55f) / .45f);
     px[y * w + x] = Color.Lerp(Plane, PlaneEdge, k);
    }
   t.SetPixels32(px); t.Apply(false, true); t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
   return t;
  }

  static Sprite MakeSprite(string name, Color32[] px, int w, int h, Vector4 border)
  {
   var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
   t.name = "kaburi" + name; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
   t.SetPixels32(px); t.Apply(false, true);
   var sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
   sp.name = t.name; return sp;
  }
 }
}
