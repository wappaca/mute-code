// なあ、これ✊やろうぜ：Blender で作った立体と絵を読みこむ
// 立体は Resources/Naakore/Art3D/*.bytes（頂点数・番号数・頂点11個ずつ・番号）。もとの .blend とスクリプトは Blender~ フォルダ（Unity は読まない）
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public static class NaakoreModels
 {
  const string Dir = "Naakore/Art3D/";
  static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
  static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
  static Shader _solid, _dome;

  public static Mesh GetMesh(string name)
  {
   Mesh m;
   if (Meshes.TryGetValue(name, out m) && m != null) return m;
   var b = Resources.Load<TextAsset>(Dir + name).bytes;
   int nv = BitConverter.ToInt32(b, 0), ni = BitConverter.ToInt32(b, 4), p = 8;
   var f = new float[nv * 11]; Buffer.BlockCopy(b, p, f, 0, f.Length * 4); p += f.Length * 4;
   var ix = new int[ni]; Buffer.BlockCopy(b, p, ix, 0, ni * 4);
   var pos = new Vector3[nv]; var nor = new Vector3[nv]; var uv = new Vector2[nv]; var col = new Color[nv];
   for (int i = 0, k = 0; i < nv; i++, k += 11)
   {
    pos[i] = new Vector3(f[k], f[k + 1], f[k + 2]); nor[i] = new Vector3(f[k + 3], f[k + 4], f[k + 5]);
    uv[i] = new Vector2(f[k + 6], f[k + 7]); col[i] = new Color(f[k + 8], f[k + 9], f[k + 10], 1);
   }
   m = new Mesh { name = "naakore_" + name };
   m.vertices = pos; m.normals = nor; m.uv = uv; m.colors = col; m.triangles = ix; m.RecalculateBounds();
   Meshes[name] = m; return m;
  }

  // Cards/*.bytes（絵柄のカード・体の色・マット）は、使うときだけ広げる。中身は JPG、形（alpha）は別の白黒の絵（カードは全部共通で cards_a）
  static readonly Dictionary<string, Texture2D> Packed = new Dictionary<string, Texture2D>();
  /// <summary>使うときに読みこむ絵か（着せかえのカード・場）</summary>
  static bool Far(string n) { return !n.StartsWith("cards_my") && n != "cards_over" && ((n.StartsWith("cards_") && n != "cards_n" && n != "cards_pat_n") || n.StartsWith("fan_") || n.StartsWith("mat_") || n.StartsWith("table_")); }
  /// <summary>もう使えるか。まだなら裏で読みはじめる</summary>
  public static bool Ready(string n) { return !Far(n) || (NaakoreData.Get(n) != null & (!n.StartsWith("mat_") || NaakoreData.Get(n + "_a") != null)); }
  /// <summary>name がまだなら other</summary>
  public static string Or(string name, string other) { return Ready(name) ? name : other; }
  static byte[] Bytes(string n, bool far) { if (far) return NaakoreData.Get(n); var a = Resources.Load<TextAsset>("Naakore/Cards/" + n); return a != null ? a.bytes : null; }

  static Texture2D Unpack(string name)
  {
   Texture2D t; if (Packed.TryGetValue(name, out t) && t != null) return t;
   bool far = Far(name); var f = Bytes(name, far); if (f == null) return null;
   var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false); raw.LoadImage(f);
   var fa = name.StartsWith("cards") ? Bytes("cards_a", false) : name.StartsWith("fan_") || name.StartsWith("table_") ? null : Bytes(name + "_a", far);
   if (name.StartsWith("table_")) foreach (var k in new List<string>(Packed.Keys)) if (k.StartsWith("table_")) Forget(k);
   if (name.StartsWith("fan_")) foreach (var k in new List<string>(Packed.Keys)) if (k.StartsWith("fan_")) Forget(k);
   if (fa != null)
   {
    // 前の柄は片付ける（スマホのメモリ節約）
    if (name.StartsWith("cards")) foreach (var k in new List<string>(Packed.Keys)) if (k.StartsWith("cards")) Forget(k);
    var a = new Texture2D(2, 2, TextureFormat.RGBA32, false); a.LoadImage(fa);
    var px = raw.GetPixels32(); var pa = a.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i].a = pa[i].r;
    t = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true); t.SetPixels32(px); UnityEngine.Object.Destroy(a);
   }
   else { t = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true); t.SetPixels32(raw.GetPixels32()); }
   UnityEngine.Object.Destroy(raw); t.Apply(true, true); t.name = name; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8;
   Packed[name] = t; return t;
  }
  /// <summary>作った絵（写真入りのカード）を、名前をつけて置いておく・片付ける</summary>
  public static void Keep(string name, Texture2D t) { t.name = name; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; Packed[name] = t; }
  public static bool Kept(string name) { Texture2D t; return Packed.TryGetValue(name, out t) && t != null; }
  public static void Drop(string name) { if (Packed.ContainsKey(name)) Forget(name); }
  static void Forget(string name)
  {
   foreach (var k in new List<string>(Sprites.Keys)) if (k.StartsWith(name + "(") || k == name) { if (Sprites[k] != null) UnityEngine.Object.Destroy(Sprites[k]); Sprites.Remove(k); }
   if (Packed[name] != null) UnityEngine.Object.Destroy(Packed[name]); Packed.Remove(name);
  }

  public static Texture2D Tex(string name)
  {
   Texture2D my; if (name.StartsWith("cards_my")) return Packed.TryGetValue(name, out my) ? my : null;
   if (Far(name) || name.StartsWith("pic_")) return Unpack(name);
   var t = Resources.Load<Texture2D>(Dir + name);
   if (t != null) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; }
   return t;
  }

  /// <summary>画面（UI）用の絵。r は切り出す範囲（0〜1、左下が原点）</summary>
  public static Sprite Pic(string name, Rect? r = null)
  {
   Sprite s; string key = name + r;
   if (Sprites.TryGetValue(key, out s) && s != null) return s;
   var t = Tex(name); var q = r ?? new Rect(0, 0, 1, 1);
   s = Sprite.Create(t, new Rect(q.x * t.width, q.y * t.height, q.width * t.width, q.height * t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
   Sprites[key] = s; return s;
  }

  // ---------- カードの絵（1枚の大きい絵に 5×3 で並んでいる） ----------
  public static readonly string[] Cells = { "barrier", "charge", "attack", "pierce", "amp", "revo", "reflect", "dodge", "heal", "store", "swap", "steal", "null", "back_b", "back_s" };
  public static Rect CardRect(string id)
  {
   int n = Mathf.Max(0, Array.IndexOf(Cells, id));
   float w = NaakoreCard3D.W * 330f / 2048f, h = NaakoreCard3D.H * 330f / 2048f;
   return new Rect((n % 5 + .5f) / 5f - w / 2, 1 - (n / 5 + .5f) / 3f - h / 2, w, h);
  }

  // ---------- 材質 ----------
  public static Material Solid(Texture t = null)
  {
   if (_solid == null) _solid = Resources.Load<Shader>(Dir + "NaakoreSolid");
   var m = new Material(_solid);
   if (t != null) m.SetTexture("_MainTex", t);
   return m;
  }

  /// <summary>カードの面（表は sign=1、裏は -1）</summary>
  public static Material CardMat(float sign)
  {
   var m = Solid(); SkinCard(m); m.SetFloat("_UseN", 1); m.SetFloat("_NSign", sign);
   m.SetFloat("_Lit", .8f); m.SetFloat("_Spec", .07f); m.SetFloat("_Gloss", 60);
   return m;
  }

  /// <summary>いま選んでいるスキンの絵にする</summary>
  public static void SkinCard(Material m) { m.SetTexture("_MainTex", Tex(NaakoreSkin.Cards)); m.SetTexture("_NrmTex", Tex(NaakoreSkin.CardsNormal)); }

  public static void SetCard(Material m, string id)
  {
   var r = CardRect(id);
   m.SetTextureScale("_MainTex", r.size); m.SetTextureOffset("_MainTex", r.position);
  }

  /// <summary>こぶし（頂点に色が入っている）</summary>
  public static Material Clay()
  {
   var m = Solid();
   m.SetFloat("_Round", 1); m.SetFloat("_Spec", .38f); m.SetFloat("_Gloss", 34); m.SetFloat("_Rim", .3f);
   return m;
  }

  public static Material Dome()
  {
   if (_dome == null) _dome = Resources.Load<Shader>(Dir + "NaakoreDome");
   return new Material(_dome);
  }

  public static MeshRenderer Make(string mesh, Transform parent, Material mat, string name = null)
  {
   var g = new GameObject(name ?? mesh); g.transform.SetParent(parent, false);
   g.AddComponent<MeshFilter>().sharedMesh = GetMesh(mesh);
   var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
   r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
   return r;
  }
 }
}
