// なあ、これ✊やろうぜ：持ち物とガチャのくじ引き。コインはゲームの中だけのもので、対戦でたまる（お金は使わない）
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Kind = RCJ.Games.Naakore.NaakoreSkin.Kind;

namespace RCJ.Games.Naakore
{
 public static class NaakoreBox
 {
  public const int One = 100, Ten = 1000, Ceiling = 100, Bonus = 300, StartCoins = 3000;
  /// <summary>出る確率（％）：コモン・レア・スーパーレア・ウルトラレア・シークレット</summary>
  public static readonly float[] Rate = { 57.5f, 28, 12, 2, .5f };
  /// <summary>かぶったときに返ってくるコイン</summary>
  public static readonly int[] Refund = { 5, 10, 30, 200, 500 };
  static readonly Kind[] Kinds = { Kind.Actor, Kind.Card, Kind.Mat, Kind.Hand, Kind.Fx, Kind.Home, Kind.Battle };

  public sealed class Got { public Kind Kind; public int Index; public NaakoreSkin.Item Item; public bool New; public int Back; public Rank Rank { get { return Item.Rank; } } }

  static HashSet<string> _own;
  static string Key(Kind k, NaakoreSkin.Item i) { return (int)k + ":" + i.Tex; }

  static HashSet<string> Own
  {
   get
   {
    if (_own != null) return _own;
    _own = new HashSet<string>(PlayerPrefs.GetString("naakore_own", "").Split(',').Where(x => x != ""));
    if (!PlayerPrefs.HasKey("naakore_coin"))
    {
     // はじめて：コインを配る。前から使っていた着せかえは、そのまま持っていることにする
     PlayerPrefs.SetInt("naakore_coin", StartCoins);
     foreach (var k in Kinds) if (!NaakoreSkin.Saved(k).Free) _own.Add(Key(k, NaakoreSkin.Saved(k)));
     Save();
    }
    return _own;
   }
  }
  static void Save() { PlayerPrefs.SetString("naakore_own", string.Join(",", _own.ToArray())); PlayerPrefs.Save(); }

  public static int Coins { get { var o = Own; return PlayerPrefs.GetInt("naakore_coin", 0); } private set { PlayerPrefs.SetInt("naakore_coin", value); } }
  /// <summary>ウルトラレア以上が確定するまで、あと何回</summary>
  public static int ToUr { get { return Ceiling - PlayerPrefs.GetInt("naakore_pity", 0); } }
  public static bool Has(Kind k, int n) { var i = NaakoreSkin.Items(k)[n]; return i.Free || Own.Contains(Key(k, i)); }
  public static int Count { get { return Kinds.Sum(k => Enumerable.Range(0, NaakoreSkin.Items(k).Length).Count(n => !NaakoreSkin.Items(k)[n].Free && Has(k, n))); } }
  public static int Total { get { return Kinds.Sum(k => NaakoreSkin.Items(k).Count(i => !i.Free)); } }

  public static void Add(int coins) { Coins = Coins + coins; PlayerPrefs.Save(); }

  // ---------- 1日1回のボーナス ----------
  static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }
  public static bool BonusReady { get { return PlayerPrefs.GetString("naakore_day", "") != Today; } }
  public static bool TakeBonus() { if (!BonusReady) return false; PlayerPrefs.SetString("naakore_day", Today); Add(Bonus); return true; }

  /// <summary>対戦のごほうび</summary>
  public static int Prize(CpuLevel lv, bool win) { return !win ? 50 : lv == CpuLevel.Weak ? 100 : lv == CpuLevel.Normal ? 150 : lv == CpuLevel.Strong ? 200 : 300; }

  // ---------- くじ引き ----------
  static List<Got> _pool;
  public static List<Got> Pool(Rank r)
  {
   if (_pool == null) { _pool = new List<Got>(); foreach (var k in Kinds) for (int n = 0; n < NaakoreSkin.Items(k).Length; n++) { var i = NaakoreSkin.Items(k)[n]; if (!i.Free) _pool.Add(new Got { Kind = k, Index = n, Item = i }); } }
   return _pool.Where(x => x.Rank == r).ToList();
  }

  /// <summary>レア度を決める。from より下は出さない</summary>
  public static Rank Roll(Rank from, float u)
  {
   float sum = 0; for (int i = (int)from; i < 5; i++) sum += Rate[i];
   u *= sum; for (int i = (int)from; i < 5; i++) { u -= Rate[i]; if (u < 0) return (Rank)i; }
   return Rank.C < from ? from : Rank.C;
  }

  /// <summary>n回引く。コインが足りなければ null。demo は演出を見るだけ（コインも持ち物も変わらない）</summary>
  public static List<Got> Pull(int n, Rank? demo = null)
  {
   int cost = n == 10 ? Ten : One * n; if (demo == null && Coins < cost) return null;
   var o = Own; int pity = PlayerPrefs.GetInt("naakore_pity", 0); var res = new List<Got>();
   for (int i = 0; i < n; i++)
   {
    pity++;
    var r = Roll(Rank.C, UnityEngine.Random.value);
    if (n == 10 && i == 9 && res.All(x => x.Rank < Rank.SR) && r < Rank.SR) r = Roll(Rank.SR, UnityEngine.Random.value); // 10回なら、スーパーレア以上が1つは出る
    if (pity >= Ceiling && r < Rank.UR) r = Rank.UR;
    if (demo != null) r = i == n - 1 ? demo.Value : (Rank)(i % 3);
    if (r >= Rank.UR) pity = 0;
    var p = Pool(r); var a = p[UnityEngine.Random.Range(0, p.Count)]; bool have = Has(a.Kind, a.Index) || res.Any(x => x.Item == a.Item);
    res.Add(new Got { Kind = a.Kind, Index = a.Index, Item = a.Item, New = !have, Back = have ? Refund[(int)r] : 0 });
   }
   if (demo != null) return res;
   foreach (var g in res) o.Add(Key(g.Kind, g.Item));
   Coins = Coins - cost + res.Sum(x => x.Back); PlayerPrefs.SetInt("naakore_pity", pity); Save(); return res;
  }

  /// <summary>ひかえめな演出にするか</summary>
  public static bool Calm { get { return PlayerPrefs.GetInt("naakore_calm", 0) == 1; } set { PlayerPrefs.SetInt("naakore_calm", value ? 1 : 0); PlayerPrefs.Save(); } }
 }
}
