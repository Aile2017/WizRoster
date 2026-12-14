using WizRoster.Core;

namespace WizRoster.Tests;

/// <summary>
/// Checks platform and scenario identification on local real images (reading only).
/// </summary>
public class GameInfoTests
{
    private const string Pc98 = @"NEC PC-9801\";
    private const string Dos = @"PC\WIZDOS\";
    private const string Apple = @"Apple II\";
    private const string Pc88 = @"NEC PC-8801\";
    private const string Msx = @"MSX\";
    private const string Pc = @"PC\";

    private const string Msx1 = Msx + @"MSX_Wizardry I - Proving Grounds of the Mad Overlord";
    private const string Msx2 = Msx + @"MSX_Wizardry II - Knight of Diamonds";
    private const string Msx3 = Msx + @"MSX_Wizardry III - Legacy of Llylgamyn";

    [MediaTheory]
    [MediaInlineData(Pc98 + "PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi", "PC-98", 1)]
    [MediaInlineData(Pc98 + "PC98_Wizardry II - Knight of Diamonds.fdi", "PC-98", 2)]
    [MediaInlineData(Pc98 + "PC98_Wizardry III - Legacy of Llylgamyn.fdi", "PC-98", 3)]
    [MediaInlineData(Dos + "SAVE1.DSK", "PC-DOS", 1)]
    [MediaInlineData(Dos + "SAVE2.DSK", "PC-DOS", 2)]
    [MediaInlineData(Dos + "SAVE3.DSK", "PC-DOS", 3)]
    [MediaInlineData(Dos + "WIZ1.DSK", "PC-DOS", 1)]
    [MediaInlineData(Dos + "WIZ2.DSK", "PC-DOS", 2)]
    [MediaInlineData(Dos + "WIZ3.DSK", "PC-DOS", 3)]
    [MediaInlineData(Apple + "APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk", "Apple II", 1)]
    [MediaInlineData(Apple + "APL2_Wizardry II - Knight of Diamonds (User Disk).dsk", "Apple II", 2)]
    [MediaInlineData(Apple + "APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk", "Apple II", 3)]
    [MediaInlineData(Pc88 + "PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88", "PC-8801", 1)]
    [MediaInlineData(Pc88 + "PC88_Wizardry II - Knight of Diamonds.d88", "PC-8801", 2)]
    [MediaInlineData(Pc88 + "PC88_Wizardry III - Legacy of Llylgamyn.d88", "PC-8801", 3)]
    [MediaInlineData(Msx1 + ".dsk", "MSX2", 1)]
    [MediaInlineData(Msx2 + ".dsk", "MSX2", 2)]
    [MediaInlineData(Msx3 + ".dsk", "MSX2", 3)]
    [MediaInlineData(Pc + "PC_Wizardry I - Proving Grounds of the Mad Overlord.img", "PC-DOS", 1)]
    [MediaInlineData(Pc + "PC_Wizardry II - Knight of Diamonds.img", "PC-DOS", 2)]
    [MediaInlineData(Pc + "PC_Wizardry III - Legacy of Llylgamyn.img", "PC-DOS", 3)]
    public void Identify_RealImages(string path, string platform, int scenario)
    {
        TestMedia.RequireFile(path);
        var game = RosterDocument.Open(path).Game;
        Assert.Equal(platform, game.Platform);
        Assert.Equal(scenario, game.Scenario);
    }
}
