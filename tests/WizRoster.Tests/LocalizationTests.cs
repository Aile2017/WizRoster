using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using WizRoster.Core.Localization;

namespace WizRoster.Tests;

/// <summary>
/// The UI text: English is the key, Strings.ja.resx gives the Japanese.
/// The other tests run in English (TestMedia sets it), so the Japanese is checked here
/// with <see cref="L.Translate"/>, without changing the shared language.
/// </summary>
public class LocalizationTests
{
    [Theory]
    [InlineData("None", "なし")]
    [InlineData("Stairs up to the castle", "城への上り階段")]
    [InlineData("L{0}", "{0}階")]
    [InlineData("Proving Grounds of the Mad Overlord", "狂王の試練場")]
    public void Japanese_IsTranslated(string english, string japanese) =>
        Assert.Equal(japanese, L.Translate(english, UiLanguage.Japanese));

    [Fact]
    public void English_IsTheKeyItself() =>
        Assert.Equal("Stairs up to the castle", L.Translate("Stairs up to the castle", UiLanguage.English));

    [Fact]
    public void Untranslated_FallsBackToEnglish() =>
        Assert.Equal("No such text 12345", L.Translate("No such text 12345", UiLanguage.Japanese));

    /// <summary>Every Japanese text keeps the same placeholders as its English key (so string.Format never fails).</summary>
    [Fact]
    public void Japanese_HasTheSamePlaceholders()
    {
        var rm = new ResourceManager("WizRoster.Core.Localization.Strings", typeof(L).Assembly);
        var set = rm.GetResourceSet(CultureInfo.GetCultureInfo("ja"), createIfNotExists: true, tryParents: false);
        Assert.NotNull(set);
        int count = 0;
        foreach (System.Collections.DictionaryEntry e in set!)
        {
            string key = (string)e.Key, value = (string)e.Value!;
            Assert.Equal(Placeholders(key), Placeholders(value));
            count++;
        }
        Assert.True(count > 400, $"only {count} translations");
    }

    /// <summary>Every L.T("...") / L.F("...") text in the source has a Japanese translation.</summary>
    [Fact]
    public void EveryTextInTheCode_HasJapanese()
    {
        string? src = FindSource();
        if (src == null)
            return;
        var call = new Regex(@"\bL\.(?:T|F)\(\s*""((?:[^""\\]|\\.)*)""");
        var missing = new List<string>();
        int found = 0;
        foreach (string file in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(src, file);
            if (rel.Contains(@"\obj\") || rel.Contains(@"\bin\"))
                continue;
            foreach (Match m in call.Matches(File.ReadAllText(file)))
            {
                string key = Unescape(m.Groups[1].Value);
                found++;
                if (L.Translate(key, UiLanguage.Japanese) == key)
                    missing.Add($"{rel}: {key}");
            }
        }
        Assert.True(found > 300, $"only {found} texts found");
        Assert.Empty(missing);
    }

    /// <summary>The escapes used in the C# string literals (\n, \", \\).</summary>
    private static string Unescape(string literal) =>
        Regex.Replace(literal, @"\\(.)", m => m.Groups[1].Value switch { "n" => "\n", "t" => "\t", var c => c });

    private static string? FindSource()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "WizRoster.sln")))
                return Path.Combine(dir.FullName, "src");
        }
        return null;
    }

    private static string[] Placeholders(string s) =>
        [.. Regex.Matches(s, @"\{\d+(:[^}]*)?\}").Select(m => m.Value).Distinct().Order()];
}
