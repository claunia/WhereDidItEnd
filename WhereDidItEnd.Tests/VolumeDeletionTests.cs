using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using Xunit;
using DbFile = WhereDidItEnd.Database.Models.File;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

public class VolumeDeletionTests
{
    [Fact]
    public async Task RemovingVolumeDeletesItsFileNodesButLeavesSharedFileRows()
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

        try
        {
            DbContextOptions<WhereDidItEndContext> options =
                new DbContextOptionsBuilder<WhereDidItEndContext>().UseSqlite($"Data Source={path}").Options;

            await using (var context = new WhereDidItEndContext(options))
            {
                await context.Database.EnsureCreatedAsync();

                var file = new DbFile
                {
                    Hash = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15],
                    Size = 1024,
                    Type = "Text",
                    MimeType = "text/plain"
                };

                var volume = new Volume
                {
                    Name          = "Backup",
                    LastMountPoint = "/mnt/backup",
                    LastScanned    = DateTime.UtcNow,
                    Type          = VolumeType.SSD
                };

                context.Files.Add(file);
                context.Volumes.Add(volume);
                context.FileNodes.Add(new FileNode
                {
                    Volume   = volume,
                    File     = file,
                    Filename = "notes.txt",
                    Path     = "docs/notes.txt",
                    Size     = 1024
                });

                await context.SaveChangesAsync();

                context.Volumes.Remove(volume);
                await context.SaveChangesAsync();
            }

            await using var verify = new WhereDidItEndContext(new DbContextOptionsBuilder<WhereDidItEndContext>().UseSqlite($"Data Source={path}").Options);

            List<Volume> volumes = await verify.Volumes.ToListAsync();
            List<FileNode> fileNodes = await verify.FileNodes.ToListAsync();
            List<DbFile> files = await verify.Files.ToListAsync();

            Assert.Empty(volumes);
            Assert.Empty(fileNodes);
            Assert.Single(files);
        }
        finally
        {
            if(File.Exists(path)) File.Delete(path);
        }
    }
}
