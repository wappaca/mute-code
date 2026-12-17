// かぶリバース：ルールの計算（Unityに依存しない純粋なC#）
// 数字カード2枚＋特殊カード1枚を同時に出す。2人以上が出した数字は消える。
// 特殊カードはそのラウンドの場にならび、同じカードが 1枚＝効果／2枚＝逆／3枚以上＝強化。
// 数字は勝ち負けを決めるだけ。点数はポット（賞金）：勝った人がポットを丸ごともらう。
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Kaburi
{
 public enum SpType { Small = 0, Even2 = 1, EvenX = 2, OddX = 3, Diff = 4, Cut4 = 5, Flip = 6 }

 public sealed class SpInfo
 {
  public SpType Type;
  public string Name;      // カードの名前
  public string[] Fx;      // [0]=1枚（そのまま） [1]=2枚（逆） [2]=3枚以上（強化）
  public string[] Short;   // 場のカードに書く短い効果
 }

 public static class KaburiCards
 {
  public const int Rounds = 3, SpHand = 3, MinPlayers = 2, MaxPlayers = 4, TypeCount = 7;
  /// <summary>数字カード1〜6の各枚数（3ラウンドでちょうど足りる枚数）</summary>
  public static int NumCopies(int players) { return (players * 9 + 5) / 6; }
  /// <summary>特殊カードの各枚数</summary>
  public static int SpCopies(int players) { return players <= 3 ? 3 : 4; }
  /// <summary>ラウンドごとのポット（賞金）の元の金額</summary>
  public static readonly int[] PotBase = { 100, 300, 1000 };
  /// <summary>使う特殊カード（偶数+2 は使わない）</summary>
  public static readonly SpType[] All = { SpType.Small, SpType.EvenX, SpType.OddX, SpType.Diff, SpType.Cut4, SpType.Flip };
  public static readonly string[] LevelName = { "効果", "逆", "強化" };

  static readonly Dictionary<SpType, SpInfo> Infos = new Dictionary<SpType, SpInfo>
  {
   { SpType.Small, new SpInfo { Type = SpType.Small, Name = "小さい方が勝ち", Fx = new[] { "小さい方が勝ち", "大きい方が勝ち", "小さい方が勝ち＋ポット×3" }, Short = new[] { "小さい方が勝ち", "大きい方が勝ち", "小さい方が勝ち\nポット×3" } } },
   { SpType.Even2, new SpInfo { Type = SpType.Even2, Name = "偶数+2", Fx = new[] { "偶数+2", "偶数−2", "偶数+4" }, Short = new[] { "偶数+2", "偶数−2", "偶数+4" } } },
   { SpType.EvenX, new SpInfo { Type = SpType.EvenX, Name = "偶数は3倍", Fx = new[] { "偶数×3", "偶数は0", "偶数×9" }, Short = new[] { "偶数×3", "偶数は0", "偶数×9" } } },
   { SpType.OddX, new SpInfo { Type = SpType.OddX, Name = "奇数は3倍", Fx = new[] { "奇数×3", "奇数は0", "奇数×9" }, Short = new[] { "奇数×3", "奇数は0", "奇数×9" } } },
   { SpType.Diff, new SpInfo { Type = SpType.Diff, Name = "大×小", Fx = new[] { "大きい数×小さい数", "大きい数−小さい数", "大×小×3" }, Short = new[] { "大×小", "大−小", "大×小×3" } } },
   { SpType.Cut4, new SpInfo { Type = SpType.Cut4, Name = "4以上を除外", Fx = new[] { "4以上を除外", "3以下を除外", "全部除外（0点で負け）" }, Short = new[] { "4以上を除外", "3以下を除外", "全部除外" } } },
   { SpType.Flip, new SpInfo { Type = SpType.Flip, Name = "数字ひっくり返し", Fx = new[] { "1↔6・2↔5・3↔4", "なし（元にもどる）", "ひっくり返して×3" }, Short = new[] { "1↔6 2↔5 3↔4", "なし", "ひっくり返し×3" } } },
  };

  public static SpInfo Info(SpType t) { return Infos[t]; }

  /// <summary>場にある枚数 → 効果の段階（-1=なし 0=そのまま 1=逆 2=強化）</summary>
  public static int Level(int count) { return count <= 0 ? -1 : Math.Min(count, 3) - 1; }

  /// <summary>場のカードの重なりでポットが何倍になるか（2枚＝×2、3枚以上＝×3、小さい方が勝ちの強化でさらに×3）</summary>
  public static int PotMult(int[] field, List<string> why = null)
  {
   int m = 1;
   foreach (var t in All)
   {
    int c = field[(int)t];
    if (c == 2) { m *= 2; if (why != null) why.Add(Info(t).Name + " 2枚 ×2"); }
    else if (c >= 3) { m *= 3; if (why != null) why.Add(Info(t).Name + " " + c + "枚 ×3"); }
   }
   if (Level(field[(int)SpType.Small]) == 2) { m *= 3; if (why != null) why.Add("小さい方が勝ち 強化 ×3"); }
   return m;
  }
 }

 /// <summary>1人ぶんの計算結果</summary>
 public sealed class HandEval
 {
  public int Total;
  public List<int> Left = new List<int>();
  public List<string> Steps = new List<string>();
 }

 /// <summary>1ラウンドの結果（配列は席の番号順）</summary>
 public sealed class RoundResult
 {
  public int Round, Players;
  public int[][] Vals;                     // 出した数字
  public SpType[] Sp;                      // 出した特殊カード
  public int[] Field = new int[KaburiCards.TypeCount]; // 出したあとの場（このラウンドだけ）
  public List<int> Common = new List<int>(); // かぶって消えた数字
  public HandEval[] E;
  public int Winner = -1;                  // -1=勝者なし
  public List<int> Split = new List<int>(); // 最終ラウンドで1位が並んだときに分ける人
  public int[] Delta, ScoreAfter;
  public bool SmallWins, ZeroLose;
  public int PotIn, PotMult, Pot, CarryOut; // 始めのポット・倍率・ポットの額・次へ持ちこす額
  public List<string> PotWhy = new List<string>();
 }

 public static class KaburiCalc
 {
  /// <summary>かぶりを消したあとの数字に、場の効果をかけて勝負の数字を出す</summary>
  public static HandEval EvalHand(IList<int> vals, int[] field)
  {
   var e = new HandEval();
   var v = vals.ToList();
   Func<SpType, int> L = t => KaburiCards.Level(field[(int)t]);

   // 除外
   int l = L(SpType.Cut4);
   if (l >= 0 && v.Count > 0)
   {
    var rm = v.Where(x => l == 2 || (l == 1 ? x <= 3 : x >= 4)).ToList();
    if (rm.Count > 0) { foreach (var x in rm) v.Remove(x); e.Steps.Add(string.Join("・", rm) + " を除外"); }
   }
   // ひっくり返し（7 − 数字）
   l = L(SpType.Flip);
   if ((l == 0 || l == 2) && v.Count > 0)
   {
    var b = v.ToList();
    for (int i = 0; i < v.Count; i++) v[i] = (7 - v[i]) * (l == 2 ? 3 : 1);
    e.Steps.Add("ひっくり返し " + string.Join(" ", b.Select((x, i) => x + "→" + v[i])));
   }
   // 偶数・奇数（ひっくり返したあとの数字で決まる）
   Mul(e, v, L(SpType.EvenX), true, "偶数");
   Mul(e, v, L(SpType.OddX), false, "奇数");

   l = L(SpType.Diff);
   if (v.Count == 0) { e.Total = 0; e.Steps.Add("数字が残っていない"); }
   else if (v.Count == 1) e.Total = v[0];
   else if (l < 0) { e.Total = v[0] + v[1]; e.Steps.Add(v[0] + " + " + v[1]); }
   else
   {
    int mx = Math.Max(v[0], v[1]), mn = Math.Min(v[0], v[1]);
    if (l == 0) { e.Total = mx * mn; e.Steps.Add(mx + " × " + mn); }
    else if (l == 1) { e.Total = mx - mn; e.Steps.Add(mx + " − " + mn); }
    else { e.Total = mx * mn * 3; e.Steps.Add(mx + " × " + mn + " × 3"); }
   }
   e.Left = v;
   return e;
  }

  static void Mul(HandEval e, List<int> v, int lv, bool even, string label)
  {
   if (lv < 0) return;
   var parts = new List<string>();
   for (int i = 0; i < v.Count; i++)
   {
    if ((v[i] % 2 == 0) != even) continue;
    int before = v[i]; v[i] = lv == 0 ? v[i] * 3 : lv == 1 ? 0 : v[i] * 9;
    if (v[i] != before) parts.Add(before + "→" + v[i]);
   }
   if (parts.Count > 0) e.Steps.Add(label + " " + string.Join(" ", parts));
  }

  /// <summary>2人用（そのまま）</summary>
  public static RoundResult Resolve(int[] a, int[] b, int[] field, int round, int carry = 0) { return Resolve(new[] { a, b }, field, round, carry); }

  /// <summary>全員の出した数字と、出したあとの場から勝敗とポットを出す（2〜4人）</summary>
  public static RoundResult Resolve(int[][] vals, int[] field, int round, int carry = 0)
  {
   int n = vals.Length;
   var r = new RoundResult { Round = round, Players = n, Vals = vals.Select(x => x.ToArray()).ToArray(), E = new HandEval[n], Delta = new int[n], ScoreAfter = new int[n], Sp = new SpType[n] };
   Array.Copy(field, r.Field, Math.Min(field.Length, r.Field.Length));
   // 2人以上が出した数字は、全員の分が消える（自分の中で2枚同じなのはかぶりではない）
   for (int v = 1; v <= 6; v++) if (vals.Count(x => x.Contains(v)) >= 2) r.Common.Add(v);
   for (int k = 0; k < n; k++) r.E[k] = EvalHand(vals[k].Where(x => !r.Common.Contains(x)).ToList(), field);
   int ls = KaburiCards.Level(field[(int)SpType.Small]);
   r.SmallWins = ls == 0 || ls == 2;
   // 0点は負け：1点以上の人の中で比べる。1位が並んだら勝者なし
   var cand = Enumerable.Range(0, n).Where(k => r.E[k].Total > 0).ToList();
   var top = new List<int>();
   if (cand.Count > 0)
   {
    int best = r.SmallWins ? cand.Min(k => r.E[k].Total) : cand.Max(k => r.E[k].Total);
    top = cand.Where(k => r.E[k].Total == best).ToList();
    if (top.Count == 1) r.Winner = top[0];
    r.ZeroLose = cand.Count < n && r.SmallWins;
   }
   // ポット
   int rb = Math.Max(0, Math.Min(KaburiCards.Rounds - 1, round - 1));
   r.PotIn = KaburiCards.PotBase[rb] + carry;
   r.PotMult = KaburiCards.PotMult(field, r.PotWhy);
   r.Pot = r.PotIn * r.PotMult;
   if (r.Winner >= 0) r.Delta[r.Winner] = r.Pot;
   else if (round >= KaburiCards.Rounds && top.Count > 0) { r.Split = top; foreach (var k in top) r.Delta[k] = r.Pot / top.Count; }
   else if (round < KaburiCards.Rounds) r.CarryOut = r.Pot; // 勝者なし：次のラウンドへ持ちこし
   return r;
  }
 }
}
