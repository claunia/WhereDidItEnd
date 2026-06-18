using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WhereDidItEnd.Database;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.ViewModels;

public partial class ScanDialogViewModel : ViewModelBase
{
    private readonly string?                  _detectedSerialNumber;
    private readonly string?                  _detectedVolumeName;
    private          CancellationTokenSource? _cts;
    private          int?                     _existingVolumeId;

    [ObservableProperty]
    private double currentFileProgressPercent;
    [ObservableProperty]
    private string currentFileText = "";
    [ObservableProperty]
    private string? description;
    [ObservableProperty]
    private string detectedName = "";
    [ObservableProperty]
    private string filesProcessedText = "";

    [ObservableProperty]
    private bool isCountingFiles = true;
    [ObservableProperty]
    private bool isMultiThreaded;

    [ObservableProperty]
    private bool isOverallIndeterminate = true;
    [ObservableProperty]
    private string? location;
    [ObservableProperty]
    private double overallProgressPercent;

    [ObservableProperty]
    private string? resultMessage;
    [ObservableProperty]
    private string selectedPath = "";
    [ObservableProperty]
    private VolumeType selectedVolumeType;
    [ObservableProperty]
    private ScanState state = ScanState.Setup;

    [ObservableProperty]
    private bool storeDocumentContents;

    public ScanDialogViewModel() {}

    public ScanDialogViewModel(string selectedPath)
    {
        SelectedPath                        = selectedPath;
        (string name, string? serialNumber) = ScanService.DetectVolumeIdentity(selectedPath);
        DetectedName                        = name;
        _detectedVolumeName                 = name;
        _detectedSerialNumber               = serialNumber;
        SelectedVolumeType                  = ScanService.DetectVolumeType(selectedPath);
        StoreDocumentContents               = SettingsService.Instance.Current.StoreDocumentContentsByDefault;
    }

    public ObservableCollection<VolumeType> VolumeTypes { get; } = new(Enum.GetValues<VolumeType>());

    public string StoreDocumentContentsWarning =>
        "Store document contents in this import for searching. This makes the import significantly slower and the database file much bigger.";

    public Action?     RequestClose { get; set; }
    public ScanResult? Result       { get; private set; }

    [RelayCommand]
    public async Task StartImportAsync()
    {
        State = ScanState.Scanning;

        // Check for existing volume
        WhereDidItEndContext context = DatabaseService.Instance.Context;

        Volume? existing =
            await ScanService.FindExistingVolumeAsync(context,
                                                      _detectedVolumeName ?? "",
                                                      _detectedSerialNumber,
                                                      CancellationToken.None);

        if(existing != null)
        {
            bool rescan = await DialogService.ShowYesNoAsync("Existing Volume Found",
                                                             $"Found '{existing.Name}' (last scanned {existing.LastScanned:g}, mounted at {existing.LastMountPoint}).\r\n\r\nRescan this volume (Yes) or scan as a new volume (No)?");

            if(rescan) _existingVolumeId = existing.Id;
        }

        _cts = new CancellationTokenSource();
        var progress = new Progress<ScanProgress>(OnProgress);

        try
        {
            ScanResult result =
                await Task.Run(() => ScanService.Instance.RunScanAsync(SelectedPath,
                                                                       _existingVolumeId,
                                                                       _detectedVolumeName ?? "",
                                                                       _detectedSerialNumber,
                                                                       SelectedVolumeType,
                                                                       Description,
                                                                       Location,
                                                                       StoreDocumentContents,
                                                                       progress,
                                                                       _cts.Token));

            Result = result;

            if(result.Success)
                ResultMessage = $"✓ Scan complete.\r\n{result.FilesScanned} files processed.";
            else if(result.Cancelled)
                ResultMessage = $"⊘ Scan cancelled.\r\n{result.FilesScanned} files were saved before cancellation.";
            else
                ResultMessage = $"✗ Scan failed.\r\n{result.ErrorMessage}";

            State = ScanState.Completed;
        }
        catch(Exception ex)
        {
            ResultMessage = $"✗ Error: {ex.Message}";
            State         = ScanState.Completed;
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        if(State == ScanState.Setup)
            RequestClose?.Invoke();
        else if(State == ScanState.Scanning) _cts?.Cancel();
    }

    [RelayCommand]
    public void Close()
    {
        RequestClose?.Invoke();
    }

    private void OnProgress(ScanProgress p)
    {
        IsMultiThreaded = p.Mode == ScanMode.MultiThreaded;

        if(!p.IsDiscoveryComplete)
        {
            IsCountingFiles        = true;
            IsOverallIndeterminate = true;
            FilesProcessedText     = $"Discovering files... ({p.FilesDiscovered} found)";
        }
        else
        {
            IsCountingFiles        = false;
            IsOverallIndeterminate = false;
            double percent = p.TotalFiles > 0 ? (double)p.FilesProcessed / p.TotalFiles * 100 : 0;
            OverallProgressPercent = percent;
            FilesProcessedText     = $"{p.FilesProcessed} of {p.TotalFiles} files processed";
        }

        // In single-threaded mode, show current file progress
        if(p.Mode == ScanMode.SingleThreaded)
        {
            CurrentFileText = p.CurrentFileName ?? "";
            double filePercent = p.CurrentFileSize > 0 ? (double)p.CurrentFileBytesDone / p.CurrentFileSize * 100 : 0;
            CurrentFileProgressPercent = filePercent;
        }
    }
}
