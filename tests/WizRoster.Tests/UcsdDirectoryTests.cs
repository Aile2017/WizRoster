using WizRoster.Core.Disk;
using WizRoster.Core.Ucsd;

namespace WizRoster.Tests;

public class UcsdDirectoryTests
{
    private static byte[] DirectoryWithFile(int volumeBlocks = 100, int lastBlock = 100)
    {
        var dir = new byte[4 * BlockImageExtensions.BlockSize];
        BitConverter.GetBytes((ushort)6).CopyTo(dir, 2);
        dir[6] = 4;
        "TEST"u8.CopyTo(dir.AsSpan(7));
        BitConverter.GetBytes((ushort)volumeBlocks).CopyTo(dir, 14);
        BitConverter.GetBytes((ushort)1).CopyTo(dir, 16);

        BitConverter.GetBytes((ushort)6).CopyTo(dir, 26);
        BitConverter.GetBytes((ushort)lastBlock).CopyTo(dir, 28);
        dir[32] = 4;
        "FILE"u8.CopyTo(dir.AsSpan(33));
        return dir;
    }

    [Fact]
    public void TryParse_RejectsShortInput()
    {
        Assert.Null(UcsdDirectory.TryParse(new byte[17], 100));
    }

    [Fact]
    public void TryParse_RejectsFileBeyondVolumeAndImageLimits()
    {
        Assert.Null(UcsdDirectory.TryParse(DirectoryWithFile(volumeBlocks: 90, lastBlock: 100), 90));
        Assert.NotNull(UcsdDirectory.TryParse(DirectoryWithFile(volumeBlocks: 90, lastBlock: 100), 100));
        Assert.NotNull(UcsdDirectory.TryParse(DirectoryWithFile(volumeBlocks: 100, lastBlock: 100), 90));
    }
}
