using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;
using FFMpegCore;

namespace WhereDidItEnd.Services;

public sealed class FfmpegBinaryService
{
    private const string FfbinariesLatestUrl = "https://ffbinaries.com/api/v1/version/latest";

    private static FfmpegBinaryService? _instance;
    private static readonly HttpClient HttpClient = new();

    private readonly Func<CancellationToken, Task> _downloadAsync;
    private readonly SemaphoreSlim                 _semaphore = new(1, 1);

    private bool _configured;

    public FfmpegBinaryService()
    {
        _downloadAsync = DownloadFfmpegSuiteAsync;
    }

    internal FfmpegBinaryService(string rootDirectory, Func<CancellationToken, Task> downloadAsync)
    {
        RootDirectory        = rootDirectory;
        BinaryFolder         = Path.Combine(rootDirectory, "bin");
        TemporaryFilesFolder = Path.Combine(rootDirectory, "tmp");
        _downloadAsync       = downloadAsync;
    }

    public static FfmpegBinaryService Instance => _instance ??= new FfmpegBinaryService();

    public string RootDirectory { get; } = AppDataService.Instance.GetSubdirectory("FFmpeg");

    public string BinaryFolder { get; } = Path.Combine(AppDataService.Instance.GetSubdirectory("FFmpeg"), "bin");

    public string TemporaryFilesFolder { get; } = Path.Combine(AppDataService.Instance.GetSubdirectory("FFmpeg"), "tmp");

    public bool HasRequiredBinaries
    {
        get
        {
            string extension = OperatingSystem.IsWindows() ? ".exe" : string.Empty;

            return File.Exists(Path.Combine(BinaryFolder, "ffmpeg" + extension)) &&
                   File.Exists(Path.Combine(BinaryFolder, "ffprobe" + extension));
        }
    }

    public void Configure()
    {
        Directory.CreateDirectory(BinaryFolder);
        Directory.CreateDirectory(TemporaryFilesFolder);

        if(_configured) return;

        GlobalFFOptions.Configure(new FFOptions
        {
            BinaryFolder         = BinaryFolder,
            TemporaryFilesFolder = TemporaryFilesFolder
        });

        _configured = true;
    }

    public async Task<bool> EnsureInstalledAsync(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            Configure();

            if(HasRequiredBinaries) return true;

            await _downloadAsync(cancellationToken);

            return HasRequiredBinaries;
        }
        catch(OperationCanceledException)
        {
            throw;
        }
        catch(Exception ex)
        {
            FileLogger.Instance.LogException("FfmpegBinaryService.EnsureInstalledAsync", ex);

            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task DownloadFfmpegSuiteAsync(CancellationToken cancellationToken)
    {
        string platformKey = GetFfbinariesPlatformKey();
        FileLogger.Instance.Log($"Downloading FFmpeg binaries for {platformKey}");

        using JsonDocument manifest =
            await JsonDocument.ParseAsync(await HttpClient.GetStreamAsync(FfbinariesLatestUrl, cancellationToken),
                                          cancellationToken: cancellationToken);

        JsonElement bin = manifest.RootElement.GetProperty("bin").GetProperty(platformKey);

        await DownloadAndExtractBinaryAsync(bin.GetProperty("ffmpeg").GetString() ?? "", "ffmpeg", cancellationToken);
        await DownloadAndExtractBinaryAsync(bin.GetProperty("ffprobe").GetString() ?? "", "ffprobe", cancellationToken);

        FileLogger.Instance.Log("FFmpeg binary download complete");
    }

    private async Task DownloadAndExtractBinaryAsync(string url, string binaryName, CancellationToken cancellationToken)
    {
        if(string.IsNullOrWhiteSpace(url)) throw new InvalidOperationException($"Missing {binaryName} download URL.");

        string tempZipPath = Path.Combine(TemporaryFilesFolder, $"{binaryName}.zip.tmp");
        string extension   = OperatingSystem.IsWindows() ? ".exe" : string.Empty;
        string outputPath  = Path.Combine(BinaryFolder, binaryName + extension);

        try
        {
            using(HttpResponseMessage response =
                  await HttpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                response.EnsureSuccessStatusCode();

                await using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                await using FileStream fileStream = File.Create(tempZipPath);
                await contentStream.CopyToAsync(fileStream, cancellationToken);
            }

            using ZipArchive archive = ZipFile.OpenRead(tempZipPath);
            ZipArchiveEntry? entry = archive.Entries.FirstOrDefault(e =>
            {
                string name = Path.GetFileName(e.FullName);

                return string.Equals(name, binaryName, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(name, binaryName + ".exe", StringComparison.OrdinalIgnoreCase);
            });

            if(entry == null) throw new InvalidOperationException($"Downloaded archive did not contain {binaryName}.");

            entry.ExtractToFile(outputPath, true);

            if(!OperatingSystem.IsWindows())
                File.SetUnixFileMode(outputPath,
                                     UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                     UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                     UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        }
        finally
        {
            try
            {
                if(File.Exists(tempZipPath)) File.Delete(tempZipPath);
            }
            catch
            {
                // Ignore cleanup errors.
            }
        }
    }

    private static string GetFfbinariesPlatformKey()
    {
        Architecture architecture = RuntimeInformation.ProcessArchitecture;

        if(OperatingSystem.IsWindows() && architecture == Architecture.X64) return "windows-64";

        if(OperatingSystem.IsMacOS() && architecture == Architecture.X64) return "osx-64";

        if(OperatingSystem.IsLinux())
        {
            return architecture switch
            {
                Architecture.X64   => "linux-64",
                Architecture.X86   => "linux-32",
                Architecture.Arm64 => "linux-arm64",
                Architecture.Arm   => "linux-armhf",
                _                  => throw new PlatformNotSupportedException($"Unsupported Linux architecture: {architecture}")
            };
        }

        throw new PlatformNotSupportedException($"Unsupported platform: {RuntimeInformation.OSDescription} {architecture}");
    }
}
