using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests.Plugins.Ole;

[Collection("DatabaseSequential")]
public sealed class LegacyWordScanIntegrationTests
{
    private const string CorpusRoot = "/run/media/claunia/1159-9095/sembiance.com/fileFormatSamples/document";

    [Fact]
    public async Task RunScanAsync_OleWordSample_StoresSearchText()
    {
        string sourcePath = Path.Combine(CorpusRoot, "wordDoc", "example.doc");

        if(!File.Exists(sourcePath))
            return;

        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root   = Path.Combine(Path.GetTempPath(), $"wde-word-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            File.Copy(sourcePath, Path.Combine(root, "example.doc"));

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "Word Docs",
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
            Assert.False(string.IsNullOrWhiteSpace(file.SearchText!.Text));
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
