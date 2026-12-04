using WizRoster.Core;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>#2 and #3, and how the spell name tables are found (reading only). Passes without doing anything if there are no images.</summary>
public class Scenario23Tests
{
    private const string Apple = @"Apple II\";
    private const string Dos = @"PC\WIZDOS\";
    private const string Pc98 = @"NEC PC-9801\";

    /// <summary>The spell name tables can be read from SCENARIO.DATA (on Apple II #3 the tables are in another place than on #1).</summary>
    [Theory]
    [InlineData(Apple + "APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk")]
    [InlineData(Apple + "APL2_Wizardry II - Knight of Diamonds (User Disk).dsk")]
    [InlineData(Apple + "APL2_Wizardry III - Legacy of Llylgamyn (User Disk).dsk")]
    [InlineData(Pc98 + "PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi")]
    public void SpellTable_IsFoundInScenarioData(string path)
    {
        if (!File.Exists(path))
            return;
        var s = RosterDocument.Open(path).Scenario;
        Assert.Equal("SCENARIO.DATA", s.SpellNameSource);
        Assert.Equal(21, s.MageSpells.Count);
        Assert.Equal(29, s.PriestSpells.Count);
        Assert.Equal("HALITO", s.MageSpells[0].Name);
        Assert.Equal(7, s.MageSpells[^1].Level);
        Assert.Equal("KALKI", s.PriestSpells[0].Name);
        Assert.Equal("KADORTO", s.PriestSpells[^1].Name);
        Assert.Equal(7, s.PriestSpells[^1].Level);
    }

    /// <summary>#3 possessions are "1000 + item number" (6502 in SAVE3 is a fighter's full equipment).</summary>
    [Fact]
    public void Wiz3_ResolvesItemNumbersPlus1000()
    {
        string path = Dos + "SAVE3.DSK";
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        var s = doc.Scenario;
        var c = doc.Characters[14];
        Assert.Equal("6502", c.Name);

        var items = c.GetItems();
        Assert.Equal(1028, items[0].ItemIndex);
        Assert.Equal(1000, s.ItemNumberBase);
        Assert.Equal(1028, s.StoredItemNumber(28));
        Assert.Equal("SALLET", s.ResolveItem(1028)!.Name);
        Assert.Equal(new[] { "SALLET", "HEATER+1", "BREASTPLATE+1", "BATTLE AXE+1", "GLOVES OF IRON" },
            items.Select(p => s.ResolveItem(p.ItemIndex)!.Name));
        Assert.All(items, p => Assert.True(s.ResolveItem(p.ItemIndex)!.CanBeUsedBy(c.Class)));

        Assert.DoesNotContain(CharacterRules.Check(c, s), w => w.Contains("is not in the item table"));
        // A number without the added 1000 is not an item and gives a warning. Importing adds 1000
        Assert.Null(s.ResolveItem(28));
        var plain = Character.CreateBlank();
        plain.Name = "TEST";
        plain.SetItems([new Possession(false, false, true, 28), new Possession(false, false, true, 1023)]);
        Assert.Contains(CharacterRules.Check(plain, s), w => w.Contains("1000 is not added"));
        Assert.Equal(1, s.NormalizeItemNumbers(plain));
        Assert.Equal(new[] { 1028, 1023 }, plain.GetItems().Select(p => p.ItemIndex));
        Assert.Equal(0, s.NormalizeItemNumbers(plain));
    }

    [Fact]
    public void Wiz2_PcDosCharactersHaveNoWarnings()
    {
        string path = Dos + "SAVE2.DSK";
        if (!File.Exists(path))
            return;
        var doc = RosterDocument.Open(path);
        Assert.Equal(130, doc.Scenario.Items.Count);
        Assert.Equal(0, doc.Scenario.ItemNumberBase);
        Assert.Equal("KOD'S ARMOR", doc.Scenario.Items[129].Name);
        var active = doc.Characters.Where(c => !c.IsEmpty && c.Status == 0).ToList();
        Assert.NotEmpty(active);
        Assert.All(active, c => Assert.Empty(CharacterRules.Check(c, doc.Scenario)));
    }
}
