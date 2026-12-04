WizRoster {VERSION}
====================

A character editor for the UCSD p-System versions of Wizardry #1-#3.
It edits the characters and the game data inside a disk image used by an emulator.

https://github.com/Aile2017/WizRoster


Supported disks
---------------
  PC-98     FDI image
  PC-DOS    raw image (WIZn.DSK, SAVEn.DSK)
  MSX2      720KB raw image
  Apple II  140KB .dsk (DOS 3.3 order, the scenario disk)
  PC-8801   D88 image

Scenarios #1 Proving Grounds of the Mad Overlord, #2 The Knight of Diamonds
and #3 Legacy of Llylgamyn. #4 and #5 are not supported.
No game data is included. Use images of disks you own.


Requirements
------------
64-bit Windows 10 or 11.
The "runtime-required" package also needs the .NET 10 Desktop Runtime:
  https://dotnet.microsoft.com/download/dotnet/10.0


How to use
----------
1. Close the emulator, or at least eject the disk, first.
   Do not save while an emulator has the image open.
2. Start WizRoster.exe and open the disk image: File -> Open,
   drag and drop the file onto the window, or WizRoster.exe <image>.
3. Each of the 20 tabs is a character slot. Edit the values.
   Values that break the game's rules are shown with a warning.
4. File -> Save. The original file is kept next to it as
   <name>.bak_<date-time>, so you can go back if something goes wrong.

Other things you can do:
  Character -> Copy / Swap / Export / Import   move characters between slots and disks
  Tools -> Boltac's Trading Post Stock         the shop's stock counts
  View -> Items / Monsters / Reward Tables     lists of the game data (items, monsters
                                               and rewards can be edited too)
  View -> Maze Maps                            maps of every level (read-only)
  File -> Switch disk                          D88 files with several disks


Language and font
-----------------
The screen is English or Japanese, following the Windows display language.
File -> Settings changes the language and the font (from the next start).
The settings are kept in %AppData%\WizRoster\settings.json.


Notes
-----
- WizRoster is released under the MIT License (LICENSE.txt). Use it at your own risk.
- Keep your own copy of the disk images as well.
- Wizardry is a trademark of its owners. This program is not affiliated with them.
