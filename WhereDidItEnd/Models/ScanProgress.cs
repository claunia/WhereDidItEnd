namespace WhereDidItEnd.Models;

public sealed record ScanProgress
{
    public bool  IsDiscoveryComplete { get; init; }
    public long  FilesDiscovered     { get; init; }
    public ulong BytesDiscovered     { get; init; }

    public long  FilesProcessed { get; init; }
    public long  TotalFiles     { get; init; }
    public ulong TotalBytes     { get; init; }

    public string? CurrentFileName      { get; init; }
    public ulong   CurrentFileBytesDone { get; init; }
    public ulong   CurrentFileSize      { get; init; }

    public ulong AggregateBytesDone { get; init; }

    public ScanMode Mode { get; init; }
}