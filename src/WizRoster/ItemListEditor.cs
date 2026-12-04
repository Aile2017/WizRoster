using System.Text;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// 持ち物 8 件の編集。グリッドで一覧し、選んだ行を上下に動かせる。
/// 下の詳細欄は、行を選ぶまでは空で、選んだ行のアイテムの情報を出す。
/// 「(なし)」にした行は、後ろの持ち物を前に詰める(ゲームは先頭から「持ち物の数」だけを読むため)。
/// </summary>
internal sealed class ItemListEditor : UserControl
{
    private const int ColNumber = 0;
    private const int ColItem = 1;
    private const int ColEquipped = 2;
    private const int ColCursed = 3;
    private const int ColIdentified = 4;
    private const int NoItem = -1;

    private readonly DataGridView _grid = new()
    {
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AllowUserToResizeColumns = false,
        AllowUserToOrderColumns = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        EditMode = DataGridViewEditMode.EditOnEnter,
        ScrollBars = ScrollBars.None,
        BackgroundColor = SystemColors.Window,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        Margin = new Padding(3),
    };
    private readonly Button _up = new() { Text = L.T("▲ Up"), AutoSize = true, Enabled = false };
    private readonly Button _down = new() { Text = L.T("▼ Down"), AutoSize = true, Enabled = false };
    private readonly TextBox _detail = new()
    {
        Multiline = true,
        ReadOnly = true,
        Height = 96,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
    };

    private ScenarioFile? _scenario;
    private Character? _character;
    private List<ValueItem> _choices = [new ValueItem(NoItem, L.T("(none)"))];
    private bool _loading;

    public ItemListEditor()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BuildGrid();

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        buttons.Controls.Add(_up);
        buttons.Controls.Add(_down);

        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        layout.Controls.Add(_grid, 0, 0);
        layout.Controls.Add(buttons, 1, 0);
        layout.Controls.Add(_detail, 0, 1);
        layout.SetColumnSpan(_detail, 2);
        Controls.Add(layout);

        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            // コンボボックスとチェックボックスは、選んだ時点で確定させる
            if (_grid.IsCurrentCellDirty)
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (_loading || e.RowIndex < 0)
                return;
            int row = e.RowIndex;
            // 編集中のセルの中から一覧を作り直すと再入になるので、処理が戻ってから反映する
            BeginInvoke(() => ApplyFromGrid(row));
        };
        _grid.SelectionChanged += (_, _) =>
        {
            if (!_loading)
                ShowSelected();
        };
        _grid.DataError += (_, e) => e.ThrowException = false;
        _up.Click += (_, _) => MoveSelected(-1);
        _down.Click += (_, _) => MoveSelected(+1);
    }

    /// <summary>持ち物を変えたとき(並べ替えを含む)。</summary>
    public event EventHandler? ItemsChanged;

    /// <summary>アイテムの一覧を切り替える(イメージを開いたとき)。</summary>
    public void SetScenario(ScenarioFile scenario)
    {
        _scenario = scenario;
        _choices = [new ValueItem(NoItem, L.T("(none)")), .. scenario.Items.Select(i => new ValueItem(scenario.StoredItemNumber(i.Index), $"{i.Index:D3} {i.Name}"))];
    }

    /// <summary>キャラクタを表示する。行の選択は外し、詳細欄は空にする。</summary>
    public void Bind(Character? character)
    {
        _character = character;
        Reload(selectRow: null);
    }

    private void BuildGrid()
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "#",
            Width = 30,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter },
        });
        _grid.Columns.Add(new DataGridViewComboBoxColumn
        {
            HeaderText = L.T("Item"),
            Width = 250,
            DisplayMember = nameof(ValueItem.Text),
            ValueMember = nameof(ValueItem.Value),
            ValueType = typeof(int),
            MaxDropDownItems = 25,
            DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
            FlatStyle = FlatStyle.Flat,
        });
        foreach (string header in new[] { L.T("Equipped"), L.T("Cursed"), L.T("Identified") })
        {
            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                HeaderText = header,
                // The English headers are longer than 46 pixels; the grid width is summed from these widths below
                Width = Math.Max(46, TextRenderer.MeasureText(header, DefaultFont).Width + 14),
                SortMode = DataGridViewColumnSortMode.NotSortable,
            });
        }
        for (int i = 0; i < Character.MaxItems; i++)
            _grid.Rows.Add(i + 1, NoItem, false, false, false);

        int height = _grid.ColumnHeadersHeight + _grid.Rows.GetRowsHeight(DataGridViewElementStates.None) + 2;
        int width = _grid.Columns.GetColumnsWidth(DataGridViewElementStates.None) + 2;
        _grid.Size = new Size(width, height);
        _detail.MinimumSize = new Size(width, 0);
    }

    /// <summary>キャラクタの持ち物をグリッドに読み直す。<paramref name="selectRow"/> の行を選ぶ(null なら選択なし)。</summary>
    private void Reload(int? selectRow)
    {
        _loading = true;
        try
        {
            if (_grid.IsCurrentCellInEditMode)
                _grid.EndEdit();
            var items = _character?.GetItems() ?? [];
            for (int i = 0; i < Character.MaxItems; i++)
            {
                var row = _grid.Rows[i];
                bool present = i < items.Count;
                int number = present ? items[i].ItemIndex : NoItem;

                var cell = (DataGridViewComboBoxCell)row.Cells[ColItem];
                cell.Items.Clear();
                cell.Items.AddRange(_choices.ToArray());
                if (present && !_choices.Any(c => c.Value == number))
                    cell.Items.Add(new ValueItem(number, ItemLabel(number), IsUnknown: true));
                cell.Value = number;

                row.Cells[ColEquipped].Value = present && items[i].Equipped;
                row.Cells[ColCursed].Value = present && items[i].Cursed;
                row.Cells[ColIdentified].Value = present && items[i].Identified;
                foreach (int col in new[] { ColEquipped, ColCursed, ColIdentified })
                {
                    row.Cells[col].ReadOnly = !present;
                    row.Cells[col].Style.BackColor = present ? SystemColors.Window : SystemColors.Control;
                }
            }

            if (selectRow is int r && r >= 0 && r < items.Count)
            {
                _grid.CurrentCell = _grid.Rows[r].Cells[ColItem];
                _grid.Rows[r].Selected = true;
            }
            else
            {
                _grid.CurrentCell = null;
                _grid.ClearSelection();
            }
        }
        finally
        {
            _loading = false;
        }
        ShowSelected();
    }

    /// <summary>グリッドの内容をキャラクタに書き込む。「(なし)」の行は飛ばして前に詰める。</summary>
    private void ApplyFromGrid(int editedRow)
    {
        if (_character == null)
            return;
        var items = new List<Possession>();
        int newIndexOfEdited = -1;
        for (int i = 0; i < Character.MaxItems; i++)
        {
            var row = _grid.Rows[i];
            if (row.Cells[ColItem].Value is not int number || number == NoItem)
                continue;
            if (i == editedRow)
                newIndexOfEdited = items.Count;
            items.Add(new Possession(IsChecked(row, ColEquipped), IsChecked(row, ColCursed), IsChecked(row, ColIdentified), number));
        }
        _character.SetItems(items);
        Reload(newIndexOfEdited >= 0 ? newIndexOfEdited : null);
        ItemsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>選んでいる持ち物を上下に動かす。</summary>
    private void MoveSelected(int delta)
    {
        if (_character == null || SelectedRow() is not int r)
            return;
        var items = _character.GetItems().ToList();
        int t = r + delta;
        if (r >= items.Count || t < 0 || t >= items.Count)
            return;
        (items[r], items[t]) = (items[t], items[r]);
        _character.SetItems(items);
        Reload(t);
        ItemsChanged?.Invoke(this, EventArgs.Empty);
    }

    private int? SelectedRow() =>
        _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Index : null;

    private static bool IsChecked(DataGridViewRow row, int col) => row.Cells[col].Value is true;

    private void ShowSelected()
    {
        int count = _character?.GetItems().Count ?? 0;
        int? r = SelectedRow();
        _up.Enabled = r is int u && u > 0 && u < count;
        _down.Enabled = r is int d && d < count - 1;
        _detail.Text = r is int row ? DetailText(row) : "";
    }

    /// <summary>一覧にない番号の表示名。#3 で 1000 が足されていない番号なら、そのことを示す。</summary>
    private string ItemLabel(int number) =>
        _scenario is { ItemNumberBase: > 0 } && _scenario.FindItem(number) is { } item
            ? L.F("{0}: {1} (without 1000)", number, item.Name)
            : L.F("{0}: (unknown value)", number);

    private string DetailText(int row)
    {
        if (_scenario == null || _grid.Rows[row].Cells[ColItem].Value is not int number || number == NoItem)
            return L.F("Possession {0}: (none)", row + 1);
        var item = _scenario.ResolveItem(number);
        if (item == null)
            return _scenario.ItemNumberBase > 0 && _scenario.FindItem(number) != null
                ? L.F("Possession {0}: 1000 is not added to number {1}. #3 does not treat it as an item, so choose it again from the list.", row + 1, number)
                : L.F("Possession {0}: the number is not in the item table.", row + 1);

        var sb = new StringBuilder();
        string yes = L.T("Yes"), no = L.T("No");
        sb.AppendLine(L.F("Possession {0}: {1} (unidentified name {2})", row + 1, item.Name, item.UnknownName));
        sb.AppendLine(L.F("Type {0}  Alignment {1}  Cursed {2}  Price {3:N0}",
            GameNames.Lookup(GameNames.ItemTypes, item.Type), item.Alignment == 0 ? L.T("None") : _scenario.Names.Alignment(item.Alignment),
            item.Cursed ? yes : no, item.Price));
        sb.AppendLine(L.F("AC {0:+0;-0;0}  Hit {1:+0;-0;0}  Damage {2}d{3}{4:+0;-0;+0}  Extra swings {5}  Critical {6}",
            item.ArmorMod, item.HitMod, item.DamageDice, item.DamageSides, item.DamageBonus, item.ExtraSwings, item.CriticalHit ? yes : no));
        string spell = item.SpellPower > 0 ? _scenario.FindSpell(item.SpellPower)?.Name ?? $"#{item.SpellPower}" : "-";
        sb.AppendLine(L.F("Classes that can equip {0}", item.ClassUseText(_scenario.Names.Classes)));
        sb.Append(L.F("Spell {0}  HP regained {1}  Changes into {2} ({3}%)  Special {4}",
            spell, item.HealPoints, item.ChangeTo, item.ChangeChance, GameNames.ItemSpecial(item.Special)));
        if (item.NameNote != null)
            sb.AppendLine().Append(item.NameNote);
        return sb.ToString();
    }
}
