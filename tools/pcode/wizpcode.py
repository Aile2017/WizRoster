"""Commands that examine the game program of Wizardry (UCSD p-System versions), for investigation.

Usage (Python 3.10 or later; it only reads images outside the WizRoster repository and writes nothing):

  python -I tools/pcode/wizpcode.py segments <image>
      the segments and their numbers of procedures
  python -I tools/pcode/wizpcode.py disasm <image> <segment name> <procedure number>
      lists the instructions of a procedure
  python -I tools/pcode/wizpcode.py saves <image>
      the places that read and write the saving throws (character +48), the callers of the general check, the class and race adjustment tables
  python -I tools/pcode/wizpcode.py field <image> <word position>
      the places that read and write <word position> of the character record (e.g. 100 = +200) with INC / IND

Supported: Apple II DOS 3.3 order .dsk (scenario disk), PC-98 FDI, PC-8801 D88, raw images.
"""
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import disasm  # noqa: E402
import ucsd  # noqa: E402


def all_lines(code: bytes):
    result = {}
    for _, name, seg in ucsd.segments(code):
        try:
            procs = ucsd.procedures(seg)
        except Exception:
            continue
        result[name] = (seg, {p: disasm.disassemble(seg, e, x + 2) for p, (e, x, a) in procs.items()})
    return result


def strings_of(lines):
    return [t[4:] for _, t in lines if t.startswith('LSA')]


def cmd_segments(code):
    for i, name, seg in ucsd.segments(code):
        try:
            n = len(ucsd.procedures(seg))
        except Exception:
            n = '?'
        print(f'{i:2} {name:8} {len(seg):6} bytes  procedures {n}')


def cmd_disasm(code, segname, proc):
    seg, procs = all_lines(code)[segname]
    for pc, t in procs[int(proc)]:
        print(f'{pc:6} {t}')


def cmd_field(code, word):
    word = int(word)
    for name, (seg, procs) in all_lines(code).items():
        for p, lines in procs.items():
            for k, (pc, t) in enumerate(lines):
                if t in (f'INC {word}', f'IND {word}'):
                    ctx = ' ; '.join(t2 for _, t2 in lines[max(0, k - 4):k + 10])
                    print(f'{name:8} p{p:2} @{pc:5} {strings_of(lines)[:3]}\n    {ctx}')


def cmd_saves(code):
    procs_by_seg = all_lines(code)
    generic = []
    print('-- Places that read and write the saving throws (+48 = word 24, 5 bits × 3 per word)')
    for name, (seg, procs) in procs_by_seg.items():
        for p, lines in procs.items():
            for i, (pc, t) in enumerate(lines):
                if t != 'IXP 3 5' or i < 2:
                    continue
                base, idx = lines[i - 2][1], lines[i - 1][1]
                if base != 'INC 24' and not (base.startswith('LDA ') and base.endswith(' 25')):
                    continue
                nxt = lines[i + 1][1]
                print(f'  {name:8} p{p:2} @{pc:5} {base:7} number={idx:8} -> {nxt:6} {strings_of(lines)[:3]}')
                if idx.startswith(('SLDL', 'LDL')) and nxt == 'LDP' and name != 'UTILITIE':
                    generic.append((name, p))

    for name, p in generic:
        print(f'-- Callers of the general check {name} p{p} [effect, number used for the check, resistance bit] text')
        for q, lines in procs_by_seg[name][1].items():
            for i, (pc, t) in enumerate(lines):
                if t in (f'CLP {p}', f'CIP {p}'):
                    ctx = [t2 for _, t2 in lines[max(0, i - 6):i]]
                    consts = [c.split()[1] for c in ctx if c.startswith('SLDC')][-3:]
                    msg = next((c[4:] for c in reversed(ctx) if c.startswith('LSA')), '(message number)')
                    print(f'     {consts} {msg}')

    seg, util = procs_by_seg['UTILITIE']
    # The procedure that reads one saving throw and writes it back (refers to +48, has IXP 3 5 twice and STP)
    writer = next(p for p, lines in util.items()
                  if (txt := [t for _, t in lines]).count('IXP 3 5') == 2 and 'STP' in txt and 'INC 24' in txt)
    print(f'-- Adjustment tables (branches calling UTILITIE p{writer}(number, amount subtracted); the first branch is classes 0–7, the next races 1–5)')
    for p, lines in util.items():
        if not any(t == f'CLP {writer}' for _, t in lines):
            continue
        for pc, t in lines:
            if not t.startswith('XJP'):
                continue
            q = pc + 1
            q += q % 2
            lo, hi = struct.unpack_from('<hh', seg, q)
            for k in range(hi - lo + 1):
                entry = q + 6 + 2 * k
                target = entry - struct.unpack_from('<H', seg, entry)[0]
                calls, prev = [], []
                for pc2, t2 in lines:
                    if pc2 < target:
                        continue
                    if t2.startswith('UJP') and pc2 > target:
                        break
                    if t2 == f'CLP {writer}':
                        calls.append(tuple(int(s.split()[1]) for s in prev[-2:]))
                    prev.append(t2)
                print(f'   case {lo + k}: {calls}')


def main(argv):
    required_args = {
        'segments': 3,
        'disasm': 5,
        'saves': 3,
        'field': 4,
    }
    if len(argv) < 2 or argv[1] not in required_args or len(argv) != required_args[argv[1]]:
        print(__doc__)
        return 1
    command, image = argv[1], argv[2]
    code = ucsd.game_code(ucsd.load_volume(image))
    if command == 'segments':
        cmd_segments(code)
    elif command == 'disasm':
        cmd_disasm(code, argv[3], argv[4])
    elif command == 'saves':
        cmd_saves(code)
    elif command == 'field':
        cmd_field(code, argv[3])
    else:
        print(__doc__)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv))
