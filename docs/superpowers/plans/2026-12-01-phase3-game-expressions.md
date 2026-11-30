# MToonMaid 移植 第 3 段階（ゲーム独自の表現の維持） Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans でタスク順に実装する（このワークスペースでは subagent-driven-development を使わない）。最後のレビューは code-review スキルに置き換える。Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** MToon にしたキャラでも、設計書 7 章の表のゲーム独自の表現（キャラ照明・ライトボリューム、前髪越しの目と眉、乳首・乳輪、腹の揺れ、ディザのフェード、UV スクロール・回転・カットオフ、発光・環境マップ・法線マップ・ライトマップ、モザイク・ポストエフェクト・ブルーム）がゲーム本来と同じに働くようにする。

**Architecture:** ゲームのシェーダー（`MyURP/MyURPShader`・`MyURP/MyURPOutlineShader`）を逆アセンブルして各表現の式と入力を読み（結果はリポジトリの外）、MToon の HLSL に自分で書き起こす。ゲームがマテリアルに付けるキーワード・プロパティと同じ名前を MToon のシェーダーに持たせ、変換で残るゲームのキーワード・値をそのまま受け取る。キーワードは `#pragma dynamic_branch_local` でバリアントを増やさずに分岐する。C# 側は「MToon が受け取れないゲームのキーワード」を検出して 1 回だけ知らせる純粋な規則と、両面描画の引き継ぎだけを足す。

**Tech Stack:** HLSL（URP 14.0.12、Unity 2022.3.62f2）、C#（`netstandard2.1`）、xunit 2.9.2、AssetRipper（`C:\tools\_AssetRipper`。逆アセンブル用）

**Spec:** `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md`（4.3、7 章、8 章の 3、11 章の 1・2・6 行目）

## Global Constraints

- 作業場所は `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`、ブランチ `main`。git worktree を使わない
- 逆アセンブルしたゲームのシェーダーと逆コンパイルしたソースはリポジトリにも `docs/` にも入れない。逆アセンブルの結果は `D:\CRC 3D 3\shader-dump\`（`work` の外）に置く。ノートに書くのは「入力の名前・型・どの値で何が起きるか」の要約と、自分で書き起こした式の説明だけ
- 書き起こした式が合っているかは、実機でゲーム本来の描画と見比べて確かめる（設計書 4.3）。逆アセンブルで読み切れない箇所は実機の描画を測って補う
- ゲームの URP アセット・レンダラー機能・セーブデータを書き換えない。MToon を ON にしていないキャラ・背景の見た目と負荷を変えない
- MToon のシェーダーに足すキーワードは、ゲームのマテリアルのキーワードと同じ名前で `#pragma dynamic_branch_local` にする（`multi_compile` は採らない。キーワード 8 個前後でバリアントが数百倍になる。`shader_feature` は採らない。バンドルにマテリアルが無いのでバリアントが除かれる）。`dynamic_branch` で書けない箇所（頂点の入力の有無が変わるなど）が出たら `multi_compile_local` にし、ノートに理由を書く
- ゲームがマテリアルへ毎フレーム書く値（キャラ照明・ライトボリューム・前髪越しの描画・ディザ・腹の揺れ）は、同じプロパティ名を MToon のシェーダーに持たせてそのまま受け取る（設計書 7 章の最後の段落）。プラグインがこれらの値を書かない
- ゲームのキーワードはプラグインのものではないので、変換・復元で付け外ししない。ON の間にゲームが変えたキーワード（`CharacterDitherFade` の `_USE_DITHER_FADE` など）は、OFF でもゲームが変えた後の状態のまま残す。OFF で戻すのはプラグインが付けたキーワード（`MToonRenderState` の 5 個）だけ（Task 5 で `Restore` のキーワードの戻し方を変える。`CharacterDitherFade` は自分の付け外しの状態を覚えていて、同じ状態なら書き直さないため、変換前のキーワードへ巻き戻すとゲームの認識とずれる）
- 第 2 段階の `PropertyRestoreSet`（書いたプロパティだけを戻す）はそのまま使う
- シェーダーの変更のたびに `powershell -File tools/build-shaders.ps1` を流し、`unity/build.log` に `Shader error in` が無いこと、`assets/Shaders/mtoon_bundle` を一緒にコミットすること
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`、テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`、配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（ゲーム停止中のみ）
- 実機確認は `docs/loop.md` の「実機確認」に従う（セーブはロードだけ。設定ファイルを控えて、ゲームの終了後に戻す）
- コメントとログは日本語。関数の中のコメントは `// <却下した案>は採らない。<採ると起きる問題>` の形だけ（HLSL も同じ）
- コミットは commit スキルで行う。リモートの作成・`git push`・Releases への公開は行わない

## Review Focus

- ON の間にゲームがキーワードを変えた（ディザのフェードの開始・終了）後に OFF にしても、ゲームの表現が壊れない。フェードの途中で OFF、フェードの後で OFF、プラグインの破棄のどれでも、OFF の後のキーワードがゲームの最新の状態と同じ（Task 5 の `Restore` の変更、Task 6 Step 4）
- 屋内と屋外・朝昼夕夜で、MToon のキャラの明るさと色味がゲーム本来のキャラと揃う（第 2 段階では明るく青みがかっていた）。時間帯の切り替わりの途中でも段差が出ない（Task 2 の実機確認。ゲームの時間を進めて見比べる）
- 服の下の肌（`USE_CUTOFF`・`_CutoffTex`）が MToon でも抜け、服から肌が突き抜けない。着替えで `_CutoffTex` が変わっても追従する（Task 4 の実機確認。第 2 段階の実機確認で、着替えでゲームが肌の `_CutoffTex` を差し替えることを見ている）
- ゲームがマテリアルを作り直す・写す処理（`MaterialConverterURP`、`OverdrawFace` の前髪越しの描画用の複製、`CharacterMaterialSet` の複製）が MToon のマテリアルを元にしても、MToon のまま残る複製や、戻せない複製ができない（Task 1 で調べ、Task 3・Task 6 で確かめる）
- MToon が受け取れないゲームのキーワードを持つマテリアル（新しい衣装・MOD、ON の間にゲームが付けたもの）は、黙って表現を失わず、ログでマテリアル×キーワードごとに 1 回だけ知らせる（Task 5 の `GameKeywordSupportTests`）
- 両面描画のゲームのマテリアル（`_Cull`=0。スカートの裏など）が MToon で片面になって裏が抜けない。再変換の後も同じ（Task 5 の `CullModeRuleTests` と Task 6）
- MToon を ON にしていないキャラ・背景の見た目と負荷が変わらない。新しく足すパス（`HairOwnerMask` など）が ON のキャラだけで動く（Task 6 Step 2 で、全員 OFF・1 人 ON・複数人 ON を比べる）

---

## File Structure

```
unity/Assets/Shaders/MToon10/
  crc_mtoon.shader                      プロパティ・キーワード（dynamic_branch）・パス（HairOwnerMask など）を足す
  crc_game_lighting.hlsl                キャラ照明・ライトボリューム（新規）
  crc_game_surface.hlsl                 乳首・乳輪、UV スクロール・回転、カットオフ、発光・環境マップ・法線マップ・ライトマップ（新規）
  crc_game_vertex.hlsl                  腹の揺れ（新規）
  crc_game_fade.hlsl                    ディザのフェード（新規）
  crc_hair_owner_mask.hlsl              HairOwnerMask パス（新規。Task 1 でパスが要ると分かった場合）
  vrmc_materials_mtoon_*.hlsl           上の入口を呼ぶ最小の変更
src/
  Rendering/GameKeywordSupport.cs       MToon が受け取れるゲームのキーワードの一覧と、受け取れないものの検出（純粋。新規）
  Rendering/CullModeRule.cs             ゲームの _Cull から MToon の両面・片面を決める（純粋。新規）
  Rendering/MaterialConverter.cs        両面の引き継ぎ
  MaidMToonController.cs                受け取れないキーワードの 1 回だけの警告
tests/CRC3D3.MToonMaid.Plugin.Tests/
  GameKeywordSupportTests.cs  CullModeRuleTests.cs
docs/crc-porting-notes.md               Task 1 と Task 6 の結果
```

---

### Task 1: ゲームのシェーダーとゲームの処理を調べる

コードは書かない。結果を `docs/crc-porting-notes.md` の「第 3 段階で調べたこと」に書く。

**Files:**
- Modify: `docs/crc-porting-notes.md`

**Interfaces:**
- Produces（Task 2〜6 が使う。ノートに名前を付けて表で書く）:
  - **表現ごとの入力**: 7 章の各行について、ゲームのシェーダーが読むキーワード・マテリアルのプロパティ（名前・型）・グローバルの値（`LightCustomParameterRendererFeature` が書くものなど）
  - **表現×パスの表**: 行に表現（腹の揺れ・ディザ・カットオフ・UV・アルファの切り抜き）、列にパス（`UniversalForward`・`Outline`・`HairOwnerMask`・`ShadowCaster`・`DepthOnly`・`DepthNormals`）を取り、ゲームのシェーダーがそのパスでその表現を掛けているかを書く。Task 3・Task 4 はこの表どおりに全パスへ掛ける（掛けないパスはその理由を表に書く）
  - **法線マップの経路**: ゲームの法線マップのキーワード・テクスチャ・強さの名前。MToon の接線の入力・補間（`vrmc_materials_mtoon_attribute.hlsl`・`forward_vertex.hlsl`・`geometry_normal.hlsl`）は `_NORMALMAP` のコンパイル時の条件で切られているので、ゲームの法線マップを受けるには接線を常に持たせて実行時に分岐する（Task 4 で行う）
  - **複製の対応**: ゲームがマテリアルを複製・作り直す経路（`CharacterMaterialSet.GetOrCreateCopy`、`OverdrawFace`、`MaterialConverterURP`）ごとに、ON の間にその経路へ入るか、入ったとき複製と元のマテリアルの対応・戻す責任・破棄の時期。MToon のまま戻せない複製ができるなら、Task 5 で扱う C# の対応をここで決める
  - **表現ごとの式**: 各行の式の要約（自分の言葉で。HLSL の写しにしない）。特にキャラ照明（主光源の色・環境光をどう作るか。`_Indoor*`・`_Outdoor*`・時間帯の 4 色の混ぜ方・ライトボリュームの読み方）
  - **表現を動かすゲームの処理**: `CharacterLightingMaterialWriter`・`CharacterBakeryVolumeReceiver`・`CharacterDitherFade`・`Harayure`・`FaceOverdrawController`・`OverdrawFace`・`OverdrawFaceCameraUtility`・`HairOwnerMaskRenderFeature`・`MaterialMgr`（UV 回転・カットオフ）・`MaterialConverterURP`・`Parts/Material` が、いつ・どのマテリアルに・何を書くか。マテリアルを複製・作り直す処理があるか、その元が MToon のマテリアルでも困らないか
  - **キーワードの一覧**: ゲームのシェーダーが持つマテリアルのキーワードの全部と、それぞれを「第 3 段階で受け取る」「後の段階で受け取る（段階の番号）」に分けた対応表（Task 5 の `GameKeywordSupport` の元）
  - **両面の持ち方**: ゲームの `_Cull` の値と意味（0=両面、1=表を捨てる、2=裏を捨てる の想定）。実在のマテリアルに 1 や範囲外の値があるか
  - **モザイク・ポストエフェクト・ブルーム**: 何でキャラを対象にしているか（レイヤー・`renderingLayerMask`・ステンシル・パス・出力のアルファ）

- [ ] **Step 1: シェーダーを取り出して逆アセンブルする**

AssetRipper（`C:\tools\_AssetRipper`）で `D:\CRC 3D 3\CRC 3D 3_Data\` と Addressables のバンドル（`StreamingAssets\aa\`）から `MyURP/MyURPShader`・`MyURP/MyURPOutlineShader` を探し、逆アセンブル（DXBC）で `D:\CRC 3D 3\shader-dump\` に書き出す。見つかった場所と、使った AssetRipper の設定をノートに書く（逆アセンブルの中身は書かない）。

- [ ] **Step 2: パスごとに入力と式を読む**

`UniversalForward`（キャラ照明・各表現）、`Outline`（線の色にキャラ照明が掛かるか）、`HairOwnerMask`（何を書くか）、`ShadowCaster`・`DepthOnly`・`DepthNormals`（腹の揺れ・カットオフ・ディザ・UV が掛かるか）を読み、「表現×パスの表」を埋める。読み切れない箇所は Step 4 で実機の値を変えて確かめる。

- [ ] **Step 3: ゲームの処理を読む**

`D:\CRC 3D 3\work\Assembly-CSharp\` の上のクラスを読む（名前と振る舞いだけをノートに書く）。

- [ ] **Step 4: 実機で裏を取る**

`crc3d3-devbridge:restart-verify` でロードし、`eval_csharp` で次を確かめる: 屋外と屋内（どこか建物に入る。入れなければ `IndoorDirectionalLight` の下の場所を探す）のキャラのマテリアルの `_Indoor*`・`_Outdoor*`・`_Volume*` の値、`Shader.enabledGlobalKeywords` と `LightCustomParameterRendererFeature` が書くグローバルの値、`_DitherFade`・`_VtxOffset` が時間で変わるか、前髪越しの描画のときに作られるオブジェクト・マテリアル。MToon を ON にしたキャラで `OverdrawFace` の複製が何のシェーダーになっているか。

- [ ] **Step 5: ノートに書いてコミットする**

```bash
git add docs/crc-porting-notes.md
git commit -m "docs: 第 3 段階のゲームの表現の入力と式を調べる"
```

表現のどれかが MToon では実現できないと分かったら（設計書 11 章の最後の行）、`docs/progress.md` の「ユーザーの判断待ち」に書いてループを止める。

---

### Task 2: キャラ照明とライトボリューム

**Files:**
- Create: `unity/Assets/Shaders/MToon10/crc_game_lighting.hlsl`
- Modify: `unity/Assets/Shaders/MToon10/vrmc_materials_mtoon_lighting_unity.hlsl`（主光源と環境光をここから取る）、`crc_mtoon.shader`（include と、Task 1 で分かったグローバルの値の受け取り）、`assets/Shaders/mtoon_bundle`

**Interfaces:**
- Consumes: Task 1 の「表現ごとの入力」「表現ごとの式」のキャラ照明・ライトボリュームの行
- Produces: `half3 CrcGame_MainLightColor(half3 urpMainLightColor, float3 positionWS)`、`half3 CrcGame_AmbientColor(half3 normalWS, float3 positionWS)`（名前は固定。中身は Task 1 の式）。`GetUnityLighting` の `directLightColor`・`indirectLight`・`indirectLightEqualized` はこれらから作る

- [ ] **Step 1: 式を書き起こす**

Task 1 の式を `crc_game_lighting.hlsl` に書く。ゲームが書く値（`_Indoor*`・`_Outdoor*`・`_Volume*`）は第 2 段階で宣言済みのプロパティをそのまま読む。追加ライトの分はゲームの式に追加ライトの扱いがあればそれに合わせ、無ければ第 2 段階の式のまま。

- [ ] **Step 2: ビルドする**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/build-shaders.ps1`
Expected: `配置しました` が出て、`unity/build.log` に `Shader error in` が無い

- [ ] **Step 3: 実機で見比べる**

配備してロードし、同じキャラ・同じ位置・同じカメラ・同じ設定で ON と OFF を切り替えて `screenshot` を並べる（別のキャラとは比べない。肌の色・材質・照明ボリュームの違いが混ざる）。条件は屋外の朝・昼・夕・夜（ゲームの時間を進める）、時間帯の移り変わりの途中、屋内、屋内外の境目、ライトボリュームの切り替わる場所、追加ライト（点光源）の当たる場所（第 2 段階で未確認）。明るさと色味が揃うまで式を直す（比べた画像はリポジトリに入れない）。陰影の境界・影の色・リム・輪郭線の差は第 4 段階の範囲なので、ここでは式を直さずノートに分けて記録する。

- [ ] **Step 4: コミットする**

```bash
git add unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat(shader): MToon のキャラにゲームのキャラ照明とライトボリュームを効かせる"
```

---

### Task 3: 前髪越しの目と眉（HairOwnerMask と顔の重ね描き）

**Files:**
- Create: `unity/Assets/Shaders/MToon10/crc_hair_owner_mask.hlsl`（Task 1 でパスが要ると分かった場合）
- Modify: `crc_mtoon.shader`（`HairOwnerMask` パス、`_UseFaceOverdraw`・`_FaceOverdraw*` のプロパティ）、`assets/Shaders/mtoon_bundle`

**Interfaces:**
- Consumes: Task 1 の `HairOwnerMask` パスの入力と、`FaceOverdrawController`・`OverdrawFace`・`OverdrawFaceCameraUtility` の振る舞い

- [ ] **Step 1: パスとプロパティを足す**

ゲームの `HairOwnerMask` パスと同じ LightMode 名・同じ出力のパスを MToon に足し、Task 1 の「表現×パスの表」の `HairOwnerMask` の列の表現（腹の揺れ・ディザ・切り抜きなど）も掛ける。顔の重ね描きでゲームが MToon のマテリアルに要求するプロパティ・キーワードを宣言し、式を書き起こす。`OverdrawFace` が顔のマテリアルを複製するなら、その複製が MToon のままでも重ね描きが正しく描かれることを確かめる（複製が元のマテリアルの OFF で戻らない問題があれば、`docs/progress.md` の「ユーザーの判断待ち」ではなく、Task 5 の C# で複製の扱いを足す。どちらにするかを ledger に裁定として書く）。

- [ ] **Step 2: ビルドして実機で見る**

ビルドの Expected は Task 2 と同じ。実機で、前髪が目にかかるキャラ（関谷 渚沙など）を MToon にして、目と眉が前髪越しに見えることを、ゲーム本来と並べて `screenshot` で確かめる。

- [ ] **Step 3: コミットする**

```bash
git add unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat(shader): MToon のキャラで前髪越しに目と眉を描く"
```

---

### Task 4: 表面と頂点の表現（乳首・乳輪、腹の揺れ、ディザ、UV、カットオフ、発光・環境マップ・法線マップ・ライトマップ）

**Files:**
- Create: `unity/Assets/Shaders/MToon10/crc_game_surface.hlsl`、`crc_game_vertex.hlsl`、`crc_game_fade.hlsl`
- Modify: `crc_mtoon.shader`（キーワードを `dynamic_branch_local` で、プロパティを Task 1 の名前で）、`vrmc_materials_mtoon_forward_vertex.hlsl`・`forward_fragment.hlsl`・`crc_mtoon_depth.hlsl`（入口から呼ぶ）、`vrmc_materials_mtoon_attribute.hlsl`・`vrmc_materials_mtoon_geometry_normal.hlsl`（法線マップの接線を常に持たせる）、`assets/Shaders/mtoon_bundle`

**Interfaces:**
- Consumes: Task 1 の各行の入力と式
- Produces: ゲームのキーワード `USE_NYURIN`・`_USE_HARAYURE`・`_USE_DITHER_FADE`・`USE_UV_ROT`・`USE_CUTOFF`・`_USE_REFLECTION_MAP`・`_USE_NORMAL_MAP`・`_USE_LIGHT_MAP_TEX`・`_USE_EMISSION`（Task 1 の一覧で実在するものだけ。名前はゲームのまま）を MToon のシェーダーが受け取る

- [ ] **Step 1: 頂点の表現を書く**

腹の揺れ（`_USE_HARAYURE`、`_VtxOffset`・`_VtxWave` ほか）を `crc_game_vertex.hlsl` に書き、Task 1 の「表現×パスの表」で掛かっているすべてのパス（`HairOwnerMask` を含む）の頂点で同じ変位を掛ける（パスごとにずれると輪郭線や影が浮く）。

- [ ] **Step 2: 表面の表現を書く**

乳首・乳輪の重ね描き、UV スクロール・回転、カットオフ用テクスチャ（`USE_CUTOFF`・`_CutoffTex`。「表現×パスの表」で掛かっているパスすべて。`DepthNormals` を含む）、発光・環境マップ・法線マップ・ライトマップを `crc_game_surface.hlsl` に書く。MToon にもともとある法線マップ（`_BumpMap`・`_NORMALMAP`）・発光（`_EmissionMap`）とゲームのものが重なる場合は、ゲームのプロパティ名を読む（ゲームの値がそのまま引き継がれるため）。法線マップは Task 1 の「法線マップの経路」どおり、`vrmc_materials_mtoon_attribute.hlsl`・`vrmc_materials_mtoon_forward_vertex.hlsl`・`vrmc_materials_mtoon_geometry_normal.hlsl` の接線の入力・補間・計算を `_NORMALMAP` の条件から外して常に持たせ、ゲームのキーワードで実行時に分岐する（MToon の `_NORMALMAP` を C# で付け外しして合わせる案は採らない。プラグインが付けるキーワードが増え、ゲームが ON の間に変えたときに追従できない）。

- [ ] **Step 3: ディザのフェードを書く**

`_USE_DITHER_FADE`・`_DitherFade` を `crc_game_fade.hlsl` に書き、全パスで同じ画素を捨てる。

- [ ] **Step 4: ビルドして実機で見る**

ビルドの Expected は Task 2 と同じ。実機で、各表現が出る状況を作り（肌の服の下の抜け、着替えでの `_CutoffTex` の差し替え、乳首・乳輪は肌が見える衣装へ `SetProp` で替える、ディザはカメラを近づける・ゲームが使う状況、UV 回転のある衣装、発光のある衣装）、ゲーム本来と並べて `screenshot` で見比べる。状況を作れない表現は、マテリアルの値を `eval_csharp` で直接書いて見え方を確かめ、どちらで確かめたかを記録する。

- [ ] **Step 5: コミットする**

```bash
git add unity/Assets/Shaders/MToon10 assets/Shaders/mtoon_bundle
git commit -m "feat(shader): MToon のキャラでゲームの表面と頂点の表現を描く"
```

---

### Task 5: キーワードの戻し方・受け取れないキーワードの検出・カリングの引き継ぎ（C#）

**Files:**
- Create: `src/Rendering/GameKeywordSupport.cs`、`src/Rendering/CullModeRule.cs`、`tests/CRC3D3.MToonMaid.Plugin.Tests/GameKeywordSupportTests.cs`、`CullModeRuleTests.cs`
- Modify: `src/Rendering/MaterialConverter.cs`、`src/Rendering/MaterialBackup.cs`（`CopyFrom` を含む）、`src/MaidMToonController.cs`、`tests/.../CRC3D3.MToonMaid.Plugin.Tests.csproj`（新しい 2 ファイルをリンク）、Task 1 の「複製の対応」で C# の対応が要ると決めた場合はそのファイル

**Interfaces:**
- Consumes: Task 1 の「キーワードの一覧（段階の対応表）」「両面の持ち方」「複製の対応」、Task 2〜4 で MToon が受け取るようにしたキーワード
- Produces:
  - `enum GameKeywordStatus { Implemented, Deferred, Unknown }`
  - `static class GameKeywordSupport`: `IReadOnlyCollection<string> Implemented`（Task 2〜4 で実際に受け取るようにしたもの）、`IReadOnlyCollection<string> Deferred`（後の段階で受け取ると Task 1 の対応表で決まったもの。例 `_USE_TOON_RAMP_TEX` は第 4 段階）、`GameKeywordStatus Classify(string keyword)`、`string[] FindUnsupported(string[] keywords)`（`Unknown` のものだけ。MToon 自身のキーワード（`MToonRenderState` の 5 個）と URP の照明・影のキーワードは数えない）
  - `enum CullSide { Off, Front, Back }`、`static class CullModeRule`: `CullSide Resolve(float gameCull, bool isCutout)`（`_Cull` が無い・範囲外のときは `float.NaN` を渡す。0→`Off`、1→`Front`、2→`Back`、NaN はカットアウトなら `Off`、そうでなければ `Back`）。`MToonRenderState.Resolve` の `doubleSided` 引数は `CullSide` を受ける形に変え、`_M_CullMode` に 0/1/2 を書く
  - `MaterialConverter.Restore` のキーワードの戻し方: `m.shaderKeywords = MToonRenderState.StripOwnKeywords(m.shaderKeywords, backup.keywords)`（今のキーワードからプラグインが付けたものだけを外す。変換前の一覧へは巻き戻さない）

- [ ] **Step 1: 失敗するテストを書く**

```csharp
// GameKeywordSupportTests
[Fact] public void Classify_ImplementedKeyword() => Assert.Equal(GameKeywordStatus.Implemented, GameKeywordSupport.Classify("USE_NYURIN"));
[Fact] public void Classify_DeferredKeyword() => Assert.Equal(GameKeywordStatus.Deferred, GameKeywordSupport.Classify("_USE_TOON_RAMP_TEX"));
[Fact] public void Classify_UnknownKeyword() => Assert.Equal(GameKeywordStatus.Unknown, GameKeywordSupport.Classify("_USE_SOMETHING_NEW"));
[Fact] public void FindUnsupported_SkipsImplementedAndDeferred() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { "_USE_TOON_RAMP_TEX", "USE_NYURIN" }));
[Fact] public void FindUnsupported_ReturnsUnknownGameKeyword() => Assert.Equal(new[] { "_USE_SOMETHING_NEW" }, GameKeywordSupport.FindUnsupported(new[] { "USE_NYURIN", "_USE_SOMETHING_NEW" }));
[Fact] public void FindUnsupported_IgnoresMToonOwnKeywords() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { "_MTOON_OUTLINE_WORLD", "_ALPHATEST_ON" }));
[Fact] public void FindUnsupported_NullIsEmpty() => Assert.Empty(GameKeywordSupport.FindUnsupported(null));
// CullModeRuleTests（値は Task 1 の「両面の持ち方」。想定と違えばテストの値を Task 1 に合わせる）
[Fact] public void Resolve_GameCullOff() => Assert.Equal(CullSide.Off, CullModeRule.Resolve(0f, false));
[Fact] public void Resolve_GameCullFront() => Assert.Equal(CullSide.Front, CullModeRule.Resolve(1f, false));
[Fact] public void Resolve_GameCullBack() => Assert.Equal(CullSide.Back, CullModeRule.Resolve(2f, false));
[Fact] public void Resolve_MissingCutoutIsOff() => Assert.Equal(CullSide.Off, CullModeRule.Resolve(float.NaN, true));
[Fact] public void Resolve_MissingOpaqueIsBack() => Assert.Equal(CullSide.Back, CullModeRule.Resolve(float.NaN, false));
[Fact] public void Resolve_OutOfRangeTreatedAsMissing() => Assert.Equal(CullSide.Back, CullModeRule.Resolve(7f, false));
```

`MToonRenderStateTests` の両面の既存のテストは `CullSide` の形に直す（`true`→`Off`、`false`→`Back`）。`Implemented`・`Deferred` は Task 1 の対応表と Task 2〜4 の実際のシェーダーに合わせ、ノートの対応表と同じ並びにする。

- [ ] **Step 2: テストを流して失敗を確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3" --filter "FullyQualifiedName~GameKeywordSupport|FullyQualifiedName~CullModeRule"`
Expected: コンパイルエラー（型が無い）

- [ ] **Step 3: 実装して組み込む**

- `MaterialConverter.Restore`（MToon のときとゲームのシェーダーへ戻されたときの両方）のキーワードを、Interfaces の戻し方にする
- `MaterialConverter` の `SwitchShader` の `DoubleSided`（`CullSide.Off` なら 1）と `MToonRenderState.Resolve` に `CullModeRule.Resolve(<ゲームの _Cull。無ければ NaN>, backup.isCutout)` を渡す。`MaterialBackup` に `CullSide cullSide` を足して控え、`CopyFrom` でも写す（再変換の後に古い値が残らないように）
- `MaidMToonController` は走査のたびに、控えにある MToon のマテリアルの今のキーワード（ON の間にゲームが付けたものを含む）に `FindUnsupported` を掛け、マテリアル×キーワードごとに 1 回だけ警告する（「MToon が受け取れないゲームの表現があります: マテリアル名 キーワード」）。警告済みの記録は `ReleaseDetached` で外れたマテリアルの分を消す
- Task 1 の「複製の対応」で C# の対応が要ると決めたものをここで実装する

- [ ] **Step 4: テストを流す**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: 全件成功（第 2 段階の 317 件＋この段階の分）

- [ ] **Step 5: コミットする**

```bash
git add src tests
git commit -m "feat(rendering): 受け取れないゲームの表現を知らせ、両面描画を引き継ぐ"
```

---

### Task 6: 実機確認と記録

`docs/loop.md` の「実機確認」に従う。結果は `docs/crc-porting-notes.md` の「第 3 段階の実機確認」に表で書く。

**Files:**
- Modify: `docs/crc-porting-notes.md`、`docs/progress.md`

- [ ] **Step 1: 配備して起動する**

設定ファイルを控え、配備・起動・最新のセーブのロード。

- [ ] **Step 2: 7 章の表を 1 行ずつ確かめる**

7 章の各行について、同じキャラ・同じ状況で ON と OFF を `screenshot` して並べ、同じに働くかを記録する（Task 2〜4 で見たものも、最終の DLL でもう一度見る）。モザイク・ポストエフェクト・ブルームは、MToon のキャラがそれらの対象から外れないこと（モザイクが掛かる・ブルームが光る部分が光る・ポストエフェクトのキャラのマスクに入る）を見る。全員 OFF・1 人 ON・2 人 ON のそれぞれで、ON にしていないキャラのマテリアル（インスタンス ID・シェーダー名）が変わらないこと、`HairOwnerMask` など新しいパスが ON のキャラのマテリアルでだけ描かれること（Frame Debugger は使えないので、ON のキャラの数を変えたときのフレーム時間を `UnityEngine.Time.smoothDeltaTime` で大まかに見る）を記録する。

- [ ] **Step 3: 第 2 段階からの持ち越しを見る**

追加ライト（点光源）の当たる場所での見え方、屋内・別の場所へ移ったときに MToon のまま描かれること（`CharacterMaterialSet` の束ね直し）、キャラ一覧のポップアップの幅（マウス操作が要るので、できなければ未確認のまま記録）。

- [ ] **Step 4: OFF で戻るかを見る**

第 2 段階の Task 6 Step 4 と同じ基準の比較で、OFF の後に差が 0 であること（ゲームの表現を足したことで、復元に差が出ていないこと）。続けて、ON の間にゲームがキーワードを変える場合を見る: ディザのフェードが始まる・終わる状況（`CharacterDitherFade` が動くカメラの近づけ方。作れなければ `CharacterDitherFade` の処理を `eval_csharp` から呼ぶ）で、フェードの前に ON → フェードの途中で OFF、フェードの途中で ON → 終わってから OFF、フェードの途中でプラグインの破棄（`OnDestroy`）、のそれぞれの後に、マテリアルの `_USE_DITHER_FADE` がゲームの今の状態（`CharacterDitherFade` の内部の状態）と一致し、次のフレーム以降もフェードが正しく描かれること。再変換（`MaterialMgr.ChangeShader`）の後の両面の描画も見る。

- [ ] **Step 5: 設定を戻して記録する**

ゲームを終了してから控えた設定を戻す。ノートに結果の表と新しく分かった CRC の事情を書き、`docs/progress.md` の現在地を更新する。

```bash
git add docs/crc-porting-notes.md docs/progress.md
git commit -m "docs: 第 3 段階の実機確認の結果を記録する"
```

---

## 第 3 段階でやらないこと

- ゲームの陰影（`_ShadowRateToon`・`_USE_TOON_RAMP_TEX`・`_ShadowTex`・`_ShadowColor`）・リム・輪郭線の色と太さの引き継ぎ（第 4 段階）
- 天使の輪・前髪の影・顔の影・半面の影（第 5 段階）、瞳（第 6 段階）

## レビュー却下メモ

plan-review（Codex、2026-12-01）の指摘 R1・P1〜P8 はすべて取り込んだ。却下したものは無い。
