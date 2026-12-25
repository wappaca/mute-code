// なあ、これ✊やろうぜ：スキンの絵とBGMを、使うときだけ読みこむ（最初のダウンロードを軽くするため、ゲーム本体には入れない）
// ファイルは Data~ フォルダ（Unity は取りこまない）。ブラウザ版では、ページと同じ場所の data/ に置く
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreData : MonoBehaviour
 {
  static NaakoreData _i; static readonly Dictionary<string, byte[]> Got = new Dictionary<string, byte[]>(); static readonly HashSet<string> Busy = new HashSet<string>();
  /// <summary>何か1つ読みこめたとき</summary>
  public static Action Loaded;

  public static void Init(GameObject on) { _i = on.AddComponent<NaakoreData>(); Busy.Clear(); }

  static string Url(string file)
  {
#if UNITY_EDITOR
   return new Uri(Application.dataPath + "/Naakore/Data~/" + file).AbsoluteUri;
#elif UNITY_WEBGL
   string u = Application.absoluteURL; int q = u.IndexOfAny(new[] { '?', '#' }); if (q >= 0) u = u.Substring(0, q); return u.Substring(0, u.LastIndexOf('/') + 1) + "data/" + file;
#else
   return "https://wappaca.github.io/mute-code/naakore-unity/data/" + file;
#endif
  }

  /// <summary>もう読みこんであれば中身。まだなら null を返して、裏で読みはじめる</summary>
  public static byte[] Get(string name)
  {
   byte[] b; if (Got.TryGetValue(name, out b)) return b;
   if (_i != null && Busy.Add(name)) _i.StartCoroutine(_i.Load(name)); return null;
  }

  IEnumerator Load(string name)
  {
   for (int k = 0; k < 3; k++)
   {
    using (var w = UnityWebRequest.Get(Url(name + ".bytes")))
    {
     yield return w.SendWebRequest();
     if (w.result == UnityWebRequest.Result.Success) { Got[name] = w.downloadHandler.data; Busy.Remove(name); if (Loaded != null) Loaded(); yield break; }
    }
    yield return new WaitForSecondsRealtime(1.5f * (k + 1));
   }
   yield return new WaitForSecondsRealtime(20); Busy.Remove(name); // 電波が悪いとき：しばらくしたら、また読めるように
  }

  /// <summary>BGM。読めなかったら null で呼ぶ</summary>
  public static void Clip(string name, Action<AudioClip> done) { if (_i != null) _i.StartCoroutine(_i.LoadClip(name, done)); }
  IEnumerator LoadClip(string name, Action<AudioClip> done)
  {
   using (var w = UnityWebRequestMultimedia.GetAudioClip(Url(name + ".mp3"), AudioType.MPEG))
   {
    yield return w.SendWebRequest(); AudioClip c = null;
    if (w.result == UnityWebRequest.Result.Success) try { c = DownloadHandlerAudioClip.GetContent(w); } catch (Exception) { }
    if (c != null) { float t = 0; while (c.loadState == AudioDataLoadState.Loading && t < 15) { t += Time.unscaledDeltaTime; yield return null; } }
    done(c);
   }
  }
 }
}
