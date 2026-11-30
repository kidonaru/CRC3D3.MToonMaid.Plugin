# CRC3D3.MToonMaid.Plugin 移植 設計書

- 作成日: 2026-12-01
- 移植元: `W:\COM3D2_5\work\COM3D25.MToonMaid.Plugin`（v1.2.1.0、コミット `ec1a662`）
- 移植先: `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`（新しい git リポジトリ）

## 1. 目的

COM3D2.5 / COM3D2 用の MToonMaid（キャラのトゥーンシェーダーを MToon ベースに置き換え、陰影・リム・輪郭線・瞳などを調整するプラグイン）を、CRC 3D 3 で動く BepInEx プラグインにする。**移植元の全機能を移す**（ユーザーの指定）。

## 2. ゴール・やらないこと・失敗とみなすこと

**ゴール**

- 移植元 README の「機能一覧」の全項目が CRC 3D 3 で使える（対応は 6 章の表）
- MToon にしたキャラが、ゲーム独自の表現（7 章）を失わない
- 移植元のプリセット XML（`Presets`・`EyePresets`）を読める
- MToon を OFF にする・プラグインを外すと、ゲーム本来の見た目へ完全に戻る

**やらないこと**

- 男性キャラ（`MyURP/MyURPPlayerSilhouette` だけで描かれる）の置き換え
- 名前の無いモブ（`status` が `BaseStatus`）の置き換え。guid が読み直すたびに変わり、設定を引き当てられない（ユーザーの決定）
- COM3D2 / COM3D2.5 との同一バイナリ・同一リポジトリ化
- ギアメニュー（CRC に無い）。開閉はホットキーだけ
- SceneEditor・MotionTimelineEditor との連携（CRC に無い）

**失敗とみなすこと**

- ゲームの URP アセット・レンダラー機能・セーブデータを恒久的に書き換える
- MToon を一度も有効にしていないキャラや背景の見た目・負荷が変わる
- 逆コンパイルしたゲームのソースや、逆アセンブルしたゲームのシェーダーをリポジトリに含める（GitHub 公開が前提）
- 再現が難しい機能を、ユーザーに確認せずに外す

## 3. 前提（実機で確認した事実）

確認日 2026-12-01、セーブスロット 0、`SceneWorld`。

| 項目 | CRC 3D 3 | 移植元（COM3D2.5） |
|---|---|---|
| 描画 | URP 固定（Forward、追加ライトは PerPixel、Gamma 色空間） | built-in。URP では動かない |
| キャラのシェーダー | `MyURP/MyURPShader`・`MyURP/MyURPOutlineShader` の 2 つ。違いはキーワードと `_SrcBlend`・`_ZWrite`・描画キュー | `CM3D2/Toony_Lighted*` の名前で種類が分かれる |
| シェーダーのパス | `UniversalForward`・`HairOwnerMask`・`SHADOWCASTER`・`DepthOnly`・`DepthNormals`、輪郭線ありは `Outline` も | `ForwardBase`・`ForwardAdd`・`ShadowCaster` |
| 輪郭線の描画 | レンダラー機能 `OutlineRenderObjectsFeature`（不透明用・半透明用）が `Outline` パスを描く | シェーダー内の追加パス |
| キャラの影 | 全 Renderer が `shadowCastingMode=Off`・`receiveShadows=true`。影は `DirectionalLightCustomShadowRendererFeature` が担う | Unity 標準の影 |
| キャラの照明 | 屋内外と時間帯で色が変わる（`_IndoorMainLight*Color`・`_Indoor/OutdoorLightingIntensity`）、ライトボリューム（`_VolumeA0` ほか） | 無い |
| 陰影のプロパティ | `_ShadowTex`・`_ShadowColor`・`_ShadowRateToon`・`_ShadowToonBlend`。**`_ToonRamp` は無い** | `_ToonRamp`・`_ShadowRateToon` |
| 顔のマテリアル | 番号 0/1 が瞳（`*_eyel`・`*_eyer`）、2/7 がハイライト（`*_skinhil`・`*_skinhir`）、8/13 が白目（`*_eyewhitel`・`*_eyewhiter`、不透明）。番号は移植元と同じ | 白目は口と同じマテリアル |
| 体の構造 | `TBody.goSlot[i, j]`・`trsHead`・`trsEyeL/R`・`quaDefEyeL/R`・`Face`、`TBodySkin.Category`・`morph`（型は `TMorphSkin`）・`BlendDataIdx_EyeClose`・`GetBlendValues`・`m_vOriVert` が残る | 同名（`morph` の型は `TMorph`） |
| キャラの一覧 | `GameMain.CharacterManager.allCharaList`（static、男女混在、フィールドではモブを含め 30 体） | `CharacterMgr` |
| キャラの識別 | `maid.status.guid` がある。`status.eyePartsTab` は無い。名前のあるキャラ（`status` が `MaidStatus`。ヒロインと受付などのスタッフ）の guid は同じセーブを読み直しても変わらない。名前の無いモブ（`status` が `BaseStatus`）の guid は読み直すたびに変わる | 両方ある |
| 描画前のフック | `Camera.onPreCull` は URP では呼ばれない | `Camera.onPreCull` |
| 光源 | 平行光 4、その他 12 | — |

## 4. 採った作り方と、採らなかった案

### 4.1 シェーダー

**採用: 移植元の改変済み MToon10 の HLSL を使い、URP 用の入口（`.shader`）を新しく書く。**
移植元で調整した陰影の式が残るので、同じプリセットで近い見た目になる。

- パスはゲームのシェーダーと同じ LightMode 名で持つ（`UniversalForward`・`Outline`・`HairOwnerMask`・`ShadowCaster`・`DepthOnly`・`DepthNormals`）。輪郭線は自前のレンダラー機能を足さず、ゲームの `OutlineRenderObjectsFeature` に描かせる
- 追加ライトは `UniversalForward` パスの中でループする（built-in の `ForwardAdd` パスは無くなる）
- 瞳（`MToonMaidEye`）・ハイライト（`MToonMaidEyeHi`）・非表示（`MToonMaidHidden`）・前髪の影の深度書き（`HairShadowCaster`）も URP 用に書き直す
- シェーダーは Unity 2022.3.62 のプロジェクト（ゲームと同じ版の URP パッケージ）で AssetBundle にし、DLL に埋め込む。ビルドの形は `CRC3D3.PostEffects.Plugin` の `unity/` と `tools/build-shaders.ps1` に合わせる

採らなかった案:

- **UniVRM 公式の URP 版 MToon10 から始める**: 移植元の改変を全部当て直すことになり、取りこぼしが出やすい
- **シェーダーを替えずゲームのシェーダーの値だけ動かす**: 全機能を実現できない

### 4.2 リポジトリ

**採用: 新しいリポジトリ `CRC3D3.MToonMaid.Plugin`。** 形は `CRC3D3.PostEffects.Plugin`・`CRC3D3.FieldTweaks` に合わせる。

- BepInEx 5 のプラグインとして直接読ませる（UnityInjector を使わない）。`netstandard2.1`、`Assembly-CSharp` は Publicize して参照
- MTEUtils はサブモジュール（`kidonaru/COM3D2.MTEUtils`）から必要なファイルだけリンクし、CRC でコンパイルできないもの（`MTEUtils.cs`・`*Client.cs`）は `CRC3D3.FieldTweaks/src/MTEUtilsCrc` を複製して使う
- 設定・プリセット・UI・計算部分（`Settings/`、`UI/`、`Rendering/` の純粋な計算）とそのテストは移植元からコピーする。名前空間は `CRC3D3.MToonMaid.Plugin`
- リリース用スクリプトは `CRC3D3.PostEffects.Plugin/tools/release` の形に合わせる

採らなかった案:

- **移植元のリポジトリに 3 つ目のターゲットとして足す**: ローダー・材質の判定・シェーダー・バンドルが別物で、`#if` が全体に広がる

### 4.3 ゲームのシェーダーの式の調べ方

**採用（ユーザーの決定）: コンパイル済みのゲームのシェーダーを逆アセンブルして式を読み、HLSL は自分で書き起こす。**

- 逆アセンブルの結果そのものは、リポジトリにも `docs/` にも入れない。作業用の場所（リポジトリの外）に置く
- 書き起こした式が合っているかは、実機でゲーム本来の描画と見比べて確かめる
- 逆アセンブルで読み切れない箇所は、実機の描画を測って補う

採らなかった案:

- **逆アセンブルせず、実機の描画を測るだけで式を推定する**: 表現ごとに計測と当てはめを繰り返すことになり、一致しない箇所が残りうる

## 5. 構成

```
CRC3D3.MToonMaid.Plugin/
  CRC3D3.MToonMaid.Plugin.csproj
  MTEUtils/                       サブモジュール
  src/
    Plugin.cs                     BepInEx の入口。移植元 MToonMaidPlugin の役割
    MTEUtilsCrc/                  FieldTweaks から複製
    Game/                         CRC のゲーム API に触る薄い層（キャラ一覧・スロット・瞳の色・入力の抑止）
    Rendering/ Settings/ UI/      移植元と同じ分け方
  tests/CRC3D3.MToonMaid.Plugin.Tests/
  unity/                          シェーダーのプロジェクト（URP）
  assets/                         ビルド済みバンドル、同梱プリセット
  tools/                          build-shaders.ps1、release/
  docs/                           設計書・計画・roadmap・progress・crc-porting-notes
```

移植元から変わる主な部品:

| 部品 | 変更 |
|---|---|
| `ToonMaterialClassifier` | シェーダー名ではなく、シェーダー（2 種）＋ `_SrcBlend`/`_ZWrite`/描画キュー＋キーワード（`_ALPHATEST_ON`・`_USE_HAIR_HIGHLIGHT` など）＋マテリアル名（瞳・ハイライト・白目）で判定する。不透明だけを置き換え、半透明は移植元と同じく触らない（瞳・ハイライトを除く） |
| `MaterialConverter` / `MaterialBackup` | CRC のプロパティ名から MToon へ写す。戻すときはシェーダー・キーワード・描画キュー・プロパティを控えから完全に戻す |
| `ToonRampReader` / `ToonRampColors` | `_ToonRamp` が無いので、影側の色は `_ShadowTex`・`_ShadowColor` から作る（6 章） |
| `HairShadowRenderer`・瞳の視線の更新 | `Camera.onPreCull` を `RenderPipelineManager.beginCameraRendering` に替える |
| `RendererShadowRules`・`FaceShadowApplier` | Renderer の影の設定がゲームで常に Off なので、ゲームの影の仕組みに合わせて作り直す（6 章） |
| `MaidEyeColor` | `EYE_L`・`EYE_R` も `eyePartsTab` も無いので、段階 6 で CRC の瞳の色の持ち方に合わせて作り直す。それまでウィンドウの「瞳の色」は出さない。左右の選択はプラグインの設定で持つ |
| `WindowManager` | カメラ操作とゲーム UI の入力の抑止は FieldTweaks のやり方（`GameHotkeyGuard` など）に合わせる |
| `GameCompat` | 無くす（対象が 1 つだけ）。Unity の版の確認も不要 |
| `GearMenu` | 使わない |

設定ファイルの場所:

| パス | 内容 |
|---|---|
| `BepInEx\config\MToonMaid.xml` | 全体の設定（`toggleWindow` 既定 `Alt+M`（ユーザーの指定。移植元の `Ctrl+Shift+M` から変える）、`scanInterval`、`uiScale`） |
| `BepInEx\config\MToonMaid\` | キャラごとの設定（`status.guid` ごと）、`Presets\`、`EyePresets\` |

XML の要素名と値の意味は移植元から変えない。CRC で意味が変わる項目は、値の範囲と既定を保ったまま読み替える。

## 6. 機能の対応

| 移植元の機能 | CRC での扱い |
|---|---|
| キャラ単位で MToon に置き換え、スロットごとに ON/OFF | そのまま。一覧は `allCharaList` のうち、女性（`!boMAN`）で `status` が `MaidStatus`（名前のあるキャラ）、かつ体が読み込まれているもの。モブは出さない。走査は MToon を有効にしたキャラだけ |
| 影色・境界・リム・輪郭線の調整（共通＋肌・顔・髪・衣装） | そのまま。グループは `TBodySkin.Category` から決める（`body`→肌、`head`→顔、`hair*`→髪、他→衣装） |
| ゲームの陰影の引き継ぎ（影の境界・ランプの色） | 影の境界は `_ShadowRateToon`・`_ShadowToonBlend`。「ランプの色」は `_ShadowTex`・`_ShadowColor` が作るゲームの影色に読み替える。ゲームの式の調べ方は 4.3 |
| リム・輪郭線の色の引き継ぎ | `_RimColor`・`_RimPower`・`_RimShift`・`_RimMaskMap`、`_OutlineColor`・`_OutlineTex`・`_USE_OUTLINE_COLOR_ONLY`・`_OutlineWidth`・`_OutlineWidthSampler` から引き継ぐ |
| ゲームと同じ太さの輪郭線（寄ると頭打ち） | CRC の `Outline` パスの太さの式を実機で測り、同じになるよう合わせる。頭打ちが無ければその項目は効かない既定にする |
| 天使の輪 | **CRC 版では描かない（ユーザーの判断、2026-12-01）。** 第 5 段階の調査で、CRC のゲームのシェーダーには `_USE_HAIR_HIGHLIGHT` の変種が無く、使うマテリアルも 0 個と分かった（天使の輪は髪のテクスチャに描き込まれている）。設定 `highlightScale` は XML の互換のため残し、ウィンドウには「CRC 版では効かない」と出す |
| 前髪が顔に落とす影 | 前髪（`hairF`）の深度を自前の RenderTexture に描き、顔のシェーダーで読む方式を URP に移す。影は、屋内の独自の影と同じく仕上がった色に `_ShadowColor` で掛ける（照明の中で掛けると、屋内は主光源の項が 0、昼の屋外は顔が白飛びして見えないため。ユーザーの判断、2026-12-01）。半面切り替えの影も同じ掛け方にする |
| 顔が影を受ける・落とす | ゲームの影の仕組み（`DirectionalLightCustomShadowRendererFeature`）を調べ、顔だけ受ける・落とすを切り替えられる方法を計画で決める。既定は移植元のまま（受けない・落とす）。ゲームの顔は「受ける・落とさない」なので、MToon にすると既定で見え方が変わる（ユーザーの判断、2026-12-01） |
| 半面切り替えの影・影側を一色に | 式は移植元のまま |
| 瞳の光沢（上まぶたの影・下側の明るさ・ハイライト 8 個） | 番号 0/1 の瞳を `MToonMaidEye` に、番号 2/7 のハイライトを差し替え・非表示にする。まぶたの閉じ具合は `BlendDataIdx_EyeClose` から読む |
| 白目の影 | 白目が独立したマテリアル（番号 8/13）なので、それを対象にする。範囲の求め方（`ScleraBounds`）は流用する |
| 瞳の色の編集 | **CRC の無限色（`MaidInfinityColor.PARTS_COLOR`）には瞳（移植元の `EYE_L`・`EYE_R`）が無い。** CRC が瞳の色をどこに持ち、エディットでどう変えているかを段階 6 で調べ、同じ値を書き換える形で作る。値はゲームのエディットで変えたのと同じ扱いで、ユーザーがゲーム内でセーブすればセーブに残る（プラグインがセーブファイルを書くことはしない）。「編集前に戻す」は移植元どおり持つ。2 章の「完全に戻る」はシェーダーの置き換えについてで、瞳の色は含めない（設計者の判断）。CRC に瞳の色の編集に当たるものが無いと分かったら、ユーザーへ判断を仰ぐ |
| プリセットの保存・適用 | そのまま。同梱プリセットも移す |

## 7. 失ってはいけないゲーム独自の表現

MToon にしたマテリアルでも次が働くこと。式の調べ方は 4.3。

| 表現 | 手がかり |
|---|---|
| 屋内外・時間帯のキャラ照明、ライトボリューム | `CharacterLightingMaterialWriter`・`CharacterLightingVolume*`・`LightCustomParameterRendererFeature`、`_Indoor*`・`_Outdoor*`・`_Volume*` |
| 前髪越しに目・眉を描く | `HairOwnerMask` パス、`_UseFaceOverdraw`・`_FaceOverdraw*`、ルートの `Camera OverdrawFace` |
| 乳首・乳輪の重ね描き（肌） | `USE_NYURIN`、`_NyurinTex`・`_ChikubiTex`・`_NyurinAlpha`・`_ChikubiAlpha` |
| 腹の揺れ（頂点の変位） | `_USE_HARAYURE`、`_VtxOffset`・`_VtxWave`・`_HarayureTex` ほか |
| ディザによるフェード | `_USE_DITHER_FADE`・`_DitherFade` |
| UV スクロール・UV 回転・カットオフ用テクスチャ | `_UVScrollEnable`・`_UVScrollSpeed`、`USE_UV_ROT`・`_UVRotAngle`、`_USE_CUTOFF`・`_CutoffTex` |
| 発光・環境マップ・法線マップ・ライトマップ | `_USE_EMISSION`、`_USE_REFLECTION_MAP`、`_USE_NORMAL_MAP`、`_USE_LIGHT_MAP_TEX` |
| モザイク・ポストエフェクト・ブルーム | MToon のキャラがこれらの対象から外れないこと |

ゲームがマテリアルへ毎フレーム書く値（キャラ照明、前髪越しの描画など）は、同じプロパティ名を MToon シェーダーにも持たせて、そのまま受け取る。

## 8. 進める順番

1 つの計画にせず、次の単位で計画・実装・実機確認を繰り返す。各段階の終わりに、ゲーム本来の見た目との比較を画面で確かめる。

1. **土台**: リポジトリ、ビルド、配備、ウィンドウ、キャラ一覧、設定の保存、コピーしたテストが通る
2. **核**: URP の MToon シェーダー、不透明マテリアルの置き換えと復元、共通タブ（陰影・リム・輪郭線）
3. **ゲーム独自の表現の維持**（7 章）
4. **ゲームの見た目の引き継ぎ**（陰影・リム・輪郭線の色と太さ）
5. **髪と顔**: 天使の輪、前髪の影、顔の影、半面切り替えの影
6. **瞳**: 光沢、ハイライト、白目の影、瞳の色
7. **仕上げ**: プリセット、README、リリース用スクリプト

進み具合は `docs/roadmap.md` と `docs/progress.md` に残す（PostEffects と同じやり方）。実機で分かった CRC 固有の事情は `docs/crc-porting-notes.md` に書く。

## 9. 制約

- 移植元のリポジトリは読むだけで、変更しない
- UniVRM 由来のシェーダーは MIT ライセンス。`LICENSE-UniVRM.txt` を同梱する
- 実機確認ではセーブをロードするだけで、ゲーム内でセーブしない
- GitHub へのリモート作成・push・Releases への公開は、ユーザーの指示があるときだけ
- コードのコメントとログは日本語。コメントは「採らなかった案と理由」だけを書く

## 10. 作る人に任せること

- クラス・ファイルの細かい分け方、`Game/` 層の API の形
- シェーダーを逆アセンブルする道具と手順、実機で見比べる具体的な手順
- 判定に使うキーワード・プロパティの最終的な組み合わせ（実機の全キャラ・全衣装で確かめて決める）
- 各段階の計画の細かさ

## 11. 分かっていないこと（計画の中で調べる）

- ゲームのシェーダーの陰影・輪郭線の太さ・天使の輪・キャラ照明の正確な式
- `HairOwnerMask` パスと前髪越しの描画が、MToon のマテリアルに何を要求するか
- キャラの影（落とす・受ける）をゲームがどう描いているか
- ゲームと同じ版の URP パッケージで作ったバンドルのシェーダーが、ゲームの URP 設定（キーワードの組み合わせ）でそのまま動くか
- CRC が瞳の色をどこに持っているか（無限色に瞳の項目が無い）
- エディット画面など、フィールド以外の場面で使われるシェーダーやキャラの持ち方に違いがあるか

調べた結果、移植元と同じにできない機能が出たら、外さずにユーザーへ判断を仰ぐ。
