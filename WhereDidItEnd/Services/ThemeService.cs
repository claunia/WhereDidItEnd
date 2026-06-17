using Avalonia;
using Avalonia.Styling;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Services;

public class ThemeService
{
    private static ThemeService? _instance;

    private ThemeMode _currentThemeMode = ThemeMode.System;

    public static ThemeService Instance => _instance ??= new ThemeService();

    public ThemeMode CurrentThemeMode
    {
        get => _currentThemeMode;
        set
        {
            _currentThemeMode = value;
            Apply(value);
        }
    }

    public void Apply(ThemeMode themeMode)
    {
        _currentThemeMode = themeMode;

        if(Application.Current is not {} app) return;

        app.RequestedThemeVariant = themeMode switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark  => ThemeVariant.Dark,
            _               => ThemeVariant.Default
        };
    }
}
