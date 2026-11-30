# MToonMaid 移植 第 5 段階（髪と顔） Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans でタスク順に実装する（このワークスペースでは subagent-driven-development を使わない）。最後のレビューは code-review スキルに置き換える。Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** MToon を ON にしたキャラで、前髪が顔に落とす影・顔が影を受ける／落とす切り替え・半面切り替えの影が、移植元と同じ設定で動く。天使の輪は CRC 版では描かず、設定に「効かない」と出す。

**Architecture:**
- **天使の輪:** 描かない（ユーザーの判断、2026-12-01）。CRC のゲームには天使の輪の変種が無く、髪のテクスチャに描き込まれている（Task 1 の 1）。`highlightScale` は XML の互換のため残し、ウィンドウの説明を「CRC 版では効かない」にする
- **前髪の影:** 移植元の方式を URP へ移す。前髪の深度を `CommandBuffer` と `Graphics.ExecuteCommandBuffer` で自前の `RenderTexture` に描き、顔のシェーダーで読む。どちらも描画パイプラインの外で動く
- **顔の影の受け・落とし:** 移植元は Renderer の影の設定を書き換えていた。CRC では URP の影とゲーム独自の屋内の影の両方に効く方法を Task 1 で調べて決める。既定は移植元のまま（受けない・落とす。ユーザーの判断、2026-12-01）で、ゲームの顔（受ける・落とさない）とは逆になる
- **半面切り替えの影:** 移植元の C#（`FaceHalfShadowParams`・`HeadFrame`）とシェーダー（移植済み）をつなぐ
- **主光源の向き:** CPU で要る主光源の向き（前髪の影の投影・半面の影）は、シェーダーの `CrcGame_MainLightDirection` と同じ式で求める

**Tech Stack:** HLSL（URP 14.0.12、Unity 2022.3.62f2）、C#（`netstandard2.1`）、xunit 2.9.2。逆アセンブルの道具は第 3・4 段階と同じ（`D:\CRC 3D 3\shader-dump\`）

**Spec:** `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md`。次の箇所を実装する:
- 4.1: `HairShadowCaster` を URP 用に書き直す
- 6 章: 天使の輪（描かない）、前髪が顔に落とす影、顔が影を受ける・落とす、半面切り替えの影
- 8 章: 5
- 11 章: 3 行目のキャラの影（1 行目の天使の輪の式は、ゲームに無いので読まない）

## Global Constraints

- **作業場所:** `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`、ブランチ `main`。git worktree を使わない
- **移植元:** `W:\COM3D2_5\work\COM3D25.MToonMaid.Plugin`（`source/COM3D2.MToonMaid.Plugin/`、`UnityProject2022/Assets/Shaders/MToonMaid/HairShadowCaster.shader`）は読むだけ。コピーするときは名前空間を `CRC3D3.MToonMaid.Plugin` に変え、コメントを決まりの形に直す
- **逆アセンブル:** 逆アセンブルしたゲームのシェーダーと逆コンパイルしたソースは、リポジトリにも `docs/` にも入れない。結果は `D:\CRC 3D 3\shader-dump\` に置き、ノートには入力の名前・型・式の要約だけを書く
- **書き換えないもの:** ゲームの URP アセット・レンダラー機能・セーブデータは書き換えない
- **ON にしていないキャラ:** MToon を ON にしていないキャラ・背景の見た目と負荷を変えない。前髪の影の `RenderTexture` と `CommandBuffer` は、前髪の影が効く ON のキャラにだけ作る。OFF で解放する
- **OFF で戻す:** Renderer の影の設定を書き換えたら、OFF で元へ戻す。ゲームが書き換えた値は潰さない（移植元の `RendererShadowRules.ResolveRestore` の扱い）
- **キーワード:** ゲームのキーワードは `#pragma dynamic_branch_local` で受ける。`_USE_HAIR_HIGHLIGHT` はゲームで効かないので `GameKeywordSupport` の Ignored のままにする
- **設定:** 設定・プリセット XML の要素名と値の意味は移植元から変えない。既にある要素（`hairShadow`・`hairShadowMode`・`hairShadowOffsetX`/`Y`・`hairShadowResolution`・`hairShadowSoftness`・`receiveShadows`・`castShadows`・`faceHalfShadow` ほか `face*`・`highlightScale`）を使い、新しい要素は足さない
- **「ゲームの陰影」の両方の経路:** 3 機能（前髪の影・顔の影・半面の影）は ON・OFF の両方で効かせる
  - 顔の影（受ける・落とす）は、ゲームの落ち影と同じ経路（ON はゲームの式、OFF は MToon の式）
  - 前髪の影と半面の影は、両方の経路で、仕上がった色に `_ShadowColor` で掛ける（屋内の独自の影 `CrcGame_ApplyCustomShadow` と同じ掛け方。ユーザーの判断、2026-12-01）。主光源の項を下げる形は、屋内では主光源の項が 0、昼の屋外では顔が白飛び、OFF では顔の `_ShadeColor` が白で、画面に出なかった（ノートの「第 5 段階の実機確認（途中）」）
- **合成（M1・M2 をユーザーの判断で改めた）:** `CrcGame_ApplyHairFaceShadow(color, c, w, h)` を、フラグメントの最後（`CrcGame_ApplyCustomShadow` の後）で両方の経路に掛ける
  - `c` = `GetMToonLighting_HairShadowCoverage`（遮られた割合。影の外と強さ 0 で 0）、`s` = `_HairShadowStrength`
  - 半面の影は `MToon_IsFaceHalfShadowOn()` が真のときだけ `w` = `GetMToonLighting_FaceFrontWeight`、`h` = `GetMToonLighting_FaceHalfLit`。偽なら `w = 0`・`h = 1`
  - 明るさ `lit = (1 - c * saturate(s)) * lerp(1, h, w)`、`color *= lerp(_ShadowColor, 1, lit)`
  - 強さが 1 を超える分は `deepen = c * saturate(s - 1)` で `color *= lerp(1, _ShadowColor, deepen)`（強さ 2 の全影で `_ShadowColor` を 2 回）
  - 照明の中からは前髪の影・半面の影を外す。顔の前面（重み `w`）では法線による陰影（ON のランプ、OFF の N·L の影とランプ）を外し、半面の影に置き換える
  - 強さ 0・半面の影 OFF では第 4 段階と同じ値になる
- **毎フレーム書く値の持ち主（I4）:** 前髪の影（`_HairShadowTex`・`_HairShadowStrength`・`_HairShadowMatrix`・`_HairShadowSoftness`）と半面の向き（`_FaceHalfCenter`・`_FaceHalfForward`・`_FaceHalfUp`）は MToon にしかないプロパティ
  - `PropertyRestoreSet` を通さず、コントローラーが直接書く
  - 消す（`HairShadowRenderer.Clear`・`ClearFaceHalfShadow`）のは次のとき: 顔の MToon をやめる前の `RestoreAll`、`ReleaseForRemovedMaid`、`ReleaseDetached`（着替えで外れたマテリアル）、プラグインの破棄、半面の影・前髪の影の設定の OFF
  - ゲームの複製を控えごと引き継いだマテリアル（`TryAdoptCopy`）には、次のフレームの描画で書き直す
- **シェーダーのビルド:** シェーダーを変えるたびに `powershell -File tools/build-shaders.ps1` を流す。`unity/build.log` に `Shader error in` が無いこと、`assets/Shaders/mtoon_bundle` を一緒にコミットすること
- **サンプラー:** 1 枚のピクセルシェーダーのサンプラーは 16 個まで。新しいテクスチャは、既存のサンプラー（`sampler_MainTex`・`sampler_CrcLinearClamp`）を共有できないか先に考える
- **コマンド:**
  - ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`
  - テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
  - 配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（ゲーム停止中のみ）
- **実機確認:** `docs/loop.md` の「実機確認」に従う。測るときは `docs/crc-porting-notes.md` の「第 4 段階の実機確認」の「測るときの注意」を守る
  - 最初の 1 回の描画は捨てる
  - OFF にした同じ eval の中でゲーム本来の画像を撮らない
  - パスの有効・無効を変えたら戻す
- **コメントとログ:** 日本語。関数の中のコメントは `// <却下した案>は採らない。<採ると起きる問題>` の形だけ（HLSL も同じ）
- **コミット:** commit スキルで行う。リモートの作成・`git push`・Releases への公開は行わない

## Review Focus

- **前髪の影の資源:** 前髪の影を使わない設定（`hairShadow`=0）・前髪の無いキャラ・顔のグループを除外したキャラでは、`RenderTexture` と `CommandBuffer` を作らない
  - 移植元はここが違い、前髪の有無を調べる前に `HairShadowRenderer` を作っていた（I2）
  - 前髪を外す着替え・OFF・キャラの削除・プラグインの破棄で解放する
  - 確かめ方: Task 3 の `HairShadowProjection.ShouldAllocate` のテスト、Task 6 で `HairShadowRenderer` の数と `RenderTexture` の数を見る
- **顔の影の受け・落としを OFF にしたとき:** Renderer の `shadowCastingMode`・`receiveShadows`（と Task 1 で決めるマテリアルの値）が ON の前の値に戻る。ゲームが途中で書き換えた値は潰さない（Task 4 の `RendererShadowRulesTests`、Task 6）
- **屋内（主光源がゲームの屋内の向き）と屋外:** 前髪の影と半面の影が、シェーダーの主光源と同じ向きから落ちる。屋内の向き `_IndoorLightDirection` を使う場面で、影が実際の光と逆側に出ない
  - 向きが退化する入力では影の行列を作らない: 屋内と屋外の向きが逆で混ぜるとゼロ、主光源が無い、非有限値
  - 確かめ方: Task 3 の `CrcMainLightTests`、Task 6 の屋内・屋外の確認
- **顔の影の既定:** 既定（受けない・落とす）で、顔に落ち影が乗らず、顔の影が体・床に落ちる。ゲーム本来とは逆だが、ユーザーの判断どおり（Task 4・Task 6 の Step 4）
- **「ゲームの陰影」の ON と OFF:** どちらでも 3 機能が効く。ON で前髪の影・半面の影を 0 にすると、第 4 段階の描画と画素差 0（Task 3・5 の実機確認）

---

## File Structure

```
src/Rendering/
  CrcMainLight.cs            新規。CPU 側の主光源の向き（シェーダーの CrcGame_MainLightDirection と同じ式）
  HairShadowRenderer.cs      移植元から。前髪の深度を RenderTexture に描く（CommandBuffer）
  HeadFrame.cs               移植元から。頭の向き・顔の中心（CRC のボーン名は Task 1 で確かめる）
  FaceHalfShadowParams.cs    移植元から
  RendererShadowRules.cs     移植元から
  FaceShadowApplier.cs       移植元を元に、CRC の影の仕組みに合わせる（Task 1 の 4）
  MaterialConverter.cs       ApplyGroup で半面の影・前髪の影の初期値を書く
src/UI/MToonMaidWindow.cs    天使の輪の強さの説明を「CRC 版では効かない」にする
src/MaidMToonController.cs   前髪の影の描画・半面の影の向き・顔の影の適用を毎フレーム呼ぶ（移植元の RenderHairShadow・UpdateFaceHalfShadow）
src/Plugin.cs                IsHairShadowAvailable、毎フレームの呼び出し
unity/Assets/Shaders/MToon10/
  crc_game_shading.hlsl      ON の経路で前髪の影・半面の影を mainShadow に掛ける
  vrmc_materials_mtoon_*     入力の宣言
  crc_mtoon.shader           プロパティ
unity/Assets/Shaders/MToonMaid/HairShadowCaster.shader  新規。URP で動く深度の書き込み（移植元を元に）
tests/CRC3D3.MToonMaid.Plugin.Tests/
  CrcMainLightTests.cs（新規）
  FaceHalfShadowParamsTests.cs・RendererShadowRulesTests.cs（移植元からコピー）
  HairShadowProjectionTests.cs（ShouldAllocate のテストを足す）
  CRC3D3.MToonMaid.Plugin.Tests.csproj（新しいソースのリンクをタスクごとに足す。テストは本体を参照せず、ソースを 1 つずつリンクしている）
```

---

### Task 1: 式と仕組みを調べる（inline、ノートだけ）

**Files:**
- Modify: `docs/crc-porting-notes.md`（「第 5 段階で調べたこと」の節を足す）

**Interfaces:**
- Produces: ノートの固定の 6 項目。Task 2〜5 はこれを読む。決めたことは ledger に `Task 1: Ruling:` で残す
  1. **天使の輪:** 調べ終えた。ゲームに変種が無く、使うマテリアルも 0 個。ユーザーの判断で描かない（2026-12-01）
  2. **主光源の向き（CPU）:**
     - URP の主光源（`RenderSettings.sun` か、`UniversalRenderPipeline` が選ぶ平行光）を C# から取る方法
     - シェーダーの `CrcGame_MainLightDirection` の入力（`_IndoorLightDirection`（グローバル）、マテリアルの `_IndoorLightingIntensity`・`_OutdoorLightingIntensity`）を C# から読む方法
     - 実機で、シェーダーの向きと C# の計算が一致すること（屋内・屋外）
     - **前髪の影の濃さの連動（I1）:** 移植元の `HairShadowProjection.LinkedStrength(hairShadow, lightCastsShadows, lightShadowStrength)` に渡す「影を落とすか・影の強さ」を、CRC のどの値から取るか。候補:
       - 屋外: URP の主光源の `shadows`・`shadowStrength`、`QualitySettings`
       - 屋内: ゲームの独自の影の有無 `_CustomShadowActive` と強さ
       - 主光源が無いとき・影が無いときの扱いも決める
     - `HairShadowMode.Fixed` は頭の正面から、`Light` は主光源の向きから投影する（移植元と同じ）。`Fixed` でも強さの連動に主光源を読むか
  3. **頭の向き:**
     - CRC の頭のボーン（`maid.body0.trsHead`）の軸で、顔の前・頭の上・キャラの右がどれか。移植元の `HeadFrame` の軸と同じか
     - 顔のメッシュの Renderer（移植元の `FindHeadRenderer` の相当）
  4. **顔の影の受け・落とし:** 顔の Renderer・マテリアルの何を変えると、次が切り替わるか
     - 受ける: URP の主光源の影、ゲームの屋内の独自の影（`_CustomShadowActive`・`_CustomMultiShadowTex`）
     - 落とす: `ShadowCaster` パスで URP の影マップへ、`_CustomShadowCasterPass` で屋内の独自の影へ
     - 候補: `renderer.shadowCastingMode`・`renderer.receiveShadows`・`material.SetShaderPassEnabled("ShadowCaster", …)`・MToon 側のプロパティ `_CrcReceiveShadows`（新規。0 で受けない）
     - 既定の値（`receiveShadows`=false、`castShadows`=true）は移植元のまま（ユーザーの判断）。ゲームの顔の値（受ける・落とさない）とは逆なので、手段がそれぞれ単独で効くことを確かめる
  5. **前髪の Renderer:** CRC で前髪のスロット（移植元は `hairF`）がどのカテゴリ名か。前髪が無いキャラ・帽子などの扱い
  6. **前髪の影の描画の順番:**
     - `Graphics.ExecuteCommandBuffer` を呼ぶ時点（`LateUpdate`、`RenderPipelineManager.beginCameraRendering` など）で、前髪のスキニングとゲームのボーンの更新が済んでいるか
     - 1 フレーム遅れの影にならないか
- Produces（ノートの外）: 新しく分かった、移植元と同じにできない点があれば、`docs/progress.md` の「ユーザーの判断待ち」に書く。設計書 11 章の決まりで、外さない

- [x] **Step 1: 天使の輪の式を逆アセンブルから読む** — 変種が無いと分かった（ノートの 1）

- [x] **Step 2: 実機で値と仕組みを調べる**（6 の描画の時点だけ Task 3 の実機確認へ送った）
  - ゲームを起動し、`eval_csharp` で 2・3・5・6 を調べる（1・2・3・5 は調べ終えた。残りは 4 と 6 と、2 の前髪の影の濃さの連動）。4 は、Renderer とマテリアルの値を一時的に変えて画面で確かめ、確かめた後に戻す
  - ノートに固定の 6 項目を書く

- [ ] **Step 3: コミットする**

```bash
git add docs/crc-porting-notes.md docs/progress.md
git commit -m "docs: 第 5 段階の天使の輪・主光源・顔の影の仕組みを調べる"
```

---

### Task 2: 天使の輪の設定に「CRC 版では効かない」と出す（inline、数行）

ユーザーの判断（2026-12-01）で、天使の輪は CRC 版では描かない。設定 `highlightScale` は XML の互換のため残す（Global Constraints の「設定」）。

**Files:**
- Modify: `src/UI/MToonMaidWindow.cs`（「天使の輪」の節の説明）

**Interfaces:**
- Consumes: Task 1 の 1
- Produces: なし。`GameKeywordSupport`・シェーダー・`MaterialConverter` は変えない

- [ ] **Step 1: 説明を直す**
  - 「天使の輪」の節の「強さ」の説明を次にする: `"髪のハイライト (天使の輪) の強さ\nCRC 版では効かない (CRC の天使の輪は髪のテクスチャに描かれている)"`
  - 節とスライダーは残す（プリセットの値を UI で見られるように）

- [ ] **Step 2: ビルドとテスト**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功（UI だけの変更なので件数は変わらない）

- [ ] **Step 3: コミットする**

```bash
git add src/UI/MToonMaidWindow.cs
git commit -m "fix(ui): 天使の輪の強さが CRC 版では効かないと説明する"
```

---

### Task 3: 前髪の影（シェーダーは inline、C# は Codex に発注）

**Files:**
- Create:
  - `unity/Assets/Shaders/MToonMaid/HairShadowCaster.shader`（URP。移植元を元に）
  - `src/Rendering/HairShadowRenderer.cs`（移植元から）、`src/Rendering/CrcMainLight.cs`
  - `src/Rendering/HeadFrame.cs`（移植元から。軸は Task 1 の 3 に合わせる。Task 5 も使う）
  - `tests/.../CrcMainLightTests.cs`（新規）
- Modify:
  - `crc_game_shading.hlsl`（ON の経路で、前髪の影の分だけ `mainShadow` を下げる）
  - `tools/build-shaders.ps1` または `unity/` のバンドルの設定（新しいシェーダーをバンドルに入れる）
  - `src/Rendering/MToonShaderProvider.cs`（caster のシェーダーを読む）
  - `src/MaidMToonController.cs`・`src/Plugin.cs`（毎フレームの描画、`IsHairShadowAvailable`）
  - `src/Rendering/MToonProps.cs`
  - `src/Rendering/HairShadowProjection.cs`・`tests/.../HairShadowProjectionTests.cs`（`ShouldAllocate`）
  - テストの csproj（`CrcMainLight.cs` のリンク）

**Interfaces:**
- Consumes: Task 1 の 2・3・5・6、既存の `HairShadowProjection`（`Create`・`ToClip`・`Offset`・`ShouldDraw`・`LinkedStrength`・`ClampResolution`）
- Produces:
  - `static class CrcMainLight`
    - `float[] ToLight(float[] urpToLight, float[] indoorDirection, float indoorDirectionWeight, float outdoor, float indoor)`: 光へ向かう単位ベクトル
    - 式はシェーダーと同じ: `blend = (1 - saturate(outdoor)) * saturate(indoor) * indoorDirectionWeight`、`normalize(lerp(urpToLight, indoorDirection, blend))`
    - 入力に非有限値がある、混ぜた長さが 1e-4 未満（逆向きの向きを半分ずつ混ぜたときなど）なら `null` を返す（I5）。呼ぶ側は `null` なら前髪の影を描かず、`Clear` する
  - `struct HairShadowLight`（移植元の `DirectionalLightInfo` に当たる、選んだ主光源の値）
    - `float[] toLight`（`CrcMainLight.ToLight` の戻り値。`null` 可）
    - `bool castsShadows`
    - `float shadowStrength`
    - 取り方は Task 1 の 2 の Ruling
  - `HairShadowRenderer`（移植元と同じ公開の形）
    - `HairShadowRenderer(Shader casterShader)`
    - `bool Render(Maid maid, GroupSettings face, List<Material> faceMaterials, HairShadowLight light)`。光を引数で受け取る形に変える。移植元は中で平行光を選んでいた
    - `HairShadowMode.Fixed` は頭の正面から投影し、`light.toLight` を使わない。強さの連動（`LinkedStrength`）はどちらのモードでも `light` から取る
    - `static void Clear(List<Material> faceMaterials)`、`Dispose()`
  - `HairShadowProjection.ShouldAllocate(float strength, bool casterAvailable, bool hasHairFront)`: 3 つとも満たすとき真（I2）
    - コントローラーは、真になった最初のフレームで `HairShadowRenderer` を作る
    - 偽になったら（前髪を外した・強さ 0）`Dispose` してフィールドを `null` に戻す
  - `HeadFrame`（移植元と同じ関数。Task 5 も使う）
  - `IMToonMaidHost.IsHairShadowAvailable` は、caster のシェーダーを読めたときに true

- [ ] **Step 1: 失敗するテストを書く（`CrcMainLightTests`）**

```csharp
[Fact] public void Outdoor_UsesUrpDirection() => AssertDir(new[]{0f,1f,0f}, CrcMainLight.ToLight(new[]{0f,1f,0f}, new[]{1f,0f,0f}, 1f, 1f, 0f));
[Fact] public void FullIndoor_UsesIndoorDirection() => AssertDir(new[]{1f,0f,0f}, CrcMainLight.ToLight(new[]{0f,1f,0f}, new[]{1f,0f,0f}, 1f, 0f, 1f));
[Fact] public void IndoorWeightZero_UsesUrpDirection() => AssertDir(new[]{0f,1f,0f}, CrcMainLight.ToLight(new[]{0f,1f,0f}, new[]{1f,0f,0f}, 0f, 0f, 1f));
[Fact] public void Half_IsNormalizedMidpoint() => AssertDir(new[]{0.7071f,0.7071f,0f}, CrcMainLight.ToLight(new[]{0f,1f,0f}, new[]{1f,0f,0f}, 1f, 0.5f, 1f));
```

```csharp
[Fact] public void OpposedHalf_ReturnsNull() => Assert.Null(CrcMainLight.ToLight(new[]{0f,1f,0f}, new[]{0f,-1f,0f}, 1f, 0.5f, 1f));
[Fact] public void NonFinite_ReturnsNull() => Assert.Null(CrcMainLight.ToLight(new[]{float.NaN,1f,0f}, new[]{1f,0f,0f}, 1f, 1f, 0f));
// HairShadowProjectionTests
[Theory]
[InlineData(1.5f, true, true, true)] [InlineData(0f, true, true, false)] [InlineData(1.5f, false, true, false)] [InlineData(1.5f, true, false, false)]
public void ShouldAllocate_RequiresStrengthCasterAndHairFront(float s, bool caster, bool hair, bool expected) => Assert.Equal(expected, HairShadowProjection.ShouldAllocate(s, caster, hair));
```

`AssertDir` は 4 桁で成分ごとに比べる。

- [ ] **Step 2: 失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~CrcMainLight|FullyQualifiedName~HairShadowProjection"`
Expected: コンパイルエラー（`CrcMainLight`・`ShouldAllocate` が無い）

- [ ] **Step 3: シェーダーを実装する（inline）**
  - `HairShadowCaster.shader` を URP で動く形にしてバンドルに入れる。`CommandBuffer.DrawRenderer` で描く 1 パス、深度を `RFloat` に書く。移植元の `_MToonHairShadowCaster*` のプロパティ名を使う
  - 前髪の影は、Global Constraints の「合成」の式どおりにする（遮られた割合を透過率に直す、強さ 1 を超える分は影色を濃くする）

- [ ] **Step 4: C# を実装する（Codex に発注）**
  - `HairShadowRenderer` を移植する
  - コントローラーの毎フレームの描画を、移植元の `RenderHairShadow` と同じ条件にする（`ShouldDraw`、再試行のフレーム数）
  - 作るのは `ShouldAllocate` が真のときだけにする
  - 主光源の向きは `CrcMainLight.ToLight` に、Task 1 の 2 で決めた入力を渡す
  - Global Constraints の「毎フレーム書く値の持ち主」のすべての時点で、`Clear` と `Dispose` を呼ぶ

- [ ] **Step 5: テストとビルド**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功

Run: `powershell -File tools/build-shaders.ps1`
Expected: `Shader error in` 0 件。バンドルに caster のシェーダーが入る（読み込みのログで確かめる）

- [ ] **Step 6: コミットする**

```bash
git add src tests unity/Assets/Shaders assets/Shaders/mtoon_bundle tools
git commit -m "feat: 前髪が顔に落とす影を URP で描く"
```

---

### Task 4: 顔が影を受ける・落とす（C#。シェーダーの変更が要れば inline）

**Files:**
- Create: `src/Rendering/RendererShadowRules.cs`（移植元からコピー）、`src/Rendering/FaceShadowApplier.cs`（移植元を元に、Task 1 の 4 に合わせる）、`tests/.../RendererShadowRulesTests.cs`（移植元からコピー）
- Modify: `src/MaidMToonController.cs`、テストの csproj、`src/Rendering/MToonProps.cs`、`crc_mtoon.shader`・`vrmc_materials_mtoon_input.hlsl`・`crc_game_lighting.hlsl`・`crc_game_shadow.hlsl`、`assets/Shaders/mtoon_bundle`（Task 1 の 4 で、受けるにはマテリアルの値が要ると分かった）

**Interfaces:**
- Consumes: Task 1 の 4
- Produces:
  - `RendererShadowRules`（移植元と同じ 3 関数）
  - `FaceShadowApplier`: 顔のグループの Renderer に `castShadows`・`receiveShadows` を当て、OFF で戻す。公開の形は移植元に合わせる
    - 落とす: `renderer.shadowCastingMode`（屋内の独自の影にも効くと実機で確かめた）
    - 受ける: `renderer.receiveShadows` に加え、顔の MToon のマテリアルの `_CrcReceiveShadows` に 1 / 0 を書く（`renderer.receiveShadows` は MToon に効かない）
  - シェーダー: `_CrcReceiveShadows`（Float、既定 1）。0 のとき `CrcGame_MainLightShadow` は 1 を返し、`CrcGame_ApplyCustomShadow` は色をそのまま返す。前髪の影（Task 3）はこの値で消さない（移植元でも Renderer の影とは別の仕組み）
  - `_CrcReceiveShadows` は MToon にしかないので、前髪の影と同じく `PropertyRestoreSet` を通さずに書く。顔以外のグループの MToon のマテリアルは既定の 1 のまま

- [ ] **Step 1: 移植元のテストをコピーし、失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~RendererShadowRules"`
Expected: コンパイルエラー（`RendererShadowRules` が無い）

- [ ] **Step 2: 実装する**
  - Task 1 の 4 で決めた手段で、受ける・落とすを切り替える
  - 既定は移植元のまま（受けない・落とす。ユーザーの判断、2026-12-01）。ゲームの顔の値（受ける・落とさない）を上書きするので、OFF で ON の前の値へ戻す

- [ ] **Step 3: テストとビルド**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功。シェーダーを変えたら `build-shaders.ps1` も通す

- [ ] **Step 4: コミットする**

```bash
git add src tests unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat: 顔が影を受ける・落とすを切り替える"
```

---

### Task 5: 半面切り替えの影（C# は Codex に発注、シェーダーは inline）

**Files:**
- Create:
  - `src/Rendering/FaceHalfShadowParams.cs`（移植元から）
  - `tests/.../FaceHalfShadowParamsTests.cs`（移植元からコピー）
- Modify:
  - `src/Rendering/MaterialConverter.cs`（`ApplyGroup` で半面の影の値を書く。移植元の `MaterialConverter` の 117〜124 行目と同じ）
  - `src/MaidMToonController.cs`（毎フレームの `UpdateFaceHalfShadow`・`ClearFaceHalfShadow`）、`src/Plugin.cs`
  - `crc_game_shading.hlsl`（ON の経路で、半面の影の分だけ `mainShadow` を下げる）
  - テストの csproj

**Interfaces:**
- Consumes:
  - Task 1 の 3、Task 3 の `HeadFrame`
  - Task 3 の `CrcMainLight.ToLight`（半面の影は、シェーダーの中で主光源の向きを読むなら不要。Task 1 で決める）
  - 移植済みのシェーダーの `_FaceHalf*`・`_FaceFrontAngle`・`_FaceFrontShadowStrength` と `GetMToonLighting_FaceHalfLit`
- Produces:
  - `FaceHalfShadowParams`（移植元と同じ関数）
  - コントローラーが毎フレーム、顔のマテリアルに `_FaceHalfCenter`・`_FaceHalfForward`・`_FaceHalfUp` を書く。OFF・半面の影の OFF でゼロを書く

- [ ] **Step 1: 移植元のテストをコピーし、失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~FaceHalfShadowParams"`
Expected: コンパイルエラー

- [ ] **Step 2: 実装する**
  - C# は Codex に発注し、シェーダーの ON の経路は inline で行う
  - Global Constraints の「合成」の式どおりにする（有効なときだけ、前面の重みで法線の陰影を半面の影に置き換える）

- [ ] **Step 3: テストとビルド**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功

Run: `powershell -File tools/build-shaders.ps1`
Expected: `Shader error in` 0 件

- [ ] **Step 4: コミットする**

```bash
git add src tests unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat: 顔の半面切り替えの影を描く"
```

---

### Task 6: 実機確認と記録

`docs/loop.md` の「実機確認」に従う。結果は `docs/crc-porting-notes.md` の「第 5 段階の実機確認」に表で書く。

**合否の決まり:**
- 3 機能のそれぞれで、設定を変えると画面が変わり、移植元の説明どおりの向き・場所に出る
  - 前髪の影: 前髪の下の額。屋内・屋外のどちらでも `_ShadowColor` の色で見える
  - 顔の影: 受ける・落とすの設定どおり
  - 半面の影: 光と反対側の半面。屋内・屋外のどちらでも `_ShadowColor` の色で見える
- 天使の輪は、`highlightScale` を変えても描画が変わらない（描かないことの確かめ）
- 完了条件（`roadmap.md` の「動く」）を満たさない差が残ったら、その段階を完了にしない。原因をノートと `progress.md` の「ユーザーの判断待ち」に書く

- [ ] **Step 1: 配備して起動する**（設定ファイルを控え、配備・起動・最新のセーブのロード）
- 下の Step 2〜5 は、どれも「ゲームの陰影」ON と OFF の両方で見る（I3）

- [ ] **Step 2: 天使の輪** — `highlightScale` 0・1・2 で髪の描画の画素差 0。ウィンドウの説明に「CRC 版では効かない」が出る
- [ ] **Step 3: 前髪の影**
  - **基準:** `hairShadow`=0 にした描画が、前髪の影を足す前（Task 2 のコミットの DLL）の描画と画素差 0
  - **強さ:** `hairShadow` 0・0.5・1・既定 1.5・2 を見る
  - **場面:** 屋内・屋外で見る。`_IndoorLightingIntensity` で模すのではなく、場所か時刻を変えて主光源の向きが変わる場面にする
  - **設定:** `hairShadowMode` の各値、オフセット・解像度・柔らかさを見る
  - **資源:** 前髪の無いキャラ・顔のグループを除外したキャラで、`HairShadowRenderer` と前髪の影の `RenderTexture` が作られない
  - **解放:**
    - 前髪を外す着替え・OFF・キャラの削除の後に、それらが残らない（`Resources.FindObjectsOfTypeAll<RenderTexture>()` のうち、プラグインが付けた名前のものの数）
    - プラグインの破棄は、ゲームの終了でログに例外が無いことで確かめる
- [ ] **Step 4: 顔の影の受け・落とし**
  - `receiveShadows`・`castShadows` の 4 通りを、屋外（URP の影）と屋内（ゲーム独自の影）のそれぞれで見る。顔に落ち影が乗るか、顔の影が体・床に落ちるか
  - OFF で、Renderer の値と Task 1 の 4 で決めたマテリアルの値が、ON の前と同じになる
  - ゲームが途中で Renderer の値を書き換えたとき（`eval_csharp` で書き換えて模す）は、OFF でその値が残る
- [ ] **Step 5: 半面切り替えの影**
  - **基準:** `faceHalfShadow` OFF の描画が、半面の影を足す前の描画と画素差 0
  - **向き:** ON で、主光源を横から当てたとき（屋外の時刻を変える）を見る
  - **設定:** `faceHalfAngle`・`faceFrontAngle` などの値を見る。顔の前面の外（耳・首の側）には掛からない
- [ ] **Step 6: OFF で戻るか**（第 4 段階の Task 5 と同じ。ON → OFF の後の画素差 0、全キャラのマテリアルと Renderer の影の設定が ON の前と同じ）
- [ ] **Step 7: 設定を戻して記録する**

```bash
git add docs/crc-porting-notes.md docs/progress.md
git commit -m "docs: 第 5 段階の実機確認の結果を記録する"
```

---

## 第 5 段階でやらないこと

- 瞳（光沢・ハイライト・白目の影・瞳の色）は第 6 段階
- 「影側を一色に」（`flatShadowRamp`）は、ユーザーの判断待ち（`progress.md`）。判断が来るまで手を付けない
- 第 3 段階で未確認のまま残した項目のうち、髪と顔に関わらないもの

## レビュー却下メモ

plan-review（Codex、2026-12-01）の指摘 M1〜M3・I1〜I7 はすべて取り込んだ。却下したものは無い。
