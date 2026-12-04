namespace WizRoster.Core.Model;

/// <summary>Fields shown as raw numbers in the "Other" section. The names are the variable names in the Wizardry source, with their meaning.</summary>
public sealed record RawField(int Offset, string Name, string EnglishDescription, bool Signed)
{
    /// <summary>The description in the UI language.</summary>
    public string Description => L.T(EnglishDescription);
}

public static class RawFields
{
    public static readonly IReadOnlyList<RawField> Extra =
    [
        new(174, "HPCALCMD", "Hit bonus (calculated from class, level, strength and equipment)", true),
        new(178, "HEALPTS", "HP regained per step in the maze (changed by the poison amount). The highest of the possessions", true),
        new(180, "CRITHITM", "Critical hit (decapitation). On if not 0. From ninja and the equipped weapon", false),
        new(182, "SWINGCNT", "Number of swings (1–10). From class, level and equipment", true),
        new(184, "HPDAMRC.1", "Number of damage dice (2 bare-handed; the weapon's value with a weapon)", true),
        new(186, "HPDAMRC.2", "Sides of the damage dice (2 bare-handed, 4 for a ninja; the weapon's value with a weapon)", true),
        new(188, "HPDAMRC.3", "Damage bonus (the weapon's value + the strength bonus)", true),
        new(190, "WEPVSTY2.0", "Protection (enemy classes) bits. OR of the possessions", false),
        new(192, "WEPVSTY2.1", "Battle copy of the protection bits (from +190 at the start of a battle)", false),
        new(194, "WEPVSTY3.0", "Resistance bits. OR of the possessions", false),
        new(196, "WEPVSTY3.1", "Battle copy of the resistance bits (from +194 at the start of a battle)", false),
        new(198, "WEPVSTYP", "Purposed against (enemy classes) bits. The equipped weapon's value", false),
        new(Character.OffPoison, "POISNAMT / LOSTXYL.X", "Poison amount (0 = none). When left in the maze, position X (−1 = missing)", true),
        new(Character.OffLeftMazeY, "LOSTXYL.Y", "Position Y when left in the maze", true),
        new(Character.OffLeftMazeLevel, "LOSTXYL.LEVEL", "Level when left in the maze (not 0 means left behind; −1 = missing)", true),
        new(Character.OffAwards, "AWARDS", "Award bits (marks for finishing and such; shown as symbols on the status screen)", false),
    ];
}
