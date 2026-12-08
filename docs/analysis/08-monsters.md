# 08. Monsters (ZENEMY)

English | [日本語](08-monsters.ja.md)

Zone 2 (ZENEMY) of `SCENARIO.DATA`. Record locations are found the same way as in the other zones ([02-scenario-data.md](02-scenario-data.md)).
#1 has 101 monsters (the same in Apple II, PC-98 and PC-DOS). 6 per 1024 bytes (10 in the unnamed versions).

## 1. The record (TENEMY, 158 bytes)

In the unnamed versions (PC-DOS and others; the versions whose items are 46 bytes), the 64 bytes of names at the start are missing, giving 94 bytes.
The names come from `ASCII.KRN` 13000 + 4n (+0 unidentified name, +1 plural of the unidentified name, +2 name, +3 plural of the name).

| Offset | Unnamed version | Length | Name | Contents | Certainty |
|---:|---:|---:|---|---|---|
| +0 | − | 16 | NAMEUNK | Unidentified name STRING[15] | Confirmed (data) |
| +16 | − | 16 | NAMEUNKS | Plural of the unidentified name | Confirmed (data) |
| +32 | − | 16 | NAME | Name | Confirmed (data) |
| +48 | − | 16 | NAMES | Plural of the name | Confirmed (data) |
| +64 | +0 | 2 | PIC | Picture number. The numbers differ by platform (BUBBLY SLIME is 0 on Apple II and 28 on PC-98) | Confirmed (data) |
| +66 | +2 | 6 | CALC1 | Dice for the number appearing (count, sides, bonus) | Guess (data; BUBBLY SLIME 2d2, bosses 1d1) |
| +72 | +8 | 6 | HPREC | HP dice. The number of dice corresponds to the level (WERDNA 10d10+20) | Guess (data) |
| +78 | +14 | 2 | CLASS | Monster class 0–13 (table below). The same numbers as the purposed-against and protection bits of items | Confirmed (data; mage, priest, thief, undead and others match the names) |
| +80 | +16 | 2 | AC | AC (signed) | Confirmed (data) |
| +82 | +18 | 2 | RECSN | Number of attacks 0–7 | Confirmed (data; matches the number of dice below) |
| +84 | +20 | 42 | RECS | Damage dice for each attack × 7 | Confirmed (data) |
| +126 | +62 | 6 | EXPAMT | Experience TWIZLONG. All 0 in the #1 data (the game probably calculates it; not analyzed) | Confirmed (data) |
| +132 | +68 | 2 | DRAINAMT | Number of levels drained (SHADE 1, VAMPIRE 2, VAMPIRE LORD and WERDNA 4). The processing is in [06](06-game-program.md) 3.9 | Confirmed (program) |
| +134 | +70 | 2 | HEALPTS | HP regained (TROLL 3, WERDNA 5) | Guess (data) |
| +136 | +72 | 2 | REWARD1 | Reward when met while wandering (squares that are not rooms, etc.) (number of a reward table) | Confirmed (program; [09](09-encounters-and-rewards.md)) |
| +138 | +74 | 2 | REWARD2 | Reward for battles in rooms and fixed squares (number of a reward table) | Confirmed (program; [09](09-encounters-and-rewards.md)) |
| +140 | +76 | 2 | ENMYTEAM | Number of the monster that appears with it as a group | Guess (data; ORC and KOBOLD, etc.) |
| +142 | +78 | 2 | TEAMPERC | Chance that the group partner appears (%) | Guess (data) |
| +144 | +80 | 2 | MAGSPELS | Level of the mage spells it casts (0 = does not cast) | Confirmed (data; matches the Lv of MAGE) |
| +146 | +82 | 2 | PRISPELS | Level of the priest spells it casts | Confirmed (data) |
| +148 | +84 | 2 | UNIQUE | Encounter limit. −1 = unlimited | Guess (data; only the last entry is 0) |
| +150 | +86 | 2 | BREATHE | Breath 0–5 (none, fire, cold, poison, level drain, stoning) | Confirmed (data; FIRE DRAGON 1, GAS DRAGON 3, GORGON 5) |
| +152 | +88 | 2 | UNAFFCT | Spell resistance (%). If `random mod 100` is less than this, `IS UNAFFECTED!` (CASTASPE p3 and p8). Apple II #1 MAKANITO does not check it ([06](06-game-program.md) 3.11) | Confirmed (program; WILL O' WISP 95, WERDNA 70) |
| +154 | +90 | 2 | WEPVSTY3 | Resistance bit set (table below) | Confirmed (program) |
| +156 | +92 | 2 | SPPC | Special ability bit set (table below) | Confirmed (data; MEDUSALIZARD = stoning, CREEPING CRUD = poison, ninja = critical hit) |

Monster classes (CLASS):

| Value | Class | Value | Class |
|---:|---|---:|---|
| 0 | Fighter | 7 | Dragon |
| 1 | Mage | 8 | Animal |
| 2 | Priest | 9 | Were |
| 3 | Thief | 10 | Undead |
| 4 | Humanoid | 11 | Demon |
| 5 | Giant | 12 | Insect |
| 6 | Mythical | 13 | Enchanted |

Resistance (WEPVSTY3) bits. Numbers 1–5 are the same as the breaths.

| Bit | Meaning | Effect on monsters |
|---:|---|---|
| 0 | Non-elemental attack spells | The number of damage dice of MOLITO, LORTO, MALIKTO and TILTOWAIT becomes "number ÷ 2 + 1". In #2, #3 and PC-98 #1 it also prevents friendly encounters |
| 1 | Fire | Weakens MAHALITO, LAHALITO and LITOKAN the same way |
| 2 | Cold | Weakens DALTO and MADALTO the same way |
| 3–5 | Poison, level drain, stoning | Nothing reads them (they have meaning on the character side) |
| 6 | (unused) | No place that reads it was found. Some monsters have it set in the data |

- Spell resistance is checked in the procedure that damages a group (CASTASPE p23; p25 in PC-98 #1) (Confirmed (program)).
  When an enemy casts at the party, the same procedure uses the bits of the characters' +196.
- Single-target spells such as HALITO and BADIOS do not go through this procedure.
- Friendly encounters are decided in CINIT (Apple II #2 p9, PC-98 #1 p17). The check stops if bit 0 of the first group is set.

Special ability (SPPC) bits:

| Bit | Meaning |
|---:|---|
| 0 | Stones |
| 1 | Poisons |
| 2 | Paralyzes |
| 3 | Critical hit (decapitation) |
| 4 | Sleeps (KATINO works) |
| 5 | Runs away |
| 6 | Calls for help |

## 2. How names are written

- In `ASCII.KRN` of the ASCII ports, WERDNA is `**W*E*R*D*N*A**` (`W E R D N A` in the SCENARIO.DATA of Apple II and PC-98). It is shown as is.

## 3. Pictures

The monster picture numbers (PIC) are renumbered on each platform.

The same picture is shown before and after identification (Confirmed (program)). The record has only one picture, and the drawing code does not check whether the monster is identified.

- Apple II CINIT p5: at the start of a battle, reads 512 bytes from zone 6 of SCENARIO.DATA using the PIC of the first group (word 99 of the group record) (`SLDC 6 ; … IND 99 ; LDCI 512 ; CXP 1 3`) and draws it as is (CIP 2).
- PC-98 CUTIL p32: lines up the PICs of the surviving groups (up to 4) (word 108 of the 155-word group record) and sends them to the screen driver (unit 13) with `UNITWRITE`.

Summary by platform (details in 3.1–3.4):

| Platform | Location | One picture | Size | Colors | Numbering | Certainty |
|---|---|---:|---|---|---|---|
| PC-98 (400 lines) | `400.MONSTERS` | 3072 bytes | 96×80 | 8 digital colors (3 planes, colors 1 and 7 swapped) | From 1 | Confirmed (data, program) |
| PC-98, PC-8801 (200 lines) | `200.MONSTERS` | 1536 bytes | 96×40 (doubled vertically) | 8 digital colors (3 planes, colors 1 and 7 swapped) | From 1 | Confirmed (data, program) |
| MSX2 | `200.MONSTERS` | 2048 bytes | 72×40 (doubled vertically) | 16 colors (SCREEN 5, the game's palette) | From 1 | Confirmed (data, real machine screen) |
| PC-DOS | `200.MONSTERS` | 512 bytes | 48×40 | 4 CGA colors | From 1 | Confirmed (program) |
| Apple II #1, #2 | SCENARIO.DATA zone 6 | 512 bytes | 70×50 | Hi-res (artifact color) | From 0 | Confirmed (program) |
| Apple II #3 | SCENARIO.DATA zone 6 | 512 bytes | 70×48 (10×6 characters) | Hi-res (artifact color) | From 0 | Confirmed (program) |

PC-98, MSX2 and PC-DOS number the pictures the same way (picture 1 is treasure, picture 2 a chest, picture 28 BUBBLY SLIME), but each platform's pictures were redrawn.
The implementation is `src/WizRoster.Core/Scenario/MonsterPictures.cs`.

### 3.1 PC-98 and PC-8801 versions (`400.MONSTERS`, `200.MONSTERS`)

| File | Platform | One picture | Slot | Actual data |
|---|---|---|---:|---:|
| `400.MONSTERS` (92160 bytes) | PC-98 | 96×80 dots | 3072 | 2880 |
| `200.MONSTERS` (46080 bytes) | PC-98, PC-8801 (same contents) | 96×40 dots (tall dots) | 1536 | 1440 |

- #1 has 30 pictures, #2 and #3 have 41 (`400.MONSTERS` 125952 bytes, `200.MONSTERS` 62976 bytes). Picture number n (from 1) is the n-th picture (picture 1 is the gold coins of CREEPING COIN, picture 28 BUBBLY SLIME).
- A picture is 16-dot-wide tiles arranged 6 across by 5 down (from the top left, across). The tile height is 16 for 400 lines and 8 for 200 lines.
- Inside a tile are planes 0, 1 and 2 in that order. Each plane is 2 bytes per row (the left dot is the high bit). 1 tile = 3 × height × 2 bytes.
- Planes 0, 1 and 2 are written to the blue, red and green planes of the screen (Confirmed (program); $1358 of the PC-98 SYSTEM.INTERP writes A800h, B000h, B800h in that order).
- The colors are the 8 digital colors, but the game **swaps color 1 and color 7** (Confirmed (program)). Color 1 (blue plane only) becomes white, and color 7 (all planes) becomes blue.
  - PC-98: the screen initialization ($1561) writes 31h, 75h, 26h, 04h to I/O A8h, AAh, ACh, AEh (the standard is 37h, 15h, 26h, 04h; $1550 restores the standard on exit).
  - PC-8801: the initialization does `OUT (55h),7` (color 1 to white) and `OUT (5Bh),1` (color 7 to blue).
  - Without the swap, skeletons and the mage's beard are blue. With it they are white.
- The rest of each slot (96 or 192 bytes) is `ff a5` repeated. But from picture 30 on in #2 and #3 it is filled with 0 (those pictures seem to have been added later).

How it was found: the fixed length of the actual data (the rest being `ff a5`) showed it was uncompressed,
and the tile shape was decided from peaks in "how similar byte i and byte i+k are" at k = 2 (the next row of a tile), 16 (the next plane) and 48 (the next tile).

### 3.2 Apple II version (zone 6 of SCENARIO.DATA)

- Zone 6 (named ZSPCCHRS in the table of contents) holds the pictures. 2 per 1024 bytes, 512 bytes each. #1 has 20 pictures, #2 has 30.
- Picture number n (from 0) is entry n (entry 0 of #1 is the slime of BUBBLY SLIME).
- An entry is in hi-res screen form: 10 bytes per row × 50 rows = 70×50 dots. The remaining 12 bytes are 0.
- 7 dots per byte, low bit on the left. The high bit selects the color group (0 = purple and green, 1 = blue and orange).
- Colors are shown as NTSC artifact color: dots that touch a neighbor are white, an isolated dot gets the color determined by the column parity and the color group,
  and a 1-dot gap between dots of the same group's color is filled with that color.
  Which parity is taken swaps purple with green and blue with orange. It was set to the direction that gives the pictures natural colors (a green slime, an orange and blue dragonfly). The colors were confirmed to match the #1 battle screen (KOBOLD) in an emulator (the color TV display of Apple II J-Plus; the emulator also reproduces color bleeding, but the colors match).
- Zone 6 of #3 (30 entries) is used as character shapes (a font) (Confirmed (program); COMBAT p1 and p3).
  - COMBAT p1 reads 512 bytes from zone 6 using the PIC of the first group (word 108 of the 155-word group record) and calls p3.
  - p3 copies the 512 bytes to `$0A00` in memory (the shapes of character codes 192–255) and writes character codes from 192 upward into a 10-character by 6-line area of the screen starting at (13, 9).
  - One character is 7×8 dots (8 bytes, 1 byte per row). 60 characters make 70×48 dots. The remaining 32 bytes (4 characters) are not used.
  - The 8 bytes of a character are stored **from the bottom row** (Confirmed (program)). The machine-code procedure that draws characters (WIZARDRY p36)
    looks up the address of the character shape in tables ($11E8, $1268) and writes bytes 8 down to 1, in reverse order, to the screen rows from top to bottom.
    Reading them top-down flips each character upside down and breaks the picture.
  - The color parity is the same direction as #1 and #2 (dragons and serpents are green, faces orange).
- Chest pictures in #3 are entries 18 and 19 of zone 6, drawn the same way (REWARDS p7 and p9).
- The SCENARIO.DATA of the PC-98 and MSX2 versions also has zone 6 (20 entries), but its contents differ from the Apple II version and it is not in this format. It seems to be unused.

### 3.3 MSX2 version (`200.MONSTERS`)

- One picture per 2048-byte slot. #1 is 61440 bytes with 30 pictures; #2 and #3 have 41 (the number is decided by the file size).
- Picture number n (from 1) is the n-th picture (the same numbers as the PC-98 version: picture 1 is gold coins, picture 2 a chest, picture 28 BUBBLY SLIME). The pictures themselves were drawn separately from the PC-98 version.
- A picture is 48 bytes per row × 40 rows (1920 bytes). Each row is 6 groups of 8 bytes; the first 6 bytes of each group are 12 dots and the remaining 2 bytes are 0.
  That makes 72×40 dots. The remaining 128 bytes of the slot are also 0.
- 2 dots per byte (the high 4 bits on the left) in 16 colors (SCREEN 5 form). The background is filled with color 1 (`0x11`).
- Showing it with tall dots, doubled vertically, gives natural body proportions.
- The colors are the palette the game sets (Confirmed (data and real machine screen)). It is a 32-byte table in the program area of the game disk (outside the UCSD volume),
  2 bytes per color (`0RRR0BBB`, `00000GGG`). At byte 0x6420 in #1, 0x8828 in #2 and 0xD844 in #3.
  The user disk does not have it. It differs from the standard MSX2 palette (with the standard palette the pictures come out light blue, green, magenta and so on, and do not match the real machine).

  | Color | #1 | #2, #3 | Color | #1, #2, #3 |
  |---:|---|---|---:|---|
  | 0 | Black | Black | 8 | Gray (4,4,4) |
  | 1 | Black (picture background) | Dark gray (2,2,2) | 9 | Red (6,0,0) |
  | 2 | Dark red (4,0,0) | Same | 10 | Blue (0,0,6) |
  | 3 | Dark blue (0,0,4) | Same | 11 | Magenta (6,0,6) |
  | 4 | Black | Dark magenta (4,0,4) | 12 | Green (0,6,0) |
  | 5 | Dark green (0,4,0) | Same | 13 | Yellow (6,6,0) |
  | 6 | Dark yellow (4,4,0) | Same | 14 | Cyan (0,6,6) |
  | 7 | Dark cyan (0,4,4) | Same | 15 | White (7,7,7) |

  (R, G and B are each 0–7.) How it was found: the game screen of KOBOLD in #1 was compared with the picture dot by dot to find the actual color of each color number (8 colors),
  and then a matching table was searched for on the disk. #2 and #3 use the values of their tables as is and were not compared with the real machine screen.
- Note: reading from the stale copy of the directory left in the first half of the disk ([01-disk-images.md](01-disk-images.md) 2.3),
  `200.MONSTERS` looks like all `0x40`. Read from the correct volume (in the second half).
- The `200.MONSTERS` on the local #1 User Disk was damaged (different from the Game Disk). In 10 pictures (38 blocks), pictures 13–17 and 22–26,
  pictures 14–17 and 23–26 were copies of pictures 5–8, and pictures 13 and 22 matched no picture at all. The other files were the same as on the Game Disk (SCENARIO.DATA differed only in the parts changed by play).
  The file is at the same place on both disks, so on 2026-11-29 the `200.MONSTERS` area of the Game Disk (blocks 292–411) was copied to the User Disk to fix it (the original is `.bak_20261129_072819`).

### 3.4 PC-DOS version (`200.MONSTERS`)

Confirmed (program). The game's KANJIREA p12 passes the number of the first block of `200.MONSTERS` to the screen driver
with `UNITWRITE` (the length field = control number 18). Reading and drawing the pictures is done by the driver (the 8086 machine code of `SYSTEM.INTERP`).

- One picture per block (512 bytes). Picture number n (from 1) is block n − 1 (driver $1A63: reads 512 bytes at (n − 1) × 1 + first block).
  #1 is 16384 bytes with 32 slots (slots 31 and 32 are not pictures); #2 and #3 are 21504 bytes with 42 slots.
- The numbers are the same as the PC-98 version (picture 1 is a pile of treasure, picture 2 a chest, picture 28 BUBBLY SLIME). The pictures themselves were drawn separately.
- A picture is 8×8-dot cells arranged 6 across by 5 down (from the top left, across). 48×40 dots.
  The driver places the picture in the screen's character table as characters with cell numbers 1–30 ($1958), and draws cell k from byte 16 × (k − 1) ($1E9A; the table is built at $1CBA).
- A cell is 16 bytes, 2 bytes per row × 8 rows. 4 dots per byte (the high 2 bits on the left) in 4 CGA colors.
  The 32 bytes after the 30 cells (480 bytes) are not used.
- The colors are CGA palette 1 (black, cyan, magenta, white). The driver selects it with `INT 10h AH=0Bh BX=0101h`.
  - However, the screen mode is mode 5 (no color burst) unless Ctrl is held at startup, mode 4 with Ctrl, and mode 6 (monochrome 640×200) with Alt (driver $1C10).
    On a real CGA in mode 5, the colors are black, cyan, red and white regardless of the palette selected. On EGA and VGA it should be magenta as palette 1 says.
    The display uses magenta. The colors were confirmed to match the battle screen (KOBOLD in #1) in 86Box.
- The earlier idea that it was compressed because "adjacent bytes are not correlated" was wrong. With 2 bytes per row in 2-bit units, the bytes did not look similar byte by byte.

### 3.5 How it was investigated, and lessons

- For the formats, first checking in the game program "where it reads how many bytes for a picture, and how it draws them" was the fastest and surest way.
  Guesses from the look of the data (Apple II #3, PC-DOS) were wrong twice.
  - Apple II #3: the 8 bytes of a character were assumed to start from the top row, and the pictures broke. Reading the machine code that draws them showed they start from the bottom row.
  - PC-DOS: the low byte correlation led to the assumption that it was compressed. Reading the driver showed it is uncompressed CGA.
- What p-code does not decide (the drawing on screen) is in machine-code procedures and drivers.
  - Apple II: the machine-code procedures of the WIZARDRY segment (they look like meaningless instructions in `wizpcode.py disasm`; the character drawing of #3 starts at byte 3396 of p36).
    Read their instructions with `tools/pcode/d6502.py`.
  - PC-DOS: `SYSTEM.INTERP` (the interpreter and screen driver; the start of the file is offset 0). Read its instructions with `ndisasm -b16`.
    The length field of `UNITWRITE` is the control number, and the dispatch table is at $1392 (indexed by number × 2).
- The p-code of the ASCII ports holds file names as strings, so searching for `MONSTERS` and the like finds the procedure that reads them (KANJIREA p11 and p12 in the PC-DOS version).
- Checking was done by writing the pictures out to PNG with the same processing as the list screen and looking at them, confirming by eye that they were not broken and that the colors were natural (green slimes and serpents, and so on).

## 4. Not yet analyzed

- Calculating experience (when EXPAMT is 0).
- Confirming the "Guess" fields in the game program (CINIT, COMBAT, REWARDS, etc.).
