namespace WizRoster.Core.Model;

/// <summary>
/// 迷宮の 1 階でうろつくモンスターの選び方(ENMYCALC の 1 組)。
/// 番号 = MINENEMY + 乱数 mod RANGE0N + MULTWORS × n。n は、乱数 mod 100 が PERCWORS 未満のあいだ、WORSE01 まで増える。
/// </summary>
public sealed record EncounterRange(int MinEnemy, int MultWorse, int Worse01, int Range0N, int PercWorse);

/// <summary>
/// 決まったマスの戦闘。番号 = MonsterBase + 乱数 mod Range。Count は残りの回数(負なら無制限)。
/// Search は、マスの種類 SCNMSG の「調べる」(AUX2 = 4)で、AUX0 > 0 のときに AUX0 番が出るもの(何度でも)。
/// それ以外はマスの種類 ENCOUNTE(AUX2 = 番号、AUX1 = 範囲、AUX0 = 残りの回数)。
/// </summary>
public sealed record FixedEncounter(int MonsterBase, int Range, int Count, bool Search = false);

/// <summary>
/// 迷宮の 1 階(TMAZE。894 バイト)のうち、モンスターの出現に関わるところ。
/// <list type="bullet">
/// <item>+480 FIGHTS: 玄室のマス(20×20 ビット)</item>
/// <item>+560 SQREXTRA: マスごとの特殊の番号(20×20、4 ビット)</item>
/// <item>+760 SQRETYPE: 特殊の種類(16 個、4 ビット)。11 = SCNMSG、12 = ENCOUNTE</item>
/// <item>+768 AUX0、+800 AUX1、+832 AUX2: 特殊ごとの値(各 16 ワード)</item>
/// <item>+864 ENMYCALC: 出現の範囲 3 組(各 5 ワード)</item>
/// </list>
/// docs/analysis/09-encounters-and-rewards.md。
/// </summary>
public sealed class MazeLevel
{
    public const int RecordSize = 894;
    private const int SquareExtraOffset = 560;
    private const int SquareTypeOffset = 760;
    private const int Aux0Offset = 768;
    private const int Aux1Offset = 800;
    private const int Aux2Offset = 832;
    private const int EncounterOffset = 864;
    private const int SquareTypeMessage = 11;
    private const int SquareTypeEncounter = 12;
    private const int MessageSearch = 4;

    /// <summary>出現の範囲 1〜3 が選ばれる確率(乱数 mod 4 = 2 のたびに次へ)。</summary>
    public static readonly double[] RangeChances = [0.75, 0.1875, 0.0625];

    /// <summary>階(1 から)。</summary>
    public required int Level { get; init; }
    public required IReadOnlyList<EncounterRange> Ranges { get; init; }
    public required IReadOnlyList<FixedEncounter> FixedEncounters { get; init; }

    public static MazeLevel Parse(int level, ReadOnlySpan<byte> r)
    {
        var ranges = new EncounterRange[3];
        for (int i = 0; i < 3; i++)
        {
            int o = EncounterOffset + i * 10;
            ranges[i] = new EncounterRange(WizBytes.S16(r, o), WizBytes.S16(r, o + 2), WizBytes.S16(r, o + 4),
                WizBytes.S16(r, o + 6), WizBytes.S16(r, o + 8));
        }

        // どこかのマスに置かれている特殊の番号
        var used = new HashSet<int>();
        for (int i = SquareExtraOffset; i < SquareTypeOffset; i++)
        {
            used.Add(r[i] & 15);
            used.Add(r[i] >> 4);
        }
        var fixedEncounters = new List<FixedEncounter>();
        for (int k = 1; k < 16; k++)
        {
            int type = WizBytes.U16(r, SquareTypeOffset + k / 4 * 2) >> (k % 4 * 4) & 15;
            int count = WizBytes.S16(r, Aux0Offset + k * 2);
            if (!used.Contains(k))
                continue;
            int aux1 = WizBytes.S16(r, Aux1Offset + k * 2), aux2 = WizBytes.S16(r, Aux2Offset + k * 2);
            if (type == SquareTypeEncounter && count != 0)
                fixedEncounters.Add(new FixedEncounter(aux2, aux1, count));
            else if (type == SquareTypeMessage && aux2 == MessageSearch && count > 0)
                fixedEncounters.Add(new FixedEncounter(count, 1, -1, Search: true));
        }
        return new MazeLevel { Level = level, Ranges = ranges, FixedEncounters = fixedEncounters };
    }

    /// <summary>この階をうろついて出会ったとき、先頭のモンスターが monster である確率。</summary>
    public double WanderingChance(int monster)
    {
        double total = 0;
        for (int c = 0; c < Ranges.Count; c++)
        {
            var e = Ranges[c];
            if (e.Range0N <= 0)
                continue;
            int maxTimes = Math.Max(e.Worse01, 0);
            double p = Math.Clamp(e.PercWorse / 100.0, 0, 1);
            for (int t = 0; t <= maxTimes; t++)
            {
                double pt = t < maxTimes ? Math.Pow(p, t) * (1 - p) : Math.Pow(p, t);
                int low = e.MinEnemy + e.MultWorse * t;
                if (pt > 0 && monster >= low && monster < low + e.Range0N)
                    total += RangeChances[c] * pt / e.Range0N;
            }
        }
        return total;
    }

    /// <summary>決まったマスの戦闘で monster が出るもの。</summary>
    public IEnumerable<FixedEncounter> FixedFor(int monster) =>
        FixedEncounters.Where(f => monster >= f.MonsterBase && monster < f.MonsterBase + Math.Max(f.Range, 1));
}
