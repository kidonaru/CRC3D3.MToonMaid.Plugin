# 第 7 段階（仕上げ）Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 同梱プリセット・README・リリース用スクリプトをそろえ、移植元 README の機能一覧をすべて CRC 3D 3 の実機で確かめる。

**Architecture:** リリース用スクリプトは兄弟リポジトリ `CRC3D3.PostEffects.Plugin/tools/release/` の 4 本をそのまま写し、違いは `config.ps1` だけに置く。同梱プリセットを zip に入れるため、csproj の Deploy ターゲットの config の配備先を `$(DeployDir)\..\..\config` にする（通常の配備では今と同じ `<GameDir>\BepInEx\config`、release.ps1 の staging では `stage\BepInEx\config`）。README は移植元 README の構成と機能詳細を CRC 版に合わせて書き直す。

**Tech Stack:** PowerShell 5（リリース用スクリプト）、MSBuild、Markdown、BepInEx 5 / Unity 2022.3.62 URP（実機確認）

**Spec:** `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md`（2 章・5 章・6 章・8 章の 7・9 章）、`docs/roadmap.md` の第 7 段階の行

## Global Constraints

- **GitHub Releases への公開（`deploy.bat`・`tools/release/deploy.ps1`）・`git push`・リモートの作成・タグの作成は実行しない。** 作るだけで、確かめは `release.bat`（ローカルの zip）までにする
- `tools/release/` の `common.ps1`・`bump-version.ps1`・`deploy.ps1`・`release.ps1` は PostEffects と同じ内容（バイト一致）にする。違いは `config.ps1` だけ
- `bump-version.bat` はこの段階では実行しない（バージョンは今の `0.1.0` のまま。変更履歴の最初の見出しは手で書く）
- UniVRM 由来のシェーダーは MIT。`LICENSE-UniVRM.txt` を zip に同梱する
- MTEUtils（MIT、`MTEUtils/LICENSE`）を DLL に含むので、`THIRD-PARTY-NOTICES.md` に出典とライセンスを書き、zip に同梱する
- 設定・プリセット XML の要素名と値の意味は移植元から変えない
- README・コメント・ログは日本語
- 実機確認ではセーブをロードするだけで、ゲーム内でセーブしない。確認の前に `BepInEx\config\MToonMaid.xml` と `BepInEx\config\MToonMaid\` を控え、後で戻す
- release.ps1 の staging はゲームの `BepInEx\config` に書いてはいけない（Task 1 で確かめる）

## Review Focus

1. release.ps1 の staging でゲームの実際の `BepInEx\config` に同梱プリセットが書かれる → Task 1 で `DeployDir` を一時フォルダにしたビルドの前後でゲームの config の一覧が変わらないことを確かめる
2. 利用者が zip を展開したときに、自分で同名に上書き保存したプリセットが上書きされる → README のインストール手順に、同梱プリセットの名前と上書きの注意を書く（Task 3）
3. 移植元 README の機能のうち CRC 版で効かない・形が違うもの（天使の輪、瞳の色は虹彩だけ、「影側を一色に」が未適用、顔の影の「落とす」の屋外）を README が「使える」と書いてしまう → README の「COM3D2 版との違い・既知の問題」に全部書く（Task 3）。機能一覧の確かめ（Task 5）でも表に残す
4. zip にプリセット・ライセンスが欠ける → `config.ps1` の `$RequiredPaths` と `$RootFiles` で release.ps1 に検査させる（Task 2）
5. ウィンドウの説明のラベルが幅で切れる（第 4 段階からの持ち越し）→ Task 4 で直し、Task 5 で画面で確かめる

---

### Task 1: 同梱プリセットの配備先を DeployDir 基準にする（inline）

**Files:**
- Modify: `CRC3D3.MToonMaid.Plugin.csproj`（Deploy ターゲットの `DeployConfig` の `Destination`）

**Interfaces:**
- Produces: `-p:DeployDir=<X>\BepInEx\plugins\CRC3D3.MToonMaid.Plugin` のとき同梱プリセットが `<X>\BepInEx\config\MToonMaid\...` に置かれる（Task 2 の release.ps1 が使う）

- [ ] **Step 1:** `Destination` を `$(DeployDir)\..\..\config\%(RecursiveDir)%(Filename)%(Extension)` にする（`DeployDir` は同じターゲットの先頭の PropertyGroup で決まるので、ItemGroup はその後に置く）
- [ ] **Step 2: 確かめる** — ゲームの `BepInEx\config` の全ファイルの SHA-256 を控える。
  - 空の staging: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true -p:DeployDir=<スクラッチ>\stage\BepInEx\plugins\CRC3D3.MToonMaid.Plugin`。Expected: `<スクラッチ>\stage\BepInEx\config\MToonMaid\Presets\デフォルト.xml`・`EyePresets\デフォルト.xml`・`EyePresets\サンプル.xml` ができ、内容が `assets/Config` と一致する
  - 既存の同名ファイルを残す: `<スクラッチ>\stage2\BepInEx\config\MToonMaid\Presets\デフォルト.xml` に別の内容を置いてから同じ配備を流す。Expected: その内容のまま（無いものだけコピー）
  - ゲームの `BepInEx\config` の全ファイルの SHA-256 が控えと一致する（一覧だけでなく内容も変わらない）
- [ ] **Step 3: コミット** — `build: 同梱プリセットの配備先を配備先のフォルダ基準にする`

### Task 2: リリース用スクリプト（inline）

**Files:**
- Create: `tools/release/common.ps1`・`bump-version.ps1`・`deploy.ps1`・`release.ps1`（`D:\CRC 3D 3\work\CRC3D3.PostEffects.Plugin\tools\release\` からそのまま写す）
- Create: `tools/release/config.ps1`
- Create: `bump-version.bat`・`release.bat`・`deploy.bat`（PostEffects からそのまま写す）
- Modify: `.gitignore`（`output/` は既にある。無ければ足す）

**Interfaces:**
- Consumes: Task 1 の config の配備先、Task 3 の `README.md`・`THIRD-PARTY-NOTICES.md`（release.ps1 の検査は Task 3 の後に流す）
- Produces: `release.bat` → `output\CRC3D3.MToonMaid.Plugin-v0.1.0.zip`（名前は release.ps1 の規則のまま）

`config.ps1` の値:

```powershell
$PluginName = 'CRC3D3.MToonMaid.Plugin'
$ProjectFile = 'CRC3D3.MToonMaid.Plugin.csproj'
$TestProject = 'tests\CRC3D3.MToonMaid.Plugin.Tests'
$VersionFiles = @(
    @{ Path = 'CRC3D3.MToonMaid.Plugin.csproj'; Pattern = '(?<=<Version>)[\d.]+(?=</Version>)' }
)
$RootFiles = @('README.md', 'LICENSE-UniVRM.txt', 'THIRD-PARTY-NOTICES.md')
# MTEUtils の著作権表示と許諾文は THIRD-PARTY-NOTICES.md に全文を載せる（zip 単体で読めるように）
$RequiredPaths = @(
    '..\..\config\MToonMaid\Presets\デフォルト.xml',
    '..\..\config\MToonMaid\EyePresets\デフォルト.xml',
    '..\..\config\MToonMaid\EyePresets\サンプル.xml'
)
```

（`$RequiredPaths` はプラグインフォルダからの相対パス。シェーダーバンドルは DLL に埋め込みなので書かない。PostEffects の `config.ps1` の先頭のコメントと書式はそのまま写す。ファイルは UTF-8 BOM 付き（PowerShell 5 が日本語のパスを読めるように。PostEffects の `config.ps1` と同じ符号化））

- [ ] **Step 1:** 4 本と 3 つの bat を写し、`cmp` で PostEffects とバイト一致を確かめる
- [ ] **Step 2:** `config.ps1` を書く
- [ ] **Step 3:** （Task 3 の後）`release.bat` を流す。Expected: テストが通り、`output\` に zip ができ、zip の中身が `README.md`・`LICENSE-UniVRM.txt`・`THIRD-PARTY-NOTICES.md`・`BepInEx/plugins/CRC3D3.MToonMaid.Plugin/CRC3D3.MToonMaid.Plugin.dll`・`BepInEx/config/MToonMaid/Presets/デフォルト.xml`・`BepInEx/config/MToonMaid/EyePresets/デフォルト.xml`・`サンプル.xml` だけ。`THIRD-PARTY-NOTICES.md` に MTEUtils の許諾文の全文がある。ゲームの `BepInEx\config` の全ファイルの SHA-256 が流す前と一致する。`deploy.bat` は流さない（この zip は確かめ用。最終の zip は Task 5 の Step 1 で作り直す）
- [ ] **Step 4: コミット** — `build: リリース用スクリプトを PostEffects と同じ形で足す`

### Task 3: README と THIRD-PARTY-NOTICES（inline）

**Files:**
- Create: `README.md`
- Create: `THIRD-PARTY-NOTICES.md`

**Interfaces:**
- Consumes: 移植元 `W:\COM3D2_5\work\COM3D25.MToonMaid.Plugin\README.md`（l.100-438 の機能一覧・機能詳細・設定ファイル、l.439-454 の制限）、PostEffects の `README.md`（動作環境・インストール・規約・開発者向けの書き方）、`docs/crc-porting-notes.md`（CRC 版の違い）
- Produces: README の `## 変更履歴` に `### v0.1.0`（deploy.ps1 と bump-version.ps1 が探す見出しの形。PostEffects の README の変更履歴と同じ書式）

README の構成（PostEffects に合わせる）:
1. 冒頭: CRC 3D 3 の名前のあるキャラのトゥーンシェーダーを MToon ベースに置き換える BepInEx プラグインで、COM3D2.5 版 `COM3D2.MToonMaid.Plugin` の移植であること
2. 動作環境（CRC 3D 3、Unity 2022.3.62、BepInEx 5.4.21）
3. インストール方法（BepInEx、`HideManagerGameObject = true`、zip の展開、配置後のツリー、同梱プリセットの名前と「同名で保存したプリセットは展開で上書きされる」注意）
4. 使い方（`Alt+M` で開閉、キャラの選び方、対象は名前のある女性キャラだけ、OFF・プラグインの除去でゲーム本来の見た目に戻る、瞳の色は戻らない（ゲームのエディットと同じ値））
5. 機能一覧（移植元 l.100-121 を全項目。CRC で形が違うものは項目の中に一言）
6. 機能詳細（移植元のタブ・項目の説明を CRC のウィンドウの文言に合わせて写す。ウィンドウに無い項目は書かない。逆にウィンドウにあって移植元に無いもの（「ゲームの陰影」の説明、瞳の色の左右の選択がプラグインの設定であること）は書く）
7. 設定ファイル（`BepInEx\config\MToonMaid.xml`・`BepInEx\config\MToonMaid\`（`Presets\`・`EyePresets\`・キャラごとの設定）。移植元のプリセット XML をそのまま置けば読めること）
8. COM3D2 版との違い・既知の問題: 天使の輪は描かない（CRC の髪はテクスチャに描き込み）、瞳の色は `虹彩` のレイヤーの先頭色だけで左右の選択はプラグインの設定に持つ、「影側を一色に」は CRC 版ではまだ効かない、顔が影を「落とす」は屋内の独自の影では効くことを確かめたが、屋外の URP の影では未確認（`crc-porting-notes.md` の第 5 段階の 616・702-703 行）、`Alt+M` が FieldTweaks の既定と重なる、瞳の色は MToon を OFF にしても戻らない（ゲームのエディットと同じ値。「編集前に戻す」で戻す）
9. 規約（PostEffects の MOD規約を写し、URL をこのリポジトリ `https://github.com/kidonaru/CRC3D3.MToonMaid.Plugin` にする）
10. ライセンス: シェーダーは UniVRM の MToon10 を改変したもの（MIT、`LICENSE-UniVRM.txt`）。第三者のものは `THIRD-PARTY-NOTICES.md`。プラグイン本体のライセンスは移植元と同じく README では宣言しない（`LICENSE` を置くかはユーザーの判断待ち。`progress.md` に書く）
11. 開発者向け（ビルド・テスト・配備・`tools/build-shaders.ps1`・リリースの手順。PostEffects と同じ書き方。ただしバージョンは 3 桁（`0.1.0`）なので `bump-version.bat` の引数は `major|minor|patch` だけと書く）
12. 変更履歴 `### v0.1.0`（最初の版。移植元 v1.2.1.0 を CRC 3D 3 へ移植）

THIRD-PARTY-NOTICES.md（PostEffects の書き方）: MTEUtils（出典・対象 `MTEUtils/` のリンクしたファイルと `src/MTEUtilsCrc/`・MIT。`MTEUtils/LICENSE` の著作権表示と許諾文の全文を末尾に載せる）、COM3D2.MToonMaid.Plugin（移植元、作者が同じ）、UniVRM MToon10（MIT、`LICENSE-UniVRM.txt`。シェーダーバンドルは DLL に埋め込み）、CRC3D3.FieldTweaks（`src/MTEUtilsCrc/` の複製元。作者が同じ）

- [ ] **Step 1:** 書く
- [ ] **Step 2: 確かめる** — 移植元 README の機能一覧の各項目が README の機能一覧にあることを `rg` で 1 つずつ確かめる。README のウィンドウの文言が `src/UI/MToonMaidWindow.cs` にあることを、項目名ごとに `rg` で確かめる（無い文言は直す）
- [ ] **Step 3:** docs-review（整合性・可読性）を通す
- [ ] **Step 4: コミット** — `docs: README と THIRD-PARTY-NOTICES を書く`

### Task 4: ウィンドウの説明のラベルが幅で切れるのを直す（inline）

**Files:**
- Modify: `src/UI/MToonMaidWindow.cs:411`（「ON の間、影色・陰影の濃さ・境界・環境光・追加ライトの影側・影側を一色には効きません」）

- [ ] **Step 1:** 同じファイルの既存の複数行のラベル（l.224 付近）の描き方に合わせ、改行を入れて高さを行数分にする。改行の位置は、ウィンドウの最小幅 380（同ファイル l.98）で各行が切れない長さにする
- [ ] **Step 2:** `dotnet build`（エラー 0）・`dotnet test`（失敗 0）
- [ ] **Step 3: コミット** — `fix: ゲームの陰影の説明のラベルを幅で切らない`

### Task 5: 機能一覧の実機確認と記録

`docs/loop.md` の「実機確認」に従う。結果は `docs/crc-porting-notes.md` の「第 7 段階の実機確認」に表で書く。

**合否の決まり:**
- 移植元 README の機能一覧（l.100-121）の各項目について、表に「確かめた方法（関数を直接呼ぶ／ウィンドウを操作する／画面の画素差）」と「状態（確認済み／未確認／CRC 版の違いとしてユーザーが承認済み）」の列を埋める。関数を直接呼んで確かめた項目を、ウィンドウの操作まで確認済みとは書かない
- シェーダーの置き換えに関わる項目は、最新の DLL で ON → 画面が変わる → OFF で戻るを 1 回ずつ確かめる。第 2〜6 段階で確かめた節も参照に書く
- **瞳の色は別の合否:** 左右それぞれ値と画面が変わり、「編集前に戻す」（`MaidEyeColor.Restore`）で元の値に戻ること。MToon を OFF にしても色が残るのは仕様（設計書 6 章）で、失敗としない
- 顔の影の「落とす」は、屋内の独自の影で効くことを確かめ、屋外の URP の影は場面を作れれば確かめ、作れなければ未確認として残す
- 効かない・形が違う項目は README の「COM3D2 版との違い」と一致していること
- 未確認として残る項目（ウィンドウのマウス操作が要るもの、屋外の URP の影、第 3 段階の未確認の項目（`progress.md` の「ユーザーの判断待ち」））は、段階を完了にする前にユーザーへ一覧で示し、完了扱いにしてよいかを判断してもらう

- [ ] **Step 1:** ゲームが止まっていること（`tasklist` に `CRC 3D 3.exe` が無い）を確かめてから、設定（`BepInEx\config\MToonMaid.xml` と `BepInEx\config\MToonMaid\` の全体）を控える。Task 4 の後の HEAD で `release.bat` を流して最終の zip を作り、zip の DLL とゲームへ配備した DLL の SHA-256 が一致することを確かめる。起動・最新のセーブのロード
- [ ] **Step 2: 同梱プリセット** — `Presets\デフォルト`・`EyePresets\デフォルト`・`EyePresets\サンプル` を読み込み、適用で設定と画面が変わる
- [ ] **Step 3: 機能一覧** — 各項目を ON/OFF して `screenshot`・同じフレームの画素差で確かめる（キャラ単位の置き換えとスロットの切り替え、共通と部位ごとの値、ゲームの見た目の引き継ぎ、輪郭線の太さ、前髪の影、顔の影の受け・落とし、瞳の光沢、白目の影、プリセットの保存・適用）。瞳の色は上の別の合否で確かめる
- [ ] **Step 4: ウィンドウ** — ウィンドウを最小幅 380 にして共通・部位・瞳の各タブを `screenshot` で撮り、Task 4 のラベルの全行が切れずに出ていること、プラグイン由来の例外がログに無いこと
- [ ] **Step 5: 設定を戻す** — `Application.Quit` の後、`tasklist` でプロセスが無いことを確かめ（残っていれば `taskkill /F`）、控えで設定を置き換える（確認中に増えたファイルは消し、元々無かったファイルは作らない）。控えと `cmp`／`diff -r` で一致を確かめる。確認を途中でやめるときも、同じ手順で戻してから終える
- [ ] **Step 6:** ノートと `progress.md` に書いてコミット — `docs: 第 7 段階の実機確認の結果を記録する`

---

## 完了の条件（roadmap の第 7 段階）

同梱プリセット、README、リリース用スクリプトがそろい、移植元 README の機能一覧をすべて確かめた。次はユーザーの判断待ちなので、Task 5 の後にまとめて判断を仰ぎ、判断が出るまで第 7 段階を完了にしない:
- 「影側を一色に」が CRC 版で効かない件
- Task 5 の表で未確認として残った項目を完了扱いにしてよいか
- プラグイン本体の `LICENSE` を置くか（置くならどのライセンスか）

## レビュー却下メモ

plan-review（Codex、2026-12-01）の指摘 M1・R1〜R8 はすべて取り込んだ。却下は無い。
