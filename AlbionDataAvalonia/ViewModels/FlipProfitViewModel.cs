using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Locations.Models;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.Network.Services;
using AlbionDataAvalonia.Settings;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.ViewModels;

public partial class FlipProfitViewModel : ViewModelBase
{
    private readonly FlipAnalyzerService _flipAnalyzerService;
    private readonly SettingsManager _settingsManager;
    private readonly TradeService _tradeService;
    private readonly MarketArbitrageService _marketArbitrageService;

    // Debounce window for the scanner refresh: collapse bursts of market-order batches into a
    // single Compute() on the UI thread so fast market scrolling can't freeze the UI.
    private static readonly int ScannerRefreshDebounceMs = 250;
    private CancellationTokenSource? _scannerRefreshCts;
    private bool _scannerRefreshPending;

    [ObservableProperty]
    private ObservableCollection<ClosedFlip> closedFlips = [];

    [ObservableProperty]
    private ObservableCollection<OpenFlip> openFlips = [];

    public bool HasClosedFlips => ClosedFlips.Count > 0;
    public bool HasOpenFlips => OpenFlips.Count > 0;

    partial void OnClosedFlipsChanged(ObservableCollection<ClosedFlip> value)
    {
        OnPropertyChanged(nameof(HasClosedFlips));
    }

    partial void OnOpenFlipsChanged(ObservableCollection<OpenFlip> value)
    {
        OnPropertyChanged(nameof(HasOpenFlips));
    }
    [ObservableProperty]
    private FlipSummary summary = new();

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool crossCity = true;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool isClosedTabSelected = true;

    [ObservableProperty]
    private ObservableCollection<string> timeRangeOptions = ["All", "Today", "7 Days", "30 Days"];

    [ObservableProperty]
    private string selectedTimeRange = "All";

    [ObservableProperty]
    private ObservableCollection<string> locations = ["All"];

    [ObservableProperty]
    private string selectedLocation = "All";

    [ObservableProperty]
    private bool isScannerTabSelected;

    [ObservableProperty]
    private ObservableCollection<ArbitrageOpportunity> opportunities = [];

    [ObservableProperty]
    private ObservableCollection<string> buyLocationOptions = [];

    [ObservableProperty]
    private ObservableCollection<string> sellLocationOptions = [];

    [ObservableProperty]
    private string selectedBuyLocation = string.Empty;

    [ObservableProperty]
    private string selectedSellLocation = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> sortModeOptions = ["Lợi nhuận", "ROI %"];

    [ObservableProperty]
    private string selectedSortMode = "Lợi nhuận";

    public bool HasScannerData => Opportunities.Count > 0;

    public bool IsOpenTabSelected => !IsClosedTabSelected && !IsScannerTabSelected;

    public int TotalOpportunities => Opportunities.Count;

    public long BestNetProfitSilver => Opportunities.Count > 0 ? Opportunities.Max(o => o.NetProfitSilver) : 0;

    public double AvgRoiPercent => Opportunities.Count > 0 ? Opportunities.Average(o => o.RoiPercent) : 0;

    partial void OnOpportunitiesChanged(ObservableCollection<ArbitrageOpportunity> value)
    {
        OnPropertyChanged(nameof(HasScannerData));
        OnPropertyChanged(nameof(TotalOpportunities));
        OnPropertyChanged(nameof(BestNetProfitSilver));
        OnPropertyChanged(nameof(AvgRoiPercent));
    }

    partial void OnIsScannerTabSelectedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsOpenTabSelected));
    }

    partial void OnIsClosedTabSelectedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsOpenTabSelected));
    }

    public FlipProfitViewModel(
        FlipAnalyzerService flipAnalyzerService,
        SettingsManager settingsManager,
        TradeService tradeService,
        MarketArbitrageService marketArbitrageService)
    {
        _flipAnalyzerService = flipAnalyzerService;
        _settingsManager = settingsManager;
        _tradeService = tradeService;
        _marketArbitrageService = marketArbitrageService;

        crossCity = _settingsManager.UserSettings.FlipCrossCity;
        // AlbionLocations is filled asynchronously AFTER the shell (and this ViewModel) are
        // constructed, so the market dropdowns are empty on first pass. Subscribe to the
        // LocationsReady event and also self-check immediately in case it already fired.
        InitializeScanner();
        AlbionLocations.LocationsReady += OnLocationsReady;
        _tradeService.OnTradeAdded += OnTradeAdded;
        _tradeService.OnMarketOrdersChanged += OnMarketOrdersChanged;
    }

    private void OnLocationsReady()
    {
        Dispatcher.UIThread.Post(InitializeScanner);
    }

    private void InitializeScanner()
    {
        var markets = AlbionLocations.GetMarketLocations();
        if (markets.Count == 0)
        {
            // Locations not loaded yet (race at startup) — keep current selection, retry later.
            if (BuyLocationOptions.Count > 0 || SellLocationOptions.Count > 0)
            {
                // Provider went empty at runtime (e.g. reload) — do not wipe user's selection.
                return;
            }
            return;
        }

        var buyNames = markets.Select(m => m.FriendlyName).ToList();
        var sellNames = markets.Select(m => m.FriendlyName).ToList();
        BuyLocationOptions = new ObservableCollection<string>(buyNames);
        SellLocationOptions = new ObservableCollection<string>(sellNames);

        SelectedBuyLocation = ResolveFriendlyName(buyNames, _settingsManager.UserSettings.FlipBuyMarketLocationId, 3005) ?? buyNames.FirstOrDefault() ?? string.Empty;
        SelectedSellLocation = ResolveFriendlyName(sellNames, _settingsManager.UserSettings.FlipSellMarketLocationId, 3003) ?? sellNames.FirstOrDefault() ?? string.Empty;
    }

    private void OnMarketOrdersChanged()
    {
        // Debounce: browsing the market fast fires OnMarketOrdersChanged many times in a burst
        // (one per packet batch captured on the network thread). Posting a heavy Compute() to the
        // UI thread for every batch saturates the UI thread and makes the app lag then freeze.
        // Coalesce all events arriving within a short window into a single refresh.
        _scannerRefreshCts?.Cancel();
        var cts = _scannerRefreshCts = new CancellationTokenSource();
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await Task.Delay(ScannerRefreshDebounceMs, cts.Token);
                if (!cts.IsCancellationRequested)
                {
                    await LoadScannerAsync();
                }
            }
            catch (OperationCanceledException)
            {
                // A newer refresh was scheduled — nothing to do.
            }
        });
    }

    private string? ResolveFriendlyName(IReadOnlyList<string> friendlyNames, int? locationId, int fallbackId)
    {
        var id = locationId ?? fallbackId;
        var friendlyName = AlbionLocations.GetMarketLocations()
            .Where(m => m.IdInt == id)
            .Select(m => m.FriendlyName)
            .FirstOrDefault();
        return friendlyName ?? friendlyNames.FirstOrDefault();
    }

    private int? GetSelectedMarketId(string selectedFriendlyName)
    {
        if (string.IsNullOrWhiteSpace(selectedFriendlyName))
        {
            return null;
        }

        var byName = AlbionLocations.GetMarketLocations()
            .Where(m => string.Equals(m.FriendlyName, selectedFriendlyName, StringComparison.OrdinalIgnoreCase))
            .Select(m => m.IdInt)
            .FirstOrDefault();
        if (byName.HasValue)
        {
            return byName;
        }

        // Fallback: allow the numeric location id (e.g. "3005") to be selected / resolved.
        return int.TryParse(selectedFriendlyName, out var id) ? id : null;
    }

    private void OnTradeAdded(Trade trade)
    {
        Dispatcher.UIThread.Post(() =>
        {
            _ = LoadFlipsAsync();
        });
    }

    public async Task InitializeAsync()
    {
        await LoadFlipsAsync();
    }

    [RelayCommand]
    public async Task LoadFlipsAsync()
    {
        if (IsLoading) return;
        IsLoading = true;

        try
        {
            DateTime? fromDate = SelectedTimeRange switch
            {
                "Today" => DateTime.UtcNow.Date,
                "7 Days" => DateTime.UtcNow.AddDays(-7),
                "30 Days" => DateTime.UtcNow.AddDays(-30),
                _ => null
            };

            var (closed, open, sum, discLocs) = await _flipAnalyzerService.AnalyzeAsync(
                crossCity: CrossCity,
                serverId: null,
                locationName: SelectedLocation,
                searchText: SearchText,
                fromDate: fromDate);

            ClosedFlips = new ObservableCollection<ClosedFlip>(closed);
            OpenFlips = new ObservableCollection<OpenFlip>(open);
            Summary = sum;

            var locList = new System.Collections.Generic.List<string> { "All" };
            locList.AddRange(discLocs);
            if (!Locations.SequenceEqual(locList))
            {
                Locations = new ObservableCollection<string>(locList);
            }
        }
        finally
        {
            IsLoading = false;
            if (_scannerRefreshPending)
            {
                _scannerRefreshPending = false;
                _ = LoadScannerAsync();
            }
        }
    }

    partial void OnCrossCityChanged(bool value)
    {
        _settingsManager.UserSettings.FlipCrossCity = value;
        _ = LoadFlipsAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        _ = LoadFlipsAsync();
    }

    partial void OnSelectedTimeRangeChanged(string value)
    {
        _ = LoadFlipsAsync();
    }

    partial void OnSelectedLocationChanged(string value)
    {
        _ = LoadFlipsAsync();
    }

    [RelayCommand]
    public void SelectClosedTab()
    {
        IsScannerTabSelected = false;
        IsClosedTabSelected = true;
    }

    [RelayCommand]
    public void SelectOpenTab()
    {
        IsScannerTabSelected = false;
        IsClosedTabSelected = false;
    }

    [RelayCommand]
    public void SelectScannerTab()
    {
        IsClosedTabSelected = false;
        IsScannerTabSelected = true;
    }

    partial void OnSelectedBuyLocationChanged(string value)
    {
        var id = GetSelectedMarketId(value);
        if (id.HasValue)
        {
            _settingsManager.UserSettings.FlipBuyMarketLocationId = id.Value;
        }
        _ = LoadScannerAsync();
    }

    partial void OnSelectedSellLocationChanged(string value)
    {
        var id = GetSelectedMarketId(value);
        if (id.HasValue)
        {
            _settingsManager.UserSettings.FlipSellMarketLocationId = id.Value;
        }
        _ = LoadScannerAsync();
    }

    partial void OnSelectedSortModeChanged(string value)
    {
        _ = LoadScannerAsync();
    }

    [RelayCommand]
    public Task RefreshScanner()
    {
        return LoadScannerAsync();
    }

    public async Task LoadScannerAsync()
    {
        if (IsLoading)
        {
            // A flip-list load is running; remember this and re-run once it finishes so the
            // latest market data isn't silently dropped.
            _scannerRefreshPending = true;
            return;
        }
        _scannerRefreshPending = false;
        IsLoading = true;

        try
        {
            var buyId = GetSelectedMarketId(SelectedBuyLocation);
            var sellId = GetSelectedMarketId(SelectedSellLocation);
            if (!buyId.HasValue || !sellId.HasValue)
            {
                Opportunities = [];
                return;
            }

            var results = _marketArbitrageService.Compute(buyId.Value, sellId.Value) ?? [];

            results = SelectedSortMode switch
            {
                "ROI %" => results.OrderByDescending(o => o.RoiPercent).ToList(),
                _ => results.OrderByDescending(o => o.NetProfitSilver).ToList()
            };

            Opportunities = new ObservableCollection<ArbitrageOpportunity>(results);
        }
        finally
        {
            IsLoading = false;
            if (_scannerRefreshPending)
            {
                _scannerRefreshPending = false;
                _ = LoadScannerAsync();
            }
        }
    }
}
