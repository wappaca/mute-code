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

  MeshRenderer _glow;
  Material _faceM, _backM, _edgeM, _glowM, _shadowM;
  Transform _shadow;
  /// <summary>影を落とすか（積んだ捨て札は一番下だけ。重なって真っ黒にならないように）</summary>
  public bool CastShadow = true;
  /// <summary>影を落とすテーブルの高さ（親の座標）</summary>
  public float TableY;

  public static NaakoreCard3D Create(Transform parent, string id, bool specialBack)
  {
   var go = new GameObject("Card");
   go.transform.SetParent(parent, false);
   var c = go.AddComponent<NaakoreCard3D>();
   c.Build();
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

  void Build()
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

   // 角の丸い厚みのある板。表と裏は Blender で浮き彫りにした絵
   _edgeM = NaakoreModels.Solid(); _edgeM.SetFloat("_Lit", .6f); _edgeM.SetFloat("_Spec", .15f);
   _faceM = NaakoreModels.CardMat(1); _backM = NaakoreModels.CardMat(-1);
   NaakoreModels.Make("card_edge", transform, _edgeM, "Edge");
   NaakoreModels.Make("card_face", transform, _faceM, "Face");
   NaakoreModels.Make("card_back", transform, _backM, "Back");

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
   if (_shadow == null) return;
   var p = transform.localPosition; float h = Mathf.Max(0, p.y - TableY);
   _shadow.gameObject.SetActive(CastShadow && gameObject.activeInHierarchy && transform.parent == _shadow.parent);
   _shadow.localPosition = new Vector3(p.x + .06f + h * .18f, TableY + .013f, p.z - .08f - h * .22f);
   float yaw = transform.localEulerAngles.y;
   _shadow.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.LookRotation(Vector3.down, Vector3.forward);
   float s = transform.localScale.x * (1 + h * .08f);
   float tilt = Mathf.Abs(Mathf.Cos(transform.localEulerAngles.x * Mathf.Deg2Rad));
   _shadow.localScale = new Vector3(W * 1.35f * s, H * 1.3f * s * Mathf.Max(.45f, tilt), 1);
   _shadowM.SetColor("_Color", new Color(0, 0, 0, Mathf.Clamp(.42f - h * .07f, .12f, .42f)));
  }

  void OnDestroy()
  {
   if (_shadow != null) Destroy(_shadow.gameObject);
   Destroy(_faceM); Destroy(_backM); Destroy(_edgeM); Destroy(_glowM); Destroy(_shadowM);
  }

  /// <summary>スキンを変えたあとに絵を入れかえる</summary>
  public void Reskin() { NaakoreModels.SkinCard(_faceM); NaakoreModels.SkinCard(_backM); }

  static string BackId(bool special) { return special ? "back_s" : "back_b"; }

  /// <summary>表の絵を変える（null なら裏と同じ絵＝まだ分からないカード）</summary>
  public void SetFace(string id)
  {
   Id = id;
   NaakoreModels.SetCard(_backM, BackId(SpecialBack));
   NaakoreModels.SetCard(_faceM, id ?? BackId(SpecialBack));
  }

  public void SetSpecialBack(bool special)
  {
   SpecialBack = special;
   NaakoreModels.SetCard(_backM, BackId(special));
  }

  /// <summary>暗くする（出せないカード・消えたカード）。0〜1</summary>
  public void SetDim(float k) { _faceM.SetFloat("_Dim", k); _edgeM.SetFloat("_Dim", k * .8f); }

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
