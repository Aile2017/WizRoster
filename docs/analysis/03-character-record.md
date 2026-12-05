# 03. The character record (208 bytes)

English | [日本語](03-character-record.ja.md)

The same format on all platforms and in #1–#3. All values are little-endian. Names are the variable names in the Wizardry source (type TCHAR).

## 1. Data types

| Type | Format |
|---|---|
| INTEGER | A 16-bit signed integer (−32,768–32,767). If 32,768 or more is written, the game sees a negative number |
| BOOLEAN | 1 word. 0 = false, anything else = true (it may be 1 or 0xFFFF) |
| STRING[n] | The first byte is the length, followed by the characters. n + 1 bytes (rounded up to even) |
| TWIZLONG | 3 words. A base-10000 number with each word 0–9,999, least significant word first. Value = w0 + w1 × 10,000 + w2 × 100,000,000 (at most 999,999,999,999) |
| 5-bit packed | Three 5-bit values packed in 1 word (numbers 0, 1, 2 from the low bits). Values do not cross words |
| Bit set | Element n is bit n mod 8 of byte n ÷ 8 |

## 2. Fields

| Offset | Length | Name | Contents | Certainty |
|---:|---:|---|---|---|
| +0 | 16 | NAME | Name STRING[15]. A length of 0 means an empty slot. In the PC-98 version the game lets you give kanji names, stored in Shift JIS (the length is in bytes; for example "炎燕" = 04 89 8A 89 8D, checked by creating it in the game on 2026-12-01) | Confirmed (data) |
| +16 | 16 | PASSWORD | Password STRING[15], plain text. Apple II #3 and the ASCII ports turn typed lowercase into uppercase, so a lowercase password can never be entered there ([06](06-game-program.md) 3.10) | Confirmed (data; `POP` for NINJA TURTLE in the MSX2 version; program) |
| +32 | 2 | INMAZE | In the maze (BOOLEAN). Becomes 0 when the game is suspended from camp. In the castle, characters for which "this value is true or +204 is not 0" are shown as "OUT" | Confirmed (program) |
| +34 | 2 | RACE | Race 1–5 (human, elf, dwarf, gnome, hobbit). 0 is unset | Confirmed (program) |
| +36 | 2 | CLASS | Class 0–7 (fighter, mage, priest, thief, bishop, samurai, lord, ninja) | Confirmed (program) |
| +38 | 2 | AGE | Age (in weeks). Increases by 25 weeks when the game is suspended from camp | Confirmed (program) |
| +40 | 2 | STATUS | Status 0–7 (OK, afraid, asleep, paralyzed, stoned, dead, ashes, lost). Poison is not included | Confirmed (game, program) |
| +42 | 2 | ALIGN | Alignment 1–3 (good, neutral, evil). 0 is unset | Confirmed (data) |
| +44 | 4 | ATTRIB | 6 attributes (5-bit packed: strength, IQ, piety / vitality, agility, luck). The game's maximum is 18 | Confirmed (program) |
| +48 | 4 | LUCKSKIL | 5 saving throws (5-bit packed). For their use and calculation see [06-game-program.md](06-game-program.md) | Confirmed (program) |
| +52 | 6 | GOLD | Gold TWIZLONG | Confirmed (data) |
| +58 | 2 | POSSCNT | Number of possessions 0–8 | Confirmed (data) |
| +60 | 64 | POSSESS | 8 possessions (table below). Only the first POSSCNT entries are valid; there can be no gaps | Confirmed (data) |
| +124 | 6 | EXP | Experience TWIZLONG | Confirmed (data; matches the experience table) |
| +130 | 2 | MAXLEVAC | Highest level reached. When a level up takes the level above it, it is set to match (CASTLE p26). Used as the divisor when max HP is reduced ([06](06-game-program.md) 3.9). BLOODBRINGER in Apple II #2 has 43 at level 13, and FURY has 32 at level 28 | Confirmed (program) |
| +132 | 2 | CHARLEV | Level | Confirmed (program) |
| +134 | 2 | HPLEFT | Current HP | Confirmed (program) |
| +136 | 2 | HPMAX | Max HP | Confirmed (data) |
| +138 | 8 | SPELLSKN | Known spells (bit set 0–50). Bit n is spell number n (mage 1–21, priest 22–50). Bit 0 is unused | Confirmed (game) |
| +146 | 14 | MAGESP | Mage spell points (levels 1–7). The game recalculates them from the known spells and the level ([06-game-program.md](06-game-program.md) 3.3) | Confirmed (game, program) |
| +160 | 14 | PRIESTSP | Priest spell points (levels 1–7). Same as above | Confirmed (game) |
| +174 | 2 | HPCALCMD | To-hit modifier. Calculated from class, level, strength and equipment ([06-game-program.md](06-game-program.md) 3.5) | Confirmed (program) |
| +176 | 2 | ARMORCL | AC (signed). 10 minus the AC modifiers of the equipment (3.5) | Confirmed (program) |
| +178 | 2 | HEALPTS | HP regained per step in the maze (HP changes by this minus the amount of poison). The maximum HEALPTS of the possessions (3.5) | Confirmed (program) |
| +180 | 2 | CRITHITM | Whether the character has critical hits (decapitation). True for ninjas; otherwise from equipment (3.5) | Confirmed (program) |
| +182 | 2 | SWINGCNT | Number of attacks (1–10). From class, level and equipment (3.5) | Confirmed (program) |
| +184 | 6 | HPDAMRC | Melee damage (number of dice, sides, bonus). 2d2 bare-handed (2d4 for ninjas); with a weapon, the weapon's values. The strength modifier is added to the bonus (3.5). (10, 5, 3) for a samurai with the MURAMASA BLADE equipped | Confirmed (program, data) |
| +190 | 4 | WEPVSTY2 | 2 words of the protection bit set (kinds of enemy). +190 is the OR of the possessions; +192 is a combat copy made from +190 at the start of a battle (checks use +192) (3.5) | Confirmed (program) |
| +194 | 4 | WEPVSTY3 | 2 words of the resistance bit set. +194 is the OR of the possessions; +196 is a combat copy made from +194 at the start of a battle. Checks use +196 (bit 0 = non-elemental attack spells, bit 1 = fire, bit 2 = cold ([06](06-game-program.md) 3.8), bit 3 = poison, bit 4 = level drain, bit 5 = stoning, breath uses the bit of its kind) (3.5) | Confirmed (program) |
| +198 | 2 | WEPVSTYP | The purposed-against bit set (kinds of enemy for double damage). The equipped weapon's value (3.5) | Confirmed (program) |
| +200 | 8 | LOSTXYL | An area whose meaning depends on the situation (table below) | Confirmed (program) |

## 3. One possession (8 bytes)

| Offset | Contents | Certainty |
|---:|---|---|
| +0 | Equipped (BOOLEAN) | Confirmed (data) |
| +2 | Cursed (BOOLEAN) | Confirmed (data) |
| +4 | Identified (BOOLEAN) | Confirmed (data) |
| +6 | Item number ([04-items-and-spells.md](04-items-and-spells.md)). In #3, 1000 + number (exactly 1000 is a possession that has been lost) | The #3 form is Confirmed (program) |

## 4. LOSTXYL (+200–+206)

In the source this is a shared area used differently depending on the situation (LOCATION / POISNAMT / AWARDS).

| Offset | While in the party | While left in the maze (suspended from camp, or the party was wiped out) |
|---|---|---|
| +200 | Amount of poison (POISNAMT). 0 = not poisoned. Becomes 1 when poisoned, and increases by 1 with each gas bomb trap. HP decreases by this value for each step in the maze. Set to 0 by a cure or death | Location X (−1 = missing) |
| +202 | − | Location Y (−1 = missing) |
| +204 | − | Level (not 0 means left in the maze; −1 = missing) |
| +206 | Award bits (clear marks; shown as symbols such as `>` on the status screen) | Same |

- Leaving a character in the maze overwrites +200–+204 with the location, so poison disappears. When the character is rescued, +200–+204 return to 0.
- The note in the first survey that "+204 is 1 for a dead character" is probably because the character had died on maze level 1 and been left there (it returns to 0 when revived).

## 5. Empty slots and new characters

- An empty slot is a record with a name of length 0. Its contents are often the game's template (starting with `UNSETH`).
- When a character is created in the game, all 5 saving throws start at 16, and the game recalculates them later.
