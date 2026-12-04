# 10. Maze maps

English | [日本語](10-maze.ja.md)

The parts of one maze level (TMAZE, 894 bytes) that concern the map. Monster encounters (ENMYCALC) are in [09](09-encounters-and-rewards.md).
Confirmed by analyzing RUNNER of Apple II #1 (2026-12-01). The PC-98 #1 maps match the known shapes of levels 1 and 10 of #1.

## 1. Layout

| Offset | Name | Contents |
|---:|---|---|
| +0 | West walls | 20 columns × 3 words. 2 bits per square (from the low bits). Indexed [east-west x][north-south y] |
| +120 | South walls | Same as above |
| +240 | East walls | Same as above |
| +360 | North walls | Same as above |
| +480 | FIGHTS | Rooms (20 columns × 2 words, 1 bit) |
| +560 | SQREXTRA | Special number of the square, 0–15 (20 columns × 5 words, 4 bits). 0 = none |
| +760 | SQRETYPE | Kind of specials 0–15 (4 words, 4 bits) |
| +768, +800, +832 | AUX0, AUX1, AUX2 | A value for each special (16 words each) |
| +864 | ENMYCALC | [09](09-encounters-and-rewards.md) |

- x points east and y points north (0–19). (0, 0) on level 1 of #1 is the stairs to the castle.
- Wall values: 0 = none, 1 = wall, 2 = door, 3 = hidden door.
- Each square has its own walls in 4 directions, so they can disagree with the neighboring square (one-way passages and so on). On level 10 of #1, 95–100% agreed.
- The maze wraps around at the edges (east of x = 19 is x = 0).
- The game numbers the directions 0 north, 1 east, 2 south, 3 west (RUNNER p4 chooses the wall array by direction).

## 2. Kinds of specials (the case statement of RUNNER p16)

| Value | Kind | Processing | Use of AUX |
|---:|---|---|---|
| 1 | STAIRS | p20 "STAIRS GOING UP/DOWN" → p18 | To (x = AUX2, y = AUX1) on level AUX0. Up if AUX0 < the current level. AUX0 = 0 is the castle |
| 2 | PIT | p23 "A PIT!" → p22 | For each living character, if random mod 25 + level > agility, AUX2 d AUX1 + AUX0 damage |
| 3 | CHUTE | p19 "A CHUTE!" → p18 | Destination the same as STAIRS |
| 4 | SPINNER | p17 | Changes the facing at random |
| 5 | DARK | p21 "IT'S VERY DARK HERE" | − |
| 6 | TRANSFER | p18 | Destination the same as STAIRS (if the level is the same, the level stays) |
| 7 | OUCHY | p24 "OUCH!" → p22 | Same as PIT |
| 8 | BUTTONZ | p27 "THERE ARE BUTTONS ON THE WALL" | Buttons for levels AUX2–AUX1. If AUX0 > 0, the arrival position is random |
| 9 | ROCKWATE | Sets the level to −99 | Rock. Fills areas that cannot be walked into (level 10 of #1). Entering it by teleporting or similar probably wipes out the party |
| 10 | FIZZLE | Global 13 = 1 | Spells do not work |
| 11 | SCNMSG | p25 | AUX1 = message number, AUX2 = kind, AUX0 = value |
| 12 | ENCOUNTE | p26 | [09](09-encounters-and-rewards.md) 1.3 |

### 2.1 Kinds of SCNMSG (AUX2; the case statement of SPECIALS p17, p18 in #2, p19 in #3)

For kinds 1, 4 and 8, AUX0 also serves as the number of times left (if 0, nothing happens; if positive it is decreased by 1, and when it reaches 0 the square is turned back to normal and written back).

| Kind | Procedure (#1) | Behavior |
|---:|---|---|
| 0, 1 | − | Only shows the message |
| 2 | p22 | Gives item number AUX0 to someone who can carry it |
| 3 | p23 | "#) TO WADE": choose who goes into the water |
| 4 | p25 | "SEARCH (Y/N) ?": 2.1.1 below |
| 5 | p27 | Passable if someone has item number AUX0. Otherwise the party is pushed back |
| 6 | p28 | Passable if everyone's alignment is in the bits of AUX0 (1 good, 2 neutral, 4 evil) |
| 7 | p29 | If AUX0 = 99, light +50; if −99, the light goes out |
| 8 | p30 | Sends the party back to the castle ("BEGONE, STRANGERS!" on level 1 of #1) |
| 9 | p36 | Places room battles within AUX0 squares around it, and removes this square's |
| 10 | p31 | "ANSWER ?": a riddle |
| 11 | p32 | "FEE IS": pay AUX0 gold |
| 12– | − | Only in #2 and #3. Kind 12 in #2 is "A FIERY FACE APPEARS BEFORE YOU AND …". The contents have not been traced |

#### 2.1.1 Kind 4 (search)

- AUX0 > 0: fight monster number AUX0 (any number of times). MURPHY'S GHOST on level 1 of #1.
- AUX0 ≤ −1000: item number −AUX0 − 1000 (any number of times). The BRONZE KEY on level 1 of #1 (−1097).
- −1000 < AUX0 < 0: item number −AUX0 (only once; taking it sets AUX0 = 0 and writes the maze data back).

Example: level 4 of #1 has a square that gives the BLUE RIBBON (kind 2) and squares that cannot be passed without the BLUE RIBBON or the STATUETTE/BEAR (kind 5).

### 2.2 Message text

The number is AUX1.

- Apple II version: `SCENARIO.MESGS`. 42 bytes per line (STRING[39] and a word that is 1 on the last line of a message), 12 lines per block. The message number is the line number, and the message continues until the last-line mark.
  #2 and #3 are encrypted: char = (cipher + 69 + line number + 3 × position (from 1)) mod 256 (SPECIALS p21 of #2). #1 is not encrypted.
- ASCII ports (PC-98, PC-8801, MSX2, PC-DOS): one line at a time from message 15000 + 50 × number of `ASCII.KRN`. The last line starts with `^`.
  The wording is a little different from the Apple II version (line wrapping and phrasing).
- Japanese: the same number in `KANJI.KRN` (with kanji and kana; PC-98 version) and `KANA.KRN` (kana; PC-98, PC-8801 and MSX2 versions).
  Same format and cipher as `ASCII.KRN`, with the text in Shift JIS. The first and last lines of a paragraph start with `$`. The PC-DOS version does not have them.

## 3. How WizRoster shows them

The "Maze" tab of the game data window (`MazeView`, `MazeInfo`).

- East is right and north is up. Walls are drawn just inside each square, so a wall on one side only appears in only one of the two squares.
- Rooms, darkness and rock are shown by color, other specials by a one-character symbol.
- Hovering over a square shows its coordinates and contents (the first line of a message); on the right is the list of the level's specials (messages in full).
- Messages can be shown in kanji, kana or English (only those the version has). Kanji first (kana if there is none). The chosen language is kept when the window is reopened or when switching to another disk in the same file.
- Even in the Japanese KRNs, the names of races, classes, statuses, spells, items and monsters stay in English (only the on-screen prompts and maze messages are Japanese). So the language choice affects only the maze messages.
