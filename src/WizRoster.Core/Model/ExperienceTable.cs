namespace WizRoster.Core.Model;

/// <summary>
/// The experience needed for each level, per class (zone 7 of SCENARIO.DATA).
/// 8 classes × 13 TWIZLONGs (6 bytes). For each class
/// <list type="bullet">
/// <item>[0]: the experience added for each level from level 14 on</item>
/// <item>[1]–[12]: the experience needed to reach levels 2–13 (in total)</item>
/// </list>
/// </summary>
public sealed class ExperienceTable
{
    public const int ClassCount = 8;
    public const int EntriesPerClass = 13;
    public const int ByteLength = ClassCount * EntriesPerClass * 6;

    private readonly long[,] _table;

    private ExperienceTable(long[,] table) => _table = table;

    /// <summary>Returns the table only when it reads correctly (the values must increase).</summary>
    public static ExperienceTable? TryParse(ReadOnlySpan<byte> data)
    {
        if (data.Length < ByteLength)
            return null;
        var t = new long[ClassCount, EntriesPerClass];
        for (int c = 0; c < ClassCount; c++)
        {
            for (int i = 0; i < EntriesPerClass; i++)
            {
                int off = (c * EntriesPerClass + i) * 6;
                // Each word should be 0–9999
                if (WizBytes.U16(data, off) > 9999 || WizBytes.U16(data, off + 2) > 9999 || WizBytes.U16(data, off + 4) > 9999)
                    return null;
                t[c, i] = WizBytes.WizLong(data, off);
            }
            if (t[c, 0] <= 0 || t[c, 1] <= 0)
                return null;
            for (int i = 2; i < EntriesPerClass; i++)
            {
                if (t[c, i] <= t[c, i - 1])
                    return null;
            }
        }
        return new ExperienceTable(t);
    }

    public static bool IsValidClass(int classIndex) => classIndex is >= 0 and < ClassCount;

    /// <summary>The experience needed to reach level <paramref name="level"/> (0 for level 1 or lower). At most the largest TWIZLONG.</summary>
    public long RequiredExperience(int classIndex, int level)
    {
        CheckClass(classIndex);
        if (level <= 1)
            return 0;
        if (level <= EntriesPerClass)
            return _table[classIndex, level - 1];
        long extra = (long)(level - EntriesPerClass) * _table[classIndex, 0];
        return Math.Min(WizBytes.WizLongMax, _table[classIndex, EntriesPerClass - 1] + extra);
    }

    /// <summary>The highest level that experience <paramref name="experience"/> reaches.</summary>
    public int LevelFor(int classIndex, long experience)
    {
        CheckClass(classIndex);
        long top = _table[classIndex, EntriesPerClass - 1];
        if (experience >= top)
            return (int)Math.Min(int.MaxValue, EntriesPerClass + (experience - top) / _table[classIndex, 0]);
        int level = 1;
        for (int l = 2; l <= EntriesPerClass && experience >= _table[classIndex, l - 1]; l++)
            level = l;
        return level;
    }

    /// <summary>A description for the screen, for example "Experience is worth Lv 12 / 127,660 more to Lv 13".</summary>
    public string Describe(int classIndex, int level, long experience)
    {
        int byExp = LevelFor(classIndex, experience);
        long next = RequiredExperience(classIndex, level + 1);
        return experience >= next
            ? L.F("Experience is worth Lv {0} (the level should go up at the inn)", byExp)
            : L.F("Experience is worth Lv {0} / {2:N0} more to Lv {1}", byExp, level + 1, next - experience);
    }

    private static void CheckClass(int classIndex)
    {
        if (!IsValidClass(classIndex))
            throw new ArgumentOutOfRangeException(nameof(classIndex));
    }
}
