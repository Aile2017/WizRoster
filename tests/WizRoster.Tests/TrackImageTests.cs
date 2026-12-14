using WizRoster.Core;
using WizRoster.Core.Disk;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>The PC-DOS master disk images (<c>PC\PC_Wizardry *.img</c>), whose blocks are not in file order.</summary>
public class TrackImageTests : IDisposable
{
    private const string Pc = @"PC\";

    private readonly string _tempDir = Directory.CreateTempSubdirectory("wizroster-test").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    /// <summary>Writes block b and returns the file offset it landed at.</summary>
    private static int OffsetOf(TrackImage image, int block)
    {
        Array.Clear(image.FileBytes);
        var data = new byte[512];
        Array.Fill(data, (byte)0xAA);
        image.WriteBlock(block, data);
        int at = image.FileBytes.AsSpan().IndexOf((byte)0xAA);
        Assert.Equal(512, image.FileBytes.Count(b => b == 0xAA));
        return at;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 7 * 512)]
    [InlineData(8, 2 * 8 * 512)] // logical track 1 = cylinder 1 side 0
    [InlineData(319, (39 * 2 * 8 + 7) * 512)] // last sector of side 0
    [InlineData(320, (39 * 2 + 1) * 8 * 512)] // side 1 starts at cylinder 39
    [InlineData(374, ((33 * 2 + 1) * 8 + 6) * 512)] // logical track 46 = cylinder 33 side 1
    [InlineData(639, (1 * 8 + 7) * 512)] // ends at cylinder 0 side 1
    public void Pc320_ReversesSide1(int block, int offset)
    {
        var image = TrackImage.Pc320(new byte[TrackImage.Pc320Size]);
        Assert.Equal(640, image.BlockCount);
        Assert.Equal(offset, OffsetOf(image, block));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 7 * 512)]
    [InlineData(8, 9 * 512)] // the ninth sector of track 0 is skipped
    [InlineData(231, (28 * 9 + 7) * 512)]
    [InlineData(1279, (159 * 9 + 7) * 512)]
    public void Pc720_SkipsTheNinthSector(int block, int offset)
    {
        var image = TrackImage.Pc720(new byte[TrackImage.Pc720Size]);
        Assert.Equal(1280, image.BlockCount);
        Assert.Equal(offset, OffsetOf(image, block));
    }

    [Fact]
    public void HasDummyNinthSectors_NeedsEveryNinthSectorFilledWithOneValue()
    {
        var bytes = new byte[TrackImage.Pc720Size];
        Array.Fill(bytes, (byte)0x21);
        bytes[100] = 1; // not in a ninth sector
        Assert.True(TrackImage.HasDummyNinthSectors(bytes));
        bytes[(5 * 9 + 8) * 512 + 3] = 1;
        Assert.False(TrackImage.HasDummyNinthSectors(bytes));
        Assert.False(TrackImage.HasDummyNinthSectors(new byte[TrackImage.Pc320Size]));
    }

    [MediaTheory]
    [MediaInlineData(Pc + "PC_Wizardry I - Proving Grounds of the Mad Overlord.img", 1, "PROVING GROUNDS OF THE MAD OVERLORD!")]
    [MediaInlineData(Pc + "PC_Wizardry II - Knight of Diamonds.img", 2, "THE KNIGHT OF DIAMONDS")]
    [MediaInlineData(Pc + "PC_Wizardry III - Legacy of Llylgamyn.img", 3, "THE LEGACY OF LLYLGAMYN")]
    public void MasterImages_OpenAndSaveOnlyTheCharacter(string source, int scenario, string title)
    {
        TestMedia.RequireFile(source);
        string name = Path.GetFileName(source);
        string path = Path.Combine(_tempDir, name);
        File.Copy(source, path);
        File.SetAttributes(path, FileAttributes.Normal); // the originals may be read-only
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        Assert.IsType<TrackImage>(doc.Image);
        Assert.Equal("PC-DOS", doc.Game.Platform);
        Assert.Equal(scenario, doc.Game.Scenario);
        Assert.Equal(title, doc.Scenario.Title);
        Assert.Equal(20, doc.Scenario.CharacterCount);
        Assert.Equal("HALITO", doc.Scenario.MageSpells[0].Name);

        doc.Characters[0].Gold = 4321;
        doc.Save(backup: false);

        byte[] after = File.ReadAllBytes(path);
        var changed = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).ToList();
        Assert.NotEmpty(changed);
        Assert.True(changed[^1] - changed[0] < Character.RecordSize, "Bytes outside one character record changed.");
        Assert.Equal(4321, RosterDocument.Open(path).Characters[0].Gold);
    }
}
