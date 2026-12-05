using WizRoster.Core;
using WizRoster.Core.IO;
using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

internal sealed class MainForm : Form
{
    private const string AppTitle = "WizRoster";
    private static string ImageFilter =>
        L.T("Disk images") + " (*.fdi;*.d88;*.dsk;*.do;*.po;*.img;*.hdm)|*.fdi;*.d88;*.dsk;*.do;*.po;*.img;*.hdm|" + L.T("All files") + " (*.*)|*.*";
    private static string CharacterFilter =>
        L.T("Character raw data") + " (*.wchr)|*.wchr|" + L.T("Character JSON") + " (*.json)|*.json";

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly CharacterEditor _editor = new();
    private readonly Panel _emptyPanel = new() { Dock = DockStyle.Fill };
    private readonly Label _emptyLabel = new() { AutoSize = true, Font = new Font(DefaultFont.FontFamily, DefaultFont.Size + 2f) };
    private readonly ToolStripStatusLabel _statusGame = new() { Font = new Font(DefaultFont, FontStyle.Bold) };
    private readonly ToolStripStatusLabel _statusFormat = new();
    private readonly ToolStripStatusLabel _statusPath = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly List<ToolStripItem> _docCommands = [];
    private readonly ToolStripMenuItem _diskMenu = new(L.T("Switch &disk")) { Enabled = false };

    private RosterDocument? _doc;
    private GameDataDialog? _gameData;

    public MainForm(string? initialPath)
    {
        Text = AppTitle;
        Icon = UiHelpers.AppIcon;
        Size = new Size(1360, 900);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        BuildEmptyPanel();
        _tabs.SelectedIndexChanged += (_, _) => ShowSelectedSlot();
        _editor.CharacterChanged += (_, _) => RefreshTitles();

        Controls.Add(_tabs);
        Controls.Add(BuildQuickBar());
        Controls.Add(BuildMenu());
        Controls.Add(new StatusStrip { ShowItemToolTips = true, Items = { _statusGame, _statusFormat, _statusPath } });

        DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
                OpenImage(files[0]);
        };
        FormClosing += (_, e) => e.Cancel = !ConfirmDiscard();

        UpdateCommandState();
        if (initialPath != null)
            Shown += (_, _) => OpenImage(initialPath);
    }

    private int CurrentSlot => _tabs.SelectedIndex;

    // ---- Building the screen ----

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip();

        var file = new ToolStripMenuItem(L.T("&File"));
        file.DropDownItems.Add(Item(L.T("&Open..."), Keys.Control | Keys.O, (_, _) => OpenImageDialog(), docCommand: false));
        file.DropDownItems.Add(Item(L.T("&Save"), Keys.Control | Keys.S, (_, _) => Save(saveAs: false)));
        file.DropDownItems.Add(Item(L.T("Save &As..."), Keys.None, (_, _) => Save(saveAs: true)));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(_diskMenu);
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(Item(L.T("Se&ttings..."), Keys.None, (_, _) => ShowSettings(), docCommand: false));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(Item(L.T("E&xit"), Keys.None, (_, _) => Close(), docCommand: false));

        var chr = new ToolStripMenuItem(L.T("&Character"));
        chr.DropDownItems.Add(Item(L.T("&Copy to Another Slot..."), Keys.None, (_, _) => CopyToSlot()));
        chr.DropDownItems.Add(Item(L.T("S&wap with Another Slot..."), Keys.None, (_, _) => SwapWithSlot()));
        chr.DropDownItems.Add(new ToolStripSeparator());
        chr.DropDownItems.Add(Item(L.T("&Export..."), Keys.Control | Keys.E, (_, _) => ExportCharacter()));
        chr.DropDownItems.Add(Item(L.T("&Import..."), Keys.Control | Keys.I, (_, _) => ImportCharacter()));
        chr.DropDownItems.Add(new ToolStripSeparator());
        chr.DropDownItems.Add(Item(L.T("&New"), Keys.None, (_, _) => CreateCharacter()));
        chr.DropDownItems.Add(Item(L.T("&Delete (Empty the Slot)"), Keys.None, (_, _) => DeleteCharacter()));
        chr.DropDownItems.Add(Item(L.T("&Revert This Slot"), Keys.None, (_, _) => RevertSlot()));

        var tools = new ToolStripMenuItem(L.T("&Tools"));
        tools.DropDownItems.Add(Item(L.T("Learn All Mage Spells"), Keys.None, (_, _) => _editor.LearnAllSpells(SpellSchool.Mage)));
        tools.DropDownItems.Add(Item(L.T("Learn All Priest Spells"), Keys.None, (_, _) => _editor.LearnAllSpells(SpellSchool.Priest)));
        tools.DropDownItems.Add(Item(L.T("Forget All Spells"), Keys.None, (_, _) => _editor.ForgetAllSpells()));
        tools.DropDownItems.Add(new ToolStripSeparator());
        tools.DropDownItems.Add(Item(L.T("Match Experience to Level"), Keys.None, (_, _) => _editor.SyncExperienceToLevel()));
        tools.DropDownItems.Add(Item(L.T("Restore Full HP"), Keys.None, (_, _) => _editor.HealFull()));
        tools.DropDownItems.Add(Item(L.T("Set Status to OK"), Keys.None, (_, _) => _editor.CureStatus()));
        tools.DropDownItems.Add(Item(L.T("Identify and Uncurse All Possessions"), Keys.None, (_, _) => _editor.IdentifyAndUncurseItems()));
        tools.DropDownItems.Add(new ToolStripSeparator());
        tools.DropDownItems.Add(Item(L.T("&Boltac's Trading Post Stock..."), Keys.None, (_, _) => EditBoltacStock()));

        var view = new ToolStripMenuItem(L.T("&View"));
        view.DropDownItems.Add(Item(L.T("&Items..."), Keys.F7, (_, _) => ShowGameData(GameDataDialog.Page.Items)));
        view.DropDownItems.Add(Item(L.T("&Monsters..."), Keys.F8, (_, _) => ShowGameData(GameDataDialog.Page.Monsters)));
        view.DropDownItems.Add(Item(L.T("Ma&ze Maps..."), Keys.F9, (_, _) => ShowGameData(GameDataDialog.Page.Maze)));
        view.DropDownItems.Add(Item(L.T("&Reward Tables..."), Keys.F10, (_, _) => ShowGameData(GameDataDialog.Page.Rewards)));

        menu.Items.AddRange(file, chr, tools, view);
        MainMenuStrip = menu;
        return menu;
    }

    private ToolStrip BuildQuickBar()
    {
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(Button(L.T("Open"), (_, _) => OpenImageDialog(), docCommand: false));
        bar.Items.Add(Button(L.T("Save"), (_, _) => Save(saveAs: false)));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(Button(L.T("All mage spells"), (_, _) => _editor.LearnAllSpells(SpellSchool.Mage)));
        bar.Items.Add(Button(L.T("All priest spells"), (_, _) => _editor.LearnAllSpells(SpellSchool.Priest)));
        bar.Items.Add(Button(L.T("Full HP"), (_, _) => _editor.HealFull()));
        bar.Items.Add(Button(L.T("Status OK"), (_, _) => _editor.CureStatus()));
        bar.Items.Add(Button(L.T("Identify/uncurse"), (_, _) => _editor.IdentifyAndUncurseItems()));
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(Button(L.T("Copy..."), (_, _) => CopyToSlot()));
        bar.Items.Add(Button(L.T("Swap..."), (_, _) => SwapWithSlot()));
        bar.Items.Add(Button(L.T("Export..."), (_, _) => ExportCharacter()));
        bar.Items.Add(Button(L.T("Import..."), (_, _) => ImportCharacter()));
        return bar;
    }

    private ToolStripMenuItem Item(string text, Keys keys, EventHandler onClick, bool docCommand = true)
    {
        var item = new ToolStripMenuItem(text, null, onClick) { ShortcutKeys = keys };
        if (docCommand)
            _docCommands.Add(item);
        return item;
    }

    private ToolStripButton Button(string text, EventHandler onClick, bool docCommand = true)
    {
        var b = new ToolStripButton(text, null, onClick) { DisplayStyle = ToolStripItemDisplayStyle.Text };
        if (docCommand)
            _docCommands.Add(b);
        return b;
    }

    private void BuildEmptyPanel()
    {
        var create = new System.Windows.Forms.Button { Text = L.T("Create a character in this slot"), AutoSize = true };
        var import = new System.Windows.Forms.Button { Text = L.T("Import from a file..."), AutoSize = true };
        create.Click += (_, _) => CreateCharacter();
        import.Click += (_, _) => ImportCharacter();

        var flow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            Location = new Point(40, 40),
        };
        flow.Controls.Add(_emptyLabel);
        flow.Controls.Add(create);
        flow.Controls.Add(import);
        _emptyPanel.Controls.Add(flow);
    }

    // ---- File ----

    private void OpenImageDialog()
    {
        using var dlg = new OpenFileDialog { Filter = ImageFilter, Title = L.T("Open a disk image") };
        if (_doc != null)
            dlg.InitialDirectory = Path.GetDirectoryName(_doc.FilePath);
        if (dlg.ShowDialog(this) == DialogResult.OK)
            OpenImage(dlg.FileName);
    }

    /// <summary>
    /// The language of the maze messages. At first English on the English screen if the disk has it, otherwise the first of the version (kanji, else kana). It can be chosen again on the maze tab.
    /// When switching to another disk of the same file, the previous choice is kept.
    /// </summary>
    private static void ChooseMessageLanguage(RosterDocument doc, RosterDocument? previous)
    {
        var languages = doc.MazeMessages?.Languages ?? [];
        if (languages.Count == 0)
            return;
        if (previous != null && previous.FilePath == doc.FilePath && languages.Contains(previous.MessageLanguage))
            doc.MessageLanguage = previous.MessageLanguage;
        else if (!L.IsJapanese && languages.Contains(MazeMessages.English))
            doc.MessageLanguage = MazeMessages.English; // English UI: English first, Japanese still selectable
        else
            doc.MessageLanguage = languages[0];
    }

    private void OpenImage(string path, int? diskIndex = null)
    {
        if (!ConfirmDiscard())
            return;
        RosterDocument doc;
        try
        {
            doc = RosterDocument.Open(path, diskIndex);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            MessageBox.Show(this, L.T("Could not open the file.") + $"\n{path}\n\n{ex.Message}", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ChooseMessageLanguage(doc, _doc);
        _doc = doc;
        _gameData?.Close(); // close the lists of the previous disk
        _editor.SetScenario(doc.Scenario);
        _editor.AllowKanjiNames = doc.Game.Platform == "PC-98";

        _tabs.SuspendLayout();
        _tabs.TabPages.Clear();
        for (int i = 0; i < doc.Characters.Length; i++)
            _tabs.TabPages.Add(new TabPage());
        _tabs.ResumeLayout();

        _statusGame.Text = doc.Game.DisplayName;
        _statusGame.ToolTipText = L.F("Platform: {0}\nScenario: {1} items in the table of contents / title \"{2}\"",
            doc.Game.PlatformReason, doc.Scenario.Items.Count, doc.Scenario.Title);
        _statusFormat.Text = $"{doc.Image.FormatName}{(doc.IsReadOnly ? WriteProtectedMark : "")} | " +
                             L.F("Volume {0}", doc.VolumeName) + $" | {doc.Scenario.Title} | " +
                             L.F("Item names: {0}", doc.Scenario.ItemNameSource) + " | " +
                             L.F("Spell names: {0}", doc.Scenario.SpellNameSource) + " | " +
                             L.F("Races, classes, etc.: {0}", doc.Scenario.Names.Source);
        _statusPath.Text = doc.FilePath;
        BuildDiskMenu(doc);
        RefreshTitles();
        UpdateCommandState();
        _tabs.SelectedIndex = 0;
        ShowSelectedSlot();
    }

    /// <summary>When one file holds several disks (D88), builds the menu to switch between them.</summary>
    private void BuildDiskMenu(RosterDocument doc)
    {
        _diskMenu.DropDownItems.Clear();
        foreach (var disk in doc.Disks)
        {
            string text = disk.Label
                          + (disk.HasCharacters ? L.T(" (has characters)") : L.T(" (no characters)"))
                          + (disk.IsWriteProtected ? WriteProtectedMark : "");
            var item = new ToolStripMenuItem(text) { Checked = disk.Index == doc.Image.DiskIndex };
            int index = disk.Index;
            item.Click += (_, _) =>
            {
                if (_doc != null && index != _doc.Image.DiskIndex)
                    OpenImage(_doc.FilePath, index);
            };
            _diskMenu.DropDownItems.Add(item);
        }
        _diskMenu.Enabled = doc.Disks.Count > 1;
    }

    private void Save(bool saveAs)
    {
        if (_doc == null)
            return;
        if (_doc.IsReadOnly)
        {
            MessageBox.Show(this,
                L.F("{0} is write-protected (a master disk), so it cannot be saved.", _doc.Image.DiskLabel ?? L.T("This disk")) + "\n" +
                L.T("To keep a character, save it to a file with Export."),
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Validate(); // commit the value of the field being edited
        string path = _doc.FilePath;
        if (saveAs)
        {
            using var dlg = new SaveFileDialog
            {
                Filter = ImageFilter,
                FileName = Path.GetFileName(path),
                InitialDirectory = Path.GetDirectoryName(path),
                Title = L.T("Save As"),
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            path = dlg.FileName;
        }

        // Item and monster changes can be copied to the other disks in the same file (such as the D88 duplicate and master)
        bool allDisks = false;
        var others = _doc.Disks.Where(d => d.Index != _doc!.Image.DiskIndex && !d.IsWriteProtected).ToList();
        if (_doc.IsScenarioDirty && others.Count > 0)
        {
            var answer = MessageBox.Show(this,
                L.T("Also write the item and monster changes to these disks in the same file?") + "\n" +
                string.Join("\n", others.Select(d => $"  - {d.Label}")) + "\n\n" +
                L.T("[Yes] write the same changes  [No] only the open disk"),
                AppTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer == DialogResult.Cancel)
                return;
            allDisks = answer == DialogResult.Yes;
        }

        try
        {
            string? backup = _doc.Save(path, allDisks: allDisks);
            _statusPath.Text = _doc.FilePath;
            RefreshTitles();
            string msg = backup != null ? L.T("Saved. The original file was kept under this name:") + $"\n{backup}" : L.T("Saved.");
            MessageBox.Show(this, msg, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this,
                L.T("Could not save. Check that no emulator has the image open.") + $"\n\n{ex.Message}",
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Asks for confirmation if there are unsaved changes. True if it is fine to go on.</summary>
    private bool ConfirmDiscard()
    {
        if (_doc == null || !_doc.IsAnyDirty)
            return true;
        if (_doc.IsReadOnly)
        {
            return MessageBox.Show(this, L.T("The disk is write-protected, so the changes cannot be saved. Discard the changes?"),
                AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK;
        }
        var r = MessageBox.Show(this, L.T("There are unsaved changes. Save them?"), AppTitle,
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (r == DialogResult.Cancel)
            return false;
        if (r == DialogResult.Yes)
        {
            Save(saveAs: false);
            return !_doc.IsAnyDirty;
        }
        return true;
    }

    // ---- Showing the slots ----

    private void ShowSelectedSlot()
    {
        if (_doc == null || CurrentSlot < 0)
            return;
        var page = _tabs.TabPages[CurrentSlot];
        var c = _doc.Characters[CurrentSlot];
        if (c.IsEmpty)
        {
            _emptyLabel.Text = L.F("Slot {0} is empty.", CurrentSlot);
            if (_emptyPanel.Parent != page)
                page.Controls.Add(_emptyPanel);
            _editor.Parent?.Controls.Remove(_editor);
            _editor.Unbind();
        }
        else
        {
            _emptyPanel.Parent?.Controls.Remove(_emptyPanel);
            if (_editor.Parent != page)
                page.Controls.Add(_editor);
            _editor.Bind(c);
        }
        UpdateCommandState();
    }

    private void RefreshTitles()
    {
        if (_doc == null)
            return;
        for (int i = 0; i < _doc.Characters.Length && i < _tabs.TabPages.Count; i++)
        {
            var c = _doc.Characters[i];
            string name = c.IsEmpty ? EmptySlotName : c.Name;
            string text = $"{(_doc.IsDirty(i) ? "*" : "")}{i}: {name}";
            if (_tabs.TabPages[i].Text != text)
                _tabs.TabPages[i].Text = text;
        }
        string disk = _doc.Image.DiskLabel != null ? $" {_doc.Image.DiskLabel}" : "";
        string ro = _doc.IsReadOnly ? WriteProtectedMark : "";
        Text = $"{(_doc.IsAnyDirty ? "*" : "")}{Path.GetFileName(_doc.FilePath)}{disk}{ro} - {_doc.Game.DisplayName} - {AppTitle}";
    }

    private void UpdateCommandState()
    {
        foreach (var item in _docCommands)
            item.Enabled = _doc != null;
    }

    /// <summary>Updates the screen after a character was changed from outside.</summary>
    private void AfterSlotChange()
    {
        ShowSelectedSlot();
        RefreshTitles();
    }

    private IEnumerable<(int, string)> OtherSlots() =>
        Enumerable.Range(0, _doc!.Characters.Length)
            .Where(i => i != CurrentSlot)
            .Select(i => (i, $"{i}: {(_doc.Characters[i].IsEmpty ? EmptySlotName : _doc.Characters[i].Name)}"));

    private static string EmptySlotName => L.T("(empty)");

    private static string WriteProtectedMark => L.T(" [write-protected]");

    // ---- Character operations ----

    private bool RequireCharacter()
    {
        if (_doc != null && CurrentSlot >= 0 && !_doc.Characters[CurrentSlot].IsEmpty)
            return true;
        MessageBox.Show(this, L.T("There is no character in this slot."), AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    private void CopyToSlot()
    {
        if (!RequireCharacter())
            return;
        using var dlg = new SlotPickerDialog(L.T("Copy to Another Slot"), L.F("Copy the character in slot {0} to which slot?", CurrentSlot), OtherSlots());
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        int to = dlg.SelectedSlot;
        if (!_doc!.Characters[to].IsEmpty &&
            MessageBox.Show(this, L.F("Overwrite slot {0} ({1})?", to, _doc.Characters[to].Name), AppTitle,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
        {
            return;
        }
        _doc.CopySlot(CurrentSlot, to);
        RefreshTitles();
    }

    private void SwapWithSlot()
    {
        if (_doc == null)
            return;
        using var dlg = new SlotPickerDialog(L.T("Swap with Another Slot"), L.F("Swap slot {0} with which slot?", CurrentSlot), OtherSlots());
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        _doc.SwapSlots(CurrentSlot, dlg.SelectedSlot);
        AfterSlotChange();
    }

    private void ExportCharacter()
    {
        if (!RequireCharacter())
            return;
        Validate();
        var c = _doc!.Characters[CurrentSlot];
        using var dlg = new SaveFileDialog
        {
            Filter = CharacterFilter,
            FileName = SafeFileName(c.Name),
            Title = L.T("Export a character"),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            CharacterFile.Save(dlg.FileName, c, _doc.Scenario);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportCharacter()
    {
        if (_doc == null)
            return;
        using var dlg = new OpenFileDialog
        {
            Filter = L.T("Characters") + " (*.wchr;*.json)|*.wchr;*.json|" + CharacterFilter,
            Title = L.T("Import a character"),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        Character loaded;
        try
        {
            loaded = CharacterFile.Load(dlg.FileName);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException
                                       or FormatException or ArgumentException)
        {
            MessageBox.Show(this, L.T("Could not import the file.") + $"\n\n{ex.Message}", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var current = _doc.Characters[CurrentSlot];
        if (!current.IsEmpty &&
            MessageBox.Show(this, L.F("Overwrite slot {0} ({1}) with the imported character?", CurrentSlot, current.Name), AppTitle,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
        {
            return;
        }
        _doc.Scenario.NormalizeItemNumbers(loaded);
        _doc.Replace(CurrentSlot, loaded);
        AfterSlotChange();
    }

    private void CreateCharacter()
    {
        if (_doc == null)
            return;
        var current = _doc.Characters[CurrentSlot];
        if (!current.IsEmpty &&
            MessageBox.Show(this, L.F("Overwrite slot {0} ({1}) with a new character?", CurrentSlot, current.Name), AppTitle,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
        {
            return;
        }
        _doc.Replace(CurrentSlot, Character.CreateNew($"NEW{CurrentSlot}"));
        AfterSlotChange();
    }

    private void DeleteCharacter()
    {
        if (!RequireCharacter())
            return;
        if (MessageBox.Show(this, L.F("Delete slot {0} ({1}) and leave it empty?\n(The image does not change until you save.)", CurrentSlot, _doc!.Characters[CurrentSlot].Name),
                AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
        {
            return;
        }
        _doc.ClearSlot(CurrentSlot);
        AfterSlotChange();
    }

    /// <summary>When items or monsters are edited: shows the change mark and updates item names and so on in the character screen.</summary>
    private void OnScenarioRecordsEdited()
    {
        if (_doc == null)
            return;
        _editor.SetScenario(_doc.Scenario);
        _editor.Reload();
        RefreshTitles();
        UpdateCommandState();
    }

    private void ShowGameData(GameDataDialog.Page page)
    {
        if (_doc == null)
            return;
        if (_gameData == null || _gameData.IsDisposed)
        {
            _gameData = new GameDataDialog(_doc) { Owner = this };
            _gameData.RecordsEdited += OnScenarioRecordsEdited;
            _gameData.FormClosed += (_, _) => _gameData = null;
            _gameData.Show();
        }
        _gameData.ShowPage(page);
        _gameData.Activate();
    }

    private void EditBoltacStock()
    {
        if (_doc == null)
            return;
        Validate();
        using var dlg = new BoltacStockDialog(_doc);
        if (dlg.ShowDialog(this) == DialogResult.OK)
            RefreshTitles();
    }

    private void ShowSettings()
    {
        using var dlg = new SettingsDialog(AppSettings.Current);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        AppSettings.Current = dlg.Result;
        AppSettings.Current.Save();
        MessageBox.Show(this, L.T("The settings take effect the next time WizRoster starts."), AppTitle,
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void RevertSlot()
    {
        if (_doc == null || !_doc.IsDirty(CurrentSlot))
            return;
        _doc.Revert(CurrentSlot);
        AfterSlotChange();
    }

    private static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string s = new(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return s.Length == 0 ? "character" : s;
    }
}
