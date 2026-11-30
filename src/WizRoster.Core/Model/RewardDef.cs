namespace WizRoster.Core.Model;

/// <summary>
/// 宝の表の 1 行(REWDCALC。9 ワード)。PERCENT% の確率で、ゴールドかアイテムを 1 つ出す。
/// <list type="bullet">
/// <item>ゴールド: (A d B + C) × D × (E d F + G)。戦闘の状況によっては、さらに 2 倍になる(条件は確かめていない)。</item>
/// <item>アイテム: A(MININDX) + B(MFACTOR) × 格上げの回数 + 乱数 mod D(RANGE)。
/// 格上げは、1d100 が E(PERCBIGR) 以下のあいだ、C(MAXTIMES)回まで続く。</item>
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

    /// <summary>ゴールドの最小・最大。</summary>
    public (long Min, long Max) GoldRange()
    {
        static (long, long) Roll(int count, int sides, int bonus) =>
            sides > 0 && count > 0 ? (count + bonus, (long)count * sides + bonus) : (bonus, bonus);
        var (a0, a1) = Roll(A, B, C);
        var (b0, b1) = Roll(E, F, G);
        return (a0 * D * b0, a1 * D * b1);
    }

    /// <summary>
    /// 出るアイテムの番号と確率(この行が選ばれたときの)。
    /// oldFormula は Apple II 版 #1 のゲーム本体の計算(番号が 2 ずれ、格上げの判定も 2 低い)。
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
/// 宝の表(TREWARD。168 バイト): 宝箱か(BCHEST)、罠のビット(BTRAPTYP)、行の数(REWRDCNT)、行 9 つ。
/// </summary>
public sealed class RewardDef
{
    public const int RecordSize = 168;
    public const int MaxEntries = 9;

    public required int Index { get; init; }
    public required bool HasChest { get; init; }
    /// <summary>罠のビット(ビット n = <see cref="GameNames.ChestTraps"/>[n])。</summary>
    public required int TrapBits { get; init; }
    public required IReadOnlyList<RewardEntry> Entries { get; init; }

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
