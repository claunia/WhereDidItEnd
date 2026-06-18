namespace WhereDidItEnd.Plugins.Ole;

internal static class MacWordParser
{
    public static LegacyWordParseResult Parse(byte[] data)
    {
        (string text, bool wasTruncated) = BinaryTextScanner.ExtractNormalizedText(data);

        string application = data.Length >= 2 && data[1] == 0x34
                                 ? "Microsoft Word for Macintosh 3.x"
                                 : "Microsoft Word for Macintosh";

        return new LegacyWordParseResult
        {
            Identified         = true,
            SupportsSearchText = true,
            Format             = LegacyWordFormat.MacWord,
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
