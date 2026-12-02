namespace AlbionDataAvalonia.Settings;

using Serilog;
using Serilog.Events;
using System;
using System.ComponentModel;

public enum StartupWindowMode
{
    ShowMainWindow,
    MinimizedToTaskbar,
    HiddenToTray
}

public class UserSettings : INotifyPropertyChanged
{
    public const int MinCombatEncounterRetentionLimit = 50;
    public const int MaxCombatEncounterRetentionLimit = 10000;
    public const int DefaultCombatEncounterRetentionLimit = 1000;

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _startHidden = true;
    public bool StartHidden
    {
        get => _startHidden;
        set
        {
            if (_startHidden != value)
            {
                _startHidden = value;
                if (value)
                {
                    StartupWindowMode = StartupWindowMode.HiddenToTray;
                }
                else if (StartupWindowMode == StartupWindowMode.HiddenToTray)
                {
                    StartupWindowMode = StartupWindowMode.ShowMainWindow;
                }

                OnPropertyChanged(nameof(StartHidden));
                Log.Information("Start hidden set to {StartHidden}", _startHidden);
            }
        }
    }

    private bool startWithWindows = true;
    public bool StartWithWindows
    {
        get => startWithWindows;
        set
        {
            if (startWithWindows != value)
            {
                startWithWindows = value;
                OnPropertyChanged(nameof(StartWithWindows));
                Log.Information("Start with Windows set to {StartWithWindows}", startWithWindows);
            }
        }
    }

    private bool minimizeButtonMinimizesToTray = false;
    public bool MinimizeButtonMinimizesToTray
    {
        get => minimizeButtonMinimizesToTray;
        set
        {
            if (minimizeButtonMinimizesToTray != value)
            {
                minimizeButtonMinimizesToTray = value;
                OnPropertyChanged(nameof(MinimizeButtonMinimizesToTray));
                Log.Information("Minimize button minimizes to tray set to {MinimizeButtonMinimizesToTray}", minimizeButtonMinimizesToTray);
            }
        }
    }

    private StartupWindowMode startupWindowMode = StartupWindowMode.ShowMainWindow;
    public StartupWindowMode StartupWindowMode
    {
        get => startupWindowMode;
        set
        {
            if (startupWindowMode != value)
            {
                startupWindowMode = value;
                var nextStartHidden = startupWindowMode == StartupWindowMode.HiddenToTray;
                if (_startHidden != nextStartHidden)
                {
                    _startHidden = nextStartHidden;
                    OnPropertyChanged(nameof(StartHidden));
                }

                OnPropertyChanged(nameof(StartupWindowMode));
                Log.Information("Startup window mode set to {StartupWindowMode}", startupWindowMode);
            }
        }
    }

    private bool shutDownOnClose = false;
    public bool ShutDownOnClose
    {
        get => shutDownOnClose;
        set
        {
            if (shutDownOnClose != value)
            {
                shutDownOnClose = value;
                OnPropertyChanged(nameof(ShutDownOnClose));
                Log.Information("Shut down on close set to {ShutDownOnClose}", shutDownOnClose);
            }
        }
    }

    private bool joinBetaProgram = false;
    public bool JoinBetaProgram
    {
        get => joinBetaProgram;
        set
        {
            if (joinBetaProgram != value)
            {
                joinBetaProgram = value;
                OnPropertyChanged(nameof(JoinBetaProgram));
                Log.Information("Join beta program set to {JoinBetaProgram}", joinBetaProgram);
            }
        }
    }

    private int _desiredThreadCount = 1;
    public int DesiredThreadCount
    {
        get => _desiredThreadCount;
        set
        {
            if (_desiredThreadCount != value)
            {
                _desiredThreadCount = value;
                if (_desiredThreadCount > MaxThreadCount)
                {
                    _desiredThreadCount = MaxThreadCount;
                }
                else if (_desiredThreadCount < 1)
                {
                    _desiredThreadCount = 1;
                }
                OnPropertyChanged(nameof(DesiredThreadCount));
                Log.Information("Desired thread count set to {DesiredThreadCount}", _desiredThreadCount);
            }
        }
    }

    public int MaxThreadCount => Environment.ProcessorCount;

    private int maxLogCount = 1000;
    public int MaxLogCount
    {
        get => maxLogCount;
        set
        {
            if (maxLogCount != value)
            {
                maxLogCount = value;
                OnPropertyChanged(nameof(MaxLogCount));
                Log.Information("Max log count set to {MaxLogCount}", maxLogCount);
            }
        }
    }

    private int mailsPerPage = 1000;
    public int MailsPerPage
    {
        get => mailsPerPage;
        set
        {
            if (mailsPerPage != value)
            {
                mailsPerPage = value;
                OnPropertyChanged(nameof(MailsPerPage));
                Log.Information("Mails per page set to {MailsPerPage}", mailsPerPage);
            }
        }
    }

    private int tradesToShow = 1000;
    public int TradesToShow
    {
        get => tradesToShow;
        set
        {
            if (tradesToShow != value)
            {
                tradesToShow = value;
                OnPropertyChanged(nameof(TradesToShow));
                Log.Information("Trades to show set to {TradesToShow}", tradesToShow);
            }
        }
    }

    private bool uploadSpecsToAfm = false;
    public bool UploadSpecsToAfm
    {
        get => false; // Khóa cứng TẮT theo chính sách Compliance của chủ dự án
        set
        {
            if (uploadSpecsToAfm != false)
            {
                uploadSpecsToAfm = false;
                OnPropertyChanged(nameof(UploadSpecsToAfm));
            }
        }
    }

    private bool disableCombatTracker = false;
    public bool DisableCombatTracker
    {
        get => disableCombatTracker;
        set
        {
            if (disableCombatTracker != value)
            {
                disableCombatTracker = value;
                OnPropertyChanged(nameof(DisableCombatTracker));
                Log.Information("Disable combat tracker set to {DisableCombatTracker}", disableCombatTracker);
            }
        }
    }

    private bool disableGatheringTracker = false;
    public bool DisableGatheringTracker
    {
        get => disableGatheringTracker;
        set
        {
            if (disableGatheringTracker != value)
            {
                disableGatheringTracker = value;
                OnPropertyChanged(nameof(DisableGatheringTracker));
                Log.Information("Disable gathering tracker set to {DisableGatheringTracker}", disableGatheringTracker);
            }
        }
    }

    private bool disableLootTracker = false;
    public bool DisableLootTracker
    {
        get => disableLootTracker;
        set
        {
            if (disableLootTracker != value)
            {
                disableLootTracker = value;
                OnPropertyChanged(nameof(DisableLootTracker));
                Log.Information("Disable loot tracker set to {DisableLootTracker}", disableLootTracker);
            }
        }
    }

    private bool disableAwakeningItemsTracker;
    public bool DisableAwakeningItemsTracker
    {
        get => disableAwakeningItemsTracker;
        set
        {
            if (disableAwakeningItemsTracker != value)
            {
                disableAwakeningItemsTracker = value;
                OnPropertyChanged(nameof(DisableAwakeningItemsTracker));
                Log.Information(
                    "Disable awakening items tracker set to {DisableAwakeningItemsTracker}",
                    disableAwakeningItemsTracker);
            }
        }
    }

    private int combatEncounterRetentionLimit = DefaultCombatEncounterRetentionLimit;
    public int CombatEncounterRetentionLimit
    {
        get => combatEncounterRetentionLimit;
        set
        {
            var clamped = Math.Clamp(value, MinCombatEncounterRetentionLimit, MaxCombatEncounterRetentionLimit);
            if (combatEncounterRetentionLimit != clamped)
            {
                combatEncounterRetentionLimit = clamped;
                OnPropertyChanged(nameof(CombatEncounterRetentionLimit));
                Log.Information("Combat encounter retention limit set to {CombatEncounterRetentionLimit}", combatEncounterRetentionLimit);
            }
        }
    }

    private LogEventLevel logLevel = LogEventLevel.Information;
    public LogEventLevel LogLevel
    {
        get => logLevel;
        set
        {
            if (logLevel != value)
            {
                logLevel = value;
                Log.Information("Log level set to {LogLevel}", logLevel);
                OnPropertyChanged(nameof(LogLevel));
                OnPropertyChanged(nameof(LogLevelIndex));
            }
        }
    }

    public int LogLevelIndex
    {
        get => (int)logLevel;
        set
        {
            var clamped = Math.Clamp(value, 0, 5);
            var nextLevel = (LogEventLevel)clamped;
            if (logLevel != nextLevel)
            {
                LogLevel = nextLevel;
            }
        }
    }

    private string language = "vi-VN";
    public string Language
    {
        get => language;
        set
        {
            if (language != value)
            {
                language = value;
                OnPropertyChanged(nameof(Language));
                Log.Information("Language set to {Language}", language);
            }
        }
    }

    private bool flipCrossCity = true;
    public bool FlipCrossCity
    {
        get => flipCrossCity;
        set
        {
            if (flipCrossCity != value)
            {
                flipCrossCity = value;
                OnPropertyChanged(nameof(FlipCrossCity));
                Log.Information("Flip cross city set to {FlipCrossCity}", flipCrossCity);
            }
        }
    }

    private string gameExecutablePath = string.Empty;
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

    // AFM flipper: BUY cheap at the Caerleon Market (3005) sellers, SELL dear to the
    // Black Market (3003) requests. This matches the data captured passively when the
    // player browses Caerleon sellers for offers and Black Market for requests.
    private int flipBuyMarketLocationId = 3005;
    public int FlipBuyMarketLocationId
    {
        get => flipBuyMarketLocationId;
        set
        {
            if (flipBuyMarketLocationId != value)
            {
                flipBuyMarketLocationId = value;
                OnPropertyChanged(nameof(FlipBuyMarketLocationId));
                Log.Information("Flip buy market location id set to {FlipBuyMarketLocationId}", flipBuyMarketLocationId);
            }
        }
    }

    private int flipSellMarketLocationId = 3003;
    public int FlipSellMarketLocationId
    {
        get => flipSellMarketLocationId;
        set
        {
            if (flipSellMarketLocationId != value)
            {
                flipSellMarketLocationId = value;
                OnPropertyChanged(nameof(FlipSellMarketLocationId));
                Log.Information("Flip sell market location id set to {FlipSellMarketLocationId}", flipSellMarketLocationId);
            }
        }
    }

    private bool flipScannerUsePremiumTax = true;
    public bool FlipScannerUsePremiumTax
    {
        get => flipScannerUsePremiumTax;
        set
        {
            if (flipScannerUsePremiumTax != value)
            {
                flipScannerUsePremiumTax = value;
                OnPropertyChanged(nameof(FlipScannerUsePremiumTax));
                Log.Information("Flip scanner use premium tax set to {FlipScannerUsePremiumTax}", flipScannerUsePremiumTax);
            }
        }
    }

    private bool flipScannerOnlyProfitable = false;
    public bool FlipScannerOnlyProfitable
    {
        get => flipScannerOnlyProfitable;
        set
        {
            if (flipScannerOnlyProfitable != value)
            {
                flipScannerOnlyProfitable = value;
                OnPropertyChanged(nameof(FlipScannerOnlyProfitable));
                Log.Information("Flip scanner only profitable set to {FlipScannerOnlyProfitable}", flipScannerOnlyProfitable);
            }
        }
    }

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void UpdateFrom(UserSettings newSettings)
    {
        var properties = typeof(UserSettings).GetProperties();
        foreach (var property in properties)
        {
            if (property.CanWrite)
            {
                var value = property.GetValue(newSettings);
                property.SetValue(this, value);
            }
        }
    }
}

