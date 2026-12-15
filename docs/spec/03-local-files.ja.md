# リポジトリに含まれないファイル

[English](03-local-files.md) | 日本語

テストとツールの一部は、clone しても手に入らないファイルを前提にしている。主なものはゲームのディスクイメージで、著作物なので配布していない。
**WizRoster のビルドと起動には、どれも必要ない**。WizRoster で開くイメージだけ、各自で用意する。

## 1. 何に何が必要か

| すること | clone のほかに必要なファイル | ないとき |
|---|---|---|
| ビルド、WizRoster の起動、`tools/package/package.ps1` | なし | — |
| WizRoster でディスクを編集する | 編集したいイメージ(場所・名前は自由) | — |
| `dotnet test` | 2 章の 21 個のイメージ | イメージのフォルダがなければ、イメージを使うテストはスキップされ、残りは動く。一部のイメージしかないと**失敗する**(2.2) |
| `tools/msxpics`(`dotnet run`) | 引数で渡すイメージ(場所・名前は自由) | エラー |
| `tools/msxpics/switch-pictures.ps1` | `media/` と `media_org/` の、決まった名前のイメージ(3 章) | 警告かエラー |
| `tools/pcode`(`wizpcode.py`・`d6502.py`・`dz80.py`) | 引数で渡すイメージかコードのファイル(場所・名前は自由) | エラー |
| `tools/pcode/test_pcode.py` | なし | — |

ソフトウェア: .NET 10 SDK(WinForms のアプリは Windows のみ)、`.ps1` のスクリプトには PowerShell 7(`pwsh`)、`tools/pcode` には Python 3(標準ライブラリだけ)。
テストの NuGet パッケージはビルドのときに自動でダウンロードされる。
`docs/analysis/` に出てくる `ndisasm` と capstone は解析に使っただけで、ここのスクリプトからは呼ばない。

## 2. テスト用のイメージ

### 2.1 置き場所と名前

リポジトリ直下の `media_org/` か `media/` に、次の名前のとおりに置く。どちらのフォルダも `.gitignore` で除外している。

```
media_org/  (または media/)
├─ Apple II/
│   ├─ APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk
│   ├─ APL2_Wizardry II - Knight of Diamonds (User Disk).dsk
│   └─ APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk
├─ MSX/
│   ├─ MSX_Wizardry I - Proving Grounds of the Mad Overlord.dsk
│   ├─ MSX_Wizardry II - Knight of Diamonds.dsk
│   └─ MSX_Wizardry III - Legacy of Llylgamyn.dsk
├─ NEC PC-8801/
│   ├─ PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88
│   ├─ PC88_Wizardry II - Knight of Diamonds.d88
│   └─ PC88_Wizardry III - Legacy of Llylgamyn.d88
├─ NEC PC-9801/
│   ├─ PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi
│   ├─ PC98_Wizardry II - Knight of Diamonds.fdi
│   └─ PC98_Wizardry III - Legacy of Llylgamyn.fdi
└─ PC/
    ├─ PC_Wizardry I - Proving Grounds of the Mad Overlord.img
    ├─ PC_Wizardry II - Knight of Diamonds.img
    ├─ PC_Wizardry III - Legacy of Llylgamyn.img
    └─ WIZDOS/
        ├─ SAVE1.DSK  SAVE2.DSK  SAVE3.DSK
        └─ WIZ1.DSK   WIZ2.DSK   WIZ3.DSK
```

使うフォルダは次の順で決まる。使うのは 1 つだけで、そこにないファイルを次のフォルダから探すことはしない。

1. 環境変数 `WIZROSTER_MEDIA` のフォルダ(存在しなければ、イメージを使うテストはスキップ)
2. `media_org/`: 手を加えていない写し
3. `media/`: プレイや編集に使うイメージ

5 つのイメージは環境変数で 1 枚ずつ差し替えることもできる([02-design.md](02-design.ja.md) の 5 章)。効くのは `ImageTests` だけで、上のどれかのフォルダがあるときに限る。

### 2.2 注意

- **全部そろえるか、置かないか**: フォルダがあると、イメージが足りないときにスキップされるテストと、`Test media not available: <パス>` で失敗するテストがある。21 個そろわないときは、失敗が出るものと考えるか、フォルダをなくしてスキップさせる。
- **中身も関係する**: ディスクに特定のキャラクタがいることを前提にしたテストがあり、別に入手したイメージや、プレイした後のイメージでは失敗することがある。`media_org/` を `media/` より優先するのはこのため。

| イメージ | 前提のキャラクタ |
|---|---|
| Apple II 版 #1 の User Disk | 7 番目に `STYX`(種族と経験値も)、8 番目に `KILLER` |
| `SAVE2.DSK` | 1 番目に `CALEB`、ほかに `BOREE`・`ODDLER`・`NAUTUS`・`ZIL`・`GUYDOMAN`。セービングスローが計算式と合い、状態が正常なキャラクタに警告が出ないこと |
| `SAVE3.DSK` | 15 番目に `6502`(持ち物も決まっている) |

- イメージが全部あっても、2 件は必ずスキップされる。`Table_IsReadableOnAllPlatforms` と `Msx2_ReadsScreen5Pictures` が、MSX2 版 #1 のディスクを上の構成にない `… (User Disk).dsk`・`… (Game Disk).dsk` という名前で指定しているため。

## 3. `switch-pictures.ps1` 用のイメージ

名前とフォルダは 2.1 と同じ。`<イメージ>` は PC-98 版の 3 個、`-Platform PC88` を付けたときは PC-8801 版の 3 個。

| モード | 必要なもの |
|---|---|
| `msx` | `media/<イメージ>` と `media/MSX/` の 3 個 |
| `original` | `media/<イメージ>` と `media_org/<イメージ>` |
| `status` | 上の全部 |

`media/<イメージ>` がなければ警告を出して飛ばす。ほかのファイルがなければエラーになる。`-Media` と `-Original` で別のフォルダを指定できる。
ここでは `media/` と `media_org/` の役割が違う。`media/` のイメージは書き換え、`media_org/` のイメージは読むだけ。

## 4. そのほかの、手元だけにあるファイル

これらを前提にしているものはないので、clone した後になくても困らない。

| パス | 中身 |
|---|---|
| `characters/` | 書き出したキャラクタ(`.wchr`)。各自のファイルの置き場で、プログラムからは参照しない |
| `media/`・`media_org/` のうち 2.1 にないもの | Apple II 版の Game Disk、Mac 版のイメージ、WIZDOS のプログラムなど。プレイと `docs/analysis/` の解析に使った |
| `*.bak_日時` | WizRoster と `msxpics` が保存のときに作るバックアップ |
| `bin/`・`obj/`・`publish/`・`dist/`・`__pycache__/` | ビルドなどで作られるもの |
| `%AppData%\WizRoster\settings.json` | WizRoster の設定。設定を保存すると作られ、なければ既定値で動く。`WIZROSTER_SETTINGS` で別のファイルを指定できる |
