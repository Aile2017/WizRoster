using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// 宝の表 1 件の編集フォーム。行は 9 つまでで、種類(ゴールド・アイテム)に合う欄だけを出す。
/// 式は docs/analysis/09-encounters-and-rewards.md。
/// </summary>
internal sealed class RewardEditPanel : RecordEditPanel<RewardDef>
{
    private readonly ScenarioFile _scenario;

    public RewardEditPanel(ScenarioFile scenario)
    {
        _scenario = scenario;

        Page("宝箱と罠");
        Group("宝箱");
        AddCheck("宝箱あり", d => d.HasChest, (d, v) => d with { HasChest = v });
        AddNumber("行の数", 0, RewardDef.MaxEntries, d => d.Entries.Count, (d, v) => d with { Entries = ResizeRows(d.Entries, (int)v) },
            tip: "減らした行の内容は、「元に戻す」以外では戻りません。", width: 56);
        Group("罠の候補");
        AddBits("罠", GameNames.ChestTraps, d => d.TrapBits, (d, v) => d with { TrapBits = v }, perRow: 3);

        for (int i = 0; i < RewardDef.MaxEntries; i++)
        {
            if (i % 3 == 0)
                Page($"行 {i + 1}〜{i + 3}");
            AddEntry(i);
        }
    }

    private void AddEntry(int i)
    {
        Group($"行 {i + 1}");

        RewardEntry Get(RewardDef d) => i < d.Entries.Count ? d.Entries[i] : RewardEntry.Default;
        RewardDef Set(RewardDef d, Func<RewardEntry, RewardEntry> change)
        {
            if (i >= d.Entries.Count)
                return d;
            var entries = d.Entries.ToArray();
            entries[i] = change(entries[i]);
            return d with { Entries = entries };
        }

        var percent = AddNumber("確率 %", -32768, 32767, d => Get(d).Percent, (d, v) => Set(d, e => e with { Percent = (int)v }), width: 56);
        AddCombo("種類", [new(0, "ゴールド"), new(1, "アイテム")], d => Get(d).IsItem ? 1 : 0,
            (d, v) => Set(d, e => e with { IsItem = v != 0 }), width: 90);

        // ゴールド: (A d B + C) × D × (E d F + G)
        var gold1 = AddDice("ゴールド", d => new Dice(Get(d).A, Get(d).B, Get(d).C),
            (d, v) => Set(d, e => e with { A = v.Count, B = v.Sides, C = v.Bonus }));
        var multiplier = AddNumber("× 倍率", -32768, 32767, d => Get(d).D, (d, v) => Set(d, e => e with { D = (int)v }));
        var gold2 = AddDice("×", d => new Dice(Get(d).E, Get(d).F, Get(d).G),
            (d, v) => Set(d, e => e with { E = v.Count, F = v.Sides, G = v.Bonus }));

        // アイテム: A + B × 格上げの回数 + 乱数 mod D。格上げは 1d100 が E 以下のあいだ C 回まで
        var first = AddNumber("最初のアイテム番号", -32768, 32767, d => Get(d).A, (d, v) => Set(d, e => e with { A = (int)v }));
        AddReadOnlyText("→", d => _scenario.FindItem(Get(d).A) is { } it ? it.Name : "(ない番号)");
        var range = AddNumber("候補の数", -32768, 32767, d => Get(d).D, (d, v) => Set(d, e => e with { D = (int)v }), width: 56);
        var upgrade = AddNumber("格上げ %", -32768, 32767, d => Get(d).E, (d, v) => Set(d, e => e with { E = (int)v }), width: 56);
        var times = AddNumber("最大回数", -32768, 32767, d => Get(d).C, (d, v) => Set(d, e => e with { C = (int)v }), width: 56);
        var step = AddNumber("1 回で進む番号", -32768, 32767, d => Get(d).B, (d, v) => Set(d, e => e with { B = (int)v }));

        // 欄は「見出し + 入力」の入れ物に入っているので、入れ物ごと出し分ける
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
            string row = $"行 {i + 1}: ";
            if (e.Percent is < 0 or > 100)
                yield return row + "確率は 0〜100 です。";
            if (!e.IsItem)
            {
                if ((e.A > 0 && e.B <= 0) || (e.E > 0 && e.F <= 0))
                    yield return row + "ダイスの面数が 0 以下です。ゲームが 0 除算で止まるおそれがあります。";
                continue;
            }
            long last = e.A + (long)e.B * Math.Max(e.C, 0) + Math.Max(e.D, 1) - 1;
            if (e.A < 0 || e.A >= count || last >= count || last < 0)
                yield return row + $"アイテムの番号が 0〜{count - 1} の外に出ることがあります(最大 {last})。";
        }
    }
}
