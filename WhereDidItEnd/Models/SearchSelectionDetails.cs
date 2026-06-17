namespace WhereDidItEnd.Models;

public sealed class SearchSelectionDetails
{
    public IReadOnlyList<FilePropertyRow> VolumeProperties { get; init; } = [];

    public FileItem File { get; init; } = new();

    public string FileLocationDisplay { get; init; } = string.Empty;
}
