using System.Text;

namespace SmartformQR.Modern;

internal static class Base64Codec
{
    public const int MaxInput = 8 * 1024 * 1024;
    public static byte[] Decode(string input)
    {
        if (input.Length > MaxInput) throw new FormatException("Input exceeds 8 Mi characters.");
        var compact = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (char.IsWhiteSpace(c)) continue;
            compact.Append(c switch { '-' => '+', '_' => '/', _ => c });
        }
        string s = compact.ToString();
        if (s.Length == 0) throw new FormatException("Empty input.");
        // Do not repair existing (possibly incorrect) padding.
        if (!s.Contains('='))
        {
            int remainder = s.Length % 4;
            if (remainder == 1) throw new FormatException("Invalid Base64 length.");
            if (remainder != 0) s += new string('=', 4 - remainder);
        }
        return Convert.FromBase64String(s);
    }

    public static string DecodeText(byte[] bytes, Encoding encoding)
    {
        string text = encoding.GetString(bytes);
        if (text.Any(c => char.IsControl(c) && c != '\r' && c != '\n' && c != '\t'))
            throw new DecoderFallbackException("Binary or non-printable data.");
        return text;
    }

    public static Encoding GetEncoding(int index)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return index switch
        {
            1 => new UnicodeEncoding(false, false, true),
            2 => new UnicodeEncoding(true, false, true),
            3 => Encoding.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
            4 => Encoding.GetEncoding(28591, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback),
            _ => new UTF8Encoding(false, true)
        };
    }
}
