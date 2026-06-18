using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public sealed class FfmpegBinaryServiceTests : IDisposable
{
    private readonly string _rootDirectory = Path.Combine(Path.GetTempPath(), $"wdie-ffmpeg-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if(Directory.Exists(_rootDirectory)) Directory.Delete(_rootDirectory, true);
    }

    [Fact]
    public async Task EnsureInstalledAsync_DoesNotDownload_WhenBinariesAlreadyExist()
    {
        CreateFakeBinaries();
        bool downloadCalled = false;
        var service = new FfmpegBinaryService(_rootDirectory, _ =>
        {
            downloadCalled = true;

            return Task.CompletedTask;
        });

        bool installed = await service.EnsureInstalledAsync(CancellationToken.None);

        Assert.True(installed);
        Assert.False(downloadCalled);
    }

    [Fact]
    public async Task EnsureInstalledAsync_Downloads_WhenBinariesAreMissing()
    {
        bool downloadCalled = false;
        var service = new FfmpegBinaryService(_rootDirectory, _ =>
        {
            downloadCalled = true;
            CreateFakeBinaries();

            return Task.CompletedTask;
        });

        bool installed = await service.EnsureInstalledAsync(CancellationToken.None);

        Assert.True(installed);
        Assert.True(downloadCalled);
    }

    [Fact]
    public async Task EnsureInstalledAsync_ReturnsFalse_WhenDownloadDoesNotInstallBinaries()
    {
        var service = new FfmpegBinaryService(_rootDirectory, _ => Task.CompletedTask);

        bool installed = await service.EnsureInstalledAsync(CancellationToken.None);

        Assert.False(installed);
    }

    private void CreateFakeBinaries()
    {
        string extension = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
        string bin       = Path.Combine(_rootDirectory, "bin");

        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "ffmpeg"  + extension), "");
        File.WriteAllText(Path.Combine(bin, "ffprobe" + extension), "");
    }
}
