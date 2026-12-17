// かぶリバース：1試合の進行（Unityに依存しない純粋なC#）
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
  public int Round;                                  // 1〜5（0=始まる前）
  public readonly int[] Score = new int[2];
  public readonly int[][] Hand = { new int[3], new int[3] };
  public readonly List<SpType>[] Sp = { new List<SpType>(), new List<SpType>() };
  public readonly int[] Field = new int[6];          // 場にある特殊カードの枚数（種類ごと）
  public readonly Pick[] Picks = new Pick[2];
  public readonly List<int> Seen = new List<int>();  // これまでに表になった数字
  public readonly List<RoundResult> History = new List<RoundResult>();
  public SpType? NewField;                           // このラウンドにめくられた場のカード
  readonly List<int> _numDeck = new List<int>();
  readonly List<SpType> _spDeck = new List<SpType>();

  public bool Over { get { return Round > KaburiCards.Rounds; } }
  public int NumDeckCount { get { return _numDeck.Count; } }
  public int SpDeckCount { get { return _spDeck.Count; } }

  public KaburiMatch(int seed)
  {
   Rng = new Random(seed);
   for (int v = 1; v <= 6; v++) for (int i = 0; i < KaburiCards.NumCopies; i++) _numDeck.Add(v);
   foreach (var t in KaburiCards.All) for (int i = 0; i < KaburiCards.SpCopies; i++) _spDeck.Add(t);
   Shuffle(_numDeck); Shuffle(_spDeck);
   for (int k = 0; k < 2; k++) for (int i = 0; i < KaburiCards.SpHand; i++) Sp[k].Add(Pop(_spDeck));
  }

  void Shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = a[i]; a[i] = a[j]; a[j] = t; } }
  static T Pop<T>(List<T> a) { var x = a[a.Count - 1]; a.RemoveAt(a.Count - 1); return x; }

  /// <summary>次のラウンドへ。数字を3枚ずつ配り、場に特殊カードを1枚めくる。試合が終わったら false</summary>
  public bool NextRound()
  {
   Round++;
   if (Over) return false;
   for (int k = 0; k < 2; k++) for (int i = 0; i < 3; i++) Hand[k][i] = Pop(_numDeck);
   NewField = null;
   if (_spDeck.Count > 0) { var t = Pop(_spDeck); Field[(int)t]++; NewField = t; }
   Picks[0] = Picks[1] = null;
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

  public bool BothSubmitted { get { return Picks[0] != null && Picks[1] != null; } }

  /// <summary>2人とも出したら、オープンして計算する</summary>
  public RoundResult Open()
  {
   if (!BothSubmitted) return null;
   var vals = new int[2][]; var sp = new SpType[2];
   for (int k = 0; k < 2; k++)
   {
    var p = Picks[k];
    vals[k] = new[] { Hand[k][p.A], Hand[k][p.B] };
    sp[k] = Sp[k][p.Sp];
   }
   for (int k = 0; k < 2; k++) { Sp[k].RemoveAt(Picks[k].Sp); Field[(int)sp[k]]++; }
   var r = KaburiCalc.Resolve(vals[0], vals[1], Field, Round);
   r.Sp = sp;
   for (int k = 0; k < 2; k++) { Score[k] += r.Delta[k]; Seen.AddRange(vals[k]); }
   r.ScoreAfter[0] = Score[0]; r.ScoreAfter[1] = Score[1];
   // 使わなかった特殊カードは持ちこし、1枚補充（最終ラウンドのあとは補充しない）
   if (Round < KaburiCards.Rounds) for (int k = 0; k < 2; k++) if (_spDeck.Count > 0) Sp[k].Add(Pop(_spDeck));
   History.Add(r);
   return r;
  }

  /// <summary>まだ見えていない数字の枚数（自分の手札は見えている扱い）</summary>
  public int[] Unseen(int seat)
  {
   var c = new int[7];
   for (int v = 1; v <= 6; v++) c[v] = KaburiCards.NumCopies;
   foreach (var v in Seen) c[v]--;
   if (!Over && Round >= 1) foreach (var v in Hand[seat]) c[v]--;
   for (int v = 1; v <= 6; v++) c[v] = Math.Max(0, c[v]);
   return c;
  }

  /// <summary>相手が持っているかもしれない特殊カード（自分から見て、場と自分の手札以外）</summary>
  public List<SpType> UnknownSp(int seat)
  {
   var res = new List<SpType>();
   foreach (var t in KaburiCards.All)
   {
    int n = KaburiCards.SpCopies - Field[(int)t] - Sp[seat].Count(x => x == t);
    for (int i = 0; i < n; i++) res.Add(t);
   }
   return res;
  }

  public int Winner { get { return Score[0] == Score[1] ? -1 : Score[0] > Score[1] ? 0 : 1; } }
 }
}
