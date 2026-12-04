using WizRoster.Core;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster.Tests;

/// <summary>
/// The maze encounter data and the reward tables (docs/analysis/09-encounters-and-rewards.md). Checked on the local real images (passes without doing anything if there are none).
/// </summary>
public class EncounterTests
{
    private const string Pc98 = @"NEC PC-9801\";
    private const string Apple1 = @"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk";

    [Theory]
    [InlineData(Pc98 + "PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi", 10, 24)]
    [InlineData(Pc98 + "PC98_Wizardry II - Knight of Diamonds.fdi", 6, 24)]
    [InlineData(Pc98 + "PC98_Wizardry III - Legacy of Llylgamyn.fdi", 6, 24)]
    [InlineData(Apple1, 10, 24)]
    public void ReadsMazeLevelsAndRewards(string path, int levels, int rewards)
    {
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;
        Assert.Equal(levels, s.MazeLevels.Count);
        Assert.Equal(rewards, s.Rewards.Count);
        // On each level the chances of the 3 ranges add up to 1 (no range picks a number that does not appear)
        foreach (var level in s.MazeLevels)
            Assert.Equal(1.0, Enumerable.Range(0, 300).Sum(level.WanderingChance), 6);
    }

    [Fact]
    public void Scenario1_KnownEncountersAndRewards()
    {
        string path = Pc98 + "PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;

        // BUBBLY SLIME is only on level 1. 3/4 × 1/4 in the first range of level 1 (numbers 0–3); not in the second range (1–5)
        Assert.Equal("L1", EncounterInfo.LevelsText(s, 0));
        Assert.Equal(0.1875, s.MazeLevels[0].WanderingChance(0), 6);

        // WERDNA appears on a fixed square of level 10, MURPHY'S GHOST when searching a square of level 1
        Assert.Contains(EncounterInfo.Fixed(s, 96), x => x.Level == 10 && !x.Encounter.Search);
        Assert.Contains(EncounterInfo.Fixed(s, 77), x => x.Level == 1 && x.Encounter.Search);

        // Reward table 10 (BUBBLY SLIME in a room): a chest, 20–100 gold, items 1–15 at 10%
        var r = s.Rewards[s.Monsters[0].Reward2];
        Assert.True(r.HasChest);
        Assert.Equal((20L, 100L), r.Entries[0].GoldRange());
        var items = r.Entries[1].ItemChances(s.Items.Count);
        Assert.Equal(Enumerable.Range(1, 15), items.Select(x => x.Item));
        Assert.Equal(1.0, items.Sum(x => x.Chance), 6);

        // Reward table 20 is only WERDNA'S AMULET
        Assert.Equal([(94, 1.0)], s.Rewards[20].Entries[0].ItemChances(s.Items.Count));
    }

    [Fact]
    public void AppleScenario1_OldItemFormula_ShiftsByTwo()
    {
        if (!File.Exists(Apple1))
            return;
        var s = RosterDocument.Open(Apple1).Scenario;
        var items = s.Rewards[10].Entries[1].ItemChances(s.Items.Count, oldFormula: true);
        Assert.Equal(Enumerable.Range(3, 15), items.Select(x => x.Item));
    }
}

/// <summary>The maze maps (docs/analysis/10-maze.md).</summary>
public class MazeTests
{
    private const string Pc98 = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";

    [Fact]
    public void Scenario1_Level1_KnownSquares()
    {
        if (!File.Exists(Pc98))
            return;
        var s = RosterDocument.Open(Pc98).Scenario;
        var l1 = s.MazeLevels[0];
        Assert.Equal("Stairs up to the castle", MazeInfo.SpecialText(s, l1, l1.SpecialAt(0, 0)));
        Assert.Equal(MazeLevel.SquareStairs, l1.SquareType(l1.SpecialAt(0, 10)));
        Assert.Equal(2, l1.Aux0(l1.SpecialAt(0, 10)));
        Assert.Equal("Elevator: levels 1–4", MazeInfo.SpecialText(s, l1, l1.SpecialAt(10, 8)));
        // West and south of (0, 0) are walls (the maze wraps around at the edges, so the outer edge is not always all walls)
        Assert.Equal(Wall.Wall, l1.WallAt(0, 0, Direction.West));
        Assert.Equal(Wall.Wall, l1.WallAt(0, 0, Direction.South));
    }

    [Fact]
    public void Walls_MatchFromBothSides()
    {
        if (!File.Exists(Pc98))
            return;
        // The east wall of a square and the west wall of the square east of it are almost always the same (one-way walls and so on differ)
        foreach (var level in RosterDocument.Open(Pc98).Scenario.MazeLevels)
        {
            int same = 0;
            for (int x = 0; x < 20; x++)
            {
                for (int y = 0; y < 20; y++)
                {
                    if (level.WallAt(x, y, Direction.East) == level.WallAt((x + 1) % 20, y, Direction.West))
                        same++;
                    if (level.WallAt(x, y, Direction.North) == level.WallAt(x, (y + 1) % 20, Direction.South))
                        same++;
                }
            }
            Assert.True(same >= 760, $"level {level.Level}: {same}/800");
        }
    }
}

/// <summary>The maze messages (docs/analysis/10-maze.md 2.2).</summary>
public class MazeMessageTests
{
    [Theory]
    [InlineData(@"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi", "ASCII.KRN")]
    [InlineData(@"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk", "SCENARIO.MESGS")]
    public void Scenario1_ReadsMessages(string path, string source)
    {
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        Assert.NotNull(doc.MazeMessages);
        Assert.Equal(source, doc.MazeMessages!.Source);
        Assert.Equal("A LARGE SIGN ON THE WALL READS:", doc.MazeMessages.Get(0)[0]);
        Assert.StartsWith("A STRANGE GLOW", doc.MazeMessages.Get(3)[0]);
        Assert.DoesNotContain(doc.MazeMessages.Get(3), l => l.StartsWith('^'));
        // (10, 1) on level 4 cannot be passed without the BLUE RIBBON
        var l4 = doc.Scenario.MazeLevels[3];
        Assert.EndsWith(", cannot pass without 100 BLUE RIBBON", MazeInfo.SpecialText(doc.Scenario, l4, l4.SpecialAt(10, 1)));
    }
}

public class EncryptedMessageTests
{
    [Fact]
    public void AppleScenario2_DecryptsMessages()
    {
        const string path = @"Apple II\APL2_Wizardry II - Knight of Diamonds (User Disk).dsk";
        if (!File.Exists(path))
            return;
        var messages = RosterDocument.Open(path).MazeMessages!;
        Assert.Equal(["\"THE ARMOR YOU SEEK", "    TO BRING TO THE FRAY.", " LIES FOUR STEPS AHEAD,", "    BUT THREE STEPS AWAY.\""],
            messages.Get(0));
    }
}

public class JapaneseMessageTests
{
    [Fact]
    public void Pc98Scenario1_ReadsKanjiAndKana()
    {
        const string path = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
        if (!File.Exists(path))
            return;
        var messages = RosterDocument.Open(path).MazeMessages!;
        Assert.Equal([MazeMessages.Kanji, MazeMessages.Kana, MazeMessages.English], messages.Languages);
        Assert.StartsWith(" この部屋からは", messages.Get(3, MazeMessages.Kanji)[0]);
        Assert.StartsWith(" このヘヤからは", messages.Get(3, MazeMessages.Kana)[0]);
        Assert.StartsWith("A STRANGE GLOW", messages.Get(3)[0]);
    }
}

public class ItemSourceTests
{
    [Fact]
    public void Scenario1_FindsBattlesAndSquares()
    {
        const string path = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;
        // LONG SWORD is one of 15 kinds from the 10% row of reward table 10 (random mod 100 ≤ 10, so 11%)
        Assert.Equal(0.11 / 15, EncounterInfo.ItemChance(s, s.Rewards[10], 1, false), 6);
        // MURAMASA BLADE is only in reward tables 18 and 19
        Assert.Equal([18, 19], s.Rewards.Where(r => EncounterInfo.ItemChance(s, r, 86, false) > 0).Select(r => r.Index));
        // BLUE RIBBON is at (11, 10) on level 4, BRONZE KEY at (13, 3) on level 1
        Assert.Contains((4, 11, 10, "Given"), EncounterInfo.ItemSquares(s, 100));
        Assert.Contains(EncounterInfo.ItemSquares(s, 97), x => (x.Level, x.X, x.Y) == (1, 13, 3));
        Assert.Contains("None (not obtained in battle)", EncounterInfo.ItemSourcesText(s, 97, false));
    }
}
