using WizRoster.Core.Disk;
using WizRoster.Core.Krn;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Scenario;

/// <summary>
/// The maze messages (AUX1 of square type SCNMSG is the number). docs/analysis/10-maze.md 2.2.
/// <list type="bullet">
/// <item>Apple II version: SCENARIO.MESGS. 42 bytes per line (STRING[39] and a word that is 1 on the last line), 12 lines per block. The number is the line number.
/// #2 and #3 are enciphered: char = (cipher + 69 + line number + 3 × position (from 1)) mod 256 (SPECIALS p21)</item>
/// <item>ASCII ports: one line each from 15000 + 50 × number in ASCII.KRN. The last line starts with ^</item>
/// <item>Japanese: the same numbers in KANJI.KRN (kanji and kana; PC-98) and KANA.KRN (kana; PC-98, PC-8801 and MSX2). Shift JIS.
/// The first and last lines of a paragraph start with $</item>
/// </list>
/// </summary>
public sealed class MazeMessages
{
    private const string MesgsFile = "SCENARIO.MESGS";
    private const int LineSize = 42;
    private const int LinesPerBlock = 12;
    private const int KrnBase = 15000;
    private const int KrnStride = 50;
    private const int MaxLines = 40;

    // Language ids (not shown as they are: show them with DisplayName).
    public const string English = "English";
    public const string Kanji = "Kanji";
    public const string Kana = "Kana";

    /// <summary>The name of a language id for display.</summary>
    public static string DisplayName(string language) => L.T(language);

    private readonly List<(string Text, bool Last)>? _lines;
    private readonly KrnMessageFile? _krn;
    private readonly Dictionary<string, KrnMessageFile> _japanese = [];

    private MazeMessages(List<(string, bool)>? lines, KrnMessageFile? krn)
    {
        _lines = lines;
        _krn = krn;
    }

    /// <summary>Where the English messages come from (for the screen).</summary>
    public string Source => _lines != null ? MesgsFile : KrnMessageFile.FileName;

    /// <summary>The languages that can be read (kanji, kana, English, in that order; English is always there).</summary>
    public IReadOnlyList<string> Languages => [.. new[] { Kanji, Kana }.Where(_japanese.ContainsKey), English];

    public static MazeMessages? Load(UcsdDirectory directory, IBlockImage image, KrnMessageFile? krn)
    {
        var messages = LoadEnglish(directory, image, krn);
        if (messages == null)
            return null;
        foreach (var (language, file) in new[] { (Kanji, "KANJI.KRN"), (Kana, "KANA.KRN") })
        {
            var entry = directory.Find(file);
            if (entry == null || entry.LastBlock > image.BlockCount)
                continue;
            try
            {
                var japanese = KrnMessageFile.Japanese(image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize));
                if (japanese.Has(KrnBase))
                    messages._japanese[language] = japanese;
            }
            catch (InvalidDataException)
            {
                // Do not use copies that cannot be read (old directories, etc.)
            }
        }
        return messages;
    }

    private static MazeMessages? LoadEnglish(UcsdDirectory directory, IBlockImage image, KrnMessageFile? krn)
    {
        var entry = directory.Find(MesgsFile);
        if (entry != null && entry.LastBlock <= image.BlockCount)
        {
            byte[] data = image.ReadBytes(entry.FirstBlock, 0, entry.BlockLength * BlockImageExtensions.BlockSize);
            int count = data.Length / BlockImageExtensions.BlockSize * LinesPerBlock;
                // Whether it is enciphered (#2 and #3) is decided by which gives more readable characters
            bool encrypted = Enumerable.Range(0, Math.Min(count, 24)).Sum(n => Readable(Line(data, n, true)))
                > Enumerable.Range(0, Math.Min(count, 24)).Sum(n => Readable(Line(data, n, false)));
            var lines = new List<(string, bool)>();
            for (int n = 0; n < count; n++)
            {
                int o = n / LinesPerBlock * BlockImageExtensions.BlockSize + n % LinesPerBlock * LineSize;
                string text = new(Line(data, n, encrypted).Select(c => c is >= 0x20 and < 0x7f ? (char)c : ' ').ToArray());
                lines.Add((text, data[o + 40] != 0 || data[o + 41] != 0));
            }
            return new MazeMessages(lines, null);
        }
        return krn != null && krn.Has(KrnBase) ? new MazeMessages(null, krn) : null;
    }

    private static byte[] Line(byte[] data, int n, bool encrypted)
    {
        int o = n / LinesPerBlock * BlockImageExtensions.BlockSize + n % LinesPerBlock * LineSize;
        int length = Math.Min((int)data[o], 39);
        var text = new byte[length];
        for (int j = 1; j <= length; j++)
            text[j - 1] = encrypted ? (byte)(data[o + j] + 69 + n + 3 * j) : data[o + j];
        return text;
    }

    private static int Readable(byte[] text) => text.Count(c => c is >= 0x20 and < 0x60);

    /// <summary>The lines of message number (language is one of <see cref="Languages"/>; English if omitted). Empty if there is none.</summary>
    public IReadOnlyList<string> Get(int number, string language = English)
    {
        var result = new List<string>();
        if (number < 0)
            return result;
        if (_japanese.TryGetValue(language, out var japanese))
        {
            for (int i = 0; i < KrnStride && japanese.Get(KrnBase + KrnStride * number + i) is string line; i++)
                result.Add(line.StartsWith('$') ? line[1..] : line); // $ marks a paragraph
            return result;
        }
        if (_lines != null)
        {
            for (int i = number; i < _lines.Count && result.Count < MaxLines; i++)
            {
                result.Add(_lines[i].Text);
                if (_lines[i].Last)
                    break;
            }
            return result;
        }
        for (int i = 0; i < KrnStride && _krn!.Get(KrnBase + KrnStride * number + i) is string line; i++)
            result.Add(line.StartsWith('^') ? line[1..] : line); // a leading ^ marks the last line
        return result;
    }
}
