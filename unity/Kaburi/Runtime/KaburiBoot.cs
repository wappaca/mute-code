// かぶリバース：空のシーンに置くだけで遊べる（動作確認用）。ブラウザ版（シーン名 KaburiWeb）は自動で起動する
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RCJ.Games.Kaburi
{
 /// <summary>空のシーンに置くだけで遊べる（動作確認用）</summary>
 public sealed class KaburiBoot : MonoBehaviour
 {
  public Font font;
  void Start() { if (FindAnyObjectByType<KaburiTable>() == null) KaburiLauncher.Open(null, null, font); }

  /// <summary>ブラウザ版のシーン（KaburiWeb）では、何も置かなくても起動する</summary>
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void AutoStart()
  {
   if (SceneManager.GetActiveScene().name != "KaburiWeb") return;
   if (FindAnyObjectByType<KaburiTable>() == null) KaburiLauncher.Open();
  }
 }
}
