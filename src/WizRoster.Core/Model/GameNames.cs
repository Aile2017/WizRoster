namespace WizRoster.Core.Model;

/// <summary>画面表示用の日本語名。値はゲーム内の番号に対応する。</summary>
public static class GameNames
{
    public static readonly string[] Races = ["未設定", "人間", "エルフ", "ドワーフ", "ノーム", "ホビット"];

    public static readonly string[] Classes = ["戦士", "魔術師", "僧侶", "盗賊", "司教", "侍", "君主", "忍者"];

    public static readonly string[] Statuses = ["正常", "恐怖", "睡眠", "麻痺", "石化", "死亡", "灰", "消滅"];

    public static readonly string[] Alignments = ["なし", "善", "中立", "悪"];

    public static readonly string[] Attributes = ["力", "知恵", "信仰心", "体力", "素早さ", "運"];

    /// <summary>
    /// LUCKSKIL(セービングスロー)5 種の用途。Apple II 版 #1〜#3 と PC-98 版 #1 のプログラム(p-code)を解析して確かめた。
    /// 値は小さいほど避けやすく、ゲームの計算では 1 以上になる。
    /// </summary>
    public static readonly string[] SavingThrows = ["毒・麻痺・即死", "石化", "未使用", "ブレス・ガス", "呪文・罠"];

    /// <summary>セービングスローの説明(画面のツールチップ用)。</summary>
    public static readonly string[] SavingThrowDetails =
    [
        "敵の打撃による毒・麻痺・クリティカル(即死)。0〜19 の乱数がこの値より大きければ避ける。\n職業: 戦士 −3、侍・君主 −2、忍者 −3。種族: 人間 −1",
        "敵の打撃による石化。0〜19 の乱数がこの値より大きければ避ける。\n職業: 僧侶 −3、司教・君主 −2、忍者 −2。種族: ノーム −2",
        "どの判定にも使われていない(値の計算だけはされる)。\n職業: 司教 −2、忍者 −4。種族: エルフ −2",
        "ブレス(ダメージ半減)と宝箱のガス爆弾。0〜19 の乱数がこの値以上なら避ける。\n職業: 盗賊 −3、忍者 −3。種族: ドワーフ −4",
        "呪文と宝箱の罠(職業別に効くもの)。\n職業: 魔術師 −3、司教・侍 −2、忍者 −2。種族: ホビット −3",
    ];

    /// <summary>セービングスローの計算式(画面表示用)。</summary>
    public const string SavingThrowFormula =
        "ゲームの計算: 20 − レベル÷5 − 運÷6 から、職業と種族の分を引く(どれも 1 未満にはならない)。作成直後は 16。\n" +
        "値は 0〜31 まで入るが、ゲームの計算で出る範囲は 1〜19。";

    /// <summary>アイテムの種類(TOBJTYPE)。</summary>
    public static readonly string[] ItemTypes = ["武器", "鎧", "盾", "兜", "小手", "特殊", "その他"];

    /// <summary>モンスターの種族(0〜13)。アイテムの倍打・防御の対象のビットも同じ番号。</summary>
    public static readonly string[] MonsterClasses =
        ["戦士", "魔術師", "僧侶", "盗賊", "小人", "巨人", "神話", "竜", "動物", "獣人", "不死", "悪魔", "昆虫", "魔法生物"];

    /// <summary>ブレスの種類(0 = なし)。抵抗のビットと同じ番号。</summary>
    public static readonly string[] Breaths = ["なし", "炎", "冷気", "毒", "レベル吸収", "石化"];

    /// <summary>抵抗のビット(WEPVSTY3)。1〜5 はブレスと同じ番号。0 と 6 の意味は確かめていない。</summary>
    public static readonly string[] ResistBits = ["ビット0(不明)", "炎", "冷気", "毒", "レベル吸収", "石化", "ビット6(呪文?)"];

    /// <summary>モンスターの特殊能力のビット(SPPC)。</summary>
    public static readonly string[] MonsterSpecials = ["石化", "毒", "麻痺", "クリティカル", "眠る", "逃げる", "仲間を呼ぶ"];

    /// <summary>宝箱の罠のビット(BTRAPTYP)。ビット 3 は 5 種類のどれか(REWARDS の罠を選ぶ処理)。</summary>
    public static readonly string[] ChestTraps =
    [
        "罠なし", "毒針", "ガス爆弾", "クロスボウの矢・爆発する箱・木片・刃・スタナー", "テレポーター", "メイジブラスター", "プリーストブラスター", "警報",
    ];

    /// <summary>
    /// アイテムの特殊な力(SPECIAL、1〜30)。0 と −1 は「なし」。
    /// Apple II 版 #1〜#3 の逆アセンブルで確認(docs/analysis/04-items-and-spells.md 1.1)。
    /// </summary>
    public static string ItemSpecial(int value) => value switch
    {
        <= 0 => "なし",
        >= 1 and <= 6 => $"{Attributes[value - 1]} +1",
        >= 7 and <= 12 => $"{Attributes[value - 7]} −1",
        13 => "1 歳若返る",
        14 => "1 歳年を取る",
        15 => "侍に転職",
        16 => "君主に転職",
        17 => "忍者に転職",
        18 => "ゴールド +50,000",
        19 => "経験値 +50,000",
        20 => "消失(LOST)",
        21 => "本人を全快",
        22 => "最大 HP +1",
        23 => "全員の HP を回復",
        24 => "侍・君主・忍者に転職(乱数)",
        25 => "基本職に転職して死亡",
        26 => "呪文の回数を 9 に",
        27 => "呪文の回数を 9 にして呪文を忘れる",
        28 => "善のクリスタル(#3)",
        29 => "悪のクリスタル(#3)",
        30 => "水晶占い(#3)",
        _ => $"不明({value})",
    };

    public static string Lookup(string[] names, int value) =>
        value >= 0 && value < names.Length ? names[value] : $"不明({value})";

    /// <summary>ビット列を名前の並びにする。名前のないビットは「ビット n」。何もなければ「なし」。</summary>
    public static string BitNames(int bits, string[] names)
    {
        var list = new List<string>();
        for (int i = 0; i < 16; i++)
        {
            if ((bits & (1 << i)) != 0)
                list.Add(i < names.Length ? names[i] : $"ビット{i}");
        }
        return list.Count == 0 ? "なし" : string.Join("・", list);
    }
}
