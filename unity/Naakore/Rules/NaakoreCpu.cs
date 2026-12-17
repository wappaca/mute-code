// なあ、これ✊やろうぜ：CPU（弱い・普通・強い・最強・超最強）
// 超最強（Omni）は相手の手札と山札の順番を知ったうえで2ラウンド先まで読む。画面には出さない。
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Naakore
{
 public enum CpuLevel { Weak, Normal, Strong, Max, Omni }

 public static class NaakoreCpu
 {
  public static string LevelName(CpuLevel lv)
  {
   switch (lv) { case CpuLevel.Weak: return "弱い"; case CpuLevel.Normal: return "普通"; case CpuLevel.Strong: return "強い"; default: return "最強"; }
  }

  public static Pick Choose(NaakoreMatch m, int seat, CpuLevel lv)
  {
   switch (lv)
   {
    case CpuLevel.Weak: return Weak(m, seat);
    case CpuLevel.Normal: return Normal(m, seat);
    case CpuLevel.Omni: return Omni(m, seat);
    default: return Smart(m, seat, lv == CpuLevel.Max);
   }
  }

  /// <summary>入替で3枚引いたとき、捨てる1枚（いちばん弱いカード）</summary>
  public static int SwapDiscard(IList<string> cards)
  {
   int worst = 0; double wv = double.MaxValue;
   for (int k = 0; k < cards.Count; k++) { double v = Value(cards[k]); if (v < wv) { wv = v; worst = k; } }
   return worst;
  }
  static double Value(string c)
  {
   switch (c) { case "revo": return 9; case "pierce": case "reflect": return 7; case "amp": case "dodge": return 6; case "null": case "steal": case "heal": return 5; case "swap": return 3; default: return 2; }
  }

  // ---------- 弱い：出せるカードからほぼ適当に ----------
  static Pick Weak(NaakoreMatch m, int i)
  {
   var p = m.P[i]; var opts = NaakoreCards.Basics.Where(b => NaakoreMatch.BasicWhy(p, b) == "").ToList();
   var b0 = opts[m.Rng.Next(opts.Count)];
   var cand = Enumerable.Range(0, p.Hand.Count).Where(k => NaakoreMatch.SpecialWhy(p, b0, p.Hand[k]) == "").ToList();
   return new Pick { Basic = b0, SpecialIndex = cand.Count > 0 && m.Rng.NextDouble() < .3 ? cand[m.Rng.Next(cand.Count)] : -1 };
  }

  // ---------- 普通：チャージの数を見てそれっぽく ----------
  static Pick Normal(NaakoreMatch m, int i)
  {
   var p = m.P[i]; var o = m.P[1 - i];
   var w = new Dictionary<string, double> { { "charge", 3 + (p.Charge == 0 ? 3 : 0) }, { "attack", 2 + p.Charge + (o.Charge == 0 ? 3 : 0) }, { "barrier", o.Charge > 0 ? 3 : .4 } };
   var opts = NaakoreCards.Basics.Where(b => NaakoreMatch.BasicWhy(p, b) == "").ToList();
   double tot = opts.Sum(b => w[b]), r = m.Rng.NextDouble() * tot; var pick = opts[0];
   foreach (var x in opts) { r -= w[x]; if (r <= 0) { pick = x; break; } }
   var cand = Enumerable.Range(0, p.Hand.Count).Where(k => NaakoreMatch.SpecialWhy(p, pick, p.Hand[k]) == "").ToList();
   int sp = -1; int rv = cand.FirstOrDefault(k => p.Hand[k] == "revo") ; bool hasRevo = cand.Any(k => p.Hand[k] == "revo");
   if (hasRevo) sp = rv; else if (cand.Count > 0 && m.Rng.NextDouble() < .55) sp = cand[m.Rng.Next(cand.Count)];
   return new Pick { Basic = pick, SpecialIndex = sp };
  }

  // ---------- 読み用：1ラウンドの結果を軽く計算する ----------
  public struct Sim { public int Dm, Do, Cm, Co, Hm, Ho; }
  public struct Act { public string B; public int K; public string Sp; }

  sealed class S { public int Life, Charge; public string Last; public List<string> Hand; }

  static bool OkFor(string sp, string b)
  {
   if ((sp == "pierce" || sp == "amp" || sp == "revo") && b != "attack") return false;
   if ((sp == "store" || sp == "dodge") && b != "charge") return false;
   if ((sp == "heal" || sp == "null") && b != "barrier") return false;
   return true;
  }

  // xの攻撃がyに与えるダメージ（[0]=yへ、[1]=xへ返る分）
  static void Hit(string xb, string xs, string yb, string ys, out int toY, out int toX)
  {
   toY = 0; toX = 0; if (xb != "attack") return;
   int d = xs == "amp" ? 2 : 1; bool pr = xs == "pierce";
   if (ys == "reflect" && !pr) { toX = d; return; }
   if (yb == "attack") { if (pr) { toY = d; return; } if (ys == "reflect") return; int dy = ys == "amp" ? 2 : 1; toY = Math.Max(0, d - dy); return; }
   if (yb == "barrier" && !pr) return;
   if (yb == "charge" && ys == "dodge") return;
   toY = d;
  }

  public static Sim Simulate(int meCharge, int opCharge, string ab, string asp, string bb, string bsp)
  {
   var r = new Sim();
   bool ra = ab == "attack" && asp == "revo", rb = bb == "attack" && bsp == "revo";
   if (ra || rb)
   {
    if (ra) { r.Do += 1; r.Hm += 1; r.Cm -= 3; } else if (ab == "attack") r.Cm -= 1;
    if (rb) { r.Dm += 1; r.Ho += 1; r.Co -= 3; } else if (bb == "attack") r.Co -= 1;
    return r;
   }
   string ea = asp, eb = bsp;
   if (ea == "null" || eb == "null") { ea = null; eb = null; }
   string oa = ea, ob = eb;
   if (oa == "steal") { ea = null; if ((bb != "barrier" || ob == "heal") && ob != null && ob != "steal") { eb = null; if (ob == "heal" || OkFor(ob, ab)) ea = ob; } }
   if (ob == "steal") { eb = null; if ((ab != "barrier" || oa == "heal") && oa != null && oa != "steal") { ea = null; if (oa == "heal" || OkFor(oa, bb)) eb = oa; } }
   Hit(ab, ea, bb, eb, out var y1, out var x1);
   Hit(bb, eb, ab, ea, out var y2, out var x2);
   r.Do += y1; r.Dm += x1; r.Dm += y2; r.Do += x2;
   if (ab == "attack") r.Cm -= 1; if (bb == "attack") r.Co -= 1;
   if (ab == "charge") r.Cm += Math.Min(NaakoreMatch.MaxCharge - meCharge, 1 + (ea == "store" ? 1 : 0));
   if (bb == "charge") r.Co += Math.Min(NaakoreMatch.MaxCharge - opCharge, 1 + (eb == "store" ? 1 : 0));
   if (ea == "heal") r.Hm = 1; if (eb == "heal") r.Ho = 1;
   return r;
  }

  static List<Act> ActsOf(int charge, string last, List<string> hand)
  {
   var ps = new PlayerState { Charge = charge, Last = last };
   var a = new List<Act>();
   foreach (var b in NaakoreCards.Basics)
   {
    if (NaakoreMatch.BasicWhy(ps, b) != "") continue;
    a.Add(new Act { B = b, K = -1 });
    for (int k = 0; k < hand.Count; k++) if (hand[k] != null && NaakoreMatch.SpecialWhy(ps, b, hand[k]) == "") a.Add(new Act { B = b, K = k, Sp = hand[k] });
   }
   return a;
  }

  // 相手が出しそうな基本カードの割合（learn=相手のくせも覚える）
  static Dictionary<string, double> OppModel(NaakoreMatch m, int i, bool learn)
  {
   var p = m.P[i]; var o = m.P[1 - i]; var w = new Dictionary<string, double>();
   foreach (var b in NaakoreCards.Basics)
   {
    if (NaakoreMatch.BasicWhy(o, b) != "") { w[b] = 0; continue; }
    if (b == "charge") w[b] = o.Charge == 0 ? 3 : (o.Charge >= 3 ? .6 : 1.6);
    if (b == "attack") w[b] = 1 + o.Charge * .7 + (p.Charge == 0 ? 1.2 : 0) + (p.Life == 1 ? 1 : 0);
    if (b == "barrier") w[b] = p.Charge > 0 ? 1.6 + p.Charge * .4 : .25;
   }
   if (learn)
   {
    var h = m.History[1 - i]; double tot = h[0] + h[1] + h[2];
    if (tot >= 3) for (int k = 0; k < 3; k++) { var b = NaakoreCards.Basics[k]; if (w[b] > 0) w[b] = w[b] * .55 + (.45 * 3 * (h[k] + .5) / (tot + 1.5)); }
   }
   double t = w.Values.Sum(); if (t <= 0) t = 1;
   foreach (var k in w.Keys.ToList()) w[k] /= t;
   return w;
  }

  static double EvalRound(PlayerState me, PlayerState op, Sim r, bool usedSpecial)
  {
   int myL = Math.Min(NaakoreMatch.MaxLife, me.Life - r.Dm + r.Hm), opL = op.Life - r.Do;
   if (opL <= 0 && myL > 0) return 1000; if (myL <= 0 && opL > 0) return -1000; // 両方0（引き分け）はそのまま点を計算する（Web版と同じ）
   double v = (opL < op.Life ? (op.Life - opL) * 12 : 0) - (me.Life - myL) * 12 + (myL - me.Life > 0 ? (myL - me.Life) * 9 : 0);
   int mc = Math.Max(0, me.Charge + r.Cm), oc = Math.Max(0, op.Charge + r.Co);
   v += (mc - me.Charge) * 3.2 - (oc - op.Charge) * 3.2;
   if (usedSpecial) v -= 1.2;
   return v;
  }

  // ---------- 強い・最強：出せる組み合わせを全部ためして期待値の高い手 ----------
  static Pick Smart(NaakoreMatch m, int i, bool best)
  {
   var p = m.P[i]; var o = m.P[1 - i]; var model = OppModel(m, i, best);
   var scored = new List<KeyValuePair<Act, double>>();
   foreach (var a in ActsOf(p.Charge, p.Last, p.Hand))
   {
    double ev = 0;
    foreach (var b in NaakoreCards.Basics)
    {
     if (model[b] <= 0) continue;
     var outs = new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>(null, 1) };
     if (best && b == "attack" && o.Hand.Count > 0) outs = new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>(null, .8), new KeyValuePair<string, double>("amp", .2) };
     foreach (var ob in outs) ev += model[b] * ob.Value * EvalRound(p, o, Simulate(p.Charge, o.Charge, a.B, a.Sp, b, ob.Key), a.K >= 0);
    }
    scored.Add(new KeyValuePair<Act, double>(a, ev));
   }
   scored.Sort((x, y) => y.Value.CompareTo(x.Value));
   List<KeyValuePair<Act, double>> pool;
   if (best) pool = scored.Where(s => s.Value >= scored[0].Value - 1.5).ToList();
   else pool = (m.Rng.NextDouble() < .25 && scored.Count > 1) ? scored.Take(3).ToList() : scored.Take(1).ToList();
   var c = pool[m.Rng.Next(pool.Count)].Key;
   return new Pick { Basic = c.B, SpecialIndex = c.K };
  }

  // ---------- 超最強：相手の手札と次に引くカードを知って2ラウンド先まで読む ----------
  static double Leaf(S me, S op)
  {
   if (op.Life <= 0 && me.Life <= 0) return 0; if (op.Life <= 0) return 1000; if (me.Life <= 0) return -1000;
   double v = (me.Life - op.Life) * 14 + (me.Charge - op.Charge) * 3.5;
   if (me.Charge >= 1 && op.Life == 1) v += 6; if (op.Charge >= 1 && me.Life == 1) v -= 6;
   if (me.Hand.Contains("revo") && me.Charge >= 3) v += 8; if (op.Hand.Contains("revo") && op.Charge >= 3) v -= 8;
   return v;
  }

  static List<KeyValuePair<Act, double>> OppDist(NaakoreMatch m, S me, S op, List<Act> acts)
  {
   var opPs = new PlayerState { Charge = op.Charge, Last = op.Last };
   var wb = new Dictionary<string, double>();
   foreach (var b in NaakoreCards.Basics)
   {
    if (NaakoreMatch.BasicWhy(opPs, b) != "") { wb[b] = 0; continue; }
    if (b == "charge") wb[b] = op.Charge == 0 ? 3 : (op.Charge >= 3 ? .5 : 1.5);
    if (b == "attack") wb[b] = 1.2 + op.Charge * .7 + (me.Life == 1 ? 1.2 : 0) + (me.Charge == 0 ? 1 : 0);
    if (b == "barrier") wb[b] = me.Charge > 0 ? 1.5 + me.Charge * .4 : .25;
   }
   // 相手のくせも少し混ぜる
   int opSeat = 1 - _seat; var h = m.History[opSeat]; double tot = h[0] + h[1] + h[2];
   if (tot >= 3) for (int k = 0; k < 3; k++) { var b = NaakoreCards.Basics[k]; if (wb[b] > 0) wb[b] = wb[b] * .5 + (1.5 * (h[k] + .5) / (tot + 1.5)); }
   return Normalize(acts.Select(a =>
   {
    int nSp = acts.Count(x => x.B == a.B && x.K >= 0);
    double pr = wb[a.B] * (a.K < 0 ? (nSp > 0 ? .5 : 1) : .5 / nSp);
    return new KeyValuePair<Act, double>(a, pr);
   }).Where(x => x.Value > 0).ToList());
  }

  static List<KeyValuePair<Act, double>> Normalize(List<KeyValuePair<Act, double>> l)
  {
   double t = l.Sum(x => x.Value); if (t <= 0) t = 1;
   return l.Select(x => new KeyValuePair<Act, double>(x.Key, x.Value / t)).ToList();
  }

  static S After(S s, Act a, int dl, int dc, int heal, List<string> draws)
  {
   var hand = new List<string>(s.Hand); if (a.K >= 0) hand.RemoveAt(a.K);
   while (hand.Count < NaakoreMatch.HandSize && draws.Count > 0) { hand.Add(draws[0]); draws.RemoveAt(0); }
   return new S { Life = Math.Min(NaakoreMatch.MaxLife, Math.Max(0, s.Life - dl) + heal), Charge = Math.Max(0, Math.Min(NaakoreMatch.MaxCharge, s.Charge + dc)), Last = a.B, Hand = hand };
  }

  static void Step(int seat, S m, S o, Act a, Act b, List<string> deck, out S m2, out S o2, out List<string> rest)
  {
   var r = Simulate(m.Charge, o.Charge, a.B, a.Sp, b.B, b.Sp);
   var d = new List<string>(deck);
   // 補充は席0から順に引く
   int needM = NaakoreMatch.HandSize - (m.Hand.Count - (a.K >= 0 ? 1 : 0));
   int needO = NaakoreMatch.HandSize - (o.Hand.Count - (b.K >= 0 ? 1 : 0));
   List<string> take(int n) { n = Math.Max(0, Math.Min(n, d.Count)); var t = d.GetRange(0, n); d.RemoveRange(0, n); return t; }
   List<string> dm, dO;
   if (seat == 0) { dm = take(needM); dO = take(needO); } else { dO = take(needO); dm = take(needM); }
   m2 = After(m, a, r.Dm, r.Cm, r.Hm, dm); o2 = After(o, b, r.Do, r.Co, r.Ho, dO); rest = d;
  }

  static double Robust(List<KeyValuePair<double, double>> items) // (p, v)
  {
   double ev = items.Sum(x => x.Key * x.Value), mn = items.Min(x => x.Value);
   return ev * .7 + mn * .3;
  }

  [ThreadStatic] static int _seat;

  static Pick Omni(NaakoreMatch m, int i)
  {
   _seat = i;
   var me = new S { Life = m.P[i].Life, Charge = m.P[i].Charge, Last = m.P[i].Last, Hand = new List<string>(m.P[i].Hand) };
   var op = new S { Life = m.P[1 - i].Life, Charge = m.P[1 - i].Charge, Last = m.P[1 - i].Last, Hand = new List<string>(m.P[1 - i].Hand) };
   var deck = m.UpcomingDraws();
   var myActs = ActsOf(me.Charge, me.Last, me.Hand);
   var opActs = ActsOf(op.Charge, op.Last, op.Hand);
   var dist = OppDist(m, me, op, opActs);
   var scored = new List<KeyValuePair<Act, double>>();
   foreach (var a in myActs)
   {
    var items = new List<KeyValuePair<double, double>>();
    foreach (var bp in dist)
    {
     Step(i, me, op, a, bp.Key, deck, out var m2, out var o2, out var rest);
     if (m2.Life <= 0 || o2.Life <= 0) { items.Add(new KeyValuePair<double, double>(bp.Value, Leaf(m2, o2))); continue; }
     var a2s = ActsOf(m2.Charge, m2.Last, m2.Hand); var b2s = OppDist(m, m2, o2, ActsOf(o2.Charge, o2.Last, o2.Hand));
     double bestV = double.MinValue;
     foreach (var a2 in a2s)
     {
      var it2 = new List<KeyValuePair<double, double>>();
      foreach (var b2 in b2s) { Step(i, m2, o2, a2, b2.Key, rest, out var m3, out var o3, out _); it2.Add(new KeyValuePair<double, double>(b2.Value, Leaf(m3, o3))); }
      if (it2.Count == 0) continue;
      var v2 = Robust(it2); if (v2 > bestV) bestV = v2;
     }
     if (bestV == double.MinValue) bestV = Leaf(m2, o2);
     items.Add(new KeyValuePair<double, double>(bp.Value, bestV));
    }
    double score = items.Count > 0 ? Robust(items) : 0;
    scored.Add(new KeyValuePair<Act, double>(a, score - (a.K >= 0 ? .4 : 0)));
   }
   scored.Sort((x, y) => y.Value.CompareTo(x.Value));
   var top = scored.Where(s => s.Value >= scored[0].Value - .8).ToList();
   var c = top[m.Rng.Next(top.Count)].Key;
   return new Pick { Basic = c.B, SpecialIndex = c.K };
  }
 }
}
