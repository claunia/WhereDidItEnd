using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Claunia.RsrcFork;
using ImageMagick;
using WhereDidItEnd.Plugins.Executables.Pe;
using File = System.IO.File;
using WindowsIconHelper = WhereDidItEnd.Plugins.Executables.Windows.IconHelper;

namespace WhereDidItEnd.Helpers;

public sealed record FolderIconDiscovery(string RelativePath, byte[] IconBytes);

public static class FolderIconHelper
{
    private const string AppleDoubleIconFileName = "._Icon\r";
    private const string LegacyMacIconFileName    = "Icon\r";
    private const string DesktopIniFileName       = "desktop.ini";
    private const string XdgDirectoryFileName     = ".directory";

    public static async Task<IReadOnlyList<FolderIconDiscovery>> DiscoverFolderIconsAsync(string rootPath,
                                                                                          CancellationToken cancellationToken)
    {
        var results = new List<FolderIconDiscovery>();
        var folders = new List<string>();

        try
        {
            folders.Add(rootPath);

            foreach(string folder in Directory.EnumerateDirectories(rootPath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                folders.Add(folder);
            }
        }
        catch
        {
            // Fall back to whatever folders we already discovered.
        }

        foreach(string folder in folders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte[]? icon = await ResolveFolderIconAsync(folder, cancellationToken);
            if(icon is null) continue;

            string relativePath = GetRelativePath(rootPath, folder);
            results.Add(new FolderIconDiscovery(relativePath, icon));
        }

        return results;
    }

    public static async Task<byte[]?> ResolveFolderIconAsync(string folderPath, CancellationToken cancellationToken)
    {
        byte[]? icon = await TryExtractMacFolderIconAsync(folderPath, cancellationToken);
        if(icon != null) return icon;

        icon = await TryExtractDesktopIniIconAsync(folderPath, cancellationToken);
        if(icon != null) return icon;

        return await TryExtractXdgDirectoryIconAsync(folderPath, cancellationToken);
    }

    private static async Task<byte[]?> TryExtractMacFolderIconAsync(string folderPath, CancellationToken cancellationToken)
    {
        foreach(string fileName in new[]
                {
                    AppleDoubleIconFileName, LegacyMacIconFileName
                })
        {
            string? path = FindFileInRoot(folderPath, fileName);
            if(path is null) continue;

            try
            {
                byte[] data = await File.ReadAllBytesAsync(path, cancellationToken);
                byte[]? resourceFork = TryGetResourceForkFromAppleDouble(data) ?? data;
                byte[]? icon = TryExtractIconFromResourceFork(resourceFork);
                if(icon != null) return icon;
            }
            catch
            {
                // Keep falling back to the other folder icon mechanisms.
            }
        }

        return null;
    }

    private static async Task<byte[]?> TryExtractDesktopIniIconAsync(string folderPath, CancellationToken cancellationToken)
    {
        string? desktopIniPath = FindFileInRoot(folderPath, DesktopIniFileName);
        if(desktopIniPath is null) return null;

        try
        {
            string iniText = await ReadTextAsync(desktopIniPath, cancellationToken);
            string? iconResource = ReadIniValue(iniText, ".ShellClassInfo", "IconResource");
            if(string.IsNullOrWhiteSpace(iconResource)) return null;

            (string target, int iconIndex) = ParseIconResourceValue(iconResource);
            if(string.IsNullOrWhiteSpace(target)) return null;

            string resolvedPath = ResolveTargetPath(folderPath, target);
            if(!File.Exists(resolvedPath)) return null;

            byte[]? icon = await TryExtractIconFromFileAsync(resolvedPath, iconIndex, cancellationToken);
            return icon;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]?> TryExtractXdgDirectoryIconAsync(string folderPath, CancellationToken cancellationToken)
    {
        string? directoryPath = FindFileInRoot(folderPath, XdgDirectoryFileName);
        if(directoryPath is null) return null;

        try
        {
            string iniText = await ReadTextAsync(directoryPath, cancellationToken);
            string? iconTarget = ReadIniValue(iniText, "Desktop Entry", "Icon");
            if(string.IsNullOrWhiteSpace(iconTarget)) return null;

            string resolvedPath = ResolveTargetPath(folderPath, iconTarget);
            if(!File.Exists(resolvedPath)) return null;

            return await TryExtractImageFileAsync(resolvedPath, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<byte[]?> TryExtractIconFromFileAsync(string filePath, int iconIndex,
                                                                   CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if(extension == ".ico")
            return await TryExtractIcoAsync(filePath, cancellationToken);

        byte[]? image = await TryExtractImageFileAsync(filePath, cancellationToken);
        if(image != null) return image;

        return await TryExtractExecutableIconAsync(filePath, iconIndex, cancellationToken);
    }

    private static async Task<byte[]?> TryExtractImageFileAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() =>
                                 {
                                     try
                                     {
                                         using var image = new MagickImage(filePath);
                                         image.Format = MagickFormat.Png;
                                         return image.ToByteArray();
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

    private static async Task<byte[]?> TryExtractExecutableIconAsync(string filePath, int iconIndex,
                                                                     CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() =>
                                 {
                                     try
                                     {
                                         PE pe = new(filePath);
                                         if(!pe.Recognized || pe.WindowsResourcesRoot is null) return null;

                                         return WindowsIconHelper.ExtractIconFromResources(pe.WindowsResourcesRoot, iconIndex);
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
                                             ulong area = (ulong)image.Width * (ulong)image.Height;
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

    private static byte[]? TryExtractIconFromResourceFork(byte[] resourceForkData)
    {
        try
        {
            ResourceFork resourceFork = new(resourceForkData);

            byte[]? bestIcon = null;
            ulong   bestArea = 0;

            foreach(uint type in GetPreferredResourceTypes(resourceFork))
            {
                try
                {
                    Resource resource = resourceFork.GetResource(type);

                    foreach(short id in resource.GetIds())
                    {
                        byte[]? icon = DecodeResourceIcon(type, resource.GetResource(id));
                        if(icon is null) continue;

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
                            // Ignore images that fail to round-trip through ImageMagick.
                        }
                    }
                }
                catch
                {
                    // Ignore malformed resource types and keep scanning.
                }
            }

            return bestIcon;
        }
        catch
        {
            return null;
        }
    }

    private static IEnumerable<uint> GetPreferredResourceTypes(ResourceFork resourceFork)
    {
        uint[] preferredTypes =
        {
            FourCc("icns"),
            FourCc("ic07"),
            FourCc("ic08"),
            FourCc("ic09"),
            FourCc("ic10"),
            FourCc("ICN#"),
            FourCc("ics#")
        };

        foreach(uint type in preferredTypes)
        {
            if(resourceFork.ContainsKey(type)) yield return type;
        }
    }

    private static byte[]? DecodeResourceIcon(uint type, byte[] resourceData)
    {
        string typeName = FourCcToString(type);

        if(typeName == "icns") return IcnsHelper.ExtractLargestIcnsImage(resourceData);

        return typeName switch
               {
                   "ICN#" => DecodeClassicMonochromeIcon(resourceData, 32),
                   "ics#" => DecodeClassicMonochromeIcon(resourceData, 16),
                   _      => null
               };
    }

    private static byte[]? DecodeClassicMonochromeIcon(byte[] resourceData, int size)
    {
        int bitmapBytes = size * size / 8;
        int expected    = bitmapBytes * 2;

        if(resourceData.Length < expected) return null;

        byte[] pixels = new byte[size * size * 4];

        for(int y = 0; y < size; y++)
        {
            for(int x = 0; x < size; x++)
            {
                int bitIndex = y * size + x;
                int byteIndex = bitIndex / 8;
                int bitMask   = 0x80 >> (bitIndex % 8);

                bool iconBit = (resourceData[byteIndex] & bitMask) != 0;
                bool maskBit = (resourceData[bitmapBytes + byteIndex] & bitMask) != 0;

                int pixelIndex = (y * size + x) * 4;
                pixels[pixelIndex + 0] = iconBit ? (byte)0 : (byte)255;
                pixels[pixelIndex + 1] = iconBit ? (byte)0 : (byte)255;
                pixels[pixelIndex + 2] = iconBit ? (byte)0 : (byte)255;
                pixels[pixelIndex + 3] = maskBit ? (byte)255 : (byte)0;
            }
        }

        return WindowsIconHelper.ConvertArgbToPng(pixels, size, size);
    }

    private static byte[]? TryGetResourceForkFromAppleDouble(byte[] data)
    {
        if(data.Length < 26) return null;

        uint magic   = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(0, 4));
        uint version = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4, 4));

        if(magic != 0x00051607 || version != 0x00020000) return null;

        ushort entries = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(24, 2));
        int    entryTableOffset = 26;

        for(int i = 0; i < entries; i++)
        {
            int offset = entryTableOffset + i * 12;
            if(offset + 12 > data.Length) return null;

            uint entryId = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset, 4));
            uint entryOffset = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + 4, 4));
            uint entryLength = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + 8, 4));

            if(entryId != 2) continue;
            if(entryOffset + entryLength > data.Length) return null;

            return data.AsSpan((int)entryOffset, (int)entryLength).ToArray();
        }

        return null;
    }

    private static string ReadIniValue(string iniText, string sectionName, string keyName)
    {
        bool inSection = false;

        foreach(string rawLine in iniText.Split(new[]
                                                {
                                                    "\r\n", "\n", "\r"
                                                },
                                                StringSplitOptions.None))
        {
            string line = rawLine.Trim();
            if(line.Length == 0 || line[0] == ';') continue;

            if(line[0] == '[' && line[^1] == ']')
            {
                inSection = string.Equals(line[1..^1], sectionName, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if(!inSection) continue;

            int equalsIndex = line.IndexOf('=');
            if(equalsIndex <= 0) continue;

            string key = line[..equalsIndex].Trim();
            if(!string.Equals(key, keyName, StringComparison.OrdinalIgnoreCase)) continue;

            return line[(equalsIndex + 1)..].Trim();
        }

        return string.Empty;
    }

    private static (string Target, int IconIndex) ParseIconResourceValue(string value)
    {
        value = value.Trim();

        if(value.Length == 0) return (string.Empty, 0);

        string target = value;
        int    iconIndex = 0;

        if(value[0] == '"')
        {
            int closingQuote = value.IndexOf('"', 1);
            if(closingQuote > 0)
            {
                target = value[1..closingQuote];
                string remainder = value[(closingQuote + 1)..].Trim();
                if(remainder.Length > 0 && remainder[0] == ',')
                    int.TryParse(remainder[1..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out iconIndex);

                return (target.Trim(), iconIndex);
            }
        }

        int commaIndex = value.LastIndexOf(',');
        if(commaIndex > 0 && int.TryParse(value[(commaIndex + 1)..].Trim(), NumberStyles.Integer,
                                          CultureInfo.InvariantCulture, out int parsedIndex))
        {
            target = value[..commaIndex];
            iconIndex = parsedIndex;
        }

        return (target.Trim(), iconIndex);
    }

    private static string ResolveTargetPath(string folderPath, string targetPath)
    {
        string cleanedTarget = targetPath.Trim().Trim('"').Replace('/', Path.DirectorySeparatorChar)
                                       .Replace('\\', Path.DirectorySeparatorChar);

        string absolutePath = Path.IsPathRooted(cleanedTarget)
                                  ? cleanedTarget
                                  : Path.Combine(folderPath, cleanedTarget);

        return Path.GetFullPath(absolutePath);
    }

    private static string GetRelativePath(string rootPath, string folderPath)
    {
        string relativePath = Path.GetRelativePath(rootPath, folderPath).Replace('\\', '/');
        return relativePath == "." ? string.Empty : relativePath;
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

    private static async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
    {
        byte[] data = await File.ReadAllBytesAsync(path, cancellationToken);
        return Encoding.Latin1.GetString(data);
    }

    private static uint FourCc(string value)
    {
        if(value.Length != 4) throw new ArgumentException("FourCC values must be exactly four characters long.", nameof(value));

        byte[] bytes = Encoding.ASCII.GetBytes(value);
        return BinaryPrimitives.ReadUInt32BigEndian(bytes);
    }

    private static string FourCcToString(uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return Encoding.ASCII.GetString(bytes);
    }
}
