# 09. Monster encounters and rewards

English | [日本語](09-encounters-and-rewards.ja.md)

Which levels a monster appears on, and what it leaves when defeated, are not decided by the monster record itself.
Encounters are held by the data of each maze level (zone ZMAZE), and rewards by the reward tables (zone ZREWARD).
This was confirmed by analyzing the game program of Apple II #1 (RUNNER, REWARDS, SPECIALS), and PC-98 #1 was confirmed to use the same calculation (2026-11-30).

## 1. One maze level (TMAZE, 894 bytes)

One level per 1024 bytes. UNUSEDXX[1] in the table of contents of the PC-DOS version is also 894.

| Offset | Name | Contents | Certainty |
|---:|---|---|---|
| +480 | FIGHTS | Room squares (20×20, 1 bit) | Confirmed (program; referred to by the encounter code in RUNNER) |
| +560 | SQREXTRA | Special number of each square (20×20, 4 bits) | Confirmed (data) |
| +760 | SQRETYPE | Kind of specials 0–15 (4 bits each, 4 words) | Confirmed (program) |
| +768 | AUX0 | A value for each special (16 words) | Confirmed (program) |
| +800 | AUX1 | Same as above | Confirmed (program) |
| +832 | AUX2 | Same as above | Confirmed (program) |
| +864 | ENMYCALC | 3 sets for choosing wandering monsters (5 words each) | Confirmed (program) |

+0–+479 are the walls ([10](10-maze.md)).

### 1.1 Choosing wandering monsters (RUNNER p13; p48 in the PC-98 version)

```
set = 1
while random mod 4 = 2 and set < 3: set + 1          (set 1 3/4, set 2 3/16, set 3 1/16)
n = 0
while random mod 100 < PERCWORS and n < WORSE01: n + 1
number = MINENEMY + random mod RANGE0N + MULTWORS × n
```

One set of ENMYCALC is, in order, (MINENEMY, MULTWORS, WORSE01, RANGE0N, PERCWORS).
This is the monster of the first group. Group partners (TEAM and TEAMPERC of the monster) are added after it.

### 1.2 Kinds of encounter and rewards (REWARDS p4)

| Kind of encounter (global 12) | Reward |
|---|---|
| 0: a square that is not a room | REWARD1 |
| 1: a room square (the condition has not been traced) | REWARD1. Gold is probably doubled |
| 2: a room square, or a fixed-square battle (ENCOUNTE) | REWARD2 |

### 1.3 Fixed-square battles

| Kind of square | Contents |
|---|---|
| 12 ENCOUNTE (RUNNER p26) | Monster number AUX2 (+ random mod AUX1 if AUX1 > 1). AUX0 is the number of times left; it is decreased by 1 for each battle, and at 0 the square is turned back into a normal square and the maze data is written back. If negative, any number of times. Encounter kind 2 (REWARD2) |
| 11 SCNMSG, AUX2 = 4 (SPECIALS p25) | On Y to "SEARCH (Y/N) ?", monster number AUX0 if AUX0 > 0 (any number of times; encounter kind 0). An item if AUX0 < 0 |

Examples: MURPHY'S GHOST on level 1 of #1 is a SCNMSG "search", and WERDNA on level 10 is ENCOUNTE.
SOUL TRAPPER and DELF in #3 do not appear in the maze data (they are probably produced by event handling).

The game rewrites the times left of ENCOUNTE, so on a disk that has been played they may be lower or gone.

## 2. The reward table (TREWARD, 168 bytes)

6 per 1024 bytes. UNUSEDXX[3] in the PC-DOS version is also 168.

| Offset | Name | Contents |
|---:|---|---|
| +0 | BCHEST | Whether it is a chest |
| +2 | BTRAPTYP | Trap bits (table below) |
| +4 | REWRDCNT | Number of rows used (the remaining rows may hold old values) |
| +6 | REWDCALC × 9 | 9 words per row |

One row (REWDCALC): PERCENT, ITEM (an item if true), 7 values (A–G).
The row's reward appears only when `random mod 100 ≤ PERCENT` (REWARDS p26; p28 in the PC-98 version).

| Kind | Calculation |
|---|---|
| Gold | (A d B + C) × D × (E d F + G). This is shared by everyone |
| Item | A (MININDX) + B (MFACTOR) × number of upgrades + random mod D (RANGE). Upgrades continue while 1d100 ≤ E (PERCBIGR), up to C (MAXTIMES) times. If the number reaches the number of items, the last number is used. If D = 0, only number A |

The item is given to a randomly chosen character who is alive and has fewer than 8 possessions (PC-98 REWARDS p31).

### 2.1 The old calculation of Apple II #1

Only the game program of Apple II #1 calculates items differently (REWARDS p29).

- Number = A + B × number of upgrades + (1d D + 1). That is, the number is 2 higher. "Items 1–15" of reward table 10 in #1 become items 3–17, and LONG SWORD and SHORT SWORD never appear.
- The upgrade check is 1d100 + 1 < E.
- The dice function does not check for 0 sides (newer versions do).

Apple II #2 and #3, and #1 of the PC-98, MSX2 and PC-DOS versions use the new calculation.

### 2.2 Trap bits (REWARDS p9 and p11)

| Bit | Trap |
|---:|---|
| 0 | No trap (TRAPLESS CHEST) |
| 1 | Poison needle (POISON NEEDLE) |
| 2 | Gas bomb (GAS BOMB) |
| 3 | One of crossbow bolt, exploding box, splinters, blades or stunner (random mod 5) |
| 4 | Teleporter |
| 5 | Mage blaster (ANTI-MAGE) |
| 6 | Priest blaster (ANTI-PRIEST) |
| 7 | Alarm (ALARM) |

One of the set bits is chosen. On shallow levels a chest is more likely to have no trap (no trap if random mod 15 > 4 + level).

## 3. How WizRoster shows them

A "Levels" column is added to the monster list of the game data, and the description below it shows the chance on each level (the chance of appearing as the first monster),
fixed-square battles, the monsters it appears with as a group, and the contents of the REWARD1 and REWARD2 rewards (`EncounterInfo`).

### 3.1 Where items can be obtained

Selecting an item in the item list of the game data shows where it can be obtained in the description below (`EncounterInfo.ItemSourcesText`).

- **Battles that give it**: the reward tables are searched in reverse, and for each table that can give the item, the chance per battle and the monsters that use the table (room = REWARD2, wandering = REWARD1) and the levels where they appear are listed.
  The chance is the sum over rows of "random mod 100 ≤ PERCENT" ((PERCENT + 1)%) × the chance that the item is chosen within the range. Losing the contents to a chest trap is not considered.
  The reward is decided by the first monster, so the tables of monsters that appear as group partners are not used.
- **Squares that give it**: message squares of kind 2 (obtain) and 4 (search, with a negative AUX0) ([10](10-maze.md) 2.1).
- For Apple II #1, the reverse search uses the old calculation (the numbers are off by 2).
