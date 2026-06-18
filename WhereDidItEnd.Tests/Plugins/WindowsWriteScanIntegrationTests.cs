using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests.Plugins;

[Collection("DatabaseSequential")]
public sealed class WindowsWriteScanIntegrationTests
{
    private const string CorpusRoot = "/run/media/claunia/1159-9095/sembiance.com/fileFormatSamples/document";

    [Fact]
    public async Task RunScanAsync_WindowsWriteSample_StoresSearchText()
    {
        string sourcePath = Path.Combine(CorpusRoot, "wri", "ATLUS.WRI");

        if(!File.Exists(sourcePath))
            return;

        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root   = Path.Combine(Path.GetTempPath(), $"wde-write-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            File.Copy(sourcePath, Path.Combine(root, "ATLUS.WRI"));

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "Write Docs",
                                                                        null,
                                                                        VolumeType.HardDrive,
                                                                        null,
                                                                        null,
                                                                        true,
                                                                        new Progress<ScanProgress>(),
                                                                        CancellationToken.None);

            Assert.True(result.Success);

            DbFile file = await DatabaseService.Instance.Context.Files.Include(f => f.SearchText).SingleAsync();
            Assert.Equal(SearchTextState.Stored, file.SearchTextState);
            Assert.NotNull(file.SearchText);
            Assert.Contains("Atlus", file.SearchText!.Text);
            Assert.Contains("User's Manual", file.SearchText.Text);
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
