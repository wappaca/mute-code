// かぶリバース：CPU（Unityに依存しない純粋なC#）
// ほかの人の伏せ札を何通りも想像して、いちばん得をしそうな出し方をえらぶ
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Kaburi
{
 public enum CpuLevel { Weak = 0, Normal = 1, Strong = 2 }

 public static class KaburiCpu
 {
  static readonly int[][] Pairs = { new[] { 0, 1 }, new[] { 0, 2 }, new[] { 1, 2 } };

  public static Pick Choose(KaburiMatch m, int seat, CpuLevel lv, Random rng)
  {
   int spN = Math.Max(1, m.Sp[seat].Count);
   var opts = new List<Pick>();
   foreach (var p in Pairs) for (int s = 0; s < spN; s++) opts.Add(new Pick { A = p[0], B = p[1], Sp = s });
   if (lv == CpuLevel.Weak) return opts[rng.Next(opts.Count)];

   int n = m.Players;
   int samples = (lv == CpuLevel.Strong ? 400 : 80) / Math.Max(1, n - 1);
   double noise = lv == CpuLevel.Strong ? 0.15 : 1.5;
   var score = new double[opts.Count];

   // CPUから見えない数字（山とほかの人の手札）と特殊カード
   var unseen = m.Unseen(seat); var pool = new List<int>();
   for (int v = 1; v <= 6; v++) for (int i = 0; i < unseen[v]; i++) pool.Add(v);
   var spPool = m.UnknownSp(seat);
   var my = m.Hand[seat];
   var vals = new int[n][];

   for (int s = 0; s < samples; s++)
   {
    // ほかの人の出し方を想像する
    var f0 = (int[])m.Field.Clone();
    for (int k = 0; k < n; k++)
    {
     if (k == seat) continue;
     var oh = new int[3];
     for (int i = 0; i < 3; i++) oh[i] = pool.Count > 0 ? pool[rng.Next(pool.Count)] : rng.Next(1, 7);
     var op = Pairs[rng.Next(3)];
     vals[k] = new[] { oh[op[0]], oh[op[1]] };
     if (spPool.Count > 0) f0[(int)spPool[rng.Next(spPool.Count)]]++;
    }
    for (int i = 0; i < opts.Count; i++)
    {
     var f = (int[])f0.Clone();
     if (m.Sp[seat].Count > 0) f[(int)m.Sp[seat][opts[i].Sp]]++;
     vals[seat] = new[] { my[opts[i].A], my[opts[i].B] };
     var r = KaburiCalc.Resolve(vals, f, m.Round, m.Carry);
     // 自分の得点から、ほかの人の得点の平均を引いたもの
     double others = 0; for (int k = 0; k < n; k++) if (k != seat) others += r.Delta[k];
     score[i] += r.Delta[seat] - others / (n - 1);
    }
   }
   int best = 0; double bv = double.MinValue;
   for (int i = 0; i < opts.Count; i++)
   {
    double v = score[i] / samples + (rng.NextDouble() - .5) * 2 * noise * (1 + Math.Abs(score[i] / samples) * .1);
    if (v > bv) { bv = v; best = i; }
   }
   return opts[best];
  }
 }
}
