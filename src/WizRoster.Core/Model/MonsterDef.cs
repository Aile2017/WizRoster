namespace WizRoster.Core.Model;

/// <summary>Dice (THPREC): count d sides + bonus.</summary>
public readonly record struct Dice(int Count, int Sides, int Bonus)
{
    public static Dice Read(ReadOnlySpan<byte> b, int offset) =>
        new(WizBytes.S16(b, offset), WizBytes.S16(b, offset + 2), WizBytes.S16(b, offset + 4));

    public int Min => Count + Bonus;
    public int Max => Count * Sides + Bonus;

    public override string ToString() => Bonus == 0 ? $"{Count}d{Sides}" : $"{Count}d{Sides}{Bonus:+0;-0}";
}

/// <summary>
/// One entry of the monster table (TENEMY, 158 bytes; 94 bytes in the versions without names).
/// After the 4 names (unidentified name, its plural, name, its plural; STRING[15] each) come
/// the picture, group size, HP, class, AC, attacks (count and 7 dice), experience, level drain, HP regeneration, 2 rewards,
/// the partner and its chance, mage and priest spell levels, the appearance limit, breath, spell resistance, resistances and special abilities.
/// </summary>
public sealed record MonsterDef
{
    public const int RecordSize = 158;
    public const int RecordSizeWithoutNames = RecordSize - 64;
    public const int MaxAttacks = 7;

    public required int Index { get; init; }
    public required string UnknownName { get; init; }
    public required string UnknownNamePlural { get; init; }
    public required string Name { get; init; }
    public required string NamePlural { get; init; }

    public required int Picture { get; init; }
    /// <summary>Group size (CALC1).</summary>
    public required Dice GroupSize { get; init; }
    /// <summary>HP (HPREC). The number of dice is the monster's level.</summary>
    public required Dice HitPoints { get; init; }
    /// <summary>Class (0–13). The same numbers as the bits of the item's slay and protection targets.</summary>
    public required int Class { get; init; }
    public required int ArmorClass { get; init; }
    /// <summary>Number of attacks (RECSN; 0–7).</summary>
    public required int AttackCount { get; init; }
    /// <summary>The 7 attack dice (only the first AttackCount are used; the rest are old values).</summary>
    public required IReadOnlyList<Dice> AttackDice { get; init; }
    /// <summary>The attacks (RECSN damage dice).</summary>
    public IReadOnlyList<Dice> Attacks => AttackDice.Take(Math.Clamp(AttackCount, 0, MaxAttacks)).ToList();
    /// <summary>Experience (EXPAMT). All 0 in the #1 data.</summary>
    public required long Experience { get; init; }
    public required int LevelDrain { get; init; }
    public required int HealPoints { get; init; }
    /// <summary>Rewards (REWARD1 = wandering, REWARD2 = in a room). Reward table numbers.</summary>
    public required int Reward1 { get; init; }
    public required int Reward2 { get; init; }
    /// <summary>The monster number of the partner that appears with it, and its chance (%).</summary>
    public required int Team { get; init; }
    public required int TeamPercent { get; init; }
    public required int MageSpellLevel { get; init; }
    public required int PriestSpellLevel { get; init; }
    /// <summary>The appearance limit (UNIQUE). −1 is unlimited.</summary>
    public required int Unique { get; init; }
    /// <summary>The breath type (0 = none).</summary>
    public required int Breath { get; init; }
    /// <summary>Spell resistance (%).</summary>
    public required int SpellResistance { get; init; }
    /// <summary>Resistance bits (WEPVSTY3).</summary>
    public required int ResistBits { get; init; }
    /// <summary>Special ability bits (SPPC).</summary>
    public required int SpecialBits { get; init; }

    /// <summary>A 158-byte record with the names.</summary>
    public static MonsterDef Parse(int index, ReadOnlySpan<byte> r) =>
        FromBody(index, r[64..],
            WizBytes.PascalString(r, 0, 15), WizBytes.PascalString(r, 16, 15),
            WizBytes.PascalString(r, 32, 15), WizBytes.PascalString(r, 48, 15));

    /// <summary>A 94-byte record without the names. The names are given from elsewhere.</summary>
    public static MonsterDef ParseWithoutNames(int index, ReadOnlySpan<byte> body,
        string unknownName, string unknownNamePlural, string name, string namePlural) =>
        FromBody(index, body, unknownName, unknownNamePlural, name, namePlural);

    // body is after the names (from the picture).
    private static MonsterDef FromBody(int index, ReadOnlySpan<byte> b,
        string unknownName, string unknownNamePlural, string name, string namePlural)
    {
        var attacks = new Dice[MaxAttacks];
        for (int i = 0; i < MaxAttacks; i++)
            attacks[i] = Dice.Read(b, 20 + i * 6);

        return new MonsterDef
        {
            Index = index,
            UnknownName = unknownName,
            UnknownNamePlural = unknownNamePlural,
            Name = name,
            NamePlural = namePlural,
            Picture = WizBytes.S16(b, 0),
            GroupSize = Dice.Read(b, 2),
            HitPoints = Dice.Read(b, 8),
            Class = WizBytes.S16(b, 14),
            ArmorClass = WizBytes.S16(b, 16),
            AttackCount = Math.Clamp((int)WizBytes.S16(b, 18), 0, MaxAttacks),
            AttackDice = attacks,
            Experience = WizBytes.WizLong(b, 62),
            LevelDrain = WizBytes.S16(b, 68),
            HealPoints = WizBytes.S16(b, 70),
            Reward1 = WizBytes.S16(b, 72),
            Reward2 = WizBytes.S16(b, 74),
            Team = WizBytes.S16(b, 76),
            TeamPercent = WizBytes.S16(b, 78),
            MageSpellLevel = WizBytes.S16(b, 80),
            PriestSpellLevel = WizBytes.S16(b, 82),
            Unique = WizBytes.S16(b, 84),
            Breath = WizBytes.S16(b, 86),
            SpellResistance = WizBytes.S16(b, 88),
            ResistBits = WizBytes.U16(b, 90),
            SpecialBits = WizBytes.U16(b, 92),
        };
    }

    /// <summary>
    /// Writes into record (the bytes of one monster) only the fields of this definition that differ from current.
    /// Bytes of unknown fields and bytes with the same value are not touched. Experience is not written (it is 0 in all the data and seems to be calculated by the game). The names are written only for records with the names (158 bytes).
    /// </summary>
    public void WriteChangesTo(Span<byte> record, bool hasNames, MonsterDef current)
    {
        if (hasNames)
        {
            if (UnknownName != current.UnknownName) WizBytes.SetPascalString(record, 0, 15, UnknownName);
            if (UnknownNamePlural != current.UnknownNamePlural) WizBytes.SetPascalString(record, 16, 15, UnknownNamePlural);
            if (Name != current.Name) WizBytes.SetPascalString(record, 32, 15, Name);
            if (NamePlural != current.NamePlural) WizBytes.SetPascalString(record, 48, 15, NamePlural);
        }
        var b = hasNames ? record[64..] : record;
        if (Picture != current.Picture) WizBytes.SetU16(b, 0, Picture);
        WriteDice(b, 2, GroupSize, current.GroupSize);
        WriteDice(b, 8, HitPoints, current.HitPoints);
        if (Class != current.Class) WizBytes.SetU16(b, 14, Class);
        if (ArmorClass != current.ArmorClass) WizBytes.SetU16(b, 16, ArmorClass);
        if (AttackCount != current.AttackCount) WizBytes.SetU16(b, 18, AttackCount);
        for (int i = 0; i < MaxAttacks; i++)
            WriteDice(b, 20 + i * 6, AttackDice[i], current.AttackDice[i]);
        if (LevelDrain != current.LevelDrain) WizBytes.SetU16(b, 68, LevelDrain);
        if (HealPoints != current.HealPoints) WizBytes.SetU16(b, 70, HealPoints);
        if (Reward1 != current.Reward1) WizBytes.SetU16(b, 72, Reward1);
        if (Reward2 != current.Reward2) WizBytes.SetU16(b, 74, Reward2);
        if (Team != current.Team) WizBytes.SetU16(b, 76, Team);
        if (TeamPercent != current.TeamPercent) WizBytes.SetU16(b, 78, TeamPercent);
        if (MageSpellLevel != current.MageSpellLevel) WizBytes.SetU16(b, 80, MageSpellLevel);
        if (PriestSpellLevel != current.PriestSpellLevel) WizBytes.SetU16(b, 82, PriestSpellLevel);
        if (Unique != current.Unique) WizBytes.SetU16(b, 84, Unique);
        if (Breath != current.Breath) WizBytes.SetU16(b, 86, Breath);
        if (SpellResistance != current.SpellResistance) WizBytes.SetU16(b, 88, SpellResistance);
        if (ResistBits != current.ResistBits) WizBytes.SetU16(b, 90, ResistBits);
        if (SpecialBits != current.SpecialBits) WizBytes.SetU16(b, 92, SpecialBits);
    }

    private static void WriteDice(Span<byte> b, int offset, Dice value, Dice current)
    {
        if (value.Count != current.Count) WizBytes.SetU16(b, offset, value.Count);
        if (value.Sides != current.Sides) WizBytes.SetU16(b, offset + 2, value.Sides);
        if (value.Bonus != current.Bonus) WizBytes.SetU16(b, offset + 4, value.Bonus);
    }
}
