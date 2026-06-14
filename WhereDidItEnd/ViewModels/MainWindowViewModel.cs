using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WhereDidItEnd.Models;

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
    private FileItem? selectedFile;
    [ObservableProperty]
    private MediaVolume? selectedVolume;
    [ObservableProperty]
    private ObservableCollection<MediaVolume> volumes;

    public MainWindowViewModel()
    {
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

    partial void OnIsDarkModeChanged(bool value)
    {
        if(Application.Current is {} app) app.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
    }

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
}