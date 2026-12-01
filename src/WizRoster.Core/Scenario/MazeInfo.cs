using WizRoster.Core.Model;

namespace WizRoster.Core.Scenario;

/// <summary>迷宮のマスの説明(docs/analysis/10-maze.md)。</summary>
public static class MazeInfo
{
    /// <summary>地図に書く 1 文字。</summary>
    public static string Symbol(MazeLevel level, int k) => level.SquareType(k) switch
    {
        MazeLevel.SquareStairs => "階",
        MazeLevel.SquarePit => "穴",
        MazeLevel.SquareChute => "落",
        MazeLevel.SquareSpinner => "回",
        MazeLevel.SquareDark => "暗",
        MazeLevel.SquareTransfer => "移",
        MazeLevel.SquareOuchy => "痛",
        MazeLevel.SquareButtons => "昇",
        MazeLevel.SquareRock => "岩",
        MazeLevel.SquareFizzle => "魔",
        11 => "文",
        12 => "戦",
        _ => "",
    };

    /// <summary>特殊 k の説明(1 行)。</summary>
    public static string SpecialText(ScenarioFile s, MazeLevel level, int k)
    {
        int a0 = level.Aux0(k), a1 = level.Aux1(k), a2 = level.Aux2(k);
        string Place(int lv, int x, int y) => lv == level.Level ? $"この階の ({x}, {y})" : $"{lv}階の ({x}, {y})";
        string Monster(int m) => m >= 0 && m < s.Monsters.Count ? $"{m:D3} {s.Monsters[m].Name}" : $"モンスター {m}";
        switch (level.SquareType(k))
        {
            case MazeLevel.SquareStairs:
                if (a0 == 0)
                    return "城への上り階段";
                return (a0 < level.Level ? "上り階段: " : "下り階段: ") + Place(a0, a2, a1);
            case MazeLevel.SquarePit:
                return $"落とし穴: 素早さで避けられないと {Damage(a2, a1, a0)} の傷";
            case MazeLevel.SquareChute:
                return "シュート: " + Place(a0, a2, a1) + " へ落ちる";
            case MazeLevel.SquareSpinner:
                return "回転床(向きが変わる)";
            case MazeLevel.SquareDark:
                return "暗闇";
            case MazeLevel.SquareTransfer:
                return "テレポート: " + Place(a0, a2, a1);
            case MazeLevel.SquareOuchy:
                return $"OUCH!: 素早さで避けられないと {Damage(a2, a1, a0)} の傷";
            case MazeLevel.SquareButtons:
                return $"エレベーター: {a2}〜{a1}階" + (a0 > 0 ? "(着く位置は乱数)" : "");
            case MazeLevel.SquareRock:
                return "岩(テレポートなどで入ると死ぬ)";
            case MazeLevel.SquareFizzle:
                return "呪文が効かない";
            case 11:
                return $"メッセージ {a1}" + MessageAction(s, a2, a0);
            case 12:
                string range = a1 > 1 ? $" 〜 {Monster(a2 + a1 - 1)} のどれか" : "";
                string count = a0 < 0 ? "何度でも" : a0 == 0 ? "もう出ない" : $"あと {a0} 回";
                return $"決まった戦闘: {Monster(a2)}{range}({count})";
            default:
                return $"種類 {level.SquareType(k)}(AUX {a0}, {a1}, {a2})";
        }
    }

    /// <summary>特殊 k がメッセージ(SCNMSG)なら、その本文の行。</summary>
    public static IReadOnlyList<string> MessageLines(MazeLevel level, int k, MazeMessages? messages, string language = MazeMessages.English) =>
        messages != null && k != 0 && level.SquareType(k) == 11 ? messages.Get(level.Aux1(k), language) : [];

    /// <summary>マス (x, y) の説明。メッセージは 1 行目だけ。</summary>
    public static string SquareText(ScenarioFile s, MazeLevel level, int x, int y, MazeMessages? messages = null,
        string language = MazeMessages.English)
    {
        var parts = new List<string> { $"({x}, {y})" };
        if (level.IsRoom(x, y))
            parts.Add("玄室");
        int k = level.SpecialAt(x, y);
        if (k != 0)
            parts.Add(SpecialText(s, level, k));
        var lines = MessageLines(level, k, messages, language).Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count > 0)
            parts.Add($"「{lines[0].Trim()}{(lines.Count > 1 ? " …" : "")}」");
        return string.Join("  ", parts);
    }

    /// <summary>この階の特殊なマスの一覧(特殊の番号ごとに、置かれているマス)。</summary>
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
            string where = squares.Count <= 6 ? string.Join(" ", squares) : $"{squares.Count} マス";
            lines.Add($"{Symbol(level, k),-1} {SpecialText(s, level, k)}\r\n      {where}");
            foreach (string line in MessageLines(level, k, messages, language))
                lines.Add("      | " + line);
        }
        return string.Join("\r\n", lines);
    }

    /// <summary>
    /// メッセージのマスの種類(AUX2)ごとの動き(SPECIALS p17 の case 文。docs/analysis/10-maze.md 2.1)。
    /// 種類 1・4・8 は AUX0 が残りの回数を兼ねる(0 なら出ない)。
    /// </summary>
    private static string MessageAction(ScenarioFile s, int type, int a0)
    {
        string Monster(int m) => m >= 0 && m < s.Monsters.Count ? $"{m:D3} {s.Monsters[m].Name}" : $"モンスター {m}";
        string Item(int i) => s.FindItem(i) is { } it ? $"{i:D3} {it.Name}" : $"アイテム {i}";
        string Times() => a0 < 0 ? "" : a0 == 0 ? "(もう出ない)" : $"(あと {a0} 回)";
        switch (type)
        {
            case 0:
            case 1:
                return Times();
            case 2:
                return $"、{Item(a0)} を手に入れる";
            case 3:
                return "、誰が水に入るか選ぶ(WADE)";
            case 4:
                if (a0 > 0)
                    return $"、調べると {Monster(a0)} と戦闘(何度でも)";
                if (a0 <= -1000)
                    return $"、調べると {Item(-a0 - 1000)}(何度でも)";
                if (a0 < 0)
                    return $"、調べると {Item(-a0)}(1 回だけ)";
                return "、調べても何もない(もう取った)";
            case 5:
                return $"、{Item(a0)} を持っていないと通れない";
            case 6:
                var allowed = new[] { "善", "中立", "悪" }.Where((_, i) => (a0 >> i & 1) != 0).ToList();
                return $"、通れる性格: {(allowed.Count == 0 ? "なし" : string.Join("・", allowed))}(全員がそうでないと戻される)";
            case 7:
                return a0 == 99 ? "、明かりがつく" : a0 == -99 ? "、明かりが消える" : $"(種類 7、値 {a0})";
            case 8:
                return "、城に戻される" + Times();
            case 9:
                return $"、周り {a0} マスの玄室に戦闘を置く";
            case 10:
                return "、謎かけ(ANSWER ?)";
            case 11:
                return $"、料金 {a0:N0} ゴールド(FEE)";
            default:
                return $"(種類 {type}、値 {a0})";
        }
    }

    private static string Damage(int count, int sides, int bonus) =>
        bonus == 0 ? $"{count}d{sides}" : $"{count}d{sides}{bonus:+0;-0}";
}
