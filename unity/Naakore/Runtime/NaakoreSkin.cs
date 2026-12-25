// なあ、これ✊やろうぜ：スキン（カード・プレイマット・手の見た目）。選んだものは端末に保存する
// 絵は Resources/Naakore/Art3D。増やすときは、下の表に1行足して、skins.png（カードは skins_cards.png、256pxずつ4×4の一覧。番号は100から）に小さい絵を足す
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public static class NaakoreSkin
 {
  public enum Kind { Card, Mat, Hand, Actor, Rival }

  public sealed class Item
  {
   public readonly string Name, Tex; public readonly int Thumb; public readonly Color Edge;
   public Item(string name, string tex, int thumb, string edge = "142C59") { Name = name; Tex = tex; Thumb = thumb; Edge = NaakoreArt.Hex(edge); }
  }

  public static readonly string[] Titles = { "カード", "プレイマット", "手" };
  static readonly Item[][] All =
  {
   new[] { new Item("いつもの", "cards", 100), new Item("和柄", "cards_wa", 101), new Item("星空", "cards_hoshi", 102), new Item("ポップ", "cards_pop", 103), new Item("桜", "cards_sakura", 104), new Item("雪", "cards_yuki", 105), new Item("ネオン", "cards_neon", 106), new Item("海", "cards_umi", 107), new Item("炎", "cards_honoo", 108), new Item("ステンド", "cards_glass", 109), new Item("宝石", "cards_gem", 110), new Item("大理石", "cards_marble", 111), new Item("ドット絵", "cards_pixel", 112), new Item("レトロ", "cards_retro", 113) },
   new[] { new Item("いつもの", "table", 2), new Item("キャラ ピンク", "table_pink", 3, "4B2468"), new Item("キャラ スカイ", "table_sky", 4, "1B3A7A") },
   new[] { new Item("いつもの", "fist", 5), new Item("ネイル", "fist_nail", 6), new Item("レースの手袋", "fist_glove", 7) },
   // 立体キャラ（Chr/chr_名前）。タイトルの「キャラをえらぶ」で選ぶ
   new[] { new Item("ルリ", "navy", 8, "3D62C8"), new Item("アカネ", "red", 9, "D2343C"), new Item("ワカバ", "green", 10, "2FA878"), new Item("スミレ", "purple", 11, "8A63D8"), new Item("ミズキ", "sky", 1, "3FA0E0"), new Item("コハク", "gold", 13, "C8922A"), new Item("なし", "", 12, "46557F") },
   // 相手のキャラ（1つ目は、くじ引き）
   new[] { new Item("おまかせ", "", 15, "46557F"), new Item("ルリ", "navy", 8, "3D62C8"), new Item("アカネ", "red", 9, "D2343C"), new Item("ワカバ", "green", 10, "2FA878"), new Item("スミレ", "purple", 11, "8A63D8"), new Item("ミズキ", "sky", 1, "3FA0E0"), new Item("コハク", "gold", 13, "C8922A") },
  };

  static readonly int[] _now = { -1, -1, -1, -1, -1 };

  public static Item[] Items(Kind k) { return All[(int)k]; }

  public static int Index(Kind k)
  {
   int i = (int)k;
   if (_now[i] < 0) _now[i] = Mathf.Clamp(PlayerPrefs.GetInt("naakore_skin_" + i, 0), 0, All[i].Length - 1);
   return _now[i];
  }

  public static Item Now(Kind k) { return All[(int)k][Index(k)]; }

  public static void Set(Kind k, int n)
  {
   int i = (int)k; _now[i] = Mathf.Clamp(n, 0, All[i].Length - 1);
   PlayerPrefs.SetInt("naakore_skin_" + i, _now[i]); PlayerPrefs.Save();
  }

  /// <summary>キャラの色（セリフの名札など）</summary>
  public static Item ActorOf(string id) { foreach (var i in All[(int)Kind.Actor]) if (i.Tex == id) return i; return All[(int)Kind.Actor][0]; }
  public static Color ColorOf(string id) { foreach (var i in All[(int)Kind.Actor]) if (i.Tex == id) return i.Edge; return NaakoreArt.Navy; }

  // よく使う名前
  public static string Cards { get { return Now(Kind.Card).Tex; } }
  public static string CardsNormal { get { return Cards == "cards" ? "cards_n" : "cards_pat_n"; } }
  public static string Fan { get { return Cards.Replace("cards", "fan"); } }
  /// <summary>こぶしの絵（UI用）</summary>
  public static string Fist { get { return Now(Kind.Hand).Tex; } }
  /// <summary>こぶしの立体</summary>
  public static string FistMesh { get { return Fist == "fist" ? "fist_me" : Fist; } }

  public static Sprite Thumb(Item it) { int n = it.Thumb % 100; return NaakoreModels.Pic(it.Thumb >= 100 ? "skins_cards" : "skins", new Rect(n % 4 / 4f, .75f - n / 4 * .25f, .25f, .25f)); }
 }
}
