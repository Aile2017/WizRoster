using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>
/// Poison (+200) and the position when left in the maze (+200–+204).
/// Confirmed in the game program that poison goes into +200, and that leaving a character in the maze overwrites +200–+204 with the position.
/// </summary>
public class PoisonTests
{
    [Fact]
    public void Poison_IsStoredAt200()
    {
        var c = Character.CreateNew("TEST");
        c.Poison = 3;
        Assert.Equal(3, c.Word(200));
        Assert.False(c.IsLeftInMaze);
    }

    [Fact]
    public void Cure_ClearsStatusHpAndPoison()
    {
        var c = Character.CreateNew("TEST");
        c.Status = 5;
        c.Hp = 0;
        c.Poison = 2;
        c.Cure();
        Assert.Equal(0, c.Status);
        Assert.Equal(c.HpMax, c.Hp);
        Assert.Equal(0, c.Poison);
    }

    /// <summary>When left in the maze (the level at +204 is not 0), +200 is position X, so Cure does not clear it.</summary>
    [Theory]
    [InlineData(5, 7, 3)]     // X=5, Y=7, level 3
    [InlineData(-1, -1, -1)]  // lost
    public void Cure_KeepsMazeLocationWhenLeftInMaze(int x, int y, int level)
    {
        var c = Character.CreateNew("TEST");
        c.SetWord(Character.OffLeftMazeX, x);
        c.SetWord(Character.OffLeftMazeY, y);
        c.SetWord(Character.OffLeftMazeLevel, level);
        Assert.True(c.IsLeftInMaze);

        c.Status = 5;
        c.Cure();
        Assert.Equal(0, c.Status);
        Assert.Equal(x, c.SignedWord(Character.OffLeftMazeX));
        Assert.Equal(y, c.SignedWord(Character.OffLeftMazeY));
        Assert.Equal(level, c.SignedWord(Character.OffLeftMazeLevel));
    }

    [Fact]
    public void RawFields_DescribePoisonAndLocation()
    {
        var f = RawFields.Extra.Single(r => r.Offset == 200);
        Assert.Contains("Poison", f.Description);
        Assert.True(f.Signed);
        Assert.Contains("Level", RawFields.Extra.Single(r => r.Offset == 204).Description);
    }
}
