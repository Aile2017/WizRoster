using WizRoster.Core;
using WizRoster.Core.Disk;
using WizRoster.Core.Ucsd;

// Converts the MSX2 monster pictures (200.MONSTERS; 72×40 dots, 16 colors) to
// 400.MONSTERS (96×80) and 200.MONSTERS (96×40; 8 digital colors) of the PC-98 and PC-8801 versions and writes them.
//
//   msxpics <PC-98/PC-88 image> <MSX2 disk> <output>         a copy with the MSX2 pictures
//   msxpics msx <PC-98/PC-88 image> <MSX2 disk>              the MSX2 pictures, in place
//   msxpics restore <PC-98/PC-88 image> <untouched image>    the original pictures back, in place
//   msxpics status <PC-98/PC-88 image> <MSX2 disk> <untouched image>
//
// - Only 400.MONSTERS and 200.MONSTERS change, so characters and play progress stay.
// - In place: a backup "name.bak_date-time" is kept first, and nothing is written if the pictures are already the wanted ones.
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

    private static readonly (string Name, int Slot, int TileHeight)[] PictureFiles =
        [("400.MONSTERS", 3072, 16), ("200.MONSTERS", 1536, 8)];

    private const string Usage = """
        Usage:
          msxpics <PC-98/PC-88 image> <MSX2 disk> <output>        write a copy with the MSX2 pictures
          msxpics msx <PC-98/PC-88 image> <MSX2 disk>             put the MSX2 pictures into the image
          msxpics restore <PC-98/PC-88 image> <untouched image>   put the original pictures back
          msxpics status <PC-98/PC-88 image> <MSX2 disk> <untouched image>
        """;

    private static int Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["msx", var target, var msx] => SwitchToMsx(target, msx),
                ["restore", var target, var original] => Restore(target, original),
                ["status", var target, var msx, var original] => Status(target, msx, original),
                [var target, var msx, var output] when !IsCommand(target) => CopyWithMsx(target, msx, output),
                _ => Fail(Usage, 2),
            };
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return Fail(ex.Message, 1);
        }
    }

    private static bool IsCommand(string arg) => arg is "msx" or "restore" or "status";

    private static int Fail(string message, int code)
    {
        Console.Error.WriteLine(message);
        return code;
    }

    private static int CopyWithMsx(string targetPath, string sourcePath, string outputPath)
    {
        string fullOutputPath = Path.GetFullPath(outputPath);
        if (fullOutputPath.Equals(Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase)
            || fullOutputPath.Equals(Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
            return Fail("The output must be a different file from both input images.", 2);

        byte[] bytes = File.ReadAllBytes(targetPath);
        if (!MsxPictures(targetPath, sourcePath, out var game, out var msx, out int scenario))
            return 1;
        Console.WriteLine($"Pictures of MSX2 → {game}");
        if (!WriteAll(bytes, disk => Converted(disk, msx, scenario)))
            return 1;
        File.WriteAllBytes(outputPath, bytes);
        Console.WriteLine($"Written: {outputPath}");
        return 0;
    }

    private static int SwitchToMsx(string targetPath, string sourcePath)
    {
        if (!MsxPictures(targetPath, sourcePath, out var game, out var msx, out int scenario))
            return 1;
        Console.WriteLine($"MSX2 pictures → {game}");
        return WriteInPlace(targetPath, disk => Converted(disk, msx, scenario));
    }

    private static int Restore(string targetPath, string originalPath)
    {
        if (!OriginalPictures(targetPath, originalPath, out var game, out var original))
            return 1;
        Console.WriteLine($"Original pictures → {game}");
        return WriteInPlace(targetPath, disk => Original(disk, original));
    }

    private static int Status(string targetPath, string sourcePath, string originalPath)
    {
        if (!MsxPictures(targetPath, sourcePath, out var game, out var msx, out int scenario)
            || !OriginalPictures(targetPath, originalPath, out _, out var original))
            return 1;
        byte[] bytes = File.ReadAllBytes(targetPath);
        foreach (var disk in Disks(bytes))
        {
            foreach (var (name, entry) in PictureEntries(disk))
            {
                byte[] current = disk.Image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize);
                var converted = Converted(disk, msx, scenario);
                var untouched = Original(disk, original);
                string kind =
                    converted != null && converted.TryGetValue(name, out var c) && current.AsSpan(0, c.Length).SequenceEqual(c) ? "MSX2"
                    : untouched != null && untouched.TryGetValue(name, out var o) && current.AsSpan().SequenceEqual(o) ? "original"
                    : "other";
                Console.WriteLine($"{game} {disk.Image.DiskLabel ?? ""} {name}: {kind}".Replace("  ", " "));
            }
        }
        return 0;
    }

    /// <summary>Reads the MSX2 200.MONSTERS after checking that the two images are the same scenario.</summary>
    private static bool MsxPictures(string targetPath, string sourcePath, out string game, out byte[] msx, out int scenario)
    {
        var target = RosterDocument.Open(targetPath);
        var source = RosterDocument.Open(sourcePath);
        game = target.Game.DisplayName;
        msx = [];
        scenario = source.Game.Scenario ?? 1;
        if (source.Game.Platform != "MSX2" || target.Game.Platform is not ("PC-98" or "PC-8801")
            || source.Game.Scenario != target.Game.Scenario)
        {
            Console.Error.WriteLine($"The scenarios do not match: {source.Game.DisplayName} → {target.Game.DisplayName}");
            return false;
        }
        var sourceEntry = UcsdDirectory.TryRead(source.Image)?.Find("200.MONSTERS");
        if (sourceEntry == null)
        {
            Console.Error.WriteLine("The MSX2 disk has no 200.MONSTERS.");
            return false;
        }
        msx = source.Image.ReadBytes(sourceEntry.FirstBlock, 0, sourceEntry.BlockLength * BlockImageExtensions.BlockSize);
        return true;
    }

    /// <summary>Reads the picture files of an untouched image of the same platform and scenario.</summary>
    private static bool OriginalPictures(string targetPath, string originalPath, out string game, out Dictionary<string, byte[]> pictures)
    {
        pictures = [];
        var target = RosterDocument.Open(targetPath);
        var original = RosterDocument.Open(originalPath);
        game = target.Game.DisplayName;
        if (Path.GetFullPath(targetPath).Equals(Path.GetFullPath(originalPath), StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("The untouched image must be a different file.");
            return false;
        }
        if (target.Game.Platform is not ("PC-98" or "PC-8801") || original.Game.Platform != target.Game.Platform
            || original.Game.Scenario != target.Game.Scenario)
        {
            Console.Error.WriteLine($"The images do not match: {original.Game.DisplayName} → {target.Game.DisplayName}");
            return false;
        }
        // The master and the duplicate hold the same pictures, so the first disk that has a file is used.
        foreach (var disk in Disks(File.ReadAllBytes(originalPath)))
        {
            foreach (var (name, entry) in PictureEntries(disk))
                pictures.TryAdd(name, disk.Image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize));
        }
        if (pictures.Count == 0)
        {
            Console.Error.WriteLine($"{originalPath}: neither 400.MONSTERS nor 200.MONSTERS");
            return false;
        }
        return true;
    }

    /// <summary>One volume per disk of the file; they all write into <paramref name="bytes"/>.</summary>
    private static IEnumerable<ImageLoader.OpenResult> Disks(byte[] bytes) =>
        ImageLoader.OpenCandidates(bytes).DistinctBy(o => o.Image.DiskIndex).ToList();

    private static IEnumerable<(string Name, UcsdFileEntry Entry)> PictureEntries(ImageLoader.OpenResult disk)
    {
        foreach (var (name, _, _) in PictureFiles)
        {
            var entry = disk.Directory.Find(name);
            if (entry != null && entry.LastBlock <= disk.Image.BlockCount)
                yield return (name, entry);
        }
    }

    /// <summary>The MSX2 pictures converted for each picture file of the disk (null on error).</summary>
    private static Dictionary<string, byte[]>? Converted(ImageLoader.OpenResult disk, byte[] msx, int scenario)
    {
        var result = new Dictionary<string, byte[]>();
        foreach (var (name, entry) in PictureEntries(disk))
        {
            var (_, slot, tileHeight) = PictureFiles.First(f => f.Name == name);
            int count = entry.BlockLength * BlockImageExtensions.BlockSize / slot;
            if (count > msx.Length / MsxSlot)
            {
                Console.Error.WriteLine($"{disk.Image.DiskLabel ?? "disk"} {name}: not enough MSX2 pictures ({count} needed, {msx.Length / MsxSlot} found)");
                return null;
            }
            // Start from the current file, so the unused bytes at the end of each slot stay as they are.
            byte[] bytes = disk.Image.ReadBytes(entry.FirstBlock, 0, count * slot);
            for (int k = 0; k < count; k++)
                Encode(Picture(msx, k, tileHeight * 5, scenario), tileHeight).CopyTo(bytes, k * slot);
            result[name] = bytes;
        }
        return result;
    }

    /// <summary>The untouched picture files for the disk (null if a file is missing or of another size).</summary>
    private static Dictionary<string, byte[]>? Original(ImageLoader.OpenResult disk, Dictionary<string, byte[]> original)
    {
        var result = new Dictionary<string, byte[]>();
        foreach (var (name, entry) in PictureEntries(disk))
        {
            if (!original.TryGetValue(name, out var bytes) || bytes.Length != entry.BlockLength * BlockImageExtensions.BlockSize)
            {
                Console.Error.WriteLine($"{disk.Image.DiskLabel ?? "disk"} {name}: the untouched image has no file of the same size");
                return null;
            }
            result[name] = bytes;
        }
        return result;
    }

    /// <summary>Writes the pictures into every disk of <paramref name="bytes"/>. Returns false on error.</summary>
    private static bool WriteAll(byte[] bytes, Func<ImageLoader.OpenResult, Dictionary<string, byte[]>?> pictures)
    {
        bool any = false;
        foreach (var disk in Disks(bytes))
        {
            var files = pictures(disk);
            if (files == null)
                return false;
            var entries = PictureEntries(disk).ToDictionary(e => e.Name, e => e.Entry);
            foreach (var (name, data) in files)
            {
                disk.Image.WriteBytes(entries[name].FirstBlock, 0, data);
                Console.WriteLine($"  {disk.Image.DiskLabel ?? "disk"} {name}");
                any = true;
            }
        }
        if (!any)
            Console.Error.WriteLine("Neither 400.MONSTERS nor 200.MONSTERS was found.");
        return any;
    }

    /// <summary>Writes the pictures into the image itself, keeping a backup first. Does nothing if nothing changes.</summary>
    private static int WriteInPlace(string path, Func<ImageLoader.OpenResult, Dictionary<string, byte[]>?> pictures)
    {
        byte[] before = File.ReadAllBytes(path);
        byte[] bytes = (byte[])before.Clone();
        if (!WriteAll(bytes, pictures))
            return 1;
        if (bytes.AsSpan().SequenceEqual(before))
        {
            Console.WriteLine("  Already these pictures; nothing written.");
            return 0;
        }

        string backup = $"{path}.bak_{DateTime.Now:yyyyMMdd_HHmmss}";
        for (int n = 2; File.Exists(backup); n++)
            backup = $"{path}.bak_{DateTime.Now:yyyyMMdd_HHmmss}_{n}";
        File.Copy(path, backup);

        var attributes = File.GetAttributes(path);
        bool readOnly = attributes.HasFlag(FileAttributes.ReadOnly);
        string temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);
        if (readOnly)
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        File.Move(temp, path, overwrite: true);
        if (readOnly)
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
        Console.WriteLine($"  Written: {path} (backup: {Path.GetFileName(backup)})");
        return 0;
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
