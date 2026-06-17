using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using File = System.IO.File;

namespace WhereDidItEnd.Services;

public sealed class DatabaseService
{
    public enum OpenResult
    {
        Success,
        NotSqlite,
        NotOurDocument,
        TooNew,
        PendingMigrations
    }

    private static DatabaseService? _instance;

    private WhereDidItEndContext? _context;

    private DatabaseService() {}
    public static DatabaseService Instance => _instance ??= new DatabaseService();

    public bool    IsOpen   => _context is not null;
    public string? FilePath { get; private set; }

    public WhereDidItEndContext Context => _context ?? throw new InvalidOperationException("No database open.");

    public event EventHandler? DatabaseStateChanged;

    public async Task CreateNewAsync(string path)
    {
        Close();

        if(File.Exists(path))
        {
            SqliteConnection.ClearPool(new SqliteConnection($"Data Source={path}"));
            File.Delete(path);
        }

        DbContextOptions<WhereDidItEndContext> options = BuildOptions(path);
        var                                    context = new WhereDidItEndContext(options);
        await ApplyAllMigrationsAsync(context);

        _context = context;
        FilePath = path;
        DatabaseStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<OpenResult> ValidateAndPrepareOpenAsync(string path)
    {
        if(!await IsSqliteFileAsync(path)) return OpenResult.NotSqlite;

        DbContextOptions<WhereDidItEndContext> options = BuildOptions(path);
        using var                              probe   = new WhereDidItEndContext(options);

        if(!await HasDocumentMarkerAsync(probe)) return OpenResult.NotOurDocument;

        return await CompareMigrationsAsync(probe);
    }

    public async Task OpenAsync(string path)
    {
        Close();
        DbContextOptions<WhereDidItEndContext> options = BuildOptions(path);
        _context = new WhereDidItEndContext(options);
        FilePath = path;
        DatabaseStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task UpgradeAndOpenAsync(string path)
    {
        Close();
        DbContextOptions<WhereDidItEndContext> options = BuildOptions(path);
        var                                    context = new WhereDidItEndContext(options);
        await ApplyAllMigrationsAsync(context);
        _context = context;
        FilePath = path;
        DatabaseStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Close()
    {
        if(_context is null) return;

        string connectionString = _context.Database.GetDbConnection().ConnectionString;
        _context.Dispose();
        _context = null;
        FilePath = null;

        SqliteConnection.ClearPool(new SqliteConnection(connectionString));
        DatabaseStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static async Task<bool> IsSqliteFileAsync(string path)
    {
        if(!File.Exists(path)) return false;
        var header = new byte[16];

        try
        {
            using FileStream stream = File.OpenRead(path);

            if(stream.Length < 16) return false;
            int read = await stream.ReadAsync(header, 0, 16);

            if(read < 16) return false;

            return Encoding.ASCII.GetString(header) == "SQLite format 3\0";
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> HasDocumentMarkerAsync(WhereDidItEndContext context)
    {
        try
        {
            if(!await context.Database.CanConnectAsync()) return false;

            DocumentInfo? marker = await context.DocumentInfos.AsNoTracking()
                                                .FirstOrDefaultAsync(d => d.ApplicationId == "WhereDidItEnd");

            return marker is not null;
        }
        catch(SqliteException)
        {
            return false;
        }
    }

    private static async Task<OpenResult> CompareMigrationsAsync(WhereDidItEndContext context)
    {
        var known   = context.Database.GetMigrations().ToHashSet();
        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToHashSet();
        var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

        var unknownApplied = applied.Except(known).ToList();

        if(unknownApplied.Count > 0) return OpenResult.TooNew;

        if(pending.Count > 0) return OpenResult.PendingMigrations;

        return OpenResult.Success;
    }

    private static async Task ApplyAllMigrationsAsync(WhereDidItEndContext context)
    {
        await context.Database.MigrateAsync();

        List<string> pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

        if(pending.Count > 0)
            throw new InvalidOperationException($"Could not apply all database migrations. Pending: {string.Join(", ", pending)}");
    }

    private static DbContextOptions<WhereDidItEndContext> BuildOptions(string path) =>
        new DbContextOptionsBuilder<WhereDidItEndContext>().UseSqlite($"Data Source={path}").Options;
}
