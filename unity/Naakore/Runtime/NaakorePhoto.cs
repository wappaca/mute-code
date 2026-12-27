// なあ、これ✊やろうぜ：カードの背景を、自分の写真にする（カードごと）。写真はこの端末の中だけに保存する
// えらぶ画面は、ブラウザ版は Plugins/WebGL/NaakorePhoto.jslib。写真に重ねる枠は Data~/cards_over.bytes（Blender~/skin/photo.py）
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public sealed class NaakorePhoto : MonoBehaviour
 {
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern void NaakorePhotoLoad(string go);
  [DllImport("__Internal")] static extern void NaakorePhotoEdit(string go, string id, int cell, string name, int has);
  [DllImport("__Internal")] static extern void NaakorePhotoClear();
#endif
  static NaakorePhoto _i; static readonly Dictionary<string, byte[]> Pics = new Dictionary<string, byte[]>(); static int _ver, _madeVer = -1; static string _madeBase, _name;
  /// <summary>写真が変わったとき（文字は、画面に出すお知らせ。無ければ空）</summary>
  public static Action<string> Changed;
  public static int Count { get { return Pics.Count; } }
  public static bool Has(string id) { return Pics.ContainsKey(id); }

  public static void Init(GameObject on)
  {
   var g = new GameObject("NaakorePhoto"); g.transform.SetParent(on.transform, false); _i = g.AddComponent<NaakorePhoto>(); Pics.Clear(); _ver++;
#if UNITY_WEBGL && !UNITY_EDITOR
   NaakorePhotoLoad(g.name);
#else
   foreach (var id in NaakoreModels.Cells) { var f = File(id); if (System.IO.File.Exists(f)) Pics[id] = System.IO.File.ReadAllBytes(f); }
#endif
  }
  static string File(string id) { return Application.persistentDataPath + "/naakore_photo_" + id + ".jpg"; }

  /// <summary>写真をえらぶ画面を開く</summary>
  public static void Edit(string id, string name)
  {
#if UNITY_WEBGL && !UNITY_EDITOR
   NaakorePhotoEdit(_i.gameObject.name, id, Array.IndexOf(NaakoreModels.Cells, id), name, Has(id) ? 1 : 0);
#elif UNITY_EDITOR
   var p = UnityEditor.EditorUtility.OpenFilePanel("「" + name + "」の写真", "", "jpg,jpeg,png"); if (p == "") return; var b = System.IO.File.ReadAllBytes(p); System.IO.File.WriteAllBytes(File(id), b); Pics[id] = b; _ver++; Changed("");
#else
   Changed("写真をえらべるのは ブラウザ版だけだよ");
#endif
  }
  public static void ClearAll()
  {
#if UNITY_WEBGL && !UNITY_EDITOR
   NaakorePhotoClear();
#else
   foreach (var id in Pics.Keys) System.IO.File.Delete(File(id));
#endif
   Pics.Clear(); _ver++; Changed("");
  }

  // ブラウザから：「種類|カード|写真（base64）」
  void OnPhoto(string s)
  {
   var q = s.Split('|'); if (q.Length < 3) return;
   if (q[0] == "nosave") { Changed("この端末には保存できないみたい。とじると 元にもどるよ"); return; }
   if (q[0] != "done") { if (Array.IndexOf(NaakoreModels.Cells, q[1]) < 0) return; if (q[2] == "") Pics.Remove(q[1]); else try { Pics[q[1]] = Convert.FromBase64String(q[2]); } catch (FormatException) { return; } _ver++; }
   if (q[0] == "set" || (q[0] == "done" && Pics.Count > 0)) Changed("");
  }

  /// <summary>base のカードの絵に写真を重ねた絵の名前（NaakoreModels.Tex に渡す）。写真が無い・まだ用意できないときは base のまま</summary>
  public static string Atlas(string bas)
  {
   if (Pics.Count == 0) { if (_name != null) { NaakoreModels.Drop(_name); _name = null; _madeVer = -1; } return bas; }
   if (_name != null && _madeVer == _ver && _madeBase == bas && NaakoreModels.Kept(_name)) return _name;
   var ob = NaakoreData.Get("cards_over"); if (ob == null) return bas;
   var bt = NaakoreModels.Tex(bas); if (bt == null) return bas;
   int S = 2048; var rt = RenderTexture.GetTemporary(S, S, 0, RenderTextureFormat.ARGB32); var old = RenderTexture.active;
   Graphics.Blit(bt, rt);
   var ov = new Texture2D(2, 2, TextureFormat.RGBA32, false); ov.LoadImage(ob, true); var m = new Material(Resources.Load<Shader>("Naakore/Art3D/NaakorePhoto")); m.SetTexture("_Over", ov);
   foreach (var p in Pics)
   {
    int n = Array.IndexOf(NaakoreModels.Cells, p.Key); var t = new Texture2D(2, 2, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp }; if (!t.LoadImage(p.Value, true)) { Destroy(t); continue; }
    float a = t.width / (float)t.height, w = 363f / 521f; m.SetVector("_Cell", new Vector4((n % 5 + .5f) / 5, 1 - (n / 5 + .5f) / 3, 181.5f / S, 260.5f / S)); m.SetVector("_Fit", a > w ? new Vector4(w / a, 1, 0, 0) : new Vector4(1, a / w, 0, 0));
    Graphics.Blit(t, rt, m); Destroy(t);
   }
   RenderTexture.active = rt; var o = new Texture2D(S, S, TextureFormat.RGBA32, true); o.ReadPixels(new Rect(0, 0, S, S), 0, 0, false); o.Apply(true, true); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); Destroy(ov); Destroy(m);
   if (_name != null) NaakoreModels.Drop(_name); NaakoreModels.Drop(bas); _madeVer = _ver; _madeBase = bas; _name = "cards_my" + _ver; NaakoreModels.Keep(_name, o); return _name;
  }
 }
}
