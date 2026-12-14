"""Reads UCSD p-System disk images and code files (for investigation).

- Disk images: Apple II DOS 3.3 order .dsk, PC-98 FDI, PC-8801 D88, raw images (from byte 0 / byte 368640 on MSX2).
- Code files (II family / Apple Pascal): block 0 is the segment dictionary.
  16 entries of (start block, length [bytes]) from +0, 16 names (8 characters) from +64.
- End of a segment: the last word is (segment number, number of procedures). Before it come self-relative
  pointers to each procedure's attribute table (procedure 1 just before the last word). Attribute table: (procedure number, lexical level),
  the word before it is the entry, and the one before that the exit (both self-relative).
"""
import struct

BLOCK = 512
APPLE_DSK_SIZE = 35 * 16 * 256
D88_HEADER_SIZE = 0x2B0
D88_TRACK_COUNT = 164
D88_SECTOR_HEADER_SIZE = 16
_PRODOS_TO_DOS = [0, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 15]


def _apple_linear(d: bytes) -> bytes:
    out = bytearray()
    for b in range(280):
        t, k = divmod(b, 8)
        for s in (2 * k, 2 * k + 1):
            o = (t * 16 + _PRODOS_TO_DOS[s]) * 256
            out += d[o:o + 256]
    return bytes(out)


def _directory(volume: bytes):
    """The directory in block 2. None if it does not read correctly."""
    o = 2 * BLOCK
    if len(volume) < o + 2048:
        return None
    first, last = struct.unpack_from('<HH', volume, o)
    nlen = volume[o + 6]
    n = struct.unpack_from('<H', volume, o + 16)[0]
    if first != 0 or last != 6 or not 1 <= nlen <= 7 or n > 77:
        return None
    files = {}
    for i in range(1, n + 1):
        e = o + 26 * i
        start, end = struct.unpack_from('<HH', volume, e)
        ln = volume[e + 6]
        if not 1 <= ln <= 15:
            return None
        files[volume[e + 7:e + 7 + ln].decode('latin1')] = (start, end)
    return files


def _d88_volumes(d: bytes):
    """The volumes of each disk in a D88 file (PC-8801: sectors in track order, then by R; cylinder 0 = 32 sectors skipped)."""
    result = []
    pos = 0
    while pos < len(d):
        if len(d) - pos < D88_HEADER_SIZE:
            raise ValueError(f'Truncated D88 header at byte {pos}')
        size = struct.unpack_from('<I', d, pos + 0x1C)[0]
        if size < D88_HEADER_SIZE:
            raise ValueError(f'Invalid D88 disk size {size} at byte {pos}')
        if size > len(d) - pos:
            raise ValueError(f'D88 disk at byte {pos} extends past the end of the file')
        disk = d[pos:pos + size]
        tracks = []
        for t in range(D88_TRACK_COUNT):
            off = struct.unpack_from('<I', disk, 0x20 + 4 * t)[0]
            if not off:
                continue
            if off < D88_HEADER_SIZE or off + D88_SECTOR_HEADER_SIZE > len(disk):
                raise ValueError(f'Invalid D88 track {t} offset {off} at disk byte {pos}')
            n = struct.unpack_from('<H', disk, off + 4)[0]
            sectors, p = [], off
            for _ in range(n):
                if p + D88_SECTOR_HEADER_SIZE > len(disk):
                    raise ValueError(f'Truncated D88 sector header in track {t} at disk byte {pos}')
                r, length = disk[p + 2], struct.unpack_from('<H', disk, p + 14)[0]
                p += D88_SECTOR_HEADER_SIZE
                if length > len(disk) - p:
                    raise ValueError(f'D88 sector in track {t} extends past the end of the disk at byte {pos}')
                sectors.append((r, disk[p:p + length]))
                p += length
            sectors.sort(key=lambda s: s[0])
            tracks.append((t, b''.join(s for _, s in sectors)))
        result.append(b''.join(s for _, s in sorted(tracks))[32 * 256:])
        pos += size
    return result


def load_volume(path: str) -> bytes:
    """Returns the image as a volume with the blocks in order from block 0."""
    d = open(path, 'rb').read()
    candidates = []
    if path.lower().endswith('.d88'):
        candidates.extend(_d88_volumes(d))
    if len(d) == APPLE_DSK_SIZE:
        candidates.append(_apple_linear(d))
    if len(d) >= 32:
        hdr, size, secsize, secs, heads, cyls = struct.unpack_from('<6I', d, 8)
        if 32 <= hdr <= 65536 and hdr + size == len(d) and secsize * secs * heads * cyls == size:
            candidates.append(d[hdr + secsize * secs * heads:])  # PC-98: skip cylinder 0
            candidates.append(d[hdr:])
    candidates.append(d)
    candidates.append(d[368640:])  # MSX2: the volume is in the second half of the disk
    for v in candidates:
        files = _directory(v)
        if files and ('SCENARIO.DATA' in files):
            return v
    raise ValueError('No UCSD volume found')


def read_file(volume: bytes, name: str) -> bytes:
    files = _directory(volume)
    start, end = files[name]
    return volume[start * BLOCK:end * BLOCK]


def game_code(volume: bytes) -> bytes:
    """The code file of the game program (WIZARDRY.CODE on Apple II, SYSTEM.PASCAL on the ASCII ports)."""
    files = _directory(volume)
    for name in ('WIZARDRY.CODE', 'SYSTEM.PASCAL'):
        if name in files:
            return read_file(volume, name)
    raise KeyError('No code file of the game program')


def segments(code: bytes):
    """A list of (dictionary number, name, bytes of the segment)."""
    result = []
    for i in range(16):
        blk, length = struct.unpack_from('<HH', code, i * 4)
        name = code[64 + i * 8:64 + i * 8 + 8].decode('latin1').rstrip()
        if length:
            result.append((i, name, code[blk * BLOCK:blk * BLOCK + length]))
    return result


def procedures(seg: bytes):
    """{procedure number: (entry, exit, position of the attribute table)}."""
    last = len(seg) - 2
    nprocs = seg[last + 1]
    procs = {}
    for p in range(1, nprocs + 1):
        ptr = last - 2 * p
        rel = struct.unpack_from('<H', seg, ptr)[0]
        attr = ptr - rel
        if rel == 0 or attr < 4:
            continue
        enter = attr - 2 - struct.unpack_from('<H', seg, attr - 2)[0]
        exit_ = attr - 4 - struct.unpack_from('<H', seg, attr - 4)[0]
        procs[p] = (enter, exit_, attr)
    return procs
