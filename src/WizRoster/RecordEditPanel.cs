using WizRoster.Core.Model;
using static WizRoster.UiHelpers;

namespace WizRoster;

/// <summary>
/// The base of the forms that edit one definition, such as an item or a monster.
/// Each field is added with "how to read the value" and "how to make the definition with a changed value". Changing a field calls Commit (replace the definition),
/// and the definition it returns becomes the current one. Field changes while loading are ignored.
/// </summary>
internal abstract class RecordEditPanel<T> : Panel where T : class
{
    private readonly List<Action<T>> _loaders = [];
    private readonly Label _warnings = new() { AutoSize = true, ForeColor = Color.Firebrick, Margin = new Padding(6, 4, 6, 4), MaximumSize = new Size(900, 0) };
    private readonly TabControl _pages = new() { Dock = DockStyle.Fill };
    private readonly ToolTip _tips = new();
    private FlowLayoutPanel? _flow;
    private FlowLayoutPanel? _group;
    private T? _current;
    private bool _loading;

    protected RecordEditPanel()
    {
        Dock = DockStyle.Fill;
        _warnings.Visible = false;
        _warnings.Dock = DockStyle.Top;
        Controls.Add(_pages);
        Controls.Add(_warnings); // warnings go at the top (take their area before the pages)
    }

    /// <summary>Replaces the definition (writes it to the working copy and returns the definition read again).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<T, T>? Commit { get; set; }

    /// <summary>Raised when a field is changed and committed (the new definition).</summary>
    public event Action<T>? Edited;

    /// <summary>The warnings of the current definition (one per line).</summary>
    protected abstract IEnumerable<string> Warnings(T def);

    public void Load(T? def)
    {
        _current = def;
        Enabled = def != null;
        if (def == null)
        {
            _warnings.Text = "";
            _warnings.Visible = false;
            return;
        }
        _loading = true;
        try
        {
            foreach (var loader in _loaders)
                loader(def);
        }
        finally
        {
            _loading = false;
        }
        ShowWarnings();
    }

    private void ShowWarnings()
    {
        _warnings.Text = _current == null ? "" : string.Join(Environment.NewLine, Warnings(_current).Select(w => "⚠ " + w));
        _warnings.Visible = _warnings.Text.Length > 0;
    }

    protected void Change(Func<T, T> change)
    {
        if (_loading || _current == null || Commit == null)
            return;
        _current = Commit(change(_current));
        // Update the dependent fields (such as the dice enabled by the number of attacks) and the warnings
        _loading = true;
        try
        {
            foreach (var loader in _loaders)
                loader(_current);
        }
        finally
        {
            _loading = false;
        }
        ShowWarnings();
        Edited?.Invoke(_current);
    }

    // ---- Adding fields ----

    /// <summary>Starts a page (sub-tab) for the groups that follow. There are many fields, so they are split into pages to keep each page low.</summary>
    protected void Page(string title)
    {
        _flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(2),
        };
        var page = new TabPage(title);
        page.Controls.Add(_flow);
        _pages.TabPages.Add(page);
    }

    /// <summary>Starts a group (frame) for the fields that follow.</summary>
    protected void Group(string title)
    {
        _group = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, MaximumSize = new Size(540, 0) };
        var box = new GroupBox { Text = title, AutoSize = true, Margin = new Padding(3, 2, 3, 2) };
        box.Controls.Add(_group);
        _group.Location = new Point(6, 18);
        _flow!.Controls.Add(box);
    }

    private FlowLayoutPanel Field(string label, bool unconfirmed, string? tip, params Control[] controls)
    {
        var field = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(2, 0, 10, 2) };
        var text = Label(unconfirmed ? label + L.T(" (unconfirmed)") : label);
        if (tip != null)
            _tips.SetToolTip(text, tip);
        field.Controls.Add(text);
        foreach (var c in controls)
        {
            field.Controls.Add(c);
            if (tip != null)
                _tips.SetToolTip(c, tip);
        }
        _group!.Controls.Add(field);
        return field;
    }

    protected NumericUpDown AddNumber(string label, decimal min, decimal max, Func<T, decimal> get, Func<T, decimal, T> set,
        bool unconfirmed = false, string? tip = null, int width = 70)
    {
        var n = Num(min, max, width);
        _loaders.Add(d => SetNum(n, get(d)));
        n.ValueChanged += (_, _) => Change(d => set(d, n.Value));
        Field(label, unconfirmed, tip, n);
        return n;
    }

    protected TextBox AddText(string label, int maxLength, Func<T, string> get, Func<T, string, T> set, Func<bool> enabled, string disabledTip)
    {
        var t = new TextBox { MaxLength = maxLength, Width = 140 };
        _loaders.Add(d =>
        {
            t.Text = get(d);
            t.Enabled = enabled();
        });
        t.TextChanged += (_, _) =>
        {
            string ascii = new(t.Text.Where(ch => ch is >= ' ' and <= '~').ToArray());
            if (ascii != t.Text)
            {
                int caret = Math.Max(0, t.SelectionStart - (t.Text.Length - ascii.Length));
                t.Text = ascii;
                t.SelectionStart = Math.Min(caret, ascii.Length);
                return;
            }
            Change(d => set(d, ascii));
        };
        Field(label, false, enabled() ? null : disabledTip, t);
        return t;
    }

    protected CheckBox AddCheck(string label, Func<T, bool> get, Func<T, bool, T> set, bool unconfirmed = false)
    {
        var c = new CheckBox { Text = unconfirmed ? label + L.T(" (unconfirmed)") : label, AutoSize = true, Margin = new Padding(2, 3, 10, 2) };
        _loaders.Add(d => c.Checked = get(d));
        c.CheckedChanged += (_, _) => Change(d => set(d, c.Checked));
        _group!.Controls.Add(c);
        return c;
    }

    protected ComboBox AddCombo(string label, IReadOnlyList<ValueItem> items, Func<T, int> get, Func<T, int, T> set,
        bool unconfirmed = false, int width = 200, string? tip = null)
    {
        var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, DropDownWidth = Math.Max(width, 320) };
        foreach (var item in items)
            cb.Items.Add(item);
        _loaders.Add(d => SelectValue(cb, get(d)));
        cb.SelectedIndexChanged += (_, _) => Change(d => set(d, SelectedValue(cb)));
        Field(label, unconfirmed, tip, cb);
        return cb;
    }

    /// <summary>Dice "count d sides + bonus".</summary>
    protected Control AddDice(string label, Func<T, Dice> get, Func<T, Dice, T> set, bool unconfirmed = false, Func<T, bool>? enabled = null)
    {
        var count = Num(0, 32767, 56);
        var sides = Num(0, 32767, 56);
        var bonus = Num(-32768, 32767, 62);
        void Edit() => Change(d => set(d, new Dice((int)count.Value, (int)sides.Value, (int)bonus.Value)));
        _loaders.Add(d =>
        {
            var v = get(d);
            SetNum(count, v.Count);
            SetNum(sides, v.Sides);
            SetNum(bonus, v.Bonus);
            bool on = enabled?.Invoke(d) ?? true;
            count.Enabled = sides.Enabled = bonus.Enabled = on;
        });
        count.ValueChanged += (_, _) => Edit();
        sides.ValueChanged += (_, _) => Edit();
        bonus.ValueChanged += (_, _) => Edit();
        return Field(label, unconfirmed, null, count, Label("d"), sides, Label("+"), bonus);
    }

    /// <summary>Called each time a definition is read (showing and hiding fields, etc.).</summary>
    protected void OnLoad(Action<T> action) => _loaders.Add(action);

    /// <summary>Bits. Only the bits with names get check boxes; the other bits are kept as they are.</summary>
    /// <param name="perRow">How many per row (0 wraps by width).</param>
    protected void AddBits(string label, IReadOnlyList<string> names, Func<T, int> get, Func<T, int, T> set, bool unconfirmed = false,
        int perRow = 0)
    {
        var flow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = Padding.Empty };
        if (perRow == 0)
            flow.MaximumSize = new Size(520, 0);
        var boxes = new CheckBox[names.Count];
        for (int i = 0; i < names.Count; i++)
        {
            int bit = i;
            boxes[i] = new CheckBox { Text = names[i], AutoSize = true, Margin = new Padding(2, 2, 8, 2) };
            boxes[i].CheckedChanged += (_, _) => Change(d =>
            {
                int value = get(d);
                value = boxes[bit].Checked ? value | (1 << bit) : value & ~(1 << bit);
                return set(d, value);
            });
            flow.Controls.Add(boxes[i]);
            if (perRow > 0 && (i + 1) % perRow == 0)
                flow.SetFlowBreak(boxes[i], true);
        }
        _loaders.Add(d =>
        {
            int value = get(d);
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Checked = (value >> i & 1) != 0;
        });
        Field(label, unconfirmed, null, flow);
    }

    /// <summary>A field whose display follows the values of other fields (such as a description).</summary>
    protected void AddReadOnlyText(string label, Func<T, string> get)
    {
        var l = new Label { AutoSize = true, Margin = new Padding(3, 6, 10, 3), ForeColor = SystemColors.GrayText };
        _loaders.Add(d => l.Text = get(d));
        Field(label, false, null, l);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _tips.Dispose();
        base.Dispose(disposing);
    }
}
