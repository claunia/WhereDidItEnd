namespace WhereDidItEnd.Services;

public sealed class FileLogger
{
    private static   FileLogger? _instance;
    private readonly object      _lock = new();
    private          string?     _logFilePath;

    private FileLogger() {}

    public static FileLogger Instance => _instance ??= new FileLogger();

    private string LogFilePath
    {
        get
        {
            if(_logFilePath != null) return _logFilePath;

            string logDir = AppDataService.Instance.GetSubdirectory("Logs");
            _logFilePath = Path.Combine(logDir, "magic-update.log");

            return _logFilePath;
        }
    }

    public void Log(string message)
    {
        try
        {
            lock(_lock)
            {
                var line = $"{DateTime.UtcNow:O} {message}";
                File.AppendAllText(LogFilePath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Swallow all logging errors — never crash the app over a log write failure
        }
    }

    public void LogException(string context, Exception ex)
    {
        Log($"[{context}] {ex.GetType().Name}: {ex.Message}");
    }
}