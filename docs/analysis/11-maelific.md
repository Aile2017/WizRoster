# 11. The MAELIFIC division by zero

English | [日本語](11-maelific.ja.md)

In #1, the game can stop while fighting MAELIFIC.
The cause, and whether it happens on each platform, were checked by analyzing the data of the original disk images (`media_org`),
the game program (p-code) and the interpreter of each platform (2026-12-13). It has not been tried in the game (emulator).

## 1. Conclusion

The damage of MAELIFIC's second attack is `1d0+1` (a die with 0 sides).
The dice procedure computes `random mod sides`, so 0 sides means a division by 0 (the p-code `MODI`).
Whether the game stops depends on whether the dice procedure checks the number of sides, and on how the interpreter handles a division by 0.

| Version | Data | Dice procedure | Interpreter on division by 0 | Result | Certainty |
|---|---|---|---|---|---|
| Apple II #1 | `1d0+1` | Does not check the sides | Execution error 6 | **Stops**. Shows `SYSTEM FAILURE NUMBER 6. PLEASE REFER TO PRODUCT MANUAL FOR EXPLANATION.` and stays there | Confirmed (program). The number shown is a guess |
| PC-8801 #1 | `1d0+1` | Does not check the sides | Execution error 6 | **Stops**. Shows `Error .. divide by 0` and jumps to address 0 | Confirmed (program). What happens after address 0 has not been traced |
| MSX2 #1 | `1d0+1` | Does not check the sides | Execution error 6 | **Stops**. Shows `Error .. divide by 0` and stays there (an endless loop that jumps to itself) | Confirmed (program) |
| PC-98 #1 | `1d0+1` | Does not check the sides | **Makes the result 0 and goes on** | Does not stop. The second attack does 2 damage (0 + 1 + 1) | Confirmed (program) |
| PC-DOS #1 | `1d0+1` | **Does not roll a die with 0 sides** | Makes the result 0 and goes on | Does not stop. The second attack does 1 damage (the bonus only) | Confirmed (program) |
| Mac #1 | `1d0+1` | **Returns only the bonus when the sides are 0** | (Does not divide) | Does not stop. The second attack does 1 damage | Confirmed (program) |
| #2 and #3 (all platforms) | No die has 0 sides | − | − | Does not happen | Confirmed (data) |

- The game stops only when the second attack **hits**. When it misses, the dice are not rolled and nothing happens.
  So fighting MAELIFIC does not always stop the game.
- The Apple II version shows the attack message (`... AT <character name>`) before the hit checks, so the game stops after that message.
- MAELIFIC in #2 (number 64) has the attacks `1d4`, `1d4` (Apple II, PC-98, PC-DOS, MSX2, Mac).
- The procedure that checks the sides is in the ASCII ports of #2 and #3 and in the PC-DOS version of #1. The PC-DOS #1 was probably made from the same newer program as #2 and #3.

**About the images in `media`**: in the #1 images under `media`, MAELIFIC's second attack has been rewritten to `1d1+1`.
The division by 0 does not happen with those disks. The table above was made with the originals in `media_org`.

## 2. Data

MAELIFIC is number 94 of zone 2 (ZENEMY). HP `25d4`, 2 attacks.

| Field | Named version (158 bytes) | Unnamed version (94 bytes) | Value |
|---|---:|---:|---|
| Number of attacks (RECSN) | +82 | +18 | 2 |
| Dice of attack 1 (count, sides, bonus) | +84 | +20 | 1, 4, 0 (`1d4`) |
| Dice of attack 2 | +90 | +26 | 1, **0**, 1 (`1d0+1`) |

The values were the same in the #1 originals of Apple II, PC-98, PC-DOS (`WIZ1.DSK`), MSX2, PC-8801 and Mac.
In the Mac `Scenario` file (big endian, 154 bytes) the number of attacks and the dice are also at +82 and +84, as in the named version.
The attack dice and HP dice of every monster in #1–#3 of the p-System versions (Apple II, PC-98, PC-DOS, MSX2, PC-8801) were checked; the only die with 0 sides is attack 2 of MAELIFIC in #1.

## 3. Cause (the game program in p-code)

### 3.1 Monster attacks and dice

SWINGASW of Apple II #1, written in Pascal style:

```pascal
function ROLL(DICE: TDICE): integer;      { SWINGASW p5 }
var TOTAL, N: integer;
begin
  TOTAL := 0;
  N := DICE.COUNT;
  while N > 0 do begin
    TOTAL := TOTAL + RANDOM mod DICE.SIDES + 1;   { division by 0 when SIDES = 0 }
    N := N - 1
  end;
  ROLL := TOTAL + DICE.PLUS
end;

{ part of a monster attack (SWINGASW p8) }
for I := 1 to NUMBER_OF_ATTACKS do
  if RANDOM mod 20 >= VALUE_NEEDED_TO_HIT then begin
    DAMAGE := DAMAGE + ROLL(DICE_OF_ATTACK[I]);
    HITS := HITS + 1
  end;
```

`RANDOM` is the random number procedure in UTILITIE (`CXP 1 28` in Apple II #1). The value needed to hit is kept within 1–19.

The instructions of Apple II #1 (positions are bytes from the start of the segment):

```
SWINGASW p5 (dice)
   389 SLDL 7          total
   390 SLDC 0
   391 SLDC 0
   392 CXP 1 28        random
   395 SLDL 5          sides
   396 MODI            random mod sides  <- division by 0 when sides = 0
   397 ADI
   398 SLDC 1
   399 ADI             + 1
SWINGASW p8 (monster attack)
  1779 IND 108         number of attacks (group record in combat, 146 words each)
  1790 CXP 1 28        random
  1793 SLDC 20
  1794 MODI            random mod 20
  1796 GEQI            >= value needed to hit
  1809 INC 109         table of attack dice (3 words each)
  1814 IXA 3           entry I - 1
  1818 CIP 5           roll the dice
```

### 3.2 The dice procedure on each platform

SWINGASW (attacks), CINIT (start of combat: number appearing and HP) and CASTASPE (spells) each have their own copy of the dice procedure.
MAELIFIC's attack uses the one in SWINGASW.

| Version | Dice in SWINGASW | Called from | Checks the sides |
|---|---|---|---|
| Apple II #1 | p5 | p8 (monster attack), p15 (character attack, the dice at +184), p16 (HP of monsters called for help) | No |
| Apple II #2 | p6 | | No |
| Apple II #3 | p6 | | No (CINIT p15 checks) |
| PC-98, MSX2, PC-8801 #1 | p8 | p11 (monster attack), p18 (character attack), p19 (HP of monsters called for help) | **No** (CINIT p15 checks) |
| PC-DOS #1 | p8 | p11, p18, p19 | Yes |
| ASCII ports of #2 and #3 (PC-98, PC-DOS, MSX2, PC-8801) | p8 | | Yes |

The instructions of a version that checks (PC-DOS #1 SWINGASW p8):

```
   286 SLDL 4          number of dice
   287 SLDC 0
   288 GRTI
   289 FJP +25->316    while count > 0
   291 SLDL 5          sides
   292 SLDC 0
   293 GRTI
   294 FJP +13->309    only when sides > 0
   296 SLDL 7
   ...
   303 MODI            total := total + random mod sides + 1
```

When the sides are 0, not even the "+ 1" is added, so `1d0+1` is just the bonus, 1.

## 4. Division by 0 in the interpreters

The handling of the p-code `DVI` (134) and `MODI` (142) was read in the interpreter of each platform:
find the table that maps instruction numbers to their handlers (from 128, 2 bytes each) and follow the `DVI` and `MODI` entries.

### 4.1 Apple II (`RTSTRP.APPLE`, 6502)

`RTSTRP.APPLE` on the game disk (the run-time-only interpreter). It is placed at the file position + $9200.

- The handler table is at file +$400. `DVI` is $9E61 and `MODI` is $9E8E; both call the division routine $9DBD.
- $9DBD first checks whether the divisor ($86, $87) is 0, and if so jumps to $97DF. $97DF is `LDA #$06`, which goes on to the common execution error handling.
  The same row has other entries such as `LDA #$04` (stack overflow) and `LDA #$0B` (unimplemented instruction).
- Execution errors are shown by PASCALSY p2 (EXECERROR) of `SYSTEM.PASCAL` (the run-time-only OS) on the same disk.
  It shows `SYSTEM FAILURE NUMBER ` followed by the number, then `. PLEASE REFER` / `TO PRODUCT MANUAL FOR EXPLANATION.`,
  and enters the endless loop `while true do ;`. The number shown is read from a global variable; that it is the execution error number (6) has not been traced.

### 4.2 PC-8801 (`SYSTEM.8801`, Z80)

Placed at $0100 (the file position + $100).

- The handler table is at $064A. `DVI` is $0948 and `MODI` is $095F; both call the division routine $07EF.
- $07EF jumps with `JP Z,$0348` when the divisor (BC) is 0. $0348 is `LD C,$06`, which goes on to the error handler $18E8.
- $18E8 shows `Error .. ` and, from a table by number, `divide by 0` with `CALL $0005` (C = 9, show a string ending in `$`),
  then jumps to address 0 with `JP $0335` -> `JP $0000`.

### 4.3 MSX2 (first half of the disk, Z80)

The MSX2 interpreter is before the UCSD volume (in the first 368640 bytes of the disk). It is the same program as the PC-8801 one, placed at a different address (the disk position + $4400).

- The division routine is $95C4 (disk $51C4). When the divisor is 0 it jumps to $911D (`LD C,$06`), which goes on to the error handler $A459.
- $A459 shows `Error .. divide by 0` as on the PC-8801, and jumps to $910A. $910A is `JP $910A` (a jump to itself), so the program stops there.
- The table of error messages (`out of range`, `stack overflow`, `divide by 0`, ...) is at disk $60AA.

### 4.4 PC-98 (`SYSTEM.INTERP`, 8086)

Placed at offset file position + $100. The handler table is at CS:$035C.

```
; DVI (file $2BAF)
pop bx            ; divisor
pop ax
or  bx,bx
jz  $2BCC         ; if 0
cwd
idiv bx
push ax           ; quotient
...
; MODI (file $2BBC)
pop bx
pop ax
or  bx,bx
jz  $2BCC         ; if 0
cwd
idiv bx
push dx           ; remainder
...
; $2BCC
xor ax,ax
push ax           ; push 0 and go on to the next instruction
```

When the divisor is 0, the result of `DVI` and `MODI` is 0, and no error is raised.
So PC-98 #1 does not stop even though the dice procedure does not check the sides. Each die becomes 0 + 1 = 1, and `1d0+1` is 2.

### 4.5 PC-DOS (`SYSTEM.INTERP`, 8086)

`SYSTEM.INTERP` of `WIZ1.DSK` for WIZDOS. The handler table is at $02A1. `DVI` ($27A1) and `MODI` ($27AE) work as on the PC-98: they push 0 when the divisor is 0.
PC-DOS #1 avoids the division by 0 both in the p-code (3.2) and in the interpreter.

### 4.6 Mac (68000 machine code)

The Mac version is not p-code (see [06](06-game-program.md) 3.11 for how to read it).
Monster attacks are at +$54A–+$5AA of `TheirHack` (CODE 58). It reads the number of attacks from +$132 of the group record in combat
and passes the dice of attack I (+$12E + 6 × I) with `jsr $382(a5)`. Jump table entry $382 is +$78 of `Roller` (CODE 23),
which pushes the 3 words of the dice and calls the routine at +$04.

The routine at +$04 first checks whether the sides are 0, and if so returns the absolute value of the bonus (no dice are rolled).
The division `divs.w` runs only when the sides are not 0, so the 68000 divide-by-zero exception does not happen. `1d0+1` is 1.

## 5. Not checked

- It has not been made to happen in the game (emulator). It can be checked on each platform with a copy of the originals,
  by rewriting the attack of MAELIFIC, or of a monster that appears on level 1, to 0 sides.
- That the number shown on the Apple II is 6 (4.1).
- What the PC-8801 does after jumping to address 0 (4.2).
- PC-DOS #1 was checked with `WIZ1.DSK` for WIZDOS. The master disk image (`PC_Wizardry I .img`) is assumed to have the same content.

## 6. Related

- The same dice procedure is used for the damage of character attacks (the dice at character +184, decided by the equipment's damage)
  and for the HP of monsters called for help. A weapon with 0-sided damage dice would probably stop Apple II, PC-8801 and MSX2 #1
  for the same reason when it hits.
- Of the CINIT dice (number appearing, HP), only Apple II #1 and #2 do not check the sides.
- WizRoster shows a warning in the edit forms when the attack or HP dice of a monster, or the damage dice of an item, have 0 sides ([spec/01-features](../spec/01-features.md)).

**How it was read**: p-code with `tools/pcode/wizpcode.py`. The Apple II interpreter with the disassembler in `tools/pcode/d6502.py`,
PC-98 and PC-DOS with `ndisasm -b16`, PC-8801 and MSX2 with `tools/pcode/dz80.py`, and the Mac with capstone.
