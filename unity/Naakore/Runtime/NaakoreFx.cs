// なあ、これ✊やろうぜ：画面の演出の部品。粒をまく（Spray）、光の筋（Rays）、画面がガラスのように割れる（Shards）、画面がバグる（Slices）
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RCJ.Games.Naakore
{
 public abstract class NaakoreFxGraphic : MaskableGraphic
 {
  public Texture Tex; public override Texture mainTexture { get { return Tex != null ? Tex : s_WhiteTexture; } }
  static Material _add; static Material AddMat() { if (_add == null) { var s = Resources.Load<Shader>("Naakore/Art3D/NaakoreUiAdd"); if (s != null) _add = new Material(s); } return _add; }

  /// <summary>画面いっぱいに重ねる。add：光を足す描き方</summary>
  protected static T Make<T>(Transform parent, bool add) where T : NaakoreFxGraphic
  {
   var g = new GameObject(typeof(T).Name, typeof(RectTransform)); var rt = (RectTransform)g.transform; rt.SetParent(parent, false); rt.sizeDelta = new Vector2(100, 100);
   var c = g.AddComponent<T>(); c.raycastTarget = false; c.maskable = false; if (add) c.material = AddMat(); return c;
  }
  protected static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect uv, Color32 col)
  {
   int n = vh.currentVertCount; vh.AddVert(a, col, new Vector2(uv.xMin, uv.yMin)); vh.AddVert(b, col, new Vector2(uv.xMin, uv.yMax)); vh.AddVert(c, col, new Vector2(uv.xMax, uv.yMax)); vh.AddVert(d, col, new Vector2(uv.xMax, uv.yMin));
   vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
  }
 }

 /// <summary>粒の絵（pic_fx は 4×4。左上から）</summary>
 public enum Dot { Soft, Spark, Petal, Leaf, Bubble, Note, Drop, Snow, Bolt, Fire, Star, Coin, Heart, Shard, Ring, Paper }

 public sealed class NaakoreSpray : NaakoreFxGraphic
 {
  struct P { public Vector2 Pos, V; public float Rot, Vr, Size, Life, Age, Grav, Drag, Sway, Grow, Delay; public int Cell; public Color C; }
  readonly List<P> _p = new List<P>(); const int Max = 700;
  public int Count { get { return _p.Count; } }
  public static NaakoreSpray On(Transform parent, bool add) { var s = Make<NaakoreSpray>(parent, add); s.Tex = NaakoreModels.Tex("pic_fx"); return s; }
  public void Clear() { _p.Clear(); SetVerticesDirty(); }

  /// <summary>pos から粒をまく。ang・wide は度（90＝上）。grav は下向きの強さ、grow は大きくなる速さ</summary>
  public void Emit(Vector2 pos, int n, Dot[] cells, Color[] cols, float speed, float size, float life, float grav = 0, float ang = 90, float wide = 360, float drag = 1.6f, float sway = 0, float area = 0, float grow = 0, float delay = 0)
  {
   for (int i = 0; i < n && _p.Count < Max; i++)
   {
    float a = (ang + Random.Range(-.5f, .5f) * wide) * Mathf.Deg2Rad; var cell = cells[Random.Range(0, cells.Length)]; bool flat = cell == Dot.Soft || cell == Dot.Ring || cell == Dot.Fire || cell == Dot.Drop;
    _p.Add(new P { Pos = pos + Random.insideUnitCircle * area, V = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(.35f, 1f), Rot = flat ? 0 : Random.Range(0f, 360f), Vr = flat ? 0 : Random.Range(-240f, 240f), Size = size * Random.Range(.55f, 1.15f), Life = life * Random.Range(.65f, 1.1f), Grav = grav, Drag = drag, Sway = sway * Random.Range(.5f, 1.5f), Grow = grow, Delay = delay * Random.value, Cell = (int)cell, C = cols[Random.Range(0, cols.Length)] });
   }
   SetVerticesDirty();
  }
  /// <summary>まわりから pos に集まる</summary>
  public void Gather(Vector2 pos, int n, Dot[] cells, Color[] cols, float dist, float size, float life)
  {
   for (int i = 0; i < n && _p.Count < Max; i++) { float a = Random.value * 6.283f, l = life * Random.Range(.7f, 1), d = dist * Random.Range(.6f, 1.1f); var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); _p.Add(new P { Pos = pos + u * d, V = -u * d / l, Size = size * Random.Range(.5f, 1.1f), Life = l, Vr = 90, Cell = (int)cells[Random.Range(0, cells.Length)], C = cols[Random.Range(0, cols.Length)] }); }
   SetVerticesDirty();
  }

  void Update()
  {
   if (_p.Count == 0) return; float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
   for (int i = _p.Count - 1; i >= 0; i--)
   {
    var q = _p[i]; if (q.Delay > 0) { q.Delay -= dt; _p[i] = q; continue; }
    q.Age += dt; if (q.Age >= q.Life) { _p[i] = _p[_p.Count - 1]; _p.RemoveAt(_p.Count - 1); continue; }
    q.V *= Mathf.Exp(-q.Drag * dt); q.V.y -= q.Grav * dt; q.Pos += q.V * dt; if (q.Sway != 0) q.Pos.x += Mathf.Sin(q.Age * 3 + q.Size) * q.Sway * dt; q.Rot += q.Vr * dt; q.Size += q.Grow * dt; _p[i] = q;
   }
   SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear();
   foreach (var q in _p)
   {
    if (q.Delay > 0) continue; float u = q.Age / q.Life, a = Mathf.Min(1, u * 12) * Mathf.Clamp01((1 - u) * 2.2f), r = q.Rot * Mathf.Deg2Rad, h = q.Size / 2; if (q.Cell == (int)Dot.Drop) r = Mathf.Atan2(q.V.y, q.V.x) - Mathf.PI / 2;
    var x = new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * h; var y = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)) * h; if (q.Cell == (int)Dot.Paper || q.Cell == (int)Dot.Petal || q.Cell == (int)Dot.Coin) x *= Mathf.Cos(q.Age * 6 + q.Size); // ひらひら
    var c = q.C; c.a *= a; Quad(vh, q.Pos - x - y, q.Pos - x + y, q.Pos + x + y, q.Pos + x - y, new Rect(q.Cell % 4 / 4f + .004f, .75f - q.Cell / 4 * .25f + .004f, .242f, .242f), c);
   }
  }
 }

 /// <summary>まん中から広がる光の筋。Hue：虹色</summary>
 public sealed class NaakoreRays : NaakoreFxGraphic
 {
  public int N = 14; public float Radius = 1500, Power = 1, Spin = 12, Wide = .5f; public bool Hue; public Color A = Color.white, B = Color.white; float _t;
  public static NaakoreRays On(Transform parent, Color a, Color b, bool hue = false) { var s = Make<NaakoreRays>(parent, true); s.A = a; s.B = b; s.Hue = hue; s.Power = 0; return s; }
  void Update() { _t += Time.unscaledDeltaTime; rectTransform.localRotation = Quaternion.Euler(0, 0, _t * Spin); SetVerticesDirty(); }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear(); if (Power <= .002f) return; float st = Mathf.PI * 2 / N;
   for (int i = 0; i < N; i++)
   {
    float a = i * st, w = st * Wide * (.75f + .25f * Mathf.Sin(_t * 1.7f + i * 2.1f)); var c = Hue ? Color.HSVToRGB(Mathf.Repeat(i / (float)N + _t * .08f, 1), .75f, 1) : i % 2 == 0 ? A : B; var c0 = c; c0.a = c.a * Power; var c1 = c; c1.a = 0; int n = vh.currentVertCount;
    vh.AddVert(Vector3.zero, c0, Vector2.zero); vh.AddVert(new Vector3(Mathf.Cos(a - w / 2), Mathf.Sin(a - w / 2)) * Radius, c1, Vector2.zero); vh.AddVert(new Vector3(Mathf.Cos(a + w / 2), Mathf.Sin(a + w / 2)) * Radius, c1, Vector2.zero); vh.AddTriangle(n, n + 1, n + 2);
   }
  }
 }

 /// <summary>流れ星のしっぽ。頭（Head）から、来た方向（Dir）へのびて消える</summary>
 public sealed class NaakoreTrail : NaakoreFxGraphic
 {
  public Vector2 Head, Dir; public float Len, Wide, Power = 1; public Color C = Color.white; public bool Hue;
  public static NaakoreTrail On(Transform parent, Color c, float wide, bool hue = false) { var s = Make<NaakoreTrail>(parent, true); s.C = c; s.Wide = wide; s.Hue = hue; return s; }
  void Update() { SetVerticesDirty(); }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear(); if (Len < 1 || Power <= 0) return; var n = new Vector2(-Dir.y, Dir.x); const int K = 14;
   for (int pass = 0; pass < 3; pass++)
   {
    float w = Wide * (pass == 0 ? 1 : pass == 1 ? .45f : .16f), a = pass == 0 ? .28f : pass == 1 ? .55f : .95f; int b = vh.currentVertCount;
    for (int k = 0; k <= K; k++)
    {
     float u = k / (float)K; var c = pass == 2 ? Color.white : Hue ? Color.HSVToRGB(Mathf.Repeat(u * 1.1f - Time.unscaledTime * .6f, 1), .8f, 1) : C; c.a = a * Power * Mathf.Pow(1 - u, 1.5f); var e = c; e.a = 0; var p = Head + Dir * (Len * u); float h = w * (1 - u * .85f) * Mathf.Min(1, .35f + u * 6);
     vh.AddVert(p - n * h, e, Vector2.zero); vh.AddVert(p, c, Vector2.zero); vh.AddVert(p + n * h, e, Vector2.zero);
     if (k > 0) { int q = b + k * 3; vh.AddTriangle(q - 3, q - 2, q + 1); vh.AddTriangle(q - 3, q + 1, q); vh.AddTriangle(q - 2, q - 1, q + 2); vh.AddTriangle(q - 2, q + 2, q + 1); }
    }
   }
  }
 }

 /// <summary>オーロラ。Hue：虹色（ウルトラレア以上が確定したとき）</summary>
 public sealed class NaakoreAurora : NaakoreFxGraphic
 {
  public float Power, Width = 2000, Height = 900; public bool Hue; public Color C = Color.white; float _t;
  public static NaakoreAurora On(Transform parent, Color c, bool hue) { var s = Make<NaakoreAurora>(parent, true); s.C = c; s.Hue = hue; return s; }
  void Update() { _t += Time.unscaledDeltaTime; if (Power > 0) SetVerticesDirty(); }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear(); if (Power <= .003f) return; const int K = 56;
   for (int l = 0; l < 3; l++)
   {
    int b = vh.currentVertCount;
    for (int k = 0; k <= K; k++)
    {
     float u = k / (float)K, x = (u - .5f) * Width, y = l * 150 - 190 + Mathf.Sin(u * 7 + _t * (.5f + l * .2f) + l * 2) * 95 + Mathf.Sin(u * 17 - _t * .8f + l) * 30, a = (.30f + .22f * Mathf.Sin(u * 31 + _t * 1.7f + l * 4)) * Power * (1 - l * .18f);
     var c = Hue ? Color.HSVToRGB(Mathf.Repeat(u * 1.4f + l * .22f + _t * .09f, 1), .78f, 1) : C; var top = Hue ? Color.HSVToRGB(Mathf.Repeat(u * 1.4f + l * .22f + _t * .09f + .22f, 1), .7f, 1) : C; var z = c; z.a = 0; c.a = a; top.a = 0;
     vh.AddVert(new Vector3(x, y - 60), z, Vector2.zero); vh.AddVert(new Vector3(x, y), c, Vector2.zero); vh.AddVert(new Vector3(x + 40, y + Height * (.6f + .25f * Mathf.Sin(u * 11 + l))), top, Vector2.zero);
     if (k > 0) { int q = b + k * 3; vh.AddTriangle(q - 3, q - 2, q + 1); vh.AddTriangle(q - 3, q + 1, q); vh.AddTriangle(q - 2, q - 1, q + 2); vh.AddTriangle(q - 2, q + 2, q + 1); }
    }
   }
  }
 }

 /// <summary>写した画面が、ガラスのように割れて飛びちる</summary>
 public sealed class NaakoreShards : NaakoreFxGraphic
 {
  struct S { public Vector2 A, B, C, O, V; public Vector3 Axis; public float W, Delay; }
  S[] _s; Vector2 _size, _hit; float _far; Rect _uv = new Rect(0, 0, 1, 1); int _fine;
  /// <summary>ひびの広がり（0〜1）と、割れてからの秒数（マイナスはまだ）</summary>
  public float Crack, T = -1;
  public static NaakoreShards On(Transform parent, Texture tex, Vector2 size, Vector2 hit, Rect? uv = null, int fine = 0)
  {
   var s = Make<NaakoreShards>(parent, false); s.Tex = tex; s._size = size; s._hit = hit; s._uv = uv ?? s._uv; s._fine = fine; s.Build(); return s;
  }
  void Build()
  {
   int nx = _fine > 0 ? _fine : _size.x > _size.y ? 15 : 9, ny = _fine > 0 ? _fine : _size.x > _size.y ? 9 : 15; var g = new Vector2[nx + 1, ny + 1]; _far = _size.magnitude * .62f;
   for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) g[x, y] = new Vector2((x / (float)nx - .5f) * _size.x + (x > 0 && x < nx ? Random.Range(-.36f, .36f) * _size.x / nx : 0), (y / (float)ny - .5f) * _size.y + (y > 0 && y < ny ? Random.Range(-.36f, .36f) * _size.y / ny : 0));
   _s = new S[nx * ny * 2]; int k = 0;
   for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
    {
     Vector2 a = g[x, y], b = g[x, y + 1], c = g[x + 1, y + 1], d = g[x + 1, y]; if ((x + y) % 2 == 0) { _s[k++] = One(a, b, c); _s[k++] = One(a, c, d); } else { _s[k++] = One(a, b, d); _s[k++] = One(b, c, d); }
    }
  }
  S One(Vector2 a, Vector2 b, Vector2 c)
  {
   var o = (a + b + c) / 3; var d = o - _hit; float r = d.magnitude; return new S { A = a, B = b, C = c, O = o, V = d.normalized * Random.Range(250, 900) * Mathf.Clamp(1.3f - r / _far, .35f, 1.3f) + Random.insideUnitCircle * 160 + Vector2.up * 220, Axis = Random.onUnitSphere, W = Random.Range(140f, 620f), Delay = _fine > 0 ? 0 : r / _far * .32f };
  }
  void Update() { SetVerticesDirty(); }
  Vector3 Place(Vector2 p, S s, float t, Quaternion q) { Vector3 v = q * (p - s.O); float z = 1 / Mathf.Max(.25f, 1 - v.z * .0009f - t * t * .10f * (s.W / 620f)); var o = s.O + s.V * t + Vector2.down * 1500 * t * t; return new Vector3(o.x + v.x * z, o.y + v.y * z, 0); }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear(); if (_s == null) return;
   foreach (var s in _s)
   {
    float t = Mathf.Max(0, T - s.Delay), near = Mathf.Clamp01(Crack * 1.15f - (s.O - _hit).magnitude / _far); var q = Quaternion.AngleAxis(s.W * t + (near > 0 && T < 0 ? near * 2.2f : 0), s.Axis); float sh = t > 0 ? .55f + .75f * Mathf.Abs((q * Vector3.forward).z) : 1 - near * .12f * Mathf.Repeat(s.W, 1); sh = Mathf.Min(1.2f, sh);
    var c = new Color(Mathf.Min(1, sh), Mathf.Min(1, sh), Mathf.Min(1, sh * 1.05f), 1 - Mathf.Clamp01((t - 1.5f) * 1.6f)); Vector3 a = Place(s.A, s, t, q), b = Place(s.B, s, t, q), d = Place(s.C, s, t, q); int n = vh.currentVertCount;
    vh.AddVert(a, c, Uv(s.A)); vh.AddVert(b, c, Uv(s.B)); vh.AddVert(d, c, Uv(s.C)); vh.AddTriangle(n, n + 1, n + 2);
   }
  }
  Vector2 Uv(Vector2 p) { return new Vector2(_uv.x + (p.x / _size.x + .5f) * _uv.width, _uv.y + (p.y / _size.y + .5f) * _uv.height); }

  /// <summary>白いひびの線（上に重ねる）</summary>
  public sealed class Lines : NaakoreFxGraphic
  {
   public NaakoreShards Of; public static Lines On(Transform parent, NaakoreShards of) { var l = Make<Lines>(parent, false); l.Of = of; return l; }
   void Update() { SetVerticesDirty(); }
   protected override void OnPopulateMesh(VertexHelper vh)
   {
    vh.Clear(); if (Of == null || Of.T > 0) return;
    foreach (var s in Of._s) { Line(vh, s.A, s.B); Line(vh, s.B, s.C); Line(vh, s.C, s.A); }
   }
   void Line(VertexHelper vh, Vector2 a, Vector2 b)
   {
    float k = Of.Crack * 1.15f - ((a + b) / 2 - Of._hit).magnitude / Of._far; if (k <= 0) return; var n = (b - a).normalized; var w = new Vector2(-n.y, n.x) * Mathf.Min(2.6f, 1 + k * 3); Quad(vh, a - w, a + w, b + w * .5f, b - w * .5f, new Rect(0, 0, 1, 1), new Color(.93f, .98f, 1, Mathf.Clamp01(k * 5) * .9f));
   }
  }
 }

 /// <summary>写した画面が横にずれて、色がにじむ（バグった感じ）</summary>
 public sealed class NaakoreSlices : NaakoreFxGraphic
 {
  Vector2 _size; float _next; readonly List<Vector3> _rows = new List<Vector3>(); public float Power;
  public static NaakoreSlices On(Transform parent, Texture tex, Vector2 size) { var s = Make<NaakoreSlices>(parent, false); s.Tex = tex; s._size = size; return s; }
  void Update()
  {
   _next -= Time.unscaledDeltaTime; if (_next > 0) return; _next = Random.Range(.09f, .16f); _rows.Clear();
   for (float y = 0; y < 1;) { float h = Random.Range(.012f, .11f); _rows.Add(new Vector3(y, Mathf.Min(1 - y, h), Random.value < .55f ? Random.Range(-1f, 1f) * Power * .16f : 0)); y += h; }
   SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear(); if (_rows.Count == 0) { Row(vh, 0, 1, 0, Color.white); return; }
   foreach (var r in _rows) Row(vh, r.x, r.y, r.z, Color.white);
   foreach (var r in _rows) if (r.z != 0) { Row(vh, r.x, r.y, r.z + .018f * Power, new Color(1, .1f, .35f, .34f)); Row(vh, r.x, r.y, r.z - .018f * Power, new Color(.1f, .9f, 1, .28f)); }
  }
  void Row(VertexHelper vh, float y, float h, float dx, Color c)
  {
   float y0 = (y - .5f) * _size.y, y1 = (y + h - .5f) * _size.y, x0 = -_size.x / 2, x1 = _size.x / 2; Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), new Rect(Mathf.Clamp(dx, -.4f, .4f), y, 1, h), c);
  }
 }

 /// <summary>演出の着せかえ：何を、どんな色で、どう飛ばすか</summary>
 public sealed class NaakoreFxSkin
 {
  public Dot[] Cells; public Color[] Cols; public float Speed = 900, Size = 70, Life = 1.1f, Grav = 900, Sway; public int N = 34; public Color Light; public bool Glow, Bang;
  static Color[] H(params string[] h) { var c = new Color[h.Length]; for (int i = 0; i < c.Length; i++) c[i] = NaakoreArt.Hex(h[i]); return c; }
  public static readonly Color[] Rainbow = H("FF4D6D", "FF9F2E", "FFE94D", "4DFF8A", "4DD8FF", "7A6BFF", "FF6BE8", "FFFFFF"), Gold = H("FFE27A", "FFC22E", "FFF6CF", "FF9F2E"), White = H("FFFFFF"), Blue = H("6BC8FF", "FFFFFF", "2F8CFF");
  public static NaakoreFxSkin Of(string id)
  {
   switch (id)
   {
    case "bubble": return new NaakoreFxSkin { Cells = new[] { Dot.Bubble }, Cols = White, Speed = 520, Grav = -260, Size = 88, Life = 1.8f, Sway = 90, Light = NaakoreArt.Hex("BDEBFF") };
    case "leaf": return new NaakoreFxSkin { Cells = new[] { Dot.Leaf }, Cols = H("E8502A", "F5A52A", "C8321E", "E8C83C"), Speed = 760, Grav = 320, Size = 84, Life = 1.9f, Sway = 200, Light = NaakoreArt.Hex("FF9A4A") };
    case "sakura": return new NaakoreFxSkin { Cells = new[] { Dot.Petal }, Cols = H("FFB7D0", "FF8FB8", "FFE3EE"), Speed = 820, Grav = 260, Size = 58, Life = 2.1f, Sway = 260, N = 60, Light = NaakoreArt.Hex("FF9CC4") };
    case "water": return new NaakoreFxSkin { Cells = new[] { Dot.Drop, Dot.Drop, Dot.Bubble }, Cols = H("6BD0FF", "C8F2FF", "2F9CF0"), Speed = 1250, Grav = 1900, Size = 62, Life = 1.1f, N = 56, Light = NaakoreArt.Hex("6BD0FF") };
    case "note": return new NaakoreFxSkin { Cells = new[] { Dot.Note }, Cols = Rainbow, Speed = 760, Grav = -120, Size = 92, Life = 1.5f, Sway = 160, Light = NaakoreArt.Hex("FFD86B") };
    case "snow": return new NaakoreFxSkin { Cells = new[] { Dot.Snow, Dot.Spark }, Cols = H("FFFFFF", "BFE6FF", "8CCBFF"), Speed = 900, Grav = 180, Size = 82, Life = 1.7f, N = 48, Sway = 90, Glow = true, Light = NaakoreArt.Hex("A8DCFF") };
    case "bolt": return new NaakoreFxSkin { Cells = new[] { Dot.Bolt, Dot.Spark, Dot.Spark }, Cols = H("FFF27A", "FFFFFF", "9C7BFF"), Speed = 1700, Grav = 0, Size = 130, Life = .55f, N = 64, Glow = true, Light = NaakoreArt.Hex("FFF27A") };
    case "fire": return new NaakoreFxSkin { Cells = new[] { Dot.Fire, Dot.Soft }, Cols = H("FF6A1E", "FFB02E", "FF2E1E", "FFE27A"), Speed = 700, Grav = -900, Size = 170, Life = 1f, N = 70, Glow = true, Light = NaakoreArt.Hex("FF6A1E") };
    case "star": return new NaakoreFxSkin { Cells = new[] { Dot.Star, Dot.Spark }, Cols = H("FFF1A0", "FFFFFF", "8CE0FF", "FFB0E8"), Speed = 1500, Grav = 420, Size = 92, Life = 1.3f, N = 66, Glow = true, Light = NaakoreArt.Hex("FFF1A0") };
    case "gold": return new NaakoreFxSkin { Cells = new[] { Dot.Coin, Dot.Coin, Dot.Spark }, Cols = White, Speed = 1300, Grav = 1700, Size = 82, Life = 1.6f, N = 64, Light = NaakoreArt.Hex("FFC83D") };
    case "bang": return new NaakoreFxSkin { Cells = new[] { Dot.Spark, Dot.Star, Dot.Soft }, Cols = Rainbow, Speed = 2100, Grav = 0, Size = 120, Life = 1.3f, N = 130, Glow = true, Bang = true, Light = Color.white };
   }
   return null;
  }
 }
}
