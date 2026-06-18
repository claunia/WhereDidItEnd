using OpenMcdf;

namespace WhereDidItEnd.Plugins.Ole;

internal static class LegacyWordFormatDetector
{
    private static readonly byte[] OleSignature =
    {
        0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1
    };

    public static LegacyWordFormat Detect(string filePath, ReadOnlySpan<byte> header)
    {
        if(header.Length >= OleSignature.Length && header[..OleSignature.Length].SequenceEqual(OleSignature))
            return DetectCompoundFile(filePath);

        if(IsDosWord(filePath, header))
            return LegacyWordFormat.DosWord;

        if(IsMacWord(header))
            return LegacyWordFormat.MacWord;

        return LegacyWordFormat.Unknown;
    }

    private static LegacyWordFormat DetectCompoundFile(string filePath)
    {
        try
        {
            using RootStorage root = RootStorage.OpenRead(filePath);
            using CfbStream wordDocument = root.OpenStream("WordDocument");
            return wordDocument.Length > 0 ? LegacyWordFormat.OleWord : LegacyWordFormat.GenericOle;
        }
        catch
        {
            return LegacyWordFormat.GenericOle;
        }
    }

    private static bool IsDosWord(string filePath, ReadOnlySpan<byte> header)
    {
        if(header.Length < 8 ||
           header[0] != 0x31 ||
           header[1] != 0xBE ||
           header[5] != 0xAB)
            return false;

        string extension = Path.GetExtension(filePath);

        if(extension.Equals(".wri", StringComparison.OrdinalIgnoreCase))
            return false;

        if(extension.Equals(".doc", StringComparison.OrdinalIgnoreCase) ||
           extension.Equals(".msw", StringComparison.OrdinalIgnoreCase))
            return true;

        string headerText = BinaryTextScanner.ExtractAsciiText(header, minimumRunLength: 4);
        return headerText.Contains(".STY", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsMacWord(ReadOnlySpan<byte> header)
    {
        if(header.Length < 4)
            return false;

        return header[0] == 0xFE && header[1] is 0x34 or 0x37;
    }
}
