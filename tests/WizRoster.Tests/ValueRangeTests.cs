using WizRoster.Core;
using WizRoster.Core.IO;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

public class ValueRangeTests
{
    private const string Pc98 = @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";

    private static CharacterFile.CharacterDto ValidDto() => CharacterFile.ToDto(Character.CreateNew("TEST"), null);

    [Fact]
    public void Json_ValidValuesAreAccepted()
    {
        var dto = ValidDto();
        dto.Level = ValueRanges.IntegerMax;
        dto.ArmorClass = -10;
        dto.Gold = WizBytes.WizLongMax;
        var c = CharacterFile.FromDto(dto);
        Assert.Equal(ValueRanges.IntegerMax, c.Level);
        Assert.Equal(-10, c.ArmorClass);
        Assert.Equal(WizBytes.WizLongMax, c.Gold);
    }

    [Fact]
    public void Json_OutOfRangeValuesAreAllReported()
    {
        var dto = ValidDto();
        dto.Level = 40000;
        dto.Hp = -1;
        dto.Gold = WizBytes.WizLongMax + 1;
        dto.Attributes[0] = 32;
        dto.MageSpellPoints[0] = 10;
        dto.Name = "TOO LONG NAME 1234";

        var ex = Assert.Throws<InvalidDataException>(() => CharacterFile.FromDto(dto));
        Assert.Contains("Level 40,000", ex.Message);
        Assert.Contains("HP -1", ex.Message);
        Assert.Contains("Gold", ex.Message);
        Assert.Contains("Attribute Strength 32", ex.Message);
        Assert.Contains("Mage spell points Lv1 10", ex.Message);
        Assert.Contains("Name", ex.Message);
    }

    /// <summary>Extra は「その他」に出している位置だけ。名前など、ほかの位置は書き換えさせない。</summary>
    [Fact]
    public void Json_ExtraOnlyAllowsKnownOffsets()
    {
        var dto = ValidDto();
        dto.Extra["+0"] = 5;
        var ex = Assert.Throws<InvalidDataException>(() => CharacterFile.FromDto(dto));
        Assert.Contains("+0", ex.Message);

        dto = ValidDto();
        dto.Extra["+182"] = 40000; // SWINGCNT は符号付き
        Assert.Throws<InvalidDataException>(() => CharacterFile.FromDto(dto));

        dto = ValidDto();
        dto.Extra["+190"] = 0xFFFF; // ビット列は 0〜65535
        Assert.Equal(0xFFFF, CharacterFile.FromDto(dto).Word(190));
    }

    [Fact]
    public void Rules_WarnAboutOutOfRangeDataOnDisk()
    {
        if (!File.Exists(Pc98))
            return;
        var scenario = RosterDocument.Open(Pc98).Scenario;

        var c = Character.CreateNew("TEST");
        c.SetWord(Character.OffLevel, 40000);
        c.SetWord(Character.OffGold, 12345); // 1 ワード目が 9,999 を超えている
        var warnings = CharacterRules.Check(c, scenario);

        Assert.Contains(warnings, w => w.Contains("The Level value 40,000 is out of range") && w.Contains("-25,536"));
        Assert.Contains(warnings, w => w.Contains("The Gold data is not in the right form"));

        var ok = Character.CreateNew("TEST");
        Assert.DoesNotContain(CharacterRules.Check(ok, scenario), w => w.Contains("is out of range (0–") || w.Contains("not in the right form"));
    }
}
