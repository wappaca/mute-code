// なあ、これ✊やろうぜ：スキン（カード・プレイマット・手の見た目）。選んだものは端末に保存する
// 絵は Resources/Naakore/Art3D。増やすときは、下の表に1行足して、skins.png（256pxの一覧）に小さい絵を足す
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public static class NaakoreSkin
 {
  public enum Kind { Card, Mat, Hand }

  public sealed class Item
  {
   public readonly string Name, Tex; public readonly int Thumb; public readonly Color Edge;
   public Item(string name, string tex, int thumb, string edge = "142C59") { Name = name; Tex = tex; Thumb = thumb; Edge = NaakoreArt.Hex(edge); }
  }

  public static readonly string[] Titles = { "カード", "プレイマット", "手" };
  static readonly Item[][] All =
  {
   new[] { new Item("いつもの", "cards", 0), new Item("ガールズ", "cards_girls", 1) },
   new[] { new Item("いつもの", "table", 2), new Item("ガールズ ピンク", "table_pink", 3, "4B2468"), new Item("ガールズ スカイ", "table_sky", 4, "1B3A7A") },
   new[] { new Item("いつもの", "fist", 5), new Item("ネイル", "fist_nail", 6), new Item("レースの手袋", "fist_glove", 7) },
  };

  static readonly int[] _now = { -1, -1, -1 };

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

  // よく使う名前
  public static string Cards { get { return Now(Kind.Card).Tex; } }
  public static string CardsNormal { get { return Cards == "cards" ? "cards_n" : Cards + "_n"; } }
  public static string Fan { get { return Cards == "cards" ? "fan" : "fan_girls"; } }
  /// <summary>こぶしの絵（UI用）</summary>
  public static string Fist { get { return Now(Kind.Hand).Tex; } }
  /// <summary>こぶしの立体</summary>
  public static string FistMesh { get { return Fist == "fist" ? "fist_me" : Fist; } }

  public static Sprite Thumb(Item it) { return NaakoreModels.Pic("skins", new Rect(it.Thumb % 4 / 4f, it.Thumb < 4 ? .5f : 0, .25f, .5f)); }
 }
}
