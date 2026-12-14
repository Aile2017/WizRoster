using WizRoster.Core;
using WizRoster.Core.Disk;
using WizRoster.Core.Ucsd;

// Converts the MSX2 monster pictures (200.MONSTERS; 72×40 dots, 16 colors) to
// 400.MONSTERS (96×80) and 200.MONSTERS (96×40; 8 digital colors) of the PC-98 and PC-8801 versions and writes them.
//
//   dotnet run --project tools/msxpics -- <PC-98/PC-88 image> <MSX2 game disk> <output>
//
// - The original image is not written; a copy is made at the output.
// - Picture numbers are the same on MSX2 and PC-98/PC-88 (checked for every monster of #1–#3), so picture n replaces picture n.
// - The 72 dots across are centered, with 12 black dots left and right. For 400 lines the height is doubled.
// - Dark colors (colors of brightness 4 and the grays in the MSX2 palette) become a checkerboard of that color and black.
// - The game swaps colors 1 and 7 (color 1 = white, color 7 = blue), so white is written as 1 and blue as 7.
// - When a D88 holds several disks (duplicate and master), all of them are written.
// The formats are in chapter 3 of docs/analysis/08-monsters.md.
internal static class Program
{
    // MSX2 color -> (screen color: 0 black 1 blue 2 red 3 magenta 4 green 5 cyan 6 yellow 7 white, dark or not).
    // Color 1 is the picture background (dark gray in the #2 and #3 palettes), so it becomes black.
    private static readonly (int Color, bool Dark)[] Map =
    [
        (0, false), (0, false), (2, true), (1, true), (3, true), (4, true), (6, true), (5, true),
        (7, true), (2, false), (1, false), (3, false), (4, false), (6, false), (5, false), (7, false),
    ];

    // Screen color -> value written (colors 1 and 7 swapped)
    private static readonly int[] Code = [0, 7, 2, 3, 4, 5, 6, 1];

    private const int MsxSlot = 2048;

    private static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("Usage: msxpics <PC-98/PC-88 image> <MSX2 game disk> <output>");
            return 2;
        }
        string targetPath = args[0], sourcePath = args[1], outputPath = args[2];
        string fullOutputPath = Path.GetFullPath(outputPath);
        if (fullOutputPath.Equals(Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase)
            || fullOutputPath.Equals(Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("The output must be a different file from both input images.");
            return 2;
        }

        var target = RosterDocument.Open(targetPath);
        var source = RosterDocument.Open(sourcePath);
        if (source.Game.Platform != "MSX2" || target.Game.Platform is not ("PC-98" or "PC-8801")
            || source.Game.Scenario != target.Game.Scenario)
        {
            Console.Error.WriteLine($"The scenarios do not match: {source.Game.DisplayName} → {target.Game.DisplayName}");
            return 1;
        }

        var sourceEntry = UcsdDirectory.TryRead(source.Image)?.Find("200.MONSTERS");
        if (sourceEntry == null)
        {
            Console.Error.WriteLine("The MSX2 disk has no 200.MONSTERS.");
            return 1;
        }
        byte[] msx = source.Image.ReadBytes(sourceEntry.FirstBlock, 0, sourceEntry.BlockLength * BlockImageExtensions.BlockSize);
        int scenario = source.Game.Scenario ?? 1;

        Console.WriteLine($"Pictures of {source.Game.DisplayName} → {target.Game.DisplayName}");
        if (!Write(target, msx, scenario))
            return 1;
        File.WriteAllBytes(outputPath, target.Image.FileBytes);

        foreach (var disk in target.Disks.Where(d => d.Index != target.Image.DiskIndex))
        {
            var other = RosterDocument.Open(outputPath, disk.Index);
            if (!Write(other, msx, scenario))
                return 1;
            File.WriteAllBytes(outputPath, other.Image.FileBytes);
        }
        Console.WriteLine($"Written: {outputPath}");
        return 0;
    }

    private static bool Write(RosterDocument target, byte[] msx, int scenario)
    {
        var directory = UcsdDirectory.TryRead(target.Image);
        if (directory == null)
            return false;
        string label = target.Image.DiskLabel ?? "disk";
        bool any = false;
        foreach (var (name, slot, tileHeight) in new[] { ("400.MONSTERS", 3072, 16), ("200.MONSTERS", 1536, 8) })
        {
            var entry = directory.Find(name);
            if (entry == null)
                continue;
            int count = entry.BlockLength * BlockImageExtensions.BlockSize / slot;
            if (count > msx.Length / MsxSlot)
            {
                Console.Error.WriteLine($"{label} {name}: not enough MSX2 pictures ({count} needed, {msx.Length / MsxSlot} found)");
                return false;
            }
            for (int k = 0; k < count; k++)
                target.Image.WriteBytes(entry.FirstBlock, k * slot, Encode(Picture(msx, k, tileHeight * 5, scenario), tileHeight));
            Console.WriteLine($"  {label} {name}: {count} pictures");
            any = true;
        }
        if (!any)
            Console.Error.WriteLine($"{label}: neither 400.MONSTERS nor 200.MONSTERS");
        return any;
    }

    /// <summary>Turns MSX2 picture k (from 0) into 96 × height values to write.</summary>
    private static int[,] Picture(byte[] msx, int k, int height, int scenario)
    {
        var picture = new int[height, 96];
        for (int y = 0; y < height; y++)
        {
            int sy = y * 40 / height;
            for (int x = 12; x < 84; x++)
            {
                int sx = x - 12;
                // 48 bytes per row = 6 groups of 8 bytes; the first 6 bytes of each group are 12 dots (the high 4 bits on the left)
                byte b = msx[k * MsxSlot + sy * 48 + sx / 12 * 8 + sx % 12 / 2];
                int c = sx % 2 == 0 ? b >> 4 : b & 15;
                var (color, dark) = Map[c];
                if (c == 4 && scenario == 1)
                    (color, dark) = (0, false); // in the #1 palette, color 4 is black too
                if (dark && (x + y) % 2 == 1)
                    color = 0;
                picture[y, x] = Code[color];
            }
        }
        return picture;
    }

    /// <summary>6 × 5 tiles 16 dots wide; each tile is planes 0, 1, 2 in order, 2 bytes per row (the left dot is the high bit).</summary>
    private static byte[] Encode(int[,] picture, int tileHeight)
    {
        var bytes = new List<byte>();
        for (int t = 0; t < 30; t++)
        {
            int tx = t % 6, ty = t / 6;
            for (int plane = 0; plane < 3; plane++)
            {
                for (int row = 0; row < tileHeight; row++)
                {
                    int bits = 0;
                    for (int x = 0; x < 16; x++)
                    {
                        if ((picture[ty * tileHeight + row, tx * 16 + x] >> plane & 1) != 0)
                            bits |= 0x8000 >> x;
                    }
                    bytes.Add((byte)(bits >> 8));
                    bytes.Add((byte)bits);
                }
            }
        }
        return bytes.ToArray();
    }
}
