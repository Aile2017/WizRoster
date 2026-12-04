namespace WizRoster.Core.Model;

/// <summary>
/// Names for display. Each value is the game's number.
/// Races, classes, statuses and alignments are the game's own English names (used when the disk has none);
/// the other lists are labels and descriptions in the UI language.
/// </summary>
public static class GameNames
{
    /// <summary>The game's names (the same as the table of contents of SCENARIO.DATA). Not translated.</summary>
    public static readonly string[] Races = ["NO RACE", "HUMAN", "ELF", "DWARF", "GNOME", "HOBBIT"];

    public static readonly string[] Classes = ["FIGHTER", "MAGE", "PRIEST", "THIEF", "BISHOP", "SAMURAI", "LORD", "NINJA"];

    public static readonly string[] Statuses = ["OK", "AFRAID", "ASLEEP", "PARALYZED", "STONED", "DEAD", "ASHES", "LOST"];

    public static readonly string[] Alignments = ["UNALIGN", "GOOD", "NEUTRAL", "EVIL"];

    public static string[] Attributes => Translate("Strength", "I.Q.", "Piety", "Vitality", "Agility", "Luck");

    /// <summary>
    /// What the 5 LUCKSKIL (saving throw) values are used for. Confirmed from the program (p-code) of Apple II #1–#3 and PC-98 #1.
    /// The smaller the value, the easier to avoid; the game's calculation keeps it at 1 or more.
    /// </summary>
    public static string[] SavingThrows => Translate("Poison/paralysis/death", "Stoning", "Unused", "Breath/gas", "Spells/traps");

    /// <summary>Descriptions of the saving throws (tooltips).</summary>
    public static string[] SavingThrowDetails => Translate(
        "Poison, paralysis and critical hits (instant death) from enemy hits. Avoided if a random 0–19 is greater than this value.\nClass: fighter −3, samurai and lord −2, ninja −3. Race: human −1",
        "Stoning from enemy hits. Avoided if a random 0–19 is greater than this value.\nClass: priest −3, bishop and lord −2, ninja −2. Race: gnome −2",
        "Not used by any check (only the value is calculated).\nClass: bishop −2, ninja −4. Race: elf −2",
        "Breath (half damage) and the gas bomb chest trap. Avoided if a random 0–19 is at least this value.\nClass: thief −3, ninja −3. Race: dwarf −4",
        "Spells and chest traps (those that depend on the class).\nClass: mage −3, bishop and samurai −2, ninja −2. Race: hobbit −3");

    /// <summary>The saving throw formula (for display).</summary>
    public static string SavingThrowFormula => L.T(
        "The game's calculation: 20 − level ÷ 5 − luck ÷ 6, minus the class and race amounts (none goes below 1). 16 right after creation.\nThe field holds 0–31, but the game's calculation gives 1–19.");

    /// <summary>Item types (TOBJTYPE).</summary>
    public static string[] ItemTypes => Translate("Weapon", "Armor", "Shield", "Helmet", "Gauntlets", "Special", "Misc");

    /// <summary>Monster classes (0–13). The purposed-against and protection bits of items use the same numbers.</summary>
    public static string[] MonsterClasses => Translate(
        "Fighter", "Mage", "Priest", "Thief", "Humanoid", "Giant", "Mythical", "Dragon", "Animal", "Were", "Undead", "Demon", "Insect", "Enchanted");

    /// <summary>Kinds of breath (0 = none). The same numbers as the resistance bits.</summary>
    public static string[] Breaths => Translate("None", "Fire", "Cold", "Poison", "Level drain", "Stoning");

    /// <summary>Resistance bits (WEPVSTY3). 1–5 are the same numbers as breaths. The meaning of 0 and 6 is not confirmed.</summary>
    public static string[] ResistBits => Translate("Non-elemental spells", "Fire", "Cold", "Poison", "Level drain", "Stoning", "Bit 6 (unused)");

    /// <summary>Monster special ability bits (SPPC).</summary>
    public static string[] MonsterSpecials => Translate("Stones", "Poisons", "Paralyzes", "Critical hit", "Sleeps", "Runs away", "Calls for help");

    /// <summary>Chest trap bits (BTRAPTYP). Bit 3 is one of 5 kinds (chosen by the REWARDS trap code).</summary>
    public static string[] ChestTraps => Translate(
        "No trap", "Poison needle", "Gas bomb", "Crossbow bolt/exploding box/splinters/blades/stunner", "Teleporter", "Mage blaster", "Priest blaster", "Alarm");

    /// <summary>
    /// Special power of an item (SPECIAL, 1–30). 0 and −1 mean none.
    /// Confirmed by analyzing the program of Apple II #1–#3 (docs/analysis/04-items-and-spells.md 1.1).
    /// </summary>
    public static string ItemSpecial(int value) => value switch
    {
        <= 0 => L.T("None"),
        >= 1 and <= 6 => $"{Attributes[value - 1]} +1",
        >= 7 and <= 12 => $"{Attributes[value - 7]} −1",
        13 => L.T("1 year younger"),
        14 => L.T("1 year older"),
        15 => L.T("Become a samurai"),
        16 => L.T("Become a lord"),
        17 => L.T("Become a ninja"),
        18 => L.T("Gold +50,000"),
        19 => L.T("Experience +50,000"),
        20 => L.T("Lost (LOST)"),
        21 => L.T("Fully restores the user"),
        22 => L.T("Max HP +1"),
        23 => L.T("Restores the HP of the whole party"),
        24 => L.T("Become a samurai, lord or ninja (random)"),
        25 => L.T("Become a basic class and die"),
        26 => L.T("Spell points to 9"),
        27 => L.T("Spell points to 9 and forget spells"),
        28 => L.T("Crystal of good (#3)"),
        29 => L.T("Crystal of evil (#3)"),
        30 => L.T("Scrying (#3)"),
        _ => Unknown(value),
    };

    /// <summary>"Unknown (n)".</summary>
    public static string Unknown(int value) => L.F("Unknown ({0})", value);

    public static string Lookup(string[] names, int value) =>
        value >= 0 && value < names.Length ? names[value] : Unknown(value);

    /// <summary>Lists the names of the set bits. Bits without a name are "Bit n". "None" if no bit is set.</summary>
    public static string BitNames(int bits, string[] names)
    {
        var list = new List<string>();
        for (int i = 0; i < 16; i++)
        {
            if ((bits & (1 << i)) != 0)
                list.Add(i < names.Length ? names[i] : L.F("Bit {0}", i));
        }
        return list.Count == 0 ? L.T("None") : L.Join(list);
    }

    private static string[] Translate(params string[] english) => [.. english.Select(L.T)];
}
