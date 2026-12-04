namespace WizRoster.Core.Model;

/// <summary>
/// The ranges of values that can be entered. The input fields, JSON import and the out-of-range warnings use the same values.
/// A p-System Pascal INTEGER is signed 16 bits, so 32,768 and above look negative to the game.
/// </summary>
public static class ValueRanges
{
    public const int IntegerMax = short.MaxValue;   // 32,767
    public const int IntegerMin = short.MinValue;   // −32,768
    public const int Packed5Max = 31;
    public const int SpellPointsMax = 9;
    public const int NameMaxLength = 15;

    /// <summary>The fields with 0–32,767 (position and name). Used for the out-of-range warnings.</summary>
    public static IReadOnlyList<(int Offset, string Name)> NonNegativeIntegers =>
    [
        (Character.OffAge, L.T("Age")),
        (Character.OffMaxLevel, L.T("Max level")),
        (Character.OffLevel, L.T("Level")),
        (Character.OffHp, "HP"),
        (Character.OffHpMax, L.T("Max HP")),
    ];

    /// <summary>The TWIZLONG fields (position and name). The format is wrong unless each word is 0–9,999.</summary>
    public static IReadOnlyList<(int Offset, string Name)> WizLongs =>
    [
        (Character.OffGold, L.T("Gold")),
        (Character.OffExp, L.T("Experience")),
    ];

    /// <summary>Whether the 3 words of a TWIZLONG are in the right format.</summary>
    public static bool IsValidWizLong(ReadOnlySpan<byte> b, int offset) =>
        WizBytes.U16(b, offset) <= 9999 && WizBytes.U16(b, offset + 2) <= 9999 && WizBytes.U16(b, offset + 4) <= 9999;

    /// <summary>Characters allowed in names and passwords (as on the screen, ASCII from space to ~).</summary>
    public static bool IsValidNameText(string text) =>
        text.Length <= NameMaxLength && text.All(ch => ch is >= ' ' and <= '~');
}
