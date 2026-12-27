# なあ、これ✊やろうぜ（Unity版・CPU戦）

Web版（`naakore/index.html`）と同じルールとCPUを、Unity用に移植したものです。
このフォルダをUnityプロジェクトにコピーすれば動きます。プレハブやシーンは使っていません。
3Dのテーブル（Let's Play! Oink Games 風の、照明を使わないフラットな見た目）で、カードは手札から場へ飛び、オープンで本当にめくれます。
カード・テーブル・こぶしは Blender で作り、光と影を焼き込んだ絵と立体を `Resources/Naakore/Art3D` に入れています（照明なしで動くので軽い。もとの .blend は `Blender~`）。効果音は `Resources/Naakore/Audio`、BGMは `Data~`（使うときに読みこむ）、文字は丸ゴシック（M PLUS Rounded 1c・SIL Open Font License）を `Resources/Naakore/Fonts` に入れています。

> Unity 6.7 LTS（6000.7.0f1）で、エラー0でコンパイルし、タイトル → CPU戦の画面まで動くことを確認済みです。
> 必要なパッケージは **uGUI（com.unity.ugui）** だけです。入っていないと `Image` や `Text` が見つからないエラーになるので、Package Manager で「Unity UI」を入れてください。

## 入っているもの

```
Naakore/
  Rules/    … ルールとCPU（Unityに依存しない純粋なC#。asmdef: RCJ.Naakore.Rules）
    NaakoreCards.cs   カード13種・山札30枚の内訳・カードの絵（図形データ）
    NaakoreMatch.cs   1試合の進行（出せるかの判定・オープンの処理・入替・補充・勝敗）
    NaakoreCpu.cs     CPU（弱い／普通／強い／最強／超最強）
  Runtime/  … 画面（uGUI をコードで組み立てる。asmdef: RCJ.Naakore）
    NaakoreTable.cs    対戦の画面（カットイン・入替・結果）
    NaakoreHome.cs     ホーム・キャラをえらぶ・きせかえ（NaakoreTable の続き）
    NaakoreGacha.cs    ガチャの画面と、レア度ごとの演出（NaakoreTable の続き）
    NaakoreBox.cs      持ち物・コイン・くじ引き
    NaakoreFx.cs       演出の部品（粒・光の筋・割れる画面・バグる画面）
    NaakoreData.cs     Data~ の絵とBGMを、使うときだけ読みこむ
    NaakoreModels.cs   Blender で作った立体・絵・材質を読みこむ
    NaakoreArt.cs      カードのマーク・角丸をコードで描く
    NaakoreSfx.cs      効果音とBGM
    NaakoreLauncher.cs 起動用の入口  NaakoreLauncher.Open(onExit)
    NaakoreBoot.cs     空のシーンに置くだけで遊べる確認用コンポーネント
```

## 入れ方

1. このフォルダ `Naakore` を、プロジェクトの `Assets/RCJ/Games/Naakore/` などにまるごとコピーする。
2. 確認：新しい空のシーンを作り、空のGameObjectに `NaakoreBoot` を付けて再生する。タイトルが出ればOK。
3. ゲームのメニューから開くときは、次のように呼ぶ：

```csharp
using RCJ.Games.Naakore;

// 例：メニューのボタンから
NaakoreLauncher.Open(onExit: () => { /* メニューに戻す処理 */ });
```

- `onExit` を渡すと、タイトル画面に「もどる」ボタンが出ます。押すとゲームの画面を消してから `onExit` が呼ばれます。
- 呼ぶ側のコードが自分の asmdef の中にある場合は、その asmdef の References に `RCJ.Naakore` を足してください（Assembly-CSharp からはそのまま呼べます）。

## メモ

- 画面は 1440×810 を基準に、どの画面サイズでも全体が入るように拡大縮小します（Screen Space Overlay、sortingOrder 500）。
- EventSystem がシーンになければ自動で作ります。新しい Input System が入っていれば `InputSystemUIInputModule` を使い、なければ従来の入力を使います。
- 日本語フォントは Windows の「Yu Gothic UI／メイリオ」などを自動で探します。TextMeshPro ではなく従来の `UnityEngine.UI.Text` です。
  プロジェクトの日本語フォントを使いたいときは `NaakoreLauncher.Open(onExit, font: 好きなFont)` で渡せます。
- `Time.timeScale` が0でも動くように、時間は unscaled で数えています。
- 超最強CPU（相手の手札と山札の順番を見て2ラウンド先まで読む）は、画面のレベル選択には出していません。コードからは `CpuLevel.Omni` で使えます。
- オンライン対戦はまだです（CPU戦のみ）。

## Claudeに頼む文（MCP for Unity を使っているとき）

プロジェクトを開いたPCのClaudeに、下の文をそのまま貼ってください。

```
Assets の中に「なあ、これ✊やろうぜ」というカードゲームのフォルダ（Naakore）を入れました。
namespace は RCJ.Games.Naakore で、asmdef は RCJ.Naakore.Rules（ルール）と RCJ.Naakore（画面）です。
次のことをやってください。

1. まずコンソールのコンパイルエラーをすべて直してください。
   ルール（Rules フォルダ）の動きは変えず、エラーだけ直してください。uGUI（com.unity.ugui）が必要です。
2. HOO HOO のゲーム一覧（GameCatalog / IGameInfo。MuteGameInfo や BananaGameInfo と同じ形）に
   「なあ、これ✊やろうぜ」を追加してください。
   選ばれたときは NaakoreLauncher.Open(onExit) を呼び、onExit でもとのメニュー（ロビー）に戻るようにしてください。
   まずはCPU戦だけでいいです（ルーム・オンライン対戦にはまだつながなくていい）。
3. 空のシーンに NaakoreBoot を置いて再生し、タイトル → CPU「普通」で1試合 → 結果 → タイトルへ戻る、まで動くか確認してください。
   日本語が豆腐（□）になったら、プロジェクトにある日本語フォントを NaakoreLauncher.Open の font に渡してください。
```

## ブラウザ版（スマホ対応）
- メニュー「Tools > Naakore > ブラウザ版をビルド」で WebGL 版を作れる（WebGL のモジュールが必要）。
- 出力フォルダをそのまま GitHub Pages や itch.io（HTML ゲームとして zip でアップロード）に置けば、iPhone・Android のブラウザで遊べる。
- スマホ向けのページ（画面いっぱい・縦持ち・横持ちのどちらでも遊べる・横向きのとき全画面ボタン）は自動で作られる（Assets/WebGLTemplates/Naakore）。

## ガチャ・ホーム・きせかえ

- **コインはゲームの中だけのもの**（お金は使わない）。はじめに3000、勝つと 弱い100・普通150・強い200・最強300、負けても50、1日1回のボーナス300。1回100・10回1000。
- 確率：コモン57.5%・レア28%・スーパーレア12%・ウルトラレア2%（キャラ）・シークレット0.5%。10回引きはSR以上が1つ確定、100回以内にUR以上が確定。かぶりはコインに戻る（5・10・30・200・500）。数字は `NaakoreBox.cs` の上のほう。ゲームの「出る確率と中身」にも同じ数字が出る。
- 中身は全73種：カード20・場16・手2・キャラ5・演出11・ホーム曲8・バトル曲11。増やすときは `NaakoreSkin.cs` の表の**いちばん後ろ**に1行足す。
- 流れ：夜空から流れ星が降り（10回なら10個）、割れて中身が出る。星の色がレア度（白・青・金・虹）。虹色はウルトラレア以上が確定。
- 演出だけ見たいとき：ページのアドレスに `?demo=c` `r` `sr` `ur` `sec` を付けてガチャを引く（コインも持ち物も変わらない）。
- 「演出：ひかえめ」にすると、光とゆれを弱くする（動く場も、ゆっくり・ひかえめになる）。
- **スーパーレア以上の場は動く**：ネオン街・溶岩・宇宙・金びょうぶ・ジャズバー・カジノ・ナイトクラブ・虹の銀河。動きは `Resources/Naakore/Art3D/NaakoreMat.shader`、対応表は `NaakoreTable.cs` の `Moving`。
- 着せかえの見た目だけ確かめたいとき：アドレスに `?try=種類.番号`（例 `?try=1.13,3.2`＝場13番・キャラ2番）。保存はされない。

### お試し
まだ持っていない着せかえも、おすと実際のテーブルで見られる（カード・場・手・演出。曲はその場で流れる。キャラは「キャラをえらぶ」で見られる）。左右のボタンで次々に見られ、閉じると元にもどる。`NaakoreHome.cs` の `ShowTry` と `NaakoreSkin.Peek`。

### じぶんの写真をカードにする
「きせかえ」→「カード」→「じぶんの写真を カードにする」。カード13種とうら2種の、それぞれの背景に写真を使える（位置・大きさ・向きを合わせられる）。名前・効果・アイコンは写真の上に重なる。
- 写真は**その端末のブラウザの中だけ**に保存（IndexedDB `naakore-photo`）。どこにも送らない。ブラウザのデータを消すと写真も消える。
- `Runtime/NaakorePhoto.cs`（カードの絵に重ねる）・`Plugins/WebGL/NaakorePhoto.jslib`（えらぶ画面と保存）・`Data~/cards_over.bytes`（重ねる枠。作り方は `Blender~/skin/photo.py`）。Unity のエディタではファイルをえらぶ窓が開く。

### Data~ フォルダ
きせかえのカード・場の絵と、BGM（mp3）。最初のダウンロードを軽くするため、ゲーム本体には入れず、使うときだけ読みこむ。**ブラウザ版を置くときは、中身を `index.html` と同じ場所の `data/` にコピーする**（Unity のエディタでは、このフォルダから直接読む）。

### BGM（OpenGameArt、すべて CC0）
ボサノバ＝SpringySpringo「Bossa Shop Theme」／温泉の町＝Kistol「Hot Springs Town」／ローファイ＝HoliznaCC0「Puppy Love」／お琴＝Tozan「Lapsy Koto」／宇宙戦＝MintoDog「Space Battle」／ジャズ＝MintoDog「Jazzy Battle Theme」／スウィング＝G_P「Electro Swing type」／はげしい戦い＝MintoDog「Hard Battle 1」／ロック＝HydroGene「JRPG Epic Rock Battle Theme #1」／ボス琴＝G_P「Boss_Koto」／夜のバー＝iamoneabe「Mister Blues」／ジャズの街＝Jolt Eagle「Jolt Eagle Soundtracks」の jazz-city1／カフェバー＝OatCog「Coffee House Bump」／ナイトクラブ＝tricksntraps「Night Club Chill」／メロディックEDM＝Fupi「Espelhar」／ヘビーEDM＝LowSociety「Heavy edm」／ツイストEDM＝LowSociety「Twisted edm」／エレクトロスウィング＝G_P「Electon't swing」／ファンキーハウス＝Of Far Different Nature「Funky House」／ガチャ画面＝MintoDog「Sky Trance」。NCS の曲は、動画・配信では無料でも、ゲームに入れるには別の契約が要るので使っていない（https://ncs.io/usage-policy）。長い曲は約90秒でくり返すように短くし、音量をそろえた。
「いつもの」2曲と効果音は、このゲーム用に作ったもの。

## うごくイラストのキャラ（Live2D 風）

カードがめくられると、2人のキャラが出てきて、出したカードのとおりに動きます（溜める・バリアの構え・攻撃・よける・くらう・勝ち・負け・待ち）。まばたき・息・髪のなびき・首のかたむき・しゃべる口つき。
「キャラをえらぶ」で、自分と相手を選べます（ルリ・アカネ・ワカバ・スミレ・ミズキ・コハク。相手は「おまかせ」もできる。自分を「なし」にするとキャラは出ません）。

1枚のイラストを「後ろ髪・体・顔・目・上まつげ・口・前髪」に切り分け、かくれていた所を描き足して、細かいあみ目で曲げて動かしています（Live2D のソフトやライブラリは使っていません）。まばたきは、絵の本物のまつげが下りてきて瞳をかくす方式です。

- `Runtime/NaakoreActor.cs`：キャラ1人（姿勢・まばたき・髪のばね・口）　- `Runtime/NaakoreStage.cs`：2人を立たせる舞台
- `Data~/live_名前.bytes`：絵と設定（使うときだけ読む）　- `Resources/Naakore/Chr`：シェーダー2つ
- `Blender~/l2d/`：作ったスクリプト。順番は 拡大 `up.py` → 背景ぬき `matte.py` → 切り分け `seg.py` → 描き足し `build.py` → まとめ `pack.py`。目の形は `eyes.py`
- ミズキはルリの絵、コハクはアカネの絵を、左右反転して色を変えたもの。自分の絵ができたら差しかえる

### セリフと声

試合の始まり・カードを出したとき・当たったとき・決着などに、キャラが声つきでしゃべり、口も動きます。声だけ消すときは「キャラをえらぶ」画面の「声 ON」を押します。

声は、声優さんたちがゲーム用に配布している戦闘ボイスです。タイトル画面の表記は利用規約で必要なので、消さないでください。

- 【提供】勇者は声を手に入れた！
- 【リンク】https://taiyakimh.wixsite.com/taiyakiya/bravevoice-top
- 【アクター】紫月むら（ルリ）・zero@（アカネ）・とまと（ワカバ）・密（スミレ）・天音直央（ミズキ）・伊菜（コハク）

**音声ファイルは再配布が禁止なので、このソースには入っていません。** 無くてもゲームは動きます（文字だけになります）。使うときは、上のリンクから各アクターの音源をダウンロードし、`Blender~/voice/make.py` で `Resources/Naakore/Voice/v_*.wav` を作ってください。

- `Runtime/NaakoreLines.cs`：セリフの表　- `Runtime/NaakoreVoice.cs`：声を鳴らす・口の動き
