using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;
using Xunit;

namespace WhereDidItEnd.Tests;

public sealed class FileIconHelperTests
{
    [Theory]
    [InlineData("application/vnd.oasis.opendocument.text", FileIconKind.Document)]
    [InlineData("application/vnd.oasis.opendocument.spreadsheet", FileIconKind.Spreadsheet)]
    [InlineData("application/vnd.oasis.opendocument.presentation", FileIconKind.Document)]
    public void GetIconKind_OdfMimeTypes_ReturnExpectedKinds(string mimeType, FileIconKind expected)
    {
        FileIconKind actual = FileIconHelper.GetIconKind("sample.bin", false, mimeType);

        Assert.Equal(expected, actual);
    }
}
