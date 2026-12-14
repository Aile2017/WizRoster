using WizRoster.Core;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

public class ExperienceTableTests
{
    private const string Apple1 = @"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk";
    private const string Dos2 = @"PC\WIZDOS\SAVE2.DSK";

    private const int Fighter = 0, Thief = 3, Lord = 6, Ninja = 7;

    [MediaFact]
    public void Apple1_TableValuesAndLevels()
    {
        TestMedia.RequireFile(Apple1);
        var t = RosterDocument.Open(Apple1).Scenario.Experience;
        Assert.NotNull(t);

        Assert.Equal(0, t!.RequiredExperience(Fighter, 1));
        Assert.Equal(1000, t.RequiredExperience(Fighter, 2));
        Assert.Equal(400_075, t.RequiredExperience(Fighter, 13));
        Assert.Equal(400_075 + 7 * 289_709, t.RequiredExperience(Fighter, 20));

        // At the boundary
        Assert.Equal(13, t.LevelFor(Fighter, 400_075));
        Assert.Equal(12, t.LevelFor(Fighter, 400_074));
        Assert.Equal(14, t.LevelFor(Fighter, 400_075 + 289_709));
        Assert.Equal(1, t.LevelFor(Fighter, 999));
        Assert.Equal(2, t.LevelFor(Fighter, 1000));

        // The same experience gives different levels for different classes (LORD1 and THIEF1 have 59,908)
        Assert.Equal(8, t.LevelFor(Lord, 59_908));
        Assert.Equal(9, t.LevelFor(Thief, 59_908));
        Assert.Equal(13, t.LevelFor(Ninja, 740_000));
    }

    /// <summary>A character whose level alone was changed gets a warning, and a normally raised character does not.</summary>
    [MediaFact]
    public void Rules_WarnWhenLevelExceedsExperience()
    {
        if (!File.Exists(Apple1) && !File.Exists(Dos2))
            TestMedia.RequireFile(Apple1);
        if (File.Exists(Apple1))
        {
            var doc = RosterDocument.Open(Apple1);
            var killer = doc.Characters[7];
            Assert.Equal("KILLER", killer.Name);
            Assert.Contains(CharacterRules.Check(killer, doc.Scenario), w => w.Contains("(worth Lv 13)"));
        }
        if (File.Exists(Dos2))
        {
            var doc = RosterDocument.Open(Dos2);
            var caleb = doc.Characters[0];
            Assert.Equal("CALEB", caleb.Name);
            Assert.DoesNotContain(CharacterRules.Check(caleb, doc.Scenario), w => w.Contains("worth Lv"));
            Assert.Equal("Experience is worth Lv 12 / 127,660 more to Lv 13",
                doc.Scenario.Experience!.Describe(caleb.Class, caleb.Level, caleb.Experience));
        }
    }

    [MediaFact]
    public void Describe_ShowsPendingLevelUp()
    {
        TestMedia.RequireFile(Dos2);
        var t = RosterDocument.Open(Dos2).Scenario.Experience!;
        Assert.Equal("Experience is worth Lv 3 (the level should go up at the inn)", t.Describe(Fighter, 1, 1724));
    }

    [MediaTheory]
    [MediaInlineData(@"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi")]
    [MediaInlineData(@"NEC PC-9801\PC98_Wizardry III - Legacy of Llylgamyn.fdi")]
    [MediaInlineData(@"PC\WIZDOS\SAVE1.DSK")]
    [MediaInlineData(@"PC\WIZDOS\SAVE3.DSK")]
    [MediaInlineData(@"Apple II\APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk")]
    [MediaInlineData(@"NEC PC-8801\PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88")]
    [MediaInlineData(@"MSX\MSX_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk")]
    public void Table_IsReadableOnAllPlatforms(string path)
    {
        TestMedia.RequireFile(path);
        var t = RosterDocument.Open(path).Scenario.Experience;
        Assert.NotNull(t);
        Assert.True(t!.RequiredExperience(Fighter, 2) > 0);
    }

    [Fact]
    public void TryParse_RejectsNonAscending()
    {
        var data = new byte[ExperienceTable.ByteLength];
        for (int c = 0; c < ExperienceTable.ClassCount; c++)
        {
            for (int i = 0; i < ExperienceTable.EntriesPerClass; i++)
                WizBytes.SetWizLong(data, (c * ExperienceTable.EntriesPerClass + i) * 6, 100 + i * 10);
        }
        Assert.NotNull(ExperienceTable.TryParse(data));

        WizBytes.SetWizLong(data, 5 * 6, 1); // make the fighter's Lv6 smaller
        Assert.Null(ExperienceTable.TryParse(data));
    }
}
