using Avalonia;
using Avalonia.Styling;

namespace WhereDidItEnd.Services;

public class ThemeService
{
    private static ThemeService? _instance;

    private       ThemeVariant _currentTheme = ThemeVariant.Light;
    public static ThemeService Instance => _instance ??= new ThemeService();

    public ThemeVariant CurrentTheme
    {
        get => _currentTheme;
        set
        {
            _currentTheme                              = value;
            Application.Current!.RequestedThemeVariant = value;
        }
    }

    public void ToggleTheme()
    {
        CurrentTheme = CurrentTheme == ThemeVariant.Light ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}