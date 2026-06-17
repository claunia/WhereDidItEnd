using System.Buffers.Binary;
using System.Text;
using ImageMagick;
using WhereDidItEnd.Helpers;
using Xunit;

namespace WhereDidItEnd.Tests;

public class VolumeIconHelperTests
{
    [Fact]
    public async Task ResolveVolumeIconAsync_PrefersVolumeIconIcns()
    {
        string root = CreateTempVolumeRoot();

        try
        {
            WriteAutorun(root, "autorun/icon.ico");
            WriteIco(Path.Combine(root, "autorun", "icon.ico"), 128, MagickColors.Red);
            WriteIcns(Path.Combine(root, ".VolumeIcon.icns"),
                      new[]
                      {
                          (16, MagickColors.Green),
                          (64, MagickColors.Blue)
                      });

            byte[]? icon = await VolumeIconHelper.ResolveVolumeIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(64u, image.Width);
            Assert.Equal(64u, image.Height);
        }
        finally
        {
            DeleteTempVolumeRoot(root);
        }
    }

    [Fact]
    public async Task ResolveVolumeIconAsync_UsesAutorunIco()
    {
        string root = CreateTempVolumeRoot();

        try
        {
            WriteAutorun(root, "launcher/icon.ico");
            WriteIco(Path.Combine(root, "launcher", "icon.ico"), 96, MagickColors.Red);

            byte[]? icon = await VolumeIconHelper.ResolveVolumeIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(96u, image.Width);
            Assert.Equal(96u, image.Height);
        }
        finally
        {
            DeleteTempVolumeRoot(root);
        }
    }

    [Fact]
    public async Task ResolveVolumeIconAsync_UsesAutorunExecutable()
    {
        string root = CreateTempVolumeRoot();

        try
        {
            WriteAutorun(root, "bin/aclock.exe");
            Directory.CreateDirectory(Path.Combine(root, "bin"));
            File.Copy("../../../../WhereDidItEnd.Tests/files/executable/pe/singularity/Aclock.x86",
                      Path.Combine(root, "bin", "aclock.exe"));

            byte[]? icon = await VolumeIconHelper.ResolveVolumeIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.True(image.Width > 0);
            Assert.True(image.Height > 0);
        }
        finally
        {
            DeleteTempVolumeRoot(root);
        }
    }

    [Fact]
    public async Task ResolveVolumeIconAsync_SelectsLargestIcnsImage()
    {
        string root = CreateTempVolumeRoot();

        try
        {
            WriteIcns(Path.Combine(root, ".VolumeIcon.icns"),
                      new[]
                      {
                          (16, MagickColors.Green),
                          (128, MagickColors.Blue)
                      });

            byte[]? icon = await VolumeIconHelper.ResolveVolumeIconAsync(root, CancellationToken.None);

            Assert.NotNull(icon);

            using var image = new MagickImage(icon);
            Assert.Equal(128u, image.Width);
            Assert.Equal(128u, image.Height);
        }
        finally
        {
            DeleteTempVolumeRoot(root);
        }
    }

    private static string CreateTempVolumeRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"wde-volume-icon-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    private static void DeleteTempVolumeRoot(string root)
    {
        if(Directory.Exists(root)) Directory.Delete(root, true);
    }

    private static void WriteAutorun(string root, string iconTarget)
    {
        string autorunPath = Path.Combine(root, "AUTORUN.INF");
        string? directory  = Path.GetDirectoryName(autorunPath);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        File.WriteAllText(autorunPath, $"[autorun]{Environment.NewLine}icon={iconTarget}{Environment.NewLine}");
    }

    private static void WriteIco(string path, int size, MagickColor color)
    {
        string? directory = Path.GetDirectoryName(path);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        using var image = new MagickImage(color, (uint)size, (uint)size);
        image.Format    = MagickFormat.Ico;
        image.Write(path);
    }

    private static void WriteIcns(string path, params (int Size, MagickColor Color)[] entries)
    {
        string? directory = Path.GetDirectoryName(path);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        List<byte[]> blocks = new();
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
        File.WriteAllBytes(path, data);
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
