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

## Switching the pictures back and forth

To swap the pictures inside an image and back again whenever you like:

```
dotnet run --project tools/msxpics -- msx <PC-98/PC-88 image> <MSX2 disk>             # MSX2 pictures
dotnet run --project tools/msxpics -- restore <PC-98/PC-88 image> <untouched image>   # original pictures
dotnet run --project tools/msxpics -- status <PC-98/PC-88 image> <MSX2 disk> <untouched image>
```

`restore` copies `400.MONSTERS` and `200.MONSTERS` from an untouched image of the same platform and scenario (such as the one in `media_org`). Before an image changes, a backup `name.bak_date-time` is kept; nothing is written if the image already has the wanted pictures. Read-only images stay read-only.

`switch-pictures.ps1` does this for #1–#3 at once, with the images in `media` and the untouched ones in `media_org` (neither is in the repository; see [03-local-files.md](../../docs/spec/03-local-files.md) for the files needed):

```
tools\msxpics\switch-pictures.ps1 msx        # MSX2 pictures
tools\msxpics\switch-pictures.ps1 original   # original pictures
tools\msxpics\switch-pictures.ps1 status     # which pictures each image holds
```

`-Platform PC88` switches the PC-8801 images instead. Close the emulator before switching.

## Notes

- With an output path, the original image is not written to; a copy is made at the output path. The output path cannot be either input image.
- Only `400.MONSTERS` and `200.MONSTERS` are rewritten. Characters, the program and the scenario are left as they are.
- The game disk is used on the MSX2 side (the pictures on the local #1 user disk were damaged; `docs/analysis/08-monsters.md` 3.3).
- A combination with different scenario numbers is refused.
- If a D88 holds several disks (duplicate and master), all of them are written.

How the conversion works (decided on 2026-11-29 by comparing samples):

- The 72-dot width is placed in the center of 96 dots, with 12 black dots on each side (stretching makes it look too thick). For 400-line output, the height is doubled.
- The 16 MSX2 colors are mapped to the 8 digital colors of the PC-98 and PC-88. Dark colors (the brightness-4 colors and gray) become a checkerboard of that color and black.
- The game swaps colors 1 and 7 (color 1 = white, color 7 = blue), so the output is written to match.

The PC-DOS version (48×40, 4 colors) and the Apple II version (different picture numbering and color system) are not supported. Samples were made, but the results were too poor, so they were dropped.
