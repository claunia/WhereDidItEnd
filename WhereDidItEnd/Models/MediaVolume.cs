using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WhereDidItEnd.Models;

public partial class MediaVolume : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<MediaVolume> children = new();
    [ObservableProperty]
    private string icon = "💾";
    [ObservableProperty]
    private string id = string.Empty;
    [ObservableProperty]
    private bool isExpanded;
    [ObservableProperty]
    private string name = string.Empty;
    [ObservableProperty]
    private string size = string.Empty;
}