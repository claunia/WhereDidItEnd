using CommunityToolkit.Mvvm.ComponentModel;
using Avalonia.Media;

namespace WhereDidItEnd.Models;

public partial class NotificationViewModel : ObservableObject
{
    [ObservableProperty]
    private string message = string.Empty;

    [ObservableProperty]
    private string type = "info";

    public IBrush AccentBrush { get; }

    public NotificationViewModel(string message, string type = "info")
    {
        Message = message;
        Type    = type;
        AccentBrush = type.ToLowerInvariant() switch
        {
            "success" => ResolveBrush("SuccessColor", "#10B981"),
            "warning" => ResolveBrush("WarningColor", "#F59E0B"),
            "error" => ResolveBrush("ErrorColor", "#EF4444"),
            _ => ResolveBrush("InfoColor", "#3B82F6")
        };
    }

    private static IBrush ResolveBrush(string key, string fallbackHex)
    {
        if(Avalonia.Application.Current?.TryGetResource(key, Avalonia.Styling.ThemeVariant.Default, out object? value) == true &&
           value is IBrush brush)
        {
            return brush;
        }

        return new SolidColorBrush(Color.Parse(fallbackHex));
    }
}
