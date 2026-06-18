using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests.Plugins.OfficeOpenXml;

[Collection("DatabaseSequential")]
public sealed class OfficeOpenXmlScanIntegrationTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/document/ooxml";

    [Fact]
    public async Task RunScanAsync_OoxmlSamples_StoresDocxTextAndMarksOtherFormatsUnsupported()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root   = Path.Combine(Path.GetTempPath(), $"wde-ooxml-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            File.Copy(Path.Combine(TestFilesRoot, "example.docx"), Path.Combine(root, "example.docx"));
            File.Copy(Path.Combine(TestFilesRoot, "example.xlsx"), Path.Combine(root, "example.xlsx"));
            File.Copy(Path.Combine(TestFilesRoot, "example.pptx"), Path.Combine(root, "example.pptx"));

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "OOXML Docs",
                                                                        null,
                                                                        VolumeType.HardDrive,
                                                                        null,
                                                                        null,
                                                                        true,
                                                                        new Progress<ScanProgress>(),
                                                                        CancellationToken.None);

            Assert.True(result.Success);

            List<DbFile> files = await DatabaseService.Instance.Context.Files
                                                   .Include(file => file.SearchText)
                                                   .OrderBy(file => file.MimeType)
                                                   .ToListAsync();

            Assert.Equal(3, files.Count);

            DbFile docx = files.Single(file => file.SearchTextState == SearchTextState.Stored);
            List<DbFile> unsupported = files.Where(file => file.SearchTextState == SearchTextState.NotSupported).ToList();

            Assert.Equal(SearchTextState.Stored, docx.SearchTextState);
            Assert.NotNull(docx.SearchText);
            Assert.Contains("DOCX test file", docx.SearchText!.Text);
            Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", docx.MimeType);
            Assert.Equal("Word Document (OOXML)", docx.Type);

            Assert.Equal(2, unsupported.Count);
            Assert.All(unsupported, file => Assert.Null(file.SearchText));
            Assert.Contains(unsupported, file =>
                file.MimeType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            Assert.Contains(unsupported, file =>
                file.MimeType == "application/vnd.openxmlformats-officedocument.presentationml.presentation");
        }
        finally
        {
            DatabaseService.Instance.Close();

            if(File.Exists(dbPath))
                File.Delete(dbPath);

            if(Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }
}
