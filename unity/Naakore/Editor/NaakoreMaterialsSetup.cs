// なあ、これ✊やろうぜ：ビルドしたときにもシェーダーが入るように、マテリアルを Resources に自動で作る（エディターだけで動く）
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RCJ.Games.Naakore.EditorTools
{
 [InitializeOnLoad]
 static class NaakoreMaterialsSetup
 {
  static NaakoreMaterialsSetup() { EditorApplication.delayCall += Ensure; }

  [MenuItem("Tools/Naakore/マテリアルを作り直す")]
  static void Ensure()
  {
   var guids = AssetDatabase.FindAssets("NaakoreTable t:MonoScript");
   string root = "Assets/Naakore";
   if (guids.Length > 0)
   {
    var p = AssetDatabase.GUIDToAssetPath(guids[0]);
    root = Path.GetDirectoryName(Path.GetDirectoryName(p)).Replace('\\', '/');
   }
   if (!AssetDatabase.IsValidFolder(root + "/Resources")) AssetDatabase.CreateFolder(root, "Resources");
   string dir = root + "/Resources/Naakore";
   if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(root + "/Resources", "Naakore");
   bool srp = GraphicsSettings.currentRenderPipeline != null;
   var lit = Shader.Find(srp ? "Universal Render Pipeline/Lit" : "Standard");
   Make(dir + "/NaakoreLit.mat", lit, false);
   Make(dir + "/NaakoreLitCutout.mat", lit, true);
   Make(dir + "/NaakoreUnlit.mat", Shader.Find("Sprites/Default"), false);
   Make(dir + "/NaakoreUnlitCutout.mat", Shader.Find("Unlit/Transparent Cutout"), false);
   Make(dir + "/NaakoreUnlitColor.mat", Shader.Find("Unlit/Color"), false);
  }

  static void Make(string path, Shader s, bool cutout)
  {
   if (s == null) return;
   var m = AssetDatabase.LoadAssetAtPath<Material>(path);
   bool created = false;
   if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); created = true; }
   if (m.shader != s) m.shader = s;
   if (cutout)
   {
    m.SetFloat("_Mode", 1); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f);
    m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450;
   }
   EditorUtility.SetDirty(m);
   if (created) AssetDatabase.SaveAssets();
  }
 }
}
