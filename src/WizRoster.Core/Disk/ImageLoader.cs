using System.Buffers.Binary;
using System.Text;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Disk;

/// <summary>
/// Identifies the file format and looks for a way to read it as a UCSD volume that holds SCENARIO.DATA.
/// </summary>
public static class ImageLoader
{
    public const string ScenarioFileName = "SCENARIO.DATA";

    public sealed record OpenResult(IBlockImage Image, UcsdDirectory Directory, UcsdFileEntry ScenarioEntry);

    public static string NotFoundMessage => L.T("No UCSD p-System volume containing SCENARIO.DATA was found. Choose a disk that holds the characters (the scenario disk or the user disk).");

    public static OpenResult Open(string path) => Open(File.ReadAllBytes(path));

    public static OpenResult Open(byte[] bytes) =>
        OpenCandidates(bytes).FirstOrDefault() ?? throw new InvalidDataException(NotFoundMessage);

    /// <summary>
    /// Returns the ways the file can be read as a volume holding SCENARIO.DATA, most likely first.
    /// Some disks (such as the MSX2 version) keep a copy of an old directory,
    /// so the caller should take the first one whose contents can actually be read.
    /// </summary>
    public static IEnumerable<OpenResult> OpenCandidates(byte[] bytes)
    {
        foreach (var image in Candidates(bytes))
        {
            var dir = UcsdDirectory.TryRead(image);
            var entry = dir?.Find(ScenarioFileName);
            if (dir != null && entry != null && entry.LastBlock <= image.BlockCount)
                yield return new OpenResult(image, dir, entry);
        }
    }

    private static IEnumerable<IBlockImage> Candidates(byte[] bytes)
    {
        // D88 has a heading before each sector, so it is not treated as a continuous image (writing would break the headings).
        var d88 = D88Disk.TryParse(bytes);
        if (d88 != null)
        {
            foreach (var disk in d88)
            {
                byte[] linear = disk.ReadLinear(bytes);
                var firstSectors = new List<int> { 0 };
                firstSectors.AddRange(ScanDirectoryBases(linear)
                    .Where(b => b % disk.SectorSize == 0)
                    .Select(b => (int)(b / disk.SectorSize)));
                foreach (int first in firstSectors.Distinct())
                    yield return new D88Image(bytes, disk, first);
            }
            yield break;
        }

        if (TryFdiHeader(bytes, out int headerSize, out int cylinderBytes))
        {
            // PC-98 version: the boot sector counts blocks skipping cylinder 0.
            yield return new LinearImage(bytes, headerSize + cylinderBytes, "PC-98 FDI");
            yield return new LinearImage(bytes, headerSize, "FDI");
        }

        if (bytes.Length == AppleDosOrderImage.ImageSize)
        {
            yield return new AppleDosOrderImage(bytes);
            yield return new LinearImage(bytes, 0, L.T("Apple II (ProDOS order .po)"));
        }

        // PC-DOS master disks: 640 KB disks saved as 720 KB images (a dummy ninth sector in every track).
        if (TrackImage.HasDummyNinthSectors(bytes))
            yield return TrackImage.Pc720(bytes);

        yield return new LinearImage(bytes, 0, L.T("Raw image"));

        // PC-DOS 320 KB master disk (side 1 in reverse order). The WIZDOS images of the same size are in block order,
        // so this comes after the raw image: there the table of contents of SCENARIO.DATA cannot be read and this is tried next.
        if (bytes.Length == TrackImage.Pc320Size)
            yield return TrackImage.Pc320(bytes);

        // If the blocks are continuous, the start can be worked out from a file name in the directory.
        foreach (long baseOffset in ScanDirectoryBases(bytes))
            yield return new LinearImage(bytes, baseOffset, L.F("Raw image (starts at byte {0})", baseOffset));
    }

    /// <summary>FDI header: +8 header size, +12 data size, +16 sector length, +20 sectors, +24 sides, +28 cylinders.</summary>
    private static bool TryFdiHeader(byte[] bytes, out int headerSize, out int cylinderBytes)
    {
        headerSize = cylinderBytes = 0;
        if (bytes.Length < 32)
            return false;
        var h = bytes.AsSpan();
        long hdr = BinaryPrimitives.ReadUInt32LittleEndian(h[8..]);
        long data = BinaryPrimitives.ReadUInt32LittleEndian(h[12..]);
        long sectorSize = BinaryPrimitives.ReadUInt32LittleEndian(h[16..]);
        long sectors = BinaryPrimitives.ReadUInt32LittleEndian(h[20..]);
        long surfaces = BinaryPrimitives.ReadUInt32LittleEndian(h[24..]);
        long cylinders = BinaryPrimitives.ReadUInt32LittleEndian(h[28..]);
        if (hdr < 32 || hdr > 65536 || sectorSize is 0 or > 4096 || sectors is 0 or > 64 || surfaces is 0 or > 2 || cylinders is 0 or > 100)
            return false;
        if (hdr + data != bytes.Length || sectorSize * sectors * surfaces * cylinders != data)
            return false;
        headerSize = (int)hdr;
        cylinderBytes = (int)(sectorSize * sectors * surfaces);
        return true;
    }

    private static IEnumerable<long> ScanDirectoryBases(byte[] bytes)
    {
        byte[] needle = [(byte)ScenarioFileName.Length, .. Encoding.ASCII.GetBytes(ScenarioFileName)];
        var seen = new HashSet<long>();
        int from = 0;
        while (true)
        {
            int p = bytes.AsSpan(from).IndexOf(needle);
            if (p < 0)
                yield break;
            p += from;
            from = p + 1;
            int entryStart = p - 6;
            for (int i = 1; i <= 77; i++)
            {
                long baseOffset = entryStart - 26L * i - 2L * BlockImageExtensions.BlockSize;
                if (baseOffset < 0)
                    break;
                long dirOffset = baseOffset + 2L * BlockImageExtensions.BlockSize;
                if (dirOffset + 2048 > bytes.Length || !seen.Add(baseOffset))
                    continue;
                if (UcsdDirectory.TryParse(bytes.AsSpan((int)dirOffset, 2048), int.MaxValue) != null)
                    yield return baseOffset;
            }
        }
    }
}
