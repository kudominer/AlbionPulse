using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.Network.Services;
using AlbionDataAvalonia.Settings;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.ViewModels;

public partial class FlipProfitViewModel : ViewModelBase
{
    private readonly FlipAnalyzerService _flipAnalyzerService;
    private readonly SettingsManager _settingsManager;
    private readonly TradeService _tradeService;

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

    public FlipProfitViewModel(
        FlipAnalyzerService flipAnalyzerService,
        SettingsManager settingsManager,
        TradeService tradeService)
    {
        _flipAnalyzerService = flipAnalyzerService;
        _settingsManager = settingsManager;
        _tradeService = tradeService;

        crossCity = _settingsManager.UserSettings.FlipCrossCity;
        _tradeService.OnTradeAdded += OnTradeAdded;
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
        IsClosedTabSelected = true;
    }

    [RelayCommand]
    public void SelectOpenTab()
    {
        IsClosedTabSelected = false;
    }
}
