// かぶリバース：ルールの計算（Unityに依存しない純粋なC#）
// 数字カード2枚＋特殊カード1枚を同時に出す。かぶった数字は両方消える。
// 特殊カードは場に残って重なり、同じカードが 1枚＝効果／2枚＝逆／3枚＝2倍。
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Kaburi
{
 public enum SpType { Small = 0, Even2 = 1, EvenX = 2, OddX = 3, Diff = 4, Cut4 = 5 }

 public sealed class SpInfo
 {
  public SpType Type;
  public string Name;      // カードの名前
  public string[] Fx;      // [0]=1枚（そのまま） [1]=2枚（逆） [2]=3枚（2倍）
  public string[] Short;   // 場のカードに書く短い効果
 }

 public static class KaburiCards
 {
  public const int Rounds = 3, SpHand = 3, MinPlayers = 2, MaxPlayers = 4;
  /// <summary>数字カード1〜6の各枚数（3ラウンドでちょうど足りる枚数）</summary>
  public static int NumCopies(int players) { return (players * 9 + 5) / 6; }
  /// <summary>特殊カードの各枚数</summary>
  public static int SpCopies(int players) { return players <= 2 ? 3 : players == 3 ? 4 : 5; }
  /// <summary>ラウンドごとの得点の倍率</summary>
  public static readonly int[] Mult = { 1, 2, 3 };
  /// <summary>使う特殊カード（偶数+2 は使わない）</summary>
  public static readonly SpType[] All = { SpType.Small, SpType.EvenX, SpType.OddX, SpType.Diff, SpType.Cut4 };
  public static readonly string[] LevelName = { "効果", "逆", "2倍" };

  static readonly Dictionary<SpType, SpInfo> Infos = new Dictionary<SpType, SpInfo>
  {
   { SpType.Small, new SpInfo { Type = SpType.Small, Name = "小さい方が勝ち", Fx = new[] { "小さい方が勝ち", "大きい方が勝ち", "小さい方が勝ち＋得点2倍" }, Short = new[] { "小さい方が勝ち", "大きい方が勝ち", "小さい方が勝ち\n得点2倍" } } },
   { SpType.Even2, new SpInfo { Type = SpType.Even2, Name = "偶数+2", Fx = new[] { "偶数+2", "偶数−2", "偶数+4" }, Short = new[] { "偶数+2", "偶数−2", "偶数+4" } } },
   { SpType.EvenX, new SpInfo { Type = SpType.EvenX, Name = "偶数は2倍", Fx = new[] { "偶数×2", "偶数は半分", "偶数×4" }, Short = new[] { "偶数×2", "偶数は半分", "偶数×4" } } },
   { SpType.OddX, new SpInfo { Type = SpType.OddX, Name = "奇数は2倍", Fx = new[] { "奇数×2", "奇数−1", "奇数×4" }, Short = new[] { "奇数×2", "奇数−1", "奇数×4" } } },
   { SpType.Diff, new SpInfo { Type = SpType.Diff, Name = "大−小", Fx = new[] { "大きい数−小さい数", "大きい数×小さい数", "（大−小）×2" }, Short = new[] { "大−小", "大×小", "（大−小）×2" } } },
   { SpType.Cut4, new SpInfo { Type = SpType.Cut4, Name = "4以上を除外", Fx = new[] { "4以上を除外", "3以下を除外", "4以上を除外＋その数だけ相手−" }, Short = new[] { "4以上を除外", "3以下を除外", "4以上を除外\n相手−" } } },
  };

  public static SpInfo Info(SpType t) { return Infos[t]; }

  /// <summary>場にある枚数 → 効果の段階（-1=なし 0=そのまま 1=逆 2=2倍）</summary>
  public static int Level(int count) { return count <= 0 ? -1 : Math.Min(count, 3) - 1; }
 }

 /// <summary>1人ぶんの計算結果</summary>
 public sealed class HandEval
 {
  public int Total;
  public int Penalty;               // 「4以上を除外」3枚のとき、相手から引く点
  public List<int> Left = new List<int>();
  public List<string> Steps = new List<string>();
 }

 /// <summary>1ラウンドの結果（配列は席の番号順）</summary>
 public sealed class RoundResult
 {
  public int Round, Players;
  public int[][] Vals;                     // 出した数字
  public SpType[] Sp;                      // 出した特殊カード
  public int[] Field = new int[6];         // 出したあとの場（このラウンドだけ・種類ごとの枚数）
  public List<int> Common = new List<int>(); // かぶって消えた数字
  public HandEval[] E;
  public int Winner = -1;                  // -1=勝者なし（引き分け）
  public int[] Delta, ScoreAfter;
  public bool SmallWins;
  public bool ZeroLose;                    // 0点の人がいて、その人は勝てなかった
  public int Dbl = 1, Mult = 1;
 }

 public static class KaburiCalc
 {
  /// <summary>かぶりを消したあとの数字に、場の効果をかけて点数を出す</summary>
  public static HandEval EvalHand(IList<int> vals, int[] field)
  {
   var e = new HandEval();
   var o = vals.ToList();             // もとの数字（偶数・奇数はこれで決まる）
   var v = vals.ToList();             // 計算中の数字
   Func<SpType, int> L = t => KaburiCards.Level(field[(int)t]);

   int l = L(SpType.Cut4);
   if (l >= 0 && o.Count > 0)
   {
    var rm = new List<int>();
    for (int i = o.Count - 1; i >= 0; i--)
    {
     bool cut = l == 1 ? o[i] <= 3 : o[i] >= 4;
     if (cut) { rm.Insert(0, o[i]); o.RemoveAt(i); v.RemoveAt(i); }
    }
    if (rm.Count > 0)
    {
     e.Steps.Add(string.Join("・", rm) + " を除外");
     if (l == 2) { e.Penalty = rm.Sum(); e.Steps.Add("ほかの人 −" + e.Penalty); }
    }
   }

   Transform(e, o, v, L(SpType.Even2), true, "偶数", (lv, x) => x + new[] { 2, -2, 4 }[lv]);
   Transform(e, o, v, L(SpType.EvenX), true, "偶数", (lv, x) => lv == 0 ? x * 2 : lv == 1 ? x / 2 : x * 4);
   Transform(e, o, v, L(SpType.OddX), false, "奇数", (lv, x) => lv == 0 ? x * 2 : lv == 1 ? Math.Max(0, x - 1) : x * 4);

   l = L(SpType.Diff);
   if (v.Count == 0) { e.Total = 0; e.Steps.Add("数字が残っていない"); }
   else if (v.Count == 1) e.Total = v[0];
   else if (l < 0) { e.Total = v[0] + v[1]; e.Steps.Add(v[0] + " + " + v[1]); }
   else
   {
    int mx = Math.Max(v[0], v[1]), mn = Math.Min(v[0], v[1]);
    if (l == 0) { e.Total = mx - mn; e.Steps.Add(mx + " − " + mn); }
    else if (l == 1) { e.Total = mx * mn; e.Steps.Add(mx + " × " + mn); }
    else { e.Total = (mx - mn) * 2; e.Steps.Add("(" + mx + " − " + mn + ") × 2"); }
   }
   e.Left = v;
   return e;
  }

  static void Transform(HandEval e, List<int> o, List<int> v, int lv, bool even, string label, Func<int, int, int> f)
  {
   if (lv < 0) return;
   var parts = new List<string>();
   for (int i = 0; i < o.Count; i++)
   {
    if ((o[i] % 2 == 0) != even) continue;
    int before = v[i]; v[i] = f(lv, v[i]);
    if (v[i] != before) parts.Add(before + "→" + v[i]);
   }
   if (parts.Count > 0) e.Steps.Add(label + " " + string.Join(" ", parts));
  }

  /// <summary>2人用（そのまま）</summary>
  public static RoundResult Resolve(int[] a, int[] b, int[] field, int round) { return Resolve(new[] { a, b }, field, round); }

  /// <summary>全員の出した数字と、出したあとの場から勝敗と得点を出す（2〜4人）</summary>
  public static RoundResult Resolve(int[][] vals, int[] field, int round)
  {
   int n = vals.Length;
   var r = new RoundResult { Round = round, Players = n, Vals = vals.Select(x => x.ToArray()).ToArray(), E = new HandEval[n], Delta = new int[n], ScoreAfter = new int[n], Sp = new SpType[n] };
   Array.Copy(field, r.Field, 6);
   // 2人以上が出した数字は、全員の分が消える（自分の中で2枚同じなのはかぶりではない）
   for (int v = 1; v <= 6; v++) if (vals.Count(x => x.Contains(v)) >= 2) r.Common.Add(v);
   for (int k = 0; k < n; k++) r.E[k] = EvalHand(vals[k].Where(x => !r.Common.Contains(x)).ToList(), field);
   int ls = KaburiCards.Level(field[(int)SpType.Small]);
   r.SmallWins = ls == 0 || ls == 2; r.Dbl = ls == 2 ? 2 : 1;
   r.Mult = KaburiCards.Mult[Math.Max(0, Math.Min(KaburiCards.Rounds - 1, round - 1))];
   // 0点は負け：1点以上の人の中で比べる。2人以上が並んだら勝者なし
   var cand = Enumerable.Range(0, n).Where(k => r.E[k].Total > 0).ToList();
   if (cand.Count > 0)
   {
    int best = r.SmallWins ? cand.Min(k => r.E[k].Total) : cand.Max(k => r.E[k].Total);
    var top = cand.Where(k => r.E[k].Total == best).ToList();
    if (top.Count == 1) r.Winner = top[0];
    r.ZeroLose = cand.Count < n && r.SmallWins;
   }
   int sum = r.E.Sum(e => e.Total);
   if (r.Winner < 0) for (int k = 0; k < n; k++) r.Delta[k] = r.E[k].Total * r.Mult;
   else r.Delta[r.Winner] = sum * r.Mult * r.Dbl; // 勝った人が全員の点を総取り
   for (int k = 0; k < n; k++)
    if (r.E[k].Penalty > 0) for (int j = 0; j < n; j++) if (j != k) r.Delta[j] -= r.E[k].Penalty * r.Mult;
   return r;
  }
 }
}
