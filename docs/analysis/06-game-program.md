# 06. Analysis of the game program (p-code)

English | [日本語](06-game-program.ja.md)

How saving throws and poison work cannot be learned just by looking at the data, so they were confirmed by analyzing the game program.
The subjects are `WIZARDRY.CODE` of Apple II #1–#3 and `SYSTEM.PASCAL` of PC-98 #1.
Both are p-code for the UCSD p-System II family (equivalent to Apple Pascal 1.1) and can be read the same way.
The scripts used are in `tools/pcode/`.

## 1. Code file format

- Block 0 is the segment dictionary: 16 entries of (first block, length in bytes) from +0, and 16 names (8 characters) from +64.
- At the end of a segment: the last word is (segment number, number of procedures). Before it are self-relative pointers to the attribute table of each procedure.
  An attribute table is (procedure number, lexical level); the word before it is the entry point, and the one before that the exit (both self-relative).

Segments (Apple II #1):

| Segment | Probable role |
|---|---|
| WIZARDRY | Main program (common procedures) |
| UTILITIE | Common processing (calculating saving throws, etc.) |
| SHOPS | Castle facilities (the party wipeout handling is here too) |
| SPECIALS | Special places in the maze |
| COMBAT / CINIT / CUTIL / MELEE | Combat |
| CASTASPE | Casting spells |
| SWINGASW | Attacks (enemy hits and breath) |
| CASTLE | The castle |
| ROLLER | Character creation |
| CAMP | Camp |
| REWARDS | Chests and experience after combat |
| RUNNER | Moving in the maze |

The PC-98 version adds KANJIREA (reading kanji) and GAMEUTIL, and the order is slightly different.
Strings are output by `ASCII.KRN` message number (`LDCI number`), so no strings appear in the analyzed instruction listing.

## 2. How to find things

Characters are a global array (`LAO 74`, 104 words per character). Fields are read and written from the start of the record
with `INC n` (advance n words) and `IND n` (read word n). Elements of 5-bit packed arrays are addressed with `IXP 3 5` (3 per word, 5 bits).

| What to find | Instruction sequence searched for |
|---|---|
| Saving throws (+48 = word 24) | `INC 24 ; (number) ; IXP 3 5 ; LDP` (read) / `… ; STP` (write) |
| Attributes (+44 = word 22) | `INC 22 ; (number) ; IXP 3 5` |
| Poison and left-in-maze location (+200 = word 100) | `INC 100` / `IND 100` |

Main instructions (II family): `SLDC n` (constant, 0–127), `SLDL n` / `LDL n` (local variable), `LAO n` (global address),
`IXA n` (array index for n-word elements), `INC n` / `IND n`, `IXP a b`, `LDP` / `STP`, `CIP` / `CLP` / `CXP` (procedure calls),
`XJP` (table jump; case statement), `FJP` (jump if false), `CSP 4` (EXIT).

## 3. Findings

### 3.1 Saving throws (+48)

| Procedure (Apple II #1 / PC-98 #1) | Processing |
|---|---|
| SWINGASW p11 / p14 | The general check. Arguments are (effect, number of the saving throw to use, resistance bit, message). Avoided if `random mod 20 > value`. Also avoided if the resistance bit at +196 is set. Does nothing if the status is dead or worse |
| SWINGASW p9 / (same) | Extra effects of enemy hits. Calls the general check above in 4 ways (table below) |
| SWINGASW p6 / CASTASPE p32 | Breath (`BREATHES!`). Damage = enemy HP ÷ 2. Halved if `random mod 20 ≥ 4th value`. Halved again by the resistance bit |
| CASTASPE p10 / none | When the party is hit by an enemy silence spell. Chance of avoiding = 100 − 5 × 5th value (%). The PC-98 version does not have this (silence is only something the party casts on enemies) |
| REWARDS p12 / p14 | Chest traps. The gas bomb checks everyone with the 4th value; failing adds 1 to the amount of poison |
| REWARDS p14 / p16 | Chest traps (those that branch by class). Checked with the 5th value |
| UTILITIE p25 / p15 | Calculating the values (formula below) |
| UTILITIE p35 / p27 | Subtracting from one value (not below 1) |
| ROLLER p10 / − | Sets all 5 to 16 when a character is created |

Calls of the general check (the same in #1–#3, Apple II and PC-98):

| Message | Effect | Number used (from 0) | Resistance bit | On failure |
|---|---:|---:|---:|---|
| POISONED | 1 | 0 | 3 | Sets the amount of poison (+200) to 1 |
| PARALYZED | 2 | 0 | 0 (none) | Sets the status to 3 (paralyzed) |
| STONED | 0 | 1 | 5 | Sets the status to 4 (stoned) |
| CRITICALLY HIT | 3 | 0 | 0 (none) | Sets the status to 5 (dead) and HP to 0 |

In summary, the 5 saving throws are used as follows. The third is not used by any check (in all of #1–#3).

| Number | Use | Condition for avoiding (r = random 0–19) | Chance of avoiding at value 1 | Chance of avoiding at value 19 |
|---|---|---|---:|---:|
| 1 | Poison, paralysis, critical hit (instant death) | r > value | 90% | 0% |
| 2 | Stoning | r > value | 90% | 0% |
| 3 | (not used) | − | − | − |
| 4 | Breath (half damage), gas bomb | r ≥ value | 95% | 5% |
| 5 | Spells (silence in the Apple II version), class-specific traps | Silence: 100 − 5 × value % | 95% | 5% |

Calculating the values (UTILITIE p25 / p15):

1. Base value = 20 − level ÷ 5 − luck ÷ 6 (1 if less than 1). Put into all 5.
2. Subtract by class (case 0–7): fighter 1st −3 / mage 5th −3 / priest 2nd −3 / thief 4th −3 /
   bishop 3rd, 5th, 2nd −2 / samurai 1st, 5th −2 / lord 1st, 2nd −2 / ninja 1st −3, 2nd −2, 3rd −4, 4th −3, 5th −2
3. Subtract by race (case 1–5): human 1st −1 / elf 3rd −2 / dwarf 4th −4 / gnome 2nd −2 / hobbit 5th −3
4. None goes below 1.

This matched the values of real characters (T1: thief, human, Lv1 → 18, 19, 19, 16, 19; GUYDOMAN: fighter, dwarf, Lv12 → 15, 18, 18, 14, 18; 7 characters in all).
In the PC-98 version the arguments of the general check, the modifier tables and the base value formula were all the same as in the Apple II version.

### 3.2 Poison and being left in the maze (+200–+206)

Places that use `INC 100` / `IND 100` (Apple II #1):

| Procedure | Processing |
|---|---|
| SWINGASW p11 | Sets +200 to 1 when poisoned |
| REWARDS p12 | Gas bomb: adds 1 to +200 |
| RUNNER p28 | For each step in the maze, HP = HP − amount of poison + HEALPTS (+178). At 0 or less the character dies and poison is set to 0 |
| CASTLE p3, CAMP p32 | Shows `POISON` in the status column if +200 is not 0 |
| CASTASPE p27, CAMP p6 and p11 | A cure (`IS UNPOISONED!`, `CURED`) sets it to 0 |
| CAMP p33 | Suspending from camp: for each member, sets INMAZE to 0, writes the current X, Y and level to +200, +202 and +204, adds 25 weeks to the age, and writes to the disk |
| SHOPS p24 (from `YOUR ENTIRE PARTY HAS BEEN SLAUGHTERED` in p21) | Party wipeout: sets the status to dead and writes the place of death to +200–+204. With some probability writes −1, −1, −1 (missing) |
| SPECIALS p5 | Picking up characters in the maze (`GET WHO`): sets +200–+204 to 0 |
| CASTLE p9 | Tavern: `** OUT **` if INMAZE is true or +204 is not 0 |
| SHOPS p30, CAMP p29 and p30 | Setting and showing the award bits (clear marks) at +206 |

### 3.3 Spell points (+146 MAGESP, +160 PRIESTSP)

Recalculated in the castle segment (Apple II #1). The points are rebuilt every time from the known spells and the level, so rewriting only the points has no lasting effect ([07-verification.md](07-verification.md)).

| Procedure | Processing |
|---|---|
| CASTLE p18 | The whole process. After calling p24 and p23, branches on the class (+36) and calls p20 and p21 |
| CASTLE p23 / p24 | Sets the mage / priest points of each level to the number of known spells of that level (p22 counts the bits in the range of spell numbers) |
| CASTLE p21 / p20 | Applies the level-based points to the mage / priest points (both call p19) |
| CASTLE p19 | Level-based points. Arguments are (start, step) |

p18 is called from CASTLE p26 (level up; 3.4), p28 and p35.

Spell number ranges for each spell level: mage 1–4, 5–6, 7–8, 9–11, 12–14, 15–18, 19–21;
priest 22–26, 27–30, 31–34, 35–38, 39–44, 45–48, 49–50.

Calculation (p19):

1. From spell level 1 upward, compute `n = level − start − (spell level − 1) × step`; if n is greater than 0 and greater than the current points, set the points to n (stop when n reaches 0 or less).
2. Finally make sure none of spell levels 1–7 exceeds 9.

So the points of each spell level are the larger of "the number known" and "the number from the character level", with a maximum of 9.
Even at a low level, a character can use as many points as the number of spells known (for example, a level 1 mage who knows every spell has 3 points at spell level 7).

| Class | School | Start | Step | Level where spell level 7 gets 1 point | Level where spell level 7 gets 9 points (all levels 9) |
|---|---|---:|---:|---:|---:|
| Mage | Mage | 0 | 2 | 13 | 21 |
| Priest | Priest | 0 | 2 | 13 | 21 |
| Bishop | Mage | 0 | 4 | 25 | 33 |
| Bishop | Priest | 3 | 4 | 28 | 36 |
| Samurai | Mage | 3 | 3 | 22 | 30 |
| Lord | Priest | 3 | 2 | 16 | 24 |

The level where spell level 7 gets 9 points is `9 + start + 6 × step`.
Fighters, thieves and ninjas get no level-based points, but p23 and p24 run for every class, so if they know spells they should get that many points (not tried in the game).
This has not been checked in the PC-98 version or other platforms and scenarios.

### 3.4 Level up and max HP (+136 HPMAX)

| Procedure | Processing |
|---|---|
| CASTLE p26 | Level up (`YOU MADE A LEVEL!`). Raises the level (+132) by 1 and, if it is greater than the highest level (+130), sets that to match. Calls p18 (spell points). Recalculates max HP |
| CASTLE p27 | HP for one level |

HP for one level (p27) = the class die + the vitality modifier (the 4th attribute). 1 if less than 1.

| Class | Die |
|---|---|
| Fighter, lord | 1–10 |
| Priest, samurai | 1–8 |
| Thief, bishop, ninja | 1–6 |
| Mage | 1–4 |

| Vitality | 3 | 4–5 | 6–15 | 16 | 17 | 18 |
|---|---:|---:|---:|---:|---:|---:|
| Modifier | −2 | −1 | 0 | +1 | +2 | +3 |

Max HP (p26):

1. Call p27 once for each level of the new level and add them up (it does not add one level's worth; it rerolls everything). Samurai alone get one extra call.
2. If the total is not more than the current max HP, set max HP + 1. Max HP never goes down and increases by at least 1 at every level up.

Even when the reroll comes out lower, +1 is kept, so max HP tends to be a little above average (level × the average for one level).
Rough figures at level 36 (the average of 20,000 trials of the steps above, taking the level 1 HP as one level's worth; the bottom 10% to top 10% in parentheses):

| Class | Vitality 6–15 | Vitality 18 |
|---|---:|---:|
| Fighter, lord | 211 (197–226) | 315 (300–332) |
| Samurai | 177 (166–189) | 285 (272–298) |
| Priest | 172 (161–184) | 277 (264–290) |
| Thief, bishop, ninja | 134 (126–143) | 239 (229–249) |
| Mage | 95 (90–101) | 200 (194–207) |

The initial HP at character creation (ROLLER) and the HP on changing class have not been traced.

### 3.5 Combat abilities (+174–+198)

UTILITIE p25 (the same procedure as for saving throws) sets initial values from class, level and strength, then adds the effects of possessions and equipment.
p25 is the equipment process itself: when its argument is false it unequips everything and lets the player choose by type (p32, `SELECT WEAPON FOR` and so on);
when true it recalculates with the current equipment (p31).
So if the editor changes possessions or equipment, the values in this section and the saving throws stay as they were. The game recalculates them when the character re-equips.
The item record (TOBJREC) is read in p26, p29 and p30 into 39 words from `LDA 16` (`LOD 32` = type, `LOD 33` = alignment,
`LOD 43` = classes that can equip, `LOD 44` = HEALPTS, `LDA 45` = protection, `LDA 46` = resistance, `LOD 47` = AC modifier, `LOD 48` = to-hit modifier,
`LDA 49` = 3 words of damage, `LOD 52` = number of attacks, `LOD 53` = critical hit, `LDA 54` = purposed-against).

Initial values (p25; strength is the 1st attribute):

| Field | Initial value |
|---|---|
| +174 to-hit modifier | Fighter, priest, samurai, lord, ninja: 2 + level ÷ 3; mage, thief, bishop: level ÷ 5. Plus (strength − 15) if strength is 16 or more, plus (strength − 6) if strength is 5 or less |
| +176 AC | 10 |
| +178 HP regained | 0 |
| +180 critical hit | True only for ninjas |
| +182 number of attacks | 1. Fighter, samurai, lord, ninja: + level ÷ 5; ninjas a further + 1. 10 if it exceeds 10 |
| +184–+188 damage | 2d2 + 0 (2d4 for ninjas). If strength is 16 or more, bonus = strength − 15 |
| +190–+198 | 0 (cleared in p36) |

Possessions (p29; they work just by being carried, even if not equipped):

- +178 = the maximum HEALPTS of the possessions (not the sum).
- The protection bits are ORed into +190 and the resistance bits into +194.

Equipment (p31 calls p30 for each equipped item):

- When the item's alignment is 0 or the same as the character's:
  - Number of attacks = the larger of the current value and the item's value
  - AC −= AC modifier, to-hit modifier += to-hit modifier
  - For a weapon (type 0): damage = the weapon's values (the strength part is added to the bonus), critical hit |= the weapon's value, +198 = the weapon's purposed-against
- When the alignment does not match: to-hit modifier − 1, AC + 1, critical hit cleared, and the item becomes cursed.
- For a ninja with no equipment at all, finally AC −= level ÷ 3 + 2.

How they are used in combat:

| Field | Procedure | Use |
|---|---|---|
| +174 | SWINGASW p15 | Value needed to hit = 21 − enemy value − to-hit modifier + enemy AC − 3 × rank (kept within 1–19). A hit if a random 0–19 is at least this |
| +182 | SWINGASW p15 | One attack makes this many hit checks |
| +184 | SWINGASW p15 | The dice are rolled for each hit. Doubled if the enemy is asleep |
| +198 | SWINGASW p15 | Double damage if the bit of the enemy's kind is set (purposed-against) |
| +180 | SWINGASW p15 | When true and the damage is more than 0, checked with probability min(level × 2, 50)%; decapitates if a random 0–34 is greater than the enemy value + 10 |
| +190 / +192 | CINIT p8, CUTIL p20 and p21 | +190 is copied to +192 at the start of a battle. If the bit of an enemy's kind is set in +192, that enemy's action is cancelled 50% of the time (CUTIL p21) |
| +194 / +196 | CINIT p8, SWINGASW p6, p10 and p11 | +194 is copied to +196 at the start of a battle. The bits of +196 give resistance (3.1; bit 4 prevents level drain) |

### 3.6 Boltac's stock (BOLTACXX of items)

The SHOPS segment (Apple II #1). The item record is read into 39 words from `LDA 3`, and the stock count is `LOD 28` (word 25 = +50).

| Procedure | Processing |
|---|---|
| SHOPS p13 / p14 | The list of goods. Shows only items whose stock is not 0 and that are not cursed (`LOD 21`) |
| SHOPS p15 | Buying (`PURCHASE WHICH ITEM`). If the stock is 0, `YOU BOUGHT THE LAST ONE`. After a purchase, decreases the stock by 1 only if it is greater than 0, and writes the record back to SCENARIO.DATA |
| SHOPS p19 | Selling, uncursing and identifying. Only when selling, increases the stock by 1 if it is greater than −1, and writes it back |

- A stock of −1 is unlimited (it neither increases nor decreases). 0 means not sold in the shop.
- The stock is in the SCENARIO.DATA item table, so each disk has its own (it is written to the same disk as the characters).

### 3.7 Possession numbers in #3 (+1000)

Confirmed in Apple II #3 and PC-98 #3. The #1 and #2 code has no such processing.
#3 always treats the possession number (+6 of a possession) as "1000 + item number".

| Procedure (Apple II #3) | Processing |
|---|---|
| SHOPS p17 | Buying: writes the shop item's number + 1000 |
| SHOPS p21 | Possession list: reads the item with number − 1000 |
| SHOPS p27 | Sets a lost item to 1000, moves those greater than 1000 forward and corrects the count |
| UTILITIE p20 and p35 | Special powers and equipment: reads only numbers greater than 1000, after subtracting 1000 |
| UTILITIE p27 and p28 | A slot with number 1000 is a possession that has been lost; it is used as a free slot |
| UTILITIE p21, CAMP p20, CUTIL p8 | An item that changed or broke on use gets CHANGETO + 1000 |
| CAMP p6 | The possession list only covers numbers of 1000 or more |
| REWARDS p5 | An item found in a chest gets number + 1000 |

In the local #3 images (PC-98, PC-8801, MSX2, PC-DOS), every possession was 1000 or more as well.

### 3.8 Spell resistance (resistance bits 0–2)

Spells that damage a group call the same procedure (Apple II #1 CASTASPE p23), passing (target group, number of dice, sides, resistance bit number).
If the target's resistance bit is set, the number of dice becomes "number ÷ 2 + 1".

| Spell | Dice | Resistance bit |
|---|---|---:|
| MOLITO | 3d6 | 0 |
| LORTO | 6d6 | 0 |
| MALIKTO | 12d6 | 0 |
| TILTOWAIT | 10d15 | 0 |
| LITOKAN | 3d8 | 1 |
| MAHALITO | 4d6 | 1 |
| LAHALITO | 6d6 | 1 |
| DALTO | 6d6 | 2 |
| MADALTO | 8d8 | 2 |

When the target is the party (group 0), +196 of each character is checked. For how the monster bits work, see [08-monsters.md](08-monsters.md).

### 3.9 What the highest level (+130 MAXLEVAC) is used for

The places that read and write +130 with `INC 65` / `IND 65` were examined in Apple II #1–#3 and PC-98 #1 and #3.
The main use is **the division for "one level's worth of HP" when max HP is reduced**.

**Level drain** (Apple II #1 SWINGASW p10, PC-98 #1 p13; nothing happens with resistance bit 4)

1. Level = level − the enemy's number of drain levels (DRAINAMT).
2. If the level is less than 1, it is set to 0 and the character falls (the status in the combat record is set to 7; probably lost).
3. Otherwise, max HP = (max HP ÷ highest level) × level (the division first, truncated). Then highest level = level. HP is lowered to max HP.

The highest level is written only by level up (CASTLE p26) and level drain; it probably does not change when the class changes.
In that case, if a character whose level dropped by changing class (highest level > level) is level-drained,
max HP falls sharply to (max HP ÷ old highest level) × current level. For example, with highest 43, level 13 and one level of drain it becomes about 28%.
This was read from the program and has not been tried in the game.

**Powers of the special items in #3** (Apple II #3 UTILITIE p26 and p29, PC-98 #3 UTILITIE p28)

When a crystal (special powers 28 and 29) is used by someone of the opposite alignment or neutral, p29 (character, n) reduces max HP by n × max HP ÷ highest level
(nothing happens if the highest level is 0). Who loses how many levels' worth is in [04](04-items-and-spells.md) 1.1.
The level and highest level do not change. If HP becomes 0 or less, the status is set to 6.

**Display**: Apple II #3 shows +130 in the level column of the camp list (CAMP p4), the ability screen (`LEV` in CAMP p7) and UTILITIE p41.
The camp of PC-98 #3 has no place that reads +130.

### 3.10 Password (+16) and the keys that can be typed

The password is kept as plain text (a STRING[15]); it is not encrypted.
Examined in Apple II #1–#3, PC-98 #1–#3, PC-DOS #1 and MSX2 #1–#3 (2026-12-05).

**Check** (Apple II #1 CASTLE p9, PC-98 #1 CASTLE p13): when a character is added to the party at the tavern, the game shows `ENTER PASSWORD  >`,
reads the input with local procedure p2 and compares it with +16 as a whole string (`INC 8 ; NEQ`). If they differ, `** THATS NOT IT **`.
The ASCII ports also do the same check in ROLLER (the training grounds).

**Input** (CASTLE p2 and ROLLER p2, same contents): reads one key at a time until RETURN (13). Up to 15 characters are kept; further keys are not stored (Apple II rings the bell).
Each character is echoed as 1 or 2 `X` at random, so the length cannot be seen. Backspace is not handled (it becomes part of the password).
Setting a password in the training grounds uses the same p2, so a password made in the game can always be typed again.

**Key routine** (WIZARDRY p13 in Apple II, WIZARDRY p11 in the ASCII ports): what decides the case.

| Version | Processing | Lowercase password |
|---|---|---|
| Apple II #1, #2 | Returns the key as read | Matches only on a keyboard that can type lowercase (not on the Apple II / II+, which types only uppercase) |
| Apple II #3 | While the key is above 95, subtracts 32 (makes it uppercase) | Never matches |
| PC-98 #1–#3, PC-DOS #1, MSX2 #1–#3 | Subtracts 32 from 96–126 (makes it uppercase), then ignores 91–127 | Never matches. `[ \ ] ^ _` and the like cannot be typed either |

So a password containing lowercase letters (or, in the ASCII ports, the characters 91–127) that is written with an editor
makes the character impossible to add to the party in those versions. WizRoster does not check this; use uppercase letters, digits and the usual symbols.

### 3.11 MAKANITO and spell resistance (differences between versions)

In #1, the MAKANITO code differs between the Apple II version and the others (the ASCII ports and Mac), and so does its effect.
The monster data (HP dice, class, spell resistance) is the same in Apple II, PC-98, PC-DOS, MSX2 and Mac (2026-12-08).

| Version | Procedure | Processing |
|---|---|---|
| Apple II #1 | CASTASPE p25 | For each living group: if the class is undead (10), `ARE UNAFFECTED!`; if the number of HP dice (the level) is above 7, `SURVIVE!`; otherwise `PERISH!`, and every member gets HP 0 and status 5. **Spell resistance (UNAFFCT) is not checked** |
| PC-98 #1 | CASTASPE p27 → p6 → p4 | For each group that is not undead and has fewer than 8 HP dice, calls p6 for each monster with its current HP as the damage. p6 first calls p4 (the resistance check: if `UNAFFCT > random mod 100`, `IS UNAFFECTED!` and nothing happens). Nothing is shown for an undead group |
| PC-DOS #1 | CASTASPE p27 → p14 → p4 | Same as PC-98. This version has nameless records, so the fields are at other places (123 words per group, level `IND 80`, class `IND 83`, resistance `IND 120`) |
| MSX2 #1 | CASTASPE p27 → p6 → p4 | Same as PC-98 (only the segment numbers differ) |
| Mac #1 | Spell2 (spell number 13) → SPELLS +$F48 → +$C26 → +$978 | The procedure shared by the spells that change status. For each monster: skip if already dead → **skip if the number of HP dice is above 8** → skip if the class is not in the target set (the caller clears undead, bit 10) → if `random mod 100 < resistance`, it resists (`# resisted the spell!`) → status 5 and HP 0 (`asphixiated`). **Spell resistance is checked** |

In Mac, monsters with **8 or fewer** HP dice die (7 or fewer in Apple II and the ASCII ports). A monster with exactly 8 dice is a target of MAKANITO only in Mac.

In PC-98, the spell procedures are numbered 2 higher than in Apple II (MAKANITO is `CIP 25` in Apple II and `CIP 27` in PC-98).
Every version calls MAKANITO after comparing with the spell name hash `LDCI 6612`.

**Examples**: the difference is largest for monsters with few HP dice and high resistance.

| Monster | HP | Resistance | Apple II | ASCII ports, Mac |
|---|---|---:|---|---|
| POISON GIANT | 1d1+80 | 95% | Always all killed | Each dies with 5% |
| FROST GIANT | 1d8+50 | 95% | Always all killed | Each dies with 5% |
| EARTH GIANT | 1d1+40 | 85% | Always all killed | Each dies with 15% |

This is read from the program and has not been tried in the game. The PC-8801 version (D88) has not been examined.

**How Mac was examined**: the Mac version is 68000 machine code, not p-code, and its disk image is HFS.
The `CODE` resources (with segment names such as `SPELLS` and `Spell1`–`Spell4`) in the resource fork of `Wizardry I` were disassembled with capstone.
Spells are dispatched by number (the order of `STR#` 1030; MAKANITO is 13) through the tables (`jmp (pc,d0.w)`) of `Spell1`–`Spell4`.
Messages are referred to as `STR#` number × 1000 + index (e.g. `$13D623` = item 3 of 1300, `# resisted the spell!`).
The combat group records are $17A bytes each (from `-$39DE(a5)`); the number of HP dice is at +$128, the class at +$12E and the resistance at +$176.
In the monster record of the `Scenario` file (154 bytes, big-endian) these are +$48, +$4E and +$96,
so the group record seems to hold the record as is from +$E0.

## 4. Not yet analyzed

- Of the ASCII ports, those other than PC-98 (PC-DOS, MSX2, PC-8801) have not been analyzed (they are assumed to be the same as PC-98).
- The situations where UTILITIE p25 is called "without choosing equipment" (argument true), such as level up, have not been traced. The contents of p28 and p32, called from level up (CASTLE p26), have not been examined.
- Which enemy action is cancelled by protection (+192) (the details of CUTIL p20), and which enemy field is the "enemy value" in the to-hit formula, have not been confirmed.
- The processing when resuming with a party that was left in the maze has not been traced.
- The password check of PC-DOS #2 and #3 could not be located with the scripts, and PC-8801 (D88) is not supported by them (3.10).
- Why #3 adds 1000 to possession numbers (the design intent) cannot be told from the program.
