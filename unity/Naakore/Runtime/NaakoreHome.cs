// なあ、これ✊やろうぜ：ホーム・キャラをえらぶ・きせかえの画面（NaakoreTable の続き）
// 後ろの絵（_back）→ 立体キャラ → ボタンや文字（_stage）→ 粒 → 割れる画面（_over）の順に重なる
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Kind = RCJ.Games.Naakore.NaakoreSkin.Kind;

namespace RCJ.Games.Naakore
{
 public sealed partial class NaakoreTable
 {
  enum Where { Home, Chara, Skin, Gacha, Photo, Try }
  Where _where; RectTransform _back, _over; CanvasScaler _backScaler; Vector2 _talkAt; float _uiShake; Text _coinText;
  NaakoreSpray _fa, _fg, _ba, _bg; // 粒：手前（ふつう・光）、キャラの後ろ（ふつう・光）
  static readonly Color Deep = NaakoreArt.Hex("0F1A40"), Pink = NaakoreArt.Hex("F0457F"), PinkD = NaakoreArt.Hex("A81F52");
  Vector2 Full { get { return ((RectTransform)_stage.parent).rect.size; } }

  void BuildBack(Transform canvas)
  {
   var g = new GameObject("NaakoreBack", typeof(RectTransform)); g.transform.SetParent(transform, false);
   var cv = g.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = _st.Cam; cv.planeDistance = 21; cv.sortingOrder = -10;
   _backScaler = g.AddComponent<CanvasScaler>(); _backScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; _backScaler.referenceResolution = new Vector2(W, H); _backScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
   _back = Node("Root", g.transform, Vector2.zero, new Vector2(W, H)); _ba = NaakoreSpray.On(g.transform, false); _bg = NaakoreSpray.On(g.transform, true);
   _over = Node("Over", canvas, Vector2.zero, Vector2.zero); Stretch(_over);
   _fa = NaakoreSpray.On(canvas, false); _fg = NaakoreSpray.On(canvas, true); _flash.transform.SetAsLastSibling();
  }

  void ClearBack()
  {
   foreach (var p in new[] { _back, _over }) for (int i = p.childCount - 1; i >= 0; i--) Destroy(p.GetChild(i).gameObject);
   _fa.Clear(); _fg.Clear(); _ba.Clear(); _bg.Clear(); _uiShake = 0; if (_show != null) { Destroy(_show.gameObject); _show = null; } if (_toast != null) Destroy(_toast.gameObject); _toast = null; _coinText = null; _flash.color = Color.clear; if (_shot != null) { Destroy(_shot); _shot = null; }
  }

  void ShakeScreen(float dt)
  {
   if (_stage == null || _back == null) return; _uiShake = Mathf.MoveTowards(_uiShake, 0, dt * Mathf.Max(18, _uiShake * 1.9f)); float t = Time.unscaledTime;
   var o = _uiShake <= .1f ? Vector2.zero : new Vector2(Mathf.PerlinNoise(t * 27, 0) - .5f, Mathf.PerlinNoise(0, t * 25) - .5f) * _uiShake * 2 * (NaakoreBox.Calm ? .35f : 1); _stage.anchoredPosition = o; _back.anchoredPosition = o * .6f; if (_st != null) _st.Offset = o * .8f;
  }
  void UiShake(float px) { _uiShake = Mathf.Max(_uiShake, px); }

  Sprite DotPic(Dot d) { int n = (int)d; return NaakoreModels.Pic("pic_fx", new Rect(n % 4 / 4f, .75f - n / 4 * .25f, .25f, .25f)); }

  /// <summary>コインの絵と数字</summary>
  Text CoinLabel(Transform parent, string s, Vector2 pos, int fs, float w = 220)
  {
   var t = Label(parent, s, fs, NaakoreArt.Yellow, pos + new Vector2(fs * .65f, 0), new Vector2(w, fs * 1.5f), TextAnchor.MiddleCenter); t.font = _fontHeavy; t.horizontalOverflow = HorizontalWrapMode.Overflow;
   float tw = t.preferredWidth; Img(t.transform, "Coin", DotPic(Dot.Coin), Color.white, new Vector2(-tw / 2 - fs * .75f, 1), Vector2.one * fs * 1.35f); return t;
  }
  void CoinPill(Transform parent, Vector2 pos) { var b = Box(parent, "Coins", new Color(.03f, .06f, .17f, .82f), pos, new Vector2(216, 54), 27); Img(b.transform, "Coin", DotPic(Dot.Coin), Color.white, new Vector2(-78, 0), new Vector2(50, 50)); _coinText = Label(b.transform, NaakoreBox.Coins.ToString("N0"), 28, Color.white, new Vector2(22, 0), new Vector2(150, 50)); _coinText.font = _fontHeavy; }

  RectTransform _toast;
  void Toast(string s)
  {
   if (_toast != null) Destroy(_toast.gameObject); int fs = V(24, 28); var b = Box(_stage, "Toast", new Color(.03f, .05f, .14f, .94f), V(P(720, 720), P(405, 1190)), new Vector2(Mathf.Min(W - 60, s.Length * fs + 70), 72), 24); _toast = b.rectTransform; Label(b.transform, s, fs, Color.white, Vector2.zero, new Vector2(W - 80, 60)); StartCoroutine(ToastCo(_toast));
  }
  IEnumerator ToastCo(RectTransform r) { yield return Pop(r, 0); yield return new WaitForSecondsRealtime(1.6f); if (r != null) Destroy(r.gameObject); }

  /// <summary>どの画面でも、はじめにすること</summary>
  void Enter(Where w)
  {
   StopAllCoroutines(); _tweens.Clear(); _phase = Phase.Title; _where = w; ClearUi(); ClearWorldCards();
   _st.Hide(); _cam.enabled = false; _st.Back = true; _orbit = -1; HideFists();
   if (w != Where.Try && NaakoreSkin.Peeking) { NaakoreSkin.Unpeek(); ApplySkin(); } // お試しは、ここでおしまい
  }

  /// <summary>画面の向きが変わったら、いまの画面を作り直す</summary>
  void Reopen()
  {
   var got = _got; switch (_where) { case Where.Chara: ShowChara(); break; case Where.Skin: ShowKisekae(_tab); break; case Where.Photo: ShowPhoto(); break; case Where.Try: ShowTry(_tryK, _tryN); break; case Where.Gacha: ShowGacha(); if (got != null) ShowGot(got); break; default: ShowTitle(); break; }
  }

  void Room(float dim)
  {
   Img(_back, "Bg", null, NaakoreArt.Hex("10142E"), Vector2.zero, new Vector2(3000, 3000)); float s = V(1800f, 1800f);
   Img(_back, "Room", NaakoreModels.Pic("pic_room"), Color.Lerp(Color.white, NaakoreArt.Hex("2A3366"), dim), V(new Vector2(0, -60), new Vector2(0, 90)), new Vector2(s, s)); StartCoroutine(Dust());
  }
  IEnumerator Dust() { var c = new[] { new Color(1, .85f, .55f, .55f), new Color(1, .95f, .8f, .4f) }; while (true) { _bg.Emit(new Vector2(UnityEngine.Random.Range(-W / 2, W / 2), UnityEngine.Random.Range(-H / 3, H / 2)), 1, new[] { Dot.Soft }, c, 26, 20, 5, -8, 90, 360, .1f, 20); yield return new WaitForSecondsRealtime(.35f); } }

  /// <summary>大きいボタン。中に絵や文字を足せるように、面を返す</summary>
  RectTransform Banner(Transform parent, string title, string sub, Color col, Color dark, Vector2 pos, Vector2 size, int fs, Action click, bool left = true)
  {
   var root = Node("Banner", parent, pos, size); Box(root, "Shadow", dark, new Vector2(0, -8), size, 28); var f = Box(root, "Face", col, Vector2.zero, size, 28); f.raycastTarget = true;
   Box(f.transform, "Shine", new Color(1, 1, 1, .16f), new Vector2(0, size.y * .24f), new Vector2(size.x - 14, size.y * .46f), 22);
   var b = f.gameObject.AddComponent<Button>(); var cb = b.colors; cb.highlightedColor = Color.white; cb.pressedColor = new Color(.86f, .86f, .86f, 1); b.colors = cb; b.onClick.AddListener(() => click());
   float x = left ? -size.x / 2 + 40 + size.x * .3f : 0; var al = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
   var t = Label(f.transform, title, fs, Color.white, new Vector2(x, sub == "" ? 0 : fs * .32f), new Vector2(size.x * .6f, fs * 1.4f), al); t.font = _fontHeavy; t.horizontalOverflow = HorizontalWrapMode.Overflow; var o = t.gameObject.AddComponent<Outline>(); o.effectColor = dark; o.effectDistance = new Vector2(3, -3);
   if (sub != "") { var u = Label(f.transform, sub, Mathf.RoundToInt(fs * .36f), Color.white, new Vector2(x + 3, -fs * .72f), new Vector2(size.x * .6f, fs * .6f), al); u.horizontalOverflow = HorizontalWrapMode.Overflow; }
   return f.rectTransform;
  }

  RectTransform Tile(Transform parent, Sprite pic, string name, Vector2 pos, float s, Action click)
  {
   var f = Box(parent, "Tile", new Color(.05f, .09f, .24f, .88f), pos, new Vector2(s, s * 1.08f), 22); f.raycastTarget = true; var b = f.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => click());
   Box(f.transform, "Edge", new Color(1, .82f, .4f, .9f), new Vector2(0, -s * .54f + 3), new Vector2(s * .7f, 4), 2); Img(f.transform, "Pic", pic, Color.white, new Vector2(0, s * .12f), Vector2.one * s * .74f); var t = Label(f.transform, name, Mathf.RoundToInt(s * .18f), Color.white, new Vector2(0, -s * .37f), new Vector2(s, 30)); t.font = _fontHeavy; return f.rectTransform;
  }

  // ================= ホーム =================
  void ShowTitle()
  {
   Enter(Where.Home); _got = null; _sfx.Bgm(NaakoreSkin.Now(Kind.Home).Tex); Room(0);
   string my = NaakoreSkin.Now(Kind.Actor).Tex; _talkAt = V(P(450, 716), P(370, 905));
   _title = MakeScreen("Home");
   if (my != "") { _st.Preview(my, NaakoreStage.View.Home); StartCoroutine(HomeIdle()); }
   else { var h = Img(_back, "Hero", NaakoreModels.Pic(NaakoreSkin.Fist), Color.white, V(new Vector2(-270, -40), new Vector2(0, 150)), Vector2.one * V(560, 620)); StartCoroutine(FistRise(h.rectTransform)); }
   // キャラにさわると、しゃべる
   var hit = Img(_title, "Touch", null, new Color(0, 0, 0, 0), V(P(450, 440), P(350, 560)), V(new Vector2(560, 640), new Vector2(560, 800))); hit.raycastTarget = true; var hb = hit.gameObject.AddComponent<Button>(); hb.transition = Selectable.Transition.None;
   hb.onClick.AddListener(() => { if (my == "") return; React(my, true); _fg.Emit(_talkAt + V(new Vector2(0, 330), new Vector2(0, 420)), 14, new[] { Dot.Spark, Dot.Star }, NaakoreFxSkin.Gold, 520, 44, .8f, 300); });

   // 題名
   var logo = Label(_title, "なあ、これ　やろうぜ", V(38, 50), Color.white, V(P(460, 40), P(405, 142)), new Vector2(700, 80)); logo.font = _fontHeavy; var lo = logo.gameObject.AddComponent<Outline>(); lo.effectColor = NaakoreArt.Navy; lo.effectDistance = new Vector2(4, -4);
   var fist = Box(logo.transform, "Fist", NaakoreArt.Yellow, new Vector2(V(19.5f, 25), -1), V(34f, 44f) * Vector2.one, 11); Img(fist.transform, "Hands", NaakoreArt.Hands(), NaakoreArt.Navy, new Vector2(0, 1), V(29f, 38f) * Vector2.one); StartCoroutine(Pop(logo.rectTransform, .1f));
   CoinPill(_title, V(P(130, 40), P(136, 50)));
   MuteButton(_title, V(P(1376, 40), P(740, 50)));
   if (OnExit != null) Btn(_title, "もどる", new Color(.1f, .13f, .25f, .85f), Color.white, new Color(0, 0, 0, .3f), V(P(1256, 40), P(620, 50)), new Vector2(116, 44), 18, () => { _sfx.Play("tap"); Close(); });

   if (_port) { var sh = Box(_title, "Sheet", Deep, P(405, 1000 + 600), new Vector2(1600, 1200), 40); Box(_title, "SheetLine", new Color(1, .8f, .36f, 1), P(405, 1001), new Vector2(1540, 4), 2); }
   // 対戦
   var play = Banner(_title, "対戦", "CPUと 読み合い勝負！", NaakoreArt.Hex("F08A1C"), NaakoreArt.Hex("A8480A"), V(P(1105, 222), P(405, 1112)), V(new Vector2(600, 220), new Vector2(750, 172)), V(88, 76), () => { _sfx.Play("decide"); OpenLevels(); });
   var fp = Img(play, "Fist", NaakoreModels.Pic(NaakoreSkin.Fist), Color.white, V(new Vector2(185, 12), new Vector2(246, 12)), Vector2.one * V(250, 214)); StartCoroutine(Bob(fp.rectTransform, 5, 2.2f));
   // ガチャ
   var gc = Banner(_title, "ガチャ", "キャラ・きせかえ 全" + NaakoreBox.Total + "種", Pink, PinkD, V(P(1105, 438), P(405, 1296)), V(new Vector2(600, 160), new Vector2(750, 142)), V(66, 62), () => { _sfx.Play("decide"); ShowGacha(); });
   for (int i = 0; i < 4; i++) { var cp = Img(gc, "Star", StarPic(i + 1), Color.white, V(new Vector2(40 + i * 72, i % 2 * 16 - 8), new Vector2(92 + i * 78, i % 2 * 16 - 8)), Vector2.one * V(112, 116)); cp.transform.localRotation = Quaternion.Euler(0, 0, -14 + i * 9); StartCoroutine(Bob(cp.rectTransform, 4, 1.7f + i * .23f)); }
   StartCoroutine(Pop((RectTransform)play.parent, .15f)); StartCoroutine(Pop((RectTransform)gc.parent, .23f));
   // 小さいボタン
   var ch = NaakoreSkin.Now(Kind.Actor); float ts = V(124f, 116f); Action openHow = null; int no = 0;
   Func<Vector2> at = () => { int i = no++; return V(P(877 + i * 152, 612), P(738, 250 + i * 142)); };
   var tiles = new List<RectTransform> { Tile(_title, NaakoreSkin.Thumb(ch), "キャラ", at(), ts, () => { _sfx.Play("decide"); ShowChara(); }), Tile(_title, NaakoreSkin.Thumb(NaakoreSkin.Now(Kind.Card)), "きせかえ", at(), ts, () => { _sfx.Play("decide"); ShowKisekae(Kind.Card); }) };
   RectTransform bonus = null; bonus = Tile(_title, DotPic(Dot.Coin), "ボーナス", at(), ts, () => TakeBonus(bonus)); tiles.Add(bonus); if (NaakoreBox.BonusReady) { var bd = Img(bonus, "Badge", NaakoreArt.Circle(), NaakoreArt.Red, new Vector2(ts / 2 - 10, ts / 2 - 4), new Vector2(38, 38)); Label(bd.transform, "！", 24, Color.white, Vector2.zero, new Vector2(38, 38)); StartCoroutine(Bob(bd.rectTransform, 5, 1f)); }
   var ht = Tile(_title, NaakoreArt.Circle(), "あそびかた", at(), ts, () => { HideTalk(); if (openHow == null) openHow = Popup(HowPanel(), _title); openHow(); }); tiles.Add(ht); var hc = ht.Find("Pic").GetComponent<Image>(); hc.color = NaakoreArt.Hex("4E7BE8"); hc.rectTransform.sizeDelta *= .82f; Label(hc.transform, "？", Mathf.RoundToInt(ts * .44f), Color.white, Vector2.zero, Vector2.one * ts).font = _fontHeavy;
   for (int i = 0; i < tiles.Count; i++) StartCoroutine(Pop(tiles[i], .3f + i * .06f));
   Label(_title, NaakoreLines.Credit, V(13, 16), new Color(1, 1, 1, .7f), V(P(1105, 792), P(405, 1420)), new Vector2(V(680, 790), 22)); // 音源の利用規約で必要な表記
   if (AutoPlay) StartCoroutine(Later(3f, () => StartMatch(CpuLevel.Normal)));
  }

  void React(string id, bool talk) { _st.Pose(new[] { "win", "charge", "barrier", "attack" }[UnityEngine.Random.Range(0, 4)]); if (talk) Talk(0, id, new[] { "hello", "start", "charge", "win", "heal" }[UnityEngine.Random.Range(0, 5)]); }
  IEnumerator HomeIdle() { yield return new WaitForSecondsRealtime(1.2f); _st.Pose("charge"); while (true) { yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(9f, 15f)); if (_talk[0] == null) _st.Pose(UnityEngine.Random.value < .5f ? "charge" : "win"); } }

  void TakeBonus(RectTransform tile)
  {
   if (!NaakoreBox.TakeBonus()) { _sfx.Play("deny"); Toast("今日のボーナスは もう受け取ったよ"); return; }
   _sfx.Play("coin"); var bd = tile.Find("Badge"); if (bd != null) Destroy(bd.gameObject); _coinText.text = NaakoreBox.Coins.ToString("N0"); Toast("今日のボーナス　" + NaakoreBox.Bonus + "コイン！"); _fa.Emit(tile.anchoredPosition, 26, new[] { Dot.Coin }, NaakoreFxSkin.White, 900, 58, 1.3f, 1300, 90, 160);
  }

  /// <summary>強さをえらぶ</summary>
  void OpenLevels()
  {
   HideTalk();
   var box = Box(_title, "Levels", new Color(.05f, .09f, .24f, .98f), Vector2.zero, V(new Vector2(760, 560), new Vector2(720, 860)), 32); var hd = Label(box.transform, "どの強さと 勝負する？", V(32, 38), Color.white, new Vector2(0, V(228, 366)), new Vector2(660, 60)); hd.font = _fontHeavy;
   var lvs = new[] { CpuLevel.Weak, CpuLevel.Normal, CpuLevel.Strong, CpuLevel.Max }; var cs = new[] { "3FAE6A", "2F7FF0", "8A4FE0", "E0412F" }; var ds = new[] { "1F6E3E", "1A4FA0", "5628A0", "8E1C10" }; float st = V(102f, 158f);
   for (int k = 0; k < 4; k++)
   {
    var lv = lvs[k]; var b = Banner(box.transform, NaakoreCpu.LevelName(lv), "", NaakoreArt.Hex(cs[k]), NaakoreArt.Hex(ds[k]), new Vector2(0, V(138, 246) - k * st), V(new Vector2(640, 86), new Vector2(620, 134)), V(42, 54), () => { _sfx.Play("decide"); StartMatch(lv); });
    CoinLabel(b, "勝つと " + NaakoreBox.Prize(lv, true), new Vector2(V(190, 160), 0), V(24, 28));
   }
   Label(box.transform, "負けても 50コイン もらえるよ", V(18, 24), NaakoreArt.Hex("9FB0D6"), new Vector2(0, V(-250, -392)), new Vector2(600, 34)); var open = Popup(box.rectTransform, _title); open(); StartCoroutine(Pop(box.rectTransform, 0));
  }

  RectTransform HowPanel()
  {
   var box = Box(_title, "How", new Color(.05f, .09f, .24f, .98f), Vector2.zero, V(new Vector2(1000, 620), new Vector2(750, 1010)), 32); var hd = Label(box.transform, "あそびかた", 40, NaakoreArt.Yellow, new Vector2(0, V(258, 446)), new Vector2(600, 60)); hd.font = _fontHeavy;
   Label(box.transform,
    "<color=#F5A623>対戦</color>\n毎ラウンド、基本カード（バリア・溜める・攻撃）を1枚と、特殊カードを1枚まで、同時に伏せて出す。\n" +
    "・攻撃は、チャージを1つ使う\n・溜めている最中に攻撃されると、ライフ-1\n・バリアは、2回続けて出せない\n・相手のライフ3を、先に0にしたら勝ち\n特殊カードの効果は、ゲーム中の「効果シート」で見られるよ。\n\n" +
    "<color=#F5A623>コインとガチャ</color>\nコインは対戦と、1日1回のボーナスでたまる。ゲームの中だけのもので、お金はかからないよ。\nキャラやカード・場・演出・BGMが出る。出たものは「キャラ」と「きせかえ」で使えるよ。",
    V(23, 27), NaakoreArt.Hex("E6ECFA"), new Vector2(0, V(-28, -40)), V(new Vector2(910, 520), new Vector2(660, 860)), TextAnchor.UpperLeft);
   return box.rectTransform;
  }

  // ================= キャラをえらぶ =================
  Text _chName, _chNote;
  void ShowChara()
  {
   Enter(Where.Chara); Room(.72f); _talkAt = V(P(360, 762), P(405, 800)); _chara = MakeScreen("Chara");
   if (_port) { Box(_chara, "Lower", Deep, P(405, 826 + 700), new Vector2(1600, 1400), 40); }
   var hd = Label(_chara, "キャラをえらぶ", V(36, 42), NaakoreArt.Yellow, V(P(1060, 62), P(405, 62)), new Vector2(500, 60)); hd.font = _fontHeavy;
   _chName = Label(_chara, "", V(50, 54), Color.white, V(P(1060, 140), P(405, 872)), new Vector2(660, 70)); _chName.font = _fontHeavy;
   _chNote = Label(_chara, "", V(20, 24), NaakoreArt.Hex("C8D4F0"), V(P(1060, 188), P(405, 922)), new Vector2(720, 40));
   Btn(_chara, NaakoreVoice.Enabled ? "声 ON" : "声 OFF", new Color(.1f, .13f, .25f, .85f), NaakoreArt.Cream, new Color(0, 0, 0, .35f), V(P(80, 40), P(80, 62)), new Vector2(116, 48), 19, () =>
   {
    NaakoreVoice.Enabled = !NaakoreVoice.Enabled; _sfx.Play("tap"); foreach (var t in _chara.GetComponentsInChildren<Text>()) if (t.text.StartsWith("声 ")) t.text = NaakoreVoice.Enabled ? "声 ON" : "声 OFF";
   });
   for (int r = 0; r < 2; r++)
   {
    var kind = r == 0 ? Kind.Actor : Kind.Rival; var items = NaakoreSkin.Items(kind); var fr = new Image[items.Length];
    float cy = V(262f + r * 218, 966f + r * 188);
    Label(_chara, r == 0 ? "じぶん" : "あいて", 24, Color.white, V(P(1060, cy - 18), P(405, cy)), new Vector2(200, 32));
    for (int k = 0; k < items.Length; k++)
    {
     int n = k; var it = items[k]; bool has = NaakoreBox.Has(kind, k); float x = (k - (items.Length - 1) / 2f) * V(98f, 114f);
     var b = Box(_chara, "Chr", Color.white, V(P(1060 + x, cy + 82), P(405 + x, cy + 92)), V(new Vector2(92, 128), new Vector2(108, 142)), 16); b.raycastTarget = true; fr[k] = b;
     Img(b.transform, "Pic", NaakoreSkin.Thumb(it), has ? Color.white : new Color(.3f, .32f, .42f, 1), new Vector2(0, 14), Vector2.one * V(84, 98));
     Label(b.transform, it.Name, V(17, 19), has ? Color.white : NaakoreArt.Hex("7F8DB4"), new Vector2(0, V(-47, -54)), new Vector2(120, 28));
     if (!has) { var lk = Box(b.transform, "Lock", Pink, new Vector2(0, V(-18, -20)), new Vector2(V(74, 84), 24), 12); Label(lk.transform, "ガチャ", V(15, 17), Color.white, Vector2.zero, new Vector2(84, 24)); }
     var bt = b.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None;
     bt.onClick.AddListener(() =>
     {
      if (has) { _sfx.Play("pick"); NaakoreSkin.Set(kind, n); Mark(fr, n); } else { _sfx.Play("pick"); Toast("お試し中：" + it.Name + "は ガチャで仲間になるよ"); }
      if (it.Tex != "" || kind == Kind.Actor) PreviewChara(it.Tex, true);
     });
    }
    Mark(fr, NaakoreSkin.Index(kind));
   }
   Btn(_chara, "これで決まり", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, V(P(1060, 728), P(405, 1385)), V(new Vector2(300, 72), new Vector2(420, 78)), V(28, 32), () => { _sfx.Play("decide"); ShowTitle(); });
   PreviewChara(NaakoreSkin.Now(Kind.Actor).Tex, true);
  }

  static readonly Dictionary<string, string> CharaNote = new Dictionary<string, string> { { "navy", "いつも冷静。口数は少ない" }, { "red", "負けずぎらい。まっすぐ攻める" }, { "green", "のんびり明るい。遊ぶのが大好き" }, { "purple", "余裕たっぷり。読み合いの達人" }, { "sky", "まじめな努力家。絶対に負けたくない" }, { "gold", "ノリのいい姉御肌。勝負が大好き" } };
  void PreviewChara(string id, bool talk)
  {
   HideTalk(); _st.Preview(id); _chName.text = NaakoreLines.NameOf(id);
   string note; _chNote.text = CharaNote.TryGetValue(id, out note) ? note + "　<color=#8FA2CC>声：" + NaakoreLines.CastOf(id) + "</color>" : ""; if (id == "") return;
   if (talk) { _st.Pose(new[] { "win", "charge", "barrier", "attack" }[UnityEngine.Random.Range(0, 4)]); Talk(0, id, "hello"); }
  }

  // ================= きせかえ =================
  static readonly Kind[] Tabs = { Kind.Card, Kind.Mat, Kind.Fx, Kind.Hand, Kind.Home, Kind.Battle }; Kind _tab;
  void ShowKisekae(Kind tab)
  {
   Enter(Where.Skin); _tab = tab; Room(.8f); _title = MakeScreen("Kisekae"); if (tab != Kind.Battle) _sfx.Bgm(NaakoreSkin.Now(Kind.Home).Tex); else _sfx.Bgm(NaakoreSkin.Now(Kind.Battle).Tex);
   var hd = Label(_title, "きせかえ", V(36, 44), NaakoreArt.Yellow, V(P(720, 40), P(405, 50)), new Vector2(400, 60)); hd.font = _fontHeavy;
   Label(_title, "あつめた数 " + NaakoreBox.Count + " / " + NaakoreBox.Total, V(20, 22), Color.white, V(P(1270, 40), P(690, 50)), new Vector2(300, 40));
   Btn(_title, "ホームへ", new Color(.1f, .13f, .25f, .9f), Color.white, new Color(0, 0, 0, .35f), V(P(100, 40), P(92, 50)), new Vector2(140, 52), 22, () => { _sfx.Play("tap"); ShowTitle(); });
   for (int i = 0; i < Tabs.Length; i++) { var k = Tabs[i]; bool on = k == tab; float tw = V(200f, 126f); Btn(_title, NaakoreSkin.Titles[(int)k], on ? NaakoreArt.Yellow : NaakoreArt.Hex("22376B"), on ? NaakoreArt.Navy : Color.white, new Color(0, 0, 0, .35f), V(P(720 + (i - 2.5f) * (tw + 8), 104), P(405 + (i - 2.5f) * (tw + 6), 130)), new Vector2(tw, V(50, 62)), V(24, 23), () => { _sfx.Play("tap"); ShowKisekae(k); }); }
   var items = NaakoreSkin.Items(tab); int cols = V(items.Length > 16 ? 8 : 7, items.Length > 16 ? 5 : 4); float cw = V(1380f / cols, 780f / cols), pic = V(items.Length > 16 ? 122f : 136f, items.Length > 16 ? 112f : 142f), ch = pic + V(58f, 62f); int rows = (items.Length + cols - 1) / cols; var fr = new Image[items.Length]; float topY = V(150f, 196f);
   for (int n = 0; n < items.Length; n++)
   {
    int k = n; var it = items[n]; bool has = NaakoreBox.Has(tab, n); var pos = P(W / 2 + (n % cols - (cols - 1) / 2f) * cw, topY + ch / 2 + n / cols * (ch + 8));
    var f = Box(_title, "Item", Color.white, pos, new Vector2(cw - 10, ch), 18); f.raycastTarget = true; fr[n] = f; var pc = Img(f.transform, "Pic", NaakoreSkin.Thumb(it), has ? Color.white : new Color(.58f, .6f, .7f, 1), new Vector2(0, V(18, 20)), Vector2.one * pic);
    var nm = Label(f.transform, it.Name, V(18, 20), has ? Color.white : NaakoreArt.Hex("8796BE"), new Vector2(0, -ch / 2 + V(22, 24)), new Vector2(cw - 14, 30)); nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 12; nm.resizeTextMaxSize = V(18, 20);
    if (!it.Free) RankTag(f.transform, it.Rank, new Vector2(-(cw - 10) / 2 + (it.Rank == Rank.SEC ? 42 : 28), ch / 2 - 18), 17);
    if (NaakoreSkin.Moves(tab, it)) { var mv = Box(f.transform, "Move", NaakoreArt.Hex("FFD24A"), new Vector2((cw - 10) / 2 - 34, ch / 2 - 18), new Vector2(62, 26), 13); Label(mv.transform, "うごく", 16, NaakoreArt.Navy, Vector2.zero, new Vector2(62, 26)).font = _fontHeavy; }
    if (!has) { var lk = Box(f.transform, "Lock", Pink, new Vector2(0, V(8, 8)), new Vector2(100, 32), 16); Label(lk.transform, "おためし", 18, Color.white, Vector2.zero, new Vector2(92, 30)); }
    var bt = f.gameObject.AddComponent<Button>(); bt.transition = Selectable.Transition.None;
    bt.onClick.AddListener(() =>
    {
     if (!has && (tab == Kind.Home || tab == Kind.Battle)) { _sfx.Bgm(it.Tex); Mark(fr, k); Toast("♪ お試し中：「" + it.Name + "」は ガチャで手に入るよ"); return; }
     if (!has) { _sfx.Play("pick"); ShowTry(tab, k); return; }
     if (tab == Kind.Fx) SprayAt(it.Tex, pos + new Vector2(0, 10), 1);
     _sfx.Play("pick"); NaakoreSkin.Set(tab, k); Mark(fr, k); ApplySkin(); if (tab == Kind.Home || tab == Kind.Battle) _sfx.Bgm(it.Tex);
    });
   }
   Mark(fr, NaakoreSkin.Index(tab));
   if (tab == Kind.Card) Btn(_title, "じぶんの写真を カードにする", NaakoreArt.Hex("F0359A"), Color.white, new Color(0, 0, 0, .35f), V(P(720, 768), P(405, 1230)), V(new Vector2(480, 60), new Vector2(620, 92)), V(26, 36), () => { _sfx.Play("decide"); ShowPhoto(); });
   if (tab == Kind.Home || tab == Kind.Battle) Label(_title, "おすと流れるよ。曲：" + string.Join("・", items.Where(x => x.By != "").Select(x => x.By).Distinct().ToArray()) + "（OpenGameArt・CC0）", V(17, 18), NaakoreArt.Hex("B8C6EA"), V(P(720, 772), P(405, 1390)), new Vector2(V(1380, 790), 78));
   if (tab == Kind.Fx) Label(_title, "攻撃が当たったとき・ガードしたときに 飛びちるよ。おすと見られる", V(18, 20), NaakoreArt.Hex("B8C6EA"), V(P(720, 780), P(405, 1400)), new Vector2(V(1300, 790), 40));
  }

  // ================= お試し（まだ持っていない着せかえも、実際のテーブルで見られる） =================
  Kind _tryK; int _tryN;
  void ShowTry(Kind kind, int n)
  {
   bool stay = _where == Where.Try && NaakoreSkin.Peeking; Enter(Where.Try); _tryK = kind; _tryN = n; NaakoreSkin.Peek(kind, n); ApplySkin();
   _st.Back = false; _cam.enabled = true; CamGame(); if (!stay) { _camPos = _camPosTo; _camLook = _camLookTo; }
   var items = NaakoreSkin.Items(kind); var it = items[n]; bool has = NaakoreBox.Has(kind, n); _title = MakeScreen("Try");
   var top = Box(_title, "Top", new Color(.05f, .08f, .22f, .9f), V(P(720, 58), P(405, 96)), new Vector2(V(640, 700), V(92, 120)), 26);
   Label(top.transform, "お試し・" + NaakoreSkin.Titles[(int)kind], V(19, 22), NaakoreArt.Hex("B8C6EA"), new Vector2(0, V(26, 34)), new Vector2(400, 30));
   var nm = Label(top.transform, it.Name, V(36, 42), Color.white, new Vector2(0, V(-14, -16)), new Vector2(460, 56)); nm.font = _fontHeavy;
   if (!it.Free) RankTag(top.transform, it.Rank, new Vector2(-V(250, 275), 0), V(22, 24)); if (NaakoreSkin.Moves(kind, it)) { var mv = Box(top.transform, "Move", NaakoreArt.Hex("FFD24A"), new Vector2(V(250, 275), 0), new Vector2(86, 36), 18); Label(mv.transform, "うごく", 21, NaakoreArt.Navy, Vector2.zero, new Vector2(86, 36)).font = _fontHeavy; }
   for (int d = -1; d <= 1; d += 2) { int to = (n + d + items.Length) % items.Length; Btn(_title, d < 0 ? "＜" : "＞", new Color(.1f, .13f, .25f, .85f), Color.white, new Color(0, 0, 0, .35f), V(P(720 + d * 640, 405), P(405 + d * 358, 700)), new Vector2(72, 110), 38, () => { _sfx.Play("tap"); ShowTry(kind, to); }); }
   var nt = Box(_title, "Note", new Color(.05f, .08f, .22f, .85f), V(P(720, 696), P(405, 1232)), V(new Vector2(460, 38), new Vector2(560, 48)), 19); Label(nt.transform, has ? "もう持ってるよ" : "まだ持っていないよ。ガチャで手に入る", V(20, 25), Color.white, Vector2.zero, new Vector2(560, 36));
   Btn(_title, "もどる", NaakoreArt.Hex("22376B"), Color.white, new Color(0, 0, 0, .35f), V(P(590, 756), P(215, 1310)), V(new Vector2(240, 64), new Vector2(330, 84)), V(27, 32), () => { _sfx.Play("tap"); ShowKisekae(kind); });
   if (has) Btn(_title, "これにする", NaakoreArt.Yellow, NaakoreArt.Navy, NaakoreArt.Shadow, V(P(850, 756), P(595, 1310)), V(new Vector2(240, 64), new Vector2(330, 84)), V(27, 32), () => { _sfx.Play("decide"); NaakoreSkin.Unpeek(); NaakoreSkin.Set(kind, n); ApplySkin(); ShowKisekae(kind); });
   else Btn(_title, "ガチャへ", Pink, Color.white, PinkD, V(P(850, 756), P(595, 1310)), V(new Vector2(240, 64), new Vector2(330, 84)), V(27, 32), () => { _sfx.Play("decide"); ShowGacha(); });
   if (kind == Kind.Card || kind == Kind.Mat) StartCoroutine(TryLoading(it.Tex));
   if (kind == Kind.Card) TryCards(!stay); else if (kind == Kind.Mat) StartCoroutine(TryMat()); else if (kind == Kind.Hand) StartCoroutine(TryHand()); else if (kind == Kind.Fx) StartCoroutine(TryFx(it.Tex));
  }
  IEnumerator TryLoading(string tex)
  {
   if (NaakoreModels.Ready(tex)) yield break; var l = Label(_title, "読みこみ中…", 30, Color.white, V(P(720, 160), P(405, 210)), new Vector2(400, 50)); l.font = _fontHeavy; l.gameObject.AddComponent<Outline>().effectColor = NaakoreArt.Navy;
   while (l != null && !NaakoreModels.Ready(tex)) yield return Sec(.1f); if (l != null) Destroy(l.gameObject);
  }
  /// <summary>カード：表と裏をならべて、順番にふわっと持ち上げる</summary>
  void TryCards(bool fly)
  {
   var ids = V(new[] { "barrier", "charge", "attack", "pierce", "amp", "reflect", "heal", "swap", null, null }, new[] { "barrier", "charge", "attack", "pierce", "reflect", "heal", "swap", null, null }); int cols = V(5, 3);
   for (int i = 0; i < ids.Length; i++)
   {
    var c = NewCard(ids[i], i == ids.Length - 1); _discard.Add(c); var p = new Vector3((i % cols - (cols - 1) / 2f) * V(1.75f, 1.8f), .35f, V(1.15f, 2.3f) - i / cols * V(2.65f, 2.95f)); float s = V(1.25f, 1.34f);
    c.transform.localPosition = fly ? new Vector3(p.x, 3, -9) : p; c.transform.localRotation = Up(-14); c.transform.localScale = Vector3.one * s; if (fly) MoveTo(c, p, Up(-14), .45f, .8f, i * .05f, s); StartCoroutine(TryLift(c, p, i, ids.Length));
   }
  }
  IEnumerator TryLift(NaakoreCard3D c, Vector3 p, int i, int n)
  {
   yield return Sec(1.4f + i * .28f);
   while (c != null) { for (float t = 0; t < .9f && c != null; t += Time.unscaledDeltaTime) { float u = Mathf.Sin(t / .9f * Mathf.PI); c.transform.localPosition = p + Vector3.up * u * .9f; c.transform.localRotation = Up(-14 - 14 * u, Mathf.Sin(t / .9f * Mathf.PI * 2) * 16); yield return null; } if (c == null) yield break; c.transform.localPosition = p; c.transform.localRotation = Up(-14); yield return Sec(n * .28f + 1f); }
  }
  /// <summary>場：左右のはしまで、ゆっくり見わたす</summary>
  IEnumerator TryMat()
  {
   _camSpeed = 1.6f; for (float t = 0; ; t += Time.unscaledDeltaTime) { float x = Mathf.Sin(t * .6f) * V(2.6f, 4.4f), z = Mathf.Sin(t * .27f) * .8f; _camPosTo = CamGamePos + new Vector3(x, V(.4f, 0), z); _camLookTo = CamGameLook + new Vector3(x, 0, z + .8f); yield return null; }
  }
  /// <summary>手：見せてから、相手のこぶしとぶつける</summary>
  IEnumerator TryHand()
  {
   while (true)
   {
    ShowFist(Me, true); for (float t = 0; t < 2.4f; t += Time.unscaledDeltaTime) { float u = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / .35f), 3); PutFist(Me, new Vector3(Mathf.Sin(t * 1.6f) * .12f, 1.3f + Mathf.Sin(t * 3) * .08f, -8 + 7.1f * u), 1.55f); yield return null; }
    yield return BumpCo(0); yield return Sec(.1f);
   }
  }
  IEnumerator TryFx(string id) { yield return Sec(.25f); while (true) { SprayAt(id, V(new Vector2(0, 30), new Vector2(0, 120)), 1); _sfx.Play("hit", .35f, 1.1f); yield return Sec(1.7f); } }

  // ================= じぶんの写真 =================
  string _photoAt;
  void ShowPhoto()
  {
   Enter(Where.Photo); Room(.8f); _title = MakeScreen("Photo"); ApplySkin(); // 先に、写真入りのカードの絵を作っておく
   var hd = Label(_title, "じぶんの写真", V(36, 44), NaakoreArt.Yellow, V(P(720, 40), P(430, 50)), new Vector2(400, 60)); hd.font = _fontHeavy;
   Btn(_title, "もどる", new Color(.1f, .13f, .25f, .9f), Color.white, new Color(0, 0, 0, .35f), V(P(100, 40), P(92, 50)), new Vector2(140, 52), 22, () => { _sfx.Play("tap"); ShowKisekae(Kind.Card); });
   Label(_title, "カードをおして、背景にする写真をえらんでね", V(22, 28), Color.white, V(P(720, 88), P(405, 128)), new Vector2(790, 44));
   var ids = NaakoreModels.Cells; int cols = V(8, 5); float cw = V(166f, 158f), w = V(148f, 146f), h = w * NaakoreCard3D.H / NaakoreCard3D.W, top = V(120f, 176f), rh = h + V(76f, 100f); string at = _photoAt = NaakoreSkin.Cards;
   for (int n = 0; n < ids.Length; n++)
   {
    string id = ids[n], nm = id == "back_b" ? "基本カードのうら" : id == "back_s" ? "特殊カードのうら" : NaakoreCards.NameOf(id); int r = n / cols, inRow = Mathf.Min(cols, ids.Length - r * cols); bool has = NaakorePhoto.Has(id);
    var im = Img(_title, "Card", NaakoreModels.Pic(at, NaakoreModels.CardRect(id)), Color.white, P(W / 2 + (n % cols - (inRow - 1) / 2f) * cw, top + h / 2 + r * rh), new Vector2(w, h)); im.raycastTarget = true;
    var tg = Box(im.transform, "Tag", has ? NaakoreArt.Hex("F0359A") : NaakoreArt.Hex("22376B"), new Vector2(0, -h / 2 - 24), new Vector2(w - 8, 38), 19); Label(tg.transform, has ? "かえる" : "写真をえらぶ", 18, Color.white, Vector2.zero, new Vector2(w - 8, 36)).font = _fontHeavy;
    var b = im.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => { _sfx.Play("pick"); NaakorePhoto.Edit(id, nm); });
   }
   Label(_title, V("写真は この端末の中だけに保存されるよ（どこにも送りません）。対戦では 相手のカードにも この絵が出ます", "写真は この端末の中だけに保存されるよ（どこにも送りません）。\n対戦では 相手のカードにも この絵が出ます"), V(18, 22), NaakoreArt.Hex("B8C6EA"), V(P(720, 706), P(405, 1180)), new Vector2(V(1300, 780), 80));
   if (NaakorePhoto.Count > 0)
   {
    bool sure = false; Button cb = null; cb = Btn(_title, "ぜんぶ もとにもどす", NaakoreArt.Hex("22376B"), Color.white, new Color(0, 0, 0, .35f), V(P(720, 764), P(405, 1290)), new Vector2(V(340, 420), V(54, 72)), V(22, 28), () =>
    {
     if (sure) { _sfx.Play("decide"); NaakorePhoto.ClearAll(); return; } sure = true; _sfx.Play("tap"); cb.GetComponentInChildren<Text>().text = "ほんとに もどす？";
    });
   }
  }
  void PhotoChanged(string note)
  {
   if (this == null || _tableM == null) return; if (note != "") { Toast(note); return; }
   if (_title != null && _where == Where.Photo && _phase == Phase.Title) ShowPhoto(); else ApplySkin();
  }

  void RankTag(Transform p, Rank r, Vector2 pos, int fs) { var b = Box(p, "Rank", r == Rank.SEC ? NaakoreArt.Hex("FFD24A") : Color.white, pos, new Vector2((r == Rank.SEC ? 5.0f : r >= Rank.SR ? 2.7f : 2f) * fs + 4, fs * 1.5f + 4), 10); var i = Box(b.transform, "In", NaakoreSkin.RankColor(r), Vector2.zero, b.rectTransform.sizeDelta - new Vector2(4, 4), 8); var t = Label(i.transform, NaakoreSkin.RankShort[(int)r], fs, r == Rank.SEC ? NaakoreArt.Hex("FFE27A") : Color.white, Vector2.zero, new Vector2(140, fs * 1.6f)); t.font = _fontHeavy; }

  // ================= 演出の着せかえ =================
  /// <summary>対戦中：じぶんの攻撃・ガードに、選んだ演出を重ねる。at はどちらの場所か</summary>
  void SkinFx(int who, int at, float power)
  {
   if (who != Me) return; string id = NaakoreSkin.Now(Kind.Fx).Tex; if (id == "") return;
   Vector2 p; if (_st.On) p = _st.Head(at) + new Vector2(0, -190); else { var v = _cam.WorldToViewportPoint(_world.TransformPoint(SlotPos(at, 0))); var f = Full; p = new Vector2((v.x - .5f) * f.x, (v.y - .5f) * f.y); }
   SprayAt(id, p, power);
  }
  void SprayAt(string id, Vector2 p, float power)
  {
   var s = NaakoreFxSkin.Of(id); if (s == null) return; int n = Mathf.RoundToInt(s.N * power * (NaakoreBox.Calm ? .5f : 1)); var on = s.Glow ? _fg : _fa;
   on.Emit(p, n, s.Cells, s.Cols, s.Speed * Mathf.Sqrt(power), s.Size, s.Life, s.Grav, 90, 360, 1.7f, s.Sway, 20);
   var l = s.Light; l.a = .8f; _fg.Emit(p, 1, new[] { Dot.Soft }, new[] { l }, 0, 520 * power, .45f, 0, 90, 0, 0, 0, 0, 500); l.a = .9f; _fg.Emit(p, 1, new[] { Dot.Ring }, new[] { l }, 0, 120, .5f, 0, 90, 0, 0, 0, 0, 1300 * power);
   if (!s.Bang || power < .5f) return;
   // ビッグバン：虹の筋と、何重もの輪
   UiShake(26 * power); for (int i = 0; i < 5; i++) { var c = NaakoreFxSkin.Rainbow[i]; StartCoroutine(Later(.07f * i, () => _fg.Emit(p, 1, new[] { Dot.Ring }, new[] { c }, 0, 160, .8f, 0, 90, 0, 0, 0, 0, 2200))); }
   var r = NaakoreRays.On(_fg.transform.parent, Color.white, Color.white, true); r.rectTransform.anchoredPosition = p; r.transform.SetSiblingIndex(_over.GetSiblingIndex()); r.Spin = 60; r.Radius = 1100; StartCoroutine(RayPulse(r, .85f, .6f));
  }
  IEnumerator RayPulse(NaakoreRays r, float sec, float pow) { for (float t = 0; t < sec && r != null; t += Time.unscaledDeltaTime) { r.Power = pow * Mathf.Min(1, t * 9) * (1 - t / sec); yield return null; } if (r != null) Destroy(r.gameObject); }
 }
}
