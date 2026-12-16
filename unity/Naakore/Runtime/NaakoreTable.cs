// なあ、これ✊やろうぜ：Unity版の画面（CPU戦）
// プレハブもシーンも画像も使わず、uGUIを全部コードで組み立てる。NaakoreLauncher.Open() から呼ぶ。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RCJ.Games.Naakore
{
 public sealed class NaakoreTable : MonoBehaviour
 {
  /// <summary>「もどる」を押したときに呼ばれる（null ならボタンを出さない）</summary>
  public Action OnExit;
  public string PlayerName = "あなた";
  /// <summary>日本語フォントを指定したいときに入れる（null なら Windows / Mac の日本語フォントを探す）</summary>
  public Font FontOverride;
  public const float RoundSeconds = 30f;

  const float W = 1440, H = 810;
  const int Me = 0, Op = 1;
  enum Phase { Title, Choose, Open, Swap, Result }

  Font _font;
  NaakoreSfx _sfx;
  RectTransform _stage, _title, _game, _layer;
  NaakoreMatch _m;
  CpuLevel _lv = CpuLevel.Normal;
  Phase _phase = Phase.Title;
  string _selBasic;
  int _selSp = -1;
  float _timeLeft;
  int _lastTick;
  bool _clicked;
  readonly List<Coroutine> _running = new List<Coroutine>();

  sealed class Side { public Text Name, Sub; public Image[] Hearts = new Image[3], Pips = new Image[3]; public RectTransform Panel; }
  readonly Side[] _side = { new Side(), new Side() };
  readonly CardView[] _basicViews = new CardView[3];
  readonly List<CardView> _handViews = new List<CardView>();
  readonly List<CardView> _opHandViews = new List<CardView>();
  readonly List<CardView> _trayViews = new List<CardView>();
  RectTransform _handRoot, _opHandRoot, _trayRoot;
  Text _todo, _round, _timerText, _opStatus, _log, _basicDesc, _spDesc, _muteText;
  Image _timerFill;
  Button _decide;
  readonly List<string> _logLines = new List<string>();

  // ================= 起動 =================
  void Start()
  {
   EnsureEventSystem();
   if (Camera.allCamerasCount == 0)
   {
    var cam = new GameObject("NaakoreCamera").AddComponent<Camera>();
    cam.transform.SetParent(transform, false);
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = NaakoreArt.Plane;
   }
   _font = FontOverride != null ? FontOverride : LoadFont();
   _sfx = gameObject.AddComponent<NaakoreSfx>();
   BuildCanvas();
   ShowTitle();
  }

  static void EnsureEventSystem()
  {
   if (EventSystem.current != null) return;
   var go = new GameObject("EventSystem", typeof(EventSystem));
   // 新しい Input System があればそれ用のモジュールを使う（なければ従来の入力）
   var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
   if (t != null) go.AddComponent(t); else go.AddComponent<StandaloneInputModule>();
  }

  static Font LoadFont()
  {
   string[] want = { "Yu Gothic UI", "Meiryo UI", "Meiryo", "Yu Gothic", "MS Gothic", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP" };
   try
   {
    var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
    var use = want.Where(installed.Contains).ToArray();
    if (use.Length == 0) use = want;
    var f = Font.CreateDynamicFontFromOSFont(use, 32);
    if (f != null) return f;
   }
   catch (Exception) { }
   try { var b = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (b != null) return b; } catch (Exception) { }
   return Resources.GetBuiltinResource<Font>("Arial.ttf");
  }

  public void Close()
  {
   StopAll();
   var cb = OnExit;
   Destroy(gameObject);
   if (cb != null) cb();
  }

  void StopAll() { StopAllCoroutines(); _running.Clear(); }

  // ================= 部品 =================
  static Vector2 P(float x, float y) { return new Vector2(x - W / 2, H / 2 - y); } // ステージ座標（左上が0,0）→ 中心基準

  RectTransform Node(string name, Transform parent, Vector2 pos, Vector2 size)
  {
   var go = new GameObject(name, typeof(RectTransform));
   var rt = (RectTransform)go.transform;
   rt.SetParent(parent, false);
   rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
   rt.anchoredPosition = pos; rt.sizeDelta = size;
   return rt;
  }

  static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

  Image Img(Transform parent, string name, Sprite sp, Color c, Vector2 pos, Vector2 size, float round = 0)
  {
   var img = Node(name, parent, pos, size).gameObject.AddComponent<Image>();
   img.sprite = sp; img.color = c; img.raycastTarget = false;
   if (sp == NaakoreArt.Round()) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = round > 0 ? 26f / round : 1; }
   return img;
  }

  Image Box(Transform parent, string name, Color c, Vector2 pos, Vector2 size, float round) { return Img(parent, name, NaakoreArt.Round(), c, pos, size, round); }

  Text Label(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box, TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Bold)
  {
   var t = Node("Text", parent, pos, box).gameObject.AddComponent<Text>();
   t.font = _font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = st;
   t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
   t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 1.05f;
   return t;
  }

  Button Btn(Transform parent, string s, Color bg, Color fg, Color shadow, Vector2 pos, Vector2 size, int fontSize, Action onClick)
  {
   var root = Node("Button", parent, pos, size);
   var sh = Box(root, "Shadow", shadow, new Vector2(0, -5), size, 14);
   var face = Box(root, "Face", bg, Vector2.zero, size, 14);
   face.raycastTarget = true;
   var b = face.gameObject.AddComponent<Button>();
   var cb = b.colors; cb.highlightedColor = new Color(1, 1, 1, .92f); cb.pressedColor = new Color(.85f, .85f, .85f, 1); cb.disabledColor = new Color(.6f, .6f, .6f, .55f); b.colors = cb;
   b.onClick.AddListener(() => { if (onClick != null) onClick(); });
   Label(face.transform, s, fontSize, fg, Vector2.zero, size);
   sh.raycastTarget = false;
   return b;
  }

  // ---------- カード ----------
  sealed class CardView
  {
   public RectTransform Rt; public Image Bg, Icon, Ring; public Text Name; public Button Btn; public string Id; public bool IsBack, SpecialBack; public float W, H;
  }

  CardView Card(Transform parent, string id, Vector2 pos, float w, bool back = false, bool specialBack = false, Action onClick = null)
  {
   float h = w * 1.4f;
   var v = new CardView { W = w, H = h };
   v.Rt = Node("Card", parent, pos, new Vector2(w, h));
   v.Ring = Box(v.Rt, "Ring", NaakoreArt.Yellow, Vector2.zero, new Vector2(w + 12, h + 12), w * .14f);
   v.Ring.enabled = false;
   var sh = Box(v.Rt, "Shadow", new Color(.08f, .1f, .2f, .3f), new Vector2(0, -4), new Vector2(w, h), w * .09f);
   v.Bg = Box(v.Rt, "Face", NaakoreArt.Navy, Vector2.zero, new Vector2(w, h), w * .09f);
   v.Bg.gameObject.AddComponent<RectMask2D>();
   v.Icon = Img(v.Bg.transform, "Icon", null, Color.white, Vector2.zero, Vector2.one * w);
   v.Name = Label(v.Bg.transform, "", Mathf.Max(10, Mathf.RoundToInt(w * .15f)), Color.white, new Vector2(0, -h * .3f), new Vector2(w, w * .3f));
   sh.raycastTarget = false;
   if (onClick != null)
   {
    v.Bg.raycastTarget = true;
    v.Btn = v.Bg.gameObject.AddComponent<Button>();
    v.Btn.transition = Selectable.Transition.None;
    v.Btn.onClick.AddListener(() => onClick());
   }
   SetCard(v, id, back, specialBack);
   return v;
  }

  void SetCard(CardView v, string id, bool back, bool specialBack)
  {
   v.Id = id; v.IsBack = back; v.SpecialBack = specialBack;
   var ir = (RectTransform)v.Icon.transform;
   if (back)
   {
    v.Bg.color = specialBack ? NaakoreArt.Yellow : NaakoreArt.Navy;
    v.Icon.sprite = NaakoreArt.Hands(); v.Icon.color = specialBack ? NaakoreArt.Navy : NaakoreArt.Yellow;
    ir.sizeDelta = Vector2.one * v.W * 1.75f; ir.anchoredPosition = new Vector2(v.W * .02f, -v.H * .02f);
    v.Name.text = "";
    return;
   }
   var d = NaakoreCards.All[id];
   v.Bg.color = NaakoreArt.Bg(d.Color);
   v.Icon.sprite = NaakoreArt.Icon(id); v.Icon.color = NaakoreArt.Fg(d.Color);
   ir.sizeDelta = Vector2.one * v.W * .58f; ir.anchoredPosition = new Vector2(0, v.H * .08f);
   v.Name.text = d.Name; v.Name.color = NaakoreArt.Fg(d.Color);
  }

  // ================= キャンバス =================
  void BuildCanvas()
  {
   var cgo = new GameObject("NaakoreCanvas", typeof(RectTransform));
   cgo.transform.SetParent(transform, false);
   var cv = cgo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 500;
   var sc = cgo.AddComponent<CanvasScaler>();
   sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(W, H);
   sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 画面の比率がちがってもステージ全体が入る
   cgo.AddComponent<GraphicRaycaster>();
   var bg = Node("Bg", cgo.transform, Vector2.zero, Vector2.zero); Stretch(bg);
   var bi = bg.gameObject.AddComponent<Image>(); bi.color = NaakoreArt.Hex("3E4659");
   _stage = Node("Stage", cgo.transform, Vector2.zero, new Vector2(W, H));
   _stage.gameObject.AddComponent<RectMask2D>();
   Img(_stage, "Plane", null, NaakoreArt.Plane, Vector2.zero, new Vector2(W, H));
  }

  RectTransform MakeScreen(string name)
  {
   var rt = Node(name, _stage, Vector2.zero, new Vector2(W, H));
   return rt;
  }

  // ================= タイトル =================
  void ShowTitle()
  {
   StopAll();
   _sfx.Bgm(true);
   _phase = Phase.Title;
   if (_game != null) { Destroy(_game.gameObject); _game = null; }
   if (_layer != null) { Destroy(_layer.gameObject); _layer = null; }
   if (_title != null) Destroy(_title.gameObject);
   _title = MakeScreen("Title");
   Img(_title, "Cream", null, NaakoreArt.Cream, Vector2.zero, new Vector2(W, H));
   // 回る光の帯
   var rays = Node("Rays", _title, P(720, 250), new Vector2(1, 1));
   for (int k = 0; k < 12; k++)
   {
    var r = Img(rays, "Ray", null, new Color(NaakoreArt.Yellow.r, NaakoreArt.Yellow.g, NaakoreArt.Yellow.b, .13f), Vector2.zero, new Vector2(90, 1400));
    r.rectTransform.localRotation = Quaternion.Euler(0, 0, k * 15);
   }
   Run(Spin(rays, 6f));

   var hands = Img(_title, "Hands", NaakoreArt.Hands(), NaakoreArt.Navy, P(720, 175), new Vector2(230, 230));
   Run(Bob(hands.rectTransform, 8f, 1.6f));
   var t1 = Label(_title, "なあ、これ", 64, NaakoreArt.Navy, P(470, 330), new Vector2(420, 90));
   var hIcon = Img(_title, "HandsSmall", NaakoreArt.Hands(), NaakoreArt.Red, P(720, 330), new Vector2(110, 110));
   var t2 = Label(_title, "やろうぜ", 64, NaakoreArt.Navy, P(950, 330), new Vector2(380, 90));
   Run(Pop(t1.rectTransform, .1f)); Run(Pop(hIcon.rectTransform, .25f)); Run(Pop(t2.rectTransform, .4f));
   Label(_title, "バリア・溜める・攻撃を同時に出す、2人の読み合い", 22, NaakoreArt.Hex("5E6788"), P(720, 400), new Vector2(900, 40));

   Label(_title, "CPU のつよさ", 22, NaakoreArt.Navy, P(720, 470), new Vector2(400, 40));
   var lvs = new[] { CpuLevel.Weak, CpuLevel.Normal, CpuLevel.Strong, CpuLevel.Max };
   for (int k = 0; k < lvs.Length; k++)
   {
    var lv = lvs[k]; bool max = lv == CpuLevel.Max;
    var b = Btn(_title, NaakoreCpu.LevelName(lv), max ? NaakoreArt.Navy : NaakoreArt.Yellow, max ? NaakoreArt.Yellow : NaakoreArt.Navy,
     max ? NaakoreArt.Hex("11183A") : NaakoreArt.Shadow, P(450 + k * 180, 535), new Vector2(160, 70), 26, () => { _sfx.Play("decide"); StartMatch(lv); });
    Run(Pop((RectTransform)b.transform.parent, .5f + k * .08f));
   }

   var how = Box(_title, "How", new Color(1, 1, 1, .7f), P(720, 690), new Vector2(1040, 130), 16);
   Label(how.transform,
    "<b>あそびかた</b>　毎ラウンド、基本カード（バリア・溜める・攻撃）を1枚と、特殊カードを1枚まで同時に伏せて出す。\n" +
    "攻撃はチャージを1使う。溜めている最中に攻撃されるとライフ-1。バリアは2回続けて出せない。ライフ3を先に0にした方の勝ち。\n" +
    "特殊カードの効果は、ゲーム画面の右の「効果シート」にのっています。",
    17, NaakoreArt.Navy, Vector2.zero, new Vector2(1000, 120), TextAnchor.MiddleLeft, FontStyle.Normal);

   if (OnExit != null) Btn(_title, "もどる", NaakoreArt.Cream, NaakoreArt.Navy, NaakoreArt.Hex("C9BFA8"), P(90, 40), new Vector2(130, 50), 20, () => { _sfx.Play("tap"); Close(); });
   MuteButton(_title, P(1370, 40));
  }

  void MuteButton(Transform parent, Vector2 pos)
  {
   var b = Btn(parent, _sfx.Muted ? "音 OFF" : "音 ON", NaakoreArt.Dark, NaakoreArt.Cream, new Color(0, 0, 0, .35f), pos, new Vector2(110, 46), 18, null);
   var t = b.GetComponentInChildren<Text>();
   b.onClick.AddListener(() => { _sfx.SetMuted(!_sfx.Muted); t.text = _sfx.Muted ? "音 OFF" : "音 ON"; _sfx.Play("tap"); });
  }

  // ================= 試合 =================
  void StartMatch(CpuLevel lv)
  {
   StopAll();
   _lv = lv;
   if (_title != null) { Destroy(_title.gameObject); _title = null; }
   if (_game != null) Destroy(_game.gameObject);
   if (_layer != null) { Destroy(_layer.gameObject); _layer = null; }
   _m = new NaakoreMatch(PlayerName, "CPU（" + NaakoreCpu.LevelName(lv) + "）");
   _m.P[Op].IsCpu = true; _m.P[Op].Level = lv;
   _logLines.Clear();
   BuildGame();
   NextRound();
  }

  void BuildGame()
  {
   _game = MakeScreen("Game");
   // 効果シート
   BuildSheet();
   // プレイヤーの情報
   BuildSide(Op, P(140, 78));
   BuildSide(Me, P(140, 690));
   // トレイ（出したカードを置く場所）
   foreach (var y in new[] { 235f, 525f })
    foreach (var x in new[] { 550f, 650f })
    {
     var s = Box(_game, "Slot", new Color(1, 1, 1, .08f), P(x, y), new Vector2(96, 134), 9);
     var o = s.gameObject.AddComponent<Outline>(); o.effectColor = new Color(1, 1, 1, .22f); o.effectDistance = new Vector2(2, -2);
    }
   Label(_game, "基本", 13, new Color(1, 1, 1, .35f), P(550, 235), new Vector2(90, 30));
   Label(_game, "特殊", 13, new Color(1, 1, 1, .35f), P(650, 235), new Vector2(90, 30));
   Label(_game, "基本", 13, new Color(1, 1, 1, .35f), P(550, 525), new Vector2(90, 30));
   Label(_game, "特殊", 13, new Color(1, 1, 1, .35f), P(650, 525), new Vector2(90, 30));
   _trayRoot = Node("Tray", _game, Vector2.zero, new Vector2(W, H));
   _opHandRoot = Node("OpHand", _game, Vector2.zero, new Vector2(W, H));
   _opStatus = Label(_game, "", 17, NaakoreArt.Cream, P(600, 140), new Vector2(360, 30));

   // ラウンドの帯とタイマー
   var band = Box(_game, "Band", NaakoreArt.Dark, P(600, 380), new Vector2(380, 52), 26);
   _round = Label(band.transform, "", 24, NaakoreArt.Yellow, Vector2.zero, new Vector2(360, 52));
   Img(_game, "TimerBg", NaakoreArt.Circle(), NaakoreArt.Dark, P(840, 380), new Vector2(68, 68));
   _timerFill = Img(_game, "TimerFill", NaakoreArt.Circle(), NaakoreArt.Yellow, P(840, 380), new Vector2(60, 60));
   _timerFill.type = Image.Type.Filled; _timerFill.fillMethod = Image.FillMethod.Radial360; _timerFill.fillOrigin = (int)Image.Origin360.Top; _timerFill.fillClockwise = false;
   Img(_game, "TimerIn", NaakoreArt.Circle(), NaakoreArt.Dark, P(840, 380), new Vector2(46, 46));
   _timerText = Label(_game, "30", 20, NaakoreArt.Cream, P(840, 380), new Vector2(60, 40));
   _todo = Label(_game, "", 17, NaakoreArt.Cream, P(600, 432), new Vector2(700, 30));

   // ログ
   var lb = Box(_game, "LogBox", new Color(.1f, .13f, .25f, .35f), P(140, 385), new Vector2(250, 330), 14);
   Label(lb.transform, "ログ", 14, new Color(1, 1, 1, .55f), new Vector2(0, 148), new Vector2(230, 24), TextAnchor.MiddleLeft);
   _log = Label(lb.transform, "", 13, NaakoreArt.Cream, new Vector2(0, -12), new Vector2(230, 290), TextAnchor.UpperLeft, FontStyle.Normal);

   // 手札
   _handRoot = Node("Hand", _game, Vector2.zero, new Vector2(W, H));
   for (int k = 0; k < 3; k++)
   {
    int kk = k;
    _basicViews[k] = Card(_game, NaakoreCards.Basics[k], P(330 + k * 120, 690), 104, false, false, () => ClickBasic(kk));
   }
   _basicDesc = Label(_game, "", 13, NaakoreArt.Cream, P(450, 786), new Vector2(360, 40), TextAnchor.UpperCenter, FontStyle.Normal);
   _spDesc = Label(_game, "", 13, NaakoreArt.Cream, P(780, 786), new Vector2(300, 40), TextAnchor.UpperCenter, FontStyle.Normal);
   _decide = Btn(_game, "決定", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, P(1050, 690), new Vector2(180, 78), 30, Decide);

   MuteButton(_game, P(1110, 36));
   Btn(_game, "やめる", NaakoreArt.Cream, NaakoreArt.Navy, NaakoreArt.Hex("C9BFA8"), P(990, 36), new Vector2(110, 46), 18, () => { _sfx.Play("tap"); ShowTitle(); });
  }

  void BuildSide(int seat, Vector2 pos)
  {
   var s = _side[seat];
   s.Panel = Box(_game, "Side" + seat, new Color(.1f, .13f, .25f, .45f), pos, new Vector2(250, 120), 16).rectTransform;
   s.Name = Label(s.Panel, "", 18, NaakoreArt.Cream, new Vector2(0, 38), new Vector2(230, 30));
   Label(s.Panel, "ライフ", 13, new Color(1, 1, 1, .6f), new Vector2(-82, 2), new Vector2(70, 24), TextAnchor.MiddleLeft);
   Label(s.Panel, "チャージ", 13, new Color(1, 1, 1, .6f), new Vector2(-82, -36), new Vector2(70, 24), TextAnchor.MiddleLeft);
   for (int k = 0; k < 3; k++)
   {
    s.Hearts[k] = Img(s.Panel, "Heart", NaakoreArt.Heart(), NaakoreArt.Life, new Vector2(-10 + k * 40, 2), new Vector2(32, 32));
    s.Pips[k] = Img(s.Panel, "Pip", NaakoreArt.Circle(), NaakoreArt.Yellow, new Vector2(-10 + k * 40, -36), new Vector2(24, 24));
   }
  }

  void BuildSheet()
  {
   var sheet = Box(_game, "Sheet", NaakoreArt.Cream, P(1307, 405), new Vector2(240, 790), 14);
   Label(sheet.transform, "効果シート", 16, NaakoreArt.Navy, new Vector2(0, 375), new Vector2(220, 26));
   var ids = NaakoreCards.Order;
   float top = 345, step = 750f / ids.Count;
   for (int k = 0; k < ids.Count; k++)
   {
    var d = NaakoreCards.All[ids[k]]; float y = top - k * step;
    var mini = Box(sheet.transform, "Mini", NaakoreArt.Bg(d.Color), new Vector2(-96, y - 6), new Vector2(34, 46), 5);
    Img(mini.transform, "Icon", NaakoreArt.Icon(d.Id), NaakoreArt.Fg(d.Color), Vector2.zero, new Vector2(26, 26));
    string cond = string.IsNullOrEmpty(d.Cond) ? "" : "<color=#5E6788>［" + d.Cond + "］</color>";
    Label(sheet.transform, "<b>" + d.Name + "</b> " + cond, 13, NaakoreArt.Navy, new Vector2(20, y + 8), new Vector2(186, 20), TextAnchor.MiddleLeft, FontStyle.Normal);
    Label(sheet.transform, d.Effect, 11, NaakoreArt.Hex("3A4466"), new Vector2(20, y - 15), new Vector2(186, 30), TextAnchor.UpperLeft, FontStyle.Normal);
   }
  }

  // ================= ラウンド =================
  void NextRound()
  {
   _m.StartRound();
   _phase = Phase.Choose;
   _selBasic = null; _selSp = -1;
   _timeLeft = RoundSeconds; _lastTick = -1;
   ClearTray();
   _round.text = "ROUND " + _m.Round;
   Run(Pop(_round.rectTransform, 0));
   _sfx.Play("round");
   _todo.text = "カードをえらんで「決定」";
   _opStatus.text = "考え中…";
   RefreshHud();
   Run(CpuThink());
  }

  void Update()
  {
   if (_phase != Phase.Choose || _m == null) return;
   if (_m.P[Me].Pick == null)
   {
    _timeLeft -= Time.unscaledDeltaTime;
    int sec = Mathf.CeilToInt(Mathf.Max(0, _timeLeft));
    _timerText.text = sec.ToString();
    _timerFill.fillAmount = Mathf.Clamp01(_timeLeft / RoundSeconds);
    _timerFill.color = sec <= 5 ? NaakoreArt.Red : NaakoreArt.Yellow;
    if (sec <= 5 && sec != _lastTick && sec > 0) { _lastTick = sec; _sfx.Play("tick"); }
    if (_timeLeft <= 0)
    {
     // 時間切れ：溜めるを出す
     string why;
     _m.TrySubmit(Me, "charge", -1, out why);
     _selBasic = "charge"; _selSp = -1;
     _todo.text = "時間切れ！ 溜めるを出した";
     AfterMySubmit();
    }
   }
  }

  IEnumerator CpuThink()
  {
   yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(1.2f, 3.6f));
   var pick = NaakoreCpu.Choose(_m, Op, _lv);
   string why;
   if (!_m.TrySubmit(Op, pick.Basic, pick.SpecialIndex, out why)) _m.TrySubmit(Op, "charge", -1, out why);
   _opStatus.text = "決定！";
   _sfx.Play("thud", .6f);
   var back = Card(_trayRoot, "barrier", P(550, 235), 96, true, false);
   Run(Pop(back.Rt, 0));
   TryOpen();
  }

  void ClickBasic(int k)
  {
   if (_phase != Phase.Choose || _m.P[Me].Pick != null) return;
   var b = NaakoreCards.Basics[k];
   var why = NaakoreMatch.BasicWhy(_m.P[Me], b);
   if (why != "") { _todo.text = why; _sfx.Play("deny"); Run(Shake(_basicViews[k].Rt)); return; }
   _selBasic = _selBasic == b ? null : b;
   if (_selBasic != null && _selSp >= 0 && NaakoreMatch.SpecialWhy(_m.P[Me], _selBasic, _m.P[Me].Hand[_selSp]) != "") _selSp = -1;
   _sfx.Play("pick");
   _todo.text = "";
   RefreshHud();
  }

  void ClickSpecial(int k)
  {
   if (_phase != Phase.Choose || _m.P[Me].Pick != null) return;
   if (_selSp == k) { _selSp = -1; _sfx.Play("tap"); RefreshHud(); return; }
   var p = _m.P[Me]; var sp = p.Hand[k];
   if (_selBasic != null)
   {
    var why = NaakoreMatch.SpecialWhy(p, _selBasic, sp);
    if (why != "") { _todo.text = why; _sfx.Play("deny"); Run(Shake(_handViews[k].Rt)); return; }
   }
   _selSp = k; _sfx.Play("pick"); _todo.text = ""; RefreshHud();
  }

  void Decide()
  {
   if (_phase != Phase.Choose || _m.P[Me].Pick != null) return;
   if (_selBasic == null) { _todo.text = "基本カードを1枚えらんでね"; _sfx.Play("deny"); return; }
   string why;
   if (!_m.TrySubmit(Me, _selBasic, _selSp, out why)) { _todo.text = why; _sfx.Play("deny"); return; }
   _sfx.Play("decide");
   _todo.text = "相手を待っています…";
   AfterMySubmit();
  }

  void AfterMySubmit()
  {
   // 自分の出したカードをトレイへ（表向き）
   var pk = _m.P[Me].Pick;
   var c1 = Card(_trayRoot, pk.Basic, P(550, 525), 96);
   Run(Pop(c1.Rt, 0));
   if (pk.SpecialIndex >= 0) { var c2 = Card(_trayRoot, _m.P[Me].Hand[pk.SpecialIndex], P(650, 525), 96); Run(Pop(c2.Rt, .06f)); }
   _sfx.Play("thud", .7f);
   RefreshHud();
   TryOpen();
  }

  void TryOpen()
  {
   if (_phase == Phase.Choose && _m.BothPicked) { _phase = Phase.Open; Run(OpenSeq()); }
  }

  void ClearTray()
  {
   foreach (Transform c in _trayRoot) Destroy(c.gameObject);
  }

  // ---------- 表示の更新 ----------
  void RefreshHud()
  {
   for (int s = 0; s < 2; s++)
   {
    var p = _m.P[s]; var v = _side[s];
    v.Name.text = p.Name;
    for (int k = 0; k < 3; k++)
    {
     v.Hearts[k].color = k < p.Life ? NaakoreArt.Life : new Color(1, 1, 1, .15f);
     v.Pips[k].color = k < p.Charge ? NaakoreArt.Yellow : new Color(1, 1, 1, .15f);
    }
   }
   var me = _m.P[Me]; bool choosing = _phase == Phase.Choose && me.Pick == null;
   for (int k = 0; k < 3; k++)
   {
    var v = _basicViews[k]; var b = NaakoreCards.Basics[k];
    bool ok = NaakoreMatch.BasicWhy(me, b) == "";
    bool sel = _selBasic == b;
    v.Ring.enabled = sel && choosing;
    v.Bg.color = WithA(v.Bg.color, ok ? 1 : .4f);
    v.Icon.color = WithA(v.Icon.color, ok ? 1 : .4f);
    v.Rt.anchoredPosition = P(330 + k * 120, sel && choosing ? 670 : 690);
    v.Rt.gameObject.SetActive(me.Pick == null);
   }
   // 手札は作り直す
   foreach (var hv in _handViews) if (hv != null) Destroy(hv.Rt.gameObject);
   _handViews.Clear();
   for (int k = 0; k < me.Hand.Count; k++)
   {
    if (_phase == Phase.Choose && me.Pick != null && me.Pick.SpecialIndex == k) { _handViews.Add(null); continue; }
    int kk = k; bool sel = _selSp == k && choosing;
    var v = Card(_handRoot, me.Hand[k], P(720 + k * 120, sel ? 670 : 690), 104, false, false, () => ClickSpecial(kk));
    v.Ring.enabled = sel;
    if (me.Pick != null) v.Btn.interactable = false;
    _handViews.Add(v);
   }
   // 相手の手札（裏向き）
   foreach (var ov in _opHandViews) Destroy(ov.Rt.gameObject);
   _opHandViews.Clear();
   int n = _m.P[Op].Hand.Count;
   for (int k = 0; k < n; k++) _opHandViews.Add(Card(_opHandRoot, null, P(600 + (k - (n - 1) / 2f) * 64, 72), 56, true, true));

   _basicDesc.text = choosing && _selBasic != null ? NaakoreCards.All[_selBasic].Desc : "";
   _basicDesc.rectTransform.anchoredPosition = P(_selBasic == null ? 450 : 330 + Array.IndexOf(NaakoreCards.Basics, _selBasic) * 120, 786);
   _spDesc.text = choosing && _selSp >= 0 && _selSp < me.Hand.Count ? NaakoreCards.All[me.Hand[_selSp]].Desc : "";
   _spDesc.rectTransform.anchoredPosition = P(_selSp <= 0 ? 720 : 840, 786);
   _decide.interactable = choosing && _selBasic != null;
   _decide.transform.parent.gameObject.SetActive(_phase == Phase.Choose && me.Pick == null);
   if (_phase != Phase.Choose || me.Pick != null) { _timerFill.fillAmount = _phase == Phase.Choose ? _timerFill.fillAmount : 0; }
  }

  static Color WithA(Color c, float a) { c.a = a; return c; }

  // ================= オープン（カットイン） =================
  IEnumerator OpenSeq()
  {
   yield return new WaitForSecondsRealtime(.35f);
   var R = _m.Resolve();
   _layer = Node("CutIn", _stage, Vector2.zero, new Vector2(W, H));
   var dim = Img(_layer, "Dim", null, new Color(.06f, .08f, .16f, 0), Vector2.zero, new Vector2(W, H));
   dim.raycastTarget = true;
   var clickBtn = dim.gameObject.AddComponent<Button>(); clickBtn.transition = Selectable.Transition.None;
   _clicked = false; clickBtn.onClick.AddListener(() => _clicked = true);
   Run(FadeImg(dim, .62f, .25f));
   var stripe = Img(_layer, "Stripe", null, NaakoreArt.Hex("2B3A70"), P(720, 420), new Vector2(1800, 400));
   stripe.rectTransform.localRotation = Quaternion.Euler(0, 0, 4);
   Img(stripe.transform, "EdgeT", null, NaakoreArt.Yellow, new Vector2(0, 205), new Vector2(1800, 12));
   Img(stripe.transform, "EdgeB", null, NaakoreArt.Yellow, new Vector2(0, -205), new Vector2(1800, 12));
   Run(ScaleY(stripe.rectTransform, .3f));

   // 左が自分、右が相手
   var cards = new CardView[2, 2];
   for (int s = 0; s < 2; s++)
   {
    float cx = s == Me ? 330 : 1110;
    var who = Label(_layer, _m.P[s].Name, 24, NaakoreArt.Cream, P(cx, 268), new Vector2(420, 40));
    var whoBg = Box(_layer, "WhoBg", new Color(0, 0, 0, .25f), P(cx, 268), new Vector2(who.preferredWidth + 40, 40), 20);
    whoBg.transform.SetSiblingIndex(who.transform.GetSiblingIndex());
    cards[s, 0] = Card(_layer, null, P(cx - 90, 425), 150, true, false);
    Run(SlideIn(cards[s, 0].Rt, s == Me ? -500 : 500, .1f));
    if (R.Plays[s].Special != null)
    {
     cards[s, 1] = Card(_layer, null, P(cx + 90, 425), 150, true, true);
     Run(SlideIn(cards[s, 1].Rt, s == Me ? -500 : 500, .18f));
    }
   }
   yield return new WaitForSecondsRealtime(.6f);
   // 基本カードをめくる
   for (int s = 0; s < 2; s++) Run(Flip(cards[s, 0], R.Plays[s].Basic));
   _sfx.Play("flip");
   yield return new WaitForSecondsRealtime(.45f);
   if (cards[0, 1] != null || cards[1, 1] != null)
   {
    for (int s = 0; s < 2; s++) if (cards[s, 1] != null) Run(Flip(cards[s, 1], R.Plays[s].Special));
    _sfx.Play("flip");
    yield return new WaitForSecondsRealtime(.45f);
   }
   // 無効・革命で消えた特殊カードは灰色に
   bool revo = R.Events.Any(x => x.Kind == EventKind.Revo);
   if (R.Nullified || revo)
    for (int s = 0; s < 2; s++)
     if (cards[s, 1] != null && !(revo && R.Plays[s].Special == "revo")) Gray(cards[s, 1]);
   // 強奪されたカードも灰色に
   foreach (var st in R.Events.Where(x => x.Kind == EventKind.Steal)) if (cards[st.D, 1] != null) Gray(cards[st.D, 1]);

   // 大きい文字
   var big = Label(_layer, R.Big, 96, NaakoreArt.Yellow, P(720, 425), new Vector2(700, 140));
   var ol = big.gameObject.AddComponent<Outline>(); ol.effectColor = NaakoreArt.Navy; ol.effectDistance = new Vector2(5, -5);
   var sh = big.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .4f); sh.effectDistance = new Vector2(0, -10);
   Run(Pop(big.rectTransform, 0));
   _sfx.Play("big");
   yield return new WaitForSecondsRealtime(.25f);
   foreach (var e in R.Events)
   {
    var snd = SoundOf(e.Kind);
    if (snd != null) { _sfx.Play(snd); yield return new WaitForSecondsRealtime(.22f); }
    if (e.Kind == EventKind.Hit || e.Kind == EventKind.Reflect || e.Kind == EventKind.Revo)
    {
     int victim = e.Kind == EventKind.Reflect ? e.A : e.D;
     if (cards[victim, 0] != null) Run(Shake(cards[victim, 0].Rt));
    }
   }
   // 結果の文
   var lines = Label(_layer, string.Join("\n", R.Lines.ToArray()), 22, NaakoreArt.Cream, P(720, 690), new Vector2(1100, 150), TextAnchor.UpperCenter);
   Run(FadeText(lines, 0, 1, .3f));
   var hint = Label(_layer, "クリックで次へ", 16, new Color(1, 1, 1, .6f), P(720, 785), new Vector2(400, 30));
   Run(Blink(hint));

   _logLines.Insert(0, "<b>R" + _m.Round + "</b> " + string.Join(" / ", R.Lines.ToArray()));
   while (_logLines.Count > 8) _logLines.RemoveAt(_logLines.Count - 1);
   _log.text = string.Join("\n", _logLines.ToArray());

   float wait = 0; _clicked = false;
   while (!_clicked && wait < 4.5f + R.Lines.Count * .6f) { wait += Time.unscaledDeltaTime; yield return null; }
   Destroy(_layer.gameObject); _layer = null;
   ClearTray();

   // ライフが減った・増えたところを動かす
   RefreshHud();
   for (int s = 0; s < 2; s++)
    if (_m.P[s].Life != R.LifeBefore[s]) { Run(Shake(_side[s].Panel)); }

   // 入替
   if (_m.Winner < 0)
   {
    if (R.SwapPending[Op]) { var d = _m.BeginSwap(Op); if (d != null) _m.FinishSwap(Op, NaakoreCpu.SwapDiscard(d)); }
    if (R.SwapPending[Me])
    {
     var three = _m.BeginSwap(Me);
     if (three != null) { _phase = Phase.Swap; yield return SwapSeq(three); }
    }
   }

   if (_m.Winner >= 0) { ShowResult(); yield break; }
   _m.Refill();
   yield return new WaitForSecondsRealtime(.25f);
   NextRound();
  }

  static string SoundOf(EventKind k)
  {
   switch (k)
   {
    case EventKind.Revo: return "revo"; case EventKind.Null: return "null"; case EventKind.Steal: return "steal"; case EventKind.StealBlocked: return "block";
    case EventKind.Hit: return "hit"; case EventKind.Block: return "block"; case EventKind.Dodge: return "dodge"; case EventKind.Reflect: return "reflect";
    case EventKind.Tie: return "block"; case EventKind.Charge: return "charge"; case EventKind.Heal: return "heal";
   }
   return null;
  }

  void Gray(CardView v)
  {
   v.Bg.color = Color.Lerp(v.Bg.color, new Color(.35f, .37f, .42f), .75f);
   v.Icon.color = Color.Lerp(v.Icon.color, new Color(.6f, .6f, .62f), .75f);
   v.Name.color = Color.Lerp(v.Name.color, new Color(.6f, .6f, .62f), .75f);
  }

  // ---------- 入替（自分） ----------
  IEnumerator SwapSeq(List<string> three)
  {
   _layer = Node("Swap", _stage, Vector2.zero, new Vector2(W, H));
   var dim = Img(_layer, "Dim", null, new Color(.06f, .08f, .16f, .7f), Vector2.zero, new Vector2(W, H)); dim.raycastTarget = true;
   Label(_layer, "入替！ 3枚引いた。捨てる1枚をえらんでね", 30, NaakoreArt.Yellow, P(720, 230), new Vector2(1000, 50));
   int chosen = -1;
   for (int k = 0; k < three.Count; k++)
   {
    int kk = k;
    var v = Card(_layer, three[k], P(720 + (k - 1) * 200, 420), 140, false, false, () => chosen = kk);
    Label(_layer, NaakoreCards.All[three[k]].Desc, 14, NaakoreArt.Cream, P(720 + (k - 1) * 200, 560), new Vector2(180, 80), TextAnchor.UpperCenter, FontStyle.Normal);
    Run(Pop(v.Rt, k * .08f));
   }
   float t = 0;
   while (chosen < 0 && t < RoundSeconds) { t += Time.unscaledDeltaTime; yield return null; }
   if (chosen < 0) chosen = NaakoreCpu.SwapDiscard(three);
   _sfx.Play("decide");
   _m.FinishSwap(Me, chosen);
   Destroy(_layer.gameObject); _layer = null;
   RefreshHud();
  }

  // ---------- 結果 ----------
  void ShowResult()
  {
   _phase = Phase.Result;
   RefreshHud();
   _layer = Node("Result", _stage, Vector2.zero, new Vector2(W, H));
   var dim = Img(_layer, "Dim", null, new Color(.06f, .08f, .16f, .72f), Vector2.zero, new Vector2(W, H)); dim.raycastTarget = true;
   int w = _m.Winner;
   string msg = w == 2 ? "引き分け" : (w == Me ? "勝ち！" : "負け…");
   var t = Label(_layer, msg, 120, w == Me ? NaakoreArt.Yellow : NaakoreArt.Cream, P(720, 300), new Vector2(900, 170));
   var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = NaakoreArt.Navy; ol.effectDistance = new Vector2(6, -6);
   Run(Pop(t.rectTransform, 0));
   Label(_layer, _m.Round + " ラウンドで決着", 24, NaakoreArt.Cream, P(720, 410), new Vector2(600, 40));
   _sfx.Play(w == Me ? "win" : "lose");
   Btn(_layer, "もう一度", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, P(600, 540), new Vector2(200, 76), 28, () => { _sfx.Play("decide"); StartMatch(_lv); });
   Btn(_layer, "タイトルへ", NaakoreArt.Cream, NaakoreArt.Navy, NaakoreArt.Hex("C9BFA8"), P(840, 540), new Vector2(200, 76), 28, () => { _sfx.Play("tap"); ShowTitle(); });
  }

  // ================= アニメーション =================
  void Run(IEnumerator e) { _running.Add(StartCoroutine(e)); }

  static float EaseOutBack(float t) { float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }

  IEnumerator Pop(RectTransform rt, float delay)
  {
   if (rt == null) yield break;
   rt.localScale = Vector3.zero;
   if (delay > 0) yield return new WaitForSecondsRealtime(delay);
   for (float t = 0; t < .35f; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    rt.localScale = Vector3.one * EaseOutBack(t / .35f); yield return null;
   }
   if (rt != null) rt.localScale = Vector3.one;
  }

  IEnumerator SlideIn(RectTransform rt, float dx, float delay)
  {
   var end = rt.anchoredPosition; rt.anchoredPosition = end + new Vector2(dx, 0);
   if (delay > 0) yield return new WaitForSecondsRealtime(delay);
   for (float t = 0; t < .4f; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    rt.anchoredPosition = Vector2.LerpUnclamped(end + new Vector2(dx, 0), end, EaseOutBack(t / .4f)); yield return null;
   }
   if (rt != null) rt.anchoredPosition = end;
  }

  IEnumerator Flip(CardView v, string id)
  {
   for (float t = 0; t < .15f; t += Time.unscaledDeltaTime) { if (v.Rt == null) yield break; v.Rt.localScale = new Vector3(1 - t / .15f, 1, 1); yield return null; }
   if (v.Rt == null) yield break;
   SetCard(v, id, false, false);
   for (float t = 0; t < .15f; t += Time.unscaledDeltaTime) { if (v.Rt == null) yield break; v.Rt.localScale = new Vector3(t / .15f, 1, 1); yield return null; }
   if (v.Rt != null) v.Rt.localScale = Vector3.one;
  }

  IEnumerator Shake(RectTransform rt)
  {
   if (rt == null) yield break;
   var p0 = rt.anchoredPosition;
   for (float t = 0; t < .35f; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 70) * 10 * (1 - t / .35f), 0); yield return null;
   }
   if (rt != null) rt.anchoredPosition = p0;
  }

  IEnumerator ScaleY(RectTransform rt, float dur)
  {
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { if (rt == null) yield break; rt.localScale = new Vector3(1, EaseOutBack(t / dur), 1); yield return null; }
   if (rt != null) rt.localScale = Vector3.one;
  }

  IEnumerator FadeImg(Image img, float to, float dur)
  {
   var c = img.color; float from = c.a;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { if (img == null) yield break; c.a = Mathf.Lerp(from, to, t / dur); img.color = c; yield return null; }
   if (img != null) { c.a = to; img.color = c; }
  }

  IEnumerator FadeText(Text tx, float from, float to, float dur)
  {
   var c = tx.color;
   for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { if (tx == null) yield break; c.a = Mathf.Lerp(from, to, t / dur); tx.color = c; yield return null; }
   if (tx != null) { c.a = to; tx.color = c; }
  }

  IEnumerator Blink(Text tx)
  {
   var c = tx.color; float a0 = c.a;
   for (float t = 0; tx != null; t += Time.unscaledDeltaTime) { c.a = a0 * (.5f + .5f * Mathf.Cos(t * 4)); tx.color = c; yield return null; }
  }

  IEnumerator Spin(RectTransform rt, float degPerSec)
  {
   while (rt != null) { rt.localRotation = Quaternion.Euler(0, 0, rt.localEulerAngles.z + degPerSec * Time.unscaledDeltaTime); yield return null; }
  }

  IEnumerator Bob(RectTransform rt, float amp, float sec)
  {
   var p0 = rt.anchoredPosition;
   for (float t = 0; rt != null; t += Time.unscaledDeltaTime)
   {
    rt.anchoredPosition = p0 + new Vector2(0, Mathf.Sin(t * Mathf.PI * 2 / sec) * amp);
    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 2 / sec + 1) * 4);
    yield return null;
   }
  }
 }
}
