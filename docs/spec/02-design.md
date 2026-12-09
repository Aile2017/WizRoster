# 02. Structure and design

English | [日本語](02-design.ja.md)

## 1. Projects

| Project | Contents |
|---|---|
| `src/WizRoster.Core` (.NET 10 class library) | Reading and writing disk images, UCSD directories, `ASCII.KRN`, `SCENARIO.DATA` and characters. No UI dependency |
| `src/WizRoster` (.NET 10 WinForms) | The UI |
| `tests/WizRoster.Tests` (xUnit) | Tests |
| `tools/pcode/` (Python) | Scripts for examining the game's p-code (independent of the app) |

## 2. Main classes (WizRoster.Core)

| Namespace | Class | Role |
|---|---|---|
| `Disk` | `IBlockImage` | Reads and writes 512-byte blocks. Write protection, disk number and name (D88) |
| | `LinearImage` | An image whose blocks are contiguous (FDI, raw image, MSX2, etc.). Holds the start offset |
| | `AppleDosOrderImage` | Apple II DOS 3.3 order `.dsk` (reorders sectors) |
| | `TrackImage` | PC-DOS master disk images stored track by track (320KB with side 1 in reverse order, 640KB disks in 720KB images) |
| | `D88Disk`, `D88Image` | Parsing D88, and reading and writing the blocks of one disk |
| | `ImageLoader` | Identifies the format and returns candidate volumes that contain `SCENARIO.DATA` |
| `Ucsd` | `UcsdDirectory` | The directory (blocks 2–5) |
| `Krn` | `KrnMessageFile` | Index and decryption of `ASCII.KRN`, and expansion of abbreviations. Also reads `KANJI.KRN` and `KANA.KRN` (Shift JIS), which have the same format |
| `Scenario` | `ScenarioFile` | Table of contents, record locations, reading items, spell names, the experience table and names, reading and writing characters |
| | `EditableRecords<T>` | Working copies for editing the item, monster and reward tables. Writes only the bytes of changed fields, and on save writes to the image only the bytes that differ from the last save (`ScenarioFile.SetItem`, `SetMonster`, `SetReward`, `WriteRecordEdits`) |
| | `NameTables` | Names of races, classes, statuses and alignments (`ASCII.KRN`, then the table of contents, then the defaults) |
| | `EncounterInfo` | Descriptions of the levels where monsters appear, their rewards, and where items are obtained |
| | `MazeInfo` | Descriptions of maze squares (kinds of special squares, kinds of messages) |
| | `MazeMessages` | Maze messages (`SCENARIO.MESGS`, `ASCII.KRN`, `KANJI.KRN`, `KANA.KRN`) |
| `Model` | `Character` | The 208-byte record. Values are read and written directly in `Raw` (unknown fields are kept as they are) |
| | `ItemDef`, `SpellDef` | Item and spell definitions |
| | `MonsterDef`, `RewardDef`, `MazeLevel` | A monster, a reward table, one maze level (walls, rooms, special squares, encounter ranges) |
| | `ExperienceTable` | The experience table |
| | `CharacterRules` | Decides the warnings |
| | `ValueRanges` | Input ranges (shared by the UI, JSON and warnings) |
| | `GameNames`, `RawFields`, `WizBytes` | Default names and descriptions, the fields in the "Other" section, reading and writing the data types |
| `IO` | `CharacterFile` | Exporting and importing `.wchr` / `.json` (range checks for JSON) |
| (root) | `RosterDocument` | The editing state of one open image (working copies of the 20 characters, whether they changed, saving) |
| | `GameInfo` | Identifies the platform and scenario |
| `Localization` | `L` | Text in the screen language (`L.T("English")`, `L.F("... {0}", value)`). The English text itself is the key, and `Strings.ja.resx` gives the Japanese; text without a translation is shown in English |

UI (WizRoster): `MainForm` (menus, tabs, status bar), `CharacterEditor` (editing one character; one instance is shared by the 20 tabs),
`ItemListEditor` (the possessions list), `GameDataDialog` (tabs for items, monsters, the maze and reward tables), `MazeView` (the maze map),
`RecordEditPanel<T>`, `ItemEditPanel`, `MonsterEditPanel`, `RewardEditPanel` (forms for editing one item, monster or reward table), `BoltacStockDialog`, `SlotPickerDialog`, `UiHelpers`,
`AppSettings` and `SettingsDialog` (the language and font in `%AppData%\WizRoster\settings.json`; the environment variable `WIZROSTER_SETTINGS` points to another file).

### 2.1 Screen text

- All text on the screen goes through `L.T` / `L.F` with the English text written in the code. To add or change text, also add its Japanese to `src/WizRoster.Core/Localization/Strings.ja.resx` (the key is the English text, with the same `{0}` placeholders).
- The language and font are chosen in `Program.Main` before any window is made (`L.Language`, `Application.SetDefaultFont`), and are not changed while running.
- Language ids of the maze messages (`MazeMessages.English` / `Kanji` / `Kana`) are not translated; they are shown with `MazeMessages.DisplayName`.
- `LocalizationTests` checks that every `L.T` / `L.F` text in `src` has a Japanese translation and that the placeholders match. The other tests run with the English text.

## 3. Opening a file

1. `ImageLoader.OpenCandidates` builds candidate ways of reading the file from its format.
   - For D88, it builds only D88 candidates, one per disk (treating the file as a contiguous image would break the sector headers).
   - For FDI, the offset after the header and cylinder 0; for 140KB, Apple II DOS 3.3 order; for a 720KB image whose ninth sectors are all dummies, the PC-DOS 640KB order; then a raw image starting at 0; for 320KB, then the PC-DOS #1 master disk order (side 1 reversed).
   - Finally, a candidate whose start is worked back from the directory position found by searching for the file name `SCENARIO.DATA` (MSX2 and others).
2. For each candidate it reads the directory and returns those that contain `SCENARIO.DATA`.
3. `RosterDocument.Open` builds a `ScenarioFile` for each candidate and takes the first one whose table of contents reads correctly (to avoid stale copies of the directory).
   For D88 it takes one per disk and selects the disk that holds characters.
4. `ScenarioFile` reads, in order: the table of contents, items (78 / 46 bytes; from `ASCII.KRN` if they have no names), spell names (searches for the table; `ASCII.KRN` if it is broken), the experience table, and names.
5. `GameInfo.Identify` decides the platform and scenario from the files in the directory and the number of items.

## 4. Saving

1. Stop if the disk is write-protected.
2. Write the 20 records into the corresponding blocks of the image's bytes (through `IBlockImage.WriteBlock`; Apple II and D88 are split into sectors).
3. If the destination already exists, copy it to `<name>.bak_<date-time>`.
4. Write to `<name>.tmp`, then replace the destination with it.

## 5. Tests

```
dotnet test
```

If you have real images locally they are used; otherwise the tests pass without doing anything.
Images go in `media/` at the repository root, one folder per platform (not tracked by git). The test code uses paths relative to `media/`, and the working directory is set to `media/` at startup (`tests/WizRoster.Tests/TestMedia.cs`).
When `media_org/` (untouched copies of the images in the same layout) is also there, the tests use it instead of `media/`, because the images in `media/` may have been changed by playing or editing.
The location of `media/` can be changed with the environment variable `WIZROSTER_MEDIA`. The main images can also be changed one by one with the environment variables below.

| Folder | Contents |
|---|---|
| `media/Apple II/` | `APL2_Wizardry I - Proving Grounds of the Mad Overlord (Game Disk).dsk`, etc. |
| `media/PC/WIZDOS/` | `WIZn.DSK`, `SAVEn.DSK` |
| `media/MSX/` | `MSX_Wizardry I - Proving Grounds of the Mad Overlord (Game Disk).dsk`, etc. |
| `media/NEC PC-8801/` | `PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88`, etc. |
| `media/NEC PC-8801/_bak/` | The original PC-8801 #1–#3 images, before their pictures were replaced with the MSX pictures (used by `MonsterPictureTests`) |
| `media/NEC PC-9801/` | `PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi`, etc. |

| Environment variable | Points to |
|---|---|
| `WIZROSTER_PC98` | The FDI of PC-98 #1 |
| `WIZROSTER_APPLE2` | The scenario disk of Apple II #1 (the User Disk `.dsk`) |
| `WIZROSTER_PCDOS` | The save disk of PC-DOS #1 (`SAVE1.DSK`) |
| `WIZROSTER_MSX` | The disk of MSX2 #1 (`.dsk`) |
| `WIZROSTER_PC88` | The D88 of PC-8801 #1 |

The tests for platform and scenario identification, #2 and #3, names, experience and saving throws use the #1–#3 images at the places written in the test code directly (read-only).
The save tests copy the image to a temporary folder first.

## 6. Building and distribution

```
dotnet build
dotnet run --project src/WizRoster -- <image>
```

To build a single-file exe (the output folder `publish/` is excluded by `.gitignore`):

```
# With the .NET runtime included (about 49 MB; runs on any Windows)
dotnet publish src/WizRoster -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish\standalone

# Without the runtime (about 0.6 MB; needs the .NET 10 Desktop Runtime)
dotnet publish src/WizRoster -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o publish\runtime-required
```

### 6.1 Release packages

`tools/package/package.ps1 -Version <version>` builds both exes and makes two zips in `dist/` (excluded by `.gitignore`), each with the exe and the usage texts `README.txt` / `README.ja.txt` (from `tools/package/`, UTF-8 with BOM):

- `WizRoster-<version>-win-x64.zip`: with the .NET runtime
- `WizRoster-<version>-win-x64-runtime-required.zip`: needs the .NET 10 Desktop Runtime

The version goes into the exe's file version.

`.github/workflows/release.yml` runs the tests and this script on GitHub Actions (windows-latest).
Pushing a tag `v<version>` makes a GitHub release with the two zips:

```
git tag v1.0.0
git push origin v1.0.0
```

"Run workflow" on the Actions page only builds the zips and keeps them as artifacts of the run.
The disk images are not on GitHub, so the tests that need them return early there.

Where the environment variable `Platform=x64` is set, the output of `dotnet build` may be split between `bin\x64\Debug\…` and `bin\Debug\…`.
