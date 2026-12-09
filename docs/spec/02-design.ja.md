# 02. 構成とつくり

[English](02-design.md) | 日本語

## 1. プロジェクト

| プロジェクト | 内容 |
|---|---|
| `src/WizRoster.Core`(.NET 10 クラスライブラリ) | ディスクイメージ・UCSD ディレクトリ・`ASCII.KRN`・`SCENARIO.DATA`・キャラクタの読み書き。画面に依存しない |
| `src/WizRoster`(.NET 10 WinForms) | 画面 |
| `tests/WizRoster.Tests`(xUnit) | テスト |
| `tools/pcode/`(Python) | ゲーム本体の p-code を調べるスクリプト(アプリとは独立) |

## 2. 主なクラス(WizRoster.Core)

| 名前空間 | クラス | 役割 |
|---|---|---|
| `Disk` | `IBlockImage` | 512 バイトのブロックの読み書き。書き込み禁止、ディスクの番号・名前(D88) |
| | `LinearImage` | ブロックが連続しているイメージ(FDI、生イメージ、MSX2 など)。先頭の位置を持つ |
| | `AppleDosOrderImage` | Apple II の DOS 3.3 順 `.dsk`(セクタの並べ替え) |
| | `TrackImage` | トラック順に保存された PC-DOS のマスターディスクのイメージ(裏面が逆順の 320KB、720KB イメージに入った 640KB ディスク) |
| | `D88Disk`、`D88Image` | D88 の解析と、ディスク 1 枚のブロックの読み書き |
| | `ImageLoader` | 形式を判別し、`SCENARIO.DATA` を含むボリュームの候補を返す |
| `Ucsd` | `UcsdDirectory` | ディレクトリ(ブロック 2〜5) |
| `Krn` | `KrnMessageFile` | `ASCII.KRN` の索引と復号、略記の展開。`KANJI.KRN`・`KANA.KRN`(シフト JIS)も同じ形式で読む |
| `Scenario` | `ScenarioFile` | 目次、レコードの位置、アイテム・呪文名・経験値の表・名前の読み込み、キャラクタの読み書き |
| | `EditableRecords<T>` | アイテム表・モンスター表・宝の表の編集用の作業コピー。変えた項目のバイトだけを書き、保存では保存時と違うバイトだけをイメージに書く(`ScenarioFile.SetItem`・`SetMonster`・`SetReward`・`WriteRecordEdits`) |
| | `NameTables` | 種族・職業・状態・属性の名前(`ASCII.KRN` → 目次 → 既定) |
| | `EncounterInfo` | モンスターの出現する階と宝、アイテムの入手先の説明 |
| | `MazeInfo` | 迷宮のマスの説明(特殊なマスの種類、メッセージの種類) |
| | `MazeMessages` | 迷宮のメッセージ(`SCENARIO.MESGS`、`ASCII.KRN`・`KANJI.KRN`・`KANA.KRN`) |
| `Model` | `Character` | 208 バイトのレコード。値は `Raw` に直接読み書きする(不明な項目もそのまま残る) |
| | `ItemDef`、`SpellDef` | アイテム・呪文の定義 |
| | `MonsterDef`、`RewardDef`、`MazeLevel` | モンスター、宝の表、迷宮の 1 階(壁・玄室・特殊なマス・出現の範囲) |
| | `ExperienceTable` | 経験値の表 |
| | `CharacterRules` | 警告の判定 |
| | `ValueRanges` | 入力の範囲(画面・JSON・警告で共通) |
| | `GameNames`、`RawFields`、`WizBytes` | 既定の名前・説明、「その他」欄の項目、データ型の読み書き |
| `IO` | `CharacterFile` | `.wchr` / `.json` の書き出しと読み込み(JSON の範囲チェック) |
| (ルート) | `RosterDocument` | 開いているイメージ 1 つ分の編集状態(20 人の作業用コピー、変更の有無、保存) |
| | `GameInfo` | 機種とシナリオの判別 |
| `Localization` | `L` | 画面の言語の文字列(`L.T("English")`、`L.F("... {0}", 値)`)。英語の文字列そのものがキーで、`Strings.ja.resx` が日本語を返す。訳がなければ英語のまま出す |

画面(WizRoster): `MainForm`(メニュー・タブ・ステータスバー)、`CharacterEditor`(1 人分の編集。20 個のタブで 1 つを使い回す)、
`ItemListEditor`(持ち物の一覧表)、`GameDataDialog`(アイテム・モンスター・迷宮・宝の表のタブ)、`MazeView`(迷宮の地図)、
`RecordEditPanel<T>`・`ItemEditPanel`・`MonsterEditPanel`・`RewardEditPanel`(アイテム・モンスター・宝の表 1 件の編集フォーム)、`BoltacStockDialog`、`SlotPickerDialog`、`UiHelpers`、
`AppSettings`・`SettingsDialog`(`%AppData%\WizRoster\settings.json` の言語とフォント。環境変数 `WIZROSTER_SETTINGS` で別のファイルを指せる)。

### 2.1 画面の文字列

- 画面の文字列は、すべてコードに英語で書いて `L.T` / `L.F` を通す。文字列を足したり変えたりしたら、日本語を `src/WizRoster.Core/Localization/Strings.ja.resx` にも足す(キーは英語の文字列。`{0}` などは同じにする)。
- 言語とフォントは、`Program.Main` でウィンドウを作る前に決める(`L.Language`、`Application.SetDefaultFont`)。動いている間は変えない。
- 迷宮のメッセージの言語の識別子(`MazeMessages.English` / `Kanji` / `Kana`)は訳さず、表示は `MazeMessages.DisplayName` で行う。
- `LocalizationTests` が、`src` のすべての `L.T` / `L.F` の文字列に日本語の訳があることと、`{0}` などが合っていることを確かめる。ほかのテストは英語の文字列で確かめる。

## 3. 開くときの流れ

1. `ImageLoader.OpenCandidates` が、ファイルの形式から読み方の候補を作る。
   - D88 なら、ディスクごとに D88 の候補だけを作る(連続したイメージとして扱うとセクタの見出しを壊すため)。
   - FDI ならヘッダとシリンダ 0 を飛ばした位置、140KB なら Apple II の DOS 3.3 順、9 番目のセクタがすべてダミーの 720KB なら PC-DOS の 640KB の並び、それから先頭 0 の生イメージ、320KB ならその後に PC-DOS #1 のマスターディスクの並び(裏面が逆順)。
   - 最後に、ファイル名 `SCENARIO.DATA` を探してディレクトリの位置から先頭を逆算した候補(MSX2 など)。
2. 各候補でディレクトリを読み、`SCENARIO.DATA` があるものを返す。
3. `RosterDocument.Open` が、候補ごとに `ScenarioFile` を作り、目次まで正しく読めた最初のものを採用する(古いディレクトリの写しを避けるため)。
   D88 はディスクごとに 1 つ採用し、キャラクタの入っているディスクを選ぶ。
4. `ScenarioFile` が、目次 → アイテム(78 / 46 バイト。名前がなければ `ASCII.KRN`)→ 呪文名(表を探す。壊れていれば `ASCII.KRN`)→ 経験値の表 → 名前、の順に読む。
5. `GameInfo.Identify` が、ディレクトリのファイル構成とアイテム数から機種とシナリオを決める。

## 4. 保存の流れ

1. 書き込み禁止のディスクなら止める。
2. 20 人分のレコードを、イメージのバイト列の該当ブロックに書き込む(`IBlockImage.WriteBlock` 経由。Apple II・D88 はセクタ単位に分けて書く)。
3. 保存先が既にあれば `<名前>.bak_日時` にコピーする。
4. `<名前>.tmp` に書いてから、保存先に置き換える。

## 5. テスト

```
dotnet test
```

手元の実イメージがあればそれを使い、なければ何もせずに通す。
イメージは repo 直下の `media/` に機種ごとのフォルダで置く(git 管理外)。テストのコードには `media/` からの相対パスを書き、起動時に作業フォルダを `media/` にする(`tests/WizRoster.Tests/TestMedia.cs`)。
`media_org/`(同じ構成で置いた未変更のイメージ)もあれば、テストは `media/` の代わりにそちらを使う。`media/` のイメージはプレイや編集で変わっていることがあるため。
`media/` の場所は環境変数 `WIZROSTER_MEDIA` で変えられる。主なイメージは 1 枚ずつ次の環境変数でも変えられる。

| フォルダ | 中身 |
|---|---|
| `media/Apple II/` | `APL2_Wizardry I - Proving Grounds of the Mad Overlord (Game Disk).dsk` など |
| `media/PC/WIZDOS/` | `WIZn.DSK`・`SAVEn.DSK` |
| `media/MSX/` | `MSX_Wizardry I - Proving Grounds of the Mad Overlord (Game Disk).dsk` など |
| `media/NEC PC-8801/` | `PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88` など |
| `media/NEC PC-8801/_bak/` | PC-88 版 #1〜#3 の、絵を MSX の絵に差し替える前の元のイメージ(`MonsterPictureTests` が使う) |
| `media/NEC PC-9801/` | `PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi` など |

| 環境変数 | 指すもの |
|---|---|
| `WIZROSTER_PC98` | PC-98 版 #1 の FDI |
| `WIZROSTER_APPLE2` | Apple II 版 #1 のシナリオディスク(User Disk の `.dsk`) |
| `WIZROSTER_PCDOS` | PC-DOS 版 #1 の保存ディスク(`SAVE1.DSK`) |
| `WIZROSTER_MSX` | MSX2 版 #1 のディスク(`.dsk`) |
| `WIZROSTER_PC88` | PC-8801 版 #1 の D88 |

機種・シナリオの判別、#2・#3、名前、経験値、セービングスローのテストは、テストのコードに書いた場所の #1〜#3 のイメージを直接使う(読み込みだけ)。
保存のテストは、イメージを一時フォルダにコピーしてから行う。

## 6. ビルドと配布

```
dotnet build
dotnet run --project src/WizRoster -- <イメージ>
```

単体の exe を作る(出力先の `publish/` は `.gitignore` で除外):

```
# .NET ランタイム込み(約 49 MB。どの Windows でも動く)
dotnet publish src/WizRoster -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish\standalone

# ランタイム別(約 0.6 MB。.NET 10 デスクトップランタイムが必要)
dotnet publish src/WizRoster -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o publish\runtime-required
```

### 6.1 配布用のパッケージ

`tools/package/package.ps1 -Version <バージョン>` で 2 つの exe をビルドし、`dist/`(`.gitignore` で除外)に zip を 2 つ作る。どちらにも exe と使い方のテキスト `README.txt`・`README.ja.txt`(`tools/package/` にある。BOM 付き UTF-8)が入る。

- `WizRoster-<バージョン>-win-x64.zip`: .NET ランタイム込み
- `WizRoster-<バージョン>-win-x64-runtime-required.zip`: .NET 10 デスクトップランタイムが必要

バージョンは exe のファイルバージョンに入る。

`.github/workflows/release.yml` が GitHub Actions(windows-latest)でテストとこのスクリプトを実行する。
タグ `v<バージョン>` を push すると、2 つの zip を付けた GitHub のリリースができる。

```
git tag v1.0.0
git push origin v1.0.0
```

Actions のページの「Run workflow」は zip を作るだけで、実行結果の成果物(artifact)として残す。
GitHub にはディスクイメージが無いので、イメージを使うテストはそこでは何もせずに終わる。

環境変数 `Platform=x64` が設定されている環境では、`dotnet build` の出力が `bin\x64\Debug\…` と `bin\Debug\…` に分かれることがある。
