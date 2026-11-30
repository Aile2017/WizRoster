using WizRoster.Core;
using WizRoster.Core.Scenario;

namespace WizRoster.Tests;

/// <summary>
/// 迷宮の出現データと宝の表(docs/analysis/09-encounters-and-rewards.md)。手元の実イメージで確かめる(なければ何もせずに通す)。
/// </summary>
public class EncounterTests
{
    private const string Pc98 = @"C:\usr\games\ROMS\NEC PC-9801\.PC98_Wizardry Collection\";
    private const string Apple1 = @"C:\usr\games\ROMS\Apple II\.APL2_Wizardry\APL2_Wozardry I 2.dsk";

    [Theory]
    [InlineData(Pc98 + "Wizardry1.FDI", 10, 24)]
    [InlineData(Pc98 + "Wizardry2.FDI", 6, 24)]
    [InlineData(Pc98 + "Wizardry3.FDI", 6, 24)]
    [InlineData(Apple1, 10, 24)]
    public void ReadsMazeLevelsAndRewards(string path, int levels, int rewards)
    {
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;
        Assert.Equal(levels, s.MazeLevels.Count);
        Assert.Equal(rewards, s.Rewards.Count);
        // 各階で、範囲の 3 組の確率の合計は 1(出ない番号を選ぶ範囲はない)
        foreach (var level in s.MazeLevels)
            Assert.Equal(1.0, Enumerable.Range(0, 300).Sum(level.WanderingChance), 6);
    }

    [Fact]
    public void Scenario1_KnownEncountersAndRewards()
    {
        string path = Pc98 + "Wizardry1.FDI";
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;

        // BUBBLY SLIME は 1 階だけ。1 階の 1 組目(0〜3 番)が 3/4 × 1/4、2 組目(1〜5 番)には入らない
        Assert.Equal("1階", EncounterInfo.LevelsText(s, 0));
        Assert.Equal(0.1875, s.MazeLevels[0].WanderingChance(0), 6);

        // WERDNA は 10 階の決まったマス、MURPHY'S GHOST は 1 階のマスを調べると出る
        Assert.Contains(EncounterInfo.Fixed(s, 96), x => x.Level == 10 && !x.Encounter.Search);
        Assert.Contains(EncounterInfo.Fixed(s, 77), x => x.Level == 1 && x.Encounter.Search);

        // 宝の表 10(BUBBLY SLIME の玄室): 宝箱、ゴールド 20〜100、10% でアイテム 1〜15 番
        var r = s.Rewards[s.Monsters[0].Reward2];
        Assert.True(r.HasChest);
        Assert.Equal((20L, 100L), r.Entries[0].GoldRange());
        var items = r.Entries[1].ItemChances(s.Items.Count);
        Assert.Equal(Enumerable.Range(1, 15), items.Select(x => x.Item));
        Assert.Equal(1.0, items.Sum(x => x.Chance), 6);

        // 宝の表 20 は WERDNA'S AMULET だけ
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
