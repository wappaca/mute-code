// かぶリバース：ブラウザ版（WebGL）をビルドする。スマホ（iPhone・Android）のブラウザでも遊べる
// メニュー「Tools > Kaburi > ブラウザ版をビルド」：プロジェクトの Builds/KaburiWeb に出力する
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RCJ.Games.Kaburi.EditorTools
{
 public static class KaburiWebBuild
 {
  const string ScenePath = "Assets/KaburiWeb.unity";
  const string TemplateDir = "Assets/WebGLTemplates/Kaburi";
  public const string OutDir = "Builds/KaburiWeb";

  [MenuItem("Tools/Kaburi/ブラウザ版をビルド")]
  static void BuildMenu()
  {
   string err = Build(OutDir);
   if (string.IsNullOrEmpty(err)) { Debug.Log("かぶリバース：ブラウザ版のビルドができました → " + Path.GetFullPath(OutDir)); EditorUtility.RevealInFinder(OutDir); }
   else Debug.LogError("かぶリバース：ビルドに失敗しました " + err);
  }

  /// <summary>WebGL でビルドする。うまくいったら空文字、失敗したら理由を返す</summary>
  public static string Build(string outDir)
  {
   MakeScene();
   MakeTemplate();
   PlayerSettings.companyName = "Right Click Jumpers";
   PlayerSettings.productName = "かぶリバース";
   PlayerSettings.WebGL.template = "PROJECT:Kaburi";
   // gzip ＋「解凍フォールバック」：GitHub Pages や itch.io など、どこに置いても動く
   PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
   PlayerSettings.WebGL.decompressionFallback = true;
   PlayerSettings.WebGL.dataCaching = true;
   PlayerSettings.runInBackground = false;
   PlayerSettings.stripEngineCode = false;

   var opt = new BuildPlayerOptions
   {
    scenes = new[] { ScenePath },
    locationPathName = outDir,
    target = BuildTarget.WebGL,
    options = BuildOptions.None,
   };
   var rep = BuildPipeline.BuildPlayer(opt);
   if (rep.summary.result == BuildResult.Succeeded) return "";
   return rep.summary.result + " (errors: " + rep.summary.totalErrors + ")";
  }

  static void MakeScene()
  {
   // 開いているシーンには触らない：空のシーンファイルを直接書く。起動は KaburiBoot.AutoStart が行う
   if (File.Exists(ScenePath)) return;
   File.WriteAllText(ScenePath, "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
   AssetDatabase.ImportAsset(ScenePath);
  }

  static void MakeTemplate()
  {
   Directory.CreateDirectory(TemplateDir);
   File.WriteAllText(Path.Combine(TemplateDir, "index.html"), Html);
   AssetDatabase.Refresh();
  }

  // スマホ向け：画面いっぱい・拡大やスクロールなし・縦向きなら「横にしてね」・全画面ボタン
  const string Html = @"<!DOCTYPE html>
<html lang=""ja"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover"">
<meta name=""apple-mobile-web-app-capable"" content=""yes"">
<meta name=""mobile-web-app-capable"" content=""yes"">
<meta name=""theme-color"" content=""#556077"">
<title>{{{ PRODUCT_NAME }}}</title>
<style>
 html,body{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#556077;overscroll-behavior:none;touch-action:none;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none}
 #unity-canvas{position:fixed;inset:0;width:100vw;height:100vh;height:100dvh;display:block;background:#556077;outline:none}
 #loading{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;color:#fff;font:700 18px system-ui,sans-serif;gap:16px}
 #bar{width:min(60vw,360px);height:12px;border-radius:6px;background:rgba(255,255,255,.18);overflow:hidden}
 #fill{height:100%;width:0;background:#F5A623;border-radius:6px;transition:width .2s}
 #rotate{position:fixed;inset:0;display:none;flex-direction:column;align-items:center;justify-content:center;gap:18px;background:#556077;color:#fff;font:700 20px system-ui,sans-serif;text-align:center;z-index:10}
 #rotate .ph{width:54px;height:90px;border:5px solid #F5A623;border-radius:12px;animation:rot 1.6s ease-in-out infinite}
 @keyframes rot{0%,20%{transform:rotate(0)}60%,100%{transform:rotate(-90deg)}}
 @media (orientation:portrait) and (pointer:coarse){#rotate{display:flex}}
 #fs{position:fixed;right:10px;bottom:10px;z-index:5;display:none;padding:8px 12px;border:0;border-radius:10px;background:rgba(27,34,63,.75);color:#fff;font:700 13px system-ui,sans-serif}
</style>
</head>
<body>
<canvas id=""unity-canvas"" tabindex=""-1""></canvas>
<div id=""loading""><div>{{{ PRODUCT_NAME }}}</div><div id=""bar""><div id=""fill""></div></div><div id=""pct"">読み込み中…</div></div>
<div id=""rotate""><div class=""ph""></div><div>スマホを横向きにしてね</div></div>
<button id=""fs"">全画面</button>
<script>
 var buildUrl = ""Build"";
 var config = {
  dataUrl: buildUrl + ""/{{{ DATA_FILENAME }}}"",
  frameworkUrl: buildUrl + ""/{{{ FRAMEWORK_FILENAME }}}"",
  codeUrl: buildUrl + ""/{{{ CODE_FILENAME }}}"",
#if MEMORY_FILENAME
  memoryUrl: buildUrl + ""/{{{ MEMORY_FILENAME }}}"",
#endif
#if SYMBOLS_FILENAME
  symbolsUrl: buildUrl + ""/{{{ SYMBOLS_FILENAME }}}"",
#endif
  streamingAssetsUrl: ""StreamingAssets"",
  companyName: {{{ JSON.stringify(COMPANY_NAME) }}},
  productName: {{{ JSON.stringify(PRODUCT_NAME) }}},
  productVersion: {{{ JSON.stringify(PRODUCT_VERSION) }}},
  devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2)
 };
 var canvas = document.getElementById(""unity-canvas"");
 document.addEventListener(""gesturestart"", function(e){ e.preventDefault(); });
 var s = document.createElement(""script"");
 s.src = buildUrl + ""/{{{ LOADER_FILENAME }}}"";
 s.onload = function(){
  createUnityInstance(canvas, config, function(p){
   document.getElementById(""fill"").style.width = (p * 100) + ""%"";
   document.getElementById(""pct"").textContent = ""読み込み中… "" + Math.round(p * 100) + ""%"";
  }).then(function(u){
   document.getElementById(""loading"").style.display = ""none"";
   var fs = document.getElementById(""fs"");
   if (document.fullscreenEnabled || document.webkitFullscreenEnabled) {
    fs.style.display = ""block"";
    fs.onclick = function(){ u.SetFullscreen(1); };
    document.addEventListener(""fullscreenchange"", function(){ fs.style.display = document.fullscreenElement ? ""none"" : ""block""; });
   }
  }).catch(function(m){ document.getElementById(""pct"").textContent = ""読み込めませんでした: "" + m; });
 };
 document.body.appendChild(s);
</script>
</body>
</html>
";
 }
}
