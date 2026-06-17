using DbFile = WhereDidItEnd.Database.Models.File;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;
using Xunit;
using WhereDidItEnd.Database;

namespace WhereDidItEnd.Tests;

public class VolumePropertyBuilderTests
{
    [Fact]
    public void Build_IncludesExpectedSummaryRows()
    {
        var volume = new Volume
        {
            Id            = 42,
            Name          = "Backup",
            Type          = VolumeType.SSD,
            SerialNumber  = "ABC123",
            LastMountPoint = "/mnt/backup",
            LastScanned   = new DateTime(2026, 6, 17, 12, 30, 0, DateTimeKind.Utc),
            Location      = "Rack 3",
            Description   = "Primary backup volume"
        };

        volume.FileNodes.Add(new FileNode
        {
            Size   = 1024,
            Volume = volume,
            File   = new DbFile { Hash = [], Type = string.Empty, MimeType = string.Empty }
        });
        volume.FileNodes.Add(new FileNode
        {
            Size   = 2048,
            Volume = volume,
            File   = new DbFile { Hash = [], Type = string.Empty, MimeType = string.Empty }
        });

        List<FilePropertyRow> rows = VolumePropertyBuilder.Build(volume);

        Assert.Contains(rows, row => row.Label == "Volume ID" && row.Value == "42");
        Assert.Contains(rows, row => row.Label == "Name" && row.Value == "Backup");
        Assert.Contains(rows, row => row.Label == "Type" && row.Value == VolumeType.SSD.ToString());
        Assert.Contains(rows, row => row.Label == "Serial Number" && row.Value == "ABC123");
        Assert.Contains(rows, row => row.Label == "Location" && row.Value == "Rack 3");
        Assert.Contains(rows, row => row.Label == "Last Mount Point" && row.Value == "/mnt/backup");
        Assert.Contains(rows, row => row.Label == "File Count" && row.Value == "2");
        Assert.Contains(rows, row => row.Label == "Total Size" && row.Value == FormatHelpers.FormatBytes(3072));
    }
}
