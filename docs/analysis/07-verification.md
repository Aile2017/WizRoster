# 07. What was confirmed, and what is still unknown

English | [日本語](07-verification.ja.md)

## 1. Confirmed in the game (first survey, PC-98 and PC-DOS #1)

The bytes on the disk were rewritten directly and the behavior was checked in the game (an emulator).

| What was done | Result |
|---|---|
| Moved characters from the dup disk to the boot disk (PC-98 version) | Succeeded by copying the character area to the same position (the file layout of both disks was the same) |
| Taught a mage all 21 spells | Succeeded by setting the known spell bits (+138). Every spell could be cast |
| Taught a priest all 29 spells | Same as above |
| Set the spell points to 9 | **Had no effect**. The game recalculates them from the level and the known spells |
| Revived a dead character | Succeeded by changing the status (+40) from 5 to 0 and restoring HP to max |
| Restored a LOST character | Succeeded by changing the status from 7 to 0. The character appeared in the tavern list |
| Moved 7 characters from the PC-98 version to `SAVE1.DSK` of the PC-DOS version | Succeeded by writing the records (the format is the same) |

For reference: the spell points of a Lv12 mage in the PC-DOS version are 9, 9, 8, 6, 4, 3, 0, and those of a Lv13 priest are 9, 9, 9, 7, 6, 4, 1.
Getting 9 points at every spell level needs a fairly high level.

## 2. Confirmed by WizRoster's tests

`tests/WizRoster.Tests` (xUnit). Real images are used if you have them locally.

- All images of the 5 platforms, #1–#3 (21 files), can be opened, and the platform and scenario are identified correctly.
- Saving changes only the area of the character records (#1 of PC-98, PC-DOS, MSX2, Apple II and PC-8801). For D88, the second disk is not changed.
- Item names, spell names, the experience table and the names of races and so on are read correctly on each platform.
- Decryption of `ASCII.KRN` and expansion of its abbreviations.
- The saving throw formula matches the values of real characters.
- The relation between experience and level matches real characters.

## 3. Still unknown

| Item | Status |
|---|---|
| Part of the monster record | The number appearing, HP dice, HP regained, group partners and their chance, and the encounter limit are guesses from the data ([08](08-monsters.md) 1) |
| Calculating experience | The calculation when a monster's EXPAMT is 0 has not been traced |
| The third saving throw | Not used by any check (#1–#3). It is only calculated |
| Abbreviations in `ASCII.KRN` (`w`, `x`, `y`) | The expansions are guesses |
| How the game behaves after values are rewritten | When rewritten values (saving throws, AC, spell points, etc.) get recalculated has not been traced |
| How disks edited and saved with WizRoster behave in the game | Not tried yet |
| Resuming a party left in the maze | The processing has not been traced |
| The game program of the PC-DOS, MSX2 and PC-8801 versions | Hardly analyzed (assumed to be the same as PC-98). Only the dice procedure and the interpreters' handling of division by 0 were checked ([11](11-maelific.md)) |
| The MAELIFIC division by zero | The cause and the differences between platforms were confirmed in the program ([11](11-maelific.md)). Not made to happen in the game |
| #4 and #5 | Not supported because the format is different |
