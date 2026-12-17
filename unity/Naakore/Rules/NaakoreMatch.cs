// なあ、これ✊やろうぜ：ルール本体（Unityに依存しない純粋なC#）
// Web版（mute-code/naakore/index.html の resolve など）と同じ処理順・同じ結果になるように移植している。
// 処理順：革命 → 無効 → 強奪 → 攻撃（貫通 → 反射・回避・バリア → ダメージ）→ 回復・蓄え
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Naakore
{
 public sealed class Pick
 {
  public string Basic;
  public int SpecialIndex = -1; // 手札の何枚目か（-1 = 特殊カードなし）
 }

 public sealed class PlayerState
 {
  public string Name;
  public int Life = NaakoreMatch.MaxLife;
  public int Charge;
  public string Last;            // 前のラウンドに出した基本カード（バリア連続禁止に使う）
  public List<string> Hand = new List<string>();
  public Pick Pick;              // このラウンドに伏せたカード（オープンまで相手に見せない）
  public bool IsCpu;
  public CpuLevel Level = CpuLevel.Normal;
  public int Hits;               // このラウンドに受けたダメージ
 }

 public enum EventKind { Revo, Null, Steal, StealBlocked, Hit, Block, Dodge, Reflect, Tie, Charge, Heal }

 /// <summary>オープン時の演出に使う出来事。A=仕掛けた側 D=受けた側 P=対象の人</summary>
 public sealed class RoundEvent
 {
  public EventKind Kind;
  public int A = -1, D = -1, P = -1, N;
  public bool Pierce, Over, Lost;
  public string Card;
 }

 public sealed class Play { public string Basic, Special; }

 public sealed class RoundResult
 {
  public Play[] Plays = new Play[2];
  public List<string> Lines = new List<string>();
  public List<RoundEvent> Events = new List<RoundEvent>();
  public string Big = "";
  public bool Nullified;
  public int[] LifeBefore = new int[2], ChargeBefore = new int[2], Damage = new int[2];
  public bool[] SwapPending = new bool[2];
  /// <summary>-1=まだ決着していない 0/1=勝った席 2=引き分け</summary>
  public int Winner = -1;
 }

 public sealed class NaakoreMatch
 {
  public const int MaxLife = 3, MaxCharge = 3, HandSize = 2;

  public readonly PlayerState[] P = { new PlayerState(), new PlayerState() };
  public readonly List<string> Deck = new List<string>(), Discard = new List<string>();
  public int Round;
  public int Winner = -1;
  public RoundResult Last;
  /// <summary>それぞれが出した基本カードの回数（CPUが相手のくせを読むのに使う）[席][barrier,charge,attack]</summary>
  public readonly int[][] History = { new int[3], new int[3] };
  public readonly Random Rng;
  readonly List<string>[] _swapDraw = new List<string>[2];

  public NaakoreMatch(string name0, string name1, int? seed = null)
  {
   Rng = seed.HasValue ? new Random(seed.Value) : new Random();
   P[0].Name = name0; P[1].Name = name1;
   foreach (var kv in NaakoreCards.Deck) for (int i = 0; i < kv.Value; i++) Deck.Add(kv.Key);
   Shuffle(Deck);
   foreach (var p in P) { p.Hand.Add(Draw()); p.Hand.Add(Draw()); p.Hand.RemoveAll(x => x == null); }
  }

  public void Shuffle<T>(IList<T> a)
  {
   for (int i = a.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = a[i]; a[i] = a[j]; a[j] = t; }
  }

  /// <summary>山札の上から1枚。なくなったら捨て札を混ぜて山札にする</summary>
  public string Draw()
  {
   if (Deck.Count == 0) { Deck.AddRange(Discard); Discard.Clear(); Shuffle(Deck); }
   if (Deck.Count == 0) return null;
   var c = Deck[Deck.Count - 1]; Deck.RemoveAt(Deck.Count - 1); return c;
  }

  /// <summary>次に引かれる順番（いちばん最初に引かれるカードが先頭）。山札が尽きた先は分からないので含めない</summary>
  public List<string> UpcomingDraws() { var l = new List<string>(Deck); l.Reverse(); return l; }

  public void StartRound()
  {
   Round++;
   foreach (var p in P) { p.Pick = null; p.Hits = 0; }
  }

  // ---------- 出せるかどうか ----------
  public static string BasicWhy(PlayerState p, string b)
  {
   if (b == "barrier" && p.Last == "barrier") return "バリアは2回続けて出せない";
   if (b == "attack" && p.Charge < 1) return "チャージがないので攻撃できない";
   return "";
  }

  public static string SpecialWhy(PlayerState p, string b, string sp)
  {
   if (sp == null) return "";
   var n = NaakoreCards.NameOf(sp);
   if ((sp == "pierce" || sp == "amp" || sp == "revo") && b != "attack") return n + "は攻撃と一緒に出す";
   if (sp == "revo" && p.Charge < 3) return "革命は3チャージ必要";
   if ((sp == "store" || sp == "dodge") && b != "charge") return n + "は溜めると一緒に出す";
   if (sp == "heal" && b != "barrier") return "回復はバリアと一緒に出す";
   if (sp == "null" && b != "barrier") return "無効はバリアと一緒に出す";
   return "";
  }

  public bool TrySubmit(int seat, string basic, int specialIndex, out string why)
  {
   var p = P[seat]; why = "";
   if (p.Pick != null) { why = "もう出しています"; return false; }
   if (Array.IndexOf(NaakoreCards.Basics, basic) < 0) { why = "基本カードをえらんでね"; return false; }
   why = BasicWhy(p, basic); if (why != "") return false;
   string sp = null;
   if (specialIndex >= 0)
   {
    if (specialIndex >= p.Hand.Count) { why = "そのカードはありません"; return false; }
    sp = p.Hand[specialIndex];
    why = SpecialWhy(p, basic, sp); if (why != "") return false;
   }
   p.Pick = new Pick { Basic = basic, SpecialIndex = sp == null ? -1 : specialIndex };
   return true;
  }

  public bool BothPicked => P[0].Pick != null && P[1].Pick != null;

  // ---------- オープン ----------
  static bool OkFor(string sp, string b)
  {
   if ((sp == "pierce" || sp == "amp") && b != "attack") return false;
   if ((sp == "store" || sp == "dodge") && b != "charge") return false;
   if (sp == "heal" && b != "barrier") return false;
   return true;
  }

  public RoundResult Resolve()
  {
   var N = new[] { P[0].Name, P[1].Name };
   var R = new RoundResult();
   for (int i = 0; i < 2; i++) { R.LifeBefore[i] = P[i].Life; R.ChargeBefore[i] = P[i].Charge; }
   var plays = new Play[2];
   for (int i = 0; i < 2; i++)
   {
    var p = P[i]; string sp = null;
    if (p.Pick.SpecialIndex >= 0) { sp = p.Hand[p.Pick.SpecialIndex]; p.Hand.RemoveAt(p.Pick.SpecialIndex); Discard.Add(sp); }
    plays[i] = new Play { Basic = p.Pick.Basic, Special = sp };
   }
   R.Plays = plays;
   var dmg = new int[2]; var heal = new bool[2]; var revoHeal = new bool[2];
   bool revo0 = plays[0].Basic == "attack" && plays[0].Special == "revo";
   bool revo1 = plays[1].Basic == "attack" && plays[1].Special == "revo";
   var revo = new[] { revo0, revo1 };

   if (revo0 || revo1)
   {
    R.Big = "革命！";
    for (int i = 0; i < 2; i++)
    {
     if (revo[i])
     {
      P[i].Charge -= 3; dmg[1 - i] += 1; revoHeal[i] = true;
      R.Events.Add(new RoundEvent { Kind = EventKind.Revo, A = i, D = 1 - i, N = 1 });
      R.Lines.Add($"{N[i]}の革命！ ぜんぶの効果が消えて {N[1 - i]}に1ダメージ、{N[i]}はライフ+1");
     }
     else if (plays[i].Basic == "attack") P[i].Charge -= 1;
    }
   }
   else
   {
    bool nul = plays[0].Special == "null" || plays[1].Special == "null";
    R.Nullified = nul;
    if (nul) { R.Big = "無効！"; R.Events.Add(new RoundEvent { Kind = EventKind.Null }); R.Lines.Add("無効！ このラウンドの特殊カードはぜんぶ消えた"); }
    var eff = new[] { nul ? null : plays[0].Special, nul ? null : plays[1].Special };

    // 強奪：相手がこのラウンドに出した特殊カードを奪って、自分が使う（相手はその効果を使えない）
    var orig = (string[])eff.Clone();
    for (int i = 0; i < 2; i++)
    {
     if (orig[i] != "steal") continue;
     int j = 1 - i; eff[i] = null;
     // 回復だけは例外：バリアと一緒に出しても強奪される（回復するのは強奪した側）
     if (plays[j].Basic == "barrier" && orig[j] != "heal") { R.Events.Add(new RoundEvent { Kind = EventKind.StealBlocked, A = i, D = j }); R.Lines.Add($"{N[i]}の強奪は {N[j]}のバリアで防がれた"); continue; }
     var t = orig[j];
     if (t == null) { R.Lines.Add($"{N[i]}の強奪… {N[j]}は特殊カードを出していなかった"); continue; }
     if (t == "steal") { R.Lines.Add("おたがいの強奪が空ぶりした"); continue; }
     eff[j] = null;
     var tn = NaakoreCards.NameOf(t);
     if (t == "heal" || OkFor(t, plays[i].Basic)) { eff[i] = t; R.Events.Add(new RoundEvent { Kind = EventKind.Steal, A = i, D = j, Card = t }); R.Lines.Add($"{N[i]}が {N[j]}の{tn}を奪って使った！"); }
     else { R.Events.Add(new RoundEvent { Kind = EventKind.Steal, A = i, D = j, Card = t, Lost = true }); R.Lines.Add($"{N[i]}が {N[j]}の{tn}を奪った（でも{tn}は使えなかった）"); }
    }

    bool tied = false;
    for (int x = 0; x < 2; x++)
    {
     if (plays[x].Basic != "attack") continue;
     int y = 1 - x; int d = eff[x] == "amp" ? 2 : 1; bool pierce = eff[x] == "pierce";
     string yb = plays[y].Basic, ys = eff[y];
     string tag = (pierce ? "貫通 " : "") + (d == 2 ? "増幅 " : "");
     if (ys == "reflect" && !pierce)
     {
      dmg[x] += d; R.Events.Add(new RoundEvent { Kind = EventKind.Reflect, A = x, D = y, N = d });
      R.Lines.Add($"{N[x]}の{tag}攻撃を {N[y]}が反射！ {N[x]}に{d}ダメージ");
     }
     else if (yb == "attack" && eff[x] == "reflect" && eff[y] != "pierce") { /* 相手の攻撃を反射した側。あいこにはしない */ }
     else if (yb == "attack")
     {
      int dy = eff[y] == "amp" ? 2 : 1;
      if (pierce) { dmg[y] += d; R.Events.Add(new RoundEvent { Kind = EventKind.Hit, A = x, D = y, N = d, Pierce = true }); R.Lines.Add($"{N[x]}の貫通攻撃が 攻撃をつらぬいた！ {N[y]}に{d}ダメージ"); }
      else if (d > dy) { dmg[y] += d - dy; R.Events.Add(new RoundEvent { Kind = EventKind.Hit, A = x, D = y, N = d - dy, Over = true }); R.Lines.Add($"{N[x]}の増幅攻撃が押し勝った！ {N[y]}に{d - dy}ダメージ"); }
      else if (d == dy && !tied && eff[y] != "pierce") { tied = true; R.Events.Add(new RoundEvent { Kind = EventKind.Tie }); R.Lines.Add("攻撃どうしで あいこ"); }
     }
     else if (yb == "barrier" && !pierce) { R.Events.Add(new RoundEvent { Kind = EventKind.Block, A = x, D = y }); R.Lines.Add($"{N[x]}の{tag}攻撃は {N[y]}のバリアで防がれた"); }
     else if (yb == "charge" && ys == "dodge") { R.Events.Add(new RoundEvent { Kind = EventKind.Dodge, A = x, D = y }); R.Lines.Add($"{N[y]}は {N[x]}の{tag}攻撃を回避した"); }
     else { dmg[y] += d; R.Events.Add(new RoundEvent { Kind = EventKind.Hit, A = x, D = y, N = d, Pierce = pierce && yb == "barrier" }); R.Lines.Add($"{N[x]}の{tag}攻撃が当たった！ {N[y]}に{d}ダメージ"); }
    }

    for (int i = 0; i < 2; i++)
    {
     var p = P[i];
     if (plays[i].Basic == "attack") p.Charge -= 1;
     if (plays[i].Basic == "charge")
     {
      int add = 1 + (eff[i] == "store" ? 1 : 0);
      p.Charge = Math.Min(MaxCharge, p.Charge + add);
      R.Events.Add(new RoundEvent { Kind = EventKind.Charge, P = i, N = add });
     }
     if (eff[i] == "heal") heal[i] = true;
     if (eff[i] == "swap") R.SwapPending[i] = true;
    }
   }

   for (int i = 0; i < 2; i++)
   {
    var p = P[i];
    p.Life = Math.Max(0, p.Life - dmg[i]); p.Hits = dmg[i]; R.Damage[i] = dmg[i];
    if (heal[i]) { p.Life = Math.Min(MaxLife, p.Life + 1); R.Events.Add(new RoundEvent { Kind = EventKind.Heal, P = i }); R.Lines.Add($"{N[i]}は回復した（ライフ+1）"); }
    if (revoHeal[i]) { p.Life = Math.Min(MaxLife, p.Life + 1); R.Events.Add(new RoundEvent { Kind = EventKind.Heal, P = i }); }
    p.Last = plays[i].Basic; p.Charge = Math.Max(0, p.Charge);
    History[i][Array.IndexOf(NaakoreCards.Basics, plays[i].Basic)]++;
   }
   if (R.Lines.Count == 0) R.Lines.Add($"{N[0]}は{NaakoreCards.NameOf(plays[0].Basic)}、{N[1]}は{NaakoreCards.NameOf(plays[1].Basic)}");
   if (R.Big == "") R.Big = dmg[0] + dmg[1] > 0 ? "ヒット！" : "セーフ";
   if (P[0].Life <= 0 || P[1].Life <= 0) Winner = (P[0].Life <= 0 && P[1].Life <= 0) ? 2 : (P[0].Life <= 0 ? 1 : 0);
   R.Winner = Winner;
   Last = R;
   return R;
  }

  // ---------- 入替：手札を全部捨てて3枚引き、1枚捨てる ----------
  public List<string> BeginSwap(int seat)
  {
   var p = P[seat]; Discard.AddRange(p.Hand); p.Hand.Clear();
   var d = new List<string>();
   for (int k = 0; k < 3; k++) { var c = Draw(); if (c != null) d.Add(c); }
   if (d.Count <= HandSize) { p.Hand.AddRange(d); _swapDraw[seat] = null; return null; }
   _swapDraw[seat] = d; return new List<string>(d);
  }

  public void FinishSwap(int seat, int discardIndex)
  {
   var d = _swapDraw[seat]; if (d == null) return;
   discardIndex = Math.Max(0, Math.Min(d.Count - 1, discardIndex));
   Discard.Add(d[discardIndex]); d.RemoveAt(discardIndex);
   P[seat].Hand.AddRange(d); _swapDraw[seat] = null;
  }

  /// <summary>ラウンドの終わり：手札が2枚になるまで引く（席0から順に）</summary>
  public void Refill()
  {
   foreach (var p in P) while (p.Hand.Count < HandSize) { var c = Draw(); if (c == null) break; p.Hand.Add(c); }
  }
 }
}
