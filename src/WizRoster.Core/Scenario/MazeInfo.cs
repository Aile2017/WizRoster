using WizRoster.Core.Model;

namespace WizRoster.Core.Scenario;

/// <summary>Descriptions of maze squares (docs/analysis/10-maze.md).</summary>
public static class MazeInfo
{
    // The letter drawn on the map for each kind of square: English, Japanese.
    private static readonly Dictionary<int, (string En, string Ja)> Symbols = new()
    {
        [MazeLevel.SquareStairs] = ("S", "階"), // l10n-ok
        [MazeLevel.SquarePit] = ("P", "穴"), // l10n-ok
        [MazeLevel.SquareChute] = ("C", "落"), // l10n-ok
        [MazeLevel.SquareSpinner] = ("R", "回"), // l10n-ok
        [MazeLevel.SquareDark] = ("D", "暗"), // l10n-ok
        [MazeLevel.SquareTransfer] = ("T", "移"), // l10n-ok
        [MazeLevel.SquareOuchy] = ("O", "痛"), // l10n-ok
        [MazeLevel.SquareButtons] = ("E", "昇"), // l10n-ok
        [MazeLevel.SquareRock] = ("X", "岩"), // l10n-ok
        [MazeLevel.SquareFizzle] = ("F", "魔"), // l10n-ok
        [11] = ("M", "文"), // l10n-ok
        [12] = ("B", "戦"), // l10n-ok
    };

    /// <summary>The one letter written on the map.</summary>
    public static string Symbol(MazeLevel level, int k) =>
        Symbols.TryGetValue(level.SquareType(k), out var s) ? (L.IsJapanese ? s.Ja : s.En) : "";

    /// <summary>A description of special k (one line).</summary>
    public static string SpecialText(ScenarioFile s, MazeLevel level, int k)
    {
        int a0 = level.Aux0(k), a1 = level.Aux1(k), a2 = level.Aux2(k);
        string Place(int lv, int x, int y) => lv == level.Level ? L.F("({0}, {1}) on this level", x, y) : L.F("({1}, {2}) on level {0}", lv, x, y);
        switch (level.SquareType(k))
        {
            case MazeLevel.SquareStairs:
                if (a0 == 0)
                    return L.T("Stairs up to the castle");
                return a0 < level.Level ? L.F("Stairs up: {0}", Place(a0, a2, a1)) : L.F("Stairs down: {0}", Place(a0, a2, a1));
            case MazeLevel.SquarePit:
                return L.F("Pit: {0} damage unless avoided by agility", Damage(a2, a1, a0));
            case MazeLevel.SquareChute:
                return L.F("Chute: falls to {0}", Place(a0, a2, a1));
            case MazeLevel.SquareSpinner:
                return L.T("Spinner (turns the party)");
            case MazeLevel.SquareDark:
                return L.T("Darkness");
            case MazeLevel.SquareTransfer:
                return L.F("Teleport: {0}", Place(a0, a2, a1));
            case MazeLevel.SquareOuchy:
                return L.F("OUCH!: {0} damage unless avoided by agility", Damage(a2, a1, a0));
            case MazeLevel.SquareButtons:
                return L.F("Elevator: levels {0}–{1}", a2, a1) + (a0 > 0 ? L.T(" (random arrival square)") : "");
            case MazeLevel.SquareRock:
                return L.T("Rock (entering it by teleport and such kills)");
            case MazeLevel.SquareFizzle:
                return L.T("Spells do not work");
            case 11:
                return L.F("Message {0}", a1) + MessageAction(s, a2, a0);
            case 12:
                string range = a1 > 1 ? L.F(" to {0}, one of them", Monster(s, a2 + a1 - 1)) : "";
                string count = a0 < 0 ? L.T("any number of times") : a0 == 0 ? L.T("no more") : L.F("{0} more times", a0);
                return L.F("Fixed battle: {0}{1} ({2})", Monster(s, a2), range, count);
            default:
                return L.F("Type {0} (AUX {1}, {2}, {3})", level.SquareType(k), a0, a1, a2);
        }
    }

    /// <summary>The lines of the text if special k is a message (SCNMSG).</summary>
    public static IReadOnlyList<string> MessageLines(MazeLevel level, int k, MazeMessages? messages, string language = MazeMessages.English) =>
        messages != null && k != 0 && level.SquareType(k) == 11 ? messages.Get(level.Aux1(k), language) : [];

    /// <summary>A description of square (x, y). Only the first line of a message.</summary>
    public static string SquareText(ScenarioFile s, MazeLevel level, int x, int y, MazeMessages? messages = null,
        string language = MazeMessages.English)
    {
        var parts = new List<string> { $"({x}, {y})" };
        if (level.IsRoom(x, y))
            parts.Add(L.T("Room"));
        int k = level.SpecialAt(x, y);
        if (k != 0)
            parts.Add(SpecialText(s, level, k));
        var lines = MessageLines(level, k, messages, language).Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count > 0)
            parts.Add(L.F("\"{0}\"", lines[0].Trim() + (lines.Count > 1 ? " …" : "")));
        return string.Join("  ", parts);
    }

    /// <summary>The special squares of this level (for each special number, the squares it is placed on).</summary>
    public static string LevelText(ScenarioFile s, MazeLevel level, MazeMessages? messages = null,
        string language = MazeMessages.English)
    {
        var lines = new List<string>();
        for (int k = 1; k < 16; k++)
        {
            var squares = new List<string>();
            for (int x = 0; x < MazeLevel.Size; x++)
            {
                for (int y = 0; y < MazeLevel.Size; y++)
                {
                    if (level.SpecialAt(x, y) == k)
                        squares.Add($"({x}, {y})");
                }
            }
            if (squares.Count == 0)
                continue;
            string where = squares.Count <= 6 ? string.Join(" ", squares) : L.F("{0} squares", squares.Count);
            lines.Add($"{Symbol(level, k),-1} {SpecialText(s, level, k)}\r\n      {where}");
            foreach (string line in MessageLines(level, k, messages, language))
                lines.Add("      | " + line);
        }
        return string.Join("\r\n", lines);
    }

    private static string Monster(ScenarioFile s, int m) =>
        m >= 0 && m < s.Monsters.Count ? $"{m:D3} {s.Monsters[m].Name}" : L.F("Monster {0}", m);

    /// <summary>
    /// What each message square type (AUX2) does (the case statement in SPECIALS p17; docs/analysis/10-maze.md 2.1).
    /// For types 1, 4 and 8, AUX0 is also the number of times left (nothing happens at 0).
    /// </summary>
    private static string MessageAction(ScenarioFile s, int type, int a0)
    {
        string Item(int i) => s.FindItem(i) is { } it ? $"{i:D3} {it.Name}" : L.F("Item {0}", i);
        string Times() => a0 < 0 ? "" : a0 == 0 ? L.T(" (no more)") : L.F(" ({0} more times)", a0);
        switch (type)
        {
            case 0:
            case 1:
                return Times();
            case 2:
                return L.F(", gives {0}", Item(a0));
            case 3:
                return L.T(", choose who wades into the water (WADE)");
            case 4:
                if (a0 > 0)
                    return L.F(", searching it starts a battle with {0} (any number of times)", Monster(s, a0));
                if (a0 <= -1000)
                    return L.F(", searching it gives {0} (any number of times)", Item(-a0 - 1000));
                if (a0 < 0)
                    return L.F(", searching it gives {0} (only once)", Item(-a0));
                return L.T(", searching it finds nothing (already taken)");
            case 5:
                return L.F(", cannot pass without {0}", Item(a0));
            case 6:
                var allowed = new[] { L.T("Good"), L.T("Neutral"), L.T("Evil") }.Where((_, i) => (a0 >> i & 1) != 0).ToList();
                return L.F(", alignments that may pass: {0} (sent back unless everyone is)", allowed.Count == 0 ? L.T("None") : L.Join(allowed));
            case 7:
                return a0 == 99 ? L.T(", lights go on") : a0 == -99 ? L.T(", lights go out") : L.F(" (type 7, value {0})", a0);
            case 8:
                return L.T(", sent back to the castle") + Times();
            case 9:
                return L.F(", places battles in the rooms within {0} squares", a0);
            case 10:
                return L.T(", a riddle (ANSWER ?)");
            case 11:
                return L.F(", a fee of {0:N0} gold (FEE)", a0);
            default:
                return L.F(" (type {0}, value {1})", type, a0);
        }
    }

    private static string Damage(int count, int sides, int bonus) =>
        bonus == 0 ? $"{count}d{sides}" : $"{count}d{sides}{bonus:+0;-0}";
}
