namespace WhereDidItEnd.Plugins.Ole;

internal static class DosWordParser
{
    public static LegacyWordParseResult Parse(byte[] data)
    {
        (string text, bool wasTruncated) = BinaryTextScanner.ExtractNormalizedText(data);

        string headerText = BinaryTextScanner.ExtractAsciiText(data.AsSpan(0, Math.Min(data.Length, 64)));
        string application = headerText.Contains(".STY", StringComparison.OrdinalIgnoreCase)
                                 ? "Microsoft Word for DOS"
                                 : "Microsoft Word";

        return new LegacyWordParseResult
        {
            Identified         = true,
            SupportsSearchText = true,
            Format             = LegacyWordFormat.DosWord,
            Text               = text,
            WasTruncated       = wasTruncated,
            Metadata           = new LegacyWordMetadata
            {
                ApplicationName = application
            },
            Type     = "Word Document",
            MimeType = "application/msword"
        };
    }
}
