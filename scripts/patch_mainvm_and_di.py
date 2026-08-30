import re

# 1. Patch App.axaml.cs
with open('AlbionDataAvalonia/App.axaml.cs', 'r', encoding='utf-8') as f:
    app_cs = f.read()

if 'collection.AddSingleton<FlipAnalyzerService>();' not in app_cs:
    app_cs = app_cs.replace(
        'collection.AddSingleton<TradeService>();',
        'collection.AddSingleton<TradeService>();\n        collection.AddSingleton<FlipAnalyzerService>();'
    )
    app_cs = app_cs.replace(
        'collection.AddSingleton<TradesViewModel>();',
        'collection.AddSingleton<TradesViewModel>();\n        collection.AddSingleton<FlipProfitViewModel>();'
    )
    with open('AlbionDataAvalonia/App.axaml.cs', 'w', encoding='utf-8') as f:
        f.write(app_cs)
    print("Patched App.axaml.cs with DI registrations")
else:
    print("App.axaml.cs already contains Flip DI")

# 2. Patch MainViewModel.cs
with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'r', encoding='utf-8') as f:
    mvm = f.read()

if 'FlipProfit' not in mvm:
    # Add FlipProfit to enum
    mvm = mvm.replace(
        'Trades,\n        Mails,',
        'Trades,\n        FlipProfit,\n        Mails,'
    )
    # Add field
    mvm = mvm.replace(
        'private readonly TradesViewModel _tradesViewModel;',
        'private readonly TradesViewModel _tradesViewModel;\n    private readonly FlipProfitViewModel _flipProfitViewModel;'
    )
    # Add constructor param
    mvm = mvm.replace(
        'TradesViewModel tradesViewModel, CombatViewModel combatViewModel,',
        'TradesViewModel tradesViewModel, FlipProfitViewModel flipProfitViewModel, CombatViewModel combatViewModel,'
    )
    # Assign in constructor
    mvm = mvm.replace(
        '_tradesViewModel = tradesViewModel;',
        '_tradesViewModel = tradesViewModel;\n        _flipProfitViewModel = flipProfitViewModel;'
    )
    # Add IsFlipProfitSelected
    mvm = mvm.replace(
        'public bool IsTradesSelected => _selectedPage == MainPage.Trades;',
        'public bool IsTradesSelected => _selectedPage == MainPage.Trades;\n    public bool IsFlipProfitSelected => _selectedPage == MainPage.FlipProfit;'
    )
    # Add OnPropertyChanged in NavigateTo
    mvm = mvm.replace(
        'OnPropertyChanged(nameof(IsTradesSelected));',
        'OnPropertyChanged(nameof(IsTradesSelected));\n            OnPropertyChanged(nameof(IsFlipProfitSelected));'
    )
    # Add switch branch in NavigateTo
    mvm = mvm.replace(
        'MainPage.Trades => new TradesView(_tradesViewModel),',
        'MainPage.Trades => new TradesView(_tradesViewModel),\n            MainPage.FlipProfit => new FlipProfitView { DataContext = _flipProfitViewModel },'
    )
    # Add EnsureLoaded in NavigateTo
    mvm = mvm.replace(
        'else if (page == MainPage.Trades)\n        {',
        'else if (page == MainPage.FlipProfit)\n        {\n            _ = _flipProfitViewModel.InitializeAsync();\n        }\n        else if (page == MainPage.Trades)\n        {'
    )
    # Add RelayCommand
    mvm = mvm.replace(
        '[RelayCommand]\n    private void ShowTrades()',
        '[RelayCommand]\n    private void ShowFlipProfit()\n    {\n        NavigateTo(MainPage.FlipProfit);\n    }\n\n    [RelayCommand]\n    private void ShowTrades()'
    )
    with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'w', encoding='utf-8') as f:
        f.write(mvm)
    print("Patched MainViewModel.cs with FlipProfit navigation")
else:
    print("MainViewModel.cs already patched")
