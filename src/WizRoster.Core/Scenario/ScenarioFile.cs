using System.Text;
using WizRoster.Core.Disk;
using WizRoster.Core.Krn;
using WizRoster.Core.Model;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Scenario;

/// <summary>データの区分(TZSCN)。目次の配列の添字。</summary>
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
/// SCENARIO.DATA。先頭ブロックの目次(TSCNTOC)からデータの位置を求める。
/// <list type="bullet">
/// <item>+0 シナリオ名 STRING[40]</item>
/// <item>+42 RECPER2B[8]: 1024 バイトあたりの件数</item>
/// <item>+58 RECPERDK[8]: 件数</item>
/// <item>+74 UNUSEDXX[8]: PC-DOS 版では 1 件のバイト数(キャラクタが 208 のときだけ使う)</item>
/// <item>+90 BLOFF[8]: ファイル先頭からの開始ブロック</item>
/// </list>
/// アイテム表に名前がない版(PC-DOS)では、アイテム名と呪文名を ASCII.KRN から読む。
/// </summary>
public sealed class ScenarioFile
{
    private const int ZoneCount = 8;
    private const int PageSize = 1024;

    // ASCII.KRN のメッセージ番号
    private const int KrnFirstSpell = 5001;
    private const int KrnItemBase = 14000; // 14000+2n = 未鑑定名, 14000+2n+1 = 名前
    private const int KrnMonsterBase = 13000; // 13000+4n から 不確定名・その複数形・名前・その複数形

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

    /// <summary>種族・職業・状態・属性の名前(ディスクにあるもの)。</summary>
    public NameTables Names { get; }

    /// <summary>職業ごとの、レベルに必要な経験値の表。読めなければ null。</summary>
    public ExperienceTable? Experience { get; }

    private ExperienceTable? LoadExperience()
    {
        int offset = BlockOffsets[(int)Zone.Experience] * BlockImageExtensions.BlockSize;
        if (offset <= 0 || offset + ExperienceTable.ByteLength > ByteLength)
            return null;
        return ExperienceTable.TryParse(Read(offset, ExperienceTable.ByteLength));
    }

    /// <summary>アイテム 1 件のバイト数(78、名前のない版は 46)。</summary>
    public int ItemRecordSize { get; }

    /// <summary>アイテム名をどこから読んだか(画面表示用)。</summary>
    public string ItemNameSource { get; private set; } = "SCENARIO.DATA";

    /// <summary>呪文名をどこから読んだか(画面表示用)。</summary>
    public string SpellNameSource { get; private set; } = "SCENARIO.DATA";

    public string Title { get; }
    public int ByteLength { get; }
    public IReadOnlyList<int> RecordsPerPage { get; }
    public IReadOnlyList<int> RecordCounts { get; }
    public IReadOnlyList<int> BlockOffsets { get; }

    public IReadOnlyList<ItemDef> Items => _items.Defs;

    /// <summary>モンスターの表。読めなければ空。</summary>
    public IReadOnlyList<MonsterDef> Monsters => _monsters.Defs;
    /// <summary>迷宮の各階(モンスターの出現に関わるところ)。Level は 1 から。</summary>
    public IReadOnlyList<MazeLevel> MazeLevels { get; }
    /// <summary>宝の表。モンスターの REWARD1・REWARD2 が番号。</summary>
    public IReadOnlyList<RewardDef> Rewards => _rewards.Defs;
    public IReadOnlyList<SpellDef> MageSpells { get; }
    public IReadOnlyList<SpellDef> PriestSpells { get; }

    public IEnumerable<SpellDef> AllSpells => MageSpells.Concat(PriestSpells);

    /// <summary>キャラクタの保存数(Wizardry #1 は 20)。</summary>
    public int CharacterCount => RecordCounts[(int)Zone.Character];

    public ItemDef? FindItem(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    /// <summary>
    /// 持ち物の番号に足してある値。#3 は持ち物をすべて「1000 + アイテム番号」で記録する(1000 ちょうどは、なくなった持ち物)。
    /// #1・#2 は 0。#3 のゲーム本体のプログラムの解析で確かめた(docs/analysis/06-game-program.md)。
    /// </summary>
    public int ItemNumberBase => GameInfo.IdentifyScenario(this) == 3 ? 1000 : 0;

    /// <summary>アイテム表の番号を、キャラクタの持ち物に書く番号にする。</summary>
    public int StoredItemNumber(int index) => ItemNumberBase + index;

    /// <summary>持ち物の番号からアイテムを引く。このシナリオの形でない番号なら null。</summary>
    public ItemDef? ResolveItem(int number) => FindItem(number - ItemNumberBase);

    /// <summary>
    /// #3 で、持ち物の番号が 1000 を足していない形(0〜アイテム数−1)なら、1000 を足す。
    /// 書き出したファイルを読み込むときに使う。直した件数を返す。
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

    /// <summary>区分 zone の index 番目のレコードの位置(SCENARIO.DATA 先頭からのバイト数)。</summary>
    public int RecordOffset(Zone zone, int index, int recordSize)
    {
        int z = (int)zone;
        int perPage = RecordsPerPage[z];
        return BlockOffsets[z] * BlockImageExtensions.BlockSize + index / perPage * PageSize + index % perPage * recordSize;
    }

    // ---- アイテム・モンスター・宝の表の編集 ----

    /// <summary>アイテム index を def に変える(作業コピーだけ。<see cref="WriteRecordEdits"/> でイメージに書く)。</summary>
    public void SetItem(int index, ItemDef def) => _items.Set(index, def);

    public void SetMonster(int index, MonsterDef def) => _monsters.Set(index, def);

    public void SetReward(int index, RewardDef def) => _rewards.Set(index, def);

    public bool IsRewardDirty(int index) => _rewards.IsDirty(index);

    public void RevertReward(int index) => _rewards.Revert(index);

    public bool IsItemDirty(int index) => _items.IsDirty(index);

    public bool IsMonsterDirty(int index) => _monsters.IsDirty(index);

    /// <summary>アイテム・モンスター・宝の表に、まだ書いていない変更があるか。</summary>
    public bool HasRecordEdits => _items.AnyDirty || _monsters.AnyDirty || _rewards.AnyDirty;

    public void RevertItem(int index) => _items.Revert(index);

    public void RevertMonster(int index) => _monsters.Revert(index);

    public void RevertAllRecords()
    {
        _items.RevertAll();
        _monsters.RevertAll();
        _rewards.RevertAll();
    }

    /// <summary>名前がレコードの中にある版か(ない版の名前は ASCII.KRN にあり、編集できない)。</summary>
    public bool RecordsHaveNames => ItemRecordSize == ItemDef.RecordSize;

    private int MonsterRecordSize => RecordsHaveNames ? MonsterDef.RecordSize : MonsterDef.RecordSizeWithoutNames;

    /// <summary>まだ書いていない変更(別のディスクに写すとき用)。</summary>
    public IReadOnlyList<RecordPatch> RecordPatches() =>
        [.. _items.Patches().Select(p => new RecordPatch(Zone.Item, p.Index, p.Offset, p.Data)),
         .. _monsters.Patches().Select(p => new RecordPatch(Zone.Enemy, p.Index, p.Offset, p.Data)),
         .. _rewards.Patches().Select(p => new RecordPatch(Zone.Reward, p.Index, p.Offset, p.Data))];

    /// <summary>変更を作業コピーに当てる(同じシナリオの別のディスクへ写すとき)。</summary>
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

    /// <summary>変えたレコードの変えたバイトだけをイメージに書く。</summary>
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
    /// アイテム index のボルタック商店の在庫数(BOLTACXX)の位置。名前付きのレコードは +50、名前なしは +18。
    /// ゲームは買うと 1 減らし、売ると 1 増やして(−1 = 無限のときはそのまま)レコードを書き戻す(SHOPS p15・p19)。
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

    /// <summary>SCENARIO.DATA 内の位置からイメージファイル内の位置へ(連続イメージのときだけ意味がある。表示用)。</summary>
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
    /// 区分 zone のレコードを順に読む。目次の値がおかしいときや読めないときは、そこまで(またはなし)。
    /// 迷宮は parse に階(1 から)、宝の表は番号(0 から)を渡す。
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
    /// モンスターの表(区分 ZENEMY)。名前のない版(アイテムが 46 バイトの版)は 94 バイトで、名前は ASCII.KRN の 13000 + 4n から。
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
    /// 呪文名の表。迷宮データの 2 ブロック前が魔術師、1 ブロック前が僧侶。
    /// 名前は 0Dh 区切りで、2 つ目以降のレベルの先頭に '*' が付く。
    /// アイテム表に名前がない版、または表が読めないときは ASCII.KRN の 5001 番以降を使う。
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

        // 5001 番から続けて並ぶ。'*' がレベルの区切りで、レベル 7 の次の '*' から僧侶。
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
    /// 魔術師と僧侶の呪文名の表(続いた 2 ブロック)を探す。
    /// まず迷宮データの直前(#1・#2 の多く)を見て、なければ目次と最初のデータの間を探す
    /// (Apple II 版の #3 は 1・2 ブロック目にあり、データの並び順が違うので直前の規則が外れる)。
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

    /// <summary>呪文名の表らしいか。名前は英大文字だけで、レベル 1〜7 の区切り '*' が 6 つ以上ある。</summary>
    private static bool LooksLikeSpellTable(List<string>? names) =>
        names is { Count: >= 7 } &&
        names.All(n => n.TrimStart('*') is { Length: >= 2 and <= 15 } s && s.All(ch => ch is >= 'A' and <= 'Z')) &&
        names.Skip(1).Count(n => n.StartsWith('*')) >= 6;

    /// <summary>
    /// 呪文名の表を 1 ブロック読む。途中に空の行がある(壊れている)ときは null。
    /// MSX2 版のユーザーディスクでは、先頭の名前が 0Dh で上書きされていた。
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
            parts.RemoveAt(parts.Count - 1); // 末尾の区切りは正常
        if (parts.Any(p => p.Trim('*').Length == 0))
            return null;
        return parts;
    }

    /// <summary>名前の並びから呪文を作る。'*' で次のレベルへ(先頭の '*' はレベル 1 のまま)。</summary>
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
