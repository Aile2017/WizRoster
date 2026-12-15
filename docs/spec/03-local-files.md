# Files not in the repository

English | [日本語](03-local-files.ja.md)

Some tests and tools expect files that a clone does not contain. The main ones are the disk images of the games, which are copyrighted and therefore not distributed here.
**Building and running WizRoster needs none of them**; you only need an image to open in it.

## 1. What needs what

| What you do | Files needed besides the clone | Without them |
|---|---|---|
| Build, run WizRoster, `tools/package/package.ps1` | None | — |
| Edit a disk in WizRoster | The image you want to edit (any place, any name) | — |
| `dotnet test` | The 21 images in section 2 | With no image folder, the tests that need images are skipped and the rest run. With only some of the images, tests **fail** (section 2.2) |
| `tools/msxpics` (`dotnet run`) | The images given as arguments (any place, any name) | Error |
| `tools/msxpics/switch-pictures.ps1` | Images in `media/` and `media_org/` with fixed names (section 3) | Warning or error |
| `tools/pcode` (`wizpcode.py`, `d6502.py`, `dz80.py`) | The image or code file given as an argument (any place, any name) | Error |
| `tools/pcode/test_pcode.py` | None | — |

Software: the .NET 10 SDK (Windows for the WinForms app), PowerShell 7 (`pwsh`) for the `.ps1` scripts, and Python 3 for `tools/pcode` (standard library only).
The NuGet packages of the tests are downloaded by the build.
`ndisasm` and capstone, mentioned in `docs/analysis/`, were used only for the analysis; no script here calls them.

## 2. Images for the tests

### 2.1 Location and names

Put them at the repository root in `media_org/` or `media/`, with exactly these names. Both folders are excluded by `.gitignore`.

```
media_org/  (or media/)
├─ Apple II/
│   ├─ APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk
│   ├─ APL2_Wizardry II - Knight of Diamonds (User Disk).dsk
│   └─ APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk
├─ MSX/
│   ├─ MSX_Wizardry I - Proving Grounds of the Mad Overlord.dsk
│   ├─ MSX_Wizardry II - Knight of Diamonds.dsk
│   └─ MSX_Wizardry III - Legacy of Llylgamyn.dsk
├─ NEC PC-8801/
│   ├─ PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88
│   ├─ PC88_Wizardry II - Knight of Diamonds.d88
│   └─ PC88_Wizardry III - Legacy of Llylgamyn.d88
├─ NEC PC-9801/
│   ├─ PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi
│   ├─ PC98_Wizardry II - Knight of Diamonds.fdi
│   └─ PC98_Wizardry III - Legacy of Llylgamyn.fdi
└─ PC/
    ├─ PC_Wizardry I - Proving Grounds of the Mad Overlord.img
    ├─ PC_Wizardry II - Knight of Diamonds.img
    ├─ PC_Wizardry III - Legacy of Llylgamyn.img
    └─ WIZDOS/
        ├─ SAVE1.DSK  SAVE2.DSK  SAVE3.DSK
        └─ WIZ1.DSK   WIZ2.DSK   WIZ3.DSK
```

The folder is chosen in this order. Only one is used; files missing from it are not looked for in the next one.

1. The folder in the environment variable `WIZROSTER_MEDIA` (if it does not exist, the tests that need images are skipped)
2. `media_org/`: untouched copies
3. `media/`: the images you play and edit

Five images can also be replaced one by one with environment variables ([02-design.md](02-design.md), section 5). They affect only `ImageTests`, and only when one of the folders above exists.

### 2.2 Notes

- **All or nothing**: once the folder exists, some tests are skipped when their image is missing, but others fail with `Test media not available: <path>`. If you do not have all 21 images, expect failures, or remove the folder to skip those tests.
- **The contents matter too**: some tests expect particular characters on the disks, so they can fail with another copy of the game, or after playing. This is why `media_org/` comes before `media/`.

| Image | Expected characters |
|---|---|
| Apple II #1 User Disk | `STYX` in the 7th slot (race and experience too), `KILLER` in the 8th |
| `SAVE2.DSK` | `CALEB` in the 1st slot, and `BOREE`, `ODDLER`, `NAUTUS`, `ZIL`, `GUYDOMAN`; the saving throws must match the formula, and characters in good health must give no warnings |
| `SAVE3.DSK` | `6502` in the 15th slot, with particular possessions |

- Two cases are always skipped, even with every image: `Table_IsReadableOnAllPlatforms` and `Msx2_ReadsScreen5Pictures` name the MSX2 #1 disks `… (User Disk).dsk` and `… (Game Disk).dsk`, which are not in the layout above.

## 3. Images for `switch-pictures.ps1`

The names and folders are those of section 2.1. `<image>` is the three PC-98 images, or the three PC-8801 images with `-Platform PC88`.

| Mode | Needs |
|---|---|
| `msx` | `media/<image>` and the three images in `media/MSX/` |
| `original` | `media/<image>` and `media_org/<image>` |
| `status` | All of the above |

A missing `media/<image>` gives a warning and is passed over; any other missing file is an error. `-Media` and `-Original` point to other folders.
Here `media/` and `media_org/` have different roles: the images in `media/` are rewritten, and those in `media_org/` are only read.

## 4. Other files that exist only locally

Nothing depends on these, so their absence after cloning is not a problem.

| Path | Contents |
|---|---|
| `characters/` | Exported characters (`.wchr`). A place for your own files; the program does not refer to it |
| `media/`, `media_org/`: anything not in section 2.1 | Apple II Game Disks, Mac images, the WIZDOS programs, and so on. Used for playing and for the analysis in `docs/analysis/` |
| `*.bak_<date-time>` | Backups made when WizRoster or `msxpics` saves |
| `bin/`, `obj/`, `publish/`, `dist/`, `__pycache__/` | Build output |
| `%AppData%\WizRoster\settings.json` | The settings of WizRoster. Created when settings are saved; without it the defaults are used. `WIZROSTER_SETTINGS` points to another file |
