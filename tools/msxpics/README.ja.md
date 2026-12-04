# tools/msxpics

[English](README.md) | 日本語

MSX2 版 Wizardry のモンスターの絵を、PC-98・PC-8801 版のイメージに移すツール(#1〜#3)。

```
dotnet run --project tools/msxpics -- <PC-98/PC-88 のイメージ> <MSX2 のゲームディスク> <書き出し先>
```

例:

```
dotnet run --project tools/msxpics -- "PC98_Wizardry II - Knight of Diamonds.fdi" "MSX_Wizardry II - Knight of Diamonds (Game Disk).dsk" "PC98_Wizardry II - Knight of Diamonds_MSXpics.fdi"
```

- 元のイメージには書き込まず、書き出し先に写しを作る。書き出し先に元のイメージを指定することはできない。
- 書き換えるのは `400.MONSTERS`・`200.MONSTERS` だけ。キャラクター・プログラム・シナリオはそのまま。
- MSX2 側はゲームディスクを使う(手元の #1 のユーザーディスクは絵が壊れていた。`docs/analysis/08-monsters.md` 3.3)。
- シナリオの番号が違う組み合わせは断る。
- D88 に複数のディスク(デュプリケイトとマスター)があるときは、全部に書く。

変換の仕方(2026-11-29 に見本を比べて決めた):

- 横 72 ドットを 96 ドットの中央に置き、左右 12 ドットは黒(引き伸ばすと太って見える)。400 ライン用は縦を 2 倍にする。
- MSX2 の 16 色を、PC-98・PC-88 のデジタル 8 色に割り当てる。暗い色(明るさ 4 の色と灰色)は、その色と黒の市松模様にする。
- ゲームは色 1 と 7 を入れ替えている(色 1 = 白、色 7 = 青)ので、それに合わせて書く。

PC-DOS 版(48×40、4 色)と Apple II 版(絵の番号の振り方と色の仕組みが違う)には対応していない。見本を作ったが、無理があるので見送った。
