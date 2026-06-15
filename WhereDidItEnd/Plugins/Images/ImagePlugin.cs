using ImageMagick;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Plugins.Images;

namespace WhereDidItEnd.Plugins;

public sealed class ImagePlugin : IPlugin
{
    public string Name => "Image Plugin";

    public Guid UniqueId => new("650e8400-e29b-41d4-a716-446655440001");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        MagickImage? image = null;

        try
        {
            image = await Task.Run(() =>
                                   {
                                       try
                                       {
                                           var img = new MagickImage();
                                           img.Read(filePath);

                                           return img;
                                       }
                                       catch
                                       {
                                           return null;
                                       }
                                   },
                                   cancellationToken);

            if(image == null) return null;

            IExifProfile? exifProfile = image.GetExifProfile();
            if(exifProfile != null) image.AutoOrient();

            string  information = BuildInformation(image);
            string? mimeType    = MagickFormatInfo.Create(image.Format)?.MimeType;
            var     type        = image.Format.ToString();
            EXIF?   exif        = ExifMapper.BuildExif(exifProfile);

            byte[] thumbnail = ToPng(image, 1024);
            byte[] icon      = ToPng(image, 256);

            return new PluginAnalysisResult(true, thumbnail, icon, information, type, mimeType, exif);
        }
        catch
        {
            return null;
        }
        finally
        {
            image?.Dispose();
        }
    }

    private static string BuildInformation(IMagickImage<byte> image)
    {
        var parts = new List<string>();

        parts.Add($"{image.Width}x{image.Height}");
        parts.Add(image.Format.ToString());

        if(image.Depth > 0) parts.Add($"{image.Depth}-bit");

        if(image.ColorType != ColorType.Undefined) parts.Add(image.ColorType.ToString());

        if(image.Density != null && (image.Density.X > 0 || image.Density.Y > 0))
            parts.Add($"{image.Density.X}x{image.Density.Y} {image.Density.Units}");

        return string.Join(", ", parts);
    }

    private static byte[] ToPng(IMagickImage<byte> source, uint maxDimension)
    {
        using IMagickImage<byte> clone = source.Clone();

        if(clone.Width > maxDimension || clone.Height > maxDimension)
            clone.Resize(new MagickGeometry(maxDimension, maxDimension));

        clone.Format = MagickFormat.Png;

        return clone.ToByteArray();
    }
}