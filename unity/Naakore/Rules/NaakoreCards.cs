// なあ、これ✊やろうぜ：カードの一覧（名前・色・出せるとき・効果・絵の図形）
// 絵は 48×48 のマス目の上の「丸」と「角丸の四角（回転あり）」だけでできている。Cut=true は穴をあける図形。
// Web版（mute-code/naakore/index.html）から自動で書き出した。
using System.Collections.Generic;

namespace RCJ.Games.Naakore
{
 public enum CardColor { Navy, Yellow, Red, Blue, Green }

 public struct Shape
 {
  public bool IsCircle, Cut;
  public float X, Y, W, H, R, Rot, PX, PY; // 丸：X,Y=中心 R=半径 ／ 四角：X,Y,W,H, R=角丸, Rot=回転(度) PX,PY=回転の中心
  public static Shape Circle(float cx, float cy, float r, bool cut) { return new Shape { IsCircle = true, X = cx, Y = cy, R = r, Cut = cut }; }
  public static Shape Rect(float x, float y, float w, float h, float rx, float rot, float px, float py, bool cut)
  { return new Shape { X = x, Y = y, W = w, H = h, R = rx, Rot = rot, PX = px, PY = py, Cut = cut }; }
 }

 public sealed class CardDef
 {
  public string Id, Name, Cond, Effect;
  public CardColor Color;
  public Shape[] Shapes;
  public bool IsBasic;
  /// <summary>選んだカードの下などに出す1行の説明</summary>
  public string Desc => (string.IsNullOrEmpty(Cond) || Cond == "いつでも" ? "" : Cond.Replace("と・", "と出す・").TrimEnd('と') + (Cond.EndsWith("と") ? "と出す。" : "。")) + Effect;
 }

 public static class NaakoreCards
 {
  public static readonly string[] Basics = { "barrier", "charge", "attack" };
  public static readonly Dictionary<string, CardDef> All = new Dictionary<string, CardDef>();
  public static readonly List<string> Order = new List<string>();
  /// <summary>山札の内訳（合計30枚）</summary>
  public static readonly Dictionary<string, int> Deck = new Dictionary<string, int>
  { {"store",6}, {"heal",3}, {"pierce",3}, {"amp",3}, {"revo",2}, {"reflect",2}, {"dodge",2}, {"swap",3}, {"steal",3}, {"null",3} };

  /// <summary>カードの裏の「にぎった手」のマーク</summary>
  public static readonly Shape[] Hands = new[]{
    Shape.Rect(38f,21f,10f,12f,2f,0f,0f,0f,false),
    Shape.Rect(24f,15f,17f,21f,7f,0f,0f,0f,false),
    Shape.Rect(37f,21f,1.6f,12f,0f,0f,0f,0f,true),
    Shape.Rect(0f,21f,10f,12f,2f,0f,0f,0f,false),
    Shape.Rect(8f,18f,14f,16f,6f,0f,0f,0f,false),
    Shape.Rect(8.5f,20f,1.6f,13f,0f,0f,0f,0f,true),
    Shape.Rect(16.5f,17.3f,20.5f,6.9f,3.45f,0f,0f,0f,true),
    Shape.Rect(17.5f,18.5f,18.5f,4.5f,2.25f,0f,0f,0f,false),
    Shape.Rect(16.5f,23.3f,20.5f,6.9f,3.45f,0f,0f,0f,true),
    Shape.Rect(17.5f,24.5f,18.5f,4.5f,2.25f,0f,0f,0f,false),
    Shape.Rect(16.5f,29.3f,20.5f,6.9f,3.45f,0f,0f,0f,true),
    Shape.Rect(17.5f,30.5f,18.5f,4.5f,2.25f,0f,0f,0f,false),
    Shape.Rect(11.5f,11.5f,15f,8.5f,4.25f,0f,0f,0f,true),
    Shape.Rect(12.5f,12.5f,13f,6.5f,3.25f,0f,0f,0f,false)};

  static void Add(string id, string name, CardColor color, string cond, string effect, Shape[] shapes)
  {
   All[id] = new CardDef { Id = id, Name = name, Color = color, Cond = cond, Effect = effect, Shapes = shapes, IsBasic = System.Array.IndexOf(Basics, id) >= 0 };
   Order.Add(id);
  }

  public static bool IsBasic(string id) => System.Array.IndexOf(Basics, id) >= 0;
  public static string NameOf(string id) => id != null && All.TryGetValue(id, out var d) ? d.Name : "";

  static NaakoreCards()
  {
   Add("barrier","バリア",CardColor.Navy,"","攻撃を防ぐ。2回続けては出せない",new[]{
    Shape.Circle(24f,30f,18f,false),
    Shape.Circle(24f,30f,11f,true),
    Shape.Rect(0f,30f,48f,18f,0f,0f,0f,0f,true),
    Shape.Rect(4f,30f,40f,5f,2.5f,0f,0f,0f,false)});
   Add("charge","溜める",CardColor.Navy,"","チャージ+1（最大3）。攻撃されるとライフ-1",new[]{
    Shape.Circle(10f,36f,5f,false),
    Shape.Circle(21f,30f,7.5f,false),
    Shape.Circle(36f,21f,10.5f,false)});
   Add("attack","攻撃",CardColor.Navy,"","チャージ1で攻撃。攻撃どうしはあいこ",new[]{
    Shape.Rect(22f,5f,4f,38f,2f,0f,0f,0f,false),
    Shape.Rect(22f,5f,4f,38f,2f,45f,24f,24f,false),
    Shape.Rect(22f,5f,4f,38f,2f,90f,24f,24f,false),
    Shape.Rect(22f,5f,4f,38f,2f,135f,24f,24f,false),
    Shape.Circle(24f,24f,10f,false)});
   Add("pierce","貫通",CardColor.Red,"攻撃と","バリア・反射・攻撃をつらぬく",new[]{
    Shape.Rect(21f,4f,6f,14f,2f,0f,0f,0f,false),
    Shape.Rect(21f,30f,6f,14f,2f,0f,0f,0f,false),
    Shape.Rect(4f,21.5f,34f,5f,2.5f,0f,0f,0f,false),
    Shape.Rect(28f,21.5f,14f,5f,2.5f,40f,40f,24f,false),
    Shape.Rect(28f,21.5f,14f,5f,2.5f,-40f,40f,24f,false)});
   Add("amp","増幅",CardColor.Red,"攻撃と","ダメージが2。攻撃とぶつかると差が入る",new[]{
    Shape.Rect(10f,21.5f,14f,5f,2.5f,40f,22f,24f,false),
    Shape.Rect(10f,21.5f,14f,5f,2.5f,-40f,22f,24f,false),
    Shape.Rect(28f,21.5f,14f,5f,2.5f,40f,40f,24f,false),
    Shape.Rect(28f,21.5f,14f,5f,2.5f,-40f,40f,24f,false)});
   Add("revo","革命",CardColor.Red,"攻撃と・3チャージ","ぜんぶ無効にして1ダメージ＋ライフ+1",new[]{
    Shape.Rect(9f,9f,30f,7f,2f,0f,0f,0f,false),
    Shape.Rect(9f,12f,7f,20f,3.5f,0f,0f,0f,false),
    Shape.Rect(20.5f,12f,7f,24f,3.5f,0f,0f,0f,false),
    Shape.Rect(32f,12f,7f,20f,3.5f,0f,0f,0f,false),
    Shape.Circle(12.5f,35f,4.5f,false),
    Shape.Circle(24f,39f,4.5f,false),
    Shape.Circle(35.5f,35f,4.5f,false)});
   Add("reflect","反射",CardColor.Blue,"いつでも","受けた攻撃をそのまま相手に返す",new[]{
    Shape.Rect(39f,6f,5f,36f,2.5f,0f,0f,0f,false),
    Shape.Circle(30f,24f,6f,false),
    Shape.Rect(6f,21.5f,16f,5f,2.5f,0f,0f,0f,false),
    Shape.Rect(6f,21.5f,14f,5f,2.5f,40f,8f,24f,false),
    Shape.Rect(6f,21.5f,14f,5f,2.5f,-40f,8f,24f,false)});
   Add("dodge","回避",CardColor.Blue,"溜めると","攻撃をよける（貫通もよける）",new[]{
    Shape.Circle(33f,24f,10f,false),
    Shape.Rect(4f,13f,16f,4f,2f,0f,0f,0f,false),
    Shape.Rect(9f,22f,12f,4f,2f,0f,0f,0f,false),
    Shape.Rect(4f,31f,16f,4f,2f,0f,0f,0f,false)});
   Add("heal","回復",CardColor.Green,"バリアと","ライフ+1（最大3）",new[]{
    Shape.Rect(19f,7f,10f,34f,3f,0f,0f,0f,false),
    Shape.Rect(7f,19f,34f,10f,3f,0f,0f,0f,false)});
   Add("store","蓄え",CardColor.Green,"溜めると","チャージがさらに+1",new[]{
    Shape.Rect(10f,15f,28f,28f,8f,0f,0f,0f,false),
    Shape.Rect(14f,6f,20f,7f,3f,0f,0f,0f,false),
    Shape.Rect(22f,21f,4f,16f,2f,0f,0f,0f,true),
    Shape.Rect(16f,27f,16f,4f,2f,0f,0f,0f,true)});
   Add("swap","入替",CardColor.Yellow,"いつでも","手札を捨てて3枚引き、2枚残す",new[]{
    Shape.Rect(6f,12.5f,32f,5f,2.5f,0f,0f,0f,false),
    Shape.Rect(28f,12.5f,14f,5f,2.5f,40f,40f,15f,false),
    Shape.Rect(28f,12.5f,14f,5f,2.5f,-40f,40f,15f,false),
    Shape.Rect(10f,30.5f,32f,5f,2.5f,0f,0f,0f,false),
    Shape.Rect(6f,30.5f,14f,5f,2.5f,40f,8f,33f,false),
    Shape.Rect(6f,30.5f,14f,5f,2.5f,-40f,8f,33f,false)});
   Add("steal","強奪",CardColor.Yellow,"いつでも","相手の特殊カードを奪って使う。バリアに防がれる（回復は防げない）",new[]{
    Shape.Rect(26f,5f,17f,23f,3f,0f,0f,0f,false),
    Shape.Circle(34.5f,16.5f,3.5f,true),
    Shape.Rect(8f,33.5f,30f,5f,2.5f,0f,0f,0f,false),
    Shape.Rect(6f,33.5f,14f,5f,2.5f,40f,8f,36f,false),
    Shape.Rect(6f,33.5f,14f,5f,2.5f,-40f,8f,36f,false)});
   Add("null","無効",CardColor.Yellow,"バリアと","このラウンドの特殊カードを全部消す",new[]{
    Shape.Circle(24f,24f,18f,false),
    Shape.Circle(24f,24f,12f,true),
    Shape.Rect(21f,4f,6f,40f,3f,45f,24f,24f,false)});
  }
 }
}
