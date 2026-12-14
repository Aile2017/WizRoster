using WizRoster.Core;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>Editing and saving items and monsters. Checked on copies of local real images when available.</summary>
public class RecordEditTests
{
    private const string Pc98 = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";
    private const string PcDos = @"PC\WIZDOS\WIZ1.DSK";

    private static string Copy(string path)
    {
        TestMedia.RequireFile(path);
        string temp = Path.Combine(Path.GetTempPath(), $"wizroster_{Guid.NewGuid():N}{Path.GetExtension(path)}");
        File.Copy(path, temp);
        File.SetAttributes(temp, FileAttributes.Normal); // so it can be deleted even if the original is read-only
        return temp;
    }

    private static int DifferentBytes(string a, string b)
    {
        byte[] x = File.ReadAllBytes(a), y = File.ReadAllBytes(b);
        Assert.Equal(x.Length, y.Length);
        return Enumerable.Range(0, x.Length).Count(i => x[i] != y[i]);
    }

    [MediaFact]
    public void EditItem_SavesOnlyTheChangedBytes()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var item = doc.Scenario.Items[86];
            Assert.False(doc.IsAnyDirty);

            doc.Scenario.SetItem(86, item with { Price = 12345, Name = "MURAMASA BLADE", DamageSides = 12, Cursed = true });
            Assert.True(doc.Scenario.IsItemDirty(86));
            Assert.True(doc.IsAnyDirty);
            Assert.Equal(12345, doc.Scenario.Items[86].Price);

            doc.Save(backup: false);
            Assert.False(doc.IsAnyDirty);

            var again = RosterDocument.Open(temp).Scenario.Items[86];
            Assert.Equal((12345L, 12, true), (again.Price, again.DamageSides, again.Cursed));
            Assert.Equal(item.ArmorMod, again.ArmorMod);
            Assert.Equal(item.SpellPower, again.SpellPower);
            // Of the price (up to 6 bytes), sides (2 bytes) and cursed (2 bytes), only the bytes whose value changed
            Assert.InRange(DifferentBytes(Pc98, temp), 1, 8);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void EditReward_SavesOnlyTheChangedBytes()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var reward = doc.Scenario.Rewards.First(r => r.Entries.Any(e => e.IsItem));
            int row = reward.Entries.ToList().FindIndex(e => e.IsItem);

            // Replacing with the same contents is not a change
            doc.Scenario.SetReward(reward.Index, reward with { Entries = reward.Entries.ToArray() });
            Assert.False(doc.IsAnyDirty);

            var entries = reward.Entries.ToArray();
            entries[row] = entries[row] with { Percent = entries[row].Percent ^ 1 };
            doc.Scenario.SetReward(reward.Index, reward with { Entries = entries, TrapBits = reward.TrapBits ^ 2 });
            Assert.True(doc.Scenario.IsRewardDirty(reward.Index));
            Assert.True(doc.IsAnyDirty);
            doc.Save(backup: false);
            Assert.False(doc.IsAnyDirty);

            var again = RosterDocument.Open(temp).Scenario.Rewards[reward.Index];
            Assert.Equal(entries, again.Entries);
            Assert.Equal(reward.TrapBits ^ 2, again.TrapBits);
            Assert.Equal(2, DifferentBytes(Pc98, temp));
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void EditReward_AddAndRemoveRows()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var reward = doc.Scenario.Rewards.First(r => r.Entries.Count is > 0 and < RewardDef.MaxEntries);
            var added = new RewardEntry(50, true, 5, 1, 2, 3, 10, 0, 0);
            doc.Scenario.SetReward(reward.Index, reward with { Entries = [.. reward.Entries, added] });
            doc.Save(backup: false);

            var again = RosterDocument.Open(temp);
            var longer = again.Scenario.Rewards[reward.Index];
            Assert.Equal(reward.Entries.Count + 1, longer.Entries.Count);
            Assert.Equal(added, longer.Entries[^1]);

            again.Scenario.SetReward(reward.Index, longer with { Entries = reward.Entries });
            again.Save(backup: false);
            Assert.Equal(reward.Entries, RosterDocument.Open(temp).Scenario.Rewards[reward.Index].Entries);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void EditMonster_AttacksAndRewards()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var maelific = doc.Scenario.Monsters.First(m => m.Name == "MAELIFIC");
            Assert.NotEqual(new Dice(1, 4, 0), maelific.Attacks[1]); // the original value differs between local images

            var dice = maelific.AttackDice.ToArray();
            dice[1] = new Dice(1, 4, 0);
            doc.Scenario.SetMonster(maelific.Index, maelific with { AttackDice = dice, Reward2 = 17 });
            doc.Save(backup: false);

            var again = RosterDocument.Open(temp).Scenario.Monsters[maelific.Index];
            Assert.Equal(new Dice(1, 4, 0), again.Attacks[1]);
            Assert.Equal(17, again.Reward2);
            Assert.Equal(maelific.HitPoints, again.HitPoints);
            Assert.Equal(maelific.Name, again.Name);

            // With 3 attacks, the first 3 dice are used (the other dice keep their original values)
            doc = RosterDocument.Open(temp);
            doc.Scenario.SetMonster(maelific.Index, again with { AttackCount = 3 });
            Assert.Equal(3, doc.Scenario.Monsters[maelific.Index].Attacks.Count);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void Revert_RestoresTheSavedRecord()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var item = doc.Scenario.Items[1];
            doc.Scenario.SetItem(1, item with { Price = 1 });
            doc.Scenario.SetMonster(0, doc.Scenario.Monsters[0] with { ArmorClass = -5 });
            Assert.True(doc.IsScenarioDirty);

            doc.Scenario.RevertItem(1);
            Assert.Equal(item.Price, doc.Scenario.Items[1].Price);
            Assert.True(doc.IsScenarioDirty); // the monster change is still there
            doc.Scenario.RevertAllRecords();
            Assert.False(doc.IsAnyDirty);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void FailedSave_KeepsRecordEditsDirty()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            var item = doc.Scenario.Items[1];
            doc.Scenario.SetItem(1, item with { Price = item.Price + 1 });
            string missingPath = Path.Combine(Path.GetDirectoryName(temp)!, "missing", "image.fdi");

            Assert.Throws<DirectoryNotFoundException>(() => doc.Save(missingPath, backup: false));
            Assert.True(doc.IsScenarioDirty);
            Assert.Equal(item.Price + 1, doc.Scenario.Items[1].Price);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void RecordsWithoutNames_KeepNamesFromKrn_AndDoNotWriteThem()
    {
        string temp = Copy(PcDos);
        try
        {
            var doc = RosterDocument.Open(temp);
            Assert.False(doc.Scenario.RecordsHaveNames);
            var item = doc.Scenario.Items[86];
            // Changing the name is not written to the record in the versions without names (no change)
            doc.Scenario.SetItem(86, item with { Name = "OTHER" });
            Assert.False(doc.Scenario.IsItemDirty(86));
            doc.Scenario.SetItem(86, item with { Price = item.Price + 1 });
            doc.Save(backup: false);
            Assert.Equal(item.Price + 1, RosterDocument.Open(temp).Scenario.Items[86].Price);
            Assert.Equal(item.Name, RosterDocument.Open(temp).Scenario.Items[86].Name);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [MediaFact]
    public void BoltacStockEdits_AreNotOverwrittenByRecordSave()
    {
        string temp = Copy(Pc98);
        try
        {
            var doc = RosterDocument.Open(temp);
            int before = doc.BoltacStock[1];
            doc.BoltacStock[1] = before == 7 ? 8 : 7;
            doc.Scenario.SetItem(1, doc.Scenario.Items[1] with { Price = 99 });
            doc.Save(backup: false);
            var again = RosterDocument.Open(temp);
            Assert.Equal(before == 7 ? 8 : 7, again.BoltacStock[1]);
            Assert.Equal(99, again.Scenario.Items[1].Price);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
