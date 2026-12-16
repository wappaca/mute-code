// なあ、これ✊やろうぜ：空のシーンに置くだけで遊べる（動作確認用）
using UnityEngine;

namespace RCJ.Games.Naakore
{
 /// <summary>空のシーンに置くだけで遊べる（動作確認用）</summary>
 public sealed class NaakoreBoot : MonoBehaviour
 {
  public Font font;
  void Start() { NaakoreLauncher.Open(null, null, font); }
 }
}
