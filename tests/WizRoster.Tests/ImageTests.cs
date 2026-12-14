using WizRoster.Core;
using WizRoster.Core.IO;
using WizRoster.Core.Model;

namespace WizRoster.Tests;

/// <summary>
/// Tests on the local real images. They are skipped when an image is unavailable.
/// The local images change as they are played and edited (or are replaced by clean originals with no characters),
/// so character names and values are not compared with fixed values, and the roster may be empty.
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

    private static readonly string MsxImage = Environment.GetEnvironmentVariable("WIZROSTER_MSX")
        ?? @"MSX\MSX_Wizardry I - Proving Grounds of the Mad Overlord.dsk";

    private static readonly string Pc88Image = Environment.GetEnvironmentVariable("WIZROSTER_PC88")
        ?? @"NEC PC-8801\PC88_Wizardry I - Proving Grounds of the Mad Overlord.d88";

    private readonly string _tempDir = Directory.CreateTempSubdirectory("wizroster-test").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private string CopyImage(string source)
    {
        TestMedia.RequireFile(source);
        string dest = Path.Combine(_tempDir, Path.GetFileName(source));
        File.Copy(source, dest);
        File.SetAttributes(dest, FileAttributes.Normal); // the originals may be read-only
        return dest;
    }

    /// <summary>
    /// Copies a one-disk D88 image and appends a second, write-protected copy of its disk,
    /// to test the handling of multi-disk images.
    /// </summary>
    private string CopyAsTwoDiskD88(string source)
    {
        string path = CopyImage(source);
        byte[] data = File.ReadAllBytes(path);
        int size = BitConverter.ToInt32(data, 0x1C);
        byte[] second = data[..size];
        second[0x1A] = 0x10; // write protected
        File.WriteAllBytes(path, [.. data[..size], .. second]);
        return path;
    }

    [MediaFact]
    public void Pc98_ReadsMasterData()
    {
        string path = CopyImage(Pc98Image);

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

    [MediaFact]
    public void Pc98_SaveRoundTripChangesOnlyTheCharacter()
    {
        string path = CopyImage(Pc98Image);
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        var c = doc.Characters[0];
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

    [MediaFact]
    public void Save_UsesNextBackupNameWhenTimestampAlreadyExists()
    {
        string path = CopyImage(Pc98Image);
        byte[] before = File.ReadAllBytes(path);
        var occupied = new List<string>();
        DateTime now = DateTime.Now;
        for (int i = -1; i <= 3; i++)
        {
            string backup = $"{path}.bak_{now.AddSeconds(i):yyyyMMdd_HHmmss}";
            File.WriteAllText(backup, "occupied");
            occupied.Add(backup);
        }

        string? backupPath = RosterDocument.Open(path).Save();

        Assert.NotNull(backupPath);
        Assert.DoesNotContain(backupPath, occupied);
        Assert.Equal(before, File.ReadAllBytes(backupPath!));
    }

    [MediaFact]
    public void Pc98_SaveWithoutChangesKeepsFileIdentical()
    {
        string path = CopyImage(Pc98Image);
        byte[] before = File.ReadAllBytes(path);
        RosterDocument.Open(path).Save(backup: false);
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [MediaFact]
    public void Apple2_ReadsRoster()
    {
        string path = CopyImage(AppleImage);

        var doc = RosterDocument.Open(path);
        Assert.Equal(20, doc.Scenario.CharacterCount);
        Assert.Equal("LONG SWORD", doc.Scenario.Items[1].Name);
        Assert.Equal("STYX", doc.Characters[6].Name);
        Assert.Equal(3, doc.Characters[6].Race);
        Assert.Equal(154_647, doc.Characters[6].Experience);
    }

    [MediaFact]
    public void PcDos_ReadsNamesFromKrn()
    {
        string path = CopyImage(PcDosImage);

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
    }

    [MediaFact]
    public void PcDos_SaveChangesOnlyTheCharacter()
    {
        string path = CopyImage(PcDosImage);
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

    /// <summary>The #1 disk keeps a copy of an old directory in its first half, so the right one must be chosen.</summary>
    [MediaFact]
    public void Msx_SkipsStaleDirectory()
    {
        string path = CopyImage(MsxImage);

        var doc = RosterDocument.Open(path);
        Assert.Equal("Raw image (starts at byte 368640)", doc.Image.FormatName);
        Assert.Equal(20, doc.Scenario.CharacterCount);
        Assert.Equal(101, doc.Scenario.Items.Count);
        Assert.Equal("SCENARIO.DATA", doc.Scenario.SpellNameSource);
        Assert.Equal("HALITO", doc.Scenario.MageSpells[0].Name);
        Assert.Equal(21, doc.Scenario.MageSpells.Count);
    }

    /// <summary>
    /// On a played MSX2 #1 disk the start of the spell name table is overwritten with 0Dh (16 bytes, `HALITO\rM` is gone),
    /// so the names are read from ASCII.KRN. The damage is made here on a copy of the clean disk.
    /// </summary>
    [MediaFact]
    public void Msx_FallsBackToKrnForDamagedSpellTable()
    {
        string path = CopyImage(MsxImage);
        const int spellTable = 368640 + 178 * 512; // block 178 of the volume (SCENARIO.DATA block 1)
        byte[] image = File.ReadAllBytes(path);
        Assert.Equal("HALITO\rM"u8.ToArray(), image.AsSpan(spellTable, 8).ToArray());
        image.AsSpan(spellTable - 8, 16).Fill(0x0D);
        File.WriteAllBytes(path, image);
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        var s = doc.Scenario;
        Assert.Equal("SCENARIO.DATA", s.ItemNameSource);
        Assert.Equal("ASCII.KRN", s.SpellNameSource);
        Assert.Equal(21, s.MageSpells.Count);
        Assert.Equal(29, s.PriestSpells.Count);
        Assert.Equal("HALITO", s.MageSpells[0].Name);
        Assert.Equal("MOGREF", s.MageSpells[1].Name);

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

    [MediaFact]
    public void Apple2_SaveRoundTrip()
    {
        string path = CopyImage(AppleImage);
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

    /// <summary>
    /// A D88 holds 2 disks, and the first one (writable, with the characters) is chosen automatically.
    /// A character is put on the first disk first, because a clean image has none on either disk.
    /// </summary>
    [MediaFact]
    public void Pc88_OpensDiskWithCharacters()
    {
        string path = CopyAsTwoDiskD88(Pc88Image);
        var first = RosterDocument.Open(path, diskIndex: 0);
        if (first.Characters[0].IsEmpty)
        {
            first.Characters[0].Name = "TEST";
            first.Save(backup: false);
        }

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

    [MediaFact]
    public void Pc88_SaveChangesOnlyTheCharacterSectors()
    {
        string path = CopyAsTwoDiskD88(Pc88Image);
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

    [MediaFact]
    public void Pc88_SecondSaveKeepsEarlierChangesToOtherWritableDisk()
    {
        string path = CopyAsTwoDiskD88(Pc88Image);

        byte[] bytes = File.ReadAllBytes(path);
        int firstDiskSize = BitConverter.ToInt32(bytes, 0x1C);
        bytes[firstDiskSize + 0x1A] = 0;
        File.WriteAllBytes(path, bytes);

        var doc = RosterDocument.Open(path, diskIndex: 0);
        var item = doc.Scenario.Items[1];
        doc.Scenario.SetItem(1, item with { Price = item.Price + 1 });
        doc.Save(backup: false, allDisks: true);

        doc.Characters[0].Gold = 13579;
        doc.Save(backup: false);

        var other = RosterDocument.Open(path, diskIndex: 1);
        Assert.Equal(item.Price + 1, other.Scenario.Items[1].Price);
    }

    [MediaFact]
    public void Pc88_WriteProtectedDiskCannotBeSaved()
    {
        string path = CopyAsTwoDiskD88(Pc88Image);
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path, diskIndex: 1);
        Assert.Equal(1, doc.Image.DiskIndex);
        Assert.True(doc.IsReadOnly);
        doc.Characters[0].Name = "X";
        Assert.Throws<InvalidOperationException>(() => doc.Save());
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [MediaFact]
    public void Json_RoundTripPreservesRaw()
    {
        string path = CopyImage(Pc98Image);
        var doc = RosterDocument.Open(path);
        // A clean image has no characters (an empty slot holds leftovers that are not saved), so a new one is made then
        var original = doc.Characters.FirstOrDefault(c => !c.IsEmpty) ?? Character.CreateNew("TEST");

        string json = Path.Combine(_tempDir, "c.json");
        CharacterFile.Save(json, original, doc.Scenario);
        var loaded = CharacterFile.Load(json);
        Assert.Equal(original.Raw, loaded.Raw);

        string raw = Path.Combine(_tempDir, "c.wchr");
        CharacterFile.Save(raw, original, doc.Scenario);
        Assert.Equal(original.Raw, CharacterFile.Load(raw).Raw);
    }
}
