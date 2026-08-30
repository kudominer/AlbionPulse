import re

# 1. Patch App.axaml.cs
with open('AlbionDataAvalonia/App.axaml.cs', 'r', encoding='utf-8') as f:
    app_cs = f.read()

if 'collection.AddSingleton<GameLauncherService>();' not in app_cs:
    app_cs = app_cs.replace(
        'collection.AddSingleton<WindowsStartupService>();',
        'collection.AddSingleton<WindowsStartupService>();\n        collection.AddSingleton<AlbionDataAvalonia.Launcher.GameLauncherService>();'
    )
    app_cs = app_cs.replace(
        'afmUploader.Initialize();',
        'var gameLauncher = services.GetRequiredService<AlbionDataAvalonia.Launcher.GameLauncherService>();\n        gameLauncher.StartProcessWatcher();\n\n        afmUploader.Initialize();'
    )
    with open('AlbionDataAvalonia/App.axaml.cs', 'w', encoding='utf-8') as f:
        f.write(app_cs)
    print("Patched App.axaml.cs with GameLauncherService DI and Startup")
else:
    print("App.axaml.cs already contains GameLauncherService")

# 2. Patch MainViewModel.cs
with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'r', encoding='utf-8') as f:
    mvm = f.read()

launcher_fields = '''    private readonly AlbionDataAvalonia.Launcher.GameLauncherService? _gameLauncherService;

    [ObservableProperty]
    private bool isGameRunning;

    [ObservableProperty]
    private string launcherMessage = string.Empty;

    [ObservableProperty]
    private bool hasLauncherMessage;

    public string GameRunningStatusText => IsGameRunning ? "Albion Online đang chạy" : "Albion Online chưa mở";
'''

if '_gameLauncherService' not in mvm:
    # Add fields
    mvm = mvm.replace(
        'private readonly AuthService _authService;',
        'private readonly AuthService _authService;\n' + launcher_fields
    )
    # Add param to constructor
    mvm = mvm.replace(
        'Uploader uploader, AuthService authService)',
        'Uploader uploader, AuthService authService, AlbionDataAvalonia.Launcher.GameLauncherService? gameLauncherService = null)'
    )
    # Assign in constructor
    assign_block = '''        _authService = authService;
        _gameLauncherService = gameLauncherService;

        if (_gameLauncherService != null)
        {
            IsGameRunning = _gameLauncherService.IsGameRunning;
            _gameLauncherService.GameRunningStateChanged += state =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    IsGameRunning = state;
                    OnPropertyChanged(nameof(GameRunningStatusText));
                });
            };
        }'''
    mvm = mvm.replace('        _authService = authService;', assign_block)

    # Add RelayCommands
    launcher_commands = '''
    [RelayCommand]
    private void LaunchGame()
    {
        if (_gameLauncherService != null)
        {
            _gameLauncherService.LaunchGame(out var msg);
            LauncherMessage = msg;
            HasLauncherMessage = true;
            IsGameRunning = _gameLauncherService.IsGameRunning;
        }
    }

    [RelayCommand]
    private void CreateDesktopShortcut()
    {
        if (_gameLauncherService != null)
        {
            _gameLauncherService.CreateDesktopShortcut(out var msg);
            LauncherMessage = msg;
            HasLauncherMessage = true;
        }
    }
'''
    mvm = mvm.replace(
        '[RelayCommand]\n    private void ShowDashboard()',
        launcher_commands + '\n    [RelayCommand]\n    private void ShowDashboard()'
    )

    with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'w', encoding='utf-8') as f:
        f.write(mvm)
    print("Patched MainViewModel.cs with launcher fields and commands")
else:
    print("MainViewModel.cs already has GameLauncherService")
