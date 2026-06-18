namespace WhereDidItEnd.Plugins.Ole;

internal static class LegacyWordParserService
{
    public static LegacyWordParseResult? Parse(string filePath, bool includeText)
    {
        using FileStream stream = File.OpenRead(filePath);
        byte[] header = new byte[Math.Min(512, (int)Math.Min(stream.Length, 512))];
        _ = stream.Read(header, 0, header.Length);

        LegacyWordFormat format = LegacyWordFormatDetector.Detect(filePath, header);

        return format switch
        {
            LegacyWordFormat.OleWord or LegacyWordFormat.GenericOle => OleWordParser.Parse(filePath, includeText),
            LegacyWordFormat.DosWord => DosWordParser.Parse(File.ReadAllBytes(filePath)),
            LegacyWordFormat.MacWord => MacWordParser.Parse(File.ReadAllBytes(filePath)),
            _                        => null
        };
    }
}
