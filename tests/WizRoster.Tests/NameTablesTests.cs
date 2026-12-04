using WizRoster.Core;

namespace WizRoster.Tests;

/// <summary>The names of races, classes, statuses and alignments are read from the disk (reading only).</summary>
public class NameTablesTests
{
    private const string Pc98 = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
    private const string Apple1 = @"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk";

    /// <summary>
    /// The ASCII ports prefer ASCII.KRN. Values not in the KRN (NO RACE) come from the table of contents,
    /// and UNALIGN of #1, whose alignment field in the table of contents is broken, gets the built-in name.
    /// </summary>
    [Fact]
    public void Pc98_PrefersKrnThenTocThenDefault()
    {
        if (!File.Exists(Pc98))
            return;
        var n = RosterDocument.Open(Pc98).Scenario.Names;

        Assert.Equal(new[] { "NO RACE", "HUMAN", "ELF", "DWARF", "GNOME", "HOBBIT" }, n.Races);
        Assert.Equal(new[] { "FIGHTER", "MAGE", "PRIEST", "THIEF", "BISHOP", "SAMURAI", "LORD", "NINJA" }, n.Classes);
        Assert.Equal(new[] { "OK", "AFRAID", "ASLEEP", "PARALYZED", "PETRIFIED", "DEAD", "ASHES", "LOST" }, n.Statuses);
        Assert.Equal(new[] { "UNALIGN", "GOOD", "NEUTRAL", "EVIL" }, n.Alignments);
        Assert.Contains("ASCII.KRN", n.Source);
        Assert.Contains("SCENARIO.DATA", n.Source);
        Assert.Contains("Built-in", n.Source);
    }

    /// <summary>The Apple II version, which has no ASCII.KRN, uses only the names in the table of contents.</summary>
    [Fact]
    public void Apple_UsesTocNames()
    {
        if (!File.Exists(Apple1))
            return;
        var n = RosterDocument.Open(Apple1).Scenario.Names;

        Assert.Equal(new[] { "OK", "AFRAID", "ASLEEP", "P-LYZE", "STONED", "DEAD", "ASHES", "LOST" }, n.Statuses);
        Assert.Equal(new[] { "UNALIGN", "GOOD", "NEUTRAL", "EVIL" }, n.Alignments);
        Assert.Equal("SCENARIO.DATA", n.Source);
    }

    [Fact]
    public void ItemClassUse_UsesDiskNames()
    {
        if (!File.Exists(Apple1))
            return;
        var s = RosterDocument.Open(Apple1).Scenario;
        Assert.Equal("FIGHTER, SAMURAI, LORD, NINJA", s.Items[1].ClassUseText(s.Names.Classes)); // LONG SWORD
    }
}
