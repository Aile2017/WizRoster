using WizRoster.Core.Scenario;

namespace WizRoster.Core.Model;

/// <summary>
/// ゲームのルールに合わない組み合わせを調べる。入力は止めず、警告として表示するだけ。
/// </summary>
public static class CharacterRules
{
    // 職業ごとの能力値の条件(力, 知恵, 信仰心, 体力, 素早さ, 運)と、なれる属性(善, 中立, 悪)。
    private static readonly (int[] Min, bool[] Align)[] ClassRequirements =
    [
        ([11, 0, 0, 0, 0, 0], [true, true, true]),         // 戦士
        ([0, 11, 0, 0, 0, 0], [true, true, true]),         // 魔術師
        ([0, 0, 11, 0, 0, 0], [true, false, true]),        // 僧侶
        ([0, 0, 0, 0, 11, 0], [false, true, true]),        // 盗賊
        ([0, 12, 12, 0, 0, 0], [true, false, true]),       // 司教
        ([15, 11, 10, 14, 10, 0], [true, true, false]),    // 侍
        ([15, 12, 12, 15, 14, 15], [true, false, false]),  // 君主
        ([17, 17, 17, 17, 17, 17], [false, false, true]),  // 忍者
    ];

    // 装備部位ごとに 1 つまで(武器, 鎧, 盾, 兜, 小手)
    private const int EquipSlotTypes = 5;

    public static IReadOnlyList<string> Check(Character c, ScenarioFile scenario)
    {
        var w = new List<string>();
        if (c.IsEmpty)
            return w;

        if (c.Race is < 1 or > 5)
            w.Add(L.F("The race value {0} is outside the game's range.", c.Race));
        if (c.Class is < 0 or > 7)
            w.Add(L.F("The class value {0} is outside the game's range.", c.Class));
        if (c.Status is < 0 or > 7)
            w.Add(L.F("The status value {0} is outside the game's range.", c.Status));
        if (c.Alignment is < 1 or > 3)
            w.Add(L.F("The alignment value {0} is outside the game's range.", c.Alignment));

        // データとして範囲外の値(画面では範囲の端に丸めて表示しているので、ここで知らせる)
        foreach (var (offset, name) in ValueRanges.NonNegativeIntegers)
        {
            int raw = c.Word(offset);
            if (raw > ValueRanges.IntegerMax)
                w.Add(L.F("The {0} value {1:N0} is out of range (0–{2:N0}; the game sees {3:N0}). The screen shows {2:N0}.",
                    name, raw, ValueRanges.IntegerMax, (short)raw));
        }
        foreach (var (offset, name) in ValueRanges.WizLongs)
        {
            if (!ValueRanges.IsValidWizLong(c.Raw, offset))
                w.Add(L.F("The {0} data is not in the right form (each word should be 0–9,999 but they are {1}, {2}, {3}). The screen shows the value rounded into range.",
                    name, c.Word(offset), c.Word(offset + 2), c.Word(offset + 4)));
        }

        for (int i = 0; i < 6; i++)
        {
            if (c.GetAttribute(i) > 18)
                w.Add(L.F("{0} is over 18 ({1}).", GameNames.Attributes[i], c.GetAttribute(i)));
        }

        var names = scenario.Names;
        if (c.Class is >= 0 and <= 7)
        {
            var (min, align) = ClassRequirements[c.Class];
            var lacking = Enumerable.Range(0, 6).Where(i => c.GetAttribute(i) < min[i])
                .Select(i => L.F("{0} {1} or more", GameNames.Attributes[i], min[i])).ToList();
            if (lacking.Count > 0)
                w.Add(L.F("The attributes do not meet the requirements of {0} ({1}).", names.Class(c.Class), L.Join(lacking)));
            if (c.Alignment is >= 1 and <= 3 && !align[c.Alignment - 1])
                w.Add(L.F("A {0} cannot be {1}.", names.Class(c.Class), names.Alignment(c.Alignment)));
        }

        if (c.Hp > c.HpMax)
            w.Add(L.F("The current HP ({0}) is over the max HP ({1}).", c.Hp, c.HpMax));
        if (c.Level > c.MaxLevel)
            w.Add(L.F("The level ({0}) is over the max level ({1}).", c.Level, c.MaxLevel));
        if (c.Status >= 5 && c.Hp > 0)
            w.Add(L.T("The status is dead or worse, but HP is left."));

        // 経験値がレベルより多いのは、宿屋でまだレベルが上がっていないだけなので警告しない
        if (scenario.Experience is { } table && ExperienceTable.IsValidClass(c.Class) && c.Level > 1)
        {
            int byExp = table.LevelFor(c.Class, c.Experience);
            if (c.Level > byExp)
                w.Add(L.F("Level {0} needs {1:N0} experience, but the experience is {2:N0} (worth Lv {3}).",
                    c.Level, table.RequiredExperience(c.Class, c.Level), c.Experience, byExp));
        }

        CheckItems(c, scenario, w);
        CheckSpells(c, scenario, w);
        return w;
    }

    private static void CheckItems(Character c, ScenarioFile scenario, List<string> w)
    {
        if (c.ItemCount is < 0 or > Character.MaxItems)
        {
            w.Add(L.F("The number of possessions ({0}) is outside 0–8.", c.ItemCount));
            return;
        }

        var equippedPerType = new int[EquipSlotTypes];
        foreach (var (p, i) in c.GetItems().Select((p, i) => (p, i)))
        {
            var item = scenario.ResolveItem(p.ItemIndex);
            if (item == null)
            {
                w.Add(scenario.ItemNumberBase > 0 && scenario.FindItem(p.ItemIndex) != null
                    ? L.F("Possession {0}: 1000 is not added to number {1}. #3 does not treat it as an item, so choose it again.", i + 1, p.ItemIndex)
                    : L.F("Possession {0}: item number {1} is not in the item table.", i + 1, p.ItemIndex));
                continue;
            }
            if (!p.Equipped)
                continue;
            if (!item.CanBeUsedBy(c.Class))
                w.Add(L.F("Possession {0}: a {2} cannot equip {1}.", i + 1, item.Name, scenario.Names.Class(c.Class)));
            if (item.Alignment != 0 && item.Alignment != c.Alignment)
                w.Add(L.F("Possession {0}: {1} is only for {2} alignment (equipping it curses).", i + 1, item.Name, scenario.Names.Alignment(item.Alignment)));
            if (item.Type is >= 0 and < EquipSlotTypes && ++equippedPerType[item.Type] == 2)
                w.Add(L.F("More than one {0} is equipped.", GameNames.ItemTypes[item.Type]));
            if (!item.IsEquipment && item.Type != 6)
                w.Add(L.F("Possession {0}: {1} is not equipment.", i + 1, item.Name));
        }
    }

    private static void CheckSpells(Character c, ScenarioFile scenario, List<string> w)
    {
        if (c.KnowsSpell(0))
            w.Add(L.T("Spell bit 0 (unused) is set."));
        int lastBit = scenario.AllSpells.Select(s => s.Bit).DefaultIfEmpty(0).Max();
        for (int bit = lastBit + 1; bit < Character.SpellBitCount; bit++)
        {
            if (c.KnowsSpell(bit))
                w.Add(L.F("Spell bit {0} (not in the spell table) is set.", bit));
        }
        for (int lv = 1; lv <= 7; lv++)
        {
            if (c.GetMageSpellPoints(lv) > 9 || c.GetPriestSpellPoints(lv) > 9)
            {
                w.Add(L.F("The level {0} spell points are over 9.", lv));
                break;
            }
        }
    }
}
