using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using MsBox.Avalonia.Enums;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Helpers;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.ViewModels;

public partial class VolumePropertiesDialogViewModel : ViewModelBase
{
    private readonly string? _initialDescription;
    private readonly string? _initialLocation;

    [ObservableProperty]
    private string? description;

    [ObservableProperty]
    private string lastMountPoint = string.Empty;

    [ObservableProperty]
    private string lastScanned = string.Empty;

    [ObservableProperty]
    private string? location;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string serialNumber = string.Empty;

    [ObservableProperty]
    private string type = string.Empty;

    public VolumePropertiesDialogViewModel()
    {
        _initialLocation    = null;
        _initialDescription = null;
    }

    public VolumePropertiesDialogViewModel(Volume volume)
    {
        VolumeId       = volume.Id;
        Name           = volume.Name;
        Type           = volume.Type.ToString();
        SerialNumber   = volume.SerialNumber ?? "—";
        LastMountPoint = volume.LastMountPoint;
        LastScanned    = volume.LastScanned.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        _initialLocation    = Normalize(volume.Location);
        _initialDescription = Normalize(volume.Description);
        Location            = volume.Location ?? string.Empty;
        Description         = volume.Description ?? string.Empty;

        foreach(FilePropertyRow row in VolumePropertyBuilder.Build(volume)) VolumeDetails.Add(row);
    }

    public int VolumeId { get; }

    public ObservableCollection<FilePropertyRow> VolumeDetails { get; } = new();

    public Action? RequestClose { get; set; }

    public bool HasChanges => Normalize(Location) != _initialLocation || Normalize(Description) != _initialDescription;

    partial void OnLocationChanged(string? value) => OnPropertyChanged(nameof(HasChanges));

    partial void OnDescriptionChanged(string? value) => OnPropertyChanged(nameof(HasChanges));

    [RelayCommand]
    public async Task OkAsync()
    {
        if(!HasChanges)
        {
            RequestClose?.Invoke();
            return;
        }

        ButtonResult result = await DialogService.ShowYesNoCancelAsync("Save Volume Changes",
                                                                       "The location or description has changed. Save those changes to the database?");

        if(result == ButtonResult.No)
        {
            RequestClose?.Invoke();
            return;
        }

        if(result != ButtonResult.Yes) return;

        try
        {
            await SaveAsync();
            RequestClose?.Invoke();
        }
        catch(Exception ex)
        {
            await DialogService.ShowErrorAsync("Could Not Update Volume", ex.Message);
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        RequestClose?.Invoke();
    }

    private async Task SaveAsync()
    {
        WhereDidItEndContext context = DatabaseService.Instance.Context;
        Volume? volume = await context.Volumes.FirstOrDefaultAsync(v => v.Id == VolumeId);

        if(volume is null) throw new InvalidOperationException("The selected volume no longer exists.");

        volume.Location    = Normalize(Location);
        volume.Description = Normalize(Description);

        await context.SaveChangesAsync();
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
