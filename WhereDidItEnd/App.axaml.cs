using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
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
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel()
            };

            desktop.Exit += (_, _) => DatabaseService.Instance.Close();
        }

        base.OnFrameworkInitializationCompleted();
    }
}