// なあ、これ✊やろうぜ：うごくイラストのキャラ1人（髪・体・顔・目・口に分けた絵を、細かいあみ目で曲げて動かす）
// 絵と設定は Data~/live_名前.bytes（使うときだけ読む）。作り方は Blender~/l2d
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreActor : MonoBehaviour
 {
  const float Unit = .87f / 1040; const float Bottom = .93f; // 絵の1ドット＝背の高さ1.8のうちの割合。絵の下のはしが腰
  const int Cell = 26; // あみ目の細かさ（絵のドット）

  // ---------- 絵と設定 ----------
  sealed class Part { public string N; public float X, Y, W, H, U, V, Uw, Vh; }
  sealed class Rig { public float W, H, Scale, Tw, Th, Px, Py, Cx, Cy, Chin, Ear, Tip, MouthW; public bool OpenMouth; public Vector2[] Mouth = new Vector2[3]; public readonly Dictionary<string, Part> P = new Dictionary<string, Part>(); public readonly float[][] Eye = new float[2][]; public RenderTexture Tex; }
  static readonly Dictionary<string, Rig> Rigs = new Dictionary<string, Rig>();

  /// <summary>使っていないキャラの絵を片付ける</summary>
  public static void Trim(params string[] use)
  {
   foreach (var k in new List<string>(Rigs.Keys)) if (Array.IndexOf(use, k) < 0) { if (Rigs[k].Tex != null) { Rigs[k].Tex.Release(); Destroy(Rigs[k].Tex); } Rigs.Remove(k); }
  }

  static Rig Load(string id)
  {
   Rig g; if (Rigs.TryGetValue(id, out g) && g.Tex != null && g.Tex.IsCreated()) return g;
   var b = NaakoreData.Get("live_" + id); if (b == null) return null;
   int nm = BitConverter.ToInt32(b, 0), nj = BitConverter.ToInt32(b, 4), na = BitConverter.ToInt32(b, 8);
   g = new Rig();
   foreach (var line in System.Text.Encoding.UTF8.GetString(b, 12, nm).Split('\n'))
   {
    var s = line.Split(' '); Func<int, float> f = i => float.Parse(s[i], CultureInfo.InvariantCulture);
    if (s[0] == "size") { g.W = f(1); g.H = f(2); g.Scale = f(3); g.Tw = f(4); g.Th = f(5); }
    else if (s[0] == "rig") { g.Px = f(1); g.Py = f(2); g.Cx = f(3); g.Cy = f(4); g.Chin = f(5); g.Ear = f(6); g.Tip = f(7); }
    else if (s[0] == "part") g.P[s[1]] = new Part { N = s[1], X = f(2), Y = f(3), W = f(4), H = f(5), U = f(6), V = f(7), Uw = f(8), Vh = f(9) };
    else if (s[0] == "eye") { int n = (int)f(2) * 6; var e = new float[n]; for (int i = 0; i < n; i++) e[i] = f(3 + i); g.Eye[(int)f(1)] = e; }
    else if (s[0] == "mouth") { g.OpenMouth = f(1) > 0; for (int i = 0; i < 3; i++) g.Mouth[i] = new Vector2(f(2 + i * 2), f(3 + i * 2)); g.MouthW = f(8); }
   }
   Texture2D c = new Texture2D(2, 2, TextureFormat.RGB24, false), a = new Texture2D(2, 2, TextureFormat.RGB24, false); var q = new byte[nj]; Buffer.BlockCopy(b, 12 + nm, q, 0, nj); c.LoadImage(q, true); q = new byte[na]; Buffer.BlockCopy(b, 12 + nm + nj, q, 0, na); a.LoadImage(q, true);
   g.Tex = new RenderTexture(c.width, c.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "live_" + id }; g.Tex.Create();
   var m = new Material(Resources.Load<Shader>("Naakore/Chr/NaakoreLiveMerge")); m.SetTexture("_Alpha", a); Graphics.Blit(c, g.Tex, m); g.Tex.GenerateMips(); Destroy(m); Destroy(c); Destroy(a);
   Rigs[id] = g; return g;
  }

  // ---------- 作る ----------
  public string Id { get; private set; }
  /// <summary>体の光り具合（出てくるとき・なぐられたとき）</summary>
  public Color Flash;
  /// <summary>しゃべっているときの口の開き（0〜1）</summary>
  public float Mouth;
  /// <summary>顔の向き（-1〜1。右が＋）。舞台が決める</summary>
  public float Look;
  float LookIn { get { return Look * Mathf.Sign(transform.localScale.x); } } // 左右を反転して出しているとき
  /// <summary>絵が読みこめて、もう映っているか</summary>
  public bool Shown { get { return _rig != null; } }

  Rig _rig; Mesh _mesh; Material _mat; MeshRenderer _r; float _in;
  Vector3[] _v; Vector2[] _uv; Color32[] _c;
  // あみ目の点：どの絵の、どこの点か
  enum L { Hair, Body, Face, Eye, Lash, Wisp, Mouth, Open }
  sealed class Lay { public L K; public int From, N, Eye; public float[] X, Y; }
  readonly List<Lay> _lay = new List<Lay>(); int _cols; float[] _sway, _dome, _hw, _neck, _up, _br;
  float[] _gx, _gy;

  public static NaakoreActor Create(Transform parent, string id)
  {
   var go = new GameObject("Actor_" + id); go.transform.SetParent(parent, false);
   var a = go.AddComponent<NaakoreActor>(); a.Id = id;
   a._mat = new Material(Resources.Load<Shader>("Naakore/Chr/NaakoreLive")) { renderQueue = 3000 }; a._mesh = new Mesh { name = "live_" + id }; a._mesh.MarkDynamic();
   var b = new GameObject("Mesh"); b.transform.SetParent(go.transform, false); b.AddComponent<MeshFilter>().sharedMesh = a._mesh; a._r = b.AddComponent<MeshRenderer>(); a._r.sharedMaterial = a._mat; a._r.shadowCastingMode = ShadowCastingMode.Off; a._r.receiveShadows = false; a._r.enabled = false;
   a._seed = UnityEngine.Random.value * 50; a.Play("idle", 0); a.TryBuild(); return a;
  }

  static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

  void TryBuild()
  {
   var g = Load(Id); if (g == null) return; _rig = g; _in = 0;
   var X = new List<float>(); var Y = new List<float>(); var uv = new List<Vector2>(); var tri = new List<int>(); _lay.Clear();
   Action<string, L, int> grid = (n, k, eye) =>
   {
    var p = g.P[n]; bool eyeish = k == L.Eye || k == L.Lash || k == L.Wisp;
    int nx = Mathf.Max(1, Mathf.CeilToInt(p.W / (eyeish ? 3.2f : k == L.Mouth ? 6 : Cell))), ny = Mathf.Max(1, Mathf.CeilToInt(p.H / (eyeish ? 5f : k == L.Mouth ? 6 : Cell)));
    if (k == L.Open) { nx = 12; ny = 3; }
    int f0 = X.Count;
    for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++)
    {
     float u = i / (float)nx, v = j / (float)ny; if (k == L.Open) { X.Add(u); Y.Add(v); } else { X.Add(p.X + u * p.W); Y.Add(p.Y + v * p.H); }
     uv.Add(new Vector2((p.U + u * p.Uw) / g.Tw, 1 - (p.V + v * p.Vh) / g.Th));
     if (i < nx && j < ny) { int a = f0 + j * (nx + 1) + i; tri.Add(a); tri.Add(a + 1); tri.Add(a + nx + 1); tri.Add(a + 1); tri.Add(a + nx + 2); tri.Add(a + nx + 1); }
    }
    _lay.Add(new Lay { K = k, From = f0, N = X.Count - f0, Eye = eye });
   };
   // 後ろから順に
   grid("K", L.Hair, 0); grid("B", L.Body, 0); grid("A", L.Face, 0);
   for (int e = 0; e < 2; e++) grid("E" + e, L.Eye, e); for (int e = 0; e < 2; e++) grid("W" + e, L.Wisp, e); for (int e = 0; e < 2; e++) grid("L" + e, L.Lash, e);
   grid("O", L.Open, 0); grid("M", L.Mouth, 0); grid("H", L.Hair, 0);
   int c = X.Count; _gx = X.ToArray(); _gy = Y.ToArray(); _uv = uv.ToArray(); _v = new Vector3[c]; _c = new Color32[c]; for (int i = 0; i < c; i++) _c[i] = new Color32(255, 255, 255, 255);
   _sway = new float[c]; _dome = new float[c]; _hw = new float[c]; _neck = new float[c]; _up = new float[c]; _br = new float[c]; for (int i = 0; i < c; i++) Weigh(i, _gx[i], _gy[i]);
   _mesh.Clear(); _mesh.vertices = _v; _mesh.uv = _uv; _mesh.colors32 = _c; _mesh.SetTriangles(tri, 0); _mesh.bounds = new Bounds(new Vector3(0, 1.3f, 0), new Vector3(4, 4, 1));
   _mat.SetTexture("_MainTex", g.Tex); _r.enabled = true; Shape();
  }

  void Weigh(int i, float x, float y)
  {
   var g = _rig; float r = (g.Chin - g.Cy) * 1.25f, dx = x - g.Cx, dy = (y - g.Cy) * .9f, d2 = (dx * dx + dy * dy) / (r * r);
   _sway[i] = Mathf.Pow(Mathf.Clamp01((y - g.Ear) / (g.Tip - g.Ear)), 1.25f); _dome[i] = Mathf.Clamp01(1 - d2 * .55f);
   _hw[i] = 1 - .72f * SS(g.Chin - 10, g.Chin + (g.Tip - g.Chin) * .85f + 30, y); _neck[i] = SS(g.Py + 45, g.Chin - 25, y);
   _up[i] = Mathf.Clamp((g.H - y) / (g.H - g.Py), 0, 1.6f); _br[i] = SS(g.H, g.Py, y);
  }

  void OnDestroy() { if (_mat != null) Destroy(_mat); if (_mesh != null) Destroy(_mesh); }

  // ---------- 動き ----------
  /// <summary>そのときの姿勢</summary>
  struct Pose
  {
   public float Roll, Yaw, Pit, Lean, X, Y, Close, Happy, Open;
   public static Pose Mix(Pose a, Pose b, float w) { Func<float, float, float> m = (p, q) => p + (q - p) * w; return new Pose { Roll = m(a.Roll, b.Roll), Yaw = m(a.Yaw, b.Yaw), Pit = m(a.Pit, b.Pit), Lean = m(a.Lean, b.Lean), X = m(a.X, b.X), Y = m(a.Y, b.Y), Close = m(a.Close, b.Close), Happy = m(a.Happy, b.Happy), Open = m(a.Open, b.Open) }; }
  }
  static float Len(string c) { switch (c) { case "attack": return 1.2f; case "barrier": return 1.6f; case "charge": return 1.7f; case "hit": return .95f; case "dodge": return 1f; default: return -1; } }
  /// <summary>a から b の間だけ 1（両はしは d 秒でなめらかに）</summary>
  static float Win(float t, float a, float b, float d) { return SS(a, a + d, t) * (1 - SS(b - d, b, t)); }

  Pose At(string c, float t)
  {
   float T = _time + _seed; var p = new Pose { Roll = 1.7f * Mathf.Sin(T * .72f) + .8f * Mathf.Sin(T * 1.31f + 1), Yaw = .75f * Mathf.Sin(T * .47f + 2) + .3f * Mathf.Sin(T * 1.07f), Pit = .45f * Mathf.Sin(T * .83f), Lean = .22f * Mathf.Sin(T * .55f + .5f) };
   float lk = LookIn, s = Mathf.Abs(lk) < .05f ? 1 : Mathf.Sign(lk);
   switch (c)
   {
    case "attack": { float a = Win(t, 0, .34f, .14f), b = Win(t, .26f, 1.05f, .16f); p.Roll += s * (-6 * a + 7 * b); p.Lean += s * (-.9f * a + 1.7f * b); p.Pit += -.6f * a + .9f * b; p.Close = .28f * b; p.Open = .75f * Win(t, .26f, .8f, .08f); break; }
    case "barrier": { float a = SS(0, .16f, t) * (1 - SS(1.35f, 1.6f, t)); p.Roll = p.Roll * .4f - s * 4 * a; p.Lean += -s * .9f * a; p.Pit += .9f * a; p.Close = .3f * a; break; }
    case "charge": { float a = Win(t, 0, 1f, .2f), b = Win(t, .85f, 1.7f, .16f); p.Pit += 1.2f * a - .9f * b; p.Close = SS(0, .18f, t) * (1 - SS(.85f, 1f, t)); p.Y = -.012f * a + .02f * b; p.Roll = p.Roll * .5f + 3 * b; p.Open = .35f * Win(t, .95f, 1.4f, .1f); break; }
    case "hit": { float a = SS(0, .05f, t) * (1 - SS(.5f, .95f, t)), q = Mathf.Sin(t * 46) * Mathf.Exp(-t * 7); p.Roll += -s * 10 * a + q * 3; p.Lean += -s * 1.6f * a; p.Pit += -1.2f * a; p.X = q * .012f; p.Close = SS(0, .05f, t) * (1 - SS(.55f, .75f, t)); p.Open = .8f * Win(t, 0, .5f, .06f); break; }
    case "dodge": { float a = Win(t, 0, .8f, .16f); p.X = -s * .16f * a; p.Roll += -s * 7 * a; p.Lean += -s * .8f * a; p.Y = -.03f * a; p.Open = .3f * a; break; }
    case "win": { float a = SS(0, .25f, t), h = Mathf.Abs(Mathf.Sin(t * 5.2f)) * Mathf.Exp(-t * .55f); p.Y = .035f * h; p.Roll += 4 * Mathf.Sin(t * 2.6f) * Mathf.Exp(-t * .3f); p.Pit += -.4f * a; float hp = a * (t % 5.2f < 3f || t < 3 ? 1 : 0); p.Happy = p.Close = hp; p.Open = .55f * a * (t < 2.2f ? 1 : .25f); break; }
    case "lose": { float a = SS(0, .5f, t); p.Pit += 1.7f * a; p.Roll = p.Roll * .5f + 5.5f * a; p.Lean += -.5f * a; p.Y = -.03f * a; p.Close = Mathf.Lerp(0, .62f, a) + .38f * Win(t % 6, 1.2f, 3.4f, .5f) * a; break; }
   }
   return p;
  }

  string _clip = "idle", _old; float _t, _tOld, _fade, _fadeLen, _hold = -1, _time, _seed;
  public string Playing { get { return _clip; } }
  /// <summary>動きを始める。hold を渡すと、その秒で止まって待つ（Release で続き）</summary>
  public void Play(string clip, float fade = .1f, float hold = -1) { _old = _clip; _tOld = _t; _clip = clip; _t = 0; _fade = 0; _fadeLen = Mathf.Max(fade, .001f); _hold = hold; }
  public void Release() { _hold = -1; }

  // まばたき：すばやく閉じて、少しゆっくり開く。たまに2回続ける
  float _blinkAt = 1.4f, _blinkT = -1; bool _twice;
  float Blink(float dt)
  {
   if (_blinkT < 0) { _blinkAt -= dt; if (_blinkAt > 0) return 0; _blinkT = 0; _twice = UnityEngine.Random.value < .18f; }
   _blinkT += dt; const float a = .075f, b = .045f, c = .15f; float t = _blinkT;
   if (t < a) return SS(0, 1, t / a); if (t < a + b) return 1; if (t < a + b + c) { float u = (t - a - b) / c; return (1 - u) * (1 - u) * (1 + .5f * u); }
   _blinkT = -1; _blinkAt = _twice ? .09f : UnityEngine.Random.Range(1.6f, 4.2f); return 0;
  }

  // おくれてついてくる髪（ばね）
  float _rollS, _rollV, _yawS, _yawV, _push, _pushV, _lastX; bool _spring;
  static void Spring(ref float x, ref float v, float to, float w, float z, float dt) { v += ((to - x) * w * w - 2 * z * w * v) * dt; x += v * dt; }

  Pose _p; float _close, _mouth;
  void LateUpdate()
  {
   float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); _time += dt;
   if (_rig == null) { TryBuild(); if (_rig == null) return; }
   if (!_rig.Tex.IsCreated()) { _rig = null; _r.enabled = false; return; }
   _in = Mathf.MoveTowards(_in, 1, dt / .25f);
   _t += dt; if (_hold >= 0) _t = Mathf.Min(_t, _hold); float len = Len(_clip); if (len > 0 && _t >= len) Play("idle", .2f);
   _p = At(_clip, _t); if (_old != null) { _tOld += dt; _fade += dt; float w = SS(0, 1, _fade / _fadeLen); if (w >= 1) _old = null; else _p = Pose.Mix(At(_old, _tOld), _p, w); }
   _p.Yaw += LookIn * 1.1f;
   _close = Mathf.Max(_p.Close, Blink(dt)); _mouth = Mathf.Lerp(_mouth, Mathf.Clamp01(Mathf.Max(Mouth, Mouth > .02f ? 0 : _p.Open)), 1 - Mathf.Exp(-dt * 28));
   _om = Mathf.Lerp(_om, Mouth > .02f ? Mathf.Lerp(.3f, 1.15f, _mouth) : _clip == "lose" ? .35f : 1, 1 - Mathf.Exp(-dt * 24));
   float x = transform.localPosition.x / Mathf.Max(.01f, Mathf.Abs(transform.localScale.y)) / Unit * Mathf.Sign(transform.localScale.x) + _p.Lean * 40 + _p.X / Unit;
   if (!_spring) { _spring = true; _rollS = _p.Roll; _yawS = _p.Yaw; _lastX = x; }
   float vx = Mathf.Clamp((x - _lastX) / Mathf.Max(dt, .001f), -1500, 1500); _lastX = x;
   for (int k = 0; k < 2; k++) { Spring(ref _rollS, ref _rollV, _p.Roll, 6.5f, .32f, dt / 2); Spring(ref _yawS, ref _yawV, _p.Yaw, 7, .35f, dt / 2); Spring(ref _push, ref _pushV, -vx * .035f, 8, .3f, dt / 2); }
   _push = Mathf.Clamp(_push, -34, 34);
   Shape(); _mat.SetColor("_Flash", Flash); _mat.SetColor("_Tone", new Color(1, 1, 1, _in));
  }

  // 決まった点での目の線（u＝開いた上まつげ, c＝閉じた線, j＝にっこりの線, l＝下まぶた）
  float EyeLine(float[] e, float x, int k)
  {
   int n = e.Length / 6; float x0 = e[0], x1 = e[(n - 1) * 6], f = Mathf.Clamp((x - x0) / (x1 - x0) * (n - 1), 0, n - 1.001f); int i = (int)f; f -= i; return e[i * 6 + k] + (e[i * 6 + 6 + k] - e[i * 6 + k]) * f;
  }

  void Shape()
  {
   var g = _rig; float k = Unit * g.Scale, a = _p.Roll * Mathf.Deg2Rad, ca = Mathf.Cos(a) - 1, sa = Mathf.Sin(a), a2 = _rollS * Mathf.Deg2Rad, ca2 = Mathf.Cos(a2) - 1, sa2 = Mathf.Sin(a2), t = _time + _seed, br = Mathf.Sin(t * 1.75f), ox = _p.X / Unit, oy = -_p.Y / Unit;
   float yaw = _p.Yaw, pit = _p.Pit, happy = _p.Happy; float mo = _mouth;
   foreach (var l in _lay)
   {
    var e = l.K == L.Eye || l.K == L.Lash || l.K == L.Wisp ? g.Eye[l.Eye] : null; int to = l.From + l.N;
    byte al = 255; if (l.K == L.Wisp) al = (byte)(255 * Mathf.Clamp01(1 - _close * 4)); else if (l.K == L.Eye) al = (byte)(255 * Mathf.Clamp01((.97f - _close) * 14));
    float open = Mathf.Clamp01(mo * 1.15f); if (l.K == L.Open) al = (byte)(g.OpenMouth ? 0 : 255 * Mathf.Clamp01((mo - .06f) * 12)); else if (l.K == L.Mouth && !g.OpenMouth) al = (byte)(255 * Mathf.Clamp01(1 - (mo - .06f) * 12));
    for (int i = l.From; i < to; i++)
    {
     float x = _gx[i], y = _gy[i], u0 = 0;
     switch (l.K)
     {
      case L.Eye: { float u = EyeLine(e, x, 1), c = Mathf.Lerp(EyeLine(e, x, 2), EyeLine(e, x, 3), happy), top = u + (c - u) * _close, y0 = y; if (y < top) y = top; u0 = y - y0; break; } // まぶたより上は見えない
      case L.Lash: { float u = EyeLine(e, x, 1), c = Mathf.Lerp(EyeLine(e, x, 2), EyeLine(e, x, 3), happy); y = u + (c - u) * _close + (y - u) * (1 - .35f * _close); break; }
      case L.Mouth: if (g.OpenMouth) { float m = Mathf.Min(g.Mouth[0].y, g.Mouth[2].y) - 2; if (y > m) y = m + (y - m) * _om; } break;
      case L.Open:
      {
       Vector2 p0 = g.Mouth[0], p1 = g.Mouth[1], p2 = g.Mouth[2]; float u = Mathf.Lerp(.06f, .94f, x), n = 1 - u; var c = p0 * (n * n) + p1 * (2 * n * u) + p2 * (u * u); var ax = (p2 - p0).normalized; float wide = (p2 - p0).magnitude; var dn = new Vector2(-ax.y, ax.x); var mid = (p0 + p2) / 2; c = mid + (c - mid) * (1 - .16f * open);
       c += dn * ((y - .1f) * wide * .62f * open - open * wide * .05f); x = c.x; y = c.y; Weigh(i, x, y); break;
      }
     }
     _c[i].a = al;
     // 頭（首を中心に回る）
     float dx = x - g.Px, dy = y - g.Py, hx = dx * ca - dy * sa + yaw * 7, hy = dx * sa + dy * ca + pit * 5, lean = _p.Lean * _up[i] * _up[i] * 26, by = -br * 3.4f * _br[i], X, Y;
     if (l.K == L.Body) { X = lean + hx * _neck[i]; Y = by + hy * _neck[i]; }
     else if (l.K == L.Hair)
     {
      float s = _sway[i], m = SS(0, .7f, s), lx = dx * ca2 - dy * sa2 + _yawS * 7, ly = dx * sa2 + dy * ca2 + pit * 5, ph = x * .011f + Mathf.Sin(y * .006f) * .9f;
      X = lean + (hx + (lx - hx) * m) * _hw[i] + s * (9 * Mathf.Sin(t * 1.5f - s * 2.6f + ph) + 4.5f * Mathf.Sin(t * 2.7f - s * 4.2f + ph * 2.3f) + _push); Y = by + (hy + (ly - hy) * m) * _hw[i] + s * 2.2f * Mathf.Sin(t * 1.9f - s * 2 + ph * 1.7f);
     }
     else { X = lean + hx + yaw * 7 * _dome[i]; Y = by + hy + pit * 5 * _dome[i]; }
     _v[i] = new Vector3((x + X - g.W / 2 + ox) * k, Bottom + (g.H - y - Y - oy) * k, 0);
     if (l.K == L.Eye) { var p = g.P["E" + l.Eye]; _uv[i].y = 1 - (p.V + (_gy[i] + u0 - p.Y) / p.H * p.Vh) / g.Th; }
    }
   }
   _mesh.vertices = _v; _mesh.uv = _uv; _mesh.colors32 = _c;
  }
  float _om = 1;
 }
}
