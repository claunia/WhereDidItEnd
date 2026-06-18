using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests.Plugins.Pdf;

[Collection("DatabaseSequential")]
public sealed class PdfScanIntegrationTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/document/pdf";

    [Fact]
    public async Task RunScanAsync_PdfSamples_StoreTextMarkEmptyTextAndRejectEncrypted()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root   = Path.Combine(Path.GetTempPath(), $"wde-pdf-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            File.Copy(Path.Combine(TestFilesRoot, "test.pdf"), Path.Combine(root, "test.pdf"));
            File.Copy(Path.Combine(TestFilesRoot, "Gründerwerkstatt.pdf"), Path.Combine(root, "Gründerwerkstatt.pdf"));
            File.Copy(Path.Combine(TestFilesRoot, "img.pdf"), Path.Combine(root, "img.pdf"));
            File.Copy(Path.Combine(TestFilesRoot, "main.pdf"), Path.Combine(root, "main.pdf"));

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "PDF Docs",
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
                                                   .ToListAsync();

            Assert.Equal(4, files.Count);

            DbFile textPdf = files.Single(file => file.SearchText?.Text.Contains("VPIC ver 5.1d REFERENCE CARD") == true);
            DbFile unicodePdf = files.Single(file => file.SearchText?.Text.Contains("GründerWerkstatt") == true);
            DbFile emptyPdf = files.Single(file => file.SearchTextState == SearchTextState.Stored &&
                                                   file.SearchText is not null &&
                                                   file.SearchText.Text == string.Empty);
            DbFile encryptedPdf = files.Single(file => file.SearchTextState == SearchTextState.NotSupported);

            Assert.Equal(SearchTextState.Stored, textPdf.SearchTextState);
            Assert.NotNull(textPdf.SearchText);
            Assert.Contains("VPIC ver 5.1d REFERENCE CARD", textPdf.SearchText!.Text);
            Assert.Equal("application/pdf", textPdf.MimeType);
            Assert.Equal("PDF document", textPdf.Type);

            Assert.Equal(SearchTextState.Stored, unicodePdf.SearchTextState);
            Assert.NotNull(unicodePdf.SearchText);
            Assert.Contains("GründerWerkstatt", unicodePdf.SearchText!.Text);
            Assert.Equal("application/pdf", unicodePdf.MimeType);
            Assert.Equal("PDF document", unicodePdf.Type);

            Assert.Equal(SearchTextState.Stored, emptyPdf.SearchTextState);
            Assert.NotNull(emptyPdf.SearchText);
            Assert.Equal(string.Empty, emptyPdf.SearchText!.Text);
            Assert.Equal("application/pdf", emptyPdf.MimeType);
            Assert.Equal("PDF document", emptyPdf.Type);

            Assert.Equal(SearchTextState.NotSupported, encryptedPdf.SearchTextState);
            Assert.Null(encryptedPdf.SearchText);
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
