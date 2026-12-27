// なあ、これ✊やろうぜ：着せかえ（カード・場・手・キャラ・演出・BGM）の一覧と、いま選んでいるもの
// 増やすときは、下の表のいちばん後ろに1行足す（途中に入れると、選んだものがずれる）。小さい絵は skins.png（0〜）・skins_cards.png（100〜）・pic_new（200〜。8×8）
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public enum Rank { C, R, SR, UR, SEC }

 public static class NaakoreSkin
 {
  public enum Kind { Card, Mat, Hand, Actor, Rival, Fx, Home, Battle }

  public sealed class Item
  {
   public readonly string Name, Tex, By; public readonly int Thumb; public readonly Color Edge; public readonly Rank Rank; public readonly bool Free;
   /// <summary>free：最初から持っている。by：BGMの作者</summary>
   public Item(string name, string tex, int thumb, Rank rank = Rank.C, bool free = false, string edge = "142C59", string by = "") { Name = name; Tex = tex; Thumb = thumb; Rank = rank; Free = free; Edge = NaakoreArt.Hex(edge); By = by; }
  }

  public static readonly string[] Titles = { "カード", "場", "手", "キャラ", "あいて", "演出", "ホーム曲", "バトル曲" };
  static readonly Item[][] All =
  {
   new[] { new Item("いつもの", "cards", 100, Rank.C, true), new Item("和柄", "cards_wa", 101, Rank.R), new Item("星空", "cards_hoshi", 102, Rank.R), new Item("ポップ", "cards_pop", 103), new Item("桜", "cards_sakura", 104, Rank.R), new Item("雪", "cards_yuki", 105), new Item("ネオン", "cards_neon", 106, Rank.SR), new Item("海", "cards_umi", 107), new Item("炎", "cards_honoo", 108, Rank.SR), new Item("ステンド", "cards_glass", 109, Rank.SR), new Item("宝石", "cards_gem", 110, Rank.SR), new Item("大理石", "cards_marble", 111, Rank.R), new Item("ドット絵", "cards_pixel", 112), new Item("レトロ", "cards_retro", 113),
    new Item("チェック", "cards_check", 200), new Item("キャンディ", "cards_candy", 201), new Item("もみじ", "cards_momiji", 202, Rank.R), new Item("音符", "cards_onpu", 203, Rank.R), new Item("稲妻", "cards_kaminari", 204, Rank.SR), new Item("黄金", "cards_kin", 205, Rank.SR), new Item("極彩", "cards_gokusai", 206, Rank.SEC) },
   new[] { new Item("いつもの", "table", 2, Rank.C, true), new Item("キャラ ピンク", "table_pink", 3, Rank.R, false, "4B2468"), new Item("キャラ スカイ", "table_sky", 4, Rank.R, false, "1B3A7A"),
    new Item("たたみ", "table_tatami", 207, Rank.C, false, "7C7F4A"), new Item("ピクニック", "table_picnic", 208, Rank.C, false, "2C5A1E"), new Item("喫茶店", "table_wood", 209, Rank.C, false, "3A2416"), new Item("なぎさ", "table_beach", 210, Rank.R, false, "B89664"), new Item("夜桜", "table_yozakura", 211, Rank.R, false, "0E1230"), new Item("雪あそび", "table_snow", 212, Rank.R, false, "9FB2D8"), new Item("ネオン街", "table_neon", 213, Rank.SR, false, "07070F"), new Item("溶岩", "table_lava", 214, Rank.SR, false, "160A08"), new Item("宇宙", "table_space", 215, Rank.SR, false, "0C0820"), new Item("金びょうぶ", "table_kinbyobu", 216, Rank.SR, false, "8A6420"), new Item("虹の銀河", "table_ginga", 217, Rank.SEC, false, "123A50"), new Item("ジャズバー", "table_bar", 242, Rank.SR, false, "1C0A06"), new Item("カジノ", "table_casino", 243, Rank.SR, false, "0A2A16"), new Item("ナイトクラブ", "table_club", 244, Rank.SR, false, "0A0A12") },
   new[] { new Item("いつもの", "fist", 5, Rank.C, true), new Item("ネイル", "fist_nail", 6, Rank.R), new Item("レースの手袋", "fist_glove", 7, Rank.SR) },
   // うごくイラストのキャラ（Data~/live_名前）
   new[] { new Item("ルリ", "navy", 8, Rank.UR, true, "3D62C8"), new Item("アカネ", "red", 9, Rank.UR, false, "D2343C"), new Item("ワカバ", "green", 10, Rank.UR, false, "2FA878"), new Item("スミレ", "purple", 11, Rank.UR, false, "8A63D8"), new Item("ミズキ", "sky", 1, Rank.UR, false, "3FA0E0"), new Item("コハク", "gold", 13, Rank.UR, false, "C8922A"), new Item("なし", "", 12, Rank.C, true, "46557F") },
   // 相手のキャラ（1つ目は、くじ引き）。持っていなくても選べる
   new[] { new Item("おまかせ", "", 15, Rank.C, true, "46557F"), new Item("ルリ", "navy", 8, Rank.UR, true, "3D62C8"), new Item("アカネ", "red", 9, Rank.UR, true, "D2343C"), new Item("ワカバ", "green", 10, Rank.UR, true, "2FA878"), new Item("スミレ", "purple", 11, Rank.UR, true, "8A63D8"), new Item("ミズキ", "sky", 1, Rank.UR, true, "3FA0E0"), new Item("コハク", "gold", 13, Rank.UR, true, "C8922A") },
   // 攻撃・ガードのときに飛びちるもの（NaakoreFxSkin）
   new[] { new Item("いつもの", "", 218, Rank.C, true), new Item("シャボン玉", "bubble", 219), new Item("落ち葉", "leaf", 220), new Item("桜吹雪", "sakura", 221, Rank.R), new Item("水しぶき", "water", 222, Rank.R), new Item("音符", "note", 223, Rank.R), new Item("雪の結晶", "snow", 224, Rank.R), new Item("雷", "bolt", 225, Rank.SR), new Item("業火", "fire", 226, Rank.SR), new Item("流れ星", "star", 227, Rank.SR), new Item("金貨", "gold", 228, Rank.SR), new Item("ビッグバン", "bang", 229, Rank.SEC) },
   new[] { new Item("いつもの", "title", 230, Rank.C, true), new Item("ボサノバ", "bossa", 231, Rank.C, false, "142C59", "SpringySpringo"), new Item("温泉の町", "onsen", 232, Rank.R, false, "142C59", "Kistol"), new Item("ローファイ", "lofi", 233, Rank.R, false, "142C59", "HoliznaCC0"), new Item("お琴", "koto", 234, Rank.SR, false, "142C59", "Tozan"), new Item("夜のバー", "blues", 245, Rank.SR, false, "142C59", "iamoneabe"), new Item("ジャズの街", "jazzcity", 246, Rank.R, false, "142C59", "Jolt Eagle"), new Item("カフェバー", "cafe", 247, Rank.C, false, "142C59", "OatCog"), new Item("ナイトクラブ", "club", 248, Rank.R, false, "142C59", "tricksntraps") },
   new[] { new Item("いつもの", "battle", 235, Rank.C, true), new Item("宇宙戦", "space", 236, Rank.C, false, "142C59", "MintoDog"), new Item("ジャズ", "jazz", 237, Rank.R, false, "142C59", "MintoDog"), new Item("スウィング", "swing", 238, Rank.R, false, "142C59", "G_P"), new Item("はげしい戦い", "hard", 239, Rank.SR, false, "142C59", "MintoDog"), new Item("ロック", "rock", 240, Rank.SR, false, "142C59", "HydroGene"), new Item("ボス琴", "bosskoto", 241, Rank.SR, false, "142C59", "G_P"), new Item("メロディックEDM", "espelhar", 249, Rank.SR, false, "142C59", "Fupi"), new Item("ヘビーEDM", "heavy", 250, Rank.SR, false, "142C59", "LowSociety"), new Item("エレクトロスウィング", "electont", 251, Rank.SR, false, "142C59", "G_P"), new Item("ファンキーハウス", "house", 252, Rank.R, false, "142C59", "Of Far Different Nature"), new Item("ツイストEDM", "twisted", 253, Rank.R, false, "142C59", "LowSociety") },
  };

  static readonly int[] _now = { -1, -1, -1, -1, -1, -1, -1, -1 };

  public static Item[] Items(Kind k) { return All[(int)k]; }

  // 見た目の確認用：アドレスに ?try=1.13,3.2 と付けると、その着せかえで始まる（保存はしない）
  static int Try(int kind)
  {
   string u = Application.absoluteURL ?? ""; int a = u.IndexOf("try="); if (a < 0) return -1;
   foreach (var s in u.Substring(a + 4).Split('&')[0].Split(',')) { var q = s.Split('.'); int x, y; if (q.Length == 2 && int.TryParse(q[0], out x) && int.TryParse(q[1], out y) && x == kind) return y; } return -1;
  }

  // お試し：選んだことにせず、見た目だけ変える（未入手のものも見られる）
  static int _peekK = -1, _peekN;
  public static bool Peeking { get { return _peekK >= 0; } }
  public static void Peek(Kind k, int n) { _peekK = (int)k; _peekN = n; }
  public static void Unpeek() { _peekK = -1; }
  /// <summary>保存してある、選んだもの（お試しや ?try= に左右されない）</summary>
  public static Item Saved(Kind k) { var a = All[(int)k]; return a[Mathf.Clamp(PlayerPrefs.GetInt("naakore_skin_" + (int)k, 0), 0, a.Length - 1)]; }

  public static int Index(Kind k)
  {
   int i = (int)k; if (i == _peekK) return _peekN;
   if (_now[i] < 0) { int d = Try(i); if (d >= 0) _now[i] = Mathf.Min(d, All[i].Length - 1); }
   if (_now[i] < 0) _now[i] = Mathf.Clamp(PlayerPrefs.GetInt("naakore_skin_" + i, 0), 0, All[i].Length - 1);
   return _now[i];
  }

  /// <summary>うごく場か（スーパーレア以上）</summary>
  public static bool Moves(Kind k, Item it) { return k == Kind.Mat && it.Rank >= Rank.SR; }

  public static Item Now(Kind k) { return All[(int)k][Index(k)]; }

  public static void Set(Kind k, int n)
  {
   int i = (int)k; _now[i] = Mathf.Clamp(n, 0, All[i].Length - 1);
   PlayerPrefs.SetInt("naakore_skin_" + i, _now[i]); PlayerPrefs.Save();
  }

  /// <summary>キャラの色（セリフの名札など）</summary>
  public static Item ActorOf(string id) { foreach (var i in All[(int)Kind.Actor]) if (i.Tex == id) return i; return All[(int)Kind.Actor][0]; }
  public static Color ColorOf(string id) { foreach (var i in All[(int)Kind.Actor]) if (i.Tex == id) return i.Edge; return NaakoreArt.Navy; }

  // よく使う名前（まだ読みこめていないスキンは、いつもの絵で出しておく）
  public static string Cards { get { string b = NaakoreModels.Or(Now(Kind.Card).Tex, "cards"); return _peekK == (int)Kind.Card ? b : NaakorePhoto.Atlas(b); } } // カードのお試し中は、写真を重ねない
  public static string CardsNormal { get { return Cards == "cards" ? "cards_n" : "cards_pat_n"; } }
  public static string Table { get { return NaakoreModels.Or(Now(Kind.Mat).Tex, "table"); } }
  /// <summary>こぶしの絵（UI用）</summary>
  public static string Fist { get { return Now(Kind.Hand).Tex; } }
  /// <summary>こぶしの立体</summary>
  public static string FistMesh { get { return Fist == "fist" ? "fist_me" : Fist; } }

  public static Sprite Thumb(Item it)
  {
   int n = it.Thumb; if (n >= 200) { n -= 200; return NaakoreModels.Pic("pic_new", new Rect(n % 8 / 8f, 1 - (n / 8 + 1) / 8f, 1 / 8f, 1 / 8f)); }
   n %= 100; return NaakoreModels.Pic(it.Thumb >= 100 ? "skins_cards" : "skins", new Rect(n % 4 / 4f, .75f - n / 4 * .25f, .25f, .25f));
  }

  // ---------- レア度 ----------
  public static readonly string[] RankShort = { "C", "R", "SR", "UR", "SECRET" }, RankLong = { "コモン", "レア", "スーパーレア", "ウルトラレア", "シークレットレア" };
  public static Color RankColor(Rank r) { return NaakoreArt.Hex(new[] { "8A97B8", "2F7FF0", "F2A21A", "F0359A", "2A1650" }[(int)r]); }
 }
}
