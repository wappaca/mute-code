// なあ、これ✊やろうぜ：立体キャラ1人（骨・動き・表情・髪とスカートのゆれ）
// データは Resources/Naakore/Chr（chr_名前.bytes / .png、動きは全員共通の chr_anim.bytes）。作り方は Blender~/chara
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreActor : MonoBehaviour
 {
  const string Dir = "Naakore/Chr/";
  static readonly string[] Morphs = { "blink", "angry", "fun", "joy", "sorrow", "a" };

  sealed class Clip { public bool Loop; public int Frames; public Vector3[] Hip; public float[] Face; public Quaternion[] Rot; public float Length { get { return (Frames - 1) / 30f; } } }
  static Dictionary<string, Clip> _clips; static string[] _clipBones;

  struct Reader
  {
   public byte[] B; public int P;
   public int Int() { int v = BitConverter.ToInt32(B, P); P += 4; return v; }
   public float F() { float v = BitConverter.ToSingle(B, P); P += 4; return v; }
   public int U16() { int v = BitConverter.ToUInt16(B, P); P += 2; return v; }
   public short I16() { short v = BitConverter.ToInt16(B, P); P += 2; return v; }
   public string S() { int n = B[P++]; var s = System.Text.Encoding.UTF8.GetString(B, P, n); P += n; return s; }
   public Vector3 V3() { return new Vector3(F(), F(), F()); }
  }

  static void LoadClips()
  {
   if (_clips != null) return;
   var r = new Reader { B = Resources.Load<TextAsset>(Dir + "chr_anim").bytes };
   int nb = r.Int(), nc = r.Int(); _clipBones = new string[nb]; for (int i = 0; i < nb; i++) _clipBones[i] = r.S();
   _clips = new Dictionary<string, Clip>();
   for (int c = 0; c < nc; c++)
   {
    string n = r.S(); var k = new Clip { Loop = r.Int() != 0, Frames = r.Int() };
    k.Hip = new Vector3[k.Frames]; k.Face = new float[k.Frames * 6]; k.Rot = new Quaternion[k.Frames * nb];
    for (int f = 0; f < k.Frames; f++)
    {
     k.Hip[f] = r.V3(); for (int m = 0; m < 6; m++) k.Face[f * 6 + m] = r.F();
     for (int b = 0; b < nb; b++) k.Rot[f * nb + b] = new Quaternion(r.I16() / 32767f, r.I16() / 32767f, r.I16() / 32767f, r.I16() / 32767f);
    }
    _clips[n] = k;
   }
  }

  // ---------- 体 ----------
  Transform[] _bone; int[] _par; Vector3[] _off; int[] _clipMap; int _hips; SkinnedMeshRenderer _r; int[] _mo; Material[] _mats; Mesh _mesh;
  public string Id { get; private set; }
  /// <summary>体の光り具合（出てくるとき・なぐられたとき）</summary>
  public Color Flash;
  /// <summary>しゃべっているときの口の開き（0〜1）</summary>
  public float Mouth;

  public static NaakoreActor Create(Transform parent, string id)
  {
   LoadClips();
   var go = new GameObject("Actor_" + id); go.transform.SetParent(parent, false);
   var a = go.AddComponent<NaakoreActor>(); a.Id = id; a.Build(); return a;
  }

  void Build()
  {
   var r = new Reader { B = Resources.Load<TextAsset>(Dir + "chr_" + Id).bytes };
   int nb = r.Int(), nv = r.Int(), n0 = r.Int(), n1 = r.Int(), nm = r.Int();
   _bone = new Transform[nb]; _par = new int[nb]; _off = new Vector3[nb]; var pos = new Vector3[nb]; var bind = new Matrix4x4[nb];
   var byName = new Dictionary<string, int>();
   for (int i = 0; i < nb; i++)
   {
    string n = r.S(); _par[i] = r.Int(); pos[i] = r.V3(); byName[n] = i;
    var t = new GameObject(n).transform; t.SetParent(_par[i] < 0 ? transform : _bone[_par[i]], false);
    _off[i] = _par[i] < 0 ? pos[i] : pos[i] - pos[_par[i]]; t.localPosition = _off[i]; _bone[i] = t; bind[i] = Matrix4x4.Translate(-pos[i]);
   }
   _hips = byName["J_Bip_C_Hips"];
   _clipMap = new int[_clipBones.Length]; for (int i = 0; i < _clipMap.Length; i++) { int k; _clipMap[i] = byName.TryGetValue(_clipBones[i], out k) ? k : -1; }

   var f = new float[nv * 10]; Buffer.BlockCopy(r.B, r.P, f, 0, f.Length * 4); r.P += f.Length * 4;
   var v = new Vector3[nv]; var nor = new Vector3[nv]; var uv = new Vector2[nv]; var col = new Color32[nv]; var bw = new BoneWeight[nv];
   for (int i = 0, k = 0; i < nv; i++, k += 10)
   {
    v[i] = new Vector3(f[k], f[k + 1], f[k + 2]); nor[i] = new Vector3(f[k + 3], f[k + 4], f[k + 5]); uv[i] = new Vector2(f[k + 6], f[k + 7]);
    col[i] = new Color32((byte)(f[k + 8] * 255), (byte)(f[k + 9] * 255), 0, 255);
   }
   for (int i = 0; i < nv; i++, r.P += 8)
   {
    int p = r.P; var B = r.B;
    bw[i] = new BoneWeight { boneIndex0 = B[p], boneIndex1 = B[p + 1], boneIndex2 = B[p + 2], boneIndex3 = B[p + 3], weight0 = B[p + 4] / 255f, weight1 = B[p + 5] / 255f, weight2 = B[p + 6] / 255f, weight3 = B[p + 7] / 255f };
   }
   var t0 = new int[n0]; for (int i = 0; i < n0; i++) t0[i] = r.U16();
   var t1 = new int[n1]; for (int i = 0; i < n1; i++) t1[i] = r.U16();
   var m = _mesh = new Mesh { name = "naakore_" + Id };
   m.vertices = v; m.normals = nor; m.uv = uv; m.colors32 = col; m.boneWeights = bw; m.bindposes = bind; m.subMeshCount = 2; m.SetTriangles(t0, 0); m.SetTriangles(t1, 1);
   for (int k = 0; k < nm; k++)
   {
    string n = r.S(); int c = r.Int(); var ix = new int[c]; for (int i = 0; i < c; i++) ix[i] = r.U16();
    var d = new Vector3[nv]; for (int i = 0; i < c; i++) d[ix[i]] = r.V3();
    m.AddBlendShapeFrame(n, 100, d, null, null);
   }
   m.RecalculateBounds();
   _mo = new int[Morphs.Length]; for (int i = 0; i < _mo.Length; i++) _mo[i] = m.GetBlendShapeIndex(Morphs[i]);

   var tex = NaakoreModels.Tex("body_" + Id);
   _mats = new[] { new Material(Resources.Load<Shader>(Dir + "NaakoreChar")), new Material(Resources.Load<Shader>(Dir + "NaakoreCharFace")) };
   foreach (var x in _mats) x.SetTexture("_MainTex", tex);
   var body = new GameObject("Mesh"); body.transform.SetParent(transform, false);
   _r = body.AddComponent<SkinnedMeshRenderer>(); _r.sharedMesh = m; _r.bones = _bone; _r.rootBone = _bone[_hips]; _r.sharedMaterials = _mats;
   _r.shadowCastingMode = ShadowCastingMode.Off; _r.receiveShadows = false; _r.updateWhenOffscreen = true; _r.quality = SkinQuality.Bone4;
   BuildSprings(byName);
   Play("idle", 0);
   Step(0); _hipY = HipY;
  }

  float _hipY; float HipY { get { return transform.InverseTransformPoint(_bone[_hips].position).y; } }
  /// <summary>腰がふだんよりどれだけ上がっているか（舞台がその分ずらして、ジャンプで脚が見えたり、しゃがんで顔がかくれたりしないようにする）</summary>
  public float Lift { get { return HipY - _hipY; } }

  void OnDestroy() { if (_mats != null) foreach (var m in _mats) Destroy(m); if (_mesh != null) Destroy(_mesh); }

  // ---------- 動き ----------
  Clip _now, _old; float _t, _tOld, _fade, _fadeLen, _hold = -1; string _next; float _blink = 2;
  public string Playing { get; private set; }

  /// <summary>動きを始める。hold を渡すと、その秒で止まって待つ（Release で続き）</summary>
  public void Play(string clip, float fade = .1f, float hold = -1)
  {
   Clip c; if (!_clips.TryGetValue(clip, out c)) return;
   _old = _now; _tOld = _t; _now = c; _t = 0; _fade = 0; _fadeLen = _old == null ? 0 : fade; _hold = hold; Playing = clip;
  }

  public void Release() { _hold = -1; }

  void Get(Clip c, float t, int b, out Quaternion q)
  {
   float f = Mathf.Clamp(t, 0, c.Length) * 30; int i = Mathf.Min((int)f, c.Frames - 1), j = Mathf.Min(i + 1, c.Frames - 1), n = _clipBones.Length;
   q = Quaternion.SlerpUnclamped(c.Rot[i * n + b], c.Rot[j * n + b], f - i);
  }
  static Vector3 HipAt(Clip c, float t) { float f = Mathf.Clamp(t, 0, c.Length) * 30; int i = Mathf.Min((int)f, c.Frames - 1), j = Mathf.Min(i + 1, c.Frames - 1); return Vector3.LerpUnclamped(c.Hip[i], c.Hip[j], f - i); }
  static float FaceAt(Clip c, float t, int m) { int i = Mathf.Clamp(Mathf.RoundToInt(t * 30), 0, c.Frames - 1); return c.Face[i * 6 + m]; }

  void LateUpdate() { Step(Mathf.Min(Time.unscaledDeltaTime, .05f)); }

  void Step(float dt)
  {
   _t += dt; if (_hold >= 0) _t = Mathf.Min(_t, _hold);
   if (_t >= _now.Length)
   {
    if (_now.Loop) _t %= Mathf.Max(.01f, _now.Length);
    else if (Playing == "win" || Playing == "lose") _t = _now.Length - 1.6f; // 決着のあとは、息をするところをくり返す
    else Play("idle", .15f);
   }
   float w = 1; if (_old != null) { _fade += dt; _tOld += dt; w = _fadeLen <= 0 ? 1 : Mathf.Clamp01(_fade / _fadeLen); w = w * w * (3 - 2 * w); if (w >= 1) _old = null; }
   var hip = HipAt(_now, _t); if (_old != null) hip = Vector3.Lerp(HipAt(_old, _tOld), hip, w);
   for (int b = 0; b < _clipMap.Length; b++)
   {
    int k = _clipMap[b]; if (k < 0) continue; Quaternion q; Get(_now, _t, b, out q);
    if (_old != null) { Quaternion p; Get(_old, _tOld, b, out p); q = Quaternion.Slerp(p, q, w); }
    _bone[k].localRotation = q;
   }
   _bone[_hips].localPosition = _off[_hips] + hip;
   _blink -= dt; float bl = _blink < .12f ? Mathf.Sin(Mathf.Clamp01(_blink / .12f) * Mathf.PI) : 0; if (_blink <= 0) _blink = UnityEngine.Random.Range(1.6f, 4f);
   for (int m = 0; m < _mo.Length; m++)
   {
    float x = FaceAt(_now, _t, m); if (_old != null) x = Mathf.Lerp(FaceAt(_old, _tOld, m), x, w);
    if (m == 0) x = Mathf.Max(x, FaceAt(_now, _t, 3) > .3f ? 0 : bl); // にっこりのときは、まばたきしない
    if (m == 5) x = Mathf.Max(x * (Mouth > .02f ? .3f : 1), Mouth * .85f);
    if (_mo[m] >= 0) _r.SetBlendShapeWeight(_mo[m], x * 100);
   }
   Springs(dt);
   foreach (var x in _mats) x.SetColor("_Flash", Flash);
  }

  // ---------- 髪とスカートのゆれ ----------
  // 頭（スカートは腰）といっしょに動く分を引いてから、残りだけでゆらす。関節ごとに曲がる角度を小さくおさえるので、
  // 大きく動いても、髪が口に入ったり、くしゃっとつぶれたりしない
  sealed class Spring { public int B; public Vector3 Axis, Dir, Vel; public float Limit, Follow; public bool Skirt, On; }
  readonly List<Spring> _sp = new List<Spring>(); int _head; Matrix4x4 _headM, _hipM; bool _spOn;

  void BuildSprings(Dictionary<string, int> byName)
  {
   if (!byName.TryGetValue("J_Bip_C_Head", out _head)) _head = _hips;
   for (int i = 0; i < _bone.Length; i++)
   {
    string n = _bone[i].name; bool hair = n[0] == 'h', skirt = n.Contains("Skirt") && n.EndsWith("1"); if (!hair && !skirt) continue;
    int ch = Array.IndexOf(_par, i); var d = ch >= 0 ? _off[ch] : _off[i]; if (d.magnitude < .005f) continue; // 先の骨は、親と同じ向きに少し伸ばして考える
    if (hair && _bone[_par[i]].name[0] != 'h' && ch < 0) continue; // 頭に付いた根元だけの骨は動かさない
    int depth = 0; for (int p = _par[i]; p >= 0 && _bone[p].name[0] == 'h'; p = _par[p]) depth++;
    _sp.Add(new Spring { B = i, Axis = d.normalized, Skirt = skirt, Limit = skirt ? 9 : Mathf.Min(3.5f + depth * 2f, 9f), Follow = Mathf.Max(5, 11 - depth * 1.5f) });
   }
  }

  void Springs(float dt)
  {
   var inv = transform.worldToLocalMatrix; var hm = inv * _bone[_head].localToWorldMatrix; var pm = inv * _bone[_hips].localToWorldMatrix;
   if (dt <= 0 || !_spOn) { foreach (var s in _sp) s.On = false; _headM = hm; _hipM = pm; _spOn = dt > 0; }
   // 頭と腰の速さ（向きの変化と、移動）
   Quaternion dh = hm.rotation * Quaternion.Inverse(_headM.rotation), dp = pm.rotation * Quaternion.Inverse(_hipM.rotation);
   Vector3 mh = hm.MultiplyPoint3x4(Vector3.zero) - _headM.MultiplyPoint3x4(Vector3.zero), mp = pm.MultiplyPoint3x4(Vector3.zero) - _hipM.MultiplyPoint3x4(Vector3.zero); _headM = hm; _hipM = pm;
   var root = transform;
   foreach (var s in _sp)
   {
    var b = _bone[s.B]; b.localRotation = Quaternion.identity; var rest = root.InverseTransformDirection(b.TransformDirection(s.Axis));
    if (!s.On || dt <= 0) { s.Dir = rest; s.Vel = Vector3.zero; s.On = dt > 0; continue; }
    // 頭が動いた向きと反対に、少しおくれてなびく
    s.Dir = Quaternion.Slerp(Quaternion.identity, s.Skirt ? dp : dh, .8f) * s.Dir - Vector3.ClampMagnitude((s.Skirt ? mp : mh) * 1.6f, .06f);
    float w = s.Follow, h = dt / 2; for (int k = 0; k < 2; k++) { s.Vel += ((rest + Vector3.down * .02f - s.Dir) * w * w - s.Vel * 1.5f * w) * h; s.Dir += s.Vel * h; }
    if (s.Dir.sqrMagnitude < 1e-6f) s.Dir = rest; s.Dir.Normalize(); float a = Vector3.Angle(rest, s.Dir);
    if (a > s.Limit) { s.Dir = Vector3.Slerp(rest, s.Dir, s.Limit / a); s.Vel *= .5f; }
    b.rotation = Quaternion.FromToRotation(root.TransformDirection(rest), root.TransformDirection(s.Dir)) * b.rotation;
   }
  }
 }
}
