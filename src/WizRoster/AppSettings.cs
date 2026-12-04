using System.Text.Json;

namespace WizRoster;

/// <summary>
/// User settings kept in %AppData%\WizRoster\settings.json.
/// They are read once at startup; changes take effect at the next start.
/// </summary>
internal sealed class AppSettings
{
    public const string DefaultFontName = "Segoe UI";
    public const float DefaultFontSize = 9f;

    /// <summary>"auto" (the Windows display language), "en" or "ja".</summary>
    public string Language { get; set; } = "auto";

    public string FontName { get; set; } = DefaultFontName;

    public float FontSize { get; set; } = DefaultFontSize;

    public static AppSettings Current { get; set; } = new();

    /// <summary>The settings file. Set WIZROSTER_SETTINGS to use another file (tests).</summary>
    public static string FilePath =>
        Environment.GetEnvironmentVariable("WIZROSTER_SETTINGS") is { Length: > 0 } path
            ? path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WizRoster", "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Reads the settings. A missing or broken file gives the defaults.</summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
        }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(L.T("Could not save the settings.") + $"\n{FilePath}\n\n{ex.Message}", "WizRoster",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public UiLanguage UiLanguage => Language switch
    {
        "en" => UiLanguage.English,
        "ja" => UiLanguage.Japanese,
        _ => L.DetectLanguage(),
    };

    /// <summary>
    /// The UI font. If the chosen font is not installed, the default (Segoe UI), then fonts with Japanese glyphs.
    /// Segoe UI has no Japanese glyphs itself; Windows draws them with a linked Japanese font.
    /// </summary>
    public Font CreateFont()
    {
        float size = Math.Clamp(FontSize, 6f, 24f);
        foreach (string name in new[] { FontName, DefaultFontName, "Yu Gothic UI", "Meiryo UI", "MS UI Gothic" })
        {
            if (IsInstalled(name))
                return new Font(name, size);
        }
        return new Font(SystemFonts.MessageBoxFont!.FontFamily, size);
    }

    public static bool IsInstalled(string name) =>
        !string.IsNullOrWhiteSpace(name) &&
        FontFamily.Families.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
