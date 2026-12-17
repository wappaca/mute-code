// かぶリバース：空のシーンに置くだけで遊べる（動作確認用）
using UnityEngine;

namespace RCJ.Games.Kaburi
{
 /// <summary>空のシーンに置くだけで遊べる（動作確認用）</summary>
 public sealed class KaburiBoot : MonoBehaviour
 {
  public Font font;
  void Start() { if (FindAnyObjectByType<KaburiTable>() == null) KaburiLauncher.Open(null, null, font); }
 }
}
