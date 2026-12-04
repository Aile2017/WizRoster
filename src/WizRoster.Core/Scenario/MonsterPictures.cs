using WizRoster.Core.Disk;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Scenario;

/// <summary>
/// One monster picture. <see cref="Pixels"/> are color numbers of <see cref="Palette"/>.
/// <see cref="PixelAspect"/> is the height-to-width ratio of a dot (2 for tall dots; the picture is shown that many times taller).
/// </summary>
public sealed record MonsterPicture(int Width, int Height, byte[] Pixels, (byte R, byte G, byte B)[] Palette, int PixelAspect);

/// <summary>
/// The monster pictures. Where they are and their format differ by platform (docs/analysis/08-monsters.md).
/// <list type="bullet">
/// <item>PC-98 and PC-8801: <c>400.MONSTERS</c> (96×80) / <c>200.MONSTERS</c> (96×40). Picture number n (from 1) is the n-th</item>
/// <item>MSX2: <c>200.MONSTERS</c>. 72×40 dots each, 16 colors (4 bits per dot). Picture number n (from 1) is the n-th</item>
/// <item>PC-DOS: <c>200.MONSTERS</c>. 512 bytes each, 48×40 dots in 4 CGA colors. Picture number n (from 1) is the n-th</item>
/// <item>Apple II: zone 6 of SCENARIO.DATA. 512-byte hi-res pictures (70×50 on #1 and #2, 70×48 built from characters on #3). Picture number n (from 0) is entry n</item>
/// </list>
/// </summary>
public sealed class MonsterPictures
{
    private readonly Func<int, MonsterPicture> _decode;

    private MonsterPictures(string source, int count, int firstNumber, Func<int, MonsterPicture> decode)
    {
        Source = source;
        Count = count;
        FirstNumber = firstNumber;
        _decode = decode;
    }

    /// <summary>Where the pictures are (for the screen), for example "400.MONSTERS" or "SCENARIO.DATA zone 6".</summary>
    public string Source { get; }

    /// <summary>The number of pictures.</summary>
    public int Count { get; }

    /// <summary>The first picture number (1 on PC-98 and the like, 0 on Apple II).</summary>
    public int FirstNumber { get; }

    /// <summary>The picture with this number, or null if out of range.</summary>
    public MonsterPicture? Get(int number)
    {
        int k = number - FirstNumber;
        return k >= 0 && k < Count ? _decode(k) : null;
    }

    /// <summary>Finds the pictures on the opened disk. Null if there is no format that can be read.</summary>
    public static MonsterPictures? Load(UcsdDirectory directory, IBlockImage image, ScenarioFile scenario, GameInfo game) =>
        TileFile.Load(directory, image)
        ?? (game.Platform == "MSX2" ? Msx4Bit.Load(directory, image, game.Scenario) : null)
        ?? (game.Platform == "PC-DOS" ? CgaCells.Load(directory, image) : null)
        ?? (game.Platform == "Apple II" ? AppleHires.Load(scenario, game.Scenario) : null);

    // ---- PC-98 and PC-8801 ----

    /// <summary>
    /// A picture of 16-dot-wide tiles, 6 across × 5 down (from the top left, across). Each tile is planes 0, 1, 2 in order,
    /// 2 bytes per row (the left dot is the high bit). The rest of each picture's slot is ff a5 repeated.
    /// Planes 0, 1, 2 are written to the blue, red and green planes of the screen (SYSTEM.INTERP $1358 on PC-98).
    /// The colors are the 8 digital colors, but the game swaps colors 1 and 7 (color 1 = white, color 7 = blue).
    /// PC-98 writes 31h, 75h, 26h, 04h to I/O A8h–AEh; PC-8801 does OUT (55h),7 and OUT (5Bh),1.
    /// </summary>
    private static class TileFile
    {
        private const int TilesAcross = 6;
        private const int TilesDown = 5;
        private const int Planes = 3;

        private static readonly (byte, byte, byte)[] Palette =
        [
            (0, 0, 0), (255, 255, 255), (255, 0, 0), (255, 0, 255),
            (0, 255, 0), (0, 255, 255), (255, 255, 0), (0, 0, 255),
        ];

        public static MonsterPictures? Load(UcsdDirectory directory, IBlockImage image)
        {
            foreach (var (name, slot, tileHeight) in new[] { ("400.MONSTERS", 3072, 16), ("200.MONSTERS", 1536, 8) })
            {
                var entry = directory.Find(name);
                if (entry == null || entry.LastBlock > image.BlockCount)
                    continue;
                byte[] data = image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize);
                if (IsValid(data, slot, tileHeight))
                    return new MonsterPictures(name, data.Length / slot, 1, k => Decode(data, k * slot, tileHeight));
            }
            return null;
        }

        private static int DataLength(int tileHeight) => TilesAcross * TilesDown * Planes * tileHeight * 2;

        /// <summary>
        /// The rest of each slot must be ff a5 repeated or 0, and the first must be ff a5
        /// (on #2 and #3 the rest is 0 from picture 30 on; files with the same name on PC-DOS and MSX2 are another format).
        /// </summary>
        private static bool IsValid(byte[] data, int slot, int tileHeight)
        {
            if (data.Length == 0 || data.Length % slot != 0)
                return false;
            for (int start = 0; start < data.Length; start += slot)
            {
                var rest = data.AsSpan(start + DataLength(tileHeight), slot - DataLength(tileHeight));
                bool filler = true;
                for (int i = 0; i + 1 < rest.Length; i += 2)
                    filler &= rest[i] == 0xFF && rest[i + 1] == 0xA5;
                if (!filler && (start == 0 || rest.ContainsAnyExcept((byte)0)))
                    return false;
            }
            return true;
        }

        private static MonsterPicture Decode(byte[] data, int start, int tileHeight)
        {
            int width = TilesAcross * 16, height = TilesDown * tileHeight;
            var pixels = new byte[width * height];
            int tileSize = Planes * tileHeight * 2;
            for (int t = 0; t < TilesAcross * TilesDown; t++)
            {
                int tx = t % TilesAcross, ty = t / TilesAcross;
                for (int plane = 0; plane < Planes; plane++)
                {
                    for (int row = 0; row < tileHeight; row++)
                    {
                        int o = start + t * tileSize + (plane * tileHeight + row) * 2;
                        int bits = (data[o] << 8) | data[o + 1];
                        int y = ty * tileHeight + row;
                        for (int b = 0; b < 16; b++)
                        {
                            if ((bits & (0x8000 >> b)) != 0)
                                pixels[y * width + tx * 16 + b] |= (byte)(1 << plane);
                        }
                    }
                }
            }
            return new MonsterPicture(width, height, pixels, Palette, tileHeight == 8 ? 2 : 1);
        }
    }

    // ---- MSX2 ----

    /// <summary>
    /// <c>200.MONSTERS</c> (61440 bytes). 40 rows of 48 bytes in each 2048-byte slot.
    /// A row is 6 groups of 8 bytes; the first 6 bytes of each group are 12 dots (SCREEN 5 format: 2 dots per byte, the high 4 bits on the left),
    /// and the other 2 bytes are 0. So a picture is 72×40 dots. The last 128 bytes of the slot are 0 too.
    /// The colors are the palette the game sets (a 32-byte table in the program part of the game disk; at byte 0x6420 on #1).
    /// #2 and #3 differ from #1 only in colors 1 and 4. Shown twice as tall, as tall dots.
    /// </summary>
    private static class Msx4Bit
    {
        private const string FileName = "200.MONSTERS";
        private const int Slot = 2048;
        private const int BytesPerRow = 48;
        private const int Groups = 6;
        private const int GroupStride = 8;
        private const int GroupBytes = 6;
        private const int Width = Groups * GroupBytes * 2;
        private const int Height = 40;
        private const int MaxStrayGroups = 8;

        // The palette the game sets (R, G, B, 0–7 each). Checked that the colors match the real machine's screen (KOBOLD on #1)
        private static readonly (byte, byte, byte)[] Palette1 = Expand(
        [
            (0, 0, 0), (0, 0, 0), (4, 0, 0), (0, 0, 4), (0, 0, 0), (0, 4, 0), (4, 4, 0), (0, 4, 4),
            (4, 4, 4), (6, 0, 0), (0, 0, 6), (6, 0, 6), (0, 6, 0), (6, 6, 0), (0, 6, 6), (7, 7, 7),
        ]);

        // #2 and #3: color 1 is dark gray, color 4 dark purple
        private static readonly (byte, byte, byte)[] Palette23 = Expand(
        [
            (0, 0, 0), (2, 2, 2), (4, 0, 0), (0, 0, 4), (4, 0, 4), (0, 4, 0), (4, 4, 0), (0, 4, 4),
            (4, 4, 4), (6, 0, 0), (0, 0, 6), (6, 0, 6), (0, 6, 0), (6, 6, 0), (0, 6, 6), (7, 7, 7),
        ]);

        private static (byte, byte, byte)[] Expand((int R, int G, int B)[] colors) =>
            colors.Select(c => ((byte)(c.R * 255 / 7), (byte)(c.G * 255 / 7), (byte)(c.B * 255 / 7))).ToArray();

        public static MonsterPictures? Load(UcsdDirectory directory, IBlockImage image, int? scenarioNumber)
        {
            var palette = scenarioNumber is 2 or 3 ? Palette23 : Palette1;
            var entry = directory.Find(FileName);
            if (entry == null || entry.LastBlock > image.BlockCount)
                return null;
            byte[] data = image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize);
            if (data.Length == 0 || data.Length % Slot != 0)
                return null;
            for (int start = 0; start < data.Length; start += Slot)
            {
                var picture = data.AsSpan(start, BytesPerRow * Height);
                var rest = data.AsSpan(start + BytesPerRow * Height, Slot - BytesPerRow * Height);
                if (rest.ContainsAnyExcept((byte)0) || !picture.ContainsAnyExcept((byte)0))
                    return null;
                // The other 2 bytes of each group are almost always 0 (only one picture on the #1 User Disk had a few non-zero bytes)
                int stray = 0;
                for (int i = GroupBytes; i < picture.Length; i += GroupStride)
                {
                    if (picture[i] != 0 || picture[i + 1] != 0)
                        stray++;
                }
                if (stray > MaxStrayGroups)
                    return null;
            }
            return new MonsterPictures(FileName, data.Length / Slot, 1, k => Decode(data, k * Slot, palette));
        }

        private static MonsterPicture Decode(byte[] data, int start, (byte, byte, byte)[] palette)
        {
            var pixels = new byte[Width * Height];
            int p = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int g = 0; g < Groups; g++)
                {
                    for (int i = 0; i < GroupBytes; i++)
                    {
                        byte b = data[start + y * BytesPerRow + g * GroupStride + i];
                        pixels[p++] = (byte)(b >> 4);
                        pixels[p++] = (byte)(b & 0x0F);
                    }
                }
            }
            return new MonsterPicture(Width, Height, pixels, palette, 2);
        }
    }

    // ---- PC-DOS ----

    /// <summary>
    /// <c>200.MONSTERS</c>. One picture per block (512 bytes); picture number n is block n − 1
    /// (the screen driver in SYSTEM.INTERP reads one block per picture).
    /// A picture is 8×8-dot cells, 6 across × 5 down (from the top left, across). 16 bytes per cell, 2 bytes per row.
    /// 4 dots per byte (the high 2 bits on the left), 4 CGA colors. The 32 bytes after the 30 cells (480 bytes) are unused.
    /// The colors are CGA palette 1 (black, cyan, magenta, white; the driver selects it with INT 10h AH=0Bh BX=0101h).
    /// </summary>
    private static class CgaCells
    {
        private const string FileName = "200.MONSTERS";
        private const int Slot = 512;
        private const int CellsAcross = 6;
        private const int CellsDown = 5;
        private const int CellBytes = 16;
        private const int Width = CellsAcross * 8;
        private const int Height = CellsDown * 8;

        private static readonly (byte, byte, byte)[] Palette =
        [
            (0, 0, 0), (85, 255, 255), (255, 85, 255), (255, 255, 255),
        ];

        public static MonsterPictures? Load(UcsdDirectory directory, IBlockImage image)
        {
            var entry = directory.Find(FileName);
            if (entry == null || entry.LastBlock > image.BlockCount)
                return null;
            byte[] data = image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize);
            if (data.Length == 0 || data.Length % Slot != 0)
                return null;
            return new MonsterPictures(FileName, data.Length / Slot, 1, k => Decode(data, k * Slot));
        }

        private static MonsterPicture Decode(byte[] data, int start)
        {
            var pixels = new byte[Width * Height];
            for (int c = 0; c < CellsAcross * CellsDown; c++)
            {
                int cx = c % CellsAcross, cy = c / CellsAcross;
                for (int row = 0; row < 8; row++)
                {
                    for (int x = 0; x < 8; x++)
                    {
                        byte b = data[start + c * CellBytes + row * 2 + x / 4];
                        pixels[(cy * 8 + row) * Width + cx * 8 + x] = (byte)((b >> (6 - 2 * (x % 4))) & 3);
                    }
                }
            }
            return new MonsterPicture(Width, Height, pixels, Palette, 1);
        }
    }

    // ---- Apple II ----

    /// <summary>
    /// Zone 6 of SCENARIO.DATA (ZSPCCHRS). 512-byte hi-res pictures. 7 dots per byte (the low bit on the left),
    /// the top bit selects the color group (0 = purple/green, 1 = blue/orange).
    /// <list type="bullet">
    /// <item>#1 and #2: 50 rows of 10 bytes (70×50 dots). The other 12 bytes are 0. Drawn directly to the hi-res screen when a fight starts (CINIT p5)</item>
    /// <item>#3: 60 characters (7×8 dots = 8 bytes each), 10 across × 6 down for 70×48 dots.
    /// The 512 bytes are copied to $0A00 as character shapes and written to the screen from (13, 9) with character codes from 192 on (COMBAT p1, p3).
    /// The 8 bytes of a character go from the bottom row up (WIZARDRY p36, which draws characters, writes from the 8th byte backwards to the upper rows)</item>
    /// </list>
    /// The colors imitate NTSC artifact color: dots next to each other are white, a single dot gets the color of its column parity and color group,
    /// and a one-dot gap between colored dots of the same group is filled with that color. The parity was chosen so that the pictures get natural colors
    /// (the slime is green on #1 and #2, the serpent green on #3).
    /// </summary>
    private static class AppleHires
    {
        private const int RecordSize = 512;
        private const int BytesPerRow = 10;
        private const int Width = BytesPerRow * 7;
        private const int LinearHeight = 50;
        private const int CellRows = 6;
        private const int CellHeight = 8;

        private const byte Black = 0, White = 1, Violet = 2, Green = 3, Blue = 4, Orange = 5;

        private static readonly (byte, byte, byte)[] Palette =
        [
            (0, 0, 0), (255, 255, 255), (255, 68, 253), (20, 245, 60), (20, 207, 253), (255, 106, 60),
        ];

        public static MonsterPictures? Load(ScenarioFile scenario, int? scenarioNumber)
        {
            int z = (int)Zone.SpecialCharacter;
            int count = scenario.RecordCounts[z];
            if (scenario.RecordsPerPage[z] != 2 || count is <= 0 or > 100)
                return null;
            var records = new List<byte[]>();
            for (int i = 0; i < count; i++)
            {
                int offset = scenario.RecordOffset(Zone.SpecialCharacter, i, RecordSize);
                if (offset + RecordSize > scenario.ByteLength)
                    break;
                records.Add(scenario.Read(offset, RecordSize));
            }
            if (records.Count == 0)
                return null;

            if (scenarioNumber == 3)
                return new MonsterPictures(L.T("SCENARIO.DATA zone 6"), records.Count, 0, k => Decode(FromCells(records[k]), CellRows * CellHeight, 1));

            // The 12 bytes after the 50 rows (500 bytes) are 0 (this does not hold for the character format of #3)
            if (records.Any(r => r.AsSpan(LinearHeight * BytesPerRow).ContainsAnyExcept((byte)0)))
                return null;
            return new MonsterPictures(L.T("SCENARIO.DATA zone 6"), records.Count, 0, k => Decode(records[k], LinearHeight, 1));
        }

        /// <summary>Turns the 60 characters of #3 (in code order, 8 bytes each from the bottom row) into rows of 10 bytes from the top.</summary>
        private static byte[] FromCells(byte[] r)
        {
            var rows = new byte[CellRows * CellHeight * BytesPerRow];
            for (int ch = 0; ch < CellRows * BytesPerRow; ch++)
            {
                int cx = ch % BytesPerRow, cy = ch / BytesPerRow;
                for (int j = 0; j < CellHeight; j++)
                    rows[(cy * CellHeight + j) * BytesPerRow + cx] = r[ch * CellHeight + CellHeight - 1 - j];
            }
            return rows;
        }

        private static MonsterPicture Decode(byte[] r, int height, int phase)
        {
            var pixels = new byte[Width * height];
            var on = new bool[Width];
            var group = new int[Width];
            for (int y = 0; y < height; y++)
            {
                for (int xb = 0; xb < BytesPerRow; xb++)
                {
                    int b = r[y * BytesPerRow + xb];
                    for (int bit = 0; bit < 7; bit++)
                    {
                        on[xb * 7 + bit] = (b & (1 << bit)) != 0;
                        group[xb * 7 + bit] = b >> 7;
                    }
                }
                for (int x = 0; x < Width; x++)
                {
                    bool left = x > 0 && on[x - 1], right = x < Width - 1 && on[x + 1];
                    byte c;
                    if (on[x])
                        c = left || right ? White : ColorOf(x, group[x], phase);
                    else if (left && right && group[x - 1] == group[x + 1])
                        c = ColorOf(x - 1, group[x - 1], phase);
                    else
                        c = Black;
                    pixels[y * Width + x] = c;
                }
            }
            return new MonsterPicture(Width, height, pixels, Palette, 1);
        }

        private static byte ColorOf(int x, int group, int phase) =>
            (x + phase) % 2 == 0
                ? (group == 0 ? Violet : Blue)
                : (group == 0 ? Green : Orange);
    }
}
