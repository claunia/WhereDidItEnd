using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WhereDidItEnd.Models;

public partial class VolumeTreeNode : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<VolumeTreeNode> children = new();

    [ObservableProperty]
    private ObservableCollection<FileItem> files = new();

    [ObservableProperty]
    private FileIconKind iconKind = FileIconKind.Folder;

    [ObservableProperty]
    private byte[]? iconBytes;

    [ObservableProperty]
    private string id = string.Empty;

    [ObservableProperty]
    private bool isExpanded;

    [ObservableProperty]
    private bool isFirst;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string size = string.Empty;

    public int VolumeId { get; init; }

    public string Path { get; init; } = string.Empty;

    public ulong SizeBytes { get; set; }

    public VolumeTreeNode? Parent { get; set; }

    public ICommand? PropertiesCommand { get; set; }

    public ICommand? RemoveCommand { get; set; }
}
