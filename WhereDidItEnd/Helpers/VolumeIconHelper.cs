using System.Buffers.Binary;
using System.Text;
using ImageMagick;
using WhereDidItEnd.Plugins;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.Helpers;

public static class VolumeIconHelper
{
    private const string VolumeIconFileName = ".VolumeIcon.icns";
    private const string AutorunFileName    = "AUTORUN.INF";

    public static async Task<byte[]?> ResolveVolumeIconAsync(string rootPath, CancellationToken cancellationToken)
    {
        byte[]? icon = await TryExtractVolumeIconIcnsAsync(rootPath, cancellationToken);
        if(icon != null) return icon;

        return await TryExtractAutorunIconAsync(rootPath, cancellationToken);
    }

    private static async Task<byte[]?> TryExtractVolumeIconIcnsAsync(string rootPath, CancellationToken cancellationToken)
    {
        string? icnsPath = FindFileInRoot(rootPath, VolumeIconFileName);
        if(icnsPath == null) return null;

        try
        {
            byte[] data = await File.ReadAllBytesAsync(icnsPath, cancellationToken);
            return ExtractLargestIcnsImage(data);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]?> TryExtractAutorunIconAsync(string rootPath, CancellationToken cancellationToken)
    {
        string? autorunPath = FindFileInRoot(rootPath, AutorunFileName);
        if(autorunPath == null) return null;

        string? iconTarget = ParseAutorunIconTarget(await ReadTextAsync(autorunPath, cancellationToken));
        if(string.IsNullOrWhiteSpace(iconTarget)) return null;

        string resolvedPath = ResolveTargetPath(rootPath, iconTarget);
        if(!File.Exists(resolvedPath)) return null;

        if(string.Equals(Path.GetExtension(resolvedPath), ".ico", StringComparison.OrdinalIgnoreCase))
        {
            byte[]? icon = await TryExtractIcoAsync(resolvedPath, cancellationToken);
            if(icon != null) return icon;
        }

        return await TryExtractIconViaPluginsAsync(resolvedPath, cancellationToken);
    }

    private static async Task<byte[]?> TryExtractIcoAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() =>
                                 {
                                     try
                                     {
                                         using var collection = new MagickImageCollection();
                                         collection.Read(filePath);

                                         if(collection.Count == 0) return null;

                                         IMagickImage<byte>? bestImage = null;
                                         ulong                bestArea  = 0;

                                         foreach(IMagickImage<byte> image in collection)
                                         {
                                             ulong              area  = (ulong)image.Width * (ulong)image.Height;

                                             if(area <= bestArea) continue;

                                             bestArea  = area;
                                             bestImage = image;
                                         }

                                         if(bestImage == null) return null;

                                         using IMagickImage<byte> clone = bestImage.Clone();
                                         using var               ms    = new MemoryStream();
                                         clone.Write(ms, MagickFormat.Png);

                                         return ms.ToArray();
                                     }
                                     catch
                                     {
                                         return null;
                                     }
                                 },
                                 cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]?> TryExtractIconViaPluginsAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            byte[]? icon = null;

            await PluginService.Instance.AnalyzeFileAsync(filePath,
                                                          (_, extractedIcon) => icon ??= extractedIcon,
                                                          (_, _) => {},
                                                          _ => {},
                                                          _ => {},
                                                          _ => {},
                                                          (_, _) => {},
                                                          cancellationToken);

            return icon ?? CreateGenericExecutableIcon();
        }
        catch
        {
            return CreateGenericExecutableIcon();
        }
    }

    private static byte[] CreateGenericExecutableIcon()
    {
        using var image = new MagickImage(MagickColors.SlateGray, 256, 256);
        image.Format    = MagickFormat.Png;
        return image.ToByteArray();
    }

    private static string? FindFileInRoot(string rootPath, string fileName)
    {
        try
        {
            foreach(string path in Directory.EnumerateFiles(rootPath))
            {
                if(string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase))
                    return path;
            }
        }
        catch
        {
            return null;
        }

        return null;
    }

    private static string ResolveTargetPath(string rootPath, string iconTarget)
    {
        string cleanedTarget = iconTarget.Trim().Trim('"').Replace('/', Path.DirectorySeparatorChar)
                                      .Replace('\\', Path.DirectorySeparatorChar);

        if(Path.IsPathRooted(cleanedTarget)) return cleanedTarget;

        return Path.Combine(rootPath, cleanedTarget);
    }

    private static async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
    {
        byte[] data = await File.ReadAllBytesAsync(path, cancellationToken);
        return Encoding.Latin1.GetString(data);
    }

    private static string? ParseAutorunIconTarget(string autorunText)
    {
        foreach(string rawLine in autorunText.Split(new[]
                                                   {
                                                       "\r\n", "\n", "\r"
                                                   },
                                                   StringSplitOptions.None))
        {
            string line = rawLine.Trim();
            if(line.Length == 0 || line[0] == ';' || line[0] == '[') continue;

            if(!line.StartsWith("icon=", StringComparison.OrdinalIgnoreCase)) continue;

            string value = line["icon=".Length..].Trim();
            if(value.Length == 0) return null;

            if(value[0] == '"')
            {
                int endQuote = value.IndexOf('"', 1);
                if(endQuote > 0) return value[1..endQuote].Trim();

                return value.Trim('"').Trim();
            }

            int commaIndex = value.IndexOf(',');
            if(commaIndex >= 0) value = value[..commaIndex];

            return value.Trim();
        }

        return null;
    }

    private static byte[]? ExtractLargestIcnsImage(byte[] icnsData)
    {
        try
        {
            if(icnsData.Length < 8) return null;
            if(!icnsData.AsSpan(0, 4).SequenceEqual("icns"u8)) return null;

            uint totalLength = BinaryPrimitives.ReadUInt32BigEndian(icnsData.AsSpan(4, 4));
            if(totalLength > (uint)icnsData.Length || totalLength < 8) return null;

            byte[]? bestIcon = null;
            ulong   bestArea = 0;

            int offset = 8;
            while(offset + 8 <= totalLength)
            {
                ReadOnlySpan<byte> block = icnsData.AsSpan(offset);
                string blockType = Encoding.ASCII.GetString(block[..4]);
                uint   blockSize = BinaryPrimitives.ReadUInt32BigEndian(block.Slice(4, 4));

                if(blockSize < 8 || offset + blockSize > totalLength) break;

                byte[]? icon = TryDecodeIcnsBlock(blockType, block.Slice(8, (int)blockSize - 8).ToArray());
                if(icon != null)
                {
                    try
                    {
                        using var image = new MagickImage(icon);
                        ulong area = (ulong)image.Width * (ulong)image.Height;

                        if(area > bestArea)
                        {
                            bestArea = area;
                            bestIcon = icon;
                        }
                    }
                    catch
                    {
                        // Ignore decoded data that ImageMagick cannot read back.
                    }
                }

                offset += (int)blockSize;
            }

            return bestIcon;
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? TryDecodeIcnsBlock(string blockType, byte[] blockData)
    {
        if(!IsImageBlock(blockType)) return null;

        try
        {
            using var image = new MagickImage(blockData);
            using var ms    = new MemoryStream();
            image.Write(ms, MagickFormat.Png);

            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static bool IsImageBlock(string blockType) =>
        blockType is "ic07" or "ic08" or "ic09" or "ic10" or "ic11" or "ic12" or "ic13" or "ic14" or "icp4" or
            "icp5" or "icp6";
}
