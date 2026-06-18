using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;
using WhereDidItEnd.Views;
using File = System.IO.File;

namespace WhereDidItEnd.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<VolumeTreeNode> breadcrumbTrail = new();

    [ObservableProperty]
    private ObservableCollection<FileItem> currentFiles = new();

    [ObservableProperty]
    private bool isDatabaseOpen;

    [ObservableProperty]
    private FileItem? selectedFile;

    [ObservableProperty]
    private VolumeTreeNode? selectedNode;

    [ObservableProperty]
    private ObservableCollection<VolumeTreeNode> volumes = new();

    public NotificationService Notifications { get; } = new();

    [ObservableProperty]
    private string windowTitle = "WhereDidItEnd";

    public MainWindowViewModel()
    {
        DatabaseService.Instance.DatabaseStateChanged += OnDatabaseStateChanged;
        OnDatabaseStateChanged(null, EventArgs.Empty);
    }

    public string SelectedFileLocationDisplay
    {
        get
        {
            if(SelectedFile is null) return string.Empty;

            if(SelectedFile.IsDirectory) return SelectedFile.Path;

            var breadcrumbPath = string.Join(" / ", BreadcrumbTrail.Select(n => n.Name));

            return string.IsNullOrEmpty(breadcrumbPath) ? SelectedFile.Name : $"{breadcrumbPath} / {SelectedFile.Name}";
        }
    }

    private void OnDatabaseStateChanged(object? sender, EventArgs e)
    {
        IsDatabaseOpen = DatabaseService.Instance.IsOpen;

        WindowTitle = IsDatabaseOpen
                          ? $"WhereDidItEnd - {Path.GetFileName(DatabaseService.Instance.FilePath)}"
                          : "WhereDidItEnd";

        if(IsDatabaseOpen)
            _ = RefreshVolumesAsync();
        else
        {
            Volumes.Clear();
            CurrentFiles.Clear();
            BreadcrumbTrail.Clear();
            SelectedFile = null;
        }
    }

    partial void OnSelectedNodeChanged(VolumeTreeNode? value)
    {
        if(value != null) ShowNode(value);
    }

    partial void OnSelectedFileChanged(FileItem? value)
    {
        OnPropertyChanged(nameof(SelectedFileLocationDisplay));
    }

    private static TopLevel? GetTopLevel() =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: {} window }
            ? window
            : null;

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
            bool confirmed = await DialogService.ShowYesNoAsync("Overwrite File?",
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
    public async Task ImportFolderAsync()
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

        if(DatabaseService.Instance.IsOpen) await RefreshVolumesAsync();
    }

    [RelayCommand]
    public async Task OpenSearchAsync()
    {
        if(!DatabaseService.Instance.IsOpen) return;

        var dialog = new SearchDialog
        {
            DataContext = new SearchDialogViewModel()
        };

        TopLevel? topLevel = GetTopLevel();

        if(topLevel is Window owner) await dialog.ShowDialog(owner);
    }

    [RelayCommand]
    public async Task OpenSettingsAsync()
    {
        var viewModel = new SettingsDialogViewModel(new AppSettings
        {
            ThemeMode                      = SettingsService.Instance.Current.ThemeMode,
            StoreDocumentContentsByDefault = SettingsService.Instance.Current.StoreDocumentContentsByDefault
        });

        var dialog = new SettingsDialog
        {
            DataContext = viewModel
        };

        TopLevel? topLevel = GetTopLevel();

        if(topLevel is not Window owner) return;

        bool accepted = await dialog.ShowDialog<bool>(owner);

        if(!accepted) return;

        var settings = new AppSettings
        {
            ThemeMode                      = viewModel.ThemeMode,
            StoreDocumentContentsByDefault = viewModel.StoreDocumentContentsByDefault
        };

        await SettingsService.Instance.SaveAsync(settings);
        ThemeService.Instance.Apply(settings.ThemeMode);
    }

    [RelayCommand]
    public async Task ShowVolumePropertiesAsync(VolumeTreeNode node)
    {
        if(!DatabaseService.Instance.IsOpen) return;

        WhereDidItEndContext context = DatabaseService.Instance.Context;

        Volume? volume = await context.Volumes.AsNoTracking().Include(v => v.FileNodes)
                                    .FirstOrDefaultAsync(v => v.Id == node.VolumeId);

        if(volume is null)
        {
            await DialogService.ShowErrorAsync("Volume Not Found", "The selected volume could not be found in the database.");
            return;
        }

        var dialog = new VolumePropertiesDialog
        {
            DataContext = new VolumePropertiesDialogViewModel(volume)
        };

        TopLevel? topLevel = GetTopLevel();

        if(topLevel is Window owner) await dialog.ShowDialog(owner);

        if(DatabaseService.Instance.IsOpen) await RefreshVolumesAsync();
    }

    [RelayCommand]
    public async Task RemoveVolumeAsync(VolumeTreeNode node)
    {
        if(!DatabaseService.Instance.IsOpen || node.Parent is not null) return;

        bool confirmed = await DialogService.ShowYesNoAsync("Remove Volume",
                                                            $"Remove '{node.Name}' from the database? This will delete all of its file records.");

        if(!confirmed) return;

        try
        {
            WhereDidItEndContext context = DatabaseService.Instance.Context;
            Volume? volume = await context.Volumes.FirstOrDefaultAsync(v => v.Id == node.VolumeId);

            if(volume is null)
            {
                await DialogService.ShowErrorAsync("Volume Not Found", "The selected volume could not be found in the database.");
                return;
            }

            context.Volumes.Remove(volume);
            await context.SaveChangesAsync();
            Notifications.Show($"{node.Name} was removed from the database.", "success");

            if(SelectedNode?.VolumeId == node.VolumeId)
            {
                SelectedNode = null;
                SelectedFile = null;
                BreadcrumbTrail.Clear();
                CurrentFiles.Clear();
            }

            await RefreshVolumesAsync();
        }
        catch(Exception ex)
        {
            await DialogService.ShowErrorAsync("Could Not Remove Volume", ex.Message);
        }
    }

    [RelayCommand]
    public void ShowNode(VolumeTreeNode node)
    {
        for(VolumeTreeNode? n = node.Parent; n != null; n = n.Parent) n.IsExpanded = true;

        SelectedNode = node;
        SelectedFile = null;

        RebuildBreadcrumb(node);
        RebuildCurrentFiles(node);
    }

    [RelayCommand]
    public void NavigateFile(FileItem item)
    {
        if(item.IsDirectory && item.FolderNode != null)
            ShowNode(item.FolderNode);
        else
            SelectedFile = item;
    }

    private void RebuildBreadcrumb(VolumeTreeNode node)
    {
        var             trail   = new List<VolumeTreeNode>();
        VolumeTreeNode? current = node;

        while(current != null)
        {
            trail.Insert(0, current);
            current = current.Parent;
        }

        for(var i = 0; i < trail.Count; i++) trail[i].IsFirst = i == 0;

        BreadcrumbTrail = new ObservableCollection<VolumeTreeNode>(trail);
    }

    private void RebuildCurrentFiles(VolumeTreeNode node)
    {
        var files = new ObservableCollection<FileItem>();

        IEnumerable<FileItem> folderItems = node.Children.OrderBy(c => c.Name)
                                                .Select(child => new FileItem
                                                 {
                                                     Name        = child.Name,
                                                     Path        = child.Path,
                                                     IsDirectory = true,
                                                     Size        = child.SizeBytes,
                                                     Modified    = null,
                                                    IconKind    = FileIconKind.Folder,
                                                     IconBytes   = child.IconBytes,
                                                     FolderNode  = child
                                                 });

        foreach(FileItem folderItem in folderItems) files.Add(folderItem);

        IOrderedEnumerable<FileItem> fileItems = node.Files.OrderBy(f => f.Name);
        foreach(FileItem fileItem in fileItems) files.Add(fileItem);

        CurrentFiles = files;
    }

    private async Task RefreshVolumesAsync()
    {
        WhereDidItEndContext context = DatabaseService.Instance.Context;

        List<Volume> dbVolumes = await context.Volumes.Include(v => v.FileNodes)
                                              .ThenInclude(fn => fn.File)
                                              .Include(v => v.FileNodes)
                                              .ThenInclude(fn => fn.FileNodeTags)
                                              .ThenInclude(fnt => fnt.Tag)
                                              .Include(v => v.FolderIcons)
                                              .ToListAsync();

        var refreshed = new ObservableCollection<VolumeTreeNode>();

        foreach(Volume v in dbVolumes)
        {
            VolumeTreeNode volumeTree = BuildVolumeTree(v);
            refreshed.Add(volumeTree);
        }

        Volumes = refreshed;
    }

    private VolumeTreeNode BuildVolumeTree(Volume v)
    {
        var folderIcons = v.FolderIcons.ToDictionary(fi => fi.RelativePath, fi => fi.Icon, StringComparer.OrdinalIgnoreCase);

        var root = new VolumeTreeNode
        {
            Id        = v.Id.ToString(),
            Name      = v.Name,
            Path      = "",
            VolumeId  = v.Id,
            IconKind  = FileIconKind.Volume,
            IconBytes = v.Icon ?? folderIcons.GetValueOrDefault(string.Empty)
        };

        root.PropertiesCommand = new AsyncRelayCommand(() => ShowVolumePropertiesAsync(root));
        root.RemoveCommand     = new AsyncRelayCommand(() => RemoveVolumeAsync(root));

        var index = new Dictionary<string, VolumeTreeNode>
        {
            [""] = root
        };

        foreach(string folderPath in folderIcons.Keys.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            GetOrCreateFolder(index, folderPath, v.Id, root, folderIcons);

        foreach(FileNode fn in v.FileNodes)
        {
            string         dir      = GetDirectory(fn.Path);
            VolumeTreeNode folder   = GetOrCreateFolder(index, dir, v.Id, root, folderIcons);
            FileItem       fileItem = MapToFileItem(fn);
            folder.Files.Add(fileItem);

            for(VolumeTreeNode? n = folder; n != null; n = n.Parent) n.SizeBytes += fn.Size;
        }

        SetSizeDisplayRecursive(root);

        return root;
    }

    private static string GetDirectory(string path)
    {
        int lastSlash = path.LastIndexOf('/');

        return lastSlash < 0 ? "" : path.Substring(0, lastSlash);
    }

    private static VolumeTreeNode GetOrCreateFolder(Dictionary<string, VolumeTreeNode> index, string path, int volumeId,
                                                    VolumeTreeNode                     root,
                                                    IReadOnlyDictionary<string, byte[]> folderIcons)
    {
        if(index.TryGetValue(path, out VolumeTreeNode? existing)) return existing;

        string         parentPath   = GetDirectory(path);
        VolumeTreeNode parentFolder = GetOrCreateFolder(index, parentPath, volumeId, root, folderIcons);

        string folderName = string.IsNullOrEmpty(path) ? "" : path.Split('/').Last();

        var newFolder = new VolumeTreeNode
        {
            Name      = folderName,
            Path      = path,
            VolumeId  = volumeId,
            IconKind  = FileIconKind.Folder,
            IconBytes = GetFolderIcon(folderIcons, path),
            Parent    = parentFolder
        };

        parentFolder.Children.Add(newFolder);
        index[path] = newFolder;

        return newFolder;
    }

    private static FileItem MapToFileItem(FileNode fn) => new()
    {
        Name           = fn.Filename,
        Path           = fn.Path,
        IsDirectory    = false,
        Size           = fn.Size,
        Modified       = fn.LastModified,
        FileType       = fn.File.Type,
        MimeType       = fn.File.MimeType,
        Information    = fn.File.Information ?? string.Empty,
        IconBytes      = fn.File.Icon,
        ThumbnailBytes = fn.File.Thumbnail,
        IconKind       = FileIconHelper.GetIconKind(fn.Filename, false, fn.File.MimeType),
        Properties     = FilePropertyBuilder.Build(fn)
    };

    private static void SetSizeDisplayRecursive(VolumeTreeNode node)
    {
        foreach(VolumeTreeNode child in node.Children) SetSizeDisplayRecursive(child);

        node.Size = FormatHelpers.FormatBytes(node.SizeBytes);
    }

    private static byte[]? GetFolderIcon(IReadOnlyDictionary<string, byte[]> folderIcons, string path) =>
        folderIcons.TryGetValue(path, out byte[]? icon) ? icon : null;
}
