using System.Buffers.Binary;
using System.Text;
using ImageMagick;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Plugins.Executables.Pe;
using WhereDidItEnd.Plugins.Executables.Windows;
using Xunit;

namespace WhereDidItEnd.Tests;

public class FolderIconHelperTests
{
    [Fact]
    public async Task ResolveFolderIconAsync_PrefersAppleDoubleOverDesktopIni()
    {
        string root = CreateTempFolder();

        try
        {
            WriteDesktopIni(root, "fallback.png");
            WritePng(Path.Combine(root, "fallback.png"), 48, 48, MagickColors.Red);

            byte[] resourceFork = BuildResourceForkWithIcns(
                new[]
                {
                    (16, MagickColors.Green),
                    (64, MagickColors.Blue)
                });
            WriteAppleDouble(Path.Combine(root, "._Icon\r"), resourceFork);

            byte[]? icon = await FolderIconHelper.ResolveFolderIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(64u, image.Width);
            Assert.Equal(64u, image.Height);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task ResolveFolderIconAsync_UsesDesktopIniIconResource()
    {
        string root = CreateTempFolder();

        try
        {
            WriteDesktopIni(root, "folder.ico");
            WriteIco(Path.Combine(root, "folder.ico"), 48, MagickColors.Orange);

            byte[]? icon = await FolderIconHelper.ResolveFolderIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(48u, image.Width);
            Assert.Equal(48u, image.Height);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public async Task ResolveFolderIconAsync_UsesXdgDirectoryIcon()
    {
        string root = CreateTempFolder();

        try
        {
            WriteXdgDirectory(root, "folder.png");
            WritePng(Path.Combine(root, "folder.png"), 96, 96, MagickColors.Goldenrod);

            byte[]? icon = await FolderIconHelper.ResolveFolderIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(96u, image.Width);
            Assert.Equal(96u, image.Height);
        }
        finally
        {
            DeleteTempFolder(root);
        }
    }

    [Fact]
    public void WindowsIconHelper_ExtractIconFromResources_UsesRequestedIconGroup()
    {
        var root = new PE.ResourceNode
        {
            level = 0,
            children =
            [
                new PE.ResourceNode
                {
                    id = 14,
                    level = 1,
                    children =
                    [
                        new PE.ResourceNode
                        {
                            id = 1,
                            level = 2,
                            children =
                            [
                                new PE.ResourceNode
                                {
                                    level = 3,
                                    data = BuildGrpIconDir(16, 1)
                                }
                            ]
                        },
                        new PE.ResourceNode
                        {
                            id = 2,
                            level = 2,
                            children =
                            [
                                new PE.ResourceNode
                                {
                                    level = 3,
                                    data = BuildGrpIconDir(32, 2)
                                }
                            ]
                        }
                    ]
                },
                new PE.ResourceNode
                {
                    id = 3,
                    level = 1,
                    children =
                    [
                        new PE.ResourceNode
                        {
                            id = 1,
                            level = 2,
                            children =
                            [
                                new PE.ResourceNode
                                {
                                    level = 3,
                                    data = BuildSolidColorDib(16, MagickColors.Red)
                                }
                            ]
                        },
                        new PE.ResourceNode
                        {
                            id = 2,
                            level = 2,
                            children =
                            [
                                new PE.ResourceNode
                                {
                                    level = 3,
                                    data = BuildSolidColorDib(32, MagickColors.Blue)
                                }
                            ]
                        }
                    ]
                }
            ]
        };

        byte[]? first = IconHelper.ExtractIconFromResources(root, 0);
        byte[]? second = IconHelper.ExtractIconFromResources(root, 1);

        Assert.NotNull(first);
        Assert.NotNull(second);

        using var firstImage = new MagickImage(first);
        using var secondImage = new MagickImage(second);

        Assert.Equal(16u, firstImage.Width);
        Assert.Equal(16u, firstImage.Height);
        Assert.Equal(32u, secondImage.Width);
        Assert.Equal(32u, secondImage.Height);
    }

    private static string CreateTempFolder()
    {
        string root = Path.Combine(Path.GetTempPath(), $"wde-folder-icon-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static void DeleteTempFolder(string root)
    {
        if(Directory.Exists(root)) Directory.Delete(root, true);
    }

    private static void WriteAppleDouble(string path, byte[] resourceFork)
    {
        string? directory = Path.GetDirectoryName(path);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        byte[] data = new byte[26 + 12 + resourceFork.Length];

        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(0, 4), 0x00051607);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), 0x00020000);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(24, 2), 1);

        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(26, 4), 2);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(30, 4), 38);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(34, 4), (uint)resourceFork.Length);
        Buffer.BlockCopy(resourceFork, 0, data, 38, resourceFork.Length);

        File.WriteAllBytes(path, data);
    }

    private static byte[] BuildResourceForkWithIcns(params (int Size, MagickColor Color)[] entries)
    {
        byte[] icns = BuildIcns(entries);
        return BuildResourceFork(FourCc("icns"), icns, 128);
    }

    private static byte[] BuildResourceFork(uint type, byte[] resourceData, short resourceId)
    {
        const int dataOffset = 256;
        int       dataLength = 4 + resourceData.Length;
        int       mapOffset  = dataOffset + dataLength;

        const int typeListOffset = 30;
        const int typeListSize   = 10;
        const int refListSize    = 12;
        int       mapLength      = typeListOffset + typeListSize + refListSize;

        byte[] buffer = new byte[mapOffset + mapLength];

        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(0, 4), (uint)dataOffset);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(4, 4), (uint)mapOffset);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(8, 4), (uint)dataLength);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(12, 4), (uint)mapLength);

        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(dataOffset, 4), (uint)resourceData.Length);
        Buffer.BlockCopy(resourceData, 0, buffer, dataOffset + 4, resourceData.Length);

        Array.Copy(buffer, 0, buffer, mapOffset, 16);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(mapOffset + 16, 4), 0);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(mapOffset + 20, 2), 0);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(mapOffset + 22, 2), 0);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(mapOffset + 24, 2), typeListOffset);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(mapOffset + 26, 2), (ushort)(typeListOffset + typeListSize + refListSize));
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(mapOffset + 28, 2), 0);

        int typeListStart = mapOffset + typeListOffset;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(typeListStart, 2), 0);
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(typeListStart + 2, 4), type);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(typeListStart + 6, 2), 0);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(typeListStart + 8, 2), typeListSize);

        int refListStart = typeListStart + typeListSize;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(refListStart, 2), (ushort)resourceId);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(refListStart + 2, 2), ushort.MaxValue);
        buffer[refListStart + 4] = 0;
        buffer[refListStart + 5] = 0;
        buffer[refListStart + 6] = 0;
        buffer[refListStart + 7] = 0;
        buffer[refListStart + 8] = 0;
        buffer[refListStart + 9] = 0;
        buffer[refListStart + 10] = 0;
        buffer[refListStart + 11] = 0;

        return buffer;
    }

    private static byte[] BuildIcns(params (int Size, MagickColor Color)[] entries)
    {
        var blocks = new List<byte[]>();

        foreach((int size, MagickColor color) in entries)
        {
            using var image = new MagickImage(color, (uint)size, (uint)size);
            image.Format    = MagickFormat.Png;
            blocks.Add(BuildIcnsBlock(SizeToIcnsType(size), image.ToByteArray()));
        }

        using var stream = new MemoryStream();
        stream.Write(Encoding.ASCII.GetBytes("icns"));
        stream.Write(new byte[4]);

        foreach(byte[] block in blocks) stream.Write(block);

        byte[] data = stream.ToArray();
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4, 4), (uint)data.Length);
        return data;
    }

    private static byte[] BuildIcnsBlock(string type, byte[] payload)
    {
        using var stream = new MemoryStream();
        stream.Write(Encoding.ASCII.GetBytes(type));

        byte[] sizeBytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(sizeBytes, (uint)(payload.Length + 8));
        stream.Write(sizeBytes);
        stream.Write(payload);
        return stream.ToArray();
    }

    private static byte[] BuildSolidColorDib(int size, MagickColor color)
    {
        using var image = new MagickImage(color, (uint)size, (uint)size);
        image.Format    = MagickFormat.Rgba;
        return BuildDibFromRgba(image.ToByteArray(), size);
    }

    private static byte[] BuildDibFromRgba(byte[] pixels, int size)
    {
        int    stride  = size * 4;
        byte[] data    = new byte[40 + stride * size + ((size + 31) / 32 * 4) * size];

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4, 4), size);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8, 4), size * 2);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(12, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(14, 2), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(16, 4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(20, 4), (uint)(stride * size));

        for(int y = 0; y < size; y++)
        {
            int srcRow = (size - 1 - y) * stride;
            int dstRow = 40 + y * stride;

            for(int x = 0; x < size; x++)
            {
                int src = srcRow + x * 4;
                int dst = dstRow + x * 4;
                data[dst + 0] = pixels[src + 2];
                data[dst + 1] = pixels[src + 1];
                data[dst + 2] = pixels[src + 0];
                data[dst + 3] = pixels[src + 3];
            }
        }

        return data;
    }

    private static byte[] BuildGrpIconDir(int size, ushort iconId, ushort bitCount = 32)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);

        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write((byte)(size == 256 ? 0 : size));
        writer.Write((byte)(size == 256 ? 0 : size));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write(bitCount);
        writer.Write((uint)BuildSolidColorDib(size, MagickColors.Black).Length);
        writer.Write(iconId);

        return stream.ToArray();
    }

    private static void WritePng(string path, int width, int height, MagickColor color)
    {
        string? directory = Path.GetDirectoryName(path);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        using var image = new MagickImage(color, (uint)width, (uint)height);
        image.Format    = MagickFormat.Png;
        image.Write(path);
    }

    private static void WriteDesktopIni(string root, string iconTarget)
    {
        File.WriteAllText(Path.Combine(root, "desktop.ini"), $"[.ShellClassInfo]{Environment.NewLine}IconResource={iconTarget},0{Environment.NewLine}");
    }

    private static void WriteIco(string path, int size, MagickColor color)
    {
        string? directory = Path.GetDirectoryName(path);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        using var image = new MagickImage(color, (uint)size, (uint)size);
        image.Format    = MagickFormat.Ico;
        image.Write(path);
    }

    private static void WriteXdgDirectory(string root, string iconTarget)
    {
        File.WriteAllText(Path.Combine(root, ".directory"), $"[Desktop Entry]{Environment.NewLine}Icon={iconTarget}{Environment.NewLine}");
    }

    private static uint FourCc(string value)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(value);
        return BinaryPrimitives.ReadUInt32BigEndian(bytes);
    }

    private static string SizeToIcnsType(int size) =>
        size switch
        {
            16  => "icp4",
            32  => "icp5",
            64  => "icp6",
            128 => "ic07",
            256 => "ic08",
            512 => "ic09",
            1024 => "ic10",
            _   => "icp6"
        };
}
