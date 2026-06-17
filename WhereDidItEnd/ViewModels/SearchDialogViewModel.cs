using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WhereDidItEnd.Models;
using WhereDidItEnd.Services;

namespace WhereDidItEnd.ViewModels;

public partial class SearchDialogViewModel : ViewModelBase
{
    private readonly SearchService searchService = new();
    private readonly SemaphoreSlim searchGate = new(1, 1);
    private CancellationTokenSource? detailsCancellation;
    private CancellationTokenSource? searchCancellation;

    [ObservableProperty]
    private SearchBooleanCombiner combiner = SearchBooleanCombiner.And;

    [ObservableProperty]
    private string fileLocationDisplay = string.Empty;

    [ObservableProperty]
    private bool isAdvancedVisible;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    private SearchResultItem? selectedResult;

    [ObservableProperty]
    private FileItem? selectedFile;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string statusText = "Type to search the open document.";

    public SearchDialogViewModel()
    {
        Criteria.CollectionChanged += OnCriteriaCollectionChanged;
        Criteria.Add(new SearchCriterion());
    }

    public ObservableCollection<SearchCriterion> Criteria { get; } = new();

    public ObservableCollection<SearchResultItem> Results { get; } = new();

    public ObservableCollection<FilePropertyRow> VolumeProperties { get; } = new();

    public IReadOnlyList<SearchableField> SearchableFields { get; } = Enum.GetValues<SearchableField>();

    public IReadOnlyList<SearchOperator> Operators { get; } = Enum.GetValues<SearchOperator>();

    public IReadOnlyList<SearchBooleanCombiner> Combiners { get; } = Enum.GetValues<SearchBooleanCombiner>();

    public Action? RequestClose { get; set; }

    public string ResultCountText => Results.Count switch
    {
        0 => "No results",
        1 => "1 result",
        _ => $"{Results.Count} results"
    };

    partial void OnSearchTextChanged(string value) => ScheduleSearch();

    partial void OnCombinerChanged(SearchBooleanCombiner value) => ScheduleSearch();

    partial void OnSelectedResultChanged(SearchResultItem? value)
    {
        _ = LoadSelectionAsync(value);
    }

    [RelayCommand]
    private void AddCriterion()
    {
        Criteria.Add(new SearchCriterion());
        IsAdvancedVisible = true;
    }

    [RelayCommand]
    private void RemoveCriterion(SearchCriterion criterion)
    {
        if(Criteria.Count == 1)
        {
            criterion.Field       = SearchableField.All;
            criterion.Operator    = SearchOperator.Contains;
            criterion.Value       = string.Empty;
            criterion.SecondValue = string.Empty;
            return;
        }

        Criteria.Remove(criterion);
        ScheduleSearch();
    }

    [RelayCommand]
    private void Clear()
    {
        SearchText = string.Empty;
        Criteria.Clear();
        Criteria.Add(new SearchCriterion());
        Results.Clear();
        ClearSelection();
        StatusText = "Type to search the open document.";
        OnPropertyChanged(nameof(ResultCountText));
    }

    [RelayCommand]
    private void Close()
    {
        RequestClose?.Invoke();
    }

    private void ScheduleSearch()
    {
        searchCancellation?.Cancel();
        searchCancellation?.Dispose();
        searchCancellation = new CancellationTokenSource();
        CancellationToken token = searchCancellation.Token;

        _ = SearchAfterDelayAsync(token);
    }

    private async Task SearchAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(250, cancellationToken);
            await RunSearchAsync(cancellationToken);
        }
        catch(OperationCanceledException) {}
    }

    private async Task RunSearchAsync(CancellationToken cancellationToken)
    {
        if(!DatabaseService.Instance.IsOpen)
        {
            Results.Clear();
            ClearSelection();
            StatusText = "Open a document before searching.";
            OnPropertyChanged(nameof(ResultCountText));
            return;
        }

        await searchGate.WaitAsync(cancellationToken);

        try
        {
            IsSearching = true;
            StatusText  = "Searching...";

            IReadOnlyList<SearchResultItem> results =
                await searchService.SearchAsync(DatabaseService.Instance.Context, SearchText, Criteria, Combiner,
                                                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            Results.Clear();
            foreach(SearchResultItem result in results) Results.Add(result);

            if(SelectedResult is not null)
            {
                SearchResultItem? refreshedSelection = Results.FirstOrDefault(r => r.FileNodeId == SelectedResult.FileNodeId);

                if(refreshedSelection is null)
                    ClearSelection();
                else if(!ReferenceEquals(refreshedSelection, SelectedResult))
                    SelectedResult = refreshedSelection;
            }

            StatusText = Results.Count == 0 ? "No matching files." : "Select a result to inspect its details.";
            OnPropertyChanged(nameof(ResultCountText));
        }
        catch(OperationCanceledException) {}
        catch(Exception ex)
        {
            StatusText = $"Search failed: {ex.Message}";
        }
        finally
        {
            IsSearching = false;
            searchGate.Release();
        }
    }

    private async Task LoadSelectionAsync(SearchResultItem? result)
    {
        detailsCancellation?.Cancel();
        detailsCancellation?.Dispose();
        detailsCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = detailsCancellation.Token;

        if(result is null)
        {
            ClearSelection();
            return;
        }

        try
        {
            SearchSelectionDetails? details =
                await searchService.LoadDetailsAsync(DatabaseService.Instance.Context, result.FileNodeId,
                                                     cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if(details is null)
            {
                ClearSelection();
                StatusText = "The selected file no longer exists.";
                return;
            }

            VolumeProperties.Clear();
            foreach(FilePropertyRow row in details.VolumeProperties) VolumeProperties.Add(row);

            SelectedFile        = details.File;
            FileLocationDisplay = details.FileLocationDisplay;
        }
        catch(OperationCanceledException) {}
        catch(Exception ex)
        {
            ClearSelection();
            StatusText = $"Could not load details: {ex.Message}";
        }
    }

    private void ClearSelection()
    {
        SelectedResult = null;
        SelectedFile = null;
        FileLocationDisplay = string.Empty;
        VolumeProperties.Clear();
    }

    private void OnCriteriaCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if(e.OldItems is not null)
            foreach(SearchCriterion criterion in e.OldItems) criterion.PropertyChanged -= OnCriterionChanged;

        if(e.NewItems is not null)
            foreach(SearchCriterion criterion in e.NewItems) criterion.PropertyChanged += OnCriterionChanged;
    }

    private void OnCriterionChanged(object? sender, PropertyChangedEventArgs e) => ScheduleSearch();
}
