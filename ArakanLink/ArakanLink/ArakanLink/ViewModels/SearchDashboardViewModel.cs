using ArakanLink.Core.Constants;
using ArakanLink.Core.Interfaces;
using ArakanLink.Core.Models;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ArakanLink.ViewModels;

public enum SyncUiState
{
    Offline,
    Uploading,
    Failed,
    Synced
}

public enum SearchScopeType
{
    All,
    FCN,
    ProGres,
    MoHA,
    Name
}

public class SearchDashboardViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IRecordRepository? _recordRepository;
    private CancellationTokenSource? _searchCts;

    private string _searchQuery = string.Empty;
    private bool _isFilterBarVisible;
    private SearchScopeType _selectedScope = SearchScopeType.All;
    private SyncUiState _syncState = SyncUiState.Offline;
    private bool _isBusy;
    private bool _showNoMatchState;
    private string _listSectionHeader = "RECENT RECORDS";

    public ObservableCollection<RecordSearchItem> Records { get; } = new();
    public ObservableCollection<SearchScopeOption> ScopeOptions { get; } = new();

    public ICommand ClearSearchCommand { get; }
    public ICommand ToggleFilterBarCommand { get; }
    public ICommand SelectScopeCommand { get; }
    public ICommand ShowSyncStatusCommand { get; }
    public ICommand OpenRecordCommand { get; }
    public ICommand AddRecordCommand { get; }

    public SearchDashboardViewModel(INavigationService navigationService, IRecordRepository? recordRepository = null)
    {
        _navigationService = navigationService;
        _recordRepository = recordRepository;

        ScopeOptions.Add(new SearchScopeOption(SearchScopeType.All, "All", true));
        ScopeOptions.Add(new SearchScopeOption(SearchScopeType.FCN, "FCN", false));
        ScopeOptions.Add(new SearchScopeOption(SearchScopeType.ProGres, "ProGres", false));
        ScopeOptions.Add(new SearchScopeOption(SearchScopeType.MoHA, "MoHA", false));
        ScopeOptions.Add(new SearchScopeOption(SearchScopeType.Name, "Name", false));

        ClearSearchCommand = new Command(() => SearchQuery = string.Empty);
        ToggleFilterBarCommand = new Command(() => IsFilterBarVisible = !IsFilterBarVisible);
        SelectScopeCommand = new Command<SearchScopeOption>(OnSelectScope);
        ShowSyncStatusCommand = new Command(async () => await OnShowSyncStatusAsync());
        OpenRecordCommand = new Command<RecordSearchItem>(async item => await OnOpenRecordAsync(item));
        AddRecordCommand = new Command(async () => await Shell.Current.GoToAsync("//scan"));
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                OnPropertyChanged(nameof(HasSearchQuery));
                OnPropertyChanged(nameof(ShowMinCharHint));
                _ = DebouncedSearchAsync();
            }
        }
    }

    public bool HasSearchQuery => !string.IsNullOrWhiteSpace(SearchQuery);

    public bool ShowMinCharHint => !string.IsNullOrWhiteSpace(SearchQuery) && SearchQuery.Trim().Length < 3;

    public bool IsFilterBarVisible
    {
        get => _isFilterBarVisible;
        set
        {
            if (SetProperty(ref _isFilterBarVisible, value))
            {
                OnPropertyChanged(nameof(FilterIconColor));
            }
        }
    }

    public bool IsCustomScopeActive => _selectedScope != SearchScopeType.All;

    public Color FilterIconColor => IsFilterBarVisible || IsCustomScopeActive ? Color.FromArgb("#0F766E") : Color.FromArgb("#64748B");

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public bool ShowNoMatchState
    {
        get => _showNoMatchState;
        set
        {
            if (SetProperty(ref _showNoMatchState, value))
            {
                OnPropertyChanged(nameof(ShowResultsList));
            }
        }
    }

    public bool ShowResultsList => !ShowNoMatchState;

    public string ListSectionHeader
    {
        get => _listSectionHeader;
        set => SetProperty(ref _listSectionHeader, value);
    }

    public SyncUiState SyncState
    {
        get => _syncState;
        set
        {
            if (SetProperty(ref _syncState, value))
            {
                OnPropertyChanged(nameof(SyncIconGlyph));
                OnPropertyChanged(nameof(SyncIconColor));
                OnPropertyChanged(nameof(HasSyncAlert));
            }
        }
    }

    public string SyncIconGlyph => SyncState switch
    {
        SyncUiState.Offline => LucideIcons.CloudOff,
        SyncUiState.Uploading => LucideIcons.CloudUpload,
        SyncUiState.Failed => LucideIcons.CloudAlert,
        SyncUiState.Synced => LucideIcons.CloudCheck,
        _ => LucideIcons.CloudOff
    };

    public Color SyncIconColor => SyncState switch
    {
        SyncUiState.Offline => Color.FromArgb("#64748B"),
        SyncUiState.Uploading => Color.FromArgb("#0F766E"),
        SyncUiState.Failed => Color.FromArgb("#DC2626"),
        SyncUiState.Synced => Color.FromArgb("#0F766E"),
        _ => Color.FromArgb("#64748B")
    };

    public bool HasSyncAlert => SyncState == SyncUiState.Failed;

    private void OnSelectScope(SearchScopeOption? option)
    {
        if (option is null)
        {
            return;
        }

        _selectedScope = option.Scope;
        foreach (var item in ScopeOptions)
        {
            item.IsSelected = item.Scope == option.Scope;
        }

        OnPropertyChanged(nameof(IsCustomScopeActive));
        OnPropertyChanged(nameof(FilterIconColor));

        if (SearchQuery.Trim().Length >= 3)
        {
            _ = ExecuteSearchAsync(SearchQuery.Trim());
        }
    }

    private async Task DebouncedSearchAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        var trimmed = SearchQuery.Trim();

        // 0 chars -> load recent records
        if (trimmed.Length == 0)
        {
            await LoadRecentRecordsAsync();
            return;
        }

        // 1-2 chars -> do not query DB
        if (trimmed.Length < 3)
        {
            return;
        }

        try
        {
            await Task.Delay(300, token);
            if (!token.IsCancellationRequested)
            {
                await ExecuteSearchAsync(trimmed);
            }
        }
        catch (TaskCanceledException) { }
    }

    public async Task LoadRecentRecordsAsync()
    {
        IsBusy = true;
        ShowNoMatchState = false;
        ListSectionHeader = "RECENT RECORDS";

        try
        {
            Records.Clear();

            // TODO: Replace with _recordRepository.GetRecentAsync(15) once SQLCipher repo is wired
            Records.Add(new RecordSearchItem
            {
                Id = Guid.NewGuid(),
                IsFamily = true,
                DisplayName = "FCN 211189",
                PrimaryId = "P57-17C09722",
                Subtitle = "Camp 14 (Hakimpara)-E · 3 members"
            });
            Records.Add(new RecordSearchItem
            {
                Id = Guid.NewGuid(),
                IsFamily = false,
                DisplayName = "Sample Individual",
                PrimaryId = "P57-17012345",
                Subtitle = "Head of household · FCN 211189"
            });

            await Task.CompletedTask;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExecuteSearchAsync(string query)
    {
        IsBusy = true;
        ListSectionHeader = $"RESULTS FOR \"{query.ToUpperInvariant()}\"";

        try
        {
            Records.Clear();

            // TODO: Pass query + _selectedScope into _recordRepository.SearchAsync(...)
            await Task.CompletedTask;

            ShowNoMatchState = Records.Count == 0;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnShowSyncStatusAsync()
    {
        var page = Shell.Current.CurrentPage;
        if (page is null)
        {
            return;
        }

        switch (SyncState)
        {
            case SyncUiState.Offline:
                await page.DisplayAlertAsync("Offline Mode", "No internet connection. Records are saved locally on this device.", "OK");
                break;

            case SyncUiState.Uploading:
                await page.DisplayAlertAsync("Uploading", "Syncing local records to the server...", "OK");
                break;

            case SyncUiState.Failed:
                bool retry = await page.DisplayAlertAsync("Upload Failed", "Automatic upload failed. Would you like to retry now?", "Upload Now", "Cancel");
                if (retry)
                {
                    SyncState = SyncUiState.Uploading;
                    // Trigger Phase 2 manual sync service here
                }
                break;

            case SyncUiState.Synced:
                await page.DisplayAlertAsync("Synced", "All local records are up to date.", "OK");
                break;
        }
    }

    private async Task OnOpenRecordAsync(RecordSearchItem? item)
    {
        if (item is null)
        {
            return;
        }

        NavigationResult result = item.IsFamily ? await _navigationService.GoToFamilyDetailAsync(item.Id) : await _navigationService.GoToIndividualDetailAsync(item.Id);

        if (!result.Succeeded)
        {
            var page = Shell.Current?.CurrentPage;

            if (page is not null)
            {
                await page.DisplayAlertAsync("Navigation Error", result.ErrorMessage ?? "Unable to open record.", "OK");
            }
        }
    }
}

public class SearchScopeOption : BaseViewModel
{
    private bool _isSelected;

    public SearchScopeType Scope { get; }
    public string Label { get; }

    public SearchScopeOption(SearchScopeType scope, string label, bool isSelected)
    {
        Scope = scope;
        Label = label;
        _isSelected = isSelected;
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
            {
                OnPropertyChanged(nameof(BackgroundColor));
                OnPropertyChanged(nameof(BorderColor));
                OnPropertyChanged(nameof(TextColor));
            }
        }
    }

    public Color BackgroundColor => IsSelected ? Color.FromArgb("#0F766E") : Color.FromArgb("#FFFFFF");
    public Color BorderColor => IsSelected ? Color.FromArgb("#0F766E") : Color.FromArgb("#CBD5E1");
    public Color TextColor => IsSelected ? Colors.White : Color.FromArgb("#334155");
}

public class RecordSearchItem
{
    public Guid Id { get; set; }
    public bool IsFamily { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string PrimaryId { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;

    public string TypeBadge => IsFamily ? "Family" : "Individual";
    public Color AccentColor => IsFamily ? Color.FromArgb("#0F766E") : Color.FromArgb("#005A9C");
    public Color BadgeBackground => IsFamily ? Color.FromArgb("#CCFBF1") : Color.FromArgb("#E0F2FE");
    public Color BadgeTextColor => IsFamily ? Color.FromArgb("#0F766E") : Color.FromArgb("#005A9C");
}