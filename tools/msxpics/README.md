# tools/msxpics

English | [日本語](README.ja.md)

A tool that copies the monster pictures of the MSX2 version of Wizardry into PC-98 and PC-8801 images (#1–#3).

```
dotnet run --project tools/msxpics -- <PC-98/PC-88 image> <MSX2 game disk> <output>
```

Example:

```
dotnet run --project tools/msxpics -- "PC98_Wizardry II - Knight of Diamonds.fdi" "MSX_Wizardry II - Knight of Diamonds (Game Disk).dsk" "PC98_Wizardry II - Knight of Diamonds_MSXpics.fdi"
```

- The original image is not written to; a copy is made at the output path. The output path cannot be the original image.
- Only `400.MONSTERS` and `200.MONSTERS` are rewritten. Characters, the program and the scenario are left as they are.
- The game disk is used on the MSX2 side (the pictures on the local #1 user disk were damaged; `docs/analysis/08-monsters.md` 3.3).
- A combination with different scenario numbers is refused.
- If a D88 holds several disks (duplicate and master), all of them are written.

How the conversion works (decided on 2026-11-29 by comparing samples):

- The 72-dot width is placed in the center of 96 dots, with 12 black dots on each side (stretching makes it look too thick). For 400-line output, the height is doubled.
- The 16 MSX2 colors are mapped to the 8 digital colors of the PC-98 and PC-88. Dark colors (the brightness-4 colors and gray) become a checkerboard of that color and black.
- The game swaps colors 1 and 7 (color 1 = white, color 7 = blue), so the output is written to match.

The PC-DOS version (48×40, 4 colors) and the Apple II version (different picture numbering and color system) are not supported. Samples were made, but the results were too poor, so they were dropped.
