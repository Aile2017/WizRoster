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

/// <summary>壁(TWALL)。2 ビット。</summary>
public enum Wall { Open = 0, Wall = 1, Door = 2, HiddenDoor = 3 }

/// <summary>向き。ゲーム内の向きの番号と同じ(0 北、1 東、2 南、3 西)。</summary>
public enum Direction { North = 0, East = 1, South = 2, West = 3 }

/// <summary>
/// 迷宮の 1 階(TMAZE。894 バイト)。
/// <list type="bullet">
/// <item>+0 西、+120 南、+240 東、+360 北の壁(各 20 列 × 3 ワード、1 マス 2 ビット)。添字は [東西 x][南北 y]</item>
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

    public const int Size = 20;
    private const int FightsOffset = 480;

    /// <summary>マスの種類(TSQUARE)。</summary>
    public const int SquareStairs = 1, SquarePit = 2, SquareChute = 3, SquareSpinner = 4, SquareDark = 5, SquareTransfer = 6,
        SquareOuchy = 7, SquareButtons = 8, SquareRock = 9, SquareFizzle = 10;

    private byte[] _raw = [];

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
        return new MazeLevel { Level = level, Ranges = ranges, FixedEncounters = fixedEncounters, _raw = r[..RecordSize].ToArray() };
    }

    /// <summary>マス (x, y) の dir 側の壁。x は東向き、y は北向き(0〜19)。</summary>
    public Wall WallAt(int x, int y, Direction dir)
    {
        int base_ = dir switch { Direction.West => 0, Direction.South => 120, Direction.East => 240, _ => 360 };
        int word = WizBytes.U16(_raw, base_ + x * 6 + y / 8 * 2);
        return (Wall)(word >> (y % 8 * 2) & 3);
    }

    /// <summary>玄室のマスか(FIGHTS。20 列 × 2 ワード、1 ビット)。</summary>
    public bool IsRoom(int x, int y) => (WizBytes.U16(_raw, FightsOffset + x * 4 + y / 16 * 2) >> (y % 16) & 1) != 0;

    /// <summary>マスの特殊の番号(SQREXTRA。20 列 × 5 ワード、4 ビット)。0 = なし。</summary>
    public int SpecialAt(int x, int y) => WizBytes.U16(_raw, SquareExtraOffset + x * 10 + y / 4 * 2) >> (y % 4 * 4) & 15;

    /// <summary>特殊 k の種類(SQRETYPE)。</summary>
    public int SquareType(int k) => WizBytes.U16(_raw, SquareTypeOffset + k / 4 * 2) >> (k % 4 * 4) & 15;

    public int Aux0(int k) => WizBytes.S16(_raw, Aux0Offset + k * 2);
    public int Aux1(int k) => WizBytes.S16(_raw, Aux1Offset + k * 2);
    public int Aux2(int k) => WizBytes.S16(_raw, Aux2Offset + k * 2);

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
