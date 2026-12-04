# 02. SCENARIO.DATA

English | [日本語](02-scenario-data.ja.md)

Characters, items, spell names, the experience table and more are all in `SCENARIO.DATA`.
The location of each kind of data is found from the table of contents in the file's first block (the type name in the Wizardry source is TSCNTOC),
so no fixed per-platform locations are needed.

## 1. Table of contents (first block)

| Offset | Contents | Certainty |
|---|---|---|
| +0 | Scenario name STRING[40] | Confirmed (data). Overwritten in #1 of the ASCII ports (`1031B`, etc.) |
| +42 | RECPER2B[8]: records per 1024 bytes | Confirmed (data) |
| +58 | RECPERDK[8]: number of records | Confirmed (data) |
| +74 | UNUSEDXX[8]: in versions with unnamed items, the size of one record in bytes (see below). Otherwise unknown | Confirmed (data) |
| +90 | BLOFF[8]: first block, counted from the start of the file | Confirmed (data) |
| +106 | Race names STRING[9] × 6 | Confirmed (data) |
| +166 | Class names STRING[9] × 8 | Confirmed (data) |
| +246 | Status names STRING[9] × 8 | Confirmed (data) |
| +326 | Alignment names STRING[9] × 4 | Confirmed (data). Broken in #1 of the ASCII ports |

Array indexes (zones; the type name in the source is TZSCN):

| Index | Zone | Record size |
|---:|---|---|
| 0 | ZZERO (table of contents) | − |
| 1 | ZMAZE (maze) | 894 bytes ([09](09-encounters-and-rewards.md)) |
| 2 | ZENEMY (monsters) | − |
| 3 | ZREWARD (rewards) | 168 bytes ([09](09-encounters-and-rewards.md)) |
| 4 | ZOBJECT (items) | 78 bytes (46 bytes in versions without names) |
| 5 | ZCHAR (characters) | 208 bytes |
| 6 | ZSPCCHRS (special characters?) | − |
| 7 | ZEXP (experience table) | 624 bytes |

## 2. Record locations

Record i of zone z is at

```
BLOFF[z] × 512 + (i ÷ RECPER2B[z]) × 1024 + (i mod RECPER2B[z]) × record size
```

- Records do not cross a 1024-byte boundary. The rest of each 1024 bytes (for characters, 1024 − 4 × 208 = 192 bytes) may hold old data.
- There are at most 20 characters (RECPERDK[5] = 20), 4 per 1024 bytes.
- An empty slot has a name of length 0. It often still contains an old string starting with `UNSETH`.

## 3. Versions with unnamed items (46 bytes)

In PC-DOS #1–#3, the ASCII ports of #2 and #3 and others, the item record has no name (32 bytes).

- How to tell: `UNUSEDXX[5]` (characters) in the table of contents is 208 and `UNUSEDXX[4]` (items) is 46.
  In this case UNUSEDXX holds the record size of each zone (for example, PC-DOS #1 has `6, 894, 94, 168, 46, 208, 0, 624`).
- Item names are read from `ASCII.KRN` on the same disk ([05-ascii-krn.md](05-ascii-krn.md)).
- Apart from the name, the layout is the same as the 78-byte version. Comparing PC-DOS #1 and PC-98 #1 item by item, 97 of the 101 items matched exactly, and the only difference was the stock count at Boltac's Trading Post.

## 4. The spell name table

- Upper-case English names separated by 0Dh. From the second level on, the first name of each level starts with `*` (in the `ASCII.KRN` versions the first level has it too).
- The mage table and the priest table are in two consecutive blocks.

| Version | Location |
|---|---|
| Most of #1 and #2 | Mage 2 blocks before the maze data (BLOFF[1]), priest 1 block before |
| Apple II #3 | Right after the table of contents (blocks 1 and 2). The BLOFF order is different (the maze is at block 55), so the rule above does not apply |
| Versions without item names | There is no table on the disk; the names are read from `ASCII.KRN` entries 5001–5050 |

- On the MSX2 #1 User Disk and PC-8801 #1 the table is broken (it has empty lines). The names are read from `ASCII.KRN`.
- Spell numbers (the "known spells" bits of a character and the SPELLPWR of an item) start at 1 for the mage spells and continue with the priest spells (in #1–#3, mage 1–21 and priest 22–50).

## 5. The experience table (zone 7)

8 classes × 13 TWIZLONGs (6 bytes each: a base-10000 number of 3 words, least significant word first).

- [1]–[12]: the experience (cumulative) needed to reach levels 2–13
- [0]: from level 14 on, the additional experience needed for each level
- Experience needed for level L (14 or more) = [12] + (L − 13) × [0]

The values were the same in Apple II #1 and PC-DOS #2. Every normally raised character matched this relation between level and experience (Confirmed (data)).

| Class | Lv2 | Lv3 | Lv4 | Lv5 | Lv6 | Lv7 | Lv8 | Lv9 | Lv10 | Lv11 | Lv12 | Lv13 | Increase from Lv14 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Fighter | 1,000 | 1,724 | 2,972 | 5,124 | 8,834 | 15,231 | 26,260 | 45,275 | 78,060 | 134,586 | 232,044 | 400,075 | 289,709 |
| Mage | 1,100 | 1,896 | 3,268 | 5,634 | 9,713 | 16,746 | 28,872 | 49,779 | 85,825 | 147,974 | 255,127 | 439,874 | 318,529 |
| Priest | 1,050 | 1,810 | 3,120 | 5,379 | 9,274 | 15,989 | 27,567 | 47,529 | 81,946 | 141,286 | 243,596 | 419,993 | 304,132 |
| Thief | 900 | 1,551 | 2,674 | 4,610 | 7,948 | 13,703 | 23,625 | 40,732 | 70,227 | 121,081 | 208,760 | 359,931 | 260,639 |
| Bishop | 1,200 | 2,105 | 3,692 | 6,477 | 11,363 | 19,935 | 34,973 | 61,356 | 107,642 | 188,845 | 331,307 | 581,240 | 438,479 |
| Samurai | 1,250 | 2,192 | 3,845 | 6,745 | 11,833 | 20,759 | 36,419 | 63,892 | 112,091 | 196,650 | 345,000 | 605,263 | 456,601 |
| Lord | 1,300 | 2,280 | 4,000 | 7,017 | 12,310 | 21,596 | 37,887 | 66,468 | 116,610 | 204,578 | 358,908 | 629,663 | 475,008 |
| Ninja | 1,450 | 2,543 | 4,461 | 7,826 | 13,729 | 24,085 | 42,254 | 74,129 | 130,050 | 228,157 | 400,275 | 702,236 | 529,756 |

## 6. Names of races, classes, statuses and alignments

The table of contents (from +106) has the English names. The ASCII ports also have them in `ASCII.KRN` (the 10000 range).

| Value | Race | Class | Status (table of contents) | Status (`ASCII.KRN`) | Alignment |
|---:|---|---|---|---|---|
| 0 | NO RACE | FIGHTER | OK | OK | UNALIGN |
| 1 | HUMAN | MAGE | AFRAID | AFRAID | GOOD |
| 2 | ELF | PRIEST | ASLEEP | ASLEEP | NEUTRAL |
| 3 | DWARF | THIEF | P-LYZE | PARALYZED | EVIL |
| 4 | GNOME | BISHOP | STONED | PETRIFIED | |
| 5 | HOBBIT | SAMURAI | DEAD | DEAD | |
| 6 | | LORD | ASHES | ASHES | |
| 7 | | NINJA | LOST | LOST | |

- In #1 of the ASCII ports (PC-98, PC-8801, MSX2), the alignment name fields in the table of contents are broken (`Æa-GN`, etc.).
- There is no "poisoned" status. Poison is kept separately at +200 of the character ([03-character-record.md](03-character-record.md)).

## 7. Differences in #2 and #3

- The format is the same as #1. #2 has 130 items and #3 has 104. The character record (208 bytes) is also the same.
- The locations of spell names, the experience table and the names of races and so on are also the same (only the spell name table of Apple II #3 is elsewhere).
- #3 records every possession of a character as "1000 + item number" (Confirmed (program); [06-game-program.md](06-game-program.md) 3.7).
  Example: fighter 6502 = SALLET, HEATER+1, BREASTPLATE+1, BATTLE AXE+1, GLOVES OF IRON. #1 and #2 store the number as is.
