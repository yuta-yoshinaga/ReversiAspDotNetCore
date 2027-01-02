# ReversiAspDotNetCore

[![CI](https://github.com/yuta-yoshinaga/ReversiAspDotNetCore/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/yuta-yoshinaga/ReversiAspDotNetCore/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/yuta-yoshinaga/ReversiAspDotNetCore)](https://github.com/yuta-yoshinaga/ReversiAspDotNetCore/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

ブラウザで遊べるリバーシです。ルールの判定と CPU の思考は、C# と ASP.NET Core で書いたサーバーが行います。

**[遊んでみる](https://reversiaspdotnetcore.onrender.com/)**（しばらくアクセスがないとサーバーが止まるため、最初の表示に時間がかかることがあります）

<img src="docs/images/board.png" alt="対局中の画面" width="480">

## できること

- CPU との対戦（弱い・普通・やや強い・強い、先手か後手を選択）と、1 台での二人対戦
- 6×6 から 16×16 までの盤
- 置ける場所と、裏返せる石の数の表示（アシストモード）
- 直前に置かれた石の印
- 棋譜の表示（「記録」で見られます）
- 「待った」で手を戻せます。CPU との対局では自分の番まで戻り、使った対局は戦績に数えません
- 対局の再開。ページを再読み込みしても、サーバーが再起動しても、同じブラウザなら続きから遊べます
- CPU の強さごとの戦績（最後まで打った対局を数えます。「待った」を使った対局は対象外です）
- キーボードでの操作。盤の上では矢印キーで動き、Enter で石を置きます
- ゲームの速さと、終了時のアニメーションの切り替え
- 石、マス、枠線の色と、17 種類のテーマの変更

設定と戦績はブラウザに保存されます。色・テーマ・アシスト・速さ・終了アニメーションは、対局中でも変えられます。相手・強さ・手番の色・盤の大きさを変えると、新しい対局が始まります（対局中なら、先に確認します）。打ちかけの対局はブラウザの Cookie に 30 日間残り、終わった対局は残りません。

## 動かし方

Docker が必要です。

```sh
git clone https://github.com/yuta-yoshinaga/ReversiAspDotNetCore.git
cd ReversiAspDotNetCore
docker build -t reversiaspdotnetcore .
docker run --rm -e PORT=8080 -p 8080:8080 reversiaspdotnetcore
```

<http://localhost:8080/> を開きます。.NET 10 の SDK はイメージを作るときに取得されるので、手元に入れる必要はありません。

## 仕組み

ブラウザは、押されたマスの座標をサーバーに送ります。サーバーは石を置けるかを判定し、CPU の手まで進めて、描画の指示を JSON で返します。対局はサーバーのメモリ上のセッションに保存します。

| 場所 | 役割 |
|---|---|
| `ReversiAspDotNetCore/ReversiController.cs` | 画面からの命令の入口 |
| `ReversiAspDotNetCore/Startup.cs` | セッションと静的ファイルの設定 |
| `ReversiAspDotNetCore/Model/MyReversi.cs` | 盤の状態とリバーシのルール |
| `ReversiAspDotNetCore/Model/ReversiPlay.cs` | 対局の進行と CPU |
| `ReversiAspDotNetCore/wwwroot/` | 画面（HTML、CSS、jQuery）。[reversigo](https://github.com/yuta-yoshinaga/reversigo) と共通で、直すときは reversigo 側を直します |

クラスとメソッドの説明は [API ドキュメント](https://yuta-yoshinaga.github.io/ReversiAspDotNetCore/) で読めます。`develop` にマージするたびに更新されます。

## ほかの版

同じリバーシを、ほかの言語でも作っています。

[Go](https://github.com/yuta-yoshinaga/reversigo) ／ [Rust](https://github.com/yuta-yoshinaga/reversirust) ／ [Zig](https://github.com/yuta-yoshinaga/reversizig) ／ [Kotlin](https://github.com/yuta-yoshinaga/reversikotlin) ／ [Swift](https://github.com/yuta-yoshinaga/reversiswift) ／ [Haskell](https://github.com/yuta-yoshinaga/reversihaskell) ／ [Elixir](https://github.com/yuta-yoshinaga/reversielixir) ／ [Ruby](https://github.com/yuta-yoshinaga/reversiruby) ／ [PHP](https://github.com/yuta-yoshinaga/reversiphp) ／ [Python](https://github.com/yuta-yoshinaga/ReversiPython) ／ [Java](https://github.com/yuta-yoshinaga/reversijava) ／ [Spring Boot](https://github.com/yuta-yoshinaga/reversispring) ／ [Node.js](https://github.com/yuta-yoshinaga/reversinodejs) ／ [C](https://github.com/yuta-yoshinaga/reversic) ／ [C++](https://github.com/yuta-yoshinaga/reversicplusplus) ／ [D](https://github.com/yuta-yoshinaga/reversid) ／ [Objective-C](https://github.com/yuta-yoshinaga/reversiobjectivec) ／ [COBOL](https://github.com/yuta-yoshinaga/reversicobol)

4 色で遊ぶ版もあります: [Java](https://github.com/yuta-yoshinaga/reversi4colorjava) ／ [PHP](https://github.com/yuta-yoshinaga/reversi4colorphp)

PC に入れて遊ぶアプリもあります。

2 色: [Electron（Windows・Mac・Linux）](https://github.com/yuta-yoshinaga/electron_reversi) ／ [WPF（Windows）](https://github.com/yuta-yoshinaga/reversiwpf) ／ [Windows Forms（Windows）](https://github.com/yuta-yoshinaga/reversiform)

4 色: [Electron（Windows・Mac・Linux）](https://github.com/yuta-yoshinaga/electron_reversi4color) ／ [WPF（Windows）](https://github.com/yuta-yoshinaga/reversi4colorwpf) ／ [Windows Forms（Windows）](https://github.com/yuta-yoshinaga/reversi4colorform)

## 開発

| コマンド | 内容 |
|---|---|
| `bash scripts/test.sh` | テスト |
| `bash scripts/lint.sh` | 静的解析（警告をエラーとしてビルド） |
| `bash scripts/hooks-test.sh` | 開発用スクリプトのテスト |

.NET 10 の SDK がなければ Docker で動きます。ほかのコマンドと開発の決まりは [CLAUDE.md](CLAUDE.md) にあります。変更は `develop` 向けの Pull Request で送ってください。

| ブランチ | 反映先 |
|---|---|
| `develop` | なし。Pull Request ごとに、CI が本番と同じ手順でイメージを作って動作を確かめます |
| `master` | [本番環境](https://reversiaspdotnetcore.onrender.com/)。[Release](https://github.com/yuta-yoshinaga/ReversiAspDotNetCore/releases) も作られます |

## コントリビューション

コントリビューション歓迎です！手順は [CONTRIBUTING.md](CONTRIBUTING.md) を参照してください。

1. Fork する
2. `develop` からブランチを作る (`git switch -c feat/amazing-feature`)
3. コミットする (`git commit -m 'feat: add amazing feature'`)
4. push する (`git push origin feat/amazing-feature`)
5. `develop` へ Pull Request を送る

## ライセンス

[MIT](LICENSE)
