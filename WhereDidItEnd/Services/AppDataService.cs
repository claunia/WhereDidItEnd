namespace WhereDidItEnd.Services;

public sealed class AppDataService
{
    private static AppDataService? _instance;
    private        string?         _rootDirectory;

    private AppDataService() {}

    public static AppDataService Instance => _instance ??= new AppDataService();

    public string RootDirectory
    {
        get
        {
            if(_rootDirectory != null) return _rootDirectory;

            _rootDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                          "WhereDidItEnd");

            Directory.CreateDirectory(_rootDirectory);

            return _rootDirectory;
        }
    }

    public string GetSubdirectory(string name)
    {
        string path = Path.Combine(RootDirectory, name);
        Directory.CreateDirectory(path);

        return path;
    }
}