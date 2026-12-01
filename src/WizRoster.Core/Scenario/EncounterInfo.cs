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

    /// <summary>宝の表 r で、1 回の戦闘でアイテム item が出る確率(行ごとの 乱数 mod 100 ≤ PERCENT と、範囲の中の確率)。</summary>
    public static double ItemChance(ScenarioFile s, RewardDef r, int item, bool oldFormula) =>
        r.Entries.Where(e => e.IsItem).Sum(e =>
            Math.Clamp((e.Percent + 1) / 100.0, 0, 1) * e.ItemChances(s.Items.Count, oldFormula).FirstOrDefault(x => x.Item == item).Chance);

    /// <summary>アイテムの入手先(宝の表ごとの戦闘と、迷宮のマス)の説明(複数行)。</summary>
    public static string ItemSourcesText(ScenarioFile s, int item, bool oldFormula)
    {
        var sb = new StringBuilder();
        sb.AppendLine("入手できる戦闘(先頭のモンスターの宝。確率は 1 回の戦闘に勝ったとき)");
        bool any = false;
        foreach (var r in s.Rewards)
        {
            double chance = ItemChance(s, r, item, oldFormula);
            if (chance <= 0)
                continue;
            any = true;
            sb.AppendLine($"    宝の表 {r.Index}{(r.HasChest ? "(宝箱)" : "")}: 1 回の戦闘で {Percent(chance)}");
            AppendMonsters(sb, "玄室", s.Monsters.Where(m => m.Reward2 == r.Index), s);
            AppendMonsters(sb, "うろつき", s.Monsters.Where(m => m.Reward1 == r.Index), s);
        }
        if (!any)
            sb.AppendLine("    なし(戦闘では手に入らない)");

        var squares = ItemSquares(s, item).ToList();
        if (squares.Count > 0)
        {
            sb.AppendLine("入手できるマス");
            foreach (var (level, x, y, how) in squares)
                sb.AppendLine($"    {level}階 ({x}, {y}): {how}");
        }
        return sb.ToString();
    }

    private static void AppendMonsters(StringBuilder sb, string label, IEnumerable<MonsterDef> monsters, ScenarioFile s)
    {
        var list = monsters.Select(m =>
        {
            string levels = LevelsText(s, m.Index);
            return levels.Length == 0 ? m.Name : $"{m.Name}({levels})";
        }).ToList();
        if (list.Count > 0)
            sb.AppendLine($"        {label}: {string.Join("、", list)}");
    }

    /// <summary>アイテムが手に入る迷宮のマス(メッセージのマスの種類 2「手に入れる」と 4「調べる」)。</summary>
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
                        2 when a0 == item => "手に入れる",
                        4 when a0 <= -1000 && -a0 - 1000 == item => "調べると手に入る(何度でも)",
                        4 when a0 is < 0 and > -1000 && -a0 == item => "調べると手に入る(1 回だけ)",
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
