# WizRoster

English | [日本語](README.ja.md)

A character editor for the UCSD p-System versions of Wizardry #1–#3 (Windows / C# WinForms / .NET 10).

It reads the 20 characters and the master data (items, spells and more) from `SCENARIO.DATA` inside a disk image, lets you edit them, and writes them back.
File locations come from the p-System directory and data locations from the `SCENARIO.DATA` table of contents, so no fixed per-platform offsets are hard-coded.

![WizRoster with the user disk of the Apple II version of #1 open](docs/images/screenshot.png)

## Supported disks

| Platform | Image | Scenarios |
|---|---|---|
| PC-98 | FDI | #1 Proving Grounds of the Mad Overlord / #2 The Knight of Diamonds / #3 Legacy of Llylgamyn |
| PC-DOS | Raw image (WIZDOS `.DSK`, master disk `.img`) | Same as above |
| MSX2 | 720KB raw image | Same as above |
| Apple II | 140KB `.dsk` (DOS 3.3 order) | Same as above |
| PC-8801 | D88 | Same as above |

## Main features

- Edit all 20 characters, switching between them with tabs (basic values, attributes, saving throws, poison, possessions, spells, and the raw values of the remaining fields)
- Names of items, spells, races and so on are read from the opened disk
- Warnings for values that break the game's rules (class requirements, items the class cannot equip, experience versus level, etc.)
- Copy and swap between slots; export and import a single character (`.wchr` / `.json`)
- Edit the stock counts of Boltac's Trading Post
- Lists of items, monsters and reward tables, with a form to edit each entry (saving writes only the changed bytes). Also shows the levels where a monster appears, its rewards, and where each item can be obtained
- Maze maps (walls, doors, rooms, special squares and messages; read-only)
- Kanji character names on the PC-98 version
- English and Japanese screens (follows the Windows display language; can be changed in File → Settings, along with the font)
- Before saving, the original file is kept as `.bak_<date-time>`

## Screenshots

The screenshots show the editor with a game disk open. The game data and pictures in them (such as the monster picture) are shown here only to illustrate the tool, and their copyright belongs to their owners.

Item list (MURAMASA BLADE selected):

![Item list](docs/images/items.png)

Monster list (HIGHWAYMAN selected):

![Monster list](docs/images/monsters.png)

Maze map (level 1):

![Maze map](docs/images/maze.png)

## Usage

Download a zip from [Releases](https://github.com/Aile2017/WizRoster/releases) and run `WizRoster.exe` (64-bit Windows 10/11).
`WizRoster-<version>-win-x64.zip` runs as is; the smaller `...-runtime-required.zip` needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
`README.txt` in the zip explains the basics. No game data is included.

From the source:

```
dotnet run --project src/WizRoster -- <path to image>
```

Files can also be opened from the menu or by drag and drop. Do not save while an emulator has the image open.
See [docs/spec/02-design.md](docs/spec/02-design.md) for how to build a single-file exe and the release packages.

## Documentation

- [docs/README.md](docs/README.md): table of contents
- Disk analysis: [docs/analysis/](docs/analysis/) (image formats, `SCENARIO.DATA`, character and item records, `ASCII.KRN`, analysis of the game program)
- Program specification: [docs/spec/](docs/spec/) (screens and features, structure and design)

## Layout

- `src/WizRoster.Core`: reading and writing disk images, scenarios and characters (no UI dependency)
- `src/WizRoster`: the WinForms UI
- `tests/WizRoster.Tests`: xUnit tests (they use real images if you have them locally; see [docs/spec/03-local-files.md](docs/spec/03-local-files.md) for the files a clone does not contain)
- `tools/pcode`: Python scripts for examining the game's p-code
- `tools/msxpics`: a tool that copies the MSX2 monster pictures into PC-98 and PC-8801 images

## License

[MIT License](LICENSE). Wizardry is a trademark of its owners; this project is not affiliated with them, and no game data is included. The copyright of the game data and pictures that appear in the screenshots belongs to their owners.
