using AlbionDataAvalonia.Locations;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.Network.Services;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.State;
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

public partial class FlipProfitViewModel : ViewModelBase, IDisposable
{
    private readonly FlipAnalyzerService _flipAnalyzerService;
    private readonly SettingsManager _settingsManager;
    private readonly TradeService _tradeService;
    private readonly MarketArbitrageService _marketArbitrageService;
    private readonly PlayerState _playerState;

    // Debounce window for scanner & search updates: runs delay on background thread so
    // burst packet traffic never floods Dispatcher.UIThread or blocks the UI thread.
    private const int ScannerRefreshDebounceMs = 250;
    private const int SearchDebounceMs = 150;
    private CancellationTokenSource? _scannerRefreshCts;
    private CancellationTokenSource? _searchDebounceCts;
    private volatile bool _isScannerTabActive;
    private volatile bool _scannerDirty = true;
    private bool _isScannerLoading;
    private bool _scannerRefreshPending;
    private bool _disposed;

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

    [ObservableProperty]
    private bool usePremiumTax = true;

    [ObservableProperty]
    private bool onlyProfitableScanner;

    public bool HasScannerData => Opportunities.Count > 0;

    public bool IsOpenTabSelected => !IsClosedTabSelected && !IsScannerTabSelected;

    public int TotalOpportunities => Opportunities.Count;

    public long BestNetProfitSilver
    {
        get
        {
            long? best = null;
            foreach (var item in Opportunities)
            {
                if (!item.HasBothSides)
                {
                    continue;
                }

                if (!best.HasValue || item.NetProfitSilver > best.Value)
                {
                    best = item.NetProfitSilver;
                }
            }

            return best ?? 0;
        }
    }

    public double AvgRoiPercent
    {
        get
        {
            double sum = 0;
            int count = 0;
            foreach (var item in Opportunities)
            {
                if (!item.HasBothSides)
                {
                    continue;
                }

                sum += item.RoiPercent;
                count++;
            }

            return count > 0 ? sum / count : 0;
        }
    }

    partial void OnOpportunitiesChanged(ObservableCollection<ArbitrageOpportunity> value)
    {
        OnPropertyChanged(nameof(HasScannerData));
        OnPropertyChanged(nameof(TotalOpportunities));
        OnPropertyChanged(nameof(BestNetProfitSilver));
        OnPropertyChanged(nameof(AvgRoiPercent));
    }

    partial void OnIsScannerTabSelectedChanged(bool value)
    {
        _isScannerTabActive = value;
        OnPropertyChanged(nameof(IsOpenTabSelected));
        if (value && (_scannerDirty || Opportunities.Count == 0))
        {
            _ = LoadScannerAsync();
        }
    }

    partial void OnIsClosedTabSelectedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsOpenTabSelected));
    }

    public FlipProfitViewModel(
        FlipAnalyzerService flipAnalyzerService,
        SettingsManager settingsManager,
        TradeService tradeService,
        MarketArbitrageService marketArbitrageService,
        PlayerState playerState)
    {
        _flipAnalyzerService = flipAnalyzerService;
        _settingsManager = settingsManager;
        _tradeService = tradeService;
        _marketArbitrageService = marketArbitrageService;
        _playerState = playerState;

        crossCity = _settingsManager.UserSettings.FlipCrossCity;
        usePremiumTax = _settingsManager.UserSettings.FlipScannerUsePremiumTax;
        onlyProfitableScanner = _settingsManager.UserSettings.FlipScannerOnlyProfitable;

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
        if (_disposed) return;
        Dispatcher.UIThread.Post(InitializeScanner);
    }

    private void InitializeScanner()
    {
        var markets = AlbionLocations.GetMarketLocations();
        if (markets.Count == 0)
        {
            // Locations not loaded yet (race at startup) — keep current selection, retry later.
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
        if (_disposed) return;

        _scannerDirty = true;

        // Avoid waking up the UI or recomputing arbitrage when the Scanner tab is not active.
        if (!_isScannerTabActive)
        {
            return;
        }

        var nextCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _scannerRefreshCts, nextCts);
        if (previousCts != null)
        {
            try { previousCts.Cancel(); } catch (ObjectDisposedException) { }
            previousCts.Dispose();
        }

        var token = nextCts.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(ScannerRefreshDebounceMs, token);
                if (!token.IsCancellationRequested && !_disposed && _isScannerTabActive)
                {
                    Dispatcher.UIThread.Post(() => _ = LoadScannerAsync());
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
        if (_disposed) return;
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
    public Task RefreshActiveTabAsync()
    {
        return IsScannerTabSelected ? LoadScannerAsync() : LoadFlipsAsync();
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

            var locList = new List<string> { "All" };
            locList.AddRange(discLocs);
            if (!Locations.SequenceEqual(locList))
            {
                Locations = new ObservableCollection<string>(locList);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnCrossCityChanged(bool value)
    {
        _settingsManager.UserSettings.FlipCrossCity = value;
        _ = LoadFlipsAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        _scannerDirty = true;
        var nextCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _searchDebounceCts, nextCts);
        if (previousCts != null)
        {
            try { previousCts.Cancel(); } catch (ObjectDisposedException) { }
            previousCts.Dispose();
        }

        var token = nextCts.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(SearchDebounceMs, token);
                if (!token.IsCancellationRequested && !_disposed)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (IsScannerTabSelected)
                        {
                            _ = LoadScannerAsync();
                        }
                        else
                        {
                            _ = LoadFlipsAsync();
                        }
                    });
                }
            }
            catch (OperationCanceledException)
            {
            }
        });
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
        _scannerDirty = true;
        if (IsScannerTabSelected)
        {
            _ = LoadScannerAsync();
        }
    }

    partial void OnSelectedSellLocationChanged(string value)
    {
        var id = GetSelectedMarketId(value);
        if (id.HasValue)
        {
            _settingsManager.UserSettings.FlipSellMarketLocationId = id.Value;
        }
        _scannerDirty = true;
        if (IsScannerTabSelected)
        {
            _ = LoadScannerAsync();
        }
    }

    partial void OnSelectedSortModeChanged(string value)
    {
        _scannerDirty = true;
        if (IsScannerTabSelected)
        {
            _ = LoadScannerAsync();
        }
    }

    partial void OnUsePremiumTaxChanged(bool value)
    {
        _settingsManager.UserSettings.FlipScannerUsePremiumTax = value;
        _scannerDirty = true;
        if (IsScannerTabSelected)
        {
            _ = LoadScannerAsync();
        }
    }

    partial void OnOnlyProfitableScannerChanged(bool value)
    {
        _settingsManager.UserSettings.FlipScannerOnlyProfitable = value;
        _scannerDirty = true;
        if (IsScannerTabSelected)
        {
            _ = LoadScannerAsync();
        }
    }

    [RelayCommand]
    public Task RefreshScanner()
    {
        return LoadScannerAsync();
    }

    public async Task LoadScannerAsync()
    {
        if (_disposed) return;

        if (_isScannerLoading)
        {
            // A scanner computation is already in flight; re-run once it completes so
            // the newest market data or filter change isn't dropped.
            _scannerRefreshPending = true;
            return;
        }

        _scannerRefreshPending = false;
        _isScannerLoading = true;
        _scannerDirty = false;

        try
        {
            var buyId = GetSelectedMarketId(SelectedBuyLocation);
            var sellId = GetSelectedMarketId(SelectedSellLocation);
            if (!buyId.HasValue || !sellId.HasValue)
            {
                Opportunities = [];
                return;
            }

            var usePremium = UsePremiumTax;
            var onlyProfitable = OnlyProfitableScanner;
            var search = SearchText;
            var sortByRoi = string.Equals(SelectedSortMode, "ROI %", StringComparison.Ordinal);
            var serverId = _playerState.AlbionServer?.Id;

            // Offload snapshot + grouping + sorting to a background thread so UI never stalls.
            var results = await Task.Run(() => _marketArbitrageService.Compute(
                buyMarketLocationId: buyId.Value,
                sellMarketLocationId: sellId.Value,
                usePremiumTax: usePremium,
                serverId: serverId,
                maxAge: TradeService.DefaultMarketOrderTtl,
                searchText: search,
                onlyProfitable: onlyProfitable,
                sortByRoi: sortByRoi));

            Opportunities = new ObservableCollection<ArbitrageOpportunity>(results ?? []);
        }
        finally
        {
            _isScannerLoading = false;
            if (_scannerRefreshPending && !_disposed)
            {
                _scannerRefreshPending = false;
                _ = LoadScannerAsync();
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        AlbionLocations.LocationsReady -= OnLocationsReady;
        _tradeService.OnTradeAdded -= OnTradeAdded;
        _tradeService.OnMarketOrdersChanged -= OnMarketOrdersChanged;

        var scannerCts = Interlocked.Exchange(ref _scannerRefreshCts, null);
        if (scannerCts != null)
        {
            try { scannerCts.Cancel(); } catch (ObjectDisposedException) { }
            scannerCts.Dispose();
        }

        var searchCts = Interlocked.Exchange(ref _searchDebounceCts, null);
        if (searchCts != null)
        {
            try { searchCts.Cancel(); } catch (ObjectDisposedException) { }
            searchCts.Dispose();
        }
    }
}
