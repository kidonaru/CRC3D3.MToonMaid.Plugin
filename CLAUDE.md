# CRC3D3.MToonMaid.Plugin

COM3D2.5 版 `COM3D25.MToonMaid.Plugin` を CRC 3D 3（URP）へ移植するプロジェクト。GitHub で公開する前提。
親ディレクトリの `D:\CRC 3D 3\work\CLAUDE.md` も適用される。

## どこに何があるか

| ファイル | 役割 |
|---|---|
| `docs/superpowers/specs/2026-12-01-mtoon-maid-port-design.md` | 設計書。判断に迷ったらこれを最優先にする |
| `docs/superpowers/plans/2026-12-01-phase1-foundation.md` | 第 1 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase2-core.md` | 第 2 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase3-game-expressions.md` | 第 3 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase4-appearance.md` | 第 4 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase5-hair-face.md` | 第 5 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase6-eyes.md` | 第 6 段階の実装計画 |
| `docs/superpowers/plans/2026-12-01-phase7-finish.md` | 第 7 段階の実装計画 |
| `docs/roadmap.md` | 全 7 段階の範囲と完了条件 |
| `docs/progress.md` | 現在地の台帳。作業の前に読み、作業の後に更新する |
| `src/Plugin.cs` | BepInEx の起動処理とログの接続 |
| `src/MTEUtilsCrc/` | FieldTweaks から複製した CRC 用の互換層 |
| `MTEUtils/` | 上流サブモジュール。必要なファイルだけ csproj でリンクする |
| `assets/Config/` | 同梱プリセット。配備時に config 配下へ、配備先に無いものだけコピーする（ユーザーが同名で上書き保存したものを戻さない） |
| `docs/crc-porting-notes.md` | 実機で分かった CRC 固有の事情 |
| `docs/loop.md` | `/loop` で第 7 段階まで進めるときの 1 回分の手順 |

## コマンド

- ビルド: `dotnet build -p:GameDir="D:\CRC 3D 3"`
- テスト: `dotnet test tests/CRC3D3.MToonMaid.Plugin.Tests -p:GameDir="D:\CRC 3D 3"`
- 配備: `dotnet build -p:GameDir="D:\CRC 3D 3" -p:Deploy=true`（ゲーム停止中のみ。配備先は `BepInEx\plugins\CRC3D3.MToonMaid.Plugin\`。同梱プリセットはその下の `MToonMaid\`）

## 決まり

- 作業場所は `D:\CRC 3D 3\work\CRC3D3.MToonMaid.Plugin`。git worktree を使わず、ブランチ `main` で直接作業する
- 移植元 `W:\COM3D2_5\work\COM3D25.MToonMaid.Plugin`（コミット `ec1a662`）と `CRC3D3.FieldTweaks` は読むだけ
- 名前空間は `CRC3D3.MToonMaid.Plugin`。MTEUtils 由来は `COM3D2.MotionTimelineEditor` のままにする
- 設定・プリセット XML の要素名と値の意味は移植元から変えない。要素の追加は可。移植元の `Presets`・`EyePresets` を読めるようにする
- 設定の場所は `BepInEx\config\MToonMaid.xml` と `BepInEx\config\MToonMaid\`（キャラごとの設定）。プリセットは `BepInEx\plugins\CRC3D3.MToonMaid.Plugin\MToonMaid\` の下の `Presets\`・`EyePresets\`
- `toggleWindow` の既定は `Alt+M`。開閉はホットキーだけにする
- 対象は `GameMain.CharacterManager.allCharaList` のうち女性（`!boMAN`）、`status` が `CRC.Status.MaidStatus`、体が読み込み済みで表示中のキャラだけ
- 移植元 README の機能一覧をすべて移植し、ゲーム独自の表現を維持する。OFF またはプラグインの除去でゲーム本来の見た目へ完全に戻す
- UniVRM 由来のシェーダーは MIT ライセンス。導入時には `LICENSE-UniVRM.txt` を同梱する
- コードのコメントとログは日本語。関数内のコメントは `// <却下した案>は採らない。<採ると起きる問題>` の形にする。移植元のコメントもコピー時に直すか消す
- コミットには commit スキルを使う。実機確認ではセーブをロードするだけで、ゲーム内ではセーブしない

## ユーザーが事前に許可したこと（2026-12-01）

- 実機確認のために、起動中の CRC 3D 3 を**確認なしで終了・再起動**し、DLL を配備してセーブをロードしてよい
- plan-review・code-review は確認を待たずに進めてよい
- `/loop` では第 7 段階まで止まらずに進めてよい。止まるのは `docs/loop.md` の停止条件に当たったときだけ

## してはいけないこと

- ユーザーの指示のないリモート作成・`git push`・GitHub Releases への公開
- 移植元や参照用の他リポジトリの変更
- 逆コンパイルしたゲームのソース・逆アセンブルしたゲームのシェーダーの取り込み
- ゲームの URP アセット・レンダラー機能・セーブデータの恒久的な書き換え
- MToon を一度も有効にしていないキャラや背景の見た目・負荷を変えること
- 男性キャラ・名前の無いモブの置き換え、COM3D2 / COM3D2.5 との同一バイナリ・同一リポジトリ化
- CRC に無いギアメニュー・SceneEditor・MotionTimelineEditor との連携の追加
- 再現が難しい機能をユーザーに確認せず外すこと。判断が必要なものは `docs/progress.md` に記録する
