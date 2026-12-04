using WizRoster.Core;

namespace WizRoster.Tests;

/// <summary>
/// The monster pictures (200/400.MONSTERS of the ASCII ports). Checked on the local real images (passes without doing anything if there are none).
/// </summary>
public class MonsterPictureTests
{
    private const string Pc98 = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
    // Copies of the originals with unchanged pictures (the disks in use may have pictures replaced by tools/msxpics)
    private const string Pc88 = @"NEC PC-8801\_bak\PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88";
    private const string PcDos = @"PC\WIZDOS\SAVE1.DSK";
    private const string Msx = @"MSX\MSX_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk";

    [Theory]
    [InlineData(Pc98, "400.MONSTERS", 80, 1)]
    [InlineData(Pc88, "200.MONSTERS", 40, 2)]
    public void AsciiPorts_ReadPictures(string path, string file, int height, int aspect)
    {
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var pictures = doc.MonsterPictures;
        Assert.NotNull(pictures);
        Assert.Equal(file, pictures!.Source);
        Assert.Equal(30, pictures.Count);
        Assert.Null(pictures.Get(0));
        Assert.Null(pictures.Get(31));

        // The BUBBLY SLIME picture is mostly green (color 4)
        var slime = pictures.Get(doc.Scenario.Monsters[0].Picture)!;
        Assert.Equal(96, slime.Width);
        Assert.Equal(height, slime.Height);
        Assert.Equal(aspect, slime.PixelAspect);
        var colored = slime.Pixels.Where(p => p != 0).ToList();
        Assert.True(colored.Count > 500);
        Assert.Equal(4, colored.GroupBy(p => p & 4).OrderByDescending(g => g.Count()).First().Key);
        // The game swaps colors 1 and 7 (color 1 = white, color 7 = blue)
        Assert.Equal(((byte)255, (byte)255, (byte)255), slime.Palette[1]);
        Assert.Equal(((byte)0, (byte)0, (byte)255), slime.Palette[7]);

        // Every monster's picture number is in range
        Assert.All(doc.Scenario.Monsters, m => Assert.NotNull(pictures.Get(m.Picture)));
    }

    [Theory]
    [InlineData(@"NEC PC-9801\PC98_Wizardry II - Knight of Diamonds.fdi", "400.MONSTERS")]
    [InlineData(@"NEC PC-9801\PC98_Wizardry III - Legacy of Llylgamyn.fdi", "400.MONSTERS")]
    [InlineData(@"NEC PC-8801\PC88_Wizardry II - Knight of Diamonds.d88", "200.MONSTERS")]
    [InlineData(@"NEC PC-8801\PC88_Wizardry III - Legacy of Llylgamyn.d88", "200.MONSTERS")]
    public void AsciiPorts_Scenario2And3_Read41Pictures(string path, string file)
    {
        // From picture 30 on, the rest of each slot is 0, not ff a5
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var pictures = doc.MonsterPictures;
        Assert.NotNull(pictures);
        Assert.Equal(file, pictures!.Source);
        Assert.Equal(41, pictures.Count);
        Assert.All(doc.Scenario.Monsters, m => Assert.NotNull(pictures.Get(m.Picture)));
        Assert.True(pictures.Get(41)!.Pixels.Count(p => p != 0) > 200);
    }

    [Theory]
    [InlineData(@"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk", 20, 50)]
    [InlineData(@"Apple II\APL2_Wizardry II - Knight of Diamonds (User Disk).dsk", 30, 50)]
    [InlineData(@"Apple II\APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk", 30, 48)] // a picture built from characters
    public void AppleII_ReadsHiresPictures(string path, int count, int height)
    {
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var pictures = doc.MonsterPictures;
        Assert.NotNull(pictures);
        Assert.Equal("SCENARIO.DATA zone 6", pictures!.Source);
        Assert.Equal(count, pictures.Count);
        Assert.Equal(0, pictures.FirstNumber);
        Assert.All(doc.Scenario.Monsters, m => Assert.NotNull(pictures.Get(m.Picture)));
        var pic = pictures.Get(doc.Scenario.Monsters[0].Picture)!;
        Assert.Equal((70, height, 1), (pic.Width, pic.Height, pic.PixelAspect));
        Assert.True(pic.Pixels.Count(p => p != 0) > 200);
    }

    [Theory]
    [InlineData(Msx)]
    [InlineData(@"MSX\MSX_Wizardry I - Proving Grounds of the Mad Overlord (Game Disk).dsk")]
    public void Msx2_ReadsScreen5Pictures(string path)
    {
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var pictures = doc.MonsterPictures;
        Assert.NotNull(pictures);
        Assert.Equal("200.MONSTERS", pictures!.Source);
        Assert.Equal(30, pictures.Count);
        Assert.Equal(1, pictures.FirstNumber);
        Assert.All(doc.Scenario.Monsters, m => Assert.NotNull(pictures.Get(m.Picture)));
        var pic = pictures.Get(doc.Scenario.Monsters[0].Picture)!;
        Assert.Equal((72, 40, 2), (pic.Width, pic.Height, pic.PixelAspect));
        Assert.True(pic.Pixels.Count(p => p > 1) > 200);
        // The palette the game sets (KOBOLD's body color 7 is dark cyan, color 2 dark red)
        Assert.Equal(((byte)0, (byte)145, (byte)145), pic.Palette[7]);
        Assert.Equal(((byte)145, (byte)0, (byte)0), pic.Palette[2]);
    }

    [Theory]
    [InlineData(PcDos)]
    [InlineData(@"PC\WIZDOS\WIZ1.DSK")]
    public void PcDos_ReadsCgaPictures(string path)
    {
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var pictures = doc.MonsterPictures;
        Assert.NotNull(pictures);
        Assert.Equal("200.MONSTERS", pictures!.Source);
        Assert.Equal(32, pictures.Count);
        Assert.Equal(1, pictures.FirstNumber);
        Assert.All(doc.Scenario.Monsters, m => Assert.NotNull(pictures.Get(m.Picture)));
        var pic = pictures.Get(doc.Scenario.Monsters[0].Picture)!;
        Assert.Equal((48, 40, 1), (pic.Width, pic.Height, pic.PixelAspect));
        Assert.True(pic.Pixels.Count(p => p != 0) > 200);
    }
}
