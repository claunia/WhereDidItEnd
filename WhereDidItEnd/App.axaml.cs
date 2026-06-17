using Avalonia;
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
}
