using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Helpers;

public static class FilePropertyBuilder
{
    public static List<FilePropertyRow> Build(FileNode fn)
    {
        var rows = new List<FilePropertyRow>();

        if(fn.File is null) return rows;

        rows.Add(new FilePropertyRow("Size", FormatHelpers.FormatBytes(fn.Size)));

        if(fn.Created.HasValue)
            rows.Add(new FilePropertyRow("Created", FormatDate(fn.Created.Value)));

        if(fn.LastModified.HasValue)
            rows.Add(new FilePropertyRow("Modified", FormatDate(fn.LastModified.Value)));

        if(fn.LastAccessed.HasValue)
            rows.Add(new FilePropertyRow("Last Accessed", FormatDate(fn.LastAccessed.Value)));

        if(fn.LastChanged.HasValue)
            rows.Add(new FilePropertyRow("Last Changed", FormatDate(fn.LastChanged.Value)));

        if(fn.BackedUp.HasValue)
            rows.Add(new FilePropertyRow("Backed Up", FormatDate(fn.BackedUp.Value)));

        rows.Add(new FilePropertyRow("Added to Archive", FormatDate(fn.DateAdded)));

        if(fn.Uid.HasValue) rows.Add(new FilePropertyRow("Owner (UID)", fn.Uid.Value.ToString()));

        if(fn.Gid.HasValue) rows.Add(new FilePropertyRow("Group (GID)", fn.Gid.Value.ToString()));

        if(fn.Mode != UnixFileMode.None)
            rows.Add(new FilePropertyRow("Permissions", fn.Mode.ToString()));

        if(fn.Attributes != 0 && fn.Attributes != FileAttributes.Normal)
            rows.Add(new FilePropertyRow("Attributes", fn.Attributes.ToString()));

        if(fn.DeviceMajor.HasValue)
            rows.Add(new FilePropertyRow("Device Major", fn.DeviceMajor.Value.ToString()));

        if(fn.DeviceMinor.HasValue)
            rows.Add(new FilePropertyRow("Device Minor", fn.DeviceMinor.Value.ToString()));

        if(fn.UnixAttributes != 0)
            rows.Add(new FilePropertyRow("Unix Attributes", fn.UnixAttributes.ToString()));

        rows.Add(new FilePropertyRow("Comments", fn.Comments ?? string.Empty));

        if(!string.IsNullOrEmpty(fn.File.Type))
            rows.Add(new FilePropertyRow("Type", fn.File.Type));

        if(!string.IsNullOrEmpty(fn.File.MimeType))
            rows.Add(new FilePropertyRow("MIME Type", fn.File.MimeType));

        rows.Add(new FilePropertyRow("First Seen", FormatDate(fn.File.FirstSeenAt)));

        rows.Add(new FilePropertyRow("Hash (XXH128)", Convert.ToHexString(fn.File.Hash)));

        if(!string.IsNullOrEmpty(fn.File.VirusName))
            rows.Add(new FilePropertyRow("Virus", fn.File.VirusName));

        if(fn.File.EXIF is not null) AddExifRows(rows, fn.File.EXIF);

        if(fn.FileNodeTags.Count > 0)
        {
            var tagNames = fn.FileNodeTags.Select(fnt => fnt.Tag.Name).OrderBy(n => n).ToList();
            rows.Add(new FilePropertyRow("Tags", string.Join(", ", tagNames)));
        }

        return rows;
    }

    private static void AddExifRows(List<FilePropertyRow> rows, EXIF exif)
    {
        var properties = typeof(EXIF).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach(var prop in properties)
        {
            var value = prop.GetValue(exif);

            if(value is null) continue;

            if(value is string s && string.IsNullOrEmpty(s)) continue;

            var displayNameAttr = prop.GetCustomAttribute<DisplayNameAttribute>();
            var label           = displayNameAttr?.DisplayName ?? prop.Name;

            var formattedValue = FormatExifValue(value);
            rows.Add(new FilePropertyRow(label, formattedValue));
        }
    }

    private static string FormatExifValue(object value)
    {
        return value switch
        {
            DateTime dt => FormatDate(dt),
            Enum e      => FormatEnumValue(e),
            _           => value.ToString() ?? string.Empty
        };
    }

    private static string FormatEnumValue(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());

        var displayAttr = field?.GetCustomAttribute<DisplayAttribute>();

        return displayAttr?.GetName() ?? value.ToString();
    }

    private static string FormatDate(DateTime dt) => dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}
