"""A simple tool that lists Z80 instructions, for reading the p-code interpreters of the PC-8801 and MSX2 versions.

    python -I tools/pcode/dz80.py <file> <start address> <end address> [origin]

Addresses are hexadecimal. origin is the address where byte 0 of the file is placed (default 0).
Examples (files taken out of the disk images):
    SYSTEM.8801 of PC-8801 #1 is placed at $0100; the division routine and the error entries
        python -I tools/pcode/dz80.py SYSTEM.8801 07EF 082D 100
    The first 368640 bytes of the MSX2 #1 disk (before the UCSD volume) are placed at disk position + $4400
        python -I tools/pcode/dz80.py msx_first_half.bin 95C4 95E5 4400
Only the common instructions are decoded (no undocumented ones). Data is read as instructions too.
"""
import sys

R = ['B', 'C', 'D', 'E', 'H', 'L', '(HL)', 'A']
RP = ['BC', 'DE', 'HL', 'SP']
RP2 = ['BC', 'DE', 'HL', 'AF']
CC = ['NZ', 'Z', 'NC', 'C', 'PO', 'PE', 'P', 'M']
ALU = ['ADD A,', 'ADC A,', 'SUB ', 'SBC A,', 'AND ', 'XOR ', 'OR ', 'CP ']
ROT = ['RLC', 'RRC', 'RL', 'RR', 'SLA', 'SRA', 'SLL', 'SRL']
ED = {0x42: 'SBC HL,BC', 0x52: 'SBC HL,DE', 0x62: 'SBC HL,HL', 0x72: 'SBC HL,SP',
      0x4A: 'ADC HL,BC', 0x5A: 'ADC HL,DE', 0x6A: 'ADC HL,HL', 0x7A: 'ADC HL,SP',
      0x44: 'NEG', 0xB0: 'LDIR', 0xB8: 'LDDR', 0xA0: 'LDI', 0xA8: 'LDD', 0xB1: 'CPIR',
      0x4D: 'RETI', 0x45: 'RETN', 0x67: 'RRD', 0x6F: 'RLD', 0x46: 'IM 0', 0x56: 'IM 1', 0x5E: 'IM 2',
      0x47: 'LD I,A', 0x57: 'LD A,I', 0x4F: 'LD R,A', 0x5F: 'LD A,R'}


def decode(b: bytes, i: int, org: int):
    """(length, text) of the instruction at byte i."""
    op = b[i]
    x, y, z = op >> 6, (op >> 3) & 7, op & 7
    p, q = y >> 1, y & 1

    def w(k):
        return b[i + k] | b[i + k + 1] << 8

    def rel():
        return org + i + 2 + ((b[i + 1] ^ 0x80) - 0x80)

    if op == 0xCB:
        o = b[i + 1]
        x2, y2, z2 = o >> 6, (o >> 3) & 7, o & 7
        if x2 == 0:
            return 2, f'{ROT[y2]} {R[z2]}'
        return 2, f"{['', 'BIT', 'RES', 'SET'][x2]} {y2},{R[z2]}"
    if op == 0xED:
        o = b[i + 1]
        if o in ED:
            return 2, ED[o]
        if o & 0xC7 == 0x43:
            return 4, f'LD (${w(2):04X}),{RP[(o >> 4) & 3]}'
        if o & 0xC7 == 0x4B:
            return 4, f'LD {RP[(o >> 4) & 3]},(${w(2):04X})'
        if o & 0xC7 == 0x40:
            return 2, f'IN {R[(o >> 3) & 7]},(C)'
        if o & 0xC7 == 0x41:
            return 2, f'OUT (C),{R[(o >> 3) & 7]}'
        return 2, f'ED {o:02X}'
    if op in (0xDD, 0xFD):
        ix = 'IX' if op == 0xDD else 'IY'
        o = b[i + 1]
        d = (b[i + 2] ^ 0x80) - 0x80 if i + 2 < len(b) else 0
        simple = {0xE1: f'POP {ix}', 0xE5: f'PUSH {ix}', 0xE9: f'JP ({ix})', 0xF9: f'LD SP,{ix}',
                  0x23: f'INC {ix}', 0x2B: f'DEC {ix}', 0xE3: f'EX (SP),{ix}'}
        if o in simple:
            return 2, simple[o]
        if o == 0x21:
            return 4, f'LD {ix},${w(2):04X}'
        if o == 0x2A:
            return 4, f'LD {ix},(${w(2):04X})'
        if o == 0x22:
            return 4, f'LD (${w(2):04X}),{ix}'
        if o & 0xCF == 0x09:
            return 2, f'ADD {ix},{RP[(o >> 4) & 3].replace("HL", ix)}'
        if o & 0xC7 == 0x46 and o != 0x76:
            return 3, f'LD {R[(o >> 3) & 7]},({ix}{d:+})'
        if o & 0xF8 == 0x70 and o != 0x76:
            return 3, f'LD ({ix}{d:+}),{R[o & 7]}'
        if o == 0x36:
            return 4, f'LD ({ix}{d:+}),${b[i + 3]:02X}'
        if o & 0xC7 == 0x86:
            return 3, f'{ALU[(o >> 3) & 7]}({ix}{d:+})'
        if o == 0x34:
            return 3, f'INC ({ix}{d:+})'
        if o == 0x35:
            return 3, f'DEC ({ix}{d:+})'
        if o == 0xCB:
            c = b[i + 3]
            if c >> 6 == 0:
                return 4, f'{ROT[(c >> 3) & 7]} ({ix}{d:+})'
            return 4, f"{['', 'BIT', 'RES', 'SET'][c >> 6]} {(c >> 3) & 7},({ix}{d:+})"
        return 2, f'{op:02X} {o:02X}'
    if x == 0:
        if z == 0:
            if y == 0:
                return 1, 'NOP'
            if y == 1:
                return 1, "EX AF,AF'"
            if y == 2:
                return 2, f'DJNZ ${rel():04X}'
            if y == 3:
                return 2, f'JR ${rel():04X}'
            return 2, f'JR {CC[y - 4]},${rel():04X}'
        if z == 1:
            return (3, f'LD {RP[p]},${w(1):04X}') if q == 0 else (1, f'ADD HL,{RP[p]}')
        if z == 2:
            return [(1, 'LD (BC),A'), (1, 'LD (DE),A'), (3, f'LD (${w(1):04X}),HL'), (3, f'LD (${w(1):04X}),A'),
                    (1, 'LD A,(BC)'), (1, 'LD A,(DE)'), (3, f'LD HL,(${w(1):04X})'), (3, f'LD A,(${w(1):04X})')][q * 4 + p]
        if z == 3:
            return 1, ('INC ' if q == 0 else 'DEC ') + RP[p]
        if z == 4:
            return 1, 'INC ' + R[y]
        if z == 5:
            return 1, 'DEC ' + R[y]
        if z == 6:
            return 2, f'LD {R[y]},${b[i + 1]:02X}'
        return 1, ['RLCA', 'RRCA', 'RLA', 'RRA', 'DAA', 'CPL', 'SCF', 'CCF'][y]
    if x == 1:
        return 1, 'HALT' if op == 0x76 else f'LD {R[y]},{R[z]}'
    if x == 2:
        return 1, ALU[y] + R[z]
    if z == 0:
        return 1, 'RET ' + CC[y]
    if z == 1:
        return (1, 'POP ' + RP2[p]) if q == 0 else (1, ['RET', 'EXX', 'JP (HL)', 'LD SP,HL'][p])
    if z == 2:
        return 3, f'JP {CC[y]},${w(1):04X}'
    if z == 3:
        return [(3, f'JP ${w(1):04X}'), (1, '??'), (2, f'OUT (${b[i + 1]:02X}),A'), (2, f'IN A,(${b[i + 1]:02X})'),
                (1, 'EX (SP),HL'), (1, 'EX DE,HL'), (1, 'DI'), (1, 'EI')][y]
    if z == 4:
        return 3, f'CALL {CC[y]},${w(1):04X}'
    if z == 5:
        return (1, 'PUSH ' + RP2[p]) if q == 0 else (3, f'CALL ${w(1):04X}')
    if z == 6:
        return 2, f'{ALU[y]}${b[i + 1]:02X}'
    return 1, f'RST ${y * 8:02X}'


def dis(b: bytes, start: int, end: int, org: int = 0):
    """Prints the instructions from byte start to byte end of b, with addresses org + byte."""
    i = start
    while i < end:
        n, text = decode(b, i, org)
        print(f'{org + i:04X}  {b[i:i + n].hex(" "):12} {text}')
        i += n


if __name__ == '__main__':
    if len(sys.argv) < 4:
        print(__doc__)
        sys.exit(1)
    data = open(sys.argv[1], 'rb').read()
    origin = int(sys.argv[4], 16) if len(sys.argv) > 4 else 0
    dis(data, int(sys.argv[2], 16) - origin, int(sys.argv[3], 16) - origin, origin)
