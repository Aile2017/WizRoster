using System.Text;
using WizRoster.Core.Model;

namespace WizRoster.Core.Disk;

/// <summary>
/// One disk in D88 format. One file can hold several disks one after another.
/// <list type="bullet">
/// <item>Header (0x2B0 bytes): +0 disk name (17), +0x1A write-protected (0x10), +0x1B media, +0x1C disk size, +0x20 table of track positions (up to 164 entries)</item>
/// <item>Sector: a 16-byte heading (C, H, R, N, +4 sectors in the track, +14 data size) followed by the data</item>
/// </list>
/// Logical sector numbers are given in the order of the track table, and within a track in the order of the sector number R.
/// </summary>
public sealed class D88Disk
{
    private const int HeaderSize = 0x2B0;
    private const int MaxTracks = 164;
    private const int SectorHeaderSize = 16;

    private D88Disk(int index, int fileOffset, string name, bool writeProtected, int media, int[] sectorOffsets, int sectorSize)
    {
        Index = index;
        FileOffset = fileOffset;
        Name = name;
        IsWriteProtected = writeProtected;
        Media = media;
        SectorOffsets = sectorOffsets;
        SectorSize = sectorSize;
    }

    /// <summary>Which disk in the file (from 0).</summary>
    public int Index { get; }
    public int FileOffset { get; }
    public string Name { get; }
    public bool IsWriteProtected { get; }
    public int Media { get; }

    /// <summary>Logical sector number → position of its data in the file.</summary>
    public IReadOnlyList<int> SectorOffsets { get; }

    /// <summary>The sector size (only disks whose sectors are all the same size are handled).</summary>
    public int SectorSize { get; }

    public string MediaName => Media switch
    {
        0x00 => "2D",
        0x10 => "2DD",
        0x20 => "2HD",
        0x30 => "1D",
        0x40 => "1DD",
        _ => $"0x{Media:X2}",
    };

    /// <summary>The list of disks if the file reads as D88; null if it is not D88.</summary>
    /// <exception cref="InvalidDataException">It is D88, but the sector layout cannot be handled.</exception>
    public static IReadOnlyList<D88Disk>? TryParse(byte[] file)
    {
        var disks = new List<D88Disk>();
        int pos = 0;
        while (pos + HeaderSize <= file.Length)
        {
            int size = (int)Math.Min(int.MaxValue, (long)WizBytes.U16(file, pos + 0x1C) | ((long)WizBytes.U16(file, pos + 0x1E) << 16));
            if (size < HeaderSize || pos + (long)size > file.Length)
                break;
            var disk = ParseDisk(file, disks.Count, pos, size);
            if (disk == null)
                break;
            disks.Add(disk);
            pos += size;
        }
        // Only treat it as D88 when the whole file reads as disks
        return disks.Count > 0 && pos == file.Length ? disks : null;
    }

    private static D88Disk? ParseDisk(byte[] file, int index, int pos, int size)
    {
        var trackOffsets = new List<int>();
        int firstTrack = int.MaxValue;
        for (int t = 0; t < MaxTracks; t++)
        {
            int entry = 0x20 + t * 4;
            if (entry >= firstTrack || entry + 4 > HeaderSize)
                break; // In formats with a shorter table (160 entries, etc.) the track data starts earlier
            int off = WizBytes.U16(file, pos + entry) | (WizBytes.U16(file, pos + entry + 2) << 16);
            if (off == 0)
                continue;
            if (off < 0x20 + 4 || off >= size)
                return null;
            firstTrack = Math.Min(firstTrack, off);
            trackOffsets.Add(off);
        }
        if (trackOffsets.Count == 0)
            return null;

        var sectors = new List<int>();
        int sectorSize = -1;
        foreach (int trackOff in trackOffsets)
        {
            int o = pos + trackOff;
            if (o + SectorHeaderSize > pos + size)
                return null;
            int count = WizBytes.U16(file, o + 4);
            var track = new List<(int R, int DataOffset)>(count);
            for (int s = 0; s < count; s++)
            {
                if (o + SectorHeaderSize > pos + size)
                    return null;
                int r = file[o + 2];
                int dataSize = WizBytes.U16(file, o + 14);
                if (o + SectorHeaderSize + dataSize > pos + size)
                    return null;
                if (sectorSize < 0)
                    sectorSize = dataSize;
                else if (dataSize != sectorSize)
                    throw new InvalidDataException(
                        L.F("D88 disk {0} has a track with a different sector size ({1} and {2}). Disks of this form are not supported.", index + 1, sectorSize, dataSize));
                track.Add((r, o + SectorHeaderSize));
                o += SectorHeaderSize + dataSize;
            }
            if (track.Select(t => t.R).Distinct().Count() != track.Count)
                throw new InvalidDataException(L.F("D88 disk {0} has a track with two sectors of the same number. Disks of this form are not supported.", index + 1));
            sectors.AddRange(track.OrderBy(t => t.R).Select(t => t.DataOffset));
        }

        string name = Encoding.Latin1.GetString(file, pos, 17).Split('\0')[0].Trim();
        bool writeProtected = (file[pos + 0x1A] & 0x10) != 0;
        return new D88Disk(index, pos, name, writeProtected, file[pos + 0x1B], sectors.ToArray(), sectorSize);
    }

    /// <summary>The sectors joined in order (to find where the volume is; a read-only copy).</summary>
    public byte[] ReadLinear(byte[] file)
    {
        var result = new byte[SectorOffsets.Count * SectorSize];
        for (int i = 0; i < SectorOffsets.Count; i++)
            Array.Copy(file, SectorOffsets[i], result, i * SectorSize, SectorSize);
        return result;
    }
}

/// <summary>
/// Reads and writes one D88 disk as p-System blocks.
/// Block b starts at logical sector <c>FirstSector + b × (512 / sector size)</c>.
/// </summary>
public sealed class D88Image : IBlockImage
{
    private readonly D88Disk _disk;
    private readonly int _firstSector;
    private readonly int _sectorsPerBlock;

    public D88Image(byte[] fileBytes, D88Disk disk, int firstSector)
    {
        if (disk.SectorSize is not (128 or 256 or 512))
            throw new InvalidDataException(L.F("The D88 sector size {0} is not supported.", disk.SectorSize));
        FileBytes = fileBytes;
        _disk = disk;
        _firstSector = firstSector;
        _sectorsPerBlock = BlockImageExtensions.BlockSize / disk.SectorSize;
    }

    public D88Disk Disk => _disk;

    public string FormatName =>
        L.F("D88 disk {0} \"{1}\" ({2})", _disk.Index + 1, _disk.Name,
            _firstSector > 0 ? L.F("{0}, first sector {1}", _disk.MediaName, _firstSector) : _disk.MediaName);

    public byte[] FileBytes { get; }
    public int BlockCount => Math.Max(0, (_disk.SectorOffsets.Count - _firstSector) / _sectorsPerBlock);
    public bool IsWriteProtected => _disk.IsWriteProtected;
    public int DiskIndex => _disk.Index;
    public string DiskLabel => L.F("Disk {0} \"{1}\"", _disk.Index + 1, _disk.Name);

    public void ReadBlock(int block, Span<byte> destination)
    {
        int size = _disk.SectorSize;
        for (int i = 0; i < _sectorsPerBlock; i++)
            FileBytes.AsSpan(SectorOffset(block, i), size).CopyTo(destination[(i * size)..]);
    }

    public void WriteBlock(int block, ReadOnlySpan<byte> source)
    {
        int size = _disk.SectorSize;
        for (int i = 0; i < _sectorsPerBlock; i++)
            source.Slice(i * size, size).CopyTo(FileBytes.AsSpan(SectorOffset(block, i)));
    }

    private int SectorOffset(int block, int i)
    {
        if (block < 0 || block >= BlockCount)
            throw new ArgumentOutOfRangeException(nameof(block), L.F("Block {0} is outside the disk.", block));
        return _disk.SectorOffsets[_firstSector + block * _sectorsPerBlock + i];
    }
}
