using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

[Collection("DatabaseSequential")]
public sealed class ScanServiceTests
{
    [Fact]
    public async Task RunScanAsync_WithSearchTextStorageDisabled_MarksFileAsSkipped()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(root, "notes.txt");
            await File.WriteAllTextAsync(filePath, "disabled content");

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "Docs",
                                                                        null,
                                                                        VolumeType.HardDrive,
                                                                        null,
                                                                        null,
                                                                        false,
                                                                        new Progress<ScanProgress>(),
                                                                        CancellationToken.None);

            Assert.True(result.Success);

            DbFile file = await DatabaseService.Instance.Context.Files.Include(f => f.SearchText).SingleAsync();
            Assert.Equal(SearchTextState.SkippedBySetting, file.SearchTextState);
            Assert.Null(file.SearchText);
        }
        finally
        {
            DatabaseService.Instance.Close();
            if(File.Exists(dbPath)) File.Delete(dbPath);
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task RunScanAsync_WithSearchTextStorageEnabled_StoresExtractedText()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(root, "notes.txt");
            await File.WriteAllTextAsync(filePath, "search text should be stored");

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult result = await ScanService.Instance.RunScanAsync(root,
                                                                        null,
                                                                        "Docs",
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
            Assert.Equal("search text should be stored", file.SearchText!.Text);
        }
        finally
        {
            DatabaseService.Instance.Close();
            if(File.Exists(dbPath)) File.Delete(dbPath);
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task RunScanAsync_ReimportWithStorageEnabled_BackfillsExistingHash()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");
        string root = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(root, "notes.txt");
            await File.WriteAllTextAsync(filePath, "backfill text content");

            await DatabaseService.Instance.CreateNewAsync(dbPath);

            ScanResult firstImport = await ScanService.Instance.RunScanAsync(root,
                                                                             null,
                                                                             "Docs",
                                                                             null,
                                                                             VolumeType.HardDrive,
                                                                             null,
                                                                             null,
                                                                             false,
                                                                             new Progress<ScanProgress>(),
                                                                             CancellationToken.None);

            Assert.True(firstImport.Success);

            int volumeId = await DatabaseService.Instance.Context.Volumes.Select(v => v.Id).SingleAsync();

            ScanResult secondImport = await ScanService.Instance.RunScanAsync(root,
                                                                              volumeId,
                                                                              "Docs",
                                                                              null,
                                                                              VolumeType.HardDrive,
                                                                              null,
                                                                              null,
                                                                              true,
                                                                              new Progress<ScanProgress>(),
                                                                              CancellationToken.None);

            Assert.True(secondImport.Success);

            DbFile file = await DatabaseService.Instance.Context.Files.Include(f => f.SearchText).SingleAsync();
            Assert.Equal(SearchTextState.Stored, file.SearchTextState);
            Assert.NotNull(file.SearchText);
            Assert.Equal("backfill text content", file.SearchText!.Text);
        }
        finally
        {
            DatabaseService.Instance.Close();
            if(File.Exists(dbPath)) File.Delete(dbPath);
            DeleteTempFolder(root);
        }
    }

    private static string CreateTempFolder()
    {
        string root = Path.Combine(Path.GetTempPath(), $"wde-scan-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static void DeleteTempFolder(string root)
    {
        if(Directory.Exists(root)) Directory.Delete(root, true);
    }
}
