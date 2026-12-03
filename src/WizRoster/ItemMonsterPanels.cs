using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>アイテム 1 件の編集フォーム。「(未確認)」は、資料で意味を確かめていない項目。</summary>
internal sealed class ItemEditPanel : RecordEditPanel<ItemDef>
{
    private readonly ScenarioFile _scenario;

    public ItemEditPanel(ScenarioFile scenario)
    {
        _scenario = scenario;
        bool named = scenario.RecordsHaveNames;
        const string NameTip = "この版のアイテム名は ASCII.KRN にあるので、ここでは編集できません。";

        Page("基本");
        Group("名前");
        AddText("名前", 15, d => d.Name, (d, v) => d with { Name = v }, () => named, NameTip);
        AddText("未鑑定名", 15, d => d.UnknownName, (d, v) => d with { UnknownName = v }, () => named, NameTip);

        Group("基本");
        AddCombo("種類", Indexed(GameNames.ItemTypes), d => d.Type, (d, v) => d with { Type = v }, width: 100);
        AddCombo("属性", [new(0, "なし"), .. Enumerable.Range(1, 3).Select(i => new ValueItem(i, $"{i}: {scenario.Names.Alignment(i)}"))],
            d => d.Alignment, (d, v) => d with { Alignment = v }, width: 100,
            tip: "専用の属性。違う属性のパーティーが装備すると呪われる。");
        AddCheck("呪い", d => d.Cursed, (d, v) => d with { Cursed = v });
        AddNumber("価格", 0, WizBytes.WizLongMax, d => d.Price, (d, v) => d with { Price = (long)v }, width: 130);

        Group("装備できる職業");
        // 一般職業(戦士・魔術師・僧侶・盗賊)と上級職業(司教・侍・君主・忍者)を 2 段に並べる
        AddBits("職業", Enumerable.Range(0, Math.Min(8, scenario.Names.Classes.Count)).Select(i => scenario.Names.Classes[i]).ToList(),
            d => d.ClassUse, (d, v) => d with { ClassUse = v }, perRow: 4);

        Page("装備の効果");
        Group("装備したときの効果");
        AddNumber("AC 補正", -32768, 32767, d => d.ArmorMod, (d, v) => d with { ArmorMod = (int)v },
            tip: "装備すると AC がこの値だけ下がる(良くなる)。");
        AddReadOnlyText("→", d => $"装備で AC {Signed(-d.ArmorMod)}");
        AddNumber("命中", -32768, 32767, d => d.HitMod, (d, v) => d with { HitMod = (int)v });
        AddDice("ダメージ", d => new Dice(d.DamageDice, d.DamageSides, d.DamageBonus),
            (d, v) => d with { DamageDice = v.Count, DamageSides = v.Sides, DamageBonus = v.Bonus });
        AddNumber("攻撃回数", 0, 32767, d => d.ExtraSwings, (d, v) => d with { ExtraSwings = (int)v }, unconfirmed: true, width: 56);
        AddCheck("クリティカル", d => d.CriticalHit, (d, v) => d with { CriticalHit = v }, unconfirmed: true);
        AddNumber("HP 回復", -32768, 32767, d => d.HealPoints, (d, v) => d with { HealPoints = (int)v }, unconfirmed: true,
            tip: "1 歩ごとの HP 回復(持っているだけで効く)。");

        Page("使ったときの効果");
        Group("使ったときの効果");
        AddCombo("呪文", [new(0, "0: なし"), .. scenario.AllSpells.OrderBy(s => s.Bit).Select(s => new ValueItem(s.Bit, $"{s.Bit}: {s.Name}"))],
            d => d.SpellPower, (d, v) => d with { SpellPower = v }, width: 170);
        AddCombo("特殊", [new(-1, "-1: なし"), new(0, "0: なし"), .. Enumerable.Range(1, 30).Select(i => new ValueItem(i, $"{i}: {GameNames.ItemSpecial(i)}"))],
            d => d.Special, (d, v) => d with { Special = v }, width: 260,
            tip: "使うときの特別な力。意味は docs/analysis/04-items-and-spells.md 1.1。");
        AddCombo("変化先", [.. scenario.Items.Select(i => new ValueItem(i.Index, $"{i.Index:D3} {i.Name}"))],
            d => d.ChangeTo, (d, v) => d with { ChangeTo = v }, width: 240,
            tip: "使ったあとに変わるアイテム(0 = BROKEN ITEM)。");
        AddNumber("確率 %", 0, 100, d => d.ChangeChance, (d, v) => d with { ChangeChance = (int)v }, width: 56);

        Page("対象");
        Group("対象");
        // モンスターの種族は 7 つ(戦士〜神話)と 7 つ(竜〜魔法生物)の 2 段
        AddBits("倍打", GameNames.MonsterClasses, d => d.PurposedVs, (d, v) => d with { PurposedVs = v }, unconfirmed: true, perRow: 7);
        AddBits("防御", GameNames.MonsterClasses, d => d.ProtectVs, (d, v) => d with { ProtectVs = v }, unconfirmed: true, perRow: 7);
        AddBits("抵抗", GameNames.ResistBits, d => d.ResistVs, (d, v) => d with { ResistVs = v }, unconfirmed: true, perRow: 4);
    }

    protected override IEnumerable<string> Warnings(ItemDef d)
    {
        if (d.DamageDice > 0 && d.DamageSides <= 0)
            yield return "ダメージのダイスの面数が 0 です。攻撃したときにゲームが 0 除算で止まるおそれがあります。";
        if (d.ChangeChance > 0 && _scenario.FindItem(d.ChangeTo) == null)
            yield return $"変化先 {d.ChangeTo} のアイテムはありません。";
        if (d.SpellPower > 0 && _scenario.FindSpell(d.SpellPower) == null)
            yield return $"呪文の番号 {d.SpellPower} の呪文はありません。";
        if (d.IsEquipment && (d.ClassUse & 0xFF) == 0)
            yield return "装備できる職業がありません(だれも装備できません)。";
        if (d.ChangeChance is < 0 or > 100)
            yield return "変わる確率は 0〜100 です。";
    }

    private static IReadOnlyList<ValueItem> Indexed(IReadOnlyList<string> names) =>
        [.. names.Select((n, i) => new ValueItem(i, $"{i}: {n}"))];

    private static string Signed(int v) => v == 0 ? "0" : v.ToString("+0;-0");
}

/// <summary>モンスター 1 件の編集フォーム。</summary>
internal sealed class MonsterEditPanel : RecordEditPanel<MonsterDef>
{
    private readonly ComboBox _reward1;
    private readonly ComboBox _reward2;
    private readonly ScenarioFile _scenario;
    private readonly Func<int, bool> _pictureExists;

    public MonsterEditPanel(ScenarioFile scenario, Func<int, bool> pictureExists)
    {
        _scenario = scenario;
        _pictureExists = pictureExists;
        bool named = scenario.RecordsHaveNames;
        const string NameTip = "この版のモンスター名は ASCII.KRN にあるので、ここでは編集できません。";

        Page("基本");
        Group("名前");
        AddText("名前", 15, d => d.Name, (d, v) => d with { Name = v }, () => named, NameTip);
        AddText("複数形", 15, d => d.NamePlural, (d, v) => d with { NamePlural = v }, () => named, NameTip);
        AddText("不確定名", 15, d => d.UnknownName, (d, v) => d with { UnknownName = v }, () => named, NameTip);
        AddText("不確定名の複数形", 15, d => d.UnknownNamePlural, (d, v) => d with { UnknownNamePlural = v }, () => named, NameTip);

        Group("基本");
        AddCombo("種族", [.. GameNames.MonsterClasses.Select((n, i) => new ValueItem(i, $"{i}: {n}"))],
            d => d.Class, (d, v) => d with { Class = v }, width: 130);
        AddNumber("AC", -32768, 32767, d => d.ArmorClass, (d, v) => d with { ArmorClass = (int)v }, width: 64);
        AddNumber("絵の番号", 0, 32767, d => d.Picture, (d, v) => d with { Picture = (int)v }, width: 64,
            tip: "機種によって番号の振り方が違う(docs/analysis/08-monsters.md 3 章)。");
        AddDice("出現数", d => d.GroupSize, (d, v) => d with { GroupSize = v }, unconfirmed: true);
        AddDice("HP", d => d.HitPoints, (d, v) => d with { HitPoints = v }, unconfirmed: true);

        Page("攻撃");
        Group("攻撃");
        AddNumber("回数", 0, MonsterDef.MaxAttacks, d => d.AttackCount, (d, v) => d with { AttackCount = (int)v }, width: 50);
        for (int i = 0; i < MonsterDef.MaxAttacks; i++)
        {
            int k = i;
            AddDice($"{k + 1}", d => d.AttackDice[k], (d, v) => d with { AttackDice = Replace(d.AttackDice, k, v) }, enabled: d => k < d.AttackCount);
        }

        Page("呪文・特性");
        Group("呪文・ブレス");
        AddNumber("魔術師の呪文 Lv", 0, 7, d => d.MageSpellLevel, (d, v) => d with { MageSpellLevel = (int)v }, width: 50);
        AddNumber("僧侶の呪文 Lv", 0, 7, d => d.PriestSpellLevel, (d, v) => d with { PriestSpellLevel = (int)v }, width: 50);
        AddCombo("ブレス", [.. GameNames.Breaths.Select((n, i) => new ValueItem(i, $"{i}: {n}"))],
            d => d.Breath, (d, v) => d with { Breath = v }, width: 130);
        AddNumber("呪文無効化 %", 0, 100, d => d.SpellResistance, (d, v) => d with { SpellResistance = (int)v }, width: 56);

        Group("そのほか");
        AddNumber("レベル吸収", 0, 32767, d => d.LevelDrain, (d, v) => d with { LevelDrain = (int)v }, unconfirmed: true, width: 56);
        AddNumber("HP 回復", -32768, 32767, d => d.HealPoints, (d, v) => d with { HealPoints = (int)v }, unconfirmed: true, width: 56);
        AddNumber("出現の上限", -32768, 32767, d => d.Unique, (d, v) => d with { Unique = (int)v }, unconfirmed: true, width: 64,
            tip: "-1 = 無制限。");

        Group("抵抗・特殊能力");
        AddBits("抵抗", GameNames.ResistBits, d => d.ResistBits, (d, v) => d with { ResistBits = v }, perRow: 4);
        AddBits("特殊能力", GameNames.MonsterSpecials, d => d.SpecialBits, (d, v) => d with { SpecialBits = v }, perRow: 4);

        Page("仲間と宝");
        Group("仲間と宝");
        AddCombo("仲間", [.. scenario.Monsters.Select(m => new ValueItem(m.Index, $"{m.Index:D3} {m.Name}"))],
            d => d.Team, (d, v) => d with { Team = v }, unconfirmed: true, width: 220);
        AddNumber("確率 %", 0, 100, d => d.TeamPercent, (d, v) => d with { TeamPercent = (int)v }, unconfirmed: true, width: 56);
        var rewards = scenario.Rewards.Select(r => new ValueItem(r.Index, RewardLabel(r))).ToList();
        _reward1 = AddCombo("宝(うろつき)", rewards, d => d.Reward1, (d, v) => d with { Reward1 = v }, width: 250,
            tip: "うろついていて出会ったとき(玄室でないマスなど)の宝の表。");
        _reward2 = AddCombo("宝(玄室)", rewards, d => d.Reward2, (d, v) => d with { Reward2 = v }, width: 250,
            tip: "玄室・決まったマスの戦闘の宝の表。");

    }

    protected override IEnumerable<string> Warnings(MonsterDef d)
    {
        for (int i = 0; i < d.AttackCount && i < MonsterDef.MaxAttacks; i++)
        {
            var dice = d.AttackDice[i];
            if (dice.Count > 0 && dice.Sides <= 0)
                yield return $"攻撃 {i + 1} のダイスの面数が 0 です。当たるとゲームが 0 除算で止まります(MAELIFIC のフリーズと同じ原因)。";
        }
        if (d.HitPoints.Count > 0 && d.HitPoints.Sides <= 0)
            yield return "HP のダイスの面数が 0 です。";
        if (d.Reward1 < 0 || d.Reward1 >= _scenario.Rewards.Count)
            yield return $"宝の表(うろつき){d.Reward1} はありません(0〜{_scenario.Rewards.Count - 1})。";
        if (d.Reward2 < 0 || d.Reward2 >= _scenario.Rewards.Count)
            yield return $"宝の表(玄室){d.Reward2} はありません(0〜{_scenario.Rewards.Count - 1})。";
        if (d.TeamPercent > 0 && (d.Team < 0 || d.Team >= _scenario.Monsters.Count))
            yield return $"仲間のモンスター {d.Team} はありません。";
        if (!_pictureExists(d.Picture))
            yield return $"絵の番号 {d.Picture} の絵はありません。";
    }

    /// <summary>宝の表を編集したあと、選ぶ欄の説明を作り直す(あとで Load して選び直すこと)。</summary>
    public void RefreshRewardLabels()
    {
        // 読み込んでいない状態にしてから差し替える(差し替えで定義を変えないように)
        Load(null);
        foreach (var combo in new[] { _reward1, _reward2 })
        {
            for (int i = 0; i < combo.Items.Count && i < _scenario.Rewards.Count; i++)
                combo.Items[i] = new ValueItem(i, RewardLabel(_scenario.Rewards[i]));
        }
    }

    private static string RewardLabel(RewardDef r)
    {
        var gold = r.Entries.FirstOrDefault(e => !e.IsItem);
        string g = gold == null ? "" : gold.GoldRange() is var (min, max) ? $" ゴールド {min:N0}〜{max:N0}" : "";
        int items = r.Entries.Count(e => e.IsItem);
        return $"{r.Index}: {(r.HasChest ? "宝箱" : "宝箱なし")}{g}{(items > 0 ? $" + アイテム {items} 行" : "")}";
    }

    private static IReadOnlyList<Dice> Replace(IReadOnlyList<Dice> dice, int index, Dice value)
    {
        var copy = dice.ToArray();
        copy[index] = value;
        return copy;
    }
}
