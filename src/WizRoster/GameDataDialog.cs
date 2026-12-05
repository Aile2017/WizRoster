using System.Text;
using WizRoster.Core;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// A window showing the item table, monster table, maze and reward tables read from the disk.
/// The column headers sort the rows, and a selected row shows "Edit" (a form) and "Description" below.
/// Items, monsters and reward tables can be edited and are saved by Save in the main window (the maze is read-only).
/// </summary>
internal sealed class GameDataDialog : Form
{
    public enum Page { Items, Monsters, Maze, Rewards }

    private readonly RosterDocument _doc;
    private readonly ScenarioFile _scenario;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _itemGrid = NewGrid();
    private readonly DataGridView _monsterGrid = NewGrid();
    private readonly TextBox _itemDetail = NewDetail();
    private readonly TextBox _monsterDetail = NewDetail();
    private readonly ItemEditPanel _itemEdit;
    private readonly MonsterEditPanel _monsterEdit;
    private readonly DataGridView _rewardGrid = NewGrid();
    private readonly TextBox _rewardDetail = NewDetail();
    private readonly RewardEditPanel _rewardEdit;
    private TabPage? _rewardPage;
    private readonly PictureBox _monsterPicture = new()
    {
        Size = new Size(PictureWidth, PictureHeight),
        BackColor = Color.Black,
        SizeMode = PictureBoxSizeMode.CenterImage,
        Margin = new Padding(6, 0, 0, 0),
    };
    private readonly Label _pictureNote = new() { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(6, 4, 0, 0) };

    // The picture frame. The picture is shown at the largest whole multiple that fits (3× for PC-98's 96×80, 4× for Apple II's 70×50)
    private const int PictureWidth = 96 * 3;
    private const int PictureHeight = 80 * 3;

    public GameDataDialog(RosterDocument doc)
    {
        _doc = doc;
        _scenario = doc.Scenario;
        Text = L.T("Game data") + $" - {doc.Game.DisplayName}";
        Icon = UiHelpers.AppIcon;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Size = new Size(1200, 800);
        MinimumSize = new Size(700, 450);

        _itemEdit = new ItemEditPanel(_scenario);
        _monsterEdit = new MonsterEditPanel(_scenario, pic => _doc.MonsterPictures?.Get(pic) != null || _doc.MonsterPictures == null);
        _rewardEdit = new RewardEditPanel(_scenario);
        BuildItemGrid();
        BuildMonsterGrid();
        BuildRewardGrid();
        _rewardGrid.SelectionChanged += (_, _) => ShowReward(SelectedIndex(_rewardGrid));
        _rewardEdit.Commit = def =>
        {
            _scenario.SetReward(def.Index, def);
            return _scenario.Rewards[def.Index];
        };
        _rewardEdit.Edited += def =>
        {
            UpdateRewardRow(def.Index);
            _rewardDetail.Text = RewardDetailText(def.Index);
            RefreshRewardUsers();
            RecordsEdited?.Invoke();
        };
        _itemGrid.SelectionChanged += (_, _) => ShowItem(SelectedIndex(_itemGrid));
        _monsterGrid.SelectionChanged += (_, _) => ShowMonster(SelectedIndex(_monsterGrid));

        _itemEdit.Commit = def =>
        {
            _scenario.SetItem(def.Index, def);
            return _scenario.Items[def.Index];
        };
        _itemEdit.Edited += def =>
        {
            UpdateItemRow(def.Index);
            _itemDetail.Text = ItemText(def);
            _rewardDetail.Text = RewardDetailText(SelectedIndex(_rewardGrid));
            RecordsEdited?.Invoke();
        };
        _monsterEdit.Commit = def =>
        {
            _scenario.SetMonster(def.Index, def);
            return _scenario.Monsters[def.Index];
        };
        _monsterEdit.Edited += def =>
        {
            UpdateMonsterRow(def.Index);
            ShowMonsterText(def);
            RefreshRewardUsers(); // the monsters that use a reward table may change
            RecordsEdited?.Invoke();
        };

        _tabs.TabPages.Add(MakePage(L.F("Items ({0})", _scenario.Items.Count), _itemGrid,
            EditTabs(_itemEdit, _itemDetail, () => SelectedIndex(_itemGrid), RevertItem)));
        _tabs.TabPages.Add(MakePage(L.F("Monsters ({0})", _scenario.Monsters.Count), _monsterGrid, MonsterBottom()));
        if (_scenario.MazeLevels.Count > 0)
            _tabs.TabPages.Add(MazePage());
        if (_scenario.Rewards.Count > 0)
        {
            _rewardPage = MakePage(L.F("Reward tables ({0})", _scenario.Rewards.Count), _rewardGrid,
                EditTabs(_rewardEdit, _rewardDetail, () => SelectedIndex(_rewardGrid), RevertReward));
            _tabs.TabPages.Add(_rewardPage);
        }
        Controls.Add(_tabs);
    }

    /// <summary>Raised when items, monsters or reward tables are edited or reverted (so the main window updates its change mark and the names).</summary>
    public event Action? RecordsEdited;

    public void ShowPage(Page page)
    {
        if (page == Page.Rewards)
        {
            if (_rewardPage != null)
                _tabs.SelectedTab = _rewardPage;
            return;
        }
        if ((int)page < _tabs.TabCount)
            _tabs.SelectedIndex = (int)page;
    }

    // ---- Parts ----

    private static DataGridView NewGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        BackgroundColor = SystemColors.Window,
    };

    private static TextBox NewDetail() => new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        BackColor = SystemColors.Window,
    };

    private static TabPage MakePage(string title, DataGridView grid, Control detail)
    {
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        split.Panel1.Controls.Add(grid);
        split.Panel2.Controls.Add(detail);
        var page = new TabPage(title);
        page.Controls.Add(split);
        page.Layout += (_, _) =>
        {
            // The detail area below is as tall as the picture needs (set only when the window first opens)
            if (split.Tag == null && split.Height > 400)
            {
                split.SplitterDistance = split.Height - Math.Max(PictureHeight + 30, 380);
                split.Tag = true;
            }
        };
        return page;
    }

    private static readonly Color EditedRowColor = Color.FromArgb(255, 243, 205);

    /// <summary>The area below: two tabs, "Edit" (the form and the revert button) and "Description".</summary>
    private Control EditTabs<T>(RecordEditPanel<T> form, Control detail, Func<int?> selected, Action<int?, bool> revert) where T : class
    {
        var revertOne = new Button { Text = L.T("Revert this record"), AutoSize = true };
        var revertAll = new Button { Text = L.T("Revert all"), AutoSize = true };
        var note = new Label
        {
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(12, 7, 0, 0),
            Text = L.T("Changes are written to the disk by Save in the main window (a backup is made before saving)."),
        };
        revertOne.Click += (_, _) => revert(selected(), false);
        revertAll.Click += (_, _) => revert(selected(), true);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        buttons.Controls.AddRange([revertOne, revertAll, note]);

        var editPage = new TabPage(L.T("Edit"));
        editPage.Controls.Add(form);
        editPage.Controls.Add(buttons);
        var detailPage = new TabPage(L.T("Details"));
        detailPage.Controls.Add(detail);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.AddRange([editPage, detailPage]);
        return tabs;
    }

    private static DataGridViewRow? RowOf(DataGridView grid, int index) =>
        grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Tag is int i && i == index);

    private static void AddColumn(DataGridView grid, string header, Type type, bool right = false)
    {
        var col = new DataGridViewTextBoxColumn { HeaderText = header, ValueType = type, SortMode = DataGridViewColumnSortMode.Automatic };
        if (right)
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns.Add(col);
    }

    /// <summary>The data number of the selected row (kept in the row's Tag so that sorting does not change it).</summary>
    private static int? SelectedIndex(DataGridView grid) =>
        grid.SelectedRows.Count > 0 && grid.SelectedRows[0].Tag is int i ? i : null;

    private static string Signed(int v) => v == 0 ? "0" : v.ToString("+0;-0");

    // ---- Items ----

    private void BuildItemGrid()
    {
        var g = _itemGrid;
        AddColumn(g, L.T("No."), typeof(int), right: true);
        AddColumn(g, L.T("Name"), typeof(string));
        AddColumn(g, L.T("Unidentified name"), typeof(string));
        AddColumn(g, L.T("Type"), typeof(string));
        AddColumn(g, L.T("Alignment"), typeof(string));
        AddColumn(g, L.T("Cursed"), typeof(string));
        AddColumn(g, L.T("Price"), typeof(long), right: true);
        AddColumn(g, L.T("Stock"), typeof(int), right: true);
        AddColumn(g, L.T("AC mod"), typeof(int), right: true);
        AddColumn(g, L.T("Hit"), typeof(int), right: true);
        AddColumn(g, L.T("Damage"), typeof(string));
        AddColumn(g, L.T("Swings"), typeof(int), right: true);
        AddColumn(g, L.T("Critical"), typeof(string));
        AddColumn(g, L.T("Spell"), typeof(string));
        AddColumn(g, L.T("Special"), typeof(string));
        AddColumn(g, L.T("Classes that can equip"), typeof(string));
        g.Columns[6].DefaultCellStyle.Format = "N0";

        foreach (var it in _scenario.Items)
        {
            int row = g.Rows.Add(ItemRow(it));
            g.Rows[row].Tag = it.Index;
            g.Rows[row].DefaultCellStyle.BackColor = _scenario.IsItemDirty(it.Index) ? EditedRowColor : SystemColors.Window;
        }
        g.Columns[8].ToolTipText = L.T("Equipping it lowers (improves) AC by this value.");
    }

    private object[] ItemRow(ItemDef it) =>
    [
        it.Index, it.Name, it.UnknownName,
        GameNames.Lookup(GameNames.ItemTypes, it.Type),
        AlignmentName(it.Alignment),
        it.Cursed ? L.T("Cursed") : "",
        it.Price,
        it.Index < _doc.BoltacStock.Length ? _doc.BoltacStock[it.Index] : it.BoltacStock,
        it.ArmorMod, it.HitMod,
        it.DamageDice > 0 ? new Dice(it.DamageDice, it.DamageSides, it.DamageBonus).ToString() : "",
        it.ExtraSwings,
        it.CriticalHit ? L.T("Yes") : "",
        SpellName(it.SpellPower),
        it.Special > 0 ? GameNames.ItemSpecial(it.Special) : "",
        it.ClassUseText(_scenario.Names.Classes),
    ];

    private void UpdateItemRow(int index)
    {
        if (RowOf(_itemGrid, index) is not { } row)
            return;
        row.SetValues(ItemRow(_scenario.Items[index]));
        row.DefaultCellStyle.BackColor = _scenario.IsItemDirty(index) ? EditedRowColor : SystemColors.Window;
    }

    private void ShowItem(int? index)
    {
        var item = index is int i ? _scenario.Items[i] : null;
        _itemDetail.Text = item == null ? "" : ItemText(item);
        _itemEdit.Load(item);
    }

    private void RevertItem(int? index, bool all)
    {
        if (all)
        {
            _scenario.RevertAllRecords();
            RefreshAllRows();
        }
        else if (index is int i)
        {
            _scenario.RevertItem(i);
            UpdateItemRow(i);
        }
        ReloadSelected();
    }

    private void RefreshAllRows()
    {
        foreach (var it in _scenario.Items)
            UpdateItemRow(it.Index);
        foreach (var m in _scenario.Monsters)
            UpdateMonsterRow(m.Index);
        foreach (var r in _scenario.Rewards)
            UpdateRewardRow(r.Index);
    }

    /// <summary>After a revert, reads the fields and description of the selected row again.</summary>
    private void ReloadSelected()
    {
        ShowItem(SelectedIndex(_itemGrid));
        _monsterEdit.RefreshRewardLabels();
        ShowMonster(SelectedIndex(_monsterGrid));
        RefreshRewardUsers();
        ShowReward(SelectedIndex(_rewardGrid));
        RecordsEdited?.Invoke();
    }

    // ---- Reward tables ----

    private bool OldItemFormula => _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;

    private void BuildRewardGrid()
    {
        var g = _rewardGrid;
        AddColumn(g, L.T("No."), typeof(int), right: true);
        AddColumn(g, L.T("Chest"), typeof(string));
        AddColumn(g, L.T("Possible traps"), typeof(string));
        AddColumn(g, L.T("Contents (chance)"), typeof(string));
        AddColumn(g, L.T("Used wandering"), typeof(int), right: true);
        AddColumn(g, L.T("Used in rooms"), typeof(int), right: true);
        g.Columns[4].ToolTipText = L.T("The number of monsters that use this table as their wandering reward.");
        g.Columns[5].ToolTipText = L.T("The number of monsters that use this table as their room reward.");
        foreach (var r in _scenario.Rewards)
        {
            int row = g.Rows.Add(RewardRow(r));
            g.Rows[row].Tag = r.Index;
            g.Rows[row].DefaultCellStyle.BackColor = _scenario.IsRewardDirty(r.Index) ? EditedRowColor : SystemColors.Window;
        }
    }

    private object[] RewardRow(RewardDef r) =>
    [
        r.Index,
        r.HasChest ? L.T("Yes") : "",
        r.HasChest ? GameNames.BitNames(r.TrapBits, GameNames.ChestTraps) : "",
        string.Join(" / ", r.Entries.Select(EntrySummary)),
        _scenario.Monsters.Count(m => m.Reward1 == r.Index),
        _scenario.Monsters.Count(m => m.Reward2 == r.Index),
    ];

    private static string EntrySummary(RewardEntry e)
    {
        string what;
        if (e.IsItem)
        {
            long last = e.A + (long)e.B * Math.Max(e.C, 0) + Math.Max(e.D, 1) - 1;
            what = last > e.A ? L.F("Items {0}–{1}", e.A, last) : L.F("Item {0}", e.A);
        }
        else
        {
            var (min, max) = e.GoldRange();
            what = min == max ? $"{min:N0}G" : L.F("{0}–{1}", $"{min:N0}", $"{max:N0}G");
        }
        return $"{what} ({Math.Clamp(e.Percent, 0, 100)}%)";
    }

    private void UpdateRewardRow(int index)
    {
        if (RowOf(_rewardGrid, index) is not { } row)
            return;
        row.SetValues(RewardRow(_scenario.Rewards[index]));
        row.DefaultCellStyle.BackColor = _scenario.IsRewardDirty(index) ? EditedRowColor : SystemColors.Window;
    }

    /// <summary>When a reward table or a monster changes, updates the views that refer to each other.</summary>
    private void RefreshRewardUsers()
    {
        foreach (var r in _scenario.Rewards)
            UpdateRewardRow(r.Index);
        _rewardDetail.Text = RewardDetailText(SelectedIndex(_rewardGrid));
        if (SelectedIndex(_monsterGrid) is int m)
        {
            _monsterEdit.RefreshRewardLabels();
            ShowMonster(m);
        }
        if (SelectedIndex(_itemGrid) is int i)
            _itemDetail.Text = ItemText(_scenario.Items[i]);
    }

    private void ShowReward(int? index)
    {
        _rewardDetail.Text = RewardDetailText(index);
        _rewardEdit.Load(index is int i ? _scenario.Rewards[i] : null);
    }

    private string RewardDetailText(int? index)
    {
        if (index is not int i)
            return "";
        var sb = new StringBuilder(EncounterInfo.RewardText(_scenario, i, OldItemFormula));
        foreach (var (label, users) in new[]
        {
            (L.T("Monsters that use it as their room reward ({0})"), _scenario.Monsters.Where(m => m.Reward2 == i).ToList()),
            (L.T("Monsters that use it as their wandering reward ({0})"), _scenario.Monsters.Where(m => m.Reward1 == i).ToList()),
        })
        {
            sb.AppendLine();
            sb.AppendLine(string.Format(label, users.Count));
            foreach (var m in users)
                sb.AppendLine($"    {m.Index:D3} {m.Name}");
        }
        return sb.ToString();
    }

    private void RevertReward(int? index, bool all)
    {
        if (all)
        {
            _scenario.RevertAllRecords();
            RefreshAllRows();
        }
        else if (index is int i)
        {
            _scenario.RevertReward(i);
            UpdateRewardRow(i);
        }
        ReloadSelected();
    }

    private string AlignmentName(int value) => value == 0 ? "" : _scenario.Names.Alignment(value);

    private string SpellName(int bit) => bit > 0 ? _scenario.FindSpell(bit)?.Name ?? $"#{bit}" : "";

    private string ItemText(ItemDef it)
    {
        var sb = new StringBuilder();
        string yes = L.T("Yes"), no = L.T("No"), none = L.T("None");
        sb.AppendLine(L.F("{0:D3} {1}  (unidentified name {2})", it.Index, it.Name, it.UnknownName));
        sb.AppendLine(L.F("Type {0}  Alignment {1}  Cursed {2}  Price {3:N0}  Boltac's stock {4}",
            GameNames.Lookup(GameNames.ItemTypes, it.Type), it.Alignment == 0 ? none : _scenario.Names.Alignment(it.Alignment),
            it.Cursed ? yes : no, it.Price, StockText(it.Index < _doc.BoltacStock.Length ? _doc.BoltacStock[it.Index] : it.BoltacStock)));
        sb.AppendLine(L.F("Classes that can equip {0}", it.ClassUseText(_scenario.Names.Classes)));
        sb.AppendLine(L.F("AC mod {0} (AC {1} when equipped)  Hit {2}  Damage {3}  Swings {4}  Critical {5}",
            it.ArmorMod, Signed(-it.ArmorMod), Signed(it.HitMod),
            it.DamageDice > 0 ? new Dice(it.DamageDice, it.DamageSides, it.DamageBonus).ToString() : "-",
            it.ExtraSwings, it.CriticalHit ? yes : no));
        sb.AppendLine(L.F("Purposed against {0}", GameNames.BitNames(it.PurposedVs, GameNames.MonsterClasses)));
        sb.AppendLine(L.F("Protects against {0}", GameNames.BitNames(it.ProtectVs, GameNames.MonsterClasses)));
        sb.AppendLine(L.F("Resists {0}", GameNames.BitNames(it.ResistVs, GameNames.ResistBits)));
        sb.AppendLine(L.F("HP regained {0} (per step; works just by carrying it)", it.HealPoints));
        string change = it.ChangeChance > 0 || it.ChangeTo > 0
            ? $"{(_scenario.FindItem(it.ChangeTo) is { } to ? $"{to.Index:D3} {to.Name}" : it.ChangeTo.ToString())} ({it.ChangeChance}%)"
            : none;
        sb.AppendLine(L.F("Spell {0}  Changes after use into {1}  Special {2}",
            it.SpellPower > 0 ? SpellName(it.SpellPower) : none, change, GameNames.ItemSpecial(it.Special)));
        if (it.NameNote != null)
            sb.AppendLine(it.NameNote);
        bool oldFormula = _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;
        if (_scenario.Rewards.Count > 0)
            sb.Append(EncounterInfo.ItemSourcesText(_scenario, it.Index, oldFormula));
        return sb.ToString();
    }

    private static string StockText(int stock) => stock switch
    {
        -1 => L.T("Unlimited"),
        0 => L.T("0 (not sold in the shop)"),
        _ => stock.ToString(),
    };

    // ---- Maze ----

    private TabPage MazePage()
    {
        var view = new MazeView { Margin = new Padding(8) };
        var levels = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        foreach (var l in _scenario.MazeLevels)
            levels.Items.Add(L.F("Level {0}", l.Level));
        var legend = new Label
        {
            AutoSize = true,
            Margin = new Padding(12, 6, 0, 0),
            Text = L.T("Black line = wall, blue = door, red dashes = secret door, light yellow = room, gray = darkness, brown = rock (entering kills). S = stairs, P = pit, C = chute, R = spinner, T = teleport, O = OUCH, E = elevator, F = spells do not work, M = message, B = fixed battle"),
        };
        var square = new Label { AutoSize = true, MaximumSize = new Size(view.Width, 0), Margin = new Padding(8, 4, 0, 4), Text = " " };
        var list = NewDetail();

        // The message language (kanji and kana if there are Japanese KRN files)
        var languages = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90, Margin = new Padding(12, 3, 0, 0) };
        var languageIds = (_doc.MazeMessages?.Languages ?? [MazeMessages.English]).ToList();
        foreach (var language in languageIds)
            languages.Items.Add(MazeMessages.DisplayName(language));
        languages.SelectedIndex = Math.Max(0, languageIds.IndexOf(_doc.MessageLanguage)); // the language chosen before
        string Language() => languageIds[Math.Max(0, languages.SelectedIndex)];

        void ShowLevel()
        {
            var level = _scenario.MazeLevels[levels.SelectedIndex];
            view.Level = level;
            list.Text = MazeInfo.LevelText(_scenario, level, _doc.MazeMessages, Language());
        }
        levels.SelectedIndexChanged += (_, _) => ShowLevel();
        languages.SelectedIndexChanged += (_, _) =>
        {
            _doc.MessageLanguage = Language(); // keep the same language when the window is opened again
            ShowLevel();
        };
        view.HoverChanged += h =>
            square.Text = h is (int x, int y) && view.Level is { } lv
                ? MazeInfo.SquareText(_scenario, lv, x, y, _doc.MazeMessages, Language())
                : " ";
        levels.SelectedIndex = 0;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        top.Controls.Add(levels);
        top.Controls.Add(new Label { Text = L.T("Messages"), AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
        top.Controls.Add(languages);
        top.Controls.Add(legend);
        var left = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        left.Controls.Add(view);
        left.Controls.Add(square);
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.Controls.Add(left, 0, 0);
        body.Controls.Add(list, 1, 0);

        var page = new TabPage(L.T("Maze"));
        page.Controls.Add(body);
        page.Controls.Add(top);
        return page;
    }

    // ---- Monsters ----

    private void BuildMonsterGrid()
    {
        var g = _monsterGrid;
        AddColumn(g, L.T("No."), typeof(int), right: true);
        AddColumn(g, L.T("Name"), typeof(string));
        AddColumn(g, L.T("Unidentified name"), typeof(string));
        AddColumn(g, L.T("Monster class"), typeof(string));
        AddColumn(g, "Lv", typeof(int), right: true);
        AddColumn(g, "HP", typeof(string));
        AddColumn(g, "AC", typeof(int), right: true);
        AddColumn(g, L.T("Group size"), typeof(string));
        AddColumn(g, L.T("Levels"), typeof(string));
        AddColumn(g, L.T("Attacks"), typeof(string));
        AddColumn(g, L.T("Mage"), typeof(int), right: true);
        AddColumn(g, L.T("Priest"), typeof(int), right: true);
        AddColumn(g, L.T("Breath"), typeof(string));
        AddColumn(g, L.T("Spell resistance %"), typeof(int), right: true);
        AddColumn(g, L.T("Level drain"), typeof(int), right: true);
        AddColumn(g, L.T("Special abilities"), typeof(string));
        AddColumn(g, L.T("Picture"), typeof(int), right: true);
        g.Columns[4].ToolTipText = L.T("The number of HP dice (the monster's level).");
        g.Columns[8].ToolTipText = L.T("Levels where it is met wandering. \"Fixed\" is a fixed-square battle; \"Partner only\" means it only appears as another monster's partner.");
        g.Columns[10].ToolTipText = L.T("The level of the mage spells it casts (0 = none).");
        g.Columns[11].ToolTipText = L.T("The level of the priest spells it casts (0 = none).");

        foreach (var m in _scenario.Monsters)
        {
            int row = g.Rows.Add(MonsterRow(m));
            g.Rows[row].Tag = m.Index;
            g.Rows[row].DefaultCellStyle.BackColor = _scenario.IsMonsterDirty(m.Index) ? EditedRowColor : SystemColors.Window;
        }
    }

    private object[] MonsterRow(MonsterDef m) =>
    [
        m.Index, m.Name, m.UnknownName,
        GameNames.Lookup(GameNames.MonsterClasses, m.Class),
        m.HitPoints.Count, m.HitPoints.ToString(), m.ArmorClass, m.GroupSize.ToString(),
        EncounterInfo.LevelsText(_scenario, m.Index),
        AttackText(m),
        m.MageSpellLevel, m.PriestSpellLevel,
        m.Breath == 0 ? "" : GameNames.Lookup(GameNames.Breaths, m.Breath),
        m.SpellResistance, m.LevelDrain,
        m.SpecialBits == 0 ? "" : GameNames.BitNames(m.SpecialBits, GameNames.MonsterSpecials),
        m.Picture,
    ];

    private void UpdateMonsterRow(int index)
    {
        if (RowOf(_monsterGrid, index) is not { } row)
            return;
        row.SetValues(MonsterRow(_scenario.Monsters[index]));
        row.DefaultCellStyle.BackColor = _scenario.IsMonsterDirty(index) ? EditedRowColor : SystemColors.Window;
    }

    private void RevertMonster(int? index, bool all)
    {
        if (all)
        {
            _scenario.RevertAllRecords();
            RefreshAllRows();
        }
        else if (index is int i)
        {
            _scenario.RevertMonster(i);
            UpdateMonsterRow(i);
        }
        ReloadSelected();
    }

    private Control MonsterBottom()
    {
        var right = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        right.Controls.Add(_monsterPicture);
        right.Controls.Add(_pictureNote);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        // The picture is outside the tabs so that it shows on the right with both "Edit" and "Description"
        layout.Controls.Add(EditTabs(_monsterEdit, _monsterDetail, () => SelectedIndex(_monsterGrid), RevertMonster), 0, 0);
        layout.Controls.Add(right, 1, 0);
        return layout;
    }

    private void ShowMonster(int? index)
    {
        if (index is not int i)
        {
            ShowMonsterText(null);
            _monsterEdit.Load(null);
            return;
        }
        var m = _scenario.Monsters[i];
        ShowMonsterText(m);
        _monsterEdit.Load(m);
    }

    /// <summary>Updates the monster's description and picture.</summary>
    private void ShowMonsterText(MonsterDef? m)
    {
        var old = _monsterPicture.Image;
        _monsterPicture.Image = null;
        old?.Dispose();
        if (m == null)
        {
            _monsterDetail.Text = "";
            _pictureNote.Text = "";
            return;
        }
        _monsterDetail.Text = MonsterText(m);
        if (_doc.MonsterPictures is not { } pictures)
        {
            _pictureNote.Text = L.T("The pictures of this platform cannot be read yet");
            return;
        }
        if (pictures.Get(m.Picture) is not { } pic)
        {
            _pictureNote.Text = L.F("There is no picture {0}", m.Picture);
            return;
        }
        _monsterPicture.Image = ToBitmap(pic);
        _pictureNote.Text = L.F("Picture {1} in {0} ({2}×{3})", pictures.Source, m.Picture, pic.Width, pic.Height);
    }

    /// <summary>Makes an enlarged bitmap of a picture of color numbers (tall dots are stretched vertically).</summary>
    private static Bitmap ToBitmap(MonsterPicture pic)
    {
        int scale = Math.Max(1, Math.Min(PictureWidth / pic.Width, PictureHeight / (pic.Height * pic.PixelAspect)));
        int sx = scale, sy = scale * pic.PixelAspect;
        var bmp = new Bitmap(pic.Width * sx, pic.Height * sy);
        for (int y = 0; y < pic.Height; y++)
        {
            for (int x = 0; x < pic.Width; x++)
            {
                var (r, g, b) = pic.Palette[pic.Pixels[y * pic.Width + x]];
                var c = Color.FromArgb(r, g, b);
                for (int dy = 0; dy < sy; dy++)
                {
                    for (int dx = 0; dx < sx; dx++)
                        bmp.SetPixel(x * sx + dx, y * sy + dy, c);
                }
            }
        }
        return bmp;
    }

    private static string AttackText(MonsterDef m) =>
        m.Attacks.Count == 0 ? "" : string.Join(" / ", m.Attacks.Select(a => a.ToString()));

    private string MonsterName(int index) =>
        index >= 0 && index < _scenario.Monsters.Count ? $"{index:D3} {_scenario.Monsters[index].Name}" : index.ToString();

    private string MonsterText(MonsterDef m)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{m.Index:D3} {m.Name} / {m.NamePlural}");
        string none = L.T("None");
        sb.AppendLine("    " + L.F("Unidentified name {0} / {1}", m.UnknownName, m.UnknownNamePlural));
        sb.AppendLine(L.F("Class {0}  Lv {1}  HP {2} ({3}–{4})  AC {5}  Group size {6} ({7}–{8})",
            GameNames.Lookup(GameNames.MonsterClasses, m.Class), m.HitPoints.Count, m.HitPoints, m.HitPoints.Min, m.HitPoints.Max,
            m.ArmorClass, m.GroupSize, Math.Max(1, m.GroupSize.Min), m.GroupSize.Max));
        sb.AppendLine(L.F("Attacks {0}: {1}", m.Attacks.Count, m.Attacks.Count == 0 ? none : AttackText(m)));
        sb.AppendLine(L.F("Spells mage Lv{0}  priest Lv{1}  Breath {2}  Spell resistance {3}%",
            m.MageSpellLevel, m.PriestSpellLevel, GameNames.Lookup(GameNames.Breaths, m.Breath), m.SpellResistance));
        sb.AppendLine(L.F("Level drain {0}  HP regained {1}  Encounter limit {2}",
            m.LevelDrain, m.HealPoints, m.Unique < 0 ? none : m.Unique.ToString()));
        sb.AppendLine(L.F("Resists {0}", GameNames.BitNames(m.ResistBits, GameNames.ResistBits)));
        sb.AppendLine(L.F("Special abilities {0}", GameNames.BitNames(m.SpecialBits, GameNames.MonsterSpecials)));
        sb.AppendLine(L.F("Partner {0}", m.TeamPercent > 0 ? $"{MonsterName(m.Team)} ({m.TeamPercent}%)" : none));
        sb.Append(EncounterInfo.AppearanceText(_scenario, m.Index));
        bool oldFormula = _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;
        sb.Append(L.T("Wandering reward  ")).Append(EncounterInfo.RewardText(_scenario, m.Reward1, oldFormula));
        sb.Append(L.T("Room reward  ")).Append(EncounterInfo.RewardText(_scenario, m.Reward2, oldFormula));
        sb.AppendLine(L.F("Experience {0}  Picture number {1}",
            m.Experience == 0 ? L.T("0 (the data is 0; the game seems to calculate it; not analyzed)") : m.Experience.ToString("N0"), m.Picture));
        return sb.ToString();
    }
}
