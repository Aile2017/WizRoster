using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>The editing form of one item. "(unconfirmed)" marks fields whose meaning has not been checked in the sources.</summary>
internal sealed class ItemEditPanel : RecordEditPanel<ItemDef>
{
    private readonly ScenarioFile _scenario;

    public ItemEditPanel(ScenarioFile scenario)
    {
        _scenario = scenario;
        bool named = scenario.RecordsHaveNames;
        string nameTip = L.T("The item names of this version are in ASCII.KRN, so they cannot be edited here.");
        string none = L.T("None");

        Page(L.T("Basic"));
        Group(L.T("Names"));
        AddText(L.T("Name"), 15, d => d.Name, (d, v) => d with { Name = v }, () => named, nameTip);
        AddText(L.T("Unidentified name"), 15, d => d.UnknownName, (d, v) => d with { UnknownName = v }, () => named, nameTip);

        Group(L.T("Basic"));
        AddCombo(L.T("Type"), Indexed(GameNames.ItemTypes), d => d.Type, (d, v) => d with { Type = v }, width: 100);
        AddCombo(L.T("Alignment"), [new(0, none), .. Enumerable.Range(1, 3).Select(i => new ValueItem(i, $"{i}: {scenario.Names.Alignment(i)}"))],
            d => d.Alignment, (d, v) => d with { Alignment = v }, width: 100,
            tip: L.T("The alignment it is made for. Equipping it in a party of another alignment curses."));
        AddCheck(L.T("Cursed"), d => d.Cursed, (d, v) => d with { Cursed = v });
        AddNumber(L.T("Price"), 0, WizBytes.WizLongMax, d => d.Price, (d, v) => d with { Price = (long)v }, width: 130);

        Group(L.T("Classes that can equip"));
        // The basic classes (fighter, mage, priest, thief) and the elite classes (bishop, samurai, lord, ninja) on two rows
        AddBits(L.T("Class"), Enumerable.Range(0, Math.Min(8, scenario.Names.Classes.Count)).Select(i => scenario.Names.Classes[i]).ToList(),
            d => d.ClassUse, (d, v) => d with { ClassUse = v }, perRow: 4);

        Page(L.T("When equipped"));
        Group(L.T("Effects when equipped"));
        AddNumber(L.T("AC mod"), -32768, 32767, d => d.ArmorMod, (d, v) => d with { ArmorMod = (int)v },
            tip: L.T("Equipping it lowers (improves) AC by this value."));
        AddReadOnlyText("→", d => L.F("AC {0} when equipped", Signed(-d.ArmorMod)));
        AddNumber(L.T("Hit"), -32768, 32767, d => d.HitMod, (d, v) => d with { HitMod = (int)v });
        AddDice(L.T("Damage"), d => new Dice(d.DamageDice, d.DamageSides, d.DamageBonus),
            (d, v) => d with { DamageDice = v.Count, DamageSides = v.Sides, DamageBonus = v.Bonus });
        AddNumber(L.T("Swings"), 0, 32767, d => d.ExtraSwings, (d, v) => d with { ExtraSwings = (int)v }, width: 56);
        AddCheck(L.T("Critical"), d => d.CriticalHit, (d, v) => d with { CriticalHit = v });
        AddNumber(L.T("HP regained"), -32768, 32767, d => d.HealPoints, (d, v) => d with { HealPoints = (int)v },
            tip: L.T("HP regained per step (works just by carrying it)."));

        Page(L.T("When used"));
        Group(L.T("Effects when used"));
        AddCombo(L.T("Spell"), [new(0, $"0: {none}"), .. scenario.AllSpells.OrderBy(s => s.Bit).Select(s => new ValueItem(s.Bit, $"{s.Bit}: {s.Name}"))],
            d => d.SpellPower, (d, v) => d with { SpellPower = v }, width: 170);
        AddCombo(L.T("Special"), [new(-1, $"-1: {none}"), new(0, $"0: {none}"), .. Enumerable.Range(1, 30).Select(i => new ValueItem(i, $"{i}: {GameNames.ItemSpecial(i)}"))],
            d => d.Special, (d, v) => d with { Special = v }, width: 260,
            tip: L.T("The special power when used. See docs/analysis/04-items-and-spells.md 1.1 for the meanings."));
        AddCombo(L.T("Changes into"), [.. scenario.Items.Select(i => new ValueItem(i.Index, $"{i.Index:D3} {i.Name}"))],
            d => d.ChangeTo, (d, v) => d with { ChangeTo = v }, width: 240,
            tip: L.T("The item it changes into after use (0 = BROKEN ITEM)."));
        AddNumber(L.T("Chance %"), 0, 100, d => d.ChangeChance, (d, v) => d with { ChangeChance = (int)v }, width: 56);

        Page(L.T("Targets"));
        Group(L.T("Targets"));
        // The monster classes on two rows of 7 (fighter to mythical, and dragon to enchanted)
        AddBits(L.T("Purposed against"), GameNames.MonsterClasses, d => d.PurposedVs, (d, v) => d with { PurposedVs = v }, perRow: 7);
        AddBits(L.T("Protects against"), GameNames.MonsterClasses, d => d.ProtectVs, (d, v) => d with { ProtectVs = v }, perRow: 7);
        AddBits(L.T("Resists"), GameNames.ResistBits, d => d.ResistVs, (d, v) => d with { ResistVs = v }, perRow: 4);
    }

    protected override IEnumerable<string> Warnings(ItemDef d)
    {
        if (d.DamageDice > 0 && d.DamageSides <= 0)
            yield return L.T("The damage dice have 0 sides. On Apple II, PC-8801 and MSX2 #1 and others, the game may stop with a division by zero when attacking.");
        if (d.ChangeChance > 0 && _scenario.FindItem(d.ChangeTo) == null)
            yield return L.F("There is no item {0} to change into.", d.ChangeTo);
        if (d.SpellPower > 0 && _scenario.FindSpell(d.SpellPower) == null)
            yield return L.F("There is no spell number {0}.", d.SpellPower);
        if (d.IsEquipment && (d.ClassUse & 0xFF) == 0)
            yield return L.T("No class can equip it (nobody can equip it).");
        if (d.ChangeChance is < 0 or > 100)
            yield return L.T("The chance of changing is 0–100.");
    }

    private static IReadOnlyList<ValueItem> Indexed(IReadOnlyList<string> names) =>
        [.. names.Select((n, i) => new ValueItem(i, $"{i}: {n}"))];

    private static string Signed(int v) => v == 0 ? "0" : v.ToString("+0;-0");
}

/// <summary>The editing form of one monster.</summary>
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
        string nameTip = L.T("The monster names of this version are in ASCII.KRN, so they cannot be edited here.");

        Page(L.T("Basic"));
        Group(L.T("Names"));
        AddText(L.T("Name"), 15, d => d.Name, (d, v) => d with { Name = v }, () => named, nameTip);
        AddText(L.T("Plural"), 15, d => d.NamePlural, (d, v) => d with { NamePlural = v }, () => named, nameTip);
        AddText(L.T("Unidentified name"), 15, d => d.UnknownName, (d, v) => d with { UnknownName = v }, () => named, nameTip);
        AddText(L.T("Unidentified plural"), 15, d => d.UnknownNamePlural, (d, v) => d with { UnknownNamePlural = v }, () => named, nameTip);

        Group(L.T("Basic"));
        AddCombo(L.T("Monster class"), [.. GameNames.MonsterClasses.Select((n, i) => new ValueItem(i, $"{i}: {n}"))],
            d => d.Class, (d, v) => d with { Class = v }, width: 130);
        AddNumber("AC", -32768, 32767, d => d.ArmorClass, (d, v) => d with { ArmorClass = (int)v }, width: 64);
        AddNumber(L.T("Picture number"), 0, 32767, d => d.Picture, (d, v) => d with { Picture = (int)v }, width: 64,
            tip: L.T("The numbering differs by platform (docs/analysis/08-monsters.md chapter 3)."));
        AddDice(L.T("Group size"), d => d.GroupSize, (d, v) => d with { GroupSize = v }, unconfirmed: true);
        AddDice("HP", d => d.HitPoints, (d, v) => d with { HitPoints = v }, unconfirmed: true);

        Page(L.T("Attacks"));
        Group(L.T("Attacks"));
        AddNumber(L.T("Count"), 0, MonsterDef.MaxAttacks, d => d.AttackCount, (d, v) => d with { AttackCount = (int)v }, width: 50);
        for (int i = 0; i < MonsterDef.MaxAttacks; i++)
        {
            int k = i;
            AddDice($"{k + 1}", d => d.AttackDice[k], (d, v) => d with { AttackDice = Replace(d.AttackDice, k, v) }, enabled: d => k < d.AttackCount);
        }

        Page(L.T("Spells and traits"));
        Group(L.T("Spells and breath"));
        AddNumber(L.T("Mage spell Lv"), 0, 7, d => d.MageSpellLevel, (d, v) => d with { MageSpellLevel = (int)v }, width: 50);
        AddNumber(L.T("Priest spell Lv"), 0, 7, d => d.PriestSpellLevel, (d, v) => d with { PriestSpellLevel = (int)v }, width: 50);
        AddCombo(L.T("Breath"), [.. GameNames.Breaths.Select((n, i) => new ValueItem(i, $"{i}: {n}"))],
            d => d.Breath, (d, v) => d with { Breath = v }, width: 130);
        AddNumber(L.T("Spell resistance %"), 0, 100, d => d.SpellResistance, (d, v) => d with { SpellResistance = (int)v }, width: 56);

        Group(L.T("Other"));
        AddNumber(L.T("Level drain"), 0, 32767, d => d.LevelDrain, (d, v) => d with { LevelDrain = (int)v }, width: 56);
        AddNumber(L.T("HP regained"), -32768, 32767, d => d.HealPoints, (d, v) => d with { HealPoints = (int)v }, unconfirmed: true, width: 56);
        AddNumber(L.T("Encounter limit"), -32768, 32767, d => d.Unique, (d, v) => d with { Unique = (int)v }, unconfirmed: true, width: 64,
            tip: L.T("-1 = no limit."));

        Group(L.T("Resistances and special abilities"));
        AddBits(L.T("Resists"), GameNames.ResistBits, d => d.ResistBits, (d, v) => d with { ResistBits = v }, perRow: 4);
        AddBits(L.T("Special abilities"), GameNames.MonsterSpecials, d => d.SpecialBits, (d, v) => d with { SpecialBits = v }, perRow: 4);

        Page(L.T("Partners and rewards"));
        Group(L.T("Partners and rewards"));
        AddCombo(L.T("Partner"), [.. scenario.Monsters.Select(m => new ValueItem(m.Index, $"{m.Index:D3} {m.Name}"))],
            d => d.Team, (d, v) => d with { Team = v }, unconfirmed: true, width: 220);
        AddNumber(L.T("Chance %"), 0, 100, d => d.TeamPercent, (d, v) => d with { TeamPercent = (int)v }, unconfirmed: true, width: 56);
        var rewards = scenario.Rewards.Select(r => new ValueItem(r.Index, RewardLabel(r))).ToList();
        _reward1 = AddCombo(L.T("Reward (wandering)"), rewards, d => d.Reward1, (d, v) => d with { Reward1 = v }, width: 250,
            tip: L.T("The reward table when met wandering (on squares that are not rooms, etc.)."));
        _reward2 = AddCombo(L.T("Reward (room)"), rewards, d => d.Reward2, (d, v) => d with { Reward2 = v }, width: 250,
            tip: L.T("The reward table for rooms and fixed-square battles."));

    }

    protected override IEnumerable<string> Warnings(MonsterDef d)
    {
        for (int i = 0; i < d.AttackCount && i < MonsterDef.MaxAttacks; i++)
        {
            var dice = d.AttackDice[i];
            if (dice.Count > 0 && dice.Sides <= 0)
                yield return L.F("The dice of attack {0} have 0 sides. When it hits, the game stops with a division by zero on Apple II, PC-8801 and MSX2 #1 and others (the same cause as the MAELIFIC freeze).", i + 1);
        }
        if (d.HitPoints.Count > 0 && d.HitPoints.Sides <= 0)
            yield return L.T("The HP dice have 0 sides.");
        if (d.Reward1 < 0 || d.Reward1 >= _scenario.Rewards.Count)
            yield return L.F("There is no reward table (wandering) {0} (0–{1}).", d.Reward1, _scenario.Rewards.Count - 1);
        if (d.Reward2 < 0 || d.Reward2 >= _scenario.Rewards.Count)
            yield return L.F("There is no reward table (room) {0} (0–{1}).", d.Reward2, _scenario.Rewards.Count - 1);
        if (d.TeamPercent > 0 && (d.Team < 0 || d.Team >= _scenario.Monsters.Count))
            yield return L.F("There is no partner monster {0}.", d.Team);
        if (!_pictureExists(d.Picture))
            yield return L.F("There is no picture number {0}.", d.Picture);
    }

    /// <summary>After a reward table is edited, rebuilds the descriptions of the choices (Load and choose again afterwards).</summary>
    public void RefreshRewardLabels()
    {
        // Put it into the not-loaded state before replacing (so replacing does not change the definition)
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
        string g = gold == null ? "" : gold.GoldRange() is var (min, max) ? " " + L.F("Gold {0:N0}–{1:N0}", min, max) : "";
        int items = r.Entries.Count(e => e.IsItem);
        return $"{r.Index}: {(r.HasChest ? L.T("Chest") : L.T("No chest"))}{g}{(items > 0 ? L.F(" + {0} item rows", items) : "")}";
    }

    private static IReadOnlyList<Dice> Replace(IReadOnlyList<Dice> dice, int index, Dice value)
    {
        var copy = dice.ToArray();
        copy[index] = value;
        return copy;
    }
}
