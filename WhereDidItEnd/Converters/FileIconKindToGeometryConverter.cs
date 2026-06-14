using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Converters;

public class FileIconKindToGeometryConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if(value is not FileIconKind kind) return GetGeometry("GenericFileIconGeometry");

        string resourceKey = kind switch
                             {
                                 FileIconKind.Volume      => "VolumeIconGeometry",
                                 FileIconKind.Folder      => "FolderIconGeometry",
                                 FileIconKind.Image       => "ImageIconGeometry",
                                 FileIconKind.Video       => "VideoIconGeometry",
                                 FileIconKind.Audio       => "AudioIconGeometry",
                                 FileIconKind.Document    => "DocumentIconGeometry",
                                 FileIconKind.Pdf         => "PdfIconGeometry",
                                 FileIconKind.Spreadsheet => "SpreadsheetIconGeometry",
                                 FileIconKind.Archive     => "ArchiveIconGeometry",
                                 FileIconKind.Code        => "CodeIconGeometry",
                                 FileIconKind.Text        => "TextIconGeometry",
                                 FileIconKind.Executable  => "ExecutableIconGeometry",
                                 _                        => "GenericFileIconGeometry"
                             };

        return GetGeometry(resourceKey);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotImplementedException();

    private static Geometry? GetGeometry(string resourceKey)
    {
        if(Application.Current?.Resources.TryGetResource(resourceKey, null, out object? resource) == true &&
           resource is Geometry geometry)
            return geometry;

        return null;
    }
}