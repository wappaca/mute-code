// なあ、これ✊やろうぜ：効果音とBGM
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreSfx : MonoBehaviour
 {
  const int Rate = 44100;
  AudioSource _se, _bgm;
  readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
  public bool Muted { get; private set; }

  void Awake()
  {
   _se = gameObject.AddComponent<AudioSource>(); _se.playOnAwake = false;
   _bgm = gameObject.AddComponent<AudioSource>(); _bgm.playOnAwake = false; _bgm.loop = true; _bgm.volume = .38f;
  }

  public void SetMuted(bool m) { Muted = m; _se.mute = m; _bgm.mute = m; }

  /// <summary>効果音。Resources/Naakore/Audio に音ファイルがあればそれを使い、なければコードで作った音</summary>
  public void Play(string name, float vol = 1, float pitch = 1)
  {
   AudioClip c;
   if (!_clips.TryGetValue(name, out c))
   {
    c = Resources.Load<AudioClip>("Naakore/Audio/" + name);
    if (c == null) c = Make(name);
    _clips[name] = c;
   }
   if (c == null) return;
   if (Mathf.Approximately(pitch, 1)) { _se.PlayOneShot(c, vol); return; }
   var src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.pitch = pitch; src.volume = vol; src.mute = Muted;
   src.clip = c; src.Play(); Destroy(src, c.length / Mathf.Max(.1f, pitch) + .1f);
  }

  string _bgmName; AudioClip _bgmClip;
  /// <summary>BGM（Data~/bgm_名前.mp3）。null で止める。読みこめたら、ゆっくり切りかえる</summary>
  public void Bgm(string which)
  {
   if (which == _bgmName) return; _bgmName = which;
   StopAllCoroutines(); StartCoroutine(FadeOut());
   if (which == null) return;
   NaakoreData.Clip("bgm_" + which, c =>
   {
    if (this == null || c == null) return; if (_bgmName != which) { Destroy(c); return; }
    StopAllCoroutines(); StartCoroutine(FadeTo(c));
   });
  }
  /// <summary>すぐに黙る（ガチャの大演出）</summary>
  public void Cut() { _bgmName = null; StopAllCoroutines(); _bgm.Stop(); }

  System.Collections.IEnumerator FadeOut() { for (float t = _bgm.volume; t > 0 && _bgm.isPlaying; t -= Time.unscaledDeltaTime * 1.2f) { _bgm.volume = t; yield return null; } _bgm.Stop(); }
  System.Collections.IEnumerator FadeTo(AudioClip next)
  {
   const float vol = .34f; yield return FadeOut();
   _bgm.clip = next; if (_bgmClip != null && _bgmClip != next) Destroy(_bgmClip); _bgmClip = next; // 前の曲は片付ける（スマホのメモリ節約）
   _bgm.volume = 0; _bgm.Play();
   for (float t = 0; t < vol; t += Time.unscaledDeltaTime * .6f) { _bgm.volume = t; yield return null; }
   _bgm.volume = vol;
  }

  // ---------- 合成 ----------
  static float Sq(double ph) { return (ph % 1) < .5 ? 1 : -1; }
  static float Tri(double ph) { double p = ph % 1; return (float)(p < .5 ? p * 4 - 1 : 3 - p * 4); }
  static readonly System.Random Rnd = new System.Random(7);

  static AudioClip Clip(string name, float sec, Func<float, float> f)
  {
   int n = Mathf.Max(1, (int)(sec * Rate)); var d = new float[n];
   for (int i = 0; i < n; i++)
   {
    float t = (float)i / Rate, v = f(t);
    float fade = Mathf.Min(1, (n - i) / (Rate * .01f)); // 最後のプツッという音を消す
    d[i] = Mathf.Clamp(v * fade, -1, 1);
   }
   var c = AudioClip.Create("naakore_" + name, n, 1, Rate, false); c.SetData(d, 0); return c;
  }

  static float Env(float t, float a, float dcy) { return t < a ? t / a : Mathf.Exp(-(t - a) / dcy); }
  static float Noise() { return (float)(Rnd.NextDouble() * 2 - 1); }

  static AudioClip Sweep(string name, float sec, float f0, float f1, float vol, bool square)
  {
   double ph = 0;
   return Clip(name, sec, t => { float f = Mathf.Lerp(f0, f1, t / sec); ph += f / Rate; return (square ? Sq(ph) * .5f : Mathf.Sin((float)(ph * 2 * Math.PI))) * vol * Env(t, .005f, sec / 3); });
  }

  static AudioClip Notes(string name, float[] freqs, float step, float vol)
  {
   float sec = step * freqs.Length + .25f; double ph = 0;
   return Clip(name, sec, t =>
   {
    int k = Mathf.Min(freqs.Length - 1, (int)(t / step)); float lt = t - k * step;
    ph += freqs[k] / Rate;
    return (Tri(ph) * .7f + Sq(ph * 2) * .12f) * vol * Env(lt, .004f, .12f);
   });
  }

  static AudioClip Make(string name)
  {
   switch (name)
   {
    case "tap": return Sweep(name, .06f, 1100, 900, .35f, false);
    case "tick": return Sweep(name, .04f, 1500, 1500, .25f, false);
    case "pick": return Sweep(name, .09f, 500, 900, .3f, true);
    case "deny": return Sweep(name, .18f, 220, 160, .3f, true);
    case "decide": return Notes(name, new[] { 660f, 990f }, .07f, .45f);
    case "flip": { float lp = 0; return Clip(name, .16f, t => { lp += (Noise() - lp) * .25f; return lp * .9f * Env(t, .03f, .05f); }); }
    case "thud": { double ph = 0; return Clip(name, .22f, t => { ph += Mathf.Lerp(140, 45, t / .22f) / Rate; return (Mathf.Sin((float)(ph * 2 * Math.PI)) * .8f + Noise() * .15f) * Env(t, .002f, .07f); }); }
    case "hit": { double ph = 0; return Clip(name, .35f, t => { ph += Mathf.Lerp(180, 50, t / .35f) / Rate; return (Sq(ph) * .45f + Noise() * .35f * Env(t, 0, .05f)) * Env(t, .002f, .1f); }); }
    case "block": return Clip(name, .3f, t => (Mathf.Sin(t * 2 * Mathf.PI * 620) * .5f + Mathf.Sin(t * 2 * Mathf.PI * 931) * .35f + Mathf.Sin(t * 2 * Mathf.PI * 1490) * .2f) * .5f * Env(t, .001f, .08f));
    case "charge": return Sweep(name, .25f, 300, 1000, .35f, false);
    case "heal": return Notes(name, new[] { 784f, 988f, 1175f, 1568f }, .06f, .4f);
    case "dodge": { double ph = 0; return Clip(name, .22f, t => { ph += Mathf.Lerp(1400, 400, t / .22f) / Rate; return Mathf.Sin((float)(ph * 2 * Math.PI)) * .3f * Env(t, .01f, .07f); }); }
    case "reflect": return Notes(name, new[] { 1320f, 880f, 1320f }, .05f, .4f);
    case "steal": return Notes(name, new[] { 523f, 415f, 349f }, .06f, .4f);
    case "null": return Sweep(name, .4f, 700, 120, .35f, true);
    case "revo": { return Clip(name, .9f, t => { float c = Mathf.Sin(t * 2 * Mathf.PI * 130) + Mathf.Sin(t * 2 * Mathf.PI * 196) * .8f + Mathf.Sin(t * 2 * Mathf.PI * 261) * .6f; return (c * .25f + Noise() * .4f * Env(t, 0, .08f)) * Env(t, .01f, .3f); }); }
    case "big": return Notes(name, new[] { 392f, 523f, 659f }, .05f, .45f);
    case "win": return Notes(name, new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, .11f, .45f);
    case "lose": return Notes(name, new[] { 523f, 466f, 392f, 330f }, .16f, .45f);
    case "round": return Notes(name, new[] { 784f, 1047f }, .09f, .35f);
   }
   return null;
  }
 }
}
