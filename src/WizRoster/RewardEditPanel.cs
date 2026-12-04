using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// The editing form of one reward table. Up to 9 rows; only the fields that fit the kind (gold or item) are shown.
/// The formulas are in docs/analysis/09-encounters-and-rewards.md.
/// </summary>
internal sealed class RewardEditPanel : RecordEditPanel<RewardDef>
{
    private readonly ScenarioFile _scenario;

    public RewardEditPanel(ScenarioFile scenario)
    {
        _scenario = scenario;

        Page(L.T("Chest and traps"));
        Group(L.T("Chest"));
        AddCheck(L.T("Has a chest"), d => d.HasChest, (d, v) => d with { HasChest = v });
        AddNumber(L.T("Rows"), 0, RewardDef.MaxEntries, d => d.Entries.Count, (d, v) => d with { Entries = ResizeRows(d.Entries, (int)v) },
            tip: L.T("Rows removed by lowering this come back only with Revert."), width: 56);
        Group(L.T("Possible traps"));
        AddBits(L.T("Traps"), GameNames.ChestTraps, d => d.TrapBits, (d, v) => d with { TrapBits = v }, perRow: 3);

        for (int i = 0; i < RewardDef.MaxEntries; i++)
        {
            if (i % 3 == 0)
                Page(L.F("Rows {0}–{1}", i + 1, i + 3));
            AddEntry(i);
        }
    }

    private void AddEntry(int i)
    {
        Group(L.F("Row {0}", i + 1));

        RewardEntry Get(RewardDef d) => i < d.Entries.Count ? d.Entries[i] : RewardEntry.Default;
        RewardDef Set(RewardDef d, Func<RewardEntry, RewardEntry> change)
        {
            if (i >= d.Entries.Count)
                return d;
            var entries = d.Entries.ToArray();
            entries[i] = change(entries[i]);
            return d with { Entries = entries };
        }

        var percent = AddNumber(L.T("Chance %"), -32768, 32767, d => Get(d).Percent, (d, v) => Set(d, e => e with { Percent = (int)v }), width: 56);
        AddCombo(L.T("Type"), [new(0, L.T("Gold")), new(1, L.T("Item"))], d => Get(d).IsItem ? 1 : 0,
            (d, v) => Set(d, e => e with { IsItem = v != 0 }), width: 90);

        // Gold: (A d B + C) × D × (E d F + G)
        var gold1 = AddDice(L.T("Gold"), d => new Dice(Get(d).A, Get(d).B, Get(d).C),
            (d, v) => Set(d, e => e with { A = v.Count, B = v.Sides, C = v.Bonus }));
        var multiplier = AddNumber(L.T("× multiplier"), -32768, 32767, d => Get(d).D, (d, v) => Set(d, e => e with { D = (int)v }));
        var gold2 = AddDice("×", d => new Dice(Get(d).E, Get(d).F, Get(d).G),
            (d, v) => Set(d, e => e with { E = v.Count, F = v.Sides, G = v.Bonus }));

        // Item: A + B × number of upgrades + random mod D. Upgrades go on, up to C times, while 1d100 is E or less
        var first = AddNumber(L.T("First item number"), -32768, 32767, d => Get(d).A, (d, v) => Set(d, e => e with { A = (int)v }));
        AddReadOnlyText("→", d => _scenario.FindItem(Get(d).A) is { } it ? it.Name : L.T("(no such number)"));
        var range = AddNumber(L.T("Candidates"), -32768, 32767, d => Get(d).D, (d, v) => Set(d, e => e with { D = (int)v }), width: 56);
        var upgrade = AddNumber(L.T("Upgrade %"), -32768, 32767, d => Get(d).E, (d, v) => Set(d, e => e with { E = (int)v }), width: 56);
        var times = AddNumber(L.T("Max times"), -32768, 32767, d => Get(d).C, (d, v) => Set(d, e => e with { C = (int)v }), width: 56);
        var step = AddNumber(L.T("Numbers per upgrade"), -32768, 32767, d => Get(d).B, (d, v) => Set(d, e => e with { B = (int)v }));

        // Each field is in a "label + input" container, so the containers are shown or hidden
        Control group = percent.Parent!.Parent!;
        Control box = group.Parent!;
        Control[] gold = [gold1, multiplier.Parent!, gold2];
        Control[] items = [first.Parent!, group.Controls[group.Controls.IndexOf(first.Parent!) + 1], range.Parent!, upgrade.Parent!, times.Parent!, step.Parent!];
        OnLoad(d =>
        {
            bool used = i < d.Entries.Count;
            box.Visible = used;
            bool isItem = used && d.Entries[i].IsItem;
            foreach (var c in gold)
                c.Visible = !isItem;
            foreach (var c in items)
                c.Visible = isItem;
        });
    }

    private static IReadOnlyList<RewardEntry> ResizeRows(IReadOnlyList<RewardEntry> entries, int count) =>
        [.. entries.Take(count), .. Enumerable.Repeat(RewardEntry.Default, Math.Max(0, count - entries.Count))];

    protected override IEnumerable<string> Warnings(RewardDef d)
    {
        int count = _scenario.Items.Count;
        for (int i = 0; i < d.Entries.Count; i++)
        {
            var e = d.Entries[i];
            string row = L.F("Row {0}", i + 1) + ": ";
            if (e.Percent is < 0 or > 100)
                yield return row + L.T("The chance is 0–100.");
            if (!e.IsItem)
            {
                if ((e.A > 0 && e.B <= 0) || (e.E > 0 && e.F <= 0))
                    yield return row + L.T("The dice have 0 or fewer sides. The game may stop with a division by zero.");
                continue;
            }
            long last = e.A + (long)e.B * Math.Max(e.C, 0) + Math.Max(e.D, 1) - 1;
            if (e.A < 0 || e.A >= count || last >= count || last < 0)
                yield return row + L.F("The item number can go outside 0–{0} (up to {1}).", count - 1, last);
        }
    }
}
