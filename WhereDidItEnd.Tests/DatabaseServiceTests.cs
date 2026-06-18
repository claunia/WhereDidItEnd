using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using WhereDidItEnd.Database;
using WhereDidItEnd.Services;
using Xunit;
using File = System.IO.File;

namespace WhereDidItEnd.Tests;

[Collection("DatabaseSequential")]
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
            Assert.Equal(1, await ExecuteScalarAsync<long>(context, """
                                                             SELECT COUNT(*)
                                                             FROM sqlite_master
                                                             WHERE type = 'table' AND name = 'FileSearchTextsFts'
                                                             """));
        }
        finally
        {
            DatabaseService.Instance.Close();

            if(File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task CreateNewAsync_CreatesWorkingFullTextIndexAndTriggers()
    {
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wde");

        try
        {
            await DatabaseService.Instance.CreateNewAsync(path);
            WhereDidItEndContext context = DatabaseService.Instance.Context;

            var file = new Database.Models.File
            {
                Hash            = Enumerable.Repeat((byte)5, 16).ToArray(),
                Size            = 42,
                Type            = "Text document",
                MimeType        = "text/plain",
                SearchTextState = SearchTextState.Stored,
                SearchText      = new Database.Models.FileSearchText
                {
                    Text              = "first content body",
                    CharacterCount    = "first content body".Length,
                    ExtractedAtUtc    = DateTime.UtcNow,
                    ExtractorPluginId = Guid.NewGuid().ToString(),
                    WasTruncated      = false
                }
            };

            context.Files.Add(file);
            await context.SaveChangesAsync();

            Assert.Equal(1, await ExecuteScalarAsync<long>(context, """
                                                             SELECT COUNT(*)
                                                             FROM "FileSearchTextsFts"
                                                             WHERE "FileSearchTextsFts" MATCH 'content'
                                                             """));

            file.SearchText!.Text = "updated words";
            file.SearchText.CharacterCount = file.SearchText.Text.Length;
            await context.SaveChangesAsync();

            Assert.Equal(0, await ExecuteScalarAsync<long>(context, """
                                                             SELECT COUNT(*)
                                                             FROM "FileSearchTextsFts"
                                                             WHERE "FileSearchTextsFts" MATCH 'content'
                                                             """));
            Assert.Equal(1, await ExecuteScalarAsync<long>(context, """
                                                             SELECT COUNT(*)
                                                             FROM "FileSearchTextsFts"
                                                             WHERE "FileSearchTextsFts" MATCH 'updated'
                                                             """));

            context.FileSearchTexts.Remove(file.SearchText);
            await context.SaveChangesAsync();

            Assert.Equal(0, await ExecuteScalarAsync<long>(context, """
                                                             SELECT COUNT(*)
                                                             FROM "FileSearchTextsFts"
                                                             WHERE "FileSearchTextsFts" MATCH 'updated'
                                                             """));
        }
        finally
        {
            DatabaseService.Instance.Close();

            if(File.Exists(path)) File.Delete(path);
        }
    }

    private static async Task<T> ExecuteScalarAsync<T>(WhereDidItEndContext context, string sql)
    {
        SqliteConnection connection = (SqliteConnection)context.Database.GetDbConnection();
        bool mustClose = connection.State != System.Data.ConnectionState.Open;

        if(mustClose) await connection.OpenAsync();

        try
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            object? result = await command.ExecuteScalarAsync();
            return (T)Convert.ChangeType(result!, typeof(T))!;
        }
        finally
        {
            if(mustClose) await connection.CloseAsync();
        }
    }
}
