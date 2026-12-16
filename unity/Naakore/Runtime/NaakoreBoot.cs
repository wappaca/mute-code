// なあ、これ✊やろうぜ：空のシーンに置くだけで遊べる（動作確認用）
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RCJ.Games.Naakore
{
 /// <summary>空のシーンに置くだけで遊べる（動作確認用）</summary>
 public sealed class NaakoreBoot : MonoBehaviour
 {
  public Font font;
  void Start() { if (FindAnyObjectByType<NaakoreTable>() == null) NaakoreLauncher.Open(null, null, font); }

  /// <summary>ブラウザ版（シーン名 NaakoreWeb）は、シーンに何も置かなくても自動で始まる</summary>
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void AutoStart()
  {
   if (SceneManager.GetActiveScene().name != "NaakoreWeb") return;
   if (FindAnyObjectByType<NaakoreTable>() == null) NaakoreLauncher.Open();
  }
 }
}
