namespace WizRoster.Core.Model;

/// <summary>
/// One entry of the item table (TOBJREC, 78 bytes).
/// </summary>
public sealed record ItemDef
{
    public const int RecordSize = 78;

    public required int Index { get; init; }
    public required string Name { get; init; }
    public required string UnknownName { get; init; }
    public required int Type { get; init; }
    public required int Alignment { get; init; }
    public required bool Cursed { get; init; }
    public required int Special { get; init; }
    public required int ChangeTo { get; init; }
    public required int ChangeChance { get; init; }
    public required long Price { get; init; }
    public required int BoltacStock { get; init; }
    public required int SpellPower { get; init; }
    /// <summary>Bits of the classes that can equip it (bit n is class n).</summary>
    public required int ClassUse { get; init; }
    public required int HealPoints { get; init; }
    public required int ProtectVs { get; init; }
    public required int ResistVs { get; init; }
    public required int ArmorMod { get; init; }
    public required int HitMod { get; init; }
    public required int DamageDice { get; init; }
    public required int DamageSides { get; init; }
    public required int DamageBonus { get; init; }
    public required int ExtraSwings { get; init; }
    public required bool CriticalHit { get; init; }
    public required int PurposedVs { get; init; }

    public bool CanBeUsedBy(int classIndex) => classIndex is >= 0 and < 16 && (ClassUse & (1 << classIndex)) != 0;

    public bool IsEquipment => Type is >= 0 and <= 4;

    /// <summary>The size without the name (the PC-DOS item table has this size).</summary>
    public const int RecordSizeWithoutNames = RecordSize - 32;

    /// <summary>A note on where the name came from (for the screen), for example the original spelling in ASCII.KRN.</summary>
    public string? NameNote { get; init; }

    /// <summary>A 78-byte record with the name.</summary>
    public static ItemDef Parse(int index, ReadOnlySpan<byte> r) =>
        FromBody(index, r[32..], WizBytes.PascalString(r, 0, 15), WizBytes.PascalString(r, 16, 15), null);

    /// <summary>A 46-byte record without the name. The name is given from elsewhere.</summary>
    public static ItemDef ParseWithoutNames(int index, ReadOnlySpan<byte> body, string name, string unknownName, string? nameNote) =>
        FromBody(index, body, name, unknownName, nameNote);

    // body is the record from +32 on (from the type).
    private static ItemDef FromBody(int index, ReadOnlySpan<byte> b, string name, string unknownName, string? nameNote) => new()
    {
        Index = index,
        Name = name,
        UnknownName = unknownName,
        NameNote = nameNote,
        Type = WizBytes.S16(b, 0),
        Alignment = WizBytes.S16(b, 2),
        Cursed = WizBytes.U16(b, 4) != 0,
        Special = WizBytes.S16(b, 6),
        ChangeTo = WizBytes.S16(b, 8),
        ChangeChance = WizBytes.S16(b, 10),
        Price = WizBytes.WizLong(b, 12),
        BoltacStock = WizBytes.S16(b, 18),
        SpellPower = WizBytes.S16(b, 20),
        ClassUse = WizBytes.U16(b, 22),
        HealPoints = WizBytes.S16(b, 24),
        ProtectVs = WizBytes.U16(b, 26),
        ResistVs = WizBytes.U16(b, 28),
        ArmorMod = WizBytes.S16(b, 30),
        HitMod = WizBytes.S16(b, 32),
        DamageDice = WizBytes.S16(b, 34),
        DamageSides = WizBytes.S16(b, 36),
        DamageBonus = WizBytes.S16(b, 38),
        ExtraSwings = WizBytes.S16(b, 40),
        CriticalHit = WizBytes.U16(b, 42) != 0,
        PurposedVs = WizBytes.U16(b, 44),
    };

    /// <summary>
    /// Writes into record (the bytes of one item) only the fields of this definition that differ from current.
    /// Bytes of unknown fields and bytes with the same value are not touched. The Boltac's stock (BoltacStock) is not written (it is edited on another screen).
    /// The name is written only for records with the name (78 bytes).
    /// </summary>
    public void WriteChangesTo(Span<byte> record, bool hasNames, ItemDef current)
    {
        if (hasNames)
        {
            if (Name != current.Name)
                WizBytes.SetPascalString(record, 0, 15, Name);
            if (UnknownName != current.UnknownName)
                WizBytes.SetPascalString(record, 16, 15, UnknownName);
        }
        var b = hasNames ? record[32..] : record;
        if (Type != current.Type) WizBytes.SetU16(b, 0, Type);
        if (Alignment != current.Alignment) WizBytes.SetU16(b, 2, Alignment);
        if (Cursed != current.Cursed) WizBytes.SetU16(b, 4, Cursed ? 1 : 0);
        if (Special != current.Special) WizBytes.SetU16(b, 6, Special);
        if (ChangeTo != current.ChangeTo) WizBytes.SetU16(b, 8, ChangeTo);
        if (ChangeChance != current.ChangeChance) WizBytes.SetU16(b, 10, ChangeChance);
        if (Price != current.Price) WizBytes.SetWizLong(b, 12, Price);
        if (SpellPower != current.SpellPower) WizBytes.SetU16(b, 20, SpellPower);
        if (ClassUse != current.ClassUse) WizBytes.SetU16(b, 22, ClassUse);
        if (HealPoints != current.HealPoints) WizBytes.SetU16(b, 24, HealPoints);
        if (ProtectVs != current.ProtectVs) WizBytes.SetU16(b, 26, ProtectVs);
        if (ResistVs != current.ResistVs) WizBytes.SetU16(b, 28, ResistVs);
        if (ArmorMod != current.ArmorMod) WizBytes.SetU16(b, 30, ArmorMod);
        if (HitMod != current.HitMod) WizBytes.SetU16(b, 32, HitMod);
        if (DamageDice != current.DamageDice) WizBytes.SetU16(b, 34, DamageDice);
        if (DamageSides != current.DamageSides) WizBytes.SetU16(b, 36, DamageSides);
        if (DamageBonus != current.DamageBonus) WizBytes.SetU16(b, 38, DamageBonus);
        if (ExtraSwings != current.ExtraSwings) WizBytes.SetU16(b, 40, ExtraSwings);
        if (CriticalHit != current.CriticalHit) WizBytes.SetU16(b, 42, CriticalHit ? 1 : 0);
        if (PurposedVs != current.PurposedVs) WizBytes.SetU16(b, 44, PurposedVs);
    }

    /// <summary>The classes that can equip it. <paramref name="classNames"/> are the class names (from the disk).</summary>
    public string ClassUseText(IReadOnlyList<string> classNames)
    {
        if ((ClassUse & 0xFF) == 0xFF)
            return L.T("All classes");
        var names = Enumerable.Range(0, classNames.Count).Where(CanBeUsedBy).Select(i => classNames[i]).ToList();
        return names.Count == 0 ? L.T("None") : L.Join(names);
    }

    public override string ToString() => $"{Index:D3} {Name}";
}
