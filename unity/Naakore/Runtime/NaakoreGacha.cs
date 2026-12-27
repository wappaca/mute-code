// なあ、これ✊やろうぜ：ガチャの画面と、レア度ごとの演出（NaakoreTable の続き）
// 夜空から流れ星が降ってきて、割れると中身が出る。星の色でレア度が分かる（虹色＝ウルトラレア以上が確定）
// コモン＝軽く割れる／レア＝青い衝撃波／スーパーレア＝金の嵐／ウルトラレア＝ゲームが壊れる／シークレット＝壊れたあと、もう一度壊れる
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Got = RCJ.Games.Naakore.NaakoreBox.Got;
using Kind = RCJ.Games.Naakore.NaakoreSkin.Kind;

namespace RCJ.Games.Naakore
{
 public sealed partial class NaakoreTable
 {
  List<Got> _got; RectTransform _sky, _hero; NaakoreAurora _aurora; Image _dim; NaakoreRays _rays; bool _tap, _skip; Texture2D _shot; RectTransform _show;
  static readonly Dot[] Sparks = { Dot.Spark, Dot.Soft }, Party = { Dot.Paper, Dot.Star, Dot.Spark, Dot.Heart };

  /// <summary>宝石の星（コモン 白・レア 青・スーパーレア 金・ウルトラレア 虹・シークレット 黒と金）</summary>
  Sprite StarPic(int rank) { return NaakoreModels.Pic("pic_stars", new Rect(rank / 5f, 0, .2f, 1)); }
  static readonly Color[] StarCol = { NaakoreArt.Hex("DCE8FF"), NaakoreArt.Hex("4DA8FF"), NaakoreArt.Hex("FFC23D"), Color.white, NaakoreArt.Hex("FFB84D") };
  static readonly Color[][] StarDust = { new[] { Color.white, NaakoreArt.Hex("C8DAFF") }, NaakoreFxSkin.Blue, NaakoreFxSkin.Gold, NaakoreFxSkin.Rainbow, NaakoreFxSkin.Gold };
  /// <summary>流れ星が来る方向（右上）</summary>
  static readonly Vector2 FromSky = new Vector2(.56f, .83f);
  static WaitForSecondsRealtime Sec(float t) { return new WaitForSecondsRealtime(t); }
  /// <summary>動作確認・お試し用：アドレスに ?demo=ur などと付けると、そのレア度の演出だけ見られる（持ち物とコインは変わらない）</summary>
  static Rank? Demo { get { string u = Application.absoluteURL ?? ""; int i = u.IndexOf("demo="); if (i < 0) return null; switch (u.Substring(i + 5).Split('&', '#')[0]) { case "c": return Rank.C; case "r": return Rank.R; case "sr": return Rank.SR; case "ur": return Rank.UR; case "sec": return Rank.SEC; } return null; } }

  // ================= ガチャの入口 =================
  void ShowGacha()
  {
   Enter(Where.Gacha); _got = null; _sfx.Bgm("sky"); GachaBack(true); GachaUi(); StartCoroutine(SkyIdle());
  }

  Vector2 SkyLow { get { return new Vector2(0, V(560, 290)); } } Vector2 SkyHigh { get { return new Vector2(0, V(-560, -290)); } }
  void GachaBack(bool hero = false)
  {
   Img(_back, "Bg", null, NaakoreArt.Hex("0A0A2A"), Vector2.zero, new Vector2(3000, 3000)); _sky = Img(_back, "Sky", NaakoreModels.Pic("pic_sky"), Color.white, hero ? SkyLow : SkyHigh, new Vector2(1860, 2480)).rectTransform;
   _aurora = NaakoreAurora.On(_back, Color.white, true); _aurora.rectTransform.anchoredPosition = new Vector2(0, V(0, 180)); _rays = NaakoreRays.On(_back, Color.white, Color.white); _rays.Power = 0; StartCoroutine(Dust()); _hero = null;
   if (hero)
   {
    var m = V(P(410, 380), P(405, 500)); _hero = Node("Hero", _back, m, new Vector2(10, 10)); int[] rk = { 4, 1, 2, 3 }; Vector2[] at = { new Vector2(-205, 95), new Vector2(210, 130), new Vector2(175, -165), Vector2.zero }; float[] sz = { 190, 170, 200, 430 };
    for (int i = 0; i < 4; i++) { var st = Star(_hero, rk[i], at[i], sz[i] * V(1f, 1.12f)); st.localRotation = Quaternion.Euler(0, 0, i * 11 - 14); StartCoroutine(Bob(st, 9, 1.5f + i * .35f)); }
   }
   _dim = Img(_back, "Dim", null, new Color(.02f, 0, .06f, 0), Vector2.zero, new Vector2(3000, 3000));
  }
  /// <summary>光をまとった星</summary>
  RectTransform Star(Transform parent, int rank, Vector2 pos, float size)
  {
   var r = Node("Star", parent, pos, Vector2.one * size); var c = rank == 3 ? NaakoreArt.Hex("FF9CF0") : StarCol[rank]; c.a = .75f; Img(r, "Glow", DotPic(Dot.Soft), c, Vector2.zero, Vector2.one * size * 2.1f); Img(r, "Pic", StarPic(rank), Color.white, Vector2.zero, Vector2.one * size); return r;
  }
  /// <summary>待っているあいだも、小さな流れ星が流れる</summary>
  IEnumerator SkyIdle()
  {
   while (true)
   {
    yield return Sec(UnityEngine.Random.Range(.7f, 2.0f)); if (_hero == null) yield break; StartCoroutine(Mini(new Vector2(UnityEngine.Random.Range(-.2f, .75f) * W, UnityEngine.Random.Range(.15f, .6f) * H)));
    if (UnityEngine.Random.value < .5f) _bg.Emit(_hero.anchoredPosition, 7, Sparks, NaakoreFxSkin.Rainbow, 420, 46, 1.2f, 0, 90, 360, 1.4f, 0, 120);
   }
  }
  IEnumerator Mini(Vector2 p, float wide = 7)
  {
   var tr = NaakoreTrail.On(_back, NaakoreArt.Hex("BFD4FF"), wide); tr.Dir = FromSky; float d = UnityEngine.Random.Range(.55f, .9f), l = UnityEngine.Random.Range(180f, 340f);
   for (float t = 0; t < d && tr != null; t += Time.unscaledDeltaTime) { float u = t / d; tr.Head = p - FromSky * 620 * u; tr.Len = l * Mathf.Sin(u * Mathf.PI); tr.Power = Mathf.Sin(u * Mathf.PI); yield return null; }
   if (tr != null) Destroy(tr.gameObject);
  }

  void GachaUi()
  {
   _title = MakeScreen("Gacha"); CoinPill(_title, V(P(1300, 40), P(690, 50)));
   Btn(_title, "ホームへ", new Color(.1f, .08f, .25f, .9f), Color.white, new Color(0, 0, 0, .35f), V(P(100, 40), P(92, 50)), new Vector2(140, 52), 22, () => { _sfx.Play("tap"); ShowTitle(); });
   var hd = Label(_title, "星空ガチャ", V(60, 50), Color.white, V(P(1050, 128), P(405, 56)), new Vector2(500, 90)); hd.font = _fontHeavy; var o = hd.gameObject.AddComponent<Outline>(); o.effectColor = PinkD; o.effectDistance = new Vector2(5, -5);
   Label(_title, "ウルトラレア（キャラ）" + NaakoreBox.Rate[3] + "％　／　シークレット " + NaakoreBox.Rate[4] + "％", V(23, 26), NaakoreArt.Hex("FFE27A"), V(P(1050, 200), P(405, 1036)), new Vector2(760, 40));
   Label(_title, "あと <color=#FFFFFF>" + NaakoreBox.ToUr + "回</color> までに UR以上が確定　・　10回なら SR以上が1つ確定", V(19, 21), NaakoreArt.Hex("D8C4FF"), V(P(1050, 238), P(405, 1074)), new Vector2(790, 40));
   var one = Banner(_title, "1回", "", NaakoreArt.Hex("7A5BE0"), NaakoreArt.Hex("41259C"), V(P(1050, 330), P(210, 1180)), V(new Vector2(600, 118), new Vector2(360, 150)), V(54, 50), () => Draw(1)); CoinLabel(one, NaakoreBox.One.ToString(), V(new Vector2(170, 0), new Vector2(82, 0)), V(38, 36));
   var ten = Banner(_title, "10回", "", Pink, PinkD, V(P(1050, 478), P(600, 1180)), V(new Vector2(600, 140), new Vector2(360, 150)), V(62, 50), () => Draw(10)); CoinLabel(ten, NaakoreBox.Ten.ToString("N0"), V(new Vector2(170, 0), new Vector2(76, 0)), V(42, 36));
   Action open = null; Btn(_title, "出る確率と中身", new Color(.1f, .08f, .25f, .9f), Color.white, new Color(0, 0, 0, .35f), V(P(900, 620), P(210, 1306)), new Vector2(V(290, 360), 64), 26, () => { if (open == null) open = Popup(RatePanel(), _title); open(); });
   var cb = Btn(_title, "", new Color(.1f, .08f, .25f, .9f), Color.white, new Color(0, 0, 0, .35f), V(P(1200, 620), P(600, 1306)), new Vector2(V(290, 360), 64), 26, null); var ct = cb.GetComponentInChildren<Text>(); Action set = () => ct.text = NaakoreBox.Calm ? "演出：ひかえめ" : "演出：ド派手"; set(); cb.onClick.AddListener(() => { NaakoreBox.Calm = !NaakoreBox.Calm; _sfx.Play("tap"); set(); });
   Label(_title, "コインは対戦と、1日1回のボーナスでたまるよ（お金はかかりません）", V(17, 20), new Color(1, 1, 1, .7f), V(P(1050, 700), P(405, 1386)), new Vector2(780, 34)); if (Demo != null) Label(_title, "お試し：演出だけ再生（コインも持ち物も変わりません）", 20, NaakoreArt.Yellow, V(P(1050, 740), P(405, 1420)), new Vector2(780, 34));
  }

  RectTransform RatePanel()
  {
   var box = Box(_title, "Rates", new Color(.07f, .05f, .2f, .98f), Vector2.zero, V(new Vector2(1160, 690), new Vector2(770, 1240)), 32); float hh = V(345, 620); var hd = Label(box.transform, "出る確率と中身", 36, NaakoreArt.Yellow, new Vector2(0, hh - 46), new Vector2(600, 60)); hd.font = _fontHeavy; float y = hh - 92;
   for (int r = 4; r >= 0; r--)
   {
    var p = NaakoreBox.Pool((Rank)r); string s = string.Join("、", p.Select(x => (x.Kind == Kind.Actor ? "" : NaakoreSkin.Titles[(int)x.Kind] + "「") + x.Item.Name + (x.Kind == Kind.Actor ? "" : "」")).ToArray()); int fs = V(16, 19); float w = V(1080f, 700f); int rows = Mathf.CeilToInt(s.Length * fs * .97f / w); float h = rows * fs * 1.5f + 6;
    RankTag(box.transform, (Rank)r, new Vector2(-w / 2 + 50, y - 16), 18); var t = Label(box.transform, NaakoreSkin.RankLong[r] + "　<color=#FFE27A>" + NaakoreBox.Rate[r] + "％</color>　<size=17>全" + p.Count + "種・1つあたり " + (NaakoreBox.Rate[r] / p.Count).ToString("0.00") + "％</size>", 24, Color.white, new Vector2(60, y - 16), new Vector2(w - 60, 36), TextAnchor.MiddleLeft); t.rectTransform.anchoredPosition = new Vector2(75, y - 16); y -= 38;
    Label(box.transform, s, fs, NaakoreArt.Hex("CFC4F2"), new Vector2(0, y - h / 2), new Vector2(w, h), TextAnchor.UpperLeft); y -= h + V(8, 16);
   }
   Label(box.transform, "同じレア度の中は、どれも同じ確率です。10回引くと、10個目までにSR以上が出ていなければ、10個目がSR以上になります。100回以内に、必ずウルトラレア以上が1つ出ます。虹色の流れ星は、ウルトラレア以上のしるしです。\nかぶったら、コインが返ってきます（C " + NaakoreBox.Refund[0] + "・R " + NaakoreBox.Refund[1] + "・SR " + NaakoreBox.Refund[2] + "・UR " + NaakoreBox.Refund[3] + "・SECRET " + NaakoreBox.Refund[4] + "）", V(16, 19), Color.white, new Vector2(0, -hh + V(44, 82)), new Vector2(V(1080, 700), V(70, 140))); return box.rectTransform;
  }

  void Draw(int n)
  {
   if (_got != null) return; var g = NaakoreBox.Pull(n, Demo); if (g == null) { _sfx.Play("deny"); Toast("コインが たりないよ。対戦で ためよう！"); return; }
   _got = g; foreach (var x in g) { if (x.Kind == Kind.Card) NaakoreModels.Ready(x.Item.Tex.Replace("cards", "fan")); if (x.Kind == Kind.Mat) NaakoreModels.Ready(x.Item.Tex); if (x.Kind == Kind.Actor) NaakoreData.Get("live_" + x.Item.Tex); } // 絵を先に読みはじめる
   StopAllCoroutines(); StartCoroutine(DrawCo());
  }

  // ================= 引いたあとの流れ =================
  IEnumerator DrawCo()
  {
   _sfx.Play("decide"); Destroy(_title.gameObject); _title = null; if (_toast != null) Destroy(_toast.gameObject); StartCoroutine(Dust());
   _show = MakeScreen("Show"); var hit = Img(_show, "Tap", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(3000, 3000)); hit.raycastTarget = true; var hb = hit.gameObject.AddComponent<Button>(); hb.transition = Selectable.Transition.None; hb.onClick.AddListener(() => _tap = true);
   _skip = false; if (_got.Count > 1) Btn(_show, "スキップ", new Color(.1f, .08f, .25f, .85f), Color.white, new Color(0, 0, 0, .35f), V(P(1330, 44), P(720, 50)), new Vector2(150, 54), 22, () => { _skip = _tap = true; _sfx.Play("tap"); });
   yield return Starfall();
   for (int i = 0; i < _got.Count; i++)
   {
    var g = _got[i]; if (_skip && g.Rank < Rank.UR) continue; // とばしても、ウルトラレア以上は見せる
    yield return Reveal(g, i);
   }
   ShowGot(_got);
  }

  /// <summary>星が止まる場所と大きさ：1回ならまん中、10回なら10個ならぶ</summary>
  Vector2 Seat(int i) { return _got.Count == 1 ? Mid : V(P(720 + (i % 5 - 2) * 236, 290 + i / 5 * 270 + (i % 2) * 34), P(405 + (i % 2 == 0 ? -165 : 165), 268 + i / 2 * 218 + (i % 2) * 44)); }
  float SeatSize { get { return _got.Count == 1 ? V(380f, 450f) : V(190f, 210f); } }
  /// <summary>空で見える色。シークレットも、はじめは虹色</summary>
  static int Seen(Got g) { return Mathf.Min(3, (int)g.Rank); }

  /// <summary>空を見上げると、引いた数だけ流れ星が降ってくる</summary>
  IEnumerator Starfall()
  {
   var top = _got.Max(x => x.Rank); int n = _got.Count; bool sure = top >= Rank.UR;
   // 飾りの星が空へ飛んでいき、カメラが空を見上げる
   _sfx.Play("g_fall", .7f, 1.25f); var tr = NaakoreTrail.On(_back, Color.white, 46, true); tr.Dir = -FromSky; var h0 = _hero.anchoredPosition; _hero.SetAsLastSibling();
   for (float t = 0; t < 1.05f; t += Time.unscaledDeltaTime) { float u = t / 1.05f, e = Mathf.SmoothStep(0, 1, u); _sky.anchoredPosition = Vector2.Lerp(SkyLow, SkyHigh, e); if (_hero != null) { _hero.anchoredPosition = h0 + FromSky * 2300 * u * u; _hero.localScale = Vector3.one * (1 - u * .75f); tr.Head = _hero.anchoredPosition; tr.Len = 1200 * u; tr.Power = 1 - u * .5f; } yield return null; }
   Destroy(_hero.gameObject); Destroy(tr.gameObject); _hero = null;
   // 前ぶれ：確定なら、空いっぱいに虹色のオーロラ。スーパーレアなら金色
   for (int i = 0; i < 3; i++) StartCoroutine(Mini(new Vector2(UnityEngine.Random.Range(-.1f, .7f) * W, UnityEngine.Random.Range(.2f, .6f) * H)));
   if (top >= Rank.SR) { _aurora.Hue = sure; _aurora.C = NaakoreArt.Hex("FFC23D"); _sfx.Play(sure ? "g_rise" : "g_r", sure ? .8f : .5f); StartCoroutine(AuroraCo(sure ? 1.25f : .55f, sure ? 1.6f : .7f)); if (sure) for (int i = 0; i < 16; i++) { _bg.Emit(new Vector2(UnityEngine.Random.Range(-.5f, .5f) * W, UnityEngine.Random.Range(-.2f, .5f) * H), 6, Sparks, NaakoreFxSkin.Rainbow, 260, 60, 1.6f); yield return Sec(.11f); } }
   yield return Sec(sure ? .35f : .4f);
   // 降ってくる。いちばんレアな星は、最後に
   var order = Enumerable.Range(0, n).OrderBy(i => _got[i].Rank == top && top >= Rank.SR ? 1 : 0).ToList(); int k = 0, land = 0;
   foreach (int i in order)
   {
    bool star = _got[i].Rank == top && top >= Rank.SR; if (star && k > 0) yield return Sec(sure ? .75f : .3f); if (star && sure) { _sfx.Play("g_heart"); yield return Sec(.35f); }
    StartCoroutine(FallStar(i, star ? sure ? 1.15f : .8f : .58f, () => land++)); k++; if (!_skip) yield return Sec(star ? .3f : UnityEngine.Random.Range(.1f, .2f));
   }
   while (land < n) yield return null; yield return Sec(n > 1 ? .55f : .3f);
  }
  IEnumerator AuroraCo(float to, float d) { float a = _aurora.Power; for (float t = 0; t < d; t += Time.unscaledDeltaTime) { if (_aurora == null) yield break; _aurora.Power = Mathf.Lerp(a, to, t / d); yield return null; } if (_aurora != null) _aurora.Power = to; }

  IEnumerator FallStar(int i, float d, Action done)
  {
   int k = Seen(_got[i]); var to = Seat(i); float size = SeatSize; var tr = NaakoreTrail.On(_show, StarCol[k], size * (k >= 2 ? .42f : .3f), k == 3); tr.Dir = FromSky; tr.transform.SetSiblingIndex(1); var st = Star(_show, k, to, size); var from = to + FromSky * V(1250f, 1650f); _sfx.Play("g_fall", k >= 2 ? .9f : .45f, UnityEngine.Random.Range(.92f, 1.12f) * (k == 3 ? .7f : 1));
   for (float t = 0; t < d; t += Time.unscaledDeltaTime)
   {
    if (st == null) { done(); yield break; } float u = t / d, e = 1 - Mathf.Pow(1 - u, 1.7f); var p = Vector2.Lerp(from, to, e); st.anchoredPosition = p; st.localRotation = Quaternion.Euler(0, 0, (1 - e) * 540); st.localScale = Vector3.one * Mathf.Lerp(.55f, 1, e); tr.Head = p; tr.Len = Mathf.Lerp(1700, 420, e) * (k >= 2 ? 1.3f : 1);
    if (UnityEngine.Random.value < (k >= 2 ? .9f : .4f)) _fg.Emit(p, k >= 2 ? 3 : 1, Sparks, StarDust[k], 170, k >= 2 ? 52 : 36, .8f, 120); yield return null;
   }
   if (st == null) { done(); yield break; } st.anchoredPosition = to; st.localRotation = Quaternion.identity; st.localScale = Vector3.one; _sfx.Play("g_land", k >= 2 ? .9f : .5f, k == 3 ? 1 : UnityEngine.Random.Range(.9f, 1.25f)); UiShake(k == 3 ? 46 : k == 2 ? 22 : 7);
   var c = StarCol[k]; c.a = .9f; _fg.Emit(to, 1, new[] { Dot.Ring }, new[] { c }, 0, size * .5f, .55f, 0, 90, 0, 0, 0, 0, k >= 2 ? 1500 : 700); _fg.Emit(to, k == 3 ? 90 : k == 2 ? 40 : 12, Sparks, StarDust[k], k >= 2 ? 1200 : 620, 52, .9f, 200); if (k == 3) { Glare(Color.white, .5f); Rings(to, NaakoreFxSkin.Rainbow, 5, .08f); }
   done(); StartCoroutine(Bob(st, 6, 1.6f + i % 4 * .2f));
   for (float t = 0; t < .35f && tr != null; t += Time.unscaledDeltaTime) { tr.Power = 1 - t / .35f; tr.Len = 420 * (1 - t / .35f); yield return null; } if (tr != null) Destroy(tr.gameObject);
  }

  /// <summary>まだ割っていない星をならべる（from 番目から）。返すのは、次に割る星</summary>
  RectTransform LayStars(int from)
  {
   RectTransform first = null; var old = new List<GameObject>(); foreach (Transform c in _show) if (c.name == "Star") old.Add(c.gameObject); foreach (var o in old) { o.SetActive(false); Destroy(o); }
   for (int i = _got.Count - 1; i >= from; i--) { if (_skip && i != from) continue; var s = Star(_show, Seen(_got[i]), Seat(i), SeatSize); if (i == from) first = s; else { foreach (var im in s.GetComponentsInChildren<Image>()) { var c = im.color; c.a *= .28f; im.color = c; } s.SetSiblingIndex(1); } } return first;
  }

  /// <summary>星がガラスのように割れる</summary>
  void BreakStar(int rank, Vector2 p, float size)
  {
   _sfx.Play("g_break", 1, rank == 0 ? 1.15f : 1); var sh = NaakoreShards.On(_show, StarPic(rank).texture, Vector2.one * size, Vector2.zero, new Rect(rank / 5f, 0, .2f, 1), 6); sh.rectTransform.anchoredPosition = p; StartCoroutine(ShardFly(sh));
   _fg.Emit(p, 1, new[] { Dot.Soft }, new[] { new Color(1, 1, 1, .95f) }, 0, size * 1.6f, .32f, 0, 90, 0, 0, 0, 0, 900); _fa.Emit(p, 18 + rank * 14, new[] { Dot.Shard }, StarDust[rank], 1300, 46, 1.1f, 1500); _fg.Emit(p, 18 + rank * 16, Sparks, StarDust[rank], 1100, 54, .9f, 100);
  }
  IEnumerator ShardFly(NaakoreShards s) { for (s.T = 0; s != null && s.T < 1.6f; s.T += Time.unscaledDeltaTime) yield return null; if (s != null) Destroy(s.gameObject); }

  static readonly Vector2 Mid = new Vector2(0, 40);
  IEnumerator WaitTap(float max, bool gold = false)
  {
   _tap = false; float next = .5f;
   for (float t = 0; t < max && !_tap; t += Time.unscaledDeltaTime) { if (gold && t > next) { next = t + .45f; _fg.Emit(new Vector2(UnityEngine.Random.Range(-.45f, .45f) * W, UnityEngine.Random.Range(-.4f, .45f) * H), 16, Sparks, NaakoreFxSkin.Gold, 520, 52, 1f); _fa.Emit(new Vector2(UnityEngine.Random.Range(-W / 2, W / 2), H / 2 + 60), 3, new[] { Dot.Coin }, NaakoreFxSkin.White, 120, 58, 2.4f, 700, -90, 60); } yield return null; }
   _tap = false;
  }
  void Dimmer(float a) { if (_dim != null) StartCoroutine(DimCo(a)); }
  IEnumerator DimCo(float a) { var c = _dim.color; float a0 = c.a; for (float t = 0; t < .25f; t += Time.unscaledDeltaTime) { if (_dim == null) yield break; c.a = Mathf.Lerp(a0, a, t / .25f); _dim.color = c; yield return null; } if (_dim != null) { c.a = a; _dim.color = c; } }
  void Rings(Vector2 p, Color[] c, int n, float gap, float grow = 2400) { for (int i = 0; i < n; i++) { var q = c[i % c.Length]; StartCoroutine(Later(i * gap, () => _fg.Emit(p, 1, new[] { Dot.Ring }, new[] { q }, 0, 130, .75f, 0, 90, 0, 0, 0, 0, grow))); } }
  void Glare(Color c, float a) { Flash(c, NaakoreBox.Calm ? a * .35f : a); }

  /// <summary>星がまん中に来て、割れて、中身が出る</summary>
  IEnumerator Reveal(Got g, int no)
  {
   var r = g.Rank; int k = Seen(g); _tap = false; _rays.rectTransform.anchoredPosition = Mid; _rays.Hue = false; _rays.Power = r == Rank.C ? .10f : .2f; _rays.Spin = 7; _rays.A = StarCol[k]; _rays.B = Color.white; _rays.N = 14;
   var rt = LayStars(no); float big = V(380f, 450f); var p0 = rt.anchoredPosition; float s0 = SeatSize / big; rt.sizeDelta = Vector2.one * big; foreach (Transform c in rt) ((RectTransform)c).sizeDelta /= s0; Dimmer(r >= Rank.SR ? .55f : .3f);
   if (_got.Count > 1) for (float t = 0; t < .2f; t += Time.unscaledDeltaTime) { float e = 1 - Mathf.Pow(1 - t / .2f, 3); rt.anchoredPosition = Vector2.Lerp(p0, Mid, e); rt.localScale = Vector3.one * Mathf.Lerp(s0, 1, e); yield return null; }
   rt.anchoredPosition = Mid; rt.localScale = Vector3.one; var pic = rt.Find("Pic").GetComponent<Image>();
   // ひびが入る合図：レアほど長くふるえる
   _sfx.Play("g_crack", r == Rank.C ? .35f : .6f, 1.25f); yield return Tremble(rt, r == Rank.C ? .16f : r == Rank.R ? .3f : .5f, r == Rank.C ? 4 : 8);
   if (r >= Rank.SR)
   {
    _sfx.Play("g_stamp", .7f); Glare(k == 3 ? Color.white : NaakoreArt.Yellow, .4f); UiShake(20); Rings(Mid, StarDust[k], 3, .08f); _fg.Emit(Mid, 40, Sparks, StarDust[k], 1300, 64, .8f); _rays.B = NaakoreArt.Hex("FF9F2E"); _rays.Hue = k == 3; _rays.Power = .55f; _rays.Spin = 26; yield return Tremble(rt, r == Rank.SR ? .5f : .9f, 13);
    if (r == Rank.SEC) { _sfx.Play("g_break"); pic.sprite = StarPic(4); Glare(Color.white, .6f); UiShake(50); Rings(Mid, NaakoreFxSkin.Gold, 4, .07f); _fa.Emit(Mid, 60, new[] { Dot.Shard }, NaakoreFxSkin.Rainbow, 1700, 60, 1.2f, 1500); yield return Tremble(rt, .8f, 16); }
   }
   if (r >= Rank.UR) { yield return Collapse(g, rt); yield break; }
   Destroy(rt.gameObject); BreakStar((int)r, Mid, big); float hold = 1.1f;
   if (r == Rank.C) { _fa.Emit(Mid, 16, new[] { Dot.Paper }, NaakoreFxSkin.Rainbow, 760, 34, .9f, 900); _fg.Emit(Mid, 1, new[] { Dot.Ring }, new[] { new Color(1, 1, 1, .6f) }, 0, 120, .4f, 0, 90, 0, 0, 0, 0, 900); }
   else if (r == Rank.R) { hold = 1.7f; _sfx.Play("g_r"); Glare(NaakoreArt.Hex("6BC8FF"), .4f); UiShake(16); Rings(Mid, NaakoreFxSkin.Blue, 3, .1f, 1700); _fg.Emit(Mid, 60, new[] { Dot.Spark, Dot.Star }, NaakoreFxSkin.Blue, 1300, 58, 1.1f, 300); _rays.A = NaakoreArt.Hex("4DB8FF"); _rays.B = Color.white; _rays.Power = .5f; _rays.Spin = 18; }
   else { hold = 3.6f; StartCoroutine(GoldStorm()); }
   var card = ItemCard(g, Mid, r == Rank.SR); if (r == Rank.SR) StartCoroutine(Slam(card, .28f)); else StartCoroutine(Pop(card, 0));
   if (r == Rank.SR) StartCoroutine(Title("SUPER RARE", NaakoreFxSkin.Gold, V(300f, 480f), V(76, 92)));
   yield return Sec(r == Rank.SR ? .8f : .18f); yield return WaitTap(_got.Count == 1 ? 60 : hold, r == Rank.SR); Clean(cap: null); Dimmer(0); _st.Preview("");
  }

  void Clean(Image cap) { foreach (Transform c in _show) if (c.name != "Tap" && c.name != "Button") Destroy(c.gameObject); HideTalk(); }

  IEnumerator PopIn(RectTransform r, float d) { for (float t = 0; t < d && r != null; t += Time.unscaledDeltaTime) { r.localScale = Vector3.one * EaseOutBack(t / d); yield return null; } if (r != null) r.localScale = Vector3.one; }
  IEnumerator Tremble(RectTransform r, float d, float px) { var p = r.anchoredPosition; for (float t = 0; t < d; t += Time.unscaledDeltaTime) { float k = .35f + t / d; r.anchoredPosition = p + new Vector2(Mathf.Sin(t * 71), Mathf.Cos(t * 57)) * px * k; r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 49) * 5 * k); r.localScale = Vector3.one * (1 + .06f * k * Mathf.Sin(t * 23)); yield return null; } r.anchoredPosition = p; r.localRotation = Quaternion.identity; r.localScale = Vector3.one; }
  /// <summary>大きいところから、ドンとはまる</summary>
  IEnumerator Slam(RectTransform r, float d) { for (float t = 0; t < d && r != null; t += Time.unscaledDeltaTime) { float u = t / d; r.localScale = Vector3.one * Mathf.Lerp(3.2f, 1, u * u); r.localRotation = Quaternion.Euler(0, 0, (1 - u) * -14); yield return null; } if (r == null) yield break; r.localScale = Vector3.one; r.localRotation = Quaternion.identity; UiShake(30); }

  /// <summary>スーパーレア：金の嵐（輪・火花・いなずま・コインの雨）</summary>
  IEnumerator GoldStorm()
  {
   _sfx.Play("g_sr"); Glare(NaakoreArt.Hex("FFF1B0"), .8f); UiShake(48); _rays.Power = .95f; _rays.Spin = 42; _rays.N = 20; Rings(Mid, NaakoreFxSkin.Gold, 5, .09f); _fg.Emit(Mid, 130, new[] { Dot.Spark, Dot.Star, Dot.Soft }, NaakoreFxSkin.Gold, 2100, 84, 1.3f, 200);
   for (int i = 0; i < 9; i++)
   {
    if (i < 5) { var p = Mid + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(200, 420); _fg.Emit(p, 3, new[] { Dot.Bolt }, NaakoreFxSkin.Gold, 90, 430, .3f); _sfx.Play("hit", .35f, 1.3f); UiShake(22); }
    _fa.Emit(new Vector2(UnityEngine.Random.Range(-W / 2, W / 2), H / 2 + 60), 9, new[] { Dot.Coin }, NaakoreFxSkin.White, 260, 66, 2.2f, 900, -90, 80); yield return Sec(.16f);
   }
   _rays.Power = .6f;
  }

  /// <summary>文字が1つずつ落ちてきて並ぶ</summary>
  IEnumerator Title(string s, Color[] cols, float y, int fs, Transform on = null, float each = .045f)
  {
   float step = fs * .7f, x = -(s.Length - 1) / 2f * step; var root = Node("Letters", on ?? _show, new Vector2(0, y), new Vector2(10, 10));
   float fit = (W - 40) / (s.Length * step); if (fit < 1) root.localScale = Vector3.one * fit;
   for (int i = 0; i < s.Length; i++)
   {
    if (root == null) yield break; if (s[i] != ' ') { var t = Label(root, s[i].ToString(), fs, cols[i % cols.Length], new Vector2(x + i * step, 0), new Vector2(fs * 1.5f, fs * 1.5f)); t.font = _fontHeavy; var o = t.gameObject.AddComponent<Outline>(); o.effectColor = NaakoreArt.Hex("2A0A3A"); o.effectDistance = new Vector2(6, -6); StartCoroutine(Letter(t.rectTransform, i)); }
    yield return Sec(each);
   }
  }
  IEnumerator Letter(RectTransform r, int i) { var p = r.anchoredPosition; for (float t = 0; r != null; t += Time.unscaledDeltaTime) { float u = Mathf.Clamp01(t / .18f); r.localScale = Vector3.one * Mathf.Lerp(3.6f, 1, u); r.anchoredPosition = p + new Vector2(0, u < 1 ? 0 : Mathf.Sin((t - .18f) * 5 - i * .5f) * 7); yield return null; } }

  /// <summary>中身の札：絵・名前・レア度・NEW</summary>
  RectTransform ItemCard(Got g, Vector2 pos, bool big)
  {
   var size = V(new Vector2(560, 440), new Vector2(660, 620)) * (big ? 1.06f : 1); var rk = NaakoreSkin.RankColor(g.Rank); var root = Node("Item", _show, pos, size);
   Box(root, "Edge", g.Rank == Rank.SEC ? NaakoreArt.Hex("FFD24A") : Color.Lerp(rk, Color.white, .35f), Vector2.zero, size + new Vector2(14, 14), 40); Box(root, "Body", Color.Lerp(rk, NaakoreArt.Hex("0D1130"), .72f), Vector2.zero, size, 34);
   float ph = size.y - V(150, 190), py = V(48, 62); var hold = Node("Pic", root, new Vector2(0, py), new Vector2(size.x - 40, ph)); Image im;
   if (g.Kind == Kind.Card) { im = Img(hold, "P", NaakoreSkin.Thumb(g.Item), Color.white, Vector2.zero, Vector2.one * ph); StartCoroutine(Late(im, g.Item.Tex.Replace("cards", "fan"), null, new Vector2(size.x - 24, (size.x - 24) / 2))); }
   else if (g.Kind == Kind.Mat) { im = Img(hold, "P", NaakoreSkin.Thumb(g.Item), Color.white, Vector2.zero, Vector2.one * ph); float w = Mathf.Min(size.x - 50, ph * 4 / 3f); StartCoroutine(Late(im, g.Item.Tex, new Rect(.04f, .04f, .92f, .92f), new Vector2(w, w * .75f))); }
   else if (g.Kind == Kind.Hand) im = Img(hold, "P", NaakoreModels.Pic(g.Item.Tex), Color.white, Vector2.zero, Vector2.one * ph);
   else { im = Img(hold, "P", NaakoreSkin.Thumb(g.Item), Color.white, Vector2.zero, Vector2.one * ph); if (g.Kind == Kind.Home || g.Kind == Kind.Battle) StartCoroutine(Turn(im.rectTransform)); if (g.Kind == Kind.Fx) StartCoroutine(Later(.35f, () => SprayAt(g.Item.Tex, pos + new Vector2(0, py), 1))); }
   var nm = Label(root, "<size=" + V(20, 25) + "><color=#B8C6EA>" + NaakoreSkin.Titles[(int)g.Kind] + "</color></size>　" + g.Item.Name, V(38, 46), Color.white, new Vector2(0, -size.y / 2 + V(72, 92)), new Vector2(size.x - 30, 60)); nm.font = _fontHeavy; nm.horizontalOverflow = HorizontalWrapMode.Overflow;
   if (g.New) Label(root, "NEW！　「" + (g.Kind == Kind.Actor ? "キャラ" : "きせかえ") + "」で使えるよ", V(19, 24), NaakoreArt.Hex("FFE27A"), new Vector2(0, -size.y / 2 + V(30, 38)), new Vector2(size.x, 34)); else CoinLabel(root, "もう持ってる　+" + g.Back, new Vector2(0, -size.y / 2 + V(30, 38)), V(19, 24));
   RankTag(root, g.Rank, new Vector2(-size.x / 2 + (g.Rank == Rank.SEC ? 92 : 58), size.y / 2 - 6), V(28, 32)); return root;
  }
  /// <summary>大きい絵が読めたら、小さい絵と取りかえる</summary>
  IEnumerator Late(Image im, string name, Rect? r, Vector2 size) { for (float t = 0; t < 12 && !NaakoreModels.Ready(name); t += .1f) yield return Sec(.1f); if (im == null || !NaakoreModels.Ready(name)) yield break; im.sprite = NaakoreModels.Pic(name, r); im.rectTransform.sizeDelta = size; }
  IEnumerator Turn(RectTransform r) { for (float t = 0; r != null; t += Time.unscaledDeltaTime) { r.localRotation = Quaternion.Euler(0, 0, -t * 60); yield return null; } }

  // ================= ウルトラレア：ゲームが壊れる =================
  static readonly string[] Errs = { "エラー：レア度が 高すぎます", "夜空が こわれました", "画面が たえられません", "UI が 落ちました", "計算できない レアです", "もう だめです", "（これは演出です）", "すごいのが 来ます" };

  IEnumerator Grab() { yield return new WaitForEndOfFrame(); if (_shot != null) Destroy(_shot); _shot = ScreenCapture.CaptureScreenshotAsTexture(); }

  IEnumerator Collapse(Got g, RectTransform cap)
  {
   bool sec = g.Rank == Rank.SEC, calm = NaakoreBox.Calm; _sfx.Cut();
   // 1) 力をためて…止まる
   _sfx.Play("g_rise", .8f); StartCoroutine(GatherCo(1.9f, NaakoreFxSkin.Gold)); yield return Tremble(cap, 2.0f, 20); foreach (var s in _show.GetComponentsInChildren<Button>()) if (s.transform.parent != _show || s.name != "Tap") s.interactable = false;
   _rays.Power = 0; _fa.Clear(); _fg.Clear(); _bg.Clear(); _uiShake = 0; yield return Sec(.75f); // シーン…
   // 2) ガチャの画面そのものが、ばらばらと落ちていく
   _sfx.Play("g_crack"); UiShake(10); yield return Sec(.35f); var ui = _title; GachaUi(); foreach (var b in _title.GetComponentsInChildren<Button>()) b.enabled = false; _title.SetSiblingIndex(0); _dim.color = Color.clear; cap.SetAsFirstSibling();
   var falls = new List<RectTransform>(); foreach (RectTransform c in _title) falls.Add(c); yield return Sec(.3f); _sfx.Play("g_glitch", .55f);
   for (int i = 0; i < falls.Count; i++) { StartCoroutine(FallCo(falls[i], i * .1f)); if (i % 3 == 0) { float d = i * .1f; StartCoroutine(Later(d, () => { _sfx.Play("g_drop", .6f, UnityEngine.Random.Range(.8f, 1.2f)); UiShake(12); })); } }
   foreach (Transform c in _show) if (c.name == "Star") StartCoroutine(FallCo((RectTransform)c, UnityEngine.Random.Range(.5f, .95f))); yield return Sec(1.25f);
   // 3) 画面がバグる。エラーの札が次々に出る
   yield return Grab(); var black = Img(_over, "Black", null, new Color(.02f, 0, .05f, 1), Vector2.zero, new Vector2(4000, 4000)); var sl = NaakoreSlices.On(_over, _shot, Full); _sfx.Play("g_glitch"); int errs = calm ? 4 : sec ? 14 : 10;
   for (int i = 0; i < errs; i++) { sl.Power = calm ? .35f : .4f + i * .09f; ErrBox(Errs[i % Errs.Length], i); _sfx.Play("deny", .7f, 1 + i * .06f); UiShake(8 + i * 2); if (i == 6) _sfx.Play("g_glitch", .9f, .8f); yield return Sec(Mathf.Max(.09f, .34f - i * .035f)); }
   yield return Sec(.35f);
   // 4) ひびが入って…割れる
   yield return Shatter(black, 3, null);
   yield return Sec(.55f); for (int i = 0; i < 2; i++) { _sfx.Play("g_heart"); _fg.Emit(Vector2.zero, 1, new[] { Dot.Soft }, new[] { new Color(1, .35f, .6f, .5f) }, 0, 420, .7f, 0, 90, 0, 0, 0, 0, 260); yield return Sec(.95f); }
   if (sec)
   {
    // シークレット：まっ暗なはずの画面まで、もう一度割れる
    var tx = Label(_over, "……まだ 終わりじゃない", V(34, 36), NaakoreArt.Hex("FFE27A"), Vector2.zero, new Vector2(800, 80)); StartCoroutine(Pop(tx.rectTransform, 0)); yield return Sec(1.4f); Destroy(tx.gameObject);
    var gal = Img(_over, "Galaxy", NaakoreModels.Pic("pic_galaxy"), Color.white, Vector2.zero, Vector2.one * Mathf.Max(Full.x, Full.y) * 1.5f); _sfx.Play("g_rise"); Rings(Vector2.zero, NaakoreFxSkin.Rainbow, 8, .2f); for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime) { gal.rectTransform.localScale = Vector3.one * (1 + t * t * .5f); gal.rectTransform.localRotation = Quaternion.Euler(0, 0, t * t * 22); gal.color = new Color(1, 1, 1, Mathf.Clamp01(t * 1.5f)); if (UnityEngine.Random.value < .5f) _fg.Emit(Vector2.zero, 4, Sparks, NaakoreFxSkin.Rainbow, 2600, 60, .8f); yield return null; }
    yield return Grab(); Destroy(gal.gameObject); yield return Shatter(black, 2, NaakoreFxSkin.Rainbow); yield return Sec(.3f);
   }
   // 5) 光が集まって、大爆発
   _sfx.Play("g_rise"); StartCoroutine(GatherCo(2.0f, NaakoreFxSkin.Rainbow)); for (float t = 0; t < 2.2f; t += Time.unscaledDeltaTime) { UiShake(t * 12); if (UnityEngine.Random.value < .25f) _fg.Emit(Vector2.zero, 1, new[] { Dot.Soft }, new[] { new Color(1, .9f, 1, .5f) }, 0, 100 + t * 260, .3f); yield return null; }
   foreach (Transform c in _back) Destroy(c.gameObject); Clean(null); if (_title != null) { Destroy(_title.gameObject); _title = null; }
   Img(_back, "Bg", null, NaakoreArt.Hex(sec ? "05020F" : "2B0A4A"), Vector2.zero, new Vector2(4000, 4000)); if (sec) Img(_back, "Gal", NaakoreModels.Pic("pic_galaxy"), new Color(1, 1, 1, .8f), Vector2.zero, new Vector2(2600, 2600)); var glow = Img(_back, "Glow", DotPic(Dot.Soft), new Color(1, .5f, .85f, .8f), new Vector2(0, 160), new Vector2(2400, 2400));
   _rays = NaakoreRays.On(_back, Color.white, Color.white, true); _rays.N = 28; _rays.Spin = 34; _rays.Power = .95f; _rays.rectTransform.anchoredPosition = new Vector2(0, 160); var r2 = NaakoreRays.On(_back, Color.white, NaakoreArt.Hex("FFE27A")); r2.N = 11; r2.Spin = -22; r2.Power = .5f; r2.rectTransform.anchoredPosition = new Vector2(0, 160); _dim = Img(_back, "Dim", null, Color.clear, Vector2.zero, new Vector2(4000, 4000));
   foreach (Transform c in _over) Destroy(c.gameObject); _fg.Clear();
   _sfx.Play(sec ? "g_sec" : "g_ur"); UiShake(calm ? 40 : 110); StartCoroutine(WhiteOut(calm ? .5f : 1, 1.0f)); Rings(new Vector2(0, 160), NaakoreFxSkin.Rainbow, 8, .11f, 3000); _fg.Emit(new Vector2(0, 160), 220, new[] { Dot.Spark, Dot.Star, Dot.Soft }, NaakoreFxSkin.Rainbow, 2900, 110, 1.7f); _bg.Emit(new Vector2(0, 160), 160, Party, NaakoreFxSkin.Rainbow, 2300, 80, 2.4f, 300);
   // 6) 登場
   float ty = V(292f, 560f);
   if (g.Kind == Kind.Actor)
   {
    if (_port) Box(_show, "Sheet", new Color(.1f, .03f, .22f, 1), P(405, 1040 + 500), new Vector2(1600, 1000), 40).transform.SetAsFirstSibling(); // 上半身だけを見せる
    _talkAt = V(P(720, 640), P(405, 1002)); _st.Preview(g.Item.Tex, NaakoreStage.View.Reveal); _st.Pose("charge"); for (float t = 0; t < 1.15f; t += Time.unscaledDeltaTime) { _st.Glow = 1 - Mathf.Clamp01((t - .75f) / .4f); yield return null; } _st.Glow = 0; _st.Pose("win");
    StartCoroutine(Title("ULTRA RARE", NaakoreFxSkin.Rainbow, ty, V(96, 104), null, .07f)); _sfx.Play("g_stamp"); UiShake(40); yield return Sec(.75f);
    var col = g.Item.Edge; var pl = Box(_show, "Name", Color.white, V(P(720, 716), P(405, 1130)), V(new Vector2(640, 104), new Vector2(700, 150)), 30); Box(pl.transform, "In", col, Vector2.zero, pl.rectTransform.sizeDelta - new Vector2(10, 10), 26); var nm = Label(pl.transform, g.Item.Name, V(62, 84), Color.white, new Vector2(0, V(8, 14)), new Vector2(600, 110)); nm.font = _fontHeavy; var ol = nm.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, .5f); ol.effectDistance = new Vector2(4, -4);
    if (g.New) Label(pl.transform, "NEW！ 仲間になった", V(19, 26), Color.white, new Vector2(0, V(-34, -48)), new Vector2(500, 34)); else CoinLabel(pl.transform, "もう仲間　+" + g.Back, new Vector2(0, V(-34, -48)), V(19, 26)); StartCoroutine(Slam(pl.rectTransform, .22f)); yield return Sec(.3f); Talk(0, g.Item.Tex, "hello");
   }
   else { yield return Sec(.5f); var card = ItemCard(g, V(new Vector2(0, -60), new Vector2(0, 40)), true); StartCoroutine(Slam(card, .3f)); StartCoroutine(Title(sec ? "SECRET RARE" : "ULTRA RARE", sec ? NaakoreFxSkin.Gold : NaakoreFxSkin.Rainbow, V(ty + 20, ty - 60), V(100, 110), null, .07f)); _sfx.Play("g_stamp"); yield return Sec(.6f); }
   // 7) 花火。押すまで続く
   _tap = false; float next = 0, wait = 0; var hint = Label(_show, "タップで次へ", V(20, 26), new Color(1, 1, 1, .85f), V(P(720, 786), P(405, 1250)), new Vector2(400, 40)); StartCoroutine(Blink(hint));
   while (!(_tap && wait > 1.2f)) { if (wait < 1.2f) _tap = false; wait += Time.unscaledDeltaTime; next -= Time.unscaledDeltaTime; if (next <= 0) { next = calm ? 1.1f : .42f; var p = new Vector2(UnityEngine.Random.Range(-.45f, .45f) * W, UnityEngine.Random.Range(-.05f, .42f) * H); _bg.Emit(p, 34, new[] { Dot.Spark, Dot.Star }, NaakoreFxSkin.Rainbow, 900, 58, 1.2f, 260); _bg.Emit(p, 1, new[] { Dot.Ring }, new[] { NaakoreFxSkin.Rainbow[UnityEngine.Random.Range(0, 7)] }, 0, 90, .6f, 0, 90, 0, 0, 0, 0, 1000); _fa.Emit(new Vector2(UnityEngine.Random.Range(-W / 2, W / 2), H / 2 + 60), 10, new[] { Dot.Paper, Dot.Petal }, NaakoreFxSkin.Rainbow, 200, 40, 3f, 330, -90, 70, .4f, 90); } glow.rectTransform.localScale = Vector3.one * (1 + .06f * Mathf.Sin(wait * 4)); yield return null; }
   HideTalk(); _tap = false;
   // 8) 割れた画面が巻き戻って、ゲームが直る
   _sfx.Play("g_open"); yield return Grab(); Clean(null); _st.Preview(""); foreach (Transform c in _back) Destroy(c.gameObject); GachaBack(); _sfx.Bgm("sky"); StartCoroutine(WhiteOut(.55f, .5f));
   if (_got.Count > 1 && !_skip || true) { Toast("ゲームを 修理しました"); yield return Sec(.7f); }
   foreach (var s in _show.GetComponentsInChildren<Button>()) s.interactable = true;
  }

  IEnumerator GatherCo(float d, Color[] cols) { for (float t = 0; t < d; t += .07f) { _fg.Gather(Mid, 9, Sparks, cols, 1000, 54, Mathf.Max(.25f, .7f - t * .15f)); yield return Sec(.07f); } }

  /// <summary>部品が、かたむいて落ちていく</summary>
  IEnumerator FallCo(RectTransform r, float delay)
  {
   var p = r.anchoredPosition; float s = UnityEngine.Random.value < .5f ? 1 : -1; for (float t = 0; t < delay; t += Time.unscaledDeltaTime) { if (r == null) yield break; r.anchoredPosition = p + new Vector2(Mathf.Sin(t * 60 + p.x) * 2.5f, 0); yield return null; }
   for (float t = 0; t < .28f; t += Time.unscaledDeltaTime) { if (r == null) yield break; r.localRotation = Quaternion.Euler(0, 0, s * 16 * t / .28f); yield return null; }
   for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime) { if (r == null) yield break; r.anchoredPosition = p + new Vector2(s * 70 * t, -2600 * t * t); r.localRotation = Quaternion.Euler(0, 0, s * (16 + 120 * t)); yield return null; }
  }

  void ErrBox(string s, int i)
  {
   int fs = V(24, 27); var size = new Vector2(Mathf.Max(400, s.Length * fs + 90), 150); var lim = new Vector2((W - size.x) / 2, H / 2 - 130); var p = i == 0 ? Vector2.zero : new Vector2(UnityEngine.Random.Range(-lim.x, lim.x), UnityEngine.Random.Range(-lim.y, lim.y));
   var b = Box(_over, "Err", NaakoreArt.Hex("F2F3F8"), p, size, 14); Box(b.transform, "Bar", i % 3 == 2 ? NaakoreArt.Hex("7A2BD8") : NaakoreArt.Hex("D8283E"), new Vector2(0, 53), new Vector2(size.x, 44), 14); Label(b.transform, "なあこれ.exe　×", 19, Color.white, new Vector2(0, 53), new Vector2(size.x - 30, 30), TextAnchor.MiddleRight); Label(b.transform, s, fs, NaakoreArt.Hex("22283E"), new Vector2(0, -20), new Vector2(size.x - 20, 60)); StartCoroutine(PopIn(b.rectTransform, .1f)); b.transform.localRotation = Quaternion.Euler(0, 0, i > 3 ? UnityEngine.Random.Range(-9f, 9f) : 0);
  }

  /// <summary>いまの画面を写して、ひびを広げてから、こなごなにする</summary>
  IEnumerator Shatter(Image black, int hits, Color[] cols)
  {
   if (cols == null) yield return Grab(); foreach (Transform c in _over) if (c != black.transform) Destroy(c.gameObject);
   var sh = NaakoreShards.On(_over, _shot, Full, UnityEngine.Random.insideUnitCircle * 60); var ln = NaakoreShards.Lines.On(_over, sh); _uiShake = 0;
   for (int i = 1; i <= hits; i++) { _sfx.Play("g_crack", 1, 1.1f - i * .08f); float a = sh.Crack, b = i / (float)hits; UiShake(16 + i * 10); for (float t = 0; t < .12f; t += Time.unscaledDeltaTime) { sh.Crack = Mathf.Lerp(a, b, t / .12f); yield return null; } sh.Crack = b; yield return Sec(i == hits ? .3f : .42f); }
   _sfx.Play("g_shatter"); Glare(Color.white, .75f); UiShake(90); _fg.Emit(Vector2.zero, 90, new[] { Dot.Shard, Dot.Spark }, cols ?? new[] { Color.white, NaakoreArt.Hex("BFE6FF"), NaakoreArt.Hex("FFB0E0") }, 2300, 74, 1.5f, 1500); Destroy(ln.gameObject);
   for (sh.T = 0; sh.T < 2.1f; sh.T += Time.unscaledDeltaTime * (sh.T < .25f ? .45f : 1)) yield return null; Destroy(sh.gameObject);
  }

  IEnumerator WhiteOut(float a, float d) { var w = Img(_over, "White", null, new Color(1, 1, 1, a), Vector2.zero, new Vector2(4000, 4000)); for (float t = 0; t < d; t += Time.unscaledDeltaTime) { if (w == null) yield break; w.color = new Color(1, 1, 1, a * Mathf.Pow(1 - t / d, 1.6f)); yield return null; } if (w != null) Destroy(w.gameObject); }

  // ================= けっか =================
  void ShowGot(List<Got> got)
  {
   Enter(Where.Gacha); _got = got; _sfx.Bgm("sky"); GachaBack(); _dim.color = new Color(.04f, .01f, .12f, .55f); _title = MakeScreen("Got"); CoinPill(_title, V(P(1300, 40), P(690, 50)));
   var hd = Label(_title, "けっか", V(46, 52), Color.white, V(P(720, 52), P(405, got.Count == 1 ? 250 : 118)), new Vector2(400, 70)); hd.font = _fontHeavy; int n = got.Count; float cw = V(214f, 236f), ch = V(250f, 262f); int cols = V(5, 3);
   for (int i = 0; i < n; i++)
   {
    var g = got[i]; int row = i / cols, inRow = Mathf.Min(cols, n - row * cols); var pos = n == 1 ? V(P(720, 360), P(405, 560)) : P(W / 2 + (i % cols - (inRow - 1) / 2f) * (cw + 12), V(228f, 300f) + row * (ch + 14)); var rk = NaakoreSkin.RankColor(g.Rank);
    if (g.Rank >= Rank.SR) { var ry = NaakoreRays.On(_title, g.Rank == Rank.SR ? NaakoreArt.Yellow : Color.white, Color.white, g.Rank >= Rank.UR); ry.Radius = 210; ry.Power = .75f; ry.N = 12; ry.rectTransform.anchoredPosition = pos; }
    var f = Box(_title, "Got", g.Rank == Rank.SEC ? NaakoreArt.Hex("FFD24A") : Color.Lerp(rk, Color.white, .3f), pos, new Vector2(cw, ch), 22); Box(f.transform, "In", Color.Lerp(rk, NaakoreArt.Hex("0D1130"), .7f), Vector2.zero, new Vector2(cw - 10, ch - 10), 18); float ps = V(140f, 152f); Img(f.transform, "Pic", NaakoreSkin.Thumb(g.Item), Color.white, new Vector2(0, 22), Vector2.one * ps);
    var nm = Label(f.transform, g.Item.Name, 22, Color.white, new Vector2(0, -ch / 2 + 52), new Vector2(cw - 14, 30)); nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 13; nm.resizeTextMaxSize = 22; if (g.New) Label(f.transform, "NEW！", 19, NaakoreArt.Hex("FFE27A"), new Vector2(0, -ch / 2 + 24), new Vector2(cw, 28)).font = _fontHeavy; else CoinLabel(f.transform, "+" + g.Back, new Vector2(0, -ch / 2 + 24), 18);
    RankTag(f.transform, g.Rank, new Vector2(-cw / 2 + (g.Rank == Rank.SEC ? 52 : 34), ch / 2 - 10), 20); StartCoroutine(Pop(f.rectTransform, i * .05f));
   }
   float by = n == 1 ? V(620f, 900f) : V(706f, 1376f); int again = n; var ag = Banner(_title, "もう1度", "", Pink, PinkD, V(P(890, by), P(590, by)), V(new Vector2(320, 90), new Vector2(370, 100)), 38, () => { _got = null; Destroy(_title.gameObject); ShowGacha(); Draw(again); }); CoinLabel(ag, (again == 10 ? NaakoreBox.Ten : NaakoreBox.One).ToString("N0"), V(new Vector2(88, 0), new Vector2(105, 0)), V(26, 30)); var hm = Banner(_title, "もどる", "", NaakoreArt.Hex("3B4C86"), NaakoreArt.Hex("1A2550"), V(P(550, by), P(220, by)), V(new Vector2(320, 90), new Vector2(340, 100)), 38, () => { _sfx.Play("tap"); ShowGacha(); }, false);
   _sfx.Play("coin", .5f); if (got.Any(x => x.Rank >= Rank.UR)) _fa.Emit(new Vector2(0, H / 2 + 40), 50, new[] { Dot.Paper }, NaakoreFxSkin.Rainbow, 500, 40, 3.5f, 260, -90, 160, .4f, 90, 300);
  }
 }
}
