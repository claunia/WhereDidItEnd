using WhereDidItEnd.Plugins.Ole;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Ole;

public sealed class LegacyWordFormatDetectorTests
{
    [Fact]
    public void Detect_DosWordSignature_WithDocExtension_ReturnsDosWord()
    {
        byte[] header =
        {
            0x31, 0xBE, 0x00, 0x00, 0x00, 0xAB, 0x00, 0x00
        };

        LegacyWordFormat format = LegacyWordFormatDetector.Detect("sample.doc", header);

        Assert.Equal(LegacyWordFormat.DosWord, format);
    }

    [Fact]
    public void Detect_DosWordSignature_WithWriExtension_IsRejected()
    {
        byte[] header =
        {
            0x31, 0xBE, 0x00, 0x00, 0x00, 0xAB, 0x00, 0x00
        };

        LegacyWordFormat format = LegacyWordFormatDetector.Detect("sample.wri", header);

        Assert.Equal(LegacyWordFormat.Unknown, format);
    }

    [Fact]
    public void Detect_MacWordSignature_ReturnsMacWord()
    {
        byte[] header =
        {
            0xFE, 0x37, 0x00, 0x23, 0x00, 0x00, 0x00, 0x00
        };

        LegacyWordFormat format = LegacyWordFormatDetector.Detect("sample", header);

        Assert.Equal(LegacyWordFormat.MacWord, format);
    }

    [Fact]
    public void ExtractNormalizedText_StripsBinaryNoise()
    {
        byte[] data = "Hello\x00world\r\n\x01Second line"u8.ToArray();

        (string text, bool _) = BinaryTextScanner.ExtractNormalizedText(data);

        Assert.Contains("Hello", text);
        Assert.Contains("world", text);
        Assert.Contains("Second line", text);
    }
}
