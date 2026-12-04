# 04. Items and spells

English | [日本語](04-items-and-spells.ja.md)

## 1. The item record (78 bytes)

The type name in the Wizardry source is TOBJREC. The unnamed version (46 bytes) only lacks the 32 bytes of names at the start; the rest of the layout is the same.

| Offset | 46-byte version | Name | Contents | Certainty |
|---:|---:|---|---|---|
| +0 | − | NAME | Name STRING[15] | Confirmed (data) |
| +16 | − | NAMEUNK | Name before identification STRING[15] | Confirmed (data) |
| +32 | +0 | OBJTYPE | Type: 0 weapon, 1 armor, 2 shield, 3 helmet, 4 gauntlets, 5 special (scrolls, potions, etc.), 6 misc (rings, amulets, etc.) | Confirmed (data) |
| +34 | +2 | ALIGN | Alignment (0 = none, 1–3 = restricted to that alignment; equipping it with another alignment curses it) | Confirmed (data) |
| +36 | +4 | CURSED | Cursed item (BOOLEAN) | Confirmed (data) |
| +38 | +6 | SPECIAL | Special power (1.1 below) | Confirmed (program) |
| +40 | +8 | CHANGETO | The item it turns into when used (0 = BROKEN ITEM) | Confirmed (program; special powers) |
| +42 | +10 | CHGCHANC | Chance of changing (%) | Confirmed (program; special powers) |
| +44 | +12 | PRICE | Price TWIZLONG | Confirmed (data) |
| +50 | +18 | BOLTACXX | Stock count at Boltac's Trading Post (−1 = unlimited, 0 = not sold in the shop). The game changes it on buying and selling and writes it back ([06-game-program.md](06-game-program.md) 3.6) | Confirmed (data, program) |
| +52 | +20 | SPELLPWR | Number of the spell cast when used (the same number as a character's spell bits; for example ROD OF FLAME = 7 = MAHALITO) | Confirmed (data) |
| +54 | +22 | CLASSUSE | Bit set of the classes that can equip it (bit n = class n) | Confirmed (data) |
| +56 | +24 | HEALPTS | HP regained per step in the maze. Works just by carrying it, even if not equipped; the maximum among the possessions is used | Confirmed (program; [06](06-game-program.md) 3.5) |
| +58 | +26 | WEPVSTY2 | Protection bit set. Works just by carrying it | Confirmed (program; [06](06-game-program.md) 3.5) |
| +60 | +28 | WEPVSTY3 | Resistance bit set. Works just by carrying it | Confirmed (program; [06](06-game-program.md) 3.5) |
| +62 | +30 | ARMORMOD | AC modifier | Confirmed (data) |
| +64 | +32 | WEPHITMD | To-hit modifier | Confirmed (data) |
| +66 | +34 | WEPHPDAM | Damage (number of dice, sides, bonus) | Confirmed (data; LONG SWORD = 1d8) |
| +72 | +40 | XTRASWNG | Number of attacks. When equipped, the larger of the current value and this value is used (it is not added) | Confirmed (program; [06](06-game-program.md) 3.5) |
| +74 | +42 | CRITHITM | Critical hit (decapitation). When equipped as a weapon (type 0) | Confirmed (program; [06](06-game-program.md) 3.5) |
| +76 | +44 | WEPVSTYP | Purposed-against bit set (double damage). When equipped as a weapon (type 0) | Confirmed (program; [06](06-game-program.md) 3.5) |

### 1.1 Special powers (SPECIAL)

Confirmed by analyzing UTILITIE of Apple II #1–#3 (p26 and p27 in #1 and #2, p21 in #3; 2026-11-29).

- The game goes through the possessions and, for each item with SPECIAL > 0 that the character's class can equip, asks `WILL YOU INVOKE THE SPECIAL POWER OF YOUR …(Y/N)`. 0 and −1 mean "none".
- On Y, first, if `random mod 100 < CHGCHANC`, the possession is replaced with the CHANGETO item (BROKEN ITEM if 0; #3 writes CHANGETO + 1000). Then the effect happens.
- The range of the case statement is 13–23 in #1, 13–27 in #2 and 13–30 in #3. 1–12 are handled before the case. The meaning of each number is the same in all three games.

| Number | Effect | Items that use it |
|---:|---|---|
| 1–6 | Attribute +1 (1 strength, 2 IQ, 3 piety, 4 vitality, 5 agility, 6 luck). Changes only if the result stays within 3–18 | MURAMASA BLADE (1), MIND STONE (2), STONE OF PIETY (3), THIEF'S PICK (5), BLARNEY STONE and RABBIT'S FOOT (6) |
| 7–12 | Attribute −1 (7 strength, 8 IQ, 9 piety, 10 vitality, 11 agility, 12 luck). Also within 3–18 | #3 BAG OF EMERALDS (7), #3 ORB OF MHUUZFES and BOOK OF DEMONS (9) |
| 13 | 1 year younger (age −52 weeks; only when over 20 years = 1040 weeks) | STONE OF YOUTH |
| 14 | 1 year older (age +52 weeks) | #3 BAG OF GARNETS |
| 15 | Change class to samurai | − |
| 16 | Change class to lord | METAMORPH RING |
| 17 | Change class to ninja | THIEVES DAGGER, BUTTERFLY KNIFE |
| 18 | Gold +50,000 | − |
| 19 | Experience +50,000 | AMULET OF SKILL (item 120) |
| 20 | Sets the status to LOST | DAMIEN STONE, AMULET OF SKILL (item 121) |
| 21 | Fully restores the user (status OK, HP to max, poison 0) | − |
| 22 | Max HP +1 | SHURIKEN |
| 23 | Restores the HP of the whole party to max (status is not changed) | LORDS GARB, STAFF OF CURING, WERDNA'S AMULET |
| 24 | Changes class to samurai, lord or ninja (random) | COIN OF POWER (item 115) |
| 25 | Changes class to fighter, mage, priest, thief or bishop (random), and sets the status to DEAD and HP to 0 | COIN OF POWER (item 123) |
| 26 | Sets all spell points (each level of mage and priest) to 9 | WAND OF MAGES (item 114) |
| 27 | Does the same as 26, then forgets all known spells | WAND OF MAGES (item 122) |
| 28 | (#3) The crystal of good. See below | CRYSTAL OF GOOD |
| 29 | (#3) The crystal of evil. See below | CRYSTAL OF EVIL |
| 30 | (#3) `SCRYING` in the maze. In the castle, `* NO POWER IN CASTLE *`; if there is nothing, `*** FOUND NOTHING! ***` | ORB OF EARITHIN |

- 28 and 29 call the same procedure (#3 UTILITIE p26) with (1, 3, the user's alignment) and (3, 1, the user's alignment) (1 = good, 3 = evil).
  In every case the crystal disappears from the party's possessions (p27). What happens depends on the user's alignment:
  - **Same alignment as the crystal**: if the party has both crystals, they turn into one item (p28). With only one, `NOR GOOD NOR EVIL ALONE, … TO TRIUMPH, HAVE THE TWAIN.` is shown and the crystal is lost.
  - **Opposite alignment**: `… SHALL PERISH IN FLAME!`. The max HP of everyone is reduced by one level's worth (p29), and the user's by another three levels' worth. The user becomes ASHES at level 5 or above, and LOST below that (unchanged if already LOST).
  - **Neither (neutral)**: `POWER SPRINGS FROM BOTH EXTREMES, …`. The user's max HP is reduced by one level's worth.
  - "One level's worth" is max HP ÷ highest level ([06](06-game-program.md) 3.9).
- What the scrying of 30 finds has not been traced.
- Using an item with a spell (SPELLPWR) is handled separately. Some items have both, such as DAMIEN STONE and BOOK OF DEMONS.

## 2. Comparison between platforms (#1)

- All 5 platforms have 101 items, and **every value except the names (the item's performance) matched exactly for each number** (except the stock count at Boltac's Trading Post).
  The character record is also the same format, so characters can be moved between platforms within the same scenario.
- Some names differ by platform (bold in the table below).
  - Item 86 is `MURASAMA BLADE` in the PC-98, MSX2 and PC-8801 versions (`MURAMASA BLADE` in the Apple II version). In #2 it is the other way round: only the Apple II version has `MURASAMA BLADE`.
    The local images were corrected to `MURAMASA BLADE` (2026-11-30; the originals are `*.before-muramasa-fix`; the table below shows the original data).
  - The PC-DOS version has its own names from `ASCII.KRN` (`POTION OF DIOS`, `COLD CHAIN MAIL`, `PRIESTS RING`, etc.).
- In #1, #2 and #3 the same number is a different item. Moving a character between scenarios turns the possessions into other items.

## 3. Items in #1

| Number | Apple II | PC-98 | PC-DOS | MSX2 | PC-8801 | Type | Classes that can equip |
|---:|---|---|---|---|---|---|---|
| 0 | BROKEN ITEM | BROKEN ITEM | BROKEN ITEM | BROKEN ITEM | BROKEN ITEM | Misc | None |
| 1 | LONG SWORD | LONG SWORD | LONG SWORD | LONG SWORD | LONG SWORD | Weapon | Fighter, Samurai, Lord, Ninja |
| 2 | SHORT SWORD | SHORT SWORD | SHORT SWORD | SHORT SWORD | SHORT SWORD | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 3 | ANOINTED MACE | ANOINTED MACE | ANOINTED MACE | ANOINTED MACE | ANOINTED MACE | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 4 | ANOINTED FLAIL | ANOINTED FLAIL | ANOINTED FLAIL | ANOINTED FLAIL | ANOINTED FLAIL | Weapon | Fighter, Priest, Samurai, Lord, Ninja |
| 5 | STAFF | STAFF | STAFF | STAFF | STAFF | Weapon | All classes |
| 6 | DAGGER | DAGGER | DAGGER | DAGGER | DAGGER | Weapon | Fighter, Mage, Thief, Samurai, Lord, Ninja |
| 7 | SMALL SHIELD | SMALL SHIELD | SMALL SHIELD | SMALL SHIELD | SMALL SHIELD | Shield | Fighter, Priest, Thief, Bishop, Samurai, Lord, Ninja |
| 8 | LARGE SHIELD | LARGE SHIELD | LARGE SHIELD | LARGE SHIELD | LARGE SHIELD | Shield | Fighter, Priest, Samurai, Lord, Ninja |
| 9 | ROBES | ROBES | ROBES | ROBES | ROBES | Armor | All classes |
| 10 | LEATHER ARMOR | LEATHER ARMOR | LEATHER ARMOR | LEATHER ARMOR | LEATHER ARMOR | Armor | Fighter, Priest, Thief, Bishop, Samurai, Lord, Ninja |
| 11 | CHAIN MAIL | CHAIN MAIL | CHAIN MAIL | CHAIN MAIL | CHAIN MAIL | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 12 | BREAST PLATE | BREAST PLATE | BREAST PLATE | BREAST PLATE | BREAST PLATE | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 13 | PLATE MAIL | PLATE MAIL | PLATE MAIL | PLATE MAIL | PLATE MAIL | Armor | Fighter, Samurai, Lord, Ninja |
| 14 | HELM | HELM | HELM | HELM | HELM | Helmet | Fighter, Samurai, Lord, Ninja |
| 15 | DIOS POTION | DIOS POTION | **POTION OF DIOS** | DIOS POTION | DIOS POTION | Special | All classes |
| 16 | LATUMOFIS POT. | LATUMOFIS POT. | **POTION OF LATUMOFIS** | LATUMOFIS POT. | LATUMOFIS POT. | Special | All classes |
| 17 | LONG SWORD+1 | LONG SWORD+1 | LONG SWORD+1 | LONG SWORD+1 | LONG SWORD+1 | Weapon | Fighter, Samurai, Lord, Ninja |
| 18 | SHORT SWORD+1 | SHORT SWORD+1 | SHORT SWORD+1 | SHORT SWORD+1 | SHORT SWORD+1 | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 19 | MACE+1 | MACE+1 | MACE+1 | MACE+1 | MACE+1 | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 20 | STAFF OF MOGREF | STAFF OF MOGREF | STAFF OF MOGREF | STAFF OF MOGREF | STAFF OF MOGREF | Weapon | Mage, Bishop |
| 21 | SCROLL/KANTINO | SCROLL/KANTINO | **SCROLL OF KATINO** | SCROLL/KANTINO | SCROLL/KANTINO | Special | All classes |
| 22 | LEATHER + 1 | LEATHER + 1 | **LEATHER+1** | LEATHER + 1 | LEATHER + 1 | Armor | Fighter, Priest, Thief, Bishop, Samurai, Lord, Ninja |
| 23 | CHAIN MAIL + 1 | CHAIN MAIL + 1 | **CHAIN MAIL+1** | CHAIN MAIL + 1 | CHAIN MAIL + 1 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 24 | PLATE MAIL + 1 | PLATE MAIL + 1 | **PLATE MAIL+1** | PLATE MAIL + 1 | PLATE MAIL + 1 | Armor | Fighter, Samurai, Lord, Ninja |
| 25 | SHIELD + 1 | SHIELD + 1 | **SHIELD+1** | SHIELD + 1 | SHIELD + 1 | Shield | Fighter, Priest, Thief, Samurai, Lord, Ninja |
| 26 | BREAST PLATE +1 | BREAST PLATE +1 | **BREAST PLATE+1** | BREAST PLATE +1 | BREAST PLATE +1 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 27 | SCROLL/BADIOS | SCROLL/BADIOS | **SCROLL OF BADIOS** | SCROLL/BADIOS | SCROLL/BADIOS | Special | All classes |
| 28 | SCROLL/HALITO | SCROLL/HALITO | **SCROLL OF HALITO** | SCROLL/HALITO | SCROLL/HALITO | Special | All classes |
| 29 | LONG SWORD -1 | LONG SWORD -1 | **LONG SWORD-1** | LONG SWORD -1 | LONG SWORD -1 | Weapon | Fighter, Samurai, Lord, Ninja |
| 30 | SHORT SWORD -1 | SHORT SWORD -1 | **SHORT SWORD-1** | SHORT SWORD -1 | SHORT SWORD -1 | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 31 | MACE -1 | MACE -1 | **MACE-1** | MACE -1 | MACE -1 | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 32 | STAFF +2 | STAFF +2 | **STAFF+2** | STAFF +2 | STAFF +2 | Weapon | All classes |
| 33 | DRAGON SLAYER | DRAGON SLAYER | **SLAYER OF DRAGONS** | DRAGON SLAYER | DRAGON SLAYER | Weapon | Fighter, Samurai, Lord, Ninja |
| 34 | HELM + 1 | HELM + 1 | **HELM+1** | HELM + 1 | HELM + 1 | Helmet | Fighter, Samurai, Lord, Ninja |
| 35 | LEATHER -1 | LEATHER -1 | **LEATHER-1** | LEATHER -1 | LEATHER -1 | Armor | Fighter, Priest, Thief, Bishop, Samurai, Lord |
| 36 | CHAIN -1 | CHAIN -1 | **CHAIN-1** | CHAIN -1 | CHAIN -1 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 37 | BREAST PLATE-1 | BREAST PLATE-1 | BREAST PLATE-1 | BREAST PLATE-1 | BREAST PLATE-1 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 38 | SHIELD -1 | SHIELD -1 | **SHIELD-1** | SHIELD -1 | SHIELD -1 | Shield | Fighter, Priest, Thief, Samurai, Lord |
| 39 | JEWELED AMULET | JEWELED AMULET | **AMULET OF JEWELS** | JEWELED AMULET | JEWELED AMULET | Misc | All classes |
| 40 | SCROLL/BADIOS | SCROLL/BADIOS | **SCROLL OF BADIOS** | SCROLL/BADIOS | SCROLL/BADIOS | Special | All classes |
| 41 | POTION OF SOPIC | POTION OF SOPIC | POTION OF SOPIC | POTION OF SOPIC | POTION OF SOPIC | Special | All classes |
| 42 | LONG SWORD + 2 | LONG SWORD + 2 | **LONG SWORD+2** | LONG SWORD + 2 | LONG SWORD + 2 | Weapon | Fighter, Samurai, Lord, Ninja |
| 43 | SHORT SWORD +2 | SHORT SWORD +2 | **SHORT SWORD+2** | SHORT SWORD +2 | SHORT SWORD +2 | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 44 | MACE + 2 | MACE + 2 | **MACE+2** | MACE + 2 | MACE + 2 | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 45 | SCROLL/LOMILWA | SCROLL/LOMILWA | **SCROLL OF LOMILWA** | SCROLL/LOMILWA | SCROLL/LOMILWA | Special | All classes |
| 46 | SCROLL/DILTO | SCROLL/DILTO | **SCROLL OF DILTO** | SCROLL/DILTO | SCROLL/DILTO | Special | All classes |
| 47 | COPPER GLOVES | COPPER GLOVES | **GLOVES OF COPPER** | COPPER GLOVES | COPPER GLOVES | Gauntlets | Fighter, Samurai, Lord, Ninja |
| 48 | LEATHER + 2 | LEATHER + 2 | **LEATHER+2** | LEATHER + 2 | LEATHER + 2 | Armor | Fighter, Priest, Thief, Bishop, Samurai, Lord, Ninja |
| 49 | CHAIN + 2 | CHAIN + 2 | **CHAIN+2** | CHAIN + 2 | CHAIN + 2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 50 | PLATE MAIL + 2 | PLATE MAIL + 2 | **PLATE MAIL+2** | PLATE MAIL + 2 | PLATE MAIL + 2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 51 | SHIELD + 2 | SHIELD + 2 | **SHIELD+2** | SHIELD + 2 | SHIELD + 2 | Shield | Fighter, Priest, Thief, Samurai, Lord, Ninja |
| 52 | HELM +2 (EVIL) | HELM +2 (EVIL) | **HELM+2 (E)** | HELM +2 (EVIL) | HELM +2 (EVIL) | Helmet | Fighter, Samurai, Lord, Ninja |
| 53 | POTION OF DIAL | POTION OF DIAL | POTION OF DIAL | POTION OF DIAL | POTION OF DIAL | Special | All classes |
| 54 | RING OF PORFIC | RING OF PORFIC | RING OF PORFIC | RING OF PORFIC | RING OF PORFIC | Misc | All classes |
| 55 | WERE SLAYER | WERE SLAYER | WERE SLAYER | WERE SLAYER | WERE SLAYER | Weapon | Fighter, Samurai, Lord, Ninja |
| 56 | MAGE MASHER | MAGE MASHER | MAGE MASHER | MAGE MASHER | MAGE MASHER | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 57 | MACE PRO POISON | MACE PRO POISON | **MACE OF POISON** | MACE PRO POISON | MACE PRO POISON | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 58 | STAFF/MONTINO | STAFF/MONTINO | **STAFF OF MONTINO** | STAFF/MONTINO | STAFF/MONTINO | Weapon | All classes |
| 59 | BLADE CUSINART' | BLADE CUSINART' | BLADE CUSINART' | BLADE CUSINART' | BLADE CUSINART' | Weapon | Fighter, Samurai, Lord, Ninja |
| 60 | AMULET/MANIFO | AMULET/MANIFO | **AMULET OF MANIFO** | AMULET/MANIFO | AMULET/MANIFO | Misc | Priest |
| 61 | ROD OF FLAME | ROD OF FLAME | ROD OF FLAME | ROD OF FLAME | ROD OF FLAME | Misc | Mage, Bishop, Samurai |
| 62 | EVIL CHAIN + 2 | EVIL CHAIN + 2 | **CHAIN+2 (E)** | EVIL CHAIN + 2 | EVIL CHAIN + 2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 63 | NEUT P-MAIL + 2 | NEUT P-MAIL + 2 | **PLATE+2 (N)** | NEUT P-MAIL + 2 | NEUT P-MAIL + 2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 64 | EVIL SHIELD +3 | EVIL SHIELD +3 | **SHIELD+3 (E)** | EVIL SHIELD +3 | EVIL SHIELD +3 | Shield | Fighter, Priest, Thief, Samurai, Lord, Ninja |
| 65 | AMULET/MAKANITO | AMULET/MAKANITO | **AMULET OF MAKANITO** | AMULET/MAKANITO | AMULET/MAKANITO | Misc | All classes |
| 66 | DIADEM OF MALOR | DIADEM OF MALOR | **HELM OF MALOR** | DIADEM OF MALOR | DIADEM OF MALOR | Helmet | All classes |
| 67 | SCROLL/BADIAL | SCROLL/BADIAL | **SCROLL OF BADIAL** | SCROLL/BADIAL | SCROLL/BADIAL | Special | All classes |
| 68 | SHORT SWORD -2 | SHORT SWORD -2 | **SHORT SWORD-2** | SHORT SWORD -2 | SHORT SWORD -2 | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 69 | DAGGER + 2 | DAGGER + 2 | **DAGGER+2** | DAGGER + 2 | DAGGER + 2 | Weapon | Fighter, Mage, Thief, Samurai, Lord, Ninja |
| 70 | MACE -2 | MACE -2 | **MACE-2** | MACE -2 | MACE -2 | Weapon | Fighter, Priest, Bishop, Samurai, Lord, Ninja |
| 71 | STAFF -2 | STAFF -2 | **STAFF-2** | STAFF -2 | STAFF -2 | Weapon | All classes |
| 72 | DAGGER OF SPEED | DAGGER OF SPEED | DAGGER OF SPEED | DAGGER OF SPEED | DAGGER OF SPEED | Weapon | Mage, Ninja |
| 73 | CURSED ROBE | CURSED ROBE | **ROBE OF CURSES** | CURSED ROBE | CURSED ROBE | Armor | All classes |
| 74 | LEATHER -2 | LEATHER -2 | **LEATHER-2** | LEATHER -2 | LEATHER -2 | Armor | Fighter, Priest, Thief, Bishop, Samurai, Lord, Ninja |
| 75 | CHAIN -2 | CHAIN -2 | **CHAIN-2** | CHAIN -2 | CHAIN -2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 76 | BREAST PLATE -2 | BREAST PLATE -2 | **BREAST PLATE-2** | BREAST PLATE -2 | BREAST PLATE -2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 77 | SHIELD - 2 | SHIELD - 2 | **SHIELD-2** | SHIELD - 2 | SHIELD - 2 | Shield | Fighter, Priest, Thief, Samurai, Lord, Ninja |
| 78 | CURSED HELMET | CURSED HELMET | **HELM OF CURSES** | CURSED HELMET | CURSED HELMET | Helmet | Fighter, Samurai, Lord, Ninja |
| 79 | BREAST PLATE +2 | BREAST PLATE +2 | **BREAST PLATE+2** | BREAST PLATE +2 | BREAST PLATE +2 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 80 | SILVER GLOVES | SILVER GLOVES | **GLOVES OF SILVER** | SILVER GLOVES | SILVER GLOVES | Gauntlets | Fighter, Samurai, Lord, Ninja |
| 81 | EVIL SWORD + 3 | EVIL SWORD + 3 | **SWORD+3 (E)** | EVIL SWORD + 3 | EVIL SWORD + 3 | Weapon | Fighter, Samurai, Lord, Ninja |
| 82 | EVIL SSWORD + 3 | EVIL SSWORD + 3 | **S-SWORD+3 (E)** | EVIL SSWORD + 3 | EVIL SSWORD + 3 | Weapon | Fighter, Thief, Samurai, Lord, Ninja |
| 83 | THIEVES DAGGER | THIEVES DAGGER | **DAGGER OF THIEVES** | THIEVES DAGGER | THIEVES DAGGER | Weapon | Thief, Ninja |
| 84 | BREAST PLATE +3 | BREAST PLATE +3 | **BREAST PLATE+3** | BREAST PLATE +3 | BREAST PLATE +3 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 85 | LORDS GARB | LORDS GARB | **GARB OF LORDS** | LORDS GARB | LORDS GARB | Armor | Lord |
| 86 | MURAMASA BLADE | **MURASAMA BLADE** | **MURAMASA BLADE!** | **MURASAMA BLADE** | **MURASAMA BLADE** | Weapon | Samurai |
| 87 | SHURIKEN | SHURIKEN | **SHURIKENS** | SHURIKEN | SHURIKEN | Weapon | Ninja |
| 88 | CHAIN PRO FIRE | CHAIN PRO FIRE | **COLD CHAIN MAIL** | CHAIN PRO FIRE | CHAIN PRO FIRE | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 89 | EVIL PLATE + 3 | EVIL PLATE + 3 | **PLATE+3 (E)** | EVIL PLATE + 3 | EVIL PLATE + 3 | Armor | Fighter, Priest, Samurai, Lord, Ninja |
| 90 | SHIELD + 3 | SHIELD + 3 | **SHIELD+3** | SHIELD + 3 | SHIELD + 3 | Shield | Fighter, Priest, Thief, Samurai, Lord, Ninja |
| 91 | RING OF HEALING | RING OF HEALING | RING OF HEALING | RING OF HEALING | RING OF HEALING | Misc | All classes |
| 92 | RING PRO UNDEAD | RING PRO UNDEAD | **PRIESTS RING** | RING PRO UNDEAD | RING PRO UNDEAD | Misc | All classes |
| 93 | DEADLY RING | DEADLY RING | **RING OF DEATH!** | DEADLY RING | DEADLY RING | Misc | All classes |
| 94 | WERDNA'S AMULET | WERDNA'S AMULET | **AMULET OF WERDNA** | WERDNA'S AMULET | WERDNA'S AMULET | Misc | All classes |
| 95 | STATUETTE/BEAR | STATUETTE/BEAR | **STATUE OF BEAR** | STATUETTE/BEAR | STATUETTE/BEAR | Special | None |
| 96 | STATUETTE/FROG | STATUETTE/FROG | **STATUE OF FROG** | STATUETTE/FROG | STATUETTE/FROG | Special | None |
| 97 | BRONZE KEY | BRONZE KEY | **KEY OF BRONZE** | BRONZE KEY | BRONZE KEY | Special | None |
| 98 | SILVER KEY | SILVER KEY | **KEY OF SILVER** | SILVER KEY | SILVER KEY | Special | None |
| 99 | GOLD KEY | GOLD KEY | **KEY OF GOLD** | GOLD KEY | GOLD KEY | Special | None |
| 100 | BLUE RIBBON | BLUE RIBBON | BLUE RIBBON | BLUE RIBBON | BLUE RIBBON | Special | None |

## 4. Spells in #1

Spell numbers are shared by a character's "known spells" bits and an item's SPELLPWR. The order is the same in #1–#3 on all platforms.

| Bit | School | Lv | Name |
|---:|---|---:|---|
| 1 | Mage | 1 | HALITO |
| 2 | Mage | 1 | MOGREF |
| 3 | Mage | 1 | KATINO |
| 4 | Mage | 1 | DUMAPIC |
| 5 | Mage | 2 | DILTO |
| 6 | Mage | 2 | SOPIC |
| 7 | Mage | 3 | MAHALITO |
| 8 | Mage | 3 | MOLITO |
| 9 | Mage | 4 | MORLIS |
| 10 | Mage | 4 | DALTO |
| 11 | Mage | 4 | LAHALITO |
| 12 | Mage | 5 | MAMORLIS |
| 13 | Mage | 5 | MAKANITO |
| 14 | Mage | 5 | MADALTO |
| 15 | Mage | 6 | LAKANITO |
| 16 | Mage | 6 | ZILWAN |
| 17 | Mage | 6 | MASOPIC |
| 18 | Mage | 6 | HAMAN |
| 19 | Mage | 7 | MALOR |
| 20 | Mage | 7 | MAHAMAN |
| 21 | Mage | 7 | TILTOWAIT |
| 22 | Priest | 1 | KALKI |
| 23 | Priest | 1 | DIOS |
| 24 | Priest | 1 | BADIOS |
| 25 | Priest | 1 | MILWA |
| 26 | Priest | 1 | PORFIC |
| 27 | Priest | 2 | MATU |
| 28 | Priest | 2 | CALFO |
| 29 | Priest | 2 | MANIFO |
| 30 | Priest | 2 | MONTINO |
| 31 | Priest | 3 | LOMILWA |
| 32 | Priest | 3 | DIALKO |
| 33 | Priest | 3 | LATUMAPIC |
| 34 | Priest | 3 | BAMATU |
| 35 | Priest | 4 | DIAL |
| 36 | Priest | 4 | BADIAL |
| 37 | Priest | 4 | LATUMOFIS |
| 38 | Priest | 4 | MAPORFIC |
| 39 | Priest | 5 | DIALMA |
| 40 | Priest | 5 | BADIALMA |
| 41 | Priest | 5 | LITOKAN |
| 42 | Priest | 5 | KANDI |
| 43 | Priest | 5 | DI |
| 44 | Priest | 5 | BADI |
| 45 | Priest | 6 | LORTO |
| 46 | Priest | 6 | MADI |
| 47 | Priest | 6 | MABADI |
| 48 | Priest | 6 | LOKTOFEIT |
| 49 | Priest | 7 | MALIKTO |
| 50 | Priest | 7 | KADORTO |
