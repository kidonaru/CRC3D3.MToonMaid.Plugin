# MToonMaid 移植 第 4 段階（見た目の引き継ぎ） Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans でタスク順に実装する（このワークスペースでは subagent-driven-development を使わない）。最後のレビューは code-review スキルに置き換える。Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 「ゲームの陰影」を ON にした MToon のキャラが、ゲーム本来と並べて影の境界・影色の差が分からない。リム・輪郭線は、ゲームのマテリアルの色・マスク・太さを引き継ぐ。

**Architecture:** ゲームのシェーダーの陰影（主光源の影マップ・`_ShadowColor`・トゥーンランプ `_USE_TOON_RAMP_TEX`・`_ShadowRateToon`・`_ShadowToonBlend`）・リム（`_RimMaskMap`）・輪郭線（`Outline` パスの太さと色）の式を逆アセンブルから読み（結果はリポジトリの外）、MToon の HLSL に書き起こす。「ゲームの陰影」ON は、設定だけで選ぶ「ゲームの式の経路」にし、その中でトゥーンランプはキーワードとテクスチャがあるときだけ掛ける。OFF は今の MToon の陰影のまま。輪郭線は既存の太さの設定の意味を変えず、「ゲームの太さを使う」と「その倍率」を設定に足す。

**Tech Stack:** HLSL（URP 14.0.12、Unity 2022.3.62f2）、C#（`netstandard2.1`）、xunit 2.9.2。逆アセンブルの道具は第 3 段階と同じ（`D:\CRC 3D 3\shader-dump\tools\`）

**Spec:** `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md`（6 章の「ゲームの陰影の引き継ぎ」「リム・輪郭線の色の引き継ぎ」「ゲームと同じ太さの輪郭線」、8 章の 4、11 章の 1 行目）

## Global Constraints

- 作業場所は `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`、ブランチ `main`。git worktree を使わない
- 逆アセンブルしたゲームのシェーダーと逆コンパイルしたソースはリポジトリにも `docs/` にも入れない。結果は `D:\CRC 3D 3\shader-dump\` に置き、ノートには入力の名前・型・式の要約だけを書く
- 書き起こした式が合っているかは、実機でゲーム本来の描画と見比べて確かめる（設計書 4.3）
- ゲームの URP アセット・レンダラー機能・セーブデータを書き換えない。MToon を ON にしていないキャラ・背景の見た目と負荷を変えない。実機確認で一時的に作るもの（点光源など）は確認の後に消す
- ゲームのキーワードは `#pragma dynamic_branch_local` で受ける（第 3 段階と同じ。`multi_compile` は変種が倍になる）
- 設定・プリセット XML の要素名と値の意味は移植元から変えない（`CLAUDE.md`）。要素の追加は可。既存の `outlineWidth`（MToon の太さそのもの。既定 0.0008）・`outlineNearDistance` の意味はそのまま残す。「ゲームの陰影」は既存の `useGameShadowRate` をそのまま使う
- 第 3 段階で下した判断（`docs/crc-porting-notes.md` の「第 3 段階で下した判断」）を前提にする。特に、MToon の `_ShadowColor` は今は屋内の独自の影にだけ使っている
- シェーダーの変更のたびに `powershell -File tools/build-shaders.ps1` を流し、`unity/build.log` に `Shader error in` が無いこと、`assets/Shaders/mtoon_bundle` を一緒にコミットすること。1 枚のピクセルシェーダーのサンプラーは 16 個まで（第 3 段階で一度超えた）
- ゲームと MToon が同じ名前で持つプロパティ（`_OutlineWidth`・`_ShadowRateToon` など）のゲームの値は、今のマテリアルから読まず、控え（`PropertyRestoreSet.TryGetCaptured` の変換前の値）から読む。再変換・シェーダーだけ戻された後・ゲームの複製の控えの引き継ぎ（`CopyFrom`）でも同じ値になる
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`、テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`、配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（ゲーム停止中のみ）
- 実機確認は `docs/loop.md` の「実機確認」に従う（セーブはロードだけ。設定ファイルを控えて、ゲームの終了後に戻す）
- コメントとログは日本語。関数の中のコメントは `// <却下した案>は採らない。<採ると起きる問題>` の形だけ（HLSL も同じ）
- コミットは commit スキルで行う。リモートの作成・`git push`・Releases への公開は行わない

## Review Focus

- 「ゲームの陰影」OFF の見た目が第 3 段階から変わらない（OFF の経路に手を入れない。Task 2 の実機確認で、OFF の描画が第 3 段階の DLL と画素差 0）
- `_USE_TOON_RAMP_TEX` が無い・`_ShadowRateToon` が空のマテリアルで「ゲームの陰影」を ON にしても、MToon の陰影へ戻らず、ゲーム本来と同じ「影マップと `_ShadowColor` だけの陰影（ランプなし）」になる（Task 2 の実機確認と Task 3 の `GameShadingRuleTests`）
- 屋内（主光源の影を消す）と屋外、追加ライトの当たる場所で、ON のキャラの影の付き方がゲーム本来と同じ（Task 2・Task 5。追加ライトは無ければ一時的に置く）
- 輪郭線の太さが、カメラの距離（頭打ちの距離の前後を含む）・画角を変えてもゲーム本来と同じ。既存のプリセット（`outlineWidth`=0.0008・0.0015 など）を読んでも線が消えない。設定を何度当てても太さが累積しない（Task 4 の `OutlineParamsTests` と Task 5）
- ゲームの値を引き継ぐ変更が、OFF でゲームのマテリアルの値を書き換えたまま残さない（書くのは MToon 側だけで、`PropertyRestoreSet` が戻す。Task 5 の OFF 後の差 0）

---

## File Structure

```
unity/Assets/Shaders/MToon10/
  crc_game_shading.hlsl                 ゲームの陰影（影マップ・_ShadowColor・トゥーンランプ）とリムの式（新規）
  crc_mtoon.shader                      _USE_TOON_RAMP_TEX（dynamic_branch）・_ShadowToonBlend・_RimMaskMap などのプロパティ
  vrmc_materials_mtoon_lighting_mtoon.hlsl  「ゲームの陰影」ON の経路を呼ぶ最小の変更
  vrmc_materials_mtoon_geometry_vertex.hlsl  ゲームと同じ太さの輪郭線のモード
src/
  Rendering/GameShadingRule.cs          「ゲームの陰影」のフラグ（純粋。新規）
  Rendering/OutlineParams.cs            ゲームの輪郭線の太さの引き継ぎ（純粋）
  Rendering/MaterialConverter.cs        上の 2 つを書く
  Rendering/GameKeywordSupport.cs       _USE_TOON_RAMP_TEX を Implemented へ
  Settings/GroupSettings.cs・GroupSettingKeys.cs  outlineUseGameWidth・outlineGameWidthScale を足す
  UI/MToonMaidWindow.cs                 輪郭線のタブに「ゲームの太さ」と倍率を足す
tests/CRC3D3.MToonMaid.Plugin.Tests/
  GameShadingRuleTests.cs  OutlineParamsTests.cs  GameKeywordSupportTests.cs  （設定のテストに新しい要素の読み書き）
docs/crc-porting-notes.md               Task 1 と Task 5 の結果
```

---

### Task 1: ゲームの陰影・リム・輪郭線の式を調べる

**Files:**
- Modify: `docs/crc-porting-notes.md`（「第 4 段階で調べたこと」の節を足す）

**Interfaces:**
- Produces: ノートの「第 4 段階で調べたこと」に、次の固定の項目をすべて埋める。埋まらない項目があれば Task 2 に進まない（実機で測って埋める）
  1. 陰影の入力: 各プロパティ（`_ShadowColor`・`_ShadowRateToon`・`_ShadowToonBlend`）の型・UV・チャンネル・ゲームのシェーダーの既定値・キーワードの条件
  2. 陰影の式と掛ける順: 主光源の影マップの扱い（屋内で消す・`1-(1-s)*0.5`）、`_ShadowColor` を掛ける対象、トゥーンランプの UV（ハーフランバートの係数）と `_ShadowToonBlend` の掛け方、それぞれが主光源・追加ライト・環境光のどれに掛かるか
  3. リムの入力と式: `_RimMaskMap` の UV・チャンネル、`_RimColor`・`_RimPower`・`_RimShift` の式、照明の前か後か、影の側で変わるか
  4. 輪郭線の太さの式: 入力（`_OutlineWidth`・`_OutlineWidthSampler` など）の単位、距離・画角の補正、寄ったときの頭打ちの距離、ゲームの `_OutlineWidthSampler` と MToon の `_OutlineWidthTex` の対応（チャンネル）
  5. 輪郭線の色の式: `_OutlineColor`・`_OutlineTex`・`_USE_OUTLINE_COLOR_ONLY` と照明の掛け方。第 2 段階の引き継ぎと違う点
  6. 実機の値の分布: キャラのゲームのマテリアルの上の各値
  7. サンプラー: 新しく読むテクスチャ（`_RimMaskMap`・太さのテクスチャ）を、どの既存サンプラーと共用するか（ゲームのフィルター・ラップと合うもの）と、Forward・Outline の各パスのサンプラーの数
  8. MToon がゲームよりわずかに明るい差（第 3 段階の実機確認）の原因の見当

- [ ] **Step 1: 逆アセンブルから式を読む**

`D:\CRC 3D 3\shader-dump\d-main-dis\`・`d-outline-dis\` から上の 1〜5・7 を読み、`D:\CRC 3D 3\shader-dump\appearance-algo.md` に書く（リポジトリの外）。

- [ ] **Step 2: 実機の値を測る**

`eval_csharp` でキャラのゲームのマテリアルから 6 を集める。

- [ ] **Step 3: ノートに書き、後のタスクの決定を ledger に書いてコミットする**

ノートに 1〜8 を書く。Task 2〜4 の関数名・引数・テストの期待値（Task 4 の太さの式の定数など）を ledger に `Ruling:` として書き、Task 2〜4 のブリーフと食い違うところがあれば Ruling で読み替えを決める。

```bash
git add docs/crc-porting-notes.md
git commit -m "docs: 第 4 段階のゲームの陰影・リム・輪郭線の式を調べる"
```

---

### Task 2: 「ゲームの陰影」ON の経路とリム（シェーダー）

**Files:**
- Create: `unity/Assets/Shaders/MToon10/crc_game_shading.hlsl`
- Modify: `crc_mtoon.shader`、`vrmc_materials_mtoon_lighting_mtoon.hlsl`、`vrmc_materials_mtoon_input.hlsl`、`assets/Shaders/mtoon_bundle`

**Interfaces:**
- Consumes: Task 1 の 1〜3・7
- Produces:
  - マテリアルの `_UseShadowRateToon` が 1 のとき（＝「ゲームの陰影」ON）、Task 1 の 2 で掛かると分かった項（主光源・追加ライト・環境光）の陰影をゲームの式で求める。MToon の陰影（`_ShadingShiftFactor`・`_ShadingToonyFactor`・`_ShadeColor`・`_ShadowTex`）は使わない
  - その中で、トゥーンランプは `_USE_TOON_RAMP_TEX`（`dynamic_branch_local`）が付いているときだけ掛ける。`_ShadowRateToon` が空のときは MToon の既定の白（ランプ 1）なので、掛けても変わらない
  - `_UseShadowRateToon` が 0 の経路は今のまま（第 3 段階と画素差 0）
  - リム: 「ゲームの陰影」ON ではゲームのリムの式（Task 1 の 3）で置き換える。OFF では MToon のリムの式のまま、`_RimMaskMap` のマスクだけを掛ける（マスクはゲームのマテリアルのデータなので、どちらでも引き継ぐ）。調整値（`rimFresnelPowerScale`=1・`rimLiftOffset`=0）が既定のときに、ON のリムがゲームと同じになること

- [ ] **Step 1: 式を書く**

`crc_game_shading.hlsl` に Task 1 の式を関数にして書く（名前と引数は Task 1 の Ruling どおり）。

- [ ] **Step 2: ビルドして実機で見る**

ビルド: `powershell -File tools/build-shaders.ps1` → Expected: `unity/build.log` に `Shader error in` が 0 件。

実機で `_UseShadowRateToon` を `eval_csharp` から 1 にして、ゲーム本来と比べる。比べ方は Task 5 Step 2 と同じ（同じキャラ・位置・カメラ・時間・設定。画面の領域を固定し、光の側と影の側の平均色、影の境界の位置）。条件:
- 屋内と屋外（屋外は第 3 段階の Task 6 と同じく `_IndoorLightingIntensity`・`_OutdoorLightingIntensity` を一時的に書いて作る）
- `_USE_TOON_RAMP_TEX` あり・なし、`_ShadowToonBlend` の 0 と 1
- リムの色が 0 でないマテリアル

`_UseShadowRateToon` を 0 に戻すと、第 3 段階の描画と画素差 0 であること。

- [ ] **Step 3: コミットする**

```bash
git add unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat(shader): ゲームの陰影を ON にした MToon のキャラをゲームの式で陰影付けする"
```

---

### Task 3: 「ゲームの陰影」のフラグ（C#）

**Files:**
- Create: `src/Rendering/GameShadingRule.cs`、`tests/CRC3D3.MToonMaid.Plugin.Tests/GameShadingRuleTests.cs`
- Modify: `src/Rendering/MaterialConverter.cs`（`ApplyGroup` の `_UseShadowRateToon`・`_UseToonRamp` の書き方）、`src/Rendering/GameKeywordSupport.cs`、`tests/.../GameKeywordSupportTests.cs`、`tests/.../CRC3D3.MToonMaid.Plugin.Tests.csproj`

**Interfaces:**
- Consumes: Task 2 の `_UseShadowRateToon` の意味（設定だけで決まる。ランプの有無はシェーダーが見る）
- Produces: `static class GameShadingRule`: `float UseShadowRateToonValue(bool gameShadowRate)`（ON で 1、OFF で 0）。`ApplyGroup` はこれを `_UseShadowRateToon` に書き、`_UseToonRamp` は 0 のまま（CRC に `_ToonRamp` は無い）。`GameKeywordSupport.Implemented` に `_USE_TOON_RAMP_TEX` を移し、`Deferred` を空にする

- [ ] **Step 1: 失敗するテストを書く**

```csharp
[Fact] public void UseShadowRateToonValue_On() => Assert.Equal(1f, GameShadingRule.UseShadowRateToonValue(true));
[Fact] public void UseShadowRateToonValue_Off() => Assert.Equal(0f, GameShadingRule.UseShadowRateToonValue(false));
// GameKeywordSupportTests: Classify("_USE_TOON_RAMP_TEX") == Implemented、Deferred が空
```

既存の `Classify_DeferredKeyword` は `_USE_TOON_RAMP_TEX` を使っているので、Implemented の確かめに書き換える。

- [ ] **Step 2: 失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~GameShadingRule|FullyQualifiedName~GameKeywordSupport"`
Expected: コンパイルエラー（`GameShadingRule` が無い）

- [ ] **Step 3: 実装して組み込む**

`ApplyGroup` で `GameShadingRule.UseShadowRateToonValue(settings.useGameShadowRate)` を `_UseShadowRateToon` に書く。`ShadowRateParams.Use`・`UseRamp` などが使われなくなるなら消し、テストも消す（ほかの呼び出しが残れば残す）。

- [ ] **Step 4: テストを流す**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功

- [ ] **Step 5: コミットする**

```bash
git add src tests
git commit -m "feat(rendering): ゲームの陰影の設定をゲームの式の経路に結びつける"
```

---

### Task 4: ゲームと同じ太さ・色の輪郭線

**Files:**
- Modify: `unity/Assets/Shaders/MToon10/vrmc_materials_mtoon_geometry_vertex.hlsl`・`crc_mtoon.shader`・`vrmc_materials_mtoon_input.hlsl`（Task 1 の 4 の式の太さのモード）、`src/Rendering/OutlineParams.cs`、`src/Rendering/MaterialConverter.cs`、`src/Settings/GroupSettings.cs`・`GroupSettingKeys.cs`、`src/UI/MToonMaidWindow.cs`、`tests/.../OutlineParamsTests.cs`、設定の読み書きのテスト、`assets/Shaders/mtoon_bundle`

**Interfaces:**
- Consumes: Task 1 の 4・5・7
- Produces:
  - 設定に要素を 2 つ足す: `outlineUseGameWidth`（bool。既定 true。ON でゲームの太さを使う）、`outlineGameWidthScale`（float。既定 1。範囲 0〜3。ゲームの太さに掛ける倍率）。要素が無い古いプリセットは既定で読む。既存の `outlineWidth`・`outlineNearDistance` は、`outlineUseGameWidth` が OFF のときに今と同じ意味で効く
  - `OutlineParams` に、ゲームの太さ（控えの変換前の値）と倍率から MToon に書く値を求める純粋な関数（名前・式は Task 1 の Ruling）。ゲームの値が無いときは `outlineWidth` の経路に落とす
  - シェーダーに、ゲームの `Outline` パスと同じ式で押し出すモード（距離・画角の補正と頭打ちはゲームの式）。ゲームの太さのテクスチャは Task 1 の 4・7 の対応で読む
  - ゲームの太さは `backup.properties.TryGetCaptured` の変換前の値から読む（今のマテリアルの `_OutlineWidth` は MToon が書いた値なので読まない）

- [ ] **Step 1: 失敗するテストを書く**

`OutlineParamsTests` に次を足す（関数名・式は Task 1 の Ruling で決める）:
- 倍率 1 でゲームの値と同じ、倍率 0 で 0
- ゲームの値が無いときは `outlineWidth` の経路
- 同じ控えから 2 回求めても同じ値（累積しない）

設定のテストに、`outlineUseGameWidth`・`outlineGameWidthScale` の読み書き、要素が無い XML を既定（true・1）で読むこと、範囲外の倍率を丸めることを足す。

- [ ] **Step 2: 失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~OutlineParams|FullyQualifiedName~GroupSettings|FullyQualifiedName~MaidSettingsStore"`
Expected: コンパイルエラーまたは失敗

- [ ] **Step 3: 実装する**

シェーダーの太さのモード、C# の値の書き方、設定の要素、ウィンドウの「ゲームの太さ」トグルと倍率のスライダーを実装する。輪郭線の色は第 2 段階の引き継ぎを Task 1 の 5 と見比べ、違えば直す。

- [ ] **Step 4: テストとビルド**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"` → Expected: 全件成功。`powershell -File tools/build-shaders.ps1` → Expected: `Shader error in` 0 件

- [ ] **Step 5: コミットする**

```bash
git add src tests unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat: 輪郭線をゲームと同じ太さで描く"
```

---

### Task 5: 実機確認と記録

`docs/loop.md` の「実機確認」に従う。結果は `docs/crc-porting-notes.md` の「第 4 段階の実機確認」に表で書く。

**合否の決まり:** 比べるときは、同じキャラ・位置・カメラ・時間・設定で、画面の領域を固定する。光の側と影の側の平均色、影の境界の位置（境界をまたぐ線上の明るさの変わり目）、リムの出る範囲、輪郭線の太さ（画素）を測る。体全体の平均色だけで合否を決めない。完了条件（`roadmap.md`）を満たさない差が残ったら、その段階を完了にせず、原因をノートと `progress.md` の「ユーザーの判断待ち」に書く。

- [ ] **Step 1: 配備して起動する**（設定ファイルを控え、配備・起動・最新のセーブのロード）
- [ ] **Step 2: 「ゲームの陰影」ON で、ゲーム本来と影の境界・影色を並べる**: 屋内・屋外、`_USE_TOON_RAMP_TEX` あり・なし、`_ShadowToonBlend` の端、主光源の落ち影がかかる場所、追加ライトの当たる場所（場面に点光源が無ければ `eval_csharp` で一時的に `Light`（Point）を置き、確認の後に消す）
- [ ] **Step 3: リム・輪郭線を並べる**: リムの色が 0 でないマテリアルのマスク。輪郭線の色と太さを、頭打ちの距離（Task 1 の 4）の前後と 3 m・10 m の距離、2 つの画角で、太さのテクスチャがある部位を含めて。既存のプリセット（`デフォルト.xml`）を当てても線が消えないこと、設定を何度当てても太さが変わらないこと
- [ ] **Step 4: OFF で戻るか**（第 3 段階の Task 6 と同じく `Time.timeScale`=0 で揺れを止め、ON → OFF の後の画素差 0、全キャラのマテリアルが ON の前と同じ）
- [ ] **Step 5: 設定を戻して記録する**

```bash
git add docs/crc-porting-notes.md docs/progress.md
git commit -m "docs: 第 4 段階の実機確認の結果を記録する"
```

---

## 第 4 段階でやらないこと

- 天使の輪・前髪の影・顔の影・半面の影（第 5 段階）、瞳（第 6 段階）
- 第 3 段階で未確認のまま残した項目のうち、陰影・リム・輪郭線に関わらないもの（前髪越しの目が他キャラと重なる場面、モザイク・ブルーム、`ChangeShader` の後の両面）。場面を作れたら第 4 段階の実機確認のついでに見て、ノートに足す。追加ライトの当たる場所は第 4 段階の確認に含める（Task 5 Step 2）

## レビュー却下メモ

plan-review（Codex、2026-12-01）の指摘 M1・M2・I1〜I7 はすべて取り込んだ。却下したものは無い。
