// かぶリバース：CPU（Unityに依存しない純粋なC#）
// 相手の伏せ札を何通りも想像して、いちばん得をしそうな出し方をえらぶ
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

   int samples = lv == CpuLevel.Strong ? 400 : 80;
   double noise = lv == CpuLevel.Strong ? 0.15 : 1.5;
   var score = new double[opts.Count];
   int o = 1 - seat;

   // CPUから見えない数字（山と相手の手札）
   var unseen = m.Unseen(seat); var pool = new List<int>();
   for (int v = 1; v <= 6; v++) for (int i = 0; i < unseen[v]; i++) pool.Add(v);
   var spPool = m.UnknownSp(seat);
   var my = m.Hand[seat];

   for (int n = 0; n < samples; n++)
   {
    // 相手の手札を3枚想像して、そこから2枚と特殊カード1枚をえらんだことにする
    var oh = new int[3];
    for (int i = 0; i < 3; i++) oh[i] = pool.Count > 0 ? pool[rng.Next(pool.Count)] : rng.Next(1, 7);
    var op = Pairs[rng.Next(3)];
    var ov = new[] { oh[op[0]], oh[op[1]] };
    SpType? os = spPool.Count > 0 ? spPool[rng.Next(spPool.Count)] : (SpType?)null;
    for (int i = 0; i < opts.Count; i++)
    {
     var f = (int[])m.Field.Clone();
     if (m.Sp[seat].Count > 0) f[(int)m.Sp[seat][opts[i].Sp]]++;
     if (os.HasValue) f[(int)os.Value]++;
     var mv = new[] { my[opts[i].A], my[opts[i].B] };
     var r = seat == 0 ? KaburiCalc.Resolve(mv, ov, f, m.Round) : KaburiCalc.Resolve(ov, mv, f, m.Round);
     score[i] += r.Delta[seat] - r.Delta[o];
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
