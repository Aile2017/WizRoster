namespace WizRoster.Core.Model;

/// <summary>
/// One row of a reward table (REWDCALC, 9 words). With PERCENT% chance it gives gold or one item.
/// <list type="bullet">
/// <item>Gold: (A d B + C) × D × (E d F + G). In some fights it is doubled again (the condition has not been checked).</item>
/// <item>Item: A (MININDX) + B (MFACTOR) × number of upgrades + random mod D (RANGE).
/// Upgrades go on, up to C (MAXTIMES) times, while 1d100 is E (PERCBIGR) or less.</item>
/// </list>
/// docs/analysis/09-encounters-and-rewards.md。
/// </summary>
public sealed record RewardEntry(int Percent, bool IsItem, int A, int B, int C, int D, int E, int F, int G)
{
    public const int Words = 9;

    public static RewardEntry Read(ReadOnlySpan<byte> b, int offset) => new(
        WizBytes.S16(b, offset), WizBytes.S16(b, offset + 2) != 0,
        WizBytes.S16(b, offset + 4), WizBytes.S16(b, offset + 6), WizBytes.S16(b, offset + 8),
        WizBytes.S16(b, offset + 10), WizBytes.S16(b, offset + 12), WizBytes.S16(b, offset + 14),
        WizBytes.S16(b, offset + 16));

    /// <summary>Writes only the fields that differ from current at this row's position b[offset..]. Writes everything if current is null (a new row).</summary>
    public void WriteChangesTo(Span<byte> b, int offset, RewardEntry? current)
    {
        void Word(Span<byte> r, int index, int value, int? old)
        {
            if (value != old)
                WizBytes.SetU16(r, offset + index * 2, value);
        }
        Word(b, 0, Percent, current?.Percent);
        if (IsItem != current?.IsItem)
            WizBytes.SetU16(b, offset + 2, IsItem ? 1 : 0);
        Word(b, 2, A, current?.A);
        Word(b, 3, B, current?.B);
        Word(b, 4, C, current?.C);
        Word(b, 5, D, current?.D);
        Word(b, 6, E, current?.E);
        Word(b, 7, F, current?.F);
        Word(b, 8, G, current?.G);
    }

    /// <summary>The first values of an added row (1 gold).</summary>
    public static RewardEntry Default { get; } = new(0, false, 1, 1, 0, 1, 1, 1, 0);

    /// <summary>The smallest and largest gold.</summary>
    public (long Min, long Max) GoldRange()
    {
        static (long, long) Roll(int count, int sides, int bonus) =>
            sides > 0 && count > 0 ? (count + bonus, (long)count * sides + bonus) : (bonus, bonus);
        var (a0, a1) = Roll(A, B, C);
        var (b0, b1) = Roll(E, F, G);
        return (a0 * D * b0, a1 * D * b1);
    }

    /// <summary>
    /// The item numbers and their chances (when this row is chosen).
    /// oldFormula is the calculation of the Apple II #1 game program (the numbers are off by 2 and the upgrade check is 2 lower).
    /// </summary>
    public IReadOnlyList<(int Item, double Chance)> ItemChances(int itemCount, bool oldFormula = false)
    {
        var result = new SortedDictionary<int, double>();
        int range = Math.Max(D, 1);
        int maxTimes = Math.Max(C, 0);
        double p = oldFormula ? Math.Clamp((E - 2) / 100.0, 0, 1) : Math.Clamp(E / 100.0, 0, 1);
        for (int t = 0; t <= maxTimes; t++)
        {
            double pt = t < maxTimes ? Math.Pow(p, t) * (1 - p) : Math.Pow(p, t);
            if (pt <= 0)
                continue;
            for (int r = 0; r < range; r++)
            {
                int item = A + B * t + r + (oldFormula ? 2 : 0);
                if (!oldFormula && itemCount > 0 && item >= itemCount)
                    item = itemCount - 1;
                result[item] = result.GetValueOrDefault(item) + pt / range;
            }
        }
        return result.Select(kv => (kv.Key, kv.Value)).ToList();
    }
}

/// <summary>
/// A reward table (TREWARD, 168 bytes): chest or not (BCHEST), trap bits (BTRAPTYP), number of rows (REWRDCNT), 9 rows.
/// </summary>
public sealed record RewardDef
{
    public const int RecordSize = 168;
    public const int MaxEntries = 9;

    public required int Index { get; init; }
    public required bool HasChest { get; init; }
    /// <summary>Trap bits (bit n = <see cref="GameNames.ChestTraps"/>[n]).</summary>
    public required int TrapBits { get; init; }
    public required IReadOnlyList<RewardEntry> Entries { get; init; }

    /// <summary>Writes into record only the bytes of the fields that differ from current.</summary>
    public void WriteChangesTo(Span<byte> record, RewardDef current)
    {
        if (Entries.Count > MaxEntries)
            throw new ArgumentException(L.F("A reward table has up to {0} rows.", MaxEntries));
        if (HasChest != current.HasChest)
            WizBytes.SetU16(record, 0, HasChest ? 1 : 0);
        if (TrapBits != current.TrapBits)
            WizBytes.SetU16(record, 2, TrapBits);
        if (Entries.Count != current.Entries.Count)
            WizBytes.SetU16(record, 4, Entries.Count);
        for (int i = 0; i < Entries.Count; i++)
            Entries[i].WriteChangesTo(record, 6 + i * RewardEntry.Words * 2, i < current.Entries.Count ? current.Entries[i] : null);
    }

    public static RewardDef Parse(int index, ReadOnlySpan<byte> r)
    {
        int count = Math.Clamp((int)WizBytes.S16(r, 4), 0, MaxEntries);
        var entries = new RewardEntry[count];
        for (int i = 0; i < count; i++)
            entries[i] = RewardEntry.Read(r, 6 + i * RewardEntry.Words * 2);
        return new RewardDef
        {
            Index = index,
            HasChest = WizBytes.S16(r, 0) != 0,
            TrapBits = WizBytes.U16(r, 2),
            Entries = entries,
        };
    }
}
