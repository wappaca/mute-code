// なあ、これ✊やろうぜ：絵（カードのマーク・角丸・丸）をコードで作る。画像ファイルは使わない。
using System.Collections.Generic;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public static class NaakoreArt
 {
  public static readonly Color Navy = Hex("23305E"), Yellow = Hex("F5A623"), Red = Hex("E0412F"), Blue = Hex("2B6CD4"),
   Green = Hex("1F9A5A"), Cream = Hex("F6F1E6"), Life = Hex("C8341E"), Plane = Hex("657087"), Dark = Hex("1B223F"), Shadow = Hex("B9781A");

  public static Color Hex(string h)
  {
   Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c;
  }

  public static Color Bg(CardColor c)
  {
   switch (c) { case CardColor.Yellow: return Yellow; case CardColor.Red: return Red; case CardColor.Blue: return Blue; case CardColor.Green: return Green; default: return Navy; }
  }

  /// <summary>マークの色（紺のカードは黄、黄のカードは紺、それ以外はクリーム）</summary>
  public static Color Fg(CardColor c)
  {
   switch (c) { case CardColor.Navy: return Yellow; case CardColor.Yellow: return Navy; default: return Cream; }
  }

  static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

  /// <summary>カードのマーク（白で描くので Image.color で色を付ける）</summary>
  public static Sprite Icon(string id)
  {
   if (id == "__hands") return Shapes("__hands", NaakoreCards.Hands, 256);
   return Shapes(id, NaakoreCards.All[id].Shapes, 192);
  }

  public static Sprite Hands() { return Icon("__hands"); }

  static Sprite Shapes(string key, Shape[] shapes, int size)
  {
   Sprite s;
   if (Cache.TryGetValue(key, out s) && s != null) return s;
   var px = new Color32[size * size];
   float unit = size / 48f;
   for (int y = 0; y < size; y++)
    for (int x = 0; x < size; x++)
    {
     float gx = (x + .5f) / unit, gy = (size - 1 - y + .5f) / unit; // 48マス目の座標（上が0）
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

  static float Coverage(Shape s, float x, float y, float unit)
  {
   float d;
   if (s.IsCircle) d = Mathf.Sqrt((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y)) - s.R;
   else
   {
    if (s.Rot != 0)
    {
     float rad = -s.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
     float dx = x - s.PX, dy = y - s.PY;
     x = s.PX + dx * cs - dy * sn; y = s.PY + dx * sn + dy * cs;
    }
    float hw = s.W / 2, hh = s.H / 2, r = Mathf.Min(s.R, Mathf.Min(hw, hh));
    float qx = Mathf.Abs(x - (s.X + hw)) - (hw - r), qy = Mathf.Abs(y - (s.Y + hh)) - (hh - r);
    float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
    d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
   }
   return Mathf.Clamp01(.5f - d * unit);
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

  /// <summary>ハート（ライフ表示）</summary>
  public static Sprite Heart()
  {
   Sprite s;
   if (Cache.TryGetValue("__heart", out s) && s != null) return s;
   int n = 96; var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     // 2つの丸と、45度回した四角でハートを作る（fx,fy は -1〜1、上がプラス）
     float fx = (x + .5f) / n * 2 - 1, fy = (y + .5f) / n * 2 - 1;
     float d1 = Mathf.Sqrt((fx + .4f) * (fx + .4f) + (fy - .28f) * (fy - .28f)) - .44f;
     float d2 = Mathf.Sqrt((fx - .4f) * (fx - .4f) + (fy - .28f) * (fy - .28f)) - .44f;
     float cy = fy + .08f, rx = (fx + cy) * .7071f, ry = (cy - fx) * .7071f;
     float d3 = Mathf.Max(Mathf.Abs(rx) - .56f, Mathf.Abs(ry) - .56f);
     float d = Mathf.Min(Mathf.Min(d1, d2), d3);
     float a = Mathf.Clamp01(.5f - d * n / 2);
     px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
    }
   s = MakeSprite("__heart", px, n, n, Vector4.zero);
   Cache["__heart"] = s; return s;
  }

  static Sprite MakeSprite(string name, Color32[] px, int w, int h, Vector4 border)
  {
   var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
   t.name = "naakore" + name; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
   t.SetPixels32(px); t.Apply(false, true);
   var sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
   sp.name = t.name; return sp;
  }
 }
}
