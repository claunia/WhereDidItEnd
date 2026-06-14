namespace WhereDidItEnd.Models;

public sealed record ScanResult
{
    public bool    Success      { get; init; }
    public bool    Cancelled    { get; init; }
    public string? ErrorMessage { get; init; }
    public int     VolumeId     { get; init; }
    public long    FilesScanned { get; init; }
    public ulong   TotalBytes   { get; init; }
}