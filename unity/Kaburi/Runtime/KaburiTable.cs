// かぶリバース：Unity版の画面（CPU戦）
// プレハブもシーンも使わず、テーブル・カード・UI（uGUI）を全部コードで組み立てる。1440×810 を基準に拡大縮小する。
// 見た目は「なあ、これ✊やろうぜ」のカードデザイン（紺・黄・赤・青・緑の平らなカード、クリーム色の紙、灰色がかった青のテーブル）にそろえている。
// KaburiLauncher.Open() から呼ぶ。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RCJ.Games.Kaburi
{
 public sealed class KaburiTable : MonoBehaviour
 {
  /// <summary>「もどる」を押したときに呼ばれる（null ならボタンを出さない）</summary>
  public Action OnExit;
  public string PlayerName = "あなた";
  /// <summary>日本語フォントを指定したいときに入れる（null なら同じフォルダの丸ゴシック、なければOSの日本語フォント）</summary>
  public Font FontOverride;
  public const float RoundSeconds = 60f;
  /// <summary>動作確認用：自分の手もCPU（普通）が自動で出し、結果も自動で進む</summary>
  public static bool AutoPlay;

  const float W = 1440, H = 810, CW = 84, CH = 118;
  const int Me = 0;
  enum Phase { Title, Deal, Choose, Wait, Open, Result, Over }

  Font _font, _fontHeavy;
  KaburiSfx _sfx;
  KaburiMatch _m;
  CpuLevel _lv = CpuLevel.Normal;
  Phase _phase = Phase.Title;
  System.Random _rng = new System.Random();
  float _timeLeft; int _lastTick;
  int _players = 2;
  readonly Pick[] _opPick = new Pick[4];
  readonly float[] _opDecideAt = new float[4];

  // ================= 起動 =================
  void Start()
  {
   EnsureEventSystem();
   EnsureCamera();
   _font = FontOverride != null ? FontOverride : LoadFont();
   _fontHeavy = FontOverride != null ? FontOverride : Resources.Load<Font>("Kaburi/Fonts/MPLUSRounded1c-ExtraBold");
   if (_fontHeavy == null) _fontHeavy = Resources.Load<Font>("Naakore/Fonts/MPLUSRounded1c-ExtraBold");
   if (_fontHeavy == null) _fontHeavy = _font;
   _sfx = gameObject.AddComponent<KaburiSfx>();
   BuildCanvas();
   ShowTitle();
  }

  static void EnsureEventSystem()
  {
   if (EventSystem.current != null) return;
   var go = new GameObject("EventSystem", typeof(EventSystem));
   var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
   if (t != null) go.AddComponent(t); else go.AddComponent<StandaloneInputModule>();
  }

  /// <summary>空のシーンでカメラも音を聞く部品もないときは作る（ないと「No cameras rendering」と出て音も鳴らない）</summary>
  void EnsureCamera()
  {
   if (FindAnyObjectByType<Camera>() == null)
   {
    var cg = new GameObject("KaburiCamera");
    cg.transform.SetParent(transform, false);
    var cam = cg.AddComponent<Camera>();
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = KaburiArt.PlaneEdge; cam.cullingMask = 0; cam.depth = -100;
   }
   if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
  }

  static Font LoadFont()
  {
   var own = Resources.Load<Font>("Kaburi/Fonts/MPLUSRounded1c-Bold");
   if (own == null) own = Resources.Load<Font>("Naakore/Fonts/MPLUSRounded1c-Bold");
   if (own != null) return own;
   string[] want = { "Yu Gothic UI", "Meiryo UI", "Meiryo", "Yu Gothic", "MS Gothic", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP" };
   try
   {
    var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
    var use = want.Where(installed.Contains).ToArray();
    if (use.Length == 0) use = want;
    var f = Font.CreateDynamicFontFromOSFont(use, 64);
    if (f != null) return f;
   }
   catch (Exception) { }
   try { var b = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (b != null) return b; } catch (Exception) { }
   return Resources.GetBuiltinResource<Font>("Arial.ttf");
  }

  public void Close()
  {
   StopAllCoroutines();
   var cb = OnExit;
   Destroy(gameObject);
   if (cb != null) cb();
  }

  // ================= UIの部品 =================
  RectTransform _stage, _screen, _overlay;

  /// <summary>1440×810 の左上を(0,0)・下向きをプラスにした座標を、まんなか基準の座標にする</summary>
  static Vector2 P(float x, float y) { return new Vector2(x - W / 2, H / 2 - y); }

  static RectTransform Node(string name, Transform parent, Vector2 pos, Vector2 size)
  {
   var go = new GameObject(name, typeof(RectTransform));
   var rt = (RectTransform)go.transform;
   rt.SetParent(parent, false);
   rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
   rt.anchoredPosition = pos; rt.sizeDelta = size;
   return rt;
  }

  static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

  static Image Img(Transform parent, string name, Sprite sp, Color c, Vector2 pos, Vector2 size, float round = 0)
  {
   var img = Node(name, parent, pos, size).gameObject.AddComponent<Image>();
   img.sprite = sp; img.color = c; img.raycastTarget = false;
   if (sp == KaburiArt.Round() || sp == KaburiArt.RoundFrame()) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = round > 0 ? 26f / round : 1; }
   return img;
  }

  static Image Box(Transform parent, string name, Color c, Vector2 pos, Vector2 size, float round) { return Img(parent, name, KaburiArt.Round(), c, pos, size, round); }

  /// <summary>クリーム色の紙（影つき）</summary>
  static RectTransform Paper(Transform parent, string name, Vector2 pos, Vector2 size, float rot = 0)
  {
   var root = Node(name, parent, pos, size);
   Box(root, "Shadow", new Color(.08f, .1f, .2f, .25f), new Vector2(0, -4), size, 10);
   Box(root, "Paper", KaburiArt.Cream, Vector2.zero, size, 10);
   root.localRotation = Quaternion.Euler(0, 0, rot);
   return root;
  }

  Text Label(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box, TextAnchor a = TextAnchor.MiddleCenter, bool heavy = false)
  {
   var t = Node("Text", parent, pos, box).gameObject.AddComponent<Text>();
   t.font = heavy ? _fontHeavy : _font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
   t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
   t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 1.05f;
   return t;
  }

  Button Btn(Transform parent, string s, Color bg, Color fg, Color shadow, Vector2 pos, Vector2 size, int fontSize, Action onClick)
  {
   var root = Node("Button", parent, pos, size);
   Box(root, "Shadow", shadow, new Vector2(0, -5), size, 10);
   var face = Box(root, "Face", bg, Vector2.zero, size, 10);
   face.raycastTarget = true;
   var b = face.gameObject.AddComponent<Button>(); b.targetGraphic = face;
   var cb = b.colors; cb.highlightedColor = new Color(1, 1, 1, .92f); cb.pressedColor = new Color(.85f, .85f, .85f, 1); cb.disabledColor = new Color(.65f, .65f, .65f, .5f); b.colors = cb;
   b.onClick.AddListener(() => { if (onClick != null) onClick(); });
   Label(face.transform, s, fontSize, fg, Vector2.zero, size, TextAnchor.MiddleCenter, true);
   return b;
  }

  Button YellowBtn(Transform parent, string s, Vector2 pos, Vector2 size, int fs, Action a) { return Btn(parent, s, KaburiArt.Yellow, KaburiArt.Navy, KaburiArt.YellowShadow, pos, size, fs, a); }
  Button CreamBtn(Transform parent, string s, Vector2 pos, Vector2 size, int fs, Action a) { return Btn(parent, s, KaburiArt.Cream, KaburiArt.Navy, new Color(.08f, .1f, .2f, .3f), pos, size, fs, a); }

  static void SetBtnText(Button b, string s) { var t = b.GetComponentInChildren<Text>(); if (t != null) t.text = s; }

  void BuildCanvas()
  {
   var cgo = new GameObject("KaburiCanvas", typeof(RectTransform));
   cgo.transform.SetParent(transform, false);
   var cv = cgo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 500;
   var sc = cgo.AddComponent<CanvasScaler>();
   sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(W, H);
   sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
   cgo.AddComponent<GraphicRaycaster>();
   // テーブル（画面いっぱい）
   var bg = Node("Table", cgo.transform, Vector2.zero, Vector2.zero); Stretch(bg);
   var ri = bg.gameObject.AddComponent<RawImage>(); ri.texture = KaburiArt.TableTex(); ri.raycastTarget = false;
   _stage = Node("Stage", cgo.transform, Vector2.zero, new Vector2(W, H));
  }

  RectTransform MakeScreen(string name) { return Node(name, _stage, Vector2.zero, new Vector2(W, H)); }

  void ClearScreen()
  {
   StopAllCoroutines(); _tw.Clear();
   if (_screen != null) Destroy(_screen.gameObject);
   if (_overlay != null) Destroy(_overlay.gameObject);
   _screen = null; _overlay = null;
  }

  // ================= カード =================
  sealed class CardView
  {
   public RectTransform Root;
   public GameObject Front, Back;
   public Image Sel, Cross;
   public RectTransform Tag; public Text TagText; public Image TagBg;
   public bool IsNum; public int Value; public SpType Sp;
   public int Index;           // 手札の何番目か
   public int SlotK = -1;      // 場所に置いたとき（0,1=数字 2=特殊）
   public bool FaceUp;
   public Action OnClick;
  }

  CardView MakeNumCard(Transform parent, int v, Vector2 pos, bool faceUp)
  {
   var c = BaseCard(parent, pos, true);
   c.Value = v;
   Box(c.Front.transform, "Bg", KaburiArt.NumBg(v), Vector2.zero, new Vector2(CW, CH), 7);
   Img(c.Front.transform, "Pips", KaburiArt.Pips(v), KaburiArt.Cream, new Vector2(0, 8), new Vector2(64, 64));
   Label(c.Front.transform, v.ToString(), 20, KaburiArt.Cream, new Vector2(-29, 43), new Vector2(24, 26), TextAnchor.MiddleCenter, true);
   Label(c.Front.transform, v % 2 == 0 ? "偶数" : "奇数", 12, KaburiArt.Cream, new Vector2(0, -42), new Vector2(CW, 20), TextAnchor.MiddleCenter, true);
   BackFace(c, KaburiArt.Navy, new Color(1, 1, 1, .22f));
   c.FaceUp = !faceUp; SetFace(c, faceUp);
   return c;
  }

  CardView MakeSpCard(Transform parent, SpType t, Vector2 pos, bool faceUp)
  {
   var c = BaseCard(parent, pos, false);
   c.Sp = t;
   Box(c.Front.transform, "Bg", KaburiArt.SpBg(t), Vector2.zero, new Vector2(CW, CH), 7);
   Img(c.Front.transform, "Icon", KaburiArt.Icon(t), KaburiArt.SpFg(t), new Vector2(0, 14), new Vector2(48, 48));
   var info = KaburiCards.Info(t);
   Label(c.Front.transform, info.Name, info.Name.Length > 5 ? 11 : 13, KaburiArt.SpFg(t), new Vector2(0, -36), new Vector2(CW - 6, 30), TextAnchor.MiddleCenter, true);
   BackFace(c, KaburiArt.Yellow, new Color(.14f, .19f, .37f, .22f));
   c.FaceUp = !faceUp; SetFace(c, faceUp);
   return c;
  }

  CardView BaseCard(Transform parent, Vector2 pos, bool isNum)
  {
   var c = new CardView { IsNum = isNum };
   c.Root = Node(isNum ? "NumCard" : "SpCard", parent, pos, new Vector2(CW, CH));
   c.Sel = Box(c.Root, "Select", KaburiArt.Yellow, Vector2.zero, new Vector2(CW + 10, CH + 10), 10); c.Sel.enabled = false;
   Box(c.Root, "Shadow", new Color(.08f, .1f, .2f, .3f), new Vector2(0, -4), new Vector2(CW, CH), 7);
   c.Front = Node("Front", c.Root, Vector2.zero, new Vector2(CW, CH)).gameObject;
   c.Back = Node("Back", c.Root, Vector2.zero, new Vector2(CW, CH)).gameObject;
   c.Cross = Img(c.Root, "Cross", KaburiArt.Cross(), KaburiArt.Red, Vector2.zero, new Vector2(78, 78)); c.Cross.enabled = false;
   var sh = c.Cross.gameObject.AddComponent<Outline>(); sh.effectColor = KaburiArt.Cream; sh.effectDistance = new Vector2(2, -2);
   // クリックを受け取る透明な板
   var hit = c.Root.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
   var b = c.Root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
   b.onClick.AddListener(() => { if (c.OnClick != null) c.OnClick(); });
   return c;
  }

  static void BackFace(CardView c, Color bg, Color pattern)
  {
   Box(c.Back.transform, "Bg", bg, Vector2.zero, new Vector2(CW, CH), 7);
   Img(c.Back.transform, "Pattern", KaburiArt.BackPattern(), pattern, Vector2.zero, new Vector2(CW - 8, CH - 8));
  }

  static void SetFace(CardView c, bool up)
  {
   if (c.FaceUp == up) return;
   c.FaceUp = up; c.Front.SetActive(up); c.Back.SetActive(!up);
   if (c.Tag != null) c.Tag.gameObject.SetActive(up && c.Tag.gameObject.activeSelf);
  }

  /// <summary>カードの下に付ける小さな札（出すとどうなるか）</summary>
  void SetTag(CardView c, string s, Color bg)
  {
   if (c.Tag == null)
   {
    c.Tag = Node("Tag", c.Root, new Vector2(0, -CH / 2 - 15), new Vector2(84, 24));
    c.TagBg = Box(c.Tag, "Bg", bg, Vector2.zero, new Vector2(84, 24), 8);
    c.TagText = Label(c.Tag, "", 11, Color.white, Vector2.zero, new Vector2(84, 24), TextAnchor.MiddleCenter, true);
   }
   if (string.IsNullOrEmpty(s)) { c.Tag.gameObject.SetActive(false); return; }
   c.Tag.gameObject.SetActive(true); c.TagBg.color = bg; c.TagText.text = s;
   c.TagText.color = bg == KaburiArt.Gold ? KaburiArt.Navy : Color.white;
  }

  // ---------- 動き ----------
  readonly Dictionary<RectTransform, Coroutine> _tw = new Dictionary<RectTransform, Coroutine>();

  void Move(RectTransform rt, Vector2 pos, float rot, float dur, float delay = 0, float scale = 1)
  {
   if (rt == null) return;
   Coroutine co;
   if (_tw.TryGetValue(rt, out co) && co != null) StopCoroutine(co);
   _tw[rt] = StartCoroutine(MoveCo(rt, pos, rot, dur, delay, scale));
  }

  IEnumerator MoveCo(RectTransform rt, Vector2 pos, float rot, float dur, float delay, float scale)
  {
   if (delay > 0) yield return Wait(delay);
   if (rt == null) yield break;
   Vector2 p0 = rt.anchoredPosition; float r0 = rt.localEulerAngles.z; if (r0 > 180) r0 -= 360;
   float s0 = rt.localScale.y;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    float k = EaseOut(t / dur);
    rt.anchoredPosition = Vector2.LerpUnclamped(p0, pos, k);
    rt.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(r0, rot, k));
    float s = Mathf.LerpUnclamped(s0, scale, k); rt.localScale = new Vector3(s, s, 1);
    yield return null;
   }
   if (rt == null) yield break;
   rt.anchoredPosition = pos; rt.localRotation = Quaternion.Euler(0, 0, rot); rt.localScale = new Vector3(scale, scale, 1);
  }

  static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1 - Mathf.Pow(1 - t, 3); }
  static float EaseBack(float t) { t = Mathf.Clamp01(t); const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }

  static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

  /// <summary>カードを本当にめくる（横につぶして、裏表を入れかえて、もどす）</summary>
  IEnumerator Flip(CardView c, bool up, float dur = .28f)
  {
   if (c == null || c.Root == null) yield break;
   var rt = c.Root; float sy = rt.localScale.y;
   for (float t = 0; t < dur / 2; t += Time.unscaledDeltaTime) { if (rt == null) yield break; rt.localScale = new Vector3(sy * (1 - t / (dur / 2)), sy * (1 + .08f * t / (dur / 2)), 1); yield return null; }
   SetFace(c, up);
   for (float t = 0; t < dur / 2; t += Time.unscaledDeltaTime) { if (rt == null) yield break; rt.localScale = new Vector3(sy * (t / (dur / 2)), sy * (1.08f - .08f * t / (dur / 2)), 1); yield return null; }
   if (rt != null) rt.localScale = new Vector3(sy, sy, 1);
  }

  IEnumerator Pop(RectTransform rt, float dur = .35f, float from = .3f)
  {
   if (rt == null) yield break;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    float s = Mathf.LerpUnclamped(from, 1, EaseBack(t / dur)); rt.localScale = new Vector3(s, s, 1); yield return null;
   }
   if (rt != null) rt.localScale = Vector3.one;
  }

  IEnumerator Fade(Graphic g, float a0, float a1, float dur)
  {
   if (g == null) yield break;
   var c = g.color;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { if (g == null) yield break; c.a = Mathf.Lerp(a0, a1, t / dur); g.color = c; yield return null; }
   if (g != null) { c.a = a1; g.color = c; }
  }

  IEnumerator FadeGroup(CanvasGroup g, float a0, float a1, float dur)
  {
   if (g == null) yield break;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { if (g == null) yield break; g.alpha = Mathf.Lerp(a0, a1, t / dur); yield return null; }
   if (g != null) g.alpha = a1;
  }

  /// <summary>ふわっと出て消える大きな文字（「逆！」「2倍！」など）</summary>
  void FloatText(Transform parent, string s, Color c, Vector2 pos, int size)
  {
   var t = Label(parent, s, size, c, pos, new Vector2(300, 80), TextAnchor.MiddleCenter, true);
   var o = t.gameObject.AddComponent<Outline>(); o.effectColor = KaburiArt.Navy; o.effectDistance = new Vector2(3, -3);
   StartCoroutine(FloatCo(t));
  }
  IEnumerator FloatCo(Text t)
  {
   var rt = t.rectTransform; var p0 = rt.anchoredPosition;
   for (float u = 0; u < 1.3f; u += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float s = u < .25f ? Mathf.LerpUnclamped(.3f, 1, EaseBack(u / .25f)) : 1;
    rt.localScale = new Vector3(s, s, 1); rt.anchoredPosition = p0 + new Vector2(0, u * 30);
    var c = t.color; c.a = u > .9f ? 1 - (u - .9f) / .4f : 1; t.color = c;
    yield return null;
   }
   if (t != null) Destroy(t.gameObject);
  }

  // ================= タイトル =================
  static readonly Color[] SeatColor = { KaburiArt.Me, KaburiArt.Op, KaburiArt.Hex("3BA776"), KaburiArt.Hex("E0912F") };
  string SeatName(int k) { return k == Me ? PlayerName : _players == 2 ? "CPU（" + LevelName(_lv) + "）" : "CPU" + k; }
  string WinName(int k) { return k == Me ? "あなた" : SeatName(k); }

  void ShowTitle()
  {
   ClearScreen();
   _phase = Phase.Title;
   _sfx.Bgm("title");
   _screen = MakeScreen("Title");
   // かざりのカード
   var deco = new[] { new { v = 6, x = 250f, y = 250f, r = -14f }, new { v = 3, x = 340f, y = 560f, r = 9f }, new { v = 5, x = 1150f, y = 240f, r = 12f }, new { v = 2, x = 1230f, y = 560f, r = -8f } };
   foreach (var d in deco) { var c = MakeNumCard(_screen, d.v, P(d.x, d.y), true); c.Root.localRotation = Quaternion.Euler(0, 0, d.r); c.Root.localScale = new Vector3(1.4f, 1.4f, 1); }
   var sps = new[] { SpType.Small, SpType.Cut4, SpType.Diff, SpType.OddX };
   var spPos = new[] { new Vector3(170, 430, 8), new Vector3(1300, 400, -10), new Vector3(420, 700, -6), new Vector3(1040, 690, 7) };
   for (int i = 0; i < 4; i++) { var c = MakeSpCard(_screen, sps[i], P(spPos[i].x, spPos[i].y), true); c.Root.localRotation = Quaternion.Euler(0, 0, spPos[i].z); c.Root.localScale = new Vector3(1.25f, 1.25f, 1); }

   var box = Paper(_screen, "Box", P(720, 405), new Vector2(560, 640), -1);
   Label(box, "Right Click Jumpers", 15, KaburiArt.Navy, new Vector2(0, 282), new Vector2(520, 24), TextAnchor.MiddleCenter, true).color = new Color(.14f, .19f, .37f, .6f);
   var title = Label(box, "かぶ<color=#E0412F>リバース</color>", 66, KaburiArt.Navy, new Vector2(0, 225), new Vector2(540, 90), TextAnchor.MiddleCenter, true);
   StartCoroutine(Pop(title.rectTransform, .5f, .4f));
   Label(box, "かぶった数字は消える。かぶった効果は逆になる。", 17, KaburiArt.Navy, new Vector2(0, 168), new Vector2(520, 30));
   // 人数
   Label(box, "人数（あなた＋CPU）", 15, KaburiArt.Navy, new Vector2(0, 126), new Vector2(520, 24), TextAnchor.MiddleCenter, true).color = new Color(.14f, .19f, .37f, .65f);
   var pBtns = new List<Button>();
   for (int n = 2; n <= 4; n++)
   {
    int nn = n;
    var b = CreamBtn(box, n + "人", new Vector2(-160 + (n - 2) * 160, 84), new Vector2(144, 48), 22, null);
    b.onClick.AddListener(() => { _players = nn; _sfx.Play("tap"); for (int i = 0; i < pBtns.Count; i++) pBtns[i].targetGraphic.color = i + 2 == _players ? KaburiArt.Hex("F9D58A") : KaburiArt.Cream; });
    pBtns.Add(b);
   }
   for (int i = 0; i < pBtns.Count; i++) pBtns[i].targetGraphic.color = i + 2 == _players ? KaburiArt.Hex("F9D58A") : KaburiArt.Cream;
   Label(box, "CPUのつよさをえらんでスタート", 15, KaburiArt.Navy, new Vector2(0, 38), new Vector2(520, 24), TextAnchor.MiddleCenter, true).color = new Color(.14f, .19f, .37f, .65f);
   string[] names = { "よわい", "ふつう", "つよい" };
   for (int i = 0; i < 3; i++)
   {
    var lv = (CpuLevel)i;
    YellowBtn(box, names[i], new Vector2(-160 + i * 160, -10), new Vector2(144, 62), 24, () => { _sfx.Play("decide"); StartMatch(lv); });
   }
   CreamBtn(box, "あそびかた", new Vector2(0, -96), new Vector2(464, 52), 20, () => { _sfx.Play("tap"); ShowRules(); });
   if (OnExit != null) CreamBtn(box, "もどる", new Vector2(0, -160), new Vector2(464, 52), 20, () => { _sfx.Play("tap"); Close(); });
   Label(box, "2〜4人・全3ラウンド。数字2枚と特殊カード1枚を同時に出して、\n合計スコアがいちばん多い人の勝ち。", 14, KaburiArt.Navy, new Vector2(0, -252), new Vector2(520, 60));
   MuteButton(_screen, P(1384, 60));
   if (AutoPlay) StartMatch(CpuLevel.Normal);
  }

  void MuteButton(Transform parent, Vector2 pos)
  {
   var b = Btn(parent, _sfx.Muted ? "音OFF" : "音ON", KaburiArt.Cream, KaburiArt.Navy, new Color(.08f, .1f, .2f, .25f), pos, new Vector2(72, 40), 14, null);
   b.onClick.AddListener(() => { _sfx.SetMuted(!_sfx.Muted); SetBtnText(b, _sfx.Muted ? "音OFF" : "音ON"); _sfx.Play("tap"); });
  }

  // ================= あそびかた =================
  void ShowRules()
  {
   if (_overlay != null) Destroy(_overlay.gameObject);
   _overlay = MakeScreen("Rules");
   var dim = Box(_overlay, "Dim", new Color(.06f, .08f, .16f, .6f), Vector2.zero, new Vector2(W * 2, H * 2), 1); dim.raycastTarget = true;
   var p = Paper(_overlay, "Sheet", P(720, 405), new Vector2(1160, 680));
   StartCoroutine(Pop(p, .3f, .85f));
   Label(p, "あそびかた", 30, KaburiArt.Navy, new Vector2(0, 300), new Vector2(1100, 44), TextAnchor.MiddleCenter, true);
   string left =
    "<b>1. 配る</b>\n数字カード（1〜6）を3枚ずつ配る。場に特殊カードが1枚めくられる。特殊カードの手札は3枚（毎ラウンド1枚補充・使わなかったカードは持ちこし）。\n\n" +
    "<b>2. 同時に出す</b>\n数字を<color=#E0412F>2枚</color>、特殊カードを<color=#E0412F>1枚</color>、伏せて全員同時に出す。\n\n" +
    "<b>3. かぶったら消える</b>\n2人以上が出した数字は、その数字が全員の分消える（自分の中で同じ数字を2枚出すのはOK）。\n\n" +
    "<b>4. 得点はポット（賞金）</b>\n数字は勝ち負けを決めるだけ。勝った人がポットを丸ごともらう。ポットはラウンド1が100点、2が300点、最終が1000点。場で同じカードが2枚重なるとポット×2、3枚以上で×3。勝者なしならポットは次のラウンドへ持ちこし（最終ラウンドで1位が並んだら山分け）。3ラウンドの合計がいちばん多い人の勝ち。\n\n" +
    "<b>0点は負け</b>\n数字が全部消えたりして0点になった人は勝てない（全員0点なら勝者なし）。";
   Label(p, left, 15, KaburiArt.Navy, new Vector2(-280, 20), new Vector2(520, 520), TextAnchor.UpperLeft);
   string right =
    "<b>5. 特殊カードはそのラウンドだけ</b>\n出した特殊カードは場にならび、そのラウンドの数字にかかる（次のラウンドには残らない）。同じカードが場に\n" +
    "<color=#2B6CD4>1枚＝そのまま</color>　<color=#E0412F>2枚＝逆</color>　<color=#B9781A>3枚以上＝強化</color>\n\n";
   foreach (var t in KaburiCards.All)
   {
    var i = KaburiCards.Info(t);
    right += "<b>" + i.Name + "</b>\n　<color=#2B6CD4>" + i.Fx[0] + "</color> ／ <color=#E0412F>" + i.Fx[1] + "</color> ／ <color=#B9781A>" + i.Fx[2] + "</color>\n";
   }
   right += "\n<b>6. 計算の順番</b>\nかぶりを消す → 除外 → ひっくり返し → 偶数の倍率 → 奇数の倍率 → 合計（または大×小）→ 勝敗。";
   Label(p, right, 14, KaburiArt.Navy, new Vector2(290, 20), new Vector2(540, 520), TextAnchor.UpperLeft);
   YellowBtn(p, "とじる", new Vector2(0, -290), new Vector2(240, 56), 22, () => { _sfx.Play("tap"); Destroy(_overlay.gameObject); _overlay = null; });
  }

  // ================= 試合の画面 =================
  Text _roundT, _multT, _timeT, _pill, _unseenT;
  readonly Text[] _scoreT = new Text[4], _statusT = new Text[4], _stepsT = new Text[4], _totT = new Text[4];
  readonly RectTransform[] _totBadge = new RectTransform[4], _miniHand = new RectTransform[4];
  readonly Image[] _hl = new Image[4];
  RectTransform _fieldRoot, _banner, _numDeck, _spDeck, _potPaper;
  Text _potT, _potMultT;
  Text _numDeckT, _spDeckT;
  Button _decideBtn, _resetBtn, _nextBtn;
  readonly List<CardView> _numHand = new List<CardView>(), _spHand = new List<CardView>();
  readonly List<CardView>[] _opSlot = { new List<CardView>(), new List<CardView>(), new List<CardView>(), new List<CardView>() };
  readonly CardView[] _slot = new CardView[3];
  readonly Dictionary<SpType, RectTransform> _fieldViews = new Dictionary<SpType, RectTransform>();

  const float FieldY = 356, HandY = 700, OpY = 182, MeY = 540;
  static readonly Vector2 NumDeckPos = P(92, 712), SpDeckPos = P(196, 712);
  int Ops { get { return _players - 1; } }

  /// <summary>席 seat の場所のまんなか（x）と、カードの大きさ</summary>
  float FrameX(int seat) { if (seat == Me || Ops == 1) return 700; int i = seat - 1; return 700 + (i - (Ops - 1) / 2f) * FrameW(); }
  float FrameW() { return Ops == 1 ? 560 : Ops == 2 ? 275 : 184; }
  float SeatScale(int seat) { return seat == Me || Ops == 1 ? 1 : Ops == 2 ? .78f : .56f; }
  float SeatY(int seat) { return seat == Me ? MeY : OpY; }
  Vector2 SlotPos(int seat, int k)
  {
   if (seat == Me || Ops == 1) return P(k == 0 ? 575 : k == 1 ? 665 : 772, SeatY(seat));
   float s = SeatScale(seat), cw = CW * s, gap = 6;
   float x = FrameX(seat) + (k - 1) * (cw + gap) + (k == 2 ? 4 : 0) - (Ops == 3 ? 0 : 30);
   return P(x, OpY + (Ops == 3 ? 8 : 0));
  }
  Vector2 TotalPos(int seat)
  {
   if (seat == Me || Ops == 1) return P(892, SeatY(seat));
   if (Ops == 2) return P(FrameX(seat) + 108, OpY);
   return P(FrameX(seat) + 66, OpY - 50);
  }
  float TotalSize(int seat) { return seat == Me || Ops == 1 ? 76 : Ops == 2 ? 58 : 44; }
  /// <summary>左のプレイヤーの紙の場所</summary>
  Vector2 PaperPos(int seat) { if (seat == Me) return P(144, MeY); return Ops == 1 ? P(144, OpY) : P(144, 112 + 55 + (seat - 1) * 112); }
  Vector2 PaperSize(int seat) { return seat == Me || Ops == 1 ? new Vector2(208, 132) : new Vector2(208, 102); }

  void StartMatch(CpuLevel lv)
  {
   ClearScreen();
   _lv = lv;
   _m = new KaburiMatch(_rng.Next(), _players);
   _numHand.Clear(); _spHand.Clear(); _fieldViews.Clear();
   foreach (var l in _opSlot) l.Clear();
   for (int k = 0; k < 3; k++) _slot[k] = null;
   for (int k = 0; k < 4; k++) _opPick[k] = null;
   _sfx.Bgm("battle");
   BuildGame();
   StartCoroutine(StartCo());
  }

  IEnumerator StartCo()
  {
   _phase = Phase.Deal;
   _sfx.Play("shuffle");
   yield return Wait(.3f);
   for (int i = 0; i < _m.Sp[Me].Count; i++) AddSpToHand(_m.Sp[Me][i], i * .12f);
   _sfx.Play("deal");
   RefreshMini();
   yield return Wait(.5f);
   yield return NextRoundCo();
  }

  void BuildGame()
  {
   _screen = MakeScreen("Game");
   var s = _screen;
   // 左上：ラウンド・倍率・のこり時間
   var r1 = Paper(s, "Round", P(92, 76), new Vector2(104, 72));
   Label(r1, "ラウンド", 12, KaburiArt.Navy, new Vector2(0, 22), new Vector2(100, 18), TextAnchor.MiddleCenter, true);
   _roundT = Label(r1, "1/3", 32, KaburiArt.Navy, new Vector2(0, -8), new Vector2(100, 40), TextAnchor.MiddleCenter, true);
   var r2 = Paper(s, "Mult", P(206, 76), new Vector2(104, 72));
   Label(r2, "ポットの元", 12, KaburiArt.Navy, new Vector2(0, 22), new Vector2(100, 18), TextAnchor.MiddleCenter, true);
   _multT = Label(r2, "×1", 32, KaburiArt.Navy, new Vector2(0, -8), new Vector2(100, 40), TextAnchor.MiddleCenter, true);
   var r3 = Paper(s, "Time", P(320, 76), new Vector2(104, 72));
   Label(r3, "のこり", 12, KaburiArt.Navy, new Vector2(0, 22), new Vector2(100, 18), TextAnchor.MiddleCenter, true);
   _timeT = Label(r3, "60<size=14> 秒</size>", 32, KaburiArt.Navy, new Vector2(0, -8), new Vector2(100, 40), TextAnchor.MiddleCenter, true);

   var pill = Box(s, "Pill", KaburiArt.Dark, P(700, 62), new Vector2(560, 48), 24);
   _pill = Label(pill.transform, "", 17, Color.white, Vector2.zero, new Vector2(540, 44), TextAnchor.MiddleCenter, true);

   CreamBtn(s, "タイトルへ", P(1290, 60), new Vector2(112, 40), 14, () => { _sfx.Play("tap"); ShowTitle(); });
   MuteButton(s, P(1384, 60));

   // 左：プレイヤーの紙
   for (int seat = 0; seat < _players; seat++)
   {
    var size = PaperSize(seat); bool big = size.y > 110;
    var pp = Paper(s, "Paper" + seat, PaperPos(seat), size);
    float top = size.y / 2;
    Img(pp, "Avatar", KaburiArt.Circle(), SeatColor[seat], new Vector2(-76, top - 24), new Vector2(big ? 36 : 28, big ? 36 : 28));
    Label(pp, SeatName(seat), big ? 17 : 15, KaburiArt.Navy, new Vector2(18, top - 24), new Vector2(150, 24), TextAnchor.MiddleLeft, true);
    _scoreT[seat] = Label(pp, "0<size=16> 点</size>", big ? 40 : 32, KaburiArt.Navy, new Vector2(-4, big ? -2 : -4), new Vector2(190, 46), TextAnchor.MiddleCenter, true);
    _statusT[seat] = Label(pp, "", 12, KaburiArt.Navy, new Vector2(seat == Me ? 0 : -30, -top + 18), new Vector2(seat == Me ? 196 : 136, 20), TextAnchor.MiddleCenter);
    _miniHand[seat] = Node("Mini", pp, new Vector2(62, -top + 18), new Vector2(80, 24));
   }

   // まんなか：ほかの人と自分の場所
   for (int seat = 0; seat < _players; seat++)
   {
    float fw = seat == Me ? 560 : FrameW() - (Ops > 1 ? 8 : 0);
    _hl[seat] = Box(s, "Spot", new Color(1, .86f, .4f, 0), P(seat == Me ? 700 : FrameX(seat), SeatY(seat) + (seat == Me ? -14 : 14)), new Vector2(fw + 10, 186), 24);
    var f = Img(s, "Frame", KaburiArt.RoundFrame(), new Color(1, 1, 1, .16f), P(seat == Me ? 700 : FrameX(seat), SeatY(seat)), new Vector2(fw, 148), 24);
    if (seat == Me || Ops == 1)
     Label(f.transform, seat == Me ? "あなたが\n出すカード" : "相手が\n出すカード", 12, new Color(1, 1, 1, .45f), new Vector2(-226, 0), new Vector2(90, 40), TextAnchor.MiddleCenter, true);
    else
    {
     Img(f.transform, "Dot", KaburiArt.Circle(), SeatColor[seat], new Vector2(-fw / 2 + 18, 56), new Vector2(14, 14));
     Label(f.transform, SeatName(seat), 12, new Color(1, 1, 1, .7f), new Vector2(-fw / 2 + 70, 56), new Vector2(90, 20), TextAnchor.MiddleLeft, true);
    }
    float sc = SeatScale(seat);
    for (int k = 0; k < 3; k++)
    {
     var slot = Img(s, "Slot", KaburiArt.RoundFrame(), new Color(1, 1, 1, .22f), SlotPos(seat, k), new Vector2(CW * sc, CH * sc), 7);
     Label(slot.transform, k < 2 ? "数字" : "特殊", Mathf.RoundToInt(13 * Mathf.Max(.8f, sc)), new Color(1, 1, 1, .3f), Vector2.zero, new Vector2(CW, 24), TextAnchor.MiddleCenter, true);
    }
    float ts = TotalSize(seat);
    _totBadge[seat] = Node("Total", s, TotalPos(seat), new Vector2(ts, ts));
    Img(_totBadge[seat], "Ring", KaburiArt.Circle(), SeatColor[seat], Vector2.zero, new Vector2(ts, ts));
    Img(_totBadge[seat], "In", KaburiArt.Circle(), KaburiArt.Cream, Vector2.zero, new Vector2(ts * .84f, ts * .84f));
    _totT[seat] = Label(_totBadge[seat], "0", Mathf.RoundToInt(28 * ts / 76), KaburiArt.Navy, Vector2.zero, new Vector2(ts, ts * .6f), TextAnchor.MiddleCenter, true);
    _totBadge[seat].gameObject.SetActive(false);
    float sw = seat == Me || Ops == 1 ? 600 : FrameW() - 6;
    _stepsT[seat] = Label(s, "", Ops >= 3 && seat != Me ? 11 : Ops == 2 && seat != Me ? 12 : 15, KaburiArt.Cream, P(seat == Me ? 700 : FrameX(seat), seat == Me ? 462 : 268), new Vector2(sw, 22), TextAnchor.MiddleCenter, true);
   }

   // まんなか：場
   _potPaper = Paper(s, "Pot", P(318, FieldY), new Vector2(128, 108), -3);
   Label(_potPaper, "ポット", 13, KaburiArt.Navy, new Vector2(0, 36), new Vector2(120, 20), TextAnchor.MiddleCenter, true);
   _potT = Label(_potPaper, "100", 30, KaburiArt.Red, new Vector2(0, 4), new Vector2(124, 40), TextAnchor.MiddleCenter, true);
   _potMultT = Label(_potPaper, "", 13, KaburiArt.Navy, new Vector2(0, -34), new Vector2(124, 22), TextAnchor.MiddleCenter, true);
   _fieldRoot = Node("Field", s, P(700, FieldY), new Vector2(640, 150));

   // 左下：山札
   _numDeck = Node("NumDeck", s, NumDeckPos, new Vector2(CW, CH));
   _spDeck = Node("SpDeck", s, SpDeckPos, new Vector2(CW, CH));
   for (int i = 2; i >= 0; i--)
   {
    var a = MakeNumCard(_numDeck, 1, new Vector2(i * 2, i * 2), false); a.Root.GetComponent<Button>().enabled = false;
    var b = MakeSpCard(_spDeck, SpType.Small, new Vector2(i * 2, i * 2), false); b.Root.GetComponent<Button>().enabled = false;
   }
   _numDeckT = Label(s, "", 13, KaburiArt.Cream, NumDeckPos + new Vector2(0, -78), new Vector2(100, 20), TextAnchor.MiddleCenter, true);
   _spDeckT = Label(s, "", 13, KaburiArt.Cream, SpDeckPos + new Vector2(0, -78), new Vector2(100, 20), TextAnchor.MiddleCenter, true);
   Label(s, "山札", 13, new Color(1, 1, 1, .5f), P(144, 636), new Vector2(200, 20), TextAnchor.MiddleCenter, true);

   BuildSheet(s);

   _resetBtn = CreamBtn(s, "えらびなおす", P(1280, 694), new Vector2(240, 46), 15, () => { _sfx.Play("tap"); ResetPick(); });
   _decideBtn = YellowBtn(s, "出す", P(1280, 756), new Vector2(240, 58), 24, () => Decide());
   _nextBtn = YellowBtn(s, "次へ", P(1280, 756), new Vector2(240, 58), 24, () => Next());
   _nextBtn.gameObject.transform.parent.gameObject.SetActive(false);

   _banner = Node("Banner", s, P(700, FieldY), new Vector2(640, 120));
   _banner.gameObject.SetActive(false);
   RefreshHud();
  }

  static string LevelName(CpuLevel lv) { return lv == CpuLevel.Weak ? "よわい" : lv == CpuLevel.Strong ? "つよい" : "ふつう"; }

  void BuildSheet(Transform s)
  {
   var p = Paper(s, "Sheet", P(1206, 318), new Vector2(300, 416), -1.5f);
   Label(p, "効果の早見表", 15, KaburiArt.Navy, new Vector2(0, 186), new Vector2(280, 24), TextAnchor.MiddleCenter, true);
   Label(p, "このラウンドの場に <color=#2B6CD4>1枚＝効果</color>　<color=#E0412F>2枚＝逆</color>　<color=#B9781A>3枚〜＝強化</color>", 11, KaburiArt.Navy, new Vector2(0, 162), new Vector2(296, 20), TextAnchor.MiddleCenter, true);
   int i = 0;
   foreach (var t in KaburiCards.All)
   {
    float y = 122 - i * 58; i++;
    var ib = Box(p, "Ic", KaburiArt.SpBg(t), new Vector2(-122, y), new Vector2(32, 32), 6);
    Img(ib.transform, "Icon", KaburiArt.Icon(t), KaburiArt.SpFg(t), Vector2.zero, new Vector2(24, 24));
    var info = KaburiCards.Info(t);
    Label(p, info.Name, 13, KaburiArt.Navy, new Vector2(18, y + 13), new Vector2(240, 20), TextAnchor.MiddleLeft, true);
    Label(p, "<color=#2B6CD4>" + info.Fx[0] + "</color>／<color=#E0412F>" + info.Fx[1] + "</color>／<color=#B9781A>" + info.Fx[2] + "</color>", 10, KaburiArt.Navy, new Vector2(18, y - 9), new Vector2(240, 30), TextAnchor.UpperLeft);
   }
   var u = Paper(s, "Unseen", P(1206, 584), new Vector2(300, 64), 1);
   Label(u, "まだ見えていない数字（山札＋ほかの人の手札）", 11, KaburiArt.Navy, new Vector2(0, 16), new Vector2(296, 18), TextAnchor.MiddleCenter, true);
   _unseenT = Label(u, "", 16, KaburiArt.Navy, new Vector2(0, -8), new Vector2(290, 26), TextAnchor.MiddleCenter, true);
  }

  void RefreshHud()
  {
   if (_m == null || _roundT == null) return;
   int r = Mathf.Clamp(_m.Round, 1, KaburiCards.Rounds);
   _roundT.text = r + "<size=16>/" + KaburiCards.Rounds + "</size>";
   _multT.text = KaburiCards.PotBase[r - 1].ToString();
   _multT.color = r >= KaburiCards.Rounds ? KaburiArt.Red : KaburiArt.Navy;
   _multT.fontSize = 28;
   for (int s = 0; s < _players; s++) _scoreT[s].text = _m.Score[s] + "<size=16> 点</size>";
   _numDeckT.text = "数字 " + _m.NumDeckCount + "枚"; _spDeckT.text = "特殊 " + _m.SpDeckCount + "枚";
   var un = _m.Unseen(Me); var parts = new List<string>();
   for (int v = 1; v <= 6; v++) parts.Add(v + "<size=12>×" + un[v] + "</size>");
   _unseenT.text = string.Join("　", parts);
   RefreshMini();
  }

  /// <summary>プレイヤーの紙にある小さな手札（ほかの人の手札は裏のまま）</summary>
  void RefreshMini()
  {
   for (int seat = 1; seat < _players; seat++)
   {
    var root = _miniHand[seat]; if (root == null) continue;
    foreach (Transform ch in root) Destroy(ch.gameObject);
    bool placed = _opPick[seat] != null && (_phase == Phase.Choose || _phase == Phase.Wait);
    int nums = _phase == Phase.Choose || _phase == Phase.Wait ? (placed ? 1 : 3) : 0;
    int sps = _m != null ? _m.Sp[seat].Count : 0;
    if (placed) sps = Math.Max(0, sps - 1);
    int n = nums + sps; float x0 = -(n - 1) * 7;
    for (int i = 0; i < n; i++)
    {
     var b = Box(root, "Mini", i < nums ? KaburiArt.Navy : KaburiArt.Yellow, new Vector2(x0 + i * 14, 0), new Vector2(12, 17), 3);
     b.rectTransform.localRotation = Quaternion.Euler(0, 0, (i - (n - 1) / 2f) * 4);
    }
   }
  }

  // ================= 場 =================
  float FieldX(int index, int count) { return (index - (count - 1) / 2f) * 100; }

  /// <summary>場の特殊カードを並べ直す（種類ごとに重ねて、枚数と今の効果を書く）</summary>
  void RebuildField(int[] field, SpType? highlight)
  {
   foreach (var v in _fieldViews.Values) if (v != null) Destroy(v.gameObject);
   _fieldViews.Clear();
   var act = KaburiCards.All.Where(t => field[(int)t] > 0).ToList();
   if (act.Count == 0)
   {
    var e = Node("Empty", _fieldRoot, Vector2.zero, new Vector2(400, 30));
    Label(e, "場の特殊カード：まだなし", 15, new Color(1, 1, 1, .45f), Vector2.zero, new Vector2(400, 30), TextAnchor.MiddleCenter, true);
    _fieldViews[(SpType)(-1)] = e;
    return;
   }
   for (int i = 0; i < act.Count; i++)
   {
    var t = act[i]; int n = field[(int)t]; int lv = KaburiCards.Level(n);
    var root = Node("F_" + t, _fieldRoot, new Vector2(FieldX(i, act.Count), 4), new Vector2(CW, CH));
    for (int k = Math.Min(n, 3) - 1; k >= 0; k--)
    {
     var c = MakeSpCard(root, t, new Vector2(k * 4, k * 4), true);
     c.Root.GetComponent<Button>().enabled = false;
    }
    var badge = Img(root, "Count", KaburiArt.Circle(), KaburiArt.LevelColor(lv), new Vector2(40, 58), new Vector2(30, 30));
    Label(badge.transform, n.ToString(), 16, lv == 2 ? KaburiArt.Navy : Color.white, Vector2.zero, new Vector2(30, 30), TextAnchor.MiddleCenter, true);
    var tag = Box(root, "Tag", KaburiArt.LevelColor(lv), new Vector2(0, -CH / 2 - 16), new Vector2(96, 28), 8);
    var info = KaburiCards.Info(t);
    Label(tag.transform, (lv > 0 ? KaburiCards.LevelName[lv] + "：" : "") + info.Short[lv].Replace("\n", " ").Replace("相手", "ほか"), 10, lv == 2 ? KaburiArt.Navy : Color.white, Vector2.zero, new Vector2(94, 28), TextAnchor.MiddleCenter, true);
    _fieldViews[t] = root;
    if (highlight.HasValue && highlight.Value == t) StartCoroutine(Pop(root, .45f, .6f));
   }
  }

  Vector2 FieldPos(int[] field, SpType t)
  {
   var act = KaburiCards.All.Where(x => field[(int)x] > 0).ToList();
   int i = act.IndexOf(t); if (i < 0) i = 0;
   return _fieldRoot.anchoredPosition + new Vector2(FieldX(i, act.Count), 4);
  }

  // ================= ラウンド =================
  IEnumerator NextRoundCo()
  {
   _phase = Phase.Deal;
   if (!_m.NextRound()) { ShowOver(); yield break; }
   for (int k = 0; k < 4; k++) _opPick[k] = null;
   for (int s = 0; s < _players; s++) { _stepsT[s].text = ""; _totBadge[s].gameObject.SetActive(false); _statusT[s].text = ""; var hc = _hl[s].color; hc.a = 0; _hl[s].color = hc; }
   _banner.gameObject.SetActive(false);
   RefreshHud();
   SetPill("ラウンド " + _m.Round + "　<color=#F5A623>ポット " + (KaburiCards.PotBase[_m.Round - 1] + _m.Carry) + "点</color>" + (_m.Carry > 0 ? "（持ちこし込み）" : ""));
   _sfx.Play("round");
   // 前のラウンドの特殊カードは片付ける（効果は残らない）
   foreach (var v in _fieldViews.Values) if (v != null) { Move(v, v.anchoredPosition + new Vector2(0, 40), 0, .3f, 0, .6f); Destroy(v.gameObject, .3f); }
   _fieldViews.Clear();
   if (_m.Round == KaburiCards.Rounds) FloatText(_screen, "最終ラウンド！ ポット1000点", KaburiArt.Yellow, P(700, FieldY), 44);
   yield return Wait(.35f);
   RebuildField(new int[KaburiCards.TypeCount], null); SetPot(KaburiCards.PotBase[_m.Round - 1] + _m.Carry, 1, false);

   // 数字カードを3枚配る
   foreach (var c in _numHand) if (c != null && c.Root != null) Destroy(c.Root.gameObject);
   _numHand.Clear();
   for (int i = 0; i < 3; i++)
   {
    var c = MakeNumCard(_screen, _m.Hand[Me][i], NumDeckPos, false);
    c.Index = i; int ii = i; c.OnClick = () => ClickNum(ii);
    _numHand.Add(c);
    Move(c.Root, HandPos(true, i), HandRot(true, i), .4f, i * .1f);
    StartCoroutine(FlipLater(c, true, .45f + i * .1f));
    _sfx.Play("deal", .7f);
   }
   RefreshMini();
   yield return Wait(.7f);

   // 場に特殊カードを1枚めくる
   if (_m.NewField.HasValue)
   {
    var t = _m.NewField.Value;
    var c = MakeSpCard(_screen, t, SpDeckPos, false);
    c.Root.GetComponent<Button>().enabled = false;
    Move(c.Root, FieldPos(_m.Field, t), 0, .45f);
    yield return Wait(.3f);
    StartCoroutine(Flip(c, true));
    _sfx.Play("flip");
    yield return Wait(.35f);
    Destroy(c.Root.gameObject);
    RebuildField(_m.Field, t);
   }
   else RebuildField(_m.Field, null);
   RefreshHud();
   RefreshPreview();
   yield return Wait(.3f);

   _phase = Phase.Choose;
   _timeLeft = RoundSeconds; _lastTick = -1;
   for (int k = 1; k < _players; k++) { _opDecideAt[k] = Time.unscaledTime + (_lv == CpuLevel.Weak ? 1.2f : 2f) + (float)_rng.NextDouble() * 3f; _statusT[k].text = "えらんでいる…"; }
   _statusT[Me].text = "数字2枚と特殊カード1枚をえらぶ";
   UpdateChooseUi();
   RefreshMini();
   if (AutoPlay) { var p = KaburiCpu.Choose(_m, Me, CpuLevel.Normal, _rng); PlacePick(p); yield return Wait(.6f); Decide(); }
  }

  IEnumerator FlipLater(CardView c, bool up, float delay) { yield return Wait(delay); yield return Flip(c, up); }

  /// <summary>手札の場所（数字3枚、すきまを空けて特殊カード）</summary>
  Vector2 HandPos(bool num, int i)
  {
   int spN = Math.Max(1, _spHand.Count);
   float total = 3 * 94 + 34 + spN * 94 - 10;
   float x0 = 700 - total / 2 + CW / 2;
   float x = num ? x0 + i * 94 : x0 + 3 * 94 + 34 + i * 94;
   int all = 3 + spN; int k = num ? i : 3 + i;
   float lift = Mathf.Abs(k - (all - 1) / 2f) * 4;
   return P(x, HandY + lift);
  }
  float HandRot(bool num, int i) { int spN = Math.Max(1, _spHand.Count); int all = 3 + spN; int k = num ? i : 3 + i; return -(k - (all - 1) / 2f) * 2.5f; }

  void AddSpToHand(SpType t, float delay)
  {
   var c = MakeSpCard(_screen, t, SpDeckPos, false);
   c.Index = _spHand.Count; _spHand.Add(c);
   c.OnClick = () => ClickSp(c);
   LayoutSpHand(.4f, delay);
   StartCoroutine(FlipLater(c, true, delay + .45f));
  }

  void LayoutSpHand(float dur, float delay = 0)
  {
   for (int i = 0; i < _spHand.Count; i++)
   {
    var c = _spHand[i]; c.Index = i;
    if (c.SlotK >= 0) continue;
    Move(c.Root, HandPos(false, i), HandRot(false, i), dur, delay);
   }
   for (int i = 0; i < _numHand.Count; i++) if (_numHand[i].SlotK < 0) Move(_numHand[i].Root, HandPos(true, i), HandRot(true, i), dur, delay);
  }

  /// <summary>手札の特殊カードの下に「出すとどうなるか」を書く（ほかの人のカードは考えない）</summary>
  void RefreshPreview()
  {
   foreach (var c in _spHand)
   {
    if (_phase == Phase.Open || _phase == Phase.Result || c.SlotK >= 0 && _phase == Phase.Wait) { SetTag(c, null, Color.clear); continue; }
    int lv = KaburiCards.Level(_m.Field[(int)c.Sp] + 1);
    string s = lv == 0 ? "出すと効果" : lv == 1 ? "出すと逆！" : "出すと強化！";
    SetTag(c, s, KaburiArt.LevelColor(lv));
   }
  }

  // ================= えらぶ =================
  void ClickNum(int i)
  {
   if (_phase != Phase.Choose) return;
   var c = _numHand[i];
   if (c.SlotK >= 0) { ToHand(c); _sfx.Play("tap"); UpdateChooseUi(); return; }
   int k = _slot[0] == null ? 0 : _slot[1] == null ? 1 : -1;
   if (k < 0) { ToHand(_slot[0]); _slot[0] = _slot[1]; _slot[1] = null; if (_slot[0] != null) { _slot[0].SlotK = 0; Move(_slot[0].Root, SlotPos(Me, 0), 0, .2f); } k = 1; }
   ToSlot(c, k);
   _sfx.Play("place");
   UpdateChooseUi();
  }

  void ClickSp(CardView c)
  {
   if (_phase != Phase.Choose) return;
   if (c.SlotK >= 0) { ToHand(c); _sfx.Play("tap"); UpdateChooseUi(); return; }
   if (_slot[2] != null) ToHand(_slot[2]);
   ToSlot(c, 2);
   _sfx.Play("place");
   UpdateChooseUi();
  }

  void ToSlot(CardView c, int k)
  {
   c.SlotK = k; _slot[k] = c;
   c.Root.SetAsLastSibling();
   Move(c.Root, SlotPos(Me, k), 0, .25f);
  }

  void ToHand(CardView c)
  {
   if (c == null) return;
   if (c.SlotK >= 0 && _slot[c.SlotK] == c) _slot[c.SlotK] = null;
   c.SlotK = -1;
   Move(c.Root, HandPos(c.IsNum, c.Index), HandRot(c.IsNum, c.Index), .25f);
  }

  void ResetPick()
  {
   if (_phase != Phase.Choose) return;
   for (int k = 0; k < 3; k++) if (_slot[k] != null) ToHand(_slot[k]);
   UpdateChooseUi();
  }

  void PlacePick(Pick p)
  {
   ResetPick();
   ToSlot(_numHand[p.A], 0); ToSlot(_numHand[p.B], 1);
   if (_spHand.Count > 0) ToSlot(_spHand[p.Sp], 2);
   UpdateChooseUi();
  }

  bool Ready { get { return _slot[0] != null && _slot[1] != null && (_slot[2] != null || _spHand.Count == 0); } }

  void UpdateChooseUi()
  {
   bool choose = _phase == Phase.Choose;
   _decideBtn.transform.parent.gameObject.SetActive(choose || _phase == Phase.Wait);
   _resetBtn.transform.parent.gameObject.SetActive(choose);
   _nextBtn.transform.parent.gameObject.SetActive(_phase == Phase.Result);
   _decideBtn.interactable = choose && Ready;
   SetBtnText(_decideBtn, _phase == Phase.Wait ? "ほかの人を待っています" : "出す");
   foreach (var c in _numHand.Concat(_spHand)) c.Sel.enabled = false;
   ShowPrediction();
   if (choose)
   {
    int nums = (_slot[0] != null ? 1 : 0) + (_slot[1] != null ? 1 : 0);
    if (nums < 2) SetPill("<color=#F5A623>数字カードを2枚</color> えらぶ（" + nums + "/2）");
    else if (_slot[2] == null && _spHand.Count > 0) SetPill("<color=#F5A623>特殊カードを1枚</color> えらぶ");
    else SetPill("「<color=#F5A623>出す</color>」を押す！　ほかの人とかぶった数字は消える");
   }
  }

  /// <summary>えらんでいる2枚と特殊カードで、自分が何点になりそうか（ほかの人のカードは考えない）</summary>
  void ShowPrediction()
  {
   var b = _totBadge[Me]; if (b == null) return;
   var g = b.GetComponent<CanvasGroup>(); if (g == null) g = b.gameObject.AddComponent<CanvasGroup>();
   bool show = (_phase == Phase.Choose || _phase == Phase.Wait) && _slot[0] != null && _slot[1] != null;
   if (_phase == Phase.Open || _phase == Phase.Result) { g.alpha = 1; return; }
   b.gameObject.SetActive(show);
   if (!show) return;
   var f = (int[])_m.Field.Clone();
   if (_slot[2] != null) f[(int)_slot[2].Sp]++;
   var e = KaburiCalc.EvalHand(new[] { _slot[0].Value, _slot[1].Value }, f);
   g.alpha = .75f;
   _totT[Me].text = "<size=12>予想</size>\n" + e.Total;
   _totT[Me].lineSpacing = .8f;
  }

  /// <summary>ポットの表示（mult は場の重なりの倍率）</summary>
  void SetPot(int baseAmount, int mult, bool pop)
  {
   if (_potT == null) return;
   _potT.text = (baseAmount * mult).ToString();
   _potMultT.text = mult > 1 ? baseAmount + " × " + mult : (_m != null && _m.Carry > 0 ? "持ちこし込み" : "");
   if (pop) StartCoroutine(Pop(_potPaper, .4f, .6f));
  }

  static string ColorHex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

  void SetPill(string s) { if (_pill != null) _pill.text = s; }

  void Decide()
  {
   if (_phase != Phase.Choose || !Ready) return;
   var p = new Pick { A = _slot[0].Index, B = _slot[1].Index, Sp = _slot[2] != null ? _slot[2].Index : 0 };
   if (!_m.Submit(Me, p)) { _sfx.Play("deny"); return; }
   _sfx.Play("decide");
   _phase = Phase.Wait;
   for (int k = 0; k < 3; k++) if (_slot[k] != null) StartCoroutine(Flip(_slot[k], false));
   RefreshPreview();
   _statusT[Me].text = "出した！";
   SetPill("ほかの人を待っています…");
   UpdateChooseUi();
   TryOpen();
  }

  void Update()
  {
   if (_m == null) return;
   // CPUが出す
   if (_phase == Phase.Choose || _phase == Phase.Wait)
    for (int k = 1; k < _players; k++)
     if (_opPick[k] == null && Time.unscaledTime >= _opDecideAt[k])
     {
      _opPick[k] = KaburiCpu.Choose(_m, k, _lv, _rng);
      _m.Submit(k, _opPick[k]);
      StartCoroutine(OpPlaceCo(k));
     }
   if (_phase == Phase.Choose)
   {
    _timeLeft -= Time.unscaledDeltaTime;
    int sec = Mathf.Max(0, Mathf.CeilToInt(_timeLeft));
    _timeT.text = sec + "<size=14> 秒</size>";
    _timeT.color = sec <= 10 ? KaburiArt.Red : KaburiArt.Navy;
    if (sec <= 5 && sec != _lastTick && sec > 0) { _lastTick = sec; _sfx.Play("tick"); }
    if (_timeLeft <= 0)
    {
     _sfx.Play("timeout");
     if (!Ready) PlacePick(KaburiCpu.Choose(_m, Me, CpuLevel.Normal, _rng));
     Decide();
    }
   }
  }

  IEnumerator OpPlaceCo(int seat)
  {
   _sfx.Play("cpu_decide", .8f);
   _statusT[seat].text = "えらびおわった";
   RefreshMini();
   var from = PaperPos(seat);
   var pk = _opPick[seat]; float sc = SeatScale(seat);
   for (int k = 0; k < 3; k++)
   {
    var c = k < 2 ? MakeNumCard(_screen, _m.Hand[seat][k == 0 ? pk.A : pk.B], from, false) : MakeSpCard(_screen, _m.Sp[seat][pk.Sp], from, false);
    c.Root.GetComponent<Button>().enabled = false;
    c.Root.localScale = new Vector3(.3f, .3f, 1);
    _opSlot[seat].Add(c);
    Move(c.Root, SlotPos(seat, k), (k - 1) * 3, .35f, k * .1f, sc);
    _sfx.Play("place", .6f);
   }
   yield return Wait(.6f);
   TryOpen();
  }

  void TryOpen()
  {
   if (_phase != Phase.Wait || !_m.AllSubmitted) return;
   for (int k = 1; k < _players; k++) if (_opSlot[k].Count < 3) return;
   StartCoroutine(OpenCo());
  }

  /// <summary>席 seat が出したカード（0,1=数字 2=特殊）</summary>
  CardView Played(int seat, int k) { return seat == Me ? _slot[k] : (k < _opSlot[seat].Count ? _opSlot[seat][k] : null); }

  // ================= オープン =================
  IEnumerator OpenCo()
  {
   _phase = Phase.Open;
   UpdateChooseUi();
   for (int s = 0; s < _players; s++) _statusT[s].text = "";
   SetPill("オープン！");
   yield return Wait(.4f);
   var r = _m.Open();
   // 全員のカードをめくる
   for (int k = 0; k < 3; k++)
   {
    for (int s = 0; s < _players; s++)
    {
     var c = Played(s, k); if (c == null) continue;
     c.Root.localRotation = Quaternion.identity;
     StartCoroutine(Flip(c, true));
    }
    _sfx.Play("flip");
    yield return Wait(.22f);
   }
   yield return Wait(.5f);

   // かぶった数字に✕
   if (r.Common.Count > 0)
   {
    SetPill("かぶった " + string.Join("・", r.Common) + " は全員の分消える！");
    for (int s = 0; s < _players; s++)
     for (int k = 0; k < 2; k++)
     {
      var c = Played(s, k);
      if (c != null && r.Common.Contains(c.Value)) { c.Cross.enabled = true; StartCoroutine(Pop(c.Cross.rectTransform, .3f, 1.8f)); StartCoroutine(Fade(c.Front.transform.Find("Bg").GetComponent<Image>(), 1, .45f, .3f)); }
     }
    _sfx.Play("deny");
    yield return Wait(.9f);
   }

   // 特殊カードが場へ（重なると逆・2倍）
   SetPill("特殊カードを場に出す");
   var tmp = new int[KaburiCards.TypeCount]; if (_m.NewField.HasValue) tmp[(int)_m.NewField.Value]++;
   int potMult = KaburiCards.PotMult(tmp); SetPot(r.PotIn, potMult, false);
   for (int s = 0; s < _players; s++)
   {
    var c = Played(s, 2); if (c == null) continue;
    var t = r.Sp[s];
    tmp[(int)t]++;
    Move(c.Root, FieldPos(tmp, t), 0, .35f, 0, 1);
    _sfx.Play("whoosh", .8f);
    yield return Wait(.4f);
    Destroy(c.Root.gameObject);
    if (s == Me) { _spHand.Remove(c); _slot[2] = null; } else _opSlot[s].RemoveAt(2);
    RebuildField(tmp, t);
    int lv = KaburiCards.Level(tmp[(int)t]);
    int pm = KaburiCards.PotMult(tmp);
    if (pm != potMult) { SetPot(r.PotIn, pm, true); FloatText(_screen, "ポット×" + (pm / potMult) + "！", KaburiArt.Yellow, P(318, FieldY - 80), 34); potMult = pm; }
    if (lv == 1) { FloatText(_screen, "逆！", KaburiArt.Red, FieldPos(tmp, t) + new Vector2(0, 70), 44); _sfx.Play("big"); }
    else if (lv == 2) { FloatText(_screen, "強化！", KaburiArt.Gold, FieldPos(tmp, t) + new Vector2(0, 70), 44); _sfx.Play("big"); }
    else _sfx.Play("chip");
    yield return Wait(_players > 2 ? .4f : .55f);
   }

   // 計算：1人ずつ、ゆっくり見せる（ほかの人 → 自分の順）
   float sp = AutoPlay ? .25f : 1f;
   var calcOrder = Enumerable.Range(1, _players - 1).Concat(new[] { Me }).ToList();
   foreach (int s in calcOrder)
   {
    SetPill("<color=#F5A623>" + WinName(s) + "</color> の計算");
    StartCoroutine(Fade(_hl[s], 0, .28f, .25f));
    StartCoroutine(Pop(_scoreT[s].transform.parent as RectTransform, .3f, .9f));
    yield return Wait(.35f * sp);
    var shown = new List<string>();
    foreach (var step in r.E[s].Steps)
    {
     shown.Add(step);
     _stepsT[s].text = string.Join("　→　", shown);
     var c = _stepsT[s].color; c.a = 1; _stepsT[s].color = c;
     StartCoroutine(Pop(_stepsT[s].rectTransform, .25f, .85f));
     _sfx.Play("tap");
     yield return Wait(.7f * sp);
    }
    _totBadge[s].gameObject.SetActive(true);
    var cg = _totBadge[s].GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1;
    _totT[s].text = r.E[s].Total.ToString(); _totT[s].lineSpacing = 1.05f;
    StartCoroutine(Pop(_totBadge[s], .45f, .2f));
    _sfx.Play(r.E[s].Total == 0 ? "deny" : "chip");
    yield return Wait(.8f * sp);
    StartCoroutine(Fade(_hl[s], .28f, 0, .25f));
   }
   // 勝負：数字をくらべる
   var cmp = Enumerable.Range(0, _players).Select(k => "<color=" + ColorHex(SeatColor[k]) + ">●</color>" + r.E[k].Total).ToArray();
   SetPill((r.SmallWins ? "小さい" : "大きい") + "方が勝ち！　" + string.Join("　", cmp));
   if (r.Winner >= 0) { StartCoroutine(Fade(_hl[r.Winner], 0, .45f, .3f)); StartCoroutine(Pop(_totBadge[r.Winner], .5f, 1.6f)); }
   _sfx.Play("whoosh");
   yield return Wait(1.4f * sp);
   if (r.Winner >= 0) StartCoroutine(Fade(_hl[r.Winner], .45f, 0, .6f));

   // 勝敗
   ShowBanner(r);
   StartCoroutine(HideBannerLater(2.2f));
   _sfx.Play(r.Winner < 0 ? "tie" : r.Winner == Me ? "win" : "lose");
   for (int s = 0; s < _players; s++) if (r.Delta[s] != 0)
   {
    StartCoroutine(CountUp(s, r.ScoreAfter[s] - r.Delta[s], r.ScoreAfter[s]));
    FloatText(_screen, (r.Delta[s] > 0 ? "+" : "") + r.Delta[s], r.Delta[s] > 0 ? KaburiArt.Yellow : KaburiArt.Red, PaperPos(s) + new Vector2(70, 30), 30);
   }
   while (_spHand.Count < _m.Sp[Me].Count) AddSpToHand(_m.Sp[Me][_spHand.Count], .3f);
   LayoutSpHand(.35f);
   yield return Wait(.6f);
   RefreshHud();
   _phase = Phase.Result;
   string head = r.Winner < 0 ? (r.CarryOut > 0 ? "勝者なし　ポットは次へ持ちこし" : "勝者なし") : r.Winner == Me ? "<color=#F5A623>あなたの勝ち！ +" + r.Pot + "点</color>" : WinName(r.Winner) + "の勝ち… +" + r.Pot + "点";
   SetPill(head + "　（" + (r.SmallWins ? "小さい" : "大きい") + "方が勝ち）");
   SetBtnText(_nextBtn, _m.Round >= KaburiCards.Rounds ? "結果へ" : "次へ");
   UpdateChooseUi();
   RefreshPreview();
   if (AutoPlay) { yield return Wait(1f); Next(); }
  }

  IEnumerator CountUp(int s, int from, int to)
  {
   float dur = .8f;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
   {
    _scoreT[s].text = Mathf.RoundToInt(Mathf.Lerp(from, to, EaseOut(t / dur))) + "<size=16> 点</size>";
    yield return null;
   }
   _scoreT[s].text = to + "<size=16> 点</size>";
  }

  void ShowBanner(RoundResult r)
  {
   foreach (Transform ch in _banner) Destroy(ch.gameObject);
   _banner.gameObject.SetActive(true);
   _banner.SetAsLastSibling();
   var g = _banner.GetComponent<CanvasGroup>(); if (g != null) g.alpha = 1;
   Box(_banner, "Shadow", new Color(0, 0, 0, .3f), new Vector2(0, -5), new Vector2(640, 120), 24);
   Box(_banner, "Bg", KaburiArt.Dark, Vector2.zero, new Vector2(640, 120), 24);
   string w = r.Winner < 0 ? "勝者なし" : r.Winner == Me ? "あなたの勝ち！" : WinName(r.Winner) + "の勝ち…";
   string pts = r.Winner >= 0 ? "　<color=#F5A623>+" + r.Pot + "点</color>" : r.CarryOut > 0 ? "　<size=24>ポット" + r.Pot + "点は持ちこし！</size>" : r.Split.Count > 0 ? "　<size=24>" + r.Split.Count + "人で山分け</size>" : "";
   Label(_banner, w + pts, 38, r.Winner == Me ? KaburiArt.Yellow : Color.white, new Vector2(0, 18), new Vector2(620, 56), TextAnchor.MiddleCenter, true);
   string how = (r.ZeroLose ? "0点は負け・" : "") + (r.SmallWins ? "小さい方が勝ち" : "大きい方が勝ち") + "・ポット " + r.PotIn + "点" + (r.PotMult > 1 ? " × " + r.PotMult + "（" + string.Join("、", r.PotWhy) + "）" : "");
   Label(_banner, how, 15, KaburiArt.Cream, new Vector2(0, -30), new Vector2(620, 24), TextAnchor.MiddleCenter, true);
   StartCoroutine(Pop(_banner, .4f, .5f));
  }

  IEnumerator HideBannerLater(float t)
  {
   yield return Wait(t);
   var g = _banner.GetComponent<CanvasGroup>(); if (g == null) g = _banner.gameObject.AddComponent<CanvasGroup>();
   yield return FadeGroup(g, 1, 0, .4f);
   _banner.gameObject.SetActive(false); g.alpha = 1;
  }

  void Next()
  {
   if (_phase != Phase.Result) return;
   _sfx.Play("tap");
   _phase = Phase.Deal;
   UpdateChooseUi();
   for (int s = 1; s < _players; s++)
   {
    foreach (var c in _opSlot[s]) if (c != null) { Move(c.Root, P(FrameX(s), -120), 0, .35f, 0, SeatScale(s)); Destroy(c.Root.gameObject, .4f); }
    _opSlot[s].Clear();
   }
   for (int k = 0; k < 2; k++) if (_slot[k] != null) { Move(_slot[k].Root, P(700, 950), 0, .35f); Destroy(_slot[k].Root.gameObject, .4f); _numHand.Remove(_slot[k]); _slot[k] = null; }
   _slot[2] = null;
   StartCoroutine(NextRoundCo());
  }

  // ================= 結果 =================
  void ShowOver()
  {
   _phase = Phase.Over;
   if (_banner != null) _banner.gameObject.SetActive(false);
   UpdateChooseUi();
   _decideBtn.transform.parent.gameObject.SetActive(false);
   _resetBtn.transform.parent.gameObject.SetActive(false);
   _nextBtn.transform.parent.gameObject.SetActive(false);
   SetPill("ゲーム終了");
   int w = _m.Winner;
   _sfx.Play(w == Me ? "win" : w < 0 ? "tie" : "lose");
   if (_overlay != null) Destroy(_overlay.gameObject);
   _overlay = MakeScreen("Over");
   var dim = Box(_overlay, "Dim", new Color(.06f, .08f, .16f, .55f), Vector2.zero, new Vector2(W * 2, H * 2), 1); dim.raycastTarget = true;
   var p = Paper(_overlay, "Result", P(720, 405), new Vector2(680, 620), -1);
   StartCoroutine(Pop(p, .4f, .6f));
   Label(p, w == Me ? "あなたの勝ち！" : w < 0 ? "引き分け！" : WinName(w) + "の勝ち…", 46, w == Me ? KaburiArt.Red : KaburiArt.Navy, new Vector2(0, 252), new Vector2(640, 64), TextAnchor.MiddleCenter, true);
   // 順位
   var order = Enumerable.Range(0, _players).OrderByDescending(k => _m.Score[k]).ToList();
   for (int i = 0; i < order.Count; i++)
   {
    int k = order[i]; int rank = 1 + order.Count(j => _m.Score[j] > _m.Score[k]);
    float x = (i - (order.Count - 1) / 2f) * 150;
    Img(p, "Dot", KaburiArt.Circle(), SeatColor[k], new Vector2(x - 52, 186), new Vector2(14, 14));
    Label(p, rank + "位 " + WinName(k), 15, KaburiArt.Navy, new Vector2(x + 6, 186), new Vector2(130, 22), TextAnchor.MiddleCenter, true);
    Label(p, _m.Score[k] + "<size=16> 点</size>", 30, KaburiArt.Navy, new Vector2(x, 152), new Vector2(150, 40), TextAnchor.MiddleCenter, true);
   }
   // ラウンドごとの結果
   var hc = new Color(.14f, .19f, .37f, .6f);
   float colW = 440f / _players;
   Label(p, "ラウンド", 14, hc, new Vector2(-240, 104), new Vector2(110, 22), TextAnchor.MiddleCenter, true);
   for (int k = 0; k < _players; k++) Label(p, WinName(k), 14, hc, new Vector2(-140 + colW * (k + .5f), 104), new Vector2(colW, 22), TextAnchor.MiddleCenter, true);
   for (int i = 0; i < _m.History.Count; i++)
   {
    var r = _m.History[i]; float y = 72 - i * 40;
    Box(p, "Row", new Color(.14f, .19f, .37f, i % 2 == 0 ? .06f : 0), new Vector2(0, y), new Vector2(600, 36), 6);
    Label(p, (i + 1) + "（" + r.Pot + "）", 13, KaburiArt.Navy, new Vector2(-240, y), new Vector2(110, 28), TextAnchor.MiddleCenter, true);
    for (int k = 0; k < _players; k++)
     Label(p, (r.Winner == k ? "👑" : "") + r.E[k].Total + "<size=11>点</size> " + Signed(r.Delta[k]), 14, r.Winner == k ? KaburiArt.Red : KaburiArt.Navy, new Vector2(-140 + colW * (k + .5f), y), new Vector2(colW, 28), TextAnchor.MiddleCenter, true);
   }
   YellowBtn(p, "もう一度", new Vector2(-120, -250), new Vector2(220, 60), 24, () => { _sfx.Play("decide"); StartMatch(_lv); });
   CreamBtn(p, "タイトルへ", new Vector2(120, -250), new Vector2(220, 60), 20, () => { _sfx.Play("tap"); ShowTitle(); });
   if (AutoPlay) StartCoroutine(AutoAgain());
  }

  IEnumerator AutoAgain() { yield return Wait(2f); ShowTitle(); }

  static string Signed(int d) { return "<color=" + (d > 0 ? "#1F9A5A" : d < 0 ? "#E0412F" : "#23305E") + ">" + (d > 0 ? "+" : "") + d + "</color>"; }
 }
}
