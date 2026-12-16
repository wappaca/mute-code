// なあ、これ✊やろうぜ：ほかのメニューから起動するための入口
using System;
using UnityEngine;

namespace RCJ.Games.Naakore
{
 public static class NaakoreLauncher
 {
  /// <summary>
  /// ゲームを開く。onExit を渡すとタイトルに「もどる」ボタンが出て、押すと画面を閉じてから onExit が呼ばれる。
  /// 例：NaakoreLauncher.Open(() => ShowMyMenu());
  /// </summary>
  public static NaakoreTable Open(Action onExit = null, string playerName = null, Font font = null)
  {
   var go = new GameObject("Naakore");
   var t = go.AddComponent<NaakoreTable>();
   t.OnExit = onExit;
   if (!string.IsNullOrEmpty(playerName)) t.PlayerName = playerName;
   t.FontOverride = font;
   return t;
  }
 }
}
