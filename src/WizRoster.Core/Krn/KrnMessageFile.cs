using System.Text;
using WizRoster.Core.Model;

namespace WizRoster.Core.Krn;

/// <summary>
/// ASCII.KRN, the message file of the ASCII ports (PC-98, PC-DOS, etc.).
/// It holds the game's strings so that they can be looked up by message number.
/// <list type="bullet">
/// <item>Header of 4 words: start block of the index, bytes of the index, start block of the range tree, bytes of the range tree</item>
/// <item>Index: 1 word per entry. The value × 2 is the byte position of the message</item>
/// <item>Range tree: 5 words per entry (first number, last number, first index, left, right). Number m is entry (first index + m − first number) of the index</item>
/// <item>Message: a byte with the length followed by the text. The text is decoded with
///   <c>text[i] = (cipher[i] − 23·(i+1) − 67·(m mod 51)) mod 256</c></item>
/// </list>
/// </summary>
public sealed class KrnMessageFile
{
    public const string FileName = "ASCII.KRN";

    private const int BlockSize = 512;
    private readonly byte[] _data;
    private readonly ushort[] _index;
    private readonly List<(int Lo, int Hi, int Base)> _ranges = [];

    public KrnMessageFile(byte[] data)
    {
        _data = data;
        TextEncoding = Encoding.Latin1;
        if (data.Length < 8)
            throw new InvalidDataException(L.F("{0} is too short.", FileName));
        int indexBlock = WizBytes.U16(data, 0);
        int indexBytes = WizBytes.U16(data, 2);
        int treeBlock = WizBytes.U16(data, 4);
        int treeBytes = WizBytes.U16(data, 6);
        if ((long)indexBlock * BlockSize + indexBytes > data.Length || (long)treeBlock * BlockSize + treeBytes > data.Length)
            throw new InvalidDataException(L.F("The header of {0} cannot be read.", FileName));

        _index = new ushort[indexBytes / 2];
        for (int i = 0; i < _index.Length; i++)
            _index[i] = WizBytes.U16(data, indexBlock * BlockSize + i * 2);
        DataEnd = indexBlock * BlockSize;

        for (int off = treeBlock * BlockSize; off + 10 <= treeBlock * BlockSize + treeBytes; off += 10)
        {
            int lo = WizBytes.U16(data, off);
            int hi = WizBytes.U16(data, off + 2);
            int b = WizBytes.U16(data, off + 4);
            if (lo <= hi && hi < 0x8000)
                _ranges.Add((lo, hi, b));
        }
    }

    private int DataEnd { get; }

    /// <summary>The message numbers.</summary>
    public IEnumerable<int> MessageNumbers => _ranges.SelectMany(r => Enumerable.Range(r.Lo, r.Hi - r.Lo + 1)).Where(Has).Order();

    public bool Has(int number) => Slot(number) >= 0;

    /// <summary>The character encoding of the text: Latin-1 for ASCII.KRN, Shift JIS for KANJI.KRN and KANA.KRN.</summary>
    public Encoding TextEncoding { get; init; }

    /// <summary>
    /// KANJI.KRN (kanji and kana) and KANA.KRN (kana only). Same format and cipher as ASCII.KRN; the text is Shift JIS.
    /// They hold Japanese versions of the maze messages (the 15000s) and others (PC-98 has both, PC-8801 and MSX2 only KANA.KRN).
    /// </summary>
    public static KrnMessageFile Japanese(byte[] data)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return new KrnMessageFile(data) { TextEncoding = Encoding.GetEncoding(932) };
    }

    /// <summary>Decodes a message (abbreviations are left as they are). Null if there is none.</summary>
    public string? Get(int number)
    {
        int slot = Slot(number);
        if (slot < 0)
            return null;
        int start = _index[slot] * 2;
        if (start >= DataEnd)
            return null;
        int length = Math.Min(_data[start], DataEnd - start - 1);
        var text = new byte[length];
        int key = 67 * (number % 51);
        for (int i = 0; i < length; i++)
            text[i] = unchecked((byte)(_data[start + 1 + i] - 23 * (i + 1) - key));
        return TextEncoding.GetString(text);
    }

    /// <summary>
    /// Expands the lowercase abbreviations used in item names and so on (a guess).
    /// w = " OF ", x = "POTION", y = "SCROLL"。
    /// </summary>
    public static string ExpandAbbreviations(string text)
    {
        var sb = new StringBuilder(text.Length + 8);
        foreach (char ch in text)
        {
            sb.Append(ch switch
            {
                'w' => " OF ",
                'x' => "POTION",
                'y' => "SCROLL",
                _ => ch.ToString(),
            });
        }
        return sb.ToString();
    }

    private int Slot(int number)
    {
        foreach (var (lo, hi, b) in _ranges)
        {
            if (number >= lo && number <= hi)
            {
                int slot = b + number - lo;
                return slot < _index.Length ? slot : -1;
            }
        }
        return -1;
    }
}
