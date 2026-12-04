namespace WizRoster.Core.Model;

/// <summary>One possession (8 bytes).</summary>
public readonly record struct Possession(bool Equipped, bool Cursed, bool Identified, int ItemIndex);

/// <summary>
/// The record of one character (TCHAR, 208 bytes).
/// Every value is read and written directly in <see cref="Raw"/>, so the parts whose meaning is unknown are kept as they are.
/// </summary>
public sealed class Character
{
    public const int RecordSize = 208;
    public const int MaxItems = 8;
    public const int SpellBitCount = 51;

    // Field positions
    public const int OffName = 0;
    public const int OffPassword = 16;
    public const int OffInMaze = 32;
    public const int OffRace = 34;
    public const int OffClass = 36;
    public const int OffAge = 38;
    public const int OffStatus = 40;
    public const int OffAlign = 42;
    public const int OffAttrib = 44;
    public const int OffSaves = 48;
    public const int OffGold = 52;
    public const int OffItemCount = 58;
    public const int OffItems = 60;
    public const int OffExp = 124;
    public const int OffMaxLevel = 130;
    public const int OffLevel = 132;
    public const int OffHp = 134;
    public const int OffHpMax = 136;
    public const int OffSpells = 138;
    public const int OffMageSp = 146;
    public const int OffPriestSp = 160;
    public const int OffArmorClass = 176;

    public Character(byte[] raw)
    {
        if (raw.Length != RecordSize)
            throw new ArgumentException(L.F("A character is {0} bytes.", RecordSize), nameof(raw));
        Raw = raw;
    }

    public byte[] Raw { get; }

    public Character Clone() => new((byte[])Raw.Clone());

    /// <summary>An empty name means an empty slot.</summary>
    public bool IsEmpty => Raw[OffName] == 0;

    /// <summary>The name (STRING[15]). Read and written as Shift JIS (letters and digits are the same as ASCII; the PC-98 version allows kanji names).</summary>
    public string Name
    {
        get => WizBytes.PascalStringShiftJis(Raw, OffName, 15);
        set => WizBytes.SetPascalStringShiftJis(Raw, OffName, 15, value);
    }

    public string Password
    {
        get => WizBytes.PascalString(Raw, OffPassword, 15);
        set => WizBytes.SetPascalString(Raw, OffPassword, 15, value);
    }

    public bool InMaze
    {
        get => Word(OffInMaze) != 0;
        set => SetWord(OffInMaze, value ? 1 : 0);
    }

    public int Race { get => Word(OffRace); set => SetWord(OffRace, value); }
    public int Class { get => Word(OffClass); set => SetWord(OffClass, value); }
    /// <summary>Age (in weeks).</summary>
    public int Age { get => Word(OffAge); set => SetWord(OffAge, value); }
    public int Status { get => Word(OffStatus); set => SetWord(OffStatus, value); }
    public int Alignment { get => Word(OffAlign); set => SetWord(OffAlign, value); }

    /// <summary>Attributes (0: strength 1: IQ 2: piety 3: vitality 4: agility 5: luck). 0–31.</summary>
    public int GetAttribute(int index) => WizBytes.Packed5(Raw, OffAttrib, CheckIndex(index, 6));
    public void SetAttribute(int index, int value) => WizBytes.SetPacked5(Raw, OffAttrib, CheckIndex(index, 6), value);

    /// <summary>
    /// The 5 saving throws (LUCKSKIL). 0–31. What each is for: <see cref="GameNames.SavingThrows"/>
    /// (0: poison, paralysis and instant death, 1: stoning, 2: unused, 3: breath and gas, 4: spells and traps).
    /// </summary>
    public int GetSavingThrow(int index) => WizBytes.Packed5(Raw, OffSaves, CheckIndex(index, 5));
    public void SetSavingThrow(int index, int value) => WizBytes.SetPacked5(Raw, OffSaves, CheckIndex(index, 5), value);

    public long Gold { get => WizBytes.WizLong(Raw, OffGold); set => WizBytes.SetWizLong(Raw, OffGold, value); }
    public long Experience { get => WizBytes.WizLong(Raw, OffExp); set => WizBytes.SetWizLong(Raw, OffExp, value); }

    public int ItemCount { get => Word(OffItemCount); set => SetWord(OffItemCount, value); }

    public Possession GetItem(int slot)
    {
        int o = OffItems + CheckIndex(slot, MaxItems) * 8;
        return new Possession(Word(o) != 0, Word(o + 2) != 0, Word(o + 4) != 0, Word(o + 6));
    }

    public void SetItem(int slot, Possession item)
    {
        int o = OffItems + CheckIndex(slot, MaxItems) * 8;
        SetBool(o, item.Equipped);
        SetBool(o + 2, item.Cursed);
        SetBool(o + 4, item.Identified);
        SetWord(o + 6, item.ItemIndex);
    }

    /// <summary>Writes the possessions packed to the front and sets the remaining entries to 0.</summary>
    public void SetItems(IReadOnlyList<Possession> items)
    {
        if (items.Count > MaxItems)
            throw new ArgumentException(L.F("Up to {0} possessions.", MaxItems), nameof(items));
        for (int i = 0; i < MaxItems; i++)
        {
            if (i < items.Count)
                SetItem(i, items[i]);
            else
                Raw.AsSpan(OffItems + i * 8, 8).Clear();
        }
        ItemCount = items.Count;
    }

    public IReadOnlyList<Possession> GetItems() =>
        Enumerable.Range(0, Math.Clamp(ItemCount, 0, MaxItems)).Select(GetItem).ToList();

    /// <summary>The highest level reached (MAXLEVAC).</summary>
    public int MaxLevel { get => Word(OffMaxLevel); set => SetWord(OffMaxLevel, value); }
    public int Level { get => Word(OffLevel); set => SetWord(OffLevel, value); }
    public int Hp { get => Word(OffHp); set => SetWord(OffHp, value); }
    public int HpMax { get => Word(OffHpMax); set => SetWord(OffHpMax, value); }

    /// <summary>
    /// +200–+206 (LOSTXYL). A shared area whose meaning depends on the situation (confirmed in the game program).
    /// In the party: +200 = the amount of poison. Left in the maze: +200, +202, +204 = position X, Y and level (−1 is lost).
    /// +206 holds the title bits.
    /// </summary>
    public const int OffLostXyl = 200;
    public const int OffPoison = OffLostXyl;
    public const int OffLeftMazeX = OffLostXyl;
    public const int OffLeftMazeY = OffLostXyl + 2;
    public const int OffLeftMazeLevel = OffLostXyl + 4;
    public const int OffAwards = OffLostXyl + 6;

    /// <summary>
    /// The amount of poison (0 = none). Each step in the maze takes this much HP, and the status shows "POISON".
    /// It is the same place as position X when the character is left in the maze, so check <see cref="IsLeftInMaze"/> first.
    /// </summary>
    public int Poison { get => SignedWord(OffPoison); set => SetWord(OffPoison, value); }

    /// <summary>
    /// Left in the maze (quit from camp, or the party was wiped out). True when the level at +204 is not 0.
    /// Then +200–+204 are the position, not poison, and the castle shows "OUT".
    /// </summary>
    public bool IsLeftInMaze => SignedWord(OffLeftMazeLevel) != 0;

    /// <summary>Makes the status OK, restores HP to the maximum if it is 0 or less, and removes poison (poison is left alone when the character is in the maze, so the position is not broken).</summary>
    public void Cure()
    {
        Status = 0;
        if (Hp <= 0)
            Hp = HpMax;
        if (!IsLeftInMaze)
            Poison = 0;
    }

    /// <summary>Armor class (signed).</summary>
    public int ArmorClass { get => WizBytes.S16(Raw, OffArmorClass); set => SetWord(OffArmorClass, value); }

    /// <summary>Bits of the known spells (SpellDef.Bit).</summary>
    public bool KnowsSpell(int bit) => WizBytes.Bit(Raw, OffSpells, CheckIndex(bit, SpellBitCount));
    public void SetKnowsSpell(int bit, bool value) => WizBytes.SetBit(Raw, OffSpells, CheckIndex(bit, SpellBitCount), value);

    /// <summary>Mage spell points per level (level is 1–7).</summary>
    public int GetMageSpellPoints(int level) => Word(OffMageSp + (CheckIndex(level - 1, 7) * 2));
    public void SetMageSpellPoints(int level, int value) => SetWord(OffMageSp + CheckIndex(level - 1, 7) * 2, value);

    public int GetPriestSpellPoints(int level) => Word(OffPriestSp + (CheckIndex(level - 1, 7) * 2));
    public void SetPriestSpellPoints(int level, int value) => SetWord(OffPriestSp + CheckIndex(level - 1, 7) * 2, value);

    /// <summary>The 16-bit value at any position (unsigned).</summary>
    public int Word(int offset) => WizBytes.U16(Raw, offset);

    public int SignedWord(int offset) => WizBytes.S16(Raw, offset);

    public void SetWord(int offset, int value)
    {
        if (value is < short.MinValue or > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value));
        WizBytes.SetU16(Raw, offset, value);
    }

    /// <summary>Writes a BOOLEAN. If it is already true, the original value (1 or 0xFFFF) is kept.</summary>
    private void SetBool(int offset, bool value)
    {
        if (value && Word(offset) != 0)
            return;
        SetWord(offset, value ? 1 : 0);
    }

    private static int CheckIndex(int index, int count) =>
        index >= 0 && index < count ? index : throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>An empty record, used when no empty-slot template is found.</summary>
    public static Character CreateBlank() => new(new byte[RecordSize]);

    /// <summary>The initial values of a new character (a level 1 human fighter).</summary>
    public static Character CreateNew(string name)
    {
        var c = CreateBlank();
        c.Name = name;
        c.Race = 1;
        c.Class = 0;
        c.Age = 18 * 52;
        c.Alignment = 1;
        for (int i = 0; i < 6; i++)
            c.SetAttribute(i, 10);
        c.Level = 1;
        c.MaxLevel = 1;
        c.Hp = c.HpMax = 10;
        c.ArmorClass = 10;
        c.SetWord(182, 1); // number of attacks
        c.SetWord(184, 2); // bare-hand damage 2d2
        c.SetWord(186, 2);
        return c;
    }
}
