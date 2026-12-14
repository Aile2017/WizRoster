using WizRoster.Core;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>
/// Checks the saving throw formula found by analyzing the program against the values of real characters (reading only).
/// 20 − level÷5 − luck÷6, minus the class and race amounts, none below 1.
/// </summary>
public class SavingThrowTests
{
    // (number, amount subtracted) per class. The same as the branch table in UTILITIE of the Apple II and PC-98 versions.
    private static readonly (int, int)[][] ClassBonus =
    [
        [(0, 3)],                                   // fighter
        [(4, 3)],                                   // mage
        [(1, 3)],                                   // priest
        [(3, 3)],                                   // thief
        [(2, 2), (4, 2), (1, 2)],                   // bishop
        [(0, 2), (4, 2)],                           // samurai
        [(0, 2), (1, 2)],                           // lord
        [(0, 3), (1, 2), (2, 4), (3, 3), (4, 2)],   // ninja
    ];

    private static readonly (int, int)[][] RaceBonus =
    [
        [],          // not set
        [(0, 1)],    // human
        [(2, 2)],    // elf
        [(3, 4)],    // dwarf
        [(1, 2)],    // gnome
        [(4, 3)],    // hobbit
    ];

    private static int[] Expected(Character c)
    {
        int b = Math.Max(1, 20 - c.Level / 5 - c.GetAttribute(5) / 6);
        var s = Enumerable.Repeat(b, 5).ToArray();
        foreach (var (i, v) in ClassBonus[c.Class].Concat(RaceBonus[c.Race]))
            s[i] = Math.Max(1, s[i] - v);
        return s;
    }

    [MediaTheory]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "CALEB")]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "BOREE")]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "ODDLER")]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "NAUTUS")]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "ZIL")]
    [MediaInlineData(@"PC\WIZDOS\SAVE2.DSK", "GUYDOMAN")]
    public void Formula_MatchesRealCharacters(string path, string name)
    {
        TestMedia.RequireFile(path);
        var c = RosterDocument.Open(path).Characters.First(x => x.Name == name);
        Assert.Equal(Expected(c), Enumerable.Range(0, 5).Select(c.GetSavingThrow).ToArray());
    }

    [Fact]
    public void Labels_FollowAnalysis()
    {
        Assert.Equal(["Poison/paralysis/death", "Stoning", "Unused", "Breath/gas", "Spells/traps"], GameNames.SavingThrows);
        Assert.Equal(5, GameNames.SavingThrowDetails.Length);
    }
}
