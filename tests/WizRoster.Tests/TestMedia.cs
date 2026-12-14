using System.Runtime.CompilerServices;

namespace WizRoster.Tests;

/// <summary>
/// The test disk images go in the media folder at the top of the repo (not in git).
/// When media_org (untouched copies of the images) is there too, it is used instead, because the images in media
/// may have been changed by playing or editing (the tests expect the original contents).
/// Paths in the tests are relative to that folder, so the working folder is set to it at startup.
/// The environment variable WIZROSTER_MEDIA can point elsewhere. Tests that need unavailable media are skipped.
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
                foreach (string name in new[] { "media_org", "media" })
                {
                    string media = Path.Combine(dir.FullName, name);
                    if (Directory.Exists(media))
                        return media;
                }
                return null;
            }
        }
        return null;
    }

    public static void RequireFile(string path)
    {
        Assert.True(File.Exists(path), $"Test media not available: {path}");
    }
}

internal sealed class MediaFactAttribute : FactAttribute
{
    public MediaFactAttribute()
    {
        if (TestMedia.Root == null)
            Skip = "Test media is not available.";
    }
}

internal sealed class MediaTheoryAttribute : TheoryAttribute
{
    public MediaTheoryAttribute()
    {
        if (TestMedia.Root == null)
            Skip = "Test media is not available.";
    }
}

internal sealed class MediaInlineDataAttribute : Xunit.Sdk.DataAttribute
{
    private readonly object[] _data;

    public MediaInlineDataAttribute(params object[] data)
    {
        _data = data;

        if (TestMedia.Root == null)
        {
            Skip = "Test media is not available.";
            return;
        }
        if (data.FirstOrDefault() is string path &&
            !File.Exists(Path.IsPathRooted(path) ? path : Path.Combine(TestMedia.Root, path)))
        {
            Skip = $"Test media not available: {path}";
        }
    }

    public override IEnumerable<object[]> GetData(System.Reflection.MethodInfo testMethod)
        => [_data];
}
