using WhereDidItEnd.Plugins.Media;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public sealed class FfmpegMediaPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files";

    private readonly FfmpegMediaPlugin _plugin = new();

    [Fact]
    public async Task AnalyzeAsync_DetectsVideo_AndExtractsPreviewImages()
    {
        Assert.True(await FfmpegBinaryService.Instance.EnsureInstalledAsync(CancellationToken.None),
                    "FFmpeg binaries are required for media plugin tests.");

        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/video/mp4/example.mp4", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("video", result.Type, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("video/mp4", result.MimeType);
        Assert.Contains("Video", result.Information);
        Assert.NotNull(result.Thumbnail);
        Assert.NotNull(result.Icon);
    }

    [Fact]
    public async Task AnalyzeAsync_DetectsAudio_WithoutGeneratedImages()
    {
        Assert.True(await FfmpegBinaryService.Instance.EnsureInstalledAsync(CancellationToken.None),
                    "FFmpeg binaries are required for media plugin tests.");

        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/audio/mp3/example.mp3", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("audio", result.Type, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("audio/mpeg", result.MimeType);
        Assert.Contains("Audio", result.Information);
        Assert.Null(result.Thumbnail);
        Assert.Null(result.Icon);
    }

    [Fact]
    public async Task AnalyzeAsync_RejectsKnownStillImages()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/image/jpg/DSC03136.JPG", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_RejectsNonMediaFiles()
    {
        Assert.True(await FfmpegBinaryService.Instance.EnsureInstalledAsync(CancellationToken.None),
                    "FFmpeg binaries are required for media plugin tests.");

        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/archive/zip/example.zip", CancellationToken.None);

        Assert.Null(result);
    }
}
