// なあ、これ✊やろうぜ：立体キャラのセリフ
using System.Collections.Generic;

namespace RCJ.Games.Naakore
{
 public static class NaakoreLines
 {
  static readonly string[] Keys = { "hello", "start", "charge1", "charge2", "barrier1", "barrier2", "attack1", "attack2", "special", "hit1", "hit2", "dodge", "block", "heal", "tie", "win", "lose" };
  static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
  {
   { "navy", new[] { "ルリです。よろしくお願いします。", "では、始めましょう。", "力を、溜めます。", "まだ、動きません。", "通しません。", "守りを固めます。", "そこです！", "いきます！", "これで、決めます！", "まだ、平気です。", "油断しました…", "見えています。", "防ぎました。", "落ち着きました。", "互角、ですね。", "私の勝ちですね。", "次は、負けません。" } },
   { "red", new[] { "アカネだ。手加減は、しないぞ！", "さあ、勝負だ！", "力が、みなぎる！", "もっと、もっとだ！", "来い、受けてやる！", "ここは、通さない！", "もらった！", "とどめだ！", "全力で、いくぞ！", "やるじゃないか！", "まだまだ、これからだ！", "遅い、遅い！", "その程度か？", "よし、元気が出た！", "いい勝負だな！", "どうだ、あたしの勝ちだ！", "くそ、もう一回だ！" } },
   { "green", new[] { "ワカバだよ。楽しく遊ぼうね！", "よし、がんばるね！", "ためて、ためて。", "じっくり、いこうね。", "守っちゃうよ！", "ここは、がまんだね。", "あたって！", "いくよ！", "とっておき、いくよ！", "いたたた。", "わあ、やられちゃった。", "ひらり、とね。", "ふう、間に合った。", "うん、元気いっぱい！", "おなじだったね！", "やった、勝っちゃった！", "負けちゃった。また遊ぼうね。" } },
   { "purple", new[] { "スミレよ。お手やわらかにね。", "ふふ、楽しみましょう。", "少し、待っていてね。", "あせらない、あせらない。", "あら、残念でした。", "お見通しよ。", "すきあり。", "こちらから、いくわね。", "本気を、見せてあげる。", "あら、やるじゃない。", "少し、痛かったわ。", "どこを、見ているの？", "読んでいたわ。", "生き返るわね。", "あら、気が合うわね。", "わたしの勝ち。いい勝負だったわ。", "あら、負けちゃった。お見事ね。" } },
   { "sky", new[] { "ミズキです。いい勝負にしましょう。", "いつでもどうぞ。", "流れを、読みます。", "静かに、ためて…", "波のように、受け流す。", "こおりの守りです。", "今です！", "すべてを、流します！", "これが、私の全力です！", "うっ、冷たい一撃…", "まだ、折れません。", "すり抜けました。", "届きませんよ。", "すっきりしました。", "同じ考えでしたね。", "きれいに決まりました！", "勉強になりました…" } },
   { "gold", new[] { "コハクだ。手は抜かないよ。", "よし、始めようか！", "まだまだ、ためるよ！", "ふふん、仕込み中さ。", "止めてみせる！", "かたいよ、私は！", "いただき！", "そこ、がら空きだ！", "とっておきを、見せてあげる！", "っと、やるね！", "今のは、効いたなあ…", "おっと、あぶない！", "はい、残念！", "よし、元気回復！", "あはは、おそろいだ！", "私の勝ち！ いい気分だね。", "まいった！ もう一回！" } },
  };
  static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { "navy", "ルリ" }, { "red", "アカネ" }, { "green", "ワカバ" }, { "purple", "スミレ" }, { "sky", "ミズキ" }, { "gold", "コハク" } };

  public static string NameOf(string id) { string n; return Names.TryGetValue(id, out n) ? n : ""; }
  /// <summary>「attack」のように頼むと、attack1 か attack2 をくじ引き</summary>
  public static string Pick(string key) { return System.Array.IndexOf(Keys, key) >= 0 ? key : key + UnityEngine.Random.Range(1, 3); }
  public static string Of(string id, string key) { string[] t; int k = System.Array.IndexOf(Keys, key); return k >= 0 && Text.TryGetValue(id, out t) ? t[k] : ""; }
 }
}
