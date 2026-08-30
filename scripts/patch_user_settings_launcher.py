with open('AlbionDataAvalonia/Settings/UserSettings.cs', 'r', encoding='utf-8') as f:
    content = f.read()

launcher_props = '''    private string gameExecutablePath = string.Empty;
    public string GameExecutablePath
    {
        get => gameExecutablePath;
        set
        {
            if (gameExecutablePath != value)
            {
                gameExecutablePath = value;
                OnPropertyChanged(nameof(GameExecutablePath));
                Log.Information("Game executable path set to {GameExecutablePath}", gameExecutablePath);
            }
        }
    }

    private bool autoConnectOnGameStart = true;
    public bool AutoConnectOnGameStart
    {
        get => autoConnectOnGameStart;
        set
        {
            if (autoConnectOnGameStart != value)
            {
                autoConnectOnGameStart = value;
                OnPropertyChanged(nameof(AutoConnectOnGameStart));
                Log.Information("Auto connect on game start set to {AutoConnectOnGameStart}", autoConnectOnGameStart);
            }
        }
    }

    private bool showConnectionNotifications = true;
    public bool ShowConnectionNotifications
    {
        get => showConnectionNotifications;
        set
        {
            if (showConnectionNotifications != value)
            {
                showConnectionNotifications = value;
                OnPropertyChanged(nameof(ShowConnectionNotifications));
                Log.Information("Show connection notifications set to {ShowConnectionNotifications}", showConnectionNotifications);
            }
        }
    }

    protected virtual void OnPropertyChanged'''

if 'GameExecutablePath' not in content:
    content = content.replace('    protected virtual void OnPropertyChanged', launcher_props)
    with open('AlbionDataAvalonia/Settings/UserSettings.cs', 'w', encoding='utf-8') as f:
        f.write(content)
    print("Updated UserSettings.cs with launcher settings")
else:
    print("UserSettings.cs already has launcher settings")
