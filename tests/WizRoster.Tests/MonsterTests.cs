using WizRoster.Core;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>
/// Reading the monster table (ZENEMY, TENEMY). Checked on the local real images (passes without doing anything if there are none).
/// The versions with names (Apple II, PC-98) have 158 bytes; the version without (PC-DOS) has 94 bytes and the names at 13000 + 4n in ASCII.KRN.
/// </summary>
public class MonsterTests
{
    [Theory]
    [InlineData(@"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk")]
    [InlineData(@"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi")]
    [InlineData(@"PC\WIZDOS\SAVE1.DSK")]
    public void Wizardry1_Monsters(string path)
    {
        if (!File.Exists(path))
            return;
        var monsters = RosterDocument.Open(path).Scenario.Monsters;
        Assert.Equal(101, monsters.Count);

        var slime = monsters[0];
        Assert.Equal("BUBBLY SLIME", slime.Name);
        Assert.Equal("BUBBLY SLIMES", slime.NamePlural);
        Assert.Equal("SLIME", slime.UnknownName);
        Assert.Equal(new Dice(2, 2, 0), slime.GroupSize);
        Assert.Equal(new Dice(1, 3, 1), slime.HitPoints);
        Assert.Equal(8, slime.Class);   // animal
        Assert.Equal(12, slime.ArmorClass);
        Assert.Equal([new Dice(1, 1, 0)], slime.Attacks);
        Assert.Equal(1, slime.Team);    // ORC
        Assert.Equal(10, slime.TeamPercent);

        var dragon = monsters[81];
        Assert.Equal("FIRE DRAGON", dragon.Name);
        Assert.Equal(1, dragon.Breath); // fire
        Assert.Equal(7, dragon.Class);  // dragon
        Assert.Equal(5, dragon.MageSpellLevel);
        Assert.Equal(3, dragon.Attacks.Count);

        var werdna = monsters[96];
        // SCENARIO.DATA of Apple II and PC-98 has "W E R D N A", ASCII.KRN of the ASCII ports "**W*E*R*D*N*A**"
        Assert.Equal("WERDNA", werdna.Name.Replace(" ", "").Replace("*", ""));
        Assert.Equal(new Dice(10, 10, 20), werdna.HitPoints);
        Assert.Equal(-7, werdna.ArmorClass);
        Assert.Equal(7, werdna.MageSpellLevel);
        Assert.Equal(7, werdna.PriestSpellLevel);
        Assert.Equal(70, werdna.SpellResistance);

        Assert.Equal(1, monsters[46].SpecialBits); // MEDUSALIZARD: stoning
        Assert.All(monsters, m => Assert.Equal(0, m.Experience)); // #1 has no experience values
    }

    [Fact]
    public void BitNames_ListsSetBits()
    {
        Assert.Equal("None", GameNames.BitNames(0, GameNames.MonsterSpecials));
        Assert.Equal("Sleeps, Runs away", GameNames.BitNames(0x30, GameNames.MonsterSpecials));
        Assert.Equal("Dragon, Undead", GameNames.BitNames((1 << 7) | (1 << 10), GameNames.MonsterClasses));
    }
}
