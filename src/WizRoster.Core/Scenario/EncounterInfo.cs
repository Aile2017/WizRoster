using System.Text;
using WizRoster.Core.Model;

namespace WizRoster.Core.Scenario;

/// <summary>モンスターの出現する階と、落とす宝の説明(docs/analysis/09-encounters-and-rewards.md)。</summary>
public static class EncounterInfo
{
    /// <summary>うろついて出会うときに、先頭のモンスターとして出る階と確率。</summary>
    public static IReadOnlyList<(int Level, double Chance)> Wandering(ScenarioFile s, int monster) =>
        s.MazeLevels.Select(l => (l.Level, l.WanderingChance(monster))).Where(x => x.Item2 > 0).ToList();

    /// <summary>決まったマスの戦闘で出る階。</summary>
    public static IReadOnlyList<(int Level, FixedEncounter Encounter)> Fixed(ScenarioFile s, int monster) =>
        s.MazeLevels.SelectMany(l => l.FixedFor(monster).Select(f => (l.Level, f))).ToList();

    /// <summary>このモンスターを仲間として連れてくるモンスター。</summary>
    public static IReadOnlyList<MonsterDef> Leaders(ScenarioFile s, int monster) =>
        s.Monsters.Where(m => m.Team == monster && m.TeamPercent > 0 && m.Index != monster).ToList();

    /// <summary>一覧の「出現する階」。うろつく階と、決まったマス(「固定」)。</summary>
    public static string LevelsText(ScenarioFile s, int monster)
    {
        var parts = new List<string>();
        var levels = Wandering(s, monster).Select(x => x.Level).ToList();
        if (levels.Count > 0)
            parts.Add(Ranges(levels));
        var fixedLevels = Fixed(s, monster).Select(x => x.Level).Distinct().ToList();
        if (fixedLevels.Count > 0)
            parts.Add("固定 " + Ranges(fixedLevels));
        if (parts.Count == 0 && Leaders(s, monster).Count > 0)
            parts.Add("仲間のみ");
        return string.Join("、", parts);
    }

    /// <summary>出現の説明(複数行)。</summary>
    public static string AppearanceText(ScenarioFile s, int monster)
    {
        var sb = new StringBuilder();
        var wandering = Wandering(s, monster);
        sb.Append("うろつく階 ");
        sb.AppendLine(wandering.Count == 0
            ? "なし"
            : string.Join("  ", wandering.Select(x => $"{x.Level}階 {Percent(x.Chance)}")));
        foreach (var (level, f) in Fixed(s, monster))
        {
            string count = f.Count < 0 ? "何度でも" : $"あと {f.Count} 回";
            string range = f.Range > 1 ? $"(番号 {f.MonsterBase}〜{f.MonsterBase + f.Range - 1} のどれか)" : "";
            string how = f.Search ? "決まったマスを調べると出る" : "決まったマスの戦闘";
            sb.AppendLine($"{how} {level}階 {count}{range}");
        }
        var leaders = Leaders(s, monster);
        if (leaders.Count > 0)
            sb.AppendLine("仲間として出る " + string.Join("、", leaders.Select(m => $"{m.Index:D3} {m.Name}({m.TeamPercent}%)")));
        return sb.ToString();
    }

    /// <summary>宝の表の説明(複数行)。oldFormula は Apple II 版 #1 のアイテムの計算。</summary>
    public static string RewardText(ScenarioFile s, int index, bool oldFormula)
    {
        if (index < 0 || index >= s.Rewards.Count)
            return $"宝の表 {index}: ありません\n";
        var r = s.Rewards[index];
        var sb = new StringBuilder();
        sb.Append($"宝の表 {index}: ");
        if (r.HasChest)
        {
            var traps = Enumerable.Range(0, 8).Where(b => (r.TrapBits >> b & 1) != 0).Select(b => GameNames.ChestTraps[b]).ToList();
            sb.AppendLine($"宝箱あり(罠の候補: {(traps.Count == 0 ? "なし" : string.Join("・", traps))})");
        }
        else
        {
            sb.AppendLine("宝箱なし");
        }
        if (r.Entries.Count == 0)
            sb.AppendLine("    なし");
        foreach (var e in r.Entries)
        {
            sb.Append($"    {Math.Clamp(e.Percent, 0, 100)}%: ");
            if (!e.IsItem)
            {
                var (min, max) = e.GoldRange();
                sb.AppendLine(min == max ? $"ゴールド {min:N0}" : $"ゴールド {min:N0}〜{max:N0}");
                continue;
            }
            var items = e.ItemChances(s.Items.Count, oldFormula);
            sb.AppendLine(ItemsText(s, items));
        }
        return sb.ToString();
    }

    private static string ItemsText(ScenarioFile s, IReadOnlyList<(int Item, double Chance)> items)
    {
        string Name(int i) => s.FindItem(i) is { } it ? $"{i:D3} {it.Name}" : $"{i:D3}(ない番号)";
        if (items.Count <= 3)
            return string.Join("、", items.Select(x => items.Count == 1 ? Name(x.Item) : $"{Name(x.Item)}({Percent(x.Chance)})"));
        int lo = items[0].Item, hi = items[^1].Item;
        bool even = items.All(x => Math.Abs(x.Chance - items[0].Chance) < 1e-9);
        string text = $"{Name(lo)} 〜 {Name(hi)} のどれか";
        return even ? text + "(同じ確率)" : text + "(番号の大きいものほど出にくい)";
    }

    private static string Percent(double p) =>
        p >= 0.1 ? $"{p * 100:0}%" : p >= 0.01 ? $"{p * 100:0.#}%" : p >= 0.0001 ? $"{p * 100:0.##}%" : "0.01%未満";

    /// <summary>1, 2, 3, 5 → 「1〜3・5階」。</summary>
    private static string Ranges(IReadOnlyList<int> levels)
    {
        var parts = new List<string>();
        int i = 0;
        while (i < levels.Count)
        {
            int j = i;
            while (j + 1 < levels.Count && levels[j + 1] == levels[j] + 1)
                j++;
            parts.Add(j == i ? $"{levels[i]}" : $"{levels[i]}〜{levels[j]}");
            i = j + 1;
        }
        return string.Join("・", parts) + "階";
    }
}
