using WizRoster.Core.Disk;
using WizRoster.Core.Krn;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster.Core;

/// <summary>A disk in one file that can be opened (D88, etc.).</summary>
public sealed record DiskChoice(int Index, string Label, bool HasCharacters, bool IsWriteProtected);

/// <summary>
/// The editing state of one open image. Edits are made on copies in <see cref="Characters"/>
/// and written back to the image by <see cref="Save"/>.
/// </summary>
public sealed class RosterDocument
{
    private readonly Character[] _saved;
    private readonly int[] _savedStock;

    private RosterDocument(string path, IBlockImage image, ScenarioFile scenario, string volumeName,
        Character[] characters, IReadOnlyList<DiskChoice> disks, GameInfo game, MonsterPictures? pictures)
    {
        MonsterPictures = pictures;
        FilePath = path;
        Image = image;
        Scenario = scenario;
        VolumeName = volumeName;
        Disks = disks;
        Game = game;
        _saved = characters;
        Characters = _saved.Select(c => c.Clone()).ToArray();
        EmptyTemplate = _saved.FirstOrDefault(c => c.IsEmpty)?.Clone() ?? Character.CreateBlank();
        _savedStock = Enumerable.Range(0, scenario.Items.Count).Select(scenario.ReadBoltacStock).ToArray();
        BoltacStock = (int[])_savedStock.Clone();
    }

    public string FilePath { get; private set; }
    public IBlockImage Image { get; }
    public ScenarioFile Scenario { get; }
    public string VolumeName { get; }
    public Character[] Characters { get; }

    /// <summary>Boltac's Trading Post stock counts (per item number; −1 = unlimited, 0 = not in the shop). A copy for editing.</summary>
    public int[] BoltacStock { get; }

    /// <summary>The monster pictures (only when their format can be read).</summary>
    public MonsterPictures? MonsterPictures { get; }

    /// <summary>The maze messages (only when they can be read).</summary>
    public MazeMessages? MazeMessages { get; private init; }

    /// <summary>The language of the maze messages (one of <see cref="MazeMessages.Languages"/>). Chosen on the maze tab.</summary>
    public string MessageLanguage { get; set; } = MazeMessages.English;

    /// <summary>The platform and scenario.</summary>
    public GameInfo Game { get; }

    /// <summary>The disks in the same file that can be opened (when a D88 holds several). Usually empty or one.</summary>
    public IReadOnlyList<DiskChoice> Disks { get; }

    /// <summary>A write-protected disk. It can be edited but not saved.</summary>
    public bool IsReadOnly => Image.IsWriteProtected;

    /// <summary>What is written into empty slots. Taken from an empty slot of the opened image.</summary>
    public Character EmptyTemplate { get; }

    /// <summary>
    /// Opens an image. When one file holds several disks (D88) and
    /// <paramref name="diskIndex"/> is not given, the disk with the characters is chosen.
    /// </summary>
    public static RosterDocument Open(string path, int? diskIndex = null)
        => Open(path, File.ReadAllBytes(path), diskIndex);

    private static RosterDocument Open(string path, byte[] bytes, int? diskIndex)
    {
        Exception? lastError = null;
        var found = new List<(ImageLoader.OpenResult Opened, ScenarioFile Scenario, Character[] Characters)>();
        foreach (var opened in ImageLoader.OpenCandidates(bytes))
        {
            if (found.Any(f => f.Opened.Image.DiskIndex == opened.Image.DiskIndex))
                continue; // This disk already has a candidate that could be read
            try
            {
                var scenario = new ScenarioFile(opened.Image, opened.ScenarioEntry, LoadMessages(opened));
                var characters = Enumerable.Range(0, scenario.CharacterCount).Select(scenario.ReadCharacter).ToArray();
                found.Add((opened, scenario, characters));
            }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
            {
                lastError = ex; // An old copy of the directory, etc. Try the next candidate
            }
        }
        if (found.Count == 0)
            throw new InvalidDataException(lastError?.Message ?? ImageLoader.NotFoundMessage, lastError);

        var chosen = diskIndex is int wanted
            ? found.FirstOrDefault(f => f.Opened.Image.DiskIndex == wanted)
            : found.FirstOrDefault(f => f.Characters.Any(c => !c.IsEmpty));
        if (chosen.Scenario == null)
        {
            if (diskIndex != null)
                throw new InvalidDataException(L.F("Disk {0} cannot be opened.", diskIndex + 1));
            chosen = found[0];
        }

        var disks = found
            .Where(f => f.Opened.Image.DiskLabel != null)
            .Select(f => new DiskChoice(f.Opened.Image.DiskIndex, f.Opened.Image.DiskLabel!,
                f.Characters.Any(c => !c.IsEmpty), f.Opened.Image.IsWriteProtected))
            .ToList();
        var game = GameInfo.Identify(chosen.Opened.Directory, chosen.Scenario);
        return new RosterDocument(path, chosen.Opened.Image, chosen.Scenario, chosen.Opened.Directory.VolumeName,
            chosen.Characters, disks, game,
            MonsterPictures.Load(chosen.Opened.Directory, chosen.Opened.Image, chosen.Scenario, game))
        {
            MazeMessages = MazeMessages.Load(chosen.Opened.Directory, chosen.Opened.Image, LoadMessages(chosen.Opened)),
        };
    }

    /// <summary>ASCII.KRN on the same volume (the message file of the ASCII ports), or null.</summary>
    private static KrnMessageFile? LoadMessages(ImageLoader.OpenResult opened)
    {
        var entry = opened.Directory.Find(KrnMessageFile.FileName);
        if (entry == null || entry.LastBlock > opened.Image.BlockCount)
            return null;
        try
        {
            return new KrnMessageFile(opened.Image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize));
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    public bool IsDirty(int slot) => !Characters[slot].Raw.AsSpan().SequenceEqual(_saved[slot].Raw);

    public bool IsStockDirty => !BoltacStock.AsSpan().SequenceEqual(_savedStock);

    /// <summary>Whether the item or monster table has unsaved changes.</summary>
    public bool IsScenarioDirty => Scenario.HasRecordEdits;

    public bool IsAnyDirty => IsStockDirty || IsScenarioDirty || Enumerable.Range(0, Characters.Length).Any(IsDirty);

    /// <summary>Discards the edits of a slot and goes back to what was last saved (or read).</summary>
    public void Revert(int slot) => _saved[slot].Raw.CopyTo(Characters[slot].Raw, 0);

    public void CopySlot(int from, int to) => Characters[from].Raw.CopyTo(Characters[to].Raw, 0);

    public void SwapSlots(int a, int b)
    {
        byte[] tmp = (byte[])Characters[a].Raw.Clone();
        Characters[b].Raw.CopyTo(Characters[a].Raw, 0);
        tmp.CopyTo(Characters[b].Raw, 0);
    }

    public void ClearSlot(int slot) => EmptyTemplate.Raw.CopyTo(Characters[slot].Raw, 0);

    public void Replace(int slot, Character character) => character.Raw.CopyTo(Characters[slot].Raw, 0);

    /// <summary>
    /// Writes every slot into the image and saves the file.
    /// If the destination already exists, a copy named "original name.bak_date-time" is kept first.
    /// </summary>
    /// <returns>The path of the backup made (null if none was made).</returns>
    /// <exception cref="InvalidOperationException">The disk is write-protected.</exception>
    /// <param name="allDisks">Also copy the item and monster changes to the other disks in the same file (such as the D88 duplicate and master). Not to write-protected disks.</param>
    public string? Save(string? path = null, bool backup = true, bool allDisks = false)
    {
        if (IsReadOnly)
            throw new InvalidOperationException(
                L.F("{0} is write-protected (a master disk), so it cannot be saved.", Image.DiskLabel ?? L.T("This disk")));
        path ??= FilePath;
        for (int i = 0; i < Characters.Length; i++)
            Scenario.WriteCharacter(i, Characters[i]);
        for (int i = 0; i < BoltacStock.Length; i++)
        {
            if (BoltacStock[i] != _savedStock[i])
                Scenario.WriteBoltacStock(i, BoltacStock[i]);
        }

        var recordPatches = Scenario.RecordPatches();
        Scenario.WriteRecordEdits();
        byte[] finalBytes = (byte[])Image.FileBytes.Clone();
        if (allDisks && recordPatches.Count > 0)
            ApplyRecordPatchesToOtherDisks(path, finalBytes, recordPatches);

        string? backupPath = null;
        if (backup && File.Exists(path))
            backupPath = WriteBackup(path);

        string temp = path + ".tmp";
        File.WriteAllBytes(temp, finalBytes);
        File.Move(temp, path, overwrite: true);

        finalBytes.CopyTo(Image.FileBytes, 0);

        for (int i = 0; i < Characters.Length; i++)
            Characters[i].Raw.CopyTo(_saved[i].Raw, 0);
        BoltacStock.CopyTo(_savedStock, 0);
        Scenario.MarkRecordEditsSaved();
        FilePath = path;
        return backupPath;
    }

    /// <summary>Writes the item and monster changes to the other disks in the same file (except write-protected ones).</summary>
    private void ApplyRecordPatchesToOtherDisks(string path, byte[] fileBytes, IReadOnlyList<RecordPatch> patches)
    {
        foreach (var disk in Disks.Where(d => d.Index != Image.DiskIndex && !d.IsWriteProtected))
        {
            var other = Open(path, fileBytes, disk.Index);
            other.Scenario.ApplyRecordPatches(patches);
            other.Scenario.WriteRecordEdits();
        }
    }

    private static string WriteBackup(string path)
    {
        string prefix = $"{path}.bak_{DateTime.Now:yyyyMMdd_HHmmss}";
        using var source = File.OpenRead(path);
        for (int suffix = 1; ; suffix++)
        {
            string backupPath = suffix == 1 ? prefix : $"{prefix}_{suffix}";
            FileStream destination;
            try
            {
                destination = new FileStream(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (File.Exists(backupPath))
            {
                continue;
            }
            using (destination)
                source.CopyTo(destination);
            return backupPath;
        }
    }
}
