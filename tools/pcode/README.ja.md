# tools/pcode

[English](README.md) | 日本語

Wizardry(UCSD p-System 版)のゲーム本体のプログラム(p-code)を解析するための Python スクリプト。
セービングスローや毒の扱いは、これでプログラムを解析して確かめた(`docs/analysis/06-game-program.md`)。

- `ucsd.py`: ディスクイメージからボリュームとコードファイルを取り出す。セグメントと手続きの一覧
- `disasm.py`: UCSD p-code(II.1 / Apple Pascal 1.1 系)の命令を一覧にする簡易ツール
- `wizpcode.py`: コマンド
- `d6502.py`: Apple II 版の機械語の手続き(6502)の命令を一覧にする簡易ツール。戦闘の絵(#3)を描く文字描画などを読むのに使った
- `dz80.py`: Z80 の命令を一覧にする簡易ツール。PC-8801・MSX2 版のインタプリタ(0 除算の扱い。`docs/analysis/11-maelific.md`)を読むのに使った

```
python -I tools/pcode/wizpcode.py segments <イメージ>
python -I tools/pcode/wizpcode.py disasm   <イメージ> <セグメント名> <手続き番号>
python -I tools/pcode/wizpcode.py saves    <イメージ>
python -I tools/pcode/wizpcode.py field    <イメージ> <ワード位置>
python -I tools/pcode/d6502.py   <イメージ> <セグメント名> <開始バイト> <終了バイト>
python -I tools/pcode/dz80.py    <ファイル> <開始アドレス> <終了アドレス> [置かれるアドレス]   (16 進)
```

- PC-DOS 版の画面ドライバ(`SYSTEM.INTERP`、8086)は `ndisasm -b16` で読んだ(`docs/analysis/08-monsters.md` 3.5)。
- `LOD ^1 5` の `^n` は、n 段外側の手続きの変数。case 文(`XJP`)は値ごとの飛び先も出す。
- 読み込みだけで、イメージには書き込まない。
- 対応: Apple II の DOS 3.3 順 `.dsk`(シナリオディスク)、PC-98 の FDI、PC-8801 の D88、生イメージ(PC-DOS、MSX2)。
- アスキー移植版(PC-98 など)は文字列を `ASCII.KRN` のメッセージ番号で出すので、命令の一覧に文字列は出ない。
