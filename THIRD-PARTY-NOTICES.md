# Third-Party Notices

CRC3D3.MToonMaid.Plugin は、以下の第三者のソフトウェアを含むか、それをもとにしています。

## プラグインのソースコード

### COM3D2.MTEUtils

- 出典: https://github.com/kidonaru/COM3D2.MTEUtils
- 対象（どちらも DLL に含まれます）:
  - サブモジュール `MTEUtils/` から csproj でリンクしたファイル（ウィンドウの UI 基盤）
  - `src/MTEUtilsCrc/`: MTEUtils のうち CRC 3D 3 で動かないファイルを書き直したもの（下の CRC3D3.FieldTweaks から複製）
- ライセンス: MIT License（全文はこのファイルの末尾。`MTEUtils/LICENSE` と同じ）
- Copyright (c) 2026 kidonaru

### COM3D2.MToonMaid.Plugin

- 出典: https://github.com/kidonaru/COM3D2.MToonMaid.Plugin
- 対象: `src/` の設定・プリセット・ウィンドウ・計算部分と、`unity/Assets/Shaders/MToonMaid/` のシェーダー
- 本プラグインの移植元で、作者が同じ

### CRC3D3.FieldTweaks

- 出典: https://github.com/kidonaru/CRC3D3.FieldTweaks
- 対象: `src/MTEUtilsCrc/`（上の COM3D2.MTEUtils のうち CRC 3D 3 で動かないファイルを書き直したもの）
- 作者が同じ

## 同梱のシェーダー（DLL に埋め込んだバンドル）

### UniVRM（MToon10）

- 出典: https://github.com/vrm-c/UniVRM
- 対象: `unity/Assets/Shaders/MToon10/` のシェーダー（URP 用に改変）と、それを含むシェーダーバンドル
- ライセンス: MIT License（全文は同梱の `LICENSE-UniVRM.txt`）
- Copyright (c) 2020 VRM Consortium / Copyright (c) 2018 Masataka SUMI for MToon

## COM3D2.MTEUtils のライセンス全文

```
MIT License

Copyright (c) 2026 kidonaru

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
