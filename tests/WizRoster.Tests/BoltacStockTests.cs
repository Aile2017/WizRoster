using WizRoster.Core;

namespace WizRoster.Tests;

/// <summary>
/// The Boltac's Trading Post stock counts (BOLTACXX of the items). Checks on the local real images that reading and writing change only the 2 bytes of the stock.
/// Skipped when the required image is unavailable.
/// </summary>
public class BoltacStockTests : IDisposable
{
    private readonly string _tempDir = Directory.CreateTempSubdirectory("wizroster-boltac").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [MediaTheory]
    [MediaInlineData(@"Apple II\APL2_Wizardry I - Proving Grounds of the Mad Overlord (User Disk).dsk")] // with names, 78 bytes
    [MediaInlineData(@"PC\WIZDOS\SAVE1.DSK")]                             // without names, 46 bytes
    [MediaInlineData(@"NEC PC-9801\PC98_Wizardry I - Proving Grounds of the Mad Overlord.fdi")]
    public void Stock_MatchesItemTableAndRoundTrips(string source)
    {
        TestMedia.RequireFile(source);
        string path = Path.Combine(_tempDir, Path.GetFileName(source));
        File.Copy(source, path);
        File.SetAttributes(path, FileAttributes.Normal); // the originals may be read-only
        byte[] before = File.ReadAllBytes(path);

        var doc = RosterDocument.Open(path);
        var items = doc.Scenario.Items;
        Assert.Equal(items.Select(i => i.BoltacStock), doc.BoltacStock);
        Assert.False(doc.IsAnyDirty);

        // Pick one item with stock 0 and set it to 7
        int target = Array.FindIndex(doc.BoltacStock, s => s == 0);
        Assert.True(target >= 0);
        doc.BoltacStock[target] = 7;
        Assert.True(doc.IsStockDirty);
        Assert.True(doc.IsAnyDirty);
        doc.Save(backup: false);
        Assert.False(doc.IsAnyDirty);

        byte[] after = File.ReadAllBytes(path);
        var diff = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).ToList();
        Assert.InRange(diff.Count, 1, 2);
        Assert.True(diff.Max() - diff.Min() <= 1);

        var reopened = RosterDocument.Open(path);
        Assert.Equal(7, reopened.BoltacStock[target]);
        Assert.Equal(7, reopened.Scenario.Items[target].BoltacStock);

        // −1 (unlimited) can be written too
        reopened.BoltacStock[target] = -1;
        reopened.Save(backup: false);
        Assert.Equal(-1, RosterDocument.Open(path).BoltacStock[target]);
    }
}
