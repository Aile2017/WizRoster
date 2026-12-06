using WizRoster.Core.Scenario;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core;

/// <summary>Which platform and which scenario the opened disk is.</summary>
/// <param name="Platform">The platform name, or null if unknown.</param>
/// <param name="PlatformReason">What the platform was identified from (for the screen).</param>
/// <param name="Scenario">The scenario number (1–3), or null if unknown.</param>
public sealed record GameInfo(string? Platform, string PlatformReason, int? Scenario)
{
    private static string[] ScenarioNames =>
        ["", L.T("Proving Grounds of the Mad Overlord"), L.T("The Knight of Diamonds"), L.T("Legacy of Llylgamyn")];

    public string ScenarioName => Scenario is int n ? $"#{n} {ScenarioNames[n]}" : L.T("Unknown scenario");

    /// <summary>For example "PC-DOS #2 The Knight of Diamonds".</summary>
    public string DisplayName => $"{(Platform != null ? L.F("{0} version", Platform) : L.T("Unknown platform"))} {ScenarioName}";

    /// <summary>
    /// Identified from the files in the directory and the table of contents of SCENARIO.DATA.
    /// File names and the image format (raw image, D88, etc.) do not decide the platform, so they are not used.
    /// </summary>
    public static GameInfo Identify(UcsdDirectory directory, ScenarioFile scenario)
    {
        var (platform, reason) = IdentifyPlatform(directory);
        return new GameInfo(platform, reason, IdentifyScenario(scenario));
    }

    private static (string?, string) IdentifyPlatform(UcsdDirectory dir)
    {
        bool Has(string name) => dir.Find(name) != null;

        // Files that only one platform has (checked on every #1–#3 image).
        // DERF is on both the MSX2 and PC-DOS #2/#3, and SYSTEM.INTERP on both PC-98 and PC-DOS, so they do not decide it.
        if (Has("SYSTEM.8801"))
            return ("PC-8801", L.F("{0} is present", "SYSTEM.8801"));
        if (Has("HAS.STROPS") || Has("HAS.CACHE"))
            return ("PC-DOS", L.F("{0} is present", "HAS.STROPS / HAS.CACHE"));
        if (Has("NOFORMAT"))
            return ("MSX2", L.F("{0} is present", "NOFORMAT"));
        if (Has("SCENARIO.MESGS") && !Has("ASCII.KRN"))
            return ("Apple II", L.T("SCENARIO.MESGS is present and ASCII.KRN is not"));
        if (Has("SYSTEM.INTERP") && Has("KANJI.KRN"))
            return ("PC-98", L.F("{0} is present", "SYSTEM.INTERP / KANJI.KRN"));
        // The PC-DOS #1 master disk (PC_Wizardry I .img) has neither HAS.STROPS nor HAS.CACHE.
        if (Has("SYSTEM.INTERP"))
            return ("PC-DOS", L.T("SYSTEM.INTERP is present and KANJI.KRN is not"));
        return (null, L.T("No file that shows the platform was found"));
    }

    /// <summary>
    /// Identified by the number of items and checked with the scenario name.
    /// On PC-98 and PC-8801 #1 the scenario name field has been rewritten, so the number of items comes first.
    /// </summary>
    internal static int? IdentifyScenario(ScenarioFile scenario)
    {
        int? byCount = scenario.RecordCounts[(int)Zone.Item] switch
        {
            101 => 1,
            130 => 2,
            104 => 3,
            _ => null,
        };
        string title = scenario.Title.ToUpperInvariant();
        int? byTitle = title.Contains("PROVING GROUNDS") ? 1
            : title.Contains("KNIGHT OF DIAMONDS") ? 2
            : title.Contains("LLYLGAMYN") ? 3
            : null;
        return byCount ?? byTitle;
    }
}
