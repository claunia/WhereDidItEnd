using System.IO.Compression;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

internal static class MagicUpdateDownloader
{
    private const           string     MagicZipUrl = "https://github.com/file/file/archive/refs/heads/master.zip";
    private static readonly HttpClient HttpClient  = new();

    internal static async Task<bool> DownloadAndExtractAsync(string            targetDirectory, FileLogger logger,
                                                             CancellationToken ct)
    {
        try
        {
            string tempZipPath = Path.Combine(targetDirectory, "download.zip.tmp");

            logger.Log("Starting download from " + MagicZipUrl);

            // Stream the zip to disk
            using(HttpResponseMessage response =
                  await HttpClient.GetAsync(MagicZipUrl, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                response.EnsureSuccessStatusCode();

                using(Stream contentStream = await response.Content.ReadAsStreamAsync(ct))
                {
                    using(FileStream fileStream = File.Create(tempZipPath))
                    {
                        await contentStream.CopyToAsync(fileStream, 81920, ct);
                    }
                }
            }

            logger.Log("Download complete, extracting magic files...");

            // Extract only magic/Magdir/* files
            string stagingDir = Path.Combine(targetDirectory, ".staging");
            if(Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true);
            Directory.CreateDirectory(stagingDir);

            using(ZipArchive archive = ZipFile.OpenRead(tempZipPath))
            {
                var extractedCount = 0;

                foreach(ZipArchiveEntry entry in archive.Entries)
                {
                    // Match entries ending with magic/Magdir/<filename>
                    // GitHub zip structure: file-master/magic/Magdir/<filename>
                    // Match by suffix to avoid hardcoding "file-master"
                    string[] parts = entry.FullName.Split('/', 2);

                    if(parts.Length != 2) continue;

                    string remainder = parts[1];

                    if(!remainder.StartsWith("magic/Magdir/", StringComparison.Ordinal)) continue;

                    // Skip the magic/Magdir/ prefix to get the filename
                    string filename = remainder["magic/Magdir/".Length..];

                    // Skip if this is a directory entry (ends with /)
                    if(entry.FullName.EndsWith("/", StringComparison.Ordinal)) continue;

                    string outputPath = Path.Combine(stagingDir, filename);

                    // Ensure subdirectory exists (though Magdir is flat)
                    string? outputDir = Path.GetDirectoryName(outputPath);
                    if(outputDir != null) Directory.CreateDirectory(outputDir);

                    entry.ExtractToFile(outputPath, true);
                    extractedCount++;
                }

                logger.Log($"Extracted {extractedCount} magic files");

                if(extractedCount == 0)
                {
                    logger.Log("ERROR: No magic files extracted from zip");

                    return false;
                }
            }

            // Move staging to final location
            string magdirPath = Path.Combine(targetDirectory, "Magdir");
            if(Directory.Exists(magdirPath)) Directory.Delete(magdirPath, true);

            Directory.Move(stagingDir, magdirPath);

            logger.Log("Magic database update successful");

            return true;
        }
        catch(OperationCanceledException)
        {
            logger.Log("Download cancelled");

            return false;
        }
        catch(Exception ex)
        {
            logger.LogException("MagicUpdateDownloader.DownloadAndExtractAsync", ex);

            return false;
        }
        finally
        {
            // Clean up temp zip file
            try
            {
                string tempZipPath = Path.Combine(targetDirectory, "download.zip.tmp");
                if(File.Exists(tempZipPath)) File.Delete(tempZipPath);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }
}