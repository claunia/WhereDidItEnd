using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Singleton service orchestrating magic database download, caching, and refresh.
/// </summary>
public sealed class MagicDatabaseService : IDisposable
{
    private static   MagicDatabaseService? _instance;
    private readonly SemaphoreSlim         _initSemaphore = new(1);
    private volatile MagicDatabase?        _database;
    private          Task?                 _initTask;
    private          PeriodicTimer?        _updateCheckTimer;

    private MagicDatabaseService() {}

    public static MagicDatabaseService Instance => _instance ??= new MagicDatabaseService();

    public void Dispose()
    {
        _updateCheckTimer?.Dispose();
        _initSemaphore?.Dispose();
    }

    public async Task<MagicDatabase> GetDatabaseAsync(CancellationToken ct)
    {
        // Return cached database if already loaded
        if(_database != null) return _database;

        // Ensure initialization happens exactly once
        await _initSemaphore.WaitAsync(ct);

        try
        {
            if(_database != null) return _database;

            if(_initTask == null) _initTask = InitializeDatabaseAsync(ct);

            await _initTask;

            return _database ?? MagicDatabase.Empty;
        }
        finally
        {
            _initSemaphore.Release();
        }
    }

    private async Task InitializeDatabaseAsync(CancellationToken ct)
    {
        string     magicDir = AppDataService.Instance.GetSubdirectory("Magic");
        FileLogger logger   = FileLogger.Instance;

        try
        {
            string magdirPath = Path.Combine(magicDir, "Magdir");

            // If magic files exist, load them; otherwise leave database empty for now
            if(Directory.Exists(magdirPath))
            {
                logger.Log("Loading magic database from Magdir");
                _database = MagicDatabase.LoadFromMagdir(magdirPath, logger);
            }
            else
            {
                logger.Log("Magdir not found, using empty database (will download on background update)");
                _database = MagicDatabase.Empty;
            }
        }
        catch(Exception ex)
        {
            logger.LogException("MagicDatabaseService.InitializeDatabaseAsync", ex);
            _database = MagicDatabase.Empty;
        }
    }

    public async Task StartBackgroundUpdateCheckAsync(CancellationToken ct)
    {
        try
        {
            string     magicDir = AppDataService.Instance.GetSubdirectory("Magic");
            FileLogger logger   = FileLogger.Instance;

            logger.Log("MagicDatabaseService starting background update check");

            // Check on startup: if no local copy or >24h old, download
            if(!HasRecentMagicDatabase(magicDir))
            {
                logger.Log("Magic database missing or outdated, attempting download");

                bool success = await MagicUpdateDownloader.DownloadAndExtractAsync(magicDir, logger, ct);

                if(success)
                {
                    WriteLastUpdateTimestamp(magicDir);

                    // Reload the database
                    string magdirPath                          = Path.Combine(magicDir, "Magdir");
                    if(Directory.Exists(magdirPath)) _database = MagicDatabase.LoadFromMagdir(magdirPath, logger);
                }
            }
            else
                logger.Log("Magic database is recent, skipping download");

            // Start periodic timer to check every hour
            _updateCheckTimer = new PeriodicTimer(TimeSpan.FromHours(1));
            _                 = RunPeriodicUpdateCheckAsync(ct);
        }
        catch(Exception ex)
        {
            FileLogger.Instance.LogException("MagicDatabaseService.StartBackgroundUpdateCheckAsync", ex);
        }
    }

    private async Task RunPeriodicUpdateCheckAsync(CancellationToken ct)
    {
        string     magicDir = AppDataService.Instance.GetSubdirectory("Magic");
        FileLogger logger   = FileLogger.Instance;

        try
        {
            while(await _updateCheckTimer!.WaitForNextTickAsync(ct))
            {
                if(!HasRecentMagicDatabase(magicDir))
                {
                    logger.Log("Periodic check: magic database outdated, attempting download");

                    bool success = await MagicUpdateDownloader.DownloadAndExtractAsync(magicDir, logger, ct);

                    if(success)
                    {
                        WriteLastUpdateTimestamp(magicDir);
                        string magdirPath                          = Path.Combine(magicDir, "Magdir");
                        if(Directory.Exists(magdirPath)) _database = MagicDatabase.LoadFromMagdir(magdirPath, logger);
                    }
                }
            }
        }
        catch(OperationCanceledException)
        {
            // Expected on shutdown
        }
        catch(Exception ex)
        {
            logger.LogException("MagicDatabaseService.RunPeriodicUpdateCheckAsync", ex);
        }
    }

    private bool HasRecentMagicDatabase(string magicDir)
    {
        string lastUpdatePath = Path.Combine(magicDir, "last-update.txt");
        string magdirPath     = Path.Combine(magicDir, "Magdir");

        // No Magdir = needs download
        if(!Directory.Exists(magdirPath)) return false;

        // No timestamp = needs update
        if(!File.Exists(lastUpdatePath)) return false;

        try
        {
            string timestamp = File.ReadAllText(lastUpdatePath).Trim();

            if(!DateTimeOffset.TryParse(timestamp, out DateTimeOffset lastUpdate)) return false;

            // Check if older than 24 hours
            TimeSpan age = DateTimeOffset.UtcNow - lastUpdate;

            return age < TimeSpan.FromHours(24);
        }
        catch
        {
            return false;
        }
    }

    private void WriteLastUpdateTimestamp(string magicDir)
    {
        try
        {
            string lastUpdatePath = Path.Combine(magicDir, "last-update.txt");
            var    timestamp      = DateTimeOffset.UtcNow.ToString("O");
            File.WriteAllText(lastUpdatePath, timestamp);
        }
        catch
        {
            // Ignore timestamp write errors
        }
    }
}