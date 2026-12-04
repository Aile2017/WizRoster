# 05. ASCII.KRN (the message file of the ASCII ports)

English | [日本語](05-ascii-krn.ja.md)

The PC-98, PC-DOS, MSX2 and PC-8801 versions (ported by ASCII Corporation) keep the game's screen strings together in `ASCII.KRN`.
The game program looks strings up by message number. The strings are encrypted and cannot be read as they are.
The `ASCII.KRN` of the PC-98 version also contains Japanese messages in Shift JIS.

## 1. Structure

| Offset | Contents |
|---|---|
| +0 | First block of the index table |
| +2 | Size of the index table in bytes (1 word per entry; value × 2 is the byte offset of the message) |
| +4 | First block of the range tree |
| +6 | Size of the range tree in bytes (10 bytes per entry) |
| +8– | The message bodies |

- One entry of the range tree: 5 words (first number, last number, first index, left, right).
  Message number m (between first and last) is index entry (first index + m − first number). The first entry (0x8001, 0x8001, …) is a header.
- A message: a 1-byte character count followed by the text (aligned to a word boundary).

Example: PC-DOS #1 has 1517 index entries starting at block 45, and 101 range tree entries starting at block 51.

## 2. Cipher

With message number m and the encrypted byte e[i] of the i-th character of the text (from 0),

```
char[i] = (e[i] − 23 × (i + 1) − 67 × (m mod 51)) mod 256
```

In PC-DOS #1, 1515 of the 1517 entries decoded to correct strings (the other 2 seem to be data that is not a string).

## 3. Main message numbers

| Number | Contents |
|---|---|
| About 1–2031 | Screen messages (for example 35 `THIS SCENARIO DISK IS EITHER NOT`, 1040 `CAST WHICH SPELL ?`, 1126 `SILENCED`) |
| 5000 | `NO SPELL` |
| 5001–5050 | Spell names (`*` separates the levels and also marks the first name; the priest spells start at the `*` after the seventh separator) |
| 10000–10004 | Race names (values 1–5). There is no `NO RACE` |
| 10010–10012 | Alignment names (values 1–3). There is no `UNALIGN` |
| 10020–10025 | Attribute names (STRENGTH, I.Q., PIETY, VITALITY, AGILITY, LUCK) |
| 10030–10037 | Class names (values 0–7) |
| 10040–10047 | Status names (values 0–7; not abbreviated, as in `PARALYZED` and `PETRIFIED`) |
| 13000s | Monster names |
| 14000 + 2n | Name of item n before identification |
| 14000 + 2n + 1 | Name of item n |
| 15000 + 50n + i | Line i of maze message n ([10](10-maze.md) 2.2) |

### 3.1 KANJI.KRN and KANA.KRN

The PC-98 version has `KANJI.KRN` (Japanese with kanji and kana) and `KANA.KRN` (kana only); the PC-8801 and MSX2 versions have `KANA.KRN`.
They have the same format and cipher as `ASCII.KRN`, with the text in Shift JIS. What is in Japanese are the on-screen prompts (for example 101 `~ を押してください` "press ~" and 200 `石の中にテレポ―トしました!` "you teleported into rock!") and the maze messages;
the names of races, classes, statuses, spells, items and monsters stay in English (in PC-98 #1, 614 of the 1526 entries differ from `ASCII.KRN`).

## 4. Abbreviations in names

Lower-case letters in item names seem to be abbreviations. The expansions are guesses (not compared with what the game shows on screen).

| Abbreviation | Expansion | Example |
|---|---|---|
| `w` | ` OF ` | `RINGwHEALING` → RING OF HEALING |
| `x` | `POTION` | `xwDIOS` → POTION OF DIOS |
| `y` | `SCROLL` | `ywKATINO` → SCROLL OF KATINO |

`^` in messages (inserting a name or similar), `~` (showing a key), the `l` of `l)EAVE` and so on also seem to be symbols that are replaced when displayed.
