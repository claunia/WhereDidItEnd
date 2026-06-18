namespace WhereDidItEnd.Models;

public sealed class AppSettings
{
    public ThemeMode ThemeMode { get; set; } = ThemeMode.System;

    public bool StoreDocumentContentsByDefault { get; set; }
}
