// なあ、これ✊やろうぜ：立体キャラの舞台。盤の横（たて画面では下）に2人を立たせ、専用のカメラで盤の上に重ねて写す
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreStage : MonoBehaviour
 {
  const float Waist = .93f; // 腰の高さ（背の高さ1.8のうち）
  const float U = .01f; // 画面の1（UIの単位）＝ 0.01
  Transform _root; Camera _cam; readonly NaakoreActor[] _a = new NaakoreActor[2]; readonly string[] _id = new string[2];
  readonly Transform[] _shadow = new Transform[2], _aura = new Transform[2], _shield = new Transform[2]; readonly Material[] _auraM = new Material[2], _shieldM = new Material[2], _shadowM = new Material[2];
  Transform _star, _dark, _band; Material _starM, _darkM, _bandM; float _shake;
  readonly Vector3[] _home = new Vector3[2]; readonly float[] _dash = new float[2], _show = new float[2], _turn = new float[2], _auraK = new float[2], _shieldK = new float[2], _flash = new float[2]; readonly Color[] _auraC = new Color[2];
  bool _on, _port, _result; int _winner = -1, _me; float _w, _h, _scale = 2.7f, _darkK;

  public bool Ready { get { return _a[0] != null && _a[1] != null; } }
  public bool On { get { return _on; } }
  public string Id(int s) { return _id[s]; }
  public void Mouth(int s, float v) { if (_pvOn) { if (s == 0) _pv.Mouth = v; } else if (_a[s] != null) _a[s].Mouth = v; }
  /// <summary>頭のすぐ上の場所（UIの単位。ふきだしを出す）</summary>
  public Vector2 Head(int s) { return (_home[s] + new Vector3(0, 1.8f * _scale, 0)) / U; }

  // ---------- キャラを選ぶ画面：1人だけ大きく出す ----------
  NaakoreActor _pv; bool _pvOn; float _pvT; View _view;
  /// <summary>どこに、どの大きさで立つか：えらぶ画面・ホーム・ガチャで出てきたとき</summary>
  public enum View { Pick, Home, Reveal }
  public Camera Cam { get { return _cam; } }
  /// <summary>後ろの絵（部屋など）を映すために、キャラがいなくてもカメラを動かす</summary>
  public bool Back { get { return _back; } set { _back = value; _cam.enabled = value || _on || _pvOn; } }
  bool _back; /// <summary>画面のゆれ（UIの単位）と、出てきたときの光</summary>
  public Vector2 Offset; public float Glow;
  public void Preview(string id, View view = View.Pick)
  {
   _view = view; Glow = 0; if (id == "") { if (_pvOn) Hide(); return; }
   if (!_pvOn) Hide();
   if (_pv != null && _pv.Id != id) { Destroy(_pv.gameObject); _pv = null; }
   if (_pv == null) _pv = NaakoreActor.Create(_root, id);
   Trim();
   _pv.gameObject.SetActive(true); _pv.Play("idle", 0); _pvOn = true; _pvT = 0; _cam.enabled = true;
   for (int s = 0; s < 2; s++) { _shadow[s].localScale = Vector3.zero; _auraM[s].SetColor("_Color", Color.clear); _shieldM[s].SetColor("_Color", Color.clear); }
   _starM.SetColor("_Color", Color.clear); _bandM.SetColor("_Color", Color.clear); PreviewStep();
  }
  public void Pose(string clip) { if (_pvOn) _pv.Play(clip, .12f); }
  void PreviewStep()
  {
   bool port = Screen.height > Screen.width; float W = port ? 8.1f : 14.4f, H = port ? 14.4f : 8.1f, k = Mathf.Min(Screen.width / W, Screen.height / H);
   _cam.orthographicSize = Screen.height / k / 2; _cam.transform.localPosition = new Vector3(0, 0, -12); _w = 0; // 次の対戦で、置き場所を計算し直す
   _pvT += Time.unscaledDeltaTime; float u = Mathf.Clamp01(_pvT / .3f) - 1, pop = 1 + 2.7f * u * u * u + 1.7f * u * u, sc = Mathf.Max(.001f, (port ? 5.4f : 5.7f) * pop);
   float half = Screen.height / k / 2;
   if (_view != View.Pick)
   {
    bool hm = _view == View.Home; sc = Mathf.Max(.001f, (hm ? (port ? 8.1f : 7.8f) : (port ? 8.2f : 6.9f)) * (hm ? 1 : pop)); float foot = port ? (hm ? -3.7f : -4.35f) - Waist * sc : -half - Waist * sc + (hm ? 0 : .2f);
    foot -= _pv.Lift * sc * .9f; var h = _pv.transform; h.localPosition = new Vector3((port ? (hm ? -.35f : 0) : (hm ? -2.7f : 0)) + Offset.x * U, foot + Offset.y * U, 0); h.localScale = Vector3.one * sc; h.localRotation = Quaternion.Euler(-4, 0, 0) * Quaternion.Euler(0, 180 + Mathf.Sin(_pvT * .5f) * (hm ? 9 : 12) + (hm && !port ? -8 : 0), 0);
    _pv.Flash = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Max(1 - _pvT / .3f, Glow))); _darkM.SetColor("_Color", Color.clear); return;
   }
   var t = _pv.transform; t.localPosition = port ? new Vector3(0, -.95f - Waist * 5.4f - _pv.Lift * 4.6f, 0) : new Vector3(-3.6f, -Screen.height / k / 2 - Waist * 5.7f - _pv.Lift * 4.8f, 0); t.localScale = Vector3.one * sc;
   t.localRotation = Quaternion.Euler(-5, 0, 0) * Quaternion.Euler(0, 180 + Mathf.Sin(_pvT * .55f) * 28, 0);
   _pv.Flash = new Color(1, 1, 1, Mathf.Clamp01(1 - _pvT / .3f)); _darkM.SetColor("_Color", new Color(.05f, .09f, .24f, .86f)); _darkK = 0;
   _shadow[0].localPosition = t.localPosition + new Vector3(0, .03f, 6); _shadow[0].localScale = Vector3.zero;
  }

  public static NaakoreStage Create(Transform parent)
  {
   var g = new GameObject("NaakoreStage"); g.transform.SetParent(parent, false); g.transform.position = new Vector3(0, -900, 0);
   var s = g.AddComponent<NaakoreStage>(); s.Build(); return s;
  }

  Transform Quad(string n, Material m, float z)
  {
   var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; Destroy(g.GetComponent<Collider>()); g.transform.SetParent(_root, false); g.transform.localPosition = new Vector3(0, 0, z);
   var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
  }

  void Build()
  {
   _root = transform;
   var c = new GameObject("StageCamera"); c.transform.SetParent(_root, false); c.transform.localPosition = new Vector3(0, 0, -12);
   _cam = c.AddComponent<Camera>(); _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.Depth; _cam.nearClipPlane = .5f; _cam.farClipPlane = 24; _cam.depth = 81; _cam.enabled = false;
   _darkM = NaakoreArt3D.Unlit(Color.clear); _darkM.renderQueue = 2000; _dark = Quad("Dark", _darkM, 11); _dark.localScale = new Vector3(60, 60, 1);
   _bandM = NaakoreArt3D.Unlit(Color.clear, NaakoreArt3D.Soft()); _bandM.renderQueue = 2001; _band = Quad("Band", _bandM, 10);
   for (int s = 0; s < 2; s++)
   {
    _shadowM[s] = NaakoreArt3D.Unlit(new Color(0, .02f, .1f, .5f), NaakoreArt3D.Soft()); _shadowM[s].renderQueue = 2010; _shadow[s] = Quad("Shadow", _shadowM[s], 6);
    _auraM[s] = NaakoreArt3D.Unlit(Color.clear, NaakoreArt3D.Soft()); _auraM[s].renderQueue = 2005; _aura[s] = Quad("Aura", _auraM[s], 7);
    _shieldM[s] = NaakoreArt3D.Unlit(Color.clear, NaakoreArt3D.Ring()); _shieldM[s].renderQueue = 3100; _shield[s] = Quad("Shield", _shieldM[s], -5);
   }
   _starM = NaakoreArt3D.Unlit(Color.clear, NaakoreArt3D.Soft()); _starM.renderQueue = 3110; _star = Quad("Star", _starM, -6);
   Layout(false, 14.4f, 8.1f);
  }

  /// <summary>2人を用意する（同じ人なら作り直さない）</summary>
  public void Cast(string me, string op)
  {
   var want = new[] { me, op }; bool changed = false;
   for (int s = 0; s < 2; s++)
   {
    if (_id[s] == want[s] && _a[s] != null) continue;
    if (_a[s] != null) { Destroy(_a[s].gameObject); changed = true; }
    _id[s] = want[s]; _a[s] = NaakoreActor.Create(_root, want[s]); _a[s].gameObject.SetActive(false);
   }
   Hide(); if (changed) StartCoroutine(Tidy());
  }
  void Trim() { NaakoreModels.TrimBodies(_id[0], _id[1], _pv != null ? _pv.Id : null); }
  IEnumerator Tidy() { yield return null; Trim(); Resources.UnloadUnusedAssets(); } // もう使わない絵を片付ける（スマホのメモリ節約）

  public void Clear() { for (int s = 0; s < 2; s++) { if (_a[s] != null) Destroy(_a[s].gameObject); _a[s] = null; _id[s] = null; } Hide(); }

  /// <summary>画面の向きと大きさに合わせて置く場所を決める（w,h は UI の単位の画面サイズ×0.01）</summary>
  void Layout(bool port, float w, float h)
  {
   _port = port; _w = w; _h = h; _cam.orthographicSize = h / 2;
   if (_result)
   {
    int l = 1 - _me;
    if (port) { _scale = 5.5f; _home[_me] = new Vector3(0, -h / 2 - Waist * _scale, 0); _home[l] = new Vector3(30, 0, 0); }
    else { _scale = 5.7f; _home[_me] = new Vector3(-4.7f, -h / 2 - Waist * _scale, 0); _home[l] = new Vector3(4.7f, -h / 2 - Waist * _scale, 0); }
   }
   // 腰から上だけを大きく写す（足もとは画面の下に隠れる）
   else if (port) { _scale = 5.7f + Mathf.Clamp(h - 14.4f, 0, 3.4f) * .2f; _home[0] = new Vector3(-2.5f, -h / 2 - Waist * _scale, 0); _home[1] = new Vector3(2.5f, -h / 2 - Waist * _scale, 0); }
   else { _scale = 5.5f; _home[0] = new Vector3(-2.95f, -h / 2 - Waist * _scale, 0); _home[1] = new Vector3(3.35f, -h / 2 - Waist * _scale, 0); }
  }

  public void Show()
  {
   if (!Ready) return;
   if (_pv != null) { Destroy(_pv.gameObject); _pv = null; _pvOn = false; }
   _on = true; _result = false; _winner = -1; _cam.enabled = true;
   for (int s = 0; s < 2; s++) { _show[s] = 0; _dash[s] = 0; _turn[s] = 0; _auraK[s] = _shieldK[s] = 0; _flash[s] = 1; _a[s].gameObject.SetActive(true); _a[s].Play("idle", 0); }
   Update();
  }

  public void Hide()
  {
   _on = false; _result = false; _pvOn = false; if (_pv != null) _pv.gameObject.SetActive(false); if (_cam != null) _cam.enabled = _back; StopAllCoroutines();
   for (int s = 0; s < 2; s++) if (_a[s] != null) _a[s].gameObject.SetActive(false);
  }

  /// <summary>すっと消える</summary>
  public void Leave() { if (_on) StartCoroutine(LeaveCo()); }
  IEnumerator LeaveCo() { for (float t = 0; t < .2f; t += Time.unscaledDeltaTime) { for (int s = 0; s < 2; s++) { _show[s] = 1 - t / .2f; _flash[s] = t / .2f; } yield return null; } Hide(); }

  public void Do(int s, string clip, float hold = -1) { if (_on) _a[s].Play(clip, .08f, hold); }
  public void Aura(int s, Color c) { if (!_on) return; _auraC[s] = c; StartCoroutine(AuraCo(s)); }
  IEnumerator AuraCo(int s) { for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) { _auraK[s] = Mathf.Min(t / .5f, 1) * Mathf.Clamp01((1.5f - t) / .5f) * (.8f + .2f * Mathf.Sin(t * 40)); yield return null; } _auraK[s] = 0; }

  /// <summary>バリアの構えのまま待つ</summary>
  public void Guard(int s) { if (!_on) return; _a[s].Play("barrier", .08f, 1f); Aura(s, new Color(.35f, .7f, 1f)); StartCoroutine(GuardCo(s)); }
  IEnumerator GuardCo(int s) { yield return new WaitForSecondsRealtime(.2f); for (float t = 0; t < .2f; t += Time.unscaledDeltaTime) { _shieldK[s] = t / .2f; yield return null; } _shieldK[s] = 1; while (_on && _a[s].Playing == "barrier") yield return null; for (float t = 0; t < .2f; t += Time.unscaledDeltaTime) { _shieldK[s] = 1 - t / .2f; yield return null; } _shieldK[s] = 0; }
  public void ShieldHit(int s) { if (_on) _shieldK[s] = 1.8f; }

  /// <summary>なぐりに行って、当たる瞬間に戻ってくる（このあと相手の動きを始める）。reach は相手の手前どこまで行くか</summary>
  public IEnumerator Attack(int s, float reach = 1)
  {
   if (!_on) yield break;
   _a[s].Play("attack", .08f); StartCoroutine(DashCo(s, reach));
   yield return new WaitForSecondsRealtime(.46f);
  }
  IEnumerator DashCo(int s, float reach)
  {
   for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime)
   {
    float k = t < .28f ? 0 : t < .46f ? 1 - Mathf.Pow(1 - (t - .28f) / .18f, 3) : t < .8f ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - .8f) / .35f);
    _dash[s] = k * reach; _turn[s] = Mathf.Clamp01(t / .15f) * Mathf.Clamp01((1.2f - t) / .3f); yield return null;
   }
   _dash[s] = 0; _turn[s] = 0;
  }

  /// <summary>なぐられた側が光る＋当たった所の光</summary>
  public void Impact(int s, Color c, bool hurt = true)
  {
   if (!_on) return; _shake = hurt ? .5f : .25f; if (hurt) { _flash[s] = .8f; _a[s].Play("hit", .04f); }
   StartCoroutine(StarCo(_home[s] + new Vector3((s == 0 ? .1f : -.1f) * _scale, 1.42f * _scale, 0), c));
  }
  /// <summary>2人の真ん中で光る（あいこ）</summary>
  public void Clash(Color c) { if (_on) StartCoroutine(StarCo((_home[0] + _home[1]) / 2 + Vector3.up * 1.4f * _scale, c)); }
  IEnumerator StarCo(Vector3 p, Color c)
  {
   for (float t = 0; t < .28f; t += Time.unscaledDeltaTime) { float u = t / .28f; _star.localPosition = new Vector3(p.x, p.y, -6); _star.localScale = new Vector3(6.5f, 6.5f, 1) * (.35f + .65f * u); c.a = (1 - u) * .95f; _starM.SetColor("_Color", c); yield return null; }
   _starM.SetColor("_Color", Color.clear);
  }

  /// <summary>決着：たて画面は自分だけ、よこ画面は2人とも（引き分けは出さない）</summary>
  public void Finish(int winner, int me)
  {
   if (!Ready || winner > 1) return;
   StopAllCoroutines(); _on = true; _result = true; _winner = winner; _me = me; _cam.enabled = true; _darkK = 0; Layout(_port, _w, _h);
   for (int s = 0; s < 2; s++) { _show[s] = 0; _dash[s] = _turn[s] = _auraK[s] = _shieldK[s] = 0; _flash[s] = 1; _a[s].gameObject.SetActive(true); _a[s].Play(s == winner ? "win" : "lose", 0); }
   Update();
  }

  void Update()
  {
   if (_pvOn) { PreviewStep(); return; }
   if (!_on) { if (_back) { float bw = Screen.height > Screen.width ? 8.1f : 14.4f, bh = 22.5f - bw; _cam.orthographicSize = Screen.height / Mathf.Min(Screen.width / bw, Screen.height / bh) / 2; _cam.transform.localPosition = new Vector3(0, 0, -12); _darkM.SetColor("_Color", Color.clear); _bandM.SetColor("_Color", Color.clear); _w = 0; } return; }
   float dt = Time.unscaledDeltaTime; bool port = Screen.height > Screen.width;
   float W = port ? 8.1f : 14.4f, H = port ? 14.4f : 8.1f, k = Mathf.Min(Screen.width / W, Screen.height / H), h = Screen.height / k, w = Screen.width / k;
   if (port != _port || Mathf.Abs(h - _h) > .01f || Mathf.Abs(w - _w) > .01f) Layout(port, w, h);
   _darkK = Mathf.MoveTowards(_darkK, _result ? .72f : 0, dt * 2); _darkM.SetColor("_Color", new Color(.03f, .04f, .12f, _darkK));
   _band.localPosition = new Vector3(0, -_h / 2 + 1.5f, 10); _band.localScale = _port ? new Vector3(26, 17, 1) : new Vector3(26, 11, 1);
   _bandM.SetColor("_Color", new Color(.03f, .05f, .16f, _result ? 0 : _show[0] * (_port ? .95f : .6f)));
   _shake = Mathf.MoveTowards(_shake, 0, dt * 1.2f); _cam.transform.localPosition = new Vector3((Mathf.PerlinNoise(Time.unscaledTime * 31, 0) - .5f) * _shake, (Mathf.PerlinNoise(0, Time.unscaledTime * 29) - .5f) * _shake, -12);
   for (int s = 0; s < 2; s++)
   {
    _show[s] = Mathf.MoveTowards(_show[s], 1, dt / .28f); _flash[s] = Mathf.MoveTowards(_flash[s], 0, dt * 3.2f); _shieldK[s] = _shieldK[s] > 1 ? Mathf.MoveTowards(_shieldK[s], 1, dt * 3) : _shieldK[s];
    float sg = s == 0 ? 1 : -1, pop = _show[s] < 1 ? 1 + 2.7f * Mathf.Pow(_show[s] - 1, 3) + 1.7f * Mathf.Pow(_show[s] - 1, 2) : 1, size = Mathf.Max(.001f, _scale * pop);
    float gap = Mathf.Max(.9f, Mathf.Abs(_home[1].x - _home[0].x) - .62f * _scale); var p = _home[s] + new Vector3(sg * gap * _dash[s], 0, -2.5f * _dash[s]); // なぐる人を手前に
    var t = _a[s].transform; t.localPosition = p; t.localScale = new Vector3(size * (2 - pop), size, size);
    float yaw = _result ? 180 - sg * (_port ? 0 : 16) : 180 - sg * Mathf.Lerp(48, 78, _turn[s]);
    t.localRotation = Quaternion.Euler(-7, 0, 0) * Quaternion.Euler(0, yaw, 0); // 少し上から見る
    _a[s].Flash = new Color(1, 1, 1, _flash[s]);
    _shadow[s].localPosition = new Vector3(p.x, p.y + .03f, 6); _shadow[s].localScale = Vector3.zero;
    var ac = _auraC[s]; ac.a = _auraK[s] * .75f; _auraM[s].SetColor("_Color", ac); _aura[s].localPosition = new Vector3(p.x, p.y + 1.35f * _scale, 7); _aura[s].localScale = new Vector3(7.4f, 9.5f, 1) * (.9f + .1f * _auraK[s]);
    float sk = _shieldK[s]; _shieldM[s].SetColor("_Color", new Color(.45f, .82f, 1, Mathf.Clamp01(sk * .75f))); _shield[s].localPosition = new Vector3(p.x + sg * .25f * _scale, p.y + 1.36f * _scale, -5); _shield[s].localScale = new Vector3(2.5f, 6.2f, 1) * (.8f + .2f * sk) * (1 + .02f * Mathf.Sin(Time.unscaledTime * 9));
   }
  }

  void OnDestroy() { for (int s = 0; s < 2; s++) { Destroy(_auraM[s]); Destroy(_shieldM[s]); Destroy(_shadowM[s]); } Destroy(_starM); Destroy(_darkM); Destroy(_bandM); }
 }
}
