// なあ、これ✊やろうぜ：立体キャラの声と、口の動き（音の大きさを先に調べた表 voice.bytes を使う。ブラウザでも動く）
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreVoice : MonoBehaviour
 {
  const string Dir = "Naakore/Voice/";
  static Dictionary<string, byte[]> _env;
  readonly AudioSource[] _src = new AudioSource[2]; readonly byte[][] _now = new byte[2][]; readonly float[] _t = new float[2];
  public bool Muted;
  static int _on = -1;
  /// <summary>声を出すか（端末に保存。文字のセリフはいつも出る）</summary>
  public static bool Enabled { get { if (_on < 0) _on = PlayerPrefs.GetInt("naakore_voice", 1); return _on == 1; } set { _on = value ? 1 : 0; PlayerPrefs.SetInt("naakore_voice", _on); PlayerPrefs.Save(); } }

  void Awake()
  {
   for (int i = 0; i < 2; i++) { _src[i] = gameObject.AddComponent<AudioSource>(); _src[i].playOnAwake = false; _src[i].panStereo = i == 0 ? -.15f : .15f; }
   if (_env != null) return;
   _env = new Dictionary<string, byte[]>(); var a = Resources.Load<TextAsset>(Dir + "voice"); if (a == null) return;
   var b = a.bytes; int p = 4, n = BitConverter.ToInt32(b, 0);
   for (int i = 0; i < n; i++)
   {
    int l = b[p++]; var name = System.Text.Encoding.UTF8.GetString(b, p, l); p += l; int c = BitConverter.ToUInt16(b, p); p += 2;
    var e = new byte[c]; Buffer.BlockCopy(b, p, e, 0, c); p += c; _env[name] = e;
   }
  }

  /// <summary>しゃべる。長さ（秒）を返す</summary>
  public float Say(int seat, string id, string key)
  {
   byte[] e; if (!_env.TryGetValue(id + "_" + key, out e)) return 0;
   _now[seat] = e; _t[seat] = Time.unscaledTime; _src[seat].Stop();
   if (Enabled && !Muted) { var c = Resources.Load<AudioClip>(Dir + "v_" + id + "_" + key); if (c != null) { _src[seat].clip = c; _src[seat].Play(); } }
   return e.Length / 30f;
  }

  public void Stop() { for (int i = 0; i < 2; i++) { _src[i].Stop(); _now[i] = null; } }

  /// <summary>いまの口の開き（0〜1）</summary>
  public float Mouth(int seat)
  {
   var e = _now[seat]; if (e == null) return 0;
   float f = (Time.unscaledTime - _t[seat]) * 30; int i = (int)f; if (i >= e.Length - 1) { _now[seat] = null; return 0; }
   return Mathf.Lerp(e[i], e[i + 1], f - i) / 255f;
  }

  void Update() { bool m = Muted || !Enabled; for (int i = 0; i < 2; i++) _src[i].mute = m; }
 }
}
