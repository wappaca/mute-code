// かぶリバース：1試合の進行（Unityに依存しない純粋なC#）。2〜4人
using System;
using System.Collections.Generic;
using System.Linq;

namespace RCJ.Games.Kaburi
{
 public sealed class Pick
 {
  public int A, B;     // 手札の数字カードの番号（0〜2）
  public int Sp;       // 手札の特殊カードの番号
 }

 public sealed class KaburiMatch
 {
  public readonly Random Rng;
  public readonly int Players;
  public int Round;                                  // 1〜3（0=始まる前）
  public readonly int[] Score;
  public readonly int[][] Hand;
  public readonly List<SpType>[] Sp;
  /// <summary>場にある特殊カードの枚数（種類ごと）。毎ラウンドの始めに空になる（前のラウンドの効果は残らない）</summary>
  public readonly int[] Field = new int[KaburiCards.TypeCount];
  /// <summary>これまでに表になった特殊カードの枚数（場とすて札。CPUの読み用）</summary>
  public readonly int[] SpSeen = new int[KaburiCards.TypeCount];
  /// <summary>勝者なしで次のラウンドへ持ちこすポット</summary>
  public int Carry;
  public readonly Pick[] Picks;
  public readonly List<int> Seen = new List<int>();  // これまでに表になった数字
  public readonly List<RoundResult> History = new List<RoundResult>();
  public SpType? NewField;                           // このラウンドにめくられた場のカード
  public readonly int NumCopies, SpCopies;
  readonly List<int> _numDeck = new List<int>();
  readonly List<SpType> _spDeck = new List<SpType>();

  public bool Over { get { return Round > KaburiCards.Rounds; } }
  public int NumDeckCount { get { return _numDeck.Count; } }
  public int SpDeckCount { get { return _spDeck.Count; } }

  public KaburiMatch(int seed, int players = 2)
  {
   Rng = new Random(seed);
   Players = Math.Max(KaburiCards.MinPlayers, Math.Min(KaburiCards.MaxPlayers, players));
   Score = new int[Players]; Hand = new int[Players][]; Sp = new List<SpType>[Players]; Picks = new Pick[Players];
   for (int k = 0; k < Players; k++) { Hand[k] = new int[3]; Sp[k] = new List<SpType>(); }
   NumCopies = KaburiCards.NumCopies(Players); SpCopies = KaburiCards.SpCopies(Players);
   for (int v = 1; v <= 6; v++) for (int i = 0; i < NumCopies; i++) _numDeck.Add(v);
   foreach (var t in KaburiCards.All) for (int i = 0; i < SpCopies; i++) _spDeck.Add(t);
   Shuffle(_numDeck); Shuffle(_spDeck);
   for (int k = 0; k < Players; k++) for (int i = 0; i < KaburiCards.SpHand; i++) Sp[k].Add(Pop(_spDeck));
  }

  void Shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = a[i]; a[i] = a[j]; a[j] = t; } }
  static T Pop<T>(List<T> a) { var x = a[a.Count - 1]; a.RemoveAt(a.Count - 1); return x; }

  /// <summary>次のラウンドへ。場を空にして、数字を3枚ずつ配り、場に特殊カードを1枚めくる。試合が終わったら false</summary>
  public bool NextRound()
  {
   Round++;
   if (Over) return false;
   Array.Clear(Field, 0, Field.Length);
   for (int k = 0; k < Players; k++) for (int i = 0; i < 3; i++) Hand[k][i] = Pop(_numDeck);
   NewField = null;
   if (_spDeck.Count > 0) { var t = Pop(_spDeck); Field[(int)t]++; SpSeen[(int)t]++; NewField = t; }
   for (int k = 0; k < Players; k++) Picks[k] = null;
   return true;
  }

  public bool Valid(int seat, Pick p)
  {
   if (p == null || p.A == p.B || p.A < 0 || p.B < 0 || p.A > 2 || p.B > 2) return false;
   return Sp[seat].Count == 0 ? true : p.Sp >= 0 && p.Sp < Sp[seat].Count;
  }

  public bool Submit(int seat, Pick p)
  {
   if (Over || Picks[seat] != null || !Valid(seat, p)) return false;
   Picks[seat] = p; return true;
  }

  public bool AllSubmitted { get { return Picks.All(p => p != null); } }
  public bool BothSubmitted { get { return AllSubmitted; } }

  /// <summary>全員が出したら、オープンして計算する</summary>
  public RoundResult Open()
  {
   if (!AllSubmitted) return null;
   var vals = new int[Players][]; var sp = new SpType[Players];
   for (int k = 0; k < Players; k++)
   {
    var p = Picks[k];
    vals[k] = new[] { Hand[k][p.A], Hand[k][p.B] };
    sp[k] = Sp[k][p.Sp];
   }
   for (int k = 0; k < Players; k++) { Sp[k].RemoveAt(Picks[k].Sp); Field[(int)sp[k]]++; SpSeen[(int)sp[k]]++; }
   var r = KaburiCalc.Resolve(vals, Field, Round, Carry);
   Carry = r.CarryOut;
   r.Sp = sp;
   for (int k = 0; k < Players; k++) { Score[k] += r.Delta[k]; Seen.AddRange(vals[k]); }
   Array.Copy(Score, r.ScoreAfter, Players);
   // 使わなかった特殊カードは持ちこし、1枚補充（最終ラウンドのあとは補充しない）
   if (Round < KaburiCards.Rounds) for (int k = 0; k < Players; k++) if (_spDeck.Count > 0) Sp[k].Add(Pop(_spDeck));
   History.Add(r);
   return r;
  }

  /// <summary>まだ見えていない数字の枚数（自分の手札は見えている扱い）</summary>
  public int[] Unseen(int seat)
  {
   var c = new int[7];
   for (int v = 1; v <= 6; v++) c[v] = NumCopies;
   foreach (var v in Seen) c[v]--;
   if (!Over && Round >= 1) foreach (var v in Hand[seat]) c[v]--;
   for (int v = 1; v <= 6; v++) c[v] = Math.Max(0, c[v]);
   return c;
  }

  /// <summary>ほかの人が持っているかもしれない特殊カード（自分から見て、表になったものと自分の手札以外）</summary>
  public List<SpType> UnknownSp(int seat)
  {
   var res = new List<SpType>();
   foreach (var t in KaburiCards.All)
   {
    int n = SpCopies - SpSeen[(int)t] - Sp[seat].Count(x => x == t);
    for (int i = 0; i < n; i++) res.Add(t);
   }
   return res;
  }

  /// <summary>いちばん点が多い人（並んだら -1）</summary>
  public int Winner
  {
   get
   {
    int best = Score.Max();
    var top = Enumerable.Range(0, Players).Where(k => Score[k] == best).ToList();
    return top.Count == 1 ? top[0] : -1;
   }
  }
 }
}
