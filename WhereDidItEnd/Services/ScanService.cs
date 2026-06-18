using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Hashing;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;
using WhereDidItEnd.Plugins;
using File = WhereDidItEnd.Database.Models.File;

namespace WhereDidItEnd.Services;

internal static class VolumeDetectionHelpers
{
    public static string? GetVolumeLabelLinux(string path)
    {
        try
        {
            string? device = GetDeviceForMountPointLinux(path);

            if(string.IsNullOrEmpty(device)) return null;

            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName               = "blkid",
                Arguments              = $"-s LABEL -o value {EscapeArg(device)}",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });

            if(proc == null) return null;

            string label = proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit();

            return string.IsNullOrEmpty(label) ? null : label;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetDeviceForMountPointLinux(string path)
    {
        try
        {
            if(!System.IO.File.Exists("/etc/mtab")) return null;

            foreach(string line in System.IO.File.ReadLines("/etc/mtab"))
            {
                string[] parts = line.Split(new[]
                                            {
                                                ' ', '\t'
                                            },
                                            StringSplitOptions.RemoveEmptyEntries);

                if(parts.Length >= 2 && parts[1] == path) return parts[0];
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public static string? GetVolumeLabelMacOS(string path)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName               = "diskutil",
                Arguments              = $"info {EscapeArg(path)}",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });

            if(proc == null) return null;

            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            foreach(string line in output.Split('\n'))
            {
                if(line.Contains("Volume Name:"))
                {
                    int colonIndex = line.IndexOf(':');

                    if(colonIndex >= 0)
                    {
                        string label = line.Substring(colonIndex + 1).Trim();

                        return string.IsNullOrEmpty(label) ? null : label;
                    }
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public static string? GetSerialNumberLinux(string path)
    {
        try
        {
            string? device = GetDeviceForMountPointLinux(path);

            if(string.IsNullOrEmpty(device)) return null;

            // Try to get UUID via blkid
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName               = "blkid",
                Arguments              = $"-s UUID -o value {EscapeArg(device)}",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });

            if(proc == null) return null;

            string uuid = proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit();

            return string.IsNullOrEmpty(uuid) ? null : uuid;
        }
        catch
        {
            return null;
        }
    }

    public static string? GetSerialNumberMacOS(string path)
    {
        try
        {
            // Use diskutil to get disk UUID
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName               = "diskutil",
                Arguments              = $"info {EscapeArg(path)}",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });

            if(proc == null) return null;

            string output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            foreach(string line in output.Split('\n'))
            {
                if(line.Contains("UUID:") || line.Contains("Device Identifier:"))
                {
                    int colonIndex = line.IndexOf(':');

                    if(colonIndex >= 0)
                    {
                        string value = line.Substring(colonIndex + 1).Trim();

                        if(!string.IsNullOrEmpty(value)) return value;
                    }
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public static string? GetSerialNumberWindows(string path)
    {
        try
        {
            var  volumeName         = new char[261];
            uint serialNumber       = 0;
            uint maxComponentLength = 0;
            uint fileSystemFlags    = 0;
            var  fileSystemName     = new char[32];

            string rootPath = Path.GetPathRoot(path) ?? path;

            if(GetVolumeInformation(rootPath,
                                    volumeName,
                                    (uint)volumeName.Length,
                                    ref serialNumber,
                                    ref maxComponentLength,
                                    ref fileSystemFlags,
                                    fileSystemName,
                                    (uint)fileSystemName.Length))
                return $"{serialNumber:X8}";

            return null;
        }
        catch
        {
            return null;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool GetVolumeInformation(string       rootPathName,           [Out] char[] volumeNameBuffer,
                                                    uint         volumeNameSize,         ref   uint volumeSerialNumber,
                                                    ref   uint   maximumComponentLength, ref   uint fileSystemFlags,
                                                    [Out] char[] fileSystemNameBuffer,   uint fileSystemNameSize);

    private static string EscapeArg(string arg)
    {
        if(arg.Contains(' ') || arg.Contains('"')) return $"\"{arg.Replace("\"", "\\\"")}\"";

        return arg;
    }
}

public sealed class ScanService
{
    private static ScanService? _instance;

    private ScanService() {}

    public static ScanService Instance => _instance ??= new ScanService();

    public static VolumeType DetectVolumeType(string path)
    {
        try
        {
            DriveInfo drive = new(path);

            return drive.DriveType switch
                   {
                       DriveType.CDRom           => VolumeType.Optical,
                       DriveType.Removable       => VolumeType.FlashDrive,
                       DriveType.Network         => VolumeType.Network,
                       DriveType.Fixed           => VolumeType.HardDrive,
                       DriveType.Ram             => VolumeType.Unknown,
                       DriveType.NoRootDirectory => VolumeType.Unknown,
                       _                         => VolumeType.Unknown
                   };
        }
        catch
        {
            return VolumeType.Unknown;
        }
    }

    public static (string Name, string? SerialNumber) DetectVolumeIdentity(string path)
    {
        string? volumeLabel  = GetVolumeLabel(path);
        string? serialNumber = GetSerialNumber(path);

        string name;

        if(!string.IsNullOrWhiteSpace(volumeLabel))
            name = volumeLabel;
        else
        {
            // Fallback: get the last directory component (folder name only)
            string normalized = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            name = Path.GetFileName(normalized);
            if(string.IsNullOrWhiteSpace(name)) name = normalized;
        }

        return (name, serialNumber);
    }

    private static string? GetVolumeLabel(string path)
    {
        if(OperatingSystem.IsWindows())
        {
            try
            {
                return new DriveInfo(path).VolumeLabel;
            }
            catch
            {
                return null;
            }
        }

        if(OperatingSystem.IsLinux()) return VolumeDetectionHelpers.GetVolumeLabelLinux(path);

        if(OperatingSystem.IsMacOS()) return VolumeDetectionHelpers.GetVolumeLabelMacOS(path);

        return null;
    }

    private static string? GetSerialNumber(string path)
    {
        if(OperatingSystem.IsWindows()) return VolumeDetectionHelpers.GetSerialNumberWindows(path);

        if(OperatingSystem.IsLinux()) return VolumeDetectionHelpers.GetSerialNumberLinux(path);

        if(OperatingSystem.IsMacOS()) return VolumeDetectionHelpers.GetSerialNumberMacOS(path);

        return null;
    }

    public static async Task<Volume?> FindExistingVolumeAsync(WhereDidItEndContext context,      string            name,
                                                              string?              serialNumber, CancellationToken ct)
    {
        return await context.Volumes.FirstOrDefaultAsync(v => v.Name == name ||
                                                              v.SerialNumber != null &&
                                                              serialNumber   != null &&
                                                              v.SerialNumber == serialNumber,
                                                         ct);
    }

    public async Task<ScanResult> RunScanAsync(string rootPath, int? existingVolumeId, string name,
                                               string? serialNumber, VolumeType volumeType, string? description,
                                               string? location, bool storeDocumentContents,
                                               IProgress<ScanProgress> progress,
                                               CancellationToken cancellationToken)
    {
        var acc = new ProgressAccumulator();
        (int degree, ScanMode mode) = GetDegrees(volumeType);

        try
        {
            // Phase 1: discover files
            List<DiscoveredFile> files = await WalkAsync(rootPath, degree, progress, acc, cancellationToken);
            IReadOnlyList<FolderIconDiscovery> folderIcons = await FolderIconHelper.DiscoverFolderIconsAsync(rootPath, cancellationToken);
            acc.FinalizeDiscovery();
            progress.Report(BuildProgress(acc, mode, true));

            // Get or create volume (using the shared DatabaseService context)
            WhereDidItEndContext context = DatabaseService.Instance.Context;

            Volume volume = await GetOrCreateVolumeAsync(context,
                                                         existingVolumeId,
                                                         rootPath,
                                                         name,
                                                         serialNumber,
                                                         volumeType,
                                                         description,
                                                         location,
                                                         cancellationToken);

            await ReplaceFolderIconsAsync(context, volume, folderIcons, cancellationToken);

            // Phase 2: process files (hash + DB write)
            await ProcessAsync(context,
                               volume,
                               files,
                               degree,
                               mode,
                               storeDocumentContents,
                               progress,
                               acc,
                               cancellationToken);

            return new ScanResult
            {
                Success      = true,
                Cancelled    = false,
                VolumeId     = volume.Id,
                FilesScanned = acc.FilesProcessed,
                TotalBytes   = acc.TotalBytes
            };
        }
        catch(OperationCanceledException)
        {
            return new ScanResult
            {
                Success      = false,
                Cancelled    = true,
                FilesScanned = acc.FilesProcessed,
                TotalBytes   = acc.TotalBytes
            };
        }
        catch(Exception ex)
        {
            return new ScanResult
            {
                Success      = false,
                Cancelled    = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private static (int Degree, ScanMode Mode) GetDegrees(VolumeType type) => type switch
                                                                              {
                                                                                  VolumeType.Optical
                                                                                   or VolumeType.Tape
                                                                                   or VolumeType.Floppy =>
                                                                                      (1, ScanMode.SingleThreaded),

                                                                                  VolumeType.Network => (Math.Min(4,
                                                                                                      Environment
                                                                                                         .ProcessorCount),
                                                                                                  ScanMode
                                                                                                     .MultiThreaded),

                                                                                  VolumeType.HardDrive
                                                                                   or VolumeType.SSD
                                                                                   or VolumeType.FlashDrive
                                                                                   or VolumeType.Unknown =>
                                                                                      (Environment.ProcessorCount,
                                                                                              ScanMode.MultiThreaded),

                                                                                  _ => (Environment.ProcessorCount,
                                                                                                  ScanMode
                                                                                                     .MultiThreaded)
                                                                              };

    private static async Task<List<DiscoveredFile>> WalkAsync(string                  rootPath, int degree,
                                                              IProgress<ScanProgress> progress, ProgressAccumulator acc,
                                                              CancellationToken       ct)
    {
        if(degree == 1)
        {
            // Single-threaded walk
            return await WalkSequentialAsync(rootPath, progress, acc, ct);
        }

        // Multi-threaded walk
        return await WalkParallelAsync(rootPath, degree, progress, acc, ct);
    }

    private static async Task<List<DiscoveredFile>> WalkSequentialAsync(
        string rootPath, IProgress<ScanProgress> progress, ProgressAccumulator acc, CancellationToken ct)
    {
        var results = new List<DiscoveredFile>();

        foreach(string fullPath in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var    info         = new FileInfo(fullPath);
                string relativePath = Path.GetRelativePath(rootPath, fullPath).Replace('\\', '/');
                acc.AddFileDiscovered((ulong)info.Length);
                results.Add(new DiscoveredFile(fullPath, relativePath, (ulong)info.Length));

                acc.MaybeReport(progress, () => BuildProgress(acc, ScanMode.SingleThreaded, false));
            }
            catch(UnauthorizedAccessException) {}
            catch(IOException) {}
        }

        return results;
    }

    private static async Task<List<DiscoveredFile>> WalkParallelAsync(string                  rootPath, int degree,
                                                                      IProgress<ScanProgress> progress,
                                                                      ProgressAccumulator     acc, CancellationToken ct)
    {
        var results = new ConcurrentBag<DiscoveredFile>();

        // Enumerate root-level files
        try
        {
            foreach(string fullPath in Directory.EnumerateFiles(rootPath))
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    var    info         = new FileInfo(fullPath);
                    string relativePath = Path.GetRelativePath(rootPath, fullPath).Replace('\\', '/');
                    acc.AddFileDiscovered((ulong)info.Length);
                    results.Add(new DiscoveredFile(fullPath, relativePath, (ulong)info.Length));
                }
                catch(UnauthorizedAccessException) {}
                catch(IOException) {}
            }
        }
        catch(UnauthorizedAccessException) {}

        // Enumerate subdirectories
        string[] subdirs = [];

        try
        {
            subdirs = Directory.GetDirectories(rootPath);
        }
        catch(UnauthorizedAccessException) {}

        // Fan out subdirectories across worker tasks
        await Parallel.ForEachAsync(subdirs,
                                    new ParallelOptions
                                    {
                                        MaxDegreeOfParallelism = degree,
                                        CancellationToken      = ct
                                    },
                                    async (subdir, cancellation) =>
                                    {
                                        await Task.Run(() =>
                                                       {
                                                           foreach(string fullPath in Directory.EnumerateFiles(subdir,
                                                                       "*",
                                                                       SearchOption.AllDirectories))
                                                           {
                                                               if(cancellation.IsCancellationRequested) return;

                                                               try
                                                               {
                                                                   var info = new FileInfo(fullPath);

                                                                   string relativePath = Path
                                                                      .GetRelativePath(rootPath, fullPath)
                                                                      .Replace('\\', '/');

                                                                   acc.AddFileDiscovered((ulong)info.Length);

                                                                   results.Add(new DiscoveredFile(fullPath,
                                                                                   relativePath,
                                                                                   (ulong)info.Length));
                                                               }
                                                               catch(UnauthorizedAccessException) {}
                                                               catch(IOException) {}
                                                           }
                                                       },
                                                       cancellation);
                                    });

        return results.ToList();
    }

    private async Task ProcessAsync(WhereDidItEndContext context, Volume volume, List<DiscoveredFile> files, int degree,
                                    ScanMode mode, bool storeDocumentContents,
                                    IProgress<ScanProgress> progress, ProgressAccumulator acc,
                                    CancellationToken ct)
    {
        var channel = Channel.CreateBounded<ProcessedFile>(new BoundedChannelOptions(256)
        {
            SingleWriter = false,
            SingleReader = true,
            FullMode     = BoundedChannelFullMode.Wait
        });

        // Start the DB writer task
        Task writerTask = DbWriterLoopAsync(channel.Reader, context, volume, storeDocumentContents, progress, acc, ct);

        // Start hashing worker tasks
        OrderablePartitioner<DiscoveredFile> partitioner = Partitioner.Create(files);

        Task[] workers = partitioner.GetPartitions(degree)
                                    .Select(partition => Task.Run(async () =>
                                                                  {
                                                                      using(partition)
                                                                      {
                                                                          while(partition.MoveNext())
                                                                          {
                                                                              ct.ThrowIfCancellationRequested();

                                                                              ProcessedFile result =
                                                                                  await HashFileAsync(partition.Current,
                                                                                      "",
                                                                                      progress,
                                                                                      acc,
                                                                                      mode,
                                                                                      ct);

                                                                              await channel.Writer.WriteAsync(result,
                                                                                  ct);
                                                                          }
                                                                      }
                                                                  },
                                                                  ct))
                                    .ToArray();

        // Wait for all workers to finish
        await Task.WhenAll(workers);
        channel.Writer.Complete();

        // Wait for writer to finish draining
        await writerTask;
    }

    private static async Task<ProcessedFile> HashFileAsync(DiscoveredFile          entry,    string rootPath,
                                                           IProgress<ScanProgress> progress, ProgressAccumulator acc,
                                                           ScanMode                mode,     CancellationToken ct)
    {
        var hasher   = new XxHash128();
        var buffer   = new byte[1024 * 1024]; // 1 MB
        var fileInfo = new FileInfo(entry.FullPath);

        using(var stream = new FileStream(entry.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1, true))
        {
            ulong bytesRead = 0;
            int   n;

            while((n = await stream.ReadAsync(buffer, ct)) > 0)
            {
                hasher.Append(buffer.AsSpan(0, n));
                bytesRead += (ulong)n;

                acc.AddBytesProcessed((ulong)n);

                acc.MaybeReport(progress,
                                () => new ScanProgress
                                {
                                    Mode                 = mode,
                                    CurrentFileName      = mode == ScanMode.SingleThreaded ? entry.RelativePath : null,
                                    CurrentFileBytesDone = bytesRead,
                                    CurrentFileSize      = entry.Size,
                                    AggregateBytesDone   = acc.BytesProcessed,
                                    TotalBytes           = acc.TotalBytes,
                                    FilesProcessed       = acc.FilesProcessed,
                                    TotalFiles           = acc.TotalFiles,
                                    IsDiscoveryComplete  = true
                                });
            }
        }

        byte[] hash = hasher.GetCurrentHash();

        return new ProcessedFile
        {
            FullPath     = entry.FullPath,
            RelativePath = entry.RelativePath,
            Filename     = Path.GetFileName(entry.FullPath),
            Hash         = hash,
            Size         = entry.Size,
            LastAccessed = fileInfo.LastAccessTimeUtc,
            LastModified = fileInfo.LastWriteTimeUtc,
            Created      = fileInfo.CreationTimeUtc,
            Attributes   = fileInfo.Attributes,
            Mode         = System.IO.File.GetUnixFileMode(entry.FullPath)
        };
    }

    private static async Task DbWriterLoopAsync(ChannelReader<ProcessedFile> reader, WhereDidItEndContext    context,
                                                Volume                       volume, bool storeDocumentContents,
                                                IProgress<ScanProgress> progress, ProgressAccumulator acc,
                                                CancellationToken       ct)
    {
        var           hashCache     = new Dictionary<byte[], File>(ByteArrayEqualityComparer.Instance);
        var           pendingCount  = 0;
        const int     BatchSize     = 150;
        PluginService pluginService = PluginService.Instance;

        await foreach(ProcessedFile pf in reader.ReadAllAsync(ct))
        {
            File? file;

            if(hashCache.TryGetValue(pf.Hash, out File? cachedFile))
                file = cachedFile;
            else
            {
                file = await context.Files.FirstOrDefaultAsync(f => f.Hash == pf.Hash, ct);

                if(file is null)
                {
                    file = new File
                    {
                        Hash         = pf.Hash,
                        Size         = pf.Size,
                        Type         = "",
                        MimeType     = "",
                        Information  = null,
                        VirusScanned = false,
                        FirstSeenAt  = DateTime.UtcNow,
                        SearchTextState = SearchTextState.Unknown
                    };

                    context.Files.Add(file);

                    // Analyze with plugins only for newly discovered files
                    await pluginService.AnalyzeFileAsync(pf.FullPath,
                                                         (pluginName, icon) => file.Icon           ??= icon,
                                                         (pluginName, thumbnail) => file.Thumbnail ??= thumbnail,
                                                         info =>
                                                         {
                                                             if(file.Information is not null)
                                                                 file.Information += Environment.NewLine + info;
                                                             else
                                                                 file.Information = info;
                                                         },
                                                         type =>
                                                         {
                                                             if(string.IsNullOrWhiteSpace(file.Type)) file.Type = type;
                                                         },
                                                         mimeType =>
                                                         {
                                                             if(string.IsNullOrWhiteSpace(file.MimeType))
                                                                 file.MimeType = mimeType;
                                                         },
                                                         (pluginName, exif) => file.EXIF ??= exif,
                                                         ct);
                }

                await EnsureSearchTextStateAsync(context,
                                                 pluginService,
                                                 file,
                                                 pf.FullPath,
                                                 storeDocumentContents,
                                                 ct);
                hashCache[pf.Hash] = file;
            }

            context.FileNodes.Add(new FileNode
            {
                Volume         = volume,
                File           = file,
                Filename       = pf.Filename,
                Path           = pf.RelativePath,
                Size           = pf.Size,
                LastAccessed   = pf.LastAccessed,
                LastModified   = pf.LastModified,
                Created        = pf.Created,
                BackedUp       = null,
                LastChanged    = null,
                Gid            = null,
                Uid            = null,
                Mode           = pf.Mode,
                Attributes     = pf.Attributes,
                DeviceMajor    = null,
                DeviceMinor    = null,
                UnixAttributes = 0,
                Comments       = null,
                DateAdded      = DateTime.UtcNow
            });

            pendingCount++;
            acc.IncrementFilesProcessed();

            if(pendingCount >= BatchSize)
            {
                await context.SaveChangesAsync(ct);
                pendingCount = 0;
            }

            acc.MaybeReport(progress, () => BuildProgress(acc, ScanMode.MultiThreaded, true));
        }

        if(pendingCount > 0) await context.SaveChangesAsync(ct);

        acc.MaybeReport(progress, () => BuildProgress(acc, ScanMode.MultiThreaded, true), true);
    }

    private static async Task EnsureSearchTextStateAsync(WhereDidItEndContext context, PluginService pluginService,
                                                         File file, string fullPath, bool storeDocumentContents,
                                                         CancellationToken ct)
    {
        if(!storeDocumentContents)
        {
            if(file.SearchText is null && file.SearchTextState == SearchTextState.Unknown)
                file.SearchTextState = SearchTextState.SkippedBySetting;

            return;
        }

        if(file.SearchTextState == SearchTextState.Stored && file.SearchText is not null) return;

        if(file.SearchText is null)
            file.SearchText = await context.FileSearchTexts.FirstOrDefaultAsync(st => st.FileId == file.Id, ct);

        if(file.SearchText is not null && file.SearchTextState == SearchTextState.Stored) return;

        SearchTextExtractionResult? extracted = await pluginService.ExtractSearchTextAsync(fullPath, ct);

        if(extracted is null)
        {
            file.SearchTextState = SearchTextState.NotSupported;
            return;
        }

        SearchTextExtractionResult extractedResult = extracted;

        try
        {
            FileSearchText searchText = file.SearchText ?? new FileSearchText
            {
                File = file
            };

            searchText.Text              = extractedResult.Text;
            searchText.CharacterCount    = extractedResult.Text.Length;
            searchText.ExtractedAtUtc    = DateTime.UtcNow;
            searchText.ExtractorPluginId = extractedResult.ExtractorPluginId.ToString();
            searchText.WasTruncated      = extractedResult.WasTruncated;

            if(file.SearchText is null)
            {
                file.SearchText = searchText;
                context.FileSearchTexts.Add(searchText);
            }

            file.SearchTextState = SearchTextState.Stored;
        }
        catch
        {
            file.SearchTextState = SearchTextState.Failed;
        }
    }

    private static async Task<Volume> GetOrCreateVolumeAsync(WhereDidItEndContext context, int? existingVolumeId,
                                                             string rootPath, string name, string? serialNumber,
                                                             VolumeType type, string? description, string? location,
                                                             CancellationToken ct)
    {
        byte[]? volumeIcon = await VolumeIconHelper.ResolveVolumeIconAsync(rootPath, ct);
        Volume volume;

        if(existingVolumeId.HasValue)
        {
            volume = (await context.Volumes.FindAsync(new object[]
                                                      {
                                                          existingVolumeId.Value
                                                      },
                                                      ct))!;

            // Full-replace: delete all existing FileNodes for this volume
            await context.FileNodes.Where(fn => fn.VolumeId == volume.Id).ExecuteDeleteAsync(ct);

            if(!string.IsNullOrWhiteSpace(description)) volume.Description = description;
            if(!string.IsNullOrWhiteSpace(location)) volume.Location       = location;
            volume.Type        = type;
            volume.LastScanned = DateTime.UtcNow;
            if(volumeIcon != null) volume.Icon = volumeIcon;
        }
        else
        {
            volume = new Volume
            {
                Name           = name,
                SerialNumber   = serialNumber,
                LastMountPoint = rootPath,
                Icon           = volumeIcon,
                Type           = type,
                Description    = description,
                Location       = location,
                LastScanned    = DateTime.UtcNow
            };

            context.Volumes.Add(volume);
        }

        await context.SaveChangesAsync(ct);

        return volume;
    }

    private static async Task ReplaceFolderIconsAsync(WhereDidItEndContext context, Volume volume,
                                                      IReadOnlyList<FolderIconDiscovery> folderIcons,
                                                      CancellationToken ct)
    {
        await context.FolderIcons.Where(fi => fi.VolumeId == volume.Id).ExecuteDeleteAsync(ct);

        if(folderIcons.Count == 0) return;

        foreach(FolderIconDiscovery icon in folderIcons)
        {
            context.FolderIcons.Add(new FolderIcon
            {
                VolumeId     = volume.Id,
                RelativePath = icon.RelativePath,
                Icon         = icon.IconBytes
            });
        }

        await context.SaveChangesAsync(ct);
    }

    private static ScanProgress BuildProgress(ProgressAccumulator acc, ScanMode mode, bool isDiscoveryComplete) => new()
    {
        IsDiscoveryComplete  = isDiscoveryComplete,
        FilesDiscovered      = acc.FilesDiscovered,
        BytesDiscovered      = 0,
        FilesProcessed       = acc.FilesProcessed,
        TotalFiles           = acc.TotalFiles,
        TotalBytes           = acc.TotalBytes,
        CurrentFileName      = null,
        CurrentFileBytesDone = 0,
        CurrentFileSize      = 0,
        AggregateBytesDone   = acc.BytesProcessed,
        Mode                 = mode
    };

    internal record DiscoveredFile(string FullPath, string RelativePath, ulong Size);

    internal record ProcessedFile
    {
        public required string         FullPath     { get; init; }
        public required string         RelativePath { get; init; }
        public required string         Filename     { get; init; }
        public required byte[]         Hash         { get; init; }
        public required ulong          Size         { get; init; }
        public          DateTime?      LastAccessed { get; init; }
        public          DateTime?      LastModified { get; init; }
        public          DateTime?      Created      { get; init; }
        public          UnixFileMode   Mode         { get; init; }
        public          FileAttributes Attributes   { get; init; }
    }
}
