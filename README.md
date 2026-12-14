# CRC3D3.MToonMaid.Plugin

CRC 3D 3 の名前のあるキャラのトゥーンシェーダーを、MToon (VRM) ベースのシェーダーに置き換える BepInEx プラグインです。
COM3D2 / COM3D2.5 向けの [COM3D2.MToonMaid.Plugin](https://github.com/kidonaru/COM3D2.MToonMaid.Plugin)（v1.2.1.0）を
CRC 3D 3（Unity 2022 / URP）へ移植したもので、同じ項目で調整でき、同じ形式のプリセットを使えます。

## 導入と使い方

導入方法・使い方・設定は、ドキュメントサイトにまとめています。

- [MToonMaid のページ](https://kidonaru.github.io/CRC3D3.Docs/plugins/mtoon-maid)
- [BepInEx の導入](https://kidonaru.github.io/CRC3D3.Docs/guide/bepinex)（はじめて MOD を入れるときはここから）

### 瞳の色に影と反射を合わせる

「瞳」→「プリセット」の「2Dアニメ」は、左右それぞれの虹彩から影・反射と8個のハイライトの色を作ります。補色を使う影・反射と1・4・8番の光は、彩度を補正後の65%に抑えます。ゲーム側の瞳の色は変更しません。

手持ちの設定で使うには、「瞳」→「影・明るさ」の「瞳色連動にHSVを使う」をオンにします。「影の瞳色連動」または「反射の瞳色連動」を上げると、虹彩からの色相差・彩度差・明度差を調整できます。連動が0なら固定色、1なら補正した虹彩色を使います。補正は「虹彩の透明感」で描く影と反射にも効きます。

色相は度数、彩度差と明度差はパーセントポイントで指定します。色相は一周すると元に戻り、彩度と明度は0～100%に収まります。「彩度倍率」はその後に掛けます。例えば彩度60%の瞳に彩度差−20、彩度倍率0.65を指定すると、彩度は40%から26%になります。灰色に近い瞳では彩度差の影響を弱めます。

「瞳」→「ハイライト」で番号を選び「虹彩の色を使う」をオンにすると、その光の芯に独自の補正を指定できます。オフにすると元の固定色に戻ります。白い主光を残したい場合はオフのままにします。にじみの色は別に指定できます。

### ハイライトごとに形を変える

「瞳」→「ハイライト」で番号を選び、「角の強さ」を調整します。0で楕円、1で角の丸い四角形になります。「虹彩の透明感」を変えても形は変わりません。旧設定は読み込み時に各ハイライトへ従来の形を引き継ぎます。

## 規約

### MOD規約

※MODはKISSサポート対象外です。
※MODを利用するに当たり、問題が発生してもKISSは一切の責任を負いかねます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」を購入されている方のみが利用できます。
※「カスタムメイド3D2」か「カスタムオーダーメイド3D2」か「CR EditSystem」（KCES以降を含む）か「カスタムロマンスシティ3D3」上で表示する目的以外の利用は禁止します。
※これらの事項は https://kisskiss.tv/kiss/diary.php?no=558 を優先します。

他の機能追加などをしたい場合は、リポジトリを公開しているのでこちらにPRをお願いします。
https://github.com/kidonaru/CRC3D3.MToonMaid.Plugin

質問、要望などは@kidonaruまで (可能な範囲で対応します)
https://twitter.com/kidonaru

## ライセンス

MToon 本体のシェーダー（`MToon10`）は [UniVRM](https://github.com/vrm-c/UniVRM) の MToon10 を改変したものです（MIT License、`LICENSE-UniVRM.txt`）。
複製したライブラリの出典とライセンスは [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) にあります。

## 開発者向け

- ビルド: `dotnet build -p:GameDir="<ゲームフォルダ>"`
- テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="<ゲームフォルダ>"`
- 配備（ゲーム停止中のみ）: `dotnet build -p:GameDir="<ゲームフォルダ>" -p:Deploy=true`。同梱プリセットは配備先に無いものだけ置きます
- シェーダーは `unity/Assets/Shaders/` にあり、`tools/build-shaders.ps1` で `assets/Shaders/mtoon_bundle` を作り直します（Unity 2022.3.62 が要ります）。バンドルは DLL に埋め込まれます
- `MTEUtils/` はサブモジュールです。クローンは `git clone --recursive` で行ってください
- 移植の経緯と CRC 3D 3 固有の事情は `docs/` にあります
- [「2Dアニメ」の作画を実機で比較する手順と採点基準](docs/2d-anime-scoring.md)

### リリース

ゲームフォルダは環境変数 `GAME_DIR` か、リポジトリ直下の `.env` に `GAME_DIR=D:\CRC 3D 3` と書いて渡します。

1. `bump-version.bat <major|minor|patch>` でバージョンを上げます（バージョンは 3 桁なので `build` は使えません）。下の変更履歴に新しいバージョンの見出し（日付付き）と `- TODO: 変更内容を記載` が入ります
2. TODO を変更内容に書き換えてコミットし、push します
3. `release.bat` でテスト・Release ビルドを行い、`output\` に配布用 zip を作ります（中身の確認用。公開時は deploy.bat が作り直します）
4. `deploy.bat -DryRun` で公開前チェックと Release Note を確認し、`deploy.bat` で GitHub Releases に公開します

## 変更履歴

### 2026/12/14 v0.2.0

- キャラ用と瞳用に「2Dアニメ」プリセットを追加しました。肌・顔・髪・衣装のセル画調を部位ごとに調整できます。
- 左右それぞれの虹彩の色に合わせて、瞳の影や反射の色を変えられます。8個のハイライトは色と形を個別に調整できます。
- プリセット名をクリックするとすぐに設定が反映されます。「適用」ボタンは廃止しました。
- 衣装の「セル画調」を 0 より大きくすると、ブラ・パンツ・水着・靴下の一部の半透明素材にも MToon が適用されます。透けた柄が薄くなる場合は「透けた柄の保護」を上げてください。

### v0.1.0

- COM3D2.MToonMaid.Plugin v1.2.1.0 を CRC 3D 3 へ移植した最初の版
