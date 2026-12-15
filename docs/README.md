# WizRoster documentation

English | [日本語](README.ja.md)

## Disk analysis (`analysis/`)

Results of analyzing the disk images of the UCSD p-System versions of Wizardry #1–#3 (PC-98, PC-DOS, MSX2, Apple II, PC-8801).

| Document | Contents |
|---|---|
| [01-disk-images.md](analysis/01-disk-images.md) | Image formats (FDI, raw image, Apple II, D88), UCSD volumes and directories, files on each platform, how to identify the platform and scenario |
| [02-scenario-data.md](analysis/02-scenario-data.md) | The `SCENARIO.DATA` table of contents, data layout, spell name table, experience table, names of races, classes and so on, differences in #2 and #3 |
| [03-character-record.md](analysis/03-character-record.md) | Every field of the character record (208 bytes) |
| [04-items-and-spells.md](analysis/04-items-and-spells.md) | Item records (78 / 46 bytes), lists of items and spells in #1, comparison between platforms |
| [05-ascii-krn.md](analysis/05-ascii-krn.md) | Structure and cipher of `ASCII.KRN`, the message file of the ASCII ports |
| [06-game-program.md](analysis/06-game-program.md) | Analysis of the game program (p-code): saving throws, poison, characters left in the maze, spell points, HP on level up, combat abilities, Boltac's stock, and more |
| [07-verification.md](analysis/07-verification.md) | What was confirmed in the game, what was confirmed by tests, and what is still unknown |
| [08-monsters.md](analysis/08-monsters.md) | Monster records (158 / 94 bytes), monster class and special ability numbers, the picture file formats |
| [09-encounters-and-rewards.md](analysis/09-encounters-and-rewards.md) | Monster encounters (encounter ranges on each maze level, fixed-square battles) and reward tables (gold, items, traps) |
| [10-maze.md](analysis/10-maze.md) | Maze maps (walls, doors, rooms, kinds of special squares and the meaning of their AUX values) |
| [11-maelific.md](analysis/11-maelific.md) | The MAELIFIC division by zero in #1: the cause (a die with 0 sides) and whether each platform stops (analysis of the dice procedures and the interpreters) |

How certainty is marked (common to all documents):

- **Confirmed (game)**: changed the data and checked the behavior in the game
- **Confirmed (program)**: checked by analyzing the game program (p-code)
- **Confirmed (data)**: checked by comparing values across several disks and characters
- **Guess**: inferred from trends in the values or general knowledge of Wizardry
- **Unknown**: the meaning is not known

## Program specification (`spec/`)

| Document | Contents |
|---|---|
| [01-features.md](spec/01-features.md) | Screens and features, input checks, warnings, saving, export and import formats |
| [02-design.md](spec/02-design.md) | Structure (projects and main classes), processing flow, tests, building and distribution |
| [03-local-files.md](spec/03-local-files.md) | Files that are not in the repository (disk images and others): what the tests and tools need, where to put it, and what happens without it |

## Research scripts

`tools/pcode/`: Python scripts for analyzing the game program (p-code) ([description](../tools/pcode/README.md)).

`tools/msxpics/`: a tool that copies the MSX2 monster pictures into PC-98 and PC-8801 images ([description](../tools/msxpics/README.md)).
