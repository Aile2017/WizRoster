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
