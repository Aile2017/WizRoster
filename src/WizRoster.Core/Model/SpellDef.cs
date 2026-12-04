namespace WizRoster.Core.Model;

public enum SpellSchool
{
    Mage,
    Priest,
}

/// <summary>
/// One spell. <see cref="Bit"/> is its position in the character's "known spells" bits,
/// the same number as the item's SPELLPWR (mage spells from 1, then the priest spells).
/// </summary>
public sealed record SpellDef(SpellSchool School, int Order, int Level, string Name, int Bit)
{
    public override string ToString() => $"Lv{Level} {Name}";
}
