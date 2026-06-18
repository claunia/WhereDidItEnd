using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using Xunit;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public async Task LoadAsync_WhenFileIsMissing_UsesSystemTheme()
    {
        string root = CreateTempFolder();

        try
        {
            var service = new SettingsService(Path.Combine(root, "settings.json"));

            AppSettings settings = await service.LoadAsync();

            Assert.Equal(ThemeMode.System, settings.ThemeMode);
            Assert.False(settings.StoreDocumentContentsByDefault);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsSettings()
    {
        string root = CreateTempFolder();

        try
        {
            string path = Path.Combine(root, "settings.json");
            var service = new SettingsService(path);

            await service.SaveAsync(new AppSettings
            {
                ThemeMode                      = ThemeMode.Dark,
                StoreDocumentContentsByDefault = true
            });

            var reloaded = new SettingsService(path);
            AppSettings settings = await reloaded.LoadAsync();

            Assert.Equal(ThemeMode.Dark, settings.ThemeMode);
            Assert.True(settings.StoreDocumentContentsByDefault);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task LoadAsync_WhenFileIsInvalid_UsesSystemTheme()
    {
        string root = CreateTempFolder();

        try
        {
            string path = Path.Combine(root, "settings.json");
            await File.WriteAllTextAsync(path, "{ not json");

            var service = new SettingsService(path);

            AppSettings settings = await service.LoadAsync();

            Assert.Equal(ThemeMode.System, settings.ThemeMode);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task LoadAsync_WhenThemeModeIsUnknown_UsesSystemTheme()
    {
        string root = CreateTempFolder();

        try
        {
            string path = Path.Combine(root, "settings.json");
            await File.WriteAllTextAsync(path, "{\"ThemeMode\":999}");

            var service = new SettingsService(path);

            AppSettings settings = await service.LoadAsync();

            Assert.Equal(ThemeMode.System, settings.ThemeMode);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    private static string CreateTempFolder()
    {
        string root = Path.Combine(Path.GetTempPath(), $"wde-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);

        return root;
    }

    private static void DeleteTempFolder(string root)
    {
        if(Directory.Exists(root)) Directory.Delete(root, true);
    }
}
