# 01. Disk images and UCSD volumes

English | [日本語](01-disk-images.ja.md)

On every platform the game runs on the UCSD p-System, and the disk is a UCSD volume (512-byte blocks).
The only thing that differs between platforms is "where in the image file, and in what order, the blocks are stored";
the contents of the volume (directory and files) can be read with one common format.

## 1. UCSD volumes and directories

- A block is 512 bytes. Blocks 0 and 1 are for booting.
- The directory is blocks 2–5 (2048 bytes). The first 26 bytes are the volume information, followed by 26-byte file entries.

| Offset | Volume information | File entry |
|---|---|---|
| +0 | First block (0) | First block |
| +2 | End block (6) | End block (this block is not included) |
| +4 | Kind (0) | Kind (low 4 bits; 2 = code, 5 = data) |
| +6 | Volume name (length-prefixed, up to 7 characters) | File name (length-prefixed, up to 15 characters) |
| +14 | Number of blocks in the volume | − |
| +16 | Number of files | − |

File locations are always looked up in this directory, so the program keeps working even if files are moved, for example with the Filer.

## 2. Image formats by platform

| Platform | Format | Location of block b | Certainty |
|---|---|---|---|
| PC-98 | FDI (2HD: 77 cylinders × 2 sides × 26 sectors × 256 bytes) | Contiguous, starting after the header (the value at +8, 4096 bytes) and skipping cylinder 0 (13,312 bytes): `17408 + b × 512` | Confirmed (game) |
| PC-DOS (WIZDOS) | Raw image (`WIZn.DSK` of 320KB, `SAVEn.DSK` of 640KB) | `b × 512` | Confirmed (data) |
| PC-DOS (master disk) | 320KB raw image of #1 (40 cylinders × 2 sides × 8 sectors) | Logical track `t = b ÷ 8`: cylinder `t` side 0 for `t < 40`, cylinder `79 − t` side 1 otherwise; sector `b mod 8`. In the file: `((cylinder × 2 + side) × 8 + b mod 8) × 512` | Confirmed (data) |
| PC-DOS (master disk) | 720KB raw image of #2–#5 (80 × 2 × 9; the disk itself has 8 sectors a track) | `((b ÷ 8) × 9 + b mod 8) × 512` (the ninth sector of each track is skipped) | Confirmed (data) |
| MSX2 | Raw 720KB image | In the second half of the disk: `368640 + b × 512` | Confirmed (data) |
| Apple II | 140KB `.dsk` (DOS 3.3 sector order) | ProDOS logical sectors `2k` and `2k+1` of track `b ÷ 8` (`k = b mod 8`). Table for converting to DOS 3.3 logical sectors: `0,14,13,12,11,10,9,8,7,6,5,4,3,2,1,15` | Confirmed (data) |
| PC-8801 | D88 (2D: 40 cylinders × 2 sides × 16 sectors × 256 bytes; 2 disks in one file) | Sectors are ordered by track, then by sector number R; starting after cylinder 0 (32 sectors), 2 sectors make one block | Confirmed (data) |

### 2.1 The FDI header (PC-98)

`+8` header size, `+12` data size, `+16` sector size, `+20` number of sectors, `+24` number of sides, `+28` number of cylinders (all 4 bytes).
In the PC-98 version the boot sector counts blocks skipping cylinder 0.

### 2.2 D88 (PC-8801)

- Each disk has a 0x2B0-byte header: `+0` disk name (17), `+0x1A` write protection (0x10), `+0x1B` media (0x00 = 2D),
  `+0x1C` disk size, `+0x20` table of track offsets (up to 164 entries).
- Each sector has a 16-byte header (`C, H, R, N`, `+4` number of sectors in the track, `+14` data size), followed by the data.
- One file holds several disks one after another. The local PC-8801 images have 2 disks: the first, "Duplicate_Disk" (writable; the one characters are saved to),
  and the second, "Wizardry#n" (the write-protected master).
- The D88 of PC-8801 #4 has sectors of mixed sizes (256 and 512). #4 is not supported.

### 2.3 Notes on MSX2

- The volume starts in the second half of the disk (byte 368640). The volume says it has 800 blocks, but the files fit within 657 blocks.
- The #1 disk still has **a stale copy of the directory** in the first half of the disk (byte 110592). The `SCENARIO.DATA` seen through it is garbage.
  To choose the right volume, you have to check that the `SCENARIO.DATA` table of contents can be read.
- On a #1 disk that has been played, 16 bytes at the start of the spell name table (the last 8 bytes of block 177 and the first 8 bytes of block 178) are overwritten with 0Dh (`HALITO\rM` is gone).
  The clean disk does not have this. WizRoster then reads the spell names from `ASCII.KRN`.

### 2.4 Notes on the PC-DOS master disk images

`PC_Wizardry *.img` are images of the original disks, saved track by track in the usual order (cylinder 0 side 0, cylinder 0 side 1, cylinder 1 side 0, ...).
The p-System does not use the tracks in that order, so `b × 512` does not work for them.

- **#1 (320KB)**: the p-System uses side 0 from cylinder 0 to 39, then side 1 **from cylinder 39 back to 0**.
  For example, the directory puts `SCENARIO.DATA` at block 374 (logical track 46), which is cylinder 33 side 1: byte `((33 × 2 + 1) × 8 + 6) × 512`.
  Blocks 0–7 (track 0, with the boot sector and the directory) are the same in both orders.
- **#2–#5 (720KB)**: the disks are formatted with 8 sectors a track (80 cylinders, 640KB), but the image has 9 sectors a track.
  The ninth sector of every track is a dummy filled with 21h (`!`). The tool that made the images probably took them for 720KB disks.
- The boot code calls the disk BIOS (INT 13h) as usual, so these disks boot on a PC/XT emulator (86Box etc.).
  The WIZDOS images (`WIZn.DSK`) call INT 18h instead, which `WIZDOS.COM` hooks; on a real PC this starts ROM BASIC.
- WizRoster tries the 720KB order first when every ninth sector is filled with one byte value.
  The 320KB order is tried after the plain raw image, because the WIZDOS `WIZn.DSK` have the same size; for the master disk
  the table of contents of `SCENARIO.DATA` cannot be read in the plain order, so the next candidate is used.
- #4 and #5 cannot be opened in WizRoster (the #4 table of contents has 500 characters, #5 has no `SCENARIO.DATA`).

## 3. Files on each platform

| Platform | Volume name | Files |
|---|---|---|
| PC-98 | WIZBOOT | `SYSTEM.INTERP`, `SCENARIO.DATA`, `KANA.KEYMAP`, `SYSTEM.PASCAL` (the game program), `200.MONSTERS`, `400.MONSTERS`, `KANJI.KRN`, `KANA.KRN`, `ASCII.KRN`, `200/400.CHARSET`, `200/400.TITLE` |
| PC-DOS | WIZBOOT | `SYSTEM.PASCAL` (the game program), `ASCII.KRN`, `SCENARIO.DATA`, `200.MONSTERS`, `HAS.CACHE`, `HAS.STROPS`, `KANA.KEYMAP`, `400/200.TITLE`, `400/200.CHARSET`, `SYSTEM.INTERP`, `ZOT` (#1) or `DERF` (#2, #3) |
| MSX2 | WIZBOOT | `DERF`, `WIZARDRY.CODE` (the game program), `SCENARIO.DATA`, `KANA.KEYMAP`, `200.MONSTERS`, `ASCII.KRN`, `KANA.KRN`, `400.CHARSET`, `200/400.TITLE`, `200.CHARSET`, `NOFORMAT` (#2 and #3 also have `FILL`) |
| PC-8801 | WIZBOOT | `SYSTEM.8801`, `WIZARDRY.CODE` (the game program), `KANA.KEYMAP`, `SCENARIO.DATA`, `ASCII.KRN`, `KANA.KRN`, `200.MONSTERS`, `200.CHARSET`, `200.TITLE` |
| Apple II | WSV2.1 (#1), KODBTTM (#2, #3) | The scenario disk (the second disk): `WIZARDRY.CODE`, `SCENARIO.DATA`, `SCENARIO.MESGS` |

- The Game Disk of Apple II #1–#3 (originally the first disk) is the boot disk and has no `SCENARIO.DATA`.
  The #1 boot disk is a real p-System (it has `SYSTEM.PASCAL`, `SYSTEM.LIBRARY`, `SYSTEM.STARTUP` and so on, and `SYSTEM.STARTUP` starts the game automatically).
- In the PC-98 version, `SYSTEM.PASCAL` itself is the game program; the boot sector loads and runs `SYSTEM.INTERP`. There is no command menu.
- The PC-DOS version runs on DOS through `WIZDOS.COM` (it hooks the disk BIOS calls and redirects the reads and writes to the image file).
  `WIZn.DSK` is a copy of the original disk, and `SAVEn.DSK` is that copy enlarged to 640KB with characters added. Their directories are the same.
- The PC-DOS #1 master disk (`PC_Wizardry I .img`, boot code `P-system bootstrap v1.0`, 1986) is an older build: `SYSTEM.INTERP`, `PGMO.S1`, `DATED.87.03.14`, `KANA.KEYMAP`, `400/200.TITLE`, `400/200.CHARSET`, `200.MONSTERS`, `400.MONSTERS`, `ASCII.KRN`, `SYSTEM.PASCAL`, `SCENARIO.DATA`, `FILLER`. It has no `HAS.STROPS` / `HAS.CACHE` and the volume has 632 blocks (the WIZDOS images say 1272).
- `ZOT` in the PC-DOS version seems to be a file that fills the rest of the disk (it contains leftovers such as an old copy of the table of contents).

## 4. Identifying the platform and scenario

They cannot be decided from the file name or the image format (D88 is also used for PC-98; both PC-DOS and MSX2 use raw images; file names have been mixed up too).
They are decided from the contents of the disk. This was checked with all local #1–#3 images.

| Platform | Deciding factor | Not a deciding factor |
|---|---|---|
| PC-8801 | Has `SYSTEM.8801` | − |
| PC-DOS | Has `HAS.STROPS` or `HAS.CACHE`; otherwise (#1 master disk) has `SYSTEM.INTERP` and no `KANJI.KRN` (checked after PC-98) | `DERF` (MSX2 has it too), `SYSTEM.INTERP` alone (PC-98 has it too) |
| MSX2 | Has `NOFORMAT` | `DERF` |
| Apple II | Has `SCENARIO.MESGS` and no `ASCII.KRN` | − |
| PC-98 | Has `SYSTEM.INTERP` and `KANJI.KRN` | − |

The scenario is decided from the number of items in the `SCENARIO.DATA` table of contents (101 → #1, 130 → #2, 104 → #3), and checked against the scenario name.
In #1 of the PC-98, PC-8801 and MSX2 versions the scenario name field has been overwritten (`1031B`, `1110D`, etc.), so the number of items takes priority.

## 5. List of local images

The results of opening each image in WizRoster (for the values of the `SCENARIO.DATA` table of contents, see [02-scenario-data.md](02-scenario-data.md)).

| File | Identified as | Format | SCENARIO.DATA | RECPER2B | RECPERDK | BLOFF | Items | Name sources (items / spells / races etc.) |
|---|---|---|---|---|---|---|---|---|
| PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi | PC-98 #1 Proving Grounds of the Mad Overlord | PC-98 FDI | Blocks 46–159 | 6,1,6,6,13,4,2,1 | 1,10,101,24,101,20,20,1 | 0,3,23,57,65,81,91,111 | 101 × 78B | SCENARIO.DATA / SCENARIO.DATA / ASCII.KRN + SCENARIO.DATA + defaults |
| PC98_Wizardry II - Knight of Diamonds.fdi | PC-98 #2 The Knight of Diamonds | PC-98 FDI | Blocks 46–108 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| PC98_Wizardry III - Legacy of Llylgamyn.fdi | PC-98 #3 Legacy of Llylgamyn | PC-98 FDI | Blocks 46–105 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,1,13,29,37,47,57,57 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| SAVE1.DSK | PC-DOS #1 Proving Grounds of the Mad Overlord | Raw image | Blocks 234–308 | 6,1,10,6,22,4,1,1 | 1,10,101,24,101,20,0,1 | 0,12,32,54,62,2,72,72 | 101 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| SAVE2.DSK | PC-DOS #2 The Knight of Diamonds | Raw image | Blocks 231–293 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| SAVE3.DSK | PC-DOS #3 Legacy of Llylgamyn | Raw image | Blocks 237–297 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,12,24,40,48,2,58,58 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| WIZ1.DSK | PC-DOS #1 Proving Grounds of the Mad Overlord | Raw image | Blocks 234–308 | 6,1,10,6,22,4,1,1 | 1,10,101,24,101,20,0,1 | 0,12,32,54,62,2,72,72 | 101 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| WIZ2.DSK | PC-DOS #2 The Knight of Diamonds | Raw image | Blocks 231–293 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| WIZ3.DSK | PC-DOS #3 Legacy of Llylgamyn | Raw image | Blocks 237–297 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,12,24,40,48,2,58,58 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| PC_Wizardry I - Proving Grounds of the Mad Overlord.img | PC-DOS #1 Proving Grounds of the Mad Overlord | PC-DOS 320 KB (side 1 in reverse order) | Blocks 374–448 | 6,1,10,6,22,4,1,1 | 1,10,101,24,101,20,0,1 | 0,12,32,54,62,2,72,72 | 101 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| PC_Wizardry II - Knight of Diamonds.img | PC-DOS #2 The Knight of Diamonds | PC-DOS 640 KB in a 720 KB image | Blocks 231–293 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| PC_Wizardry III - Legacy of Llylgamyn.img | PC-DOS #3 Legacy of Llylgamyn | PC-DOS 640 KB in a 720 KB image | Blocks 237–297 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,12,24,40,48,2,58,58 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk | Apple II #1 Proving Grounds of the Mad Overlord | Apple II (DOS 3.3 order .dsk) | Blocks 149–265 | 6,1,6,6,13,4,2,1 | 1,10,101,24,101,20,20,1 | 0,6,26,60,68,84,94,114 | 101 × 78B | SCENARIO.DATA / SCENARIO.DATA / SCENARIO.DATA |
| APL2_Wizardry II - Knight of Diamonds (User Disk).dsk | Apple II #2 The Knight of Diamonds | Apple II (DOS 3.3 order .dsk) | Blocks 148–262 | 6,1,6,6,13,4,2,1 | 1,6,78,24,130,20,30,1 | 0,6,18,44,52,72,82,112 | 130 × 78B | SCENARIO.DATA / SCENARIO.DATA / SCENARIO.DATA |
| APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk | Apple II #3 Legacy of Llylgamyn | Apple II (DOS 3.3 order .dsk) | Blocks 160–267 | 6,1,6,6,13,4,2,1 | 1,6,78,24,104,20,30,1 | 0,55,3,97,29,45,67,105 | 104 × 78B | SCENARIO.DATA / SCENARIO.DATA / SCENARIO.DATA |
| PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88 | PC-8801 #1 Proving Grounds of the Mad Overlord | D88 disk 1 "Duplicate_Disk" (2D, first sector 32) | Blocks 207–320 | 6,1,6,6,13,4,2,1 | 1,10,101,24,101,20,20,1 | 0,3,23,57,65,81,91,111 | 101 × 78B | SCENARIO.DATA / ASCII.KRN / ASCII.KRN + SCENARIO.DATA + defaults |
| PC88_Wizardry II - Knight of Diamonds.d88 | PC-8801 #2 The Knight of Diamonds | D88 disk 1 "Duplicate_Disk" (2D, first sector 32) | Blocks 208–270 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| PC88_Wizardry III - Legacy of Llylgamyn.d88 | PC-8801 #3 Legacy of Llylgamyn | D88 disk 1 "Duplicate_Disk" (2D, first sector 32) | Blocks 221–280 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,1,13,29,37,47,57,57 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| MSX_Wizardry I - Proving Grounds of the Mad Overlord.dsk | MSX2 #1 Proving Grounds of the Mad Overlord | Raw image (starting at byte 368640) | Blocks 177–290 | 6,1,6,6,13,4,2,1 | 1,10,101,24,101,20,20,1 | 0,3,23,57,65,81,91,111 | 101 × 78B | SCENARIO.DATA / SCENARIO.DATA / ASCII.KRN + SCENARIO.DATA + defaults |
| MSX_Wizardry II - Knight of Diamonds.dsk | MSX2 #2 The Knight of Diamonds | Raw image (starting at byte 368640) | Blocks 180–242 | 6,1,10,6,22,4,1,1 | 1,6,78,24,130,20,0,1 | 0,12,24,40,48,2,60,60 | 130 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
| MSX_Wizardry III - Legacy of Llylgamyn.dsk | MSX2 #3 Legacy of Llylgamyn | Raw image (starting at byte 368640) | Blocks 193–252 | 6,1,10,6,22,4,1,1 | 1,6,78,24,104,20,0,1 | 0,1,13,29,37,47,57,57 | 104 × 46B | ASCII.KRN / ASCII.KRN / ASCII.KRN + SCENARIO.DATA |
