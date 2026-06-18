using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using WhereDidItEnd.Models;
using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using WhereDidItEnd.ViewModels;
using WhereDidItEnd.Views;

namespace WhereDidItEnd;

public class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        AppSettings settings = SettingsService.Instance.Load();
        ThemeService.Instance.Apply(settings.ThemeMode);

        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel()
            };

            desktop.MainWindow = mainWindow;
            mainWindow.Show();

            _ = ProvisionFfmpegAsync(mainWindow);

            desktop.Exit += (_, _) =>
            {
                DatabaseService.Instance.Close();
                MagicDatabaseService.Instance.Dispose();
            };

            // Fire-and-forget background update check
            _ = MagicDatabaseService.Instance.StartBackgroundUpdateCheckAsync(CancellationToken.None);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task ProvisionFfmpegAsync(Window owner)
    {
        FfmpegBinaryService service = FfmpegBinaryService.Instance;
        service.Configure();

        if(service.HasRequiredBinaries) return;

        var dialog = new FfmpegDownloadDialog();
        Task dialogTask = dialog.ShowDialog(owner);

        bool installed = await service.EnsureInstalledAsync(CancellationToken.None);

        dialog.AllowClose = true;
        dialog.Close();

        await dialogTask;

        if(!installed)
            await DialogService.ShowErrorAsync("FFmpeg Download Failed",
                                               "WhereDidItEnd could not download FFmpeg. The import process will not detect audio/video files until FFmpeg is downloaded successfully.");
    }
}
