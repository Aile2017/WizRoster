using WizRoster.Core.Krn;
using WizRoster.Core.Model;

namespace WizRoster.Core.Scenario;

/// <summary>
/// The names of races, classes, statuses and alignments. The ones on the disk are used.
/// <list type="number">
/// <item>ASCII.KRN (ASCII ports): race 10000+(value−1), alignment 10010+(value−1), class 10030+value, status 10040+value</item>
/// <item>The table of contents of SCENARIO.DATA: +106 races×6, +166 classes×8, +246 statuses×8, +326 alignments×4 (STRING[9] each).
///   On #1 of the ASCII ports the alignment field is broken, so only names that are valid letters are used</item>
/// <item>When neither has them, the built-in names (<see cref="GameNames"/>)</item>
/// </list>
/// </summary>
public sealed class NameTables
{
    private NameTables(string[] races, string[] classes, string[] statuses, string[] alignments, string source)
    {
        Races = races;
        Classes = classes;
        Statuses = statuses;
        Alignments = alignments;
        Source = source;
    }

    public IReadOnlyList<string> Races { get; }
    public IReadOnlyList<string> Classes { get; }
    public IReadOnlyList<string> Statuses { get; }
    public IReadOnlyList<string> Alignments { get; }

    /// <summary>Where the names were read from (for the screen).</summary>
    public string Source { get; }

    /// <summary>A table of only the built-in names (when there is no disk).</summary>
    public static NameTables Default { get; } = new(
        GameNames.Races, GameNames.Classes, GameNames.Statuses, GameNames.Alignments, L.T("Built-in"));

    public string Race(int value) => Lookup(Races, value);
    public string Class(int value) => Lookup(Classes, value);
    public string Status(int value) => Lookup(Statuses, value);
    public string Alignment(int value) => Lookup(Alignments, value);

    public static string Lookup(IReadOnlyList<string> names, int value) =>
        value >= 0 && value < names.Count ? names[value] : GameNames.Unknown(value);

    internal static NameTables Load(byte[] toc, KrnMessageFile? messages)
    {
        var used = new SortedSet<string>();

        string[] Build(string[] defaults, int tocOffset, Func<int, int?> krnNumber)
        {
            var result = new string[defaults.Length];
            for (int v = 0; v < defaults.Length; v++)
            {
                string? name = krnNumber(v) is int m ? Clean(messages?.Get(m)) : null;
                if (name != null)
                {
                    used.Add(KrnMessageFile.FileName);
                }
                else
                {
                    name = Clean(WizBytes.PascalString(toc, tocOffset + v * 10, 9));
                    if (name != null)
                        used.Add("SCENARIO.DATA");
                }
                if (name == null)
                    used.Add(L.T("Built-in"));
                result[v] = name ?? defaults[v];
            }
            return result;
        }

        var races = Build(GameNames.Races, 106, v => v >= 1 ? 10000 + v - 1 : null);
        var classes = Build(GameNames.Classes, 166, v => 10030 + v);
        var statuses = Build(GameNames.Statuses, 246, v => 10040 + v);
        var aligns = Build(GameNames.Alignments, 326, v => v >= 1 ? 10010 + v - 1 : null);
        return new NameTables(races, classes, statuses, aligns, string.Join(" + ", used));
    }

    /// <summary>The name without surrounding spaces if it is a valid uppercase name; null if it is broken.</summary>
    private static string? Clean(string? text)
    {
        if (text == null)
            return null;
        string s = text.Trim();
        if (s.Length is < 2 or > 15)
            return null;
        if (!char.IsAsciiLetterUpper(s[0]))
            return null;
        foreach (char ch in s)
        {
            if (!(char.IsAsciiLetterUpper(ch) || ch is ' ' or '-' or '.' or '/' or '\''))
                return null;
        }
        return s;
    }
}
