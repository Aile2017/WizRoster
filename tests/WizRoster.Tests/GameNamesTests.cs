using WizRoster.Core.Model;

namespace WizRoster.Tests;

public class GameNamesTests
{
    [Theory]
    [InlineData(-1, "None")]
    [InlineData(0, "None")]
    [InlineData(1, "Strength +1")]
    [InlineData(6, "Luck +1")]
    [InlineData(7, "Strength −1")]
    [InlineData(9, "Piety −1")]
    [InlineData(17, "Become a ninja")]
    [InlineData(23, "Restores the HP of the whole party")]
    [InlineData(30, "Scrying (#3)")]
    [InlineData(31, "Unknown (31)")]
    public void ItemSpecial_Names(int value, string expected) =>
        Assert.Equal(expected, GameNames.ItemSpecial(value));
}

public class CharacterNameTests
{
    [Fact]
    public void Name_IsShiftJis()
    {
        // A character named "炎燕" in the PC-98 game (4 bytes)
        var raw = new byte[Character.RecordSize];
        new byte[] { 4, 0x89, 0x8A, 0x89, 0x8D }.CopyTo(raw, 0);
        var c = new Character(raw);
        Assert.Equal("炎燕", c.Name);

        c.Name = "炎燕NINJA";
        Assert.Equal(new byte[] { 9, 0x89, 0x8A, 0x89, 0x8D, (byte)'N', (byte)'I', (byte)'N', (byte)'J', (byte)'A' }, raw[..10]);
        Assert.Equal("炎燕NINJA", c.Name);

        // A name over 15 bytes cannot be written (8 kanji = 16 bytes)
        Assert.Throws<ArgumentException>(() => c.Name = "炎燕炎燕炎燕炎燕");
        c.Name = "LORD1";
        Assert.Equal("LORD1", c.Name);
    }
}
