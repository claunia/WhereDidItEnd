using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Services;
using Xunit;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

public sealed class DatabaseServiceTests
{
    [Fact]
    public async Task CreateNewAsync_AppliesAllKnownMigrationsImmediately()
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");

        try
        {
            await DatabaseService.Instance.CreateNewAsync(path);
            DatabaseService.Instance.Close();

            DbContextOptions<WhereDidItEndContext> options =
                new DbContextOptionsBuilder<WhereDidItEndContext>().UseSqlite($"Data Source={path}").Options;

            await using var context = new WhereDidItEndContext(options);

            List<string> pending = (await context.Database.GetPendingMigrationsAsync()).ToList();
            List<string> known = context.Database.GetMigrations().ToList();
            List<string> applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

            Assert.Empty(pending);
            Assert.NotEmpty(known);
            Assert.Equal(known.OrderBy(m => m), applied.OrderBy(m => m));
            Assert.True(await context.DocumentInfos.AnyAsync(d => d.ApplicationId == "WhereDidItEnd"));
            Assert.Equal(0, await context.FolderIcons.CountAsync());
        }
        finally
        {
            DatabaseService.Instance.Close();

            if(File.Exists(path)) File.Delete(path);
        }
    }
}
