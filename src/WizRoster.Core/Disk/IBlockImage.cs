namespace WizRoster.Core.Disk;

/// <summary>
/// Reads and writes a disk image in UCSD p-System 512-byte blocks.
/// The differences between the image formats of the platforms (FDI, raw images, Apple II DOS order, etc.) are handled here.
/// </summary>
public interface IBlockImage
{
    /// <summary>A description of the format (for the screen).</summary>
    string FormatName { get; }

    /// <summary>The bytes of the whole image file. Writes go into this array.</summary>
    byte[] FileBytes { get; }

    /// <summary>The number of blocks that can be used.</summary>
    int BlockCount { get; }

    /// <summary>A write-protected disk (such as the D88 master disk). It is not saved.</summary>
    bool IsWriteProtected => false;

    /// <summary>In formats with several disks in one file (D88), which disk this is (from 0).</summary>
    int DiskIndex => 0;

    /// <summary>The disk's display name (only in formats with several disks).</summary>
    string? DiskLabel => null;

    void ReadBlock(int block, Span<byte> destination);

    void WriteBlock(int block, ReadOnlySpan<byte> source);
}

public static class BlockImageExtensions
{
    public const int BlockSize = 512;

    /// <summary>Reads from byte <paramref name="offset"/> of block <paramref name="startBlock"/> on.</summary>
    public static byte[] ReadBytes(this IBlockImage image, int startBlock, int offset, int length)
    {
        var result = new byte[length];
        var buf = new byte[BlockSize];
        int done = 0;
        while (done < length)
        {
            int pos = offset + done;
            int block = startBlock + pos / BlockSize;
            int inBlock = pos % BlockSize;
            int n = Math.Min(BlockSize - inBlock, length - done);
            image.ReadBlock(block, buf);
            buf.AsSpan(inBlock, n).CopyTo(result.AsSpan(done));
            done += n;
        }
        return result;
    }

    public static void WriteBytes(this IBlockImage image, int startBlock, int offset, ReadOnlySpan<byte> data)
    {
        var buf = new byte[BlockSize];
        int done = 0;
        while (done < data.Length)
        {
            int pos = offset + done;
            int block = startBlock + pos / BlockSize;
            int inBlock = pos % BlockSize;
            int n = Math.Min(BlockSize - inBlock, data.Length - done);
            image.ReadBlock(block, buf);
            data.Slice(done, n).CopyTo(buf.AsSpan(inBlock));
            image.WriteBlock(block, buf);
            done += n;
        }
    }
}
