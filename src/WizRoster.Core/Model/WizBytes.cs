using System.Buffers.Binary;
using System.Text;

namespace WizRoster.Core.Model;

/// <summary>Helpers that read and write the p-System (Pascal) data types. All values are little-endian.</summary>
public static class WizBytes
{
    /// <summary>The largest TWIZLONG (3 words of 0–9999 each).</summary>
    public const long WizLongMax = 999_999_999_999L;

    public static ushort U16(ReadOnlySpan<byte> b, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(b[offset..]);

    public static short S16(ReadOnlySpan<byte> b, int offset) => BinaryPrimitives.ReadInt16LittleEndian(b[offset..]);

    public static void SetU16(Span<byte> b, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(b[offset..], unchecked((ushort)value));

    /// <summary>STRING[n]: the first byte is the length.</summary>
    public static string PascalString(ReadOnlySpan<byte> b, int offset, int maxLength)
    {
        int len = Math.Min(b[offset], maxLength);
        return Encoding.Latin1.GetString(b.Slice(offset + 1, len));
    }

    /// <summary>Shift JIS (names on the PC-98 version and others; letters and digits are the same as ASCII).</summary>
    public static Encoding ShiftJis
    {
        get
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(932, EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback);
        }
    }

    /// <summary>Reads STRING[n] as Shift JIS (character names; the PC-98 game allows kanji names).</summary>
    public static string PascalStringShiftJis(ReadOnlySpan<byte> b, int offset, int maxLength)
    {
        int len = Math.Min(b[offset], maxLength);
        return ShiftJis.GetString(b.Slice(offset + 1, len));
    }

    /// <summary>Writes STRING[n] as Shift JIS. n is in bytes (a kanji is 2 bytes). The rest is filled with 0.</summary>
    public static void SetPascalStringShiftJis(Span<byte> b, int offset, int maxLength, string value)
    {
        byte[] bytes;
        try
        {
            bytes = ShiftJis.GetBytes(value);
        }
        catch (EncoderFallbackException)
        {
            throw new ArgumentException(L.T("Some characters cannot be written in Shift JIS."), nameof(value));
        }
        if (bytes.Length > maxLength)
            throw new ArgumentException(L.F("Up to {0} bytes (a kanji takes 2 bytes).", maxLength), nameof(value));
        var area = b.Slice(offset, maxLength + 1);
        area.Clear();
        area[0] = (byte)bytes.Length;
        bytes.CopyTo(area[1..]);
    }

    /// <summary>Writes STRING[n]. The rest is filled with 0.</summary>
    public static void SetPascalString(Span<byte> b, int offset, int maxLength, string value)
    {
        if (value.Length > maxLength)
            throw new ArgumentException(L.F("Up to {0} characters.", maxLength), nameof(value));
        var area = b.Slice(offset, maxLength + 1);
        area.Clear();
        area[0] = (byte)value.Length;
        Encoding.Latin1.GetBytes(value, area[1..]);
    }

    /// <summary>TWIZLONG: 3 words, low word first, each word a base-10000 digit of 0–9999.</summary>
    public static long WizLong(ReadOnlySpan<byte> b, int offset) =>
        U16(b, offset + 4) * 100_000_000L + U16(b, offset + 2) * 10_000L + U16(b, offset);

    public static void SetWizLong(Span<byte> b, int offset, long value)
    {
        if (value is < 0 or > WizLongMax)
            throw new ArgumentOutOfRangeException(nameof(value));
        SetU16(b, offset, (int)(value % 10_000));
        SetU16(b, offset + 2, (int)(value / 10_000 % 10_000));
        SetU16(b, offset + 4, (int)(value / 100_000_000));
    }

    /// <summary>5-bit values such as PACKED ARRAY OF 0..31. Three are packed into a word and none crosses a word.</summary>
    public static int Packed5(ReadOnlySpan<byte> b, int offset, int index)
    {
        int word = U16(b, offset + index / 3 * 2);
        return (word >> (index % 3 * 5)) & 0x1F;
    }

    public static void SetPacked5(Span<byte> b, int offset, int index, int value)
    {
        if (value is < 0 or > 31)
            throw new ArgumentOutOfRangeException(nameof(value));
        int pos = offset + index / 3 * 2;
        int shift = index % 3 * 5;
        int word = U16(b, pos);
        word = (word & ~(0x1F << shift)) | (value << shift);
        SetU16(b, pos, word);
    }

    /// <summary>PACKED ARRAY OF BOOLEAN: element n is bit n%8 of byte n/8.</summary>
    public static bool Bit(ReadOnlySpan<byte> b, int offset, int index) => (b[offset + index / 8] & (1 << (index % 8))) != 0;

    public static void SetBit(Span<byte> b, int offset, int index, bool value)
    {
        ref byte target = ref b[offset + index / 8];
        if (value)
            target |= (byte)(1 << (index % 8));
        else
            target &= (byte)~(1 << (index % 8));
    }
}
