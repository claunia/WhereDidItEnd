using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.ViewModels;

public partial class SettingsDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private ThemeModeOption? selectedThemeMode;

    [ObservableProperty]
    private bool storeDocumentContentsByDefault;

    public SettingsDialogViewModel() : this(new AppSettings()) {}

    public SettingsDialogViewModel(AppSettings settings)
    {
        ThemeModes =
        [
            new ThemeModeOption { Value = ThemeMode.System, DisplayName = "Detect light/dark" },
            new ThemeModeOption { Value = ThemeMode.Light, DisplayName = "Light" },
            new ThemeModeOption { Value = ThemeMode.Dark, DisplayName = "Dark" }
        ];

        SelectedThemeMode = ThemeModes.FirstOrDefault(option => option.Value == settings.ThemeMode) ?? ThemeModes[0];
        StoreDocumentContentsByDefault = settings.StoreDocumentContentsByDefault;
    }

    public ObservableCollection<ThemeModeOption> ThemeModes { get; }

    public ThemeMode ThemeMode => SelectedThemeMode?.Value ?? ThemeMode.System;

    public string StoreDocumentContentsWarning =>
        "Store document contents in the database for searching. This makes imports significantly slower and the database files much bigger.";

    public Action<bool>? RequestClose { get; set; }

    [RelayCommand]
    public void Ok()
    {
        RequestClose?.Invoke(true);
    }

    [RelayCommand]
    public void Cancel()
    {
        RequestClose?.Invoke(false);
    }
}
