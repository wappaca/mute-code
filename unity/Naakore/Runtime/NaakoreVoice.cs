// なあ、これ✊やろうぜ：立体キャラがセリフを言うときの口の動き（声は出さない。セリフごとの開き方の表 voice.bytes を使う）
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreVoice : MonoBehaviour
 {
  static Dictionary<string, byte[]> _env;
  readonly byte[][] _now = new byte[2][]; readonly float[] _t = new float[2];

  void Awake()
  {
   if (_env != null) return;
   _env = new Dictionary<string, byte[]>(); var a = Resources.Load<TextAsset>("Naakore/Voice/voice"); if (a == null) return;
   var b = a.bytes; int p = 4, n = BitConverter.ToInt32(b, 0);
   for (int i = 0; i < n; i++)
   {
    int l = b[p++]; var name = System.Text.Encoding.UTF8.GetString(b, p, l); p += l; int c = BitConverter.ToUInt16(b, p); p += 2;
    var e = new byte[c]; Buffer.BlockCopy(b, p, e, 0, c); p += c; _env[name] = e;
   }
  }

  /// <summary>口を動かし始める。長さ（秒）を返す</summary>
  public float Say(int seat, string id, string key, string text)
  {
   byte[] e;
   if (!_env.TryGetValue(id + "_" + key, out e))
   {
    int n = Mathf.Max(12, (int)(text.Length * 3.9f)); e = new byte[n];
    for (int i = 0; i < n; i++) { char c = text[Mathf.Min(i * text.Length / n, text.Length - 1)]; bool rest = c == '、' || c == '。' || c == '…' || c == '！' || c == '？'; e[i] = (byte)(rest || i > n - 3 ? 0 : 90 + 130 * Mathf.Abs(Mathf.Sin(i * .8f + c))); }
   }
   _now[seat] = e; _t[seat] = Time.unscaledTime; return e.Length / 30f;
  }

  public void Stop() { for (int i = 0; i < 2; i++) _now[i] = null; }

  /// <summary>いまの口の開き（0〜1）</summary>
  public float Mouth(int seat)
  {
   var e = _now[seat]; if (e == null) return 0;
   float f = (Time.unscaledTime - _t[seat]) * 30; int i = (int)f; if (i >= e.Length - 1) { _now[seat] = null; return 0; }
   return Mathf.Lerp(e[i], e[i + 1], f - i) / 255f;
  }
 }
}
