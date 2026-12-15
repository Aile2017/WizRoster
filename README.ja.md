# WizRoster

[English](README.md) | 日本語

UCSD p-System 版 Wizardry #1〜#3 のキャラクタ編集ツール(Windows / C# WinForms / .NET 10)。

ディスクイメージの中の `SCENARIO.DATA` から、キャラクタ 20 人分と、アイテム・呪文などのマスタデータを読み、編集して書き戻す。
ファイルの場所は p-System のディレクトリから、データの位置は `SCENARIO.DATA` の目次から求めるので、機種ごとの固定の位置は持たない。

![WizRoster の画面(Apple II 版 #1 のユーザーディスクを開いたところ)](docs/images/screenshot.ja.png)

## 対応するディスク

| 機種 | イメージ | シナリオ |
|---|---|---|
| PC-98 | FDI | #1 狂王の試練場 / #2 ダイヤモンドの騎士 / #3 リルガミンの遺産 |
| PC-DOS | 生イメージ(WIZDOS 用 `.DSK`、マスターディスクの `.img`) | 同上 |
| MSX2 | 720KB 生イメージ | 同上 |
| Apple II | 140KB `.dsk`(DOS 3.3 順) | 同上 |
| PC-8801 | D88 | 同上 |

## 主な機能

- 20 人分をタブで切り替えて編集(基本の値、能力値、セービングスロー、毒、持ち物、呪文、そのほかの項目の生の値)
- アイテム・呪文・種族などの名前は、開いたディスクから読む
- ゲームのルールに合わない点を警告(職業の条件、装備できない職業、経験値とレベルの関係など)
- スロット間のコピー・入れ替え、1 人分の書き出し・読み込み(`.wchr` / `.json`)
- ボルタック商店の在庫数の編集
- アイテム・モンスター・宝の表の一覧と、1 件ごとの編集(フォーム。保存は変えたバイトだけを書く)。モンスターの出現する階と宝、アイテムの入手先も出す
- 迷宮の地図(壁・扉・玄室・特殊なマス・メッセージ。読み取り専用)
- PC-98 版は漢字の名前も扱える
- 英語と日本語の画面(Windows の表示言語に合わせる。「ファイル → 設定」でフォントと一緒に変えられる)
- 保存の前に元のファイルを `.bak_日時` として残す

## 画面

ゲームのディスクを開いたところの画面例。写っているゲームのデータと絵(モンスターの絵など)は、このツールの説明のために引用したもので、著作権は各権利者にある。

アイテム一覧(MURAMASA BLADE を選んだところ):

![アイテム一覧](docs/images/items.ja.png)

モンスター一覧(HIGHWAYMAN を選んだところ):

![モンスター一覧](docs/images/monsters.ja.png)

迷宮の地図(地下 1 階):

![迷宮の地図](docs/images/maze.ja.png)

## 使い方

[Releases](https://github.com/Aile2017/WizRoster/releases) から zip をダウンロードして `WizRoster.exe` を起動する(64 ビットの Windows 10・11)。
`WizRoster-<バージョン>-win-x64.zip` はそのまま動く。小さい `...-runtime-required.zip` は [.NET 10 デスクトップランタイム](https://dotnet.microsoft.com/download/dotnet/10.0) が必要。
zip の中の `README.ja.txt` に基本的な使い方がある。ゲームのデータは入っていない。

ソースから動かすとき:

```
dotnet run --project src/WizRoster -- <イメージのパス>
```

ファイルはメニュー・ドラッグ&ドロップでも開ける。エミュレータがイメージを開いている間は保存しないこと。
単体の exe と配布用のパッケージの作り方は [docs/spec/02-design.md](docs/spec/02-design.ja.md) を参照。

## ドキュメント

- [docs/README.md](docs/README.ja.md): 目次
- ディスクの解析結果: [docs/analysis/](docs/analysis/)(イメージの形式、`SCENARIO.DATA`、キャラクタ・アイテムのレコード、`ASCII.KRN`、ゲーム本体の解析)
- プログラムの仕様: [docs/spec/](docs/spec/)(画面と機能、構成とつくり)

## 構成

- `src/WizRoster.Core`: ディスクイメージ・シナリオ・キャラクタの読み書き(画面に依存しない)
- `src/WizRoster`: WinForms の画面
- `tests/WizRoster.Tests`: xUnit のテスト(手元の実イメージがあれば使う。clone に含まれないファイルは [docs/spec/03-local-files.md](docs/spec/03-local-files.ja.md) を参照)
- `tools/pcode`: ゲーム本体の p-code を調べる Python スクリプト
- `tools/msxpics`: MSX2 版のモンスターの絵を PC-98・PC-8801 版のイメージに移すツール

## ライセンス

[MIT License](LICENSE)。Wizardry は各権利者の商標で、このプロジェクトは権利者とは関係ない。ゲームのデータは含まない。画面例に写っているゲームのデータと絵の著作権は各権利者にある。
