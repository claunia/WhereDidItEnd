using CommunityToolkit.Mvvm.ComponentModel;
using WhereDidItEnd.Helpers;

namespace WhereDidItEnd.Models;

public partial class FileItem : ObservableObject
{
    [ObservableProperty]
    private string fileType = string.Empty;

    [ObservableProperty]
    private byte[]? iconBytes;

    [ObservableProperty]
    private FileIconKind iconKind = FileIconKind.Generic;

    [ObservableProperty]
    private string information = string.Empty;

    [ObservableProperty]
    private bool isDirectory;

    [ObservableProperty]
    private string mimeType = string.Empty;

    [ObservableProperty]
    private DateTime? modified;
    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string path = string.Empty;

    [ObservableProperty]
    private ulong size;

    [ObservableProperty]
    private byte[]? thumbnailBytes;

    public IReadOnlyList<FilePropertyRow> Properties { get; init; } = [];

    internal VolumeTreeNode? FolderNode { get; set; }

    public string SizeDisplay => FormatHelpers.FormatBytes(Size);

    public string ModifiedDisplay => Modified is {} m ? m.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "—";

    public string TypeDisplay => IsDirectory
                                     ? "Folder"
                                     : !string.IsNullOrEmpty(FileType)
                                         ? FileType
                                         : System.IO.Path.GetExtension(Name).TrimStart('.').ToUpperInvariant() switch
                                           {
                                               ""    => "File",
                                               var e => $"{e} File"
                                           };

    partial void OnSizeChanged(ulong value) => OnPropertyChanged(nameof(SizeDisplay));

    partial void OnModifiedChanged(DateTime? value) => OnPropertyChanged(nameof(ModifiedDisplay));

    partial void OnFileTypeChanged(string value) => OnPropertyChanged(nameof(TypeDisplay));
}