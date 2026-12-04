namespace WizRoster.Core.Model;

/// <summary>
/// The spell points that the game recalculates in the castle (level-up, etc.). Confirmed in CASTLE p18–p24 of Apple II #1
/// (docs/analysis/06-game-program.md 3.3)。
/// Points of each level = the larger of the number of known spells of that level and level − start − (spell level − 1) × step. At most 9.
/// </summary>
public static class SpellPoints
{
    public const int Max = 9;

    /// <summary>(start, step) per class (0–7) and school. Null for classes that get no points from their level in that school.</summary>
    public static (int Base, int Step)? Progression(int charClass, SpellSchool school) => (charClass, school) switch
    {
        (1, SpellSchool.Mage) => (0, 2),    // mage
        (2, SpellSchool.Priest) => (0, 2),  // priest
        (4, SpellSchool.Mage) => (0, 4),    // bishop
        (4, SpellSchool.Priest) => (3, 4),
        (5, SpellSchool.Mage) => (3, 3),    // samurai
        (6, SpellSchool.Priest) => (3, 2),  // lord
        _ => null,
    };

    /// <summary>
    /// Computes the points of spell levels 1–7 (index 0–6) the same way as the game.
    /// <paramref name="spells"/> are the spells of that school (used to count the known spells of each level).
    /// </summary>
    public static int[] Compute(Character c, SpellSchool school, IEnumerable<SpellDef> spells)
    {
        var points = new int[7];
        foreach (var s in spells)
        {
            if (s.School == school && s.Level is >= 1 and <= 7 && c.KnowsSpell(s.Bit))
                points[s.Level - 1]++;
        }

        if (Progression(c.Class, school) is var (b, step))
        {
            int n = c.Level - b;
            for (int lv = 0; lv < 7 && n > 0; lv++, n -= step)
            {
                if (n > points[lv])
                    points[lv] = n;
            }
        }

        for (int lv = 0; lv < 7; lv++)
            points[lv] = Math.Min(points[lv], Max);
        return points;
    }
}
