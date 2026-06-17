using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Helpers;

public static class VolumePropertyBuilder
{
    public static List<FilePropertyRow> Build(Volume volume)
    {
        var rows = new List<FilePropertyRow>
        {
            new("Volume ID", volume.Id.ToString()),
            new("Name", volume.Name),
            new("Type", volume.Type.ToString()),
            new("Serial Number", volume.SerialNumber ?? "—"),
            new("Location", string.IsNullOrWhiteSpace(volume.Location) ? "—" : volume.Location),
            new("Last Mount Point", volume.LastMountPoint),
            new("Last Scanned", volume.LastScanned.ToLocalTime().ToString("yyyy-MM-dd HH:mm")),
            new("File Count", volume.FileNodes.Count.ToString()),
            new("Total Size", FormatHelpers.FormatBytes(GetTotalSize(volume.FileNodes)))
        };

        return rows;
    }

    private static ulong GetTotalSize(IEnumerable<FileNode> fileNodes) =>
        fileNodes.Aggregate(0UL, (current, fileNode) => current + fileNode.Size);
}
