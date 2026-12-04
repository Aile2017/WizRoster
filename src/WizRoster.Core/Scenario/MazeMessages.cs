using WizRoster.Core.Disk;
using WizRoster.Core.Krn;
using WizRoster.Core.Ucsd;

namespace WizRoster.Core.Scenario;

/// <summary>
/// 迷宮のメッセージ(マスの種類 SCNMSG の AUX1 が番号)。docs/analysis/10-maze.md 2.2。
/// <list type="bullet">
/// <item>Apple II 版: SCENARIO.MESGS。1 行 42 バイト(STRING[39] と、最後の行なら 1 のワード)、1 ブロックに 12 行。番号は行の番号。
/// #2・#3 は暗号化されている: 文字 = (暗号 + 69 + 行の番号 + 3 × 位置(1 から)) mod 256(SPECIALS p21)</item>
/// <item>アスキー移植版: ASCII.KRN の 15000 + 50 × 番号 から 1 行ずつ。最後の行の先頭に ^</item>
/// <item>日本語: KANJI.KRN(漢字かなまじり。PC-98 版)・KANA.KRN(かな。PC-98・PC-8801・MSX2 版)の同じ番号。シフト JIS。
/// 段落の始まりと終わりの行の先頭に $</item>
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

    /// <summary>英語のメッセージの出どころ(表示用)。</summary>
    public string Source => _lines != null ? MesgsFile : KrnMessageFile.FileName;

    /// <summary>読める言語(漢字・かな・英語の順。英語は必ずある)。</summary>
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
                // 読めない写し(古いディレクトリ)などは使わない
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
            // 暗号化されているか(#2・#3)は、読める文字の多いほうで決める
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

    /// <summary>メッセージ number の行(language は <see cref="Languages"/> のどれか。省略で英語)。なければ空。</summary>
    public IReadOnlyList<string> Get(int number, string language = English)
    {
        var result = new List<string>();
        if (number < 0)
            return result;
        if (_japanese.TryGetValue(language, out var japanese))
        {
            for (int i = 0; i < KrnStride && japanese.Get(KrnBase + KrnStride * number + i) is string line; i++)
                result.Add(line.StartsWith('$') ? line[1..] : line); // $ は段落の印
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
            result.Add(line.StartsWith('^') ? line[1..] : line); // 先頭の ^ は最後の行の印
        return result;
    }
}
