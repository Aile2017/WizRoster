using System.Runtime.CompilerServices;

namespace WizRoster.Tests;

/// <summary>
/// The test disk images go in the media folder at the top of the repo (not in git).
/// Paths in the tests are relative to media, so the working folder is set to media at startup.
/// The environment variable WIZROSTER_MEDIA can point elsewhere. Without media each test returns quietly.
/// </summary>
internal static class TestMedia
{
    public static readonly string? Root = Find();

    [ModuleInitializer]
    internal static void Init()
    {
        // Screen text is checked in English (the Japanese translations are checked in LocalizationTests)
        WizRoster.Core.Localization.L.Language = WizRoster.Core.Localization.UiLanguage.English;
        if (Root != null)
            Environment.CurrentDirectory = Root;
    }

    private static string? Find()
    {
        string? env = Environment.GetEnvironmentVariable("WIZROSTER_MEDIA");
        if (!string.IsNullOrEmpty(env))
            return Directory.Exists(env) ? Path.GetFullPath(env) : null;

        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "WizRoster.sln")))
            {
                string media = Path.Combine(dir.FullName, "media");
                return Directory.Exists(media) ? media : null;
            }
        }
        return null;
    }
}
