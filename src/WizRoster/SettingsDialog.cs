using static WizRoster.UiHelpers;

namespace WizRoster;

/// <summary>The settings dialog: UI language and font.</summary>
internal sealed class SettingsDialog : Form
{
    // Japanese text from the games (a maze message of PC-98 #1 and a kana name) to check that the font shows it.
    private const string JapaneseSample = "この部屋からは  カタカナ  ｶﾀｶﾅ"; // l10n-ok

    private readonly ComboBox _language = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly ComboBox _font = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 220 };
    private readonly NumericUpDown _size = Num(6, 24, 60);
    private readonly Label _sample = new() { AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private Font? _sampleFont;
    private readonly Label _warning = new() { AutoSize = true, ForeColor = Color.Firebrick, MaximumSize = new Size(420, 0) };

    public SettingsDialog(AppSettings current)
    {
        Text = L.T("Settings");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        _language.Items.AddRange(
        [
            new LanguageItem("auto", L.T("Same as Windows")),
            new LanguageItem("en", "English"),
            new LanguageItem("ja", "日本語"), // l10n-ok
        ]);
        _language.SelectedItem = _language.Items.Cast<LanguageItem>().FirstOrDefault(i => i.Code == current.Language) ?? _language.Items[0];

        _font.Items.AddRange([.. FontFamily.Families.Select(f => f.Name)]);
        _font.Text = current.FontName;
        _size.DecimalPlaces = 1;
        _size.Increment = 0.5m;
        SetNum(_size, (decimal)current.FontSize);
        _font.TextChanged += (_, _) => UpdateSample();
        _size.ValueChanged += (_, _) => UpdateSample();

        var reset = new Button { Text = L.T("Default font"), AutoSize = true };
        reset.Click += (_, _) =>
        {
            _font.Text = AppSettings.DefaultFontName;
            SetNum(_size, (decimal)AppSettings.DefaultFontSize);
        };

        var table = FormTable();
        table.Dock = DockStyle.None;
        AddRow(table, L.T("Language"), _language);
        AddRow(table, L.T("Font"), _font, _size, reset);
        AddRow(table, L.T("Sample"), _sample);
        table.Controls.Add(_warning, 1, table.RowCount++);
        table.Controls.Add(new Label
        {
            Text = L.T("The font is used for the whole screen, including names and maze messages from the Japanese versions. Choose a font that has Japanese characters, or they may be shown as boxes.\nThe settings take effect the next time WizRoster starts."),
            AutoSize = true,
            MaximumSize = new Size(460, 0),
            Margin = new Padding(3, 8, 3, 3),
        }, 0, table.RowCount);
        table.SetColumnSpan(table.GetControlFromPosition(0, table.RowCount)!, 2);
        table.RowCount++;

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = L.T("Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        // The form sizes itself to this layout (docked children would not give it a width)
        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        root.Controls.Add(table);
        root.Controls.Add(buttons);
        Controls.Add(root);
        UpdateSample();
        Disposed += (_, _) => _sampleFont?.Dispose();
    }

    /// <summary>The settings chosen in the dialog.</summary>
    public AppSettings Result => new()
    {
        Language = (_language.SelectedItem as LanguageItem)?.Code ?? "auto",
        FontName = _font.Text.Trim().Length > 0 ? _font.Text.Trim() : AppSettings.DefaultFontName,
        FontSize = (float)_size.Value,
    };

    private void UpdateSample()
    {
        var result = Result;
        var old = _sampleFont;
        _sampleFont = result.CreateFont();
        _sample.Font = _sampleFont;
        old?.Dispose();
        _sample.Text = "ABC abc 123  " + JapaneseSample;
        _warning.Text = AppSettings.IsInstalled(result.FontName)
            ? ""
            : L.F("\"{0}\" is not installed. \"{1}\" is used instead.", result.FontName, _sample.Font.Name);
    }

    private sealed record LanguageItem(string Code, string Text)
    {
        public override string ToString() => Text;
    }
}
