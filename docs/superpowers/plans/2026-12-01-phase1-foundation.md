# MToonMaid 移植 第 1 段階（土台） Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans でタスク順に実装する（このワークスペースでは subagent-driven-development を使わない）。最後のレビューは code-review スキルに置き換える。Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `CRC3D3.MToonMaid.Plugin` を CRC 3D 3 で読み込める BepInEx プラグインとして立ち上げ、`Alt+M` でウィンドウを開いて名前のあるキャラを選び、設定とプリセットを保存できるところまで作る（シェーダーの置き換えはまだ行わない）。

**Architecture:** `CRC3D3.FieldTweaks` と同じ形（`netstandard2.1`、BepInEx 5、MTEUtils はサブモジュールからリンク＋CRC 版の差し替え、テストは純粋なソースを直リンクした `net9.0`）。移植元の `Settings/` と `UI/` をコピーして名前空間を変え、ゲーム API に触る部分は `src/Game/` の薄い層に集める。描画（シェーダー・変換）は第 2 段階以降で、この段階のホストは「シェーダーなし」を返す。

**Tech Stack:** C#（`LangVersion=latest`）、BepInEx 5.4.21、HarmonyX、Unity 2022.3.62（IMGUI）、xunit 2.9.2、MTEUtils（`kidonaru/COM3D2.MTEUtils` @ `0562d14`）

**Spec:** `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md`

## Global Constraints

- 作業場所は `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`。git worktree を使わず、ブランチ `main` で直接作業する
- 移植元 `W:\COM3D2_5\work\COM3D25.MToonMaid.Plugin`（コミット `ec1a662`）と `CRC3D3.FieldTweaks` は読むだけで、変更しない
- 名前空間は `CRC3D3.MToonMaid.Plugin`。MTEUtils 由来のファイルは `COM3D2.MotionTimelineEditor` のまま
- 設定・プリセットの XML の要素名と値の意味を移植元から変えない（要素を足すのは可）
- `toggleWindow` の既定は `Alt+M`
- 設定の場所は `BepInEx\config\MToonMaid.xml` と `BepInEx\config\MToonMaid\`（その下に `Presets\`・`EyePresets\`）
- 対象は `GameMain.CharacterManager.allCharaList` のうち、女性（`!boMAN`）・`status` が `CRC.Status.MaidStatus`・体が読み込み済み・表示中のキャラだけ
- 逆コンパイルしたゲームのソースをリポジトリに含めない
- コードのコメントとログは日本語。関数の中のコメントは「採らなかった案と理由」だけ（`// <却下した案>は採らない。<採ると起きる問題>`）。移植元のコメントでこの形でないものは、コピーのときに直すか消す
- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`、テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`、配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（ゲーム停止中のみ）
- コミットは commit スキルで行う。リモートの作成・`git push`・Releases への公開は行わない
- 実機確認ではセーブをロードするだけで、ゲーム内でセーブしない

## Review Focus

- 壊れた・空の `MToonMaid.xml` やキャラの設定 XML があっても起動でき、既定値で動き、壊れたファイルは控えに退避される（移植元の `BrokenFileBackup` の挙動。Task 2 のコピーしたテストが押さえる）
- `toggleWindow` が読めない値・修飾キーだけのとき、警告を出して `Alt+M` で動く（Task 4 の `ToggleKeyRuleTests`）
- 一覧のキャラが消えた・入れ替わった（セーブの読み直し、シーン遷移）とき、ウィンドウが破棄済みの `Maid` に触って例外を出さない（Task 4 の実装と Task 5 の実機確認）
- ウィンドウの処理で例外が出たとき、毎フレーム出続けず、止めたカメラ・ゲーム UI の入力が戻る（Task 4。FieldTweaks の `CloseWindowOnError` と同じ）
- 名前が片方しか無い・両方空のキャラでも一覧の行が空にならない（Task 3 の `CharacterNamesTests`）

---

## File Structure

```
CRC3D3.MToonMaid.Plugin/
  .gitignore  .gitmodules  CLAUDE.md
  CRC3D3.MToonMaid.Plugin.csproj
  MTEUtils/                                  サブモジュール
  assets/Config/MToonMaid/Presets/デフォルト.xml
  assets/Config/MToonMaid/EyePresets/{デフォルト,サンプル}.xml
  src/
    Plugin.cs                                BepInEx の入口、IMToonMaidHost の実装
    IMToonMaidHost.cs  PartGroup.cs  PartGroupRules.cs
    MTEUtilsCrc/{MTEUtils.cs,HostClients.cs,README.md}
    Game/CharacterFilter.cs                  対象キャラの条件（純粋）
    Game/CharacterNames.cs                   一覧に出す名前（純粋）
    Game/CharacterList.cs                    allCharaList から対象を集める
    Game/CharacterSlots.cs                   goSlot から読み込み済みの TBodySkin を集める
    Game/CharacterEyeColor.cs                瞳の色（この段階は「使えない」を返す）
    Input/{GameHotkeyGuard,HotkeyInputRule,FieldCursorRule,ToggleKeyRule}.cs
    Rendering/HairShadowProjection.cs        設定とウィンドウが使う純粋な計算
    Settings/*.cs                            移植元の Settings/ 全部
    UI/{GUIOption,HighlightSelection,MToonMaidWindow,WindowManager,WindowPlacementConfig}.cs
  tests/CRC3D3.MToonMaid.Plugin.Tests/
  docs/{roadmap.md,progress.md,crc-porting-notes.md}
```

---

### Task 1: リポジトリとビルドの土台

**Files:**
- Create: `.gitignore`、`.gitmodules`（`git submodule add`）、`CLAUDE.md`、`CRC3D3.MToonMaid.Plugin.csproj`、`src/Plugin.cs`、`src/MTEUtilsCrc/{MTEUtils.cs,HostClients.cs,README.md}`、`docs/roadmap.md`、`docs/progress.md`

**Interfaces:**
- Produces: `CRC3D3.MToonMaid.Plugin.Plugin : BaseUnityPlugin`、`internal static ManualLogSource Plugin.Log`、`MyPluginInfo.PLUGIN_GUID` = `CRC3D3.MToonMaid.Plugin`、`COM3D2.MotionTimelineEditor.MTEUtils.OpenDirectory(string path)`

- [ ] **Step 1: リポジトリを作る**

`git init -b main`。`.gitignore` は `CRC3D3.FieldTweaks/.gitignore` と同じ内容。`git submodule add -b master https://github.com/kidonaru/COM3D2.MTEUtils.git MTEUtils` のあと `git -C MTEUtils checkout 0562d144056c84438c9e634b200870b9eaf938a8`。

- [ ] **Step 2: csproj を書く**

`CRC3D3.FieldTweaks/CRC3D3.FieldTweaks.csproj` を元にする。変える点:
- `AssemblyName`・`Product`・`RootNamespace` = `CRC3D3.MToonMaid.Plugin`、`Version` = `0.1.0`
- MTEUtils のリンクは FieldTweaks の一覧から `TexturePickerWindow.cs`・`UIScaleSliderRow.cs`・`NaturalStringComparer.cs` を除く。Task 4 のビルドで CS0246 が出た型のファイルだけを足す
- 参照は `Assembly-CSharp`（`Publicize="true"`）と `UnityEngine.UI`。URP の 2 つはこの段階では足さない
- `Deploy` ターゲットは `$(TargetPath)` を `$(GameDir)\BepInEx\plugins\$(AssemblyName)` へ、`assets\Config\**` を `$(GameDir)\BepInEx\config\` へ（フォルダ構造を保って）コピーする。テクスチャ・シェーダーのコピーは入れない
- `<InternalsVisibleTo Include="CRC3D3.MToonMaid.Plugin.Tests" />` は入れない（テストはソース直リンク）

- [ ] **Step 3: MTEUtilsCrc を置く**

`CRC3D3.FieldTweaks/src/MTEUtilsCrc/` の 3 ファイルを複製する。`MTEUtils.cs` に `public static void OpenDirectory(string path)` を足す（空なら何もしない。ファイルなら `explorer.exe /select,<path>`、フォルダなら `explorer.exe <path>`。上流 `MTEUtils/MTEUtils.cs` の同名メソッドと同じ挙動）。`README.md` の「複製元」を FieldTweaks に、足したメンバーを表に書く。

- [ ] **Step 4: 最小の `src/Plugin.cs` を書く**

`[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]`。`Awake` で `Log = Logger`、`MTEUtils.logOutput` を BepInEx のロガーへ向け（FieldTweaks の `WriteMteLog` と同じ）、`"<名前> <版> を読み込みました"` を出すだけ。

- [ ] **Step 5: ビルドが通ることを確かめる**

Run: `dotnet build -p:GameDir="D:\CRC 3D 3"`
Expected: `0 エラー`、`bin\Debug\netstandard2.1\CRC3D3.MToonMaid.Plugin.dll` ができる

- [ ] **Step 6: `CLAUDE.md`・`docs/roadmap.md`・`docs/progress.md` を書く**

`CLAUDE.md` は `CRC3D3.PostEffects.Plugin/CLAUDE.md` と同じ見出し（どこに何があるか／コマンド／決まり／してはいけないこと）で、この計画の Global Constraints と設計書 2・9 章の内容を書く。「ユーザーが事前に許可したこと」の節は書かない（許可を受けていない）。

`docs/roadmap.md` は設計書 8 章の 7 段階を表にする。列は「段階・範囲・完了条件」。完了条件:

| 段階 | 完了条件 |
|---|---|
| 1 土台 | `Alt+M` でウィンドウが開き、名前のあるキャラを選べ、設定とプリセットが保存される。テストが通る |
| 2 核 | MToon を ON にしたキャラの不透明マテリアルが URP の MToon で描かれ、OFF でシェーダー・キーワード・描画キュー・プロパティが元に戻る。共通タブの陰影・リム・輪郭線が効く |
| 3 ゲーム独自の表現 | 設計書 7 章の表の各行が、MToon のキャラでゲーム本来と同じに働くことを画面で確かめた |
| 4 見た目の引き継ぎ | 「ゲームの陰影」ON でゲーム本来の影の境界・影色と並べて差が分からない。リム・輪郭線の色と太さを引き継ぐ |
| 5 髪と顔 | 天使の輪・前髪の影・顔の影・半面切り替えの影が動く |
| 6 瞳 | 瞳の光沢・ハイライト・白目の影・瞳の色が動く |
| 7 仕上げ | 同梱プリセット、README、リリース用スクリプトがそろい、移植元 README の機能一覧をすべて確かめた |

`docs/progress.md` は「現在地」「テスト件数」「後の段階へ送ったもの」「ユーザーの判断待ち」の 4 節。現在地は「第 1 段階 Task 1 完了」。「ユーザーの判断待ち」に「開閉キー `Alt+M` が FieldTweaks の既定と同じ。ユーザーは FieldTweaks 側を `Alt+F` に変える方向で検討中（未確定）」と書く。

- [ ] **Step 7: コミット**

設計書・この計画も含めて、commit スキルでコミットする（`chore: リポジトリとビルドの土台を作る`）。

---

### Task 2: 設定・プリセットとテスト

**Files:**
- Create: `src/PartGroup.cs`、`src/PartGroupRules.cs`、`src/Rendering/HairShadowProjection.cs`、`src/Settings/*.cs`（移植元 `source/COM3D2.MToonMaid.Plugin/Settings/` の全ファイル）、`assets/Config/MToonMaid/**`、`tests/CRC3D3.MToonMaid.Plugin.Tests/CRC3D3.MToonMaid.Plugin.Tests.csproj`、テスト 12 ファイル

**Interfaces:**
- Produces（移植元と同じシグネチャ）: `MaidSettings`、`GroupSettings`、`EyeSettings`、`MaidSettingsStore(string directory, Action<string> warn)`、`PluginConfigStore(string path, Action<string> warn)`、`PluginConfig`、`PresetStore<T>(string directory, string label, Action<string> warn)`、`MaidPreset`、`EyePreset`、`EyeColorValues`、`EyeColorSnapshot`、`EyeColorSide`、`PartGroup`
- Produces（新規）: `public static class PartGroupRules`

- [ ] **Step 1: テストプロジェクトを作る**

`CRC3D3.PostEffects.Plugin/tests/CRC3D3.PostEffects.Plugin.Tests/*.csproj` と同じ形（`net9.0`、`GameDir` の検証、`UnityEngine.CoreModule` を `$(ManagedDir)` から参照、ソースは `<Compile Include="../../src/..." Link="Linked/..." />`）。リンクするのは `src/PartGroup.cs`・`src/PartGroupRules.cs`・`src/Rendering/HairShadowProjection.cs`・`src/Settings/*.cs`。

- [ ] **Step 2: 移植元のテストをコピーする（失敗する状態）**

移植元 `source/COM3D2.MToonMaid.Plugin.Tests/` から次をコピーし、名前空間を `CRC3D3.MToonMaid.Plugin.Tests`、`using` を `CRC3D3.MToonMaid.Plugin` に変える。件数は `[Fact]`・`[Theory]` の数:

`CommonSettingsTests`(36)・`EyeColorHslTests`(9)・`EyeColorSnapshotTests`(4)・`EyeColorValuesTests`(6)・`EyePickedColorTests`(4)・`EyePresetStoreTests`(7)・`EyeSettingsTests`(17)・`HairShadowProjectionTests`(11)・`MaidPresetTests`(5)・`MaidSettingsStoreTests`(16)・`PluginConfigStoreTests`(6)

`PluginConfigStoreTests` のうち、新規作成時と XML の要素が欠けたときの `toggleWindow` の期待値（移植元 35・74 行の `Ctrl+Shift+M`）は `Alt+M` に書き換える。

`ToonMaterialClassifierTests` からは `GetGroup`・`前髪の影を受けるのは顔だけ`・`影を受ける落とすが効くのは顔だけ` の 3 つだけを `PartGroupRulesTests` として写し、呼び先を `PartGroupRules` に変える。

- [ ] **Step 3: 新しいテストを足す**

`PluginConfigStoreTests` に:

```csharp
[Fact]
public void 開閉キーの既定はAltM()
{
    Assert.Equal("Alt+M", new PluginConfig().toggleWindow);
}
```

`BundledPresetTests`（新規）に、`assets/Config/MToonMaid/` の同梱プリセットが読めることを確かめるテスト。テストの csproj で `assets/Config/**` を出力へコピーし（`CopyToOutputDirectory=PreserveNewest`）、次を確かめる。`Names`・`Refresh`・`Load` は移植元 `PresetStore` の実際のメンバー名に合わせる:

```csharp
// AssetsDir = Path.Combine(AppContext.BaseDirectory, "Config", "MToonMaid")（csproj の Link で出力の Config\MToonMaid\ へ置く）
[Fact]
public void 移植元のプリセットを読める()
{
    var warnings = new List<string>();
    var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", warnings.Add);
    store.Refresh();   // PresetStore は作っただけでは一覧を読まない
    Assert.Contains("デフォルト", store.Names);
    Assert.NotNull(store.Load("デフォルト"));
    Assert.Empty(warnings);
}

[Fact]
public void 移植元の瞳のプリセットを読める()
{
    // PresetStore<EyePreset>(…\EyePresets, "瞳のプリセット", …) で Refresh し、「デフォルト」「サンプル」が Names にあり Load が null でなく、警告が無い
}
```

- [ ] **Step 4: テストが失敗することを確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
Expected: コンパイルエラー（`MaidSettings` などが無い）

- [ ] **Step 5: ソースをコピーする**

- `Settings/` の全ファイル、`PartGroup.cs`、`Rendering/HairShadowProjection.cs` を移植元からコピーし、名前空間を変える
- `PluginConfig.toggleWindow` の既定を `"Alt+M"` にする。`uiScale` の説明から SceneEditor の記述を消す
- `PartGroupRules` は移植元 `ToonMaterialClassifier` の `GetGroup(string slotCategory)`・`UsesHairShadow`・`UsesRendererShadow`・`UsesFaceHalfShadow`・`UsesHighlightScale(PartGroup)` と定数 `HeadSlot = "head"` だけを写す（シェーダー名に触るメンバーは第 2 段階で作り直すので写さない）。`GroupSettingKeys` の呼び先を `PartGroupRules` に変える
- 同梱プリセット 3 ファイルを移植元 `UnityInjector/Config/MToonMaid/` から `assets/Config/MToonMaid/` へコピーする
- 本体の csproj は `src/**/*.cs` を全部コンパイルするので変更不要

- [ ] **Step 6: テストとビルドが通ることを確かめる**

Run: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"` → Expected: 全件成功（失敗 0）
Run: `dotnet build -p:GameDir="D:\CRC 3D 3"` → Expected: 0 エラー

実行件数を `docs/progress.md` の「テスト件数」に書く。

- [ ] **Step 7: コミット**（`feat(settings): 設定とプリセットを移植元から移す`）

---

### Task 3: ゲームに触る層

**Files:**
- Create: `src/Game/{CharacterFilter,CharacterNames,CharacterList,CharacterSlots,CharacterEyeColor}.cs`
- Test: `tests/.../CharacterFilterTests.cs`、`tests/.../CharacterNamesTests.cs`（csproj に `CharacterFilter.cs`・`CharacterNames.cs` のリンクを足す）

**Interfaces:**
- Produces:
  - `public static class CharacterFilter { public static bool IsTarget(bool isMan, bool isNamed, bool hasBody, bool isVisible); }`
  - `public static class CharacterNames { public static string Display(string lastName, string firstName, string guid); }`
  - `internal static class CharacterList { public static void Collect(List<Maid> buffer); public static string DisplayName(Maid maid); }` — `buffer` は先に空にする
  - `internal static class CharacterSlots { public static void CollectSkins(TBody body, List<TBodySkin> buffer); }` — `buffer` は先に空にする。移植元 `GameCompat.CollectSkins` の COM3D2.5 側と同じ（`goSlot[i, j]` を `CountChildren` で回し、`obj != null` のものだけ）
  - `internal static class CharacterEyeColor { public static bool IsAvailable(Maid maid); }` — この段階のメンバーはこれだけ。読み書きは第 6 段階で足す`

- [ ] **Step 1: 失敗するテストを書く**

```csharp
public class CharacterFilterTests
{
    [Theory]
    [InlineData(false, true, true, true, true)]    // 名前のある女性で、体があり、表示中
    [InlineData(true, true, true, true, false)]    // 男性
    [InlineData(false, false, true, true, false)]  // 名前の無いモブ
    [InlineData(false, true, false, true, false)]  // 体が未読み込み
    [InlineData(false, true, true, false, false)]  // 非表示
    public void 対象は名前のある表示中の女性だけ(bool isMan, bool isNamed, bool hasBody, bool isVisible, bool expected)
    {
        Assert.Equal(expected, CharacterFilter.IsTarget(isMan, isNamed, hasBody, isVisible));
    }
}

public class CharacterNamesTests
{
    [Theory]
    [InlineData("関谷", "渚沙", "g", "関谷 渚沙")]
    [InlineData("", "渚沙", "g", "渚沙")]
    [InlineData("関谷", null, "g", "関谷")]
    [InlineData("受付", "受付", "g", "受付")]            // 姓名が同じスタッフは 1 回だけ出す
    [InlineData("", "", "b3fef062-123d", "b3fef062-123d")] // 名前が無ければ guid
    [InlineData(null, null, null, "(名前なし)")]
    public void 一覧に出す名前(string last, string first, string guid, string expected)
    {
        Assert.Equal(expected, CharacterNames.Display(last, first, guid));
    }
}
```

- [ ] **Step 2: 失敗を確かめる** — Run: `dotnet test ...` / Expected: コンパイルエラー（型が無い）

- [ ] **Step 3: 実装する**

- `CharacterList.Collect` は `GameMain.CharacterManager`（static）が null なら何もしない。各 `Maid` について `CharacterFilter.IsTarget(maid.boMAN, maid.status is CRC.Status.MaidStatus, maid.body0 != null && maid.body0.Face != null && maid.body0.Face.obj != null, maid.Visible)`。破棄済み（`maid == null`）と `status == null` は飛ばす
- `CharacterList.DisplayName` は `CharacterNames.Display(status.lastName, status.firstName, status.guid)`
- `CharacterEyeColor.IsAvailable` はこの段階では常に `false`。クラスの `<summary>` に、CRC の無限色に瞳の項目が無く第 6 段階で作ることを書く

- [ ] **Step 4: テストとビルドが通ることを確かめる**（件数を `docs/progress.md` に反映）

- [ ] **Step 5: コミット**（`feat(game): 対象キャラとスロットを集める層を足す`）

---

### Task 4: ウィンドウ・ホットキー・ホスト

**Files:**
- Create: `src/IMToonMaidHost.cs`、`src/UI/{GUIOption,HighlightSelection,MToonMaidWindow,WindowManager,WindowPlacementConfig}.cs`、`src/Input/{GameHotkeyGuard,HotkeyInputRule,FieldCursorRule,ToggleKeyRule}.cs`
- Modify: `src/Plugin.cs`、`CRC3D3.MToonMaid.Plugin.csproj`（MTEUtils のリンクの追加）、テストの csproj
- Test: `WindowPlacementConfigTests`(2)・`HighlightSelectionTests`(3)（移植元から）、`HotkeyInputRuleTests`・`FieldCursorRuleTests`（`CRC3D3.FieldTweaks/tests` から）、`ToggleKeyRuleTests`（新規）

**Interfaces:**
- Consumes: Task 2 の設定・ストア、Task 3 の `CharacterList`・`CharacterSlots`・`CharacterEyeColor`
- Produces:
  - `IMToonMaidHost`（移植元と同じメンバー。`GetActiveMaids()` の説明だけ「対象のキャラ」に変える）
  - `public static class ToggleKeyRule { public const string DefaultKey = "Alt+M"; public static bool IsUsable(UnityEngine.KeyCode keyCode); public static KeyBind Resolve(string text, Action<string> warn); }` — `Resolve` は読めない・使えない文字列なら `warn` を 1 回呼び、`DefaultKey` の `KeyBind` を返す
  - `internal sealed class WindowManager : WindowManagerBase`（`MainWindow` プロパティを持つ）

- [ ] **Step 1: 失敗するテストを書く**

移植元・FieldTweaks のテスト 4 ファイルをコピーして名前空間を変える。新規:

```csharp
public class ToggleKeyRuleTests
{
    [Theory]
    [InlineData(KeyCode.M, true)]
    [InlineData(KeyCode.F5, true)]
    [InlineData(KeyCode.None, false)]
    [InlineData(KeyCode.LeftAlt, false)]
    [InlineData(KeyCode.RightControl, false)]
    [InlineData(KeyCode.LeftShift, false)]
    [InlineData((KeyCode)999999, false)]   // 定義に無い数値
    public void 開閉キーに使えるキー(KeyCode keyCode, bool expected)
    {
        Assert.Equal(expected, ToggleKeyRule.IsUsable(keyCode));
    }

    [Theory]
    [InlineData("Alt+M", KeyCode.M, false)]
    [InlineData("Ctrl+Shift+F5", KeyCode.F5, false)]
    [InlineData("", KeyCode.M, true)]            // 空
    [InlineData(null, KeyCode.M, true)]
    [InlineData("Alt+", KeyCode.M, true)]        // 修飾キーだけ
    [InlineData("Alt+LeftShift", KeyCode.M, true)]
    [InlineData("Alt+NoSuchKey", KeyCode.M, true)]
    public void 読めない開閉キーは警告して既定に戻す(string text, KeyCode expectedKey, bool expectWarning)
    {
        var warnings = new List<string>();
        var bind = ToggleKeyRule.Resolve(text, warnings.Add);
        Assert.Equal(expectedKey, bind.keyCode);
        Assert.Equal(expectWarning ? 1 : 0, warnings.Count);
        if (expectWarning) Assert.True(bind.alt && !bind.ctrl && !bind.shift);
    }
}
```

`Resolve` が `KeyBind` を使うので、テストの csproj に `MTEUtils/KeyBind.cs` と `src/MTEUtilsCrc/MTEUtils.cs` のリンクも足す（`CRC3D3.PostEffects.Plugin` のテストと同じ）。

テストの csproj に `UnityEngine.InputLegacyModule` の参照と、`src/Input/{HotkeyInputRule,FieldCursorRule,ToggleKeyRule}.cs`・`src/UI/{WindowPlacementConfig,HighlightSelection}.cs` のリンクを足す。

- [ ] **Step 2: 失敗を確かめる** — Expected: コンパイルエラー

- [ ] **Step 3: 入力まわりを置く**

- `HotkeyInputRule`・`FieldCursorRule`・`GameHotkeyGuard` は FieldTweaks からコピーして名前空間を変える。`GameHotkeyGuard` の説明の「既定 Alt+M」はそのままでよい
- `ToggleKeyRule.IsUsable` は FieldTweaks `Plugin.IsUsableToggleKeyCode` と同じ判定（`None`・Alt/Ctrl/Shift/Command/Windows の左右・`AltGr` は不可、それ以外は `Enum.IsDefined`）

- [ ] **Step 4: UI をコピーして CRC に合わせる**

`GUIOption`・`HighlightSelection`・`WindowPlacementConfig`・`MToonMaidWindow` を移植元からコピーして名前空間を変える。`MToonMaidWindow` の変更点はこれだけ:

| 箇所（移植元の行） | 変更 |
|---|---|
| 121: `maid.status.fullNameJpStyle` | `CharacterList.DisplayName(maid)` |
| 232–236: シェーダーが無いときの早期 return | return をやめ、ラベル「シェーダーを読み込めないため、MToon への置き換えは行いません。ログを確認してください」を出して続きを描く（シェーダーが無い間も設定とプリセットを触れるようにする。移植元からの挙動の変更） |
| 241: 「表示中のメイドがいません」 | 「対象のキャラがいません」 |
| 「メイド」のコンボのラベルとツールチップ中の「メイド」 | 「キャラ」 |
| 瞳の色（`MaidEyeColor` を使う全箇所） | 第 1 段階では `MaidEyeColor` の呼び出しをコードに残さない（実行されない枝に置いてもコンパイルできない）。対象は、瞳の色の適用を遅らせて書く処理（移植元 160–200 行付近。`FlushEyeColor` 相当）、`DrawEyeColor`（728 行〜）、瞳プリセットの保存（1032 行〜）と適用（1042 行〜）で色に触る箇所、これらだけが使うフィールド（`_eyeColorMaid`・`_eyeColorSide`・`_eyeColorValues`・`_eyeColorRestore`・`_eyeColorBaselines` など）。削った箇所にコメントは残さず、`docs/progress.md` の「後の段階へ送ったもの」に行番号つきで書く |
| 瞳タブの中の小タブ（移植元 44・279 行付近の見出しの配列と、選択番号での分岐） | `CharacterEyeColor.IsAvailable(maid)` が false の間は「瞳の色」の見出しを一覧から外す。見出しの配列を固定の添字で引いている箇所は、見出しの種類（enum か定数）で分岐する形に直し、外した後に選択が範囲外なら先頭へ戻す |
| 瞳プリセット | 色を含めずに保存し（`EyePreset` の色の要素は書かない＝移植元で色なしのプリセットと同じ形）、適用では色の要素を無視する |
| `MToonMaidPlugin.Log` | `Plugin.Log` |

`WindowManager` は `CRC3D3.FieldTweaks/src/WindowManager.cs` を元にする（カメラは `GameMain.MainCamera.inputEnabled`、ゲーム UI は `EventSystem.current.enabled`、フィールドのカーソルは `FieldCursorRule`）。移植元の `WindowManager` から次を持ち込む: コンストラクタ引数（`IMToonMaidHost`・`WindowPlacementConfig`・`PluginConfig`）、`ColorPickerWindow.windowId = 0x4D546F6F`、`ColorPickerWindow`・`ComboBoxPopupWindow`・`DialogPopupWindow` の登録順、「マウスが乗っているか」を全ウィンドウで見る判定。ギズモのロックは持ち込まない（CRC に無い）。倍率は `GUIScale.scale = UIScaleClient.Resolve(_config.uiScale)`。

ビルドして CS0246 が出た MTEUtils の型のファイルを csproj のリンクに足す。`*Client.cs`・`MTEUtils.cs`・`GearMenu.cs` は足さず、足りないメンバーは `src/MTEUtilsCrc/` に足して README の表に書く。

- [ ] **Step 5: `Plugin.cs` を仕上げる**

`Plugin : BaseUnityPlugin, IMToonMaidHost`。流れは FieldTweaks の `Plugin` に合わせる。

- `Awake`: `configRoot = BepInEx.Paths.ConfigPath`。`PluginConfigStore(Path.Combine(configRoot, "MToonMaid.xml"), Log.LogWarning)`、`MaidSettingsStore(Path.Combine(configRoot, "MToonMaid"), …)`、`PresetStore<EyePreset>(…\EyePresets, "瞳のプリセット", …)`、`PresetStore<MaidPreset>(…\Presets, "プリセット", …)`。開閉キーは `ToggleKeyRule.Resolve(_config.Config.toggleWindow, Log.LogWarning)` で読む。`GameHotkeyGuard.Install(() => _toggleKey)`、`SceneManager.sceneLoaded` を購読
- `Start`: `GUIView.option = new GUIOption()`、`WindowManager` を作って `Init`。例外ならエラーを出して UI なしで続ける
- `Update`: 開閉キーで表示を切り替え、表示中だけ `_windowManager.Update()`。`_store.FlushIfDue(Time.realtimeSinceStartup)` は表示に関わらず呼ぶ。ウィンドウの処理の例外は `CloseWindowOnError`（FieldTweaks と同じ）
- `OnGUI`・`LateUpdate`: 表示中だけ委譲。`Update`・`OnGUI`・`LateUpdate`・`OnSceneLoaded` のウィンドウの処理はすべて try で囲み、例外は `CloseWindowOnError` へ渡す
- `OnApplicationQuit`: `_store.FlushAll()`
- `OnDestroy`: 購読解除、`GameHotkeyGuard.Uninstall()`、ウィンドウを閉じる、`_store.FlushAll()`
- `OnSceneLoaded`: `SceneTitle` ならウィンドウを閉じる。`_windowManager.OnChangedSceneLevel`

`IMToonMaidHost` の実装（この段階）:

| メンバー | 実装 |
|---|---|
| `IsShaderAvailable`・`IsHairShadowAvailable`・`IsEyeGlossAvailable` | `false` |
| `EyePresets`・`Presets` | ストア |
| `GetActiveMaids()` | `CharacterList.Collect(_activeMaids)` はフレームに 1 回だけ（`Time.frameCount` で見る）。同じフレームの 2 回目以降は前の結果を返す（`allCharaList` は読むたびに新しい List を作るので、IMGUI のイベントごとに読まない） |
| `GetSettings(maid)` | `_store.Get(maid.status.guid)` |
| `SetEnabled`・`NotifyGroupChanged`・`NotifyTargetsChanged`・`NotifyEyeChanged` | 設定へ書き（`SetEnabled` のみ）、`_store.MarkDirty(guid, Time.realtimeSinceStartup)` |
| `GetConvertedCount` | `0` |
| `IsScleraFound` | `false` |
| `GetSlotCategories(maid, group)` | 移植元 `MToonMaidPlugin.GetSlotCategories` と同じ（今着けているスロットの `Category` のうち `PartGroupRules.GetGroup` が `group` のものに、除外中のものを足して名前順）。`GameCompat.CollectSkins` は `CharacterSlots.CollectSkins` に替える |

ギアメニュー・Unity の版の確認・URP の確認・シェーダーの読み込み・`Camera.onPreCull`・コントローラーは入れない。

- [ ] **Step 6: テストとビルドが通ることを確かめる**（件数を `docs/progress.md` に反映）

- [ ] **Step 7: コミット**（`feat(ui): ウィンドウと開閉キーを足す`）

---

### Task 5: 実機確認と記録

**Files:**
- Create: `docs/crc-porting-notes.md`
- Modify: `docs/progress.md`

- [ ] **Step 1: 配備して起動する**

crc3d3-devbridge:restart-verify スキルに従う（ゲームを終了 → `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true` → 本体を直接起動 → `D:\CRC 3D 3\SaveData\` で更新日時が最も新しいスロットをロード）。**起動中のゲームを終了する前に、ユーザーへ確認する。**

- [ ] **Step 2: 次を確かめる**

| 確認 | 方法 | 期待 |
|---|---|---|
| 読み込み | `tail_log` | 「CRC3D3.MToonMaid.Plugin 0.1.0 を読み込みました」が出て、例外が無い |
| 同梱プリセットの配備 | ファイル | `BepInEx\config\MToonMaid\Presets\デフォルト.xml`、`EyePresets\{デフォルト,サンプル}.xml` がある |
| ウィンドウの開閉 | **実際のキー入力 `Alt+M`** を送り（表示フラグの直接の書き換えでは代用しない。送れない場合はユーザーに押してもらう）、`list_imgui_windows`・`screenshot`。押しっぱなしで開閉を繰り返さないことも見る | 「MToonMaid」のウィンドウが出る。シェーダーなしのラベルが出て、その下にキャラのコンボとタブが出る |
| キャラ一覧 | `screenshot` と `eval_csharp`（`CharacterList.Collect` の結果） | 名前のあるキャラだけ（スロット 0 では 関谷 渚沙・内海 苺・篠原 鳴海・関谷 佳奈・レセプションキャスト・コンシェルジュのうち表示中のもの）。モブと男性は出ない |
| 設定の保存 | 「MToon にする」を ON にして数秒待つ | `BepInEx\config\MToonMaid\<guid>.xml` ができ、`enabled` が true。見た目は変わらない |
| プリセット | プリセットタブで「デフォルト」を適用し、別名で保存 | 例外が無く、`Presets\<名前>.xml` ができる |
| 読み直し | ウィンドウとキャラのコンボを開いたまま、同じスロットをもう一度ロード | ウィンドウが例外を出さず、同じキャラの設定が引き当たる（ON のまま） |
| ディスクからの復元 | ゲームを再起動して同じスロットをロード（メモリ上のキャッシュではなく XML から読む経路） | 同じキャラが ON のまま、変えた値が残っている |
| 入力の抑止 | ウィンドウの上でドラッグ・ホイール | カメラが動かず、裏のゲーム UI が押されない。閉じると戻る |
| キーの衝突 | `Alt+M` | ゲームの地図（`M`）が開かない |
| FieldTweaks との併用 | FieldTweaks の開閉キーの設定値と有効・無効を記録したうえで、両方のウィンドウを開き、片方だけ閉じる | 残ったウィンドウの上でカメラ・ゲーム UI の入力が止まったまま。両方閉じると戻る。結果を `docs/crc-porting-notes.md` に書く |

確認の前に `BepInEx\config\MToonMaid.xml` と `BepInEx\config\MToonMaid\` の中身を控える（スクラッチのフォルダへコピー）。確認の後は、今回新しくできたファイルだけを消し、前からあったファイルは控えの内容へ戻す。

- [ ] **Step 3: 記録する**

`docs/crc-porting-notes.md` に、設計書 3 章の表のうちこの段階で使った事実と、実機確認で新しく分かったことを書く。`docs/progress.md` の現在地を「第 1 段階 完了」にし、テスト件数を合わせる。

- [ ] **Step 4: code-review スキルでリポジトリ全体をレビューし、指摘を直してコミット**

---

## 第 1 段階でやらないこと

シェーダー・AssetBundle・マテリアルの置き換え、`unity/` プロジェクト、瞳の色の編集、README、リリース用スクリプト。それぞれ `docs/roadmap.md` の段階 2〜7 で扱い、段階ごとに計画を書く。

## レビュー却下メモ

- 保存に失敗したときの再試行間隔と、フォルダを作れないときの例外の扱いを決めて検証を足す（P9） — 移植元 `MaidSettingsStore` と同じ挙動で、第 1 段階は移植元のコピーが範囲。挙動を変えるなら別の変更として扱う
- 窓の処理で例外が出た後に入力が戻ることを実機で確かめる（P6 の一部） — 実機で例外を安全に起こす手段が無い。`Update`・`OnGUI`・`LateUpdate`・`OnSceneLoaded` を同じ保護で囲む指示と、code-review での確認にとどめる（未確認のまま見送り）
