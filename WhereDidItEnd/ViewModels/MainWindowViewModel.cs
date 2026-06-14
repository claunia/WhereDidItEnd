using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using WhereDidItEnd.Views;
using File = System.IO.File;

namespace WhereDidItEnd.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string breadcrumb = "Photos / Vacation 2024";
    [ObservableProperty]
    private ObservableCollection<FileItem> currentFiles;
    [ObservableProperty]
    private bool isDarkMode;
    [ObservableProperty]
    private bool isDatabaseOpen;
    [ObservableProperty]
    private FileItem? selectedFile;
    [ObservableProperty]
    private MediaVolume? selectedVolume;
    [ObservableProperty]
    private ObservableCollection<MediaVolume> volumes;
    [ObservableProperty]
    private string windowTitle = "WhereDidItEnd";

    public MainWindowViewModel()
    {
        DatabaseService.Instance.DatabaseStateChanged += OnDatabaseStateChanged;
        OnDatabaseStateChanged(null, EventArgs.Empty);

        Volumes = new ObservableCollection<MediaVolume>
        {
            new()
            {
                Id         = "1",
                Name       = "External Drive",
                Icon       = "💾",
                Size       = "2.5 TB",
                IsExpanded = true,
                Children = new ObservableCollection<MediaVolume>
                {
                    new()
                    {
                        Id         = "1-1",
                        Name       = "Photos",
                        Icon       = "🖼️",
                        Size       = "850 GB",
                        IsExpanded = true,
                        Children = new ObservableCollection<MediaVolume>
                        {
                            new()
                            {
                                Id   = "1-1-1",
                                Name = "Vacation 2024",
                                Icon = "📁",
                                Size = "120 GB"
                            },
                            new()
                            {
                                Id   = "1-1-2",
                                Name = "Family Events",
                                Icon = "📁",
                                Size = "95 GB"
                            }
                        }
                    },
                    new()
                    {
                        Id   = "1-2",
                        Name = "Videos",
                        Icon = "🎬",
                        Size = "1.2 TB"
                    }
                }
            },
            new()
            {
                Id   = "2",
                Name = "Desktop Backup",
                Icon = "🖥️",
                Size = "1.8 TB"
            },
            new()
            {
                Id   = "3",
                Name = "Cloud Archive",
                Icon = "☁️",
                Size = "5.2 TB"
            }
        };

        CurrentFiles = new ObservableCollection<FileItem>
        {
            new()
            {
                Id       = "f1",
                Name     = "IMG_20240615_120534.jpg",
                Type     = "file",
                Size     = "4.2 MB",
                Modified = "2024-06-15",
                Icon     = "🖼️"
            },
            new()
            {
                Id       = "f2",
                Name     = "IMG_20240615_120547.jpg",
                Type     = "file",
                Size     = "3.8 MB",
                Modified = "2024-06-15",
                Icon     = "🖼️"
            },
            new()
            {
                Id       = "f3",
                Name     = "IMG_20240615_130012.jpg",
                Type     = "file",
                Size     = "5.1 MB",
                Modified = "2024-06-15",
                Icon     = "🖼️"
            },
            new()
            {
                Id       = "f4",
                Name     = "Screenshot_20240614.png",
                Type     = "file",
                Size     = "1.2 MB",
                Modified = "2024-06-14",
                Icon     = "🖼️"
            },
            new()
            {
                Id       = "f5",
                Name     = "Subfolder",
                Type     = "folder",
                Size     = "256 MB",
                Modified = "2024-06-15",
                Icon     = "📁"
            }
        };

        SelectedFile = CurrentFiles[0];
    }

    private void OnDatabaseStateChanged(object? sender, EventArgs e)
    {
        IsDatabaseOpen = DatabaseService.Instance.IsOpen;

        WindowTitle = IsDatabaseOpen
                          ? $"WhereDidItEnd - {Path.GetFileName(DatabaseService.Instance.FilePath)}"
                          : "WhereDidItEnd";

        if(IsDatabaseOpen) _ = RefreshVolumesAsync();
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        if(Application.Current is {} app) app.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    private static TopLevel? GetTopLevel() =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: {} window }
            ? window
            : null;

    [RelayCommand]
    public void ToggleVolume(MediaVolume volume)
    {
        volume.IsExpanded = !volume.IsExpanded;
    }

    [RelayCommand]
    public void SelectVolume(MediaVolume volume)
    {
        SelectedVolume = volume;
        SelectedFile   = null;
    }

    [RelayCommand]
    public void SelectFile(FileItem file)
    {
        SelectedFile = file;
    }

    [RelayCommand]
    public void ToggleDarkMode()
    {
        IsDarkMode = !IsDarkMode;
    }

    [RelayCommand]
    public async Task NewDatabaseAsync()
    {
        TopLevel? topLevel = GetTopLevel();

        if(topLevel?.StorageProvider is not {} storage) return;

        IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title             = "Create New WhereDidItEnd Document",
            DefaultExtension  = "wde",
            SuggestedFileName = "Untitled",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("WhereDidItEnd Document")
                {
                    Patterns = new[]
                    {
                        "*.wde"
                    }
                }
            }
        });

        if(file is null) return;

        string? path = file.TryGetLocalPath();

        if(path is null) return;

        if(File.Exists(path))
        {
            bool confirmed =
                await DialogService.ShowYesNoAsync("Overwrite File?",
                                                   $"\"{Path.GetFileName(path)}\" already exists. Overwrite it?");

            if(!confirmed) return;
        }

        try
        {
            await DatabaseService.Instance.CreateNewAsync(path);
        }
        catch(Exception ex)
        {
            await DialogService.ShowErrorAsync("Could Not Create Document", ex.Message);
        }
    }

    [RelayCommand]
    public async Task OpenDatabaseAsync()
    {
        TopLevel? topLevel = GetTopLevel();

        if(topLevel?.StorageProvider is not {} storage) return;

        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title         = "Open WhereDidItEnd Document",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("WhereDidItEnd Document")
                {
                    Patterns = new[]
                    {
                        "*.wde"
                    }
                },
                FilePickerFileTypes.All
            }
        });

        IStorageFile? file = files.Count > 0 ? files[0] : null;

        if(file is null) return;

        string? path = file.TryGetLocalPath();

        if(path is null) return;

        DatabaseService.OpenResult result = await DatabaseService.Instance.ValidateAndPrepareOpenAsync(path);

        switch(result)
        {
            case DatabaseService.OpenResult.NotSqlite:
                await DialogService.ShowErrorAsync("Invalid File", "This file is not a valid SQLite database.");

                return;

            case DatabaseService.OpenResult.NotOurDocument:
                await DialogService.ShowErrorAsync("Not a WhereDidItEnd Document",
                                                   "This file is not one of our documents.");

                return;

            case DatabaseService.OpenResult.TooNew:
                await DialogService.ShowErrorAsync("Document Too New",
                                                   "This document was created by a newer version of WhereDidItEnd and cannot be opened.");

                return;

            case DatabaseService.OpenResult.PendingMigrations:
                bool upgrade = await DialogService.ShowYesNoAsync("Upgrade Document?",
                                                                  "This document needs to be updated. Once updated, older versions of " +
                                                                  "WhereDidItEnd won't be able to open it. Continue?");

                if(!upgrade) return;
                await DatabaseService.Instance.UpgradeAndOpenAsync(path);

                return;

            case DatabaseService.OpenResult.Success:
                await DatabaseService.Instance.OpenAsync(path);

                return;
        }
    }

    [RelayCommand]
    public void CloseDatabase()
    {
        DatabaseService.Instance.Close();
    }

    [RelayCommand]
    public async Task ScanFolderAsync()
    {
        TopLevel? topLevel = GetTopLevel();

        if(topLevel?.StorageProvider is not {} storage) return;

        IReadOnlyList<IStorageFolder> folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title         = "Select Folder to Scan",
            AllowMultiple = false
        });

        IStorageFolder? folder = folders.Count > 0 ? folders[0] : null;

        if(folder is null) return;

        string? path = folder.TryGetLocalPath();

        if(path is null) return;

        var dialog = new ScanDialog
        {
            DataContext = new ScanDialogViewModel(path)
        };

        if(topLevel is Window owner) await dialog.ShowDialog(owner);

        // Refresh volumes after dialog closes
        if(DatabaseService.Instance.IsOpen) await RefreshVolumesAsync();
    }

    private async Task RefreshVolumesAsync()
    {
        WhereDidItEndContext context = DatabaseService.Instance.Context;

        List<Volume> dbVolumes = await context.Volumes.Include(v => v.FileNodes).ToListAsync();

        var refreshed = new ObservableCollection<MediaVolume>();

        foreach(Volume v in dbVolumes)
        {
            var totalSize = (ulong)v.FileNodes.Sum(fn => (long)fn.Size);

            refreshed.Add(new MediaVolume
            {
                Id   = v.Id.ToString(),
                Name = v.Name,
                Icon = "💾",
                Size = FormatBytes(totalSize)
            });
        }

        Volumes = refreshed;
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] sizes =
        {
            "B", "KB", "MB", "GB", "TB"
        };

        double len   = bytes;
        var    order = 0;

        while(len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }
}