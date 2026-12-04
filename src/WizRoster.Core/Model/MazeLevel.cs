namespace WizRoster.Core.Model;

/// <summary>
/// How the wandering monsters of one maze level are chosen (one set of ENMYCALC).
/// Number = MINENEMY + random mod RANGE0N + MULTWORS × n. n goes up, to at most WORSE01, while random mod 100 is below PERCWORS.
/// </summary>
public sealed record EncounterRange(int MinEnemy, int MultWorse, int Worse01, int Range0N, int PercWorse);

/// <summary>
/// A fight on a fixed square. Number = MonsterBase + random mod Range. Count is the number left (negative means unlimited).
/// Search is the "search" (AUX2 = 4) of square type SCNMSG that brings monster AUX0 when AUX0 > 0 (any number of times).
/// The others are square type ENCOUNTE (AUX2 = number, AUX1 = range, AUX0 = number left).
/// </summary>
public sealed record FixedEncounter(int MonsterBase, int Range, int Count, bool Search = false);

/// <summary>A wall (TWALL). 2 bits.</summary>
public enum Wall { Open = 0, Wall = 1, Door = 2, HiddenDoor = 3 }

/// <summary>Direction. The same numbers as in the game (0 north, 1 east, 2 south, 3 west).</summary>
public enum Direction { North = 0, East = 1, South = 2, West = 3 }

/// <summary>
/// One maze level (TMAZE, 894 bytes).
/// <list type="bullet">
/// <item>+0 west, +120 south, +240 east, +360 north walls (20 columns × 3 words each, 2 bits per square). Index [east-west x][north-south y]</item>
/// <item>+480 FIGHTS: room squares (20×20 bits)</item>
/// <item>+560 SQREXTRA: the special number of each square (20×20, 4 bits)</item>
/// <item>+760 SQRETYPE: the type of each special (16 of them, 4 bits). 11 = SCNMSG, 12 = ENCOUNTE</item>
/// <item>+768 AUX0, +800 AUX1, +832 AUX2: the values of each special (16 words each)</item>
/// <item>+864 ENMYCALC: 3 encounter ranges (5 words each)</item>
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

    /// <summary>The chance that encounter range 1–3 is chosen (moves to the next each time random mod 4 = 2).</summary>
    public static readonly double[] RangeChances = [0.75, 0.1875, 0.0625];

    public const int Size = 20;
    private const int FightsOffset = 480;

    /// <summary>The square type (TSQUARE).</summary>
    public const int SquareStairs = 1, SquarePit = 2, SquareChute = 3, SquareSpinner = 4, SquareDark = 5, SquareTransfer = 6,
        SquareOuchy = 7, SquareButtons = 8, SquareRock = 9, SquareFizzle = 10;

    private byte[] _raw = [];

    /// <summary>The level (from 1).</summary>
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

        // Special numbers placed on some square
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

    /// <summary>The wall on the dir side of square (x, y). x goes east and y goes north (0–19).</summary>
    public Wall WallAt(int x, int y, Direction dir)
    {
        int base_ = dir switch { Direction.West => 0, Direction.South => 120, Direction.East => 240, _ => 360 };
        int word = WizBytes.U16(_raw, base_ + x * 6 + y / 8 * 2);
        return (Wall)(word >> (y % 8 * 2) & 3);
    }

    /// <summary>Whether it is a room square (FIGHTS; 20 columns × 2 words, 1 bit).</summary>
    public bool IsRoom(int x, int y) => (WizBytes.U16(_raw, FightsOffset + x * 4 + y / 16 * 2) >> (y % 16) & 1) != 0;

    /// <summary>The special number of the square (SQREXTRA; 20 columns × 5 words, 4 bits). 0 = none.</summary>
    public int SpecialAt(int x, int y) => WizBytes.U16(_raw, SquareExtraOffset + x * 10 + y / 4 * 2) >> (y % 4 * 4) & 15;

    /// <summary>The type of special k (SQRETYPE).</summary>
    public int SquareType(int k) => WizBytes.U16(_raw, SquareTypeOffset + k / 4 * 2) >> (k % 4 * 4) & 15;

    public int Aux0(int k) => WizBytes.S16(_raw, Aux0Offset + k * 2);
    public int Aux1(int k) => WizBytes.S16(_raw, Aux1Offset + k * 2);
    public int Aux2(int k) => WizBytes.S16(_raw, Aux2Offset + k * 2);

    /// <summary>The chance that the first monster of a wandering encounter on this level is monster.</summary>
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

    /// <summary>The fights on fixed squares in which monster appears.</summary>
    public IEnumerable<FixedEncounter> FixedFor(int monster) =>
        FixedEncounters.Where(f => monster >= f.MonsterBase && monster < f.MonsterBase + Math.Max(f.Range, 1));
}
