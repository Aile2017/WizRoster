using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster.Core.IO;

/// <summary>
/// Exporting and importing one character.
/// <list type="bullet">
/// <item>.wchr: the 208 bytes of raw data. Restored exactly.</item>
/// <item>.json: a readable form. On import, Raw is the base and each field's value overwrites it.</item>
/// </list>
/// </summary>
public static class CharacterFile
{
    public const string RawExtension = ".wchr";
    public const string JsonExtension = ".json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static void Save(string path, Character c, ScenarioFile scenario)
    {
        if (Path.GetExtension(path).Equals(JsonExtension, StringComparison.OrdinalIgnoreCase))
            File.WriteAllText(path, JsonSerializer.Serialize(ToDto(c, scenario), JsonOptions));
        else
            File.WriteAllBytes(path, c.Raw);
    }

    public static Character Load(string path)
    {
        if (Path.GetExtension(path).Equals(JsonExtension, StringComparison.OrdinalIgnoreCase))
        {
            var dto = JsonSerializer.Deserialize<CharacterDto>(File.ReadAllText(path), JsonOptions)
                      ?? throw new InvalidDataException(L.T("The JSON is empty."));
            return FromDto(dto);
        }
        byte[] raw = File.ReadAllBytes(path);
        if (raw.Length != Character.RecordSize)
            throw new InvalidDataException(L.F("A character file should be {0} bytes, but it is {1} bytes.", Character.RecordSize, raw.Length));
        return new Character(raw);
    }

    public sealed class CharacterDto
    {
        public int Format { get; set; } = 1;
        public string Name { get; set; } = "";
        public string Password { get; set; } = "";
        public bool InMaze { get; set; }
        public int Race { get; set; }
        public string? RaceName { get; set; }
        public int Class { get; set; }
        public string? ClassName { get; set; }
        public int Age { get; set; }
        public int Status { get; set; }
        public string? StatusName { get; set; }
        public int Alignment { get; set; }
        public string? AlignmentName { get; set; }
        /// <summary>Strength, IQ, Piety, Vitality, Agility, Luck</summary>
        public int[] Attributes { get; set; } = new int[6];
        public int[] SavingThrows { get; set; } = new int[5];
        public long Gold { get; set; }
        public long Experience { get; set; }
        public int Level { get; set; }
        public int MaxLevel { get; set; }
        public int Hp { get; set; }
        public int HpMax { get; set; }
        public int ArmorClass { get; set; }
        public List<ItemDto> Items { get; set; } = [];
        /// <summary>Bit numbers of the known spells.</summary>
        public List<int> Spells { get; set; } = [];
        public List<string>? SpellNames { get; set; }
        public int[] MageSpellPoints { get; set; } = new int[7];
        public int[] PriestSpellPoints { get; set; } = new int[7];
        /// <summary>Fields whose meaning is not known. The key is the position, such as "+174".</summary>
        public Dictionary<string, int> Extra { get; set; } = [];
        /// <summary>The 208 bytes of raw data (hex). The base for importing.</summary>
        public string? Raw { get; set; }
    }

    public sealed class ItemDto
    {
        public int Index { get; set; }
        public string? Name { get; set; }
        public bool Equipped { get; set; }
        public bool Cursed { get; set; }
        public bool Identified { get; set; }
    }

    public static CharacterDto ToDto(Character c, ScenarioFile? scenario)
    {
        var names = scenario?.Names ?? NameTables.Default;
        var dto = new CharacterDto
        {
            Name = c.Name,
            Password = c.Password,
            InMaze = c.InMaze,
            Race = c.Race,
            RaceName = names.Race(c.Race),
            Class = c.Class,
            ClassName = names.Class(c.Class),
            Age = c.Age,
            Status = c.Status,
            StatusName = names.Status(c.Status),
            Alignment = c.Alignment,
            AlignmentName = names.Alignment(c.Alignment),
            Attributes = Enumerable.Range(0, 6).Select(c.GetAttribute).ToArray(),
            SavingThrows = Enumerable.Range(0, 5).Select(c.GetSavingThrow).ToArray(),
            Gold = c.Gold,
            Experience = c.Experience,
            Level = c.Level,
            MaxLevel = c.MaxLevel,
            Hp = c.Hp,
            HpMax = c.HpMax,
            ArmorClass = c.ArmorClass,
            Items = c.GetItems().Select(p => new ItemDto
            {
                Index = p.ItemIndex,
                Name = scenario?.ResolveItem(p.ItemIndex)?.Name,
                Equipped = p.Equipped,
                Cursed = p.Cursed,
                Identified = p.Identified,
            }).ToList(),
            Spells = Enumerable.Range(0, Character.SpellBitCount).Where(c.KnowsSpell).ToList(),
            MageSpellPoints = Enumerable.Range(1, 7).Select(c.GetMageSpellPoints).ToArray(),
            PriestSpellPoints = Enumerable.Range(1, 7).Select(c.GetPriestSpellPoints).ToArray(),
            Extra = RawFields.Extra.ToDictionary(f => $"+{f.Offset}", f => f.Signed ? c.SignedWord(f.Offset) : c.Word(f.Offset)),
            Raw = Convert.ToHexString(c.Raw),
        };
        if (scenario != null)
            dto.SpellNames = dto.Spells.Select(b => scenario.FindSpell(b)?.Name ?? $"#{b}").ToList();
        return dto;
    }

    /// <summary>
    /// Checks that the JSON values are in the same ranges as the input fields on the screen. If any are out of range, throws with all of them listed.
    /// </summary>
    /// <exception cref="InvalidDataException">A value is out of range.</exception>
    public static void Validate(CharacterDto dto)
    {
        var errors = new List<string>();
        void Range(string name, long value, long min, long max)
        {
            if (value < min || value > max)
                errors.Add($"{name} {value:N0}({min:N0}〜{max:N0})");
        }

        if (!ValueRanges.IsValidNameText(dto.Name ?? ""))
            errors.Add(L.F("Name \"{0}\" (up to {1} letters, digits and symbols)", dto.Name, ValueRanges.NameMaxLength));
        if (!ValueRanges.IsValidNameText(dto.Password ?? ""))
            errors.Add(L.F("Password \"{0}\" (up to {1} letters, digits and symbols)", dto.Password, ValueRanges.NameMaxLength));

        Range(L.T("Race"), dto.Race, 0, ValueRanges.IntegerMax);
        Range(L.T("Class"), dto.Class, 0, ValueRanges.IntegerMax);
        Range(L.T("Status"), dto.Status, 0, ValueRanges.IntegerMax);
        Range(L.T("Alignment"), dto.Alignment, 0, ValueRanges.IntegerMax);
        Range(L.T("Age"), dto.Age, 0, ValueRanges.IntegerMax);
        Range(L.T("Level"), dto.Level, 0, ValueRanges.IntegerMax);
        Range(L.T("Max level"), dto.MaxLevel, 0, ValueRanges.IntegerMax);
        Range("HP", dto.Hp, 0, ValueRanges.IntegerMax);
        Range(L.T("Max HP"), dto.HpMax, 0, ValueRanges.IntegerMax);
        Range("AC", dto.ArmorClass, ValueRanges.IntegerMin, ValueRanges.IntegerMax);
        Range(L.T("Gold"), dto.Gold, 0, WizBytes.WizLongMax);
        Range(L.T("Experience"), dto.Experience, 0, WizBytes.WizLongMax);

        if (dto.Attributes == null)
            errors.Add(L.T("Attributes are missing."));
        else
            for (int i = 0; i < dto.Attributes.Length; i++)
                Range(L.F("Attribute {0}", i < GameNames.Attributes.Length ? GameNames.Attributes[i] : i.ToString()), dto.Attributes[i], 0, ValueRanges.Packed5Max);

        if (dto.SavingThrows == null)
            errors.Add(L.T("Saving throws are missing."));
        else
            for (int i = 0; i < dto.SavingThrows.Length; i++)
                Range(L.F("Saving throw {0} ({1})", i + 1, i < GameNames.SavingThrows.Length ? GameNames.SavingThrows[i] : "?"),
                    dto.SavingThrows[i], 0, ValueRanges.Packed5Max);

        if (dto.MageSpellPoints == null)
            errors.Add(L.T("Mage spell points are missing."));
        else
            for (int i = 0; i < dto.MageSpellPoints.Length; i++)
                Range(L.F("Mage spell points Lv{0}", i + 1), dto.MageSpellPoints[i], 0, ValueRanges.SpellPointsMax);

        if (dto.PriestSpellPoints == null)
            errors.Add(L.T("Priest spell points are missing."));
        else
            for (int i = 0; i < dto.PriestSpellPoints.Length; i++)
                Range(L.F("Priest spell points Lv{0}", i + 1), dto.PriestSpellPoints[i], 0, ValueRanges.SpellPointsMax);

        if (dto.Items == null)
            errors.Add(L.T("Possessions are missing."));
        else
        {
            if (dto.Items.Count > Character.MaxItems)
                errors.Add(L.F("Number of possessions {0} (up to {1})", dto.Items.Count, Character.MaxItems));
            for (int i = 0; i < dto.Items.Count; i++)
            {
                if (dto.Items[i] == null)
                    errors.Add(L.F("Possession {0} is missing.", i + 1));
                else
                    Range(L.F("Item number of possession {0}", i + 1), dto.Items[i].Index, 0, ValueRanges.IntegerMax);
            }
        }

        if (dto.Spells == null)
            errors.Add(L.T("Spells are missing."));
        else
            foreach (int bit in dto.Spells)
                Range(L.T("Spell number"), bit, 0, Character.SpellBitCount - 1);

        if (dto.Extra == null)
            errors.Add(L.T("Extra fields are missing."));
        else
        {
            foreach (var (key, value) in dto.Extra)
            {
                var field = RawFields.Extra.FirstOrDefault(f => $"+{f.Offset}" == key);
                if (field == null)
                    errors.Add(L.F("\"{0}\" in Extra (allowed: {1})", key, string.Join(", ", RawFields.Extra.Select(f => $"+{f.Offset}"))));
                else if (field.Signed)
                    Range($"Extra {key}", value, ValueRanges.IntegerMin, ValueRanges.IntegerMax);
                else
                    Range($"Extra {key}", value, 0, ushort.MaxValue);
            }
        }

        if (errors.Count > 0)
            throw new InvalidDataException(L.T("The JSON has values out of range.") + "\n" + string.Join("\n", errors.Select(e => "- " + e)));
    }

    public static Character FromDto(CharacterDto dto)
    {
        Validate(dto);
        Character c;
        if (!string.IsNullOrEmpty(dto.Raw))
        {
            byte[] raw = Convert.FromHexString(dto.Raw);
            if (raw.Length != Character.RecordSize)
                throw new InvalidDataException(L.T("Raw is not 208 bytes long."));
            c = new Character(raw);
        }
        else
        {
            c = Character.CreateBlank();
        }

        c.Name = dto.Name ?? "";
        c.Password = dto.Password ?? "";
        c.InMaze = dto.InMaze;
        c.Race = dto.Race;
        c.Class = dto.Class;
        c.Age = dto.Age;
        c.Status = dto.Status;
        c.Alignment = dto.Alignment;
        for (int i = 0; i < 6 && i < dto.Attributes.Length; i++)
            c.SetAttribute(i, dto.Attributes[i]);
        for (int i = 0; i < 5 && i < dto.SavingThrows.Length; i++)
            c.SetSavingThrow(i, dto.SavingThrows[i]);
        c.Gold = dto.Gold;
        c.Experience = dto.Experience;
        c.Level = dto.Level;
        c.MaxLevel = dto.MaxLevel;
        c.Hp = dto.Hp;
        c.HpMax = dto.HpMax;
        c.ArmorClass = dto.ArmorClass;
        c.SetItems(dto.Items.Select(i => new Possession(i.Equipped, i.Cursed, i.Identified, i.Index)).ToList());
        for (int bit = 0; bit < Character.SpellBitCount; bit++)
            c.SetKnowsSpell(bit, dto.Spells.Contains(bit));
        for (int lv = 1; lv <= 7; lv++)
        {
            if (lv - 1 < dto.MageSpellPoints.Length)
                c.SetMageSpellPoints(lv, dto.MageSpellPoints[lv - 1]);
            if (lv - 1 < dto.PriestSpellPoints.Length)
                c.SetPriestSpellPoints(lv, dto.PriestSpellPoints[lv - 1]);
        }
        foreach (var (key, value) in dto.Extra)
        {
            var field = RawFields.Extra.First(f => $"+{f.Offset}" == key); // checked in Validate
            c.SetWord(field.Offset, value);
        }
        return c;
    }
}
