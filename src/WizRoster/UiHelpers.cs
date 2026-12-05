namespace WizRoster;

/// <summary>One combo box entry: a value and its display text.</summary>
internal sealed record ValueItem(int Value, string Text, bool IsUnknown = false)
{
    public override string ToString() => Text;
}

internal static class UiHelpers
{
    /// <summary>The application icon (Resources\WizRoster.ico, embedded), for the windows.</summary>
    public static Icon AppIcon { get; } = LoadAppIcon();

    private static Icon LoadAppIcon()
    {
        using var stream = typeof(UiHelpers).Assembly.GetManifestResourceStream("WizRoster.ico");
        return stream != null ? new Icon(stream) : SystemIcons.Application;
    }

    public static ComboBox EnumCombo(IReadOnlyList<string> names, int width = 140)
    {
        var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
        FillEnumCombo(cb, names);
        return cb;
    }

    /// <summary>Refills the entries "value: name" (the names change with each disk).</summary>
    public static void FillEnumCombo(ComboBox cb, IReadOnlyList<string> names)
    {
        cb.BeginUpdate();
        cb.Items.Clear();
        for (int i = 0; i < names.Count; i++)
            cb.Items.Add(new ValueItem(i, $"{i}: {names[i]}"));
        cb.EndUpdate();
    }

    /// <summary>Selects the entry of a value. If the value is not in the list, adds an entry <paramref name="unknownLabel"/> ("(unknown value)" if omitted) and selects it.</summary>
    public static void SelectValue(ComboBox cb, int value, string? unknownLabel = null)
    {
        for (int i = cb.Items.Count - 1; i >= 0; i--)
        {
            if (cb.Items[i] is ValueItem { IsUnknown: true })
                cb.Items.RemoveAt(i);
        }
        for (int i = 0; i < cb.Items.Count; i++)
        {
            if (cb.Items[i] is ValueItem v && v.Value == value)
            {
                cb.SelectedIndex = i;
                return;
            }
        }
        cb.SelectedIndex = cb.Items.Add(new ValueItem(value, unknownLabel ?? L.F("{0}: (unknown value)", value), IsUnknown: true));
    }

    public static int SelectedValue(ComboBox cb) => (cb.SelectedItem as ValueItem)?.Value ?? 0;

    public static NumericUpDown Num(decimal min, decimal max, int width = 80) => new()
    {
        Minimum = min,
        Maximum = max,
        Width = width,
        TextAlign = HorizontalAlignment.Right,
        ThousandsSeparator = max >= 100_000,
    };

    /// <summary>A value out of range is set to the nearest end (opening broken data does not throw).</summary>
    public static void SetNum(NumericUpDown n, decimal value) => n.Value = Math.Clamp(value, n.Minimum, n.Maximum);

    public static TableLayoutPanel FormTable(int columns = 2) => new()
    {
        ColumnCount = columns,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Dock = DockStyle.Top,
        Padding = new Padding(2),
    };

    public static void AddRow(TableLayoutPanel t, string label, params Control[] controls)
    {
        int row = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(Label(label), 0, row);
        if (controls.Length == 1)
        {
            t.Controls.Add(controls[0], 1, row);
            return;
        }
        var flow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        flow.Controls.AddRange(controls);
        t.Controls.Add(flow, 1, row);
    }

    public static Label Label(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 6, 3, 3),
    };

    public static GroupBox Group(string title, Control content)
    {
        var g = new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
            Padding = new Padding(6),
        };
        content.Dock = DockStyle.Fill;
        g.Controls.Add(content);
        return g;
    }
}
