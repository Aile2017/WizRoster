using System.Text;
using WizRoster.Core.Disk;
using WizRoster.Core.Krn;
using WizRoster.Core.Model;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Scenario;

/// <summary>The data zones (TZSCN). The index of the table-of-contents arrays.</summary>
public enum Zone
{
    Zero = 0,
    Maze = 1,
    Enemy = 2,
    Reward = 3,
    Item = 4,
    Character = 5,
    SpecialCharacter = 6,
    Experience = 7,
}

/// <summary>
/// SCENARIO.DATA. Data positions come from the table of contents in the first block (TSCNTOC).
/// <list type="bullet">
/// <item>+0 scenario name STRING[40]</item>
/// <item>+42 RECPER2B[8]: records per 1024 bytes</item>
/// <item>+58 RECPERDK[8]: number of records</item>
/// <item>+74 UNUSEDXX[8]: on PC-DOS, the bytes per record (used only when the character entry is 208)</item>
/// <item>+90 BLOFF[8]: start block from the beginning of the file</item>
/// </list>
/// In the versions whose item table has no names (PC-DOS), the item and spell names are read from ASCII.KRN.
/// </summary>
public sealed class ScenarioFile
{
    private const int ZoneCount = 8;
    private const int PageSize = 1024;

    // Message numbers in ASCII.KRN
    private const int KrnFirstSpell = 5001;
    private const int KrnItemBase = 14000; // 14000+2n = unidentified name, 14000+2n+1 = name
    private const int KrnMonsterBase = 13000; // from 13000+4n: unidentified name, its plural, name, its plural

    private readonly IBlockImage _image;
    private readonly int _startBlock;

    public ScenarioFile(IBlockImage image, UcsdFileEntry entry, KrnMessageFile? messages = null)
    {
        _image = image;
        _startBlock = entry.FirstBlock;
        ByteLength = entry.BlockLength * BlockImageExtensions.BlockSize;

        byte[] toc = Read(0, BlockImageExtensions.BlockSize);
        Title = WizBytes.PascalString(toc, 0, 40);
        RecordsPerPage = ReadArray(toc, 42);
        RecordCounts = ReadArray(toc, 58);
        BlockOffsets = ReadArray(toc, 90);

        int blockCount = ByteLength / BlockImageExtensions.BlockSize;
        if (RecordsPerPage[(int)Zone.Character] <= 0 || RecordCounts[(int)Zone.Character] is <= 0 or > 100
            || RecordsPerPage[(int)Zone.Item] <= 0 || RecordCounts[(int)Zone.Item] is <= 0 or > 1000
            || BlockOffsets.Any(b => b < 0 || b >= blockCount))
        {
            throw new InvalidDataException(L.T("The table of contents of SCENARIO.DATA cannot be read."));
        }

        var sizes = ReadArray(toc, 74);
        ItemRecordSize = sizes[(int)Zone.Character] == Character.RecordSize && sizes[(int)Zone.Item] == ItemDef.RecordSizeWithoutNames
            ? ItemDef.RecordSizeWithoutNames
            : ItemDef.RecordSize;

        bool hasNames = ItemRecordSize == ItemDef.RecordSize;
        _items = new EditableRecords<ItemDef>(LoadItems(messages, out var itemRaw), itemRaw,
            (i, raw, current) => hasNames ? ItemDef.Parse(i, raw) : ItemDef.ParseWithoutNames(i, raw, current.Name, current.UnknownName, current.NameNote),
            (def, raw, current) => def.WriteChangesTo(raw, hasNames, current));
        _monsters = new EditableRecords<MonsterDef>(LoadMonsters(messages, out var monsterRaw), monsterRaw,
            (i, raw, current) => hasNames
                ? MonsterDef.Parse(i, raw)
                : MonsterDef.ParseWithoutNames(i, raw, current.UnknownName, current.UnknownNamePlural, current.Name, current.NamePlural),
            (def, raw, current) => def.WriteChangesTo(raw, hasNames, current));
        MazeLevels = LoadRecords(Zone.Maze, MazeLevel.RecordSize, (i, r) => MazeLevel.Parse(i, r));
        var rewardRaw = new List<byte[]>();
        var rewards = LoadRecords(Zone.Reward, RewardDef.RecordSize, (i, r) =>
        {
            var def = RewardDef.Parse(i, r);
            rewardRaw.Add(r);
            return def;
        });
        _rewards = new EditableRecords<RewardDef>(rewards, rewardRaw,
            (i, raw, current) => RewardDef.Parse(i, raw),
            (def, raw, current) => def.WriteChangesTo(raw, current));
        (MageSpells, PriestSpells) = LoadSpells(messages);
        Experience = LoadExperience();
        Names = NameTables.Load(toc, messages);
    }

    /// <summary>The names of races, classes, statuses and alignments (from the disk).</summary>
    public NameTables Names { get; }

    /// <summary>The experience needed for each level, per class. Null if it cannot be read.</summary>
    public ExperienceTable? Experience { get; }

    private ExperienceTable? LoadExperience()
    {
        int offset = BlockOffsets[(int)Zone.Experience] * BlockImageExtensions.BlockSize;
        if (offset <= 0 || offset + ExperienceTable.ByteLength > ByteLength)
            return null;
        return ExperienceTable.TryParse(Read(offset, ExperienceTable.ByteLength));
    }

    /// <summary>The bytes of one item (78; 46 in the versions without names).</summary>
    public int ItemRecordSize { get; }

    /// <summary>Where the item names were read from (for the screen).</summary>
    public string ItemNameSource { get; private set; } = "SCENARIO.DATA";

    /// <summary>Where the spell names were read from (for the screen).</summary>
    public string SpellNameSource { get; private set; } = "SCENARIO.DATA";

    public string Title { get; }
    public int ByteLength { get; }
    public IReadOnlyList<int> RecordsPerPage { get; }
    public IReadOnlyList<int> RecordCounts { get; }
    public IReadOnlyList<int> BlockOffsets { get; }

    public IReadOnlyList<ItemDef> Items => _items.Defs;

    /// <summary>The monster table. Empty if it cannot be read.</summary>
    public IReadOnlyList<MonsterDef> Monsters => _monsters.Defs;
    /// <summary>The maze levels (the parts that concern monster encounters). Level is from 1.</summary>
    public IReadOnlyList<MazeLevel> MazeLevels { get; }
    /// <summary>The reward tables. The monsters' REWARD1 and REWARD2 are their numbers.</summary>
    public IReadOnlyList<RewardDef> Rewards => _rewards.Defs;
    public IReadOnlyList<SpellDef> MageSpells { get; }
    public IReadOnlyList<SpellDef> PriestSpells { get; }

    public IEnumerable<SpellDef> AllSpells => MageSpells.Concat(PriestSpells);

    /// <summary>The number of saved characters (20 in Wizardry #1).</summary>
    public int CharacterCount => RecordCounts[(int)Zone.Character];

    public ItemDef? FindItem(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    /// <summary>
    /// The value added to possession numbers. #3 stores every possession as "1000 + item number" (exactly 1000 is a possession that is gone).
    /// 0 on #1 and #2. Confirmed by analyzing the #3 game program (docs/analysis/06-game-program.md).
    /// </summary>
    public int ItemNumberBase => GameInfo.IdentifyScenario(this) == 3 ? 1000 : 0;

    /// <summary>Turns an item table number into the number written in a character's possessions.</summary>
    public int StoredItemNumber(int index) => ItemNumberBase + index;

    /// <summary>Looks up the item of a possession number. Null if the number is not in this scenario's form.</summary>
    public ItemDef? ResolveItem(int number) => FindItem(number - ItemNumberBase);

    /// <summary>
    /// On #3, adds 1000 to possession numbers that lack it (0 to number of items − 1).
    /// Used when importing an exported file. Returns the number of entries fixed.
    /// </summary>
    public int NormalizeItemNumbers(Character c)
    {
        if (ItemNumberBase == 0)
            return 0;
        var items = c.GetItems();
        var normalized = items.Select(p => FindItem(p.ItemIndex) != null ? p with { ItemIndex = StoredItemNumber(p.ItemIndex) } : p).ToList();
        int count = items.Zip(normalized).Count(x => x.First != x.Second);
        if (count > 0)
            c.SetItems(normalized);
        return count;
    }

    public SpellDef? FindSpell(int bit) => AllSpells.FirstOrDefault(s => s.Bit == bit);

    /// <summary>The position of record index of zone zone (bytes from the start of SCENARIO.DATA).</summary>
    public int RecordOffset(Zone zone, int index, int recordSize)
    {
        int z = (int)zone;
        int perPage = RecordsPerPage[z];
        return BlockOffsets[z] * BlockImageExtensions.BlockSize + index / perPage * PageSize + index % perPage * recordSize;
    }

    // ---- Editing the item, monster and reward tables ----

    /// <summary>Changes item index to def (only in the working copy; <see cref="WriteRecordEdits"/> writes it to the image).</summary>
    public void SetItem(int index, ItemDef def) => _items.Set(index, def);

    public void SetMonster(int index, MonsterDef def) => _monsters.Set(index, def);

    public void SetReward(int index, RewardDef def) => _rewards.Set(index, def);

    public bool IsRewardDirty(int index) => _rewards.IsDirty(index);

    public void RevertReward(int index) => _rewards.Revert(index);

    public bool IsItemDirty(int index) => _items.IsDirty(index);

    public bool IsMonsterDirty(int index) => _monsters.IsDirty(index);

    /// <summary>Whether the item, monster or reward tables have changes not written yet.</summary>
    public bool HasRecordEdits => _items.AnyDirty || _monsters.AnyDirty || _rewards.AnyDirty;

    public void RevertItem(int index) => _items.Revert(index);

    public void RevertMonster(int index) => _monsters.Revert(index);

    public void RevertAllRecords()
    {
        _items.RevertAll();
        _monsters.RevertAll();
        _rewards.RevertAll();
    }

    /// <summary>Whether this version has the names inside the records (in the others the names are in ASCII.KRN and cannot be edited).</summary>
    public bool RecordsHaveNames => ItemRecordSize == ItemDef.RecordSize;

    private int MonsterRecordSize => RecordsHaveNames ? MonsterDef.RecordSize : MonsterDef.RecordSizeWithoutNames;

    /// <summary>The changes not written yet (for copying them to another disk).</summary>
    public IReadOnlyList<RecordPatch> RecordPatches() =>
        [.. _items.Patches().Select(p => new RecordPatch(Zone.Item, p.Index, p.Offset, p.Data)),
         .. _monsters.Patches().Select(p => new RecordPatch(Zone.Enemy, p.Index, p.Offset, p.Data)),
         .. _rewards.Patches().Select(p => new RecordPatch(Zone.Reward, p.Index, p.Offset, p.Data))];

    /// <summary>Applies changes to the working copy (when copying them to another disk of the same scenario).</summary>
    public void ApplyRecordPatches(IEnumerable<RecordPatch> patches)
    {
        foreach (var p in patches)
        {
            if (p.Zone == Zone.Item && p.Index < Items.Count)
                _items.Apply(p.Index, p.Offset, p.Data);
            else if (p.Zone == Zone.Enemy && p.Index < Monsters.Count)
                _monsters.Apply(p.Index, p.Offset, p.Data);
            else if (p.Zone == Zone.Reward && p.Index < Rewards.Count)
                _rewards.Apply(p.Index, p.Offset, p.Data);
        }
    }

    /// <summary>Writes to the image only the changed bytes of the changed records.</summary>
    public void WriteRecordEdits()
    {
        foreach (var p in RecordPatches())
        {
            int size = p.Zone switch
            {
                Zone.Item => ItemRecordSize,
                Zone.Reward => RewardDef.RecordSize,
                _ => MonsterRecordSize,
            };
            Write(RecordOffset(p.Zone, p.Index, size) + p.Offset, p.Data);
        }
    }

    internal void MarkRecordEditsSaved()
    {
        _items.MarkSaved();
        _monsters.MarkSaved();
        _rewards.MarkSaved();
    }

    public Character ReadCharacter(int slot)
    {
        CheckSlot(slot);
        return new Character(Read(RecordOffset(Zone.Character, slot, Character.RecordSize), Character.RecordSize));
    }

    public void WriteCharacter(int slot, Character character)
    {
        CheckSlot(slot);
        Write(RecordOffset(Zone.Character, slot, Character.RecordSize), character.Raw);
    }

    /// <summary>
    /// The position of the Boltac's Trading Post stock count (BOLTACXX) of item index: +50 in records with names, +18 without.
    /// The game takes 1 on a purchase and adds 1 on a sale (unchanged when −1 = unlimited) and writes the record back (SHOPS p15, p19).
    /// </summary>
    private int BoltacStockOffset(int index)
    {
        if (index < 0 || index >= Items.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        return RecordOffset(Zone.Item, index, ItemRecordSize) + (ItemRecordSize == ItemDef.RecordSize ? 50 : 18);
    }

    public int ReadBoltacStock(int index) => WizBytes.S16(Read(BoltacStockOffset(index), 2), 0);

    public void WriteBoltacStock(int index, int value)
    {
        var b = new byte[2];
        WizBytes.SetU16(b, 0, value);
        Write(BoltacStockOffset(index), b);
    }

    /// <summary>From a position in SCENARIO.DATA to a position in the image file (meaningful only for continuous images; for the screen).</summary>
    public string DescribeLocation(int offset)
    {
        int block = _startBlock + offset / BlockImageExtensions.BlockSize;
        return L.F("Block {0} + {1}", block, offset % BlockImageExtensions.BlockSize);
    }

    public byte[] Read(int offset, int length)
    {
        CheckRange(offset, length);
        return _image.ReadBytes(_startBlock, offset, length);
    }

    public void Write(int offset, ReadOnlySpan<byte> data)
    {
        CheckRange(offset, data.Length);
        _image.WriteBytes(_startBlock, offset, data);
    }

    private readonly EditableRecords<ItemDef> _items;
    private readonly EditableRecords<MonsterDef> _monsters;
    private readonly EditableRecords<RewardDef> _rewards;

    private List<ItemDef> LoadItems(KrnMessageFile? messages, out List<byte[]> rawRecords)
    {
        rawRecords = [];
        var rawList = rawRecords;
        bool hasNames = ItemRecordSize == ItemDef.RecordSize;
        if (!hasNames)
            ItemNameSource = messages != null ? KrnMessageFile.FileName : L.T("(no names)");

        int count = RecordCounts[(int)Zone.Item];
        var items = new List<ItemDef>(count);
        for (int i = 0; i < count; i++)
        {
            int offset = RecordOffset(Zone.Item, i, ItemRecordSize);
            if (offset + ItemRecordSize > ByteLength)
                break;
            byte[] r = Read(offset, ItemRecordSize);
            rawList.Add(r);
            if (hasNames)
            {
                items.Add(ItemDef.Parse(i, r));
                continue;
            }

            string? rawName = messages?.Get(KrnItemBase + 2 * i + 1);
            string? rawUnknown = messages?.Get(KrnItemBase + 2 * i);
            string name = rawName != null ? KrnMessageFile.ExpandAbbreviations(rawName) : $"ITEM {i:D3}";
            string unknown = rawUnknown != null ? KrnMessageFile.ExpandAbbreviations(rawUnknown) : name;
            string? note = rawName != null && (rawName != name || rawUnknown != unknown)
                ? L.F("As written in {0}: {1} / {2} (the expansion of abbreviations is a guess)", KrnMessageFile.FileName, rawName, rawUnknown)
                : null;
            items.Add(ItemDef.ParseWithoutNames(i, r, name, unknown, note));
        }
        return items;
    }

    /// <summary>
    /// Reads the records of zone zone in order. If the table of contents looks wrong or reading fails, stops there (or gives none).
    /// For the maze, parse gets the level (from 1); for the reward tables, the number (from 0).
    /// </summary>
    private List<T> LoadRecords<T>(Zone zone, int size, Func<int, byte[], T> parse)
    {
        int z = (int)zone;
        var list = new List<T>();
        if (RecordsPerPage[z] <= 0 || RecordsPerPage[z] * size > PageSize || RecordCounts[z] is <= 0 or > 1000)
            return list;
        for (int i = 0; i < RecordCounts[z]; i++)
        {
            int offset = RecordOffset(zone, i, size);
            if (offset + size > ByteLength)
                break;
            try
            {
                list.Add(parse(zone == Zone.Maze ? i + 1 : i, Read(offset, size)));
            }
            catch (ArgumentOutOfRangeException)
            {
                break;
            }
        }
        return list;
    }

    /// <summary>
    /// The monster table (zone ZENEMY). In the versions without names (items of 46 bytes) it is 94 bytes, and the names come from 13000 + 4n in ASCII.KRN.
    /// </summary>
    private List<MonsterDef> LoadMonsters(KrnMessageFile? messages, out List<byte[]> rawRecords)
    {
        rawRecords = [];
        var rawList = rawRecords;
        bool hasNames = ItemRecordSize == ItemDef.RecordSize;
        int size = hasNames ? MonsterDef.RecordSize : MonsterDef.RecordSizeWithoutNames;
        int z = (int)Zone.Enemy;
        var monsters = new List<MonsterDef>();
        if (RecordsPerPage[z] <= 0 || RecordsPerPage[z] * size > PageSize || RecordCounts[z] is <= 0 or > 1000)
            return monsters;

        for (int i = 0; i < RecordCounts[z]; i++)
        {
            int offset = RecordOffset(Zone.Enemy, i, size);
            if (offset + size > ByteLength)
                break;
            byte[] r = Read(offset, size);
            rawList.Add(r);
            if (hasNames)
            {
                monsters.Add(MonsterDef.Parse(i, r));
                continue;
            }
            string Name(int k) => messages?.Get(KrnMonsterBase + 4 * i + k) is string n
                ? KrnMessageFile.ExpandAbbreviations(n)
                : $"MONSTER {i:D3}";
            monsters.Add(MonsterDef.ParseWithoutNames(i, r, Name(0), Name(1), Name(2), Name(3)));
        }
        return monsters;
    }

    /// <summary>
    /// The spell name tables. The mage table is 2 blocks before the maze data, the priest table 1 block before.
    /// Names are separated by 0Dh, and the first name of each level from the second on starts with '*'.
    /// When the item table has no names, or the tables cannot be read, 5001 and on in ASCII.KRN are used.
    /// </summary>
    private (List<SpellDef>, List<SpellDef>) LoadSpells(KrnMessageFile? messages)
    {
        if (ItemRecordSize == ItemDef.RecordSize && FindSpellTables() is var (mageNames, priestNames))
        {
            var mage = BuildSpells(mageNames, SpellSchool.Mage, firstBit: 1);
            return (mage, BuildSpells(priestNames, SpellSchool.Priest, firstBit: 1 + mage.Count));
        }

        if (messages == null)
        {
            SpellNameSource = L.T("(no names)");
            return ([], []);
        }

        // They follow one another from 5001. '*' separates the levels; the priest spells start at the '*' after level 7.
        var mageList = new List<string>();
        var priestList = new List<string>();
        int levelMarks = 0;
        for (int m = KrnFirstSpell; mageList.Count + priestList.Count < Character.SpellBitCount - 1; m++)
        {
            string? name = messages.Get(m);
            if (string.IsNullOrEmpty(name))
                break;
            if (name.StartsWith('*'))
                levelMarks++;
            (levelMarks <= 7 ? mageList : priestList).Add(name);
        }
        SpellNameSource = mageList.Count + priestList.Count > 0 ? KrnMessageFile.FileName : L.T("(no names)");
        var mageSpells = BuildSpells(mageList, SpellSchool.Mage, firstBit: 1);
        return (mageSpells, BuildSpells(priestList, SpellSchool.Priest, firstBit: 1 + mageSpells.Count));
    }

    /// <summary>
    /// Finds the mage and priest spell name tables (2 blocks in a row).
    /// First looks just before the maze data (most of #1 and #2), then between the table of contents and the first data
    /// (Apple II #3 has them in blocks 1 and 2; its data is in another order, so the "just before" rule does not hold).
    /// </summary>
    private (List<string> Mage, List<string> Priest)? FindSpellTables()
    {
        int mazeBlock = BlockOffsets[(int)Zone.Maze];
        int firstData = BlockOffsets.Where(b => b > 0).DefaultIfEmpty(1).Min();
        var candidates = new[] { mazeBlock - 2 }.Concat(Enumerable.Range(1, Math.Max(0, firstData - 2)));
        foreach (int b in candidates.Distinct())
        {
            if (b < 1 || b + 1 >= ByteLength / BlockImageExtensions.BlockSize)
                continue;
            var mage = ReadSpellBlock(b);
            var priest = ReadSpellBlock(b + 1);
            if (LooksLikeSpellTable(mage) && LooksLikeSpellTable(priest))
                return (mage!, priest!);
        }
        return null;
    }

    /// <summary>Whether it looks like a spell name table: only uppercase names, and at least 6 '*' separating levels 1–7.</summary>
    private static bool LooksLikeSpellTable(List<string>? names) =>
        names is { Count: >= 7 } &&
        names.All(n => n.TrimStart('*') is { Length: >= 2 and <= 15 } s && s.All(ch => ch is >= 'A' and <= 'Z')) &&
        names.Skip(1).Count(n => n.StartsWith('*')) >= 6;

    /// <summary>
    /// Reads one block of a spell name table. Null if there is an empty line in it (broken).
    /// On the MSX2 user disk the first name had been overwritten with 0Dh.
    /// </summary>
    private List<string>? ReadSpellBlock(int block)
    {
        if (block < 1)
            return null;
        byte[] data = Read(block * BlockImageExtensions.BlockSize, BlockImageExtensions.BlockSize);
        int end = Array.FindIndex(data, b => b != 0x0D && (b < 0x20 || b > 0x7E));
        string text = Encoding.ASCII.GetString(data, 0, end < 0 ? data.Length : end);
        var parts = text.Split('\r').ToList();
        while (parts.Count > 0 && parts[^1].Length == 0)
            parts.RemoveAt(parts.Count - 1); // a separator at the end is normal
        if (parts.Any(p => p.Trim('*').Length == 0))
            return null;
        return parts;
    }

    /// <summary>Makes the spells from the names. '*' moves to the next level (a leading '*' stays at level 1).</summary>
    private static List<SpellDef> BuildSpells(IReadOnlyList<string> names, SpellSchool school, int firstBit)
    {
        var result = new List<SpellDef>();
        int level = 1;
        foreach (string raw in names)
        {
            string name = raw;
            if (name.StartsWith('*'))
            {
                if (result.Count > 0)
                    level++;
                name = name[1..];
            }
            if (firstBit + result.Count >= Character.SpellBitCount)
                break;
            result.Add(new SpellDef(school, result.Count, level, name, firstBit + result.Count));
        }
        return result;
    }

    private static int[] ReadArray(byte[] toc, int offset) =>
        Enumerable.Range(0, ZoneCount).Select(i => (int)WizBytes.S16(toc, offset + i * 2)).ToArray();

    private void CheckSlot(int slot)
    {
        if (slot < 0 || slot >= CharacterCount)
            throw new ArgumentOutOfRangeException(nameof(slot));
    }

    private void CheckRange(int offset, int length)
    {
        if (offset < 0 || length < 0 || offset + length > ByteLength)
            throw new ArgumentOutOfRangeException(nameof(offset), L.T("Outside SCENARIO.DATA."));
    }
}
