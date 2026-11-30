# MTEUtilsCrc

UI 基盤の MTEUtils は、リポジトリ直下のサブモジュール `MTEUtils`（`kidonaru/COM3D2.MTEUtils`）から、csproj に列挙したファイルだけをリンクして使う。
ここにあるのは、サブモジュールの中で CRC 3D 3 ではコンパイルできないファイルの代わり。名前空間は上流と同じ `COM3D2.MotionTimelineEditor`。

| ファイル | 代わりにしている上流のファイル | 上流との違い |
|---|---|---|
| `MTEUtils.cs` | `MTEUtils.cs` | COM3D2 のゲーム API に触るメンバーを除いた。ログの出力先 `logOutput` の既定は「何もしない」で、`Plugin.Awake` が BepInEx のロガーへ差し替える。`PluginName` が取り除く接頭辞は `CRC3D3.` |
| `HostClients.cs` | すべての `*Client.cs` | CRC には連携先のプラグイン（SceneEditor・MotionTimelineEditor・InputRemapper）が無い。同じ公開シグネチャで、他プラグインを探さず、「相手が居ない」ときに上流が返す値だけを返す |

## 複製元

3 ファイルとも `CRC3D3.FieldTweaks` の `src/MTEUtilsCrc/` にある同名のファイルから複製した。

| 足したメンバー | 挙動 |
|---|---|
| `MTEUtils.OpenDirectory(string path)` | 上流 `MTEUtils/MTEUtils.cs` と同じく、空なら何もしない。フルパスへ変換し、ファイルなら Explorer で選択、フォルダなら Explorer で開く。存在しなければ警告を出す。デバッグログの文言は日本語にした |

サブモジュールを進めたときは、リンクしているファイルがここに無いメンバーを呼んでいないかをビルドで確かめ、足りないものをここへ足す。
