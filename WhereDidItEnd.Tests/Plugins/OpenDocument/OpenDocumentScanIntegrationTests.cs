using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests.Plugins.OpenDocument;

[Collection("DatabaseSequential")]
public sealed class OpenDocumentScanIntegrationTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/document/openDocument";

    [Fact]
    public async Task RunScanAsync_OpenDocumentSamples_StoresOdtTextAndPreviewThumbnails()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root   = Path.Combine(Path.GetTempPath(), $"wde-opendocument-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            File.Copy(Path.Combine(TestFilesRoot, "LibreOfficeWriter_odt_1.3.odt"),
                      Path.Combine(root, "LibreOfficeWriter_odt_1.3.odt"));
            File.Copy(Path.Combine(TestFilesRoot, "LibreOfficeCalc_ods_1.3.ods"),
                      Path.Combine(root, "LibreOfficeCalc_ods_1.3.ods"));
            File.Copy(Path.Combine(TestFilesRoot, "LibreOfficeImpress_odp_1.3.odp"),
                      Path.Combine(root, "LibreOfficeImpress_odp_1.3.odp"));

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "OpenDocument Docs",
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
            Assert.All(files, file => Assert.NotNull(file.Thumbnail));

            DbFile odt = files.Single(file => file.MimeType == "application/vnd.oasis.opendocument.text");
            List<DbFile> unsupported = files.Where(file => file.SearchTextState == SearchTextState.NotSupported).ToList();

            Assert.Equal(SearchTextState.Stored, odt.SearchTextState);
            Assert.Equal("OpenDocument Text document", odt.Type);
            Assert.NotNull(odt.SearchText);
            Assert.Contains("This is an example document", odt.SearchText!.Text);

            Assert.Equal(2, unsupported.Count);
            Assert.All(unsupported, file => Assert.Null(file.SearchText));
            Assert.Contains(unsupported, file => file.MimeType == "application/vnd.oasis.opendocument.spreadsheet");
            Assert.Contains(unsupported, file => file.MimeType == "application/vnd.oasis.opendocument.presentation");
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
