# 01. Screens and features

English | [日本語](01-features.ja.md)

## 1. Supported disks

| Platform | Image | Scenarios |
|---|---|---|
| PC-98 | FDI | #1–#3 |
| PC-DOS | Raw image (`WIZn.DSK`, `SAVEn.DSK`), master disk images (320KB / 720KB `.img`) | #1–#3 |
| MSX2 | 720KB raw image | #1–#3 |
| Apple II | 140KB `.dsk` (DOS 3.3 order; the scenario disk) | #1–#3 |
| PC-8801 | D88 (several disks in one file) | #1–#3 |

The format is identified from the contents, not from the file extension. #4 and #5 are not supported.

## 2. Opening and saving files

- Ways to open: the menu "File → Open", the "Open" toolbar button, drag and drop onto the window, or a command-line argument (`WizRoster.exe <image>`).
- After opening, the platform and scenario are shown in the title bar and at the left of the status bar, for example "PC-DOS #2 The Knight of Diamonds".
  The status bar also shows the image format, the volume name, the scenario name, where the names (item names, spell names, races, etc.) came from, and the file location.
- **Save**: the original file is copied to `<name>.bak_yyyyMMdd_HHmmss`, then the data is written to a temporary file that replaces the original.
  Only the character records are rewritten; no other bytes change.
- **Save As**: saves to another file (a backup is kept if the destination already exists).
- If there are unsaved changes, you are asked to confirm before another file is opened or the program exits.
- If saving fails (for example because an emulator has the file open), the reason is shown.

### 2.1 D88 (several disks)

- The disk that holds the characters is selected automatically.
- "File → Switch disk" lists each disk's name, whether it has characters and whether it is write-protected, and lets you switch.
- A write-protected disk (the master disk) can be opened and edited but is not saved (trying to save shows the reason and suggests "Export").
  "[write-protected]" is shown in the title and status bar.

## 3. Screen layout

- Top: the menus (File, Character, Tools, View) and the toolbar.
- 20 tabs (slots 0–19). A tab is labeled "number: name", an empty slot "(empty)", and a changed slot gets `*`.
- The tab of an empty slot shows only the buttons "Create a character in this slot" and "Import from a file".
- A character tab is divided into the following sections.

| Section | Contents |
|---|---|
| Basic | Name, password, race, class, alignment, status, poison, age (in weeks, also shown as years and weeks), in maze, level and max level, HP and max HP, AC, gold, experience |
| Experience note | "Experience is worth Lv ○ / ○○ more to Lv ○", and a "Match level" button |
| Attributes | Strength, IQ, Piety, Vitality, Agility, Luck |
| Saving throws | Poison/paralysis/death / Stoning / Unused / Breath/gas / Spells/traps. Hovering over an item shows what it is used for, the condition for avoiding, the class and race modifiers, and the formula |
| Possessions | A list of 8 rows (item, equipped, cursed, identified). "▲ Up" and "▼ Down" move the selected row. The detail pane below shows information about the item only while a row is selected |
| Spells | Check lists of the 21 mage and 29 priest spells, and the spell points for each level |
| Other (raw values) | The fields from +174 on, edited as raw numbers (enter hexadecimal with a `0x` prefix) |
| Hex | Hexadecimal view of the 208 bytes |
| Warnings | Values that break the game's rules (chapter 5 below) |

- The names in the race, class, status and alignment combo boxes are taken from the disk (`ASCII.KRN`, then the names in the table of contents, then the built-in names, which are the game's English names such as `HUMAN` and `FIGHTER`).
- The item and spell lists are also read from the opened disk. #3 records possessions as "1000 + item number", so choosing an item from the list writes that number automatically (the display shows the number in the item table). A number without the 1000 added is warned about, and importing JSON or `.wchr` adds 1000.
- In the possessions, setting a row in the middle to "(none)" moves the rows below it up (the game reads only "number of possessions" entries from the top).
- Changing possessions or equipment does not recalculate the values derived from equipment (AC, to-hit, number of attacks, damage, saving throws, etc.; +174 to +198 in "Other"). The game recalculates them when the character re-equips ([06-game-program.md](../analysis/06-game-program.md) 3.5).
- The poison field cannot be edited while the character is left in the maze (+204 is not 0 and +200 to +204 hold the location).

### 3.1 Language and font

- The screen is in English or Japanese. At first it follows the Windows display language (Japanese if Windows is Japanese, otherwise English).
- "File → Settings" changes the language and the font (name and size). The settings are kept in `%AppData%\WizRoster\settings.json` and take effect the next time WizRoster starts.
- The default font is Segoe UI. One font is used for the whole screen. Character names and maze messages on the disks of the Japanese versions (PC-98, PC-8801, MSX2) can contain kana and kanji; Segoe UI has no Japanese characters, so Windows draws them with a linked Japanese font (font linking). If the chosen font is not installed, Segoe UI, Yu Gothic UI, Meiryo UI and MS UI Gothic are tried in that order.
- The settings dialog shows a sample with Japanese text, so that you can see whether a font has Japanese characters (in a font without them they may be shown as boxes).
- The names read from the disk (items, spells, monsters, races, classes and so on) are shown as they are, whatever the language.
- In Japanese fonts such as Yu Gothic UI, the backslash `\` of file paths looks like `¥`.

## 4. Operations

| Menu | Operation |
|---|---|
| File → Settings | The screen language and the font (3.1) |
| Character → Copy to Another Slot | Duplicates the selected character into another slot (asks before overwriting) |
| Character → Swap with Another Slot | Swaps two slots |
| Character → Export / Import | Saves one character to a file or loads one from a file (chapter 6) |
| Character → New | Creates a level 1 human fighter (named `NEW<number>`) |
| Character → Delete (Empty the Slot) | Overwrites the slot with the contents of an empty slot on the opened disk |
| Character → Revert This Slot | Returns to the contents last saved (or loaded) |
| Tools → Learn All Mage / Priest Spells | Sets the bits of the known spells and fills in the spell points of that school with the same calculation as the game (from class and level; [06-game-program.md](../analysis/06-game-program.md) 3.3) |
| Tools → Forget All Spells | Clears all the bits |
| Tools → Match Experience to Level | Sets experience to the minimum needed for the current level |
| Tools → Restore Full HP | Sets HP to max HP |
| Tools → Set Status to OK | Sets the status to OK, sets HP to max if it is 0 or less, and removes poison (while left in the maze, poison is not touched so the location is kept) |
| Tools → Identify and Uncurse All Possessions | Marks all possessions identified and removes curses |
| View → Items (F7) / Monsters (F8) | Shows the item and monster tables read from the disk as a list. Click a column header to sort; selecting a row shows "Edit" (a form) and "Details" below. Monsters also show their picture. You can keep editing characters while the window is open; it closes when another image is opened. Editing and saving are described in 4.1 |
| (Item list details) | Shows special powers by the name of their effect. As sources of the item, shows for each reward table that can contain it the chance per battle and the monsters that use that table (room and wandering), and the maze squares where it can be obtained ([09](../analysis/09-encounters-and-rewards.md) 3.1) |
| (Monster list) | A "Levels" column. The details show the encounter chance on each level, fixed-square battles, the monsters it appears with as a group, and the contents of the REWARD1 and REWARD2 tables (gold, items, traps) ([09](../analysis/09-encounters-and-rewards.md)) |
| View → Maze Maps (F9) | A 20×20 map for each level (walls, doors, hidden doors, rooms, darkness, rock, special squares). Hovering over a square shows its coordinates and contents; on the right are the level's special squares and the message text. Messages can be shown in kanji, kana or English (only those the version has; at first English on the English screen, and kanji, otherwise kana, on the Japanese screen). The letters on the map are S = stairs, P = pit, C = chute, R = spinner, T = teleport, O = OUCH, E = elevator, F = spells do not work, M = message, B = fixed battle (the Japanese screen uses one kanji each) ([10](../analysis/10-maze.md)) |
| Tools → Boltac's Trading Post Stock | Edits a list of the stock count of each item (−1 = unlimited, 0 = not sold). Also shows whether the item is on sale (cursed items are not). Saving writes only the 2 stock bytes of the item table |

### 4.1 Editing items, monsters and reward tables

The "Edit" tab below the item list and the monster list edits the selected entry (the maze map is read-only). Reward tables are viewed and edited in the "View → Reward Tables" (F10) window.

- **Pages**: there are many fields, so the form is split into sub-tabs (items: Basic, When equipped, When used, Targets; monsters: Basic, Attacks, Spells and traits, Partners and rewards). Classes are shown in two rows, basic classes (fighter, mage, priest, thief) and elite classes (bishop, samurai, lord, ninja); the monster class bits are shown in two rows, fighter–mythical and dragon–enchanted. The monster picture is shown on the right in both the "Edit" and "Details" tabs.
- **Form**: dice are three number fields "count d sides + bonus"; bit sets such as classes, purposed-against, protection, resistance, special abilities and breath are check boxes; type, alignment, spell, special, change-to item, reward table and group monster are chosen by name from combo boxes. Fields whose meaning has not been confirmed in the references are marked "(unconfirmed)".
- **Reward tables**: the list shows whether there is a chest, the trap candidates, a summary of the contents and the number of monsters using the table; "Details" lists those monsters. "Edit" changes whether there is a chest, the trap bits, the number of rows (0–9), and for each row the chance and either the gold formula or the item range (first number, number of candidates, chance and count of upgrades, number step). One table is shared by several monsters, so changing it changes the rewards of all of them. Dice with 0 sides, item numbers that do not exist, and chances outside 0–100 are warned about.
- **Names**: can be edited only in versions that keep the name in the record (Apple II #1 and #2, PC-98 #1, etc.). In versions whose names are in `ASCII.KRN` (PC-DOS, the ASCII ports of #2 and #3, etc.) the name fields are disabled (the KRN is an encrypted, indexed file and is not rewritten).
- **Warnings**: dice with 0 sides (on Apple II, MSX2 and PC-8801 #1 and others, division by zero stops the game in combat, like MAELIFIC's `1d0+1` in #1; [analysis/11](../analysis/11-maelific.md)), change-to items, spells, reward tables, group monsters or pictures that do not exist, equipment that no class can equip, and so on, are shown at the top of the form.
- **Change marks**: changed rows are shown in another color in the list. "Revert this record" and "Revert all" undo the changes. The main window title gets `*`.
- **Saving**: written together with the characters and Boltac's stock by the main window's Save and Save As. Only the bytes of changed fields are written (unknown fields and bytes with the same value are not touched), and the original file is kept as `.bak_<date-time>` before saving. Boltac's stock is not written here (it has its own window). Experience (for monsters; the data is 0 and the game computes it) is not editable.
- **Other disks**: for a file with several disks, such as D88, saving asks whether to write the same changes to the other disks in the file (except write-protected ones). For game and user disks that are separate files, as in the MSX2 version, open each file and make the same edits (they are not copied automatically).

## 5. Input ranges and warnings

### 5.1 Input ranges

| Field | Range |
|---|---|
| Level, max level, HP, max HP, age, poison | 0–32,767 |
| AC | −32,768–32,767 |
| Gold, experience | 0–999,999,999,999 |
| Attributes, saving throws | 0–31 |
| Spell points | 0–9 |
| Name | Up to 15 ASCII characters (space to `~`). The PC-98 version also allows kanji and kana (up to 15 bytes of Shift JIS; a kanji takes 2 bytes) |
| Password | Up to 15 ASCII characters (space to `~`) |
| Other (raw values) | −32,768–32,767 for signed fields, 0–65,535 for bit sets |

If the disk already holds an out-of-range value, the screen shows it clamped to the nearest limit and a warning reports the actual value (if you do not touch it, the original value is saved unchanged).

### 5.2 Warnings (values that break the game's rules)

Input is not blocked; the issues are only shown in the warnings section.

- Race, class, status or alignment values outside the game's range
- Values outside the data range (level and similar fields of 32,768 or more, a word of gold or experience over 9,999)
- Attributes over 18
- Class requirements (attributes, alignment) not met. The requirements follow general Wizardry knowledge (fighter: Str 11; mage: IQ 11; priest: Pie 11, good or evil;
  thief: Agi 11, neutral or evil; bishop: IQ 12, Pie 12, good or evil; samurai: Str 15, IQ 11, Pie 10, Vit 14, Agi 10, good or neutral;
  lord: Str 15, IQ 12, Pie 12, Vit 15, Agi 14, Luck 15, good; ninja: all 17, evil)
- HP over max HP, level over max level, HP remaining while dead or worse
- Not enough experience for the level (more experience only means the character has not leveled up at the inn yet, so it is not warned about)
- Possessions: count outside 0–8, item numbers not in the item table, a class that cannot equip the item, equipment of a different alignment, two or more items equipped in the same slot, a non-equipment item equipped
- Spells: the unused bit 0 or a number not in the table is set, spell points over 9

## 6. Export and import formats

| Format | Contents |
|---|---|
| `.wchr` | The raw 208 bytes. Restored exactly as is |
| `.json` | A human-readable format. Imported by taking `Raw` (the 208 bytes in hexadecimal) as the base and overwriting it with the value of each field |

JSON fields: `Name`, `Password`, `InMaze`, `Race`, `Class`, `Status`, `Alignment` (and their names), `Age`, `Attributes`[6], `SavingThrows`[5],
`Gold`, `Experience`, `Level`, `MaxLevel`, `Hp`, `HpMax`, `ArmorClass`, `Items` (each with `Index`, `Name`, `Equipped`, `Cursed`, `Identified`),
`Spells` (bit numbers), `SpellNames`, `MageSpellPoints`[7], `PriestSpellPoints`[7], `Extra` (positions such as `"+174"` and their values), `Raw`.

- On import, values are checked against the ranges in 5.1, and if any are out of range they are all listed in one error.
- `Extra` accepts only the positions shown in "Other" (other positions, such as the name, cannot be rewritten this way).
- A character with out-of-range values cannot be read back from JSON; move it with `.wchr` instead.
- Characters can be moved between platforms (the record format and item numbers are the same). Moving between scenarios changes what the item numbers mean, so be careful.
