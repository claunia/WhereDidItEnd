using System.Text.Json;
using System.Text.Json.Serialization;
using WhereDidItEnd.Models;

namespace WhereDidItEnd.Services;

public sealed class SettingsService
{
    private static SettingsService? _instance;

    private readonly string _settingsPath;

    private AppSettings _current = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public SettingsService() : this(Path.Combine(AppDataService.Instance.RootDirectory, "settings.json")) {}

    public SettingsService(string settingsPath)
    {
        _settingsPath = settingsPath;
    }

    public static SettingsService Instance => _instance ??= new SettingsService();

    public AppSettings Current => _current;

    public string SettingsPath => _settingsPath;

    public AppSettings Load()
    {
        if(!File.Exists(_settingsPath))
        {
            _current = new AppSettings();
            return _current;
        }

        try
        {
            string       json   = File.ReadAllText(_settingsPath);
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);

            _current = Normalize(loaded);
        }
        catch(JsonException)
        {
            _current = new AppSettings();
        }
        catch(IOException)
        {
            _current = new AppSettings();
        }
        catch(UnauthorizedAccessException)
        {
            _current = new AppSettings();
        }

        return _current;
    }

    public async Task<AppSettings> LoadAsync()
    {
        return await Task.FromResult(Load());
    }

    public async Task SaveAsync(AppSettings settings)
    {
        _current = Normalize(settings);

        string? directory = Path.GetDirectoryName(_settingsPath);
        if(!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        await using FileStream stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, _current, JsonOptions);
    }

    private static AppSettings Normalize(AppSettings? settings)
    {
        if(settings is null) return new AppSettings();

        if(!Enum.IsDefined(settings.ThemeMode)) settings.ThemeMode = ThemeMode.System;

        return settings;
    }
}
