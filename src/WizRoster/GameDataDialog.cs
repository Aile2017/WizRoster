using System.Text;
using WizRoster.Core;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// ディスクから読んだアイテム表・モンスター表・迷宮・宝の表を見る画面。
/// 列の見出しで並べ替えができ、行を選ぶと下に「編集」(フォーム)と「説明」を出す。
/// アイテム・モンスター・宝の表は編集でき、保存はメイン画面の保存で行う(迷宮は読み取り専用)。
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

    // 絵の枠。絵はこの中に収まる最大の整数倍で出す(PC-98 の 96×80 は 3 倍、Apple II の 70×50 は 4 倍)
    private const int PictureWidth = 96 * 3;
    private const int PictureHeight = 80 * 3;

    public GameDataDialog(RosterDocument doc)
    {
        _doc = doc;
        _scenario = doc.Scenario;
        Text = $"ゲームデータ - {doc.Game.DisplayName}";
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
            RefreshRewardUsers(); // 宝の表を使うモンスターが変わることがある
            RecordsEdited?.Invoke();
        };

        _tabs.TabPages.Add(MakePage($"アイテム({_scenario.Items.Count})", _itemGrid,
            EditTabs(_itemEdit, _itemDetail, () => SelectedIndex(_itemGrid), RevertItem)));
        _tabs.TabPages.Add(MakePage($"モンスター({_scenario.Monsters.Count})", _monsterGrid, MonsterBottom()));
        if (_scenario.MazeLevels.Count > 0)
            _tabs.TabPages.Add(MazePage());
        if (_scenario.Rewards.Count > 0)
        {
            _rewardPage = MakePage($"宝の表({_scenario.Rewards.Count})", _rewardGrid,
                EditTabs(_rewardEdit, _rewardDetail, () => SelectedIndex(_rewardGrid), RevertReward));
            _tabs.TabPages.Add(_rewardPage);
        }
        Controls.Add(_tabs);
    }

    /// <summary>アイテム・モンスター・宝の表を編集または取り消したとき(メイン画面の変更の印・名前の表示を更新するため)。</summary>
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

    // ---- 部品 ----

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
        Font = new Font("BIZ UDゴシック", 10f),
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
            // 下の詳細欄は絵が収まる高さ(ウィンドウを開いた最初だけ合わせる)
            if (split.Tag == null && split.Height > 400)
            {
                split.SplitterDistance = split.Height - Math.Max(PictureHeight + 30, 380);
                split.Tag = true;
            }
        };
        return page;
    }

    private static readonly Color EditedRowColor = Color.FromArgb(255, 243, 205);

    /// <summary>下の欄: 「編集」(フォームと元に戻すボタン)と「説明」の 2 つのタブ。</summary>
    private Control EditTabs<T>(RecordEditPanel<T> form, Control detail, Func<int?> selected, Action<int?, bool> revert) where T : class
    {
        var revertOne = new Button { Text = "このレコードを元に戻す", AutoSize = true };
        var revertAll = new Button { Text = "すべて元に戻す", AutoSize = true };
        var note = new Label
        {
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(12, 7, 0, 0),
            Text = "変更はメイン画面の保存でディスクに書きます(保存前のバックアップあり)。",
        };
        revertOne.Click += (_, _) => revert(selected(), false);
        revertAll.Click += (_, _) => revert(selected(), true);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        buttons.Controls.AddRange([revertOne, revertAll, note]);

        var editPage = new TabPage("編集");
        editPage.Controls.Add(form);
        editPage.Controls.Add(buttons);
        var detailPage = new TabPage("説明");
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

    /// <summary>選んでいる行のデータ番号(並べ替えても変わらないように、行の Tag に入れてある)。</summary>
    private static int? SelectedIndex(DataGridView grid) =>
        grid.SelectedRows.Count > 0 && grid.SelectedRows[0].Tag is int i ? i : null;

    private static string Signed(int v) => v == 0 ? "0" : v.ToString("+0;-0");

    // ---- アイテム ----

    private void BuildItemGrid()
    {
        var g = _itemGrid;
        AddColumn(g, "番号", typeof(int), right: true);
        AddColumn(g, "名前", typeof(string));
        AddColumn(g, "未鑑定名", typeof(string));
        AddColumn(g, "種類", typeof(string));
        AddColumn(g, "属性", typeof(string));
        AddColumn(g, "呪い", typeof(string));
        AddColumn(g, "価格", typeof(long), right: true);
        AddColumn(g, "在庫", typeof(int), right: true);
        AddColumn(g, "AC 補正", typeof(int), right: true);
        AddColumn(g, "命中", typeof(int), right: true);
        AddColumn(g, "ダメージ", typeof(string));
        AddColumn(g, "攻撃回数", typeof(int), right: true);
        AddColumn(g, "クリティカル", typeof(string));
        AddColumn(g, "呪文", typeof(string));
        AddColumn(g, "特殊", typeof(string));
        AddColumn(g, "装備できる職業", typeof(string));
        g.Columns[6].DefaultCellStyle.Format = "N0";

        foreach (var it in _scenario.Items)
        {
            int row = g.Rows.Add(ItemRow(it));
            g.Rows[row].Tag = it.Index;
            g.Rows[row].DefaultCellStyle.BackColor = _scenario.IsItemDirty(it.Index) ? EditedRowColor : SystemColors.Window;
        }
        g.Columns[8].ToolTipText = "装備すると AC がこの値だけ下がる(良くなる)。";
    }

    private object[] ItemRow(ItemDef it) =>
    [
        it.Index, it.Name, it.UnknownName,
        GameNames.Lookup(GameNames.ItemTypes, it.Type),
        AlignmentName(it.Alignment),
        it.Cursed ? "呪い" : "",
        it.Price,
        it.Index < _doc.BoltacStock.Length ? _doc.BoltacStock[it.Index] : it.BoltacStock,
        it.ArmorMod, it.HitMod,
        it.DamageDice > 0 ? new Dice(it.DamageDice, it.DamageSides, it.DamageBonus).ToString() : "",
        it.ExtraSwings,
        it.CriticalHit ? "あり" : "",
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

    /// <summary>元に戻したあと、選んでいる行の欄と説明を読み直す。</summary>
    private void ReloadSelected()
    {
        ShowItem(SelectedIndex(_itemGrid));
        _monsterEdit.RefreshRewardLabels();
        ShowMonster(SelectedIndex(_monsterGrid));
        RefreshRewardUsers();
        ShowReward(SelectedIndex(_rewardGrid));
        RecordsEdited?.Invoke();
    }

    // ---- 宝の表 ----

    private bool OldItemFormula => _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;

    private void BuildRewardGrid()
    {
        var g = _rewardGrid;
        AddColumn(g, "番号", typeof(int), right: true);
        AddColumn(g, "宝箱", typeof(string));
        AddColumn(g, "罠の候補", typeof(string));
        AddColumn(g, "中身(確率)", typeof(string));
        AddColumn(g, "うろつきで使う", typeof(int), right: true);
        AddColumn(g, "玄室で使う", typeof(int), right: true);
        g.Columns[4].ToolTipText = "この表を「うろつき」の宝にしているモンスターの数。";
        g.Columns[5].ToolTipText = "この表を「玄室」の宝にしているモンスターの数。";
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
        r.HasChest ? "あり" : "",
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
            what = last > e.A ? $"アイテム {e.A}〜{last}" : $"アイテム {e.A}";
        }
        else
        {
            var (min, max) = e.GoldRange();
            what = min == max ? $"{min:N0}G" : $"{min:N0}〜{max:N0}G";
        }
        return $"{what}({Math.Clamp(e.Percent, 0, 100)}%)";
    }

    private void UpdateRewardRow(int index)
    {
        if (RowOf(_rewardGrid, index) is not { } row)
            return;
        row.SetValues(RewardRow(_scenario.Rewards[index]));
        row.DefaultCellStyle.BackColor = _scenario.IsRewardDirty(index) ? EditedRowColor : SystemColors.Window;
    }

    /// <summary>宝の表かモンスターが変わったとき、互いを参照している表示を更新する。</summary>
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
            ("玄室", _scenario.Monsters.Where(m => m.Reward2 == i).ToList()),
            ("うろつき", _scenario.Monsters.Where(m => m.Reward1 == i).ToList()),
        })
        {
            sb.AppendLine();
            sb.AppendLine($"{label}の宝にしているモンスター({users.Count})");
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
        sb.AppendLine($"{it.Index:D3} {it.Name}  (未鑑定名 {it.UnknownName})");
        sb.AppendLine($"種類 {GameNames.Lookup(GameNames.ItemTypes, it.Type)}  属性 {(it.Alignment == 0 ? "なし" : _scenario.Names.Alignment(it.Alignment))}  " +
                      $"呪い {(it.Cursed ? "あり" : "なし")}  価格 {it.Price:N0}  " +
                      $"ボルタックの在庫 {StockText(it.Index < _doc.BoltacStock.Length ? _doc.BoltacStock[it.Index] : it.BoltacStock)}");
        sb.AppendLine($"装備できる職業 {it.ClassUseText(_scenario.Names.Classes)}");
        sb.AppendLine($"AC 補正 {it.ArmorMod}(装備で AC {Signed(-it.ArmorMod)})  命中 {Signed(it.HitMod)}  " +
                      $"ダメージ {(it.DamageDice > 0 ? new Dice(it.DamageDice, it.DamageSides, it.DamageBonus).ToString() : "-")}  " +
                      $"攻撃回数 {it.ExtraSwings}  クリティカル {(it.CriticalHit ? "あり" : "なし")}");
        sb.AppendLine($"倍打の対象 {GameNames.BitNames(it.PurposedVs, GameNames.MonsterClasses)}");
        sb.AppendLine($"防御の対象 {GameNames.BitNames(it.ProtectVs, GameNames.MonsterClasses)}");
        sb.AppendLine($"抵抗 {GameNames.BitNames(it.ResistVs, GameNames.ResistBits)}");
        sb.AppendLine($"HP 回復 {it.HealPoints}(1 歩ごと。持っているだけで効く)");
        string change = it.ChangeChance > 0 || it.ChangeTo > 0
            ? $"{(_scenario.FindItem(it.ChangeTo) is { } to ? $"{to.Index:D3} {to.Name}" : it.ChangeTo.ToString())}({it.ChangeChance}%)"
            : "なし";
        sb.AppendLine($"呪文 {(it.SpellPower > 0 ? SpellName(it.SpellPower) : "なし")}  使ったあとの変化 {change}  特殊 {GameNames.ItemSpecial(it.Special)}");
        if (it.NameNote != null)
            sb.AppendLine(it.NameNote);
        bool oldFormula = _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;
        if (_scenario.Rewards.Count > 0)
            sb.Append(EncounterInfo.ItemSourcesText(_scenario, it.Index, oldFormula));
        return sb.ToString();
    }

    private static string StockText(int stock) => stock switch
    {
        -1 => "無限",
        0 => "0(店に並ばない)",
        _ => stock.ToString(),
    };

    // ---- 迷宮 ----

    private TabPage MazePage()
    {
        var view = new MazeView { Margin = new Padding(8) };
        var levels = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        foreach (var l in _scenario.MazeLevels)
            levels.Items.Add($"地下 {l.Level} 階");
        var legend = new Label
        {
            AutoSize = true,
            Margin = new Padding(12, 6, 0, 0),
            Text = "黒線 = 壁、青 = 扉、赤の破線 = 隠し扉、薄黄 = 玄室、灰 = 暗闇、茶 = 岩(入ると死ぬ)。" +
                   "階 = 階段、穴 = 落とし穴、落 = シュート、回 = 回転床、移 = テレポート、痛 = OUCH、昇 = エレベーター、魔 = 呪文が効かない、文 = メッセージ、戦 = 決まった戦闘",
        };
        var square = new Label { AutoSize = true, MaximumSize = new Size(view.Width, 0), Margin = new Padding(8, 4, 0, 4), Font = new Font("BIZ UDゴシック", 10f), Text = " " };
        var list = NewDetail();

        // メッセージの言語(日本語の KRN があれば漢字・かな)
        var languages = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80, Margin = new Padding(12, 3, 0, 0) };
        foreach (var language in _doc.MazeMessages?.Languages ?? [MazeMessages.English])
            languages.Items.Add(language);
        languages.SelectedIndex = Math.Max(0, languages.Items.IndexOf(_doc.MessageLanguage)); // 前に選んだ言語
        string Language() => (string)languages.SelectedItem!;

        void ShowLevel()
        {
            var level = _scenario.MazeLevels[levels.SelectedIndex];
            view.Level = level;
            list.Text = MazeInfo.LevelText(_scenario, level, _doc.MazeMessages, Language());
        }
        levels.SelectedIndexChanged += (_, _) => ShowLevel();
        languages.SelectedIndexChanged += (_, _) =>
        {
            _doc.MessageLanguage = Language(); // 画面を開き直しても同じ言語にする
            ShowLevel();
        };
        view.HoverChanged += h =>
            square.Text = h is (int x, int y) && view.Level is { } lv
                ? MazeInfo.SquareText(_scenario, lv, x, y, _doc.MazeMessages, Language())
                : " ";
        levels.SelectedIndex = 0;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        top.Controls.Add(levels);
        top.Controls.Add(new Label { Text = "メッセージ", AutoSize = true, Margin = new Padding(12, 6, 0, 0) });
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

        var page = new TabPage("迷宮");
        page.Controls.Add(body);
        page.Controls.Add(top);
        return page;
    }

    // ---- モンスター ----

    private void BuildMonsterGrid()
    {
        var g = _monsterGrid;
        AddColumn(g, "番号", typeof(int), right: true);
        AddColumn(g, "名前", typeof(string));
        AddColumn(g, "不確定名", typeof(string));
        AddColumn(g, "種族", typeof(string));
        AddColumn(g, "Lv", typeof(int), right: true);
        AddColumn(g, "HP", typeof(string));
        AddColumn(g, "AC", typeof(int), right: true);
        AddColumn(g, "出現数", typeof(string));
        AddColumn(g, "出現する階", typeof(string));
        AddColumn(g, "攻撃", typeof(string));
        AddColumn(g, "魔術師", typeof(int), right: true);
        AddColumn(g, "僧侶", typeof(int), right: true);
        AddColumn(g, "ブレス", typeof(string));
        AddColumn(g, "呪文無効化%", typeof(int), right: true);
        AddColumn(g, "レベル吸収", typeof(int), right: true);
        AddColumn(g, "特殊能力", typeof(string));
        AddColumn(g, "絵", typeof(int), right: true);
        g.Columns[4].ToolTipText = "HP のダイスの数(モンスターのレベルにあたる)。";
        g.Columns[8].ToolTipText = "うろついて出会う階。「固定」は決まったマスの戦闘、「仲間のみ」はほかのモンスターの仲間としてだけ出る。";
        g.Columns[10].ToolTipText = "唱える魔術師の呪文のレベル(0 = 唱えない)。";
        g.Columns[11].ToolTipText = "唱える僧侶の呪文のレベル(0 = 唱えない)。";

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
        // 絵は「編集」「説明」のどちらのタブでも右に見えるように、タブの外に置く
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

    /// <summary>モンスターの説明と絵を更新する。</summary>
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
            _pictureNote.Text = "この機種の絵はまだ読めません";
            return;
        }
        if (pictures.Get(m.Picture) is not { } pic)
        {
            _pictureNote.Text = $"絵 {m.Picture} はありません";
            return;
        }
        _monsterPicture.Image = ToBitmap(pic);
        _pictureNote.Text = $"{pictures.Source} の絵 {m.Picture}({pic.Width}×{pic.Height})";
    }

    /// <summary>色番号の絵を拡大したビットマップにする(縦長のドットは縦を伸ばす)。</summary>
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
        sb.AppendLine($"    不確定名 {m.UnknownName} / {m.UnknownNamePlural}");
        sb.AppendLine($"種族 {GameNames.Lookup(GameNames.MonsterClasses, m.Class)}  Lv {m.HitPoints.Count}  " +
                      $"HP {m.HitPoints}({m.HitPoints.Min}〜{m.HitPoints.Max})  AC {m.ArmorClass}  " +
                      $"出現数 {m.GroupSize}({Math.Max(1, m.GroupSize.Min)}〜{m.GroupSize.Max})");
        sb.AppendLine($"攻撃 {m.Attacks.Count} 回: {(m.Attacks.Count == 0 ? "なし" : AttackText(m))}");
        sb.AppendLine($"呪文 魔術師 Lv{m.MageSpellLevel}  僧侶 Lv{m.PriestSpellLevel}  " +
                      $"ブレス {GameNames.Lookup(GameNames.Breaths, m.Breath)}  呪文無効化 {m.SpellResistance}%");
        sb.AppendLine($"レベル吸収 {m.LevelDrain}  HP 回復 {m.HealPoints}  " +
                      $"出現の上限 {(m.Unique < 0 ? "なし" : m.Unique.ToString())}");
        sb.AppendLine($"抵抗 {GameNames.BitNames(m.ResistBits, GameNames.ResistBits)}");
        sb.AppendLine($"特殊能力 {GameNames.BitNames(m.SpecialBits, GameNames.MonsterSpecials)}");
        sb.AppendLine($"仲間 {(m.TeamPercent > 0 ? $"{MonsterName(m.Team)}({m.TeamPercent}%)" : "なし")}");
        sb.Append(EncounterInfo.AppearanceText(_scenario, m.Index));
        bool oldFormula = _doc.Game.Platform == "Apple II" && _doc.Game.Scenario == 1;
        sb.Append("うろついているときの宝  ").Append(EncounterInfo.RewardText(_scenario, m.Reward1, oldFormula));
        sb.Append("玄室の宝  ").Append(EncounterInfo.RewardText(_scenario, m.Reward2, oldFormula));
        sb.AppendLine($"経験値 {(m.Experience == 0 ? "0(データは 0。ゲームが計算していると思われる。未解析)" : m.Experience.ToString("N0"))}  絵の番号 {m.Picture}");
        return sb.ToString();
    }
}
