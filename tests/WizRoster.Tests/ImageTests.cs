using WizRoster.Core;
using WizRoster.Core.IO;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>
/// Tests on the local real images. They pass without doing anything if there are no images.
/// The local images change as they are played and edited, so character names and values are not compared with fixed values.
/// The locations can be changed with the environment variables WIZROSTER_PC98 / WIZROSTER_APPLE2.
/// </summary>
public class ImageTests : IDisposable
{
    private static readonly string Pc98Image = Environment.GetEnvironmentVariable("WIZROSTER_PC98")
        ?? @"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi";

    private static readonly string AppleImage = Environment.GetEnvironmentVariable("WIZROSTER_APPLE2")
        ?? @"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk";

    private static readonly string PcDosImage = Environment.GetEnvironmentVariable("WIZROSTER_PCDOS")
        ?? @"PC\WIZDOS\SAVE1.DSK";

    private static readonly string MsxDir = Environment.GetEnvironmentVariable("WIZROSTER_MSX")
        ?? @"MSX";

    private static string MsxImage(string kind) =>
        Path.Combine(MsxDir, $"MSX_Wizardry I - Proving Grounds of the Mad Overlord ({kind} Disk).dsk");

    private static readonly string Pc88Image = Environment.GetEnvironmentVariable("WIZROSTER_PC88")
        ?? @"NEC PC-8801\PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88";

    private readonly string _tempDir = Directory.CreateTempSubdirectory("wizroster-test").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private string? CopyImage(string source)
    {
        if (!File.Exists(source))
            return null;
        string dest = Path.Combine(_tempDir, Path.GetFileName(source));
        File.Copy(source, dest);
        return dest;
    }

    [Fact]
    public void Pc98_ReadsMasterData()
    {
        string? path = CopyImage(Pc98Image);
        if (path == null)
            return;

        var doc = RosterDocument.Open(path);
        var s = doc.Scenario;

        Assert.Equal("PC-98 FDI", doc.Image.FormatName);
        Assert.Equal(20, s.CharacterCount);
        Assert.Equal(101, s.Items.Count);
        Assert.Equal("LONG SWORD", s.Items[1].Name);
        Assert.Equal(8, s.Items[1].DamageSides);
        Assert.Equal(21, s.MageSpells.Count);
        Assert.Equal(29, s.PriestSpells.Count);
        Assert.Equal("HALITO", s.MageSpells[0].Name);
        Assert.Equal(1, s.MageSpells[0].Bit);
        Assert.Equal(7, s.MageSpells[20].Level);
        Assert.Equal("KALKI", s.PriestSpells[0].Name);
        Assert.Equal(22, s.PriestSpells[0].Bit);
        Assert.Equal(7, s.PriestSpells[28].Level);
        // The item's SPELLPWR and the spell bit are the same number (ROD OF FLAME = MAHALITO)
        Assert.Equal("MAHALITO", s.FindSpell(s.Items[61].SpellPower)?.Name);
    }

    [Fact]
    public void Pc98_SaveRoundTripChangesOnlyTheCharacter()
    {
        string? path = CopyImage(Pc98Image);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        var c = doc.Characters[0];
        Assert.False(c.IsEmpty);
        c.Gold = 123_456_789;
        c.SetAttribute(4, 17);
        Assert.True(doc.IsDirty(0));
        string? backup = doc.Save();

        Assert.NotNull(backup);
        Assert.Equal(before, File.ReadAllBytes(backup!));
        Assert.False(doc.IsDirty(0));

        byte[] after = File.ReadAllBytes(path);
        Assert.Equal(before.Length, after.Length);
        int recordStart = 82432; // slot 0
        for (int i = 0; i < before.Length; i++)
        {
            if (i < recordStart || i >= recordStart + Character.RecordSize)
                Assert.True(before[i] == after[i], $"Byte {i} changed.");
        }

        var reopened = RosterDocument.Open(path).Characters[0];
        Assert.Equal(123_456_789, reopened.Gold);
        Assert.Equal(17, reopened.GetAttribute(4));
    }

    [Fact]
    public void Pc98_SaveWithoutChangesKeepsFileIdentical()
    {
        string? path = CopyImage(Pc98Image);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);
        RosterDocument.Open(path).Save(backup: false);
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void Apple2_ReadsRoster()
    {
        string? path = CopyImage(AppleImage);
        if (path == null)
            return;

        var doc = RosterDocument.Open(path);
        Assert.Equal(20, doc.Scenario.CharacterCount);
        Assert.Equal("MURAMASA BLADE", doc.Scenario.Items[86].Name);
        Assert.Equal("STYX", doc.Characters[6].Name);
        Assert.Equal(3, doc.Characters[6].Race);
        Assert.Equal(154_647, doc.Characters[6].Experience);
    }

    [Fact]
    public void PcDos_ReadsNamesFromKrn()
    {
        string? path = CopyImage(PcDosImage);
        if (path == null)
            return;

        var doc = RosterDocument.Open(path);
        var s = doc.Scenario;
        Assert.Equal(46, s.ItemRecordSize);
        Assert.Equal("ASCII.KRN", s.ItemNameSource);
        Assert.Equal("ASCII.KRN", s.SpellNameSource);
        Assert.Equal(101, s.Items.Count);
        Assert.Equal("LONG SWORD", s.Items[1].Name);
        Assert.Equal("SWORD", s.Items[1].UnknownName);
        Assert.Equal(8, s.Items[1].DamageSides);
        Assert.Equal("MURAMASA BLADE!", s.Items[86].Name);
        Assert.Equal("POTION OF DIOS", s.Items[15].Name);
        Assert.NotNull(s.Items[15].NameNote);

        Assert.Equal(21, s.MageSpells.Count);
        Assert.Equal(29, s.PriestSpells.Count);
        Assert.Equal("HALITO", s.MageSpells[0].Name);
        Assert.Equal(1, s.MageSpells[0].Level);
        Assert.Equal("TILTOWAIT", s.MageSpells[20].Name);
        Assert.Equal(7, s.MageSpells[20].Level);
        Assert.Equal("KALKI", s.PriestSpells[0].Name);
        Assert.Equal(22, s.PriestSpells[0].Bit);
        Assert.Equal(1, s.PriestSpells[0].Level);
        Assert.Equal("KADORTO", s.PriestSpells[28].Name);
        Assert.Equal(7, s.PriestSpells[28].Level);

        Assert.False(doc.Characters[0].IsEmpty);
    }

    [Fact]
    public void PcDos_SaveChangesOnlyTheCharacter()
    {
        string? path = CopyImage(PcDosImage);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        doc.Characters[0].Gold = 9999;
        doc.Save(backup: false);

        byte[] after = File.ReadAllBytes(path);
        const int recordStart = 120832; // slot 0 of SAVE1.DSK
        for (int i = 0; i < before.Length; i++)
        {
            if (i < recordStart || i >= recordStart + Character.RecordSize)
                Assert.True(before[i] == after[i], $"Byte {i} changed.");
        }
        Assert.Equal(9999, RosterDocument.Open(path).Characters[0].Gold);
    }

    /// <summary>The Game Disk keeps a copy of an old directory, so the right one must be chosen.</summary>
    [Fact]
    public void Msx_GameDisk_SkipsStaleDirectory()
    {
        string? path = CopyImage(MsxImage("Game"));
        if (path == null)
            return;

        var doc = RosterDocument.Open(path);
        Assert.Equal(20, doc.Scenario.CharacterCount);
        Assert.Equal(new[] { "F1", "F2", "F3", "P1", "M1", "T1" }, doc.Characters.Take(6).Select(c => c.Name));
        Assert.Equal("SCENARIO.DATA", doc.Scenario.SpellNameSource);
        Assert.Equal("HALITO", doc.Scenario.MageSpells[0].Name);
        Assert.Equal(21, doc.Scenario.MageSpells.Count);
    }

    /// <summary>The start of the spell name table on the User Disk is broken, so the names are read from ASCII.KRN.</summary>
    [Fact]
    public void Msx_UserDisk_FallsBackToKrnForDamagedSpellTable()
    {
        string? path = CopyImage(MsxImage("User"));
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        var s = doc.Scenario;
        Assert.Equal("SCENARIO.DATA", s.ItemNameSource);
        Assert.Equal("ASCII.KRN", s.SpellNameSource);
        Assert.Equal(21, s.MageSpells.Count);
        Assert.Equal(29, s.PriestSpells.Count);
        Assert.Equal("HALITO", s.MageSpells[0].Name);
        Assert.Equal("MOGREF", s.MageSpells[1].Name);
        Assert.False(doc.Characters[0].IsEmpty);

        doc.Characters[0].Gold = 4321;
        doc.Save(backup: false);
        byte[] after = File.ReadAllBytes(path);
        const int recordStart = 500736; // slot 0
        for (int i = 0; i < before.Length; i++)
        {
            if (i < recordStart || i >= recordStart + Character.RecordSize)
                Assert.True(before[i] == after[i], $"Byte {i} changed.");
        }
        Assert.Equal(4321, RosterDocument.Open(path).Characters[0].Gold);
    }

    [Fact]
    public void Apple2_SaveRoundTrip()
    {
        string? path = CopyImage(AppleImage);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        doc.Characters[6].Gold = 2468;
        doc.Characters[6].SetAttribute(0, 17);
        doc.Save(backup: false);

        byte[] after = File.ReadAllBytes(path);
        int changed = Enumerable.Range(0, before.Length).Count(i => before[i] != after[i]);
        Assert.InRange(changed, 1, Character.RecordSize);
        var c = RosterDocument.Open(path).Characters[6];
        Assert.Equal("STYX", c.Name);
        Assert.Equal(2468, c.Gold);
        Assert.Equal(17, c.GetAttribute(0));
    }

    /// <summary>A D88 holds 2 disks, and the first one (writable, with the characters) is chosen automatically.</summary>
    [Fact]
    public void Pc88_OpensDiskWithCharacters()
    {
        string? path = CopyImage(Pc88Image);
        if (path == null)
            return;

        var doc = RosterDocument.Open(path);
        Assert.Equal(0, doc.Image.DiskIndex);
        Assert.False(doc.IsReadOnly);
        Assert.Equal(2, doc.Disks.Count);
        Assert.True(doc.Disks[0].HasCharacters);
        Assert.False(doc.Disks[1].HasCharacters);
        Assert.True(doc.Disks[1].IsWriteProtected);

        Assert.False(doc.Characters[0].IsEmpty);
        Assert.Equal(101, doc.Scenario.Items.Count);
        Assert.Equal("LONG SWORD", doc.Scenario.Items[1].Name);
        Assert.Equal(21, doc.Scenario.MageSpells.Count);
        Assert.Equal(29, doc.Scenario.PriestSpells.Count);
    }

    [Fact]
    public void Pc88_SaveChangesOnlyTheCharacterSectors()
    {
        string? path = CopyImage(Pc88Image);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        string name = doc.Characters[0].Name;
        doc.Characters[0].Gold = 13579;
        doc.Characters[0].SetAttribute(5, 16);
        doc.Save(backup: false);

        byte[] after = File.ReadAllBytes(path);
        Assert.Equal(before.Length, after.Length);
        var changed = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).ToList();
        Assert.InRange(changed.Count, 1, Character.RecordSize);
        Assert.All(changed, i => Assert.True(i < before.Length / 2, "The second disk changed."));

        var c = RosterDocument.Open(path).Characters[0];
        Assert.Equal(name, c.Name);
        Assert.Equal(13579, c.Gold);
        Assert.Equal(16, c.GetAttribute(5));
    }

    [Fact]
    public void Pc88_WriteProtectedDiskCannotBeSaved()
    {
        string? path = CopyImage(Pc88Image);
        if (path == null)
            return;
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path, diskIndex: 1);
        Assert.Equal(1, doc.Image.DiskIndex);
        Assert.True(doc.IsReadOnly);
        doc.Characters[0].Name = "X";
        Assert.Throws<InvalidOperationException>(() => doc.Save());
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void Json_RoundTripPreservesRaw()
    {
        string? path = CopyImage(Pc98Image);
        if (path == null)
            return;
        var doc = RosterDocument.Open(path);
        var original = doc.Characters[0];

        string json = Path.Combine(_tempDir, "c.json");
        CharacterFile.Save(json, original, doc.Scenario);
        var loaded = CharacterFile.Load(json);
        Assert.Equal(original.Raw, loaded.Raw);

        string raw = Path.Combine(_tempDir, "c.wchr");
        CharacterFile.Save(raw, original, doc.Scenario);
        Assert.Equal(original.Raw, CharacterFile.Load(raw).Raw);
    }
}
