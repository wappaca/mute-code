// なあ、これ✊やろうぜ：立体キャラのセリフ（声の番号|文字）。声は「勇者は声を手に入れた！」の音源に合わせてある
using System.Collections.Generic;

namespace RCJ.Games.Naakore
{
 public static class NaakoreLines
 {
  static readonly string[] Keys = { "hello", "start", "charge1", "charge2", "barrier1", "barrier2", "attack1", "attack2", "special1", "special2", "hit1", "hit2", "dodge", "block", "heal", "tie", "win", "lose" };
  static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
  {
   { "navy", new[] { "00|やるしか、ないか。", "00|やるしか、ないか。", "16|これか。", "17|まだ、いけるか。", "07|この程度か。", "08|甘いな。", "02|そこ！", "04|決める！", "05|これで終わりだ！", "06|見せたくは、なかったのだがな。", "11|これは…！", "09|くっ…！", "08|甘いな。", "07|この程度か。", "18|助かる。", "22|ふん。", "13|相手を間違えたな。", "14|ここまでか…" } },
   { "red", new[] { "00|私に任せろ！", "00|私に任せろ！", "16|これだな。", "22|ふむ。", "05|見切った！", "07|甘い！", "03|でやっ！", "04|くらえ！", "06|後悔しても、知らないぞ！", "06|後悔しても、知らないぞ！", "09|うっ…！", "11|うあっ！", "08|遅い！", "07|甘い！", "18|助かった。", "21|あはは！", "13|出直してこい！", "14|不甲斐ない…" } },
   { "green", new[] { "00|行きますか。", "00|行きますか。", "16|これだね。", "24|ふんふん♪", "07|おっと。", "08|遅い、遅い。", "02|せい！", "04|いくよ！", "05|これで、どう？", "06|こんなのも、あるよ！", "10|あいた！", "11|くうっ…", "08|遅い、遅い。", "07|おっと。", "18|助かるよ。", "21|ふふっ。", "13|こんなもんかな。", "14|がんばったんだけどな…" } },
   { "purple", new[] { "00|はじめまして。そして、さようなら。", "03|行きましょ。", "16|どうぞ？", "23|そうね…", "02|怖くないわ。", "07|そよ風かしら？", "01|ほら！", "04|安息をあげる。", "05|これであなたも、一緒ね。", "05|これであなたも、一緒ね。", "10|うっ…！", "11|ああっ！", "07|そよ風かしら？", "02|怖くないわ。", "18|気が利くわね。", "21|まあ！", "13|また会いましょう。", "14|どうして…" } },
   { "sky", new[] { "00|絶対、負けません！", "04|行きます！", "16|これですね。", "22|うん…", "07|甘いですね。", "08|遅いです！", "02|えい！", "04|行きます！", "05|これで、決めます！", "06|終わりにしましょう！", "10|うっ…！", "11|うあっ！", "08|遅いです！", "07|甘いですね。", "18|助かります！", "21|えへへ。", "13|やりましたね！", "14|なんてこと…" } },
   { "gold", new[] { "00|私に勝てるかな？", "00|私に勝てるかな？", "16|どうぞ！", "17|サポートするよ！", "07|甘い、甘い！", "08|よっと！", "02|てい！", "04|耐えられるかな？", "05|これで、終わるよ！", "06|チェックメイトよ！", "09|くっ…！", "11|くうっ…！", "08|よっと！", "07|甘い、甘い！", "18|サンキュー！", "21|よっしゃ！", "13|オッケーオッケー、次に行こうか！", "14|まさか、負けるなんて…" } },
  };
  static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { "navy", "ルリ" }, { "red", "アカネ" }, { "green", "ワカバ" }, { "purple", "スミレ" }, { "sky", "ミズキ" }, { "gold", "コハク" } };
  static readonly Dictionary<string, string> Casts = new Dictionary<string, string> { { "navy", "紫月むら" }, { "red", "zero@" }, { "green", "とまと" }, { "purple", "密" }, { "sky", "天音直央" }, { "gold", "伊菜" } };

  public static string NameOf(string id) { string n; return Names.TryGetValue(id, out n) ? n : ""; }
  /// <summary>声の人の名前</summary>
  public static string CastOf(string id) { string n; return Casts.TryGetValue(id, out n) ? n : ""; }
  /// <summary>必ず画面に出す表記（音源の利用規約）</summary>
  public const string Credit = "声：勇者は声を手に入れた！（紫月むら・zero@・とまと・密・天音直央・伊菜）";
  /// <summary>「attack」のように頼むと、attack1 か attack2 をくじ引き</summary>
  public static string Pick(string key) { return System.Array.IndexOf(Keys, key) >= 0 ? key : key + UnityEngine.Random.Range(1, 3); }
  static string Raw(string id, string key) { string[] t; int k = System.Array.IndexOf(Keys, key); return k >= 0 && Text.TryGetValue(id, out t) ? t[k] : ""; }
  public static string Of(string id, string key) { var s = Raw(id, key); return s == "" ? "" : s.Substring(3); }
  public static string ClipOf(string id, string key) { var s = Raw(id, key); return s == "" ? "" : s.Substring(0, 2); }
 }
}
