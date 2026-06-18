using FFMpegCore;
using ImageMagick;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Media;

public sealed class FfmpegMediaPlugin : IPlugin
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ai", ".avif", ".bmp", ".dib", ".emf", ".eps", ".gif", ".heic", ".heif", ".ico", ".icns", ".j2k",
        ".jp2", ".jpe", ".jpeg", ".jpg", ".jxl", ".pcx", ".png", ".ps", ".psd", ".qoi", ".svg", ".tga",
        ".tif", ".tiff", ".webp", ".wmf"
    };

    private static readonly Dictionary<string, string> AudioMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".aac"]  = "audio/aac",
        [".ac3"]  = "audio/ac3",
        [".aif"]  = "audio/aiff",
        [".aiff"] = "audio/aiff",
        [".amr"]  = "audio/amr",
        [".ape"]  = "audio/x-ape",
        [".flac"] = "audio/flac",
        [".m4a"]  = "audio/mp4",
        [".mka"]  = "audio/x-matroska",
        [".mp2"]  = "audio/mpeg",
        [".mp3"]  = "audio/mpeg",
        [".mpc"]  = "audio/x-musepack",
        [".ogg"]  = "audio/ogg",
        [".opus"] = "audio/opus",
        [".voc"]  = "audio/x-voc",
        [".wav"]  = "audio/wav",
        [".wma"]  = "audio/x-ms-wma",
        [".wv"]   = "audio/x-wavpack"
    };

    private static readonly Dictionary<string, string> VideoMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".avi"]  = "video/x-msvideo",
        [".fli"]  = "video/x-fli",
        [".flv"]  = "video/x-flv",
        [".mkv"]  = "video/x-matroska",
        [".mov"]  = "video/quicktime",
        [".mp4"]  = "video/mp4",
        [".mpeg"] = "video/mpeg",
        [".mpg"]  = "video/mpeg",
        [".rm"]   = "application/vnd.rn-realmedia",
        [".ts"]   = "video/mp2t",
        [".vob"]  = "video/mpeg",
        [".webm"] = "video/webm",
        [".wmv"]  = "video/x-ms-wmv"
    };

    public string Name => "FFmpeg Media Plugin";

    public Guid UniqueId => new("850e8400-e29b-41d4-a716-446655440003");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        if(IsKnownImage(filePath)) return null;

        FfmpegBinaryService.Instance.Configure();

        if(!FfmpegBinaryService.Instance.HasRequiredBinaries) return null;

        try
        {
            IMediaAnalysis mediaInfo = await FFProbe.AnalyseAsync(filePath, null, cancellationToken, null);

            bool hasVideo = mediaInfo.VideoStreams.Any();
            bool hasAudio = mediaInfo.AudioStreams.Any();

            if(!hasVideo && !hasAudio) return null;

            string  extension = Path.GetExtension(filePath);
            bool    isVideo   = hasVideo;
            string  kind      = isVideo ? "video" : "audio";
            string? mimeType  = GetMimeType(extension, isVideo);
            string  type      = BuildType(mediaInfo, extension, kind);
            string  info      = BuildInformation(mediaInfo);
            byte[]? icon      = null;
            byte[]? thumbnail = null;

            if(isVideo)
            {
                try
                {
                    byte[]? frame = await CaptureVideoFrameAsync(filePath, mediaInfo.Duration, cancellationToken);

                    if(frame != null)
                    {
                        thumbnail = ResizePng(frame, 1024);
                        icon      = ResizePng(frame, 256);
                    }
                }
                catch(Exception ex) when(ex is not OperationCanceledException)
                {
                    FileLogger.Instance.LogException("FfmpegMediaPlugin.CaptureVideoFrameAsync", ex);
                }
            }

            return new PluginAnalysisResult(true, thumbnail, icon, info, type, mimeType);
        }
        catch(Exception ex) when(ex is not OperationCanceledException)
        {
            FileLogger.Instance.LogException("FfmpegMediaPlugin.AnalyzeAsync", ex);

            return null;
        }
    }

    private static bool IsKnownImage(string filePath) => ImageExtensions.Contains(Path.GetExtension(filePath));

    private static string? GetMimeType(string extension, bool isVideo)
    {
        Dictionary<string, string> map = isVideo ? VideoMimeTypes : AudioMimeTypes;

        return map.GetValueOrDefault(extension);
    }

    private static string BuildType(IMediaAnalysis mediaInfo, string extension, string kind)
    {
        string format = mediaInfo.Format?.FormatName?.Split(',').FirstOrDefault()?.Trim() ??
                        extension.TrimStart('.');

        if(string.IsNullOrWhiteSpace(format)) return kind;

        return $"{format.ToUpperInvariant()} {kind}";
    }

    private static string BuildInformation(IMediaAnalysis mediaInfo)
    {
        var parts = new List<string>();

        if(!string.IsNullOrWhiteSpace(mediaInfo.Format?.FormatLongName))
            parts.Add(mediaInfo.Format.FormatLongName);
        else if(!string.IsNullOrWhiteSpace(mediaInfo.Format?.FormatName)) parts.Add(mediaInfo.Format.FormatName);

        if(mediaInfo.Duration > TimeSpan.Zero) parts.Add($"Duration {FormatDuration(mediaInfo.Duration)}");

        if(mediaInfo.Format?.BitRate > 0) parts.Add($"Bitrate {mediaInfo.Format.BitRate / 1000} kbps");

        parts.AddRange(mediaInfo.VideoStreams.Select(DescribeVideoStream));
        parts.AddRange(mediaInfo.AudioStreams.Select(DescribeAudioStream));

        return string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    private static string DescribeVideoStream(VideoStream stream)
    {
        var parts = new List<string> { "Video" };

        if(!string.IsNullOrWhiteSpace(stream.CodecName)) parts.Add(stream.CodecName);

        if(stream.Width > 0 && stream.Height > 0) parts.Add($"{stream.Width}x{stream.Height}");

        if(stream.AvgFrameRate > 0) parts.Add($"{stream.AvgFrameRate:0.###} fps");

        return string.Join(" ", parts);
    }

    private static string DescribeAudioStream(AudioStream stream)
    {
        var parts = new List<string> { "Audio" };

        if(!string.IsNullOrWhiteSpace(stream.CodecName)) parts.Add(stream.CodecName);

        if(stream.SampleRateHz > 0) parts.Add($"{stream.SampleRateHz} Hz");

        if(stream.Channels > 0) parts.Add($"{stream.Channels} channels");

        return string.Join(" ", parts);
    }

    private static async Task<byte[]?> CaptureVideoFrameAsync(string filePath, TimeSpan duration,
                                                              CancellationToken cancellationToken)
    {
        string tempPath = Path.Combine(FfmpegBinaryService.Instance.TemporaryFilesFolder,
                                       $"{Guid.NewGuid():N}.png");

        try
        {
            TimeSpan captureAt = duration > TimeSpan.Zero ? TimeSpan.FromTicks(duration.Ticks / 2) : TimeSpan.Zero;

            await FFMpeg.SnapshotAsync(filePath, tempPath, null, captureAt, null, 0, cancellationToken);

            return await File.ReadAllBytesAsync(tempPath, cancellationToken);
        }
        finally
        {
            try
            {
                if(File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Ignore temp cleanup failures.
            }
        }
    }

    private static byte[] ResizePng(byte[] source, uint maxDimension)
    {
        using var image = new MagickImage(source);

        if(image.Width > maxDimension || image.Height > maxDimension)
            image.Resize(new MagickGeometry(maxDimension, maxDimension));

        image.Format = MagickFormat.Png;

        return image.ToByteArray();
    }

    private static string FormatDuration(TimeSpan duration) =>
        duration.TotalHours >= 1
            ? duration.ToString(@"h\:mm\:ss")
            : duration.ToString(@"m\:ss");
}
