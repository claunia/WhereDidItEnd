using CommunityToolkit.Mvvm.ComponentModel;

namespace WhereDidItEnd.Models;

public partial class SearchResultItem : ObservableObject
{
    [ObservableProperty]
    private string fileType = string.Empty;

    [ObservableProperty]
    private string fullPath = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string sizeDisplay = string.Empty;

    [ObservableProperty]
    private string volumeName = string.Empty;

    public long FileNodeId { get; init; }

    public int VolumeId { get; init; }

    public IReadOnlyList<string> MatchBadges { get; init; } = [];
}
