using WizRoster.Core.Model;

namespace WizRoster.Tests;

public class GameNamesTests
{
    [Theory]
    [InlineData(-1, "なし")]
    [InlineData(0, "なし")]
    [InlineData(1, "力 +1")]
    [InlineData(6, "運 +1")]
    [InlineData(7, "力 −1")]
    [InlineData(9, "信仰心 −1")]
    [InlineData(17, "忍者に転職")]
    [InlineData(23, "全員の HP を回復")]
    [InlineData(30, "水晶占い(#3)")]
    [InlineData(31, "不明(31)")]
    public void ItemSpecial_Names(int value, string expected) =>
        Assert.Equal(expected, GameNames.ItemSpecial(value));
}

public class CharacterNameTests
{
    [Fact]
    public void Name_IsShiftJis()
    {
        // PC-98 版のゲームで「炎燕」と付けたキャラクタ(4 バイト)
        var raw = new byte[Character.RecordSize];
        new byte[] { 4, 0x89, 0x8A, 0x89, 0x8D }.CopyTo(raw, 0);
        var c = new Character(raw);
        Assert.Equal("炎燕", c.Name);

        c.Name = "炎燕NINJA";
        Assert.Equal(new byte[] { 9, 0x89, 0x8A, 0x89, 0x8D, (byte)'N', (byte)'I', (byte)'N', (byte)'J', (byte)'A' }, raw[..10]);
        Assert.Equal("炎燕NINJA", c.Name);

        // 15 バイトを超える名前は書けない(漢字 8 文字 = 16 バイト)
        Assert.Throws<ArgumentException>(() => c.Name = "炎燕炎燕炎燕炎燕");
        c.Name = "LORD1";
        Assert.Equal("LORD1", c.Name);
    }
}
