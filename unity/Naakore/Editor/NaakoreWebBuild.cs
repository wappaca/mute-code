// なあ、これ✊やろうぜ：ブラウザ版（WebGL）をビルドする。スマホ（iPhone・Android）のブラウザでも遊べる
// メニュー「Tools > Naakore > ブラウザ版をビルド」
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RCJ.Games.Naakore.EditorTools
{
 public static class NaakoreWebBuild
 {
  const string ScenePath = "Assets/NaakoreWeb.unity";
  const string TemplateDir = "Assets/WebGLTemplates/Naakore";

  [MenuItem("Tools/Naakore/ブラウザ版をビルド")]
  static void BuildMenu()
  {
   string dir = EditorUtility.SaveFolderPanel("ビルドの出力先", "", "NaakoreWeb");
   if (!string.IsNullOrEmpty(dir)) Build(dir);
  }

  /// <summary>WebGL でビルドする。うまくいったら空文字、失敗したら理由を返す</summary>
  public static string Build(string outDir)
  {
   MakeScene();
   MakeTemplate();
   PlayerSettings.companyName = "Right Click Jumpers";
   PlayerSettings.productName = "なあ、これ✊やろうぜ";
   PlayerSettings.WebGL.template = "PROJECT:Naakore";
   // gzip ＋「解凍フォールバック」：GitHub Pages や itch.io など、どこに置いても動く
   PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
   PlayerSettings.WebGL.decompressionFallback = true;
   PlayerSettings.WebGL.dataCaching = true;
   // 中身が変わるとファイル名も変わる。更新したとき、スマホに残った古いファイルと混ざって動かなくなるのを防ぐ
   PlayerSettings.WebGL.nameFilesAsHashes = true;
   PlayerSettings.runInBackground = false;
   // コードの中だけで使う部品（当たり判定など）が削られないように
   PlayerSettings.stripEngineCode = false;
   QualitySettings.antiAliasing = 4; // 立体の枠やこぶしのふちをなめらかに

   var opt = new BuildPlayerOptions
   {
    scenes = new[] { ScenePath },
    locationPathName = outDir,
    target = BuildTarget.WebGL,
    options = BuildOptions.CleanBuildCache,
   };
   var rep = BuildPipeline.BuildPlayer(opt);
   if (rep.summary.result == BuildResult.Succeeded) return "";
   return rep.summary.result + " (errors: " + rep.summary.totalErrors + ")";
  }

  static void MakeScene()
  {
   // 開いているシーンには触らない：空のシーンファイルを直接書く。起動は NaakoreBoot.AutoStart が行う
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

  // スマホ向け：画面いっぱい・拡大やスクロールなし・縦でも横でも遊べる・全画面ボタン（横向きのとき）
  const string Html = @"<!DOCTYPE html>
<html lang=""ja"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover"">
<meta name=""apple-mobile-web-app-capable"" content=""yes"">
<meta name=""mobile-web-app-capable"" content=""yes"">
<meta name=""theme-color"" content=""#163061"">
<title>{{{ PRODUCT_NAME }}}</title>
<style>
 html,body{margin:0;padding:0;width:100%;height:100%;overflow:hidden;background:#163061;overscroll-behavior:none;touch-action:none;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none}
 #unity-canvas{position:fixed;inset:0;width:100vw;height:100vh;height:100dvh;display:block;background:#163061;outline:none}
 #loading{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;color:#fff;font:700 18px system-ui,sans-serif;gap:16px}
 #bar{width:min(60vw,360px);height:12px;border-radius:6px;background:rgba(255,255,255,.18);overflow:hidden}
 #fill{height:100%;width:0;background:#FFC83D;border-radius:6px;transition:width .2s}
 #fs{position:fixed;right:10px;bottom:10px;z-index:5;display:none;padding:8px 12px;border:0;border-radius:10px;background:rgba(10,23,56,.7);color:#fff;font:700 13px system-ui,sans-serif}
 @media (orientation:portrait){#fs{display:none !important}}
 #err{display:none;position:fixed;inset:0;z-index:9;box-sizing:border-box;padding:24px;flex-direction:column;align-items:center;justify-content:center;gap:18px;background:#163061;color:#fff;font:700 17px/1.7 system-ui,sans-serif;text-align:center}
 #err button{padding:14px 30px;border:0;border-radius:14px;background:#FFC83D;color:#22305f;font:700 19px system-ui,sans-serif;touch-action:manipulation}
 #errmsg{max-width:90vw;max-height:5.2em;overflow:hidden;color:#9fb0d6;font:12px/1.3 monospace;word-break:break-all}
</style>
</head>
<body>
<canvas id=""unity-canvas"" tabindex=""-1""></canvas>
<div id=""loading""><div>{{{ PRODUCT_NAME }}}</div><div id=""bar""><div id=""fill""></div></div><div id=""pct"">読み込み中…</div></div>
<button id=""fs"">全画面</button>
<div id=""err""><div>読み込めませんでした。<br>もう一度ためしてください。</div><button id=""retry"">もう一度読み込む</button><div id=""errmsg""></div></div>
<script>
 // 失敗したら、1回だけ自動で新しく読み直す。それでもだめなら、短い説明とボタンを出す
 var failed = false;
 function reloadFresh(){ location.replace(location.pathname + ""?r="" + Date.now()); }
 function fail(m){
  if (failed) return; failed = true;
  if (location.search.indexOf(""r="") < 0) { reloadFresh(); return; }
  document.getElementById(""errmsg"").textContent = String(m && m.message || m).slice(0, 220);
  document.getElementById(""err"").style.display = ""flex"";
  document.getElementById(""retry"").onclick = reloadFresh;
 }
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
  }).catch(fail);
 };
 s.onerror = function(){ fail(""loader""); };
 document.body.appendChild(s);
</script>
</body>
</html>
";
 }
}
