using System.Text;

namespace WhereDidItEnd.Plugins.Ole;

internal static class BinaryTextScanner
{
    private const int DefaultMaxTextLength = 256_000;

    public static (string Text, bool WasTruncated) ExtractNormalizedText(byte[] data,
                                                                         int minimumRunLength = 4,
                                                                         int maxTextLength = DefaultMaxTextLength)
    {
        var builder     = new StringBuilder();
        var currentRun  = new StringBuilder();
        var truncated   = false;
        var lastWasLine = false;

        for(int i = 0; i < data.Length; i++)
        {
            byte value = data[i];

            if(IsPrintable(value))
            {
                currentRun.Append((char)value);
                continue;
            }

            FlushRun();

            if(value is (byte)'\r' or (byte)'\n')
            {
                if(builder.Length > 0 && !lastWasLine)
                {
                    builder.AppendLine();
                    lastWasLine = true;
                }
            }
        }

        FlushRun();

        string text = NormalizeWhitespace(builder.ToString());

        if(text.Length > maxTextLength)
        {
            text      = text[..maxTextLength];
            truncated = true;
        }

        return (text, truncated);

        void FlushRun()
        {
            if(currentRun.Length >= minimumRunLength)
            {
                if(builder.Length > 0 && !lastWasLine)
                    builder.AppendLine();

                builder.Append(currentRun.ToString().Trim());
                lastWasLine = false;
            }

            currentRun.Clear();
        }
    }

    public static string ExtractAsciiText(ReadOnlySpan<byte> data, int minimumRunLength = 4)
    {
        var builder = new StringBuilder();
        var run     = new StringBuilder();

        foreach(byte value in data)
        {
            if(IsPrintable(value))
            {
                run.Append((char)value);
                continue;
            }

            if(run.Length >= minimumRunLength)
                builder.Append(run);

            run.Clear();
        }

        if(run.Length >= minimumRunLength)
            builder.Append(run);

        return builder.ToString();
    }

    private static string NormalizeWhitespace(string text)
    {
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal)
                                .Replace('\r', '\n');

        string[] lines = normalized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return string.Join(Environment.NewLine, lines);
    }

    private static bool IsPrintable(byte value) =>
        value == (byte)'\t' || value == (byte)'\n' || value == (byte)'\r' || value is >= 0x20 and <= 0x7E;
}
