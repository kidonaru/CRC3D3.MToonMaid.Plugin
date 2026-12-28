# CRC3D3.MToonMaid.Plugin

CRC 3D 3 の名前のあるキャラのトゥーンシェーダーを、MToon (VRM) ベースのシェーダーに置き換える BepInEx プラグインです。
COM3D2 / COM3D2.5 向けの [COM3D2.MToonMaid.Plugin](https://github.com/kidonaru/COM3D2.MToonMaid.Plugin)（v1.2.1.0）を
CRC 3D 3（Unity 2022 / URP）へ移植したもので、同じ項目で調整でき、同じ形式のプリセットを使えます。

## 導入と使い方

導入方法・使い方・設定は、ドキュメントサイトにまとめています。

- [MToonMaid のページ](https://kidonaru.github.io/CRC3D3.Docs/plugins/mtoon-maid)
- [BepInEx の導入](https://kidonaru.github.io/CRC3D3.Docs/guide/bepinex)（はじめて MOD を入れるときはここから）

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

### リリース

ゲームフォルダは環境変数 `GAME_DIR` か、リポジトリ直下の `.env` に `GAME_DIR=D:\CRC 3D 3` と書いて渡します。

1. `bump-version.bat <major|minor|patch>` でバージョンを上げます（バージョンは 3 桁なので `build` は使えません）。下の変更履歴に新しいバージョンの見出し（日付付き）と `- TODO: 変更内容を記載` が入ります
2. TODO を変更内容に書き換えてコミットし、push します
3. `release.bat` でテスト・Release ビルドを行い、`output\` に配布用 zip を作ります（中身の確認用。公開時は deploy.bat が作り直します）
4. `deploy.bat -DryRun` で公開前チェックと Release Note を確認し、`deploy.bat` で GitHub Releases に公開します

## 変更履歴

### 2026/12/28 v0.3.0

- 「2Dアニメ」の髪の描き方を見直し
  - 髪の塗りが、グラデーションの髪や毛先だけ色の違う髪にも対応しました
  - 手前の毛束の脇や、顔・首の奥に見える髪に影が付くようになりました
  - 髪の光沢が、横につながる帯から、毛の流れに沿った細い筋に変わりました
  - 毛束の中の細い線を、にじみの無い線で描くようになりました
- 髪タブの「セル画調」の詳細に「光沢のばらつき」「奥の髪の影」「髪の重なりの影」「根元の淡さ」を追加
- 髪の「後ろ髪の線抜き」の既定値を1から0に変更し、後ろ髪の線を残すようになりました
- v0.2.1以前に「2Dアニメ」を適用したキャラは、適用し直さなくても新しい描き方になります
  - 髪の「光沢の形」だけは以前の値が残ります。そろえる場合は、1にするか「2Dアニメ」を適用し直してください
- 髪型や髪色によって、「2Dアニメ」の髪が暗く沈んだり別の色に見えたりする問題を修正
- 後ろ髪の線の脇に黒いにじみが出る問題を修正
- カメラが少し離れると前髪の線が太く見える問題を修正
- 髪の外周の光が頭の上側で途切れる問題を修正
- 肌の縁の光が肩の上側で途切れる問題を修正

### 2026/12/14 v0.2.1

- 「2Dアニメ」などで髪をベタ塗りにすると、暗い髪色の地色に細い色の縞が出る問題を修正

### 2026/12/14 v0.2.0

- キャラ用と瞳用に「2Dアニメ」プリセットを追加しました。肌・顔・髪・衣装のセル画調を部位ごとに調整できます。
- 左右それぞれの虹彩の色に合わせて、瞳の影や反射の色を変えられます。8個のハイライトは色と形を個別に調整できます。
- プリセット名をクリックするとすぐに設定が反映されます。「適用」ボタンは廃止しました。
- 衣装の「セル画調」を 0 より大きくすると、ブラ・パンツ・水着・靴下の一部の半透明素材にも MToon が適用されます。透けた柄が薄くなる場合は「透けた柄の保護」を上げてください。

### v0.1.0

- COM3D2.MToonMaid.Plugin v1.2.1.0 を CRC 3D 3 へ移植した最初の版
