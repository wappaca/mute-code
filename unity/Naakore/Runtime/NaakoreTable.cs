// なあ、これ✊やろうぜ：Unity版の画面（CPU戦・3Dテーブル）
// プレハブもシーンも使わず、3Dのテーブル・カード・チップと、上に重ねるUI（uGUI）を全部コードで組み立てる。
// NaakoreLauncher.Open() から呼ぶ。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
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
  /// <summary>動作確認用：自分の手もCPU（普通）が自動で出す</summary>
  public static bool AutoPlay;
  /// <summary>動作確認用：毎ラウンド自分に貫通・増幅・革命を順に持たせる</summary>
  public static bool DebugFx;

  // 画面の向き：横長なら 1440×810、たて長（スマホのたて持ち）なら 810×1440 を基準に並べる
  static bool _port;
  static float W { get { return _port ? 810 : 1440; } }
  static float H { get { return _port ? 1440 : 810; } }
  /// <summary>横画面のときの値と、たて画面のときの値を選ぶ</summary>
  static T V<T>(T land, T port) { return _port ? port : land; }
  const int Me = 0, Op = 1;
  const float CW = NaakoreCard3D.W, CH = NaakoreCard3D.H;
  enum Phase { Title, Choose, Open, Swap, Result }

  Font _font, _fontHeavy;
  NaakoreSfx _sfx;
  NaakoreMatch _m;
  CpuLevel _lv = CpuLevel.Normal;
  Phase _phase = Phase.Title;
  string _selBasic;
  int _selSp = -1;
  float _timeLeft;
  int _lastTick;
  bool _clicked;

  // ================= 3D =================
  Transform _world;
  Camera _cam;
  Vector3 _camPos, _camLook, _camPosTo, _camLookTo;
  float _camSpeed = 3f, _shake, _orbit = -1;

  readonly NaakoreCard3D[] _basics = new NaakoreCard3D[3];
  readonly List<NaakoreCard3D> _hand = new List<NaakoreCard3D>();   // 自分の特殊カード（P[Me].Hand と同じ順）
  readonly List<NaakoreCard3D> _opHand = new List<NaakoreCard3D>(); // 相手の特殊カード（裏）
  readonly NaakoreCard3D[,] _slot = new NaakoreCard3D[2, 2];         // [席, 0=基本 1=特殊]
  readonly List<NaakoreCard3D> _discard = new List<NaakoreCard3D>();
  readonly int[] _shownLife = new int[2], _shownCharge = new int[2];
  Transform _deckStack; TextMesh _deckCount;
  readonly Dictionary<Transform, Coroutine> _tweens = new Dictionary<Transform, Coroutine>();

  static readonly Vector3 DeckPos = new Vector3(-3.05f, 0, .8f), DiscardPos = new Vector3(2.85f, 0, .2f);
  static Vector3 SlotPos(int seat, int k) { return new Vector3(k == 0 ? -.78f : .78f, 0, seat == Me ? -1.25f : 1.3f); }

  // ================= UI =================
  RectTransform _stage, _hud, _title, _layer;
  CanvasScaler _scaler;
  Text _todo, _round, _timerText, _opStatus, _desc, _big;
  Image _timerFill, _flash;
  Button _decide;
  RectTransform _sheet;

  NaakoreStage _st; // 立体キャラの舞台
  NaakoreVoice _voice; RectTransform _chara; bool _charaOpen;

  // ================= 起動 =================
  void Start()
  {
   EnsureEventSystem();
   _font = FontOverride != null ? FontOverride : LoadFont();
   _fontHeavy = FontOverride != null ? FontOverride : Resources.Load<Font>("Naakore/Fonts/MPLUSRounded1c-ExtraBold");
   if (_fontHeavy == null) _fontHeavy = _font;
   _sfx = gameObject.AddComponent<NaakoreSfx>();
   _port = Screen.height > Screen.width;
   BuildWorld();
   _st = NaakoreStage.Create(transform); _voice = gameObject.AddComponent<NaakoreVoice>();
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

  static Font LoadFont()
  {
   // 同じフォルダに入れた丸ゴシック（M PLUS Rounded 1c）を使う
   var own = Resources.Load<Font>("Naakore/Fonts/MPLUSRounded1c-Bold");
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

  // ================= 3Dの世界 =================
  void BuildWorld()
  {
   _world = new GameObject("NaakoreWorld").transform;
   _world.SetParent(transform, false);
   _world.position = new Vector3(0, -300, 0); // ほかのシーンの物と重ならない場所

   var cg = new GameObject("NaakoreCamera");
   cg.transform.SetParent(_world, false);
   _cam = cg.AddComponent<Camera>();
   _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = NaakoreArt.Hex("142C59");
   _cam.fieldOfView = 36; _cam.nearClipPlane = 1.5f; _cam.farClipPlane = 40; _cam.depth = 80; // スマホは奥行きの精度が低いので、範囲をせまくしてチラつき（Zファイト）を防ぐ
   cg.AddComponent<PhysicsRaycaster>();
   if (FindAnyObjectByType<AudioListener>() == null) cg.AddComponent<AudioListener>();

   // テーブル：Blender で作った盤（枠は立体、光と影は焼き込み）。外側は同じ色の板で続ける
   var outer = Prim(PrimitiveType.Quad, "TableOuter");
   outer.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   outer.localScale = new Vector3(60, 50, 1); outer.localPosition = new Vector3(0, -.05f, 6);
   _outer = outer.GetComponent<MeshRenderer>();
   _tableM = NaakoreModels.Solid(); NaakoreModels.Make("table", _world, _tableM, "Table");
   BuildFists();
   ApplySkin();

   // 山札
   _deckStack = new GameObject("Deck").transform; _deckStack.SetParent(_world, false); _deckStack.localPosition = DeckPos;
   var dt = new GameObject("DeckCount"); dt.transform.SetParent(_world, false);
   dt.transform.localPosition = DeckPos + new Vector3(0, .02f, -CH * .5f - .4f);
   dt.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   _deckCount = dt.AddComponent<TextMesh>(); SetupText(_deckCount, .65f, new Color(1, 1, 1, .7f));

   _camPos = _camPosTo = CamGamePos; _camLook = _camLookTo = CamGameLook; FitLens();
  }

  static Vector3 CamGamePos { get { return V(new Vector3(0, 12.5f, -7.2f), new Vector3(0, 16, -9.2f)); } }
  static Vector3 CamGameLook { get { return V(new Vector3(0, 0, -.6f), new Vector3(0, 0, -2.15f)); } }
  static Vector3 CamClosePos { get { return V(new Vector3(0, 9.2f, -5.4f), new Vector3(0, 12.6f, -6.6f)); } }
  static Vector3 CamCloseLook { get { return V(new Vector3(0, 0, -.25f), new Vector3(0, 0, -.35f)); } }

  /// <summary>たて画面では横幅に合わせて画角を決める（細長いスマホでも左右が切れない）</summary>
  void FitLens() { _cam.fieldOfView = _port ? 2 * Mathf.Atan(.232f / Mathf.Max(.3f, _cam.aspect)) * Mathf.Rad2Deg : 36; }

  // ---------- スキン ----------
  // キャラの絵が入ったプレイマット：左に自分、右に相手の、選んだキャラを出す（じぶんが「なし」なら出さない）
  readonly MeshRenderer[] _matChar = new MeshRenderer[2]; static readonly string[] MatChars = { "navy", "red", "green", "purple", "sky", "gold" };
  void MatCharacters(string me, string op)
  {
   var tex = NaakoreSkin.Now(NaakoreSkin.Kind.Mat).Tex; if (tex == "table" || me == "") me = op = "";
   for (int s = 0; s < 2; s++)
   {
    int n = System.Array.IndexOf(MatChars, s == Me ? me : op);
    if (_matChar[s] == null)
    {
     if (n < 0) continue;
     var q = Prim(PrimitiveType.Quad, "MatChar"); q.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); q.localScale = new Vector3(4.8f, 4.8f, 1); q.localPosition = new Vector3(s == Me ? -3.8f : 3.8f, .012f, 3f);
     _matChar[s] = q.GetComponent<MeshRenderer>(); _matChar[s].sharedMaterial = NaakoreArt3D.Unlit(Color.white, NaakoreModels.Tex("mat_chars")); _matChar[s].sharedMaterial.renderQueue = 2460;
    }
    _matChar[s].gameObject.SetActive(n >= 0); if (n < 0) continue;
    var m = _matChar[s].sharedMaterial; m.SetTexture("_MainTex", NaakoreModels.Tex(n < 4 ? "mat_chars" : "mat_chars2")); float u = n % 2 * .5f, v = n < 2 ? .5f : 0, hv = n < 4 ? .5f : 1;
    _matChar[s].GetComponent<MeshFilter>().mesh.uv = new[] { new Vector2(u, v), new Vector2(u + .5f, v), new Vector2(u, v + hv), new Vector2(u + .5f, v + hv) };
   }
  }

  MeshRenderer _outer; Material _tableM; Image _fanPic, _heroPic;

  /// <summary>選んでいるスキンを、出ている物ぜんぶに反映する</summary>
  void ApplySkin()
  {
   var mat = NaakoreSkin.Now(NaakoreSkin.Kind.Mat);
   _tableM.SetTexture("_MainTex", NaakoreModels.Tex(mat.Tex));
   if (_outer.sharedMaterial != null) Destroy(_outer.sharedMaterial);
   _outer.sharedMaterial = NaakoreArt3D.UnlitColor(mat.Edge); _cam.backgroundColor = mat.Edge;
   _fist[Me].GetComponent<MeshFilter>().sharedMesh = NaakoreModels.GetMesh(NaakoreSkin.FistMesh);
   foreach (var c in _world.GetComponentsInChildren<NaakoreCard3D>(true)) c.Reskin();
   MatCharacters(NaakoreSkin.Now(NaakoreSkin.Kind.Actor).Tex, NaakoreSkin.Now(NaakoreSkin.Kind.Rival).Tex);
   if (_fanPic != null) _fanPic.sprite = NaakoreModels.Pic(NaakoreSkin.Fan);
   if (_heroPic != null) _heroPic.sprite = NaakoreModels.Pic(NaakoreSkin.Fist);
  }

  /// <summary>スキンを選ぶ画面の中身。押すとすぐ変わる</summary>
  RectTransform SkinPanel()
  {
   var size = V(new Vector2(1120, 742), new Vector2(770, 1330));
   var box = Box(_title, "Skins", new Color(.04f, .09f, .22f, .98f), Vector2.zero, size, 26); box.raycastTarget = true;
   var hd = Label(box.transform, "スキン", 32, NaakoreArt.Yellow, new Vector2(0, size.y / 2 - 38), new Vector2(400, 44)); hd.font = _fontHeavy;
   float row = V(174f, 322f), top = size.y / 2 - V(66f, 78f);
   for (int r = 0; r < NaakoreSkin.Titles.Length; r++) // カード・マット・手
   {
    bool many = NaakoreSkin.Items((NaakoreSkin.Kind)r).Length > 5; int cols = many ? V(7, 5) : 3; float cell = many ? V(118f, 147f) : V(240f, 238f), pic = many ? V(84f, 112f) : V(112f, 190f), line = pic + V(48f, 52f), rowH = many ? line * ((NaakoreSkin.Items((NaakoreSkin.Kind)r).Length + cols - 1) / cols) + V(10f, 50f) : row;
    var kind = (NaakoreSkin.Kind)r; var items = NaakoreSkin.Items(kind); var frames = new Image[items.Length];
    float cy = top - rowH / 2; top -= rowH;
    Label(box.transform, NaakoreSkin.Titles[r], V(24, 28), Color.white, V(new Vector2(-440, cy), new Vector2(0, cy + (many ? rowH / 2 - 22 : 140))), new Vector2(180, 40));
    float y = cy - V(0f, 22f);
    for (int k = 0; k < items.Length; k++)
    {
     int n = k; float x = V(-300f + cell / 2, -(cols - 1) / 2f * cell) + k % cols * cell, yy = many ? cy + rowH / 2 - V(5f, 46f) - line * (k / cols + .5f) : y;
     var fr = Box(box.transform, "Item", Color.white, new Vector2(x, yy), new Vector2(cell - (many ? 8 : 14), pic + (many ? 42 : 52)), 18); fr.raycastTarget = true; frames[k] = fr;
     Img(fr.transform, "Pic", NaakoreSkin.Thumb(items[k]), Color.white, new Vector2(0, 17), Vector2.one * pic);
     Label(fr.transform, items[k].Name, many ? 17 : V(18, 21), Color.white, new Vector2(0, -pic / 2 - (many ? 2 : 6)), new Vector2(cell - 20, 32));
     var b = fr.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
     b.onClick.AddListener(() => { _sfx.Play("pick"); NaakoreSkin.Set(kind, n); Mark(frames, n); ApplySkin(); });
    }
    Mark(frames, NaakoreSkin.Index(kind));
   }
   return box.rectTransform;
  }

  /// <summary>選んでいるものを明るい枠にする</summary>
  static void Mark(Image[] f, int on)
  {
   for (int i = 0; i < f.Length; i++) f[i].color = i == on ? NaakoreArt.Hex("C9851C") : NaakoreArt.Hex("22376B");
  }

  // ---------- 画面の向きが変わったとき ----------
  void CheckOrientation()
  {
   bool p = Screen.height > Screen.width;
   if (p == _port) return;
   _port = p;
   _scaler.referenceResolution = new Vector2(W, H); _stage.sizeDelta = new Vector2(W, H);
   if (_phase == Phase.Title) { bool ch = _charaOpen; ShowTitle(); if (ch) ShowChara(); return; }
   if (_hud == null) return;
   string todo = _todo.text, op = _opStatus.text, round = _round.text, time = _timerText.text; float fill = _timerFill.fillAmount;
   Destroy(_hud.gameObject); BuildHud(); _hud.SetSiblingIndex(0);
   _todo.text = todo; _opStatus.text = op; _round.text = round; _timerText.text = time; _timerFill.fillAmount = fill;
   if (_basics[2] != null) RefreshHud();
   LayoutOpHand(.2f);
   if (_phase == Phase.Open) CamClose(); else if (_phase != Phase.Result) CamGame();
  }

  Transform Prim(PrimitiveType t, string name)
  {
   var g = GameObject.CreatePrimitive(t); g.name = name;
   var c = g.GetComponent<Collider>(); if (c != null) Destroy(c);
   g.transform.SetParent(_world, false);
   return g.transform;
  }


  void SetupText(TextMesh tm, float size, Color c)
  {
   tm.font = _font; tm.fontSize = 80; tm.characterSize = size * .045f; tm.anchor = TextAnchor.MiddleCenter;
   tm.alignment = TextAlignment.Center; tm.color = c; tm.fontStyle = FontStyle.Normal;
   var r = tm.GetComponent<MeshRenderer>(); if (_font != null) r.sharedMaterial = TextMat(_font);
   r.shadowCastingMode = ShadowCastingMode.Off;
  }

  /// <summary>3Dの文字用マテリアル（ふつうの文字は手前の物を無視して描かれるので、奥行きを見るようにする）</summary>
  public static Material TextMat(Font f)
  {
   Material m;
   if (_textMats.TryGetValue(f, out m) && m != null) return m;
   m = new Material(f.material);
   m.SetFloat("unity_GUIZTestMode", (float)CompareFunction.LessEqual);
   m.renderQueue = 3000;
   _textMats[f] = m; return m;
  }
  static readonly Dictionary<Font, Material> _textMats = new Dictionary<Font, Material>();

  NaakoreCard3D NewCard(string id, bool specialBack)
  {
   var c = NaakoreCard3D.Create(_world, id, specialBack);
   foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
   return c;
  }

  static Quaternion Up(float tilt = 0, float yaw = 0) { return Quaternion.Euler(tilt, yaw, 0); }
  static Quaternion Down(float tilt = 0, float yaw = 0) { return Quaternion.Euler(tilt, yaw, 0) * Quaternion.Euler(0, 0, 180); }

  void ClearWorldCards()
  {
   foreach (var c in _basics) if (c != null) Destroy(c.gameObject);
   for (int k = 0; k < 3; k++) _basics[k] = null;
   foreach (var c in _hand.Concat(_opHand).Concat(_discard)) if (c != null) Destroy(c.gameObject);
   _hand.Clear(); _opHand.Clear(); _discard.Clear();
   for (int s = 0; s < 2; s++) for (int k = 0; k < 2; k++) { if (_slot[s, k] != null) Destroy(_slot[s, k].gameObject); _slot[s, k] = null; }
   for (int s = 0; s < 2; s++) { _shownLife[s] = 0; _shownCharge[s] = 0; }
   _tweens.Clear();
   HideFists();
  }

  // ---------- こぶし（Blender のモデル） ----------
  static readonly Rect FistHead = new Rect(.1f, .22f, .78f, .78f);
  readonly Transform[] _fist = new Transform[2], _fistShadow = new Transform[2];
  Transform _dome; Material _domeM;

  void BuildFists()
  {
   var clay = NaakoreModels.Clay();
   for (int s = 0; s < 2; s++)
   {
    _fist[s] = NaakoreModels.Make(s == Me ? "fist_me" : "fist_op", _world, clay, "Fist").transform;
    // 腕は手前（相手は奥）からのびる。にぎった指が上に見える向き
    var dir = (FistDir(s) + Vector3.down * .34f).normalized; // ひじ側を上げて、手札の上を通す
    _fist[s].localRotation = Quaternion.LookRotation(Vector3.down - dir * Vector3.Dot(Vector3.down, dir), dir) * Quaternion.Euler(0, s == Me ? -16 : 16, 0);
    var sh = Prim(PrimitiveType.Quad, "FistShadow");
    sh.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); sh.localScale = new Vector3(2.5f, 2.9f, 1);
    var m = NaakoreArt3D.Unlit(new Color(0, .02f, .1f, .42f), NaakoreArt3D.Soft()); m.renderQueue = 2950;
    sh.GetComponent<MeshRenderer>().sharedMaterial = m; _fistShadow[s] = sh;
   }
   _domeM = NaakoreModels.Dome();
   _dome = NaakoreModels.Make("dome", _world, _domeM, "Dome").transform;
   HideFists();
  }

  static Vector3 FistDir(int seat) { return seat == Me ? Vector3.forward : Vector3.back; }

  void HideFists()
  {
   for (int s = 0; s < 2; s++) { if (_fist[s] != null) ShowFist(s, false); }
   if (_dome != null) _dome.gameObject.SetActive(false);
  }

  void ShowFist(int s, bool on) { _fist[s].gameObject.SetActive(on); _fistShadow[s].gameObject.SetActive(on); }

  void PutFist(int s, Vector3 p, float scale)
  {
   _fist[s].localPosition = p; _fist[s].localScale = Vector3.one * scale;
   _fistShadow[s].localPosition = new Vector3(p.x + .18f, .09f, p.z - .22f);
  }

  /// <summary>お互いのこぶしが真ん中でぶつかる（オープンとあいこ）</summary>
  IEnumerator BumpCo(float delay)
  {
   if (delay > 0) yield return new WaitForSecondsRealtime(delay);
   const float sc = .95f; ShowFist(Me, true); ShowFist(Op, true);
   for (float e = 0; e < .55f; e += Time.unscaledDeltaTime)
   {
    // 0〜.16 突っこむ → .27 まで押し合う → もどる
    float back = e < .16f ? Mathf.Pow(1 - e / .16f, 1.5f) * 6.5f : e < .27f ? Mathf.Sin((e - .16f) / .11f * Mathf.PI) * .12f : Mathf.Pow((e - .27f) / .28f, 2) * 7f;
    for (int s = 0; s < 2; s++) PutFist(s, new Vector3(0, 1.05f, .05f) - FistDir(s) * (.8f * sc + back), sc);
    if (e < .16f && e + Time.unscaledDeltaTime >= .16f)
    {
     _sfx.Play("hit", .5f, 1.25f); Shake(.55f);
     Shockwave(new Vector3(0, .1f, 0), new Color(1, .85f, .4f, .9f), 4.5f, .45f);
     Burst(new Vector3(0, 1.1f, 0), new Color(1, .85f, .4f), 22, 5, .28f, .4f, .3f);
    }
    yield return null;
   }
   ShowFist(Me, false); ShowFist(Op, false);
  }

  /// <summary>攻撃した側のこぶしが、相手のカードをなぐる</summary>
  IEnumerator PunchCo(int seat, Vector3 target, float stop = .35f, float delay = 0)
  {
   if (delay > 0) yield return new WaitForSecondsRealtime(delay);
   ShowFist(seat, true);
   var hit = new Vector3(target.x + .1f, .85f, target.z) - FistDir(seat) * stop;
   for (float e = 0; e < .5f; e += Time.unscaledDeltaTime)
   {
    float back = e < .1f ? (1 - e / .1f) * 6 : e < .22f ? 0 : Mathf.Pow((e - .22f) / .28f, 2) * 8f;
    PutFist(seat, hit - FistDir(seat) * back, e < .22f ? 1.05f : 1);
    yield return null;
   }
   ShowFist(seat, false);
  }

  /// <summary>バリアのドームがカードを包む</summary>
  IEnumerator DomeCo(Vector3 at)
  {
   _dome.gameObject.SetActive(true); _dome.localPosition = new Vector3(at.x, .02f, at.z);
   for (float e = 0; e < .75f; e += Time.unscaledDeltaTime)
   {
    float u = Mathf.Clamp01(e / .16f), k = EaseOutBack(u), wob = 1 + Mathf.Sin(e * 45) * .05f * Mathf.Clamp01(1 - e / .4f);
    _dome.localScale = new Vector3(1.2f * k * wob, 1.05f * k / wob, 1.2f * k * wob);
    _domeM.SetColor("_Color", new Color(.35f, .72f, 1, 1 - Mathf.Clamp01((e - .45f) / .3f)));
    yield return null;
   }
   _dome.gameObject.SetActive(false);
  }

  // ---------- カメラ ----------
  void LateUpdate()
  {
   if (_cam == null) return;
   CheckOrientation(); FitLens();
   float dt = Time.unscaledDeltaTime;
   if (_orbit >= 0)
   {
    _orbit += dt * .06f;
    _camPosTo = new Vector3(Mathf.Sin(_orbit) * 2.2f, 10.5f, -6.8f + Mathf.Cos(_orbit * 1.3f) * .8f);
    _camLookTo = new Vector3(Mathf.Sin(_orbit) * .6f, 0, .2f);
   }
   float k = 1 - Mathf.Exp(-_camSpeed * dt);
   _camPos = Vector3.Lerp(_camPos, _camPosTo, k); _camLook = Vector3.Lerp(_camLook, _camLookTo, k);
   _shake = Mathf.Max(0, _shake - dt * 2.2f);
   var jitter = _shake > 0 ? new Vector3(Mathf.PerlinNoise(Time.unscaledTime * 31, 0) - .5f, Mathf.PerlinNoise(0, Time.unscaledTime * 29) - .5f, 0) * _shake * .5f : Vector3.zero;
   // 待っているときは、少しだけゆらゆら
   var sway = new Vector3(Mathf.Sin(Time.unscaledTime * .4f) * .08f, Mathf.Sin(Time.unscaledTime * .33f) * .05f, 0);
   _cam.transform.localPosition = _camPos + jitter + sway;
   _cam.transform.LookAt(_world.TransformPoint(_camLook + jitter * .3f));
   _roll = Mathf.Lerp(_roll, 0, 1 - Mathf.Exp(-4 * dt));
   if (Mathf.Abs(_roll) > .01f) _cam.transform.Rotate(0, 0, _roll, Space.Self);
  }

  void CamGame() { _orbit = -1; _camSpeed = 2.5f; _camPosTo = CamGamePos; _camLookTo = CamGameLook; }
  void CamClose() { _camSpeed = 3.2f; _camPosTo = CamClosePos; _camLookTo = CamCloseLook; }
  void Shake(float a) { _shake = Mathf.Max(_shake, a); }
  float _roll;

  // ---------- 動き ----------
  void MoveTo(Component c, Vector3 pos, Quaternion rot, float dur, float arc = 0, float delay = 0, float scale = 1)
  {
   var t = c.transform; Coroutine co;
   if (_tweens.TryGetValue(t, out co) && co != null) StopCoroutine(co);
   _tweens[t] = StartCoroutine(Tween(t, pos, rot, dur, arc, delay, scale));
  }

  IEnumerator Tween(Transform t, Vector3 pos, Quaternion rot, float dur, float arc, float delay, float scale)
  {
   if (delay > 0) yield return new WaitForSecondsRealtime(delay);
   if (t == null) yield break;
   Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation; Vector3 s0 = t.localScale;
   for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / dur, k = 1 - Mathf.Pow(1 - u, 3);
    t.localPosition = Vector3.LerpUnclamped(p0, pos, k) + Vector3.up * Mathf.Sin(u * Mathf.PI) * arc;
    t.localRotation = Quaternion.Slerp(r0, rot, Mathf.SmoothStep(0, 1, u));
    if (scale > 0) t.localScale = Vector3.Lerp(s0, Vector3.one * scale, k);
    yield return null;
   }
   if (t == null) yield break;
   t.localPosition = pos; t.localRotation = rot; if (scale > 0) t.localScale = Vector3.one * scale;
   _tweens.Remove(t);
  }

  // ---------- ライフとチャージ（画面の左に、横に並んだ印と数字で出す） ----------
  static readonly Color EmptyIcon = new Color(.12f, .17f, .32f, .7f);
  readonly Image[][] _lifeIcons = new Image[2][], _chargeIcons = new Image[2][];
  readonly Text[] _lifeNum = new Text[2], _chargeNum = new Text[2];
  readonly RectTransform[] _panel = new RectTransform[2];

  void SetChips(int seat, bool life, int n, bool anim)
  {
   n = Mathf.Clamp(n, 0, 3);
   int old = life ? _shownLife[seat] : _shownCharge[seat];
   if (life) _shownLife[seat] = n; else _shownCharge[seat] = n;
   var icons = life ? _lifeIcons[seat] : _chargeIcons[seat];
   if (icons == null) return;
   for (int i = 0; i < 3; i++)
   {
    bool on = i < n;
    icons[i].color = on ? Color.white : EmptyIcon;
    if (anim && ((i >= old && i < n) || (i >= n && i < old))) StartCoroutine(PopIcon(icons[i].rectTransform, i < n));
   }
   var num = life ? _lifeNum[seat] : _chargeNum[seat];
   num.text = n + "<size=14><color=#9FB0D6>/3</color></size>";
   if (anim && n != old)
   {
    if (life && n < old) StartCoroutine(ShakeUi(_panel[seat]));
   }
  }

  IEnumerator PopIcon(RectTransform rt, bool gain)
  {
   for (float e = 0; e < .45f; e += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    float u = e / .45f; float s = gain ? EaseOutBack(u) : 1 + Mathf.Sin(u * Mathf.PI) * .6f;
    rt.localScale = Vector3.one * Mathf.Max(.01f, s);
    yield return null;
   }
   if (rt != null) rt.localScale = Vector3.one;
  }

  IEnumerator ShakeUi(RectTransform rt)
  {
   if (rt == null) yield break;
   var p0 = rt.anchoredPosition;
   for (float e = 0; e < .4f; e += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(e * 70) * 9 * (1 - e / .4f), 0); yield return null;
   }
   if (rt != null) rt.anchoredPosition = p0;
  }

  IEnumerator Later(float t, Action a) { yield return new WaitForSecondsRealtime(t); a(); }

  // ---------- パーティクル ----------
  /// <summary>火花：小さい光の粒を飛ばして消す（パーティクルシステムは使わない）</summary>
  void Burst(Vector3 pos, Color c, int count, float speed, float size, float life, float gravity = 0, bool ring = false)
  {
   count = Mathf.Min(count, 40);
   if (_sparkMat == null) _sparkMat = NaakoreArt3D.Unlit(Color.white, NaakoreArt3D.Soft());
   StartCoroutine(BurstCo(pos, c, count, speed, size * 1.4f, life, gravity, ring));
  }
  Material _sparkMat;

  IEnumerator BurstCo(Vector3 pos, Color c, int count, float speed, float size, float life, float gravity, bool ring)
  {
   var parts = new Transform[count]; var vel = new Vector3[count]; var rs = new MeshRenderer[count]; var mpb = new MaterialPropertyBlock();
   for (int i = 0; i < count; i++)
   {
    var q = Prim(PrimitiveType.Quad, "Spark");
    q.localPosition = pos + Vector3.up * .15f;
    float a = UnityEngine.Random.value * Mathf.PI * 2, up = ring ? UnityEngine.Random.Range(.1f, .4f) : UnityEngine.Random.Range(.3f, 1.2f);
    vel[i] = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)) * speed * UnityEngine.Random.Range(.45f, 1f);
    q.localScale = Vector3.one * size * UnityEngine.Random.Range(.5f, 1f);
    rs[i] = q.GetComponent<MeshRenderer>(); rs[i].sharedMaterial = _sparkMat;
    rs[i].shadowCastingMode = ShadowCastingMode.Off;
    parts[i] = q;
   }
   for (float e = 0; e < life; e += Time.unscaledDeltaTime)
   {
    float dt = Time.unscaledDeltaTime, u = e / life;
    for (int i = 0; i < count; i++)
    {
     if (parts[i] == null) continue;
     vel[i].y -= gravity * 9 * dt; vel[i] *= 1 - 2.2f * dt;
     parts[i].localPosition += vel[i] * dt;
     if (_cam != null) parts[i].rotation = _cam.transform.rotation;
     var col = Color.Lerp(Color.Lerp(c, Color.white, .35f), c, u); col.a = c.a * (1 - u * u);
     mpb.SetColor("_Color", col); rs[i].SetPropertyBlock(mpb);
    }
    yield return null;
   }
   foreach (var p in parts) if (p != null) Destroy(p.gameObject);
  }

  void Flash(Color c, float a = .5f) { if (_flash != null) StartCoroutine(FlashCo(c, a)); }
  IEnumerator FlashCo(Color c, float a)
  {
   for (float e = 0; e < .45f; e += Time.unscaledDeltaTime) { if (_flash == null) yield break; c.a = a * (1 - e / .45f); _flash.color = c; yield return null; }
   if (_flash != null) _flash.color = new Color(0, 0, 0, 0);
  }

  // ================= UI =================
  static Vector2 P(float x, float y) { return new Vector2(x - W / 2, H / 2 - y); }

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

  Text Label(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box, TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Normal)
  {
   var t = Node("Text", parent, pos, box).gameObject.AddComponent<Text>();
   t.font = _font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = st == FontStyle.Bold && _font != null && _font.name.StartsWith("MPLUS") ? FontStyle.Normal : st;
   t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
   t.raycastTarget = false; t.supportRichText = true; t.lineSpacing = 1.05f;
   return t;
  }

  static Text Shadowed(Text t, float d = 2)
  {
   var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .45f); s.effectDistance = new Vector2(0, -d);
   return t;
  }

  Button Btn(Transform parent, string s, Color bg, Color fg, Color shadow, Vector2 pos, Vector2 size, int fontSize, Action onClick)
  {
   var root = Node("Button", parent, pos, size);
   Box(root, "Shadow", shadow, new Vector2(0, -5), size, 14);
   var face = Box(root, "Face", bg, Vector2.zero, size, 14);
   face.raycastTarget = true;
   var b = face.gameObject.AddComponent<Button>();
   var cb = b.colors; cb.highlightedColor = new Color(1, 1, 1, .92f); cb.pressedColor = new Color(.85f, .85f, .85f, 1); cb.disabledColor = new Color(.6f, .6f, .6f, .55f); b.colors = cb;
   b.onClick.AddListener(() => { if (onClick != null) onClick(); });
   var lb = Label(face.transform, s, fontSize, fg, Vector2.zero, size); lb.font = _fontHeavy;
   return b;
  }

  void BuildCanvas()
  {
   var cgo = new GameObject("NaakoreCanvas", typeof(RectTransform));
   cgo.transform.SetParent(transform, false);
   var cv = cgo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 500;
   var sc = _scaler = cgo.AddComponent<CanvasScaler>();
   sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(W, H);
   sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
   cgo.AddComponent<GraphicRaycaster>();
   // 周りを少し暗くする（ビネット）
   var vig = Node("Vignette", cgo.transform, Vector2.zero, Vector2.zero); Stretch(vig);
   var vi = vig.gameObject.AddComponent<RawImage>(); vi.texture = Vignette(); vi.raycastTarget = false;
   _stage = Node("Stage", cgo.transform, Vector2.zero, new Vector2(W, H));
   var fl = Node("Flash", cgo.transform, Vector2.zero, Vector2.zero); Stretch(fl);
   _flash = fl.gameObject.AddComponent<Image>(); _flash.color = new Color(0, 0, 0, 0); _flash.raycastTarget = false;
  }

  static Texture2D _vig;
  static Texture2D Vignette()
  {
   if (_vig != null) return _vig;
   int n = 128; _vig = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++)
    {
     float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1; float d = Mathf.Sqrt(dx * dx * .8f + dy * dy);
     px[y * n + x] = new Color(.03f, .04f, .1f, Mathf.Clamp01((d - .75f) * 1.1f) * .75f);
    }
   _vig.SetPixels32(px); _vig.Apply(); _vig.wrapMode = TextureWrapMode.Clamp; return _vig;
  }

  RectTransform MakeScreen(string name) { return Node(name, _stage, Vector2.zero, new Vector2(W, H)); }

  void MuteButton(Transform parent, Vector2 pos)
  {
   var b = Btn(parent, _sfx.Muted ? "音 OFF" : "音 ON", new Color(.1f, .13f, .25f, .85f), NaakoreArt.Cream, new Color(0, 0, 0, .35f), pos, new Vector2(104, 44), 17, null);
   var t = b.GetComponentInChildren<Text>();
   b.onClick.AddListener(() => { _sfx.SetMuted(!_sfx.Muted); t.text = _sfx.Muted ? "音 OFF" : "音 ON"; _sfx.Play("tap"); });
  }

  void ClearUi()
  {
   if (_title != null) { Destroy(_title.gameObject); _title = null; }
   if (_hud != null) { Destroy(_hud.gameObject); _hud = null; }
   if (_layer != null) { Destroy(_layer.gameObject); _layer = null; }
   if (_chara != null) { Destroy(_chara.gameObject); _chara = null; }
   HideBig(); HideTalk();
  }

  // ================= タイトル =================
  void ShowTitle()
  {
   StopAllCoroutines(); _tweens.Clear();
   _phase = Phase.Title; _charaOpen = false;
   ClearUi(); ClearWorldCards(); _st.Hide();
   _sfx.Bgm("title"); MatCharacters(NaakoreSkin.Now(NaakoreSkin.Kind.Actor).Tex, NaakoreSkin.Now(NaakoreSkin.Kind.Rival).Tex);
   _orbit = 0; _camSpeed = 1.2f;
   // テーブルに飾りのカードを散らす
   var deco = new[] { "attack", "barrier", "charge", "revo", "reflect", "heal", "amp", "steal" };
   for (int i = 0; i < deco.Length; i++)
   {
    var c = NewCard(deco[i], false); _discard.Add(c);
    float a = i / (float)deco.Length * Mathf.PI * 2;
    var to = new Vector3(Mathf.Cos(a) * 5.2f, .02f + i * .045f, Mathf.Sin(a) * 2.9f);
    var rot = Up(0, a * Mathf.Rad2Deg + 90 + UnityEngine.Random.Range(-15, 15));
    c.transform.localPosition = to + Vector3.up * 3; c.transform.localRotation = rot;
    MoveTo(c, to, rot, .6f, 0, i * .07f);
   }
   RefreshDeck(10);

   _title = MakeScreen("Title");
   // 青の背景を少し暗く
   var veil = Img(_title, "Veil", null, new Color(.05f, .1f, .25f, V(.5f, .68f)), Vector2.zero, new Vector2(3000, 3000));
   // Blender で作ったこぶしと、特殊カード10枚の扇
   var fan = Img(_title, "Fan", NaakoreModels.Pic(NaakoreSkin.Fan), Color.white, V(P(720, 212), P(405, 330)), V(new Vector2(800, 400), new Vector2(790, 395)));
   _fanPic = fan; StartCoroutine(FanOpen(fan.rectTransform));
   var hero = Img(_title, "Hero", NaakoreModels.Pic(NaakoreSkin.Fist), Color.white, V(P(720, 236), P(405, 385)), V(312f, 370f) * Vector2.one);
   _heroPic = hero; StartCoroutine(FistRise(hero.rectTransform));
   var logo = Label(_title, "なあ、これ やろうぜ", V(78, 66), Color.white, V(P(720, 420), P(405, 620)), new Vector2(1100, 110));
   logo.font = _fontHeavy;
   // ✊は絵文字なので、ブラウザ版やスマホでも出るように、文字ではなく絵（手のマーク）で置く
   logo.text = "なあ、これ　やろうぜ";
   var fist = Box(logo.transform, "Fist", NaakoreArt.Yellow, new Vector2(V(39, 33), -2), V(68f, 58f) * Vector2.one, 16);
   Img(fist.transform, "Hands", NaakoreArt.Hands(), NaakoreArt.Navy, new Vector2(0, 1), V(58f, 49f) * Vector2.one);
   var lsh = logo.gameObject.AddComponent<Shadow>(); lsh.effectColor = new Color(0, .05f, .2f, .5f); lsh.effectDistance = new Vector2(0, -6);
   StartCoroutine(Pop(logo.rectTransform, .2f));
   var sub = Label(_title, V("バリア・溜める・攻撃を同時に出す、2人の読み合いカードゲーム", "バリア・溜める・攻撃を同時に出す\n2人の読み合いカードゲーム"), 22, NaakoreArt.Hex("C8D4F0"), V(P(720, 484), P(405, 700)), V(new Vector2(900, 36), new Vector2(560, 70)));
   StartCoroutine(Pop(sub.rectTransform, .3f));

   Label(_title, "CPU のつよさをえらんでスタート", V(19, 24), NaakoreArt.Hex("9FB0D6"), V(P(720, 530), P(405, 785)), new Vector2(600, 30));
   var lvs = new[] { CpuLevel.Weak, CpuLevel.Normal, CpuLevel.Strong, CpuLevel.Max };
   for (int k = 0; k < lvs.Length; k++)
   {
    var lv = lvs[k]; bool max = lv == CpuLevel.Max;
    var b = Btn(_title, NaakoreCpu.LevelName(lv), max ? NaakoreArt.Yellow : Color.white, NaakoreArt.Navy,
     max ? NaakoreArt.Shadow : NaakoreArt.Hex("8EA2CC"), V(P(465 + k * 170, 588), P(225 + k % 2 * 360, 865 + k / 2 * 125)), V(new Vector2(150, 64), new Vector2(330, 100)), V(25, 38), () => { _sfx.Play("decide"); StartMatch(lv); });
    StartCoroutine(Pop((RectTransform)b.transform.parent, .45f + k * .07f));
   }
   var how = Box(_title, "How", new Color(.04f, .09f, .22f, .55f), V(P(720, 742), P(405, 1277)), V(new Vector2(900, 100), new Vector2(740, 262)), 22);
   Label(how.transform,
    "<color=#F5A623>あそびかた</color>　毎ラウンド、基本カード（バリア・溜める・攻撃）1枚と、特殊カードを1枚まで同時に伏せて出す。\n" +
    "攻撃はチャージを1つ使う。溜めている最中に攻撃されるとライフ-1。バリアは2回続けて出せない。\n" +
    "ライフ3を先に0にした方の勝ち。特殊カードの効果は、" + V("ゲーム中の右の", "画面の上の") + "「効果シート」に。",
    V(15, 21), NaakoreArt.Hex("DCE4F7"), Vector2.zero, V(new Vector2(860, 96), new Vector2(690, 270)));
   string rv = NaakoreSkin.Now(NaakoreSkin.Kind.Rival).Name, my = NaakoreSkin.Now(NaakoreSkin.Kind.Actor).Tex;
   var cb = Btn(_title, "キャラをえらぶ　" + (my == "" ? "なし" : NaakoreLines.NameOf(my) + " VS " + rv), NaakoreArt.Hex("7A5BE0"), Color.white, NaakoreArt.Hex("4B2FA8"), V(P(720, 655), P(405, 1092)), V(new Vector2(490, 50), new Vector2(690, 78)), V(21, 31), () => { _sfx.Play("decide"); ShowChara(); });
   StartCoroutine(Pop((RectTransform)cb.transform.parent, .75f));
   if (OnExit != null) Btn(_title, "もどる", new Color(1, 1, 1, .16f), Color.white, new Color(0, 0, 0, .2f), P(80, 36), new Vector2(120, 46), 18, () => { _sfx.Play("tap"); Close(); });
   MuteButton(_title, V(P(1380, 36), P(745, 36)));
   System.Action openSkin = null;
   Btn(_title, "スキン", NaakoreArt.Hex("F06AA8"), Color.white, NaakoreArt.Hex("A8386F"), V(P(1255, 36), P(610, 36)), new Vector2(130, 44), 20, () => { if (openSkin == null) openSkin = Popup(SkinPanel(), _title); openSkin(); });
   Label(_title, NaakoreLines.Credit, V(13, 16), new Color(1, 1, 1, .6f), V(P(720, 801), P(405, 1425)), new Vector2(V(900, 790), 22)); // 音源の利用規約で必要な表記
   if (AutoPlay) StartCoroutine(Later(3f, () => StartMatch(CpuLevel.Normal)));
  }

  // ================= キャラをえらぶ =================
  Text _chName, _chNote; Image _chVeil;
  void ShowChara()
  {
   _charaOpen = true; _title.gameObject.SetActive(false);
   _chara = MakeScreen("Chara");
   _chVeil = Img(_chara, "Veil", null, new Color(.05f, .09f, .24f, .86f), Vector2.zero, new Vector2(3000, 3000));
   Img(_chara, "Lower", null, NaakoreArt.Hex("10193F"), V(P(1060 + 1640, 405), P(405, 822 + 1500)), new Vector2(V(2560, 3000), 3000)).enabled = _port;
   var hd = Label(_chara, "キャラをえらぶ", V(36, 42), NaakoreArt.Yellow, V(P(1060, 62), P(405, 62)), new Vector2(500, 60)); hd.font = _fontHeavy;
   _chName = Label(_chara, "", V(50, 54), Color.white, V(P(1060, 140), P(405, 872)), new Vector2(660, 70)); _chName.font = _fontHeavy;
   _chNote = Label(_chara, "", V(20, 24), NaakoreArt.Hex("C8D4F0"), V(P(1060, 188), P(405, 922)), new Vector2(700, 40));
   Btn(_chara, NaakoreVoice.Enabled ? "声 ON" : "声 OFF", new Color(.1f, .13f, .25f, .85f), NaakoreArt.Cream, new Color(0, 0, 0, .35f), V(P(80, 40), P(80, 62)), new Vector2(116, 48), 19, () =>
   {
    NaakoreVoice.Enabled = !NaakoreVoice.Enabled; _sfx.Play("tap"); foreach (var t in _chara.GetComponentsInChildren<Text>()) if (t.text.StartsWith("声 ")) t.text = NaakoreVoice.Enabled ? "声 ON" : "声 OFF";
   });
   for (int r = 0; r < 2; r++)
   {
    var kind = r == 0 ? NaakoreSkin.Kind.Actor : NaakoreSkin.Kind.Rival; var items = NaakoreSkin.Items(kind); var fr = new Image[items.Length];
    float cy = V(262f + r * 218, 966f + r * 188);
    Label(_chara, r == 0 ? "じぶん" : "あいて", 24, Color.white, V(P(1060, cy - 18), P(405, cy)), new Vector2(200, 32));
    for (int k = 0; k < items.Length; k++)
    {
     int n = k; var it = items[k]; float x = (k - (items.Length - 1) / 2f) * V(98f, 114f);
     var b = Box(_chara, "Chr", Color.white, V(P(1060 + x, cy + 82), P(405 + x, cy + 92)), V(new Vector2(92, 128), new Vector2(108, 142)), 16); b.raycastTarget = true; fr[k] = b;
     Img(b.transform, "Pic", NaakoreSkin.Thumb(it), Color.white, new Vector2(0, 14), Vector2.one * V(84, 98));
     Label(b.transform, it.Name, V(17, 19), Color.white, new Vector2(0, V(-47, -54)), new Vector2(120, 28));
     var bt = b.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None;
     bt.onClick.AddListener(() => { _sfx.Play("pick"); NaakoreSkin.Set(kind, n); Mark(fr, n); if (it.Tex != "" || kind == NaakoreSkin.Kind.Actor) PreviewChara(it.Tex, true); });
    }
    Mark(fr, NaakoreSkin.Index(kind));
   }
   Btn(_chara, "これで決まり", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, V(P(1060, 728), P(405, 1385)), V(new Vector2(300, 72), new Vector2(420, 78)), V(28, 32), () => { _sfx.Play("decide"); ShowTitle(); });
   PreviewChara(NaakoreSkin.Now(NaakoreSkin.Kind.Actor).Tex, true);
  }

  static readonly Dictionary<string, string> CharaNote = new Dictionary<string, string> { { "navy", "いつも冷静。口数は少ない" }, { "red", "負けずぎらい。まっすぐ攻める" }, { "green", "のんびり明るい。遊ぶのが大好き" }, { "purple", "余裕たっぷり。読み合いの達人" }, { "sky", "まじめな努力家。絶対に負けたくない" }, { "gold", "ノリのいい姉御肌。勝負が大好き" } };
  void PreviewChara(string id, bool talk)
  {
   HideTalk(); _st.Preview(id); _chVeil.enabled = id == ""; _chName.text = NaakoreLines.NameOf(id); _chName.color = Color.white;
   string note; _chNote.text = CharaNote.TryGetValue(id, out note) ? note + "　<color=#8FA2CC>声：" + NaakoreLines.CastOf(id) + "</color>" : ""; if (id == "") return;
   if (talk) { _st.Pose(new[] { "win", "charge", "barrier", "attack" }[UnityEngine.Random.Range(0, 4)]); Talk(0, id, "hello"); }
  }

  // ================= セリフ =================
  readonly RectTransform[] _talk = new RectTransform[2]; readonly float[] _talkEnd = new float[2]; int _talkNo;

  /// <summary>対戦中のセリフ（立体キャラが出ているときだけ）</summary>
  void Say(int seat, string key, float delay = 0)
  {
   if (!_st.On) return; int no = _talkNo;
   if (delay <= 0) Talk(seat, _st.Id(seat), key); else StartCoroutine(Later(delay, () => { if (_st.On && no == _talkNo) Talk(seat, _st.Id(seat), key); }));
  }

  /// <summary>ふきだしを出してしゃべる。長さ（秒）を返す</summary>
  float Talk(int seat, string id, string key)
  {
   key = NaakoreLines.Pick(key); string s = NaakoreLines.Of(id, key); if (s == "") return 0;
   _voice.Muted = _sfx.Muted; float len = Mathf.Max(.7f, _voice.Say(seat, id, NaakoreLines.ClipOf(id, key), s));
   if (_talk[seat] != null) Destroy(_talk[seat].gameObject);
   int fs = V(21, 25); float w = Mathf.Clamp(s.Length * fs + 44, 150, V(300f, 372f)); int rows = Mathf.CeilToInt(s.Length * fs / (w - 40)); float h = rows * fs * 1.45f + 30;
   Vector2 p; bool up = true; // しっぽの向き（上に顔があるか、下に顔があるか）
   if (_chara != null) { w = Mathf.Min(s.Length * fs + 44, 560); h = fs * 1.45f + 30; p = V(P(360, 762), P(405, 800)); }
   else { up = false; p = _st.Head(seat) + new Vector2(0, V(56, 62)); if (_phase == Phase.Result) { up = true; p = new Vector2(p.x, V(-335, -H / 2 + 70)); } float lim = W / 2 - w / 2 - 14; p.x = Mathf.Clamp(p.x, -lim, lim); }
   var col = NaakoreSkin.ColorOf(id); var root = Node("Talk", _stage, p, new Vector2(w, h)); _talk[seat] = root;
   var tail = Img(root, "Tail", null, Color.white, new Vector2(0, (h / 2 - 2) * (up ? 1 : -1)), new Vector2(24, 24)); tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
   Box(root, "Edge", col, Vector2.zero, new Vector2(w + 8, h + 8), 22); tail.color = col;
   Box(root, "Body", Color.white, Vector2.zero, new Vector2(w, h), 19);
   Label(root, s, fs, NaakoreArt.Navy, new Vector2(0, -3), new Vector2(w - 26, h));
   var tag = Box(root, "Tag", col, new Vector2(-w / 2 + 48, h / 2 + 4), new Vector2(84, 28), 12); Label(tag.transform, NaakoreLines.NameOf(id), 18, Color.white, Vector2.zero, new Vector2(84, 28));
   StartCoroutine(Pop(root, 0)); _talkEnd[seat] = Time.unscaledTime + Mathf.Max(len + .5f, 1.3f) + (_chara != null || _phase == Phase.Result ? 2.5f : 0);
   return len;
  }

  void HideTalk() { _talkNo++; if (_voice != null) _voice.Stop(); for (int s = 0; s < 2; s++) { if (_talk[s] != null) Destroy(_talk[s].gameObject); _talk[s] = null; } }

  void TalkStep()
  {
   _voice.Muted = _sfx.Muted;
   for (int s = 0; s < 2; s++)
   {
    _st.Mouth(s, _voice.Mouth(s));
    if (_talk[s] != null && Time.unscaledTime > _talkEnd[s]) { Destroy(_talk[s].gameObject); _talk[s] = null; }
   }
  }

  // ================= 試合 =================
  void StartMatch(CpuLevel lv)
  {
   StopAllCoroutines(); _tweens.Clear();
   _lv = lv;
   ClearUi(); ClearWorldCards(); _st.Hide();
   _m = new NaakoreMatch(PlayerName, "CPU（" + NaakoreCpu.LevelName(lv) + "）");
   _m.P[Op].IsCpu = true; _m.P[Op].Level = lv;
   _sfx.Bgm("battle");
   CamGame();
   CastActors(); MatCharacters(_st.Ready ? _st.Id(Me) : "", _st.Ready ? _st.Id(Op) : "");
   _log.Clear();
   BuildHud();
   StartCoroutine(Deal());
  }

  /// <summary>スキンで選んだ立体キャラと、相手のキャラ（ほかの人からくじ引き）を用意する</summary>
  void CastActors()
  {
   string me = NaakoreSkin.Now(NaakoreSkin.Kind.Actor).Tex; if (me == "") { _st.Clear(); return; }
   string op = NaakoreSkin.Now(NaakoreSkin.Kind.Rival).Tex; if (op != "") { _st.Cast(me, op); return; }
   var rest = NaakoreSkin.Items(NaakoreSkin.Kind.Actor).Select(x => x.Tex).Where(x => x != "" && x != me).ToArray();
   _st.Cast(me, rest[UnityEngine.Random.Range(0, rest.Length)]);
  }

  /// <summary>試合の前に、2人があいさつする（タップで飛ばせる）</summary>
  IEnumerator Intro()
  {
   _st.Show(); _clicked = false; _decide.transform.parent.gameObject.SetActive(false);
   var hit = Img(_hud, "IntroSkip", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(3000, 3000)); hit.raycastTarget = true;
   var b = hit.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => _clicked = true);
   for (int s = 0; s < 2 && !_clicked; s++)
   {
    yield return new WaitForSecondsRealtime(.2f);
    _st.Do(s, "charge"); float t = Talk(s, _st.Id(s), "start") + .25f;
    for (float e = 0; e < t && !_clicked; e += Time.unscaledDeltaTime) yield return null;
   }
   if (hit != null) Destroy(hit.gameObject);
   _st.Leave(); HideTalk(); yield return new WaitForSecondsRealtime(.2f);
  }

  /// <summary>立体キャラが出てきて、出した基本カードの構えをとる</summary>
  void ActorsIn(RoundResult R)
  {
   _st.Show();
   for (int s = 0; s < 2; s++)
   {
    if (R.Plays[s].Basic == "barrier") _st.Guard(s);
    else if (R.Plays[s].Basic == "charge") { _st.Do(s, "charge"); _st.Aura(s, NaakoreArt.Yellow); }
   }
   // 攻撃する人は、なぐるときにしゃべる。2人ともしゃべるときは、順番に
   bool atk = R.Plays[0].Basic == "attack" || R.Plays[1].Basic == "attack";
   if (!atk) for (int s = 0; s < 2; s++) Say(s, R.Plays[s].Basic, s * 1.05f);
  }

  IEnumerator Deal()
  {
   _phase = Phase.Swap; // 配っている間は触れない
   RefreshDeck(_m.Deck.Count + 4);
   for (int s = 0; s < 2; s++) { SetChips(s, false, 0, false); SetChips(s, true, 3, true); _sfx.Play("chip", .6f, 1.1f); yield return new WaitForSecondsRealtime(.15f); }
   if (_st.Ready) yield return Intro();
   for (int k = 0; k < 3; k++)
   {
    int kk = k;
    var c = NewCard(NaakoreCards.Basics[k], false);
    c.transform.localPosition = new Vector3(-7, 2, -6); c.transform.localRotation = Up(-50);
    c.Clicked = x => ClickBasic(kk); c.Entered = x => { if (Choosing) _sfx.Play("hover", .45f); HoverCard(); }; c.Exited = x => HoverCard();
    _basics[k] = c;
    MoveTo(c, BasicHandPos(k), Up(-25), .5f, .6f, k * .08f, HandScale);
    StartCoroutine(Later(k * .08f, () => _sfx.Play("whoosh", .5f)));
   }
   yield return new WaitForSecondsRealtime(.3f);
   yield return DrawUp();
   NextRound();
  }

  static Vector3 BasicHandPos(int k) { return V(new Vector3(-3.2f + k * 1.32f, .9f, -3.9f), new Vector3((k - 1) * 1.72f, .9f, -4.55f)); }
  static Vector3 HandPos(int i) { return V(new Vector3(1.15f + i * 1.32f, .9f, -3.9f), new Vector3((i - 1) * 1.72f, .9f, -7f)); }
  static Vector3 OpHandPos(int i, int n) { return new Vector3((i - (n - 1) / 2f) * 1.0f, .35f, V(3.55f, 3.35f)); }
  /// <summary>手札の大きさ（たて画面では大きくして、指で押しやすく）</summary>
  static float HandScale { get { return V(1f, 1.32f); } }

  void RefreshDeck(int n)
  {
   foreach (Transform c in _deckStack) Destroy(c.gameObject);
   int show = Mathf.Clamp((n + 2) / 3, n > 0 ? 1 : 0, 10);
   for (int i = 0; i < show; i++)
   {
    var c = NewCard(null, true); c.GetComponent<Collider>().enabled = false;
    c.transform.SetParent(_deckStack, false);
    c.transform.localPosition = new Vector3((i % 3 - 1) * .01f, .016f + i * .032f, 0); c.transform.localRotation = Down(0, (i % 2) * 1.5f);
   }
   _deckShown = show;
   if (_deckCount != null) _deckCount.text = n > 0 ? n.ToString() : "";
  }
  int _deckShown;

  Vector3 DeckTop() { return DeckPos + new Vector3(0, .05f + _deckShown * .032f, 0); }

  /// <summary>手札が2枚になるまで山札から配る（見た目）</summary>
  IEnumerator DrawUp()
  {
   var me = _m.P[Me]; var op = _m.P[Op];
   while (_hand.Count < me.Hand.Count)
   {
    var c = NewCard(me.Hand[_hand.Count], true);
    c.transform.localPosition = DeckTop(); c.transform.localRotation = Down();
    HookSpecial(c);
    _hand.Add(c); LayoutHand(.45f);
    _sfx.Play("deal", .8f);
    yield return new WaitForSecondsRealtime(.16f);
   }
   while (_opHand.Count < op.Hand.Count)
   {
    var c = NewCard(null, true); c.GetComponent<Collider>().enabled = false;
    c.transform.localPosition = DeckTop(); c.transform.localRotation = Down();
    _opHand.Add(c); LayoutOpHand(.45f);
    _sfx.Play("deal", .6f, 1.1f);
    yield return new WaitForSecondsRealtime(.12f);
   }
   RefreshDeck(_m.Deck.Count);
   yield return new WaitForSecondsRealtime(.35f);
  }

  void HookSpecial(NaakoreCard3D c)
  {
   c.Clicked = x => { int i = _hand.IndexOf(x); if (i >= 0) ClickSpecial(i); };
   c.Entered = x => { if (Choosing) _sfx.Play("hover", .45f); HoverCard(); }; c.Exited = x => HoverCard();
  }

  bool Choosing { get { return _phase == Phase.Choose && _m != null && _m.P[Me].Pick == null; } }

  void LayoutHand(float dur)
  {
   bool choosing = Choosing;
   for (int i = 0; i < _hand.Count; i++)
   {
    var c = _hand[i]; bool sel = choosing && _selSp == i; bool hov = choosing && c.Hover;
    var p = HandPos(i) + Lift(sel ? .55f : hov ? .25f : 0);
    MoveTo(c, p, Up(-25), dur, 0, 0, HandScale * (sel || hov ? 1.06f : 1));
    c.SetGlow(sel, new Color(1, .82f, .25f, .95f));
   }
  }

  void LayoutOpHand(float dur)
  {
   for (int i = 0; i < _opHand.Count; i++) MoveTo(_opHand[i], OpHandPos(i, _opHand.Count), Down(18, (i - .5f) * -6), dur, .4f, 0, V(1f, .85f));
  }

  static Vector3 Lift(float a) { return new Vector3(0, .6f, .8f) * a; } // 手札の傾きに合わせて持ち上げる

  void HoverCard()
  {
   if (!Choosing) return;
   LayoutBasics(.15f); LayoutHand(.15f);
  }

  void LayoutBasics(float dur)
  {
   var me = _m.P[Me]; bool choosing = Choosing;
   for (int k = 0; k < 3; k++)
   {
    var c = _basics[k]; if (c == null) continue;
    var b = NaakoreCards.Basics[k];
    bool ok = NaakoreMatch.BasicWhy(me, b) == "";
    bool sel = choosing && _selBasic == b; bool hov = choosing && c.Hover && ok;
    c.SetDim(ok || !choosing ? 0 : .8f);
    c.SetGlow(sel, new Color(1, .82f, .25f, .95f));
    MoveTo(c, BasicHandPos(k) + Lift(sel ? .55f : hov ? .25f : ok ? 0 : -.15f), Up(-25), dur, 0, 0, HandScale * (sel || hov ? 1.06f : 1));
   }
  }

  // ================= HUD =================
  // 前のラウンドまでに、お互い何を出したかの記録（新しい順）
  readonly List<string> _log = new List<string>();
  Text _logText;

  void BuildHud()
  {
   _hud = MakeScreen("Hud");
   // 細長いスマホでは、上の表示を画面の上へ、下の説明を下へ寄せる（カメラの切り欠きの分は空ける）
   float ex = _port ? Mathf.Clamp((810f / Mathf.Max(.3f, _cam.aspect) - 1440) / 2 - 60, 0, 90) : 0;
   for (int s = 0; s < 2; s++) BuildPanel(s, s == Me ? V(P(190, 470), P(205, 146 - ex)) : V(P(190, 100), P(605, 146 - ex)));
   var lg = Box(_hud, "Log", new Color(.04f, .09f, .22f, V(.6f, .96f)), V(P(190, 285), P(405, 620)), V(new Vector2(345, 222), new Vector2(740, 480)), 18).rectTransform;
   var lh = Label(lg, "これまでの手", V(15, 28), NaakoreArt.Yellow, new Vector2(0, V(94, 206)), new Vector2(320, 40)); lh.font = _fontHeavy;
   _logText = Label(lg, "", V(13, 26), Color.white, new Vector2(0, V(-14, -24)), V(new Vector2(325, 188), new Vector2(690, 400)), TextAnchor.UpperLeft);
   _logText.supportRichText = true; _logText.lineSpacing = .98f;
   RefreshLog();
   float by = 38 - ex; // 上の段
   _opStatus = Shadowed(Label(_hud, "", 19, Color.white, V(P(600, 105), P(650, 246 - ex)), new Vector2(360, 30)));
   var band = Box(_hud, "Band", new Color(.04f, .09f, .22f, .7f), V(P(560, 38), P(118, by)), V(new Vector2(240, 50), new Vector2(196, 50)), 25);
   _round = Label(band.transform, "", V(24, 22), Color.white, Vector2.zero, new Vector2(230, 50));
   _round.font = _fontHeavy;
   var tp = V(P(730, 38), P(256, by));
   Img(_hud, "TimerBg", NaakoreArt.Circle(), new Color(.04f, .09f, .22f, .8f), tp, new Vector2(62, 62));
   _timerFill = Img(_hud, "TimerFill", NaakoreArt.Circle(), NaakoreArt.Yellow, tp, new Vector2(54, 54));
   _timerFill.type = Image.Type.Filled; _timerFill.fillMethod = Image.FillMethod.Radial360; _timerFill.fillOrigin = (int)Image.Origin360.Top; _timerFill.fillClockwise = false;
   Img(_hud, "TimerIn", NaakoreArt.Circle(), NaakoreArt.Hex("10234A"), tp, new Vector2(42, 42));
   _timerText = Label(_hud, "30", 19, NaakoreArt.Cream, tp, new Vector2(60, 40));
   _todo = Shadowed(Label(_hud, "", V(21, 25), Color.white, V(P(600, 548), P(405, 1400)), new Vector2(760, 34)), 2.5f);
   _desc = Shadowed(Label(_hud, "", V(17, 21), NaakoreArt.Hex("E6ECFA"), V(P(600, 510), P(405, 1392 + ex)), V(new Vector2(760, 56), new Vector2(780, 100))));
   _decide = Btn(_hud, "決定", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, V(P(1100, 478), P(662, 1210)), V(new Vector2(170, 66), new Vector2(210, 150)), V(30, 48), Decide);
   MuteButton(_hud, V(P(1000, 38), P(612, by)));
   Btn(_hud, "やめる", new Color(1, 1, 1, .16f), Color.white, new Color(0, 0, 0, .2f), V(P(895, 38), P(726, by)), new Vector2(96, 44), 17, () => { _sfx.Play("tap"); ShowTitle(); });
   // 大きい効果シート：たて画面はボタンで、よこ画面は右の小さいシートを押すと開く
   var openSheet = Popup(BigSheet());
   if (_port)
   {
    Btn(_hud, "効果シート", NaakoreArt.Cream, NaakoreArt.Navy, new Color(0, 0, 0, .3f), P(372, by), new Vector2(136, 44), 18, openSheet);
    Btn(_hud, "記録", NaakoreArt.Cream, NaakoreArt.Navy, new Color(0, 0, 0, .3f), P(498, by), new Vector2(92, 44), 18, Popup(lg));
   }
   else
   {
    BuildSheet();
    var im = _sheet.GetComponent<Image>(); im.raycastTarget = true;
    var sb = _sheet.gameObject.AddComponent<Button>(); sb.transition = Selectable.Transition.None; sb.onClick.AddListener(() => openSheet());
   }
  }

  /// <summary>中身を画面のまん中に開く表示にして、開く動きを返す。どこかを押すと閉じる</summary>
  System.Action Popup(RectTransform content, Transform parent = null)
  {
   var back = Img(parent ?? _hud, "Popup", null, new Color(0, .02f, .08f, .6f), Vector2.zero, new Vector2(3000, 3000)); back.raycastTarget = true;
   content.SetParent(back.transform, false); content.anchoredPosition = Vector2.zero;
   var b = back.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
   b.onClick.AddListener(() => { _sfx.Play("tap"); back.gameObject.SetActive(false); });
   back.gameObject.SetActive(false);
   return () => { _sfx.Play("tap"); back.transform.SetAsLastSibling(); back.gameObject.SetActive(true); };
  }

  /// <summary>スマホでも読める大きさの効果シート（たて：1列、よこ：2列）</summary>
  RectTransform BigSheet()
  {
   var ids = NaakoreCards.Order;
   int cols = V(2, 1), rows = (ids.Count + cols - 1) / cols; float cw = V(620f, 750f), rh = V(98f, 94f), h = rows * rh + 90;
   var box = Box(_hud, "BigSheet", new Color(.04f, .09f, .22f, .98f), Vector2.zero, new Vector2(cw * cols + 20, h), 26).rectTransform;
   var hd = Label(box, "効果シート", 28, NaakoreArt.Yellow, new Vector2(0, h / 2 - 34), new Vector2(400, 40)); hd.font = _fontHeavy;
   for (int k = 0; k < ids.Count; k++)
   {
    var d = NaakoreCards.All[ids[k]];
    float x = (k / rows - (cols - 1) / 2f) * cw, y = h / 2 - 68 - rh / 2 - k % rows * rh, w = cw - 105;
    var mini = Box(box, "Mini", NaakoreArt.Bg(d.Color), new Vector2(x - cw / 2 + 50, y), new Vector2(58, 80), 9);
    Img(mini.transform, "Icon", NaakoreArt.Icon(d.Id), NaakoreArt.Fg(d.Color), Vector2.zero, new Vector2(46, 46));
    string cond = string.IsNullOrEmpty(d.Cond) ? "" : "<color=#8FA2CC>［" + d.Cond + "］</color>";
    Label(box, "<color=#FFFFFF>" + d.Name + "</color> " + cond, 26, Color.white, new Vector2(x + 43, y + 24), new Vector2(w, 36), TextAnchor.MiddleLeft);
    Label(box, d.Effect, 20, NaakoreArt.Hex("C8D4F0"), new Vector2(x + 43, y - 20), new Vector2(w, 54), TextAnchor.UpperLeft);
   }
   return box;
  }

  static string PlayName(Play p)
  {
   if (p == null) return "-";
   string t = NaakoreCards.NameOf(p.Basic);
   if (!string.IsNullOrEmpty(p.Special)) t += "＋" + NaakoreCards.NameOf(p.Special);
   return t;
  }

  void AddLog(int round, RoundResult R)
  {
   string big = BigText(R);
   string line = "<color=#FFC83D><b>R" + round + "</b></color>  <color=#9FB0D6>" + big + "</color>\n"
    + "  <color=#C9D4EE>" + _m.P[Op].Name + "</color>  " + PlayName(R.Plays[Op]) + "\n"
    + "  <color=#FFC83D>" + _m.P[Me].Name + "</color>  " + PlayName(R.Plays[Me]);
   _log.Insert(0, line);
   while (_log.Count > 3) _log.RemoveAt(_log.Count - 1);
   RefreshLog();
  }

  void RefreshLog()
  {
   if (_logText == null) return;
   _logText.text = _log.Count == 0 ? "<color=#9FB0D6>まだありません</color>" : string.Join("\n", _log.ToArray());
  }

  void BuildPanel(int s, Vector2 pos)
  {
   var panel = Box(_hud, "Player", new Color(.04f, .09f, .22f, .72f), pos, new Vector2(300, 118), 22).rectTransform;
   _panel[s] = panel; panel.localScale = Vector3.one * V(1.15f, 1.24f);
   // 顔の丸
   var av = Img(panel, "Avatar", NaakoreArt.Circle(), s == Me ? NaakoreArt.Hex("3B6BC4") : NaakoreArt.Hex("B4473A"), new Vector2(-108, 12), new Vector2(66, 66));
   // 立体キャラを使っているときは、選んだキャラの顔
   if (_st.Ready) { av.color = Color.clear; Img(av.transform, "Face", NaakoreSkin.Thumb(NaakoreSkin.ActorOf(_st.Id(s))), Color.white, new Vector2(0, 6), new Vector2(82, 82)); }
   else Img(av.transform, "Fist", NaakoreModels.Pic(s == Me ? NaakoreSkin.Fist : "fist_op", FistHead), Color.white, new Vector2(0, 5), new Vector2(66, 66));
   var nm = Label(panel, _m.P[s].Name, 17, Color.white, new Vector2(-100, -36), new Vector2(92, 24));
   nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 10; nm.resizeTextMaxSize = 17; nm.horizontalOverflow = HorizontalWrapMode.Wrap;
   // ライフ（ハート）とチャージ（丸）を横に3つずつ。空いているところも薄く出す
   _lifeIcons[s] = new Image[3]; _chargeIcons[s] = new Image[3];
   Label(panel, "ライフ", 14, NaakoreArt.Hex("9FB0D6"), new Vector2(-25, 22), new Vector2(70, 22), TextAnchor.MiddleLeft);
   Label(panel, "チャージ", 14, NaakoreArt.Hex("9FB0D6"), new Vector2(-25, -24), new Vector2(70, 22), TextAnchor.MiddleLeft);
   for (int i = 0; i < 3; i++)
   {
    _lifeIcons[s][i] = Img(panel, "Heart", NaakoreModels.Pic("heart"), EmptyIcon, new Vector2(38 + i * 30, 22), new Vector2(33, 33));
    _chargeIcons[s][i] = Img(panel, "Pip", NaakoreModels.Pic("charge"), EmptyIcon, new Vector2(38 + i * 30, -24), new Vector2(29, 29));
   }
   _lifeNum[s] = Label(panel, "", 22, Color.white, new Vector2(124, 22), new Vector2(50, 28)); _lifeNum[s].font = _fontHeavy;
   _chargeNum[s] = Label(panel, "", 22, Color.white, new Vector2(124, -24), new Vector2(50, 28)); _chargeNum[s].font = _fontHeavy;
   SetChips(s, true, _shownLife[s], false); SetChips(s, false, _shownCharge[s], false);
  }

  void BuildSheet()
  {
   _sheet = Box(_hud, "Sheet", new Color(.04f, .09f, .22f, .78f), P(1322, 405), new Vector2(220, 790), 18).rectTransform;
   var hd = Label(_sheet, "効果シート（タップで拡大）", 14, NaakoreArt.Yellow, new Vector2(0, 376), new Vector2(200, 24)); hd.font = _fontHeavy;
   var ids = NaakoreCards.Order; float top = 346, step = 752f / ids.Count;
   for (int k = 0; k < ids.Count; k++)
   {
    var d = NaakoreCards.All[ids[k]]; float y = top - k * step;
    var mini = Box(_sheet, "Mini", NaakoreArt.Bg(d.Color), new Vector2(-86, y - 6), new Vector2(30, 42), 5);
    Img(mini.transform, "Icon", NaakoreArt.Icon(d.Id), NaakoreArt.Fg(d.Color), Vector2.zero, new Vector2(23, 23));
    string cond = string.IsNullOrEmpty(d.Cond) ? "" : "<color=#8FA2CC>［" + d.Cond + "］</color>";
    Label(_sheet, "<color=#FFFFFF>" + d.Name + "</color> " + cond, 13, Color.white, new Vector2(18, y + 8), new Vector2(170, 20), TextAnchor.MiddleLeft);
    Label(_sheet, d.Effect, 10, NaakoreArt.Hex("C8D4F0"), new Vector2(18, y - 14), new Vector2(170, 30), TextAnchor.UpperLeft);
   }
  }

  // ================= ラウンド =================
  void NextRound()
  {
   _m.StartRound();
   if (DebugFx && _m.P[Me].Hand.Count > 0)
   {
    var me = _m.P[Me]; me.Charge = 3; SetChips(Me, false, 3, false);
    me.Hand[0] = new[] { "pierce", "amp", "revo" }[_m.Round % 3];
    if (_hand.Count > 0) _hand[0].SetFace(me.Hand[0]);
   }
   _phase = Phase.Choose;
   _selBasic = null; _selSp = -1;
   _timeLeft = RoundSeconds; _lastTick = -1;
   _round.text = "ROUND " + _m.Round;
   StartCoroutine(Pop(_round.rectTransform, 0));
   _sfx.Play("round", .8f);
   _todo.text = "カードをえらんで「決定」";
   _opStatus.text = "考え中…";
   CamGame();
   RefreshHud();
   StartCoroutine(CpuThink());
  }

  void Update()
  {
   TalkStep();
   if (_phase != Phase.Choose || _m == null || _timerFill == null) return;
   if (_m.P[Me].Pick == null)
   {
    if (AutoPlay && _timeLeft < RoundSeconds - 4f)
    {
     var pk = NaakoreCpu.Choose(_m, Me, CpuLevel.Normal);
     _selBasic = pk.Basic; _selSp = pk.SpecialIndex;
     if (DebugFx) { _selBasic = "attack"; _selSp = 0; }
     Decide(); return;
    }
    _timeLeft -= Time.unscaledDeltaTime;
    int sec = Mathf.CeilToInt(Mathf.Max(0, _timeLeft));
    _timerText.text = sec.ToString();
    _timerFill.fillAmount = Mathf.Clamp01(_timeLeft / RoundSeconds);
    _timerFill.color = sec <= 5 ? NaakoreArt.Red : NaakoreArt.Yellow;
    if (sec <= 5 && sec != _lastTick && sec > 0) { _lastTick = sec; _sfx.Play("tick"); }
    if (_timeLeft <= 0)
    {
     string why;
     _m.TrySubmit(Me, "charge", -1, out why);
     _selBasic = "charge"; _selSp = -1;
     _todo.text = "時間切れ！ 溜めるを出した";
     _sfx.Play("timeout", .8f);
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
   _sfx.Play("cpu_decide", .8f);
   // 伏せたカードは1枚だけ見せる（何枚出したかはオープンまで分からない）
   var c = NewCard(null, false); c.GetComponent<Collider>().enabled = false;
   c.transform.localPosition = new Vector3(0, 1.2f, 5.2f); c.transform.localRotation = Down(30);
   _slot[Op, 0] = c;
   MoveTo(c, SlotPos(Op, 0) + Vector3.up * .02f, Down(0, UnityEngine.Random.Range(-4f, 4f)), .45f, .9f);
   _sfx.Play("whoosh", .6f);
   StartCoroutine(Later(.42f, () => { _sfx.Play("place", .8f); Burst(SlotPos(Op, 0), new Color(1, 1, 1, .5f), 10, 1.2f, .25f, .35f, 0, true); }));
   TryOpen();
  }

  void ClickBasic(int k)
  {
   if (!Choosing) return;
   var b = NaakoreCards.Basics[k];
   var why = NaakoreMatch.BasicWhy(_m.P[Me], b);
   if (why != "") { _todo.text = why; _sfx.Play("deny"); StartCoroutine(Wiggle(_basics[k].transform)); return; }
   _selBasic = _selBasic == b ? null : b;
   if (_selBasic != null && _selSp >= 0 && NaakoreMatch.SpecialWhy(_m.P[Me], _selBasic, _m.P[Me].Hand[_selSp]) != "") _selSp = -1;
   _sfx.Play("pick");
   _todo.text = "";
   RefreshHud();
  }

  void ClickSpecial(int k)
  {
   if (!Choosing) return;
   if (_selSp == k) { _selSp = -1; _sfx.Play("tap"); RefreshHud(); return; }
   var p = _m.P[Me]; var sp = p.Hand[k];
   if (_selBasic != null)
   {
    var why = NaakoreMatch.SpecialWhy(p, _selBasic, sp);
    if (why != "") { _todo.text = why; _sfx.Play("deny"); StartCoroutine(Wiggle(_hand[k].transform)); return; }
   }
   _selSp = k; _sfx.Play("pick"); _todo.text = ""; RefreshHud();
  }

  void Decide()
  {
   if (!Choosing) return;
   if (_selBasic == null) { _todo.text = "基本カードを1枚えらんでね"; _sfx.Play("deny"); return; }
   string why;
   if (!_m.TrySubmit(Me, _selBasic, _selSp, out why)) { _todo.text = why; _sfx.Play("deny"); return; }
   _sfx.Play("decide");
   _todo.text = "相手を待っています…";
   AfterMySubmit();
  }

  void AfterMySubmit()
  {
   var pk = _m.P[Me].Pick;
   // 基本カードは手元に残して、同じカードを場に伏せる
   int bi = Array.IndexOf(NaakoreCards.Basics, pk.Basic);
   var c1 = NewCard(pk.Basic, false); c1.GetComponent<Collider>().enabled = false;
   c1.transform.localPosition = _basics[bi].transform.localPosition; c1.transform.localRotation = _basics[bi].transform.localRotation; c1.transform.localScale = _basics[bi].transform.localScale;
   _slot[Me, 0] = c1;
   MoveTo(c1, SlotPos(Me, 0) + Vector3.up * .02f, Down(0, UnityEngine.Random.Range(-4f, 4f)), .5f, 1f);
   if (pk.SpecialIndex >= 0)
   {
    var c2 = _hand[pk.SpecialIndex]; _hand.RemoveAt(pk.SpecialIndex);
    c2.GetComponent<Collider>().enabled = false; c2.SetGlow(false, Color.clear);
    _slot[Me, 1] = c2;
    MoveTo(c2, SlotPos(Me, 1) + Vector3.up * .02f, Down(0, UnityEngine.Random.Range(-4f, 4f)), .5f, 1f, .08f, 1);
   }
   _sfx.Play("whoosh", .7f);
   StartCoroutine(Later(.48f, () => _sfx.Play("place", .9f)));
   RefreshHud();
   TryOpen();
  }

  void TryOpen()
  {
   if (_phase == Phase.Choose && _m.BothPicked) { _phase = Phase.Open; StartCoroutine(OpenSeq()); }
  }

  void RefreshHud()
  {
   var me = _m.P[Me]; bool choosing = Choosing;
   LayoutBasics(.2f); LayoutHand(.2f);
   string d1 = choosing && _selBasic != null ? "<b>" + NaakoreCards.NameOf(_selBasic) + "</b>：" + NaakoreCards.All[_selBasic].Effect : "";
   string d2 = choosing && _selSp >= 0 && _selSp < me.Hand.Count ? "<b>" + NaakoreCards.NameOf(me.Hand[_selSp]) + "</b>：" + NaakoreCards.All[me.Hand[_selSp]].Desc : "";
   _desc.text = d1 + (d1 != "" && d2 != "" ? "\n" : "") + d2;
   _decide.interactable = choosing && _selBasic != null;
   _decide.transform.parent.gameObject.SetActive(choosing);
  }

  // ================= オープン =================
  IEnumerator OpenSeq()
  {
   yield return new WaitForSecondsRealtime(.6f);
   var before = new[] { _m.P[Me].Charge, _m.P[Op].Charge };
   int opSpIdx = _m.P[Op].Pick.SpecialIndex;
   int roundNo = _m.Round;
   var R = _m.Resolve(); _R = R; _fxDone[0] = _fxDone[1] = false;
   _todo.text = ""; _opStatus.text = ""; _desc.text = ""; _timerFill.fillAmount = 0;
   CamClose();
   _sfx.Play("big", .55f);
   // 相手の特殊カードは、ここで手札から場へ
   _slot[Op, 0].SetFace(R.Plays[Op].Basic);
   if (R.Plays[Op].Special != null && _opHand.Count > 0)
   {
    int i = Mathf.Clamp(opSpIdx, 0, _opHand.Count - 1);
    var c = _opHand[i]; _opHand.RemoveAt(i); c.SetFace(R.Plays[Op].Special);
    _slot[Op, 1] = c;
    MoveTo(c, SlotPos(Op, 1) + Vector3.up * .02f, Down(0, 3), .4f, .8f);
    _sfx.Play("whoosh", .6f);
    LayoutOpHand(.35f);
   }
   StartCoroutine(BumpCo(.12f));
   yield return new WaitForSecondsRealtime(.75f);

   // 基本カードをめくる（少し持ち上げて、くるっと）
   for (int s = 0; s < 2; s++) FlipUp(_slot[s, 0]);
   _sfx.Play("flip");
   yield return new WaitForSecondsRealtime(.3f);
   for (int s = 0; s < 2; s++)
   {
    var b = R.Plays[s].Basic;
    if (b == "barrier") _sfx.Play("barrier_up", .7f, s == Op ? 1.06f : 1);
    else if (b == "attack") _sfx.Play("attack_swing", .75f, s == Op ? .94f : 1);
    yield return new WaitForSecondsRealtime(.12f);
   }
   yield return new WaitForSecondsRealtime(.1f);
   // 攻撃したらチャージを払う
   for (int s = 0; s < 2; s++)
    if (R.Plays[s].Basic == "attack") { int cost = R.Plays[s].Special == "revo" ? 3 : 1; SetChips(s, false, before[s] - cost, true); }
   if (_slot[Me, 1] != null || _slot[Op, 1] != null)
   {
    for (int s = 0; s < 2; s++) if (_slot[s, 1] != null) FlipUp(_slot[s, 1]);
    _sfx.Play("flip", 1, 1.08f);
    yield return new WaitForSecondsRealtime(.3f);
    // 効果の音は、あとの出来事のところで1回だけ鳴らす（ここでは鳴らさない）
    yield return new WaitForSecondsRealtime(.25f);
   }
   bool revo = R.Events.Any(x => x.Kind == EventKind.Revo);
   if (R.Nullified || revo)
    for (int s = 0; s < 2; s++)
     if (_slot[s, 1] != null && !(revo && R.Plays[s].Special == "revo")) _slot[s, 1].SetDim(.85f);

   ActorsIn(R);
   // 派手な演出（貫通・増幅・革命）があるときは、大きい文字は演出のあとに出す（重ならないように）
   bool bigFx = revo;
   for (int s = 0; s < 2; s++)
    if (R.Plays[s].Basic == "attack" && (Uses(s, "pierce") || Uses(s, "amp"))) bigFx = true;
   if (!bigFx)
   {
    ShowBig(BigText(R), R.Damage[0] + R.Damage[1] > 0 ? NaakoreArt.Yellow : NaakoreArt.Cream);
    yield return new WaitForSecondsRealtime(.35f);
   }

   // 出来事を1つずつ
   var life = new[] { R.LifeBefore[0], R.LifeBefore[1] };
   foreach (var e in R.Events)
   {
    yield return PlayEvent(e, life);
    yield return new WaitForSecondsRealtime(.38f);
   }
   if (_st.On) yield return new WaitForSecondsRealtime(.45f); // 最後の動きを見せる
   for (int s = 0; s < 2; s++) { SetChips(s, true, _m.P[s].Life, true); SetChips(s, false, _m.P[s].Charge, true); }
   if (bigFx) { ShowBig(BigText(R), R.Damage[0] + R.Damage[1] > 0 ? NaakoreArt.Yellow : NaakoreArt.Cream); yield return new WaitForSecondsRealtime(.5f); }
   AddLog(roundNo, R);

   // 結果の文
   _layer = MakeScreen("Lines");
   var catcher = Img(_layer, "Catcher", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(3000, 3000)); catcher.raycastTarget = true;
   var cb = catcher.gameObject.AddComponent<Button>(); cb.transition = Selectable.Transition.None; _clicked = false; cb.onClick.AddListener(() => _clicked = true);
   float bh = V(34 + R.Lines.Count * 30, 50 + R.Lines.Count * 44);
   var box = Box(_layer, "LinesBox", new Color(.04f, .09f, .22f, .88f), V(P(640, 790 - bh / 2), P(405, 1400 - bh / 2)), new Vector2(V(820, 780), bh), 18);
   Label(box.transform, string.Join("\n", R.Lines.ToArray()), V(19, 21), Color.white, Vector2.zero, new Vector2(V(770, 744), bh - 4));
   StartCoroutine(Pop(box.rectTransform, 0));
   var hint = Label(box.transform, V("クリックで次へ ▶", "タップで次へ ▶"), V(13, 18), new Color(1, 1, 1, .55f), new Vector2(V(330, 300), -bh / 2 + 12), new Vector2(160, 20), TextAnchor.MiddleRight);
   StartCoroutine(Blink(hint));

   float wait = 0; _clicked = false;
   while (!_clicked && wait < (AutoPlay ? 2.5f : 3.5f + R.Lines.Count * .7f)) { wait += Time.unscaledDeltaTime; yield return null; }
   Destroy(_layer.gameObject); _layer = null;
   HideBig();
   _st.Leave(); HideTalk();
   CamGame();

   // 場のカードを捨て札へ
   int n = 0;
   for (int s = 0; s < 2; s++)
    for (int k = 0; k < 2; k++)
    {
     var c = _slot[s, k]; if (c == null) continue; _slot[s, k] = null;
     ToDiscard(c, n++ * .05f);
    }
   _sfx.Play("whoosh", .6f);
   yield return new WaitForSecondsRealtime(.5f);

   // 入替
   if (_m.Winner < 0)
   {
    if (R.SwapPending[Op])
    {
     var d = _m.BeginSwap(Op); if (d != null) _m.FinishSwap(Op, NaakoreCpu.SwapDiscard(d));
     foreach (var c in _opHand) ToDiscard(c); _opHand.Clear();
     _sfx.Play("shuffle", .7f, 1.1f);
    }
    if (R.SwapPending[Me])
    {
     var three = _m.BeginSwap(Me);
     foreach (var c in _hand) ToDiscard(c); _hand.Clear();
     yield return new WaitForSecondsRealtime(.4f);
     if (three != null) { _phase = Phase.Swap; yield return SwapSeq(three); }
    }
   }
   if (_m.Winner >= 0) { yield return ShowResult(); yield break; }
   _m.Refill();
   _phase = Phase.Swap;
   yield return DrawUp();
   NextRound();
  }

  void ToDiscard(NaakoreCard3D c, float delay = 0)
  {
   if (c == null) return;
   c.Clicked = null; c.Entered = null; c.Exited = null;
   c.GetComponent<Collider>().enabled = false; c.SetGlow(false, Color.clear);
   _discard.Add(c);
   while (_discard.Count > 8) { var o = _discard[0]; _discard.RemoveAt(0); if (o != null) Destroy(o.gameObject); }
   // 一番上にのせる（カードの厚みより大きく上げて、ちらつかないようにする）
   for (int i = 0; i < _discard.Count; i++)
   {
    var d = _discard[i]; if (d == null) continue;
    d.CastShadow = i == 0 || d == c;
    var p = d.transform.localPosition; float y = .02f + i * (NaakoreCard3D.T + .008f);
    if (d != c && Mathf.Abs(p.y - y) > .001f && !_tweens.ContainsKey(d.transform)) d.transform.localPosition = new Vector3(p.x, y, p.z);
   }
   float top = .02f + (_discard.Count - 1) * (NaakoreCard3D.T + .008f);
   // 捨て札は裏向きで、ぴったりまっすぐ積む
   c.SetSpecialBack(c.Id != null && !NaakoreCards.All[c.Id].IsBasic);
   MoveTo(c, DiscardPos + new Vector3(0, top, 0), Down(), .45f, .7f, delay);
  }

  void FlipUp(NaakoreCard3D c)
  {
   if (c == null) return;
   Coroutine co; if (_tweens.TryGetValue(c.transform, out co) && co != null) { StopCoroutine(co); _tweens.Remove(c.transform); }
   StartCoroutine(FlipCo(c.transform));
  }

  IEnumerator FlipCo(Transform t)
  {
   Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation; float yaw = r0.eulerAngles.y;
   Quaternion r1 = Up(0, yaw);
   for (float e = 0; e < .42f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / .42f;
    t.localPosition = p0 + Vector3.up * Mathf.Sin(u * Mathf.PI) * .9f;
    t.localRotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0, 1, u));
    yield return null;
   }
   if (t == null) yield break;
   t.localPosition = p0; t.localRotation = r1;
  }

  RoundResult _R;
  readonly bool[] _fxDone = new bool[2];

  /// <summary>この席が、このラウンドでその特殊カードを実際に使ったか（無効・強奪も考える）</summary>
  bool Uses(int seat, string sp)
  {
   var R = _R; if (R == null || R.Nullified || R.Events.Any(x => x.Kind == EventKind.Revo)) return false;
   bool stolenFromMe = R.Events.Any(x => x.Kind == EventKind.Steal && x.D == seat);
   if (R.Plays[seat].Special == sp && !stolenFromMe) return true;
   return R.Events.Any(x => x.Kind == EventKind.Steal && x.A == seat && x.Card == sp && !x.Lost);
  }

  IEnumerator PlayEvent(RoundEvent e, int[] life)
  {
   // 貫通・増幅は、結果の前に必殺技の演出
   bool attackEvent = e.Kind == EventKind.Hit || e.Kind == EventKind.Block || e.Kind == EventKind.Dodge || e.Kind == EventKind.Reflect;
   bool fx = false;
   if (attackEvent && e.A >= 0 && !_fxDone[e.A])
   {
    if (Uses(e.A, "pierce")) { _fxDone[e.A] = fx = true; Say(e.A, "special"); yield return PierceFx(e.A, e.D, e.Kind == EventKind.Hit); }
    else if (Uses(e.A, "amp")) { _fxDone[e.A] = fx = true; Say(e.A, "special"); yield return AmpFx(e.A, e.D, e.Kind == EventKind.Hit); }
   }
   // 立体キャラがなぐりに行く（必殺技のときは、演出の中でもう動いている）
   if (attackEvent && !fx && _st.On) { _sfx.Play("attack_swing", .6f); Say(e.A, "attack"); yield return _st.Attack(e.A, e.Kind == EventKind.Block ? .8f : 1); }
   switch (e.Kind)
   {
    case EventKind.Revo:
     Say(e.A, "special"); yield return RevoFx(e.A, e.D); Say(e.D, "hit");
     life[e.D] = Mathf.Max(0, life[e.D] - e.N); SetChips(e.D, true, life[e.D], true);
     break;
    case EventKind.Null:
     _sfx.Play("null"); Flash(new Color(.3f, .3f, .4f), .45f);
     for (int s = 0; s < 2; s++) Burst(SlotPos(s, 1), new Color(.6f, .6f, .7f), 20, 2, .3f, .6f);
     break;
    case EventKind.Steal:
     _sfx.Play("steal");
     if (_slot[e.D, 1] != null)
     {
      var c = _slot[e.D, 1]; var to = SlotPos(e.A, 1) + new Vector3(.35f, .06f, e.A == Me ? .25f : -.25f);
      MoveTo(c, to, Up(0, 12), .45f, .8f);
      if (e.Lost) StartCoroutine(Later(.5f, () => { if (c != null) c.SetDim(.85f); }));
     }
     break;
    case EventKind.StealBlocked:
     _sfx.Play("block", .8f); Burst(SlotPos(e.D, 0), NaakoreArt.Blue, 24, 3, .3f, .5f, 0, true);
     break;
    case EventKind.Hit:
     {
      // 必殺技の演出をしたあとは、音と突っ込む動きを重ねない
      if (!fx) { _sfx.Play("hit", 1, e.N >= 2 ? .85f : 1); Shake(e.N >= 2 ? 1f : .7f); Flash(NaakoreArt.Red, .28f); }
      var atk = _slot[e.A, 0];
      if (atk != null && !fx) StartCoroutine(Lunge(atk.transform, SlotPos(e.D, 0)));
      if (!fx) _st.Impact(e.D, new Color(1, .75f, .3f));
      Say(e.D, "hit", .3f);
      if (!fx && !_st.On) StartCoroutine(PunchCo(e.A, SlotPos(e.D, 0)));
      Burst(SlotPos(e.D, 0) + Vector3.up * .2f, new Color(1, .45f, .15f), 40 + e.N * 20, 5.5f, .35f, .7f, .8f);
      Burst(SlotPos(e.D, 0) + Vector3.up * .2f, new Color(1, .9f, .5f), 20, 3, .55f, .35f);
      life[e.D] = Mathf.Max(0, life[e.D] - e.N); SetChips(e.D, true, life[e.D], true);
      if (_slot[e.D, 0] != null && !fx) StartCoroutine(Wiggle(_slot[e.D, 0].transform));
      break;
     }
    case EventKind.Block:
     {
      if (!fx) _sfx.Play("block"); Shake(.35f);
      var atk = _slot[e.A, 0]; if (atk != null && !fx) StartCoroutine(Lunge(atk.transform, SlotPos(e.D, 0)));
      StartCoroutine(DomeCo(SlotPos(e.D, 0)));
      Say(e.D, "block", .3f);
      if (!fx) { _st.ShieldHit(e.D); _st.Impact(e.D, new Color(.5f, .85f, 1f), false); }
      if (!fx && !_st.On) StartCoroutine(PunchCo(e.A, SlotPos(e.D, 0), 1.15f));
      yield return new WaitForSecondsRealtime(.12f);
      Burst(SlotPos(e.D, 0) + Vector3.up * .15f, new Color(.4f, .75f, 1f), 46, 4, .32f, .6f, 0, true);
      break;
     }
    case EventKind.Dodge:
     {
      Say(e.D, "dodge", .25f); _sfx.Play("dodge"); if (!fx) _st.Do(e.D, "dodge");
      var d = _slot[e.D, 0];
      if (d != null) StartCoroutine(DodgeCo(d.transform));
      var atk = _slot[e.A, 0]; if (atk != null && !fx) StartCoroutine(Lunge(atk.transform, SlotPos(e.D, 0)));
      break;
     }
    case EventKind.Reflect:
     {
      _st.ShieldHit(e.D); _st.Impact(e.D, new Color(.7f, .9f, 1f), false);
      _sfx.Play("reflect"); Shake(.6f); Flash(new Color(.6f, .85f, 1f), .3f);
      Burst(SlotPos(e.D, 1) + Vector3.up * .15f, new Color(.7f, .9f, 1f), 36, 4, .3f, .5f, 0, true);
      yield return new WaitForSecondsRealtime(.18f);
      _sfx.Play("hit", .8f); _st.Impact(e.A, new Color(1, .75f, .3f)); Say(e.A, "hit", .3f);
      Burst(SlotPos(e.A, 0) + Vector3.up * .2f, new Color(1, .45f, .15f), 50, 5.5f, .35f, .7f, .8f);
      life[e.A] = Mathf.Max(0, life[e.A] - e.N); SetChips(e.A, true, life[e.A], true);
      break;
     }
    case EventKind.Tie:
     if (_st.On) { StartCoroutine(_st.Attack(0, .1f)); yield return _st.Attack(1, .1f); _st.Clash(new Color(1, .9f, .6f)); Say(0, "tie", .35f); Say(1, "tie", 1.5f); }
     _sfx.Play("tie"); Shake(.4f);
     for (int s = 0; s < 2; s++) { var c = _slot[s, 0]; if (c != null) StartCoroutine(Lunge(c.transform, Vector3.zero)); }
     if (!_st.On) StartCoroutine(BumpCo(0));
     yield return new WaitForSecondsRealtime(.12f);
     Burst(new Vector3(0, .3f, 0), new Color(1, .9f, .6f), 40, 4.5f, .3f, .5f, .3f);
     break;
    case EventKind.Charge:
     _sfx.Play("charge", .8f);
     Burst(SlotPos(e.P, 0) + Vector3.up * .1f, NaakoreArt.Yellow, 24, 2.2f, .25f, .7f, -.3f);
     SetChips(e.P, false, Mathf.Min(3, _shownCharge[e.P] + e.N), true);
     break;
    case EventKind.Heal:
     Say(e.P, "heal"); _sfx.Play("heal"); _st.Do(e.P, "charge"); _st.Aura(e.P, new Color(.4f, 1f, .6f));
     Burst(SlotPos(e.P, 1) + Vector3.up * .1f, new Color(.4f, 1f, .6f), 30, 2, .3f, 1f, -.4f);
     life[e.P] = Mathf.Min(3, life[e.P] + 1); SetChips(e.P, true, life[e.P], true);
     break;
   }
  }

  // ================= 必殺技の演出（貫通・増幅・革命） =================
  /// <summary>画面いっぱいのカットイン：集中線＋斜めの帯＋大きい文字</summary>
  IEnumerator CutIn(string title, string sub, string cardId, Color col, float hold = .75f)
  {
   var root = MakeScreen("CutIn");
   var dim = Img(root, "Dim", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(3000, 3000));
   var lines = Node("Speed", root, Vector2.zero, new Vector2(2304, 2304)).gameObject.AddComponent<RawImage>();
   lines.texture = NaakoreArt3D.SpeedLines(); lines.raycastTarget = false; lines.color = new Color(1, 1, 1, 0);
   var band = Img(root, "Band", null, col, new Vector2(-W * 1.5f, 0), new Vector2(W * 1.8f, 210));
   band.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
   var edge1 = Img(band.transform, "E1", null, Color.white, new Vector2(0, 110), new Vector2(W * 1.8f, 10));
   var edge2 = Img(band.transform, "E2", null, Color.white, new Vector2(0, -110), new Vector2(W * 1.8f, 10));
   var dark = Img(band.transform, "Dark", null, new Color(0, 0, 0, .22f), new Vector2(0, -60), new Vector2(W * 1.8f, 90));
   // カードの絵（大きく）
   var card = Img(root, "Card", NaakoreModels.Pic(NaakoreSkin.Cards, NaakoreModels.CardRect(cardId)), Color.white, new Vector2(W, 0), new Vector2(190, 266));
   var cardSh = card.gameObject.AddComponent<Shadow>(); cardSh.effectColor = new Color(0, 0, 0, .4f); cardSh.effectDistance = new Vector2(8, -10);
   var t = Label(root, title, 150, Color.white, new Vector2(W, 10), new Vector2(900, 200)); t.font = _fontHeavy;
   var tol = t.gameObject.AddComponent<Outline>(); tol.effectColor = NaakoreArt.Navy; tol.effectDistance = new Vector2(8, -8);
   var tsh = t.gameObject.AddComponent<Shadow>(); tsh.effectColor = new Color(0, 0, 0, .5f); tsh.effectDistance = new Vector2(14, -14);
   var st = Label(root, sub, V(30, 25), NaakoreArt.Yellow, new Vector2(W, -112), new Vector2(900, 50)); st.font = _fontHeavy;
   var sol = st.gameObject.AddComponent<Outline>(); sol.effectColor = NaakoreArt.Navy; sol.effectDistance = new Vector2(3, -3);
   _sfx.Play("big", .9f); Flash(Color.white, .7f); Shake(.6f);
   float inT = .22f, total = inT + hold + .25f;
   for (float e = 0; e < total; e += Time.unscaledDeltaTime)
   {
    if (root == null) yield break;
    float a = e < inT ? e / inT : e > inT + hold ? 1 - (e - inT - hold) / .25f : 1;
    float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(e / inT), 3);
    dim.color = new Color(0, 0, 0, .55f * a);
    lines.color = new Color(1, 1, 1, .55f * a); lines.rectTransform.localRotation = Quaternion.Euler(0, 0, e * 40);
    lines.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(e * 30) * .03f);
    float slide = e > inT + hold ? (e - inT - hold) / .25f : 0;
    band.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-W * 1.5f, 0, k) + slide * W * 1.5f, 0);
    card.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(W, V(-380, -265), k) - slide * W, 8);
    card.rectTransform.localRotation = Quaternion.Euler(0, 0, 8 + Mathf.Sin(e * 6) * 3);
    t.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(W, V(110, 95), k) + Mathf.Sin(e * 47) * 3 * (1 - slide) - slide * W, 20);
    t.rectTransform.localScale = Vector3.one * (e < inT ? Mathf.Lerp(1.6f, 1, k) : 1 + Mathf.Sin((e - inT) * 9) * .025f);
    st.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-W, V(110, 95), Mathf.Clamp01((e - .08f) / inT)) + slide * W, -112);
    yield return null;
   }
   if (root != null) Destroy(root.gameObject);
  }

  /// <summary>テーブルに広がる衝撃波</summary>
  void Shockwave(Vector3 pos, Color c, float size, float dur)
  {
   if (_ringMat == null) _ringMat = NaakoreArt3D.Unlit(Color.white, NaakoreArt3D.Ring());
   StartCoroutine(ShockCo(pos, c, size, dur));
  }
  Material _ringMat, _beamMat;

  IEnumerator ShockCo(Vector3 pos, Color c, float size, float dur)
  {
   var q = Prim(PrimitiveType.Quad, "Shock");
   q.localPosition = pos + Vector3.up * .06f; q.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
   var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = _ringMat; var mpb = new MaterialPropertyBlock();
   for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
   {
    float u = e / dur, k = 1 - Mathf.Pow(1 - u, 3);
    q.localScale = Vector3.one * Mathf.Lerp(.3f, size, k);
    var col = c; col.a = c.a * (1 - u); mpb.SetColor("_Color", col); r.SetPropertyBlock(mpb);
    yield return null;
   }
   Destroy(q.gameObject);
  }

  /// <summary>ビーム（from から to まで一瞬で伸びて消える）</summary>
  IEnumerator BeamCo(Vector3 from, Vector3 to, Color c, float width, float dur)
  {
   if (_beamMat == null) _beamMat = NaakoreArt3D.Unlit(Color.white, NaakoreArt3D.Beam());
   var q = Prim(PrimitiveType.Quad, "Beam"); var core = Prim(PrimitiveType.Quad, "BeamCore");
   var r = q.GetComponent<MeshRenderer>(); var rc = core.GetComponent<MeshRenderer>();
   r.sharedMaterial = _beamMat; rc.sharedMaterial = _beamMat;
   var mpb = new MaterialPropertyBlock(); var mpc = new MaterialPropertyBlock();
   var dir = to - from; float len = dir.magnitude; var flat = new Vector3(dir.x, 0, dir.z).normalized;
   // 板をテーブルと平行に置き、進む向きに回す
   var rot = Quaternion.LookRotation(Vector3.down, flat) * Quaternion.Euler(0, 0, 90);
   q.localRotation = rot; core.localRotation = rot;
   for (float e = 0; e < dur; e += Time.unscaledDeltaTime)
   {
    float u = e / dur, grow = Mathf.Clamp01(u / .18f), fade = 1 - Mathf.Clamp01((u - .45f) / .55f);
    float l = len * grow;
    var mid = from + dir.normalized * (l / 2);
    q.localPosition = mid; core.localPosition = mid + Vector3.up * .01f;
    float wob = 1 + Mathf.Sin(e * 80) * .15f;
    q.localScale = new Vector3(l, width * wob * (.6f + .4f * fade), 1); core.localScale = new Vector3(l, width * .35f * fade, 1);
    var cc = c; cc.a = fade; mpb.SetColor("_Color", cc); r.SetPropertyBlock(mpb);
    mpc.SetColor("_Color", new Color(1, 1, 1, fade)); rc.SetPropertyBlock(mpc);
    yield return null;
   }
   Destroy(q.gameObject); Destroy(core.gameObject);
  }

  NaakoreCard3D SlotCard(int seat, int k) { return _slot[seat, k]; }

  /// <summary>必殺技を受けた側の立体キャラ：くらう／バリアで受ける／よける</summary>
  void FxReact(int d, bool hit, Color c)
  {
   if (hit) _st.Impact(d, c);
   else if (_R.Plays[d].Basic == "barrier") { _st.ShieldHit(d); _st.Impact(d, new Color(.5f, .85f, 1f), false); }
   else _st.Do(d, "dodge");
  }

  /// <summary>貫通：カードが狙いを定めて、光の槍が相手を突き抜ける</summary>
  IEnumerator PierceFx(int a, int d, bool hit)
  {
   var col = NaakoreArt.Hex("FF3B30");
   yield return CutIn("貫通", "バリアも 反射も 攻撃も つらぬく！", "pierce", col);
   var atk = SlotCard(a, 0); var sp = SlotCard(a, 1);
   Vector3 from = SlotPos(a, 0), target = SlotPos(d, 0);
   Vector3 dir = (target - from); dir.y = 0; dir.Normalize();
   // ため：カードが浮いて相手の方を向き、光が集まる
   if (atk != null)
   {
    var aim = Quaternion.LookRotation(Vector3.up, dir) * Quaternion.Euler(90, 0, 0);
    aim = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(70, 0, 0);
    MoveTo(atk, from + Vector3.up * 1.3f - dir * .6f, aim, .35f, 0, 0, 1.15f);
   }
   if (sp != null) MoveTo(sp, SlotPos(a, 1) + Vector3.up * .6f, Up(0, 0), .3f, 0, 0, 1.05f);
   _sfx.Play("charge", .6f, 1.4f);
   StartCoroutine(_st.Attack(a)); // 立体キャラは、発射に合わせてなぐる
   for (int i = 0; i < 6; i++) { Burst(from + Vector3.up * 1.2f + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0, UnityEngine.Random.Range(-1f, 1f)), col, 6, .6f, .25f, .3f); yield return new WaitForSecondsRealtime(.06f); }
   _camPosTo = Vector3.Lerp(_camPosTo, (from + target) / 2 + new Vector3(0, 6.5f, -4.4f) * V(1f, 1.7f), .7f);
   yield return new WaitForSecondsRealtime(.15f);
   // 発射
   _sfx.Play("pierce"); Flash(Color.white, .8f); Shake(1.6f); _roll = a == Me ? -6 : 6;
   var start = from + Vector3.up * .9f; var end = target + dir * 4.5f + Vector3.up * .3f;
   if (!hit) end = target + dir * 4.5f + Vector3.Cross(Vector3.up, dir) * 1.2f + Vector3.up * .3f;
   StartCoroutine(BeamCo(start, end, col, .9f, .7f));
   if (atk != null) MoveTo(atk, target + dir * .4f + Vector3.up * .5f, Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(80, 0, 0), .12f, 0, 0, 1.15f);
   FxReact(d, hit, col);
   for (int i = 0; i < 8; i++) Burst(Vector3.Lerp(start, end, i / 8f), i % 2 == 0 ? col : NaakoreArt.Yellow, 10, 3.5f, .35f, .5f);
   yield return new WaitForSecondsRealtime(.08f);
   if (hit)
   {
    _sfx.Play("hit", 1, .9f);
    var def = SlotCard(d, 0);
    if (def != null) StartCoroutine(Knock(def, dir));
    Shockwave(target, col, 6f, .6f); Shockwave(target, Color.white, 3.5f, .4f);
    Burst(target, col, 40, 8, .45f, .8f, .6f); Burst(target, Color.white, 20, 5, .6f, .4f);
   }
   yield return new WaitForSecondsRealtime(.55f);
   if (atk != null) MoveTo(atk, from + Vector3.up * .02f, Up(0, 0), .35f, .6f);
   if (sp != null) MoveTo(sp, SlotPos(a, 1) + Vector3.up * .02f, Up(0, 0), .3f);
   _camPosTo = CamClosePos;
   yield return new WaitForSecondsRealtime(.25f);
  }

  /// <summary>増幅：カードが巨大化してエネルギーをため、相手に叩きつける</summary>
  IEnumerator AmpFx(int a, int d, bool hit)
  {
   var col = NaakoreArt.Hex("FF8A1F");
   yield return CutIn("増幅", "ダメージ ×2！", "amp", col);
   var atk = SlotCard(a, 0); Vector3 from = SlotPos(a, 0), target = SlotPos(d, 0);
   _sfx.Play("amp");
   if (atk != null) MoveTo(atk, from + Vector3.up * 2.2f, Up(-15, 0), .6f, 0, 0, 1.9f);
   for (int i = 0; i < 10; i++)
   {
    var p = from + Vector3.up * 2.2f;
    Burst(p + new Vector3(Mathf.Cos(i) * 1.8f, -.5f, Mathf.Sin(i) * 1.2f), i % 2 == 0 ? col : NaakoreArt.Yellow, 6, .8f, .35f, .35f);
    if (i % 3 == 0) Shockwave(from, new Color(col.r, col.g, col.b, .6f), 2.5f + i * .2f, .35f);
    Shake(.15f + i * .03f);
    if (i == 5) StartCoroutine(_st.Attack(a));
    yield return new WaitForSecondsRealtime(.07f);
   }
   // 叩きつける
   if (atk != null) MoveTo(atk, target + Vector3.up * .35f, Up(0, 0), .16f, 0, 0, 1.6f);
   yield return new WaitForSecondsRealtime(.15f);
   FxReact(d, hit, col);
   _sfx.Play(hit ? "hit" : "block", 1, .8f); Flash(hit ? col : new Color(.5f, .8f, 1), .75f); Shake(2f); _roll = UnityEngine.Random.value < .5f ? 7 : -7;
   var c2 = hit ? col : new Color(.45f, .8f, 1f);
   Shockwave(target, c2, 8f, .7f); Shockwave(target, Color.white, 4.5f, .45f);
   StartCoroutine(Later(.12f, () => Shockwave(target, c2, 11f, .8f)));
   Burst(target, c2, 40, 9, .5f, .9f, .9f); Burst(target, Color.white, 25, 6, .7f, .5f);
   var def = SlotCard(d, 0); if (def != null) StartCoroutine(Knock(def, (target - from).normalized));
   yield return new WaitForSecondsRealtime(.5f);
   if (atk != null) MoveTo(atk, from + Vector3.up * .02f, Up(0, 0), .4f, .9f, 0, 1);
   yield return new WaitForSecondsRealtime(.3f);
  }

  /// <summary>革命：画面が真っ赤になり、場のカードが全部はね上がってひっくり返る</summary>
  IEnumerator RevoFx(int a, int d)
  {
   var col = NaakoreArt.Hex("D7262B");
   yield return CutIn("革命", "すべての効果を ひっくり返す！", "revo", col, .9f);
   _sfx.Play("revo"); Flash(col, .9f); Shake(2.2f); _roll = 10;
   var rc = SlotCard(a, 1); Vector3 center = SlotPos(a, 1);
   if (rc != null) MoveTo(rc, center + Vector3.up * 2.4f, Up(-20, 0), .4f, 0, 0, 1.8f);
   // 場のカードがはね上がって、くるっと回って落ちる
   for (int s = 0; s < 2; s++)
    for (int k = 0; k < 2; k++)
    {
     var c = SlotCard(s, k); if (c == null || c == rc) continue;
     StartCoroutine(SpinJump(c, .1f * (s * 2 + k)));
    }
   for (int i = 0; i < 4; i++)
   {
    Shockwave(Vector3.zero, i % 2 == 0 ? col : NaakoreArt.Yellow, 7f + i * 3, .8f);
    Burst(new Vector3(UnityEngine.Random.Range(-2f, 2f), .3f, UnityEngine.Random.Range(-1.5f, 1.5f)), i % 2 == 0 ? col : NaakoreArt.Yellow, 30, 8, .5f, 1f, .8f);
    Flash(i % 2 == 0 ? Color.white : col, .5f);
    _roll = i % 2 == 0 ? -8 : 8; Shake(1.2f);
    yield return new WaitForSecondsRealtime(.16f);
   }
   StartCoroutine(_st.Attack(a));
   yield return new WaitForSecondsRealtime(.35f);
   // 相手にとどめの一撃
   if (!_st.On) StartCoroutine(PunchCo(a, SlotPos(d, 0), 0, .1f));
   if (rc != null) MoveTo(rc, SlotPos(d, 0) + Vector3.up * .4f, Up(0, 0), .16f, 0, 0, 1.5f);
   yield return new WaitForSecondsRealtime(.15f);
   _sfx.Play("hit"); Shake(2f); Flash(col, .7f);
   _st.Impact(d, col);
   Shockwave(SlotPos(d, 0), col, 9f, .7f); Burst(SlotPos(d, 0), col, 40, 9, .5f, .9f, .9f);
   var def = SlotCard(d, 0); if (def != null) StartCoroutine(Knock(def, (SlotPos(d, 0) - center).normalized));
   yield return new WaitForSecondsRealtime(.45f);
   if (rc != null) MoveTo(rc, center + Vector3.up * .02f, Up(0, 0), .4f, .8f, 0, 1);
   yield return new WaitForSecondsRealtime(.3f);
  }

  /// <summary>当たったカードが吹っ飛んで、くるっと回って元に戻る</summary>
  IEnumerator Knock(NaakoreCard3D c, Vector3 dir)
  {
   var t = c.transform; Coroutine co; if (_tweens.TryGetValue(t, out co) && co != null) { StopCoroutine(co); _tweens.Remove(t); }
   Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation; dir.y = 0;
   for (float e = 0; e < .55f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / .55f, k = Mathf.Sin(u * Mathf.PI);
    t.localPosition = p0 + dir.normalized * k * 1.1f + Vector3.up * k * 1.2f;
    t.localRotation = r0 * Quaternion.Euler(u * 360 * (dir.z > 0 ? 1 : -1), 0, Mathf.Sin(u * Mathf.PI * 2) * 25);
    yield return null;
   }
   if (t != null) { t.localPosition = p0; t.localRotation = r0; }
  }

  IEnumerator SpinJump(NaakoreCard3D c, float delay)
  {
   yield return new WaitForSecondsRealtime(delay);
   if (c == null) yield break;
   var t = c.transform; Coroutine co; if (_tweens.TryGetValue(t, out co) && co != null) { StopCoroutine(co); _tweens.Remove(t); }
   Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation;
   for (float e = 0; e < .8f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / .8f;
    t.localPosition = p0 + Vector3.up * Mathf.Sin(u * Mathf.PI) * 2.2f;
    t.localRotation = r0 * Quaternion.Euler(0, u * 540, u * 360);
    yield return null;
   }
   if (t != null) { t.localPosition = p0; t.localRotation = r0; }
   if (c != null) c.SetDim(.85f);
  }

  IEnumerator Lunge(Transform t, Vector3 target)
  {
   if (t == null) yield break;
   Vector3 p0 = t.localPosition; var dir = target - p0; dir.y = 0;
   var to = p0 + dir.normalized * Mathf.Min(.9f, dir.magnitude * .45f) + Vector3.up * .35f;
   for (float e = 0; e < .3f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / .3f, k = u < .4f ? u / .4f : 1 - (u - .4f) / .6f;
    t.localPosition = Vector3.Lerp(p0, to, k * k);
    yield return null;
   }
   if (t != null) t.localPosition = p0;
  }

  IEnumerator DodgeCo(Transform t)
  {
   if (t == null) yield break;
   Vector3 p0 = t.localPosition;
   for (float e = 0; e < .45f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    float u = e / .45f; t.localPosition = p0 + new Vector3(Mathf.Sin(u * Mathf.PI) * 1.2f, Mathf.Sin(u * Mathf.PI) * .3f, 0);
    yield return null;
   }
   if (t != null) t.localPosition = p0;
  }

  IEnumerator Wiggle(Transform t)
  {
   if (t == null) yield break;
   Quaternion r0 = t.localRotation;
   for (float e = 0; e < .35f; e += Time.unscaledDeltaTime)
   {
    if (t == null) yield break;
    t.localRotation = r0 * Quaternion.Euler(0, Mathf.Sin(e * 60) * 9 * (1 - e / .35f), 0);
    yield return null;
   }
   if (t != null) t.localRotation = r0;
  }

  // ---------- 大きい文字 ----------
  /// <summary>ダメージがなかったラウンドは、何が起きたかを短く言う</summary>
  static string BigText(RoundResult R)
  {
   if (R.Big != "セーフ") return R.Big;
   Func<EventKind, bool> has = k => R.Events.Any(x => x.Kind == k);
   if (has(EventKind.Tie)) return "あいこ！";
   if (has(EventKind.Block) || has(EventKind.StealBlocked)) return "ガード！";
   if (has(EventKind.Dodge)) return "かわした！";
   if (has(EventKind.Heal)) return "回復！";
   if (has(EventKind.Steal)) return "強奪！";
   if (has(EventKind.Charge)) return "チャージ！";
   return "ノーダメージ";
  }
  void ShowBig(string s, Color c)
  {
   HideBig();
   _big = Label(_stage, s, V(_st.On ? 84 : 110, 82), c, V(_st.On ? P(720, 175) : P(600, 395), P(405, 640)), new Vector2(V(900, 800), 160)); _big.font = _fontHeavy;
   var ol = _big.gameObject.AddComponent<Outline>(); ol.effectColor = NaakoreArt.Navy; ol.effectDistance = new Vector2(6, -6);
   var sh = _big.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .5f); sh.effectDistance = new Vector2(0, -12);
   StartCoroutine(Punch(_big.rectTransform));
  }
  void HideBig() { if (_big != null) Destroy(_big.gameObject); _big = null; }

  IEnumerator Punch(RectTransform rt)
  {
   for (float e = 0; e < .5f; e += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    float u = e / .5f; float s = u < .25f ? Mathf.Lerp(2.4f, .92f, u / .25f) : Mathf.Lerp(.92f, 1f, (u - .25f) / .75f);
    rt.localScale = Vector3.one * s; rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-8, -3, u));
    yield return null;
   }
  }

  // ---------- 入替（自分） ----------
  IEnumerator SwapSeq(List<string> three)
  {
   var cards = new List<NaakoreCard3D>(); int chosen = -1;
   _sfx.Play("shuffle");
   for (int k = 0; k < three.Count; k++)
   {
    int kk = k;
    var c = NewCard(three[k], true);
    c.transform.localPosition = DeckTop(); c.transform.localRotation = Down();
    c.Clicked = x => chosen = kk;
    cards.Add(c);
    MoveTo(c, new Vector3((k - 1) * 1.6f, 2.4f, -3.3f), Up(-25), .5f, .8f, 0, 1.15f);
    _sfx.Play("whoosh", .6f);
    yield return new WaitForSecondsRealtime(.1f);
   }
   RefreshDeck(_m.Deck.Count);
   _layer = MakeScreen("Swap");
   var box = Box(_layer, "Box", new Color(.06f, .08f, .17f, .86f), V(P(600, 455), P(405, 1190)), V(new Vector2(620, 50), new Vector2(720, 84)), 20);
   Label(box.transform, "入替！ 捨てる1枚をえらんでね", V(22, 32), NaakoreArt.Yellow, Vector2.zero, new Vector2(700, 50));
   float t = 0;
   while (chosen < 0 && t < (AutoPlay ? 1.5f : RoundSeconds)) { t += Time.unscaledDeltaTime; yield return null; }
   if (chosen < 0) chosen = NaakoreCpu.SwapDiscard(three);
   _sfx.Play("decide");
   Destroy(_layer.gameObject); _layer = null;
   var gone = cards[chosen]; cards.RemoveAt(chosen); ToDiscard(gone);
   _m.FinishSwap(Me, chosen);
   foreach (var c in cards) { c.transform.localScale = Vector3.one; HookSpecial(c); _hand.Add(c); }
   LayoutHand(.45f);
   yield return new WaitForSecondsRealtime(.5f);
  }

  // ---------- 結果 ----------
  IEnumerator ShowResult()
  {
   _phase = Phase.Result;
   _sfx.Bgm((string)null);
   int w = _m.Winner;
   yield return new WaitForSecondsRealtime(.4f);
   _st.Finish(w, Me); bool act = _st.On; if (act && !_port) _hud.gameObject.SetActive(false); /* よこ画面は、左右のキャラが隠れないように */ float oy = act && _port ? 215 : 0; // たて画面は、下半分にキャラが立つ
   _layer = MakeScreen("Result");
   var dim = Img(_layer, "Dim", null, new Color(.04f, .05f, .12f, act ? 0 : .55f), Vector2.zero, new Vector2(3000, 3000)); dim.raycastTarget = true;
   string msg = w == 2 ? "引き分け" : (w == Me ? "勝ち！" : "負け…");
   var t = Label(_layer, msg, 130, w == Me ? NaakoreArt.Yellow : NaakoreArt.Cream, new Vector2(0, 70 + oy), new Vector2(900, 180)); t.font = _fontHeavy;
   var rf = Img(_layer, "Fist", NaakoreModels.Pic(w == Op ? "fist_op" : NaakoreSkin.Fist), Color.white, new Vector2(0, 255), new Vector2(270, 270)); rf.transform.SetSiblingIndex(1);
   if (act) rf.gameObject.SetActive(false); else StartCoroutine(FistRise(rf.rectTransform));
   var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = NaakoreArt.Navy; ol.effectDistance = new Vector2(7, -7);
   StartCoroutine(Punch(t.rectTransform));
   Label(_layer, _m.Round + " ラウンドで決着", 24, NaakoreArt.Cream, new Vector2(0, -35 + oy), new Vector2(600, 40));
   _sfx.Play(w == Me ? "win" : "lose");
   if (act) { Say(Me, w == Me ? "win" : "lose", .9f); if (!_port) Say(Op, w == Op ? "win" : "lose", 3.6f); }
   if (w == Me)
   {
    Shake(.5f);
    var cols = new[] { NaakoreArt.Yellow, NaakoreArt.Red, NaakoreArt.Blue, NaakoreArt.Green };
    for (int i = 0; i < 4; i++)
    {
     Burst(new Vector3(-3 + i * 2, 1.5f, -1), cols[i], 60, 7, .3f, 1.6f, 1.2f);
     yield return new WaitForSecondsRealtime(.15f);
    }
   }
   _orbit = 0; _camSpeed = .8f;
   Btn(_layer, "もう一度", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, new Vector2(-120, -135 + oy), new Vector2(200, 76), 28, () => { _sfx.Play("decide"); StartMatch(_lv); });
   Btn(_layer, "タイトルへ", NaakoreArt.Cream, NaakoreArt.Navy, NaakoreArt.Hex("C9BFA8"), new Vector2(120, -135 + oy), new Vector2(200, 76), 28, () => { _sfx.Play("tap"); ShowTitle(); });
   if (AutoPlay) { yield return new WaitForSecondsRealtime(4); ShowTitle(); }
  }

  // ================= UIのアニメーション =================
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

  IEnumerator Blink(Text tx)
  {
   var c = tx.color; float a0 = c.a;
   for (float t = 0; tx != null; t += Time.unscaledDeltaTime) { c.a = a0 * (.5f + .5f * Mathf.Cos(t * 4)); tx.color = c; yield return null; }
  }

  /// <summary>こぶしが下からドンと突き上がって、そのあとゆらゆら</summary>
  IEnumerator FistRise(RectTransform rt)
  {
   var p0 = rt.anchoredPosition;
   for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
   {
    if (rt == null) yield break;
    float u = t / .5f; rt.anchoredPosition = p0 + new Vector2(0, (EaseOutBack(u) - 1) * 260);
    rt.localScale = new Vector3(1 - .12f * (1 - u), 1 + .18f * Mathf.Sin(u * Mathf.PI), 1); yield return null;
   }
   if (rt == null) yield break;
   rt.anchoredPosition = p0; rt.localScale = Vector3.one;
   StartCoroutine(Bob(rt, 5f, 2.2f));
  }

  /// <summary>カードの扇が開く</summary>
  IEnumerator FanOpen(RectTransform rt)
  {
   var im = rt.GetComponent<Image>(); im.color = new Color(1, 1, 1, 0);
   yield return new WaitForSecondsRealtime(.22f);
   for (float t = 0; rt != null; t += Time.unscaledDeltaTime)
   {
    float u = Mathf.Clamp01(t / .55f);
    im.color = new Color(1, 1, 1, Mathf.Clamp01(u * 4));
    rt.localScale = Vector3.one * Mathf.LerpUnclamped(.35f, 1, EaseOutBack(u));
    rt.localRotation = Quaternion.Euler(0, 0, (1 - u) * (1 - u) * 50 + Mathf.Sin(t * .9f) * 1.2f);
    yield return null;
   }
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
