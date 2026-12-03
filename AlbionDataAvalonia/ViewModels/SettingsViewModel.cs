using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using AlbionDataAvalonia.Combat;
using AlbionDataAvalonia.DB;
using AlbionDataAvalonia.Settings;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AlbionDataAvalonia.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly SettingsManager? _settingsManager;
    private readonly CombatTrackerService? combatTracker;
    private readonly DatabaseBackupService? databaseBackupService;
    private readonly AlbionDataAvalonia.Launcher.GameLauncherService? _gameLauncherService;

    [ObservableProperty]
    private UserSettings userSettings;

    [ObservableProperty]
    private string launcherSettingsStatus = string.Empty;

    [ObservableProperty]
    private int combatRetainedEncounterCount;

    [ObservableProperty]
    private int combatRetentionLimit;

    [ObservableProperty]
    private int pendingCombatEncounterRetentionLimit = UserSettings.DefaultCombatEncounterRetentionLimit;

    [ObservableProperty]
    private int combatKnownEntityCount;

    [ObservableProperty]
    private int combatTimeBucketCount;

    [ObservableProperty]
    private int combatParticipantTotalCount;

    [ObservableProperty]
    private string estimatedCombatHistoryMemoryText = "~0 B";

    private readonly TimeSpan combatStatsRefreshInterval = TimeSpan.FromSeconds(3);
    private DateTimeOffset lastCombatStatsRefresh = DateTimeOffset.MinValue;
    private IDisposable? pendingCombatStatsRefreshRegistration;
    private readonly TimeSpan combatRetentionCommitDelay = TimeSpan.FromMilliseconds(750);
    private IDisposable? pendingCombatRetentionCommitRegistration;
    private bool applyingPendingCombatEncounterRetentionLimit;

    public SettingsViewModel()
    {
        UserSettings = new UserSettings();
        CombatRetentionLimit = UserSettings.CombatEncounterRetentionLimit;
        PendingCombatEncounterRetentionLimit = UserSettings.CombatEncounterRetentionLimit;
    }

    public SettingsViewModel(
        SettingsManager settingsManager,
        CombatTrackerService combatTracker,
        DatabaseBackupService databaseBackupService,
        AlbionDataAvalonia.Launcher.GameLauncherService? gameLauncherService = null)
    {
        _settingsManager = settingsManager;
        this.combatTracker = combatTracker;
        this.databaseBackupService = databaseBackupService;
        _gameLauncherService = gameLauncherService;

        UserSettings = _settingsManager.UserSettings;
        PendingCombatEncounterRetentionLimit = UserSettings.CombatEncounterRetentionLimit;
        UserSettings.PropertyChanged += OnUserSettingsPropertyChanged;

        UpdateCombatStatistics();
        lastCombatStatsRefresh = DateTimeOffset.UtcNow;
        this.combatTracker.SnapshotChanged += _ => MaybeUpdateCombatStatistics();
    }

    public bool IsDirectGameExeWarningVisible =>
        AlbionDataAvalonia.Launcher.GameLauncherService.IsDirectGameClientPath(UserSettings.GameExecutablePath);

    [RelayCommand]
    private void AutoDetectGamePath()
    {
        if (_gameLauncherService != null)
        {
            var detected = _gameLauncherService.DetectGameExecutablePath();
            if (!string.IsNullOrWhiteSpace(detected))
            {
                UserSettings.GameExecutablePath = detected;
                LauncherSettingsStatus = $"Đã tìm thấy: {detected}";
            }
            else
            {
                LauncherSettingsStatus = "Không tìm thấy game tự động. Hãy nhập đường dẫn thủ công.";
            }
        }
    }

    [RelayCommand]
    private void CreateDesktopShortcutFromSettings()
    {
        if (_gameLauncherService != null)
        {
            _gameLauncherService.CreateDesktopShortcut(out var msg);
            LauncherSettingsStatus = msg;
        }
    }

    public bool IsVietnamese
    {
        get => UserSettings.Language == "vi-VN";
        set
        {
            if (value && UserSettings.Language != "vi-VN")
            {
                UserSettings.Language = "vi-VN";
                AlbionDataAvalonia.Localization.LocalizationService.SetLanguage("vi-VN");
                OnPropertyChanged(nameof(IsVietnamese));
                OnPropertyChanged(nameof(IsEnglish));
            }
        }
    }

    public bool IsEnglish
    {
        get => UserSettings.Language == "en-US";
        set
        {
            if (value && UserSettings.Language != "en-US")
            {
                UserSettings.Language = "en-US";
                AlbionDataAvalonia.Localization.LocalizationService.SetLanguage("en-US");
                OnPropertyChanged(nameof(IsVietnamese));
                OnPropertyChanged(nameof(IsEnglish));
            }
        }
    }

    public bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    public string BackupFolderPath => AppData.BackupDirectoryPath;
    public string DataFolderPath => AppData.DataDirectoryPath;

    public bool CloseButtonHidesToTray
    {
        get => !UserSettings.ShutDownOnClose;
        set
        {
            if (UserSettings.ShutDownOnClose == value)
            {
                UserSettings.ShutDownOnClose = !value;
                OnPropertyChanged(nameof(CloseButtonHidesToTray));
            }
        }
    }

    [RelayCommand]
    private void OpenBackupFolder()
    {
        databaseBackupService?.OpenBackupFolder();
    }

    public bool IsShowMainWindowOnStartup
    {
        get => UserSettings.StartupWindowMode == StartupWindowMode.ShowMainWindow;
        set
        {
            if (value)
            {
                UserSettings.StartupWindowMode = StartupWindowMode.ShowMainWindow;
            }
        }
    }

    public bool IsMinimizedToTaskbarOnStartup
    {
        get => UserSettings.StartupWindowMode == StartupWindowMode.MinimizedToTaskbar;
        set
        {
            if (value)
            {
                UserSettings.StartupWindowMode = StartupWindowMode.MinimizedToTaskbar;
            }
        }
    }

    public bool IsHiddenToTrayOnStartup
    {
        get => UserSettings.StartupWindowMode == StartupWindowMode.HiddenToTray;
        set
        {
            if (value)
            {
                UserSettings.StartupWindowMode = StartupWindowMode.HiddenToTray;
            }
        }
    }

    partial void OnPendingCombatEncounterRetentionLimitChanged(int value)
    {
        if (applyingPendingCombatEncounterRetentionLimit)
        {
            return;
        }

        var clampedValue = ClampCombatEncounterRetentionLimit(value);
        if (clampedValue != value)
        {
            SyncPendingCombatEncounterRetentionLimit(clampedValue);
            return;
        }

        var currentLimit = UserSettings.CombatEncounterRetentionLimit;
        if (clampedValue >= currentLimit)
        {
            CommitCombatEncounterRetentionLimit(clampedValue);
            return;
        }

        DebounceCombatEncounterRetentionLimitCommit(clampedValue);
    }

    private void OnUserSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UserSettings.GameExecutablePath))
        {
            OnPropertyChanged(nameof(IsDirectGameExeWarningVisible));
            return;
        }

        if (e.PropertyName == nameof(UserSettings.ShutDownOnClose))
        {
            OnPropertyChanged(nameof(CloseButtonHidesToTray));
            return;
        }

        if (e.PropertyName == nameof(UserSettings.StartupWindowMode))
        {
            OnPropertyChanged(nameof(IsShowMainWindowOnStartup));
            OnPropertyChanged(nameof(IsMinimizedToTaskbarOnStartup));
            OnPropertyChanged(nameof(IsHiddenToTrayOnStartup));
            return;
        }

        if (e.PropertyName != nameof(UserSettings.CombatEncounterRetentionLimit))
        {
            return;
        }

        pendingCombatRetentionCommitRegistration?.Dispose();
        pendingCombatRetentionCommitRegistration = null;
        SyncPendingCombatEncounterRetentionLimit(UserSettings.CombatEncounterRetentionLimit);
        UpdateCombatStatistics();
    }

    private void DebounceCombatEncounterRetentionLimitCommit(int value)
    {
        pendingCombatRetentionCommitRegistration?.Dispose();
        pendingCombatRetentionCommitRegistration = DispatcherTimer.RunOnce(() =>
        {
            pendingCombatRetentionCommitRegistration = null;
            CommitCombatEncounterRetentionLimit(value);
        }, combatRetentionCommitDelay);
    }

    private void CommitCombatEncounterRetentionLimit(int value)
    {
        pendingCombatRetentionCommitRegistration?.Dispose();
        pendingCombatRetentionCommitRegistration = null;
        UserSettings.CombatEncounterRetentionLimit = ClampCombatEncounterRetentionLimit(value);
    }

    private void SyncPendingCombatEncounterRetentionLimit(int value)
    {
        applyingPendingCombatEncounterRetentionLimit = true;
        try
        {
            PendingCombatEncounterRetentionLimit = ClampCombatEncounterRetentionLimit(value);
        }
        finally
        {
            applyingPendingCombatEncounterRetentionLimit = false;
        }
    }

    private static int ClampCombatEncounterRetentionLimit(int value)
    {
        return Math.Clamp(
            value,
            UserSettings.MinCombatEncounterRetentionLimit,
            UserSettings.MaxCombatEncounterRetentionLimit);
    }

    private void MaybeUpdateCombatStatistics()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(MaybeUpdateCombatStatistics);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var elapsed = now - lastCombatStatsRefresh;
        if (elapsed < combatStatsRefreshInterval)
        {
            if (pendingCombatStatsRefreshRegistration == null)
            {
                var remaining = combatStatsRefreshInterval - elapsed;
                if (remaining < TimeSpan.Zero)
                {
                    remaining = TimeSpan.Zero;
                }

                pendingCombatStatsRefreshRegistration = DispatcherTimer.RunOnce(() =>
                {
                    pendingCombatStatsRefreshRegistration = null;
                    lastCombatStatsRefresh = DateTimeOffset.UtcNow;
                    UpdateCombatStatistics();
                }, remaining);
            }

            return;
        }

        pendingCombatStatsRefreshRegistration?.Dispose();
        pendingCombatStatsRefreshRegistration = null;
        lastCombatStatsRefresh = now;
        UpdateCombatStatistics();
    }

    private void UpdateCombatStatistics()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(UpdateCombatStatistics);
            return;
        }

        if (combatTracker == null)
        {
            CombatRetainedEncounterCount = 0;
            CombatRetentionLimit = UserSettings.CombatEncounterRetentionLimit;
            CombatKnownEntityCount = 0;
            CombatTimeBucketCount = 0;
            CombatParticipantTotalCount = 0;
            EstimatedCombatHistoryMemoryText = "~0 B";
            return;
        }

        var statistics = combatTracker.GetStatistics();
        CombatRetainedEncounterCount = statistics.RetainedEncounterCount;
        CombatRetentionLimit = statistics.RetentionLimit;
        CombatKnownEntityCount = statistics.KnownEntityCount;
        CombatTimeBucketCount = statistics.TimeBucketCount;
        CombatParticipantTotalCount = statistics.ParticipantTotalCount;
        EstimatedCombatHistoryMemoryText = FormatEstimatedBytes(statistics.EstimatedHistoryBytes);
    }

    private static string FormatEstimatedBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        var unitIndex = 0;
        var displayValue = (double)Math.Max(bytes, 0);
        while (displayValue >= 1024 && unitIndex < units.Length - 1)
        {
            displayValue /= 1024;
            unitIndex++;
        }

        return unitIndex == 0
            ? $"~{displayValue:N0} {units[unitIndex]}"
            : $"~{displayValue:N1} {units[unitIndex]}";
    }
}
