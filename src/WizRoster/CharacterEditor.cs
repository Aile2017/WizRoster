using System.Text;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;
using static WizRoster.UiHelpers;

namespace WizRoster;

/// <summary>
/// The editing screen of one character. One instance is shared by the 20 tabs.
/// Input is written to the raw data of the <see cref="Character"/> at once.
/// </summary>
internal sealed class CharacterEditor : UserControl
{
    private ScenarioFile? _scenario;
    private Character? _character;
    private bool _loading;

    // Basics
    private readonly TextBox _name = new() { MaxLength = 15, Width = 160 };
    private readonly TextBox _password = new() { MaxLength = 15, Width = 160 };
    private readonly ComboBox _race = EnumCombo(GameNames.Races);
    private readonly ComboBox _class = EnumCombo(GameNames.Classes);
    private readonly ComboBox _align = EnumCombo(GameNames.Alignments);
    private readonly ComboBox _status = EnumCombo(GameNames.Statuses);
    private readonly NumericUpDown _age = Num(0, ValueRanges.IntegerMax);
    private readonly Label _ageYears = Label("");
    private readonly CheckBox _inMaze = new() { Text = L.T("In the maze"), AutoSize = true };
    private readonly NumericUpDown _level = Num(0, ValueRanges.IntegerMax);
    private readonly NumericUpDown _maxLevel = Num(0, ValueRanges.IntegerMax);
    private readonly NumericUpDown _hp = Num(0, ValueRanges.IntegerMax);
    private readonly NumericUpDown _hpMax = Num(0, ValueRanges.IntegerMax);
    private readonly NumericUpDown _ac = Num(ValueRanges.IntegerMin, ValueRanges.IntegerMax);
    private readonly NumericUpDown _poison = Num(0, ValueRanges.IntegerMax);
    private readonly Label _poisonNote = new() { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 6, 3, 3) };
    private readonly NumericUpDown _gold = Num(0, WizBytes.WizLongMax, 140);
    private readonly NumericUpDown _exp = Num(0, WizBytes.WizLongMax, 140);
    private readonly Button _expSync = new() { Text = L.T("Match level"), AutoSize = true };
    private readonly Label _expInfo = new() { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 3) };

    private readonly NumericUpDown[] _attrs = Enumerable.Range(0, 6).Select(_ => Num(0, ValueRanges.Packed5Max, 60)).ToArray();
    private readonly NumericUpDown[] _saves = Enumerable.Range(0, 5).Select(_ => Num(0, ValueRanges.Packed5Max, 60)).ToArray();

    // Possessions
    private readonly ItemListEditor _items = new() { Dock = DockStyle.Top };

    // Spells
    private readonly CheckedListBox _mageSpells = new() { CheckOnClick = true, IntegralHeight = false, Height = 220, Width = 180 };
    private readonly CheckedListBox _priestSpells = new() { CheckOnClick = true, IntegralHeight = false, Height = 220, Width = 180 };
    private readonly NumericUpDown[] _mageSp = Enumerable.Range(0, 7).Select(_ => Num(0, ValueRanges.SpellPointsMax, 40)).ToArray();
    private readonly NumericUpDown[] _priestSp = Enumerable.Range(0, 7).Select(_ => Num(0, ValueRanges.SpellPointsMax, 40)).ToArray();

    // Other
    private readonly DataGridView _rawGrid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.CellSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
    };
    private readonly TextBox _hex = new()
    {
        Multiline = true,
        ReadOnly = true,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 9.5f),
        ScrollBars = ScrollBars.Vertical,
        WordWrap = false,
    };
    private readonly ListBox _warnings = new() { Dock = DockStyle.Fill, HorizontalScrollbar = true };
    private readonly ToolTip _tips = new() { AutoPopDelay = 20000, InitialDelay = 300 };

    public CharacterEditor()
    {
        Dock = DockStyle.Fill;
        BuildLayout();
        WireEvents();
        Enabled = false;
    }

    /// <summary>Raised when input changes the contents.</summary>
    public event EventHandler? CharacterChanged;

    public Character? Character => _character;

    /// <summary>Switches the master data (when an image is opened).</summary>
    public void SetScenario(ScenarioFile scenario)
    {
        _scenario = scenario;
        _loading = true;
        try
        {
            _items.SetScenario(scenario);
            FillSpellList(_mageSpells, scenario.MageSpells);
            FillSpellList(_priestSpells, scenario.PriestSpells);
            FillEnumCombo(_race, scenario.Names.Races);
            FillEnumCombo(_class, scenario.Names.Classes);
            FillEnumCombo(_align, scenario.Names.Alignments);
            FillEnumCombo(_status, scenario.Names.Statuses);
        }
        finally
        {
            _loading = false;
        }
    }

    public void Bind(Character character)
    {
        _character = character;
        Enabled = true;
        LoadAll();
    }

    /// <summary>While an empty slot is shown, no character is edited.</summary>
    public void Unbind()
    {
        _character = null;
        _items.Bind(null);
        Enabled = false;
    }

    /// <summary>Reads the character into the screen again (after it was changed from outside).</summary>
    public void Reload() => LoadAll();

    // ---- Handy bulk operations ----

    public void LearnAllSpells(SpellSchool school)
    {
        if (_character == null || _scenario == null)
            return;
        var spells = school == SpellSchool.Mage ? _scenario.MageSpells : _scenario.PriestSpells;
        foreach (var s in spells)
            _character.SetKnowsSpell(s.Bit, true);

        // The spell points too are set to what the game calculates for this class and level
        var points = SpellPoints.Compute(_character, school, spells);
        for (int lv = 1; lv <= 7; lv++)
        {
            if (school == SpellSchool.Mage)
                _character.SetMageSpellPoints(lv, points[lv - 1]);
            else
                _character.SetPriestSpellPoints(lv, points[lv - 1]);
        }
        AfterBulkChange();
    }

    public void ForgetAllSpells()
    {
        if (_character == null)
            return;
        for (int bit = 0; bit < Character.SpellBitCount; bit++)
            _character.SetKnowsSpell(bit, false);
        AfterBulkChange();
    }

    /// <summary>Sets the experience to the smallest value needed for the current level. Does nothing if there is no experience table.</summary>
    public void SyncExperienceToLevel()
    {
        if (_character == null || _scenario?.Experience is not { } table || !ExperienceTable.IsValidClass(_character.Class))
            return;
        _character.Experience = table.RequiredExperience(_character.Class, _character.Level);
        AfterBulkChange();
    }

    public void HealFull()
    {
        if (_character == null)
            return;
        _character.Hp = _character.HpMax;
        AfterBulkChange();
    }

    public void CureStatus()
    {
        if (_character == null)
            return;
        _character.Cure();
        AfterBulkChange();
    }

    public void IdentifyAndUncurseItems()
    {
        if (_character == null)
            return;
        _character.SetItems(_character.GetItems().Select(p => p with { Cursed = false, Identified = true }).ToList());
        AfterBulkChange();
    }

    private void AfterBulkChange()
    {
        LoadAll();
        CharacterChanged?.Invoke(this, EventArgs.Empty);
    }

    // ---- Building the screen ----

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            AutoScroll = true,
            AutoScrollMinSize = new Size(1250, 740), // scrolls when narrower than this
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(Column(BuildBasic(), BuildAttributes()), 0, 0);
        root.Controls.Add(Column(BuildItems(), BuildSpells()), 1, 0);
        root.Controls.Add(BuildRight(), 2, 0);
        Controls.Add(root);
    }

    private static Control Column(params Control[] groups)
    {
        var col = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        foreach (var g in groups)
        {
            col.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            col.Controls.Add(g);
        }
        return col;
    }

    private Control BuildBasic()
    {
        var t = FormTable();
        AddRow(t, L.T("Name"), _name);
        AddRow(t, L.T("Password"), _password);
        AddRow(t, L.T("Race"), _race);
        AddRow(t, L.T("Class"), _class);
        AddRow(t, L.T("Alignment"), _align);
        AddRow(t, L.T("Status"), _status);
        AddRow(t, L.T("Poison"), _poison, _poisonNote);
        AddRow(t, L.T("Age (weeks)"), _age, _ageYears);
        AddRow(t, "", _inMaze);
        AddRow(t, L.T("Level"), _level, Label(L.T("Max")), _maxLevel);
        AddRow(t, "HP", _hp, Label("/"), _hpMax);
        AddRow(t, "AC", _ac);
        AddRow(t, L.T("Gold"), _gold);
        AddRow(t, L.T("Experience"), _exp, _expSync);
        AddRow(t, "", _expInfo);
        return Group(L.T("Basic"), t);
    }

    private Control BuildAttributes()
    {
        var t = FormTable(4);
        for (int i = 0; i < 6; i += 2)
        {
            int row = t.RowCount++;
            t.Controls.Add(Label(GameNames.Attributes[i]), 0, row);
            t.Controls.Add(_attrs[i], 1, row);
            t.Controls.Add(Label(GameNames.Attributes[i + 1]), 2, row);
            t.Controls.Add(_attrs[i + 1], 3, row);
        }
        var attrGroup = Group(L.T("Attributes (0–31; the game's maximum is 18)"), t);

        var s = FormTable(4);
        for (int i = 0; i < 5; i++)
        {
            int row = i / 2;
            if (row >= s.RowCount)
                s.RowCount = row + 1;
            var label = Label(GameNames.SavingThrows[i]);
            string tip = GameNames.SavingThrowDetails[i] + "\n\n" + GameNames.SavingThrowFormula;
            _tips.SetToolTip(label, tip);
            _tips.SetToolTip(_saves[i], tip);
            s.Controls.Add(label, i % 2 * 2, row);
            s.Controls.Add(_saves[i], i % 2 * 2 + 1, row);
        }
        var saveGroup = Group(L.T("Saving throws (lower is better)"), s);
        _tips.SetToolTip(saveGroup, GameNames.SavingThrowFormula);
        return Column(attrGroup, saveGroup);
    }

    private Control BuildItems() => Group(L.T("Possessions (empty rows are moved up)"), _items);

    private Control BuildSpells()
    {
        var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top };
        t.Controls.Add(Label(L.T("Mage")), 0, 0);
        t.Controls.Add(Label(L.T("Priest")), 1, 0);
        t.Controls.Add(_mageSpells, 0, 1);
        t.Controls.Add(_priestSpells, 1, 1);

        var sp = new TableLayoutPanel { ColumnCount = 8, AutoSize = true, Dock = DockStyle.Top };
        sp.Controls.Add(Label(L.T("Points")), 0, 0);
        for (int lv = 0; lv < 7; lv++)
            sp.Controls.Add(Label($"Lv{lv + 1}"), lv + 1, 0);
        sp.Controls.Add(Label(L.T("Mage")), 0, 1);
        sp.Controls.Add(Label(L.T("Priest")), 0, 2);
        // The tab order follows the order of adding, so mage Lv1–7 first, then priest Lv1–7
        for (int lv = 0; lv < 7; lv++)
            sp.Controls.Add(_mageSp[lv], lv + 1, 1);
        for (int lv = 0; lv < 7; lv++)
            sp.Controls.Add(_priestSp[lv], lv + 1, 2);

        var note = Label(L.T("* The game may recalculate the points from the spells known and the level."));
        note.ForeColor = SystemColors.GrayText;

        var panel = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top };
        panel.Controls.Add(t);
        panel.Controls.Add(sp);
        panel.Controls.Add(note);
        return Group(L.T("Spells"), panel);
    }

    private Control BuildRight()
    {
        _rawGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Offset", HeaderText = L.T("Offset"), ReadOnly = true, FillWeight = 12 });
        _rawGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Field", HeaderText = L.T("Name"), ReadOnly = true, FillWeight = 25 });
        _rawGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Value", HeaderText = L.T("Value"), FillWeight = 15 });
        _rawGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Desc", HeaderText = L.T("Description"), ReadOnly = true, FillWeight = 48 });
        foreach (var f in RawFields.Extra)
        {
            int row = _rawGrid.Rows.Add($"+{f.Offset}", f.Name, "", f.Description);
            _rawGrid.Rows[row].Tag = f;
        }

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var rawPage = new TabPage(L.T("Other (raw values)"));
        rawPage.Controls.Add(_rawGrid);
        var hexPage = new TabPage(L.T("Hex (208 bytes)"));
        hexPage.Controls.Add(_hex);
        tabs.TabPages.Add(rawPage);
        tabs.TabPages.Add(hexPage);

        var warnGroup = new GroupBox { Text = L.T("Warnings (things that break the game's rules)"), Dock = DockStyle.Fill };
        warnGroup.Controls.Add(_warnings);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            MinimumSize = new Size(300, 300),
        };
        split.Panel1.Controls.Add(tabs);
        split.Panel2.Controls.Add(warnGroup);
        split.HandleCreated += (_, _) => split.SplitterDistance = Math.Max(100, split.Height * 6 / 10);
        return split;
    }

    // ---- Events ----

    private void WireEvents()
    {
        _name.TextChanged += (_, _) => Apply(c => c.Name = AllowKanjiNames ? ShiftJisOnly(_name) : AsciiOnly(_name));
        _password.TextChanged += (_, _) => Apply(c => c.Password = AsciiOnly(_password));
        _race.SelectedIndexChanged += (_, _) => Apply(c => c.Race = SelectedValue(_race));
        _class.SelectedIndexChanged += (_, _) => Apply(c => c.Class = SelectedValue(_class));
        _align.SelectedIndexChanged += (_, _) => Apply(c => c.Alignment = SelectedValue(_align));
        _status.SelectedIndexChanged += (_, _) => Apply(c => c.Status = SelectedValue(_status));
        _age.ValueChanged += (_, _) => Apply(c => c.Age = (int)_age.Value);
        _inMaze.CheckedChanged += (_, _) => Apply(c => c.InMaze = _inMaze.Checked);
        _level.ValueChanged += (_, _) => Apply(c => c.Level = (int)_level.Value);
        _maxLevel.ValueChanged += (_, _) => Apply(c => c.MaxLevel = (int)_maxLevel.Value);
        _hp.ValueChanged += (_, _) => Apply(c => c.Hp = (int)_hp.Value);
        _hpMax.ValueChanged += (_, _) => Apply(c => c.HpMax = (int)_hpMax.Value);
        _ac.ValueChanged += (_, _) => Apply(c => c.ArmorClass = (int)_ac.Value);
        _poison.ValueChanged += (_, _) => Apply(c =>
        {
            if (!c.IsLeftInMaze)
                c.Poison = (int)_poison.Value;
        });
        _gold.ValueChanged += (_, _) => Apply(c => c.Gold = (long)_gold.Value);
        _exp.ValueChanged += (_, _) => Apply(c => c.Experience = (long)_exp.Value);
        _expSync.Click += (_, _) => SyncExperienceToLevel();

        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            _attrs[i].ValueChanged += (_, _) => Apply(c => c.SetAttribute(idx, (int)_attrs[idx].Value));
        }
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            _saves[i].ValueChanged += (_, _) => Apply(c => c.SetSavingThrow(idx, (int)_saves[idx].Value));
        }
        for (int lv = 0; lv < 7; lv++)
        {
            int level = lv + 1;
            var m = _mageSp[lv];
            var p = _priestSp[lv];
            m.ValueChanged += (_, _) => Apply(c => c.SetMageSpellPoints(level, (int)m.Value));
            p.ValueChanged += (_, _) => Apply(c => c.SetPriestSpellPoints(level, (int)p.Value));
        }

        _items.ItemsChanged += (_, _) =>
        {
            if (!_loading)
                AfterEdit();
        };

        _mageSpells.ItemCheck += OnSpellCheck;
        _priestSpells.ItemCheck += OnSpellCheck;

        _rawGrid.CellValidating += OnRawCellValidating;
        _rawGrid.CellValueChanged += OnRawCellValueChanged;
    }

    /// <summary>Whether names can use kanji and kana (Shift JIS). The PC-98 game allows kanji names.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AllowKanjiNames { get; set; }

    /// <summary>Names and passwords are ASCII only. Other characters are removed.</summary>
    private static string AsciiOnly(TextBox box) =>
        Filter(box, new(box.Text.Where(ch => ch is >= ' ' and <= '~').ToArray()));

    /// <summary>Only characters that Shift JIS can write, up to 15 bytes (a kanji is 2 bytes).</summary>
    private static string ShiftJisOnly(TextBox box)
    {
        var sjis = WizBytes.ShiftJis;
        var sb = new System.Text.StringBuilder();
        int bytes = 0;
        foreach (char ch in box.Text)
        {
            if (char.IsControl(ch) || char.IsSurrogate(ch))
                continue;
            int n;
            try
            {
                n = sjis.GetByteCount(ch.ToString());
            }
            catch (System.Text.EncoderFallbackException)
            {
                continue;
            }
            if (bytes + n > 15)
                break;
            bytes += n;
            sb.Append(ch);
        }
        return Filter(box, sb.ToString());
    }

    private static string Filter(TextBox box, string filtered)
    {
        if (filtered != box.Text)
        {
            int caret = Math.Max(0, box.SelectionStart - (box.Text.Length - filtered.Length));
            box.Text = filtered;
            box.SelectionStart = Math.Min(caret, filtered.Length);
        }
        return filtered;
    }

    private void Apply(Action<Character> change)
    {
        if (_loading || _character == null)
            return;
        change(_character);
        AfterEdit();
    }

    private void AfterEdit()
    {
        UpdateDerived();
        CharacterChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnSpellCheck(object? sender, ItemCheckEventArgs e)
    {
        if (_loading || _character == null || sender is not CheckedListBox list)
            return;
        if (list.Items[e.Index] is SpellDef spell)
        {
            _character.SetKnowsSpell(spell.Bit, e.NewValue == CheckState.Checked);
            AfterEdit();
        }
    }

    private void OnRawCellValidating(object? sender, DataGridViewCellValidatingEventArgs e)
    {
        if (_loading || e.ColumnIndex != 2 || _rawGrid.Rows[e.RowIndex].Tag is not RawField f)
            return;
        string text = e.FormattedValue?.ToString() ?? "";
        int min = f.Signed ? short.MinValue : 0;
        int max = f.Signed ? short.MaxValue : ushort.MaxValue;
        if (!TryParseNumber(text, out int v) || v < min || v > max)
        {
            _rawGrid.Rows[e.RowIndex].ErrorText = L.F("Enter a number from {0} to {1} (prefix hex with 0x).", min, max);
            e.Cancel = true;
        }
        else
        {
            _rawGrid.Rows[e.RowIndex].ErrorText = "";
        }
    }

    private void OnRawCellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (_loading || e.RowIndex < 0 || e.ColumnIndex != 2 || _rawGrid.Rows[e.RowIndex].Tag is not RawField f)
            return;
        if (TryParseNumber(_rawGrid.Rows[e.RowIndex].Cells[2].Value?.ToString() ?? "", out int v))
            Apply(c => c.SetWord(f.Offset, v));
    }

    private static bool TryParseNumber(string text, out int value)
    {
        text = text.Trim();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return int.TryParse(text[2..], System.Globalization.NumberStyles.HexNumber, null, out value);
        return int.TryParse(text, out value);
    }

    // ---- Reading into the screen ----

    private void LoadAll()
    {
        var c = _character;
        if (c == null)
            return;
        _loading = true;
        try
        {
            _name.Text = c.Name;
            _password.Text = c.Password;
            SelectValue(_race, c.Race);
            SelectValue(_class, c.Class);
            SelectValue(_align, c.Alignment);
            SelectValue(_status, c.Status);
            SetNum(_age, c.Age);
            _inMaze.Checked = c.InMaze;
            SetNum(_level, c.Level);
            SetNum(_maxLevel, c.MaxLevel);
            SetNum(_hp, c.Hp);
            SetNum(_hpMax, c.HpMax);
            SetNum(_ac, c.ArmorClass);
            SetNum(_gold, c.Gold);
            SetNum(_exp, c.Experience);
            for (int i = 0; i < 6; i++)
                SetNum(_attrs[i], c.GetAttribute(i));
            for (int i = 0; i < 5; i++)
                SetNum(_saves[i], c.GetSavingThrow(i));
            for (int lv = 1; lv <= 7; lv++)
            {
                SetNum(_mageSp[lv - 1], c.GetMageSpellPoints(lv));
                SetNum(_priestSp[lv - 1], c.GetPriestSpellPoints(lv));
            }
            LoadSpellChecks(_mageSpells);
            LoadSpellChecks(_priestSpells);
            _items.Bind(c);
        }
        finally
        {
            _loading = false;
        }
        UpdateDerived();
    }

    private void LoadSpellChecks(CheckedListBox list)
    {
        for (int i = 0; i < list.Items.Count; i++)
        {
            if (list.Items[i] is SpellDef s)
                list.SetItemChecked(i, _character!.KnowsSpell(s.Bit));
        }
    }

    private static void FillSpellList(CheckedListBox list, IEnumerable<SpellDef> spells)
    {
        list.Items.Clear();
        foreach (var s in spells)
            list.Items.Add(s);
    }

    /// <summary>Updates what is not an input field (age, raw values, hex, warnings).</summary>
    private void UpdateDerived()
    {
        var c = _character;
        if (c == null)
            return;

        _ageYears.Text = L.F("({0} years {1} weeks)", c.Age / 52, c.Age % 52);

        // Poison (+200). When the character is left in the maze the same place is the position, so it cannot be edited (it can be seen in the "Other" section)
        bool left = c.IsLeftInMaze;
        _poison.Enabled = !left;
        _poisonNote.Text = left ? L.T("(left in the maze; +200 to +204 are the position)") : L.T("(0 = none; HP goes down each step)");
        bool loadingBefore = _loading;
        _loading = true;
        SetNum(_poison, left ? 0 : Math.Max(0, c.Poison));
        _loading = loadingBefore;

        bool hasTable = _scenario?.Experience != null && ExperienceTable.IsValidClass(c.Class);
        _expSync.Enabled = hasTable;
        _expInfo.Text = hasTable
            ? _scenario!.Experience!.Describe(c.Class, c.Level, c.Experience)
            : L.T("(there is no experience table, so the matching level is not known)");

        bool wasLoading = _loading;
        _loading = true;
        try
        {
            foreach (DataGridViewRow row in _rawGrid.Rows)
            {
                if (row.Tag is RawField f && !row.Cells[2].IsInEditMode)
                    row.Cells[2].Value = (f.Signed ? c.SignedWord(f.Offset) : c.Word(f.Offset)).ToString();
            }
        }
        finally
        {
            _loading = wasLoading;
        }

        _hex.Text = HexDump(c.Raw);

        _warnings.BeginUpdate();
        _warnings.Items.Clear();
        if (_scenario != null)
        {
            foreach (string w in CharacterRules.Check(c, _scenario))
                _warnings.Items.Add(w);
        }
        if (_warnings.Items.Count == 0)
            _warnings.Items.Add(L.T("(none)"));
        _warnings.EndUpdate();
    }

    private static string HexDump(byte[] data)
    {
        var sb = new StringBuilder();
        for (int off = 0; off < data.Length; off += 16)
        {
            int n = Math.Min(16, data.Length - off);
            sb.Append($"+{off,3}  ");
            for (int i = 0; i < 16; i++)
                sb.Append(i < n ? $"{data[off + i]:X2} " : "   ");
            sb.Append(' ');
            for (int i = 0; i < n; i++)
            {
                byte b = data[off + i];
                sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '.');
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
