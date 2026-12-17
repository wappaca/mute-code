// かぶリバース：ほかのメニューから起動するための入口
using System;
using UnityEngine;

namespace RCJ.Games.Kaburi
{
 public static class KaburiLauncher
 {
  /// <summary>
  /// ゲームを開く。onExit を渡すとタイトルに「もどる」ボタンが出て、押すと画面を閉じてから onExit が呼ばれる。
  /// 例：KaburiLauncher.Open(() => ShowMyMenu());
  /// </summary>
  public static KaburiTable Open(Action onExit = null, string playerName = null, Font font = null)
  {
   var go = new GameObject("Kaburi");
   var t = go.AddComponent<KaburiTable>();
   t.OnExit = onExit;
   if (!string.IsNullOrEmpty(playerName)) t.PlayerName = playerName;
   t.FontOverride = font;
   return t;
  }
 }
}
