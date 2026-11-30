# CRC 固有の事情（移植メモ）

実機で分かった、移植元（COM3D2.5）と違う CRC 3D 3 の事情を書く。前提の一覧は設計書 3 章にある。ここには各段階で使った事実と、実機で新しく分かったことを足していく。

## 第 1 段階で使った事実

| 項目 | CRC 3D 3 | 使った場所 |
|---|---|---|
| キャラの一覧 | `GameMain.CharacterManager.allCharaList`（static、男女とモブが混在。フィールドで 30 体） | `Game/CharacterList` |
| 名前のあるキャラ | `maid.status` が `CRC.Status.MaidStatus`。guid は同じセーブを読み直しても変わらない | 対象の判定、設定のファイル名 |
| 名前 | `status.lastName`・`firstName`（`fullNameJpStyle` は無い）。スタッフは姓名が同じ文字列 | `Game/CharacterNames` |
| スロット | `TBody.goSlot` は `Count`・`CountChildren(i)`・`[i, j]` で引く（COM3D2.5 と同じ形） | `Game/CharacterSlots` |
| 参照 | `BaseStatus` の基底型が `WfSystem.Serialization.dll` にあり、`status` に触るとこの参照が要る（無いと CS0012） | 本体の csproj |

## 実機確認（2026-12-01、セーブスロット 0、`SceneWorld`）

| 確認 | 結果 |
|---|---|
| 読み込み | 「CRC3D3.MToonMaid.Plugin 0.1.0 を読み込みました」が出て、例外は無い |
| 同梱プリセットの配備 | `BepInEx\config\MToonMaid\Presets\デフォルト.xml`、`EyePresets\{デフォルト,サンプル}.xml` が配備された |
| ウィンドウの開閉 | 実際のキー入力の `Alt+M`（1.5 秒押しっぱなし）で 1 回だけ開いた。シェーダーなしのラベル、キャラのコンボとタブが出た |
| キャラ一覧 | 関谷 渚沙・内海 苺・篠原 鳴海・関谷 佳奈・レセプションキャスト・コンシェルジュの 6 名。モブと男性は出ない |
| 設定の保存 | 「MToon にする」を ON にし値を変えると、`MToonMaid\<guid>.xml` ができ `enabled` が true になった |
| プリセット | 「デフォルト」の適用と別名での保存ができ、例外は無い |
| 読み直し | ウィンドウを開いたまま同じスロットを読み直しても例外が無く、同じキャラの設定（ON と変えた値）が引き当たった |
| ディスクからの復元 | ゲームを再起動して同じスロットを読むと、XML から同じ設定が戻った |
| キーの衝突 | `Alt+M` でゲームの地図（`M`）は開かない |
| 入力の抑止・FieldTweaks との併用 | 未確認（実際のマウス操作が要り、ユーザーの判断で見送った） |

確認の 2 項目（設定の保存・プリセット）はウィンドウのボタンを押さず、ボタンが呼ぶのと同じホストのメソッド（`SetEnabled`・`Presets.Load`/`Save`・`MaidSettings.ApplyPreset`・`NotifyGroupChanged`）を `eval_csharp` から呼んで確かめた。

## 第 2 段階で調べたこと（2026-12-01、`SceneWorld`・夜）

名前のある女性キャラ 6 名・Renderer 55・マテリアル 147 を `eval_csharp` で数えた。逆コンパイル済みのソース（リポジトリの外）は名前と型だけを見た。

### マテリアルの棚卸し

| シェーダー | 描画キュー | `_SrcBlend` / `_ZWrite` | キーワード | 件数 | 例 |
|---|---|---|---|---|---|
| `MyURP/MyURPOutlineShader` | 2000 | 1 / 1 | `_USE_TOON_RAMP_TEX`（肌は `_USE_HARAYURE`・`USE_NYURIN`・`USE_CUTOFF` も） | 43 | 肌・顔・衣装 |
| `MyURP/MyURPOutlineShader` | 2999 | 1 / 1 | `_USE_TOON_RAMP_TEX` | 4 | 前髪（`hairF`） |
| `MyURP/MyURPShader` | 2000 | 1 / 1 | `_USE_TOON_RAMP_TEX` | 8 | |
| `MyURP/MyURPShader` | 2450 | 1 / 1 | `_ALPHATEST_ON`・`_USE_TOON_RAMP_TEX` | 13 | 下着・靴・服の一部 |
| `MyURP/MyURPShader` | 3000〜3173 | 5 / 0 | `_USE_TOON_RAMP_TEX`（`USE_UV_ROT` も） | 72 | 半透明 |
| `MyURP/MyURPMosaicShader` | 2501 | 1 / 1 | なし | 4 | モザイク |

- キャラの間で共有されるマテリアルは無かった（0 件）
- `MaterialMgr.GetMaterial(k)` と Renderer の `sharedMaterials[k]` は全件で同じ実体だった。スロットあたりの Renderer は全件 1 つ
- `RenderType` の上書きタグは無い（マテリアルの値とシェーダーのタグが全件同じ。不透明は `Opaque`）
- キャラの Renderer は全件 `layer=6`・`renderingLayerMask=9`
- `_USE_OUTLINE_COLOR_ONLY` を持つマテリアルは無かった
- CRC にも `_USE_TOON_RAMP_TEX` がある（`_ToonRamp` のプロパティは無い）。陰影の引き継ぎ（第 4 段階）で読む

### 決定

| 名前 | 決めたこと |
|---|---|
| 判定の規則 | 置き換え対象＝シェーダーが `MyURP/MyURPShader` か `MyURP/MyURPOutlineShader`、かつ `_SrcBlend`=1・`_ZWrite`=1。描画キューでは決めない（前髪の 2999 は不透明）。輪郭線あり＝`MyURPOutlineShader`。カットアウト＝`_ALPHATEST_ON`。線の色をテクスチャから取る＝輪郭線ありで `_USE_OUTLINE_COLOR_ONLY` が無い。瞳・ハイライト・白目の除外は第 6 段階で足す（今回の対象の中に名前で除く必要のあるものは無かった。瞳・ハイライトは半透明で外れる） |
| グローバルキーワード | `FOG_LINEAR`・`_ADDITIONAL_LIGHTS`・`_LIGHT_LAYERS`・`_ADDITIONAL_LIGHT_SHADOWS`・`_MAIN_LIGHT_SHADOWS_CASCADE`・`_SHADOWS_SOFT`（ほかに `_OUTPUT_DEPTH`・`_CUSTOM_LIGHT_SHADOWS_CASCADE`・`BILLBOARD_FACE_CAMERA_POS`）。URP アセットは追加ライトがピクセル単位、主光源と追加ライトの影あり、ソフトシャドウ、カスケード 4 |
| 主光源 | URP の主光源は `RenderSettings.sun`（夜は `MoonDirectionalLight`、昼は `MainDirectionalLight`。どちらも `renderingLayerMask=1`、`cullingMask` はキャラの layer 6 を含む）。キャラの `renderingLayerMask=9` は light layer 0 を含むので、`GetMainLight()` が当たる。`IndoorDirectionalLight`（light layer 1＝ビット 2）は屋内用。`CharaDirectionalLight` は無効 |
| 輪郭線の機能の設定 | `DrawOpaqueOutline`（不透明の範囲、`AfterRenderingOpaques`）と `DrawTransparentOutline`（半透明の範囲、`BeforeRenderingTransparents`）。どちらも `layerMask=-1`・`passNames=Outline`・`renderingLayerMask=4`。ビット 4 は `DistanceCullingHandler_Outline` が距離に応じて Renderer に付け外しする。プラグインは Renderer の値を変えない。前髪（2999）の線は半透明側の機能が描く |
| 照明のプロパティ | `_IndoorMainLight{Day,Night,Sunrise,Sunset}Color`・`_IndoorAmbientLight{Day,Night,Sunrise,Sunset}Color`（Color）、`_IndoorLightingIntensity`・`_OutdoorLightingIntensity`（ゲームのシェーダーでは Range。宣言は Float でよい）、`_VolumeGIBlend`・`_VolumePairBlend`（Float）、`_VolumeA0`・`_VolumeB0`（3D テクスチャ）、`_VolumeAMatrix0–2`・`_VolumeBMatrix0–2`・`_VolumeAInvSize`・`_VolumeBInvSize`（Vector）。計 22 |
| ゲーム側のシェーダーの控え | `MaterialMgr.m_backupShaders`（`Dictionary<int, Shader>`、キーはマテリアルの番号）。`ChangeShader(番号, Shader)` が初回だけ元のシェーダーを控え、`RestoreShader()` がそれへ戻して消す。`TBodySkin.MaterialMgr` から引く。番号は Renderer の番号と同じ |
| キーワードの持ち主 | MToon の 5 個のうち、ゲームも使うのは `_ALPHATEST_ON` だけ |
| RenderType の上書き | 元には無い。戻すときは `""` |
| URP の版 | 14.0.12（Unity 2022.3.62f2 が固定する版。`unity/Packages/packages-lock.json`）。`ilspycmd -l cisde` の型の一覧をゲームの `Unity.RenderPipelines.Universal.Runtime.dll` と比べ、差はエディター専用の型（`Create*Asset`・`SceneViewDrawMode`・シェーダーの事前の絞り込みの `PrefilteringMode*`）、プレイヤーにだけある XR の型（`XROcclusionMeshPass`）、コンパイラーが作る型だけだった。同じ版とみなす |

### シェーダーのビルドで分かったこと

- URP 14 は Forward+ でなくても `USE_FORWARD_PLUS` を 0 で定義する。`#if defined(USE_FORWARD_PLUS)` は常に真になるので `#if USE_FORWARD_PLUS` で分ける
- 追加ライトのループの中でテクスチャを読む（暗黙の勾配）と、d3d11 が「forced to unroll loop, but unrolling failed」で失敗する。影側・ハイライト・陰影のずらしのテクスチャはループの前に勾配を明示して 1 回だけ読む。`GetMToonLighting_DirectLighting` を追加ライトのループの中から呼ぶと、テクスチャを読まなくても同じ失敗になったので、追加ライトの分は式を書き下した（原因の式までは絞り切れていない）
- Unity はシェーダーにエラーのある版を除いたバンドルを書き出す。成否は `build.log` の `Shader error in` で見る（`tools/build-shaders.ps1` がそうしている）

## 第 2 段階の実機確認（2026-12-01、セーブスロット 0（2026-11-30 21:51）、`SceneWorld`・夜〜明け方）

対象は関谷 渚沙（マテリアル 39）。キャラごとの設定を外した状態で起動し、確認の後に設定を元へ戻した。カメラは一人称の操作（`FPSCamera`・`CameraMain`）を一時的に止めて、キャラの正面へ置いて撮った。

| 確認 | 結果 |
|---|---|
| 読み込み | シェーダーが読め（`IsShaderAvailable`）、ウィンドウのシェーダーなしのラベルが出ない |
| ON で不透明が MToon になる | 不透明 20 個（肌・顔・白目・口・髪・服・下着・靴）が `CRC3D3/MToon10` になった。半透明（瞳・まつ毛・眉・ハイライト・服の一部）とモザイクは元のまま。他のキャラのマテリアル 130 個は 1 つも変わらない |
| 見た目 | MToon の平らな陰影で描かれる。ゲーム本来より明るく青みがかる（キャラ照明・陰影の引き継ぎは第 3・4 段階） |
| 共通タブ | 影色・境界のずらし（影側の色が変わる）、輪郭線（太さ・色・OFF で消える）、リム（色・持ち上げ。ライト色の影響 0 で全体に出る）が効いた |
| 単純な往復 | ON → OFF の後、全マテリアルのシェーダー・キーワード・描画キュー・RenderType・元のシェーダーの全プロパティが基準と一致（差 0） |
| スロットの除外 | `wear` を除外すると服だけ元に戻り、解除で MToon に戻った |
| ゲームがシェーダーを戻す | `MaterialMgr.ChangeShader(0, MyURPOutlineShader)` の後の走査で再変換。OFF で `m_backupShaders[0]` が `MyURPOutlineShader` に補正され、`RestoreShader()` でも MToon に戻らない。全プロパティが基準と一致 |
| ON の間のテクスチャの差し替え | `_MainTex` を差し替えて OFF にしても差し替えたテクスチャのまま |
| 非表示 → 表示 | 非表示の間も控え（20 個）が残り、OFF で基準と一致 |
| 着替え（`SetProp(MPN.wear)`） | 新しい服の不透明が次の走査で MToon になった。2 回着替えても控えは 20 個のまま、MToon のマテリアルの総数も 20 |
| 同じセーブの読み直し | 例外なし。新しいキャラが同じ設定（guid）で MToon になり、旧キャラのマテリアルは残らない（MToon の総数 20） |
| プラグインの破棄（`OnDestroy`） | MToon のマテリアルが 0 になった |
| 変換の失敗 | 最初の配備で 12 個が例外になったとき、警告はマテリアルごとに 1 回だけで、残りは変換され、失敗したものは元のまま |
| ゲームのキャラ照明の束ね直し | 屋外ではキャラのマテリアルはどの `CharacterMaterialSet` の対象でもなかった（MToon 化の前から）。`MarkDirty` で束ね直させても MToon のまま。屋内（`IndoorDirectionalLight` の下）での確認は未確認 |
| 時間の経過 | 06:05〜06:31 の間 ON のまま描かれ続けた |
| 未確認 | 追加ライト（点光源）の当たる場所での見た目（Task 2 で書き下した式）、屋内・別の場所への移動、キャラ一覧のポップアップの幅（マウス操作が要る） |

## 実機で新しく分かったこと

- **`MyURPOutlineShader` は同じプロパティ名（`_SetManualRenderQueue`）を 2 回宣言している。** プロパティを名前で辞書に入れるときは重複を許す
- **影側のテクスチャ（`_ShadowTex`）を持たないマテリアルが多い。** MToon の既定（白）のままだと影側が白一色に光るので、移植元と同じく `_MainTex` を入れる
- **CRC は着替えやセーブの読み直しで、外したマテリアルを破棄しない。** 破棄を待って控えを消す移植元のやり方では控えが増え続け、作り直したキャラの古いマテリアルが MToon のまま残る。走査で見えなくなったら元へ戻して控えから外す
- **一人称の画面では `CameraMain` の `SetTargetPos` などが効かない。** 撮影のために `FPSCamera` と `CameraMain` を一時的に無効にしてカメラの Transform を直接置いた
- ウィンドウの陰影の説明（「ON の間、境界の硬さは追加ライトと影の境界を持たない MO…」）が幅で切れる（第 1 段階で直したラベルとは別）

- **ウィンドウを開くときは `MainWindow.isShowWnd` を true にする必要がある。** MTEUtils の `WindowManagerBase.OnLoad`・`OnPluginEnable` はウィンドウを表示にしない。FieldTweaks は `MainWindow.OnLoad` で、移植元はプラグインの開閉処理で `isShowWnd` を切り替えている。移植直後はこれが抜けていて、`Alt+M` でプラグインの表示フラグだけが立ちウィンドウが出なかった（`Plugin.IsWindowShown` で直した）
- **開閉キーが FieldTweaks と同じ `Alt+M` だと、両方のウィンドウが同時に開く。** 互いの `GameHotkeyGuard` が相手のキーを消すことは無かった
- **ロードの後、カメラの入力（`GameMain.MainCamera.inputEnabled`）が false のままになることがある。** ウィンドウを一度も開いていない起動でも、ロード直後に false だった。どちらのプラグインも自分が止めたカメラを持っていなかったので、ゲーム側の挙動と見ている（原因は未確認）。プラグインは自分が止めたカメラだけを戻すので、この状態を勝手に true へ戻さない
- プラグインの型は `internal` が多いので、`eval_csharp` からはリフレクションか公開のインターフェース（`IMToonMaidHost`）で触る。BepInEx の管理 GameObject を隠しているため、プラグインのインスタンスは `Object.FindObjectOfType` では見つからず、`Resources.FindObjectsOfTypeAll` で取る
- 長いラベルが幅で切れる: シェーダーなしのラベル（「…行いませ」で切れる）と、キャラのコンボのポップアップの「レセプションキャスト」

## 第 3 段階で調べたこと（2026-12-01）

逆アセンブルの結果と逆コンパイルしたソースは `D:\CRC 3D 3\shader-dump\` と `D:\CRC 3D 3\work\Assembly-CSharp\` にあり、リポジトリには入れない。ここには入力の名前と、自分の言葉で書いた式の要約だけを書く。

### シェーダーの取り出し方

- **キャラが使うシェーダーの場所**
  - `MyURP/MyURPShader` と `MyURP/MyURPOutlineShader` は、`CRC 3D 3_Data\data.unity3d` の `Resources/shaders/` にある。実機のインスタンス ID が小さい #642 がこれに当たる。
  - `GameData\assets\system.aba` にも同名のシェーダーがある。ただし変種の削り方が違う別のビルドで、トゥーンランプのコードが無い。
  - 実機では同名のシェーダーが 5 つ読み込まれていて、キャラは #642 と #874684 を使う。
- **取り出しの手順**
  - AssetRipper（1.1.7 と 2025-04 版）の逆アセンブル出力は、このシェーダーの形式（版 983040・65536）を読めずに止まる。
  - そこで `ShaderExportMode=Yaml` で書き出し、`compressedBlob` を LZ4 で自分で展開して DXBC を取り出し、`d3dcompiler_47.dll` の `D3DDisassemble` で逆アセンブルした（スクリプトは `shader-dump\tools\`）。
  - AssetRipper は `--port <n> --launch-browser false` で起動し、HTTP の `/Settings/Update`・`/LoadFile`・`/Export/UnityProject` で操作できる。書き出し先のフォルダは先に作っておく。
- **名前の取り方**
  - 変種のキーワードの番号は、実機の `shader.keywordSpace.keywordNames` の並びと一致する。
  - DXBC には定数バッファのメンバー名が残らない。名前と位置は、YAML の `m_CommonParameters` と、エントリの中の名前付きパラメーターから取った。

### ゲームのシェーダーが実際に読むもの

キャラ用の `MyURPShader`（#642）は、どの変種でも次のプロパティを読まない。

- `_ShadowTex`
- `_LightMap*`・`_AdditiveLightMap*`
- `_EnvMap`・`_EnvAlpha`・`_EnvAdd`
- `_NormalMap`・`_HeightMap`
- `_EmissionMap`・`_EmissionColor`
- `_CutoffTex`
- `_DitherFade`
- `_GradationMap` ほか髪のハイライト一式
- `_BackdropDepthOrder`

これらに対応するキーワード（`_USE_NORMAL_MAP`・`_USE_EMISSION`・`_USE_REFLECTION_MAP`・`_USE_HAIR_HIGHLIGHT`・`USE_CUTOFF`・`_USE_DITHER_FADE`）の変種も無い。

ゲームのコードはこれらを書いている（`CharacterDitherFade` は `_USE_DITHER_FADE` を、`MaterialMgr.FixSkinMaskCutout` は `USE_CUTOFF`・`_CutoffTex` を書く）。それでもキャラの描画には効いていない。実機で `_ShadowTex` を赤に替えても描画は 1 画素も変わらず、`_ShadowRateToon` を黒に替えると変わった。

`#642` で変種に分かれるゲームのキーワードは次の 6 つ。

- `_USE_HARAYURE`
- `USE_NYURIN`
- `_USE_TOON_RAMP_TEX`
- `_ALPHATEST_ON`
- `_USE_LIGHT_MAP_TEX`
- `_RECEIVE_SHADOWS_OFF`

`USE_UV_ROT`・`_USE_DAY_NIGHT_BLEND` はマテリアルに付いているが、シェーダーのキーワードには無い（UV 回転は常に掛かる）。

### 表現ごとの入力と式（UniversalForward）

- **頂点**
  - UV は `uv0` を中心 0.5 で `_UVRotAngle`（ラジアン）だけ回し、`_MainTex_ST` を掛け、`frac(_Time.y * _UVScrollSpeed.xy) * _UVScrollEnable` を足す。
  - 乳輪の UV は `uv1 * _NyurinTex_ST`、乳首の UV は `uv2` をそのまま使う。
- **腹の揺れ（`_USE_HARAYURE`）**
  - `_HarayureTex` を `uv0`（ST を掛ける前）で引き、r（位置の変位）と b（波の重み）を使う。
  - ワールド座標に `_VtxOffset.xyz * r` と `_VtxWave.xyz * b * k` を足す。
  - `k` は「`uv0 - _HaraCenterUV.xy` を正規化したもの」と「`_VtxOffsetUV.xyz` を正規化した後の xy」の内積で、0 未満は 0 にする。
- **色**
  - 基本は `_MainTex * _Color`。
  - `USE_NYURIN` なら、乳輪のテクスチャを `a * _NyurinAlpha` で、続けて乳首を `a * _ChikubiAlpha` で重ねる。
  - DBuffer のデカールを色と法線に混ぜる。
- **リム**
  - `min(pow(1 - saturate(N·V) + _RimShift, _RimPower), 1) * _RimColor * _RimMaskMap.r` を、照明の前に色へ足す。
- **環境光**（次の 3 つを足し合わせる）
  1. 球面調和（L0〜L2）を法線で引き、リニアから sRGB に直し、0 未満を切り、`_OutdoorLightingIntensity` を掛けたもの。
  2. `_VolumeGIBlend > 0` のときのボリュームの光:
     - ワールド座標を `_VolumeAMatrix0..2` で変換し、`* _VolumeAInvSize + 0.5` の位置で `_VolumeA0`（3D テクスチャ）を引く。
     - `_VolumePairBlend` で `_VolumeB0` と混ぜる。
     - `_BackgroundLightIntensity * _VolumeGIBlend` を掛ける。
  3. 屋内の環境色:
     - `_IndoorAmbientLight{Day,Night,Sunrise,Sunset}Color` を時間帯の重み `_BlendWeight*` で足し合わせる。夜の重みは Night と Midnight の和。
     - `_IndoorLightingIntensity * _BackgroundLightIntensity` を掛ける。
- **主光源の色**
  - 屋内の主光源色は、`_IndoorMainLight*Color` を重みで足し合わせ、重みの和で割ったもの。
  - これと `_MainLightColor` を `saturate(_OutdoorLightingIntensity)` で混ぜる。
  - 屋内（`saturate(_IndoorLightingIntensity)`）のときは、環境光と主光源の和の最大成分が 1 を超えないよう、両方を縮める。
- **主光源の向き**
  - `_MainLightPosition` と `_IndoorLightDirection.xyz` を、`(1 - 屋外) * 屋内 * _IndoorLightDirection.w` で混ぜる。
- **陰影**
  - N·L の拡散は無い。陰影はシャドウマップだけで付く。
  - 影の値は次の順に処理する。
    1. 距離でフェードする。
    2. 屋内では 1（影なし）へ寄せる。
    3. `1 - (1 - 影) * 0.5` にする。
    4. `lerp(_ShadowColor, 1, 3 の値)` を主光源の色に掛ける。
  - `_USE_TOON_RAMP_TEX` のときは、ハーフランバート `N·L * 0.495 + 0.5` の位置で `_ShadowRateToon.r` を引き、`lerp(1, ランプ, _ShadowToonBlend)` を色に掛ける（第 4 段階の範囲）。
- **ハイライト**
  - `_HiTex.rgb * _HiTex.a * _HiRate * pow(saturate(N·H), exp2(_HiPow * 10 + 1))` に主光源の色を掛けて、色に足す。
  - H は、上の主光源の向きと視線の中間。
- **追加ライト**
  - N·L は使わない。
  - ライトごとに `色 * ライトの色 * 距離と角度の減衰` を求め、次の 2 つの差を掛けて足す。
    - `_AdditionalLightCustomParametersTestLightIntensity[i]`
    - 影の分 `(1 - 影) * 0.5 * _AdditionalLightCustomParametersTestShadowIntensity[i]`
  - ライトごとの値は、`LightCustomParameterRendererFeature` がグローバルの配列に書く。
- **合成**
  - `主光源の項 + 追加ライトの項 + 環境光 * 色`。
  - 最後に屋内の独自の影を掛ける。
    - 使う値: `_CustomMultiShadowTex`、`_CustomShadowTransforms[0]`、`_CustomLightShadowParams`。
    - `_CustomShadowActive * saturate(_IndoorLightingIntensity)` の分だけ、`lerp(_ShadowColor, 1, 影)` を掛ける。
  - アルファは `_MainTex.a * _Color.a`。
- **カメラとの間の切り抜き（OcclusionCut）**
  - 条件: `_OcclusionCutEnable` が立ち、`renderingLayerMask` にビット 8 が無いこと。
  - カメラと注視点を結ぶ筒の中の画素を、4×4 のディザで捨てる（`_OcclusionCutStartWS`・`EndWS`・`Radius`・`Fade`・`FootY`）。
  - これがゲームの「ディザのフェード」の実体で、`_DitherFade` は使われていない。
- **顔の重ね描き**
  - 対象: `_UseFaceOverdraw`・`_FaceOverdrawCompositeEnabled`・`_FaceOverdrawSystemActive` が立ち、`_FaceOverdrawID` が 0 でない髪。
  - 次のテクスチャを読み、目と眉を髪の上に合成する。
    - `_FaceOverdrawTex`・`IDMap`・`DepthTex`・`MaskTex`
    - `_HairOwnerTexture`・`_HairDepthTexture`・`_FaceCoreOwnerTexture`・`_FaceCoreDepthTexture`
  - 合成の調整値: `_FaceOverdrawEye/BrowReveal*`・`Bounds*`・`_OwnerNoneEps`・`_OwnerSameEps`・`_HairEyeDepthBias*`。
  - Forward の先頭では、`_HeadDomWorldToLocal`・`_HeadDomOwnerEnc` で、自分の頭の楕円体に入る画素かを判定する。

### 表現×パス

| 表現 | UniversalForward | Outline（輪郭線のシェーダー） | HairOwnerMask | ShadowCaster | DepthOnly | DepthNormals |
|---|---|---|---|---|---|---|
| 腹の揺れ | 掛かる | 掛かる | 掛かる | 掛かる | 掛かる | 掛かる |
| OcclusionCut のディザ | 掛かる | 掛かる | 掛からない | 掛からない | 掛かる | 掛かる |
| アルファの切り抜き（`_ALPHATEST_ON`・`_Cutoff`） | 変種で掛かる | 変種で掛かる | 掛かる（`_MainTex.a * _Color.a < _OwnerCoverageCutoff` で捨てる） | 変種で掛かる | 変種で掛かる | 変種で掛かる |
| UV 回転・スクロール | 掛かる | スクロールだけ | `_MainTex` の切り抜きだけ | — | — | — |
| キャラ照明 | 掛かる | 掛かる（屋内の色・ボリューム・`_ShadowToonBlend`） | — | — | — | — |

- **ShadowCaster**
  - 次の 2 つを両方満たすとき、画素を捨てる。
    - 「`renderingLayerMask` のビット 2（屋内のボリューム）が立つ」または「`saturate(_IndoorLightingIntensity) > 0.5`」
    - `_CustomShadowCasterPass < 0.5`
  - つまり屋内のキャラは URP の影を落とさず、屋内の独自の影を描くときだけ落とす。
- **HairOwnerMask**（`LightMode` = `HairOwnerMask`）
  - 2 つの出力に、`_FaceOverdrawID` とリニアの深度を書く。
  - 描く対象:
    - `_HairOwnerMaskFaceCoreOnly` のときは、`_FaceOverdrawOccluder` が立つものだけ。
    - そうでなければ、`_UseFaceOverdraw` か `_FaceOverdrawOccluder` が立つもの。
  - `_FaceOverdrawID` が `_OwnerNoneEps` 未満なら捨てる。
  - 描くのは `HairOwnerMaskRenderFeature`。メインカメラだけ、全レイヤー、1/4 解像度で、出力は R8 と R16F。

### 法線マップの経路

ゲームのキャラ用シェーダーは法線マップを読まない（接線は頂点の入力にあるが使われない）。Task 4 の「接線を常に持たせる」変更は要らない。

### 表現を動かすゲームの処理

- **キャラ照明とボリューム**
  - `CharacterLightingMaterialWriter`（`CharacterLightingReceiver.LateUpdate` から呼ばれる）と `CharacterBakeryVolumeReceiver`（毎 `LateUpdate`）が、`_OutdoorLightingIntensity` を持つマテリアルに屋内の色・強さ・ボリュームを書く。
  - 実行時に作られたマテリアルには直接書く。アセットのマテリアルには `new Material(元)` で複製を作って差し替え、名前に「 (CharacterLighting)」を付ける。
  - 複製は今のマテリアルから作るので、MToon のマテリアルからは MToon の複製ができる。
  - 複製は `Release` で元へ戻して破棄される。シェーダーの名前は見ない。
- **`renderingLayerMask`**: 屋内では bit 2（Inside Volume）が立つ。`CharacterOcclusionCutExcluder` は bit 8 を立てる。
- **`Harayure`**（`TBody.LateUpdate`）
  - 体のマテリアルに `_USE_HARAYURE` と `_VtxOffset`・`_VtxWave`・`_VtxOffsetUV`・`_HaraCenterUV` を書く。
  - `UnInit` で、そのマテリアル（複製ではなく共有のもの）を破棄する。
- **`FaceOverdrawController`**（`TBody.Update`）
  - グローバルの `_HeadDom*`・`_FaceOverdrawSystemActive` を毎フレーム書く。
  - 髪（`_UseFaceOverdraw` を持つもの、または名前に hairf を含むもの）と頭のマテリアルに、重ね描きのプロパティと `_SrcBlend`=1・`_DstBlend`=0・`_ZWrite`=1 を書く。
  - 他キャラと共有しているマテリアルだけ `new Material(今のマテリアル)` で複製し、破棄はしない。
- **`OverdrawFace`/`OverdrawFaceLayer`**
  - 自前の `Unlit/OverdrawFace*` のマテリアルで `DrawRenderer` するので、キャラのマテリアルのパスは描かない。
  - キャラのマテリアルからは `mainTexture`・`_ShadowTex`・`_CutoffTex`・`_Cutoff`・`_Color`・`_HiTex`・`_HiRate`・`_ALPHATEST_ON` を読む。
- **`CharacterDitherFade`**: `Awake` のときに `_DitherFade` を持つマテリアルを集め、`_USE_DITHER_FADE` と `_DitherFade` を書く（シェーダーはどちらも使わない）。
- **`MaterialMgr`**
  - 頭のマテリアルに `USE_UV_ROT` と `_UVRotAngle` を、体に `USE_CUTOFF` と `_CutoffTex` を書く。
  - `ChangeMaterial`（.mate の読み直し）は、シェーダー名が DefMaterial と違うと、そのシェーダーへ戻す。
  - プレイヤーのシルエットは、シルエットのシェーダーが持つプロパティを今のシェーダーが全部持つときだけ、シルエットに替える。MToon では替わらないので、第 7 段階までに扱いを決める。
- **グローバルを書く処理**

| 処理 | 書くもの |
|---|---|
| `DayNightCycle.UpdateParameters`（毎 `Update`） | `_BlendWeight*`・`_BackgroundLightIntensity` |
| `DirectionalLightCustomShadowRendererFeature` | `_IndoorLightDirection`・`_CustomShadowActive`・`_CustomShadowCasterPass` |
| `CameraOcclusionCut` | `_OcclusionCut*` |
| `HairOwnerMaskRenderFeature` | `_HairOwnerMaskEnabled`・`_HairOwnerMaskFaceCoreOnly` |

### 複製の対応

| 経路 | ON の間に入るか | 複製のシェーダー | 戻す責任 |
|---|---|---|---|
| `CharacterMaterialSet`（照明・ボリューム） | 入る（アセットのマテリアルを ON にしたとき） | 今のマテリアル（MToon）から | ゲームが `Release` で元へ戻して破棄する |
| `FaceOverdrawController`（共有の髪） | 入る | 今のマテリアルから | ゲームは破棄しない |
| `OverdrawFace` | 入らない（自前の Unlit） | — | — |
| `MaterialConverterURP` | 入らない（.mate の読み込みのときだけ、名前に `CM3D2` を含むシェーダーだけ） | — | — |

MToon から作られた複製は、プラグインの控えに無い MToon のマテリアルになる。これは OFF にしても戻らない。

対応は Task 5 で足す。控えの無い MToon のマテリアルをキャラのレンダラーで見つけたら、同じレンダラーの同じスロットの前の控えから、元のシェーダー・キーワード・書いた値を引き継ぐ。複製の元は、ゲームが差し替える前のそのスロットのマテリアルなので、前の控えが使える。

### キーワードの一覧（段階の対応表）

| キーワード | 扱い |
|---|---|
| `_USE_HARAYURE`、`USE_NYURIN` | 第 3 段階で受け取る |
| `_ALPHATEST_ON` | 第 2 段階で受け取り済み（プラグインも付ける） |
| `_USE_TOON_RAMP_TEX` | 第 4 段階で受け取る |
| `_USE_LIGHT_MAP_TEX`、`_RECEIVE_SHADOWS_OFF` | キャラでは使われていない（背景のマテリアルのもの）。知っているものとして警告しない |
| `_USE_NORMAL_MAP`、`_USE_EMISSION`、`_USE_REFLECTION_MAP`、`_USE_HAIR_HIGHLIGHT`、`USE_CUTOFF`、`_USE_DITHER_FADE`、`USE_UV_ROT`、`_USE_DAY_NIGHT_BLEND` | ゲームのシェーダーが何もしない。知っているものとして警告しない |
| `_BACKDROP_DEPTH_PIN` | 背景用。キャラでは警告しない |
| `_SURFACE_TYPE_TRANSPARENT`、`_EMISSION`、`_NORMALMAP` | URP の Lit のもの。キャラの対象（ゲームのシェーダー）には付かない |

### 両面の持ち方

ゲームの `_Cull` は `UnityEngine.Rendering.CullMode` の値で、0=両面、1=表を捨てる、2=裏を捨てる。実機のゲームのシェーダーのマテリアル 3050 個はすべて 2 で、0・1・範囲外は無かった。キャラ用のコードは `_Cull` を書かない（.mate の値だけ）。

### モザイク・ポストエフェクト・ブルーム

- **モザイク**: 別のシェーダー（`MyURP/MyURPMosaicShader`）の別のレンダラーで描かれ、キャラのマテリアルとは関係しない。
- **ポストエフェクト**（`PostEffectHub` ほか）: 画面全体に掛かり、キャラを選ぶマスクは見つからなかった（輪郭線の色を拾う `OutlineColorEffect` は無効）。第 3 段階 Task 6 で画面で確かめる。

### キャラ照明の実機確認（Task 2、2026-12-01、セーブスロット 0）

**確かめ方**

- 同じキャラ・同じカメラで ON と OFF を切り替え、`Camera.Render` で 640×360 の画像を撮り、範囲の平均色で比べた。
- 照明だけを比べるため、両方のマテリアルの `_MainTex` を白、`_Color` を同じ灰色にそろえて撮った。
- アニメーションは止めた。`Time.timeScale = 0` だと、ロード直後のキャラが描かれなくなるので使わない。

**結果**

| 条件 | 結果 |
|---|---|
| 屋外・夜（篠原 鳴海、月に照らされた側） | 色をそろえた値は ON と OFF で一致した（0.322 / 0.365 / 0.490、白では 0.765 / 0.843 / 1.000） |
| 屋内・ボリュームの中（関谷 渚沙、コンビニ） | 色をそろえた値は ON 0.492 に対して OFF 0.415。ゲーム側の `_ShadowColor` を白にすると OFF は 0.488 になり、ON とほぼ一致した |

屋内の差はゲームの影（屋内の独自の影 `_CustomMultiShadowTex` と、影の中を `_ShadowColor` で半分暗くする処理）の分で、照明の色・ボリューム・明るさの頭打ちは合っている。

**ゲームと違う扱いにした点: 球面調和の sRGB 変換**

- SRP Batcher で描く MToon には、球面調和がガンマ空間の値で届く（夜の屋外で 0.243）。
- ゲームのシェーダーには線形の値（0.048。`LightProbes.GetInterpolatedProbe` と同じ）が届き、ゲームはそれを自分で sRGB に直している。
- そのため MToon では変換を掛けない。掛けると環境光が約 2.2 倍になった。

**MToon 側に残る差（第 4 段階で扱う）**

- 自分の影の中で、ゲームは主光源の項を `lerp(_ShadowColor, 1, 0.5)` 倍にするが、MToon はそうしない。
- 夜の屋外の正面（月の反対側）では、ON が OFF より 2 割ほど明るい。

**未確認（Task 6 でまとめて見る）**

- 昼・夕の時間帯と、時間帯の移り変わりの途中
- 屋内外の境目と、ボリュームの切り替わり
- 追加ライト（点光源）

### 実機の値（屋内、セーブスロット 0）

| 状態 | `_OutdoorLightingIntensity` | `_IndoorLightingIntensity` | `_VolumeGIBlend` | `renderingLayerMask` | ほか |
|---|---|---|---|---|---|
| 屋外のキャラ | 1 | 0 | 0 | 9 または 13 | — |
| 屋内のキャラ（ボリュームの中） | 0 | 1 | 1 | 11 | `_VolumeA0` あり。マテリアルの名前に「 (CharacterLighting)」が付く複製 |

グローバル（夜明け前）:

- 時間帯の重みは `_BlendWeightNight`=1 で、ほかは 0
- `_BackgroundLightIntensity`=1
- `_CustomShadowActive`=1
- `_IndoorLightDirection`=(0.30, 0.94, 0.17, 1)
- `_FaceOverdrawSystemActive`=0
- `_HairOwnerMaskEnabled`=0

### 前髪越しの目と眉の実機確認（Task 3、2026-12-01、セーブスロット 0）

- 顔の重ね描きは、キャラごとの目と眉の透かし（`FaceOverdrawController.SetReveal(目右, 目左, 眉右, 眉左)`、0〜100）が 0 より大きく、カメラが頭に近い（7.5 m 以内・頭が画面の高さの 4.5 % 以上）ときだけ働く。このセーブでは全員 0 なので、確かめるときは実行中だけ `SetReveal(100,100,100,100)` にして、終わったら 0 に戻す
- 関谷 渚沙の正面 0.5 m で、髪のマテリアルの `_FaceOverdrawCompositeEnabled` を 1 と 0 で切り替えて 640×360 に描き比べると、変わる画素はゲーム本来 321、MToon 345（同じ前髪の範囲）
- `_HairOwnerMaskEnabled` はこの場面で 0 のままで、`HairOwnerMask` パスとほかのキャラに隠れる目を捨てる処理は働かない。複数のキャラの顔が重なる場面は Task 6 で見る

### 表面と頂点の表現の実機確認（Task 4 の前半、2026-12-01、セーブスロット 0）

腹の揺れの式は逆アセンブルで確かめ直した。揺れの重みは `_HarayureTex` の r ではなく **b** を使う（r は `_VtxOffset` 用）。式は `位置 += _VtxOffset * r + _VtxWave * b * max(dot(normalize(uv0 - _HaraCenterUV.xy), normalize(_VtxOffsetUV.xyz).xy), 0)` で、uv0 は ST を掛ける前の UV。

関谷 渚沙の体（`crc_skin`、`_USE_HARAYURE`・`USE_NYURIN` 付き）で、値を同じフレームの中で書き替え、640×360 に描いて変わる画素を数えた。

| 確かめたもの | ゲーム本来 | MToon |
|---|---|---|
| 乳輪のテクスチャを赤一色に替える（乳首も同じ） | 48059 | 49950 |
| `_VtxOffset` = (0.05, 0, 0) | 5409 | 4783 |
| `_VtxWave` = (0.3, 0, 0)、`_VtxOffsetUV` = (0,1) / (0,-1) / (1,0) | 3330 / 19054 / 19798 | 1679 / 16680 / 16477 |
| `_UVRotAngle` = 1 | 42853 | 43459 |
| `_UVScrollSpeed.x` = 1000.37、`_UVScrollEnable` = 1 | 43641 | 35027（時刻で変わる） |

- 揺れの差（2000〜3000 画素）は、ゲームの肌の輪郭線のパスも動く分。向きによる増え方は同じ
- 肌は服の下の部分がメッシュごと切り抜かれていて、乳輪の位置は見えない。テクスチャを一色にして式の経路だけ確かめた
- 目元（`_UVRotAngle` を持つのはまぶた）は目を開けている間は見えないので、体の肌で確かめた
- 髪のハイライトは、この場面（主光源 (0.07, 0.08, 0.10)）ではゲームでも `_HiRate` を 20 にしても 1 画素も変わらなかった。昼の屋外で Task 6 に見る

### 切り抜き・屋内の影の実機確認（Task 4 の後半、2026-12-01、セーブスロット 0、屋内）

- `_OcclusionCutEnable` などは、`CameraOcclusionCut` が `beginCameraRendering` で毎回書く。確かめるときはその MonoBehaviour を止めてから書く
- `_CustomShadowActive`・`_CustomShadowCasterPass` も描画の中でゲームが書き直すので、グローバルを書き替えても効かない。屋内の独自の影は、マテリアルの `_ShadowColor` を白にして消える量で比べた（屋内では URP の主光源の影は 1 に寄せられ、`_ShadowColor` は独自の影にだけ効く）
- キャラのレンダラーの `renderingLayerMask` は 11（1・2・8）。8 は切り抜きから外す印なので、切り抜きを確かめるときは 8 を外す
- `_CUSTOM_LIGHT_SHADOWS_CASCADE` はグローバルで有効、`_CustomShadowCascadeCount`=4、`_CustomLightShadowParams`=(0.20, 3, 0, -10.26)（品質 3 の柔らかい影）

関谷 渚沙の全身（2.2 m）を 640×360 に描き、変わる画素を数えた。

| 確かめたもの | ゲーム本来 | MToon |
|---|---|---|
| MToon にした 21 個のマテリアルの `_ShadowColor` を白にする（画素数 / 差の合計） | 11691 / 2380 | 11683 / 2387 |
| カメラからキャラの奥へ切り抜きを掛ける（Radius (0, 0.6, 1)、Fade (0.2, 0.1, 0.1)）。顔などゲームのシェーダーのままの部分を含む | 24693 | 24961 |

ShadowCaster の破棄は、ゲームが描画の中で `_CustomShadowCasterPass` を書くため、この方法では切り分けられなかった。式は逆アセンブルどおりに書いた。

## 第 3 段階の実機確認（Task 6、2026-12-01、セーブスロット 0（2026-11-30 21:51）、屋内の店、最終の DLL）

| 確かめたこと | 結果 |
|---|---|
| ON にしていないキャラのマテリアル（レンダラーと マテリアルのインスタンス ID・シェーダー名・キーワード）。1 人 ON（関谷 渚沙） | 326 個のうち変わったもの 0 |
| 同上。2 人 ON（関谷 渚沙・内海 苺） | 285 個のうち変わったもの 0 |
| ON → OFF の後の描画（`Time.timeScale`=0 で止め、フレーム間の揺れが 0 になってから比べた） | 差 0 画素。全キャラのマテリアルも 372 個すべて ON の前と同じ |
| ON の間にゲームがキーワードを付けた場合（`_USE_DITHER_FADE`・未知の `_USE_TEST_UNKNOWN` を手で付けた）→ OFF | 2 つとも残り、MToon のキーワード（`_MTOON_OUTLINE_WORLD`）だけが外れた。シェーダーはゲームのものへ戻った |
| 受け取れないキーワードの警告 | `_USE_TEST_UNKNOWN` だけを 1 回警告した。`_USE_DITHER_FADE`・`_USE_TOON_RAMP_TEX` は警告しない |
| ON の間にゲームが MToon のマテリアルを複製して差し替えた場合（`new Material(今のマテリアル)` で体のスロットを手で差し替えた） | 複製は前の控えを引き継ぎ（警告なし、変換数 20 のまま）、元のマテリアルはゲームのシェーダーへ戻った。OFF で複製もゲームのシェーダーへ戻り、キーワードは元と同じ |
| 時間帯によるキャラ照明（屋外の強さを手で 1、屋内を 0 にして、体の画素の平均色を比べた） | 下の表 |
| 昼の髪のハイライト（同じく屋外にして、`_HiRate` を 0 にしたときに変わる量） | ゲーム 1785 画素 / 差の合計 158、MToon 1238 / 129 |

時間帯ごとの体の画素の平均色（RGB）:

| 時刻 | ゲーム本来 | MToon |
|---|---|---|
| 6:20（日の出と夜） | 0.893, 0.794, 0.860 | 0.903, 0.807, 0.868 |
| 12:00（昼） | 0.923, 0.819, 0.862 | 0.934, 0.835, 0.870 |
| 18:30 | 0.885, 0.788, 0.858 | 0.901, 0.808, 0.869 |
| 0:30 | 0.889, 0.793, 0.862 | 0.902, 0.808, 0.870 |

- 時間帯による明るさの動きは同じ向きで、昼に上がる量もほぼ同じ（R +0.031 / +0.031、G +0.025 / +0.029）。MToon がわずかに明るいのは陰の付け方の違いで、第 4 段階で合わせる
- 屋内の店では、時間帯を変えてもキャラの色は 1 画素も変わらなかった（屋内の照明の色が時間帯で同じ）
- `DayNightCycle` は `isSynchroWithGameTime` を false にしてから `nowTime`（時、float）を書き、`RefreshParametersImmediate()` を呼ぶと時間帯を変えられる
- フレーム時間は垂直同期で 16.7 ms に張りついていて、ON の人数による違いは見えなかった
- 未確認のまま残したもの（場面を作れなかった）: 追加ライト（点光源）の当たる場所、他キャラの顔が重なる場面の前髪越しの目（`_HairOwnerMaskEnabled` が 0 のまま）、屋内で URP の影が二重に落ちないか、モザイク・ブルーム・ポストエフェクトの対象、`MaterialMgr.ChangeShader` の後の両面（実機の `_Cull` はすべて 2）、ディザのフェードの実際の動き（ゲームのシェーダーは `_USE_DITHER_FADE` を使わない）、キャラ一覧のポップアップの幅（マウス操作が要る）


## 第 4 段階で調べたこと（2026-12-01）

逆アセンブルの読み解きは `D:\CRC 3D 3\shader-dump\appearance-algo.md`（リポジトリの外）。ここには自分で書き起こした式の要約だけを書く。

### 1. 陰影の入力

| 名前 | 型・既定値 | 読み方 |
|---|---|---|
| `_ShadowColor` | Color (0.5, 0.5, 0.5, 1) | `.rgb` だけ |
| `_ShadowRateToon` | 2D、white、専用のサンプラー | Forward では `_USE_TOON_RAMP_TEX` のときだけ、UV (`N·L × 0.495 + 0.5`, 0.5) で `.r` |
| `_ShadowToonBlend` | Range、0.35 | ランプの混ぜ具合 |

### 2. 陰影の式と掛ける順（Forward）

- N はピクセルごとに正規化した頂点法線、L は屋内の向きと混ぜた主光源の向き（第 3 段階の「主光源の向き」）。N·L による拡散は無い
- 主光源の影: 影マップ → 強さ → 範囲外で 1 → 距離の 2 乗のフェード → 屋内で 1 へ寄せる → `sh = 1 - (1 - s) * 0.5` → `tint = lerp(_ShadowColor.rgb, 1, sh)`（全影で `(_ShadowColor + 1) / 2`）
- ランプ: `ramp = lerp(1, _ShadowRateToon(u, 0.5).r, _ShadowToonBlend)`。`u = dot(L, N) * 0.495 + 0.5`（saturate しない）。キーワードが無ければ 1
- 主光源の項: `(albedo * ramp + spec * mainCol) * tint * mainCol`。albedo はリムを足した後の色。ランプはハイライトに掛からず、ハイライトには `mainCol` が 2 回掛かる
- 追加ライト: ランプ・`_ShadowColor`・N·L は掛からない。減衰は URP の `1/d²` ではなく、`t = saturate(distSq * _AdditionalLightsAttenuation.x)`、`min((1 - t) * 2.85, 1) / (1 + 25t)` にスポットの減衰の 2 乗を掛けたもの
- 合成: `mainTerm + 追加ライト + ambient * albedo`。その後に屋内の独自の影、フォグ

### 3. リム

- `mask = _RimMaskMap.r`（`_MainTex` と同じ UV・同じサンプラー）
- `rim = min(pow(abs(1 - saturate(N·V) + _RimShift), _RimPower), 1)`、`albedo.rgb += rim * _RimColor.rgb * mask`
- 照明の前に下地の色へ足すので、主光源・影・ランプ・環境光・追加ライトがすべて掛かる。影の中では暗くなる

### 4. 輪郭線の太さ（輪郭線のシェーダーの `Outline` パス）

- 押し出す法線: `_UseOutlineNormalUV > 0.5` なら、uv8（TEXCOORD7）の接線空間のなめらかな法線を物体空間へ直したもの（元の法線の長さを引き継ぐ）。そうでなければ NORMAL
- 法線をビュー空間へ逆転置で移し（正規化しない）、射影行列の xy 行を掛けたものを、クリップ空間の xy に足す。`clip.w` は掛けない
- 太さ: `_OutlineWidth * _OutlineWidthSampler.r`（uv0 そのまま、LOD 0。名前は Sampler だがテクスチャ）に、距離の係数 `clamp(深度 - near, 0, 0.7)` を掛ける
- そのため、深度がおよそ 0.7 m より遠いとワールド空間でほぼ一定の太さ、近いと画面上で一定の太さ（頭打ちの距離は 0.7 m で固定）。画角は射影行列で入る
- MToon の `_OutlineWidthTex`（`.g`）とは名前もチャンネルも違う

### 5. 輪郭線の色

- `_OutlineColor` というプロパティはゲームのシェーダーに無い。`_USE_OUTLINE_COLOR_ONLY` の変種もビルドに無い（キーワードが付いても効かない）
- 色は `_OutlineTex` そのもの（`_Color` は使わない）に、環境光と `mainCol * ランプ.rgb * saturate(2 * s)` を掛ける。ここのランプはキーワードに関係なく常に UV (u, u) で `.rgb` を読む。`_ShadowColor` と屋内の独自の影は無い。追加ライトは `2 * 影 * 減衰` を掛ける

### 6. 実機の値

- ゲームのシェーダーの既定: _ShadowColor (0.5,0.5,0.5,1)、_ShadowRateToon white、_ShadowToonBlend 0.35、_RimMaskMap white、_RimColor (0,0,0,0)、_RimPower 3、_RimShift 0、_OutlineWidth 0.0016、_OutlineColor (0,0,0,1)、_OutlineTex white、_OutlineWidthSampler white、_UseOutlineNormalUV 0
- トゥーンランプ: _USE_TOON_RAMP_TEX あり＋_ShadowRateToon あり 205 個（_ShadowToonBlend 0.10 が 180、0.35 が 24、0.00 が 1）、なし 8 個（テクスチャも無い）
- _ShadowColor: 黒 54、0.5 灰 61、0.24 灰 33、(0.46,0.10,0.04) 25（肌）、(0.78,0.25,0.00) 5、0.06〜0.21 の灰 35
- リム: _RimColor が 0 でないもの 212 個。_RimPower 3〜30（多くは 12〜25）、_RimShift 0〜0.21。_RimMaskMap が入っているのは 25 個だけ（ほかは既定の白）
- 輪郭線（輪郭線のシェーダー 74 個）: _OutlineWidth はすべて 0.0016、_OutlineWidthSampler はすべて入っている、_UseOutlineNormalUV=1 が 1 個、_USE_OUTLINE_COLOR_ONLY は 0 個

### 7. サンプラー

- `_RimMaskMap` は `_MainTex` のサンプラーを共用する（ゲームも同じ）。MToon でも `sampler_MainTex` を使う
- `_OutlineWidthSampler` は頂点のステージだけで読むので、フラグメントの 16 個の上限には入らない
- ゲームの最も多い変種のフラグメントのサンプラーは、キャラのシェーダーの Forward が 11、輪郭線のシェーダーの Forward が 12、Outline が 9

### 8. MToon がゲームよりわずかに明るい原因の見当

ゲームが掛けていて、今の MToon（「ゲームの陰影」OFF の経路）が掛けていないもの:
- ランプ（下地の色に掛かる）
- 影の色の半分の濃さ（全影で `(_ShadowColor + 1) / 2`）
- 追加ライトの独自の減衰（URP の `1/d²` よりずっと暗い）
- ハイライトに主光源の色が 2 回掛かる
- リム・輪郭線に照明が掛かる

逆に、ゲームは主光源に N·L を掛けないので、MToon の陰影で裏側を暗くするとゲームより暗くなる。

ゲームは球面調和を `LinearToSRGB` で持ち上げているが、MToon では掛けない（第 3 段階の判断。SRP Batcher で描く MToon にはガンマ空間の値で届くことを実機で確かめた）。

### Task 2 の実機確認（「ゲームの陰影」ON の経路、2026-12-01、セーブスロット 0、関谷 渚沙、カメラ固定・時間停止）

比べたのは、キャラの画素（キャラを隠したときに変わる画素）の中で、ゲーム本来との差が 0.02 以内の画素の割合（色の差は RGB の差の絶対値の平均）。

| 条件 | OFF の経路 | ON の経路 |
|---|---|---|
| 屋内 | 96.5% | 96.7% |
| 屋外（マテリアルの `_IndoorLightingIntensity`=0・`_OutdoorLightingIntensity`=1 で模した） | 73.8%（差の平均 0.0166） | 97.0%（差の平均 0.0074） |
| 屋外・`_ShadowToonBlend`=1 | — | 97.0%（差の平均 0.0078） |
| 屋外・`_USE_TOON_RAMP_TEX` を外す | — | 97.0% |

点光源を一時的に足して確かめた（屋内、カメラは上と別、キャラの画素 69586）。同じ eval の中で撮って比べた結果は次のとおり。光の無い状態で 97.9% が一致した。点光源で増える明るさの平均は、ゲームが 0.0618、ON の経路が 0.0592。増え方の差の平均は 0.0029。

ON の経路の輪郭線には追加ライトを足していない（MToon の Outline パスに追加ライトのループが無い）。

## 第 4 段階の実機確認（Task 5、2026-12-01、セーブスロット 0（2026-11-30 21:51）、屋内の店、最終の DLL）

条件は次のとおり。

- キャラ: 関谷 渚沙。正面から撮った
- 止め方: `Time.timeScale`=0 と Animator の速さ 0 で、揺れと時間を止めた
- 描き方: `Camera.Render` で 640×360 に描いた
- 比べる範囲: キャラを隠すと変わる画素
- 値: ゲーム本来との色の差が 0.02 以内の画素の割合と、差の平均
- 輪郭線の画素: 輪郭線のパスを止めると 0.03 より変わる画素の数
- ゲーム本来の画像: OFF にしたフレームより後のフレームで撮った（下の注意）

| カメラ | 「ゲームの陰影」ON | 同 OFF（`デフォルト.xml` を当てた後） | キャラの画素（ゲーム / ON） | 輪郭線の画素（ゲーム / ON） |
|---|---|---|---|---|
| 0.5 m・画角 35° | 99.6%（0.0008） | 32.9%（0.1343） | 133580 / 133580 | 6837 / 6333 |
| 1.6 m・画角 35° | 99.2%（0.0018） | 66.0%（0.0563） | 66933 / 66980 | 2907 / 2300 |
| 3 m・画角 35° | 99.4%（0.0015） | 77.1%（0.0365） | 33939 / 33942 | 622 / 367 |
| 3 m・画角 12° | 99.5%（0.0013） | 68.6%（0.0572） | 108213 / 108213 | 5965 / 5495 |
| 1.6 m・画角 60° | 99.5%（0.0014） | 74.5%（0.0386） | 36667 / 36669 | 833 / 663 |

- **輪郭線の太さ:** 輪郭線を含むキャラの画素の数は、全部のカメラでゲームとの差が ±0.1% 以内だった。外側の線の太さはゲームとそろっている。輪郭線の画素が ON で少ないのは、内側の線の色がゲームの線に近く、0.03 の閾値を超えないため（色の差の平均はどれも 0.002 以下）
- **10 m:** 店の中では壁にさえぎられて撮れなかった
- **「ゲームの太さ」OFF:** MToon の幅（0.0008）に切り替わり、1.6 m の輪郭線の画素は 1141 に減った
- **倍率:** 2 で `_CrcOutlineWidth` が 0.0016 から 0.0032 になり、1 に戻すと 0.0016 に戻った
- **繰り返し当てる:** 設定を 3 回当て直しても、全マテリアルの `_CrcOutlineGameWidth` と `_CrcOutlineWidth` は変わらなかった
- **`デフォルト.xml`:** 当てても線は消えなかった（「ゲームの太さ」は既定の ON・倍率 1 で読まれた）
- **リム:** マスクのあるマテリアル（顔の肌の `crc_face001_skin_rimmask`）を含め、0.5 m の顔の寄りで 99.6% 一致した
- **OFF で戻るか:**
  - 全キャラを ON にしてから OFF にすると、画素の差は 0 だった
  - 全キャラのマテリアル（シェーダー・キーワード・描画順・全プロパティの値）も、ON の前と完全に同じだった
  - 名前のあるモブ 2 人を含めて確かめた
- **屋外・トゥーンランプの有無・`_ShadowToonBlend` の端・追加ライト:** Task 2 の確認（上の「Task 2 の実機確認」）で見た。この回は屋内だけで見た
- **測るときの注意:**
  - **最初の 1 回:** `Camera.Render` で描いた最初の 1 回（レンダラーの表示を切り替える前）は、前のフレームの状態が残って値がずれる。各条件で 2 回測り、2 回目を使った
  - **OFF にしたフレーム:** OFF にした同じ eval の中で撮ったゲームの画像は、元に戻りきっていない（差の平均 0.031）
  - **時間を止めた直後:** カメラからの距離でキャラを隠すゲームの処理（`forceRenderingOff`）は、時間を止めると更新されない。カメラを動かしてから少し時間を進め、その後で止めた

### code-review の修正の実機確認（2026-12-01、同じ条件、DLL `15a1ea86`）

- **既定の設定:** 「ゲームの陰影」ON の一致は、1.6 m・画角 35° で 99.3%（差の平均 0.0016）。修正前と同じ
  - ゲーム本来の画像を時間を止めた同じ eval で撮ると、ポーズが落ち着いておらず、ゲームどうしでも 95.9% しか一致しない。OFF にしてから 1 eval 置いて撮り直した画像と比べた
- **点光源（範囲 2.5 m・強さ 3）を置いたとき:**
  - 体の一致は 99.3%
  - 輪郭線のパスで変わる画素（14611）の一致は 97.2%
  - 光で増える明るさの平均は、ゲーム 0.1190、MToon 0.1177
- **リムの「鋭さの倍率」0.3:** 4627 画素が変わった
- **リムの「ライト色の影響」0:**
  - 屋内では変わらない。ゲームの屋内の照明が主光源と環境光の和を 1 に揃えるため、照明の前に足しても後に足しても同じ値になる
  - 屋外を模すと 3205 画素が変わった
- **線の色の上書き（赤）:** 輪郭線の画素の 5157 が赤寄りに変わった

## 第 5 段階で調べたこと（2026-12-01）

### 1. 天使の輪 — ゲームは描いていない

- **変種が無い:** `_USE_HAIR_HIGHLIGHT` は、`MyURPShader`・`MyURPOutlineShader` のどちらもキーワードとしては宣言されている。だが、ビルドに入った変種が 1 つも無い（逆アセンブルの変種一覧に 0 件）
  - `_USE_OUTLINE_COLOR_ONLY` と同じで、キーワードを付けても効かない
  - 式も読めない
- **プロパティ:** `_Highlight*`・`_2ndHighlight*` はプロパティとしてだけ残っている
- **実機（セーブスロット 0、全キャラ 277 マテリアル）:** `_USE_HAIR_HIGHLIGHT` のキーワードも値も付いたマテリアルは 0 個
- **天使の輪の正体:** CRC の髪の天使の輪は、髪のテクスチャに描き込まれたものと見られる
- **移植元の方式:** 移植元の天使の輪は COM3D2 の `_HiTex`・`_HiRate`・`_HiPow` で描いていた。CRC のマテリアルにはこれらが無い
- **設計書との食い違い:** 設計書 6 章の前提「CRC は `_USE_HAIR_HIGHLIGHT` と `_Highlight*`・`_2ndHighlight*` で描く」は成り立たない
- **ユーザーの判断（2026-12-01）:** CRC 版では天使の輪を描かない（ゲーム本来と同じ）。`highlightScale` は「CRC 版では効かない」と表示する。`_USE_HAIR_HIGHLIGHT` は `GameKeywordSupport` の Ignored のままにする

### 2. 主光源の向き（CPU）

- **URP の主光源:** `RenderSettings.sun`（屋内の店・夜で `MoonDirectionalLight`。強さ 1、影 Soft、`shadowStrength` 0.2）。光へ向かう向きは `-sun.transform.forward`
- **シーンのほかの平行光:**
  - `IndoorDirectionalLight`（強さ 0.001）
  - `MainDirectionalLight`（強さ 0）
  - `CharaDirectionalLight`（無効、マスク 1024）
- **屋内の向き:** グローバル `_IndoorLightDirection`（xyz が光へ向かう向き、w が重み）。実機で (0.30, 0.94, 0.17, 1)
- **屋内・屋外の強さ:** 顔のマテリアルの `_IndoorLightingIntensity`・`_OutdoorLightingIntensity`（屋内の店で 1・0）。これと上の 2 つから、シェーダーの `CrcGame_MainLightDirection` と同じ向きを C# で求められる
- **屋内の独自の影:** 有無はグローバル `_CustomShadowActive`（屋内で 1）

### 3. 頭の向き

- **ボーン:** CRC の頭のボーン `Bip01 Head` の軸は COM3D2 と同じ。顔の前が `up`、頭の上が `-right`、キャラの右が `-forward`
  - 実機で `up`=(0.17,-0.04,0.98)、`right`=(0.05,-1.00,-0.05)
  - `up` の向きから撮ると顔の正面が写る（第 4 段階の実機確認）
- **Renderer:** 顔の Renderer は `body0.GetSlot("head")` の `SkinnedMeshRenderer`（`Face002`）。移植元の `HeadFrame` はそのまま使える

- **前髪の影の濃さの連動（I1）:** 主光源の「影を落とすか・影の強さ」に使う値は次のとおり
  - 屋外: `RenderSettings.sun` の `shadows`（None でない）と `shadowStrength`。実機の屋内の店で Soft・0.196
  - 屋内の独自の影: 有無は `_CustomShadowActive`、強さは `_CustomLightShadowParams.x`（シェーダーが `lerp(1, s, x)` に使う値。実機で 0.20）
  - `QualitySettings.shadows` は All

### 4. 顔の影の受け・落とし（2026-12-01、セーブスロット 0、屋内の店、関谷 渚沙）

顔を正面 0.6 m から撮り、Renderer の値を変えた画像と比べた（差の閾値は RGB の和で 3）。変えた値は撮った後に戻した。

- **ゲームの既定:** ゲームの顔の Renderer は `receiveShadows`=true・`shadowCastingMode`=Off（影を受け、落とさない）
- **移植元の既定:** 設定の既定（`receiveShadows`=false・`castShadows`=true）とは逆。既定のまま当てると、ゲーム本来と見え方が変わる
- **ユーザーの判断（2026-12-01）:** 既定は移植元のまま（受けない・落とす）にする
- **受ける — `renderer.receiveShadows` は効かない:** MToon の顔で false にしても、屋内でも屋外を模しても（顔の肌の `_IndoorLightingIntensity`=0・`_OutdoorLightingIntensity`=1）画素差 0
  - 一方で顔は影を受けている。髪の `shadowCastingMode` を Off にすると、屋内で 70078 画素、屋外を模して 40442 画素が明るくなった
  - MToon のシェーダーは URP の影も屋内の独自の影も、Renderer の値を見ずに読む。受けないようにするには、マテリアルの値（新しいプロパティ `_CrcReceiveShadows`）で両方の影の減衰を 1 にする
- **落とす — `renderer.shadowCastingMode` が効く:** 屋内で Off から On にすると、14214 画素が暗くなった（顔の影が屋内の独自の影に入る）
  - キャラ全体を屋外を模した値にして On にしても、画素差 0。この場所の URP の主光源は月で影の強さ 0.196 と弱く、差が閾値に届かないと見られる。URP の影マップの描画は `shadowCastingMode` で選ぶ（Unity の影のカリング）ので、屋外でも効くと見てよい
- **手段の決定:** 落とすは `renderer.shadowCastingMode`（On / Off）、受けるはマテリアルの `_CrcReceiveShadows`（1 / 0）。`renderer.receiveShadows` も移植元どおり書く（ゲームのシェーダーのマテリアルが同じ Renderer に残るため）

### 5. 前髪のスロット

- 前髪のスロットは COM3D2 と同じカテゴリ名 `hairF`（`crc2HairF323`）
- ほかの髪: `hairR`・`hairS`・`hairS_2`・`hairT`・`hairT_2`

### 6. 前髪の影の描画の時点

- 移植元は `Camera.onPreCull` で描いていた。URP では `RenderPipelineManager.beginCameraRendering` が相当する
- スキニングとボーンの更新が済んでいるか、1 フレーム遅れにならないかは、描く処理ができてから Task 3 の実機確認で見る（今は描く処理が無く、確かめようがない）

### Task 3 の実機確認（2026-12-01、セーブスロット 0、夜の店、関谷 渚沙）

- **資源:** 前髪のある 4 人に `MToonMaid_HairShadow`（2048、RFloat）ができ、顔の肌に `_HairShadowStrength` 0.3（既定 1.5 × 屋内の独自の影の強さ 0.2）が入った
- **見つけた不具合（直した）:** CRC は SkinnedMeshRenderer の `localBounds` を ±2 m の固定値にしている。移植元どおり `localBounds` から投影の半径を取ると約 3 m になり、前髪が影マップの 50×60 画素にしか写らなかった
  - 顔のメッシュのバウンズ（`sharedMesh.bounds`、顔の Renderer の Transform の空間。この Transform は頭と一緒に回る）に変えると、前髪が影マップいっぱいに写った
- **影の掛かり方:**
  - CPU で顔の頂点を影マップに写すと、9288 頂点のうち 1200 が影に入った
  - 影マップを深度 0（全面が影）で塗りつぶすと、「ゲームの陰影」ON で画面が変わった（53 画素）。GPU の経路はつながっている
  - ただし、この場面では見た目がほとんど変わらない（強さ 0 と 2 で画素差 0）。夜で主光源（月）が弱く、前髪の影が下げる主光源の項が小さい。既定の Fixed モードは顔の正面から投影するので、正面から見ると影がほぼ前髪の裏に隠れることもある
  - 「ゲームの陰影」OFF では、顔の MToon の `_ShadeColor` が白で、影をつけても色が変わらなかった（画素差 0）
- **残したこと:** 昼の屋外（主光源が強い場面）での見た目、Light モード、オフセット、描く時点（1 フレーム遅れ）、OFF の経路での見え方は Task 6 で見る

### 第 5 段階の実機確認（途中、2026-12-01、セーブスロット 0、関谷 渚沙）

- **場面の作り方:** `CRC.DayNightCycle` の `isSynchroWithGameTime` を false、`nowTime` を 13 にして `RefreshParametersImmediate()` を呼ぶと昼になる。主光源は `MainDirectionalLight`（強さ 1、影の強さ 0.2、ほぼ真上から）。屋外はキャラの全マテリアルの `_IndoorLightingIntensity`=0・`_OutdoorLightingIntensity`=1 で模した
- **前髪の影の値は GPU に届いている:** 一時的にシェーダーへ確かめの出力を足して見た
  - 影マップの座標は顔の上で 0〜1 に収まる
  - 遮られた割合（coverage）は、既定の Fixed モードでは前髪の縁に沿った細い帯だけが 1。影の大部分は前髪の裏に入る
  - 影マップを深度 0 で塗ると、顔の全面で 1 になる
  - 行列はマテリアルの Vector 3 つに分けて渡すよう直した（行列は Properties に書けず、SRP Batcher のマテリアルの定数に載る保証が無いため。分ける前に GPU に届いていなかったかは確かめていない）
- **それでも画面はほとんど変わらない:**
  - 顔の全面を影にして強さを 2 にしても、顔の範囲の 19500 画素のうち 25 画素しか変わらない。「ゲームの陰影」の ON と OFF でも顔は同じ色になる
  - 後処理を切って HDR で読むと、顔の色は 1.6 前後で 1 を超えている。主光源の色 ≈ 1、環境光 ≈ 1.08、主光源の影 1、ランプ 1
  - ON の経路（ゲームの式）は、影を主光源の項にだけ、影色の半分の濃さで掛ける。前髪の影が全面に掛かっても、顔はアルベドの約 2.08 倍から 1.54 倍に下がるだけで、1 を超えたまま画面では白飛びして同じ色になる
  - 屋内（夜の店）では、マテリアルの屋内の主光源の色が 0 で、主光源の項がそもそも 0 になる。前髪の影・半面の影はどちらも主光源の項を下げる方式なので、屋内では効かない
  - OFF の経路（MToon の式）では、顔の MToon の `_ShadeColor` が白で、影の側に入っても色が変わらない
- **ゲーム本来も同じ:** ゲームの陰影の式では、顔に落ちる影（URP の影）も同じ理由でほとんど見えない。前髪の影・半面の影をゲームの式の中で掛けると、移植元のようには見えない
- **判断（ユーザー、2026-12-01）:** 前髪の影・半面の影は、屋内の独自の影と同じく仕上がった色に `_ShadowColor` で掛ける（`CrcGame_ApplyHairFaceShadow`。「ゲームの陰影」の ON・OFF の両方の経路）。照明の中からは外した

### 掛け方を直した後の実機確認（2026-12-01、セーブスロット 0、夜の店、関谷 渚沙）

顔を正面 0.6 m から撮った。比べる 2 枚は同じフレームの中で、顔のマテリアルの値だけを変えて撮った（フレームをまたぐと髪の揺れが差に混じる）。差の閾値は RGB の和で 3。

| 場面 | 比べたもの | 変わった画素 | 明るさ（前 → 後） |
|---|---|---|---|
| 屋内・ON | 前髪の影 0 と既定（0.3 = 1.5 × 屋内の独自の影の強さ 0.2） | 11993 | 0.553 → 0.493 |
| 屋内・ON | 前髪の影 0 と 1 | 15559 | 0.517 → 0.357 |
| 屋内・ON | 前髪の影 0 と 2 | 16003 | 0.515 → 0.332 |
| 屋内・OFF | 前髪の影 0 と既定 0.3 | 11989 | 0.553 → 0.493 |
| 屋内・ON | 半面の影 OFF と ON（屋内の光が真横 90°） | 39969 | 0.726 → 0.504 |
| 屋内・ON | 同（光が後ろ寄り 150°） | 48703 | 0.657 → 0.234 |
| 屋内・ON | 同（光が前寄り 30°） | 0 | — |
| 屋内・OFF | 同（90°） | 39944 | 0.726 → 0.504 |
| 昼の屋外を模す・ON | 前髪の影 0 と既定 0.3 | 9 | 0.950 → 0.940 |
| 昼の屋外を模す・ON | 前髪の影 0 と 1 | 16397 | 0.728 → 0.600 |
| 昼の屋外を模す・ON | 半面の影 OFF と ON（90°） | 26250 | 0.806 → 0.626 |

- 前髪の影は、前髪の下の額と両目の間に、前髪の形の帯で出る。半面の影は、光と反対側の半面に、鼻筋で分かれて出る
- **屋内の主光源の向きはグローバルの `_IndoorLightDirection`（`IndoorDirectionalLight` の向き、w=1）:** この場面では上から（仰角 63°、正面から 44°）当たるので、既定の設定では半面の影は出ない（設計どおり）。確かめでは `IndoorDirectionalLight` を一時的に回した。月（`RenderSettings.sun`）を回しても屋内の顔は変わらない
- **見た目の濃さ（ユーザーの判断待ちに書いた）:**
  - 強さ 1 の影は `_ShadowColor`（この顔は (0.46, 0.10, 0.04) の濃い赤）そのものになる。ゲームの陰影の式の自分の影は影色の半分、屋内の独自の影は 2 割の濃さなので、半面の影（`faceFrontShadowStrength` の既定 1）はゲームの影よりずっと濃い。光が後ろ寄りだと顔の全面が濃い赤になる
  - 前髪の影は光の影の強さに連動する（移植元どおり）。CRC の光の影の強さは屋内・屋外とも 0.2 なので、既定 1.5 でも 0.3 になる。屋内では見えるが、昼の屋外では顔の白飛びに埋もれて見えない

### Task 6 の残りの実機確認（2026-12-01、セーブスロット 0、店、関谷 渚沙）

時間を止めても、フレームをまたぐと何も変えずに 16435 画素が変わる（髪の揺れなど）。設定を変えて 1 フレーム待った後、同じフレームの中で顔のマテリアルの前髪の影の強さを 1 と 0 にして撮り、影の範囲（画素数と重心、画像の左下が原点）を比べた。

| 設定 | 影の範囲 | 重心 |
|---|---|---|
| 既定（Fixed、ずらし X 0.004・Y 0、柔らかさ 1） | 12354 | (278, 310) |
| Light モード | 39774 | (267, 267) |
| ずらし X +0.02 / −0.02 | 10705 / 11486 | (230, 325) / (277, 329) |
| ずらし Y +0.02 / −0.02 | 1674 / 20211 | (325, 258) / (267, 309) |
| 柔らかさ 0 / 3（上限） | 12264 / 12482 | (278, 310) |
| 解像度 1024 | 12479（テクスチャも 1024） | (278, 310) |

- **モード:** Fixed は前髪の縁に沿った細い帯、Light は主光源（上から）の向きで投影し、顔の広い範囲に落ちる
- **ずらし:** 上へずらすと影が前髪の裏に隠れ、下へずらすと額に広く出る。左右も重心が動く
- **解像度:** 顔のグループに上書きが無い間は共通の値（2048）を使う。顔で 1024 にするとテクスチャも 1024 になった
- **資源:** MToon が ON で前髪のある 4 人に 1 枚ずつ（`MToonMaid_HairShadow` が 4 枚）。ON にしていない 2 人には作られない。1 人を OFF にする、1 人の前髪の Renderer を隠す（外す着替えを模す）と、その人のテクスチャが外れ、2 枚に減った。戻すと 4 枚に戻った。ゲームの終了でプラグイン由来の例外はログに無い
- **顔の影の受け・落とし:**
  - 設定の 4 通りで、Renderer（`receiveShadows`・`shadowCastingMode`）と `_CrcReceiveShadows` が設定どおりになる
  - 屋内: `_CrcReceiveShadows` 0 と 1 で 39152 画素、`shadowCastingMode` Off と On で 6444 画素が変わる
  - 昼の屋外を模す: 受けるは、主光源の影の強さ 1 で 5817 画素（既定の 0.2 では 75 画素）。落とすは画素差 0。この店ではキャラが屋内のボリュームの中（描画レイヤーの 2）にいて、ゲーム本来でもキャラは URP の影を落とさない（キャラの全 Renderer の影を切っても画素差 0）。屋外での「落とす」は、本物の屋外の場面で確かめる
- **天使の輪:** プラグインは `_HiRateScale` を書かない。髪のグループの `highlightScale` を 0 にしても、髪の MToon マテリアルの `_HiRateScale` は 1 のまま（描画は変わらない）。シェーダーの `_HiRateScale` は、ゲームの `_HiTex` のハイライトの倍率として既定の 1 で効いている
- **OFF で戻る:** OFF → ON → OFF の後、キャラの全 Renderer の影の設定とマテリアル（インスタンス・シェーダー）が 1 回目の OFF と同じで、画素の差も 0。顔は ゲームの既定（受ける・落とさない）に戻る。前髪の影のテクスチャも外れる
- **code-review の修正の実機確認（`a12e66f`）:**
  - 前髪の影は変わらず出る（強さ 0 と既定 0.3 で 10223 画素、0 と 1 で 13551 画素。場面の時刻が違うので前の数字とは少し違う）
  - 追加ライトの影: 顔の横に影つきの点光源を一時的に置き、髪が URP の影を落とせるよう一時的に設定して、点光源の影の Hard と None を比べた。受ける設定（1）では 45811 画素、受けない設定（0）では 43005 画素が変わり、受けない設定では顔の中の差が消えた（残る差は髪・目・体）
- **ゲームの書き換え:** ON の間に顔の `shadowCastingMode` を TwoSided に書き換えると、次の走査でプラグインが設定の値に書き戻す（移植元と同じ）。書き換えた直後に OFF にすると、TwoSided が残り、書き換えていない `receiveShadows` は元の値に戻った

## 第 6 段階で調べたこと（2026-12-01、セーブスロット 0、店、名前のある 4 人）

逆コンパイルした型（`MaidEdit.CustomColor`・`CustomPartColor`・`ICustomColor`・`LayerFreeColor`・`MaidInfinityColor`・`InfinityColorTexMgr2`）は `D:\CRC 3D 3\shader-dump\decomp6\` に置いた。

### 1. ゲームの瞳とハイライトのシェーダー

- 瞳（0/1、`*_eyel`・`*_eyer`）とハイライト（2/7、`*_skinhil`・`*_skinhir`）は、体と同じゲームのシェーダー `MyURP/MyURPShader` の半透明: `_SrcBlend`=5・`_DstBlend`=10（SrcAlpha / OneMinusSrcAlpha）、`_ZWrite`=0、描画キュー 3000、`_Cull`=2、`_ZTest`=4。4 人とも同じ
- キーワード: 瞳は `_USE_TOON_RAMP_TEX`（`_ShadowRateToon`=`toonface_shadow.tex`、`_ShadowToonBlend`=0.1）、ハイライトは無し（`_ShadowToonBlend`=0.35、`_Cutoff`=0.5）。`_HiRate`=0
- パス: Forward・HairOwnerMask・ShadowCaster・DepthOnly・DepthNormals（MToon 本体と同じ並び）
- 顔の重ね描き: `_UseFaceOverdraw`=0・`_FaceOverdrawOccluder`=1・`_FaceOverdrawID`=1/255。瞳とハイライトは髪の持ち主のマスク（HairOwnerMask）に遮るものとして入る
- 照明・フェード: `_IndoorLightingIntensity`・`_OutdoorLightingIntensity`・`_DitherFade`・ライトボリューム（`_VolumeA0`）を持つ。体と同じゲームの式で描かれる
- **決めたこと:** `MToonMaidEye`・`MToonMaidEyeHi` は、MToon 本体の「ゲームの陰影」ON の経路と同じ `crc_game_lighting.hlsl`・`crc_game_shading.hlsl`（ランプ・リム）・`crc_game_shadow.hlsl`（屋内の独自の影）・`crc_game_fade.hlsl`（ディザ・OcclusionCut）を使い、その上に移植元の光沢・ハイライトを足す。Forward 以外のパス（HairOwnerMask・ShadowCaster・DepthOnly・DepthNormals）は `crc_mtoon.shader` と同じ include で持つ
- 瞳の `_MainTex` は `RenderTexture`（名前 `rt:src:RTC_GR_0:_MainTex:虹彩`、256×256）。ゲームが瞳の色のレイヤーを合成して作る。移植元の `TryReadIrisRect` は Blit と ReadPixels なので `RenderTexture` でも読める

### 2. 番号と名前

- 顔のマテリアル 17 個の並びは 4 人とも同じ: eyel, eyer, skinhil, mayul, skinalpha, skin, mouth, skinhir, eyewhitel, eyelidl, eyelashestopl, eyelashesunderl, mayur, eyewhiter, eyelidr, eyelashestopr, eyelashesunderr（サブメッシュも 17）
- `MPN.eye_hi`・`MPN.eye_hi_r` がある（右のハイライト 7 は `eye_hi_r` のパーツ）
- 白目は 8・13（`*_eyewhitel`・`*_eyewhiter`、`CRC3D3/MToon10` に変換済み、キュー 2000）。瞳のサブメッシュ 0/1 より後
- **決めたこと:** 移植元の `IsScleraMaterialName` は "Mouth" も白目とみなすが、CRC の口（6、`*_mouth`）は白目を含まない。CRC では "eyewhite"（大小を無視）だけを白目とする

### 3. 瞳の色

- 移植元の `EYE_L`・`EYE_R`（`MaidInfinityColor.PARTS_COLOR`）は CRC に無い。CRC はパーツごとの色を持つ
- 左右の瞳は別のパーツ `MPN.eye`・`MPN.eye_r`（`MaidProp`、例 `crc_eye_072_grada_i_.menu`）。それぞれ `PropBase.savedTexDatas` に 6 枚のレイヤーがある: `虹彩`・`1影`・`2影`・`瞳孔`・`ハイライト1`・`ハイライト2`
- 各レイヤーの `savedInfColData`（`InfinityColorTexMgr2.InfColData`）は `GRADA_COLOR`。`gradaIsMugen`=true なら単色で、`gradaColDef.multi_col.m_grada[0]`（`MaidInfinityColor.PartsColor`、移植元と同じ型: 色相・彩度・明度・コントラスト・影の割合と影の 4 値）が色。false ならグラデーション（`CustomGradationColor`）。レイヤーごとに `savedMulAlpha`（不透明度）もある
- エディットの書き換え（`MaidEdit.CustomColor.Apply`）: `CustomColorUtility.ApplyInfColData` で `InfColData` に色を写し、`InfColData.dut = true` にして `maid.body0.UpdateInfinityColorAndAlphaMaskTrans()` を呼ぶと、瞳の `RenderTexture` が作り直される。これらの値はパーツと一緒にセーブに入る
- 白目（`MPN.eyewhite`、`main` 1 枚、`GRADA_COLOR`）とハイライト（`MPN.eye_hi`・`eye_hi_r`、`main` 1 枚、`INF_COLOR`）も同じ仕組み
- **移植元の機能との違い（ユーザーの判断待ちに書いた）:** 移植元は左右それぞれ 1 色（`PartsColor`）を編集する。CRC は左右それぞれ 6 枚のレイヤーで、グラデーションにもなる。どのレイヤーを移植元の「瞳の色」に当てるかは推測になる

### 4. まぶた

- `body0.Face.morph` は `TMorphSkin`。`BlendDataIdx_EyeClose`（`int[][]` の 3 行）と `GetBlendValues(int)` はあるが、瞬きの間も 0 のまま（600 フレーム）
- 瞬きは `TMorphSkin.EyeMabataki`（0〜1、閉じる 9 フレーム・開く 20 フレーム）で動く。ほかに `m_fEyeCloseRate`・`EyeOpenRateL/R`（既定 1）・`EyeOverdrawOpenRateL/R` がある
- **決めたこと:** まぶたの閉じ具合は `max(EyelidClosure.Sum(EyeClose の行), EyeMabataki)` を 0〜1 に丸めたもの。目を閉じる表情が `EyeClose` の行・`m_fEyeCloseRate`・`EyeOpenRate` のどれで動くかは Task 7 で表情を変えて確かめ、効くものを足す

### 5. 頭と目の軸

- `trsEyeL/R`（ボーン名 `Eye_L`・`Eye_R`）・`quaDefEyeL/R` がある
- 頭のボーンの軸は第 5 段階の `HeadFrame` と同じ（顔の前が `head.up`、頭の上が `-head.right`、キャラの右が `-head.forward`）。COM3D2 と同じ約束なので、移植元の `UpdateGaze` の式（`_HeadRight` = `head.forward`、`_HeadUp` = `-head.right`）をそのまま使う

### Task 7 の実機確認（瞳の色を除く、2026-12-01、セーブスロット 0、店、関谷 渚沙、カメラ固定・時間停止）

比べたのは同じフレームの中でマテリアルの値だけを変えた 2 枚（髪の揺れの雑音が入らない）。

| 項目 | 結果 |
|---|---|
| 差し替え | 瞳 0/1 が `COM3D2/MToonMaidEye`、ハイライト 2/7 が `MToonMaidEyeHi`。名前のある 4 人とも同じ。描画キューは 3000 のまま |
| 瞳の範囲・視線 | `_IrisRect` = (0.27, 0.20, 0.47, 0.61)。`_EyeGaze` は毎フレーム更新される |
| ゲームの瞳との差 | 10,210px・平均 0.017（`irisLightInfluence` 0.85 の分）。見た目は同じ |
| 光沢（上まぶたの影・下側の明るさ 1） | ON と OFF で 5,531px |
| ハイライト（2 個） | `_HighlightCount` = 2。あり／なしで 2,490px・明るさ 0.31 → 0.51 |
| ゲームのハイライトを隠す | `hideEyeHighlight` を 3 回切り替え、`Hidden/COM3D2/MToonMaidHidden` と `MToonMaidEyeHi` を行き来した（反映は次のフレームの走査）。隠すとハイライトの板が消える（8,494px） |
| まぶた | `EyeMabataki` 0 / 0.5 / 1 → 瞳・白目の `_LidClose` が 0 / 0.5 / 1。`_LidClose` 0 と 1 でハイライトが動く（`_LidCenter` を 0.4 にして 2,991px）。既定の形では 1 個目が `_LidCenter` と同じ高さなので動きは小さい |
| 視差 | `_Parallax` 0 と -0.5 で 942px |
| 白目の影 | `scleraShadowEnabled` で左右とも `_ScleraRect` = (0.04, 0.02, 0.91, 0.97)、OFF で 0 に戻る。瞳の光沢の ON・OFF とは独立（移植元どおり） |
| 有効にしていないキャラ | 名前の無い 26 人の全マテリアルがゲームのシェーダーのまま（MToon 系 0） |
| OFF | 瞳・ハイライトがゲームのシェーダー・キュー 3000・元のキーワードに戻る。ON → OFF を 2 回しても同じ状態 |
| 複製の引き継ぎ | ON の間に瞳のマテリアルを複製してスロットへ入れ、OFF にすると複製もゲームのシェーダーに戻った |
| キャラの削除の経路 | `ReleaseForRemovedMaid` で瞳・ハイライト・白目がすべてゲームのシェーダーに戻る |
| プラグインの破棄 | 4 人とも MToon 系のシェーダーが 0 になる。破棄の後の例外なし |

- 見つけたこと: `EyeHighlightArrays.Pack` は色が null のハイライトで NullReferenceException を出す。設定の読み込みとウィンドウは `FillMissing` で色を埋めるので通常は起きない（実機ではプログラムから色無しで足したときだけ出た）
- 未確認: 目を閉じる表情（`EyeClose` の行・`m_fEyeCloseRate`・`EyeOpenRate`）でまぶたが閉じるか。瞳の色（Task 6）と合わせて確かめる → 下の「Task 7 の残りの実機確認」で確かめた

### Task 7 の残りの実機確認（2026-12-01、セーブスロット 0、夜の屋外、関谷 渚沙、Task 6 の DLL）

| 項目 | 結果 |
|---|---|
| 瞳の色が使えるか | `CharacterEyeColor.IsAvailable` が true。ウィンドウの「瞳」に「瞳の色」の小タブが出て、今の虹彩の色（#E94BC6）を示す |
| 左右のデータ | 左右の `虹彩` の `SavedTexData`・`InfColData`・`m_grada` は別のオブジェクト（片方を書いてももう片方は変わらない） |
| 左だけ書く | 色相を変えると左の瞳だけが緑になる。`1影`・`瞳孔` などほかのレイヤーは元のまま。右の値は 222 のまま。反映は次のフレーム |
| 右だけ書いて戻す | 右の瞳の `RenderTexture` が 7,224 / 65,536 画素変わり、左は 0。`Restore` の後は左右とも 0 画素差で元に戻る。値も控えと一致 |
| 左右の選択 | 左右で値が違うと `ResolveAndStoreSide` が「右」にする。「左右」へ切り替えると左が右へ写る。`Restore` で左右の選択も控えに戻る |
| 目を閉じる表情 | `FaceAnime("閉じ目")` で `BlendDataIdx_EyeClose` の 3 行の先頭が 1 になり、瞳の `_LidClose` が 1（`EyeMabataki` は 0 のまま）。表情の経路でも閉じる |
| `_MainTex` の回復 | null の間は `_IrisRect` が (0, 0, 1, 1)、テクスチャを戻した次のフレームで (0.27, 0.20, 0.47, 0.61) に読み直す |
| 瞳のパーツの変更 | 左目を一時的に `crc_eye_071` にすると、左だけ `_IrisRect` が (0.27, 0.22, 0.47, 0.59) に読み直される。戻すと元の値。瞳の色も控えと一致 |
| ゲームが書き戻した後の OFF | 瞳とハイライトを `MyURP/MyURPShader` に書き戻してから OFF にしても、ゲームのシェーダー・キュー 3000・元のキーワードのまま |
| 走査前の複製で OFF | ハイライトを隠す状態（Hidden）でも出す状態（EyeHi）でも、瞳とハイライトの複製をスロットに差した同じフレームで OFF にすると、複製もゲームのシェーダー・キュー 3000 に戻る |
| ゲームの控え | 頭のスロットの `MaterialMgr.m_backupShaders` は空（ゲームが自分でシェーダーを替えていない間は使われない）。プラグインが書き込むことはない |
| ログ | プラグイン由来の例外なし |

- 実機の手順で分かったこと: 主人公から離れたキャラは、ゲームが Renderer に `forceRenderingOff` を立てて描かない（`DistanceCullingHandler_CharaRender`）。離れた場所のキャラを撮るときは、撮る間だけ外す
- 実機の手順で分かったこと: `Application.Quit()` の後にプロセスが残ることがある。そのまま次を起動すると 2 つ目が DevBridge のポートを取れず、古いプロセスに話しかけてしまう。終了は `tasklist` でプロセスが無いことを確かめ、残っていれば `taskkill /F` する
- 未確認: ウィンドウの「瞳の色」の操作（スライダー・ピッカー・「編集前に戻す」のボタン・プリセットの色の保存と適用）はマウス操作が要る。読み書きの関数は上で確かめた

## 第 3 段階で下した判断（ledger の Ruling の写し）

各行は「決めたこと — 理由 — 誤っていた場合のコスト」。

- Ruling: Task 1〜4 は inline で行う — Task1 は Markdown だけ、Task2〜4 はシェーダーのビルド（Unity）と実機での見比べが一体で、Codex の worker はサンドボックスで Unity を動かせない（第 2 段階で確認済み） — 誤っていた場合のコスト: このセッションのコンテキストの消費が増える
- Task 1: Ruling: キャラが使うシェーダーは data.unity3d の版（system.aba の版は変種の削り方が違う別ビルド） — 実機でトゥーンランプが効き、system.aba の版にそのコードが無いことで確かめた — 誤っていた場合のコスト: 式の読み直し
- Task 1: Ruling: ゲームのキャラ用シェーダーが読まない表現（_DitherFade・_CutoffTex・法線マップ・発光・環境マップ・ライトマップ・_ShadowTex）は MToon でも何もしない。Task 4 から外す — ゲーム本来でも描画に効いていない（実機で _ShadowTex の差し替えが描画を変えないことを確かめた）ので、何もしないのが「ゲーム本来と同じ」 — 誤っていた場合のコスト: 後の段階で表現を足す
- Task 1: Ruling: 代わりに Task 4 で OcclusionCut のディザ（Forward・DepthOnly・DepthNormals・Outline）、UV 回転・スクロール、乳首・乳輪、腹の揺れ（全パス）、ハイライト（_HiTex）、ShadowCaster の屋内の捨て方、屋内の独自の影（_CustomMultiShadowTex）を扱う。顔の重ね描きの合成（髪の Forward）は Task 3 で扱う — ゲームのシェーダーが実際に使うものに合わせる — 誤っていた場合のコスト: タスクの分け直し
- Task 1: Ruling: 法線マップの接線を常に持たせる変更（Task 4 Step 2）はしない — ゲームが法線マップを読まない — 誤っていた場合のコスト: なし
- Task 1: Ruling: Task 5 の GameKeywordSupport は Implemented={_USE_HARAYURE, USE_NYURIN, _ALPHATEST_ON}、Deferred={_USE_TOON_RAMP_TEX}、ゲームが何もしない・背景用のキーワードは Ignored として警告しない。テスト Classify_ImplementedKeyword の USE_NYURIN はそのまま使える — ノートのキーワードの対応表どおり — 誤っていた場合のコスト: 警告の過不足
- Task 1: Ruling: 両面は実機のマテリアルがすべて _Cull=2 だったが、Task 5 の CullModeRule は計画どおり 0/1/2 と範囲外を扱う — .mate の値で将来 0 が来うる — 誤っていた場合のコスト: なし
- Task 1: Ruling: Task 5 に「ゲームが MToon のマテリアルから作った複製（CharacterMaterialSet・FaceOverdrawController）を、同じレンダラーの同じスロットの前の控えから引き継いで戻せるようにする」を足す — 複製は控えに無い MToon のマテリアルになり、OFF で戻らない — 誤っていた場合のコスト: 屋内で ON→OFF したキャラが MToon のまま残る
- Task 2: Ruling: 球面調和に LinearToSRGB を掛けない（ゲームは掛ける） — SRP Batcher で描く MToon にはガンマ空間の値で届く（実機で環境光が約 2.2 倍になった） — 誤っていた場合のコスト: 環境光の明るさのずれ
- Task 2: Ruling: 計画の Produces の 2 関数に加え、CrcGame_MainLightDirection・CrcGame_MainLightShadow・CrcGame_AmbientFromSH・CrcGame_IndoorBalanceScale・CrcGame_AdditionalLightColor を足した — 主光源の向き・屋内で影を消す処理・均した環境光・明るさの頭打ち・追加ライトの強さが 2 関数に収まらない — 誤っていた場合のコスト: なし
- Task 2: Ruling: 実機での見比べは屋外の夜（光の側）と屋内のボリュームの中だけ行い、昼・夕・移り変わり・境目・ボリュームの切り替わり・点光源は Task 6 に送る — 式は時間帯の重みと屋外屋内の強さで一般に書いてあり、確かめた 2 条件で合った。1 回の実行で全条件を回すとコンテキストが足りない — 誤っていた場合のコスト: Task 6 で差が見つかれば式を直す
- Task 3: Ruling: 髪の重ね合わせの「髪の不透明度」には `_FaceOverdrawHairAlpha` ではなく `_MainTex.a * _Color.a` を使う — ゲームのシェーダーは `_FaceOverdrawHairAlpha` をどのパスでも読まない — 誤っていた場合のコスト: 半透明の前髪で目の見え方がずれる
- Task 3: Ruling: 重ね合わせは追加ライトの後・フォグの前に入れ、アウトラインのパスでは行わない。他キャラに隠れる目を捨てる処理はフラグメントの先頭で全パス共通に入れる — ゲームの順序に合わせた。アウトラインは裏面を押し出した縁なので目は重ならない — 誤っていた場合のコスト: アウトラインの縁に目が出ない程度
- Task 3: Ruling: `_HairOwnerMaskEnabled` が 1 になる場面（他キャラの顔が重なる）の確認は Task 6 に送る — この場面では 0 で働かず、合成の確認（ゲーム 321 画素・MToon 345 画素）は済んだ — 誤っていた場合のコスト: 重なった場面で他キャラの髪越しに目が出る
- Task 4: Ruling: ハイライトの指数をゲームと同じ `exp2(_HiPow * 10 + 1)` にする（移植元は `_HiPow` をそのまま指数にする） — ゲームのマテリアルは全部 `_HiPow`=0 で、移植元の式では指数がほぼ 0 になり、ハイライトが髪全体に一様に乗る — 誤っていた場合のコスト: COM3D2 の値を持ち込んだときにハイライトの幅が変わる
- Task 4: Ruling: `_USE_HARAYURE`・`USE_NYURIN` を `dynamic_branch_local` で全パスに宣言する（計画どおり） — 変種を増やさない — 誤っていた場合のコスト: 分岐 1 つ分の負荷
- Task 4: Ruling: 1 枚のピクセルシェーダーのサンプラーが 16 個を超えたので、顔の重ね描きの点サンプルを `Load` に、線形クランプをキャラ照明のものと共用にした — 乳輪・乳首はゲームと同じく自分のサンプラーで引く — 誤っていた場合のコスト: なし（同じテクセルを読む）
- Task 4: Ruling: 計画の Files の `crc_game_fade.hlsl`（OcclusionCut）・ShadowCaster の破棄・屋内の独自の影は Task 4 の後半として次の回に入れる。式は `D:\CRC 3D 3\shader-dump\occlusion-shadow-algo.md` に読み解き済み — 1 回の実行でコンテキストが足りない — 誤っていた場合のコスト: なし
- Task 4: Ruling: 屋内の独自の影のカスケードは `_CUSTOM_LIGHT_SHADOWS_CASCADE` を受けず、`_CustomShadowCascadeCount > 1` で分割球を使うかを決める — Forward の変種を倍にしない。実機ではキーワードが有効で数は 4 — 誤っていた場合のコスト: キーワードが無効なのに数が 2 以上の場面で、分割球の外の影が消える
- Task 4: Ruling: MToon に `_ShadowColor` を足し、屋内の独自の影の色にだけ使う（MToon の陰の色には使わない。第 4 段階の範囲） — ゲームの値がそのまま引き継がれる — 誤っていた場合のコスト: なし
- Task 4: Ruling: ShadowCaster の屋内での破棄は実機で切り分けられず、式どおりに書いたことだけを確かめた — ゲームが描画の中で `_CustomShadowCasterPass` を書く — 誤っていた場合のコスト: 屋内で URP の影が二重に落ちる。Task 6 で影の見た目を並べて見る

## 第 4 段階で下した判断（ledger の Ruling の写し）

各行は「決めたこと — 理由 — 誤っていた場合のコスト」。

- Pre-flight: Task1→Task2・3・4 / ノートの固定 8 項目と Task 1 の Ruling → 関数名・式・定数 / Task 1 の完了時に Ruling で同期する。OK
- Ruling: Task 1・2 は inline で行う（Task 1 は調査と Markdown、Task 2 はシェーダーのビルドと実機確認が要る）。Task 3・4 の C# は発注する — 第 3 段階と同じ分け方 — 誤っていた場合のコスト: なし
- Task 1: Ruling: 「ゲームの陰影」ON の経路は、ゲームの Forward の合成をそのまま写す: `color = (albedo*ramp + spec*mainCol) * tint * mainCol + 追加ライト + ambient*albedo`（albedo はリムを足した後、ambient・mainCol は第 3 段階の CrcGame_* の値、spec は今の _HiTex の式）。MToon の陰影・リム・MatCap・発光の項は ON の経路では足さない — 完了条件が「ゲーム本来と並べて差が分からない」 — 誤っていた場合のコスト: ON で MToon の調整（影色・境界など）が効かなくなる。ウィンドウの説明に書く
- Task 1: Ruling: crc_game_shading.hlsl の関数は `half3 CrcGame_ShadowTint(half sh)`（`lerp(_ShadowColor.rgb, 1, sh)`。sh は CrcGame_MainLightShadow の値）、`half CrcGame_ToonRamp(float3 normalWS, float3 lightDirWS)`、`half3 CrcGame_RimColor(float3 normalWS, float3 viewDirWS, float2 uv)`、`half3 CrcGame_ShadedColor(...)`（ON の経路の全体）。追加ライトの減衰は `float CrcGame_AdditionalLightAttenuation(float distanceSqr, float4 attenuation, float3 spotDirection, float3 lightDirection)` を crc_game_lighting.hlsl に足す — Task 1 の式の名前どおり — 誤っていた場合のコスト: 名前の付け直し
- Task 1: Ruling: 追加ライトの減衰をゲームの式（`min((1-t)*2.85,1)/(1+25t)` × スポットの 2 乗）にするのは、「ゲームの陰影」の ON・OFF の両方の経路に入れ、Task 2 の別のコミット（fix）にする。Review Focus の「OFF の経路は第 3 段階と画素差 0」は、追加ライトの当たらない場所で確かめる — 第 3 段階の Task 2 でキャラ照明を写したときに URP の減衰のまま残した取りこぼしで、照明の入力の問題（陰影の好みではない） — 誤っていた場合のコスト: OFF の経路でも点光源の近くの明るさが変わる
- Task 1: Ruling: リムは、ON の経路ではゲームの式で albedo に足す。OFF の経路では MToon のリムの式のまま `_RimMaskMap.r`（`sampler_MainTex`、`_MainTex` と同じ UV）を掛ける — 計画の Task 2 の Interfaces どおり — 誤っていた場合のコスト: OFF でマスクの無いマテリアルは変わらない（既定の白）
- Task 1: Ruling: 輪郭線の色は、ON の経路の Outline パスでゲームの式（`_OutlineTex * (ambient + mainCol * ランプ(u,u).rgb * saturate(2s)) + 追加ライト * 2 * 影 * 減衰`）にする。OFF の経路は今の MToon（`_OutlineLightingMix`）のまま — ゲームの輪郭線は常に照明が掛かる — 誤っていた場合のコスト: OFF の輪郭線の明るさはゲームと違うまま
- Task 1: Ruling: 輪郭線の太さのゲームのモードは、ゲームと同じクリップ空間の押し出し（uv8 のなめらかな法線・`_OutlineWidthSampler.r`・距離の係数 `clamp(深度 - near, 0, 0.7)`）を MToon の頂点に足す。太さの値は MToon の `_OutlineWidth`（プラグインが設定から書く）と名前がぶつかるので、ゲームのモードでは新しいプロパティ `_CrcOutlineWidth` を読み、プラグインが「控えの変換前の `_OutlineWidth` × 倍率」を書く。`_OutlineWidthSampler`・`_UseOutlineNormalUV` はゲームの名前のまま宣言して引き継ぐ。モードの切り替えは新しいプロパティ `_CrcOutlineGameWidth`（0/1） — 名前の衝突を避けつつゲームの値を控えから読む — 誤っていた場合のコスト: プロパティの付け直し
- Task 1: Ruling: `OutlineParams` の純粋な関数は `bool UseGameWidth(bool settingOn, bool hasCapturedGameWidth)`（両方真で真）と `float GameWidth(float capturedGameWidth, float scale)`（`captured * clamp(scale, 0, 3)`。NaN・負は 0）。ゲームのモードでは `outlineNearDistance` を使わない（ゲームの頭打ちは 0.7 m 固定） — Task 1 の 4 — 誤っていた場合のコスト: テストの期待値の直し
- Task 1: Ruling: `_USE_OUTLINE_COLOR_ONLY` はゲームで効かない（変種が無い。実機で付いているマテリアルも 0）。第 2 段階の扱い（`UsesOutlineTex`）は変えない — 変える理由が無い — 誤っていた場合のコスト: なし
- Task 2: Ruling: ON の経路の輪郭線には追加ライトを足さない。MToon の Outline パスには追加ライトのループが無く、足すとパスの構造を変えることになる — 追加ライトの近くでだけ輪郭線がゲームより暗い — 誤っていた場合のコスト: Outline パスに追加ライトのループを足す
- Task 2: Ruling: リムのマスクは OFF の経路でも MToon のリムに掛ける（既定は白なので変わらない） — ゲームのマスクで消しているリムを MToon で出さない — 誤っていた場合のコスト: OFF の経路のリムの見た目の差
- Task 2: Ruling: 実機確認は、屋外をマテリアルの `_IndoorLightingIntensity`・`_OutdoorLightingIntensity` の書き換えで模した（屋外のシーンへの移動は計画の範囲外）。点光源は一時的に作って消した — 誤っていた場合のコスト: 本物の屋外での確認を Task 5 で足す
- Task 3: Ruling: 変更が数行でブリーフにそのままのコードがあるので inline で行う — 発注の手間のほうが大きい — 誤っていた場合のコスト: なし
- Task 3: Ruling: `ShadowRateParams.Use`・`UseRamp` とそのテストは消し、`RampLitColor`・`RampShadeMultiplier`・`ToonRampColors` は残す。後の 2 つは今は呼ばれないが、設計書 3 章の表で `ToonRampColors` は「`_ShadowTex`・`_ShadowColor` から影側の色を作る」役が残っており、第 4 段階の範囲では決めない — 誤っていた場合のコスト: 使われないコードが残る（後の段階で消す）
- Task 4: Ruling: シェーダー部分は inline、C# 部分は Codex に発注した（シェーダーは計画の Ruling で inline の扱い）。ゲームの距離の係数は反転 Z の clip.z の式ではなく、同じ値を視点からの深度で書いた `(w - near) * far / (far - near)` にした — Z の向きがプラットフォームで変わる — 誤っていた場合のコスト: 実機で太さを見比べて式を戻す
- Task 4: Ruling: 倍率の丸めは既存の陰影の濃さと同じく適用時に行う（実装者の判断） — 誤っていた場合のコスト: XML に範囲外の値が残る
- Final: Ruling: Task 1 の関数の契約の最終形 — `CrcGame_ShadowTint(shadow)` は `lerp(_ShadowColor, 1, 1 - (1 - shadow) * 0.5)`（全影で影色の半分の濃さ）。`CrcGame_AdditionalLightAttenuation(int perObjectLightIndex, float3 positionWS)` は 2 引数で、位置・減衰・スポットは URP の配列から読む。式の根拠はノートの「第 4 段階で調べたこと」
- Final: Ruling: Task 2 の「輪郭線に追加ライトを足さない」を取り消し、ゲームの輪郭線の式（線の色 × ライトの色 × 2 × 影 × 減衰。ライトごとの強さは使わない）で足す — code-review の HIGH。完了条件の見た目の引き継ぎに含まれる — 誤っていた場合のコスト: 追加ライトの近くで線の明るさがずれる
- Final: Ruling: ON の経路のリムは `_RimFresnelPower`・`_RimLift`（設定の倍率・加算を当てた値）を読み、`_RimLightingMix` の分だけ照明の前に、残りを照明の後に足す。既定（1・0・1）でゲームと同じ。`_RimPower`・`_RimShift` の宣言は消した — code-review の HIGH — 誤っていた場合のコスト: 既定以外の設定の見え方の調整
- Final: Ruling: ON の経路の線の色は `_UseOutlineTex` が 1 なら `_OutlineTex`、0 なら `_OutlineColor`（上書き色）。`_USE_OUTLINE_COLOR_ONLY` 付きで上書きしないマテリアル（ゲームでは効かないキーワードで、実機では 0 件）は黒になる — code-review の HIGH — 誤っていた場合のコスト: そのキーワードを持つ MOD の線が黒になる
- Final: Ruling: 「影側を一色に」（flatShadowRamp）はどこにも適用されていない（第 2 段階から）。説明を「CRC 版ではまだ効かない」に直し、progress の「ユーザーの判断待ち」に書く — 移植元の機能を確認なしに外さない — 誤っていた場合のコスト: なし（判断待ち）

## 第 6 段階の code-review（2026-12-01、範囲 `fe6c07e..a951891`、Codex の 2 観点）

- 機能面: REQUEST CHANGES（HIGH 2・MID 1）→ 3 件とも取り込み、`ff67d41` で直した
  - 走査の前に差された瞳の複製は、採用時にシェーダーが同じだとその間に変えた設定を受け取らなかった → 採用した複製には設定を 1 回書く
  - 白目の影だけを OFF にしたとき、走査の前に差された白目の複製は前回の対象に無く `_ScleraRect` が残った → OFF の走査で頭のスロットの MToon 化済みの白目を見て、残った範囲を 0 に戻す
  - 虹彩の色が読めないキャラで、光沢だけの瞳のプリセットまで保存・適用できなかった → 条件は遅延書き込みが無いことだけにし、色は読めるときだけ含める・適用する（Task 6 の Ruling を改めた）
- 可読性: APPROVE WITH COMMENTS（MID 4・LOW 6）→ 取り込み 8 / 却下 2
  - 取り込み: GUI の描画中にゲームへ書かない理由のコメント、瞳とハイライトのシェーダーに残った髪向けのコメントの削除、シェーダーの冒頭の移植履歴の削除、`crc_eye_fragment.hlsl` の 3 つのコメントの圧縮
  - 却下: 瞳の色の遅延操作の状態をまとめる（移植元と同じ形で、まとめると移植元との対応が追いにくくなる。動作は実機で確かめた）、未使用の `EyeConverter.ToEye` の整理（計画が移植元と同じ API として挙げている）
- 実機での確かめ（`ff67d41` の DLL）: 瞳の複製を差した同じフレームで上まぶたの影を 0.2 → 0.9 にすると、次の走査で複製も 0.9 になる。白目の複製を差した同じフレームで白目の影を OFF にすると、次の走査で複製の `_ScleraRect` が 0 になる。プラグイン由来の例外なし

## 第 6 段階で下した判断（ledger の Ruling の写し）

- 瞳・ハイライトの判定は `MyURP/MyURPShader`・番号 0/1（瞳）・2/7（ハイライト、7 は `MPN.eye_hi_r` があるとき）・半透明 — 誤っていた場合のコスト: 判定の条件を足す
- 白目は名前に "eyewhite" を含むものだけ（移植元の "Mouth" は使わない） — 誤っていた場合のコスト: 判定に名前を足す
- まぶたは `max(EyeClose の行の和, EyeMabataki)`（実機で瞬き・「閉じ目」の両方で閉じることを確かめた）
- 瞳のシェーダーは MToon 本体の「ゲームの陰影」ON の経路とパスの並びを使う。リムはゲームの `_RimPower`・`_RimShift` を直接読む。瞳固有の値と配列は `UnityPerMaterial` の外に置き、瞳の 2 本は SRP Batcher から外れる — 誤っていた場合のコスト: 描画の呼び出しが瞳の数だけ増える
- 瞳の明るさは `CrcGame_ShadedColor(白)` + 追加ライトに屋内の独自の影を掛けたもの（移植元の「主光源の色 + 環境光」の代わり）
- 虹彩の範囲の読み直しは左右それぞれのパーツの変化で行う。読めない間は UV 全体を範囲にして最大 120 フレーム再試行（移植元どおり）
- 頭のスロットを対象から外したら、瞳も白目も戻す。白目の複製も `RestoreEntry` で範囲を 0 に戻す
- 瞳の色は `虹彩` のレイヤーの `m_grada[0]` だけ（ユーザーの判断 (a)）。左右の選択は `MaidSettings.eyeColorSide`（版は 3 のまま、既定は左右）。遅延操作は対象の設定も持ち、シーンの単独読み込みで捨てる
- Task 6 の前に Task 7 の瞳の色以外の確認を行った（判断待ちの間に進めるため）

## 第 7 段階の実機確認（2026-12-01、セーブスロット 0、夜の屋外に見える場所（キャラは屋内の照明）、関谷 渚沙、`release.ps1` の zip の DLL `36fd35d6`）

キャラのアニメーションを止め、カメラを固定して撮った画像をフレームをまたいで比べた（止めた状態でのフレーム間の差は 0px）。この場面のキャラは主人公から 120m ほど離れていて、ゲームが距離で描画・輪郭線・表情を間引く（`DistanceCullingHandler_*`。撮るときだけ `forceRenderingOff` を外した）。屋内の照明で白飛びしていて、主光源の陰影も無い。

| 移植元の機能 | 確かめた方法 | 結果 | 状態 |
|---|---|---|---|
| キャラ単位の置き換え | 画面の画素差 | 「MToon にする」OFF で 35,740px 変わり、ON で 0px に戻る | 確認済み |
| スロットごとの切り替え | マテリアル | `wear` を外すと `wear` のマテリアルがゲームのシェーダーに戻り、戻すと MToon に戻る。画面の差は 0px（「ゲームの陰影」ON の衣装はゲームと同じ見た目のため） | 確認済み（マテリアル） |
| 共通の値・部位ごとの値 | マテリアル | 共通の影色・境界のずらし・陰影の濃さ・追加ライトの影側がマテリアルへ入り、戻る。部位で個別にした値（顔の陰影の濃さ 0.8、髪の輪郭線）はその部位だけに入る | 確認済み（マテリアル）。画面は第 2・4 段階 |
| ゲームの見た目の引き継ぎ（陰影） | 画面の画素差・マテリアル | 「ゲームの陰影」の ON/OFF は `_UseShadowRateToon` に入る。この場面は屋内の照明で主光源の陰影が無く、白飛びもしているため、陰影の項目では画面が変わらない | 確認済み（マテリアル）。画面は第 4 段階 |
| リムの引き継ぎ | 画面の画素差 | リム色を赤で上書きすると 9,094px 変わり、戻すと 0px | 確認済み |
| 輪郭線の色・太さ | マテリアル | 線の色の上書き・ゲームの太さの倍率・髪だけ線を消す（キーワード `_MTOON_OUTLINE_WORLD` が外れる）がマテリアルへ入る。この場面はゲームが距離で輪郭線を止めているので画面は変わらない | 確認済み（マテリアル）。画面は第 4 段階 |
| 前髪の影 | 画面の画素差 | 強さ 0 → 1.5 で 4,830px | 確認済み |
| 顔が影を受ける・落とす | 画面の画素差 | 落とすの OFF → ON で 25,242px。受けるはこの姿勢では顔に落ちる影が無く 0px。屋外の URP の影は場面を作れず未確認（第 5 段階から） | 落とすは確認済み。受ける（屋内）は第 5 段階。屋外は未確認 |
| 半面切り替えの影 | 画面の画素差 | OFF → ON で 7,307px。顔の 4 項目を戻すと基準と 0px | 確認済み |
| 瞳の光沢 | 画面の画素差 | 上まぶたの影・下側の明るさ・ハイライト 1 個・白目の影を足して 1,671px、eye_hi を消して 1,026px、戻すと 0px | 確認済み |
| 白目の影 | マテリアル | 左右の白目の `_ScleraRect` = (0.04, 0.02, 0.91, 0.97)、`IsScleraFound` が true | 確認済み |
| 瞳の色の編集 | 瞳のテクスチャ | 左の色相を変えると左の瞳のテクスチャだけ 7,155 texel 変わり、`Restore` で左右とも 0 texel に戻る（第 6 段階の表も） | 確認済み（関数）。ウィンドウのスライダー・ピッカー・ボタンはマウスが要り未確認 |
| プリセットの保存・適用 | 関数・画面の画素差 | 同梱の `Presets\デフォルト`・`EyePresets\デフォルト`・`サンプル` を読める。瞳の `サンプル` を適用すると 1,424px 変わり、ハイライト 2 個・上まぶたの影 0.73 が入る。`デフォルト` の適用は今の設定と同じで 0px | 確認済み（関数）。ウィンドウのボタンはマウスが要り未確認 |
| 天使の輪 | — | CRC 版では描かない（ユーザーの判断） | ユーザーの判断で設定ごと削除（2026-12-02） |
| 影側を一色に | — | CRC 版にはトゥーンランプを陰影に掛ける経路が無い | ユーザーの判断で設定ごと削除（2026-12-02） |

- ウィンドウ: 最小幅 380 で共通タブの「ON の間、…」の 2 行のラベルが切れずに出る。瞳タブの各サブタブも切れない。「白目が見つかりません」のラベルは白目が見つかるキャラでは出ないので、画面では未確認
- ログ: プラグイン由来の例外なし
- 実機の手順で分かったこと: 群の個別の値と部位専用の項目（前髪の影・顔の影など）は、その群の `overrides` に名前が入っているときだけ効く（ウィンドウは編集で入れる）。`MaidSettings.SetOverride` は継承元の値を写すので、値を書く前に呼ぶ
- 実機の手順で分かったこと: 別のセッション（AdvWindowCustom の作業）も同じゲームを起動して使う。起動・終了の前に `tasklist` で他のプロセスが無いか見て、あれば相手のセッションに声をかける

## 第 7 段階の code-review（2026-12-01、範囲 `97a7fc3..fe7cc04`、Codex の 2 観点）

- 機能面: APPROVE（指摘 0）。Ruling への注記 2 件: 陰影・輪郭線をマテリアルで確かめた件は計画 Task 5 の「画面で確かめる」を満たさずユーザーの判断が要る（`progress.md` の判断待ちに記録済み）。Task 2 の Ruling の「コスト: なし」は確かめた範囲より強い言い方
- 可読性: APPROVE WITH COMMENTS（MID 1・LOW 3）→ 取り込み 0 / 却下 4
  - 却下: `release.ps1`・`bump-version.ps1`・`deploy.ps1` のヘルプの圧縮（4 リポジトリで同じ内容に保つ共通スクリプトで、変えるには兄弟リポジトリも変える要がある。この段階の範囲外）、`config.ps1` の冒頭の「common.ps1 が読み込む」の削除（兄弟リポジトリの `config.ps1` と同じ見出しにそろえている）

## 半面の影の濃さの調べ直し（2026-12-01、ユーザーが実機で「顔の影の濃さが全然違う」と指摘、篠原 鳴海、店・屋外の照明）

- ゲームの顔（`crc2_face001_skin`）は `_ShadowToonBlend` = 0.1、ランプ `toonface_shadow` は u < 0.25 で 0.02・u > 0.3 で 1。法線の影側でも色は 1 割しか下がらない。`_CrcReceiveShadows` = 0 で落ち影も受けない。体の肌もランプ 0.53〜1・ブレンド 0.1 で、影側は 5% 程度
- 光の影の強さは屋外（`RenderSettings.sun.shadowStrength`）・屋内（`_CustomLightShadowParams.x`）とも 0.2。体の落ち影は屋外で `_ShadowColor` へ 1 割、屋内の独自の影で 2 割寄る
- 今の半面の影は強さ 1 で仕上がりの色に `_ShadowColor`（この顔は (0.46, 0.10, 0.04)）をそのまま掛ける。緑は 1 割まで落ち、顔の全面が濃い赤茶になる。ゲームの影より 5〜10 倍濃い
- 移植元の半面の影は N·L の陰影の代わりに入り、強さ 1 で「その素材の影側」と同じ濃さになる（`GetMToonLighting_Shade` の `lerp(nlShade, faceLit, faceFrontWeight)`）。CRC の顔の影側は 1 割なので、移植元の意味に合わせても 1〜2 割の濃さになる
- 実機で `_FaceFrontShadowStrength` を一時的に 0.2（光の影の強さを掛けたのと同じ）にすると、体の影と揃う薄さになった。値は 1 に戻した
- 直した後（`8b35aa0`、DLL `ada01960`）: 4 人の顔の `_FaceFrontShadowStrength` が設定 1 × 光の影の強さ 0.2 = 0.2 になる。プラグイン由来の例外なし
- code-review（Codex の 2 観点）: 機能面 APPROVE WITH COMMENTS（LOW 1、取り込み: 強さだけを読む `HairShadowLightSource.ReadShadowStrength` を分け、毎フレームの光の向きの配列を作らない）。可読性 MID 1 を取り込み（summary と README が見た目の一致を約束しない言い方にした）
