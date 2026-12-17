// なあ、これ✊やろうぜ：3Dのカード1枚（表・裏・縁・名前・光る枠）
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreCard3D : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
 {
  public const float W = 1.2f, H = 1.68f, T = .03f;

  public string Id;
  public bool SpecialBack;
  public Action<NaakoreCard3D> Clicked, Entered, Exited;
  public bool Hover { get; private set; }
  /// <summary>名前の文字を隠す（重なった捨て札など）</summary>
  public bool HideLabel;

  MeshRenderer _face, _back, _glow;
  Material _faceM, _backM, _edgeM, _glowM, _shadowM;
  Transform _shadow;
  /// <summary>影を落とすテーブルの高さ（親の座標）</summary>
  public float TableY;
  TextMesh _label;
  Color _labelColor = Color.white;

  public static NaakoreCard3D Create(Transform parent, string id, bool specialBack, Font font)
  {
   var go = new GameObject("Card");
   go.transform.SetParent(parent, false);
   var c = go.AddComponent<NaakoreCard3D>();
   c.Build(font);
   c.SpecialBack = specialBack;
   c.SetFace(id);
   return c;
  }

  static GameObject Prim(PrimitiveType t, Transform parent)
  {
   var g = GameObject.CreatePrimitive(t);
   var col = g.GetComponent<Collider>(); if (col != null) Destroy(col);
   g.transform.SetParent(parent, false);
   return g;
  }

  void Build(Font font)
  {
   var box = gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(W, T * 3, H);

   _glowM = NaakoreArt3D.Unlit(new Color(1, .8f, .2f, .9f), NaakoreArt3D.Glow());
   var g = Prim(PrimitiveType.Quad, transform);
   g.name = "Glow";
   g.transform.localPosition = new Vector3(0, -T / 2 - .004f, 0);
   g.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   g.transform.localScale = new Vector3(W * 1.42f, H * 1.32f, 1);
   _glow = g.GetComponent<MeshRenderer>(); _glow.sharedMaterial = _glowM; _glow.enabled = false;
   _glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

   _edgeM = NaakoreArt3D.UnlitColor(NaakoreArt.Hex("CFC8B8"));
   var e = Prim(PrimitiveType.Cube, transform);
   e.name = "Edge";
   e.transform.localScale = new Vector3(W - .1f, T * .6f, H - .1f); // 表・裏の面とくっつけない（スマホでチラつく）
   e.GetComponent<MeshRenderer>().sharedMaterial = _edgeM;

   _faceM = NaakoreArt3D.UnlitCutout(null);
   var f = Prim(PrimitiveType.Quad, transform);
   f.name = "Face";
   f.transform.localPosition = new Vector3(0, T / 2 + .001f, 0);
   f.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   f.transform.localScale = new Vector3(W, H, 1);
   _face = f.GetComponent<MeshRenderer>(); _face.sharedMaterial = _faceM;

   _backM = NaakoreArt3D.UnlitCutout(null);
   var b = Prim(PrimitiveType.Quad, transform);
   b.name = "Back";
   b.transform.localPosition = new Vector3(0, -T / 2 - .001f, 0);
   // 下向きの面。カードをZ軸で180度回して裏向きにしたとき、絵の上下・左右が正しくなる向き
   b.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
   b.transform.localScale = new Vector3(W, H, 1);
   _back = b.GetComponent<MeshRenderer>(); _back.sharedMaterial = _backM;

   var t = new GameObject("Name");
   t.transform.SetParent(transform, false);
   t.transform.localPosition = new Vector3(0, T / 2 + .006f, -H * .31f);
   t.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   _label = t.AddComponent<TextMesh>();
   _label.font = font; _label.fontSize = 96; _label.characterSize = .026f; _label.fontStyle = FontStyle.Bold;
   _label.anchor = TextAnchor.MiddleCenter; _label.alignment = TextAlignment.Center;
   var lr = t.GetComponent<MeshRenderer>(); if (font != null) lr.sharedMaterial = NaakoreTable.TextMat(font);
   lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

   // テーブルに落ちる影（カードの子にはしない）
   _shadowM = NaakoreArt3D.Unlit(new Color(0, 0, 0, .35f), NaakoreArt3D.ShadowTex());
   _shadowM.renderQueue = 2900;
   var sh = Prim(PrimitiveType.Quad, transform.parent);
   sh.name = "CardShadow";
   sh.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   sh.GetComponent<MeshRenderer>().sharedMaterial = _shadowM;
   _shadow = sh.transform;
  }

  void LateUpdate()
  {
   // 裏向きのときは名前を出さない
   bool up = !HideLabel && Vector3.Dot(transform.up, transform.parent != null ? transform.parent.up : Vector3.up) > 0;
   if (_label.gameObject.activeSelf != up) _label.gameObject.SetActive(up);
   if (_shadow == null) return;
   var p = transform.localPosition; float h = Mathf.Max(0, p.y - TableY);
   _shadow.gameObject.SetActive(gameObject.activeInHierarchy && transform.parent == _shadow.parent);
   _shadow.localPosition = new Vector3(p.x + .06f + h * .18f, TableY + .013f, p.z - .08f - h * .22f);
   float yaw = transform.localEulerAngles.y;
   _shadow.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.LookRotation(Vector3.down, Vector3.forward);
   float s = transform.localScale.x * (1 + h * .08f);
   float tilt = Mathf.Abs(Mathf.Cos(transform.localEulerAngles.x * Mathf.Deg2Rad));
   _shadow.localScale = new Vector3(W * 1.35f * s, H * 1.3f * s * Mathf.Max(.45f, tilt), 1);
   _shadowM.SetColor("_Color", new Color(0, 0, 0, Mathf.Clamp(.42f - h * .07f, .12f, .42f)));
  }

  void OnDestroy() { if (_shadow != null) Destroy(_shadow.gameObject); }

  /// <summary>表の絵を変える（null なら真っ白＝まだ分からないカード）</summary>
  public void SetFace(string id)
  {
   Id = id;
   var back = NaakoreArt3D.Back(SpecialBack);
   _backM.SetTexture("_MainTex", back); _backM.SetTexture("_BaseMap", back);
   if (id == null) { var bb = NaakoreArt3D.Back(SpecialBack); _faceM.SetTexture("_MainTex", bb); _faceM.SetTexture("_BaseMap", bb); _label.text = ""; return; }
   var d = NaakoreCards.All[id];
   var tex = NaakoreArt3D.Face(id);
   _faceM.SetTexture("_MainTex", tex); _faceM.SetTexture("_BaseMap", tex);
   _label.text = d.Name; _labelColor = NaakoreArt.Fg(d.Color); _label.color = _labelColor;
  }

  public void SetSpecialBack(bool special)
  {
   SpecialBack = special;
   var back = NaakoreArt3D.Back(special);
   _backM.SetTexture("_MainTex", back); _backM.SetTexture("_BaseMap", back);
  }

  /// <summary>暗くする（出せないカード・消えたカード）。0〜1</summary>
  public void SetDim(float k)
  {
   if (Id != null) { var tex = k > .3f ? NaakoreArt3D.FaceDim(Id) : NaakoreArt3D.Face(Id); _faceM.SetTexture("_MainTex", tex); }
   _label.color = Color.Lerp(_labelColor, new Color(.4f, .42f, .5f), k);
  }

  public void SetGlow(bool on, Color c)
  {
   _glow.enabled = on;
   _glowM.SetColor("_Color", c);
  }

  public void OnPointerClick(PointerEventData e) { if (Clicked != null) Clicked(this); }
  public void OnPointerEnter(PointerEventData e) { Hover = true; if (Entered != null) Entered(this); }
  public void OnPointerExit(PointerEventData e) { Hover = false; if (Exited != null) Exited(this); }
 }
}
