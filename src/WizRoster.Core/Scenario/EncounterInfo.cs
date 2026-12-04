using System.Text;
using WizRoster.Core.Model;

namespace WizRoster.Core.Scenario;

/// <summary>The levels where a monster appears and the rewards it drops (docs/analysis/09-encounters-and-rewards.md).</summary>
public static class EncounterInfo
{
    /// <summary>The levels and chances where it appears as the first monster of a wandering encounter.</summary>
    public static IReadOnlyList<(int Level, double Chance)> Wandering(ScenarioFile s, int monster) =>
        s.MazeLevels.Select(l => (l.Level, l.WanderingChance(monster))).Where(x => x.Item2 > 0).ToList();

    /// <summary>The levels with fights on fixed squares where it appears.</summary>
    public static IReadOnlyList<(int Level, FixedEncounter Encounter)> Fixed(ScenarioFile s, int monster) =>
        s.MazeLevels.SelectMany(l => l.FixedFor(monster).Select(f => (l.Level, f))).ToList();

    /// <summary>The monsters that bring this monster as their partner.</summary>
    public static IReadOnlyList<MonsterDef> Leaders(ScenarioFile s, int monster) =>
        s.Monsters.Where(m => m.Team == monster && m.TeamPercent > 0 && m.Index != monster).ToList();

    /// <summary>The "Levels" column of the list: the wandering levels and the fixed squares ("Fixed").</summary>
    public static string LevelsText(ScenarioFile s, int monster)
    {
        var parts = new List<string>();
        var levels = Wandering(s, monster).Select(x => x.Level).ToList();
        if (levels.Count > 0)
            parts.Add(Ranges(levels));
        var fixedLevels = Fixed(s, monster).Select(x => x.Level).Distinct().ToList();
        if (fixedLevels.Count > 0)
            parts.Add(L.F("Fixed {0}", Ranges(fixedLevels)));
        if (parts.Count == 0 && Leaders(s, monster).Count > 0)
            parts.Add(L.T("Partner only"));
        return L.Join(parts);
    }

    /// <summary>A description of where it appears (several lines).</summary>
    public static string AppearanceText(ScenarioFile s, int monster)
    {
        var sb = new StringBuilder();
        var wandering = Wandering(s, monster);
        sb.Append(L.T("Wandering levels "));
        sb.AppendLine(wandering.Count == 0
            ? L.T("None")
            : string.Join("  ", wandering.Select(x => $"{L.F("L{0}", x.Level)} {Percent(x.Chance)}")));
        foreach (var (level, f) in Fixed(s, monster))
        {
            string count = f.Count < 0 ? L.T("any number of times") : L.F("{0} more times", f.Count);
            string range = f.Range > 1 ? L.F(" (one of numbers {0}–{1})", f.MonsterBase, f.MonsterBase + f.Range - 1) : "";
            string how = f.Search ? L.T("Appears when a fixed square is searched") : L.T("Fixed-square battle");
            sb.AppendLine($"{how} {L.F("L{0}", level)} {count}{range}");
        }
        var leaders = Leaders(s, monster);
        if (leaders.Count > 0)
            sb.AppendLine(L.T("Appears as a partner of ") + L.Join(leaders.Select(m => $"{m.Index:D3} {m.Name} ({m.TeamPercent}%)")));
        return sb.ToString();
    }

    /// <summary>A description of the reward table (several lines). oldFormula is the item calculation of Apple II #1.</summary>
    public static string RewardText(ScenarioFile s, int index, bool oldFormula)
    {
        if (index < 0 || index >= s.Rewards.Count)
            return L.F("Reward table {0}: none", index) + "\n";
        var r = s.Rewards[index];
        var sb = new StringBuilder();
        sb.Append(L.F("Reward table {0}: ", index));
        if (r.HasChest)
        {
            var traps = Enumerable.Range(0, 8).Where(b => (r.TrapBits >> b & 1) != 0).Select(b => GameNames.ChestTraps[b]).ToList();
            sb.AppendLine(L.F("Chest (possible traps: {0})", traps.Count == 0 ? L.T("None") : L.Join(traps)));
        }
        else
        {
            sb.AppendLine(L.T("No chest"));
        }
        if (r.Entries.Count == 0)
            sb.AppendLine("    " + L.T("None"));
        foreach (var e in r.Entries)
        {
            sb.Append($"    {Math.Clamp(e.Percent, 0, 100)}%: ");
            if (!e.IsItem)
            {
                var (min, max) = e.GoldRange();
                sb.AppendLine(min == max ? L.F("Gold {0:N0}", min) : L.F("Gold {0:N0}–{1:N0}", min, max));
                continue;
            }
            var items = e.ItemChances(s.Items.Count, oldFormula);
            sb.AppendLine(ItemsText(s, items));
        }
        return sb.ToString();
    }

    /// <summary>The chance that one fight with reward table r gives item (each row's random mod 100 ≤ PERCENT, and the chance within the range).</summary>
    public static double ItemChance(ScenarioFile s, RewardDef r, int item, bool oldFormula) =>
        r.Entries.Where(e => e.IsItem).Sum(e =>
            Math.Clamp((e.Percent + 1) / 100.0, 0, 1) * e.ItemChances(s.Items.Count, oldFormula).FirstOrDefault(x => x.Item == item).Chance);

    /// <summary>A description of where an item can be obtained (fights per reward table, and maze squares; several lines).</summary>
    public static string ItemSourcesText(ScenarioFile s, int item, bool oldFormula)
    {
        var sb = new StringBuilder();
        sb.AppendLine(L.T("Battles that give it (the reward of the first monster; the chance is for one battle won)"));
        bool any = false;
        foreach (var r in s.Rewards)
        {
            double chance = ItemChance(s, r, item, oldFormula);
            if (chance <= 0)
                continue;
            any = true;
            sb.AppendLine("    " + L.F("Reward table {0}{1}: {2} per battle", r.Index, r.HasChest ? L.T(" (chest)") : "", Percent(chance)));
            AppendMonsters(sb, L.T("Room"), s.Monsters.Where(m => m.Reward2 == r.Index), s);
            AppendMonsters(sb, L.T("Wandering"), s.Monsters.Where(m => m.Reward1 == r.Index), s);
        }
        if (!any)
            sb.AppendLine("    " + L.T("None (not obtained in battle)"));

        var squares = ItemSquares(s, item).ToList();
        if (squares.Count > 0)
        {
            sb.AppendLine(L.T("Squares that give it"));
            foreach (var (level, x, y, how) in squares)
                sb.AppendLine($"    {L.F("L{0}", level)} ({x}, {y}): {how}");
        }
        return sb.ToString();
    }

    private static void AppendMonsters(StringBuilder sb, string label, IEnumerable<MonsterDef> monsters, ScenarioFile s)
    {
        var list = monsters.Select(m =>
        {
            string levels = LevelsText(s, m.Index);
            return levels.Length == 0 ? m.Name : $"{m.Name} ({levels})";
        }).ToList();
        if (list.Count > 0)
            sb.AppendLine($"        {label}: {L.Join(list)}");
    }

    /// <summary>The maze squares that give an item (message square types 2 "obtain" and 4 "search").</summary>
    public static IEnumerable<(int Level, int X, int Y, string How)> ItemSquares(ScenarioFile s, int item)
    {
        foreach (var level in s.MazeLevels)
        {
            for (int x = 0; x < MazeLevel.Size; x++)
            {
                for (int y = 0; y < MazeLevel.Size; y++)
                {
                    int k = level.SpecialAt(x, y);
                    if (k == 0 || level.SquareType(k) != 11)
                        continue;
                    int a0 = level.Aux0(k), a2 = level.Aux2(k);
                    string? how = a2 switch
                    {
                        2 when a0 == item => L.T("Given"),
                        4 when a0 <= -1000 && -a0 - 1000 == item => L.T("Found by searching (any number of times)"),
                        4 when a0 is < 0 and > -1000 && -a0 == item => L.T("Found by searching (only once)"),
                        _ => null,
                    };
                    if (how != null)
                        yield return (level.Level, x, y, how);
                }
            }
        }
    }

    private static string ItemsText(ScenarioFile s, IReadOnlyList<(int Item, double Chance)> items)
    {
        string Name(int i) => s.FindItem(i) is { } it ? $"{i:D3} {it.Name}" : L.F("{0:D3} (no such number)", i);
        if (items.Count <= 3)
            return L.Join(items.Select(x => items.Count == 1 ? Name(x.Item) : $"{Name(x.Item)} ({Percent(x.Chance)})"));
        int lo = items[0].Item, hi = items[^1].Item;
        bool even = items.All(x => Math.Abs(x.Chance - items[0].Chance) < 1e-9);
        string text = L.F("One of {0} to {1}", Name(lo), Name(hi));
        return even ? text + L.T(" (equal chances)") : text + L.T(" (higher numbers are rarer)");
    }

    private static string Percent(double p) =>
        p >= 0.1 ? $"{p * 100:0}%" : p >= 0.01 ? $"{p * 100:0.#}%" : p >= 0.0001 ? $"{p * 100:0.##}%" : L.T("under 0.01%");

    /// <summary>1, 2, 3, 5 → "L1–3, 5".</summary>
    private static string Ranges(IReadOnlyList<int> levels)
    {
        var parts = new List<string>();
        int i = 0;
        while (i < levels.Count)
        {
            int j = i;
            while (j + 1 < levels.Count && levels[j + 1] == levels[j] + 1)
                j++;
            parts.Add(j == i ? $"{levels[i]}" : L.F("{0}–{1}", levels[i], levels[j]));
            i = j + 1;
        }
        return L.F("L{0}", L.Join(parts));
    }
}
