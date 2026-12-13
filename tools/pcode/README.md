# tools/pcode

English | [日本語](README.ja.md)

Python scripts for examining the game program (p-code) of Wizardry (UCSD p-System versions).
The handling of saving throws and poison was confirmed by analyzing the program with these (`docs/analysis/06-game-program.md`).

- `ucsd.py`: extracts volumes and code files from a disk image; lists segments and procedures
- `disasm.py`: a simple tool that lists the instructions of UCSD p-code (II.1 / Apple Pascal 1.1 family)
- `wizpcode.py`: the commands
- `d6502.py`: a simple tool that lists the instructions of the machine-code (6502) procedures of the Apple II version. Used to read the character drawing that draws the battle pictures (#3), among others
- `dz80.py`: a simple tool that lists Z80 instructions. Used to read the interpreters of the PC-8801 and MSX2 versions (how they handle division by 0, `docs/analysis/11-maelific.md`)

```
python -I tools/pcode/wizpcode.py segments <image>
python -I tools/pcode/wizpcode.py disasm   <image> <segment name> <procedure number>
python -I tools/pcode/wizpcode.py saves    <image>
python -I tools/pcode/wizpcode.py field    <image> <word offset>
python -I tools/pcode/d6502.py   <image> <segment name> <start byte> <end byte>
python -I tools/pcode/dz80.py    <file> <start address> <end address> [origin]   (hexadecimal)
```

- The screen driver of the PC-DOS version (`SYSTEM.INTERP`, 8086) was read with `ndisasm -b16` (`docs/analysis/08-monsters.md` 3.5).
- In `LOD ^1 5`, `^n` is a variable of the procedure n levels out. Case statements (`XJP`) also show the jump target for each value.
- Read-only; nothing is written to the image.
- Supported: Apple II DOS 3.3 order `.dsk` (the scenario disk), PC-98 FDI, PC-8801 D88, raw images (PC-DOS, MSX2).
- The ASCII ports (PC-98 and others) refer to strings by `ASCII.KRN` message number, so no strings appear in the instruction listing.
